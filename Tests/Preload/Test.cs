using System;
using UnityEngine;
using Valcraft;
using System.Threading;
using System.Diagnostics;
using System.Linq;

namespace Valcraft
{
    internal sealed partial class TerrainGeometry
    {
        internal void Same(TerrainGeometry b)
        {
            if(!vertices.SequenceEqual(b.vertices) || !colors.SequenceEqual(b.colors) ||
                !indices.SequenceEqual(b.indices) || !normals.SequenceEqual(b.normals) ||
                !uv.SequenceEqual(b.uv) || !lighting.SequenceEqual(b.lighting) ||
                !waterVertices.SequenceEqual(b.waterVertices) || !waterIndices.SequenceEqual(b.waterIndices))
                throw new Exception("Worker data differs from live world");
        }
    }
    public sealed partial class ChunkMesh
    {
        internal Vector2Int NextRunning=>running.First();
        internal int VertexCount(Vector2Int key)=>active[key].vertexCount;
        internal int DetailVertices=>active.Values.Sum(m=>m.vertexCount);
        internal void AssertCoverage()
        {
            foreach(var pair in transitions)
            {
                var k=pair.Key;
                if(!active.ContainsKey(k) || !horizon.Covers(k.x*16,k.y*16))
                    throw new Exception("Transition without both meshes at "+k.x+", "+k.y);
            }
            if(active.Count>MaximumSectors) throw new Exception("Unbounded pool");
        }
    }
}

class Program
{
    static int checks;
    static void Check(bool ok,string s) {checks++;if(!ok) throw new Exception(s);}
    static void Settle(ChunkMesh t,Vector3 at)
    {
        var time=Stopwatch.StartNew();
        do {
            t.Stream(at);
            Check(time.Elapsed.TotalSeconds<160,"Queue stalled");
            Thread.Sleep(1);
        }while(!t.Ready || t.HorizonPending>0 || t.TransitionCount>0);
        t.AssertCoverage();
    }

    static void Replicas()
    {
        foreach(bool solo in new[]{true,false})
        {
            var land=new Valley(seed:-4455,layout:SkyLayout.Realms,settlements:solo);
            land.EnableHavens();
            land.RevealOrigins();
            var replica=new Valley.StreamSeed(land).Open();
            Check(land.Noirecime==replica.Noirecime && land.Origins==replica.Origins,"realm placement");
            var a=new TerrainGeometry();
            var b=new TerrainGeometry();
            foreach(var p in new[]{land.Noirecime,land.MineEntrance,land.Peaks[0],land.Towns[1].Arrival,
                land.Origins,land.Destination(1),new Vector3Int(-8917,100,-3691)})
            {
                var key=new Vector2Int(p.x>>4,p.z>>4);
                a.Build(land,key);
                b.Build(replica,key);
                a.Same(b);
            }
        }
        Console.WriteLine("PASS replica vertices, normals, lighting, UVs, colors and water, solo and LAN");
    }

    static void Flight(Valley land,ChunkMesh t,Vector3 start,int fps)
    {
        const int seconds=30;
        int worst=1000,reverse=-1,frames=fps*seconds,peak=0,blends=0;
        var clock=Stopwatch.StartNew();
        var at=start;
        for(int i=1;i<=frames;i++)
        {
            at=start+Vector3.right*(21f*i/fps);
            t.Stream(at);
            t.AssertCoverage();
            int d=0;
            while(d<672 && t.Loaded((int)Math.Floor(at.x)+d,(int)Math.Floor(at.z))) d+=16;
            worst=Math.Min(d,worst);
            Check(d>=448,"flight detail interrupted at "+d);
            peak=Math.Max(peak,t.PendingCount);
            blends=Math.Max(blends,t.TransitionCount);
            if(i%30==0)
            {
                for(int x=-384;x<=384;x+=16)
                for(int z=-384;z<=384;z+=16)
                    Check(t.Loaded((int)Math.Floor(at.x)+x,(int)Math.Floor(at.z)+z),"missing sector");
            }
            // Real-time demand. Do not feed a 30-second path in a single CPU burst.
            int wait=(int)(1000.0*i/fps-clock.Elapsed.TotalMilliseconds);
            if(wait>0) Thread.Sleep(wait);
        }
        Check(t.Ahead.x==6 && t.Ahead.y==0 && blends>0,"east lead and gradual handoff");
        Check(land.Changes().Length==0,"camera never edits the ground");
        Console.WriteLine($"PASS 630 blocks at 21 m/s, {fps} updates/s. First missing sample >= {worst} blocks, peak queue {peak}, peak transitions {blends}.");
        for(int i=0;i<32;i++)
        {
            at-=Vector3.right*1.1f;
            t.Stream(at);
            t.AssertCoverage();
            Check(t.Loaded((int)at.x-400,(int)at.z),"rear guard missing on U-turn");
        }
        reverse=t.Ahead.x;
        Check(reverse<0,"lead reversed");
        Settle(t,at);
        Check(t.Loaded((int)at.x-600,(int)at.z),"new leading edge");
        Console.WriteLine($"PASS U-turn. {t.Visible} detailed sectors and {t.HorizonCount} horizon tiles.");
    }

    static void Main(string[] args)
    {
        TestThread.main=Environment.CurrentManagedThreadId;
        Check(ChunkMesh.RadiusFor(3,1024,0)==32 && ChunkMesh.RadiusFor(2,512,0)==18 &&
            ChunkMesh.RadiusFor(1,256,0)==12 && ChunkMesh.RadiusFor(0,128,0)==8,"profiles");
        Check(ChunkMesh.RadiusFor(3,128,2)==8 && ChunkMesh.RadiusFor(3,1024,1)==14 &&
            ChunkMesh.RadiusFor(1,256,2)==16,"view caps");
        Replicas();
        var land=new Valley(seed:1683533928,layout:SkyLayout.Realms);
        var t=new ChunkMesh(land,new Transform(),new Material(null),new Material(null));
        t.SetViewDistance(1024);
        t.SetRadius(32);
        var at=land.Spawn+Vector3.up*160;
        var timer=Stopwatch.StartNew();
        Settle(t,at);
        Check(t.Visible==4225 && t.CompletedInBackground>=4190 && t.HorizonCount==1009 && t.LandingProgress==1,"preload");
        for(int x=-512;x<=512;x+=16)
        for(int z=-512;z<=512;z+=16)
        {
            int u=(int)at.x+x,v=(int)at.z+z;
            Check(t.Loaded(u,v) && !t.Distant(u,v),"gap/overlap after settlement");
        }
        int prior=t.TotalBakes;
        t.Stream(at);
        Check(t.TotalBakes==prior && t.PendingCount==0,"no rebuild on idle frame");
        Console.WriteLine($"PASS {t.Visible} detail, {t.CompletedInBackground} async sectors. {t.DetailVertices} near vertices. CPU test warmup {timer.Elapsed.TotalSeconds:F2}s.");
        if(args.Contains("--flight")) Flight(land,t,at,60);
        at=land.Court(0,-69);
        t.Stream(at);
        Check(t.Loaded((int)Math.Floor(at.x),(int)Math.Floor(at.z)) && t.InFlight>0,"teleport to Noirecime");
        Check(!t.Loaded(land.StartCell.x,land.StartCell.y) && t.Ahead.sqrMagnitude==0,"no stale territory");
        Check(t.LandingProgress<1,"new landing starts separately");
        var other=new Valley(seed:42,layout:SkyLayout.Wide);
        t.SetRadius(12);t.SetViewDistance(256);
        t.Load(other);
        var point=other.Spawn;
        Check(t.InFlight>0,"pending on new map");
        var k=t.NextRunning;
        var change=new Vector3Int(k.x*16+3,151,k.y*16+3);
        other.Set(change,Block.Brick);
        Check(other.Get(change)==Block.Brick,"setup live edit");
        t.Refresh(change);
        Settle(t,point);
        int edited=t.VertexCount(k);
        t.Refresh(change);
        Check(t.VertexCount(k)==edited,"late generation did not erase pending edit");
        other.Set(change,Block.Air);
        t.Refresh(change);
        Check(t.VertexCount(k)<edited,"live removal");
        var old=t.TotalBakes;
        t.Stream(point+Vector3.right*16);
        t.Stream(point);
        Settle(t,point);
        Check(t.TotalBakes-old<110,"boundary hysteresis");
        t.SetRadius(8);t.SetViewDistance(128);t.Stream(point,true);
        Check(t.Visible==289 && t.HorizonCount==0 && t.TransitionCount==0 && t.PendingCount==0,"classic");
        t.SetRadius(12);t.SetViewDistance(256);
        var edge=new Vector3(-32767,149,32766);
        Settle(t,edge);
        Check(t.Visible==169 && t.LandingProgress==1 && t.Loaded(-32768,32767),"clipped west and north edges");
        Check(!t.Loaded(-32769,32767) && !t.Loaded(-32768,32768),"no out-of-map data");
        t.ReleaseHorizon();
        Console.WriteLine($"PASS {checks} checks including edited neighbour, teleport, world switch, release.");
    }
}
