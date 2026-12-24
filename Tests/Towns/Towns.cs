using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;
using UnityEngine;
using Valcraft;

static class TownTests
{
    static int checks;
    static double capitals=double.MaxValue,min=double.MaxValue,fromHome=double.MaxValue;
    static void Check(bool success,string label)
    {
        if(!success) throw new InvalidOperationException(label);
        checks++;
    }
    static double Gap(int x,int z,int u,int v)=>Math.Sqrt(Math.Pow(x-u,2)+Math.Pow(z-v,2));
    static void Spacing(Valley land)
    {
        var list=land.Towns;
        Check(list.Length==15 && list.Select(t=>t.Name).Distinct().Count()==15,"Named towns");
        foreach(var t in list)
        {
            fromHome=Math.Min(fromHome,Gap(t.x,t.z,land.StartCell.x,land.StartCell.y));
            Check(land.TownAt(t.x,t.z)==t.id,"Town key");
            Check(land.IsLocked(t.Arrival) && land.IsLocked(t.Point(0,0,-t.floor+1)) &&
                land.IsLocked(t.Point(t.Radius,-t.Radius,Valley.Layer-t.floor-1)),"Locked on every seed");
            Check(!land.IsLocked(t.Point(t.Radius+1,0)) && !land.IsLocked(t.Point(0,-t.Radius-1)),"Free outside");
            Check(land.ClearOfVillages(t.x,t.z),"Reserve potential legacy villages");
            Check(!Valley.OriginalLand(t.x,t.z) && Valley.Inside(t.x,t.floor,t.z),"Town limits");
            for(int j=0;j<t.id;j++)
            {
                double d=Gap(t.x,t.z,list[j].x,list[j].z);
                if (t.Capital) capitals=Math.Min(d,capitals);
                min=Math.Min(min,d);
                Check(d>=(t.Capital?6000:1900),"Distance between towns");
            }
            foreach(var old in land.Havens)
                Check(Gap(t.x,t.z,old.square.x,old.square.z)>=1900,"Distance to route");
            for(int u=-3;u<=2;u++) for(int v=-3;v<=2;v++)
                if(land.FindOutpost(t.x+u*512+256,t.z+v*512+256,128,out var old))
                {
                    if(old.kind==Valley.Place.Village) Check(Gap(t.x,t.z,old.x,old.z)>=1000,"Old village");
                    Check(old.Range(t.x,t.z)>=144,"No overwrite");
                }
        }
    }

    static void Geometry(Valley w)
    {
        foreach(var t in w.Towns)
        {
            int n=w.Model(t.id).Houses;
            Check(t.Capital?n>=30 && n<=50:t.Hamlet?n>=2 && n<=5:n>=6 && n<=15,"Building count "+t.Name+" "+n);
            bool Dry(Vector3Int p)=>w.Get(p)==Block.Air && w.Get(p+Vector3Int.up)==Block.Air &&
                w.Get(p-Vector3Int.up)!=Block.Air && !w.Wet(p.x,p.z);
            Check(Dry(t.Arrival) && Dry(t.Landing),"Arrival "+t.Name);
            for(int i=0;i<t.Shops;i++)
            {
                var p=t.Counter(i);
                Check(Dry(p) && w.IsLocked(p),"Merchant "+t.Name);
                Check(Dry(p+new Vector3Int(i%2==0?2:-2,0,0)),"Stall access "+t.Name);
            }
            // Flood fill from the dragon landing to all counters, through actual block geometry.
            var seen=new HashSet<Vector3Int>();
            var queue=new Queue<Vector3Int>();
            queue.Enqueue(t.Landing);
            while(queue.Count>0)
            {
                var p=queue.Dequeue();
                if (t.Range(p.x,p.z)>27 || !seen.Add(p) || !Dry(p)) continue;
                foreach(var d in new[]{Vector3Int.left,Vector3Int.right,Vector3Int.back,Vector3Int.forward})
                    if(!seen.Contains(p+d)) queue.Enqueue(p+d);
            }
            for(int i=0;i<t.Shops;i++) Check(seen.Contains(t.Counter(i)),"Route to stall "+t.Name);
            if(t.Coast) Check(w.Wet(t.x+4,t.z+t.Quay-3),"Beach "+t.Name);
            Check(w.IsLocked(t.Arrival) && w.IsLocked(t.Landing),"Public spaces protected");
            if(t.id<2)
            {
                int center=t.id==0?53:55;
                for(int s=-1;s<=1;s+=2)
                {
                    for(int j=1;j<=16;j++)
                        Check(w.Get(t.Point(s*16,center,j))==Block.Ladder,"Castle ladder");
                    Check(w.Get(t.Point(s*17,center-9,8))==Block.Ladder,"Gallery access");
                }
                Check(Dry(t.Point(0,center-14)),"Castle entrance");
                Check(Dry(t.Point(0,21)),"Arch on main road");
            }
            // Compare distant procedural roof sampling to a fully populated chunk.
            for(int x=-t.Radius+4;x<t.Radius;x+=10) for(int z=-t.Radius+4;z<t.Radius;z+=10)
            {
                var block=w.DistantSurface(t.x+x,t.z+z,4,out int y,out _,out _);
                Check(w.Get(t.x+x,y,t.z+z)==block,"Distant material "+t.Name);
            }
            if(!t.Capital) Check(w.Region(t.x,t.z)==t.RegionId,"Region");
        }
        var original=w.Towns[0];
        var p0=original.Arrival;
        var edits=new[]{new Change{index=Valley.Index(p0.x,p0.y,p0.z),block=Block.Ruby}};
        var moved=new Valley(edits,null,w.Seed,SkyLayout.Realms);
        Check(moved.Towns[0].Range(original.x,original.z)>300 && moved.Get(p0)==Block.Ruby,"Legacy construction protected");
        var copy=new Valley(edits,null,w.Seed,SkyLayout.Realms,w.TownCells());
        Check(copy.TownCells().SequenceEqual(w.TownCells()) && copy.Get(p0)==Block.Ruby,"Current town immovable");
        Check(copy.Get(w.Towns[1].Counter(0))==w.Get(w.Towns[1].Counter(0)),"Other town stable");
    }
    static void Export(Valley w,string dir,int id)
    {
        Directory.CreateDirectory(dir);
        var t=w.Towns[id];
        int dist=t.Capital?185:t.Hamlet?68:96;
        int n=dist*2+1;
        using var output=new BinaryWriter(File.Create(Path.Combine(dir,"town"+id+".bin")));
        output.Write(n);output.Write(t.floor);
        var bytes=new byte[118];
        for(int x=t.x-dist;x<=t.x+dist;x++) for(int z=t.z-dist;z<=t.z+dist;z++)
        {
            for(int y=0;y<118;y++)
            {
                bytes[y]=(byte)w.Get(x,y,z);
            }
            if(w.Wet(x,z)) for(int y=16;y>0 && bytes[y]==0;y--) bytes[y]=60;
            output.Write(bytes);
        }
        Console.WriteLine("Export "+t.Name+" "+n);
    }
    static void Main(string[] args)
    {
        int seed=args.Length>0?int.Parse(args[0]):32001;
        var w=new Valley(seed:seed,layout:SkyLayout.Realms);
        if(args.Length>1 && args[1]=="--roads") { RoadTests.Run(); return; }
        if(args.Length==3 && args[1]=="--scenes") { SceneExport.Write(w,args[2]); return; }
        if(args.Length>1 && args[1]=="--life")
        {
            LifeChecks.Run(w,true);
            for (int i=2;i<args.Length;i++)
                LifeChecks.Run(new Valley(seed:int.Parse(args[i]),layout:SkyLayout.Realms));
            LifeChecks.Summary();
            return;
        }
        Spacing(w);
        foreach(var t in w.Towns) Console.WriteLine($"{t.id} {t.Name} {t.x} {t.z}, {w.Model(t.id).Houses} houses");
        var coop=new Valley(seed:seed,settlements:false);
        foreach(var t in w.Towns)
            Check(coop.TownAt(t.x,t.z)==-1 && !coop.IsLocked(t.Counter(0)),"Legacy LAN terrain");
        var demo=new Valley(seed:1683533928,layout:SkyLayout.Realms);
        int[] expected={-2560,3584, -2560,-4608, 5120,-512, -512,-2048, 2048,2048, 3072,-3072,
            5120,-4608, 8192,6656, -1536,8192, -4096,8704, -8704,-3584, -512,-9728, 3072,-7168, 8704,4608, 1536,9216};
        foreach(var t in demo.Towns)
            Check(t.x==expected[2*t.id] && t.z==expected[2*t.id+1],"Positions in the illustrated atlas");
        ProtectionChecks.Run(demo);
        Geometry(w);
        var rng=new Random(9104);
        for(int i=1;i<256;i++)
        {
            var land=new Valley(seed:i==1?int.MinValue:i==2?int.MaxValue:rng.Next()*(i%2==0?1:-1),layout:SkyLayout.Realms);
            Spacing(land);
            if(i%51==0) Geometry(land);
        }
        Console.WriteLine($"PASS {checks} checks over 256 seeds. Min capitals {capitals:F1}, all new {min:F1}, from start {fromHome:F1}");
        if(args.Length<2) return;
        Directory.CreateDirectory(args[1]);
        File.WriteAllText(Path.Combine(args[1],"towns.json"),JsonSerializer.Serialize(w.Towns.Select(t=>new {
            t.Name,t.id,t.x,t.z,t.floor,buildings=w.Model(t.id).Houses,
            stalls=Enumerable.Range(0,t.Shops).Select(i=>new[]{t.Counter(i).x-t.x,t.Counter(i).z-t.z})})));
        foreach(int id in args.Length>2?args.Skip(2).Select(int.Parse):Enumerable.Range(0,15)) Export(w,args[1],id);
    }
}
