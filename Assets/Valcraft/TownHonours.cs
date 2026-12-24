using static Valcraft.Block;
namespace Valcraft
{
    // One point source per completed deed. No mutable XP balance, repeated payments
    // or migration grant. Historical stamps and completed missions count immediately.
    internal static class TownHonours
    {
        public const int Legend=13;
        public static readonly int[] Threshold={0,15,40,70,100};
        public static readonly string[] Titles={
            "Sans titre","Ami des prés","Héraut des halles","Gardien des plaines","Chevalier de Valéria",
            "Ami des cimes","Porte-flamme","Gardien du col","Maître de l’enclume",
            "Ami des îles","Porte-écume","Gardien des récifs","Capitaine du grand large","Légende du Val"
        };
        public static int Score(Progress s,int seat)
        {
            if((uint)seat>=3) return 0;
            int value=(s.caravanSeals&(1<<seat))!=0?5:0;
            for(int j=0;j<15;j++)
                if(TownOrders.Seat(j)==seat)
                    value+=5*TownOrders.Finished(s,j)+((s.townTrades&(1<<j))!=0?4:0);
            return value;
        }
        public static int Rank(Progress s,int seat)
        {
            int value=Score(s,seat);
            for(int i=4;i>=1;i--) if(value>=Threshold[i]) return i;
            return 0;
        }
        public static int TitleKey(int seat,int rank)=>4*seat+rank;
        public static bool Qualifies(Progress s,int key)
        {
            if(key==0) return true;
            if(key==Legend) return Score(s,0)==100 && Score(s,1)==100 && Score(s,2)==100;
            return key>0 && key<Legend && Rank(s,(key-1)/4)>=(key-1)%4+1;
        }
        public static bool Wear(Progress s,int key)
        {
            if(!Qualifies(s,key)) return false;
            s.honour=key;
            return true;
        }
        public static bool GuildPlan(Progress s,int index)
            =>index>=BuildingPlans.FirstHonour && index<BuildingPlans.FirstHonour+3 && Rank(s,index-BuildingPlans.FirstHonour)>=3;
    }

    internal static partial class BuildingPlans
    {
        public const int FirstHonour=16;
        static BuildingPlan RoyalGarden()
        {
            var b=new Draft();
            b.Rect(-3,3,0,6,0,Pavers);
            for(int s=-1;s<=1;s+=2)
            {
                b.Rect(2*s,2*s,1,5,1,Moss);
                for(int j=1;j<=5;j++) b.Put(2*s,2,j,j%2==0?Trellis:Blossom);
                for(int y=1;y<=4;y++)
                {
                    b.Put(s*3,y,0,Cedar);b.Put(s*3,y,6,Cedar);
                    b.Put(s*3,y,3,Cedar);
                    b.Put(s,y,0,Cedar);
                }
                for(int j=0;j<7;j++)
                {
                    b.Put(s*3,5,j,Trellis);
                    b.Put(s*2,5,j,Blossom);
                }
                b.Put(2*s,1,0,Sunstone);
            }
            b.Rect(-1,1,0,6,6,Trellis);
            b.Put(0,5,0,Sunstone);
            b.Put(0,1,4,Table);b.Put(0,2,4,Lamp);
            return b.Finish("Jardin de la reine","Une pergola de cerisiers en fleurs.",7,7);
        }
        static BuildingPlan GreatForge()
        {
            var b=new Draft();
            b.Rect(-2,2,0,5,0,Shale);
            b.Rect(-1,1,3,5,1,Brick);
            b.Rect(-1,1,4,5,2,Brick);
            b.Put(0,2,4,Magma);
            b.Rect(-1,1,4,5,3,Brick);
            b.Rect(0,0,4,5,4,Brick);
            b.Rect(0,0,4,5,5,Brick);
            b.Rect(-1,1,4,5,6,Pavers);
            for(int s=-1;s<=1;s+=2)
            {
                for(int y=1;y<=3;y++) b.Put(s*2,y,1,Pavers);
                b.Put(s*2,4,1,Sunstone);
                b.Put(s*2,1,3,Table);
            }
            b.Rect(-2,2,0,3,5,Roof); b.Put(0,4,1,Ruby);
            return b.Finish("Forge de Garrick","Un foyer de magma sous un dais de tuiles.",5,6);
        }
        static BuildingPlan TidePavilion()
        {
            var b=new Draft();
            b.Rect(-3,3,0,4,0,Parquet);b.Posts(2,0,4,3);
            for(int i=-3;i<=3;i++)
            {
                b.Rect(i,i,0,4,4+(3-System.Math.Abs(i))/2,(i&1)==0?Wool:CoralStone);
                if(System.Math.Abs(i)<2) b.Put(i,1,4,Fence);
            }
            for(int j=1;j<4;j++) for(int s=-1;s<=1;s+=2) b.Put(s*3,1,j,Fence);
            b.Put(0,6,2,Sunstone);
            b.Put(0,1,2,Table);b.Put(0,2,2,Lamp);
            return b.Finish("Pavillon de Naïa","Un abri rayé aux couleurs du port.",7,5);
        }
    }
}
