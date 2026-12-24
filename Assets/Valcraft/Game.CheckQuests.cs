using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace Valcraft
{
    public sealed partial class Game
    {
        static QuestDefinition Mission(QuestId id) => QuestJournal.Catalog[(int)id];
        static int QuestValue(Progress state,QuestId id) => QuestJournal.Value(state,Mission(id));

        static void CheckQuestRules()
        {
            Require(QuestJournal.Catalog.Length==QuestJournal.Count,"Stable quest catalog length");
            for (int i=0;i<QuestJournal.Count;i++)
            {
                var d=QuestJournal.Catalog[i];
                Require((int)d.Id==i && d.Target>0 && d.RewardCount>0 && d.Reward>Block.Brick &&
                    (int)d.Reward<=Explorer.Slots,"Stable unique quest and finite reward "+i);
            }
            var legacy=JsonUtility.FromJson<Progress>("{\"version\":1,\"worldSeed\":123,\"adventureMode\":true,\"visited\":31,\"discoveries\":1,\"dragon\":{\"found\":true,\"age\":20,\"meals\":3,\"flight\":250}}");
            var bag=new Workshop(legacy,true);
            QuestJournal.Normalize(legacy);
            QuestJournal.Observe(legacy);
            Require(QuestValue(legacy,QuestId.Treasure)==1 && QuestValue(legacy,QuestId.AllBiomes)==5 &&
                QuestValue(legacy,QuestId.Hatch)==1 && QuestValue(legacy,QuestId.Flight)==250 &&
                QuestValue(legacy,QuestId.Harvest)==0 && QuestValue(legacy,QuestId.Plan)==0,"Legacy evidence recognized without fabricated construction history");
            Require(QuestJournal.Total(legacy)==11 && !QuestJournal.Available(legacy,Mission(QuestId.FirstSeal)),"Missing expedition quests excluded");
            legacy.expeditions=new[]{new ExpeditionSite {kind=0,chest=new Vector3Int(25,40,25),collected=true},
                new ExpeditionSite {kind=1,chest=new Vector3Int(35,40,25)},
                new ExpeditionSite {kind=1,chest=new Vector3Int(35,40,35),collected=true},null};
            Require(QuestValue(legacy,QuestId.FirstSeal)==1 && !QuestJournal.Available(legacy,Mission(QuestId.ThreeSeals)),"Count unique valid expedition kinds");
            legacy.expeditions=ExpeditionSite.Normalize(legacy.expeditions);
            Require(QuestJournal.Total(legacy)==12,"First seal available only with generated site");
            legacy.companions=new[]{new Dragon {found=true,age=20,meals=3,bond=19,bondPowers=2},new Dragon {found=true,age=20,meals=3,bond=17,bondPowers=2}};
            Require(QuestValue(legacy,QuestId.Friend)==19 && QuestValue(legacy,QuestId.Powers)==2,"Dragon progress not summed across companions");
            legacy.companions[1].bond=20; legacy.companions[1].bondPowers=3;
            Require(QuestJournal.Observe(legacy) && QuestJournal.Ready(legacy,Mission(QuestId.Friend)) && QuestJournal.Ready(legacy,Mission(QuestId.Powers)),"Inactive dragon milestones recognized");
            legacy.companions[1].bond=0;
            Require(QuestValue(legacy,QuestId.Friend)==20,"Completed milestone cannot regress");
            var classic=new Progress(); var creativeBag=new Workshop(classic,false); QuestJournal.Normalize(classic);
            Require(QuestJournal.Total(classic)==8 && QuestJournal.Total(classic,true)==0,"Classic creative has eight attainable quests");
            Require(!QuestJournal.Track(classic,(int)QuestId.Treasure) && !QuestJournal.TryClaim(classic,creativeBag,(int)QuestId.Treasure),"Unavailable quests cannot be tracked or claimed");
            Require(!QuestJournal.TryClaim(classic,creativeBag,(int)QuestId.Harvest),"Incomplete reward refused");
            QuestJournal.Record(classic,QuestEvent.Harvest,19);
            Require(QuestJournal.Track(classic,(int)QuestId.Harvest) && classic.quests.tracked==(int)QuestId.Harvest+1,"Pin incomplete quest");
            QuestJournal.Record(classic,QuestEvent.Harvest,-1);
            Require(QuestValue(classic,QuestId.Harvest)==19,"Negative events ignored");
            QuestJournal.Record(classic,QuestEvent.Harvest,int.MaxValue);
            QuestJournal.Observe(classic);
            Require(classic.quests.harvested==20,"Counter saturates without overflow");
            var limited=new Progress { adventureMode=true };
            var finite=new Workshop(limited,true);
            QuestJournal.Normalize(limited);
            QuestJournal.Record(limited,QuestEvent.Harvest,20);
            QuestJournal.Observe(limited);
            limited.stock[(int)Block.Pavers]=9992;
            Require(!QuestJournal.TryClaim(limited,finite,(int)QuestId.Harvest) && limited.stock[(int)Block.Pavers]==9992 &&
                !QuestJournal.Claimed(limited,Mission(QuestId.Harvest)),"Adventure full bag refuses entire reward");
            limited.stock[(int)Block.Pavers]=9991;
            Require(QuestJournal.TryClaim(limited,finite,(int)QuestId.Harvest) && limited.stock[(int)Block.Pavers]==9999,"Exact adventure reward");
            classic.stock[(int)Block.Pavers]=9992;
            Require(!QuestJournal.TryClaim(classic,bag,(int)QuestId.Harvest),"Other world's bag refused");
            Require(QuestJournal.TryClaim(classic,creativeBag,(int)QuestId.Harvest) &&
                classic.stock[(int)Block.Pavers]==9992 && classic.quests.tracked==0,"Creative claim and automatic unpin");
            Require(!QuestJournal.TryClaim(classic,creativeBag,(int)QuestId.Harvest) && QuestJournal.Total(classic,true)==1,"No duplicate stars or rewards");
            var roundTrip=JsonUtility.FromJson<Progress>(JsonUtility.ToJson(classic));
            var roundBag=new Workshop(roundTrip,false); QuestJournal.Normalize(roundTrip);
            roundTrip.stock[(int)Block.Pavers]=0;
            Require(!QuestJournal.TryClaim(roundTrip,roundBag,(int)QuestId.Harvest) && QuestJournal.Total(roundTrip,true)==1,"Claim persisted even after spending reward");
            Require(QuestJournal.Total(legacy,true)==0,"World journals are independent");
            classic.quests.harvested=-9; classic.quests.placed=int.MaxValue; classic.quests.completed=-1; classic.quests.claimed=-1; classic.quests.tracked=int.MaxValue;
            QuestJournal.Normalize(classic);
            Require(classic.quests.harvested==0 && classic.quests.placed==20 && classic.quests.completed==0 && classic.quests.claimed==0 && classic.quests.tracked==0,"Malformed journal values normalized");
        }

        IEnumerator CheckQuestsGame()
        {
            var frame=new WaitForEndOfFrame();
            for (int i=0;i<8;i++) yield return frame;
            string path=null;
            try
            {
                CheckQuestRules();
                var land=new Valley();
                var state=new Explorer(land,null,true).State;
                state.adventureMode=true;
                Directory.CreateDirectory(DirectoryPath);
                path=Path.Combine(DirectoryPath,"aventure-quest-check-"+Guid.NewGuid().ToString("N")+".json");
                var file=new LocalSave(path);
                Require(file.Write(state,land) && SwitchWorld(file,state,true,land),"Isolated quest world");
                Play();
                state=player.State;
                var bag=player.Workshop;
                player.State.feet=new Vector3(20.5f,112.01f,20.5f);
                var cell=new Vector3Int(24,112,25);
                valley.Set(cell,Block.Air); hit=cell;
                Require(!Edit(true) && QuestValue(state,QuestId.Harvest)==0,"Failed manual harvest not counted");
                valley.Set(cell,Block.Cedar);
                Require(Edit(true) && QuestValue(state,QuestId.Harvest)==1,"Actual manual harvest event");
                state.selection=(int)Block.Cedar-1; adjacent=cell;
                Require(Edit(false) && QuestValue(state,QuestId.Place)==1,"Actual manual placement event");
                Require(!Edit(false) && QuestValue(state,QuestId.Place)==1,"Rejected placement not counted");
                state.tools|=(1<<(int)Tool.Pick)|(1<<(int)Tool.Mallet);
                Equip(Tool.Pick);
                hit=new Vector3Int(36,112,35); adjacent=hit+Vector3Int.up; targeting=true;
                for (int x=-1;x<=1;x++) for (int z=-1;z<=1;z++) valley.Set(hit+new Vector3Int(x,0,z),Block.Shale);
                Require(ApplyArea() && QuestValue(state,QuestId.Harvest)==10,"Nine successful tool harvests counted");
                Require(!ApplyArea() && QuestValue(state,QuestId.Harvest)==10,"Failed tool harvest not counted");
                Equip(Tool.Mallet); hit=new Vector3Int(45,111,35); adjacent=hit+Vector3Int.up;
                for (int x=-2;x<=2;x++) for (int z=-2;z<=2;z++) valley.Set(adjacent+new Vector3Int(x,0,z),Block.Air);
                state.selection=(int)Block.Planks-1;
                Require(!ApplyArea() && QuestValue(state,QuestId.Place)==1,"Insufficient tool placement stock not counted");
                for (int n=0;n<5;n++) bag.Collect(Block.Planks);
                state.selection=(int)Block.Planks-1;
                Require(ApplyArea() && QuestValue(state,QuestId.Place)==6,"Five successful tool placements counted");
                Equip(Tool.None);
                for (int i=0;i<19;i++) { hit=cell; Require(Edit(true),"Harvest repetition "+i); adjacent=cell; state.selection=(int)Block.Cedar-1; Require(Edit(false),"Placement repetition "+i); }
                Require(QuestValue(state,QuestId.Harvest)==20 && QuestValue(state,QuestId.Place)==20,"Manual goals complete");
                // The atelier command is counted only after success, not on selecting an already-owned tool.
                OpenWorkshop(); SelectRecipe(Array.FindIndex(Workshop.Recipes,r=>r.Output==Block.Planks));
                MakeRecipe(); Require(QuestValue(state,QuestId.Craft)==0,"Failed recipe not counted");
                SelectRecipe(Array.FindIndex(Workshop.Recipes,r=>r.Gear==Tool.Pick)); MakeRecipe();
                Require(QuestValue(state,QuestId.Craft)==0,"Already owned tool not counted as fabrication");
                SelectRecipe(Array.FindIndex(Workshop.Recipes,r=>r.Output==Block.Planks));
                for (int i=0;i<3;i++) bag.Collect(Block.Cedar);
                for (int i=0;i<3;i++) MakeRecipe();
                Require(QuestValue(state,QuestId.Craft)==3,"Actual three workshop actions");
                Play();
                var plan=BuildingPlans.Catalog[1]; var origin=new Vector3Int(70,112,75);
                PrepareBuildingPlatform(plan,origin,0); SelectBuilding(1);
                Require(!BuildSelectedPlan(origin,0) && QuestValue(state,QuestId.Plan)==0,"Failed blueprint not counted");
                for (int id=1;id<plan.Costs.Length;id++) for (int n=0;n<plan.Costs[id];n++) bag.Collect((Block)id);
                Require(BuildSelectedPlan(origin,0) && QuestValue(state,QuestId.Plan)==1,"Successful blueprint counted once");
                // Exercise rendered journal controls, not just the rule methods.
                OpenQuests(); RenderPreview();
                ClickMenu(new Vector2(mid,176)); RenderPreview();
                Require(mode==ScreenMode.Quests && questTab==1,"Construction journal tab reachable");
                Capture("Quetes-Construction");
                float journalLeft=mid-376;
                ClickMenu(new Vector2(journalLeft+578,238)); RenderPreview();
                Require(state.quests.tracked==(int)QuestId.Harvest+1,"Follow button pins harvest quest");
                Play(); Capture("Quetes-Suivi"); OpenQuests(); RenderPreview();
                int pavers=bag.Count(Block.Pavers);
                ClickMenu(new Vector2(journalLeft+685,238)); RenderPreview();
                Require(bag.Count(Block.Pavers)==pavers+8 && QuestJournal.Claimed(state,Mission(QuestId.Harvest)) && state.quests.tracked==0,"UI claim gives eight pavers once");
                ClickMenu(new Vector2(journalLeft+685,238));
                Require(bag.Count(Block.Pavers)==pavers+8 && QuestJournal.Total(state,true)==1,"Repeated UI click cannot duplicate");
                Capture("Quetes-Recompense");
                SelectQuestTab(0); Capture("Quetes-Exploration"); SelectQuestTab(2); Capture("Quetes-Dragons");
                var saved=file.Load();
                Require(saved!=null && saved.quests!=null && saved.quests.claimed==state.quests.claimed && saved.stock[(int)Block.Pavers]==pavers+8,"Reward and claim written in same save");
                Require(!QuestJournal.TryClaim(saved,new Workshop(saved,true),(int)QuestId.Harvest),"Saved quest cannot be claimed again");
                Debug.Log("VALCRAFT QUESTS CHECK PASSED");
                Application.Quit();
            }
            catch (Exception ex) { Debug.LogException(ex); Application.Quit(1); }
            finally
            {
                started=false;
                if (path!=null) foreach (string suffix in new[]{"",".tmp",".bak"})
                    try { File.Delete(path+suffix); } catch (IOException ex) { Debug.LogWarning(ex); }
            }
        }
    }
}
