using System;
using System.Collections.Generic;
using UnityEngine;

namespace Valcraft
{
    // Existing block IDs only. One material per object, not per half of a door/bed.
    internal readonly struct PlanCell
    {
        public readonly Vector3Int local;
        public readonly Block block;
        public readonly int style;
        public PlanCell(Vector3Int local,Block block,int style=0)
        { this.local=local; this.block=block; this.style=style; }
    }

    internal sealed class BuildingPlan
    {
        public readonly string Name,Description;
        public readonly int Width,Depth,Height;
        public readonly PlanCell[] Cells;
        public readonly int[] Costs=new int[Explorer.Slots+1];
        public BuildingPlan(string name,string description,int width,int depth,PlanCell[] cells)
        {
            Name=name; Description=description; Width=width; Depth=depth; Cells=cells;
            if (width<3 || width>7 || width%2==0 || depth<3 || depth>7 || cells.Length==0 || cells.Length>220)
                throw new ArgumentException("Plan dimensions");
            var positions=new Dictionary<Vector3Int,PlanCell>();
            foreach (var c in cells)
            {
                if (c.local.x< -width/2 || c.local.x>width/2 || c.local.z<0 || c.local.z>=depth || c.local.y<0 || c.local.y>=7 ||
                    !BuildingPlans.Allowed(c.block) || (c.style&~7)!=0 || !positions.TryAdd(c.local,c))
                    throw new ArgumentException("Invalid plan cell "+name+" "+c.local);
                Height=Math.Max(Height,c.local.y+1);
                if ((c.style&Valley.Second)==0) Costs[(int)c.block]++;
            }
            foreach (var c in cells)
            {
                var offset=Valley.Offset(c.block,c.style);
                if (offset==Vector3Int.zero)
                {
                    if ((c.style&Valley.Second)!=0) throw new ArgumentException("Unexpected paired cell");
                    continue;
                }
                bool second=(c.style&Valley.Second)!=0;
                if (!positions.TryGetValue(c.local+(second?-offset:offset),out var mate) || mate.block!=c.block || mate.style!=(c.style^Valley.Second))
                    throw new ArgumentException("Unpaired furniture in "+name);
            }
        }
        public Vector3Int Position(Vector3Int origin,Vector3Int local,int rotation) => origin+BuildingPlans.Rotate(local,rotation);
        public int Style(PlanCell c,int rotation) => c.block==Block.Roost ? 0 : (c.style&~3)|((c.style+rotation)&3);
    }

    internal static partial class BuildingPlans
    {
        public static readonly BuildingPlan[] Catalog={Cabin(),Lookout(),Garden(),DragonShelter(),Library(),Terrace(),
            Home(HavenType.Garden),Home(HavenType.Glacier),Home(HavenType.Volcano),Home(HavenType.Spire),
            Home(HavenType.Lagoon),Home(HavenType.Moon),Home(HavenType.Temple),
            Hall(),Brazier(),Beacon(),RoyalGarden(),GreatForge(),TidePavilion()};
        public static Vector3Int Rotate(Vector3Int v,int rotation) => (rotation&3) switch {
            0=>v, 1=>new Vector3Int(v.z,v.y,-v.x), 2=>new Vector3Int(-v.x,v.y,-v.z), _=>new Vector3Int(-v.z,v.y,v.x) };
        // Bits 4..6 of the historical furnishing style byte; red remains zero.
        public const int FabricMask=7<<4;
        public static int Fabric(int style) => Math.Min(4,(style&FabricMask)>>4);
        public static int WithFabric(int style,int color) => (style&~FabricMask)|((color%5)<<4);
        public static bool Allowed(Block b) => b==Block.Meadow || b==Block.Shale || b==Block.Cedar || b==Block.Planks ||
            b==Block.Pine || b==Block.Blossom || b==Block.Sunstone || b==Block.Soil || b==Block.Brick ||
            b==Block.Pavers || b==Block.Roof || b==Block.Parquet || b==Block.Fence || b==Block.Wool ||
            b==Block.Snow || b==Block.Ice || b==Block.Frost || b==Block.Moss || b==Block.Trellis ||
            b==Block.Magma || b==Block.GlowCap || b==Block.CoralStone || b==Block.Ladder ||
            b>=Block.Ruby && b<=Block.Amethyst || b>=Block.Door && b<=Block.Roost;
        public static bool Support(Block b) => b==Block.Meadow || b==Block.Shale || b==Block.Cedar || b==Block.Planks ||
            b==Block.Sand || b==Block.Snow || b==Block.Sunstone || b==Block.Soil || b==Block.Ice || b==Block.Brick ||
            b==Block.Pavers || b==Block.Frost || b==Block.Sandstone || b==Block.Roof || b==Block.Parquet || b==Block.Moss ||
            b>=Block.Ruby && b<=Block.Diamond || b==Block.Magma || b==Block.Polar || b==Block.CoralStone;

        sealed class Draft
        {
            readonly Dictionary<Vector3Int,PlanCell> cells=new();
            public void Put(int x,int y,int z,Block b,int style=0)
            { var p=new Vector3Int(x,y,z); cells[p]=new PlanCell(p,b,style); }
            public void Pair(int x,int y,int z,Block b,int style=0)
            {
                Put(x,y,z,b,style);
                var p=new Vector3Int(x,y,z)+Valley.Offset(b,style);
                Put(p.x,p.y,p.z,b,style|Valley.Second);
            }
            public void Rect(int x0,int x1,int z0,int z1,int y,Block b)
            { for (int x=x0;x<=x1;x++) for (int z=z0;z<=z1;z++) Put(x,y,z,b); }
            public void Posts(int half,int first,int last,int high)
            { for (int y=1;y<=high;y++) foreach (int x in new[]{-half,half}) foreach (int z in new[]{first,last}) Put(x,y,z,Block.Cedar); }
            public BuildingPlan Finish(string name,string description,int w,int d)
            { var result=new List<PlanCell>(cells.Values); result.Sort((a,b)=>a.local.y!=b.local.y?a.local.y.CompareTo(b.local.y):a.local.z!=b.local.z?a.local.z.CompareTo(b.local.z):a.local.x.CompareTo(b.local.x)); return new BuildingPlan(name,description,w,d,result.ToArray()); }
        }
        static BuildingPlan Cabin()
        {
            var d=new Draft(); d.Rect(-2,2,1,5,0,Block.Planks); d.Put(0,0,0,Block.Stairs);
            for (int y=1;y<=3;y++) for (int x=-2;x<=2;x++) for (int z=1;z<=5;z++)
                if (Math.Abs(x)==2 || z==1 || z==5) d.Put(x,y,z,Block.Planks);
            d.Posts(2,1,5,3); d.Pair(0,1,1,Block.Door);
            d.Put(-2,2,3,Block.Window,1); d.Put(2,2,3,Block.Window,1); d.Put(0,2,5,Block.Window);
            d.Rect(-2,2,1,5,4,Block.Roof); d.Rect(-1,1,2,4,5,Block.Roof);
            d.Pair(-1,1,3,Block.Bed); d.Put(1,1,3,Block.Table); d.Put(1,1,2,Block.Chair,2); d.Put(1,1,4,Block.Lamp);
            return d.Finish("Chalet des aventuriers","Maison avec lit, fenêtres et lampe",5,6);
        }
        static BuildingPlan Lookout()
        {
            var d=new Draft(); d.Rect(-2,2,1,4,0,Block.Planks); d.Put(0,0,0,Block.Shale);
            d.Posts(2,1,4,3); d.Rect(-2,2,1,4,4,Block.Planks); d.Rect(-1,1,2,3,5,Block.Brick);
            d.Put(-2,3,2,Block.Sunstone); d.Put(2,3,2,Block.Sunstone);
            return d.Finish("Belvédère du Val","Abri ouvert, matériaux de base",5,5);
        }
        static BuildingPlan Garden()
        {
            var d=new Draft(); d.Rect(-2,2,0,4,0,Block.Meadow); d.Rect(0,0,0,4,0,Block.Pavers);
            d.Rect(-1,-1,1,3,0,Block.Soil); d.Rect(1,1,1,3,0,Block.Soil);
            for (int z=0;z<=4;z++) { d.Put(-2,1,z,Block.Fence); d.Put(2,1,z,Block.Fence); }
            for (int x=-1;x<=1;x++) d.Put(x,1,4,Block.Fence);
            d.Put(-1,1,0,Block.Blossom); d.Put(1,1,0,Block.Pine); d.Put(-1,1,4,Block.Lamp); d.Put(1,1,4,Block.Lamp);
            return d.Finish("Jardin des lucioles","Allée, clôture et terre prête à semer",5,5);
        }
        static BuildingPlan DragonShelter()
        {
            var d=new Draft(); d.Rect(-3,3,1,5,0,Block.Planks); d.Put(0,0,0,Block.Stairs);
            d.Posts(3,1,5,4); d.Rect(-3,3,1,5,5,Block.Roof);
            d.Put(0,1,4,Block.Roost); d.Put(-2,1,4,Block.Lamp); d.Put(2,1,4,Block.Lamp);
            d.Put(-3,4,3,Block.Sunstone); d.Put(3,4,3,Block.Sunstone);
            return d.Finish("Halle des dragons","Grand abri ouvert avec nid installable",7,6);
        }
        static BuildingPlan Library()
        {
            var d=new Draft(); d.Rect(-2,2,1,4,0,Block.Parquet); d.Put(0,0,0,Block.Stairs);
            d.Posts(2,1,4,3); d.Rect(-2,2,1,4,4,Block.Planks);
            d.Put(-1,1,4,Block.Bookshelf); d.Put(0,1,4,Block.Bookshelf); d.Put(1,1,4,Block.Bookshelf);
            d.Put(0,1,2,Block.Table); d.Put(-1,1,2,Block.Chair,3); d.Put(1,1,2,Block.Chair,1); d.Put(2,1,3,Block.Lamp);
            return d.Finish("Salon de lecture","Bibliothèque, table et deux fauteuils",5,5);
        }
        static BuildingPlan Terrace()
        {
            var d=new Draft(); d.Rect(-2,2,1,3,0,Block.Pavers); d.Put(0,0,0,Block.Stairs);
            for (int z=1;z<=3;z++) { d.Put(-2,1,z,Block.Fence); d.Put(2,1,z,Block.Fence); }
            for (int x=-1;x<=1;x++) d.Put(x,1,3,Block.Fence);
            d.Put(0,1,2,Block.Table); d.Put(-1,1,2,Block.Chair,3); d.Put(1,1,2,Block.Chair,1); d.Put(-1,1,3,Block.Lamp); d.Put(1,1,3,Block.Lamp);
            return d.Finish("Terrasse du soleil","Coin repas extérieur et éclairage",5,4);
        }
    }
}
