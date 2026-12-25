using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Valcraft
{
    public sealed partial class Valley
    {
        Block GroundCap(int x,int z,int h)
        {
            int town=TownAt(x,z);
            if (town>=0 && NearTown(x,z,4)) return TownGround(Towns[town],x,z,h);
            Block cap=SurfaceBlock(x,z,h,h<Sea+2?Block.Sand:h<52?Block.Meadow:h<76?Block.Shale:Block.Snow);
            if (h>=Sea-2 && h<=Sea+2 && N(x,z,.021f,93)>-.18f) cap=Block.Sand;
            return cap;
        }

        // Pure sampling. Do not call Page, Get or Top here, even for an island or a changed sector.
        internal int SkyCount => sky.Length;
        internal Vector3Int SkyCenter(int i) => sky[i];
        internal static int IslandTile(int coord) => Tile(coord,112);
        internal Dictionary<int,Block> DistantEdits(int x,int z) =>
            modified.TryGetValue(Id(x,z),out var changes) ? changes : null;

        internal int GroundEdge(int x,int z) => pages.TryGetValue(Id(x,z),out var page)
            ? page.ground[Column(x,z)] : Relief(x,z);

        internal Block DistantSurface(int x,int z,int step,out int h,out Block canopy,out int rise)
        {
            h=Relief(x,z);
            Block cap=GroundCap(x,z,h);
            rise=0;
            canopy=Block.Air;
            int id=TownAt(x,z);
            if (id>=0 && NearTown(x,z,0)) return Model(id).Surface(x,z,ref h,cap);
            if (RoadSurface(x,z,out var lane,out int at,out _) && h<=lane.Level(this,at)+6)
            {
                bool bridge=h<Sea-1;
                h=lane.Level(this,at);
                return bridge?Block.Parquet:Block.Pavers;
            }
            return cap;
        }

        // Test actual trunk coordinates, not a second random forest at cell
        // centres. The view proxy needs only the species and crown height.
        internal Block DistantCrown(int x,int z,out int baseY,out int top)
        {
            top=0;
            if(!VegetationSite(x,z,out int seed,out int region,out baseY,out float grove,out bool starter))
                return Block.Air;
            int h=baseY;
            if(starter || region<0)
            {
                if(h<Sea+2 || h>64) return Block.Air;
                top=h+7+seed%4+(grove>.145f?3:0);
                return seed%7==0 || N(x,z,.037f,95)>.18f ? Block.Blossom : Block.Pine;
            }
            if(h<Sea || region==1 && h>76) return Block.Air;
            if(region<=1)
            {
                if(seed%3!=0) return Block.Air;
                top=h+4;
                return region==0?Block.Cactus:Block.Sunstone;
            }
            if(region==2)
            {
                if(seed%2!=0) return Block.Air;
                top=h+10+(seed/3)%5;
                return Block.Snow;
            }
            bool tall=region==3 && MoonGrove(x,z);
            top=h+6+seed%4+(tall?6+seed%4:0);
            if(region==4) return Block.Pine;
            top++;
            return tall || seed%2==0?Block.GlowCap:Block.Blossom;
        }
    }
}
