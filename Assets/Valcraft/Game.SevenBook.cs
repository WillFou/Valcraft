using UnityEngine;
using static UnityEngine.Mathf;
using static Valcraft.Palette;

namespace Valcraft
{
    public sealed partial class Game
    {
        bool SevenUnlocked => lanOptions==null && Adoptions.Unlocked(player.State);
        bool OnRainbow => player.State.riding && player.State.breed==10 && Drake.Adult;
        bool InSquad => SevenUnlocked && squadCalled && player.State.breed==10;
        bool SevenOut => InSquad || portalClock>0 || reunion>0;
        int portalRow=1;

        bool AdoptedPower(int breed)
        {
            if (breed==Dragon.Chapard) return ScentCapital();
            switch (breed-Dragon.FirstRescue)
            {
                case 0: return GemPulse(false,9);
                case 1:
                    if (!player.State.riding) { Notify("Monte en selle avec H."); return false; }
                    player.wind=15;
                    Notify("Élan ambré   •   15 secondes de vol rapide");
                    return true;
                case 2:
                    int count=0;
                    foreach (var plot in plots)
                    {
                        if (plot.crop==Block.Egg || plot.age>=plot.Duration ||
                            ((Vector3)plot.ground-player.State.feet).sqrMagnitude>24*24) continue;
                        plot.age=plot.Duration;
                        DrawPlot(plot);
                        count++;
                    }
                    Notify(count>0 ? "Champ doré   •   "+count+" cultures mûres" : "Approche-toi de ton potager.");
                    return count>0;
                case 3: return WildPower(11);
                case 4: return Bridge(12);
                case 5: return CelestialGift(25);
                case 6:
                    if (!GemPulse(true,48)) return false;
                    sight=24;
                    return true;
                default: return false;
            }
        }

        void StartRescues()
        {
            if (lanOptions!=null || !Adoptions.Start(player.State,valley)) return;
            foreach (var p in valley.Outposts)
                terrain.Refresh(p-new Vector3Int(88,0,88),p+new Vector3Int(88,0,88));
            skyTrack=0;
            oldChart=false;
            dirty=true;
            OpenChart();
        }

        void FamilyTab(float x,int slot,string title,bool active)
        {
            var r=new Rect(x,123,144,30);
            buttons.Add((r,MenuAction.SpeciesPage,slot));
            Frame(x,123,144,30,active?Mint:RGB(r.Contains(overlay.Pointer)?0x416380:0x233d55));
            Text(x+72,138,title,15,active?Ink:Cream);
        }

        void SevenCard(float x)
        {
            var q=QuestSky;
            Frame(x,282,752,136,RGB(0x102537));
            for (int i=0;i<7;i++)
                Box(x+12+i*104,291,100,4,i<q.rescues?RGB(Spectrum[i]):RGB(0x385169));
            void Line(float y,string s,int size,Color c) => Text(x+17,y,s,size,c,TextAnchor.MiddleLeft);
            if (!q.Rescue)
            {
                bool ready=Adoptions.CanStart(player.State);
                Line(323,"Les sept refuges",20,Gold);
                Line(357,ready?"Les sept petits ont besoin de toi.":"Restaure les îles et élève les 28 dragons.",16,Cream);
                Line(388,"Chaque sauvetage agrandit ta famille.",15,Soft);
                CraftButton(new Rect(mid+107,331,249,46),"Partir en mission",MenuAction.BeginRescue,ready,true);
                return;
            }
            if (!SevenUnlocked)
            {
                Line(322,"Ta famille   •   "+q.rescues+" / 7",20,Gold);
                Line(354,"Prochain refuge   •   "+Valley.DistantHavens[q.rescues],16,Cream);
                Line(388,"Les sept réunis dévoileront un nouveau pouvoir.",15,Soft);
                CraftButton(new Rect(mid+107,330,249,46),"Continuer la mission",MenuAction.SevenMap,true,true);
                return;
            }
            Line(322,"Gardien des Sept",20,Gold);
            Line(354,"Arc-en-ciel   •   V pour l’escadrille, G pour voyager.",16,Cream);
            Line(387,"Vise un pavé et appuie sur N pour le colorer.",15,Soft);
            CraftButton(new Rect(mid+105,312,252,39),InSquad?"Renvoyer les Sept":"Appeler les Sept",MenuAction.Squad,true,true);
            CraftButton(new Rect(mid+105,363,252,39),"Portail arc-en-ciel",MenuAction.Portal);
        }

        void RescueMap()
        {
            oldChart=false;
            OpenChart();
            skyRow=CurrentLeg;
        }

        // Both buttons in the refuge can call Arc-en-ciel without searching for its card.
        void MountRainbow()
        {
            if (OnRainbow || !Breed(10).Adult) return;
            chosen=10;
            ChooseDragon();
            if (!player.State.riding) ToggleRide();
        }

        void ToggleSquad()
        {
            if (!SevenUnlocked || portalClock>0) return;
            if (!InSquad) MountRainbow();
            if (player.State.breed!=10) return;
            squadCalled=!squadCalled;
            if (!squadCalled) reunion=0;
            Play();
            Notify(squadCalled?"Les Sept te rejoignent !   •   G pour le portail":"Les Sept retournent dans leurs nids.");
        }

        void OpenPortal()
        {
            if (!SevenUnlocked || portalClock>0) return;
            MountRainbow();
            if (!OnRainbow) return;
            mode=ScreenMode.Portal;
            focusBox.SetActive(false);
            Cursor.lockState=CursorLockMode.None;
            Cursor.visible=true;
            SaveNow();
        }

        static string PortalName(int i) => i==0?"Maison":i==1?"Île des Origines":
            i<9?Valley.IslandNames[i-2]:Valley.DistantHavens[i-9];

        void PortalInput()
        {
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.G)) { Play(); return; }
            if (Input.GetKeyDown(KeyCode.LeftArrow)) portalRow=portalRow<2?0:portalRow<9?portalRow:portalRow-7;
            if (Input.GetKeyDown(KeyCode.RightArrow)) portalRow=portalRow<2?1:portalRow<9?portalRow+7:portalRow;
            if (Input.GetKeyDown(KeyCode.UpArrow)) portalRow=portalRow<2?portalRow:portalRow==2?0:portalRow==9?1:portalRow-1;
            if (Input.GetKeyDown(KeyCode.DownArrow)) portalRow=portalRow<2?2+7*portalRow:portalRow==8 || portalRow==15?portalRow:portalRow+1;
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) { BeginPortal(portalRow); return; }
            if (Input.GetMouseButtonUp(0)) ClickMenu(overlay.ToUI(Input.mousePosition));
        }

        void DrawPortal()
        {
            Frame(mid-408,48,816,624,Ink);
            Frame(mid-404,52,808,616,RGB(0x142d42));
            Text(mid-370,96,"PORTAIL ARC-EN-CIEL",27,Cream,TextAnchor.MiddleLeft);
            CraftButton(new Rect(mid+220,76,151,38),"Fermer   [G]",MenuAction.Play);
            for (int i=0;i<7;i++) Box(mid-371+i*106,130,106,4,RGB(Spectrum[i]));
            Text(mid-370,226,"ÎLES CÉLESTES",15,Mint,TextAnchor.MiddleLeft);
            Text(mid+10,226,"REFUGES",15,Mint,TextAnchor.MiddleLeft);
            for (int i=0;i<Adoptions.Portals;i++)
            {
                int row=i<2 ? -1 : (i-2)%7;
                float x=(i==1 || i>=9)?mid+10:mid-371, y=i<2?149:245+row*49;
                var area=new Rect(x,y,361,i<2?50:43);
                bool selected=portalRow==i;
                buttons.Add((area,MenuAction.Jump,i));
                Frame(x,y,area.width,area.height,selected?Mint:RGB(area.Contains(overlay.Pointer)?0x446482:0x203f56));
                if (row>=0) Box(x,y,5,area.height,RGB(Spectrum[row]));
                else Star(x+23,area.center.y,6,selected?Ink:Gold);
                Text(x+(i<2?42:16),area.center.y,PortalName(i),i<2?20:17,selected?Ink:Cream,TextAnchor.MiddleLeft);
                Text(x+338,area.center.y,"›",23,selected?Ink:Mint);
            }
            Text(mid,618,"Clique sur une destination ou choisis-la avec les flèches puis Entrée.",16,Cream);
            Text(mid,645,"Échap annule le passage avant la traversée.",14,Soft);
        }
    }
}
