// The runner compiles the player's edit/area functions from Assets. Replace only
// rendering and unrelated services. Count successful quest increments separately.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace UnityEngine
{
    public sealed class Transform {}
    public static class Random { public static float Range(float a,float b)=>a; }
}
namespace Valcraft
{
    static class Palette { public static string[] Names=Enum.GetNames(typeof(Block)); }
    enum QuestEvent { Harvest,Place }
    static class QuestJournal
    {
        public static void Record(Progress s,QuestEvent e,int amount=1) => s.actions+=amount;
    }
    public sealed class Progress
    {
        public int[] stock;
        public int selection,tools,actions;
        public Tool equipped;
        public Vector3 feet;
        public float yaw;
        public MachineGrid machines=new();
    }
    public partial class Explorer
    {
        public Progress State=new();
        public Workshop Workshop;
        readonly Valley world;
        public Explorer(Valley land,bool adventure)
        {
            world=land;
            Workshop=new Workshop(State,adventure);
            State.machines.Attach(world);
        }
    }

    public sealed partial class Game
    {
        sealed class Sink
        {
            public float pitch;
            public void Refresh(Vector3Int a,Vector3Int b){}
            public void PlayOneShot(int clip){}
            public void Burst(Vector3Int a,Vector3Int b,Block item,int count){}
        }
        readonly Sink terrain=new(),speaker=new(),breakVisuals=new();
        int ImpactSound(Block b)=>1;
        float BreakPitch(Block b)=>1;
        const int set=2;
        void ReleaseNest(Vector3Int p)=>throw new Exception("Protected nest was detached");
        string toast;
        void Notify(string text)=>toast=text;
        Vector3Int hit,adjacent;
        bool dirty,waitForRelease,testing=true;
        float strike;
        Valley valley;
        Explorer player;
        Tool Equipped=>player.State.equipped;
        bool Adventure=>player.Workshop.Adventure;
        readonly List<Vector3Int> workArea=new();
        void PlanArea()=>PlanArea(Equipped,player.Selected,hit,adjacent,new Vector3(0,-1,0));
        int count;
        void Check(bool ok,string message)
        {
            if (!ok) throw new Exception(message);
            count++;
        }
        void Run(bool adventure)
        {
            valley=new Valley(seed:1683533928,layout:SkyLayout.Realms);
            player=new Explorer(valley,adventure);
            var s=player.State;
            Array.Fill(s.stock,20,1,Explorer.Slots);
            s.feet=valley.Spawn;
            var initial=s.stock.ToArray();
            foreach (var t in valley.Towns)
            {
                hit=t.Arrival+Vector3Int.down;
                adjacent=t.Arrival;
                s.selection=(int)Block.Brick-1;
                Check(!player.CanPlace(adjacent) && !Edit(false) && toast==TownProtection,"Place on square");
                Check(!Edit(true) && toast==TownProtection,"Break square");
                var device=new Device {cell=adjacent,kind=Mechanism.Lever};
                Check(!s.machines.Install(valley,player,device),"New device rejected");
                // Pair and 3x3/5x1 tools originate on the first free column.
                adjacent=t.Point(t.Radius+1,0,145-t.floor);
                hit=adjacent+Vector3Int.down;
                s.yaw=270; s.selection=(int)Block.Bed-1;
                Check(player.CanPlace(adjacent) && !Edit(false) && toast==TownProtection,"Bed straddles the boundary");
                s.selection=(int)Block.Brick-1;
                foreach (var tool in new[]{Tool.Trowel,Tool.Mallet})
                {
                    s.equipped=tool;
                    Check(!ApplyArea() && toast=="Site protégé","Whole stroke refused");
                }
                s.equipped=Tool.Plumb;
                hit=t.Arrival+Vector3Int.down; adjacent=t.Arrival;
                Check(!ApplyArea() && toast=="Site protégé","Column refused");
                s.equipped=Tool.Brush;
                Check(!ApplyArea() && toast=="Site protégé","Brush refused");
                s.equipped=Tool.Pick;
                hit=t.Landing+Vector3Int.down; adjacent=t.Landing;
                Check(!ApplyArea() && toast=="Site protégé","Pick refused");
                Check(!dirty && strike==0 && !waitForRelease && s.actions==0 && valley.EditVersion==0 &&
                    s.machines.pieces.Count==0 && initial.SequenceEqual(s.stock),"No partial edit, stock debit or quest gain");
            }
            var town=valley.Towns[0];
            hit=town.Point(town.Radius+1,0,144-town.floor);
            adjacent=hit+Vector3Int.up;
            s.equipped=Tool.None;
            Check(Edit(false) && valley.Get(adjacent)==Block.Brick,"Place outside");
            Check(s.stock[(int)Block.Brick]==(adventure?19:20),"Correct cost outside");
            hit=adjacent;
            Check(Edit(true) && valley.Get(hit)==Block.Air && s.actions==2 && initial.SequenceEqual(s.stock),"Mine outside");
            var old=new Device {cell=town.Arrival,kind=Mechanism.Lever};
            s.machines.pieces.Add(old);
            s.machines.Attach(valley);
            Check(s.machines.At(old.cell)==old && s.machines.Remove(player,old),"Old mechanism recoverable");
            Check(valley.IsLocked(old.cell) && !s.machines.Install(valley,player,old),"Cannot reinstall in town");
            // The outside end of a legacy bed must not be collectable on its own.
            var foot=town.Point(town.Radius+1,0,145-town.floor);
            var head=foot+Vector3Int.left;
            foreach (bool reversed in new[]{false,true})
            {
                byte yaw=reversed?(byte)1:(byte)3;
                var cells=new[]{
                    new Change {index=Valley.Index(foot.x,foot.y,foot.z),block=Block.Bed,
                        style=(byte)(yaw|(reversed?Valley.Second:0))},
                    new Change {index=Valley.Index(head.x,head.y,head.z),block=Block.Bed,
                        style=(byte)(yaw|(reversed?0:Valley.Second))}
                };
                valley=new Valley(cells,null,valley.Seed,SkyLayout.Realms,valley.TownCells());
                player=new Explorer(valley,adventure);
                hit=foot;
                Check(!Edit(true) && valley.EditVersion==0 && player.Workshop.Count(Block.Bed)==0 &&
                    valley.Get(foot)==Block.Bed && valley.Get(head)==Block.Bed,"No partial bed removal");
            }
            Console.WriteLine($"PASS {count} town edit checks, {(adventure?"Adventure":"Creative")}");
        }
        public static void Main()
        {
            new Game().Run(false);
            new Game().Run(true);
        }
    }
}
