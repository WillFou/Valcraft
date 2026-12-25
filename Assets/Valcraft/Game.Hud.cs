using UnityEngine;
using static UnityEngine.Mathf;
using static Valcraft.Palette;

namespace Valcraft
{
    public sealed partial class Game
    {
        enum HudMode { Compact, Discreet, Full }
        const string HudPreference="VC.HudMode";
        HudMode hudMode;
        const int FullBarSize=QuickSlots.Count;
        static readonly string[] SlotKeys={"1","2","3","4","5","6","7","8","9","0"};
        static readonly Color EmptySlot=RGB(0x142737), SlotFace=RGB(0x203347), ActiveSlot=RGB(0x42566a);
        bool shortcutsHidden => hudMode!=HudMode.Full && !Input.GetKey(KeyCode.LeftAlt);
        bool ShowSelection => Time.time-selectionTime<2f;
        string HudName => hudMode switch
        {
            HudMode.Compact => "Compacte",
            HudMode.Discreet => "Discrète",
            _ => "Complète"
        };

        void LoadHud()
        {
            int value=testing ? 0 : PlayerPrefs.GetInt(HudPreference,0);
            hudMode=value>=0 && value<=(int)HudMode.Full ? (HudMode)value : HudMode.Compact;
        }

        void CycleHud()
        {
            hudMode=hudMode==HudMode.Full ? HudMode.Compact : (HudMode)((int)hudMode+1);
            PlayerPrefs.SetInt(HudPreference,(int)hudMode);
            PlayerPrefs.Save();
        }

        void DrawReticle()
        {
            Box(mid-10,358,20,4,Glass); Box(mid-2,350,4,20,Glass);
            Box(mid-9,359,18,2,Color.white); Box(mid-1,351,2,18,Color.white);
        }

        void HudLine(string message,float y=614,Color? tint=null)
        {
            if (string.IsNullOrEmpty(message)) return;
            int size=Min(15,FloorToInt((uiWidth-50)*1.6f/message.Length));
            float width=Min(uiWidth-24,30+message.Length*size*.64f);
            Frame(mid-width*.5f,y-14,width,28,Glass);
            Text(mid,y-1,message,size,tint ?? Cream);
        }

        static int PressedSlotKey()
        {
            for (int i=0;i<9;i++)
                if (Input.GetKeyDown(KeyCode.Alpha1+i) || Input.GetKeyDown(KeyCode.Keypad1+i)) return i;
            return Input.GetKeyDown(KeyCode.Alpha0) || Input.GetKeyDown(KeyCode.Keypad0) ? 9 : -1;
        }

        void UseShortcut(int key)
        {
            if ((uint)key>=FullBarSize) return;
            int id=player.State.hotbar[key];
            if (id==0) { Notify("Case vide   •   I pour la remplir"); return; }
            if (!QuickSlots.Usable(id,player.Workshop))
            {
                Notify("Indisponible   •   "+ShortcutTitle(id));
                return;
            }
            if (id>0) player.State.selection=id-1;
            Equip(id<0 ? (Tool)(-id) : Tool.None);
            selectionTime=Time.time;
            dirty=true;
        }

        int HeldShortcut => Equipped==Tool.None ? player.State.selection+1 : -(int)Equipped;

        void QuickBarInput()
        {
            int key=PressedSlotKey();
            if (key<0)
                key=QuickSlots.WheelKey(player.State.hotbar,player.Workshop,HeldShortcut,Input.mouseScrollDelta.y);
            if (key>=0) UseShortcut(key);
        }

        static string ShortcutTitle(int id) => id==0 ? "Case vide" :
            id<0 ? Workshop.ForTool((Tool)(-id)).Name : Names[id];

        void DrawFullBar()
        {
            const int gap=56, width=FullBarSize*gap;
            float left=mid-width*.5f;
            Frame(left-5,637,width+10,68,Glass);
            for (int j=0;j<FullBarSize;j++)
                DrawShortcut(j,left+j*gap,642,false);
        }

        void DrawShortcut(int j,float x,float y,bool focused)
        {
            int id=player.State.hotbar[j];
            bool available=QuickSlots.Usable(id,player.Workshop);
            bool selected=focused || (available && id==HeldShortcut);
            Frame(x+1,y,54,56,focused ? Mint : selected ? Gold : id==0 ? EmptySlot : SlotFace);
            if (selected) Frame(x+3,y+2,50,52,ActiveSlot);
            if (id!=0)
            {
                var icon=id<0 ? toolIcons[-id] : icons[id-1];
                overlay.Rectangle(new Rect(x+14,y+11,32,32),icon,available ? Color.white : RGB(0x677587));
                if (id>0 && !player.Workshop.Unlimited((Block)id))
                {
                    string amount=player.Workshop.Count((Block)id).ToString();
                    Text(x+51,y+46,amount,13,Ink,TextAnchor.MiddleRight);
                    Text(x+50,y+45,amount,13,available ? Gold : Soft,TextAnchor.MiddleRight);
                }
            }
            Text(x+10,y+10,SlotKeys[j],12,selected ? Gold : id==0 ? Soft : Cream);
        }

        void DrawQuickBar()
        {
            DrawFullBar();
            DrawToolBadge();
        }

        void DrawToolBadge()
        {
            if (Coop || Equipped==Tool.None) return;

            // Equipped gear is independent of the selected material. Keep it
            // in the upper right, like the detailed tool panel in Full mode.
            float left=uiWidth-68;
            Frame(left,23,48,50,Glass);
            overlay.Rectangle(new Rect(left+7,29,34,34),toolIcons[(int)Equipped],Color.white);
            Box(left+8,66,32,3,Mint);
        }

        string CompactHint()
        {
            if (hookTime>=0 && hookTime>=biteAt) return "Ça mord !   F12   •   Ferrer";
            if (Time.time<toastUntil) return toast;
            if (hookTime>=0) return "Attends le signal du bouchon…";
            if (placingDevice!=0) return DeviceNames[Max(0,placingDevice)]+"   •   Clic droit sur le support   •   X pour terminer";
            if (sailing || RidingMachine || player.State.riding) return null;
            string local=TownPrompt();
            if (local!=null) return local;
            if (Equipped==Tool.Compass) return ToolHint();
            if (UnderWater) return "Profondeur   "+Max(0,RoundToInt(valley.Waterline(player.Eyes)-player.Eyes.y))+" m   •   Espace   Remonter";
            if (Drake.found && !Drake.Hatched) return "Éclosion dans "+CeilToInt(Dragon.HatchTime-Drake.age)+" s";
            if (NearbyMachine() is Device device) return "F2   •   "+DeviceNames[(int)device.kind];
            string hint=aimedDragon ? DragonHint() : FarmHint();
            if (hint!=null) return hint;
            if (targeting)
            {
                if (valley.Get(hit)==Block.Chest) return "Clic droit   •   Ouvrir le coffre";
                string home=HomeHint(hit);
                if (home!=null) return home;
            }
            if (!ShowSelection) return null;
            if (Equipped==Tool.Hoe) return ToolHint();
            if (Equipped!=Tool.None) return Workshop.ForTool(Equipped).Name;
            return player.Workshop.Available(player.Selected) ? Names[(int)player.Selected] : null;
        }

        void DrawCompactHud()
        {
            HudLine(CompactHint());
            if (sailing || RidingMachine || player.State.riding) return;
            DrawReticle();
            if (placingDevice!=0) return;
            DrawBreakProgress();
            DrawQuickBar();
            if (zoom || strike<=0 || player.State.balloon) return;
            if (Equipped==Tool.None && !player.Workshop.Available(player.Selected)) return;
            float swing=Sin(strike*PI);
            var icon=Equipped==Tool.None ? icons[player.State.selection] : toolIcons[(int)Equipped];
            overlay.Rectangle(new Rect(uiWidth-120-swing*45,504+swing*24,96,96),icon,Color.white);
        }
    }
}
