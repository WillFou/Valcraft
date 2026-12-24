using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Valcraft;

static class LifeChecks
{
    static int towns,paths,steps,actors,windows,smoke;
    static void Check(bool ok,string why)
    {
        if(!ok) throw new InvalidOperationException(why);
    }
    static void CheckPath(Valley land,Valley.Town t,Citizen c,Vector3Int[] cells)
    {
        if(cells==null) return;
        paths++;
        for(int i=0;i<cells.Length;i++)
        {
            var p=cells[i];
            if (i>0) Check((cells[i-1]-p).sqrMagnitude==1,"Broken street");
            var floor=land.Get(p+Vector3Int.down);
            if(floor==Block.Air || floor==Block.Magma || !land.Passage(p) || !land.Passage(p+Vector3Int.up))
                throw new Exception($"Blocked path {land.Seed} {t.Name} {c.number} {c.job} step {i}, {p.x-t.x}/{p.y-t.floor}/{p.z-t.z} {floor} {land.Get(p)} {land.Get(p+Vector3Int.up)}");
            steps++;
        }
    }

    public static void Run(Valley land,bool verbose=false)
    {
        foreach(var t in land.Towns)
        {
            towns++;
            uint initial=land.EditVersion;
            var day=new Valley.TownDay(land,t.id);
            var replay=new Valley.TownDay(land,t.id);
            foreach(var pos in day.targets) Check(land.IsLocked(pos) && land.Passage(pos) && land.Passage(pos+Vector3Int.up) && !land.Passage(pos+Vector3Int.down),"Accessible objective "+t.Name);
            Check(day.population==(t.Capital?30:t.Hamlet?6:12),"Population");
            Check(day.people.Select(p=>p.name).Distinct().Count()==day.people.Count,"Duplicate name "+t.Name);
            Check(day.people.Count(p=>p.role==Occupation.Leader)==(t.Capital?1:0),"Leader");
            Check(day.people.Count(p=>p.Pet)>=2,"No animals");
            Check(day.people.Count(p=>p.role==Occupation.Child)>=2,"No playmates");
            foreach(var p in day.windows)
                Check(land.Get(p)==Block.Ice && land.Get(p+Vector3Int.up)==Block.Ice,"Missing window "+t.Name);
            foreach(var p in day.chimneys)
                Check(land.Get(p)==Block.Air && land.Get(p+Vector3Int.down)!=Block.Air,"Missing chimney "+t.Name);
            Check(day.windows.Count>0,"Unlit town");
            for(int i=0;i<4;i++)
            {
                Check(!Valley.TownDay.Lit(96,i) && Valley.TownDay.Lit(318,i),"Dusk and midday");
                Check(!Valley.TownDay.Lit(230+i*6,i) && Valley.TownDay.Lit(231+i*6,i),"Lighting order");
                Check(Valley.TownDay.Lit(553+i*4,i) && !Valley.TownDay.Lit(554+i*4,i),"Dawn order");
            }
            Check(Valley.TownDay.Clock(96)=="12 h 00" && Valley.TownDay.Clock(396)=="00 h 00","Town clock");
            foreach(var c in day.people)
            {
                actors++;
                var figure=new TownFigure(c);
                Check(figure.scale>0 && figure.pivots.Length==(c.Pet?7:6),"Joints");
                Check(figure.boxes.All(b=>b.joint>=0 && b.joint<figure.pivots.Length &&
                    b.size.x>0 && b.size.y>0 && b.size.z>0),"Articulated model");
                for(int joint=0;joint<figure.pivots.Length;joint++)
                {
                    Check(figure.boxes.Any(b=>b.joint==joint),"Unused joint");
                    Check(figure.Turn(joint,c.At(111),111).sqrMagnitude<180*180,"Rotation");
                }
                CheckPath(land,t,c,c.commute);
                CheckPath(land,t,c,c.route);
                Check(c.house>=0,"No home");
                if(c.number<t.Shops)
                    Check(c.role==Occupation.Trader && c.Post==t.Counter(c.number),"Open market");
                if(!c.OnDuty)
                {
                    var h=land.Model(t.id).homes[c.house];
                    Check(c.Home==t.Point(h.x,h.z) && c.commute.Length>1,"Home "+t.Name+" "+c.number);
                    Check(!c.At(400).Visible && c.At(100).Visible,"Night rest");
                    Check(c.At(c.Starts-54+600+.05f).task==Activity.Outbound &&
                        c.At(c.Ends-54+.05f).task==Activity.Returning,"Morning and evening");
                }
                else Check(c.At(400).Visible,"Night watch");
                var other=replay.people[c.number];
                Check(other.name==c.name && other.commute.SequenceEqual(c.commute),"Deterministic roster");
                var before=c.At(0).point;
                for(int time=1;time<=600;time++)
                {
                    var at=c.At(time);
                    if ((at.point-before).sqrMagnitude>16) throw new Exception("Jump "+t.Name+" "+c.number+" "+time);
                    before=at.point;
                }
            }
            Check(land.EditVersion==initial,"Life changed terrain");
            windows+=day.windows.Count; smoke+=day.chimneys.Count;
            if(verbose) Console.WriteLine($"{t.Name} {day.population} people, {day.people.Count-day.population} pets, {day.windows.Count} window pairs, {day.chimneys.Count} chimneys");
        }
    }
    public static void Summary() => Console.WriteLine($"PASS {towns} towns, {actors} characters, {paths} routes, {steps} path cells, {windows} windows, {smoke} chimneys");
}
