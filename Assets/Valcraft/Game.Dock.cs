using UnityEngine;
using static UnityEngine.Mathf;
using static Valcraft.Palette;

namespace Valcraft
{
    public sealed partial class Game
    {
        bool atWorkshop;
        static readonly string[] DeviceHelp={
            "Récupère la pièce en visant son support.",
            "F2 à proximité pour inverser le courant.",
            "Transmet le signal aux quatre voisins.",
            "S’ouvre sous tension et attend ton passage.",
            "F2 sous tension • monte ou descend de 6 blocs.",
            "F2 pour rouler • regarde vers la voie choisie."
        };
        bool DockKeys()
        {
            if (Input.GetKeyDown(KeyCode.F1))
            {
                if (RidingMachine) { Notify("Quitte le wagon ou attends l’arrivée"); return true; }
                hookTime=-1;
                placingDevice=0;
                ShowTrailScreen(ScreenMode.Dock);
                return true;
            }
            if (placingDevice!=0 && Input.GetKeyDown(KeyCode.X)) { placingDevice=0; return true; }
            if (RidingMachine && vehicle.kind==Mechanism.Rail && Input.GetKeyDown(KeyCode.F2))
            { EndRide(); return true; }
            if (placingDevice!=0 || RidingMachine) return false;
            if (Input.GetKeyDown(KeyCode.F10))
            {
                if (sailing) { EndVoyage(); Notify("Plongée • C pour descendre, Espace pour remonter"); }
                else if (LaunchBoat()) Notify("Maj pour accélérer • F10 pour plonger");
                else Notify("Au bord de l’eau, regarde vers le large");
                return true;
            }
            if (Input.GetKeyDown(KeyCode.F12)) { FishAction(); return true; }
            return false;
        }
        void DockInput()
        {
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.F1)) { Play(); return; }
            if (Input.GetKeyDown(KeyCode.Tab)) atWorkshop=!atWorkshop;
            if (Input.GetMouseButtonUp(0)) ClickMenu(overlay.ToUI(Input.mousePosition));
        }
        void DrawDock()
        {
            float x=mid-366;
            Frame(x-28,41,788,638,Ink);
            Frame(x-24,45,780,630,RGB(0x15344a));
            QuestButton(new Rect(x,66,235,44),"Baie des lanternes",MenuAction.DockPage,0,true,!atWorkshop);
            QuestButton(new Rect(x+245,66,220,44),"Mécanismes",MenuAction.DockPage,1,true,atWorkshop);
            CraftButton(new Rect(x+577,66,155,44),"Retour  [F1]",MenuAction.Play);
            if (!atWorkshop)
            {
                Text(x,153,"Le port",26,Cream,TextAnchor.MiddleLeft);
                Text(x,188,"F10   Embarquer ou plonger     •     C   Descendre     •     Espace   Remonter",17,Mint,TextAnchor.MiddleLeft);
                QuestButton(new Rect(x+494,128,238,43),"Rejoindre le ponton",MenuAction.Port,0,true,true);
                for (int i=0;i<3;i++)
                {
                    float left=x+i*247;
                    var p=valley.Wrecks[i];
                    Frame(left,219,238,119,Ink);
                    Text(left+119,244,ShipNames[i],19,Gold);
                    Text(left+119,270,(SeaBook.wrecks&(1<<i))!=0?"Trésor découvert":$"X {p.x}    Z {p.z}   •   Fond 9",15,Cream);
                    QuestButton(new Rect(left+13,287,212,37),"Placer le repère",MenuAction.Port,i+1);
                }
                Text(x,378,"Panier de pêche",24,Cream,TextAnchor.MiddleLeft);
                Text(x+732,378,"F12   Lancer   •   F12   Ferrer quand ça mord",16,Mint,TextAnchor.MiddleRight);
                for (int i=0;i<FishNames.Length;i++)
                {
                    float y=407+i*46;
                    Frame(x,y,732,41,Ink);
                    Box(x+12,y+10,8,21,RGB(FishHues[i]));
                    Text(x+38,y+20,FishNames[i],17,Cream,TextAnchor.MiddleLeft);
                    Text(x+275,y+20,Adventure ? "× "+SeaBook.fish[i] : "Illimité",17,Gold);
                    Text(x+348,y+20,"1 poisson contre 1 "+FishGifts[i],16,Cream,TextAnchor.MiddleLeft);
                    QuestButton(new Rect(x+584,y+3,141,35),"Troquer",MenuAction.TradeFish,i,!Adventure || SeaBook.fish[i]>0);
                }
            }
            else
            {
                Text(x,145,"Établi   •   "+Grid.pieces.Count+" / "+MachineGrid.Limit,23,Gold,TextAnchor.MiddleLeft);
                Text(x,180,"Aligne un levier, un engrenage et une porte au même niveau, puis active le levier.",16,Cream,TextAnchor.MiddleLeft);
                for (int i=1;i<=6;i++)
                {
                    int id=i%6;
                    float y=207+(i-1)*63;
                    Block cost=MachineGrid.Cost((Mechanism)id);
                    Frame(x,y,732,58,Ink);
                    Text(x+13,y+19,DeviceNames[id],18,Cream,TextAnchor.MiddleLeft);
                    Text(x+13,y+41,!Adventure?"Sans coût":id==0?"Remboursement":"1 × "+Names[(int)cost],14,Gold,TextAnchor.MiddleLeft);
                    Text(x+173,y+29,DeviceHelp[id],15,Mint,TextAnchor.MiddleLeft);
                    QuestButton(new Rect(x+577,y+8,146,42),id==0?"Démonter":"Installer",MenuAction.InstallDevice,id,
                        !sailing && !player.State.riding && (id==0 || player.Workshop.Available(cost)));
                }
                Text(mid,606,"Clic droit sur le dessus du support   •   X pour finir   •   F2 pour utiliser",17,Cream);
                Text(mid,634,sailing || player.State.riding?"Descends avant de bâtir.":"Les rails reliés au courant accélèrent le wagonnet.",16,Gold);
            }
            if (Time.time<toastUntil) Banner(655,toast);
        }
        void DrawDockHud()
        {
            if (!shortcutsHidden)
            {
                float y=showFps?559:436;
                Frame(20,y,218,32,Glass);
                Text(129,y+16,"F1   •   Port et machines",15,Gold);
            }
            if (hookTime>=0) Banner(217,hookTime>=biteAt?"Ça mord !   F12   •   Ferrer":"Attends le signal du bouchon…");
            else if (sailing) Banner(217,"F10   Plonger     •     F12   Pêcher     •     Maj   Accélérer");
            else if (RidingMachine) Banner(217,vehicle.kind==Mechanism.Lift?"Ascenseur":"Regarde vers la voie souhaitée   •   F2   Descendre");
            else if (placingDevice!=0) Banner(217,DeviceNames[Max(0,placingDevice)]+"   •   Clic droit sur le sol   •   X   Terminer");
            else if (UnderWater) Banner(217,"Profondeur   "+Max(0,RoundToInt(Valley.Sea-player.Eyes.y))+" m   •   Espace   Remonter");
            else if (!player.State.riding && NearbyMachine() is Device d) Banner(217,"F2   •   "+DeviceNames[(int)d.kind]);
        }
    }
}
