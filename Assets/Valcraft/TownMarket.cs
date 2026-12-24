using static Valcraft.Block;
namespace Valcraft
{
    internal static class TownMarket
    {
        internal readonly struct Offer
        {
            public readonly Block cost,gift;
            public readonly int quantity,amount;
            public bool Plan=>gift==Air;
            public Offer(Block a,int n,Block b=Air,int m=0)
            {cost=a;quantity=n;gift=b;amount=m;}
        }

        public static readonly string[] Guild={
            "Les halles royales","Les maîtres de la pierre","La guilde des navigateurs",
            "Les fermiers","Les tailleurs de grès","Les forgerons","Les cristalliers","Les herboristes","Les plongeurs",
            "La meunière","Le puisatier","La potière","Le gardien du col","La fleuriste","Le charpentier naval"
        };
        public static readonly string[] Sights={
            "Le château aux cinq tours","L’aqueduc et la citadelle","Les voiliers et le grand phare",
            "Le moulin et les champs","L’oasis aux toits de grès","Les cheminées des fondeurs",
            "La tour des glaces","Le bosquet lumineux","Les cabanes sur pilotis",
            "Le moulin solitaire","Le puits du désert","La cour des potiers","Le refuge des neiges",
            "Les champignons géants","Le ponton des pêcheurs"
        };
        // One price list at all counters of a given square. Capital masters sell permanent blueprints.
        static readonly Offer[,] Prices={
            {new(Wheat,8,Bookshelf,2),new(CoralStone,6,Trellis,4),new(Sapphire,2,Lamp,5),new(Ruby,3)},
            {new(Cedar,8,Brick,10),new(Wool,6,Pavers,12),new(CoralStone,8,Lantern,6),new(Sapphire,3)},
            {new(Brick,6,CoralStone,5),new(Frost,4,Roof,9),new(Shale,12,Window,6),new(Amethyst,3)},
            {new(Wheat,10,Wool,4),new(Cedar,5,Apple,8),new(Shale,6,Milk,2),new(Sand,5,Carrot,6)},
            {new(Apple,6,Sandstone,10),new(Wool,4,Sunstone,4),new(Snow,6,Cactus,4),new(Tomato,5,Sand,12)},
            {new(Frost,6,Ruby,2),new(Planks,8,Shale,8),new(Ice,6,Magma,4),new(Sapphire,3,Brick,12)},
            {new(Wool,4,Sapphire,2),new(Apple,6,Frost,6),new(Planks,4,Snow,10),new(Carrot,4,Polar,5)},
            {new(Sandstone,6,GlowCap,3),new(Cactus,4,Blossom,5),new(Brick,6,Trellis,4),new(CoralStone,10,Amethyst,2)},
            {new(Apple,8,CoralStone,5),new(Brick,8,Sand,10),new(Planks,5,Cactus,4),new(Snow,6,Ice,5)},
            {new(Cedar,4,Wheat,9),new(Shale,7,Tomato,5),new(Sunstone,3,Wool,4),new(Planks,7,Milk,3)},
            {new(Wheat,6,Sandstone,9),new(Ice,6,Sunstone,5),new(Cedar,6,Cactus,4),new(Wool,5,Lamp,4)},
            {new(Moss,6,Roof,10),new(Apple,6,Brick,9),new(Polar,5,Magma,4),new(Sapphire,2,Ruby,1)},
            {new(Apple,5,Ice,8),new(Wool,6,Frost,8),new(Magma,3,Polar,5),new(Cactus,8,Sapphire,1)},
            {new(Roof,5,GlowCap,3),new(Sand,8,Moss,8),new(Amethyst,1,Trellis,5),new(Ruby,2,Amethyst,1)},
            {new(Cedar,8,Parquet,7),new(Sunstone,4,CoralStone,6),new(Brick,7,Table,2),new(Wool,5,Chair,3)}
        };
        // A roadside speciality and two exchanges using ingredients of the region.
        public static Offer Cart(int town,int row)
        {
            if(row==0) return TownOrders.Seat(town) switch {
                0=>new Offer(Apple,3,Wool,2),1=>new Offer(Shale,7,Lantern,3),_=>new Offer(Planks,4,CoralStone,3)};
            return Prices[town,row-1];
        }
        public static bool OnRoad(Progress state,Workshop bag,int town,int row)
        {
            if ((uint)town>=15 || (uint)row>=3 || state.riding || state.balloon) return false;
            var order=Cart(town,row);
            if(!bag.Exchange(state,order.cost,order.quantity,order.gift,order.amount)) return false;
            state.caravanSeals|=1<<TownOrders.Seat(town);
            return true;
        }
        public static Offer Deal(Progress state,int id,int row)
        {
            var p=Prices[id,row];
            if(p.Plan || TownHonours.Rank(state,TownOrders.Seat(id))==0) return p;
            return new Offer(p.cost,p.quantity,p.gift,p.amount+1);
        }
        public static Offer Deal(int id,int row)=>Prices[id,row];
        public static bool Learned(Progress state,int id)=>(uint)id<3 && (state.townPlans&(1<<id))!=0;
        public static bool Exchange(Progress state,Workshop bag,int id,int row)
        {
            if((uint)id>=Valley.TownCount || (uint)row>=4) return false;
            var order=Deal(state,id,row);
            if (order.Plan && Learned(state,id)) return false;
            if (!bag.Exchange(state,order.cost,order.quantity,order.gift,order.amount)) return false;
            if (order.Plan) state.townPlans|=1<<id;
            state.townTrades|=1<<id;
            return true;
        }
    }

    internal static partial class BuildingPlans
    {
        public const int FirstTown=13;
        public static BuildingPlan LocalPlan(int id)=>Catalog[FirstTown+id];
        static BuildingPlan Hall()
        {
            var b=new Draft();
            b.Rect(-3,3,0,6,0,Pavers);
            for(int s=-1;s<=1;s+=2) for(int z=1;z<=5;z+=4)
            {
                for(int j=1;j<=4;j++) b.Put(2*s,j,z,Cedar);
                b.Put(2*s,1,z==1?0:6,Trellis);
            }
            for(int i=-3;i<=3;i++)
                b.Rect(i,i,0,6,4+(3-System.Math.Abs(i)+1)/2,(i&1)==0?Wool:Roof);
            for(int i=-2;i<=2;i++) b.Put(i,1,3,i==0?Table:Planks);
            b.Put(-1,2,3,Lamp); b.Put(1,2,3,Lamp);
            return b.Finish("Halle de Valéria","Un étal couvert aux couleurs royales.",7,7);
        }
        static BuildingPlan Brazier()
        {
            var b=new Draft();
            b.Rect(-2,2,0,4,0,Shale);
            b.Rect(-1,1,1,3,1,Brick);
            b.Put(0,2,2,Magma);
            for(int a=-1;a<=1;a++) for(int z=1;z<=3;z++)
                if(a!=0 || z!=2) b.Put(a,2,z,Pavers);
            for(int a=-2;a<=2;a+=4) for(int z=0;z<=4;z+=4)
            {
                for(int y=1;y<=3;y++) b.Put(a,y,z,Brick);
                b.Put(a,4,z,Sunstone);
            }
            return b.Finish("Brasero de Hauteroche","Un foyer de pierre et quatre feux.",5,5);
        }
        static BuildingPlan Beacon()
        {
            var b=new Draft();
            b.Rect(-2,2,0,4,0,Parquet);
            for(int j=1;j<=3;j++) b.Rect(-1,1,1,3,j,j==2?CoralStone:Wool);
            b.Rect(-2,2,0,4,4,Cedar);
            b.Rect(-1,1,1,3,5,Sunstone);
            b.Rect(-1,1,1,3,6,Roof);
            return b.Finish("Phare de Port-Azur","Un petit phare pour retrouver la rive.",5,5);
        }
    }
}
