using UnityEngine;
using static UnityEngine.Mathf;
using static Valcraft.Palette;

namespace Valcraft
{
    public sealed partial class Game
    {
        // Left grid, right grid, then the ten assignments. The keyboard cursor
        // is independent of the pointer, even if it is parked over another icon.
        int bagGroup,bagCell;
        readonly int[] bagBlocks=new int[Explorer.Slots];
        readonly int[] bagTools=new int[(int)Tool.Bucket];
        int blockCount,toolCount;
        int CurrentChoice => bagGroup==2 ? player.State.hotbar[bagCell] :
            bagGroup==1 ? (bagCell<toolCount ? bagTools[bagCell] : 0) :
            bagCell<blockCount ? bagBlocks[bagCell] : 0;

        void PrepareBag()
        {
            blockCount=toolCount=0;
            for (int id=1;id<=Explorer.Slots;id++)
                if (QuickSlots.Usable(id,player.Workshop)) bagBlocks[blockCount++]=id;
            if (!Coop)
                for (int id=1;id<=bagTools.Length;id++)
                    if (player.Workshop.Owns((Tool)id)) bagTools[toolCount++]=-id;
            bagGroup=blockCount>0?0:toolCount>0?1:2;
            bagCell=0;
            FocusBag(Equipped!=Tool.None ? -(int)Equipped : (int)player.Selected);
        }

        void FocusBag(int id)
        {
            if (id==0) return;
            int pos=id>0 ? System.Array.IndexOf(bagBlocks,id,0,blockCount)
                : System.Array.IndexOf(bagTools,id,0,toolCount);
            if (pos<0) return;
            bagGroup=id>0 ? 0 : 1;
            bagCell=pos;
        }

        string LanBarKey => "Valcraft.037.Bar."+player.State.worldSeed+"."+
            (Coop?"adventure":"creative")+"."+(lanOptions.host?"host":"guest");
        void RestoreLanBar()
        {
            if (Coop && lanOptions.host) return;
            string[] ids=PlayerPrefs.GetString(LanBarKey,"").Split(',');
            if (ids.Length==FullBarSize)
            {
                var defaults=new int[FullBarSize];
                for (int i=0;i<defaults.Length;i++)
                    if (!int.TryParse(ids[i],out defaults[i])) return;
                player.State.hotbar=defaults;
            }
            else player.State.hotbar=null;
            QuickSlots.Initialize(player.State,player.Workshop);
        }

        void AssignFromBag(int key,bool clear=false)
        {
            int id=clear ? 0 : CurrentChoice;
            if (!clear && id==0) { bagGroup=2; bagCell=key; return; }
            if (QuickSlots.Put(player.State.hotbar,key,id))
            {
                dirty=true;
                if (lanOptions!=null && (!Coop || !lanOptions.host))
                {
                    PlayerPrefs.SetString(LanBarKey,string.Join(",",player.State.hotbar));
                    PlayerPrefs.Save();
                }
                else if (Coop) SaveCoop();
                else SaveNow();
                if (!testing) speaker.PlayOneShot(tap,.45f);
            }
            if (bagGroup==2 || clear) { bagGroup=2; bagCell=key; }
        }

        void TakeBagChoice()
        {
            int id=CurrentChoice;
            if (!QuickSlots.Usable(id,player.Workshop)) return;
            if (id<0) Equip((Tool)(-id));
            else { Equip(Tool.None); player.State.selection=id-1; }
            if (Coop) { coopBags=false; LanPause(false); }
            else Play();
        }

        void BagKeys()
        {
            if (Input.GetKeyDown(KeyCode.Tab))
            {
                do { bagGroup=(bagGroup+1)%3; }
                while ((bagGroup==0 && blockCount==0) || (bagGroup==1 && toolCount==0));
                bagCell=0;
            }
            int width=bagGroup==0?7:bagGroup==1?4:FullBarSize;
            int count=bagGroup==0?blockCount:bagGroup==1?toolCount:FullBarSize;
            int step=Input.GetKeyDown(KeyCode.RightArrow)?1:Input.GetKeyDown(KeyCode.LeftArrow)?-1:
                Input.GetKeyDown(KeyCode.UpArrow)?-width:Input.GetKeyDown(KeyCode.DownArrow)?width:0;
            if (count>0 && step!=0)
            {
                if (Abs(step)==1) bagCell=(bagCell+step+count)%count;
                else bagCell=Clamp(bagCell+step,0,count-1);
            }
            int key=PressedSlotKey();
            if (key>=0) { AssignFromBag(key); return; }
            if (bagGroup==2 && (Input.GetKeyDown(KeyCode.Delete) || Input.GetKeyDown(KeyCode.Backspace)))
                AssignFromBag(bagCell,true);
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) TakeBagChoice();
            if (Input.GetMouseButtonUp(1))
                foreach (var b in buttons)
                    if (b.action==MenuAction.Shortcut && b.bounds.Contains(overlay.ToUI(Input.mousePosition)))
                    { AssignFromBag(b.index,true); break; }
        }

        void DrawBagContents()
        {
            float left=mid-376,right=mid+48;
            Text(left,155,Adventure?"MES RESSOURCES":"RESSOURCES ILLIMITÉES",17,Mint,TextAnchor.MiddleLeft);
            Text(right,155,Coop?"SAC DU COMPAGNON":"MES OUTILS",17,Gold,TextAnchor.MiddleLeft);
            Box(mid+23,145,2,330,RGB(0x35546a));
            if (blockCount==0) Text(mid-190,265,"Sac vide",18,Soft);
            string hover=null;
            void Cell(int id,float x,float y,float w,float h,bool focus,bool peer=false)
            {
                var rect=new Rect(x,y,w,h);
                bool over=rect.Contains(overlay.Pointer);
                if (!peer) buttons.Add((rect,id>0?MenuAction.Item:MenuAction.Gear,Abs(id)));
                if (focus) Frame(x-2,y-2,w+4,h+4,Gold);
                Frame(x,y,w,h,RGB(over ? 0x416682 : focus ? 0x37536b : 0x23435b));
                if (over) hover=ShortcutTitle(id);
                int size=id<0?43:Adventure?27:33;
                overlay.Rectangle(new Rect(rect.center.x-size*.5f,y+(h-size)*.5f-(Adventure && id>0 ? 3:0),size,size),
                    id<0 ? toolIcons[-id] : icons[id-1],Color.white);
                if (Adventure && id>0)
                {
                    int n=peer?partner.stock[id]:player.Workshop.Count((Block)id);
                    Text(x+w-3,y+h-6,n.ToString(),12,Cream,TextAnchor.MiddleRight);
                }
            }
            for (int i=0;i<blockCount;i++)
                Cell(bagBlocks[i],left+(i%7)*55,176+(i/7)*43,50,39,bagGroup==0 && i==bagCell);
            if (Coop)
            {
                int n=0;
                for (int id=1;id<=Explorer.Slots;id++)
                    if (partner.stock[id]>0)
                    {
                        Cell(id,right+(n%7)*47,176+(n/7)*43,43,39,false,true);
                        n++;
                    }
            }
            else
            {
                for (int i=0;i<toolCount;i++)
                    Cell(bagTools[i],right+(i%4)*82,176+(i/4)*63,77,58,bagGroup==1 && i==bagCell);
                if (toolCount==0) Text(mid+207,240,"Aucun outil fabriqué",16,Soft);
                if (Adventure)
                {
                    int total=0;
                    for (int i=0;i<Clues.Length;i++) if ((player.State.discoveries & (1<<i))!=0) total++;
                    Text(right,444,"Trésors   "+total+" / "+Clues.Length,16,Gold,TextAnchor.MiddleLeft);
                    string clue="Tous les trésors du Val sont ouverts.";
                    for (int i=Clues.Length-1;i>=0;i--)
                        if ((player.State.discoveries & (1<<i))==0) clue=Clues[i];
                    Text(right,465,clue,Min(14,555/clue.Length),Soft,TextAnchor.MiddleLeft);
                }
                else
                {
                    Text(right,446,"T   Changer d’outil     X   Ranger",15,Soft,TextAnchor.MiddleLeft);
                    Text(right,468,"B   Déployer ou ranger le ballon",15,Soft,TextAnchor.MiddleLeft);
                }
            }
            Box(left,483,752,2,RGB(0x35546a));
            Text(left,505,"BARRE FIXE",16,Mint,TextAnchor.MiddleLeft);
            string name=CurrentChoice==0 && bagGroup!=2 ? "Rien à choisir" : ShortcutTitle(CurrentChoice);
            Text(mid,505,name,17,Gold);
            if (hover!=null && hover!=name) Text(mid+376,505,hover,14,Soft,TextAnchor.MiddleRight);
            for (int j=0;j<FullBarSize;j++)
            {
                float x=mid-280+j*56;
                var area=new Rect(x,522,56,56);
                buttons.Add((area,MenuAction.Shortcut,j));
                DrawShortcut(j,x,522,(bagGroup==2 && j==bagCell) || area.Contains(overlay.Pointer));
            }
            Text(mid,602,bagGroup==2 ?
                "Flèches   Choisir une case       1 à 0   Échanger       Suppr   Vider" :
                "Flèches ou clic   Choisir       1 à 0 ou clic sur une case   Affecter",16,Cream);
            Text(mid,633,"Tab   Changer de zone      Entrée   Prendre en main      Clic droit   Vider une case",15,Soft);
        }
    }
}
