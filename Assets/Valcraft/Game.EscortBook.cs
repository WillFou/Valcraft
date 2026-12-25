using UnityEngine;
using static UnityEngine.Mathf;
using static Valcraft.Palette;

namespace Valcraft
{
    public sealed partial class Game
    {
        static readonly string[] formationNames={"Garde","Reconnaissance","Récupération","Parade arc-en-ciel"};
        static readonly string[] guardLegends={
            "Les grelots de la forêt","Un nuage sur les forges","Le voleur de voiles",
            "Les paniers de pommes","Du sable dans les bottes","Le secret des fourneaux",
            "La caravane des neiges","Les graines de lumière","Le sel des îles",
            "Les sacs du moulin","La source des mirages","Les trois cheminées",
            "La passe des glaces","Une lueur dans les bois","Le dernier cordage"
        };
        bool confirmGuard, fromWagon;
        int guardTown;
        WagonPose requestedWagon;
        bool GuardAccessible=>fromWagon || guardTown==0 || KnownTown(guardTown) || TownTour || nearTown==guardTown;
        int GuardDestination=>OnPatrol?Patrol.Destination:fromWagon?requestedWagon.to:TownOrders.To[guardTown];
        bool CanDepart=>!sailing && !RidingMachine && !OnWhale && !driving && !playingSong && portalClock<=0;

        void OpenEscorts()
        {
            if(lanOptions!=null || valley.Roads==null || Patrol==null) return;
            confirmGuard=false;
            fromWagon=!OnPatrol && mode==ScreenMode.Caravan && ByMerchant();
            if(fromWagon) requestedWagon=travellers[0];
            guardTown=OnPatrol?Patrol.Origin:fromWagon?requestedWagon.from:
                mode==ScreenMode.Towns || mode==ScreenMode.Barter || mode==ScreenMode.Missions?townFocus:
                nearTown>=0?nearTown:0;
            ShowTrailScreen(ScreenMode.Escorts);
        }
        void CycleGuard(int dir)
        {
            if(OnPatrol) return;
            fromWagon=false;
            guardTown=(guardTown+dir+15)%15;
            toastUntil=0;
        }
        void GuardKeys()
        {
            if(Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.D) || MapPressed) {Play();return;}
            if(Input.GetKeyDown(KeyCode.LeftArrow)) CycleGuard(-1);
            if(Input.GetKeyDown(KeyCode.RightArrow)) CycleGuard(1);
            if(Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                if(!OnPatrol) StartGuard();
                else if(Patrol.stage==GuardStage.Finish) Play();
                else MeetGuard();
                return;
            }
            if(Input.GetMouseButtonUp(0)) ClickMenu(overlay.ToUI(Input.mousePosition));
        }
        void ChangeGuardOption(bool trim)
        {
            if(mode!=ScreenMode.Escorts) return;
            if(trim)
            {
                Patrol.hideBells=!Patrol.hideBells;
                RefreshGuardTrim();
            }
            else
            {
                Patrol.quiet=!Patrol.quiet;
                if(Patrol.quiet && Patrol.Active && !Patrol.committed) { ReleaseTeam();Patrol.Cancel(); }
            }
            confirmGuard=false;dirty=true;SaveNow();
        }
        void ReleaseGuard()
        {
            if(mode!=ScreenMode.Escorts || !Patrol.Active) return;
            if(Patrol.committed && !confirmGuard) { confirmGuard=true;return; }
            ReleaseTeam();Patrol.Cancel();
            dirty=true;Play();AnimateRoute();SaveNow();
            Notify("Le marchand a repris sa route. Tu peux refaire cette escorte.");
        }
        void StartGuard()
        {
            if(mode!=ScreenMode.Escorts || OnPatrol || !GuardAccessible || !CanDepart) return;
            int id=fromWagon?RoadEscort.Service(requestedWagon):guardTown;
            var route=new CaravanLine(valley.Roads,id,TownOrders.To[id]);
            bool incoming=fromWagon && requestedWagon.run<0;
            float d=fromWagon?RoadEscort.FromGate(route,requestedWagon):9;
            if(!Patrol.Start(route,incoming,d,false))
            {
                Notify("Arrivée trop proche. Choisis un départ avec les flèches.");return;
            }
            departing=null;guardLine=route;
            checkedRoad=-1;diveWindow=guideDistance=0;lastBell=-10;
            SamplePatrol();
            if(!fromWagon && !PositionGuard())
            {
                Patrol.Cancel();
                Notify("L’accès à la porte est occupé. Choisis un autre marché.");
                return;
            }
            LaunchGuard();
        }
        void MeetGuard()
        {
            if(mode!=ScreenMode.Escorts || !Patrol.Active || !CanDepart) return;
            guideDistance=0;
            if(CartRange>12 && !PositionGuard()) {Notify("Cherche le chariot violet sur la carte.");return;}
            Patrol.Join();
            LaunchGuard();
        }
        bool PositionGuard()
        {
            // Only land on a tested road tile. Retain the current companion, journal and map pin.
            var s=player.State;
            for(int j=0;j<20;j++)
            {
                float offset=j<8?-5-j:4+j-8;
                var pose=Patrol.At(valley,guardLine,offset);
                var pos=pose.pos;
                pos.x=Floor(pos.x)+.5f; pos.z=Floor(pos.z)+.5f;
                pos.y=Round(pos.y)+.015f;
                if(!valley.CanRoll(pose) || player.Blocked(pos) || !player.Blocked(pos-Vector3.up*.08f)) continue;
                bool mount=s.riding && Drake.Adult;
                if(mount && !player.Blocked(pos+Vector3.up*3.35f)) pos.y+=3.35f;
                s.feet=pos;
                s.yaw=pose.heading; s.pitch=mount?5:1;
                s.balloon=s.flying=false;
                player.ClearFall();
                if(mount) PoseDragon(); else if(s.followDragon) RecallDragon(); else RestDragon();
                Survey(); VisitBiome();
                return true;
            }
            return false;
        }
        void LaunchGuard()
        {
            dirty=true;
            Play();
            AnimateRoute();
            SaveNow();
            Notify(player.State.riding?"Garde le clic droit enfoncé pour suivre le chariot.":
                Drake.Adult?"H pour monter sur "+PetName+"   •   Ou suis le chariot à pied.":"Suis le chariot à pied. Flèche haut pour sonner du cor.");
        }

        string EscortText(int id)
        {
            if(Patrol.friendOfChapard && TownOrders.Seat(id)==0) return "Chapard est avec nous ! Enfumard et Grappin rôdent encore.";
            if(id==0) return "Tu entends ces grelots ? Mon cheval n’en porte pas…";
            if(TownOrders.Seat(id)==0) return "Chapard collectionne les grelots. On l’entend venir de loin !";
            if(TownOrders.Seat(id)==1) return "Enfumard cache son approche. Un cri dissipera son nuage violet.";
            return "Grappin adore voler nos caisses. Gare à son premier piqué !";
        }
        void DrawGuardBook()
        {
            var e=Patrol;
            int id=guardTown;
            bool live=e.Active,done=e.stage==GuardStage.Finish;
            int province=TownOrders.Seat(id);
            float x=mid-366,r=x+732;
            Frame(x-32,44,796,632,Ink);
            Frame(x-28,48,788,624,RGB(0x152d41));
            Star(x+11,88,9,Gold);
            Text(x+34,89,"LES ESCORTES DU VAL",23,Cream,TextAnchor.MiddleLeft);
            Text(r-148,88,e.Bells+" grelot"+(e.Bells!=1?"s":""),18,Gold,TextAnchor.MiddleRight);
            CraftButton(new Rect(r-126,68,126,39),"Fermer",MenuAction.Play);
            Box(x,120,732,2,RGB(0x375469));
            if(!live && !done)
            {
                CraftButton(new Rect(x,142,51,43),"<",MenuAction.EscortPrev);
                CraftButton(new Rect(r-51,142,51,43),">",MenuAction.EscortNext);
            }
            Text(mid,151,done?"Le convoi est à l’abri !":fromWagon || live && e.shortTrip?"Au secours de "+drivers[id]:guardLegends[id],22,Gold);
            Text(mid,181,Valley.TownNames[id]+"   →   "+Valley.TownNames[GuardDestination],17,Cream);
            int legs=0;
            for(int i=0;i<15;i++)
            {
                bool cleared=(e.protectedTowns&(1<<i))!=0;
                if(cleared) legs++;
                Box(mid-149+i*20,204,17,i==id?7:4,cleared?Gold:i==id?Mint:RGB(0x43637a));
            }
            Frame(x,226,732,110,RGB(0x0d2132));
            Box(x,226,5,110,RGB(houseColor[province]));
            Text(x+20,250,drivers[id]+"   •   "+(live?e.wavesDone+" / "+e.Waves+" attaques repoussées":
                done?"Merci pour ton aide !":(e.protectedTowns&(1<<id))!=0?"Trajet déjà protégé":"Marchand ambulant"),17,Mint,TextAnchor.MiddleLeft);
            Text(x+20,280,live?GuardAdvice():done?"Tu as gagné "+(e.shortTrip?"un grelot.":"trois grelots."):EscortText(id),16,Cream,TextAnchor.MiddleLeft);
            Text(x+20,311,live?CeilToInt(e.Remaining)+" m jusqu’au relais   •   Chariot à "+RoundToInt(CartRange)+" m":
                done?"Les grelots décorent la selle de ton dragon.":
                (fromWagon?"Départ sur place":(int)RoadEscort.Leg(id)+" m   •   3 à 5 min")+"   •   "+(province==0?2:3)+" attaques   •   3 grelots",15,Gold,TextAnchor.MiddleLeft);
            Text(x,368,"En selle, maintiens le clic droit pour suivre. Clic gauche pour rugir, P pour le vent.",16,Cream,TextAnchor.MiddleLeft);
            Text(x,396,"À pied, cours près du chariot. Flèche haut pour sonner du cor.",16,Cream,TextAnchor.MiddleLeft);
            Text(x,424,"Après un vol, poursuis le dragon, effraie-le puis approche de la caisse.",16,Cream,TextAnchor.MiddleLeft);
            Text(x,452,"Arc-en-ciel et les Sept   •   V puis 1 Garde, 2 Reconnaissance, 3 Caisse, 4 Parade",15,Mint,TextAnchor.MiddleLeft);
            Box(x,474,732,2,RGB(0x375469));
            Text(x,496,legs+" / 15 départs protégés   •   "+e.rescues+" secours   •   "+e.recovered+" caisses sauvées",15,Soft,TextAnchor.MiddleLeft);
            CraftButton(new Rect(x,517,351,36),e.quiet?"Attaques libres désactivées":"Attaques libres activées",MenuAction.EscortQuiet);
            CraftButton(new Rect(x+363,517,369,36),e.Bells==0?"Selle à débloquer":(e.hideBells?"Afficher les grelots":"Retirer les grelots")+"   •   "+e.Stars+" / 3",MenuAction.EscortTrim,e.Bells>0);
            string hint=Time.time<toastUntil?toast:confirmGuard?"Les grelots déjà gagnés restent acquis.":!CanDepart?"Termine ta traversée avant de partir.":
                live?"Le marchand attend si tu t’éloignes. La partie reprend à cette étape.":
                done?"Bravo !":!GuardAccessible?"Découvre ce marché pour rejoindre son chariot.":"L’escorte ne remplace pas ta mission de marché.";
            Text(mid,579,hint,15,confirmGuard?Coral:Soft);
            if(done) CraftButton(new Rect(x,603,732,45),"Retour au jeu",MenuAction.Play,true,true);
            else if(live)
            {
                CraftButton(new Rect(x,603,320,45),!e.committed?"Passer mon chemin":confirmGuard?"Confirmer l’abandon":"Abandonner",MenuAction.EscortCancel);
                CraftButton(new Rect(x+333,603,399,45),!e.committed?"Porter secours":"Rejoindre le chariot",MenuAction.EscortReturn,CanDepart,true);
            }
            else CraftButton(new Rect(x,603,732,45),fromWagon?"Accompagner ce marchand":"Rejoindre le départ et escorter",MenuAction.EscortStart,CanDepart && GuardAccessible,true);
        }

        string GuardAdvice()
        {
            var e=Patrol;
            if(!e.committed) return "Une caravane est attaquée ! Approche et fais fuir le voleur.";
            if(CartRange>48 && !(e.Loot && GuardRange<46)) return "Le marchand t’attend. Rejoins le chariot.";
            if(e.stage==GuardStage.Crate) return "Passe près de la caisse dorée pour la rapporter.";
            if(e.stage==GuardStage.Flee) return "La voie est libre ! Reviens près du marchand.";
            if(e.stage==GuardStage.Finish) return "Le convoi est à l’abri !";
            if(e.stage==GuardStage.Road)
                return player.State.riding?"Clic droit maintenu pour suivre le chariot":Drake.Adult?"H pour monter ou suis le chariot à pied":"Reste près du chariot jusqu’au relais.";
            if(player.State.riding && GuardRange<=30 && GuardRange>21 && Drake.recharge<=0) return "P   •   Grand battement d’ailes";
            if(GuardRange>(player.State.riding?21:18)) return e.stage==GuardStage.Chase?"Rattrape le voleur de caisse !":"Approche-toi de "+raiders[(int)e.Enemy]+".";
            if(e.shoutDelay>0) return "Reprends ton souffle…";
            return player.State.riding?"Clic gauche pour rugir   •   P pour le vent":"Flèche haut pour sonner du cor";
        }

        void GuardHud()
        {
            var e=Patrol;
            if(e.stage==GuardStage.Finish)
            {
                HudLine(drivers[e.Origin]+" te remercie !   •   "+(e.shortTrip?"+1 grelot":"+3 grelots")+"   •   M puis D",40,Gold);
                return;
            }
            bool warn=e.Attack;
            bool back=CartRange>48 && !(e.Loot && GuardRange<46);
            bool target=!back && (warn || e.Loot);
            Vector3 delta=(target?GuardTarget:protectedCart.pos)-player.State.feet;
            float angle=DeltaAngle(player.State.yaw,Atan2(delta.x,delta.z)*Rad2Deg);
            string side=Abs(angle)>130?"Derrière":Abs(angle)<22?"Devant":angle>0?"Droite":"Gauche";
            string who=target?warn?raiders[(int)e.Enemy]:"Caisse":drivers[e.Origin];
            string sense=side+"   "+RoundToInt(delta.magnitude)+" m";
            if(delta.y< -10) sense+="   ↓";
            if(delta.y>10) sense+="   ↑";
            Frame(mid-232,16,464,67,Glass);
            Text(mid-217,33,who+"   •   "+sense,15,target?Gold:Mint,TextAnchor.MiddleLeft);
            Text(mid+217,33,warn?"Courage   "+CeilToInt(e.courage)+" / "+(int)e.MaxCourage:
                CeilToInt(e.Remaining)+" m au relais",14,Cream,TextAnchor.MiddleRight);
            Box(mid-216,47,432,4,RGB(0x334a6a));
            Box(mid-216,47,432*(warn?e.courage/e.MaxCourage:Clamp01(1-e.Remaining/e.length)),4,warn?Gold:Mint);
            Text(mid,66,!e.committed?"Secours   •   "+(player.State.riding?"Clic gauche pour rugir":"Flèche haut pour le cor")+"   •   M puis D":GuardAdvice(),14,Cream);
            if(target)
            {
                var point=eye.WorldToViewportPoint(GuardTarget+Vector3.up*(warn?2.45f:1.75f));
                if(point.z>1 && point.x>.02f && point.x<.98f && point.y>.22f && point.y<.76f)
                {
                    float x=point.x*uiWidth,y=360+(.5f-point.y)*Screen.height/Min(Screen.width/860f,Screen.height/720f);
                    if(y>142 && y<563)
                    {
                        for(int j=0;j<5;j++) Box(x-8+j*1.6f,y+j*2,16-j*3.2f,2,Gold);
                    }
                }
            }
            if(GuardFlying && e.committed)
                HudLine("1 Garde   2 Éclaireurs   3 Caisse   4 Parade     •     "+formationNames[(int)e.flight],137,Mint);
            else if(OnRainbow && SevenUnlocked) HudLine("V   •   Appeler les Sept",137,Mint);
        }
    }
}
