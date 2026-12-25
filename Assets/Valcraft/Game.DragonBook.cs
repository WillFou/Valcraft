using UnityEngine;
using static UnityEngine.Mathf;
using static Valcraft.Palette;

namespace Valcraft
{
    public sealed partial class Game
    {
        bool editingName;
        string draft;
        Vector3 NestDelta => nest.position+Vector3.up*.9f-player.Eyes;

        void OpenDragonBook()
        {
            mode=ScreenMode.DragonBook;
            editingName=false;
            focusBox.SetActive(false);
            Cursor.lockState=CursorLockMode.None;
            Cursor.visible=true;
            SaveNow();
        }

        void DragonInput()
        {
            if (Input.GetMouseButtonUp(0)) { ClickMenu(overlay.ToUI(Input.mousePosition)); return; }
            if (editingName)
            {
                if (Input.GetKeyDown(KeyCode.Escape)) { editingName=false; return; }
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) { EditDragonName(); return; }
                foreach (char ch in Input.inputString)
                {
                    if (ch=='\b' && draft.Length>0) draft=draft.Substring(0,draft.Length-1);
                    else if (draft.Length<14 && (char.IsLetterOrDigit(ch) || ch==' ' || ch=='-' || ch=='\'')) draft+=ch;
                }
                return;
            }
            if (Input.GetKeyDown(KeyCode.U)) { OpenRefuge(); return; }
            if (Input.GetKeyDown(KeyCode.K)) { OpenKingdom(); return; }
            if (Input.GetKeyDown(KeyCode.J) || Input.GetKeyDown(KeyCode.Escape)) Play();
        }

        void EditDragonName()
        {
            if (!editingName) { draft=""; editingName=true; return; }
            if (!string.IsNullOrWhiteSpace(draft))
            {
                Drake.name=draft.Trim();
                dirty=true;
                SaveNow();
            }
            editingName=false;
        }

        void GuideDragon()
        {
            skyDestination=0;
            guiding=!guiding;
            if (guiding)
            {
                Vector3 delta=NestDelta;
                player.State.yaw=Atan2(delta.x,delta.z)*Rad2Deg;
                player.State.pitch=-Asin(Clamp(delta.normalized.y,-1,1))*Rad2Deg;
            }
            Play();
        }

        void DragonAction()
        {
            if (Drake.Adult) { ToggleRide(); Play(); }
            else FeedDragon();
        }

        void DragonCompass()
        {
            if (!guiding || Drake.found || aimedDragon) return;
            var d=NestDelta;
            float angle=DeltaAngle(player.State.yaw,Atan2(d.x,d.z)*Rad2Deg);
            string way=d.magnitude<4 ? "Cherche le nid" :
                Abs(angle)>13 ? angle>0?"Tourne à droite":"Tourne à gauche" :
                d.y>4?"Monte":d.y< -4?"Descends":"Tout droit";
            string guide=$"Nid   •   {RoundToInt(d.magnitude)} m   •   {way}";
            if (shortcutsHidden) HudLine(guide,63);
            else Banner(184,guide);
        }

        void DragonPortrait(float x,float y,int breed=-1,int pixel=7)
        {
            bool card=breed>=0;
            if (!card)
            {
                breed=player.State.breed;
                Frame(x,y,182,183,RGB(0x0b2134));
                Star(x+25,y+29,5,Gold); Star(x+153,y+149,4,Mint);
            }
            void Pixel(int u,int v,int w,int h,int color) => Box(x+7+u*pixel,y+7+v*pixel,w*pixel,h*pixel,RGB(BreedColor(color,breed)));
            if (!card && !Drake.Hatched)
            {
                for (int i=0;i<9;i++)
                {
                    int w=i<5?3+i:Min(7,12-i);
                    Pixel(12-w,3+i*2,w*2,2,i==4?Butter:i>5?Deep:Jade);
                }
                Pixel(8,7,2,3,LightJade);
                Pixel(9,11,6,2,Deep); Pixel(11,9,2,6,Deep);
                Pixel(11,11,2,2,0xffffbf);
                Pixel(4,20,16,2,0xb86536); Pixel(6,20,12,1,Butter);
                return;
            }
            Pixel(4,7,16,11,Deep); Pixel(5,6,14,11,Jade);
            if (breed==Dragon.Chapard)
            {
                Pixel(4,8,16,6,Deep); Pixel(9,8,6,1,Jade);
                Pixel(7,18,10,2,Butter);Pixel(10,19,4,3,Amber);Pixel(9,21,6,1,0xffe491);
            }
            for (int i=0;i<2;i++)
            {
                int u=i*10+5;
                Pixel(u,3,3,4,Amber); Pixel(u+i,2,2,2,Butter);
                Pixel(1+i*18,9,4,4,Deep); Pixel(2+i*18,8,2,3,LightJade);
                Pixel(u,9,4,5,Deep); Pixel(u+1,10,2,3,0xffbc2c);
                Pixel(u+1,10,1,1,0xffffff);
            }
            Pixel(10,6,4,2,LightJade);
            if (breed==1) { Pixel(3,1,2,5,Amber); Pixel(19,1,2,5,Amber); }
            if (breed==2) { Pixel(2,5,2,5,LightJade); Pixel(20,5,2,5,LightJade); }
            if (breed==3) { Pixel(11,5,2,6,Butter); Pixel(9,7,6,2,Butter); }
            if (breed>=4)
                for (int j=0;j<8;j++) Pixel(8+j,4+j%2,1,3,breed==10?Spectrum[j]:j%2==0?Amber:Butter);
            Pixel(7,16,10,5,Butter); Pixel(7,15,10,3,Deep);
            Pixel(7,13,10,4,LightJade); Pixel(8,14,2,1,Deep); Pixel(14,14,2,1,Deep);
        }

        void DrawDragonBook()
        {
            Frame(mid-363,124,726,480,Ink);
            Frame(mid-359,128,718,471,RGB(0x152d41));
            Star(mid-315,174,8,Gold);
            Text(mid-289,174,"MON DRAGON",28,Cream,TextAnchor.MiddleLeft);
            if (!editingName)
            {
                CraftButton(new Rect(mid-81,154,121,39),"Refuge [U]",MenuAction.Refuge);
                CraftButton(new Rect(mid+48,154,124,39),"Royaume [K]",MenuAction.Kingdom);
            }
            CraftButton(new Rect(mid+180,154,143,39),"Fermer   [J]",MenuAction.Play);
            Box(mid-323,213,646,2,RGB(0x37536b));
            DragonPortrait(mid-321,240);
            float x=mid-112;
            void Line(float y,string s,int size,Color color) => Text(x,y,s,size,color,TextAnchor.MiddleLeft);
            if (!Drake.found)
            {
                Line(263,"L’œuf des aurores",25,Gold);
                Line(309,"L’île change de place selon la graine.",17,Cream);
                Line(341,"Le nid brille sur la grande île flottante.",17,Cream);
                Line(383,"Approche-toi et fais un clic droit sur l’œuf.",16,Mint);
                Text(mid,459,"Pour y aller, fabrique un ballon dans l’onglet Altitude de l’atelier.",16,Soft);
                CraftButton(new Rect(mid-195,499,390,51),guiding?"Arrêter le guidage":"Me guider vers le nid",MenuAction.DragonGuide,true,true);
            }
            else if (!Drake.Hatched)
            {
                Line(267,"Ton œuf est au chaud",24,Gold);
                Line(316,"Retourne dans la vallée pour le faire éclore.",17,Cream);
                Line(365,$"Encore {CeilToInt(Dragon.HatchTime-Drake.age)} secondes de jeu",18,Mint);
                Frame(x,396,406,10,Ink);
                Box(x,396,406*Drake.age/Dragon.HatchTime,10,Mint);
                Text(mid,460,"Prépare trois portions de blé, de pomme, de carotte ou de tomate.",16,Soft);
                CraftButton(new Rect(mid-145,499,290,51),"Retour dans la vallée",MenuAction.Play,true,true);
            }
            else if (editingName)
            {
                Line(269,"Choisis son prénom",23,Gold);
                Frame(x,302,411,61,Ink);
                Line(332,"  "+draft+"|",22,Cream);
                Line(391,"14 caractères maximum   •   Échap pour annuler",15,Soft);
                CraftButton(new Rect(mid-145,496,290,51),"Valider le prénom",MenuAction.DragonName,draft.Trim().Length>0,true);
            }
            else
            {
                Line(261,PetName,25,Gold);
                CraftButton(new Rect(mid+188,242,135,39),"Renommer",MenuAction.DragonName);
                Line(308,Drake.Adult?"Dragon adulte":Drake.meals==0?"Bébé dragon":"Jeune dragon",18,Cream);
                for (int i=0;i<3;i++) Frame(x+i*136,335,127,13,i<Drake.meals?Mint:Ink);
                Line(386,Drake.Adult?"Prêt à voler !":$"Repas   {Drake.meals} / 3",17,Mint);
                CraftButton(new Rect(mid+59,365,264,40),player.State.followDragon?"Suivi activé   •   Arrêter":"Suivi coupé   •   Activer",MenuAction.FollowDragon);
                CraftButton(new Rect(x,412,435,35),"Complicité   •   "+Drake.bond+" / 100",MenuAction.DragonBond);
                Block food=NextTreat();
                string hint=Drake.Adult?"H pour monter ou quitter la selle   •   Espace pour monter   •   C pour descendre":
                    "Il aime le blé, les pommes, les carottes et les tomates de ta ferme.";
                Text(mid,458,hint,16,Soft);
                string action=Drake.Adult ? player.State.riding?"Quitter la selle":"Survoler la vallée" :
                    Drake.digestion>0?$"Digestion   {CeilToInt(Drake.digestion)} s en jeu":
                    food==Block.Air?"Récolte un aliment":"Donner   •   "+Names[(int)food];
                CraftButton(new Rect(mid-315,499,249,51),"Appeler près de moi",MenuAction.DragonRecall,!player.State.riding);
                CraftButton(new Rect(mid-51,499,366,51),action,MenuAction.DragonAction,
                    Drake.Adult || Drake.digestion<=0 && food!=Block.Air,true);
            }
        }
    }
}
