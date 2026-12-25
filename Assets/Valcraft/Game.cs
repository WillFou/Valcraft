using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Mathf;

namespace Valcraft
{
    public sealed partial class Game : MonoBehaviour
    {
        enum ScreenMode { Title, Playing, Pause, Controls, Craft, Inventory, DragonBook, Kingdom, Refuge, Map, Library, Create, Regions, Graphics, Expeditions, DragonBond, Building, Quests, Atlas, Bazaar, Dock, Chart, SkyDevice, Portal, Habitats, HabitatVisit, Towns, Barter, Conversation, Missions, RoadSign, Caravan, Renown, Escorts, Noirecime }
        ScreenMode mode, previous;
        Camera eye;
        Explorer player;
        Valley valley;
        ChunkMesh terrain;
        LocalSave save;
        GameObject focusBox;
        AudioSource speaker;
        AudioClip tap, chip, set;
        Vector3Int hit, adjacent;
        bool targeting, dirty, testing, started, waitForRelease;
        float nextPlacement, saveTime, strike, selectionTime, walkTime, toastUntil;
        string toast;

        void Awake()
        {
            testing=Array.IndexOf(Environment.GetCommandLineArgs(),"-valcraftCheck")>=0;
            Application.targetFrameRate=120;
            QualitySettings.vSyncCount=0;
            // MSAA and shadow settings now live in the URP asset.
            if (!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset))
            {
                Debug.LogError("Valcraft: URP is not configured. In Unity, run Valcraft/Configurer URP.");
                enabled=false;
                return;
            }
            LoadHud();
            fastCreative=!testing && PlayerPrefs.GetInt("VC.FastBreak",0)!=0;
            bool requestedLan=ReadLanOptions();
            if (requestedLan && lanOptions==null) { Debug.LogError(lanProblem); enabled=false; Application.Quit(2); return; }
            if (requestedLan && Coop)
            {
                if (!LoadCoop()) { enabled=false; Application.Quit(2); return; }
            }
            else if (requestedLan)
                SwitchWorld(new LocalSave(Path.Combine(Application.persistentDataPath,"lan-unused.json")),null,false,new Valley(seed:LanTransport.WorldSeed,settlements:false));
            else { if (!testing) ImportVoyage(); LoadWorld(false); }
            BuildScene();
            MakeClouds();
            InitGraphics();
            InitLife();
            InitUI();
            if (requestedLan) StartLan(); else MenuCamera();
            if (testing) StartCoroutine(CheckGame());
        }

        // Physical keys are enabled. French AZERTY M sits at the US semicolon position.
        static bool MapPressed => Input.GetKeyDown(KeyCode.Semicolon);
        bool Adventure => player.Workshop.Adventure;

        void LoadWorld(bool adventure)
        {
            if (player!=null && Adventure==adventure) return;
            string path=testing ? Path.Combine(Application.persistentDataPath,"check-055.json") : Latest(adventure);
            var file=SlotFile(path);
            SwitchWorld(file,testing ? null : file.Load(),adventure);
        }

        bool SwitchWorld(LocalSave file,Progress progress,bool adventure,Valley ready=null)
        {
            if (player!=null)
            {
                SaveNow();
                if (dirty && !testing) return false;
            }
            save=file;
            var layout=progress==null && !testing && lanOptions==null ? SkyLayout.Realms :
                progress?.heaven?.layout ?? SkyLayout.Classic;
            if (layout!=SkyLayout.Realms && layout!=SkyLayout.Rescue && layout!=SkyLayout.Wide) layout=SkyLayout.Classic;
            valley=ready ?? new Valley(progress?.changes,progress?.chests,progress?.worldSeed ?? Valley.DefaultSeed,layout,progress?.townCells,progress?.feet);
            if (adventure && progress==null && (!Coop || lanOptions.host)) valley.AddTreasures();
            player=new Explorer(valley,progress,adventure);
            player.State.adventureMode=adventure;
            if(lanOptions==null) player.State.townCells=valley.TownCells();
            player.State.townsSeen&=32767;
            player.State.townTrades&=32767;
            player.State.townPlans&=7;
            player.State.caravanSeals&=7;
            TownOrders.Restore(player.State);
            RestoreEscort();
            ResetNoirecime();
            firstArrival=true;arrivalPending=false;
            if(!TownHonours.Qualifies(player.State,player.State.honour)) player.State.honour=0;
            if (player.State.championHome && !player.State.meadowReady)
            {
                valley.AddCaches();
                player.State.expeditions=valley.AddExpeditions();
                valley.AddNatureHabitats();
                player.State.meadowReady=true;
            }
            player.State.expeditions=ExpeditionSite.Normalize(player.State.expeditions);
            QuestJournal.Normalize(player.State);
            QuestJournal.Observe(player.State);
            questTab=0;
            skyTrack=-1; skyRow=0; firstFlight=true;
            ResetCelestial();
            if (QuestSky.guided && RouteActive) skyTrack=CurrentLeg;
            ResetMap();
            townFocus=0; townStall=-1;
            terrain?.Load(valley,testing);
            if (eye) ResetLife();
            if (graphicsInitialized) ResetWeather();
            hasSave=progress!=null;
            started=dirty=targeting=false;
            openChest=null;
            CancelBuildingPreview();
            planIndex=0;
            measureStart=null;
            mining.Cancel();
            breakVisuals.Clear();
            toastUntil=strike=0;
            recipeIndex=adventure ? System.Array.FindIndex(Workshop.Recipes,r=>r.Output==Block.Chest) : 0;
            return true;
        }

        void BuildScene()
        {
            eye=new GameObject("Regard").AddComponent<Camera>();
            eye.tag="MainCamera";
            eye.nearClipPlane=.04f;
            eye.farClipPlane=350;
            eye.allowHDR=false;
            eye.allowMSAA=true;
            eye.clearFlags=CameraClearFlags.Skybox;
            eye.GetUniversalAdditionalCameraData().renderPostProcessing=false;
            eye.gameObject.AddComponent<AudioListener>();
            stoneHit=Tone(345,.13f,.64f);
            dirtHit=Tone(87,.105f,.94f);
            woodHit=Tone(163,.14f,.22f);
            iceHit=Tone(740,.19f,.17f);
            speaker=eye.gameObject.AddComponent<AudioSource>();
            tap=Tone(660,.1f,.01f); chip=Tone(115,.17f,.56f); set=Tone(205,.12f,.18f);
            var sun=new GameObject("Aube").AddComponent<Light>();
            sun.type=LightType.Directional;
            sun.shadows=LightShadows.Soft;
            sun.shadowBias=.035f;
            sun.shadowNormalBias=.2f;
            sun.GetUniversalAdditionalLightData().usePipelineSettings=false;
            sun.transform.rotation=Quaternion.LookRotation(new Vector3(.69f,-.95f,-.6f));
            RenderSettings.sun=sun;
            RenderSettings.skybox=new Material(Resources.Load<Shader>("Dawn"));
            var blocks=new Material(Resources.Load<Shader>("Valley"));
            atlas=Palette.Atlas();
            blocks.mainTexture=atlas;
            detailAtlas=Palette.DetailAtlas(atlas);
            blocks.SetTexture("_ValDetailTex",detailAtlas);
            terrain=new ChunkMesh(valley,transform,blocks,new Material(Resources.Load<Shader>("Lake")),testing);
            focusBox=new GameObject("Bloc visé");
            guideMaterial=new Material(Resources.Load<Shader>("WorkGuide"));
            var border=new Material(Resources.Load<Shader>("Focus"));
            for (int axis=0;axis<3;axis++)
            for (int i=-1;i<=1;i+=2)
            for (int j=-1;j<=1;j+=2)
            {
                var edge=GameObject.CreatePrimitive(PrimitiveType.Cube);
                if (!guideMesh) guideMesh=edge.GetComponent<MeshFilter>().sharedMesh;
                Destroy(edge.GetComponent<Collider>());
                edge.GetComponent<Renderer>().sharedMaterial=border;
                edge.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                edge.transform.SetParent(focusBox.transform,false);
                var center=Vector3.zero;
                center[(axis+1)%3]=i*.501f;
                center[(axis+2)%3]=j*.501f;
                var size=Vector3.one*.013f;
                size[axis]=1.015f;
                edge.transform.localPosition=center;
                edge.transform.localScale=size;
            }
            focusBox.SetActive(false);
        }

        static AudioClip Tone(float hz,float duration,float noise)
        {
            var data=new float[(int)(44100*duration)];
            var random=new System.Random(35);
            for (int i=0;i<data.Length;i++)
            {
                float t=(float)i/data.Length;
                data[i]=.32f*(1-t)*(1-t)*(Sin(2*PI*hz*t*duration*(1-.38f*t))+
                    noise*((float)random.NextDouble()*2-1));
            }
            var clip=AudioClip.Create("Val",data.Length,1,44100,false);
            clip.SetData(data,0);
            return clip;
        }

        void MenuCamera()
        {
            eye.fieldOfView=60;
            eye.transform.SetPositionAndRotation(valley.Spawn+new Vector3(Sin(Time.time*.12f)*1.3f,5.5f,1),
                Quaternion.Euler(-3,Sin(Time.time*.1f)*2,0));
        }

        void Play()
        {
            openChest=null;
            started=true;
            mode=ScreenMode.Playing;
            if (!testing) Cursor.lockState=CursorLockMode.Locked;
            Cursor.visible=testing;
            nextPlacement=Time.time+.2f;
            waitForRelease=Input.GetMouseButton(1) || Input.GetMouseButton(0);
            selectionTime=Time.time;
            saveTime=Time.time+15;
            zoom=false;
            eye.fieldOfView=72;
            eye.transform.SetPositionAndRotation(player.Eyes,player.Rotation);
            if (player.State.riding) RideCamera();
            if (!testing) speaker.PlayOneShot(tap);
        }

        void Pause()
        {
            CancelBuildingPreview();
            mode=ScreenMode.Pause;
            focusBox.SetActive(false);
            Cursor.lockState=CursorLockMode.None;
            Cursor.visible=true;
            SaveNow();
        }

        void SaveNow()
        {
            if (lanOptions!=null) return; // never write a solo save from a network session
            if (player!=null && started && QuestJournal.Observe(player.State)) dirty=true;
            if (started && (!testing || Path.GetDirectoryName(Path.GetFullPath(save.PathName))==DirectoryPath) && (dirty || !save.Exists))
            {
                QuestSky.guided=FollowingRoute;
                dirty=!save.Write(player.State,valley);
                hasSave=save.Exists;
            }
            saveTime=Time.time+15;
        }

        void OnApplicationQuit() { StopLan(); SaveNow(); }
        void OnApplicationFocus(bool active)
        {
            if (lanOptions!=null) { if (!active) LanPause(true); return; }
            if (!active && !testing && mode==ScreenMode.Playing) Pause();
        }

        void Update()
        {
            if (testing) return;
            UpdateGraphics();
            if (Input.GetKeyDown(KeyCode.F11)) Screen.fullScreen=!Screen.fullScreen;
            if (lanOptions!=null) { UpdateLan(); return; }
            if(WaitingForArrival()) return;
            if (mode==ScreenMode.Playing && Input.GetKeyDown(KeyCode.Backspace)) CycleHud();
            if (mode==ScreenMode.Pause && Input.GetKeyDown(KeyCode.F5)) { ManualSave(); return; }
            if (mode==ScreenMode.Library || mode==ScreenMode.Create) { WorldsInput(); return; }
            if (mode==ScreenMode.Habitats) { HabitatInput(); return; }
            if (mode==ScreenMode.HabitatVisit) { HavenVisitInput(); return; }
            if (mode==ScreenMode.SkyDevice) { DeviceInput(); return; }
            if (mode==ScreenMode.Chart) { ChartInput(); return; }
            if (mode==ScreenMode.Portal) { PortalInput(); return; }
            if (InTownBook) { TownInput(); return; }
            if (mode==ScreenMode.Regions) { RegionsInput(); return; }
            if (mode==ScreenMode.Building) { BuildingMenuInput(); return; }
            if (mode==ScreenMode.Atlas || mode==ScreenMode.Bazaar) { RouteInput(); return; }
            if (mode==ScreenMode.Dock) { DockInput(); return; }
            if (mode==ScreenMode.Quests) { QuestsInput(); return; }
            if (mode==ScreenMode.Expeditions) { ExpeditionsInput(); return; }
            if (mode==ScreenMode.Noirecime) { NoirecimeInput(); return; }
            if (mode==ScreenMode.Map) { MapInput(); return; }
            if (mode==ScreenMode.Refuge) { RefugeInput(); return; }
            if (mode==ScreenMode.Kingdom) { KingdomInput(); return; }
            if (mode==ScreenMode.DragonBook) { DragonInput(); return; }
            if (mode==ScreenMode.DragonBond) { DragonBondInput(); return; }
            if (mode==ScreenMode.Inventory) { InventoryInput(); return; }
            if (mode==ScreenMode.Craft) { CraftInput(); return; }
            if (mode!=ScreenMode.Playing)
            {
                if (mode==ScreenMode.Title || (mode==ScreenMode.Controls || mode==ScreenMode.Graphics) && previous==ScreenMode.Title) MenuCamera();
                if (Input.GetKeyDown(KeyCode.Escape))
                {
                    if (mode==ScreenMode.Controls || mode==ScreenMode.Graphics) mode=previous;
                    else if (mode==ScreenMode.Pause) Play();
                }
                else if (mode!=ScreenMode.Controls && mode!=ScreenMode.Graphics && Input.GetKeyDown(KeyCode.Return)) ContinueWorld();
                else if (Input.GetMouseButtonUp(0)) ClickMenu(overlay.ToUI(Input.mousePosition));
                return;
            }
            if (Input.GetKeyDown(KeyCode.F5)) ManualSave();
            if (ShowingIris)
            {
                if (Input.GetKeyDown(KeyCode.Escape)) EndIris(true);
                else IrisTick(Min(Time.deltaTime,.08f));
                return;
            }
            if (driving) { TrainTick(Min(Time.deltaTime,.08f)); return; }
            if (portalClock>0)
            {
                if (Input.GetKeyDown(KeyCode.Escape)) { CancelPortal(); return; }
                TickSeven(Min(Time.deltaTime,.08f));
                if (player.State.riding) RideCamera();
                return;
            }
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (placingDevice!=0) { placingDevice=0; Notify("Montage annulé"); }
                else if (planPreview) { LeaveBuildingPreview(); Notify("Plan annulé"); }
                else Pause();
                return;
            }
            if (!planPreview && DockKeys()) return;
            bool unrestricted=!planPreview && !sailing && !RidingMachine && placingDevice==0;
            if (unrestricted && Input.GetKeyDown(KeyCode.O)) { OpenBuildingCatalog(); return; }
            if (unrestricted)
            {
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) { OpenChart(); return; }
                if (Input.GetKeyDown(KeyCode.Tab)) { OpenAtlas(); return; }
                if (CanShift && Input.GetKeyDown(KeyCode.G)) { ShiftMoon(); return; }
                if (SevenUnlocked && OnRainbow)
                {
                    if (Input.GetKeyDown(KeyCode.V)) { ToggleSquad(); return; }
                    if (Input.GetKeyDown(KeyCode.G)) { OpenPortal(); return; }
                }
                if (Input.GetKeyDown(KeyCode.F2)) { if (InBlackrock && NightAction()) return; if (QuestSky.Mission && StoryAction(true)) return; if (!TalkInTown() && !UseMachine()) ActHere(); return; }
                if (Input.GetKeyDown(KeyCode.Y)) { OpenQuests(); return; }
                if (Input.GetKeyDown(KeyCode.E)) { OpenWorkshop(); return; }
                if (MapPressed) { OpenMap(); return; }
                if (Input.GetKeyDown(KeyCode.L)) { OpenExpeditions(); return; }
                if (Input.GetKeyDown(KeyCode.U)) { OpenRefuge(); return; }
                if (Input.GetKeyDown(KeyCode.K)) { OpenKingdom(); return; }
                if (Input.GetKeyDown(KeyCode.J)) { OpenDragonBook(); return; }
                if (Input.GetKeyDown(KeyCode.H)) ToggleRide();
                if (Input.GetKeyDown(KeyCode.I)) { OpenInventory(); return; }
                if (Input.GetKeyDown(KeyCode.G) && Equipped==Tool.Hoe)
                {
                    FarmData.seed=(FarmData.seed+1)%4;
                    selectionTime=Time.time;
                }
                if (Input.GetKeyDown(KeyCode.X)) Equip(Tool.None);
                if (Input.GetKeyDown(KeyCode.T))
                {
                    var next=player.Workshop.NextTool();
                    if (next==Tool.None) Notify("Fabrique un outil dans l’atelier (E)");
                    else Equip(next);
                }
            }
            var state=player.State;
            float dt=Min(Time.deltaTime,.08f);
            float sensitivity=zoom ? .6f : 2.15f;
            state.yaw=Repeat(state.yaw+Input.GetAxisRaw("Mouse X")*sensitivity,360);
            state.pitch=Clamp(state.pitch-Input.GetAxisRaw("Mouse Y")*sensitivity,-89.5f,89.5f);
            if (unrestricted && Input.GetKeyDown(KeyCode.F) && !Adventure)
            {
                state.riding=state.balloon=false;
                state.flying=!state.flying;
                Notify(state.flying ? "Vol activé" : "Vol désactivé");
            }
            if (unrestricted && Input.GetKeyDown(KeyCode.B))
            {
                if (player.Workshop.Owns(Tool.Balloon)) { state.riding=state.flying=false; state.balloon=!state.balloon; }
                else Notify("Fabrique le ballon dans l’atelier • Altitude");
            }
            if (!planPreview && Input.GetKeyDown(KeyCode.R)) { EndVoyage(); EndRide(); placingDevice=0; player.Home(); Notify("Retour au départ"); }
            Vector3 input=new Vector3(
                Key(KeyCode.D)-Key(KeyCode.Q,KeyCode.A),
                Key(KeyCode.Space)-Key(KeyCode.LeftControl,KeyCode.C),
                Key(KeyCode.Z,KeyCode.W)-Key(KeyCode.S));
            bool sprint=Input.GetKey(KeyCode.LeftShift);
            if (!QuestSky.opened && state.feet.y>=171 && state.feet.y<182 && input.y>0 && (state.flying || state.riding || state.balloon)) input.y=0;
            float beforeGuardY=state.feet.y;
            followingCart=false;
            if(state.riding && !Input.GetMouseButton(1) && !Input.GetMouseButton(0)) waitForRelease=false;
            if (sailing) Sail(input,sprint,dt);
            else if (RidingMachine) RideTick(dt);
            else if (OnWhale) SwimSky(input,sprint,dt);
            else if(GuardCruise(out var cruise))
            {
                followingCart=true;
                player.ClearFall();
                player.Step(Vector3.zero,false,false,dt,cruise);
            }
            else player.Step(input,sprint,Input.GetKeyDown(KeyCode.Space),dt,AirForce());
            OceanTick(dt);
            MachineTick(dt);
            Survey();
            CheckArrival();
            VisitBiome();
            DiscoverExpeditions();
            AdvanceLife(dt);
            AdvanceDragon(dt);
            AdvanceKingdom(dt);
            VisitHeavens(dt);
            TickNoirecime(dt);
            GuardTick(dt,unrestricted,(state.feet.y-beforeGuardY)/Max(.001f,dt));
            AnimateRoute();
            if (player.Grounded && !state.flying && (input.x!=0 || input.z!=0)) walkTime+=dt*(sprint ? 14 : 9);
            eye.transform.SetPositionAndRotation(player.Eyes,player.Rotation);
            dirty=true;

            if (planPreview)
            {
                BuildingInput();
                strike=Max(0,strike-dt*5);
                if (Time.time>=saveTime) SaveNow();
                return;
            }
            if (state.riding)
            {
                if (Input.GetKeyDown(KeyCode.P) && !EscortBreath()) UsePower();
                RideCamera();
                if (Time.time>=saveTime) SaveNow();
                return;
            }

            if (sailing || RidingMachine || placingDevice!=0)
            {
                focusBox.SetActive(false);
                targeting=false;
                if (placingDevice!=0) PlaceDeviceInput();
                if (Time.time>=saveTime) SaveNow();
                return;
            }
            QuickBarInput();
            int slot=state.selection;
            UpdateTarget();
            if (Input.GetKeyDown(KeyCode.N) && targeting && !aimedDragon && aimedPet==null && aimedPlot==null && CycleFabric(hit))
            {
                waitForRelease=true;
                return;
            }
            if (Input.GetKeyDown(KeyCode.F4)) WaterNearby();
            if (Input.GetKeyDown(KeyCode.F6))
            {
                if (aimedDragon) Notify("Vise une culture ou un animal domestique");
                else if (aimedPlot!=null) Fertilize(aimedPlot);
                else if (aimedPet!=null) BreedFarmAnimals(aimedPet);
            }
            if (Input.GetKeyDown(KeyCode.F9) && !aimedDragon && aimedWild!=null) AdoptWildlife();
            if (Input.GetKeyDown(KeyCode.P)) { UsePower(); UpdateTarget(); }
            if (aimedPet!=null && Input.GetKeyDown(KeyCode.V)) ToggleFollow(aimedPet);
            if (targeting && Input.GetMouseButtonDown(2))
            {
                var picked=valley.Get(hit);
                if (picked==Block.OpenGate) picked=Block.Gate;
                if (player.Workshop.Available(picked)) slot=(int)picked-1;
                else Notify("Récolte ce bloc ou fabrique-le avec E");
            }
            if (state.selection!=slot && player.Workshop.Available((Block)(slot+1)))
            {
                state.selection=slot;
                selectionTime=Time.time;
                speaker.PlayOneShot(tap,.25f);
            }

            HandleBlockInput(sprint);
            strike=Max(0,strike-dt*5);
            if (Time.time>=saveTime) SaveNow();
        }

        static int Key(KeyCode a, KeyCode b=KeyCode.None) =>
            Input.GetKey(a) || b!=KeyCode.None && Input.GetKey(b) ? 1 : 0;

        void Notify(string message)
        {
            toast=message;
            toastUntil=Time.time+1.6f;
        }

        void UpdateTarget()
        {
            targeting=player.Cast(player.Eyes,eye.transform.forward,out hit,out adjacent);
            TargetFarm();
            focusBox.SetActive(!aimedDragon && targeting && aimedPet==null && aimedPlot==null && aimedWild==null);
            if (targeting) focusBox.transform.position=(Vector3)hit+Vector3.one*.5f;
        }

        bool Edit(bool breaking)
        {
            if (RefuseTownEdit(breaking ? hit : adjacent)) return false;
            if (breaking && hit.y==0 || !breaking && !player.CanPlace(adjacent)) return false;
            var p=breaking ? hit : adjacent;
            Block block=breaking ? valley.Get(p) : player.Selected;
            int style=breaking ? valley.Style(p) : RoundToInt(player.State.yaw/90f)&3;
            var offset=Valley.Offset(block,style);
            bool second=(style&Valley.Second)!=0;
            if (second) p-=offset;
            // A bed placed in an older save may straddle a newly protected boundary.
            if (offset!=Vector3Int.zero && RefuseTownEdit(second ? p : p+offset)) return false;
            if (!breaking && offset!=Vector3Int.zero && !player.CanPlace(p+offset))
            {
                Notify(block==Block.Door ? "Laisse deux cases en hauteur" : "Laisse deux cases devant toi");
                return false;
            }
            bool collected=false;
            if (breaking)
            {
                if (block==Block.OpenGate) block=Block.Gate;
                if (block==Block.Air) return false;
                if (valley.IsLocked(p)) { Notify("Site protégé • F2 pour interagir"); return false; }
                if (!valley.CanRemove(p)) { Notify("Vide le coffre avant de le casser"); return false; }
                collected=player.Workshop.Collect(block);
                if (!collected) { Notify("Sac plein pour ce bloc"); return false; }
                if (Adventure) Notify("+1  "+Palette.Names[(int)block]);
                if (!player.Workshop.Available(player.Selected)) player.State.selection=(int)block-1;
            }
            else if (block>Block.Wool && block<=Block.OpenGate) { Notify("Vise un animal ou un nid au sol"); return false; }
            else if (!player.Workshop.TakeForPlacement(block)) { Notify("Clic gauche pour récolter"); return false; }
            if (block==Block.Roost)
            {
                if (breaking) ReleaseNest(p);
                else style=0;
            }
            valley.Set(p,breaking ? Block.Air : block,style);
            if (offset!=Vector3Int.zero)
                valley.Set(p+offset,breaking ? Block.Air : block,style|Valley.Second);
            if (collected) QuestJournal.Record(player.State,QuestEvent.Harvest);
            if (!breaking) QuestJournal.Record(player.State,QuestEvent.Place);
            if (!breaking && Valley.Furnishing(block)) waitForRelease=true;
            if (!breaking && !player.Workshop.Available(block))
            {
                player.CheckSelection();
                waitForRelease=true;
                Notify("Dernier bloc posé  •  I pour ouvrir le sac");
            }
            dirty=true;
            terrain.Refresh(Vector3Int.Min(p,p+offset),Vector3Int.Max(p,p+offset));
            strike=1;
            if (breaking && !testing) breakVisuals.Burst(hit,adjacent-hit,block,16);
            speaker.pitch=breaking ? BreakPitch(block) : UnityEngine.Random.Range(.87f,1.08f);
            speaker.PlayOneShot(breaking ? ImpactSound(block) : set);
            return true;
        }

        void Quit()
        {
            SaveNow();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying=false;
#else
            Application.Quit();
#endif
        }
    }
}
