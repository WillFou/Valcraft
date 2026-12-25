using UnityEngine;
using static UnityEngine.Mathf;
using static Valcraft.Palette;

namespace Valcraft
{
    public sealed partial class Game
    {
        Texture2D atlas, logo;
        readonly Texture2D[] icons=new Texture2D[Explorer.Slots];
        Overlay overlay;
        internal static Game ActiveOverlayGame { get; private set; }
        bool hasSave;
        enum MenuAction { Noirecime, NightTrip, NightReturn, NightAdopt, NightCard, NightAim, Escorts, EscortStart, EscortPrev, EscortNext, EscortCancel, EscortQuiet, EscortReturn, EscortTrim, Renown, House, HouseTown, HousePlan, TitlePick, CartBuy, CartDemo, SignPrev, SignNext, SignMark, Orders, OrderPick, OrderStart, OrderMark, OrderDrop, OrderActive, Topic, TownTime, Towns, TownRow, TownDeal, MarkTown, VisitTown, TownSample, Habitats, HabitatBack, HabitatChoose, HabitatLook, HabitatGift, HabitatPlan,
            HabitatSample, PlanGroup, SkyPiece, SkyClose, SkyCommit, SkyReset, ChampionStart, StoryHint, StoryLess, StoryFlip, StoryTrack, Play, Controls, Quit, Home, Title, Back, Recipe, Less, More, Craft,
            Creative, Adventure, Item, Gear, Shortcut, Deposit, Take, DepositStack, TakeStack, Workshop, DragonAction, DragonName, DragonRecall, DragonGuide, Breed, Bond, Mine, SkyGuide, Book, Kingdom, FollowDragon, Ambience, Resident, Install, Ribbon, Adopt, FlyWith, Refuge, ZoomMap, ClearMark, NewWorld, Library, PreviousPage, NextPage, OpenSlot, CreateSlot, SelectMode, SaveSlot, Regions, Destination, Travel, Map, Graphics, GraphicsDistance, GraphicsPreload, GraphicsClassic, GraphicsBalanced, GraphicsUltra, GraphicsFps, GraphicsBloom, GraphicsWater, GraphicsFrameLimit, GraphicsVSync, GraphicsParticles, GraphicsWeather, Expeditions, ExpeditionBack, ExpeditionGuide, DragonBond, DragonBondBack, DragonPet, DragonPlay, DragonTreat, DragonAccessory, BuildingSelect, BuildingPreview, QuestTab, QuestTrack, QuestClaim, GraphicsDetail, GraphicsWind, GraphicsUltraPlus, GraphicsReflections, GraphicsClouds, Atlas, Waypoint, RouteTrip, RouteDeal, TrailHelp, Plumage, DockPage, Port, TradeFish, InstallDevice, Shafts, ChangeHud, FastMining, MeadowGuide, PondGuide, TrackIsle, StopIsle, HavenReturn, FlightCall, SpeciesPage, Crown, BeginRescue, SevenMap, Squad, Portal, Jump, PreviewSeven, PreviewList, TryIsland, TryScene, Listen }
        readonly System.Collections.Generic.List<(Rect bounds,MenuAction action,int index)> buttons=new();
        float uiWidth, mid;
        static readonly Color Ink=RGB(0x122637), Cream=RGB(0xfff6d4), Gold=RGB(0xffca58);
        static readonly Color Glass=new Color(.042f,.101f,.167f,.83f);

        void InitUI()
        {
            overlay=new Overlay();
            ActiveOverlayGame=this;
            for (int i=0;i<icons.Length;i++) icons[i]=Icon((Block)(i+1));
            for (int i=1;i<toolIcons.Length;i++) toolIcons[i]=ToolArt.Icon((Tool)i);
            logo=Wordmark();
        }

        void OnDestroy()
        {
            breakVisuals.Dispose();
            if (ActiveOverlayGame==this) ActiveOverlayGame=null;
            StopLan();
            terrain?.ReleaseHorizon();
            CloseWorkshop();
            ClosePort();
            CloseSanctuary();
            EndIris(false);
            CloseCity();
            foreach (var clip in bells) if (clip) Destroy(clip);
            ClearResidents();
            ClearWagons();
            if(guardHorn) Destroy(guardHorn);
            if(guardGrowl) Destroy(guardGrowl);
            if(jingle) Destroy(jingle);
            LeaveTown();
            ReleaseFlyers();
            ReleaseGraphics();
            ReleaseBuilding();
            overlay?.Dispose();
            if (mapTexture) Destroy(mapTexture);
            if (nightChart) Destroy(nightChart);
            if (detailAtlas) Destroy(detailAtlas);
            if (cloudSurface) Destroy(cloudSurface);
        }

        static Texture2D Wordmark()
        {
            // Seven columns per glyph, top row first.
            int[,] letters={
                {99,99,99,99,99,54,54,28,8},
                {28,62,99,99,99,127,99,99,99},
                {96,96,96,96,96,96,96,127,127},
                {62,127,99,96,96,96,99,127,62},
                {126,127,99,99,126,124,110,103,99},
                {28,62,99,99,99,127,99,99,99},
                {127,127,96,96,126,126,96,96,96},
                {127,127,28,28,28,28,28,28,28}
            };
            const int w=264,h=52;
            var t=new Texture2D(w,h,TextureFormat.RGBA32,false) { filterMode=FilterMode.Point };
            var pixels=new Color32[w*h];
            // Pad the top for the eight-pixel extrusion and outline lookup.
            bool[,] mask=new bool[w,h+8];
            for (int l=0;l<8;l++)
            for (int y=0;y<36;y++)
            for (int x=0;x<28;x++)
                mask[6+32*l+x,y+11]=(letters[l,8-y/4] & (64>>(x/4)))!=0;
            for (int x=2;x<w-2;x++)
            for (int y=2;y<h-2;y++)
            {
                bool near=false;
                for (int dx=-2;dx<=2;dx++)
                for (int dy=-2;dy<=8;dy++) near|=mask[x+dx,y+dy];
                if (!near) continue;
                Color c=Ink;
                for (int d=6;d>=0;d--)
                    if (mask[x,y+d]) c=d>0 ? RGB(d==6 ? 0x21505e : 0x347880) :
                        !mask[x,y+1] ? Color.white : !mask[x,y-1] ? RGB(0xc18951) :
                        !mask[x-1,y] ? RGB(0xfffdf1) : !mask[x+1,y] ? RGB(0xe1b577) :
                        Color.Lerp(RGB(0xffdb94),RGB(0xfffceb),(y-12)/32f);
                pixels[y*w+x]=c;
            }
            t.SetPixels32(pixels); t.Apply(); return t;
        }

        void Box(float x,float y,float w,float h,Color c) =>
            overlay.Rectangle(new Rect(x,y,w,h),Texture2D.whiteTexture,c);

        void Text(float x,float y,string value,int size,Color color,TextAnchor anchor=TextAnchor.MiddleCenter)
        {
            overlay.Label(x,y,value,size,color,anchor);
        }

        void Frame(float x,float y,float w,float h,Color c)
        {
            Box(x+5,y,w-10,h,c);
            Box(x,y+5,5,h-10,c);
            Box(x+w-5,y+5,5,h-10,c);
        }

        void Star(float x,float y,int s,Color c)
        {
            Box(x-s/2f,y-s*1.5f,s,3*s,c);
            Box(x-s*1.5f,y-s/2f,s,s,c);
            Box(x+s/2f,y-s/2f,s,s,c);
        }

        void Button(float y,string label,MenuAction action,bool primary=false)
        {
            const int w=320,h=53;
            float x=mid-w/2;
            var r=new Rect(x,y,w,h);
            buttons.Add((r,action,0));
            bool hover=r.Contains(overlay.Pointer);
            Frame(x,y+4,w,h,new Color(0,0,0,.32f));
            Frame(x,y,w,h,hover ? Cream : Ink);
            Frame(x+3,y+3,w-6,h-6,primary ? RGB(0x117165) : RGB(0x132339));
            Frame(x+3,y+3,w-6,h-11,primary ? RGB(hover ? 0x69edb3 : 0x38d89a) :
                RGB(hover ? 0x416380 : 0x29435e));
            Box(x+8,y+3,w-16,3,new Color(1,1,1,.28f));
            if (primary && label.Length<=11)
            {
                for (int i=0;i<4;i++) Box(mid-103+i*4,y+14+i*3,4,21-i*6,Ink);
            }
            Text(mid+(primary && label.Length<=11 ? 9 : 0),y+23,label,primary && label.Length<=11 ? 23 : 19,primary ? Ink : Cream);
        }

        void ClickMenu(Vector2 pointer)
        {
            foreach (var button in buttons)
            {
                if (!button.bounds.Contains(pointer)) continue;
                switch (button.action)
                {
                    case MenuAction.Noirecime: OpenNoirecime();break;
                    case MenuAction.NightTrip: TravelNoirecime(false);break;
                    case MenuAction.NightReturn: TravelNoirecime(true);break;
                    case MenuAction.NightAdopt: AcceptChapard();break;
                    case MenuAction.NightCard: OpenRefuge();resident=Dragon.Chapard;break;
                    case MenuAction.NightAim: FaceNightGoal();break;
                    case MenuAction.Escorts: OpenEscorts();break;
                    case MenuAction.EscortPrev: CycleGuard(-1);break;
                    case MenuAction.EscortNext: CycleGuard(1);break;
                    case MenuAction.EscortStart: StartGuard();break;
                    case MenuAction.EscortReturn: MeetGuard();break;
                    case MenuAction.EscortCancel: ReleaseGuard();break;
                    case MenuAction.EscortQuiet: ChangeGuardOption(false);break;
                    case MenuAction.EscortTrim: ChangeGuardOption(true);break;
                    case MenuAction.Renown: OpenRenown(townFocus); break;
                    case MenuAction.House: seatView=button.index; break;
                    case MenuAction.HouseTown: OpenOrders(button.index); break;
                    case MenuAction.TitlePick: WearHonour(button.index); break;
                    case MenuAction.HousePlan: planIndex=BuildingPlans.FirstHonour+seatView;OpenBuildingCatalog(); break;
                    case MenuAction.CartDemo: VisitConvoy(); break;
                    case MenuAction.CartBuy: CartExchange(button.index); break;
                    case MenuAction.SignPrev: signGoal=(signGoal+14)%15; break;
                    case MenuAction.SignNext: signGoal=(signGoal+1)%15; break;
                    case MenuAction.SignMark: townFocus=signGoal;MarkTown();break;
                    case MenuAction.Orders: OpenOrders(mode==ScreenMode.Conversation?nearTown:townFocus); break;
                    case MenuAction.OrderPick: orderRow=button.index; confirmDrop=false; break;
                    case MenuAction.OrderStart: StartOrder(); break;
                    case MenuAction.OrderMark: MarkOrder(); break;
                    case MenuAction.OrderDrop: DropOrder(); break;
                    case MenuAction.OrderActive: OpenOrders(TownOrders.Place(player.State.order)); break;
                    case MenuAction.Topic: topic=button.index; break;
                    case MenuAction.TownTime: PreviewHour(button.index); break;
                    case MenuAction.Towns: OpenTownBook(); break;
                    case MenuAction.TownRow: if(mode==ScreenMode.Missions) OpenOrders(button.index); else townFocus=button.index; break;
                    case MenuAction.VisitTown: VisitTown(); break;
                    case MenuAction.MarkTown: MarkTown(); break;
                    case MenuAction.TownDeal: TownExchange(button.index); break;
                    case MenuAction.TownSample: StartChampions(cities:true); break;
                    case MenuAction.Habitats: OpenHabitats(); break;
                    case MenuAction.HabitatBack: mode=ScreenMode.Refuge; break;
                    case MenuAction.HabitatChoose: ChooseHome(button.index); break;
                    case MenuAction.HabitatLook: BeginHavenVisit(resident,false); break;
                    case MenuAction.HabitatGift: PickHomeGift(button.index); break;
                    case MenuAction.HabitatPlan: OpenHomePlan(); break;
                    case MenuAction.PlanGroup: SelectBuilding(button.index); break;
                    case MenuAction.Listen: ListenAgain(); break;
                    case MenuAction.SkyPiece: DeviceTouch(button.index); break;
                    case MenuAction.SkyCommit: CommitDevice(); break;
                    case MenuAction.SkyReset: ResetDevice(); break;
                    case MenuAction.SkyClose: Play(); break;
                    case MenuAction.ChampionStart: StartChampions(); break;
                    case MenuAction.StoryHint: ChangeHelp(1); break;
                    case MenuAction.StoryLess: ChangeHelp(-1); break;
                    case MenuAction.StoryTrack: TrackPeak(CurrentLeg); break;
                    case MenuAction.StoryFlip: storyPage=!storyPage; break;
                    case MenuAction.HavenReturn: ReturnToHaven(); break;
                    case MenuAction.FlightCall: CallForFlight(); break;
                    case MenuAction.SpeciesPage: resident=button.index; break;
#if UNITY_EDITOR
                    case MenuAction.HabitatSample: StartChampions(habitats:true); break;
                    case MenuAction.PreviewList: previewMenu=!previewMenu; break;
                    case MenuAction.TryScene: StartChampions(false,button.index,TestSteps[button.index]); break;
                    case MenuAction.TryIsland: StartChampions(false,button.index); break;
                    case MenuAction.PreviewSeven: StartChampions(true); break;
#endif
                    case MenuAction.BeginRescue: StartRescues(); break;
                    case MenuAction.SevenMap: RescueMap(); break;
                    case MenuAction.Squad: ToggleSquad(); break;
                    case MenuAction.Portal: OpenPortal(); break;
                    case MenuAction.Jump: BeginPortal(button.index); break;
                    case MenuAction.Crown: ShowCrown(); break;
                    case MenuAction.TrackIsle: TrackPeak(button.index); break;
                    case MenuAction.StopIsle: TrackPeak(-1); break;
                    case MenuAction.ChangeHud: CycleHud(); break;
                    case MenuAction.FastMining: ToggleFastMining(); break;
                    case MenuAction.DockPage: atWorkshop=button.index==1; break;
                    case MenuAction.Port: GoToSea(button.index); break;
                    case MenuAction.TradeFish:
                        if (SeaBook.Sell(player,button.index)) { dirty=true; speaker.PlayOneShot(tap); if (!Adventure) Notify("Troc effectué   •   Ressources illimitées"); }
                        else Notify("Sac plein");
                        break;
                    case MenuAction.InstallDevice: SelectDevice(button.index); break;
                    case MenuAction.Atlas: OpenAtlas(); break;
                    case MenuAction.Waypoint: GuideTrail(button.index); break;
                    case MenuAction.RouteTrip: TravelTrail(button.index); break;
                    case MenuAction.RouteDeal: MakeDeal(button.index); break;
                    case MenuAction.TrailHelp: Trail.guidance=!Trail.guidance; dirty=true; break;
                    case MenuAction.Plumage: ChangePlumage(); break;
                    case MenuAction.QuestTab: SelectQuestTab(button.index); break;
                    case MenuAction.QuestTrack: TrackQuest(button.index); break;
                    case MenuAction.QuestClaim: ClaimQuest(button.index); break;
                    case MenuAction.BuildingSelect: SelectBuilding(button.index); break;
                    case MenuAction.BuildingPreview: StartBuildingPreview(); break;
                    case MenuAction.DragonAction: DragonAction(); break;
                    case MenuAction.DragonBond: OpenDragonBond(); break;
                    case MenuAction.DragonBondBack: OpenDragonBook(); break;
                    case MenuAction.DragonPet: PerformBondAction(BondAction.Pet); break;
                    case MenuAction.DragonPlay: PerformBondAction(BondAction.Play); break;
                    case MenuAction.DragonTreat: PerformBondAction(BondAction.Treat); break;
                    case MenuAction.DragonAccessory: CycleBondAccessory(); break;
                    case MenuAction.DragonName: EditDragonName(); break;
                    case MenuAction.DragonRecall: RecallDragon(); Play(); break;
                    case MenuAction.DragonGuide: GuideDragon(); break;
                    case MenuAction.FollowDragon: ToggleDragonFollow(); break;
                    case MenuAction.Ambience: CycleAmbience(); break;
                    case MenuAction.ZoomMap: ZoomMap(); break;
                    case MenuAction.MeadowGuide: GuideLowland(valley.MeadowCentre); break;
                    case MenuAction.PondGuide: GuideLowland(valley.FishingBank); break;
                    case MenuAction.ClearMark: player.State.marked=false; dirty=true; break;
                    case MenuAction.Resident: resident=button.index; break;
                    case MenuAction.Install: Install(); break;
                    case MenuAction.Ribbon: Ribbon(); break;
                    case MenuAction.Adopt: Adopt(); break;
                    case MenuAction.Refuge: OpenRefuge(); break;
                    case MenuAction.FlyWith: chosen=resident; ChooseDragon(); break;
                    case MenuAction.Breed: chosen=button.index; break;
                    case MenuAction.Bond: ChooseDragon(); break;
                    case MenuAction.Mine: GoMine(); break;
                    case MenuAction.SkyGuide: SkyGuide(); break;
                    case MenuAction.Kingdom: OpenKingdom(); break;
                    case MenuAction.Book: OpenDragonBook(); break;
                    case MenuAction.Play: ContinueWorld(); break;
                    case MenuAction.NewWorld: NewWorld(); break;
                    case MenuAction.Library: OpenLibrary(); break;
                    case MenuAction.PreviousPage: pageNumber--; break;
                    case MenuAction.NextPage: pageNumber++; break;
                    case MenuAction.OpenSlot: OpenSlot(button.index); break;
                    case MenuAction.CreateSlot: CreateSlot(); break;
                    case MenuAction.SelectMode: createAdventure=button.index==1; break;
                    case MenuAction.SaveSlot: ManualSave(); break;
                    case MenuAction.Regions: OpenRegions(); break;
                    case MenuAction.Destination: destination=button.index; break;
                    case MenuAction.Travel: Travel(); break;
                    case MenuAction.Map: OpenMap(); break;
                    case MenuAction.Expeditions: OpenExpeditions(); break;
                    case MenuAction.ExpeditionBack: CloseExpeditions(); break;
                    case MenuAction.ExpeditionGuide: GuideExpedition(button.index); break;
                    case MenuAction.Controls: previous=mode; mode=ScreenMode.Controls; break;
                    case MenuAction.Graphics: previous=mode; mode=ScreenMode.Graphics; break;
                    case MenuAction.GraphicsDistance: CycleDistance(); break;
                    case MenuAction.GraphicsPreload: CyclePreload(); break;
                    case MenuAction.GraphicsClassic: SelectGraphics(0); break;
                    case MenuAction.GraphicsBalanced: SelectGraphics(1); break;
                    case MenuAction.GraphicsUltra: SelectGraphics(2); break;
                    case MenuAction.GraphicsUltraPlus: SelectGraphics(3); break;
                    case MenuAction.GraphicsReflections: ToggleScreenReflections(); break;
                    case MenuAction.GraphicsClouds: ToggleCloudShadows(); break;
                    case MenuAction.GraphicsFps: ToggleFps(); break;
                    case MenuAction.GraphicsBloom: ToggleBloom(); break;
                    case MenuAction.GraphicsWater: ToggleWater(); break;
                    case MenuAction.GraphicsParticles: ToggleParticles(); break;
                    case MenuAction.GraphicsWeather: CycleWeather(); break;
                    case MenuAction.GraphicsDetail: ToggleDetail(); break;
                    case MenuAction.Shafts: ToggleShafts(); break;
                    case MenuAction.GraphicsWind: ToggleVegetationWind(); break;
                    case MenuAction.GraphicsFrameLimit: CycleFrameLimit(); break;
                    case MenuAction.GraphicsVSync: ToggleVSync(); break;
                    case MenuAction.Quit: Quit(); break;
                    case MenuAction.Home: EndRide(); EndVoyage(); player.Home(); dirty=true; Play(); break;
                    case MenuAction.Title: mode=ScreenMode.Title; MenuCamera(); break;
                    case MenuAction.Back: mode=previous; break;
                    case MenuAction.Recipe: SelectRecipe(button.index); break;
                    case MenuAction.Less: ChangeBatches(-1); break;
                    case MenuAction.More: ChangeBatches(1); break;
                    case MenuAction.Craft: MakeRecipe(); break;
                    case MenuAction.Creative: LoadWorld(false); break;
                    case MenuAction.Adventure: LoadWorld(true); break;
                    case MenuAction.Item: SelectItem((Block)button.index); break;
                    case MenuAction.Gear: FocusBag(-button.index); break;
                    case MenuAction.Shortcut: AssignFromBag(button.index); break;
                    case MenuAction.Deposit: Transfer(true,false); break;
                    case MenuAction.Take: Transfer(false,false); break;
                    case MenuAction.DepositStack: Transfer(true,true); break;
                    case MenuAction.TakeStack: Transfer(false,true); break;
                    case MenuAction.Workshop: OpenWorkshop(); break;
                }
                return;
            }
        }

        internal bool HasOverlay(Camera camera) => overlay!=null && camera==eye;

        internal Overlay PrepareOverlay(Camera camera)
        {
            if (!HasOverlay(camera)) return null;
            float scale=Min(Screen.width/860f,Screen.height/720f);
            if (scale<=0) return null;
            // The dynamic font can rebuild its atlas while generating text. Rebuild
            // the batch when that happens so earlier glyph UVs use the current atlas.
            for (int attempt=0;attempt<3;attempt++)
            {
                buttons.Clear();
                overlay.Begin(scale);
                try { DrawInterface(scale); }
                finally { overlay.End(); }
                if (!overlay.AtlasChanged) break;
            }
            return overlay;
        }

        void DrawInterface(float scale)
        {
            uiWidth=Screen.width/scale;
            mid=uiWidth*.5f;
            float height=Screen.height/scale;
            if (lanOptions!=null) { DrawLanHud(); return; }
            if (mode==ScreenMode.HabitatVisit) { HavenVisitHud(); return; }
            if (arrivalPending && mode==ScreenMode.Playing) { ArrivalPanel(height);return; }
            if (mode==ScreenMode.Playing)
            {
                if (valley.WaterAt(player.Eyes) && player.Eyes.y<valley.Waterline(player.Eyes)-.12f) Box(0,-height,uiWidth,3*height,new Color(.02f,.47f,.65f,graphicsQuality>0 && waterEnabled?.19f:.45f));
                DrawHud();
            }
            else if (mode==ScreenMode.Title)
            {
                overlay.Rectangle(new Rect(mid-330,73,660,130),logo,Color.white);
                const string subtitle="L E S   G R E L O T S   D U   V A L";
                Frame(mid-217,212,434,37,Glass);
                Star(mid-190,231,5,Gold); Star(mid+190,231,5,Gold);
                Text(mid,230,subtitle,17,Cream);
                Frame(mid-225,291,450,96,Glass);
                CraftButton(new Rect(mid-211,302,205,40),"CRÉATIF",MenuAction.Creative,true,!Adventure);
                CraftButton(new Rect(mid+6,302,205,40),"AVENTURE",MenuAction.Adventure,true,Adventure);
                Text(mid,365,Adventure ? "Récolte, fabrique et cherche les 3 trésors !" :
                    "Vol libre, ressources illimitées et tous les outils.",16,Cream);
                Button(398,hasSave || testing ? "CONTINUER" : "NOUVELLE PARTIE",MenuAction.Play,true);
                if (hasSave || testing) Button(461,"NOUVELLE PARTIE",MenuAction.NewWorld);
                int menuOffset=hasSave || testing ? 0 : 63;
                Button(524-menuOffset,"MES MONDES",MenuAction.Library);
                CraftButton(new Rect(mid-236,592-menuOffset,150,41),"Commandes",MenuAction.Controls);
                CraftButton(new Rect(mid-75,592-menuOffset,150,41),"Graphismes",MenuAction.Graphics);
                CraftButton(new Rect(mid+86,592-menuOffset,150,41),"Quitter",MenuAction.Quit);
                Frame(24,661,343,35,Glass);
                Star(44,679,5,Gold);
                Text(205,678,hasSave ? WorldTitle : "Carte aléatoire",16,Cream);
                Text(uiWidth-30,680,"v0.55.2",16,Ink,TextAnchor.MiddleRight);
                Text(uiWidth-31,678,"v0.55.2",16,Cream,TextAnchor.MiddleRight);
            }
            else
            {
                Box(0,-height,uiWidth,height*3,new Color(.025f,.075f,.15f,mode==ScreenMode.Conversation?.16f:.58f));
                if (mode==ScreenMode.Library) DrawLibrary();
                else if (mode==ScreenMode.Create) DrawCreate();
                else if (mode==ScreenMode.SkyDevice) DrawDevice();
                else if (mode==ScreenMode.Chart) DrawChart();
                else if (mode==ScreenMode.Portal) DrawPortal();
                else if (InTownBook) DrawTownBook();
                else if (mode==ScreenMode.Regions) DrawRegions();
                else if (mode==ScreenMode.Expeditions) DrawExpeditions();
                else if (mode==ScreenMode.Building) DrawBuildingCatalog();
                else if (mode==ScreenMode.Dock) DrawDock();
                else if (mode==ScreenMode.Atlas) DrawAtlas();
                else if (mode==ScreenMode.Bazaar) DrawMarket();
                else if (mode==ScreenMode.Quests) DrawQuests();
                else if (mode==ScreenMode.Noirecime) DrawNoirecime();
                else if (mode==ScreenMode.Map) DrawMap();
                else if (mode==ScreenMode.Habitats) DrawHabitats();
                else if (mode==ScreenMode.Refuge) DrawRefuge();
                else if (mode==ScreenMode.Kingdom) DrawKingdom();
                else if (mode==ScreenMode.DragonBook) DrawDragonBook();
                else if (mode==ScreenMode.DragonBond) DrawDragonBond();
                else if (mode==ScreenMode.Craft) DrawWorkshop();
                else if (mode==ScreenMode.Inventory) DrawInventory();
                else if (mode==ScreenMode.Graphics) DrawGraphicsMenu();
                else if (mode==ScreenMode.Pause)
                {
                    Text(mid,105,"PAUSE",42,Cream);
                    CraftButton(new Rect(mid-160,16,320,40),"Interface   •   "+HudName,MenuAction.ChangeHud);
                    Text(mid,70,"Retour arrière pour changer   •   Alt gauche pour tout voir en jeu",14,Cream);
                    if (!Adventure) CraftButton(new Rect(mid-160,650,320,42),fastCreative?"Casse instantanée":"Casse par coups",MenuAction.FastMining);
                    Text(mid,151,WorldTitle+SeedLabel(player.State.worldSeed),18,Mint);
                    CraftButton(new Rect(mid-160,176,320,38),"Sauvegarder   [F5]",MenuAction.SaveSlot);
                    Text(mid,235,save.Error==null ? (Time.time<toastUntil ? toast : (Adventure ? "Aventure" : "Créatif")+"   •   Partie sauvegardée") : "",16,Gold);
                    Button(260,"REPRENDRE",MenuAction.Play,true);
                    Button(325,"COMMANDES",MenuAction.Controls);
                    Button(390,"RETOUR AU DÉPART",MenuAction.Home);
                    Button(455,"MENU PRINCIPAL",MenuAction.Title);
                    Button(520,ambience==Soundscape.Wind ? "AMBIANCE • VENT SEUL" :
                        ambience==Soundscape.Nature ? "AMBIANCE • NATURE" : "AMBIANCE • COUPÉE",MenuAction.Ambience);
                    Button(585,"QUITTER",MenuAction.Quit);
                    CraftButton(new Rect(mid+180,325,216,49),"Graphismes",MenuAction.Graphics);
                }
                else Controls();
            }
            if (save.Error!=null) Banner(mode==ScreenMode.Playing ? 134 : 49,save.Error);
        }

        void Controls()
        {
            Frame(mid-300,54,600,612,Glass);
            Text(mid,100,"COMMANDES",29,Cream);
            string[] keys={ "ZQSD  /  WASD","Souris","Espace","Maj gauche","Clic gauche","Clic droit",
                "Maj + clic droit","Molette  /  1 à 9, 0","Clic molette","I","E","T  /  X","B","G","V","J  /  H","K  /  P  /  U","M  /  L","F","Espace  /  Ctrl","R","O  /  Y","F3  /  F7  /  F8","F4  /  F6","F9","F1  /  F2","F10  /  F12","Retour arrière  /  Alt gauche","Échap  /  F11" };
            string[] actions={ "Se déplacer","Regarder","Sauter ou nager","Accélérer","Un coup par clic",
                "Ouvrir un coffre, poser ou utiliser l’outil","Poser contre un coffre","Choisir une des dix cases fixes","Sélectionner le bloc visé","Sac • flèches puis chiffre pour affecter","Ouvrir ou fermer l’atelier","Changer ou ranger l’outil","Déployer ou ranger le ballon","Changer de graines avec la houe","Dire à un ami de suivre ou rester","Carnet du dragon / Monter ou descendre","Royaume / Pouvoir / Refuge","Carte / Carnet des expéditions","Vol en mode Créatif","Monter ou descendre en vol ou à l’échelle",
                "Revenir au départ","Plans de construction / Quêtes","FPS / Météo / Faune sauvage","Arroser / Fertiliser ou reproduire","Adopter une créature sauvage","Port et machines / Interagir","Embarquer ou plonger / Pêcher","Changer d’interface / Voir les aides","Pause ou plein écran" };
            for (int i=0;i<keys.Length;i++)
            {
                float y=125+i*15.65f;
                Text(mid-275,y,keys[i],15,Gold,TextAnchor.MiddleLeft);
                Text(mid+275,y,actions[i],15,Cream,TextAnchor.MiddleRight);
            }
            Button(586,"RETOUR",MenuAction.Back);
        }

        void Banner(float y,string value)
        {
            float w=24+value.Length*10;
            Frame(mid-w/2,y-17,w,34,Glass);
            Text(mid,y-1,value,17,Cream);
        }

        void DrawHud()
        {
            if (ShowingIris) { IrisHud(); return; }
            if (driving) { TrainHud(); return; }
            MoonHud();
            if (portalClock>0 || reunion>0) { SevenHud(); return; }
            if (planPreview) { DrawBuildingHud(); return; }
            if (!shortcutsHidden)
            {
                Frame(20,23,219,37,Glass);
                Frame(26,29,25,25,Gold);
                Text(38,41,"E",16,Ink);
                Text(86,41,"Atelier",15,Cream);
                Frame(129,29,25,25,Gold);
                Text(141,41,"O",16,Ink);
                Text(194,41,"Plans",15,Cream);
                Frame(20,66,123,37,Glass);
                Frame(26,72,25,25,Mint);
                Text(38,84,"I",16,Ink);
                Text(96,84,"Sac",17,Cream);
                Frame(20,109,123,37,Glass);
                Frame(26,115,25,25,Coral);
                Text(38,127,"J",16,Ink);
                Text(96,127,"Dragon",17,Cream);
            }
            bool guarding=OnPatrol && guardVisible;
            bool guided=InBlackrock || ScentActive && !guarding;
            if (guided) DrawNightGuide();
            else if (guarding) GuardHud();
            else if (hudMode!=HudMode.Discreet || FollowingRoute) SkyHud();
            if(!guarding && !guided) { DragonCompass(); KingdomHud(); MapHud(); }
            DrawPerformanceHud();
            if (!guarding && !guided && !shortcutsHidden) DrawQuestHud();
            if (!guarding && !guided) DrawTrailHud();
            if (GrandFlightActive) GrandFlightHud();
            if (shortcutsHidden) { DrawCompactHud(); return; }
            DrawDockHud();
            if (sailing || RidingMachine || placingDevice!=0)
            {
                if (Time.time<toastUntil) Banner(101,toast);
                if (placingDevice!=0)
                {
                    Box(mid-9,359,18,2,Color.white);
                    Box(mid-1,351,2,18,Color.white);
                }
                else if (sailing) Banner(657,"ZQSD   Naviguer     •     F1   Choisir une épave     •     R   Départ");
                return;
            }
            if (player.State.riding)
            {
                if (Time.time<toastUntil) Banner(101,toast);
                if (!GrandFlightActive)
                {
                    Frame(mid-145,582,290,43,Glass);
                    Text(mid,598,Drake.Trained?"Champion   •   Recharge accélérée":$"Entraînement   {FloorToInt(Drake.flight)} / {Dragon.Goal} m",16,Drake.Trained?Gold:Cream);
                    Box(mid-130,613,260,5,Ink);
                    Box(mid-130,613,260*Clamp01(Drake.flight/Dragon.Goal),5,Drake.Trained?Gold:Mint);
                }
                Banner(663,PetName+"   •   Espace pour monter   •   C pour descendre   •   H pour quitter");
                return;
            }
            float bob=Sin(walkTime)*4;
            int index=player.State.selection;
            float swing=Sin(strike*PI);
            float lift=Clamp01((1190-uiWidth)/180)*84;
            if (Equipped!=Tool.None && !player.State.riding)
            {
                var gear=Workshop.ForTool(Equipped);
                Frame(uiWidth-243,23,223,63,Glass);
                overlay.Rectangle(new Rect(uiWidth-232,32,44,44),toolIcons[(int)Equipped],Color.white);
                Text(uiWidth-179,43,gear.Name,16,Gold,TextAnchor.MiddleLeft);
                Text(uiWidth-179,66,"T  Suivant    X  Ranger",13,Cream,TextAnchor.MiddleLeft);
                if (!aimedDragon && aimedPet==null && aimedPlot==null && (mining.Hits==0 || mining.Area))
                {
                    string action="Clic droit";
                    if (targeting && Equipped<=Tool.Shears && (Adventure || !fastCreative))
                    {
                        Block target=valley.Get(hit);
                        if (Harvestable(Equipped,target))
                            action=Mining.HitsRequired(target,Equipped,true)+" clics droits";
                    }
                    Banner(550,action+"   •   "+ToolHint());
                }
            }
            bool holding=player.Workshop.Available(player.Selected);
            if (!zoom && !player.State.riding && !player.State.balloon && (Equipped!=Tool.None || holding))
                overlay.Rectangle(new Rect(uiWidth-216-swing*68,446+bob+swing*40-lift,180,180),
                    Equipped==Tool.None ? icons[index] : toolIcons[(int)Equipped],Color.white);
            string farmHint=aimedDragon ? DragonHint() : FarmHint();
            if (farmHint!=null) Banner(uiWidth<1050 ? 145 : 42,farmHint);
            else if (targeting)
            {
                string name=HomeHint(hit) ?? Names[(int)valley.Get(hit)];
                Banner(42,valley.Get(hit)==Block.Chest ? "Coffre   •   Clic droit pour ouvrir" : name);
            }
            if (Time.time<toastUntil) Banner(101,toast);
            else if (Drake.found && !Drake.Hatched) Banner(101,"Éclosion dans "+CeilToInt(Dragon.HatchTime-Drake.age)+" s");
            else if (player.State.balloon) Banner(101,"Ballon   •   Espace pour monter   •   C pour descendre   •   B pour ranger");
            else if (player.OnLadder) Banner(101,"Échelle   •   Espace pour monter   •   C pour descendre");
            else if (player.State.flying) Banner(101,"En vol");
            DrawReticle();
            DrawBreakProgress();
            DrawFullBar();
            if (!holding) Banner(603,"Un coup par clic gauche   •   I pour gérer les cases");
            if (holding && Equipped==Tool.None && Time.time-selectionTime<2.1f) Banner(603,Names[index+1]);
        }
    }
}
