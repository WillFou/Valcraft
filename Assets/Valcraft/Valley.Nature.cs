using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Valcraft
{
    public sealed partial class Valley
    {
        public const int HabitatLimit=3;
        public const int HabitatAttemptLimit=96;

        // Only called by CreateSlot, after regional caches and expeditions.
        // Additions are ordinary saved edits, not changes to the natural sector generator.
        public Vector3Int[] AddNatureHabitats()
        {
            var sites=new List<Vector3Int>();
            for (int region=0;region<Centers.Length;region++)
            {
                int built=0;
                var center=Centers[region];
                for (int attempt=0;attempt<HabitatAttemptLimit && built<HabitatLimit;attempt++)
                {
                    int a=Hash(Seed+region*97,attempt*2)%249-124;
                    int b=Hash(Seed+region*97,attempt*2+1)%249-124;
                    int distance=a*a+b*b;
                    if (distance<42*42 || distance>130*130 || OceanZone(center.x+a,center.y+b) || RouteReserve(center.x+a,center.y+b,false)) continue;
                    int x=center.x+a,z=center.y+b;
                    int h=Relief(x,z);
                    if (region==4 ? h<Sea-5 || h>=Sea : h<=Sea || h>Height-10) continue;
                    if (!Inside(x-3,h,z-3) || !Inside(x+3,h+8,z+3) ||
                        !Untouched(x>>4,z>>4)) continue;
                    var landing=Landing(region);
                    if (Abs(x-landing.x)<18 && Abs(z-landing.y)<18) continue;
                    // A complete footprint is checked before any write. No terrain leveling.
                    var origin=new Vector3Int(x,h,z);
                    var cells=NatureShape(region,Hash(x,z));
                    if (!NatureFits(region,origin,cells)) continue;
                    foreach (var cell in cells) Set(origin+cell.offset,cell.block);
                    sites.Add(origin);
                    built++;
                }
            }
            return sites.ToArray();
        }

        internal static (Vector3Int offset,Block block)[] NatureShape(int region,int seed)
        {
            var shape=new Dictionary<Vector3Int,Block>();
            void Add(int x,int y,int z,Block block) => shape[new Vector3Int(x,y,z)]=block;
            switch (region)
            {
                case 0: // Tall branching cacti around a sandstone outcrop.
                    for (int y=1;y<=4+seed%2;y++) Add(0,y,0,Block.Cactus);
                    for (int y=2;y<=3;y++) { Add(-1,y,0,Block.Cactus); Add(1,y,0,Block.Cactus); }
                    Add(-1,4,0,Block.Cactus);
                    Add(2,1,1,Block.Sandstone); Add(-2,1,-1,Block.Sandstone);
                    break;
                case 1: // Dark basalt needles with luminous tips.
                    for (int y=1;y<=5;y++) Add(0,y,0,y==5?Block.Sunstone:Block.Shale);
                    for (int side=-1;side<=1;side+=2)
                    {
                        for (int y=1;y<=3;y++) Add(side,y,0,y==3?Block.Sunstone:Block.Shale);
                        Add(0,1,side,Block.Shale); Add(0,2,side,Block.Shale);
                    }
                    break;
                case 2: // Ice and polar crystal needles.
                    for (int y=1;y<=6;y++) Add(0,y,0,y>=4?Block.Polar:Block.Ice);
                    for (int side=-1;side<=1;side+=2)
                    {
                        for (int y=1;y<=3;y++) Add(side,y,0,Block.Ice);
                        Add(side,4,0,Block.Polar); Add(0,1,side,Block.Snow); Add(0,2,side,Block.Polar);
                    }
                    break;
                case 3: // Giant luminous mushroom: no floating crown or terrain overwrite.
                    for (int y=1;y<=6;y++) Add(0,y,0,Block.Wool);
                    for (int x=-2;x<=2;x++) for (int z=-2;z<=2;z++)
                    {
                        if (x*x+z*z>5) continue;
                        Add(x,6,z,Block.GlowCap);
                        if (x*x+z*z<=2) Add(x,7,z,Block.GlowCap);
                    }
                    break;
                case 4: // Coral branches rooted on the shallow seabed.
                    for (int y=1;y<=3;y++) Add(0,y,0,Block.CoralStone);
                    for (int side=-1;side<=1;side+=2)
                    {
                        Add(side,1,0,Block.CoralStone); Add(side,2,0,Block.CoralStone);
                        Add(0,1,side,Block.CoralStone);
                    }
                    break;
            }
            var cells=new List<(Vector3Int offset,Block block)>();
            foreach (var cell in shape) cells.Add((cell.Key,cell.Value));
            // Fixed order, including across runtime dictionary implementations.
            cells.Sort((first,second)=> {
                int y=first.offset.y.CompareTo(second.offset.y);
                if (y!=0) return y;
                int x=first.offset.x.CompareTo(second.offset.x);
                return x!=0?x:first.offset.z.CompareTo(second.offset.z);
            });
            return cells.ToArray();
        }

        bool NatureFits(int region,Vector3Int origin,(Vector3Int offset,Block block)[] cells)
        {
            if (cells.Length==0) return false;
            // Every ground-level piece needs actual natural support. Crowns may overhang.
            foreach (var cell in cells)
            {
                var p=origin+cell.offset;
                if (!Inside(p.x,p.y,p.z) || Protected(p.x,p.z) || Region(p.x,p.z)!=region ||
                    !Natural(p) || Get(p)!=Block.Air || p.y<=0 || region==4 && p.y>Sea+1) return false;
                if (cell.offset.y==1)
                {
                    var below=p-Vector3Int.up;
                    var ground=Get(below);
                    if (!Natural(below) || ground==Block.Air || ground==Block.Magma ||
                        ground==Block.Cactus || ground==Block.Pine || ground==Block.Blossom ||
                        ground==Block.GlowCap || ground==Block.CoralStone || ground==Block.Cedar ||
                        ground==Block.Wool || Furnishing(ground)) return false;
                }
            }
            return true;
        }
    }
}
