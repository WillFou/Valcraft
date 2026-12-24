using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Valcraft.Palette;

namespace Valcraft
{
    public sealed partial class Game
    {
        sealed class WagonView
        {
            public Transform root;
            public Transform[] parts;
            public TradeWagon shape;
            public int seat;
        }
        readonly List<Mesh> wagonMeshes=new();
        readonly List<WagonPose> travellers=new();
        readonly WagonView[] coaches=new WagonView[3];
        CaravanLine[] services;
        int merchantFrom,merchantTo;
        Valley.TradeRoad signRoad;
        int signAt,signGoal;
        static readonly string[] drivers={"Malo","Olga","Zéphyr","Capucine","Ilan","Mona","Balto","Lila","Éloi","Pio","Alma","Bruno","Hermine","Suzon","Tao"};
        void ClearWagons()
        {
            foreach(var mesh in wagonMeshes) if(mesh) Destroy(mesh);
            wagonMeshes.Clear();travellers.Clear();
            ClearGuardView();
            System.Array.Clear(coaches,0,coaches.Length);
            services=null; signRoad=null;
        }
        WagonView BuildWagon(int seat)
        {
            EnsureFlyerMaterial();
            var shape=new TradeWagon(seat);
            var view=new WagonView{shape=shape,seat=seat,root=Part(trailRoot,"Caravane",Vector3.zero),
                parts=new Transform[shape.pivots.Length]};
            for(int j=0;j<view.parts.Length;j++)
            {
                var joint=view.parts[j]=Part(view.root,"Attelage",shape.pivots[j]);
                var geo=new DragonGeometry();
                foreach(var b in shape.boxes) if(j==b.joint)
                    geo.Box(b.center,b.size.x,b.size.y,b.size.z,b.color,false,b.glow);
                var mesh=JointMesh(geo,"Caravane");
                wagonMeshes.Add(mesh);Dress(joint,mesh);
            }
            return view;
        }
        void DriveCaravans()
        {
            travellers.Clear();
            var s=player.State;
            var feet=s.feet;
            int x=FloorToInt(feet.x),z=FloorToInt(feet.z);
            if(feet.y<132 && valley.Roads!=null && valley.Roads.WithinSight(x,z))
            {
                if(services==null)
                {
                    services=new CaravanLine[15];
                    for(int i=0;i<15;i++) services[i]=new CaravanLine(valley.Roads,i,TownOrders.To[i]);
                }
                foreach(var line in services) line.Nearby(valley,s.elapsed,feet,travellers);
            }
            bool priority=!OnPatrol && ContinueTeam();
            if(OnPatrol)
            {
                SamplePatrol();
                if(guardVisible)
                {
                    priority=true;
                    travellers.Insert(0,protectedCart);
                }
            }
            // One nearby team per house. Do not put two wagons in the same lane at a crossing.
            int kept=0;
            for(int j=0;j<travellers.Count && kept<3;j++)
            {
                int best=j;
                for(int k=j+1;k<travellers.Count && !(priority && j==0);k++)
                    if((travellers[k].pos-feet).sqrMagnitude<(travellers[best].pos-feet).sqrMagnitude) best=k;
                var pose=travellers[best];
                travellers[best]=travellers[j];
                int seat=TownOrders.Seat(pose.from);
                bool overlap=false;
                for(int k=0;k<kept;k++)
                    if((travellers[k].pos-pose.pos).sqrMagnitude<25 || TownOrders.Seat(travellers[k].from)==seat) overlap=true;
                if(overlap) continue;
                travellers[kept++]=pose;
                var cart=coaches[seat]??=BuildWagon(seat);
                bool hidden=!cart.root.gameObject.activeSelf;
                if(hidden) cart.root.gameObject.SetActive(true);
                var turn=Quaternion.Euler(0,pose.heading,0);
                if(!hidden && (cart.root.position-pose.pos).sqrMagnitude<9)
                    turn=Quaternion.RotateTowards(cart.root.rotation,turn,Time.deltaTime*320);
                cart.root.SetPositionAndRotation(pose.pos,turn);
                for(int i=1;i<cart.parts.Length;i++)
                    cart.parts[i].localRotation=Quaternion.Euler(cart.shape.Pitch(i,pose.run),0,0);
            }
            if(travellers.Count>kept) travellers.RemoveRange(kept,travellers.Count-kept);
            if(priority)
            {
                // Still let F2 reach the closest driver at a junction.
                for(int j=1;j<kept;j++)
                    if((travellers[j].pos-feet).sqrMagnitude<(travellers[0].pos-feet).sqrMagnitude)
                    { var first=travellers[0];travellers[0]=travellers[j];travellers[j]=first; }
            }
            DrawGuardActors(priority && OnPatrol);
            for(int i=0;i<coaches.Length;i++) if(coaches[i]!=null)
            {
                bool active=false;
                foreach(var p in travellers) if(TownOrders.Seat(p.from)==i) active=true;
                if(!active && coaches[i].root.gameObject.activeSelf) coaches[i].root.gameObject.SetActive(false);
            }
        }
        bool ByMerchant()=>travellers.Count>0 && (travellers[0].pos-player.State.feet).sqrMagnitude<5.2f*5.2f;
        bool AtBoard()
        {
            var feet=player.State.feet;
            var e=valley.StreetAt(FloorToInt(feet.x),FloorToInt(feet.z),5,out int d,out _);
            if(e==null) return false;
            for(int k=d-4;k<=d+4;k++)
            {
                if(!e.Board(k)) continue;
                var post=e.Cell(valley,k,2)+Vector3Int.up;
                if((StandAt(post)-feet).sqrMagnitude>4.5f*4.5f || valley.Get(post)!=Block.Cedar) continue;
                signRoad=e;signAt=k; return true;
            }
            return false;
        }
        string RoadHint()
        {
            if(lanOptions!=null || player.State.riding || player.State.balloon) return null;
            if(ByMerchant()) return "F2   •   "+drivers[travellers[0].from]+"   ·   Marchand ambulant";
            return AtBoard()?"F2   •   Lire le panneau des routes":null;
        }
        int GuidedMarket()
        {
            var s=player.State;
            return s.marked?valley.TownAt(s.markerX,s.markerZ):-1;
        }
        bool RoadAction()
        {
            if(lanOptions!=null || player.State.riding || player.State.balloon) return false;
            if(ByMerchant())
            {
                merchantFrom=travellers[0].from;merchantTo=travellers[0].to;
                ShowTrailScreen(ScreenMode.Caravan);return true;
            }
            if(!AtBoard()) return false;
            signGoal=GuidedMarket();
            if(signGoal<0) signGoal=signRoad.stop;
            ShowTrailScreen(ScreenMode.RoadSign);return true;
        }
        void RoadInput()
        {
            if(Input.GetKeyDown(KeyCode.F2) || Input.GetKeyDown(KeyCode.Escape)) {Play();return;}
            if(mode==ScreenMode.RoadSign)
            {
                if(Input.GetKeyDown(KeyCode.LeftArrow)) signGoal=(signGoal+14)%15;
                if(Input.GetKeyDown(KeyCode.RightArrow)) signGoal=(signGoal+1)%15;
            }
            if(Input.GetMouseButtonUp(0)) ClickMenu(overlay.ToUI(Input.mousePosition));
        }
        void CartExchange(int row)
        {
            if(mode!=ScreenMode.Caravan || !ByMerchant() || travellers[0].from!=merchantFrom || travellers[0].to!=merchantTo) return;
            int seat=TownOrders.Seat(merchantFrom);
            int before=TownHonours.Score(player.State,seat);
            if(!TownMarket.OnRoad(player.State,player.Workshop,merchantFrom,row)) return;
            dirty=true; SaveNow();
            RenownChange(seat,before,"Échange conclu avec "+drivers[merchantFrom]+".");
        }
        void DrawRoadScreen()
        {
            bool shop=mode==ScreenMode.Caravan;
            float x=mid-344,r=x+688;
            Frame(x-26,123,740,475,RGB(0x102536));
            Text(x,164,shop?"LA CARAVANE":"LES ROUTES COMMERCIALES",23,Gold,TextAnchor.MiddleLeft);
            CraftButton(new Rect(r-130,144,130,38),"Fermer [F2]",MenuAction.Play);
            Box(x,203,688,2,RGB(0x35546a));
            if(shop)
            {
                Text(x,234,drivers[merchantFrom]+"     •     "+valley.Towns[merchantFrom].Name+"  →  "+valley.Towns[merchantTo].Name,20,Cream,TextAnchor.MiddleLeft);
                Text(x,279,"TU DONNES",14,Soft,TextAnchor.MiddleLeft);
                Text(x+248,279,"TU REÇOIS",14,Soft,TextAnchor.MiddleLeft);
                for(int i=0;i<3;i++)
                {
                    var p=TownMarket.Cart(merchantFrom,i);
                    float y=302+i*73;
                    Frame(x,y,688,63,RGB(0x1b394c));
                    Text(x+18,y+31,p.quantity+" × "+Names[(int)p.cost],18,Cream,TextAnchor.MiddleLeft);
                    Text(x+248,y+31,p.amount+" × "+Names[(int)p.gift],18,Mint,TextAnchor.MiddleLeft);
                    var button=new Rect(r-139,y+12,126,37);
                    bool pay=player.Workshop.Has(p.cost,p.quantity),space=player.Workshop.CanCollect(p.gift,p.amount);
                    CraftButton(button,!pay?"Manque":!space?"Sac plein":"Troquer",MenuAction.CartBuy,pay && space,true);
                    if(pay && space) buttons[buttons.Count-1]=(button,MenuAction.CartBuy,i);
                }
                Text(x,555,Time.time<toastUntil?toast:"Une escorte pour la prochaine étape ?",15,Mint,TextAnchor.MiddleLeft);
                CraftButton(new Rect(r-241,534,241,40),OnPatrol?"Escorte en cours":"Escorter ce chariot",MenuAction.Escorts,true,true);
                return;
            }
            Text(mid,238,"Choisis un marché pour suivre la route",19,Soft);
            CraftButton(new Rect(x,268,62,43),"<",MenuAction.SignPrev);
            CraftButton(new Rect(r-62,268,62,43),">",MenuAction.SignNext);
            Text(mid,289,valley.Towns[signGoal].Name,26,Cream);
            int direction=signRoad.Towards(signGoal);
            string way=signRoad.eastWest?(direction*signRoad.dx>0?"Est":"Ouest"):(direction*signRoad.dz>0?"Nord":"Sud");
            Text(mid,357,way+"    •    "+signRoad.Miles(signAt,signGoal)+" m jusqu’à la porte",21,Gold);
            Text(mid,412,"Sur la chaussée, le losange doré indique la direction à prendre.\nÀ chaque croisement, suis la nouvelle direction.",17,Cream);
            CraftButton(new Rect(x,489,334,47),"Carte",MenuAction.Map);
            CraftButton(new Rect(x+352,489,336,47),"Guider jusqu’au marché",MenuAction.SignMark,true,true);
        }
        void VisitConvoy()
        {
            if(!TownTour || mode!=ScreenMode.Towns) return;
            var lane=valley.Roads.gates[townFocus].lanes[0];
            var line=new CaravanLine(valley.Roads,townFocus,TownOrders.To[townFocus]);
            var p=StandAt(lane.Cell(valley,9,-1)+Vector3Int.up);
            var s=player.State;
            if(player.Blocked(p)) {Notify("Accès occupé. Choisis une autre étape.");return;}
            player.Home(); s.feet=p;s.yaw=-68;s.pitch=4;
            s.elapsed+=line.Period-(s.elapsed+line.Offset)%line.Period+1;
            RestDragon();Survey();VisitBiome();dirty=true;Play();AnimateRoute();SaveNow();
            Notify("F2   •   Troquer avec la caravane ou lire un panneau");
        }
    }
}
