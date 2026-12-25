using System;
using System.Collections;
using UnityEngine;

namespace Valcraft
{
    public sealed partial class Game
    {
        void CheckSeaSeed(int seed)
        {
            var land=new Valley(seed:seed);
            var repeat=new Valley(seed:seed);
            var explorer=new Explorer(land,null,true);
            var deck=StandAt(land.Pier);
            Require(land.Pier==repeat.Pier && !explorer.Blocked(deck) && explorer.Blocked(deck-Vector3.up*.03f),
                "Accessible pier, seed "+seed);
            Require(land.Navigable(deck+Vector3.right*4),"Clear departure water");
            for (int i=0;i<3;i++)
            {
                var wreck=land.Wrecks[i];
                var chest=land.ChestAt(wreck);
                Require(wreck==repeat.Wrecks[i] && land.WreckAt(wreck)==i && land.Wet(wreck.x,wreck.z) &&
                    chest!=null && chest.stock[(int)Block.Diamond]==1,"Natural wreck "+i);
                for (int y=10;y<=19;y++) Require(land.Get(wreck.x,y,wreck.z)==Block.Air,"Open dive path "+y);
                for (int j=0;j<i;j++) Require((wreck-land.Wrecks[j]).sqrMagnitude>50*50,"Separate ships");
            }
        }

        void CheckMachinesPlay()
        {
            player.Home();
            var origin=Vector3Int.FloorToInt(valley.Spawn)+Vector3Int.forward*2;
            Device Add(int x,int z,Mechanism kind)
            {
                var d=new Device {cell=origin+new Vector3Int(x,0,z),kind=kind};
                Require(Grid.Install(valley,player,d),"Install "+kind);
                return d;
            }
            Device source=Add(-2,0,Mechanism.Lever);
            Device first=Add(-1,0,Mechanism.Gear);
            Device second=Add(0,0,Mechanism.Gear);
            Add(-1,1,Mechanism.Gear);
            Add(0,1,Mechanism.Gear);
            var door=Add(1,0,Mechanism.Gate);
            var lift=Add(-2,1,Mechanism.Lift);
            Require(player.Blocked(StandAt(door.cell)) && valley.IsLocked(door.cell+Vector3Int.up) &&
                valley.IsLocked(lift.cell+Vector3Int.up*7),"Gate and lift reservations");
            Require(!Grid.Install(valley,player,new Device {cell=door.cell,kind=Mechanism.Rail}),"Reject overlap");
            source.on=true; Grid.Resolve(); MachineTick(.25f);
            Require(second.powered && lift.powered && !player.Blocked(StandAt(door.cell)),"Powered cycle reaches consumers");
            player.State.feet=StandAt(door.cell);
            source.on=false; Grid.Resolve(); MachineTick(.25f);
            Require(door.open && !second.powered,"Gate cannot close on player");
            player.Home(); MachineTick(.25f);
            Require(!door.open,"Gate closes when clear");
            source.on=true; Grid.Resolve();
            player.State.feet=StandAt(lift.cell); targeting=false;
            Require(UseMachine() && vehicle==lift,"Board powered lift");
            for (int j=0;j<25;j++) if (RidingMachine) RideTick(.1f);
            Require(lift.raised && !RidingMachine && player.Blocked(player.State.feet-Vector3.up*.03f),"Raised lift supports rider");
            Require(UseMachine() && vehicle==lift,"Board return lift");
            for (int j=0;j<25;j++) if (RidingMachine) RideTick(.1f);
            Require(!lift.raised && !RidingMachine,"Lift returns");
            var a=Add(2,1,Mechanism.Rail);
            var b=Add(3,1,Mechanism.Rail);
            var c=Add(3,2,Mechanism.Rail);
            Require(Grid.Track(b,a,Vector3.right)==c,"Rail corner");
            player.State.feet=StandAt(a.cell);
            Require(UseMachine() && vehicle==a,"Board cart");
            for (int j=0;j<15;j++) if (RidingMachine) RideTick(.08f);
            Require(!RidingMachine && Vector3.Distance(player.State.feet,StandAt(c.cell))<.01f,"Cart reaches terminus");
            Require(Grid.Remove(player,first) && !Grid.Guards(first.cell) && !door.powered,"Cut circuit");
            if (first.model) Destroy(first.model.gameObject);
            player.Home();
            MachineTick(.35f);
            eye.transform.SetPositionAndRotation(player.Eyes,Quaternion.Euler(23,0,0));
            Capture("032-Machines");
        }

        void CheckMiningClicks()
        {
            var bag=player.Workshop;
            Require(!Adventure && bag.Owns(Tool.Pick),"Pick available without crafting");
            var cell=Vector3Int.FloorToInt(valley.Spawn)+Vector3Int.up*8;
            valley.Set(cell,Block.Shale);
            int before=bag.Count(Block.Shale);
            targeting=true;
            hit=cell;
            adjacent=cell+Vector3Int.up;
            MineClick(false);
            Require(mining.Hits==1 && mining.Required==6 && valley.Get(cell)==Block.Shale &&
                bag.Count(Block.Shale)==before,"One bare hit leaves rock and stock intact");
            Equip(Tool.Pick);
            MineClick(false);
            Require(mining.Hits==1 && mining.Required==2 && valley.Get(cell)==Block.Shale &&
                bag.Count(Block.Shale)==before,"First pick hit starts over");
            MineClick(false);
            Require(mining.Hits==0 && valley.Get(cell)==Block.Air && bag.Count(Block.Shale)==before,
                "Second pick hit removes a block without changing the creative reserve");
            Equip(Tool.None);
        }

        void CheckFullBar()
        {
            var s=player.State;
            var saved=s.hotbar;
            int selected=s.selection;
            var tool=s.equipped;
            var profile=hudMode;
            bool balloon=s.balloon;
            float stamp=selectionTime;
            try
            {
                s.hotbar=new int[]{1,2,3,4,5,6,7,8,9,10};
                Require(QuickSlots.Put(s.hotbar,9,(int)Block.Ladder),"Assign the tenth cell");
                Require(QuickSlots.Put(s.hotbar,0,-(int)Tool.Pick),"Tool shortcut");
                Require(QuickSlots.Put(s.hotbar,3,(int)Block.Ladder) && s.hotbar[9]==4,"Swap two cells");
                Require(QuickSlots.Put(s.hotbar,4,0),"Clear a cell");
                var original=(int[])s.hotbar.Clone();
                UseShortcut(0);
                Require(Equipped==Tool.Pick,"Tool in hand");
                UseShortcut(QuickSlots.WheelKey(s.hotbar,player.Workshop,HeldShortcut,1));
                Require(HeldShortcut==s.hotbar[9],"Wheel up wraps to zero");
                UseShortcut(QuickSlots.WheelKey(s.hotbar,player.Workshop,HeldShortcut,-1));
                Require(Equipped==Tool.Pick,"Wheel down wraps to the first tool");
                UseShortcut(3);
                Require(player.Selected==Block.Ladder && Equipped==Tool.None,"Block in hand");
                Require(QuickSlots.WheelKey(s.hotbar,player.Workshop,HeldShortcut,-1)==5,"Wheel skips empty cells");
                foreach (var m in new[]{HudMode.Full,HudMode.Compact,HudMode.Discreet})
                {
                    hudMode=m;
                    Capture("038-"+m);
                    Require(System.Linq.Enumerable.SequenceEqual(original,s.hotbar),"Same ten keys "+m);
                }
                hudMode=HudMode.Compact;
                s.equipped=Tool.Balloon;
                s.balloon=true;
                selectionTime=Time.time-3f;
                Capture("038-Ballon");
                Require(System.Linq.Enumerable.SequenceEqual(original,s.hotbar),"Same ten keys in flight");
            }
            finally
            {
                s.hotbar=saved; s.selection=selected; s.equipped=tool; hudMode=profile;
                s.balloon=balloon; selectionTime=stamp;
            }
        }

        void CheckTidesPlay()
        {
            Play();
            CheckFullBar();
            OpenInventory();
            Capture("038-Sac");
            Require(buttons.FindAll(b=>b.action==MenuAction.Item).Count==49 &&
                buttons.FindAll(b=>b.action==MenuAction.Gear).Count==16,"Creative catalog visible in one panel");
            Play();
            CheckMiningClicks();
            Require(Resources.Load<Shader>("BlockChips")!=null,"Break shader included");
            CheckMachinesPlay();
            GoToSea(0);
            Require(LaunchBoat() && sailing,"Boat from pier");
            Sail(Vector3.forward,true,.25f);
            OceanTick(.1f);
            Require(sailing && skiff && valley.Navigable(player.State.feet),"Boat moved");
            FishAction();
            Require(hookTime>=0,"Cast");
            FishAction();
            Require(hookTime<0 && SeaBook.fish[hooked]==0,"Too early");
            FishAction();
            OceanTick(biteAt+.05f);
            FishAction();
            Require(SeaBook.fish[hooked]==1 && SeaBook.Sell(player,hooked) && SeaBook.Sell(player,hooked)
                && SeaBook.fish[hooked]==1,"Catch and free creative trades");
            var adventureFisher=new Explorer(valley,null,true);
            var basketLog=adventureFisher.State.sea;
            basketLog.fish[hooked]=1;
            Require(basketLog.Sell(adventureFisher,hooked) && !basketLog.Sell(adventureFisher,hooked),
                "One adventure trade per fish");
            EndVoyage();
            var wreck=valley.Wrecks[0];
            player.State.feet=StandAt(wreck+Vector3Int.up*4);
            player.Step(Vector3.down,false,false,.1f);
            Require(UnderWater && player.State.feet.y<13,"Controlled dive");
            var chest=valley.ChestAt(wreck);
            Require(player.Workshop.Transfer(chest,Block.Diamond,false,false)==1,"Collect sunken gem");
            DiscoverWreck(chest);
            var reloaded=JsonUtility.FromJson<Progress>(JsonUtility.ToJson(PrepareCheckSave()));
            var copy=new Valley(reloaded.changes,reloaded.chests,reloaded.worldSeed);
            var explorer=new Explorer(copy,reloaded);
            Require(explorer.State.sea.wrecks==1 && copy.ChestAt(wreck).stock[(int)Block.Diamond]==0 &&
                explorer.State.machines.pieces.Count==9,"Saved circuit and wreck do not reset");
            Require(GraphicsReady && Resources.Load<Shader>("Valley").isSupported && Resources.Load<Shader>("Lake").isSupported,"URP shaders");
            ApplyGraphics(2);
            eye.transform.SetPositionAndRotation(player.Eyes,Quaternion.Euler(78,90,0));
            DepthLight(player.Eyes,1);
            Require(Shader.GetGlobalVector(MediumId).y==1 && Shader.GetGlobalVector(MediumId).w==4,"Submerged Ultra");
            terrain.Stream(player.State.feet,true);
            OceanTick(.1f);
            Capture("032-Epave");
            ApplyGraphics(3);
            DepthLight(player.Eyes,1);
            Require(Shader.GetGlobalVector(MediumId).w==6,"Ultra+ scattering");
            shaftsEnabled=false; DepthLight(player.Eyes,1);
            Require(Shader.GetGlobalVector(MediumId).w==0,"Scattering override");
            var mine=valley.MineEntrance+Vector3Int.forward*13;
            DepthLight(StandAt(mine)+Vector3.up*Explorer.Eye,1);
            Require(Shader.GetGlobalVector(MediumId).x>.8f,"Stone ceiling detection");
            ApplyGraphics(0);
            Require(Shader.GetGlobalVector(MediumId)==Vector4.zero,"Classic neutral");
        }
        Progress PrepareCheckSave()
        {
            var s=player.State;
            s.changes=valley.Changes(); s.chests=valley.Chests;
            return s;
        }

        IEnumerator CheckTidesGame()
        {
            for (int i=0;i<4;i++) yield return new WaitForEndOfFrame();
            try
            {
                foreach (int seed in new[]{1,-1,42,32021,20261216,int.MinValue,int.MaxValue}) CheckSeaSeed(seed);
                CheckTidesPlay();
                Debug.Log("VALCRAFT TIDES CHECK PASSED");
                Application.Quit(0);
            }
            catch (Exception ex) { Debug.LogException(ex); Application.Quit(1); }
        }
    }
}
