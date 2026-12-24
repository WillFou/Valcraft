using UnityEngine;
using static UnityEngine.Mathf;
using static Valcraft.Palette;

namespace Valcraft
{
    public sealed partial class Game
    {
        static readonly Color Mint=RGB(0x56e5b3), Soft=RGB(0xb7d1df), Coral=RGB(0xff9986);
        int recipeIndex, batches=1;
        string crafted;
        float craftedUntil;

        Recipe SelectedRecipe => Workshop.Recipes[recipeIndex];

        void OpenWorkshop()
        {
            openChest=null;
            mode=ScreenMode.Craft;
            focusBox.SetActive(false);
            Cursor.lockState=CursorLockMode.None;
            Cursor.visible=true;
            batches=1;
            craftedUntil=0;
            if (Equipped!=Tool.None)
                recipeIndex=System.Array.FindIndex(Workshop.Recipes,r=>r.Gear==Equipped);
            SaveNow();
        }

        void CraftInput()
        {
            if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Escape)) { Play(); return; }
            if (Input.GetKeyDown(KeyCode.I)) { OpenInventory(); return; }
            if (Input.GetMouseButtonUp(0)) ClickMenu(overlay.ToUI(Input.mousePosition));
            else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) MakeRecipe();
            else if (Input.GetKeyDown(KeyCode.Tab)) SelectRecipe(Workshop.Starts[(Workshop.Page(recipeIndex)+1)%Workshop.Starts.Length]);
            else if (Input.GetKeyDown(KeyCode.LeftArrow)) ChangeBatches(-1);
            else if (Input.GetKeyDown(KeyCode.RightArrow)) ChangeBatches(1);
            else if (Input.GetKeyDown(KeyCode.UpArrow) || Input.mouseScrollDelta.y>0) SelectRecipe(recipeIndex-1);
            else if (Input.GetKeyDown(KeyCode.DownArrow) || Input.mouseScrollDelta.y<0) SelectRecipe(recipeIndex+1);
        }

        void SelectRecipe(int index)
        {
            recipeIndex=(index+Workshop.Recipes.Length)%Workshop.Recipes.Length;
            batches=1;
            craftedUntil=0;
            speaker.PlayOneShot(tap,.3f);
        }

        void ChangeBatches(int delta)
        {
            batches=Clamp(batches+delta,1,Max(1,player.Workshop.MaxBatches(SelectedRecipe)));
            craftedUntil=0;
        }

        void MakeRecipe()
        {
            var r=SelectedRecipe;
            bool owned=player.Workshop.Owns(r.Gear);
            if (!owned && !player.Workshop.Craft(r,batches)) return;
            if (!owned) QuestJournal.Record(player.State,QuestEvent.Craft);
            player.CheckSelection();
            if (r.IsTool)
            {
                Equip(Equipped==r.Gear ? Tool.None : r.Gear);
                crafted=Equipped==Tool.None ? "Outil rangé" : r.Name+" en main";
            }
            else
            {
                Equip(Tool.None);
                player.State.selection=(int)r.Output-1;
                crafted=Adventure ? $"+{batches*r.Yield}  {r.Name}" : r.Name+" en main";
            }
            craftedUntil=Time.time+2;
            batches=1;
            dirty=true;
            SaveNow();
            speaker.pitch=1.35f;
            speaker.PlayOneShot(tap,.85f);
        }

        Texture2D RecipeIcon(Recipe recipe) =>
            recipe.IsTool ? toolIcons[(int)recipe.Gear] : icons[(int)recipe.Output-1];

        void CraftButton(Rect bounds,string label,MenuAction action,bool enabled=true,bool primary=false)
        {
            if (enabled) buttons.Add((bounds,action,0));
            bool hover=enabled && bounds.Contains(overlay.Pointer);
            float x=bounds.x,y=bounds.y,w=bounds.width,h=bounds.height;
            Frame(x,y+3,w,h,primary && enabled ? RGB(0x187660) : RGB(0x0b1c2b));
            Frame(x,y,w,h,!enabled ? RGB(0x2b4052) : primary ? (hover ? RGB(0x85ffcb) : Mint) :
                RGB(hover ? 0x4d718a : 0x35546a));
            if (enabled) Box(x+5,y,w-10,2,new Color(1,1,1,.22f));
            Text(bounds.center.x,bounds.center.y,label,primary ? 18 : 17,
                !enabled ? RGB(0x9eb5c5) : primary ? Ink : Cream);
        }

        void DrawWorkshop()
        {
            var bag=player.Workshop;
            Recipe r=SelectedRecipe;
            int max=bag.MaxBatches(r);
            Frame(mid-408,63,816,609,new Color(0,0,0,.4f));
            Frame(mid-408,56,816,609,RGB(0x091b2b));
            Frame(mid-404,60,808,601,RGB(0x152d41));
            Box(mid-398,60,796,3,RGB(0x44647a));
            Star(mid-362,99,9,Gold);
            Text(mid-333,98,"ATELIER",30,Cream,TextAnchor.MiddleLeft);
            if (Time.time<craftedUntil) Text(mid+28,99,crafted,18,Mint);
            else Text(mid+28,99,$"{Workshop.Recipes.Length} recettes    •    {toolIcons.Length-1} outils",16,Soft);
            CraftButton(new Rect(mid+245,80,132,36),"Fermer   [E]",MenuAction.Play);
            int page=Workshop.Page(recipeIndex);
            for (int tab=0;tab<Workshop.Categories.Length;tab++)
            {
                float x=mid-378+tab*69;
                var bounds=new Rect(x,130,67,36);
                bool active=page==tab;
                buttons.Add((bounds,MenuAction.Recipe,Workshop.Starts[tab]));
                Frame(x,130,67,36,active ? Gold : RGB(bounds.Contains(overlay.Pointer) ? 0x426580 : 0x25445c));
                Text(x+33,148,Workshop.Categories[tab],11,active ? Ink : Cream);
            }
            for (int row=0;row<4;row++)
            {
                int i=Workshop.Starts[page]+row;
                if (i>=Workshop.Recipes.Length || Workshop.Page(i)!=page) break;
                var item=Workshop.Recipes[i];
                float x=mid-378, y=182+row*78;
                var bounds=new Rect(x,y,279,69);
                buttons.Add((bounds,MenuAction.Recipe,i));
                bool selected=i==recipeIndex, hover=bounds.Contains(overlay.Pointer);
                if (selected) Frame(x-2,y-2,283,73,Gold);
                Frame(x,y,279,69,RGB(selected ? 0x364e60 : hover ? 0x34536d : 0x213e55));
                overlay.Rectangle(new Rect(x+12,y+11,46,46),RecipeIcon(item),Color.white);
                Text(x+73,y+23,item.Name,18,Cream,TextAnchor.MiddleLeft);
                int ready=bag.MaxBatches(item);
                bool unlocked=bag.Owns(item.Gear);
                string status=!Adventure ? (unlocked ? (Equipped==item.Gear ? "En main" : "Disponible") : "Illimité") : unlocked ? (Equipped==item.Gear ? "En main" : "Fabriqué") :
                    ready>0 ? "Disponible" : "Indisponible";
                Text(x+73,y+47,status,14,unlocked ? Gold : ready>0 ? Mint : Soft,TextAnchor.MiddleLeft);
                if (Adventure && !item.IsTool) Text(x+261,y+35,"×"+item.Yield,16,selected ? Gold : Soft,TextAnchor.MiddleRight);
                else if (unlocked) Star(x+254,y+35,5,Gold);
            }

            float left=mid-77;
            Frame(left,182,455,303,RGB(0x0e2234));
            Frame(left+17,198,103,103,RGB(0x213d52));
            Star(left+31,217,4,Gold);
            Star(left+105,279,3,Gold);
            overlay.Rectangle(new Rect(left+30,211,77,77),RecipeIcon(r),Color.white);
            Text(left+140,222,r.Name,24,Cream,TextAnchor.MiddleLeft);
            Text(left+140,250,r.IsTool ? r.Effect : Adventure ? "En réserve   "+bag.Count(r.Output) : "Ressource illimitée",16,Soft,TextAnchor.MiddleLeft);
            Text(left+140,274,r.IsTool ? "Outil permanent" : Adventure ? "Résultat   ×"+(r.Yield*batches) : "Déjà disponible dans le sac [I]",16,Gold,TextAnchor.MiddleLeft);
            Text(left+435,297,Adventure ? "Stock / coût" : "Recette en Aventure",14,Soft,TextAnchor.MiddleRight);
            Ingredient(r.First,r.FirstCost*batches,left+18,312);
            if (r.SecondCost>0) Ingredient(r.Second,r.SecondCost*batches,left+18,356);
            Box(left+18,403,419,2,RGB(0x264358));
            bool supplied=!Adventure || bag.Count(r.First)>=r.FirstCost && bag.Count(r.Second)>=r.SecondCost;
            bool owned=bag.Owns(r.Gear);
            if (r.IsTool)
            {
                string label=owned ? (Equipped==r.Gear ? "RANGER" : "ÉQUIPER") :
                    supplied ? "FABRIQUER ET ÉQUIPER" : "Ingrédients manquants";
                CraftButton(new Rect(left+18,422,419,42),label,MenuAction.Craft,owned || max>0,true);
            }
            else if (!Adventure)
            {
                CraftButton(new Rect(left+18,422,419,42),"FABRIQUER SANS COÛT",MenuAction.Craft,true,true);
            }
            else
            {
                CraftButton(new Rect(left+18,422,42,42),"−",MenuAction.Less,batches>1);
                Text(left+93,443,batches.ToString(),19,Cream);
                CraftButton(new Rect(left+126,422,42,42),"+",MenuAction.More,batches<max);
                string label=max>0 ? "FABRIQUER   ×"+(r.Yield*batches) : supplied ? "Réserve pleine" : "Ingrédients manquants";
                CraftButton(new Rect(left+185,422,252,42),label,MenuAction.Craft,max>0,true);
            }

            Box(mid-378,507,756,2,RGB(0x35546a));
            Text(mid-378,534,Adventure ? "RÉSERVE" : "CRÉATIF",15,Soft,TextAnchor.MiddleLeft);
            string hint=r.Output==Block.Door ? "Laisse deux cases en hauteur. Clic droit pour ouvrir ou fermer." :
                r.Output==Block.Bed ? "Laine de mouton • Laisse deux cases devant toi. Clic droit pour dormir." :
                r.Output==Block.Stairs ? "Regarde vers le haut de ton escalier en posant chaque marche." :
                r.Output==Block.Lamp ? "Pose la lampe, puis fais un clic droit pour l’éteindre ou la rallumer." :
                page>=9 ? "Pose avec le clic droit. L’objet s’oriente selon ton regard." :
                r.Gear==Tool.Hoe ? "Clic droit sur la prairie pour semer puis récolter. G pour changer de graines." :
                r.Gear==Tool.Water ? "Arrose une fois par pousse pour doubler sa vitesse." :
                r.Gear==Tool.Bucket ? "Donne du blé à une vache puis utilise le seau." :
                r.Output==Block.Roost ? "Pose le nid, puis clic droit dessus pour accueillir un dragon." :
                page==8 ? "Clic droit sur un portillon pour ouvrir ou fermer l’enclos." :
                r.Gear==Tool.Balloon ? "Espace pour monter, C pour descendre. B pour déployer ou ranger." :
                r.Output==Block.Ladder ? "Empile les échelles et entre dedans. Espace pour monter, C pour descendre." :
                owned || r.IsTool && supplied ? "Clic droit pour utiliser    •    T pour changer    •    X pour ranger" :
                !Adventure ? "Toutes les ressources sont disponibles dans le sac [I]." :
                r.Output==Block.Chest ? "Transforme un cèdre en planches et garde un autre cèdre." :
                supplied ? "Casse des blocs pour remplir ta réserve." :
                "Chaque clic gauche donne un coup. Bivouac propose les matériaux de base.";
            for (int i=0;i<(int)Block.Brick;i++)
            {
                Block ingredient=(Block)(i+1);
                float x=mid-378+i*63.5f;
                bool hover=new Rect(x,558,57,78).Contains(overlay.Pointer);
                if (hover) hint=Names[(int)ingredient]+(Adventure ? "   ×"+bag.Count(ingredient) : "   •   Illimité");
                bool used=ingredient==r.First || ingredient==r.Second;
                Frame(x,558,57,78,RGB(hover ? 0x40637a : used ? 0x305369 : 0x0e2234));
                if (used) Box(x+6,558,45,3,Gold);
                overlay.Rectangle(new Rect(x+9,568,39,39),icons[i],Color.white);
                Text(x+28,621,Adventure ? bag.Count(ingredient).ToString() : "Libre",16,used ? Gold : Cream);
            }
            Text(mid+378,534,hint,15,Soft,TextAnchor.MiddleRight);
        }

        void Ingredient(Block block,int cost,float x,float y)
        {
            int amount=player.Workshop.Count(block);
            overlay.Rectangle(new Rect(x,y,32,32),icons[(int)block-1],Color.white);
            Text(x+47,y+16,Names[(int)block],17,Cream,TextAnchor.MiddleLeft);
            Text(x+417,y+16,Adventure ? $"{amount} / {cost}" : "×"+cost,18,!Adventure || amount>=cost ? Mint : Coral,TextAnchor.MiddleRight);
        }
    }
}
