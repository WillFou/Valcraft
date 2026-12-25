using UnityEngine;
using static UnityEngine.Mathf;
using static Valcraft.Palette;

namespace Valcraft
{
    public sealed partial class Game
    {
        SkyQuest QuestSky => player.State.heaven;
        static readonly string[] CelestialActions={
            "Réveille les racines","Fais souffler le vent",
            "Gèle la source","Sculpte les cristaux",
            "Rallume la forge","Réchauffe la roche",
            "Tourne la girouette","Attire la foudre",
            "Répare le pont","Dissipe la brume",
            "Retrouve les étoiles","Éclaire la lune",
            "Ouvre la couronne","Allume les statues"};
        int skyLocal=-1;
        float heartbeat;
        int SkyNear()
        {
            var f=player.State.feet;
            if (f.y<189) return -1;
            return valley.UpperIsland(FloorToInt(f.x),FloorToInt(f.z),6);
        }

        void VisitHeavens(float dt)
        {
            heartbeat+=dt;
            int here=SkyNear();
            if (here!=skyLocal)
            {
                skyLocal=here;
                if (here>=0) Notify(Valley.IslandNames[here]+"   •   "+(QuestSky.Alive(here)?"Couleurs retrouvées":"Entrée pour voir le guide"));
            }
            AnimateShrine(here);
            if (QuestSky.Travelling) TickTraversal(dt);
            if (QuestSky.Realms) TickStory(dt);
        }

        void ShowCrown()
        {
            OpenChart();
            skyRow=resident==27?6:Clamp(resident-14,0,6);
        }

        void CallForFlight()
        {
            if (OnChartRoute && skyRow>QuestSky.Leg) return;
            int breed=FlightBreed(skyRow);
            if (!Breed(breed).Adult) { OpenRefuge(); resident=breed; return; }
            skyTrack=skyRow;
            chosen=breed;
            ChooseDragon();
            if (!player.State.riding) ToggleRide();
            if (QuestSky.opened && OnChartRoute)
            {
                if (!QuestSky.Mission || skyRow!=CurrentLeg || QuestSky.story.help>=2) AimFor(FlightGoal(skyRow));
            }
            else if (QuestSky.opened)
            {
                var goal=(Vector3)SkyQuest.Altar(valley.Peaks[skyRow],QuestSky.Stage(skyRow))+new Vector3(.5f,0,.5f);
                var dir=goal-player.State.feet;
                if (dir.x*dir.x+dir.z*dir.z>25) player.State.yaw=Atan2(dir.x,dir.z)*Rad2Deg;
            }
            Notify(FollowingRoute?FlightHint():Races[breed]+" te porte   •   Espace pour monter");
        }

        void AwardEgg(int index)
        {
            var baby=Breed(index);
            if (baby.found) return;
            baby.found=true;
            baby.age=0; baby.meals=0; baby.flight=0;
            baby.roost=Vector3Int.zero;
        }

        bool UseSkyPower()
        {
            var s=player.State;
            var q=QuestSky;
            if (q.Mission && StoryAction(false)) return true;
            if (q.Travelling && TravelPower()) return true;
            if (q.Open(s.breed,s.riding,Drake.Adult,s.feet.y))
            {
                passCenter=new Vector2(s.feet.x,s.feet.z);
                player.wind=18;
                skyTrack=0;
                var dir=(Vector3)valley.Peaks[0]-s.feet;
                s.yaw=Atan2(dir.x,dir.z)*Rad2Deg;
                if (q.Wide) { AimFor(FlightGoal(0)); Notify("Le ciel s’ouvre ! Vise les anneaux avec Zénith."); }
                else Notify("Le ciel s’ouvre ! Monte à 235 m puis vole vers les Jardins.");
            }
            else
            {
                int i=SkyNear();
                if (i<0 || !q.opened) return false;
                Vector3 p=valley.Peaks[i];
                float side=s.feet.x-p.x-.5f,forward=s.feet.z-p.z-.5f;
                if (Abs(side)>14 || Abs(forward)>13 || Abs(s.feet.y-p.y)>18) return false;
                if (!q.Accessible(i)) { Notify(q.Wide?"Entrée   •   "+FlightHint():"Rends leurs couleurs aux six autres îles."); return true; }
                if (q.Alive(i))
                {
                    if (i!=6 || !q.CanReceiveIris(s) || s.breed!=10) return false;
                    if (q.Wide && (!s.riding || !q.AtHeart(valley,s.feet))) { Notify(FlightHint()); return true; }
                    AwardEgg(27);
                    skyTrack=-1;
                    if (q.Realms) BeginIris();
                    else Notify("Les quatorze statues s’illuminent ! Œuf d’Iris reçu.");
                }
                else
                {
                    skyTrack=i;
                    if (!q.Cast(valley,i,s.breed,Drake.Adult,s.feet))
                    {
                        Notify(q.Needed(i)!=s.breed?"Appelle "+Races[q.Needed(i)]+" avec Entrée.":"Approche-toi de la balise dorée, à moins de 5 m.");
                        return true;
                    }
                    if (q.Alive(i))
                    {
                        AwardEgg(14+i);
                        if (i==6 && q.CanReceiveIris(s)) AwardEgg(27);
                        Notify(i==6 && Breed(27).found?"Œufs d’Éternel et d’Iris reçus !   U   •   Ciel":
                            "Île restaurée ! Œuf de "+Races[i+14]+"   •   U puis Ciel");
                        StartWave(i);
                        skyTrack=q.Wide?CurrentLeg:-1;
                    }
                    else Notify("Balise allumée   •   À toi, "+Races[q.Needed(i)]+" !");
                }
            }
            DragonBond.Power(Drake,s.breed);
            speaker.PlayOneShot(tap);
            dirty=true;
            SaveNow();
            return true;
        }

        bool CelestialGift(int breed)
        {
            if (breed>=Dragon.FirstRescue) return AdoptedPower(breed);
            int rank=DragonBond.Level(Drake.bond);
            int radius=breed==14?32:breed==21?40:breed==22?28:breed==27?48:0;
            bool grown=false;
            if (radius>0)
                foreach (var plot in plots)
                {
                    if (plot.crop==Block.Egg || plot.age>=plot.Duration ||
                        ((Vector3)plot.ground-player.State.feet).sqrMagnitude>radius*radius) continue;
                    plot.age=plot.Duration; DrawPlot(plot); grown=true;
                }
            switch (breed)
            {
                case 14: case 21:
                    Notify(grown?"Le jardin est en fleurs !":"Approche-toi des cultures en croissance.");
                    return grown;
                case 15: return Bridge(16);
                case 16: return GemPulse(false,12);
                case 19: if (!GemPulse(true,48)) return false; sight=20+rank*3; return true;
                case 23: return GemPulse(false,14);
                case 24: return Bridge(20);
                case 25:
                    bool placed=Bridge(16),seen=GemPulse(true,40);
                    if (seen) sight=24;
                    return placed || seen;
            }
            if (!player.State.riding && !grown) { Notify("Monte en selle avec H."); return false; }
            int seconds=breed==27?32:breed==EternalBreed?GrandFlightDuration:breed==17?18:16+rank*3;
            if (player.State.riding) player.wind=seconds;
            if ((breed==18 || breed==26 || breed==27) && GemPulse(true,breed==18?36:48)) sight=seconds;
            Notify(Powers[breed]+"   •   "+seconds+" s");
            return true;
        }

        void SkyDetails(int breed,Transform body,Transform head,Transform[] fins,Transform[] segments)
        {
            int form=(breed-14)%7;
            for (int k=-1;k<=1;k+=2)
            {
                for (int t=0;t<3;t++)
                {
                    if (form==0 || form==4)
                        Cube(head,LightJade,k*(.5f+.09f*t),.4f+t*.17f,.08f-t*.2f,.21f,.31f,.29f);
                    if (form==1 || form==2)
                        Cube(head,t==2?Butter:LightJade,k*(.38f+.11f*t),.74f+t*.17f,-.2f-t*.2f,.18f,.31f,.27f,true);
                }
                if (form==3 || form==6)
                    for (int v=0;v<6;v++) Cube(fins[k>0?1:0],v%2==0?LightJade:Amber,k*(v+.5f)*.2f,
                        -.1f+v*.08f,-1.4f-v*.05f,.215f,.11f,.86f-v*.06f);
                if (form==5 || breed==27)
                    for(int t=0;t<5;t++) Cube(head,Butter,k*(.17f+.095f*t),1.26f-.065f*t*t,-.02f,.11f,.15f,.12f,true);
            }
            for(int j=0;j<segments.Length;j++)
            {
                var joint=segments[j];
                if (form==4) Cube(joint,LightJade,0,.06f,-.35f,.2f,.17f,.31f);
                Cube(joint,breed==27?Spectrum[j]:j%2==0?Amber:LightJade,0,.32f,-.19f,.12f,.29f,.22f,true);
            }
            if (breed>=21) Cube(body,Butter,0,.13f,.71f,.38f,.34f,.09f,true);
        }
    }
}
