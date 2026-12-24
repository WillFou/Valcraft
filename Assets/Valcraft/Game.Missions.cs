using UnityEngine;
using static UnityEngine.Mathf;
using static Valcraft.Palette;
using static Valcraft.TownOrders;

namespace Valcraft
{
    public sealed partial class Game
    {
        int orderRow;
        bool confirmDrop;
        readonly Transform[] orderProps=new Transform[2];

        void OrderVisual(Progress s)
        {
            for(int i=0;i<2;i++)
            {
                bool show=s.order>0 && !s.orderPacked && TownOrders.Place(s.order)==nearTown && Kind(s.order)==i+1;
                if(!show)
                {
                    if(orderProps[i] && orderProps[i].gameObject.activeSelf) orderProps[i].gameObject.SetActive(false);
                    continue;
                }
                var pos=StandAt(townDay.targets[i]);
                if (!orderProps[i])
                {
                    var root=orderProps[i]=Part(neighbourhood,"Mission",pos);
                    if (i==0)
                    {
                        Cube(root,0x684121,0,.26f,0,.76f,.48f,.54f);
                        Cube(root,0xad6931,0,.54f,0,.8f,.14f,.58f);
                        for(int sign=-1;sign<=1;sign+=2)
                            Cube(root,0xffcb45,sign*.246f,.34f,0,.08f,.57f,.62f);
                        Cube(root,0x6ff3ed,0,.43f,.31f,.14f,.16f,.06f,true);
                    }
                    else
                    {
                        int coat=nearTown%2==0?0xda772f:0x9898ae;
                        Cube(root,0x97633a,0,.16f,0,.98f,.3f,.86f);
                        Cube(root,0xf5c679,0,.31f,0,1.04f,.084f,.92f);
                        Cube(root,coat,0,.53f,0,.59f,.51f,.53f);
                        Cube(root,0xffe6c6,0,.436f,.27f,.41f,.19f,.108f);
                        Cube(root,0x35222e,0,.507f,.33f,.097f,.067f,.05f);
                        for(int sign=-1;sign<=1;sign+=2)
                        {
                            Cube(root,coat,sign*.206f,.824f,.07f,.146f,.192f,.22f);
                            Cube(root,0x181a32,sign*.156f,.6f,.269f,.059f,.087f,.028f);
                        }
                    }
                    Cube(root,0xffca36,0,1.46f,0,.125f,.45f,.125f,true);
                    Cube(root,0xffe994,0,1.08f,0,.137f,.137f,.137f,true);
                }
                var obj=orderProps[i];
                if (!obj.gameObject.activeSelf) obj.gameObject.SetActive(true);
                var dir=s.feet-pos;
                obj.localRotation=Quaternion.Euler(0,Atan2(dir.x,dir.z)*Rad2Deg,0);
                obj.position=pos+Vector3.up*(.025f+.022f*Sin(s.elapsed*3.1f));
            }
        }

        bool OrderNearby()
        {
            if(lanOptions!=null || townDay==null) return false;
            var s=player.State;
            if(s.order==0 || s.riding || s.balloon) return false;
            if(s.orderPacked) return ReturnTo(s.order)==nearTown && NearestShop()>=0;
            if(TownOrders.Place(s.order)!=nearTown || Kind(s.order)==0) return false;
            var target=townDay.targets[Kind(s.order)-1];
            Vector3 end=(Vector3)target+new Vector3(.5f,.5f,.5f);
            if ((s.feet-(end-Vector3.up*.5f)).sqrMagnitude>3.1f*3.1f) return false;
            for(int j=1;j<12;j++)
                if(!valley.Passage(Vector3Int.FloorToInt(Vector3.Lerp(player.Eyes,end,j/12f)))) return false;
            return true;
        }
        bool ServeOrder()
        {
            var s=player.State;
            int id=s.order;
            if(!s.orderPacked)
            {
                if(!TownOrders.Take(s,townDay,s.feet)) return false;
                OrderVisual(s);
                PointToOrder();
                Notify((Kind(id)==2?"Le petit est à l’abri dans ton panier.":"Objet retrouvé !")+"   •   Retour au marché [F2]");
            }
            else
            {
                int seat=TownOrders.Seat(TownOrders.Place(id));
                int before=TownHonours.Score(s,seat);
                if(!TownOrders.Deliver(s,player.Workshop,nearTown))
                {
                    SpeakToTrader();
                    Notify("Sac plein. Libère de la place pour "+Names[(int)Gift(id)]+", puis réessaie.");
                    return true;
                }
                ClearOrderPin();
                RenownChange(seat,before,"Mission accomplie   •   "+Title(id)+"   •   "+Amount(id)+" × "+Names[(int)Gift(id)]);
            }
            speaker.PlayOneShot(tap);
            dirty=true; SaveNow();
            return true;
        }
        void ClearOrderPin()
        {
            var s=player.State;
            if(s.markerOrigin==3) { s.marked=false; s.markerOrigin=0; }
        }
        void PointToOrder()
        {
            var s=player.State;
            if(s.order==0) return;
            int town=TownOrders.Place(s.order);
            var p=valley.Towns[ReturnTo(s.order)].Arrival;
            if(!s.orderPacked)
            {
                if(nearTown==town && townDay!=null) p=townDay.targets[Kind(s.order)-1];
                else p=new Valley.TownDay(valley,town).targets[Kind(s.order)-1];
            }
            s.marked=true; s.markerOrigin=3; s.markerX=p.x; s.markerZ=p.z;
        }
        void MarkOrder()
        {
            if(player.State.order==0) return;
            PointToOrder();
            dirty=true; Play(); SaveNow();
        }
        void StartOrder()
        {
            var s=player.State;
            int id=Id(townFocus,orderRow);
            if(townFocus!=nearTown || s.balloon || s.riding || valley.TownAt(FloorToInt(s.feet.x),FloorToInt(s.feet.z))!=nearTown ||
                valley.Towns[townFocus].Range(FloorToInt(s.feet.x),FloorToInt(s.feet.z))>valley.Towns[townFocus].Radius ||
                Abs(s.feet.y-valley.Towns[townFocus].floor)>42 || !TownOrders.Accept(s,nearTown,id))
            { Notify("Accepte la mission sur place et à pied.");return; }
            MarkOrder();
            Notify((Kind(id)==0?"Colis confié. Rejoins "+valley.Towns[ReturnTo(id)].Name:"Suis le repère doré")+"   •   F2 sur place");
        }
        void DropOrder()
        {
            if(!confirmDrop) { confirmDrop=true; return; }
            Drop(player.State); ClearOrderPin();
            confirmDrop=false; dirty=true; SaveNow();
            Notify("Mission rendue. Tu pourras la reprendre ici.");
        }
        void OpenOrders(int town)
        {
            if(lanOptions!=null || (uint)town>=Valley.TownCount) return;
            townFocus=town; confirmDrop=false;
            int id=player.State.order;
            orderRow=id>0 && TownOrders.Place(id)==town ? Kind(id) : 0;
            if(id==0) while(orderRow<2 && Done(player.State,Id(town,orderRow))) orderRow++;
            ShowTrailScreen(ScreenMode.Missions);
        }
        void MissionKeys()
        {
            if(Input.GetKeyDown(KeyCode.Escape)) { ShowTrailScreen(ScreenMode.Towns); return; }
            if(MapPressed || Input.GetKeyDown(KeyCode.N)) { Play(); return; }
            if(Input.GetKeyDown(KeyCode.LeftArrow)) { OpenOrders((townFocus+14)%15);return; }
            if(Input.GetKeyDown(KeyCode.RightArrow)) { OpenOrders((townFocus+1)%15);return; }
            if(Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.DownArrow))
            { orderRow=(orderRow+(Input.GetKeyDown(KeyCode.UpArrow)?2:1))%3; confirmDrop=false; }
            if(Input.GetMouseButtonUp(0)) ClickMenu(overlay.ToUI(Input.mousePosition));
        }

        string OrderLine(int id)
        {
            if(Done(player.State,id)) return "Merci pour ton aide ! La récompense a été remise.";
            if(Kind(id)==0) return "Livre le colis au marché de "+valley.Towns[ReturnTo(id)].Name+".\nPrésente-le à un marchand à pied avec F2.";
            if(player.State.order==id && player.State.orderPacked)
                return (Kind(id)==1?"Objet récupéré.":"Le petit voyage dans ton panier.")+"\nRapporte-le à un marchand de "+valley.Towns[TownOrders.Place(id)].Name+" [F2].";
            return Kind(id)==1?"Cherche la malle marquée d’un point d’exclamation.\nPrends l’objet avec F2 et rapporte-le au marché.":
                "Un petit animal s’est égaré. Suis le repère doré.\nPlace-le dans ton panier avec F2, puis rentre au marché.";
        }
        void DrawOrders()
        {
            var s=player.State;
            float x=mid-376,r=x+752;
            var t=valley.Towns[townFocus];
            int id=Id(townFocus,orderRow),total=0;
            for(int j=0;j<15;j++) total+=Finished(s,j);
            Frame(x-28,48,808,617,RGB(0x102536));
            Text(x,89,"LES MISSIONS DU VAL",22,Gold,TextAnchor.MiddleLeft);
            Text(mid-20,89,total+" / 45 terminées",16,Mint);
            CraftButton(new Rect(r-241,68,124,39),"Les cités",MenuAction.Towns);
            CraftButton(new Rect(r-106,68,106,39),"Fermer",MenuAction.Play);
            Box(x,122,752,2,RGB(0x35546a));
            CraftButton(new Rect(x,140,66,40),"<",MenuAction.TownRow);
            buttons[buttons.Count-1]=(new Rect(x,140,66,40),MenuAction.TownRow,(townFocus+14)%15);
            CraftButton(new Rect(r-66,140,66,40),">",MenuAction.TownRow);
            buttons[buttons.Count-1]=(new Rect(r-66,140,66,40),MenuAction.TownRow,(townFocus+1)%15);
            Text(mid,158,t.Name+"    •    "+Finished(s,townFocus)+" / 3",24,Cream);
            for(int j=0;j<3;j++)
            {
                int k=Id(townFocus,j);
                float y=202+j*68;
                var area=new Rect(x,y,752,60);
                bool selected=orderRow==j;
                Frame(x,y,752,60,selected?RGB(0x2b5266):RGB(0x162f43));
                Box(x,y,6,60,Done(s,k)?Mint:selected?Gold:RGB(0x35546a));
                Text(x+23,y+30,Kinds[j],16,selected?Gold:Soft,TextAnchor.MiddleLeft);
                Text(x+175,y+30,Title(k),18,Cream,TextAnchor.MiddleLeft);
                Text(r-20,y+30,Done(s,k)?"Terminée":s.order==k?"En cours":Amount(k)+" × "+Names[(int)Gift(k)],16,Mint,TextAnchor.MiddleRight);
                buttons.Add((area,MenuAction.OrderPick,j));
            }
            Text(x,429,TownMarket.Guild[townFocus]+"    •    +5 à "+Valley.TownNames[TownOrders.Seat(townFocus)],17,Gold,TextAnchor.MiddleLeft);
            Text(r,429,Amount(id)+" × "+Names[(int)Gift(id)],16,Mint,TextAnchor.MiddleRight);
            Text(x,482,OrderLine(id),18,Cream,TextAnchor.MiddleLeft);
            Text(x,543,Time.time<toastUntil?toast:s.order>0?"En cours   •   "+Title(s.order):"Une mission à la fois   •   À accepter sur place, à pied.",15,Soft,TextAnchor.MiddleLeft);
            if(s.order==id)
            {
                CraftButton(new Rect(x,580,314,48),confirmDrop?"Confirmer l’abandon":"Rendre la mission",MenuAction.OrderDrop);
                CraftButton(new Rect(x+329,580,423,48),"Suivre le repère",MenuAction.OrderMark,true,true);
            }
            else if(s.order>0) CraftButton(new Rect(x,580,752,48),"Voir ma mission en cours",MenuAction.OrderActive,true,true);
            else if(nearTown!=townFocus) CraftButton(new Rect(x,580,752,48),"Repérer "+t.Name,MenuAction.MarkTown,true,true);
            else CraftButton(new Rect(x,580,752,48),Done(s,id)?"Déjà terminée":"Accepter et suivre",MenuAction.OrderStart,!Done(s,id),true);
        }
    }
}
