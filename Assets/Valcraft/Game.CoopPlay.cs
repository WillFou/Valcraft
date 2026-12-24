using UnityEngine;
using static UnityEngine.Mathf;
using static Valcraft.Palette;

namespace Valcraft
{
    public sealed partial class Game
    {
        Transform otherDragon,otherHead,peerSkiff;
        readonly Transform[] otherWings=new Transform[2],otherTail=new Transform[5];
        int seedIndex,chestOffset;
        float mapRefresh;
        Vector3Int previousStore;
        Block CoopSeed => (Block)((int)Block.Wheat+seedIndex);

        Chest TargetStore()
        {
            if (!targeting || valley.Get(hit)!=Block.Chest || valley.IsLocked(hit)) return null;
            if (previousStore!=hit) { previousStore=hit; chestOffset=0; }
            return valley.PreviewChest(hit);
        }
        Block StoreItem(Chest store)
        {
            for (int i=0;i<Explorer.Slots;i++)
            {
                int slot=1+(chestOffset+i)%Explorer.Slots;
                if (store.stock[slot]>0) return (Block)slot;
            }
            return Block.Air;
        }
        void SendOrder(Order action,Block item=Block.Air,int option=0)
        {
            var c=action==Order.Build?adjacent:hit;
            var order=new LanPacket(LanOp.Order,c.x,c.y,c.z,(int)action,action==Order.Beacon?option:(int)item);
            if (lanOptions.host)
            {
                if (CoopAction(order,false)) speaker.PlayOneShot(tap,.45f);
                else Notify("Action impossible • vérifie le sac, la cible et l’espace");
            }
            else if (LanSend(CoopPose())) LanSend(order);
        }
        void UpdateCoop()
        {
            if (Input.GetKeyDown(KeyCode.F12)) { StopLan(); Quit(); return; }
            if (Input.GetKeyDown(KeyCode.F10)) SelectGraphics((graphicsQuality+1)%4);
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (coopMap || coopBags) { coopMap=coopBags=false; LanPause(false); }
                else LanPause(!lanPaused);
            }
            if (!lanReady) return;
            float dt=Min(Time.deltaTime,.08f);
            AdvanceCoop(dt);
            if (!lanPaused && MapPressed)
            {
                coopBags=false;
                LanPause(false);
                coopMap=!coopMap;
                if (coopMap) { PaintMap(); mapRefresh=Time.unscaledTime+2; }
            }
            if (!lanPaused && Input.GetKeyDown(KeyCode.I))
            {
                coopMap=false;
                coopBags=!coopBags;
                if (coopBags) { openChest=null; PrepareBag(); }
                LanPause(false);
            }
            else if (!lanPaused && coopBags)
            {
                BagKeys();
                if (Input.GetMouseButtonUp(0)) ClickMenu(overlay.ToUI(Input.mousePosition));
            }
            if (coopMap && Input.GetKeyDown(KeyCode.Tab)) ZoomMap();
            if (coopMap && Time.unscaledTime>=mapRefresh) { PaintMap(); mapRefresh=Time.unscaledTime+2; }
            bool playing=!lanPaused && !coopBags && !coopMap;
            var state=player.State;
            bool shift=Input.GetKey(KeyCode.LeftShift);
            if (playing)
            {
                state.yaw=Repeat(state.yaw+Input.GetAxisRaw("Mouse X")*2.15f,360);
                state.pitch=Clamp(state.pitch-Input.GetAxisRaw("Mouse Y")*2.15f,-89.5f,89.5f);
                if (Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.P))
                {
                    bool port=Input.GetKeyDown(KeyCode.P);
                    var to=StandAt(valley.Pier);
                    if (state.riding) Notify("H pour descendre avant le voyage");
                    else if (port && (player.Blocked(to) || !player.Blocked(to-Vector3.up*.03f))) Notify("Ponton occupé");
                    else
                    {
                        EndVoyage();
                        player.Home();
                        if (port) { state.feet=to; state.yaw=90; }
                    }
                }
                if (Input.GetKeyDown(KeyCode.N)) SendOrder(Order.Beacon,option:0);
                if (Input.GetKeyDown(KeyCode.F1))
                {
                    wreckChoice=wreckChoice%3+1;
                    SendOrder(Order.Beacon,option:wreckChoice);
                }
                if (Input.GetKeyDown(KeyCode.Delete)) SendOrder(Order.Beacon,option:4);
                if (Input.GetKeyDown(KeyCode.V) && !state.riding && Time.unscaledTime>=awaitingLine)
                {
                    awaitingLine=Time.unscaledTime+1;
                    SendOrder(hookTime>=0?Order.Reel:Order.Cast);
                }
                if (Input.GetKeyDown(KeyCode.B))
                {
                    if (sailing) EndVoyage();
                    else if (!LaunchBoat()) Notify("Regarde vers l’eau libre depuis la rive");
                }
                if (Input.GetKeyDown(KeyCode.H) && !sailing) SendOrder(Order.Mount);
                var input=new Vector3(Key(KeyCode.D)-Key(KeyCode.Q,KeyCode.A),Key(KeyCode.Space)-Key(KeyCode.LeftControl,KeyCode.C),Key(KeyCode.Z,KeyCode.W)-Key(KeyCode.S));
                if (sailing) Sail(input,shift,dt);
                else player.Step(input,shift,Input.GetKeyDown(KeyCode.Space),dt);
            }
            eye.transform.SetPositionAndRotation(player.Eyes,player.Rotation);
            OceanTick(dt);
            CoopActors(dt);
            if (lan!=null && lan.Connected && (!lanOptions.host || lanPublished) && Time.unscaledTime>=lanNextPose)
            { lanNextPose=Time.unscaledTime+.075f; LanSend(CoopPose()); }
            if (!playing || state.riding || sailing)
            { focusBox.SetActive(false); targeting=false; waitForRelease=true; return; }
            targeting=player.Cast(player.Eyes,eye.transform.forward,out hit,out adjacent);
            focusBox.SetActive(targeting);
            if (targeting) focusBox.transform.position=(Vector3)hit+Vector3.one*.5f;
            SelectLanBlock();
            if (Input.GetKeyDown(KeyCode.G))
            {
                seedIndex=(seedIndex+1)%3;
                if (shortcutsHidden) Notify("Culture   •   "+Names[(int)CoopSeed]);
            }
            if (Input.GetKeyDown(KeyCode.J))
            {
                foreach (var food in Treats) if (player.Workshop.Count(food)>0) { SendOrder(Order.Feed,food); return; }
                Notify("Cultive des légumes pour ton dragon");
                return;
            }
            if (Input.GetKeyDown(KeyCode.K)) { SendOrder(Order.MakeChest); return; }
            if (!Input.GetMouseButton(0) && !Input.GetMouseButton(1)) waitForRelease=false;
            if (!targeting) return;
            Chest store=TargetStore();
            if (store!=null)
            {
                if (Input.GetKeyDown(KeyCode.Tab)) chestOffset=(int)StoreItem(store)%Explorer.Slots;
                if (Input.GetKeyDown(KeyCode.F2))
                { SendOrder(shift?Order.Deposit:Order.Withdraw,shift?player.Selected:StoreItem(store)); return; }
            }
            if (Input.GetKeyDown(KeyCode.F4))
            {
                var field=plots.Find(q=>q.ground==hit);
                SendOrder(field==null?Order.Sow:field.mature?Order.Harvest:Order.Water,CoopSeed);
                return;
            }
            if (!waitForRelease && Time.unscaledTime>=lanNextEdit && (Input.GetMouseButton(0)||Input.GetMouseButton(1)))
            {
                lanNextEdit=Time.unscaledTime+.19f;
                if (Input.GetMouseButton(0)) SendOrder(Order.Mine);
                else SendOrder(Order.Build,player.Selected);
            }
        }
        void CoopActors(float dt)
        {
            wingTime+=dt*5;
            wyrm.gameObject.SetActive(Drake.Hatched);
            if (Drake.Hatched)
            {
                if (!player.State.riding)
                    wyrm.SetPositionAndRotation(CompanionSpot(false)+Vector3.up*Sin(wingTime)*.14f,Quaternion.Euler(0,player.State.yaw+90,0));
                PoseDragon();
                if (player.State.riding) RideCamera();
            }
            bool show=lanPeerPresent && lanReady;
            if (show && peerBoat && !peerSkiff)
            {
                var own=skiff;
                MakeBoat();
                peerSkiff=skiff; skiff=own;
            }
            if (peerSkiff)
            {
                peerSkiff.gameObject.SetActive(show && peerBoat);
                peerSkiff.SetPositionAndRotation(lanAvatar.position,lanAvatar.rotation);
            }
            otherDragon.gameObject.SetActive(show && partner.dragon.Hatched);
            if (!show || !partner.dragon.Hatched) return;
            var rot=Quaternion.Euler(0,lanPeerYaw,0);
            Vector3 offset=partner.riding?Vector3.up*.83f:rot*new Vector3(-3.2f,2,1.4f);
            otherDragon.SetPositionAndRotation(lanAvatar.position+offset+Vector3.up*Sin(wingTime)*.12f,rot);
            if (partner.riding) lanAvatar.position=lanPeerFeet+Vector3.up*1.35f;
            otherDragon.localScale=Vector3.one*(partner.riding?1.18f:.48f+partner.dragon.meals*.19f);
            otherHead.localRotation=Quaternion.Euler(Sin(wingTime)*5,0,0);
            for (int i=0;i<2;i++) otherWings[i].localRotation=Quaternion.Euler(0,0,(i==0?-1:1)*Sin(wingTime)*31);
            for (int i=0;i<5;i++) otherTail[i].localRotation=Quaternion.Euler(0,Sin(wingTime*.5f-i*.55f)*13,0);
        }
        string CoopPetLabel(Dragon pet) => !pet.Hatched?"Éclosion dans "+CeilToInt(Dragon.HatchTime-pet.age)+" s":
            pet.Adult?"Adulte   •   H   Chevaucher":$"J   Nourrir   {pet.meals} / 3";
        void DrawCoopHud()
        {
            if (UnderWater) Box(0,-720,uiWidth,2160,new Color(.02f,.42f,.61f,.26f));
            if (coopMap && lanReady && !lanPaused) { DrawMap(); return; }
            if (coopBags && lanReady && !lanPaused)
            {
                Frame(mid-408,56,816,609,Ink);
                Text(mid,100,"SACS DE L’EXPÉDITION     •     I pour fermer",23,Gold);
                DrawBagContents();
                return;
            }
            string status=lanProblem ?? (lanSnapshot?"Synchronisation…":lanPeerPresent?"À deux   •   "+RoundToInt(Vector3.Distance(lanPeerFeet,player.State.feet))+" m":lan?.Status ?? "Hors connexion");
            bool compact=shortcutsHidden && lanReady && !lanPaused;
            if (compact)
            {
                DrawLanStatus(status);
                if (Time.time<toastUntil) HudLine(toast);
                DrawPerformanceHud();
            }
            else
            {
                Frame(mid-354,15,708,95,Glass);
                Text(mid,36,(lanOptions.host?"AVENTURE   •   HÔTE":"AVENTURE   •   INVITÉ")+"     "+status,18,Gold);
                Text(mid,65,"I   Sacs     M   Carte     P   Port     B   Barque     R   Départ     F10   Qualité     F12   Quitter",15,Cream);
                Text(mid,90,save.Error ?? (CoopPetLabel(Drake)+(lanOptions.host?"     •     F5   Sauvegarder":"     •     Sauvegarde chez l’hôte")),16,Mint);
                if (lanPaused || !lanReady) { Banner(355,lanPaused?"Échap   Reprendre     F12   Quitter":"Attente de l’hôte   •   F12 pour quitter"); return; }
                if (Time.time<toastUntil) Banner(148,toast);
            }
            SharedVoyageHud();
            if (!sailing && !player.State.riding)
            {
                Box(mid-9,359,18,2,Color.white); Box(mid-1,351,2,18,Color.white);
                var c=TargetStore();
                if (c!=null)
                {
                    Block pick=StoreItem(c);
                    Banner(528,pick==Block.Air?"Coffre vide":Names[(int)pick]+" × "+c.stock[(int)pick]+"    •    Tab   Suivant");
                    Banner(575,"F2   Prendre un objet     •     Maj + F2   Déposer la sélection");
                }
                else if (targeting)
                {
                    Plot f=plots.Find(q=>q.ground==hit);
                    if (f!=null) Banner(563,Names[(int)f.crop]+"   •   "+(f.mature?"F4   Récolter":f.watered?"Arrosé   •   Stade "+f.Stage+" / 3":"F4   Arroser"));
                }
            }
            if (compact)
            {
                if (!sailing && !player.State.riding) DrawQuickBar();
                return;
            }
            if (!sailing && !player.State.riding)
            {
                string material=player.Workshop.Available(player.Selected)
                    ? Names[(int)player.Selected]+" × "+player.Workshop.Count(player.Selected) : "Sac vide";
                HudLine(material+"    •    G   "+Names[(int)CoopSeed]+"    •    F4   Cultures    •    K   Fabriquer un coffre    •    F2   Coffre",614);
                DrawFullBar();
                return;
            }
            Frame(mid-333,622,666,80,Glass);
            Text(mid,645,"1 à 0   •   "+Names[(int)player.Selected]+" × "+player.Workshop.Count(player.Selected)+"     •     G   "+Names[(int)CoopSeed],17,Gold);
            Text(mid,677,player.State.riding?"H   Descendre   •   Espace   Monter   •   C   Descendre en vol":
                "B   Plonger     •     F1   Épave suivante     •     V   Pêcher     •     N   Balise",15,Cream);
        }
    }
}
