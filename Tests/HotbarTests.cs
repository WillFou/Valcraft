using System;
using System.Linq;
using UnityEngine;

namespace Valcraft
{
    public sealed partial class Game
    {
        int checks;
        void Require(bool ok,string name)
        {
            if (!ok) throw new Exception(name);
            checks++;
        }
        void Equip(Tool gear) => player.State.equipped=gear;
        void Notify(string msg) {}
        bool dirty;
        void Capture(string name)
        {
            frames.Clear(); boxes.Clear(); labels.Clear(); overlay.drawn.Clear();
            DrawFullBar();
            Require(frames.Count(f=>f.at.y==642)==10,"fixed cells "+name);
            Require(boxes.Count==0,"no scrolling indicator");
            for (int j=0;j<10;j++)
            {
                Require(frames.Any(f=>f.at.y==642 && f.at.x==mid-279+j*56 && f.at.w==54),"aligned cell");
                Require(labels.Any(l=>l.y==652 && l.value==SlotKeys[j]),"every number");
            }
        }

        void ExerciseBag()
        {
            void Key(KeyCode key) { Input.pressed=key; BagKeys(); Input.pressed=KeyCode.None; }
            uiWidth=1280; mid=640;
            Adventure=false;
            player=new Explorer(false);
            var s=player.State;
            QuickSlots.Initialize(s,player.Workshop);
            PrepareBag();
            buttons.Clear();
            DrawBagContents();
            Require(buttons.Count(b=>b.action==MenuAction.Item)==49 && buttons.Count(b=>b.action==MenuAction.Gear)==16 &&
                buttons.Count(b=>b.action==MenuAction.Shortcut)==10,"catalog and ten slots");
            Input.mousePosition=(mid-351,195); // A stationary pointer must never move keyboard focus.
            for(int i=0;i<3;i++) Key(KeyCode.DownArrow);
            DrawBagContents();
            Require(CurrentChoice==(int)Block.Ladder,"keyboard cursor on ladder");
            Key(KeyCode.Alpha0);
            Require(s.hotbar[9]==(int)Block.Ladder && saves==1,"assign ladder to zero");
            Key(KeyCode.Tab);
            Require(CurrentChoice==-(int)Tool.Pick,"switch to tools");
            Key(KeyCode.Keypad1+1);
            Require(s.hotbar[1]==-(int)Tool.Pick,"assign pick to keypad 2");
            Key(KeyCode.Tab);
            Key(KeyCode.LeftArrow);
            Require(bagGroup==2 && bagCell==9,"wrap from first to tenth");
            Key(KeyCode.Alpha1);
            Require(s.hotbar[0]==(int)Block.Ladder && s.hotbar[9]==1 && bagCell==0,"swap existing slots");
            Key(KeyCode.Delete);
            Require(s.hotbar[0]==0 && player.Workshop.Available(Block.Ladder),"clear without discarding");
            Key(KeyCode.Tab);
            for(int i=0;i<3;i++) Key(KeyCode.DownArrow);
            Key(KeyCode.Keypad0);
            Key(KeyCode.Return);
            Require(returns==1 && player.Selected==Block.Ladder,"enter takes item directly");
            UseShortcut(1);
            Require(Equipped==Tool.Pick,"switch to pick");
            UseShortcut(9);
            Require(player.Selected==Block.Ladder && Equipped==Tool.None,"use zero key after assigning");
            lanOptions=new LanSettings{host=false};
            PrepareBag();
            Key(KeyCode.Alpha1);
            s.hotbar=null;
            RestoreLanBar();
            Require(s.hotbar[0]==(int)Block.Ladder,"local guest preference");
            lanOptions=null;
            Adventure=true;
            player=new Explorer(true);
            QuickSlots.Initialize(player.State,player.Workshop);
            PrepareBag();
            Key(KeyCode.Tab);
            Key(KeyCode.UpArrow);
            Key(KeyCode.KeypadEnter);
            Require(bagGroup==2 && returns==1 && CurrentChoice==0,"empty bag skips unavailable groups");
            Adventure=false;
            Input.mousePosition=(-10,-10);
        }

        void Run()
        {
            ExerciseBag();
            player=new Explorer(false);
            QuickSlots.Initialize(player.State,player.Workshop);
            foreach (int width in new[]{860,1280,1720,2048})
            {
                uiWidth=width; mid=width*.5f;
                CheckFullBar();
                foreach (var m in new[]{HudMode.Full,HudMode.Compact,HudMode.Discreet})
                {
                    hudMode=m;
                    foreach (var pad in new[]{false,true})
                    for (int key=0;key<10;key++)
                    {
                        Input.pressed=key==9 ? (pad?KeyCode.Keypad0:KeyCode.Alpha0) :
                              (pad?KeyCode.Keypad1:KeyCode.Alpha1)+key;
                        SelectLanBlock();
                        Require(player.State.selection==key,"correct material");
                        Capture("digit");
                    }
                    Input.pressed=KeyCode.None;
                    foreach (int n in new[]{-10,-1,1,10})
                    {
                        Input.mouseScrollDelta=(0,n);
                        SelectLanBlock();
                        Require(player.State.selection==9 && player.State.hotbar.SequenceEqual(Enumerable.Range(1,10)),
                            "wheel ignored");
                    }
                }
            }
            var s=player.State;
            for (int k=1;k<=Explorer.Slots;k++)
            {
                if (!Workshop.IsItem((Block)k)) continue;
                QuickSlots.Put(s.hotbar,8,k);
                UseShortcut(8);
                Require((int)player.Selected==k && Equipped==Tool.None,"all blocks");
            }
            for (int k=1;k<=(int)Tool.Bucket;k++)
            {
                QuickSlots.Put(s.hotbar,9,-k);
                UseShortcut(9);
                Require((int)Equipped==k,"all tools");
            }
            Require(dirty,"changes saved");
            player=new Explorer(true); s=player.State;
            QuickSlots.Initialize(s,player.Workshop);
            Require(s.hotbar.All(n=>n==0),"empty adventure bag");
            QuickSlots.Put(s.hotbar,3,(int)Block.Planks);
            QuickSlots.Put(s.hotbar,9,(int)Block.Ladder);
            var expected=(int[])s.hotbar.Clone();
            s.stock[(int)Block.Ladder]=1;
            UseShortcut(9);
            Require(player.Selected==Block.Ladder,"adventure choice");
            player.Workshop.TakeForPlacement(Block.Ladder);
            player.CheckSelection();
            UseShortcut(9);
            Require(expected.SequenceEqual(s.hotbar),"zero stock retains position");
            player.Workshop.Collect(Block.Ladder);
            UseShortcut(9);
            Require(player.Selected==Block.Ladder && expected.SequenceEqual(s.hotbar),"available again");
            Require(!QuickSlots.Put(s.hotbar,10,1) && !QuickSlots.Put(s.hotbar,0,(int)Block.OpenGate) &&
                !QuickSlots.Put(s.hotbar,3,int.MinValue),"invalid ids");
            Console.WriteLine($"PASS {checks} hotbar checks, keyboard and keypad, fixed slots, stock, tools, 3 HUD modes, 4 widths");
        }
        static void Main()=>new Game().Run();
    }
}
