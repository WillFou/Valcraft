using System;
using System.Linq;
using UnityEngine;
using Valcraft;

static class RoadTests
{
    static int checks,segments,wet,signs;
    static void Check(bool success,string action)
    {
        if(!success) throw new Exception(action);
        checks++;
    }
    public static void Connected(Valley land,bool ground)
    {
        var g=land.Roads;
        foreach(var t in land.Towns)
        {
            var gate=g.gates[t.id];
            Check(gate.distance.All(d=>d>=0) && gate.distance[t.id]==0,"Network");
            for(int j=0;j<15;j++)
                Check(gate.distance[j]==g.gates[j].distance[t.id],"Symmetric route");
            if(!ground) continue;
            var day=new Valley.TownDay(land,t.id);
            var streets=new Valley.Streets(land,t);
            Check(streets.Access(t.Radius,0),"East exit "+t.Name);
        }
        foreach(var e in g.lanes)
        {
            segments++;
            Check(e.length>=15 && e.length<=512 && e.origin!=e.stop,"Unique stops "+e.index+" "+land.Seed);
            if(!ground) continue;
            int before=e.Level(land,0);
            for(int k=0;k<=e.length;k++)
            {
                var cell=e.Cell(land,k);
                Check(!Valley.OriginalLand(cell.x,cell.z) && !land.FindOutpost(cell.x,cell.z,20,out _),"Occupied core");
                Check(Math.Abs(before-cell.y)<=1,"Grade "+e.index+" "+k);
                Check(land.RoadSurface(cell.x,cell.z,out var road,out int at,out int side) && road.Level(land,at)==cell.y,"Gap");
                before=cell.y;
                if(e.Board(k)) signs++;
                bool water=land.Relief(cell.x,cell.z)<Valley.Sea-1;
                if(water) wet++;
                if(k%317!=0 && k!=6 && k!=e.length) continue;
                var floor=land.Get(cell);
                Check(floor==(water?Block.Parquet:Block.Pavers),"Missing pavement at "+cell.x+"/"+cell.z+" "+floor);
                Check(land.Passage(cell+Vector3Int.up) && land.Passage(cell+Vector3Int.up+Vector3Int.up),"Clearance");
                if(k==6)
                {
                    var board=e.Cell(land,k,2);
                    Check(land.Get(board+Vector3Int.up)==Block.Cedar,"Sign "+e.index);
                    Check(land.IsLocked(cell),"Pavement protection");
                    land.Set(cell,Block.Air);
                    Check(land.Get(cell)==floor,"Removed pavement");
                }
            }
        }
        if(!ground) return;
        var list=new System.Collections.Generic.List<WagonPose>();
        int[] next={3,5,7,9,10,11,12,13,14,4,0,6,1,8,2};
        for(int i=0;i<15;i++)
        {
            var line=new CaravanLine(g,i,next[i]);
            float time=line.Period-line.Offset+1;
            var board=g.gates[i].lanes[0].Cell(land,9,-1)+Vector3Int.up;
            list.Clear();
            line.Nearby(land,time,board,list);
            Check(list.Count==1 && list[0].from==i && (list[0].pos-(Vector3)board).sqrMagnitude<25,"F9 convoy "+i);
            for(int j=0;j<=32;j++)
            {
                float now=line.Period*.03125f*j;
                float d=line.Position(now,0,out bool back);
                var pose=line.At(land,d,back);
                Check(land.CanRoll(pose),"Blocked cart "+i+" "+j);
                list.Clear();line.Nearby(land,now,pose.pos,list);
                Check(list.Any(w=>(w.pos-pose.pos).sqrMagnitude<.01f),"Missing caravan "+i+" "+j);
                Check(pose.from==(back?next[i]:i),"Return trip");
            }
        }
        Console.WriteLine("PASS 15 caravan departures and 495 route samples");
        var pos=g.lanes[0].Cell(land,6)+Vector3Int.up;
        var old=new Valley(new[]{new Change{index=Valley.Index(pos.x,pos.y,pos.z),block=Block.Bookshelf}},null,land.Seed,SkyLayout.Realms,land.TownCells());
        Check(old.Get(pos)==Block.Bookshelf && !old.RoadProtected(pos),"Saved construction");
        Check(wet>0 && signs>15,"Bridges and signposts");
        Console.WriteLine($"PASS roads on atlas {g.lanes.Sum(r=>r.length)} m, {wet} wet cells, {signs} boards");
    }
    public static void Run()
    {
        for(int i=0;i<256;i++)
        {
            int seed=i==0?1683533928:i==1?int.MinValue:i==2?int.MaxValue:3867*i-33011;
            Connected(new Valley(seed:seed,layout:SkyLayout.Realms),i==0);
        }
        Check(new Valley(seed:1,settlements:false).Roads==null,"LAN disabled");
        Console.WriteLine($"PASS {checks} checks on {segments} roads, 256 networks");
    }
}
