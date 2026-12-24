using System;
using UnityEngine;
using static Valcraft.Block;

namespace Valcraft
{
    internal static partial class BuildingPlans
    {
        public const int FirstHome=6;
        public static BuildingPlan For(HavenType kind) => Catalog[FirstHome+(int)kind];
        public static Vector3Int Nest(BuildingPlan plan,Vector3Int origin,int rotation)
        {
            foreach(var cell in plan.Cells)
                if (cell.block==Roost) return plan.Position(origin,cell.local,rotation);
            return Vector3Int.zero;
        }
        // The seven layouts use ordinary removable blocks, with an open approach at local -Z.
        static BuildingPlan Home(HavenType kind)
        {
            var d=new Draft();
            string title=DragonHabitat.Titles[(int)kind],line;
            int baseY=1;
            switch(kind)
            {
                case HavenType.Garden:
                    line="Floréal   •   Roseraie et pergola de cèdre";
                    d.Rect(-3,3,0,6,0,Meadow);
                    d.Rect(0,0,0,4,0,Pavers);
                    d.Rect(-1,1,3,3,0,Pavers);
                    foreach(int x in new[]{-3,3})
                    {
                        for(int z=1;z<=5;z++) d.Put(x,1,z,z%2==0?Trellis:Blossom);
                        d.Put(x,2,2,Pine); d.Put(x,2,4,Pine);
                        d.Put(x,1,0,Lamp);
                        d.Put(x,1,6,Pine); d.Put(x,2,6,Blossom);
                        int side=x<0?-2:2;
                        for(int y=1;y<=4;y++) d.Put(side,y,5,Cedar);
                        d.Put(side,1,1,Pine); d.Put(side,2,1,Blossom);
                    }
                    d.Rect(-2,2,5,5,4,Trellis); d.Rect(-1,1,5,5,5,Blossom);
                    break;
                case HavenType.Glacier:
                    line="Cristal   •   Voûte de glace et de saphir";
                    d.Rect(-3,3,0,6,0,Snow); d.Rect(-1,1,1,5,0,Ice);
                    for(int z=1;z<=6;z++) for(int x=-3;x<=3;x++)
                    {
                        int edge=Math.Max(Math.Abs(x),z-3);
                        if (edge==3)
                        {
                            for(int y=1;y<=3;y++) d.Put(x,y,z,(y+z)%3==0?Snow:Ice);
                            d.Put(x,4,z,Snow);
                        }
                        if (edge==2) d.Put(x,4,z,Ice);
                        if (edge<=2 && z>=2) d.Put(x,5,z,edge==2?Snow:Ice);
                    }
                    foreach(int x in new[]{-2,2})
                    {
                        d.Put(x,1,1,Ice); d.Put(x,2,1,Sapphire);
                        d.Put(x,3,1,Frost); d.Put(x,3,5,Frost);
                    }
                    d.Rect(-1,1,3,4,6,Snow);
                    break;
                case HavenType.Volcano:
                    line="Solaris   •   Cratère de magma et de rubis";
                    d.Rect(-3,3,0,6,0,Shale);
                    for(int x=-3;x<=3;x++) for(int z=0;z<=6;z++)
                    {
                        int r=x*x+(z-3)*(z-3);
                        if (r>=4 && r<=6 && (x!=0 || z>3)) d.Put(x,0,z,Magma);
                        if (r>=9 && (z>=5 || Math.Abs(x)==3 && z>=1))
                        {
                            int peak=z==5 && Math.Abs(x)==3?4:r>=13?2:1;
                            for(int y=1;y<=peak;y++) d.Put(x,y,z,Shale);
                            if (peak==4) d.Put(x,5,z,Sunstone);
                        }
                    }
                    d.Rect(-1,1,0,1,0,Pavers);
                    d.Put(-3,2,1,Ruby); d.Put(3,2,1,Ruby);
                    break;
                case HavenType.Spire:
                    line="Fulgur   •   Vigie avec échelle et quatre piliers";
                    baseY=5;
                    d.Rect(-2,2,1,5,0,Pavers);
                    foreach(int x in new[]{-2,2}) foreach(int z in new[]{1,5})
                    {
                        for(int y=1;y<=3;y++) d.Put(x,y,z,y==2?Pavers:Brick);
                        d.Put(x,5,z,Fence);
                        if (z==5) d.Put(x,6,z,Lamp);
                    }
                    for(int y=0;y<=3;y++) d.Put(0,y,1,Cedar);
                    for(int y=0;y<=4;y++) d.Put(0,y,0,Ladder);
                    d.Rect(-3,3,1,5,4,Pavers);
                    d.Rect(-2,2,6,6,4,Planks);
                    for(int z=2;z<=4;z++) { d.Put(-3,5,z,Fence); d.Put(3,5,z,Fence); }
                    d.Rect(-2,2,6,6,5,Fence);
                    break;
                case HavenType.Lagoon:
                    line="Brume céleste   •   Nénuphars et corail";
                    d.Rect(-3,3,0,6,0,Moss);
                    for (int x=-2;x<=2;x++) for (int z=1;z<=5;z++)
                        d.Put(x,0,z,x==0 && z<=3?Planks:CoralStone);
                    d.Put(0,0,0,Planks);
                    foreach (int side in new[]{-1,1})
                    {
                        d.Put(3*side,1,1,GlowCap);
                        d.Put(3*side,1,3,Pine); d.Put(3*side,1,4,Blossom);
                        d.Put(2*side,1,6,Pine); d.Put(2*side,2,6,Trellis);
                        d.Put(3*side,1,6,Moss); d.Put(3*side,2,6,Pine);
                    }
                    break;
                case HavenType.Moon:
                    line="Sélène   •   Coupole ouverte aux étoiles";
                    d.Rect(-3,3,0,6,0,Parquet); d.Rect(-1,1,1,5,0,Pavers);
                    for(int x=-3;x<=3;x++) for(int z=0;z<=6;z++)
                    {
                        int r=x*x+(z-3)*(z-3);
                        if (r<8 || r>11 || z==0 && Math.Abs(x)<=1) continue;
                        d.Put(x,1,z,Brick);
                        d.Put(x,2,z,r==9?Brick:Window,x==0?0:1);
                        d.Put(x,3,z,Brick); d.Put(x,4,z,Roof);
                    }
                    foreach(int x in new[]{-2,2})
                    {
                        d.Put(x,2,1,Amethyst); d.Put(x,1,4,Bookshelf,1);
                        for (int z=2;z<=4;z++) d.Put(x,5,z,Roof);
                        d.Put(x,4,1,Sunstone);
                    }
                    for(int x=-1;x<=1;x++){ d.Put(x,5,5,Roof); d.Put(x,5,1,Roof); }
                    break;
                default:
                    line="Éternel   •   Colonnade et cœur de cristal";
                    d.Rect(-3,3,0,6,0,Pavers); d.Rect(-1,1,1,5,0,Shale);
                    foreach(int x in new[]{-2,2}) foreach(int z in new[]{1,5})
                    {
                        for(int y=1;y<=3;y++) d.Put(x,y,z,y==2?Brick:Pavers);
                        d.Put(x,4,z,Frost);
                        d.Put(x,5,z,Pavers);
                    }
                    foreach(int x in new[]{-3,3})
                    {
                        d.Put(x,1,3,Pavers); d.Put(x,2,3,Amethyst); d.Put(x,1,0,Lamp);
                    }
                    d.Rect(-2,2,5,5,5,Pavers); d.Rect(-1,1,5,5,6,Brick);
                    d.Rect(-2,2,1,1,5,Pavers); d.Rect(-1,1,1,1,6,Brick);
                    d.Put(0,6,1,Sunstone);
                    break;
            }
            d.Put(0,baseY,3,Roost);
            return d.Finish(title,line,7,7);
        }
    }
}
