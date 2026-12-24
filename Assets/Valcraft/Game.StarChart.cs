using UnityEngine;
using static UnityEngine.Mathf;
using static Valcraft.Palette;

namespace Valcraft
{
    public sealed partial class Game
    {
        int skyTrack=-1, skyRow;
        bool firstFlight;
        static readonly int[] IsleTints={0xffacda,0x88ecff,0xffbb60,0x9baaff,0x71ebca,0xd3aaff,0xffe389};
        void OpenChart()
        {
            mode=ScreenMode.Chart;
            firstFlight=false;
            focusBox.SetActive(false);
            Cursor.lockState=CursorLockMode.None;
            Cursor.visible=true;
            skyRow=skyLocal>=0 && !QuestSky.Alive(skyLocal)?skyLocal:Max(0,skyTrack);
            if (QuestSky.Alive(skyRow) && QuestSky.Count<7)
                for (int k=0;k<7;k++) if (!QuestSky.Alive(k)) { skyRow=k; break; }
            if (OnChartRoute) skyRow=RouteActive?CurrentLeg:Clamp(skyTrack,0,6);
            storyPage=QuestSky.Mission;
            SaveNow();
        }

        void ChartInput()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) { Play(); return; }
            if (QuestSky.Mission)
            {
                if (Input.GetKeyDown(KeyCode.Tab)) { storyPage=!storyPage; return; }
                if (storyPage)
                {
                    if (Input.GetKeyDown(KeyCode.RightArrow)) ChangeHelp(1);
                    if (Input.GetKeyDown(KeyCode.LeftArrow)) ChangeHelp(-1);
                    if (Input.GetKeyDown(KeyCode.Space)) { skyRow=CurrentLeg; CallForFlight(); return; }
                    if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) { TrackPeak(CurrentLeg); return; }
                    if (Input.GetMouseButtonUp(0)) ClickMenu(overlay.ToUI(Input.mousePosition));
                    return;
                }
            }
            if (QuestSky.Rescue && Input.GetKeyDown(KeyCode.Tab))
            {
                oldChart=!oldChart;
                skyTrack=-1;
                skyRow=oldChart?Max(0,skyLocal):CurrentLeg;
                return;
            }
            if (OnChartRoute && Input.GetKeyDown(KeyCode.V)) { ReturnToHaven(); return; }
            if (Input.GetKeyDown(KeyCode.Space)) { CallForFlight(); return; }
            if (Input.GetKeyDown(KeyCode.DownArrow)) skyRow=(skyRow+1)%Valley.Isles;
            if (Input.GetKeyDown(KeyCode.UpArrow)) skyRow=(skyRow+Valley.Isles-1)%Valley.Isles;
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) { TrackPeak(skyRow); return; }
            if (Input.GetMouseButtonUp(0)) ClickMenu(overlay.ToUI(Input.mousePosition));
        }

        void TrackPeak(int i)
        {
            if (OnChartRoute && i>QuestSky.Leg) return;
            skyTrack=i;
            if (OnChartRoute && i>=0)
            {
                if (!QuestSky.Mission || i!=CurrentLeg || QuestSky.story.help>=2) AimFor(FlightGoal(i));
                Play(); return;
            }
            if (i>=0)
            {
                var delta=(Vector3)valley.Peaks[i]-player.State.feet;
                player.State.yaw=Atan2(delta.x,delta.z)*Rad2Deg;
                player.State.pitch=-4;
            }
            Play();
        }

        void DrawChart()
        {
            if (storyPage && QuestSky.Mission) { DrawStoryPage(); return; }
            if (OnChartRoute) { DrawTraversals(); return; }
            float x=mid-366;
            Frame(mid-398,54,796,612,Ink);
            Frame(mid-394,58,788,604,RGB(0x152d41));
            Star(x+8,97,8,Gold);
            Text(x+30,96,"CARTE DU CIEL",26,Cream,TextAnchor.MiddleLeft);
            CraftButton(new Rect(mid+212,77,154,40),"Fermer   [Échap]",MenuAction.Play);
            var q=QuestSky;
            Text(x,142,QuestSky.Rescue?"Tab   •   Revenir aux sept refuges":"Flèches + Entrée pour viser une île   •   Espace pour appeler son dragon",16,Mint,TextAnchor.MiddleLeft);
            Text(mid+105,96,q.Count+" / 7",22,Gold);
            for (int i=0;i<Valley.Isles;i++)
            {
                var p=valley.Peaks[i];
                float y=171+i*55;
                var r=new Rect(x,y,732,50);
                buttons.Add((r,MenuAction.TrackIsle,i));
                Frame(x,y,732,50,RGB(r.Contains(overlay.Pointer)?0x35546a:0x102537));
                var tint=RGB(IsleTints[i]);
                Frame(x,y,5,50,i==skyRow?Gold:tint);
                Text(x+26,y+24,(i+1).ToString("00"),15,tint,TextAnchor.MiddleLeft);
                Text(x+68,y+24,Valley.IslandNames[i],19,Cream,TextAnchor.MiddleLeft);
                string step=q.Alive(i)?"Restaurée":!q.Accessible(i)?"6 îles requises":Races[q.Needed(i)];
                Text(x+345,y+24,step,16,q.Alive(i)?Mint:tint,TextAnchor.MiddleLeft);
                Text(x+575,y+24,RoundToInt(Vector3.Distance(player.State.feet,p))+" m",16,Soft,TextAnchor.MiddleRight);
                Text(x+711,y+24,i==skyTrack?"Suivie":"Viser",16,Mint,TextAnchor.MiddleRight);
            }
            string call=Races[q.Needed(skyRow)];
            CraftButton(new Rect(x,590,160,40),"Sans guide",MenuAction.StopIsle,skyTrack>=0);
            CraftButton(new Rect(mid+111,588,255,43),(Breed(q.Needed(skyRow)).Adult?"Appeler ":"Trouver ")+call,MenuAction.FlightCall,true,true);
            Text(mid-53,610,"Cible   •   "+Valley.IslandNames[skyRow],15,Cream);
            int k=q.Stage(skyRow);
            string hint=!q.opened ? "Zénith   •   Monte à 150 m et presse P en selle.":
                !q.Accessible(skyRow)?"Restaure les six autres îles avec Arc-en-ciel.":
                k<2 ? CelestialActions[2*skyRow+k]+" avec "+call+"   •   P sur la balise dorée":
                k==2 ? "Rends ses couleurs à l’île avec Arc-en-ciel   •   P au centre":
                "Œuf reçu   •   U puis Dragons du ciel pour le retrouver.";
            Text(mid,570,hint,16,Gold);
        }

        string TurnTo(Vector3 d)
        {
            float angle=DeltaAngle(player.State.yaw,Atan2(d.x,d.z)*Rad2Deg);
            return Abs(angle)<11?"Tout droit":angle<0?"À gauche":"À droite";
        }

        void SkyHud()
        {
            var s=player.State;
            var q=QuestSky;
            if (!q.opened)
            {
                if (s.feet.y>=145 || skyTrack>=0 || firstFlight && s.championHome)
                {
                    bool ready=s.breed==13 && s.riding;
                    string hint=ready?s.feet.y>=150?"P   •   Ouvre le ciel avec Zénith":"Espace   •   Monte à 150 m":
                        Breed(13).Adult?"Entrée puis Espace   •   Appelle Zénith":"U   •   Découvre Zénith pour ouvrir le ciel";
                    HudLine(hint+"     /     "+FloorToInt(s.feet.y)+" m",166,Gold);
                }
                return;
            }
            if (OnChartRoute) { TraversalHud(); return; }
            int i=skyLocal>=0 && !q.Alive(skyLocal) && (skyTrack<0 || skyTrack==skyLocal) ? skyLocal:skyTrack;
            if (i<0)
            {
                if (skyLocal==6 && q.CanReceiveIris(s)) HudLine("Arc-en-ciel   •   P au centre pour éveiller Iris",166,Gold);
                else if (s.feet.y>=150) HudLine($"Entrée   •   Carte du ciel     /     Îles restaurées   {q.Count} sur 7",166,Mint);
                return;
            }
            var p=valley.Peaks[i];
            int stage=q.Stage(i);
            Vector3 d=(Vector3)SkyQuest.Altar(p,stage)+new Vector3(.5f,0,.5f)-s.feet;
            float dist=Sqrt(d.x*d.x+d.z*d.z);
            string guide;
            if (dist>5)
            {
                int target=p.y+(dist>18 || i==6 && dist>8?16:5);
                string height=s.feet.y<target-3?"Monte":s.feet.y>target+4?"Descends":"Altitude";
                guide=TurnTo(d)+"   "+RoundToInt(dist)+" m   •   "+height+"   "+FloorToInt(s.feet.y)+" / "+target;
            }
            else if (!q.Accessible(i)) guide="Restaure les six autres îles";
            else if (d.y>2) guide="Monte sur l’île";
            else if (d.y< -12) guide="Descends jusqu’à "+(p.y+6)+" m";
            else if (q.Alive(i)) guide="Couleurs retrouvées   •   Entrée pour changer de cap";
            else if (s.breed!=q.Needed(i) || !Drake.Adult) guide="Entrée puis Espace   •   "+Races[q.Needed(i)];
            else guide=stage==2?"P   •   Rends ses couleurs à l’île":"P   •   "+CelestialActions[2*i+stage];
            HudLine(Valley.IslandNames[i]+"   /   "+guide,166,Gold);
        }
    }
}
