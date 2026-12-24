using UnityEngine;
using static Valcraft.Block;
namespace Valcraft
{
    // One active contract per world. Completed tasks have a stable bit per market.
    // The sealed cargo is a story item, never a removable block in the player's bag.
    internal static class TownOrders
    {
        public const int Count=Valley.TownCount*3;
        public static readonly string[] Kinds={"Livraison","Objet perdu","Sauvetage"};
        static readonly string[] parcels={"Sceaux de la reine","Lames du maître","Voiles neuves","Farine du moulin","Amphores d’eau",
            "Outils du fondeur","Laine des sommets","Graines de lumière","Sel marin","Pain de voyage",
            "Éclats de soleil","Tuiles des potiers","Cristaux du col","Herbes de la forêt","Cordages tressés"};
        static readonly string[] lost={"Broche d’Aliénor","Compas du maçon","Longue-vue de Naïa","Clé du moulin","Boussole du caravanier",
            "Poinçon de la forge","Moufle de laine","Loupe du botaniste","Perle du plongeur","Carnet de recettes",
            "Gourde du puisatier","Ébauchoir de la potière","Clochette du col","Flacon de rosée","Aiguille du voilier"};
        static readonly string[] animals={"Praline","Silex","Écume","Noisette","Datte","Braise","Flocon","Fougère","Nacre",
            "Miette","Safran","Argile","Givre","Luci","Mousse"};
        public static readonly int[] To={3,5,7,9,10,11,12,13,14,4,0,6,1,8,2};
        static readonly Block[] goods={Lamp,Pavers,CoralStone,Wool,Sunstone,Brick,Frost,GlowCap,CoralStone,Wheat,Sandstone,Roof,Polar,Blossom,Planks};
        public static int Seat(int place)=>place<3?place:(place-3)%6/2;
        public static int Id(int place,int type)=>1+place*3+type;
        public static int Place(int id)=>(id-1)/3;
        public static int Kind(int id)=>(id-1)%3;
        public static int ReturnTo(int id)=>Kind(id)==0?To[Place(id)]:Place(id);
        public static string Title(int id)=>Kind(id)==0?parcels[Place(id)]:Kind(id)==1?lost[Place(id)]:"Au secours de "+animals[Place(id)];
        public static Block Gift(int id)=>Kind(id)==1?goods[Place(id)]:Kind(id)==2?Diamond:
            Seat(Place(id))==0?Ruby:Seat(Place(id))==1?Sapphire:Amethyst;
        public static int Amount(int id)=>Kind(id)==0?2:Kind(id)==1?5:1;
        public static bool Done(Progress p,int id)
        {
            if(id<1 || id>Count) return false;
            int bits=Kind(id)==0?p.lettersDone:Kind(id)==1?p.objectsDone:p.petsDone;
            return (bits&(1<<Place(id)))!=0;
        }
        public static int Finished(Progress p,int town)
        {
            int n=0;
            for(int i=0;i<3;i++) if(Done(p,Id(town,i))) n++;
            return n;
        }
        public static void Restore(Progress p)
        {
            p.lettersDone&=32767; p.objectsDone&=32767; p.petsDone&=32767;
            if(p.order<1 || p.order>Count || Done(p,p.order)) p.order=0;
            if(p.order==0) p.orderPacked=false;
            else if(Kind(p.order)==0) p.orderPacked=true;
        }
        public static bool Accept(Progress p,int board,int id)
        {
            if(id<1 || id>Count || board!=Place(id) || p.order!=0 || Done(p,id)) return false;
            p.order=id; p.orderPacked=Kind(id)==0;
            return true;
        }
        public static bool Take(Progress p,Valley.TownDay local,Vector3 feet)
        {
            if(p.order<1 || p.order>Count || p.orderPacked || Kind(p.order)==0 || local==null ||
                Place(p.order)!=local.town.id || p.riding || p.balloon || Done(p,p.order)) return false;
            var target=local.targets[Kind(p.order)-1];
            if((feet-((Vector3)target+new Vector3(.5f,0,.5f))).sqrMagnitude>3.1f*3.1f) return false;
            p.orderPacked=true;
            return true;
        }
        public static void Drop(Progress p){p.order=0; p.orderPacked=false;}
        public static bool Deliver(Progress p,Workshop bag,int counter)
        {
            int id=p.order;
            if(id<1 || id>Count || !p.orderPacked || Done(p,id) || counter!=ReturnTo(id) ||
                p.riding || p.balloon || !bag.TryGrantQuestReward(p,Gift(id),Amount(id))) return false;
            int bit=1<<Place(id);
            if(Kind(id)==0) p.lettersDone|=bit;
            else if(Kind(id)==1) p.objectsDone|=bit;
            else p.petsDone|=bit;
            Drop(p);
            return true;
        }
    }
}
