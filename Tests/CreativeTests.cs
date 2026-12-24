// Exercise the actual menu and item code without rendering in Unity.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace UnityEngine
{
    enum KeyCode { None,I,E,Escape,Backspace,Delete,Alpha0=48,Alpha1,Keypad0=256,Keypad1=257,KeypadEnter=300,Return,Tab,LeftArrow,RightArrow,UpArrow,DownArrow }
    enum TextAnchor { MiddleLeft,MiddleCenter,MiddleRight }
    enum CursorLockMode { None }
    class Cursor { public static bool visible; public static CursorLockMode lockState; }
    class Time { public static float time=>10; }
    class Input
    {
        public static KeyCode pressed;
        public static bool GetKeyDown(KeyCode k)=>k==pressed;
        public static bool GetMouseButtonUp(int i)=>false;
        public static int mousePosition=>0;
        public static (float x,float y) mouseScrollDelta=>(0,0);
    }
    static class PlayerPrefs
    {
        public static string GetString(string key,string def)=>def;
        public static void SetString(string key,string v) {}
        public static void Save() {}
    }
    class Mathf
    {
        public static int Abs(int a)=>Math.Abs(a);
        public static int Min(int a,int b)=>Math.Min(a,b);
        public static int Max(int a,int b)=>Math.Max(a,b);
        public static int Clamp(int x,int a,int b)=>Math.Clamp(x,a,b);
    }
    struct Rect
    {
        public float x,y,width,height;
        public Rect(float a,float b,float w,float h){x=a;y=b;width=w;height=h;}
        public (float x,float y) center=>(x+width/2,y+height/2);
        public bool Contains(int p)=>false;
    }
    struct Color { public Color(float r,float g,float b,float a){} public static Color white=>new(); }
    class Texture2D {}
}
namespace Valcraft
{
    static class Palette
    {
        public static string[] Names=Enum.GetNames(typeof(Block));
        public static Color RGB(int n)=>new();
    }
    public class Chest { public int[] stock=new int[Explorer.Slots+1]; public int position,treasure; public bool Empty=>stock.All(n=>n==0); }
    public class Dragon { public bool found,Hatched,Adult; public int bond,bondPowers; public float flight,bondMeters; }
    public class ExpeditionSite { public const int Kinds=6; public bool Valid,collected; public int kind; }
    public class Valley
    {
        public Valley[] Havens;
        public Valley maze=>this;
        public int Advance(int step,int rune)=>step;
        public void OpenPassages(int i){}
        public bool IsLocked(int cell)=>false;
    }
    public class Progress
    {
        public int selection,tools,discoveries,worldSeed,visited;
        public bool adventureMode;
        public int[] stock,hotbar; public Tool equipped;
        public QuestProgress quests;
        public Dragon dragon=new();
        public Dragon[] companions=Enumerable.Range(0,13).Select(i=>new Dragon()).ToArray();
        public ExpeditionSite[] expeditions;
        public SourceTrail route=new();
        public Logbook sea=new();
    }
    public partial class Explorer
    {
        public readonly Progress State;
        public readonly Workshop Workshop;
        public Explorer(bool adventure,Progress state=null)
        {
            State=state??new Progress { adventureMode=adventure };
            Workshop=new Workshop(State,adventure);
            CheckSelection(); QuickSlots.Initialize(State,Workshop);
        }
        public Block Selected=>(Block)(State.selection+1);
    }
    public sealed partial class Game
    {
        class UI
        {
            public float pitch;
            public int Pointer=>0;
            public int ToUI(int p)=>p;
            public void Rectangle(Rect rect,Texture2D texture,Color color) { if(texture==null)throw new Exception("null icon"); }
            public void SetActive(bool a){}
            public void PlayOneShot(int t,float v){}
        }
        readonly UI overlay=new(),speaker=new(),focusBox=new();
        readonly List<(Rect bounds,MenuAction action,int index)> buttons=new();
        readonly List<string> labels=new();
        readonly Texture2D[] icons=Enumerable.Range(1,Explorer.Slots).Select(i=>new Texture2D()).ToArray();
        readonly Texture2D[] toolIcons=Enumerable.Range(0,(int)Tool.Bucket+1).Select(i=>new Texture2D()).ToArray();
        static Color Cream,Gold,Ink;
        const int FullBarSize=10;
        bool Coop,coopBags,testing;
        class Options { public bool host; }
        Options lanOptions;
        Progress partner=new();
        void LanPause(bool p){}
        void SaveCoop(){}
        void DrawShortcut(int i,float x,float y,bool focused){}
        void Press(KeyCode k)
        {
            Input.pressed=k; InventoryInput(); Input.pressed=KeyCode.None;
        }
        ScreenMode mode;
        float mid,toastUntil;
        bool dirty;
        int tap,chosen;
        string toast;
        readonly Valley valley=new();
        Explorer player;
        Tool Equipped=>player.State.equipped;
        bool Adventure=>player.Workshop.Adventure;
        void Frame(float x,float y,float w,float h,Color c){}
        void Box(float x,float y,float w,float h,Color c){}
        void Star(float x,float y,int r,Color c){}
        void Text(float x,float y,string value,int size,Color c,TextAnchor anchor=TextAnchor.MiddleCenter)=>labels.Add(value);
        void Play()=>mode=ScreenMode.Playing;
        void Notify(string msg)=>toast=msg;
        void SaveNow(){}
        void Equip(Tool gear)=>player.State.equipped=gear;
        bool CheckVault(Chest c)=>true;
        void ClaimExpedition(Chest c){}
        void DiscoverRelic(Chest c){}
        void DiscoverWreck(Chest c){}
        void ClickMenu(int p){}
        int checks;
        void Assert(bool value,string label)
        {
            if (!value) throw new Exception(label);
            checks++;
        }
        void Panel(Chest chest=null)
        {
            buttons.Clear(); labels.Clear();
            OpenInventory(chest); DrawInventory();
            foreach (var b in buttons)
            {
                var a=b.bounds;
                Assert(a.x>0 && a.x+a.width<2*mid && a.y>0 && a.y+a.height<720,"inside window");
                Assert(!buttons.Any(t=> !t.Equals(b) && a.x<t.bounds.x+t.bounds.width && a.y<t.bounds.y+t.bounds.height &&
                    a.x+a.width>t.bounds.x && a.y+a.height>t.bounds.y),"overlapping buttons");
            }
        }
        void Run()
        {
            player=new Explorer(false);
            var s=player.State; var bag=player.Workshop;
            var ids=Enumerable.Range(1,Explorer.Slots).Where(i=>i!=(int)Block.OpenGate).ToArray();
            Assert(ids.Length==49 && s.stock.All(n=>n==0) && s.tools==0,"virtual inventory");
            foreach (int i in new[]{0,(int)Block.OpenGate,Explorer.Slots+1,255})
                Assert(!bag.Unlimited((Block)i) && !bag.Available((Block)i) && !bag.Collect((Block)i),"invalid id");
            Assert(!bag.Owns(Tool.None) && !bag.Owns((Tool)99),"invalid tool");
            foreach (int width in new[]{860,1280,1720})
            {
                mid=width/2;
                Panel();
                Assert(buttons.Where(b=>b.action==MenuAction.Item).Select(b=>b.index).SequenceEqual(ids),"49 unique items");
                Assert(buttons.Where(b=>b.action==MenuAction.Gear).Select(b=>b.index).SequenceEqual(Enumerable.Range(1,16)),"16 tools");
                Assert(labels.Any(v=>v.Contains("ILLIMITÉES")),"infinite label");
                Panel(new Chest());
                Assert(buttons.Count(b=>b.action==MenuAction.Item)==49 && buttons.Any(b=>b.action==MenuAction.DepositStack),"deposit from empty reserve");
            }
            Panel();
            Press(KeyCode.RightArrow);
            Press(KeyCode.Alpha0);
            Assert(s.hotbar[9]==2 && s.hotbar[1]==10,"choose a block with arrows and swap");
            Press(KeyCode.Tab);
            Press(KeyCode.DownArrow);
            Press(KeyCode.Keypad1);
            Assert(s.hotbar[0]==-5,"tool shortcut");
            Press(KeyCode.Tab);
            Press(KeyCode.Delete);
            Assert(s.hotbar[0]==0 && s.hotbar[9]==2,"delete leaves a gap");
            Press(KeyCode.LeftArrow);
            Press(KeyCode.Alpha1);
            Assert(s.hotbar[0]==2 && s.hotbar[9]==0,"move to empty shortcut");
            Press(KeyCode.Return);
            Assert(player.Selected==(Block)2 && mode==ScreenMode.Playing,"take cell in hand");
            var chest=new Chest();
            foreach(int i in ids)
            {
                var b=(Block)i; OpenInventory(); SelectItem(b); TakeBagChoice();
                Assert(mode==ScreenMode.Playing && player.Selected==b && bag.Unlimited(b),"select "+b);
                for (int j=0;j<10001;j++)
                    Assert(bag.TakeForPlacement(b) && bag.Collect(b) && bag.Has(b,20000),"repeat "+b);
                Assert(bag.Count(b)==0,"no sentinel "+b);
                Assert(bag.Transfer(chest,b,true,false)==1 && bag.Transfer(chest,b,true,true)==64 && chest.stock[i]==65,"creative deposit");
                Assert(bag.Transfer(chest,b,false,true)==65 && bag.Count(b)==0 && chest.stock[i]==0,"creative withdraw");
                chest.stock[i]=9998;
                Assert(bag.Transfer(chest,b,true,true)==1 && bag.Transfer(chest,b,true,true)==0,"chest cap");
            }
            Panel(chest);
            var costs=new int[Explorer.Slots+1];
            foreach(int i in ids) costs[i]=20000;
            Assert(bag.TryTakePlanMaterials(costs) && bag.TryTakePlanMaterials(costs) && s.stock.All(n=>n==0),"whole plans");
            for(int i=1;i<=16;i++)
            {
                Assert(bag.NextTool()==(Tool)i && bag.Owns((Tool)i),"cycle "+i);
                Equip((Tool)i);
            }
            Assert(bag.NextTool()==Tool.Pick,"wrap tools");
            Equip(Tool.None); OpenWorkshop();
            for(int i=0;i<Workshop.Recipes.Length;i++)
            {
                buttons.Clear(); labels.Clear();
                SelectRecipe(i); DrawWorkshop();
                var recipe=SelectedRecipe;
                Assert(buttons.Any(b=>b.action==MenuAction.Craft) && !labels.Contains("Ingrédients manquants"),"free recipe");
                MakeRecipe();
                Assert(recipe.IsTool ? Equipped==recipe.Gear : player.Selected==recipe.Output,"use "+i);
            }
            Assert(dirty && s.tools==0 && s.stock.All(n=>n==0),"save remains virtual");
            Assert(QuestJournal.TryClaim(s,bag,(int)QuestId.Craft) && !QuestJournal.TryClaim(s,bag,(int)QuestId.Craft),"craft quest once");
            foreach(var food in Treats)
            {
                s.selection=(int)food-1;
                Assert(NextTreat()==food && bag.TakeForPlacement(food),"feed");
            }
            for(chosen=1;chosen<=3;chosen++) Assert(Offering()==Jewel(chosen),"gem offering");
            for(int i=0;i<5;i++) Assert(s.sea.Sell(player,i) && s.sea.Sell(player,i) && s.sea.fish[i]==0,"virtual fish");
            for(int i=0;i<3;i++)
            {
                Assert(s.route.Trade(player,i,0) && !s.route.Trade(player,i,0),"mission once");
                for(int j=1;j<=3;j++) Assert(s.route.Trade(player,i,j),"trade");
            }
            Assert(!s.route.ReceiveEgg(player,0),"relic still required");
            s.route.relics=1;
            Assert(s.route.ReceiveEgg(player,0) && !s.route.ReceiveEgg(player,0),"free apples and unique egg");
            Assert(!bag.Exchange(new Progress(),Block.Apple,2,Block.Air,0),"wrong owner");
            s.stock[(int)Block.Apple]=9999; s.stock[(int)Block.Diamond]=3;
            s.equipped=Tool.Balloon; s.tools=8;
            var snapshot=(int[])s.stock.Clone();
            var reloaded=new Explorer(false,s);
            Assert(reloaded.Workshop.Owns(Tool.Balloon) && s.equipped==Tool.Balloon &&
                reloaded.Workshop.TakeForPlacement(Block.Diamond) && reloaded.Workshop.Collect(Block.Apple) &&
                s.tools==8 && s.stock.SequenceEqual(snapshot),"existing save");
            player=new Explorer(true);
            bag=player.Workshop; s=player.State;
            Panel();
            Assert(!buttons.Any(b=>b.action==MenuAction.Item || b.action==MenuAction.Gear),"adventure empty");
            foreach(int i in ids)
            {
                Block b=(Block)i;
                Assert(!bag.Available(b) && !bag.TakeForPlacement(b) && bag.Collect(b) && bag.TakeForPlacement(b) &&
                    !bag.TakeForPlacement(b) && bag.Count(b)==0,"finite "+b);
            }
            Assert(!bag.Owns(Tool.Balloon) && !bag.Craft(Workshop.ForTool(Tool.Balloon),1),"tools locked");
            s.stock[(int)Block.Planks]=4; s.stock[(int)Block.Blossom]=3;
            Assert(bag.Craft(Workshop.ForTool(Tool.Balloon),1) && bag.Owns(Tool.Balloon) &&
                !bag.Available(Block.Planks) && !bag.Available(Block.Blossom),"pay for tool");
            Assert(!s.route.Trade(player,0,0),"finite mission");
            s.stock[(int)Block.Cedar]=3;
            Assert(s.route.Trade(player,0,0) && bag.Count(Block.Cedar)==0 && bag.Count(Block.Apple)==5,"finite price");
            s.sea.fish[4]=1;
            Assert(s.sea.Sell(player,4) && !s.sea.Sell(player,4) && bag.Count(Block.Diamond)==1,"finite fish");
            Assert(!bag.TryTakePlanMaterials(costs),"adventure plan cost");
            Console.WriteLine($"PASS creative, {checks} checks, 49 resources, 16 tools, 40 recipes, 5 fish, storage, saves, adventure");
        }
        static void Main()=>new Game().Run();
    }
}
