using System;
using System.IO;
using System.Linq;
using UnityEngine;
using Valcraft;

// Reproducible, offline storyboard. All people, articulation, windows and
// chimneys are sampled from the same world and pose definitions as the game.
static class SceneExport
{
    static readonly (int id, int frames, float start, float rate)[] shots={
        (0,120,552,1),(3,120,564.75f,1),(0,120,64,1),(5,120,87,1),
        (2,120,92,1),(0,60,96,1),(0,60,96,1),(0,60,114,1),
        (1,60,125,1),(2,60,142,1),(0,120,174,1),(3,120,209.6f,1),
        (3,120,228,5.6f),(0,180,314,1)
    };

    public static void Write(Valley land,string dir)
    {
        Directory.CreateDirectory(dir);
        for(int s=0;s<shots.Length;s++)
        {
            var (id,frames,start,rate)=shots[s];
            var day=new Valley.TownDay(land,id);
            var t=day.town;
            using var output=new BinaryWriter(File.Create(Path.Combine(dir,"actors"+s+".bin")));
            Vector3 Local(Vector3 p)=>new Vector3(p.x-t.x,p.y-t.floor-.49f,p.z-t.z);
            void Point(Vector3 p){output.Write(p.x);output.Write(p.y);output.Write(p.z);}
            output.Write(t.id);
            output.Write(frames);
            output.Write(day.chimneys.Count);
            foreach(var p in day.chimneys) Point(Local(p));
            output.Write(day.windows.Count);
            foreach(var p in day.windows)
            {
                Point(Local(p));
                output.Write(((p.x>>2)+(p.z>>2)+p.y/5)&3);
            }
            var bodies=day.people.Select(p=>new TownFigure(p)).ToArray();
            output.Write(bodies.Length);
            foreach(var body in bodies)
            {
                output.Write(body.scale);
                output.Write(body.pivots.Length);
                foreach(var p in body.pivots) Point(p);
                output.Write(body.boxes.Count);
                foreach(var b in body.boxes)
                {
                    output.Write(b.joint);output.Write(b.color);output.Write(b.glow?1:0);
                    Point(b.center);Point(b.size);
                }
            }
            using var log=File.CreateText(Path.Combine(dir,"positions"+s+".txt"));
            for(int f=0;f<frames;f++)
            {
                float time=start+f/30f*rate;
                output.Write(time);
                for(int i=0;i<4;i++) output.Write(Valley.TownDay.Lit(time,i)?1:0);
                foreach(var body in bodies)
                {
                    var c=body.person;
                    var pose=c.At(time);
                    var p=Local(pose.point);
                    output.Write(pose.Visible?1:0);
                    Point(p+new Vector3(0,body.Bob(pose,time),0));
                    output.Write(pose.yaw);
                    for(int i=0;i<body.pivots.Length;i++) Point(body.Turn(i,pose,time));
                    if(f==0 || f==frames/2 || f==frames-1)
                    {
                        var h=Local(c.Home);
                        float travel=(c.commute.Length-1)/(2.05f+c.number%4*.13f);
                        log.WriteLine($"{f} {c.number} {c.name} {c.job} {p.x:F1},{p.z:F1} {pose.yaw:F0}° {pose.task} home {h.x},{h.z} start {546+c.Starts} end {c.Ends-54+travel:F1}");
                    }
                }
            }
        }
    }
}
