using System;
using UnityEngine;

namespace Valcraft
{
    internal enum HavenType { Garden, Glacier, Volcano, Spire, Lagoon, Moon, Temple }
    internal enum HavenGift { None, Breath, Friendship }

    internal readonly struct HavenReport
    {
        public readonly int a,b,c,extra;
        public readonly bool nest,space;
        public HavenReport(int first,int second,int third,int ornament,bool clear)
        { a=first; b=second; c=third; extra=ornament; space=clear; nest=true; }
        public int Value(int row) => row==0?a:row==1?b:row==2?c:extra;
        public bool Ready(HavenType kind) => nest && space &&
            a>=DragonHabitat.Target(kind,0) && b>=DragonHabitat.Target(kind,1) && c>=DragonHabitat.Target(kind,2);
        public bool Complete(HavenType kind) => Ready(kind) && extra>=DragonHabitat.Target(kind,3);
    }

    // Only the chosen bonus is saved. The blocks and the assigned nest remain authoritative.
    internal static class DragonHabitat
    {
        public const int Kinds=7;
        public static readonly string[] Titles={
            "Jardin fleuri","Grotte de glace","Nid volcanique","Tour des vents",
            "Bassin végétalisé","Observatoire","Temple de cristal"
        };
        // One guardian, two dragons from the valley, a celestial heir and an adoptee.
        static readonly int[,] Families={
            {14,0,11,21,31},{15,2,5,25,33},{16,1,7,22,28},{17,4,13,23,29},
            {18,9,12,24,32},{19,3,8,26,34},{20,6,10,27,30}
        };
        static readonly HavenType[] preferences=Preferences();
        static HavenType[] Preferences()
        {
            var result=new HavenType[Dragon.Species];
            var seen=new bool[result.Length];
            for(int i=0;i<Kinds;i++) for(int j=0;j<5;j++)
            {
                int breed=Families[i,j];
                if (seen[breed]) throw new InvalidOperationException("Duplicate habitat");
                seen[breed]=true;
                result[breed]=(HavenType)i;
            }
            result[Dragon.Chapard]=HavenType.Moon;
            return result;
        }
        public static int FamilySize(HavenType kind) => kind==HavenType.Moon?6:5;
        public static int Member(HavenType kind,int index) => kind==HavenType.Moon && index==5?
            Dragon.Chapard:Families[(int)kind,index];
        public static HavenType Favorite(int breed) => preferences[breed];
        static readonly (string label,int total)[,] conditions={
            {("Prairie ou pierre moussue",9),("Cerisier ou treillis fleuri",5),("Sapin ou cèdre",4),("Lampe ou pierre solaire",2)},
            {("Glace ou cristal de givre",8),("Neige ou glace polaire",6),("Toit centré à 3, 4 ou 5 blocs",5),("Saphir",2)},
            {("Magma",4),("Ardoise ou grès sculpté",12),("Pierre solaire",2),("Rubis",2)},
            {("Pavés ou briques",8),("Piliers en pierre de 4 blocs ou Y ≥ 72",4),("Air libre au-dessus du nid",6),("Lampe ou pierre solaire",2)},
            {("Corail découvert ou eau en surface",8),("Prairie ou pierre moussue",4),("Cerisier, treillis ou sapin",3),("Chapeau magique",2)},
            {("Fenêtres",4),("Améthyste",2),("Air libre au-dessus du nid",6),("Bibliothèque",2)},
            {("Pavés, ardoise ou briques",12),("Gemmes ou cristal de givre",4),("Colonnes de pierre de 3 blocs",4),("Lampe ou pierre solaire",2)}
        };
        public static string Label(HavenType kind,int row) => conditions[(int)kind,row].label;
        public static int Target(HavenType kind,int row) => conditions[(int)kind,row].total;
        public static bool Stone(Block b) => b==Block.Pavers || b==Block.Brick || b==Block.Shale;
        static bool Surface(Valley land,int x,int z,int y)
        {
            var p=new Vector3(x+.5f,y+.5f,z+.5f);
            float line=land.Waterline(p);
            int top=(int)Math.Ceiling(line)-1;
            return Math.Abs(top-y)<=1 && land.WaterAt(p) && land.Get(x,top,z)==Block.Air && land.Get(x,top+1,z)==Block.Air;
        }

        public static HavenReport Survey(Valley land,Vector3Int nest,HavenType kind)
        {
            if (nest.y<=0 || land.Get(nest)!=Block.Roost) return default;
            int y=nest.y,a=0,b=0,c=0,d=0;
            int air=0;
            while (air<6 && y+air+1<Valley.Height && land.Get(nest.x,y+air+1,nest.z)==Block.Air) air++;
            for(int dx=-3;dx<=3;dx++) for(int dz=-3;dz<=3;dz++)
            {
                int x=nest.x+dx,z=nest.z+dz;
                if (!Valley.Inside(x,y,z)) continue;
                bool pool=false;
                for(int h=-1;h<=4;h++)
                {
                    Block tile=land.Get(x,y+h,z);
                    if (tile==Block.Air) continue;
                    bool garden=tile==Block.Meadow || tile==Block.Moss;
                    bool flower=tile==Block.Blossom || tile==Block.Trellis;
                    bool light=tile==Block.Lamp || tile==Block.Sunstone;
                    switch (kind)
                    {
                        case HavenType.Garden:
                            if (garden) a++;
                            if (flower) b++;
                            if (tile==Block.Cedar || tile==Block.Pine) c++;
                            if (light) d++;
                            break;
                        case HavenType.Glacier:
                            if (tile==Block.Ice || tile==Block.Frost) a++;
                            if (tile==Block.Snow || tile==Block.Polar) b++;
                            if (tile==Block.Sapphire) d++;
                            break;
                        case HavenType.Volcano:
                            if (tile==Block.Magma) a++;
                            if (tile==Block.Shale || tile==Block.Sandstone) b++;
                            if (tile==Block.Sunstone) c++;
                            if (tile==Block.Ruby) d++;
                            break;
                        case HavenType.Spire:
                            if (tile==Block.Pavers || tile==Block.Brick) a++;
                            if (light) d++;
                            break;
                        case HavenType.Lagoon:
                            if (tile==Block.CoralStone && h<=0 && land.Get(x,y+h+1,z)==Block.Air) pool=true;
                            if (garden) b++;
                            if (flower || tile==Block.Pine) c++;
                            if (tile==Block.GlowCap) d++;
                            break;
                        case HavenType.Moon:
                            if (tile==Block.Window) a++;
                            if (tile==Block.Amethyst) b++;
                            if (tile==Block.Bookshelf) d++;
                            break;
                        case HavenType.Temple:
                            if (Stone(tile)) a++;
                            if (tile==Block.Frost || tile>=Block.Ruby && tile<=Block.Diamond) b++;
                            if (light) d++;
                            break;
                    }
                }
                if (kind==HavenType.Lagoon && (pool || Surface(land,x,z,y))) a++;
                if (kind==HavenType.Glacier && Math.Abs(dx)<=1 && Math.Abs(dz)<=1)
                {
                    for(int h=3;h<=5;h++)
                        if (BuildingPlans.Support(land.Get(x,y+h,z))) { c++; break; }
                }
                if (kind==HavenType.Spire && y>=6 && y<72)
                {
                    int h=2;
                    while (h<=5 && Stone(land.Get(x,y-h,z))) h++;
                    if (h==6 && (land.Get(x+1,y-3,z)==Block.Air || land.Get(x-1,y-3,z)==Block.Air ||
                        land.Get(x,y-3,z+1)==Block.Air || land.Get(x,y-3,z-1)==Block.Air)) b++;
                }
                if (kind==HavenType.Temple && Stone(land.Get(x,y,z)) &&
                    Stone(land.Get(x,y+1,z)) && Stone(land.Get(x,y+2,z))) c++;
            }
            if (kind==HavenType.Glacier && (air<2 || air>=5 ||
                !BuildingPlans.Support(land.Get(nest.x,y+air+1,nest.z)))) c=0;
            if (kind==HavenType.Spire || kind==HavenType.Moon) c=air;
            if (kind==HavenType.Spire && y>=72) b=4;
            return new HavenReport(a,b,c,d,air>=2);
        }
        public static HavenGift Active(Dragon d,int breed,HavenReport report)
        {
            if (!d.Hatched || d.roost.y==0 || !report.Complete(Favorite(breed))) return HavenGift.None;
            return d.homeGift==1?HavenGift.Breath:d.homeGift==2?HavenGift.Friendship:HavenGift.None;
        }
        public static float Recharge(float seconds,HavenGift gift) =>
            gift==HavenGift.Breath && seconds>1 ? Math.Max(1f,seconds-1):seconds;
        public static void Bond(Dragon d,HavenGift gift)
        {
            if (gift==HavenGift.Friendship) d.bond=Math.Min(DragonBond.Maximum,d.bond+2);
        }
    }
}
