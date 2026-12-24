using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Valcraft;

static class Program
{
    static int checks;
    static void Check(bool success,string label)
    {
        checks++;
        if (!success) throw new Exception(label);
    }

    static void TextureChecks()
    {
        var atlas=Palette.Atlas();
        var pixels=atlas.GetPixels32();
        var detail=Palette.DetailAtlas(atlas).GetPixels32();
        for(int i=0;i<detail.Length;i++)
        {
            int x=i%256/2,y=i/256/2;
            int id=x/16+(y/16)*8;
            var a=pixels[y*128+x];
            var b=detail[i];
            Check(a.a==b.a,"alpha changed");
            if (id==11 || id==61)
                Check(a.a==255 && a.Equals(b),"ice must stay on the same opaque 16-pixel grid");
            if (id==9 || id==13 || id==16 || id>=33 && id<=36 || id>=49 && id<=51 || id==60 || id==62)
                Check(a.Equals(b),"light or cutout altered");
        }
        Check(Palette.Tile(Block.Soil,1)==10 && Palette.Tile(Block.Meadow,-1)==10 &&
            Palette.Tile(Block.Ice,1)==11 && Palette.Tile(Block.Polar,1)==61 && Palette.Tile(Block.Snow,1)==8,"atlas contract");
        foreach (var block in new[]{Block.Ice,Block.Polar})
        {
            int tile=Palette.Tile(block,1);
            Check(Palette.Tile(block,0)==tile && Palette.Tile(block,-1)==tile,"ice face mapping");
            int start=tile%8*16+tile/8*16*128;
            Color32 At(int x,int y) => pixels[start+y*128+x];
            var ramp=new HashSet<Color32>();
            for(int y=0;y<16;y++)
            for(int x=0;x<16;x++)
                ramp.Add(At(x,y));
            Check(ramp.Count==7,"ice ramp");
            Check(ramp.Any(c=>c.r>=220 && c.g>=240 && c.b==255),"ice glint");
            for(int k=1;k<15;k++)
                Check(At(k,15).g>At(k,0).g && At(0,k).g>At(15,k).g,"ice bevel");
        }
        for (int x=0;x<16;x++)
        for (int y=0;y<16;y++)
        {
            var c=pixels[32+x+(16+y)*128];
            Check(c.r>c.g && c.g>c.b,"earth must be brown");
        }
        foreach(Block b in Enum.GetValues<Block>())
            if (b!=Block.Air) Check(Palette.Icon(b).GetPixels32().Any(c=>c.a>0),"empty "+b);
    }

    static void TestDragonParts()
    {
        var g=new DragonGeometry();
        for(int i=0;i<3;i++)
            g.Box(new Vector3(3,4,7),2,4,6,0xc83063,i==1,i==2);
        Check(g.vertices.Count==72 && g.indices.Count==108 && g.mapping.Count==72,"Three dragon cubes");
        for (int i=0;i<g.vertices.Count;i++)
        {
            var v=g.vertices[i];
            Check(Math.Abs(v.x-3)==1 && Math.Abs(v.y-4)==2 && Math.Abs(v.z-7)==3,"Correct face position");
            var tint=g.colors[i];
            Check(tint.r==200 && tint.g==48 && tint.b==99 && tint.a==(i<24?0:i<48?128:255),"Shader surface types");
            Check(g.mapping[i].x==(i%4==1 || i%4==2?1:0) && g.mapping[i].y==(i%4<2?0:1),"Scale mapping");
        }
        for (int i=0;i<g.indices.Count;i+=3)
        {
            var v=g.vertices[g.indices[i]];
            var a=g.vertices[g.indices[i+1]]-v;
            var b=g.vertices[g.indices[i+2]]-v;
            var n=g.normals[g.indices[i]];
            var d=v-new Vector3(3,4,7);
            Check(n.x*d.x+n.y*d.y+n.z*d.z>0 && n.sqrMagnitude==1,"Outward unit normal");
            Check(n.x*(a.y*b.z-a.z*b.y)+n.y*(a.z*b.x-a.x*b.z)+n.z*(a.x*b.y-a.y*b.x)>0,"Triangle winding");
        }
    }

    static void Main()
    {
        TestDragonParts();
        TextureChecks();
        foreach (var layout in new[]{SkyLayout.Rescue,SkyLayout.Wide,SkyLayout.Realms})
        {
            var farWorld=new Valley(seed:1683533928,layout:layout);
            var mesh=new HorizonGeometry();
            for(int i=0;i<7;i++)
            {
                Vector3Int p=farWorld.Destination(i);
                mesh.Build(farWorld,new Vector2Int(p.x>>6,p.z>>6),4,new int[17]);
                Check(mesh.Vertices.Any(v=>v.y>=p.y && Math.Abs(p.x-v.x)<=8 && Math.Abs(p.z-v.z)<=8),"Landmark in horizon");
                Check(farWorld.Cached==0,"No distant sector allocation");
            }
            farWorld.EnableHavens();
            farWorld.RevealOrigins();
            var island=farWorld.Origins;
            mesh.Build(farWorld,new Vector2Int(island.x>>6,island.z>>6),4,new int[17]);
            Check(mesh.Vertices.Any(v=>v.y>=island.y && Math.Abs(island.x-v.x)<=8 && Math.Abs(island.z-v.z)<=8),
                "Origins appears on the horizon");
            Check(farWorld.Cached==0,"Origins leaves the distant sector cache empty");
        }
        var world=new Valley(seed:1683533928);
        var origin=new Vector3(-1,133,63);
        var near=new Dictionary<Vector2Int,Mesh>();
        var render=new HorizonRenderer(new Transform(),near);
        int pages=world.Cached, changes=world.Changes().Length;
        render.Tick(world,origin,false);
        Check(render.Count==0 && render.Pending==0,"classic");
        render.Distance=1024;
        render.Tick(world,origin,false);
        Check(render.Count>=1 && render.Count<=12 && render.Pending>0,"bounded work");
        render.Tick(world,origin,true);
        Check(render.Count==1009 && render.Pending==0,"filled disc");
        Check(Mesh.Water>0 && Mesh.Sky>0 && Mesh.Total>100000,"actual terrain, sea and sky");
        Check(world.Cached==pages && world.Changes().Length==changes,"no cache churn or edit");
        Console.WriteLine($"PASS horizon {render.Count} tiles, {Mesh.Total} uploaded vertices, voxel cache {pages} -> {world.Cached}");
        for (int x=-64;x<=-1;x+=63)
        for (int z=0;z<=63;z+=63)
        for (int degree=0;degree<360;degree++)
        {
            double a=degree*Math.PI/180;
            foreach (int d in new[]{224,255,384,512,766,900,1024})
                Check(render.Covers(x+(int)(d*Math.Cos(a)),z+(int)(d*Math.Sin(a))),"missing coverage");
        }
        long uploaded=Mesh.Uploads;
        render.Tick(world,origin,false);
        Check(uploaded==Mesh.Uploads,"stable frame");
        for (int i=0;i<16;i++)
        {
            var key=new Vector2Int((i&3)-4,i>>2);
            near.Add(key,new Mesh());
            render.Changed(key);
            render.Tick(world,origin,false);
            Check(!render.Covers(key.x*16,key.y*16),"overlap with near terrain");
            Check(render.Covers(-65,2),"neighbour should be visible");
        }
        for (int i=0;i<16;i++)
        {
            var key=new Vector2Int((i&3)-4,i>>2);
            near.Remove(key);
            render.Changed(key);
        }
        render.Tick(world,origin,false);
        Check(render.Covers(-1,63) && world.Cached==pages,"unmask and no allocation of pages");
        var tower=new Vector3Int(440,156,74);
        world.Set(tower,Block.Parquet);
        Check(world.Get(tower)==Block.Parquet,"placed edit");
        render.Edited(tower.x,tower.z);
        render.Edited(tower.x,tower.z);
        Check(render.Pending==1,"merged edits");
        render.Tick(world,origin,false);
        Check(Mesh.Edits>0,"distant edited roof");
        render.Tick(world,new Vector3(68,52,-1),true);
        Check(render.Covers(1092,-1) && render.Count==1009 && render.Pending==0,"in flight");
        render.Distance=512;
        render.Tick(world,origin,true);
        Check(render.Covers(-513,63) && !render.Covers(800,63) && render.Count==317,"512");
        render.Distance=256;
        render.Tick(world,origin,true);
        Check(render.Covers(-257,63) && render.Count==113,"256");
        foreach (int x in new[]{-32768,32767})
        foreach (int z in new[]{-32768,32767})
        {
            render.Tick(world,new Vector3(x,111,z),true);
            Check(render.Covers(x,z) && !render.Covers(x<0?x-1:x+1,z),"world limit");
        }
        render.Reset();
        Check(render.Count==0 && render.Pending==0,"world swap");
        render.Tick(new Valley(seed:7154),origin,true);
        Check(render.Covers(-12,10),"second world");
        render.Distance=128;
        render.Tick(world,origin,false);
        Check(render.Count==0 && render.Pending==0,"return to classic");
        render.Dispose();
        Console.WriteLine($"PASS {checks} horizon and atlas checks (CPU, simulated noise and renderer)");
    }
}
