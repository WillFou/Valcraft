using System;
using System.Collections;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Valcraft
{
    public sealed partial class Game
    {
        static Dragon AdultForBond() => new Dragon { found=true, age=Dragon.HatchTime, meals=3, flight=Dragon.Goal };

        static void CheckBondRules()
        {
            var egg=new Dragon();
            Require(!DragonBond.Interact(egg,0,BondAction.Pet,false) && !DragonBond.Equip(egg,0),"Unhatched egg cannot interact");
            var baby=new Dragon { found=true, age=Dragon.HatchTime };
            Require(!DragonBond.Interact(baby,0,BondAction.Treat,false,Block.Apple),"Treat does not replace growing meal");
            Require(DragonBond.Interact(baby,0,BondAction.Pet,false) && baby.bond==7 && baby.meals==0,"Baby can be petted, growth unchanged");
            Require(!DragonBond.Interact(baby,0,BondAction.Play,false),"Shared cooldown prevents repeat interaction");
            DragonBond.Advance(baby,17);
            Require(baby.bondCooldown==1 && !DragonBond.Interact(baby,0,BondAction.Pet,false),"Cooldown needs elapsed play time");
            DragonBond.Advance(baby,1);
            Require(DragonBond.Interact(baby,0,BondAction.Play,false) && baby.bond==13,"Cooldown expires at boundary");
            DragonBond.Meal(baby);
            Require(baby.bond==16,"Growth meal gives optional bond bonus");
            for (int breed=0;breed<Dragon.Species;breed++)
            {
                var d=AdultForBond();
                var favorite=DragonBond.Favorite(breed);
                Require(DragonBond.Interact(d,breed,BondAction.Treat,false,favorite) && d.bond==10 && d.meals==3,"Favorite treat bonus "+breed);
                DragonBond.Advance(d,18);
                Require(!DragonBond.Interact(d,breed,BondAction.Pet,true),"No interaction while mounted "+breed);
                Require(DragonBond.Interact(d,breed,BondAction.Treat,false,favorite==Block.Apple?Block.Carrot:Block.Apple) && d.bond==17,"Other treat "+breed);
                Require(!DragonBond.Equip(d,1),"Locked accessory "+breed);
                DragonBond.Fly(d,99);
                Require(d.bond==17 && d.bondMeters==99,"No early flight reward "+breed);
                DragonBond.Fly(d,1);
                Require(d.bond==19 && d.flight==Dragon.Goal,"Training and bond are independent "+breed);
                DragonBond.Power(d,breed);
                Require(d.bond>=21 && d.bondPowers==1 && DragonBond.Equip(d,1),"First unlock "+breed);
                Require(!DragonBond.Equip(d,3) && d.bondAccessory==1,"Cannot equip crown early "+breed);
                DragonBond.Fly(d,9000);
                Require(d.bond==100 && d.bondMeters==DragonBond.DistanceLimit && DragonBond.Equip(d,3),"Progress capped "+breed);
                DragonBond.Advance(d,1e6f);
                Require(d.bond==100 && d.bondCooldown==0,"No affection decay "+breed);
            }
            var legacy=JsonUtility.FromJson<Dragon>("{\"found\":true,\"age\":20,\"meals\":3,\"flight\":250,\"name\":\"Ancien\"}");
            DragonBond.Normalize(legacy);
            Require(legacy.Adult && legacy.Trained && legacy.name=="Ancien" && legacy.bond==0,"Old JSON keeps all existing dragon properties");
            legacy.bond=999; legacy.bondAccessory=-1; legacy.bondMeters=float.NaN; legacy.bondCooldown=float.PositiveInfinity;
            DragonBond.Normalize(legacy);
            Require(legacy.bond==100 && legacy.bondAccessory==0 && legacy.bondMeters==0 && legacy.bondCooldown==0,"Malformed optional fields normalized");
        }

        IEnumerator CheckDragonBondGame()
        {
            var frame=new WaitForEndOfFrame();
            for (int i=0;i<8;i++) yield return frame;
            string path=null;
            try
            {
                CheckBondRules();
                var land=new Valley();
                var state=new Explorer(land,null,true).State;
                state.dragon=AdultForBond(); state.dragon.name="Éclair";
                state.companions[0]=AdultForBond(); state.companions[0].name="Flamme";
                state.adventureMode=true;
                Directory.CreateDirectory(DirectoryPath);
                path=Path.Combine(DirectoryPath,"aventure-dragon-check-"+Guid.NewGuid().ToString("N")+".json");
                var file=new LocalSave(path);
                Require(file.Write(state,land) && SwitchWorld(file,state,true,land),"Dedicated dragon test slot");
                Play();
                // Actual UI: historical J book, new screen, then a pet action.
                OpenDragonBook(); RenderPreview();
                ClickMenu(new Vector2(mid+100,429)); RenderPreview();
                Require(mode==ScreenMode.DragonBond,"Bond page reachable from old journal");
                Capture("Dragons-Complicite");
                ClickMenu(new Vector2(mid-220,452));
                Require(mode==ScreenMode.Playing && Drake.bond==7 && bondGestureTime>0 && wyrm.gameObject.activeSelf,"Pet button recalls and animates companion");
                Require(!PerformBondAction(BondAction.Play) && Drake.bond==7,"Repeat action rejected");
                AdvanceDragon(18);
                Require(Drake.bondCooldown==0 && bondGestureTime==0,"Gameplay advances reaction and cooldown");
                int before=player.Workshop.Count(Block.Apple);
                Require(player.Workshop.Collect(Block.Apple),"Test apple collected");
                OpenDragonBond(); RenderPreview();
                ClickMenu(new Vector2(mid+220,452));
                Require(Drake.bond==17 && player.Workshop.Count(Block.Apple)==before && Drake.meals==3 && !player.State.riding,"Adult treat consumes exactly one item");
                AdvanceDragon(18);
                Require(PerformBondAction(BondAction.Play) && Drake.bond==23,"Play unlocks scarf");
                OpenDragonBond(); RenderPreview();
                ClickMenu(new Vector2(mid,534));
                Require(Drake.bondAccessory==1 && bondModels[1].gameObject.activeSelf && !bondModels[2].gameObject.activeSelf,"Accessory menu equips only the unlocked model");
                Play(); RecallDragon(); Capture("Dragons-Foulard");
                // Actual Explorer.Step, already trained: movement still records the new progress.
                player.State.feet=new Vector3(96.5f,90,51.5f);
                player.State.yaw=0; ToggleRide();
                float old=Drake.bondMeters;
                for (int i=0;i<100;i++) player.Step(new Vector3(0,0,1),false,false,.02f);
                Require(Drake.bondMeters>old && Drake.flight==Dragon.Goal,"Real movement counts beyond training cap");
                old=Drake.bondMeters; player.Home();
                Require(Drake.bondMeters==old,"Teleport does not count as flight");
                chosen=1; ChooseDragon();
                Require(Drake.name=="Flamme" && Drake.bond==0 && !bondModels[1].gameObject.activeSelf,"Each breed has separate progression and cosmetics");
                Require(PerformBondAction(BondAction.Pet) && Drake.bond==5,"Brave breed pet preference");
                chosen=0; ChooseDragon();
                Require(Drake.bond==23 && Drake.bondAccessory==1 && bondModels[1].gameObject.activeSelf,"Switching back restores appearance and score");
                AdvanceRefuge(18);
                Require(Breed(1).bondCooldown==0 && Breed(1).bond==5,"Inactive companion cooldown advances without score decay");
                dirty=true; SaveNow();
                var restored=file.Load();
                Require(restored!=null && restored.dragon.bond==23 && restored.dragon.bondAccessory==1 &&
                    restored.companions[0].bond==5 && restored.dragon.bondMeters>0 && restored.dragon.Trained,"New fields serialized independently");
                Require(SwitchWorld(file,restored,true) && Drake.bondAccessory==1 && bondModels[1].gameObject.activeSelf,"Rebuild cosmetic on world load");
                Debug.Log("VALCRAFT DRAGONS CHECK PASSED");
                Application.Quit();
            }
            catch (Exception ex) { Debug.LogException(ex); Application.Quit(1); }
            finally
            {
                started=false;
                if (path!=null)
                    foreach (string suffix in new[]{"",".tmp",".bak"})
                        try { File.Delete(path+suffix); } catch (IOException ex) { Debug.LogWarning(ex); }
            }
        }
    }
}
