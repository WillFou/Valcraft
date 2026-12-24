using System;
using UnityEngine;

namespace Valcraft
{
    // This builder is only called on a new copy of the bundled demonstration world.
    internal static class HabitatExhibit
    {
        static readonly (int x,int z,int turn)[] row={
            (0,11,0), (10,10,0), (13,0,1), (7,-10,2),
            (-7,-10,2), (-13,0,3), (-10,10,0)
        };
        public static Vector3Int Center(Valley land) =>
            new Vector3Int(land.MeadowCentre.x,128,land.MeadowCentre.y+84);

        public static void Build(Progress state,Valley land)
        {
            var center=Center(land);
            for (int x=-18;x<=18;x++) for (int z=-15;z<=15;z++)
            {
                int edge=Math.Min(Math.Min(18-Math.Abs(x),15-Math.Abs(z)),28-Math.Abs(x)-Math.Abs(z));
                if (edge<0) continue;
                var floor=center+new Vector3Int(x,0,z);
                int depth=edge==0?1:1+Math.Min(3,edge/3);
                for (int j=0;j<=depth;j++)
                {
                    var p=floor-Vector3Int.up*j;
                    if (land.Get(p)!=Block.Air || land.IsLocked(p) || !land.Natural(p))
                        throw new InvalidOperationException("Habitat exhibit footprint is not empty");
                    bool path=Math.Abs(x)<2 || Math.Abs(z)<2 || Math.Abs(Math.Abs(x)-Math.Abs(z))<=1;
                    var material=j==0?(edge==0?Block.Pavers:path?Block.Parquet:Block.Meadow):
                        j==depth && (x*x+z*z)%19==0?Block.Frost:j==1?Block.Moss:Block.Shale;
                    land.Set(p,material);
                }
                if (edge==0) land.Set(floor+Vector3Int.up,(x+z)%6==0?Block.Lamp:Block.Fence);
            }
            for (int i=0;i<DragonHabitat.Kinds;i++)
            {
                var place=row[i];
                var plan=BuildingPlans.For((HavenType)i);
                var origin=center+new Vector3Int(place.x,1,place.z)-BuildingPlans.Rotate(new Vector3Int(0,0,3),place.turn);
                foreach(var cell in plan.Cells)
                {
                    var pos=plan.Position(origin,cell.local,place.turn);
                    if (land.Get(pos)!=Block.Air || land.IsLocked(pos))
                        throw new InvalidOperationException("Occupied exhibit cell "+pos+" "+plan.Name);
                    land.Set(pos,cell.block,plan.Style(cell,place.turn));
                }
                var companion=state.companions[13+i];
                companion.roost=BuildingPlans.Nest(plan,origin,place.turn);
                if (!DragonHabitat.Survey(land,companion.roost,(HavenType)i).Complete((HavenType)i))
                    throw new InvalidOperationException("Incomplete exhibit "+plan.Name);
            }
            state.breed=10;
            state.followDragon=state.riding=state.flying=state.balloon=false;
            state.heaven.guided=false;
            state.feet=(Vector3)center+new Vector3(.5f,1.02f,.5f);
            state.yaw=state.pitch=0;
            state.elapsed=74;
        }
    }
}
