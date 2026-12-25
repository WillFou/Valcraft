using UnityEngine;
using static UnityEngine.Mathf;
using static Valcraft.Palette;

namespace Valcraft
{
    public sealed partial class Game
    {
        const string TownProtection="Site protégé   •   Construction et minage interdits";
        bool RefuseTownEdit(Vector3Int p)
        {
            if (!valley.InSettlement(p) && !valley.RoadProtected(p) && !valley.BlackrockCell(p)) return false;
            Notify(TownProtection);
            return true;
        }

        int nearTown=-1,townFocus,townStall=-1;
        bool InTownBook=>mode==ScreenMode.Escorts || mode==ScreenMode.Renown || mode==ScreenMode.RoadSign || mode==ScreenMode.Caravan || mode==ScreenMode.Missions || mode==ScreenMode.Conversation || mode==ScreenMode.Towns || mode==ScreenMode.Barter;
        bool KnownTown(int id)=>(player.State.townsSeen&(1<<id))!=0;
        bool TownTour
        {
            get
            {
#if UNITY_EDITOR
                return player.State.townTour && !Adventure;
#else
                return false;
#endif
            }
        }
        int NearestShop()
        {
            if (nearTown<0 || lanOptions!=null) return -1;
            var city=valley.Towns[nearTown];
            for (int i=0;i<city.Shops;i++)
                if(AtTrail(city.Counter(i),3.7f)) return i;
            return -1;
        }
        bool SpeakToTrader()
        {
            int stall=NearestShop();
            if (stall<0) return false;
            if (player.State.riding || player.State.balloon) { Notify("Descends pour parler au marchand."); return true; }
            townFocus=nearTown; townStall=stall;
            ShowTrailScreen(ScreenMode.Barter);
            return true;
        }

        void OpenTownBook()
        {
            if (lanOptions!=null) return;
            if(nearTown>=0) townFocus=nearTown;
            townStall=-1;
            ShowTrailScreen(ScreenMode.Towns);
        }
        void TownInput()
        {
            if (mode==ScreenMode.Escorts) { GuardKeys();return; }
            if (mode==ScreenMode.Renown) { RenownKeys();return; }
            if (Input.GetKeyDown(KeyCode.D)) { OpenEscorts(); return; }
            if (Input.GetKeyDown(KeyCode.P)) {OpenRenown(mode==ScreenMode.Conversation?nearTown:townFocus); return;}
            if (mode==ScreenMode.RoadSign || mode==ScreenMode.Caravan) { RoadInput(); return; }
            if (mode==ScreenMode.Missions) { MissionKeys(); return; }
            if ((mode==ScreenMode.Towns || mode==ScreenMode.Barter) && Input.GetKeyDown(KeyCode.N)) { OpenOrders(townFocus); return; }
            if (mode==ScreenMode.Conversation)
            {
                if(Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.F2)) { Play(); return; }
                if (Input.GetKeyDown(KeyCode.LeftArrow)) topic=(topic+2)%3;
                if (Input.GetKeyDown(KeyCode.RightArrow)) topic=(topic+1)%3;
                if (Input.GetMouseButtonUp(0)) ClickMenu(overlay.ToUI(Input.mousePosition));
                return;
            }
            if (MapPressed) { Play(); return; }
            if (Input.GetKeyDown(KeyCode.Escape)) { if(mode==ScreenMode.Barter) Play(); else OpenMap(); return; }
            if (mode==ScreenMode.Barter && Input.GetKeyDown(KeyCode.F2)) { Play(); return; }
            if (mode==ScreenMode.Towns)
            {
                if (Input.GetKeyDown(KeyCode.LeftArrow)) townFocus=(townFocus+14)%15;
                if (Input.GetKeyDown(KeyCode.RightArrow)) townFocus=(townFocus+1)%15;
            }
            if (Input.GetMouseButtonUp(0)) ClickMenu(overlay.ToUI(Input.mousePosition));
        }
        void MarkTown()
        {
            var s=player.State; var goal=valley.Towns[townFocus];
            s.marked=true; s.markerOrigin=0; s.markerX=goal.x; s.markerZ=goal.z-5;
            Play(); dirty=true; SaveNow();
            Notify(goal.Name+"   •   Suis le repère doré jusqu’au marché.");
        }
        void VisitTown()
        {
            if (mode!=ScreenMode.Towns || (!TownTour && !KnownTown(townFocus))) return;
            var t=valley.Towns[townFocus];
            for(int k=0;k<81;k++)
            {
                var p=k==0?t.Arrival:t.Point((k-1)%9-4,(k-1)/9-9);
                var point=StandAt(p);
                if (player.Blocked(point) || valley.Passage(p-Vector3Int.up) || valley.Get(p-Vector3Int.up)==Block.Magma) continue;
                var s=player.State;
                player.Home();
                s.feet=point; s.yaw=-90; s.pitch=0;
                if (s.markerX==t.x && s.markerZ==t.z-5) s.marked=false;
                skyDestination=0; guiding=false;
                RestDragon(); Survey(); VisitBiome(); dirty=true; Play(); SaveNow();
                return;
            }
            Notify("Il faut dégager une place devant le marché.");
        }
        void TownExchange(int slot)
        {
            int seat=TownOrders.Seat(townFocus);
            int before=TownHonours.Score(player.State,seat);
            if((uint)slot>=4 || (uint)townFocus>=15) return;
            var price=TownMarket.Deal(player.State,townFocus,slot);
            if(mode!=ScreenMode.Barter || nearTown!=townFocus || townStall<0 || NearestShop()!=townStall ||
                player.State.riding || !TownMarket.Exchange(player.State,player.Workshop,townFocus,slot)) return;
            player.CheckSelection();
            dirty=true; speaker.PlayOneShot(tap);
            SaveNow();
            RenownChange(seat,before,price.Plan?"Plan appris   •   O puis Cités":Adventure?
                "+"+price.amount+"   "+Names[(int)price.gift]:"Troc enregistré   •   Matériaux illimités");
        }
    }
}
