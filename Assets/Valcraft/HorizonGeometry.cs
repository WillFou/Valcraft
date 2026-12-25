using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Valcraft.Valley;

namespace Valcraft
{
    // One 64 x 64 render tile. Each 16 x 16 part can yield to a finished voxel mesh independently.
    // All coordinates are on the global lattice, including on the negative side of an axis.
    internal sealed class HorizonGeometry
    {
        internal const int Width=64, Parts=16;
        internal readonly List<Vector3> Vertices=new(8192);
        internal readonly List<Color32> Colors=new(8192);
        internal readonly List<int> Triangles=new(12288);
        readonly float[] heights=new float[16];
        readonly int[] tops=new int[256];
        readonly Block[] materials=new Block[256];
        static readonly Color32 Water=new(48,154,181,255);
        static readonly Color32 Cliff=new(105,117,131,255);
        static readonly Color32 Soil=new(124,96,72,255);

        internal void Clear() { Vertices.Clear(); Colors.Clear(); Triangles.Clear(); }
        static Color32 Tone(Color32 c,int gain) =>
            new((byte)(c.r*gain/100),(byte)(c.g*gain/100),(byte)(c.b*gain/100),255);

        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color32 tint)
        {
            Vertices.Add(a); Vertices.Add(b); Vertices.Add(c); Vertices.Add(d);
            Colors.Add(tint); Colors.Add(tint); Colors.Add(tint); Colors.Add(tint);
        }

        void Top(float x,float z,float y,float width,Color32 color) =>
            Quad(new(x,y,z),new(x,y,z+width),new(x+width,y,z+width),new(x+width,y,z),color);

        void Wall(float x,float z,float dx,float dz,float lo,float hi,Color32 color)
        {
            if (lo>=hi) return;
            Quad(new(x,lo,z),new(x,hi,z),new(x+dx,hi,z+dz),new(x+dx,lo,z+dz),color);
        }

        void Box(float x,float z,float width,float lo,float hi,Color32 cap,Color32 side,bool bottom=false)
        {
            Top(x,z,hi,width,cap);
            Color32 dark=Tone(side,73), light=Tone(side,88);
            Wall(x,z,width,0,lo,hi,dark);
            Wall(x,z,0,width,lo,hi,light);
            Wall(x+width,z,0,width,lo,hi,dark);
            Wall(x,z+width,width,0,lo,hi,light);
            if (bottom) Top(x,z,lo,width,Tone(side,54));
        }

        internal void Build(Valley world,Vector2Int key,int step,int[] offsets)
        {
            Clear();
            for (int i=0;i<Parts;i++)
            {
                int left=key.x*Width+(i&3)*Chunk, back=key.y*Width+(i>>2)*Chunk;
                offsets[i]=Vertices.Count;
                Land(world,left,back,step);
                Islands(world,left,back);
                Buildings(world,left,back,step);
            }
            offsets[Parts]=Vertices.Count;
        }

        void Land(Valley world,int left,int back,int step)
        {
            int n=Chunk/step;
            for (int a=0;a<n;a++)
            for (int b=0;b<n;b++)
            {
                int x=left+a*step,z=back+b*step, midX=x+step/2, midZ=z+step/2;
                Block cap=world.DistantSurface(midX,midZ,step,out int h,out _,out _);
                bool wet=h<Sea-1;
                float y=wet ? Sea-.12f : h+1;
                int index=a*n+b;
                heights[index]=y;
                Color32 color=wet ? Water : Tone(Palette.BreakTint(cap),94+Hash(midX,midZ)%7);
                Top(x,z,y,step,color);
                Color32 side=cap==Block.Meadow ? Soil : color;
                // Interior steps share one wall. At each sector edge drop a skirt for independent
                // detail levels, including the frame in which the neighbouring sector is replaced.
                float west=a==0 ? 0 : heights[index-n], south=b==0 ? 0 : heights[index-1];
                Wall(x,z,0,step,Min(west,y),Max(west,y),Tone(side,84));
                Wall(x,z,step,0,Min(south,y),Max(south,y),Tone(side,73));
                if (a==n-1) Wall(x+step,z,0,step,0,y,Tone(side,79));
                if (b==n-1) Wall(x,z+step,step,0,0,y,Tone(side,87));
            }
            for(int x=left;x<left+Chunk;x++)
            for(int z=back;z<back+Chunk;z++)
            {
                var canopy=world.DistantCrown(x,z,out int h,out int top);
                if(canopy==Block.Air) continue;
                float ground=heights[(x-left)/step*n+(z-back)/step];
                if(top<=ground) continue;
                float width=canopy==Block.Cactus || canopy==Block.Sunstone?1:4;
                var leaves=Tone(Palette.BreakTint(canopy),88+Hash(z,x)%13);
                float low=Max(ground,top-(width==1?3:4));
                if(low>ground) Box(x,z,1,ground,low,Soil,Soil);
                Box(Clamp(x+.5f-width/2,MinCoord,Limit-width),Clamp(z+.5f-width/2,MinCoord,Limit-width),
                    width,low,top,leaves,leaves,true);
            }
        }

        void Islands(Valley world,int left,int back)
        {
            for (int x=left;x<left+Chunk;x+=4)
            for (int z=back;z<back+Chunk;z+=4)
            {
                if (!world.SkyBounds(x+2,z+2,out int isle,out int lo,out int hi,out Block cap)) continue;
                Box(x,z,4,lo,hi+1,Palette.BreakTint(cap),Cliff,true);
                if (isle==Valley.NoirecimeId)
                {
                    int h=Valley.BlackrockSilhouette(x+2-world.Noirecime.x,z+2-world.Noirecime.z);
                    if (h>0) Box(x,z,4,hi+1,hi+h,Palette.BreakTint(Block.Amethyst),Cliff,true);
                    continue;
                }
                if (isle<0) continue;
                var point=world.Peak(isle);
                int a=Abs(x+2-point.x),b=Abs(z+2-point.z);
                if (isle==6 && Abs(a-19)<3 && Abs(b-19)<3)
                    Box(x,z,4,hi+1,hi+18,Palette.BreakTint(Block.Sunstone),Palette.BreakTint(Block.Brick));
                else if (a*a+b*b>180 && Hash(x,z)%5==0)
                    Box(x,z,4,hi+1,hi+8,Palette.BreakTint(Valley.IslandGem(isle)),Palette.BreakTint(Valley.IslandGem(isle)),true);
            }
            // Grid centres are at least 24 blocks from a tile boundary and their radius is at most 14.
            if (world.GridIsland(IslandTile(left),IslandTile(back),out var p,out int radius))
                Island(world,left,back,p,radius,-1);
            for (int i=0;i<world.SkyCount;i++)
                Island(world,left,back,world.SkyCenter(i),i==0?9:8,i);
        }

        void Island(Valley world,int left,int back,Vector3Int p,int radius,int special)
        {
            if (p.x+radius<left || p.x-radius>=left+Chunk || p.z+radius<back || p.z-radius>=back+Chunk) return;
            for (int x=left;x<left+Chunk;x+=2)
            for (int z=back;z<back+Chunk;z+=2)
            {
                int y=p.y;
                if (!world.IslandBounds(x+1,z+1,p.x,p.z,ref y,radius,special,out int bottom,out _)) continue;
                Box(x,z,2,bottom,y+1,Palette.BreakTint(Block.Meadow),Cliff,true);
            }
        }

        // Represent the visible upper storeys of edited columns without creating a voxel page.
        void Buildings(Valley world,int left,int back,int step)
        {
            var edits=world.DistantEdits(left,back);
            if (edits==null) return;
            System.Array.Clear(tops,0,tops.Length);
            foreach (var e in edits)
            {
                int col=e.Key/Height, y=e.Key%Height;
                if (e.Value==Block.Air || y<=tops[col]) continue;
                tops[col]=y;
                materials[col]=e.Value;
            }
            int n=Chunk/step;
            for (int col=0;col<tops.Length;col++)
            {
                int y=tops[col];
                if (y==0) continue;
                int a=col/Chunk,b=col%Chunk;
                float ground=heights[a/step*n+b/step];
                if (y+1<=ground) continue;
                int bottom=y;
                while (bottom>1 && edits.TryGetValue(col*Height+bottom-1,out var lower) && lower!=Block.Air) bottom--;
                Color32 c=Palette.BreakTint(materials[col]);
                Box(left+a,back+b,1,Max(ground,bottom),y+1,c,c,true);
            }
        }

        // The high side of a step may also be the last full-detail voxel column.
        internal void Edge(Valley world,Vector2Int sector,int dx,int dz,byte[] edge=null)
        {
            int x=sector.x*Chunk+(dx>0?Chunk-1:0),z=sector.y*Chunk+(dz>0?Chunk-1:0);
            for (int i=0;i<Chunk;i++)
            {
                int h=edge==null?world.GroundEdge(x,z):edge[(dx<0?0:dx>0?16:dz<0?32:48)+i];
                Wall(x+(dx>0?1:0),z+(dz>0?1:0),Abs(dz),Abs(dx),0,h<Sea-1?Sea-.12f:h+1,h<Sea-1?Water:Cliff);
                x+=Abs(dz); z+=Abs(dx);
            }
        }

        internal void Indices(int[] offsets,int hidden)
        {
            Triangles.Clear();
            for (int i=0;i<Parts;i++)
                if ((hidden & (1<<i))==0) AppendIndices(offsets[i],offsets[i+1]);
        }
        internal void AppendIndices(int first,int end)
        {
            for (int v=first;v<end;v+=4)
            {
                Triangles.Add(v); Triangles.Add(v+1); Triangles.Add(v+2);
                Triangles.Add(v); Triangles.Add(v+2); Triangles.Add(v+3);
            }
        }
    }
}
