using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Valcraft
{
    public sealed partial class Game
    {
        static void Require(bool ok, string name)
        {
            if (!ok) throw new InvalidOperationException(name);
            Debug.Log("OK "+name);
        }

        RenderTexture preview;
        float wallBrightness;
        void RenderPreview()
        {
            if (!preview) throw new InvalidOperationException("Preview render texture unavailable");
            var request=new UniversalRenderPipeline.SingleCameraRequest { destination=preview };
            if (!RenderPipeline.SupportsRenderRequest(eye,request))
                throw new InvalidOperationException("URP camera render request not supported");
            RenderPipeline.SubmitRenderRequest(eye,request);
        }

        void Capture(string name)
        {
            Debug.Log($"Capture {name} {Screen.width} x {Screen.height}");
            if (Screen.width==0 || Screen.height==0) return;
            var old=RenderTexture.active;
            DrawGuide();
            RenderPreview();
            RenderTexture.active=preview;
            var shot=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
            shot.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);
            shot.Apply();
            wallBrightness=shot.GetPixelBilinear(.59f,.69f).grayscale;
            RenderTexture.active=old;
            File.WriteAllBytes(Path.Combine(Application.dataPath,"..",name+".png"),shot.EncodeToPNG());
            Destroy(shot);
        }

        // Run the real player in an isolated session via -valcraftCheck.
        IEnumerator CheckGame()
        {
            Application.runInBackground=true;
            preview=eye.targetTexture=new RenderTexture(Screen.width, Screen.height,24);
            var frame=new WaitForEndOfFrame();
            if (Array.IndexOf(Environment.GetCommandLineArgs(),"-valcraftPreloadCheck")>=0)
            {
                yield return CheckStreamingGame();
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(),"-valcraftNoirecimeCheck")>=0)
            {
                yield return CheckNoirecimeGame();
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(),"-valcraftEscortCheck")>=0)
            {
                yield return CheckEscortGame();
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(),"-valcraftSkyCheck")>=0)
            {
                yield return CheckSkyGame();
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(),"-valcraftTidesCheck")>=0)
            {
                yield return CheckTidesGame();
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(),"-valcraftCoopCheck")>=0)
            {
                yield return CheckCoopGame();
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(),"-valcraftTrailCheck")>=0)
            {
                yield return CheckTrailGame();
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(),"-valcraftWorldgenCheck")>=0)
            {
                yield return CheckWorldgenGame();
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(),"-valcraftLanCheck")>=0)
            {
                yield return CheckLanGame();
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(),"-valcraftUltraPlusCheck")>=0)
            {
                yield return CheckUltraPlusGame();
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(),"-valcraftFarmCheck")>=0)
            {
                yield return CheckFarmAdvancedGame();
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(),"-valcraftNatureCheck")>=0)
            {
                yield return CheckNatureGame();
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(),"-valcraftQuestsCheck")>=0)
            {
                yield return CheckQuestsGame();
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(),"-valcraftBuildingCheck")>=0)
            {
                yield return CheckBuildingGame();
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(),"-valcraftDragonsCheck")>=0)
            {
                yield return CheckDragonBondGame();
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(),"-valcraftExpeditionsCheck")>=0)
            {
                yield return CheckExpeditionGame();
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(),"-valcraftWeatherCheck")>=0)
            {
                yield return CheckWeatherAndLighting();
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(),"-valcraftGraphicsCheck")>=0)
            {
                yield return CheckGraphicsProfiles();
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(),"-balloonOnly")>=0)
            {
                yield return frame;
                Play();
                player.State.balloon=true;
                player.State.feet=new Vector3(96.5f,49,60.5f);
                foreach (int pitch in new[]{14,47,89})
                {
                    player.State.pitch=pitch;
                    eye.transform.SetPositionAndRotation(player.Eyes,player.Rotation);
                    SyncLife();
                    Require(gondola.gameObject.activeInHierarchy,"Basket visible at "+pitch);
                    Capture("Nacelle"+pitch);
                }
                Application.Quit();
                yield break;
            }
            for (int i=0;i<8;i++) yield return frame;
            Capture("Accueil");
            ClickMenu(new Vector2(mid,424));
            if (mode!=ScreenMode.Playing) { Debug.LogError("Play button"); Application.Quit(1); yield break; }
            player.Step(Vector3.zero,false,false,.016f);
            UpdateTarget();
            yield return null;
            yield return frame;
            Capture("Vallee");
            try
            {
                Require(player.Grounded && !player.Blocked(player.State.feet),"Spawn");
                float start=player.State.feet.y;
                for (int i=0;i<30;i++) player.Step(Vector3.zero,false,i==0,1f/60);
                Require(player.State.feet.y>start+1,"Jump");
                for (int i=0;i<60;i++) player.Step(Vector3.zero,false,false,1f/60);
                Require(player.Grounded,"Land");
                player.State.pitch=36;
                eye.transform.rotation=player.Rotation;
                UpdateTarget();
                Require(targeting && !player.CanPlace(Vector3Int.FloorToInt(player.State.feet)),"Pick and collision");
                var block=adjacent;
                player.State.selection=8;
                Require(Edit(false) && valley.Get(block)==Block.Sunstone,"Place");
                UpdateTarget();
                Require(hit==block && Edit(true) && valley.Get(block)==Block.Air,"Break");
                UpdateTarget();
                Require(Edit(false),"Rebuild");
                Require(save.Write(player.State,valley) && save.Write(player.State,valley),"Save and backup");
                var loaded=save.Load();
                var restored=new Valley(loaded.changes);
                var resume=new Explorer(restored,loaded);
                Require(restored.Get(block)==Block.Sunstone && resume.Selected==Block.Sunstone &&
                    Vector3.Distance(resume.State.feet,player.State.feet)<.001f,"Load");
                var swimmer=new Explorer(restored,new Progress { feet=new Vector3(96,15,96) });
                Require(swimmer.Swimming,"Lake");
                for (int i=0;i<30;i++) swimmer.Step(Vector3.up,false,false,1f/60);
                Require(swimmer.State.feet.y>16,"Swim");
                player.State.flying=true;
                player.Step(Vector3.up,false,false,.1f);
                Require(player.State.feet.y>start+.8f,"Flight");
            }
            catch (Exception ex) { Debug.LogException(ex); Application.Quit(1); yield break; }
            player.Home();
            player.State.pitch=36;
            eye.transform.SetPositionAndRotation(player.Eyes,player.Rotation);
            strike=0;
            UpdateTarget();
            yield return null;
            yield return frame;
            Capture("Construction");
            Pause();
            Capture("Pause");
            ClickMenu(new Vector2(mid,350));
            yield return null;
            yield return frame;
            Capture("Commandes");
            ClickMenu(new Vector2(mid,605));
            if (mode!=ScreenMode.Pause) { Debug.LogError("Back button"); Application.Quit(1); yield break; }
            RenderPreview();
            ClickMenu(new Vector2(mid,285));
            if (mode!=ScreenMode.Playing) { Debug.LogError("Resume button"); Application.Quit(1); yield break; }
            Debug.Log("OK Menu navigation");
            try { CheckWorkshop(); CheckTools(); CheckAdventure(); }
            catch (Exception ex) { Debug.LogException(ex); Application.Quit(1); yield break; }
            Debug.Log("VALCRAFT CHECK PASSED");
            Application.Quit();
        }

        void CheckWorkshop()
        {
            var old=JsonUtility.FromJson<Progress>("{\"version\":1,\"selection\":2,\"changes\":[]}");
            old.stock=new[] { 0,4,4,2,4,2,4,4,2,2,4,4,4 };
            var starter=new Workshop(old,true);
            foreach (var recipe in Workshop.Recipes)
            {
                if (recipe.Output<Block.Lantern || recipe.Output>Block.Frost) continue;
                Require(starter.MaxBatches(recipe)==2 && starter.Craft(recipe,2) &&
                    starter.Count(recipe.Output)==2*recipe.Yield,"Finite recipe "+recipe.Output);
            }
            Require(new Workshop(old,true).Count(Block.Planks)==0,"No refill on reload");
            var bag=player.Workshop;
            Require(!Adventure && bag.Available(Block.CoralStone) && bag.NextSlot(11,1)==12,"All creative items");
            OpenWorkshop();
            Capture("Atelier");
            ClickMenu(new Vector2(mid-224,295));
            Require(SelectedRecipe.Output==Block.Pavers,"Recipe selection");
            RenderPreview();
            ClickMenu(new Vector2(mid+250,443));
            Require(player.Selected==Block.Pavers && bag.Count(Block.Pavers)==0 && bag.Available(Block.Pavers),
                "Select a free material without changing the reserve");
            Capture("Reserve");
            ClickMenu(new Vector2(mid+320,98));
            Require(mode==ScreenMode.Playing && bag.NextSlot(12,1)==13,"Exit and scroll");
            UpdateTarget();
            var placed=adjacent;
            Require(Edit(false) && valley.Get(placed)==Block.Pavers && bag.Count(Block.Pavers)==0,"Place freely");
            Require(save.Write(player.State,valley),"Save workshop");
            var loaded=save.Load();
            var world=new Valley(loaded.changes);
            var explorer=new Explorer(world,loaded);
            Require(world.Get(placed)==Block.Pavers && explorer.Selected==Block.Pavers &&
                explorer.Workshop.Unlimited(Block.Pavers) && explorer.Workshop.Count(Block.Pavers)==0 && explorer.Workshop.Count(Block.Shale)==0,"Reload workshop");
            UpdateTarget();
            Require(Edit(true) && bag.Count(Block.Pavers)==0,"Remove creative block");
            OpenWorkshop();
            SelectRecipe(0);
            MakeRecipe();
            Play();
            UpdateTarget();
            Require(Edit(false) && bag.Count(Block.Lantern)==0 && player.Selected==Block.Lantern &&
                bag.TakeForPlacement(Block.Lantern),"Repeated placement without depletion");
            UpdateTarget();
            Capture("Lanterne");
        }

        void CheckTools()
        {
            var old=new Progress { stock=new int[17], selection=15, feet=valley.Spawn };
            old.stock[(int)Block.Frost]=7;
            var migrated=new Explorer(valley,old);
            Require(migrated.Selected==Block.Frost && migrated.Workshop.Count(Block.Frost)==7 &&
                migrated.Workshop.Count(Block.Shale)==0 && migrated.State.equipped==Tool.None,"Upgrade v0.2");
            var bag=player.Workshop;
            for (int i=1;i<=(int)Tool.Bucket;i++) Require(bag.Owns((Tool)i),"All tools ready");
            player.Home();
            eye.transform.SetPositionAndRotation(player.Eyes,player.Rotation);
            OpenWorkshop();
            RenderPreview();
            ClickMenu(new Vector2(mid-207,148));
            Require(SelectedRecipe.Gear==Tool.Pick,"Harvest tab");
            Capture("Outils");
            ClickMenu(new Vector2(mid+160,440));
            Require(Equipped==Tool.Pick && bag.Owns(Tool.Pick),"Equip via button");
            int amount=bag.Count(Block.Shale);
            MakeRecipe();
            Require(Equipped==Tool.None && !bag.Craft(SelectedRecipe,1) && bag.Count(Block.Shale)==amount,
                "Stow and prevent duplicate");
            MakeRecipe();
            Require(Equipped==Tool.Pick && bag.Count(Block.Shale)==amount,"Reequip at no cost");
            bag.Collect(Block.Wool);
            for (int i=0;i<16;i++) bag.Collect(Block.Planks);
            for (int i=0;i<Workshop.Recipes.Length;i++)
            {
                SelectRecipe(i);
                var r=SelectedRecipe;
                if (!r.IsTool)
                {
                    if (r.Output>=Block.Lantern && r.Output<=Block.Frost) continue;
                    int before=bag.Count(r.Output);
                    MakeRecipe();
                    Require(player.Selected==r.Output && bag.Count(r.Output)==before && bag.Unlimited(r.Output),"Select "+r.Name);
                }
                else
                {
                    if (!bag.Owns(r.Gear)) MakeRecipe();
                    Require(bag.Owns(r.Gear) && !bag.Craft(r,1),"Own "+r.Name);
                }
            }
            Require(bag.NextTool()==Tool.Pick,"Cycle tools");
            SelectRecipe(16); Capture("Exploration");
            SelectRecipe(13); Capture("Chantier");
            SelectRecipe(4); Capture("Materiaux");
            Play();
            Equip(Tool.Trowel);
            player.State.selection=(int)Block.Planks-1;
            player.State.feet+=new Vector3(3,2,-2);
            player.State.pitch=37;
            player.State.yaw=-9;
            eye.transform.SetPositionAndRotation(player.Eyes,player.Rotation);
            UpdateTarget();
            Capture("Truelle");
            Require(workArea.Count>0 && !workArea.Exists(p=>!player.CanPlace(p)),"Valid guide");
            player.Home();
            eye.transform.SetPositionAndRotation(player.Eyes,player.Rotation);
            targeting=true;
            hit=new Vector3Int(112,65,112);
            adjacent=hit+Vector3Int.up;
            void Fill(Block material,int radius)
            {
                for (int x=-1;x<=1;x++)
                for (int z=-1;z<=1;z++)
                for (int y=-radius;y<=radius;y++)
                    valley.Set(hit+new Vector3Int(x,y,z),material);
            }
            void ActionTest(Tool tool,Block before,Block after,int count,int radius=0)
            {
                Fill(before,radius);
                Equip(tool);
                Require(ApplyArea() && workArea.Count==count && workArea.TrueForAll(p=>valley.Get(p)==after),
                    $"Use {tool} ({count})");
            }
            ActionTest(Tool.Pick,Block.Shale,Block.Air,9);
            ActionTest(Tool.Spade,Block.Sand,Block.Air,9);
            ActionTest(Tool.Saw,Block.Cedar,Block.Air,3,1);
            ActionTest(Tool.Shears,Block.Pine,Block.Air,27,1);
            ActionTest(Tool.Mallet,Block.Shale,Block.Planks,5);
            Fill(Block.Air,1);
            ActionTest(Tool.Trowel,Block.Shale,Block.Planks,9);
            Fill(Block.Air,1);
            ActionTest(Tool.Brush,Block.Shale,Block.Planks,9);
            ActionTest(Tool.Plumb,Block.Shale,Block.Planks,5);
            Fill(Block.Air,1);
            Equip(Tool.Trowel);
            player.State.selection=(int)Block.Moss-1;
            int left=bag.Count(Block.Moss);
            Require(ApplyArea() && bag.Count(Block.Moss)==left && valley.Get(adjacent)==Block.Moss,
                "Unlimited creative building stock");
            Equip(Tool.Scope); UseTool(false);
            Require(zoom && eye.fieldOfView==20,"Zoom");
            Equip(Tool.Tape); UseTool(false); hit+=Vector3Int.right*5; UseTool(false);
            Require(eye.fieldOfView==72 && measureStart==null && toast.StartsWith("5"),"Tape");
            player.State.feet=new Vector3(110,69,110);
            Equip(Tool.Compass); UseTool(false);
            Require(Mathf.Abs(player.State.yaw)>1,"Compass");
            Equip(Tool.Anchor); UseTool(false);
            player.Home(); UseTool(true);
            Require(player.State.feet==player.State.anchor,"Anchor");
            player.Home();
            var anchorCell=Vector3Int.FloorToInt(player.State.anchor);
            valley.Set(anchorCell,Block.Shale);
            UseTool(true);
            Require(player.State.feet==valley.Spawn,"Obstructed anchor");
            valley.Set(anchorCell,Block.Air);
            Require(save.Write(player.State,valley),"Save tools");
            var restored=new Explorer(valley,save.Load());
            Require(restored.State.equipped==Tool.Anchor && restored.State.hasAnchor &&
                restored.Workshop.Owns(Tool.Pick) && restored.Workshop.Owns(Tool.Brush),"Load tools");
        }

        void CheckRealm()
        {
            var state=player.State;
            var bag=player.Workshop;
            var original=Drake;
            var legacy=JsonUtility.FromJson<Progress>("{\"dragon\":{\"name\":\"Lune\",\"age\":20,\"found\":true,\"meals\":3},\"riding\":true}");
            legacy.feet=valley.Spawn;
            var old=new Explorer(valley,legacy,true);
            Require(old.State.riding && old.State.Active.Adult && old.State.Active.name=="Lune" &&
                !old.State.companions[0].found,"Upgrade v0.7 adult");
            ToggleRide();
            UsePower();
            Require(player.wind>0,"Aurore wind");
            OpenKingdom();
            Capture("Royaume");
            ClickMenu(new Vector2(mid+218,574));
            Require(mode==ScreenMode.Playing && !state.riding && !player.Swimming,"Enter western mine");
            AdvanceDragon(.03f);
            UpdateTarget();
            Capture("EntreeMine");
            for (int i=0;i<320;i++) player.Step(Vector3.forward,false,false,.02f);
            Require(!player.Swimming && state.feet.x<42 && state.feet.y>=8 && state.feet.y<9,$"Walk down into dry caves {state.feet}");
            state.pitch=4;
            state.feet=new Vector3(43.1f,8.01f,45.5f);
            AdvanceDragon(.04f);
            eye.transform.SetPositionAndRotation(player.Eyes,player.Rotation);
            UpdateTarget();
            toastUntil=0;
            Capture("Mine");
            var gems=new[]{new Vector3Int(39,9,42),new Vector3Int(39,9,48),new Vector3Int(32,9,43),new Vector3Int(20,9,48)};
            for (int i=0;i<4;i++)
            {
                hit=gems[i];
                Require(valley.Get(hit)==Jewel(i+1) && Edit(true) && bag.Count(Jewel(i+1))==1,"Mine "+Jewel(i+1));
            }
            for (int i=0;i<12;i++) bag.Collect(Block.Apple);
            for (int i=1;i<=3;i++)
            {
                OpenKingdom();
                RenderPreview();
                ClickMenu(new Vector2(mid-297+i*191,221));
                Require(chosen==i,"Race selection");
                ChooseDragon();
                Require(state.breed==i-1 && !Breed(i).found,"No remote offering");
                SkyGuide();
                Require(skyDestination==i,"Sky guide");
                state.feet=Sanctuary(i)+new Vector3(0,-1.29f,-4);
                state.yaw=0;
                state.pitch=0;
                Require(!player.Blocked(state.feet) && AtShrine(i),"Reach sanctuary");
                AdvanceDragon(.04f);
                eye.transform.SetPositionAndRotation(player.Eyes,player.Rotation);
                UpdateTarget();
                if (i==1) { toastUntil=0; Capture("Sanctuaire"); }
                OpenKingdom();
                RenderPreview();
                int jewelsBefore=bag.Count(Jewel(i));
                ClickMenu(new Vector2(mid+222,444));
                Require(state.breed==i && Drake.found && !Drake.Hatched && bag.Count(Jewel(i))==jewelsBefore-1,"Offer gem for egg");
                AdvanceDragon(21);
                for (int j=0;j<3;j++) { FeedDragon(); AdvanceDragon(11); }
                Require(Drake.Adult && Drake!=original,"Raise "+Races[i]);
                Drake.name="Ami"+i;
                state.feet=Sanctuary(i)+new Vector3(0,5,-11);
                RecallDragon();
                eye.transform.SetPositionAndRotation(player.Eyes,player.Rotation);
                UpdateTarget();
                toastUntil=0;
                Capture(Races[i]);
                if (i==1)
                {
                    state.feet=new Vector3(39.5f,8.01f,45.5f);
                    valley.Set(new Vector3Int(40,8,45),Block.Ruby);
                    UsePower();
                    Require(bag.Count(Block.Ruby)>0 && valley.Get(40,8,45)==Block.Ruby,"Braise preserves placed gems");
                }
                if (i==2)
                {
                    state.feet=new Vector3(96.5f,68.01f,95.5f);
                    UsePower();
                    Require(valley.Get(96,67,102)==Block.Ice,"Givre ice bridge");
                }
                if (i==3)
                {
                    state.feet=new Vector3(31.5f,8.01f,45.5f);
                    state.yaw=270;
                    eye.transform.SetPositionAndRotation(player.Eyes,player.Rotation);
                    UsePower();
                    Require(sight>0 && veins[3].HasValue,"Astral sees diamonds");
                    UpdateTarget();
                    Capture("Vision");
                }
            }
            Require(save.Write(state,valley),"Save kingdom");
            var loaded=save.Load();
            var restored=new Explorer(valley,loaded,true);
            var replay=new Valley(loaded.changes,loaded.chests);
            Require(restored.State.breed==3 && restored.State.Active.name=="Ami3" && loaded.dragon.name=="Éclair" &&
                loaded.companions[0].Adult && loaded.companions[1].Adult && loaded.companions[2].Adult &&
                !loaded.companions[3].found && replay.Get(gems[3])==Block.Air &&
                replay.Get(40,8,45)==Block.Ruby,"Reload four dragons and mined terrain");
            chosen=0;
            ChooseDragon();
            Require(Drake==original && Drake.Adult && PetName=="Éclair","Reunite with original dragon");
        }

        void CheckDragon()
        {
            player.Home();
            Equip(Tool.None);
            OpenDragonBook();
            Capture("CarnetDragon");
            ClickMenu(new Vector2(mid,520));
            Require(guiding && mode==ScreenMode.Playing && Vector3.Dot(eye.transform.forward,NestDelta.normalized)>.999f,
                "Guide to dragon nest");
            var state=player.State;
            state.feet=nest.position+new Vector3(0,.5f,-3.6f);
            state.balloon=true;
            state.yaw=0;
            state.pitch=18;
            eye.transform.SetPositionAndRotation(player.Eyes,player.Rotation);
            AdvanceDragon(.03f);
            UpdateTarget();
            Capture("Nid");
            Require(aimedDragon && DragonClick(false) && !Drake.Hatched && !nest.gameObject.activeSelf,"Find egg on right island");
            AdvanceDragon(9);
            Require(save.Write(state,valley) && save.Load().dragon.age==9,"Save incubation");
            player.Home();
            AdvanceDragon(11);
            Require(Drake.Hatched && !Drake.Adult && wyrm.gameObject.activeSelf,"Hatch dragon");
            eye.transform.SetPositionAndRotation(player.Eyes,player.Rotation);
            UpdateTarget();
            toastUntil=0;
            Capture("Dragonet");
            OpenDragonBook();
            RenderPreview();
            ClickMenu(new Vector2(mid+250,258));
            Require(editingName,"Name button");
            draft="Éclair";
            RenderPreview();
            ClickMenu(new Vector2(mid,517));
            Require(PetName=="Éclair" && !editingName,"Custom dragon name");
            state.selection=(int)Block.Tomato-1;
            int before=player.Workshop.Count(Block.Tomato);
            Capture("MonDragon");
            ClickMenu(new Vector2(mid+120,524));
            FeedDragon();
            Require(Drake.meals==1 && player.Workshop.Count(Block.Tomato)==before-1,"One meal and cooldown");
            Play();
            ToggleRide();
            Require(!state.riding,"Cannot ride baby");
            for (int i=0;i<2;i++) { AdvanceDragon(10); FeedDragon(); }
            Require(Drake.Adult && player.Workshop.Count(Block.Tomato)==before-3,"Farm food raises adult");
            AdvanceDragon(9);
            UpdateTarget();
            Require(!state.followDragon && !wyrm.gameObject.activeSelf && !aimedDragon,"Dragon rests by default");
            OpenDragonBook();
            RenderPreview();
            ClickMenu(new Vector2(mid+173,385));
            AdvanceDragon(10);
            Require(state.followDragon && wyrm.gameObject.activeSelf && save.Write(state,valley) && save.Load().followDragon,"Optional persistent follow");
            ClickMenu(new Vector2(mid+173,385));
            Require(!state.followDragon && !wyrm.gameObject.activeSelf,"Stop following via journal");
            Play();
            state.feet=new Vector3(96.5f,47,51);
            RecallDragon();
            eye.transform.SetPositionAndRotation(player.Eyes,player.Rotation);
            UpdateTarget();
            toastUntil=0;
            Capture("Dragon");
            state.balloon=true;
            ToggleRide();
            for (int i=0;i<100;i++)
            {
                player.Step(new Vector3(0,1,1),false,false,.02f);
                AdvanceDragon(.02f);
            }
            Require(state.riding && !state.balloon && state.feet.y>59 && state.feet.z>70,"Ride above valley");
            eye.transform.SetPositionAndRotation(player.Eyes,player.Rotation);
            RideCamera();
            Require(rider.gameObject.activeInHierarchy && Vector3.Distance(eye.transform.position,player.Eyes)>5,"Chase camera");
            Capture("VolDragon");
            var wall=Vector3Int.FloorToInt(player.Eyes+new Vector3(0,.5f,-1));
            valley.Set(wall,Block.Shale);
            RideCamera();
            Require(!wyrm.gameObject.activeSelf && eye.transform.position==player.Eyes,"Camera clears walls");
            valley.Set(wall,Block.Air);
            RideCamera();
            Require(save.Write(state,valley),"Save mounted dragon");
            var reloaded=new Explorer(valley,save.Load(),true);
            Require(reloaded.State.riding && reloaded.State.dragon.Adult && reloaded.State.dragon.name=="Éclair",
                "Dragon name, growth and flight persist");
            player.Home();
            AdvanceDragon(.02f);
            Require(!state.riding && !wyrm.gameObject.activeSelf,"Home dismounts without following");
            ToggleRide();
            ToggleRide();
            Require(!state.riding && !wyrm.gameObject.activeSelf,"Rest after H dismount");
        }

        void CheckFarm()
        {
            player.Home();
            player.State.elapsed=0;
            Sky();
            var bag=player.Workshop;
            for (int i=0;i<20;i++)
                foreach (var b in new[]{Block.Planks,Block.Shale,Block.Sand,Block.Cedar,Block.Pine}) bag.Collect(b);
            OpenWorkshop();
            SelectRecipe(26);
            Capture("AtelierFerme");
            for (int i=26;i<=30;i++) { SelectRecipe(i); MakeRecipe(); }
            Play();
            Require(bag.Owns(Tool.Hoe) && bag.Owns(Tool.Water) && bag.Owns(Tool.Bucket),"Farm recipes");
            Equip(Tool.Hoe);
            var ground=new Vector3Int(96,23,50);
            hit=ground;
            adjacent=ground+Vector3Int.up;
            targeting=true;
            UseTool(false);
            Require(plots.Count==0 && valley.Get(adjacent)==Block.Planks,"Cannot sow through construction");
            hit=adjacent;
            Require(Edit(true),"Clear garden site");
            for (int i=0;i<4;i++)
            {
                hit=ground+Vector3Int.right*(i-2);
                adjacent=hit+Vector3Int.up;
                targeting=true;
                FarmData.seed=i;
                UseTool(false);
            }
            Require(plots.Count==4,"Plant four varieties");
            Equip(Tool.Water);
            foreach (var p in plots) Tend(p);
            GrowPlots(22.5f);
            Require(plots[0].Stage==3 && plots[3].Stage<3,"Watered growth");
            GrowPlots(23);
            player.State.feet=new Vector3(94.6f,24.01f,46.6f);
            player.State.yaw=19;
            player.State.pitch=12;
            eye.transform.SetPositionAndRotation(player.Eyes,player.Rotation);
            UpdateTarget();
            toastUntil=0;
            Capture("Potager");
            player.Home();
            foreach (var p in plots.ToArray()) Tend(p);
            Require(bag.Count(Block.Wheat)==3 && bag.Count(Block.Apple)==3 && bag.Count(Block.Tomato)==3 &&
                bag.Count(Block.Carrot)==3 && plots.Count==1,"Harvest and retain apple tree");
            var cow=animals.Find(a=>a.cow);
            var rabbit=animals.Find(a=>a.rabbit);
            var sheep=animals.Find(a=>!a.hen&&!a.rabbit&&!a.cow);
            var hen=animals.Find(a=>a.hen);
            foreach (var a in new[]{cow,rabbit,sheep,hen}) PetAction(a);
            Require(cow.follow && rabbit.friend && sheep.friend && hen.friend,"Feed and befriend all species");
            ToggleFollow(cow);
            Equip(Tool.Bucket); PetAction(cow);
            bag.Craft(Workshop.ForTool(Tool.Shears),1);
            Equip(Tool.Shears); PetAction(sheep);
            hen.cooldown=0;
            PetAction(hen);
            Require(bag.Count(Block.Milk)==1 && bag.Count(Block.Wool)==3 && bag.Count(Block.Egg)==1,"Milk, wool and egg");
            Equip(Tool.None);
            hit=ground; adjacent=hit+Vector3Int.up; targeting=true;
            int n=animals.Count;
            Plant(Block.Egg);
            GrowPlots(26);
            Require(animals.Count==n+1 && animals[n].baby>0 && bag.Count(Block.Egg)==0,"Hatch chick");
            aimedPet=null; aimedPlot=null;
            adjacent=new Vector3Int(94,24,48);
            player.State.selection=(int)Block.Gate-1;
            Require(Edit(false),"Place gate");
            hit=adjacent;
            Require(FarmClick(false) && valley.Get(hit)==Block.OpenGate && ClearGround((Vector3)hit),"Open gate");
            Require(FarmClick(false) && valley.Get(hit)==Block.Gate && !ClearGround((Vector3)hit),"Close gate");
            player.State.selection=(int)Block.Fence-1;
            adjacent=hit+Vector3Int.left;
            Require(Edit(false) && !ClearGround((Vector3)adjacent),"Fence blocks animals");
            player.State.selection=(int)Block.Gate-1;
            OpenInventory();
            Capture("SacFerme");
            Play();
            Require(save.Write(player.State,valley),"Save farm");
            var data=save.Load();
            Require(data.farm.herd.Count==n+1 && data.farm.herd[n].baby>0 && data.farm.herd.Find(a=>a.cow).friend &&
                !data.farm.herd.Find(a=>a.cow).follow && data.farm.plots[0].age>60 &&
                new Valley(data.changes,data.chests).Get(hit)==Block.Gate,"Reload farm and gate");
            player=new Explorer(valley,data,true);
            ResetLife();
            AdvanceLife(.02f);
            Require(animals.Count==n+1 && plots.Count==1 && plots[0].model,"Recreate farm models");
        }

        void CheckLife()
        {
            player.Home();
            var bag=player.Workshop;
            for (int i=0;i<8;i++) { bag.Collect(Block.Planks); bag.Collect(Block.Blossom); }
            bag.Collect(Block.Cedar);
            OpenWorkshop();
            SelectRecipe(24);
            Capture("Altitude");
            MakeRecipe();
            Play();
            UseTool(false);
            Require(player.State.balloon && Adventure,"Deploy balloon");
            for (int i=0;i<300;i++) player.Step(Vector3.up,false,false,.02f);
            var delta=new Vector3(64.5f,player.State.feet.y,96.5f)-player.State.feet;
            for (int i=0;i<1000 && delta.magnitude>.15f;i++)
            {
                player.Step(delta.normalized,false,false,.02f);
                delta=new Vector3(64.5f,player.State.feet.y,96.5f)-player.State.feet;
            }
            Require(delta.magnitude<.16f && player.State.feet.y>50,"Fly to floating island");
            player.State.pitch=47;
            eye.transform.SetPositionAndRotation(player.Eyes,player.Rotation);
            SyncLife();
            UpdateTarget();
            Capture("Ballon");
            for (int i=0;i<220;i++) player.Step(Vector3.down,false,false,.02f);
            player.State.pitch=28;
            eye.transform.SetPositionAndRotation(player.Eyes,player.Rotation);
            UpdateTarget();
            Require(targeting && valley.ChestAt(hit)?.treasure==3,"Reach third chest without stairs");
            UseTool(false);
            player.Home();
            SyncLife();
            OpenWorkshop();
            SelectRecipe(25);
            MakeRecipe();
            Play();
            var start=Vector3Int.FloorToInt(player.State.feet)+Vector3Int.right;
            for (int i=0;i<5;i++)
            {
                adjacent=start+Vector3Int.up*i;
                Require(Edit(false),"Stack ladder");
            }
            player.State.feet=(Vector3)start+new Vector3(.5f,.01f,.5f);
            for (int i=0;i<60;i++) player.Step(Vector3.up,false,false,.02f);
            Require(player.State.feet.y>start.y+4 && player.OnLadder,"Climb ladder");
            for (int i=0;i<60;i++) player.Step(Vector3.down,false,false,.02f);
            Require(player.Grounded,"Descend ladder");
            player.Home();
            player.State.feet=new Vector3(99.5f,valley.GroundTop(99,51)+1.01f,51.5f);
            player.State.yaw=16;
            eye.transform.SetPositionAndRotation(player.Eyes,player.Rotation);
            UpdateTarget();
            Capture("Prairie");
            
            for (int i=0;i<150;i++) AdvanceLife(.02f);
            Require(animals.Count>=10 && animals.Exists(a=>a.body.position!=a.home),"Animals wander");
            SyncLife();
            Require(daylight>0 && birds.volume==0 && crickets.volume==0,"Quiet days by default");
            player.State.elapsed=DayLength*.65f;
            AdvanceLife(.02f);
            SyncLife();
            player.State.yaw=0;
            player.State.pitch=-18;
            eye.transform.SetPositionAndRotation(player.Eyes,player.Rotation);
            UpdateTarget();
            Capture("Nuit");
            Require(daylight==0 && crickets.volume==0 && birds.volume==0 && breeze.volume>0,"Quiet nights by default");
            CycleAmbience();
            SyncLife();
            Require(crickets.volume>0 && birds.volume==0,"Optional night ambience");
            CycleAmbience();
            SyncLife();
            Require(crickets.volume==0 && birds.volume==0 && breeze.volume==0,"Disable ambience");
            CycleAmbience();
            Require(save.Write(player.State,valley),"Save time");
            var restored=save.Load();
            Require(restored.elapsed>380 && new Workshop(restored,true).Owns(Tool.Balloon) &&
                new Valley(restored.changes,restored.chests).Get(start)==Block.Ladder,"Reload time, balloon and ladder");
        }

        void CheckAdventure()
        {
            Pause();
            RenderPreview();
            ClickMenu(new Vector2(mid,478));
            RenderPreview();
            ClickMenu(new Vector2(mid+96,321));
            var bag=player.Workshop;
            Require(mode==ScreenMode.Title && Adventure && !player.State.flying &&
                bag.NextSlot(0,-1)==0 && !bag.Available(Block.Meadow) &&
                !bag.TakeForPlacement(Block.Meadow) && !bag.Owns(Tool.Pick),"Separate adventure with empty bag");
            Capture("Aventure");
            ClickMenu(new Vector2(mid,424));
            UpdateTarget();
            Require(mode==ScreenMode.Playing && valley.Chests.Length==3,"Start adventure");
            Capture("Depart");
            OpenInventory();
            Capture("SacVide");
            Require(!buttons.Exists(b=>b.action==MenuAction.Item || b.action==MenuAction.Gear),"Hide empty items and gear");
            Play();
            var treasures=valley.Chests;
            foreach (var t in treasures)
                Require(valley.Get(t.position+Vector3Int.down)!=Block.Air && !valley.CanRemove(t.position),
                    $"Treasure {t.treasure} at {t.position}");
            var trunk=new Vector3Int(87,0,54);
            while (trunk.y<Valley.Height && valley.Get(trunk)!=Block.Cedar) trunk+=Vector3Int.up;
            hit=trunk;
            Require(Edit(true) && player.Selected==Block.Cedar,"Collect first cedar");
            hit+=Vector3Int.up;
            Require(Edit(true) && bag.Count(Block.Cedar)==2,"Collect second cedar");
            OpenWorkshop();
            RenderPreview();
            ClickMenu(new Vector2(mid-224,295));
            Require(SelectedRecipe.Output==Block.Planks && bag.MaxBatches(SelectedRecipe)==2,"Plank recipe");
            MakeRecipe();
            SelectRecipe(20);
            Capture("Bivouac");
            MakeRecipe();
            Require(player.Selected==Block.Chest && bag.Count(Block.Cedar)==0 && bag.Count(Block.Planks)==1,
                "Two logs to first chest");
            Play();
            player.State.pitch=36;
            eye.transform.rotation=player.Rotation;
            UpdateTarget();
            var p=adjacent;
            Require(targeting && Edit(false) && player.Selected==Block.Planks,"Place chest");
            UpdateTarget();
            Require(hit==p && valley.Get(p)==Block.Chest,"Target chest");
            Capture("Stockage");
            OpenInventory(valley.ChestAt(p));
            Capture("CoffreVide");
            Require(buttons.FindAll(b=>b.action==MenuAction.Item).Count==1,"Only one stack with empty chest");
            ClickMenu(new Vector2(mid-292,557));
            Require(openChest.stock[(int)Block.Planks]==1 && !bag.Available(Block.Planks),"Deposit one via UI");
            Play();
            Require(!Edit(true) && !bag.Available(Block.Chest),"Keep full chest intact");
            player.State.tools|=1<<(int)Tool.Brush;
            bag.Collect(Block.Soil);
            player.CheckSelection();
            Equip(Tool.Brush);
            Require(!ApplyArea() && valley.Get(p)==Block.Chest && bag.Count(Block.Soil)==1,"Protect storage from brush");
            Equip(Tool.None);
            var treasure=Array.Find(treasures,t=>t.treasure==1);
            OpenInventory(treasure);
            Capture("Coffre");
            ClickMenu(new Vector2(mid+270,557));
            Require(bag.Count(Block.Planks)==6 && treasure.stock[(int)Block.Planks]==0,"Take stack via UI");
            RenderPreview();
            ClickMenu(new Vector2(mid-342,217));
            ClickMenu(new Vector2(mid-104,557));
            Require(bag.Count(Block.Planks)==0 && treasure.stock[(int)Block.Planks]==6,"Deposit stack via UI");
            RenderPreview();
            ClickMenu(new Vector2(mid+76,557));
            Require(bag.Count(Block.Planks)==1 && treasure.stock[(int)Block.Planks]==5,"Take one via UI");
            OpenInventory();
            Capture("Inventaire");
            Require(buttons.FindAll(b=>b.action==MenuAction.Item).Count==2 &&
                buttons.FindAll(b=>b.action==MenuAction.Gear).Count==1,"Only stocked blocks and owned gear");
            ClickMenu(new Vector2(mid-351,195));
            Require(mode==ScreenMode.Inventory && CurrentChoice==(int)Block.Planks,"Select from backpack");
            ClickMenu(new Vector2(mid+252,549));
            Require(player.State.hotbar[9]==(int)Block.Planks,"Assign from backpack");
            ClickMenu(new Vector2(mid+307,98));
            UseShortcut(9);
            Require(mode==ScreenMode.Playing && player.Selected==Block.Planks,"Use tenth shortcut");
            Require(save.Write(player.State,valley),"Save adventure");
            var data=save.Load();
            var world=new Valley(data.changes,data.chests);
            var restored=new Explorer(world,data,true);
            Require(data.discoveries==1 && world.ChestAt(p).stock[(int)Block.Planks]==1 &&
                world.ChestAt(treasure.position).stock[(int)Block.Planks]==5 &&
                restored.Workshop.Count(Block.Planks)==1 && !restored.Workshop.Available(Block.Cedar),
                "Reload distinct inventories and discoveries");
            data.stock[(int)Block.Planks]=9998;
            Require(restored.Workshop.Transfer(world.ChestAt(treasure.position),Block.Planks,false,true)==1 &&
                world.ChestAt(treasure.position).stock[(int)Block.Planks]==4,"Partial transfer at capacity");
            OpenInventory(valley.ChestAt(p));
            Transfer(false,true);
            Play();
            Require(Edit(true) && bag.Count(Block.Chest)==1 && valley.Get(p)==Block.Air,"Recover empty chest");
            player.State.tools|=1<<(int)Tool.Trowel;
            Equip(Tool.Trowel);
            UpdateTarget();
            Require(!ApplyArea() && bag.Count(Block.Planks)==2,"Finite adventure building tools");
            Equip(Tool.None);
            Require(Edit(false) && bag.Count(Block.Planks)==1,"Finite basic placement");
            CheckLife();
            CheckFarm();
            CheckDragon();
            CheckRealm();
            CheckHome();
            CheckRefuge();
            CheckWorld();
            LoadWorld(false);
            Require(discovered==0 && !player.State.marked,"Separate world charts");
            Require(!Breed(4).found && residents[4]==null,"Independent refuge in creative");
            Require(!Drake.found && !player.State.riding && nest.gameObject.activeSelf,"Independent creative dragon");
            Require(!Adventure && player.Workshop.Unlimited(Block.Planks) && valley.Chests.Length==0,
                "Back to creative");
            CheckNewGames();
        }
    }
}
