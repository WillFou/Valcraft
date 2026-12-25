using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Valcraft
{
    public sealed partial class Valley
    {
        public const int Across=Size/Chunk;
        // Low slots retain their saved addresses. Bit 41 selects the second 160-cell layer.
        // Bit 40 stays invalid so an old out-of-bounds index cannot become a sky edit.
        internal const long UpperLayer=1L<<41;
        internal static long Index(int x,int y,int z) =>
            ((long)Id(x,z)<<16) | (uint)(Slot(x,z)+y%Layer) | (y>=Layer ? UpperLayer : 0L);
        internal static bool Decode(long key,out Vector3Int p)
        {
            p=default;
            bool upper=(key&UpperLayer)!=0;
            key &= ~UpperLayer;
            if (key<0 || (key>>16)>=Across*Across) return false;
            int id=(int)(key>>16), slot=(int)(key&65535);
            if (slot>=Chunk*Chunk*Layer || (!upper && slot%Layer==0)) return false;
            int column=slot/Layer;
            p=new Vector3Int(MinCoord+(id/Across)*Chunk+column/Chunk,slot%Layer+(upper?Layer:0),
                MinCoord+(id%Across)*Chunk+column%Chunk);
            return true;
        }

        internal static int Id(int x,int z) => ((x-MinCoord)>>4)*Across+((z-MinCoord)>>4);
        static int Column(int x,int z) => (x&15)*Chunk+(z&15);
        static int Slot(int x,int z) => Column(x,z)*Layer;
        readonly Dictionary<int,Sector> pages=new(CacheLimit);
        readonly Queue<int> order=new();
        readonly Dictionary<int,Dictionary<int,Block>> modified=new();
        public int Cached => order.Count;
        public const int CacheLimit=1152;
        int pageLimit=CacheLimit;

        void Remember(Vector3Int p,long key,Block b)
        {
            edits[key]=b;
            int id=Id(p.x,p.z), slot=Column(p.x,p.z)*Height+p.y;
            if (!modified.TryGetValue(id,out var changes)) modified[id]=changes=new();
            changes[slot]=b;
            if (pages.TryGetValue(id,out var cached)) cached.Put(Slot(p.x,p.z),p.y,b);
        }

        Sector Page(int x,int z)
        {
            int id=Id(x,z);
            if (pages.TryGetValue(id,out var page)) return page;
            if (order.Count==pageLimit)
            {
                int old=order.Dequeue();
                page=pages[old];
                pages.Remove(old);
                Array.Clear(page.blocks,0,page.blocks.Length);
                page.ResetSky();
            }
            else page=new Sector();
            modified.TryGetValue(id,out var changes);
            page.Generate(this,x&~15,z&~15,changes);
            order.Enqueue(id);
            return pages[id]=page;
        }

        public int Top(int x,int z)
        {
            if (!Inside(x,0,z)) return -1;
            var sector=Page(x,z);
            int i=Column(x,z);
            return sector.skyTop[i]==0 ? sector.tops[i] : sector.skyTop[i];
        }
        public bool SkySpan(int x,int z,out int bottom,out int top)
        {
            bottom=Height; top=0;
            if (!Inside(x,0,z)) return false;
            var sector=Page(x,z);
            int i=Column(x,z);
            bottom=sector.skyBottom[i]; top=sector.skyTop[i];
            return top>=Layer;
        }
        public int GroundTop(int x,int z) => !Inside(x,0,z) ? -1 :
            Page(x,z).tops[Column(x,z)];
        public int LowestAir(int x,int z) => !Inside(x,0,z)?0:Page(x,z).lowestAir[Column(x,z)];
        public bool Wet(int x,int z) => Inside(x,0,z) && Page(x,z).ground[Column(x,z)]<Sea-1;
        public bool Untouched(int cx,int cz)
        {
            for (int x=(cx-1)*Chunk;x<=(cx+1)*Chunk;x+=Chunk)
            for (int z=(cz-1)*Chunk;z<=(cz+1)*Chunk;z+=Chunk)
                if (!Inside(x,0,z) || modified.ContainsKey(Id(x,z))) return false;
            return true;
        }

        // A common decision for the distant crown and the actual voxel tree.
        // Keep the original thresholds, starter trees and order of tests.
        bool VegetationSite(int x,int z,out int seed,out int biome,out int h,out float grove,out bool starter)
        {
            biome=-1; h=0; grove=0;
            seed=Detail(x,z,17);
            starter=x==StartCell.x+8 && z==StartCell.y;
            int gx=x-StarterWood.x,gz=z-StarterWood.y;
            bool thicket=Abs(gx)<=9 && Abs(gz)<=9 && (gx+9)%6==0 && (gz+9)%6==0;
            if (!starter && !thicket && seed%1000>=84) return false;
            if (Protected(x,z)) return false;
            biome=Region(x,z);
            grove=N(x,z,.023f,94);
            bool wood=Abs(gx)<16 && Abs(gz)<16 && gx*gx+gz*gz<16*16;
            int density=wood?84:biome==3?62:biome==0||biome==1?10:
                grove>.145f?73:grove>.065f?22:grove>-.06f?4:1;
            if (!starter && !thicket && seed%1000>=density) return false;
            h=Relief(x,z,out var shape);
            // In open country the trees form copses, leaving broad clearings.
            if (!starter && !wood && (shape==Landscape.Plain || shape==Landscape.ValleyFloor) &&
                biome!=3 && grove<.145f && seed%1000>=2) return false;
            if (!SurfaceIntact(x,z,h)) return false;
            return true;
        }

        sealed partial class Sector
        {
            public readonly Block[] blocks=new Block[Chunk*Chunk*Layer];
            // Air above the valley needs no voxel array. Allocate the upper half only
            // when an island or a player block actually occupies this sector.
            Block[] upper;
            public readonly ushort[] skyBottom=new ushort[Chunk*Chunk], skyTop=new ushort[Chunk*Chunk];
            public void ResetSky() { upper=null; }
            public Block Read(int slot,int y) => y<Layer ? blocks[slot+y] :
                upper==null ? Block.Air : upper[slot+y-Layer];
            public void Put(int slot,int y,Block b)
            {
                if (y<Layer) blocks[slot+y]=b;
                else if (upper!=null || b!=Block.Air)
                    (upper ??= new Block[Chunk*Chunk*Layer])[slot+y-Layer]=b;
            }
            public void ScanSky(int index)
            {
                int bottom=Height,top=0;
                if (upper!=null)
                {
                    int offset=index*Layer;
                    for (int j=0;j<Layer;j++) if (upper[offset+j]!=Block.Air)
                    { bottom=Layer+j; break; }
                    for (int j=Layer-1;j>=0;j--) if (upper[offset+j]!=Block.Air)
                    { top=Layer+j; break; }
                }
                skyBottom[index]=(ushort)bottom;
                skyTop[index]=(ushort)top;
            }
            public readonly byte[] tops=new byte[Chunk*Chunk];
            public readonly byte[] lowestAir=new byte[Chunk*Chunk];
            public readonly byte[] ground=new byte[Chunk*Chunk];
            public void UpdateTop(int x,int z)
            {
                ScanSky(Column(x,z));
                int start=Slot(x,z), y=Layer-1;
                while (y>0 && blocks[start+y]==Block.Air) y--;
                tops[Column(x,z)]=(byte)y;
                int first=1;
                while (first<Layer && blocks[start+first]!=Block.Air && blocks[start+first]!=Block.Ladder &&
                    blocks[start+first]!=Block.Fence && blocks[start+first]!=Block.Gate &&
                    blocks[start+first]!=Block.OpenGate && !Furnishing(blocks[start+first])) first++;
                lowestAir[Column(x,z)]=(byte)first;
            }
            public void Generate(Valley world,int left,int bottom,Dictionary<int,Block> changes)
            {
                // All columns use the same generator, including the former central valley.
                for (int x=left;x<left+Chunk;x++)
                for (int z=bottom;z<bottom+Chunk;z++)
                {
                    int h=world.Relief(x,z), start=Slot(x,z);
                    ground[Column(x,z)]=(byte)h;
                    Block cap=world.GroundCap(x,z,h);
                    world.GenerateColumn(x,z,h,cap,blocks,start);
                }
                // Neighboring trunks are evaluated with identical inputs across sector borders.
                for (int x=left-2;x<left+Chunk+2;x++)
                for (int z=bottom-2;z<bottom+Chunk+2;z++)
                {
                    // Do not introduce a new branch or coral into a 0.36 border column.
                    if (!Inside(x,0,z) || (OriginalLand(left,bottom) && !OriginalLand(x,z))) continue;
                    if(!world.VegetationSite(x,z,out int seed,out int biome,out int h,out float grove,out bool starter))
                        continue;
                    if (biome>=0 && !starter) { Plant(world,biome,x,h,z,left,bottom,seed); continue; }
                    if (h<Sea+2 || h>64) continue;
                    int tip=h+5+seed%4+(grove>.145f?3:0);
                    for (int a=Max(left,x-2);a<=Min(left+15,x+2);a++)
                    for (int b=Max(bottom,z-2);b<=Min(bottom+15,z+2);b++)
                    {
                        if (world.Protected(a,b)) continue;
                        int d=(a-x)*(a-x)+(b-z)*(b-z);
                        if (d>5) continue;
                        int start=Slot(a,b);
                        for (int y=d==0?h+1:tip-3;y<=tip+1;y++)
                        {
                            if (blocks[start+y]!=Block.Air) continue;
                            if (d==0 && y<tip) blocks[start+y]=Block.Cedar;
                            else if (d<=(y==tip+1?1:y==tip?2:5)) blocks[start+y]=(seed%7==0 || world.N(x,z,.037f,95)>.18f)?Block.Blossom:Block.Pine;
                        }
                    }
                }
                if(world.settlementsEnabled && (RoadZone(left+8,bottom+8,11) || (left&511)==16))
                    for(int x=left;x<left+Chunk;x++)
                    for(int z=bottom;z<bottom+Chunk;z++)
                        world.StampWay(x,z,ground[Column(x,z)],blocks,Slot(x,z));
                world.FillSky(this,left,bottom);
                if (changes!=null)
                    foreach (var e in changes) Put(e.Key/Height*Layer,e.Key%Height,e.Value);
                for (int x=left;x<left+Chunk;x++)
                for (int z=bottom;z<bottom+Chunk;z++) UpdateTop(x,z);
            }
        }
    }
}
