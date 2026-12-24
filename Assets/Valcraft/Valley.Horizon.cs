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
            h=Relief(x,z,out var shape);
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
            if (h<Sea+2 || h>75) return cap;
            int seed=Detail(x,z,17), region=Region(x,z);
            float grove=N(x,z,.023f,94);
            // Approximate a copse at the footprint of this sample, using the local forest field.
            int density=region==3?62:region==0 || region==1?10:
                grove>.145f?73:grove>.065f?22:grove>-.06f?4:1;
            if ((shape==Landscape.Plain || shape==Landscape.ValleyFloor) && region!=3 && grove<.145f)
                density=Min(density,2);
            if (seed%1000>=density*(step==4?10:12) || Protected(x,z)) return cap;
            if (region==0) canopy=Block.Cactus;
            else if (region==1) return cap;
            else if (region==2) canopy=Block.Snow;
            else if (region==3) canopy=Block.GlowCap;
            else if (region==4) canopy=Block.Pine;
            else if (h<=64) canopy=seed%7==0 || N(x,z,.037f,95)>.18f ? Block.Blossom : Block.Pine;
            if (canopy!=Block.Air) rise=region==0 ? 3 : 6+seed%4+(grove>.145f?3:0);
            return cap;
        }
    }
}
