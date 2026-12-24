using UnityEngine;
using static Valcraft.Palette;

namespace Valcraft
{
    public sealed partial class Game
    {
        Chest openChest;
        Block item;
        static readonly string[] Clues={
            "Au départ, cherche à cinq blocs vers le nord.",
            "Un coffre est caché dans la mine. K pour trouver l’entrée.",
            "Cherche le nid du dragon sur son île flottante. Essaie le ballon !"
        };

        void OpenInventory(Chest chest=null)
        {
            if (chest!=null && !CheckVault(chest)) return;
            mode=ScreenMode.Inventory;
            focusBox.SetActive(false);
            Cursor.lockState=CursorLockMode.None;
            Cursor.visible=true;
            openChest=chest;
            item=player.Selected;
            if (chest==null) PrepareBag();
            toastUntil=0;
            if (chest!=null)
            {
                if (chest.treasure>0 && chest.treasure<=Clues.Length)
                {
                    player.State.discoveries|=1<<(chest.treasure-1);
                    chest.treasure=0;
                    dirty=true;
                    Notify("Bravo, tu as trouvé un trésor !");
                }
                ClaimExpedition(chest);
                DiscoverRelic(chest);
                DiscoverWreck(chest);
                int first=System.Array.FindIndex(chest.stock,n=>n>0);
                if (first>0) item=(Block)first;
                else if (!player.Workshop.Available(item))
                    item=(Block)System.Math.Max(0,System.Array.FindIndex(player.State.stock,n=>n>0));
            }
            SaveNow();
        }

        void InventoryInput()
        {
            if (Input.GetKeyDown(KeyCode.I) || Input.GetKeyDown(KeyCode.Escape)) { Play(); return; }
            if (Input.GetKeyDown(KeyCode.E)) { OpenWorkshop(); return; }
            if (openChest==null) BagKeys();
            if (Input.GetMouseButtonUp(0)) ClickMenu(overlay.ToUI(Input.mousePosition));
        }

        void SelectItem(Block block)
        {
            item=block;
            if (openChest==null && player.Workshop.Available(block))
            {
                FocusBag((int)block);
            }
        }

        void Transfer(bool deposit,bool wholeStack)
        {
            var bag=player.Workshop;
            int amount=bag.Transfer(openChest,item,deposit,wholeStack);
            if (amount==0) { Notify(deposit ? "Coffre plein pour ce bloc" : "Sac plein pour ce bloc"); return; }
            player.CheckSelection();
            dirty=true;
            SaveNow();
            speaker.PlayOneShot(tap,.5f);
            Notify((deposit ? "Déposé  " : "Récupéré  ")+Names[(int)item]+"  ×"+amount);
        }

        void DrawInventory()
        {
            bool storage=openChest!=null;
            float left=mid-376,right=mid+16;
            Frame(mid-408,63,816,609,new Color(0,0,0,.4f));
            Frame(mid-408,56,816,609,RGB(0x091b2b));
            Frame(mid-404,60,808,601,RGB(0x152d41));
            Box(mid-398,60,796,3,RGB(0x44647a));
            Star(mid-362,99,9,Gold);
            Text(mid-333,98,storage ? "COFFRE" : Adventure ? "MON SAC" : "SAC CRÉATIF",30,Cream,TextAnchor.MiddleLeft);
            CraftButton(new Rect(mid+95,80,136,36),"Atelier   [E]",MenuAction.Workshop);
            CraftButton(new Rect(mid+245,80,132,36),"Fermer   [I]",MenuAction.Play);
            Box(left,130,752,2,RGB(0x35546a));

            if (!storage) { DrawBagContents(); return; }
            Text(left,160,!Adventure ? "RESSOURCES ILLIMITÉES" : "DANS MON SAC",18,Mint,TextAnchor.MiddleLeft);
            Text(right,160,"DANS LE COFFRE",18,Gold,TextAnchor.MiddleLeft);
            string hover=null;
            DrawItems(left,null,ref hover);
            DrawItems(right,openChest,ref hover);
            if (item==Block.Air)
            {
                Text(mid,445,"Récolte des blocs pour les ranger ici.",17,Soft);
                return;
            }
            const string help="Choisis le bloc à transférer.";
            Text(mid,445,hover ?? help,17,hover!=null ? Gold : Soft);

            int held=player.Workshop.Count(item),stored=openChest.stock[(int)item];
            Frame(left,471,752,51,RGB(0x0e2234));
            if (!Adventure || held>0) Text(left+18,496,Adventure ? "Sac   ×"+held : "Sac   •   Illimité",17,Mint,TextAnchor.MiddleLeft);
            Text(mid,496,Names[(int)item],21,Cream);
            if (stored>0) Text(mid+358,496,"Coffre   ×"+stored,17,Gold,TextAnchor.MiddleRight);
            bool canDeposit=player.Workshop.Available(item) && stored<Workshop.Capacity;
            CraftButton(new Rect(left,536,148,42),"Déposer 1",MenuAction.Deposit,canDeposit);
            string deposit=Adventure ? "Déposer la pile" : "Déposer "+Mathf.Min(Workshop.CreativeStack,Workshop.Capacity-stored);
            CraftButton(new Rect(left+156,536,204,42),!Adventure && stored==Workshop.Capacity ? "Coffre plein" : deposit,MenuAction.DepositStack,canDeposit,true);
            CraftButton(new Rect(right,536,148,42),Adventure ? "Prendre 1" : "Retirer 1",MenuAction.Take,stored>0);
            CraftButton(new Rect(right+156,536,204,42),Adventure ? "Prendre la pile" : "Retirer la pile",MenuAction.TakeStack,stored>0,true);
            Text(mid,619,Time.time<toastUntil ? toast : valley.IsLocked(openChest.position) ? "Site protégé   •   Ce coffre reste sur place." : openChest.Empty ? "Tu peux casser ce coffre pour le récupérer." : "Vide le coffre pour pouvoir le déplacer.",17,
                Time.time<toastUntil ? Mint : Soft);
        }

        bool CatalogButton(Rect area,MenuAction action,int id,bool selected,Texture2D texture,int size)
        {
            bool over=area.Contains(overlay.Pointer);
            buttons.Add((area,action,id));
            if (selected) Frame(area.x-2,area.y-2,area.width+4,area.height+4,action==MenuAction.Gear?Mint:Gold);
            Frame(area.x,area.y,area.width,area.height,RGB(over ? 0x416682 : selected ? 0x37536b : 0x23435b));
            overlay.Rectangle(new Rect(area.center.x-size/2,area.center.y-size/2,size,size),texture,Color.white);
            return over;
        }

        void DrawItems(float x,Chest chest,ref string hover)
        {
            var stock=chest==null ? player.State.stock : chest.stock;
            bool infinite=chest==null && !Adventure;
            int stacks=0;
            for (int i=1;i<stock.Length;i++)
                if (infinite ? Workshop.IsItem((Block)i) : stock[i]>0) stacks++;
            if (stacks==0)
            {
                EmptyPanel(x,chest==null ? "Ton sac est vide" : "Ce coffre est vide");
                return;
            }
            int columns=stacks<=15 ? 5 : stacks<=32 ? 8 : stacks<=36 ? 9 : stacks<=44 ? 11 : 10;
            float step=stacks>44 ? 48 : stacks>24 ? 60 : 80;
            float pitch=360f/columns;
            float size=columns==10 ? 22 : columns==5 ? 46 : columns==11 ? 27 : step==60 ? 31 : 35;
            int slot=0;
            for (int id=1;id<stock.Length;id++)
            {
                int count=stock[id];
                if (infinite ? !Workshop.IsItem((Block)id) : count<=0) continue;
                bool selected=item==(Block)id && (openChest!=null || Equipped==Tool.None);
                float u=x+slot%columns*pitch,v=184+slot/columns*step;
                slot++;
                var area=new Rect(u,v,pitch-4,step-6);
                bool over=area.Contains(overlay.Pointer);
                if (infinite)
                {
                    if (CatalogButton(area,MenuAction.Item,id,selected,icons[id-1],28)) hover=Names[id]+"   •   Illimité";
                    continue;
                }
                if (over) hover=Names[id]+"   ×"+count;
                buttons.Add((area,MenuAction.Item,id));
                if (selected) Frame(u-2,v-2,pitch,step-2,Gold);
                Frame(u,v,area.width,area.height,RGB(over ? 0x416682 : selected ? 0x37536b : 0x23435b));
                overlay.Rectangle(new Rect(area.center.x-size/2,v+5,size,size),icons[id-1],Color.white);
                Text(area.center.x,v+step-(step==48?14:19),count.ToString(),step==48?12:15,selected ? Gold : Cream);
            }
        }

        void EmptyPanel(float x,string label)
        {
            Frame(x,184,356,74,RGB(0x0e2234));
            Text(x+178,221,label,17,Soft);
        }

    }
}
