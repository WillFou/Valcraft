using UnityEngine;
using static UnityEngine.Mathf;
using static Valcraft.Palette;

namespace Valcraft
{
    public sealed partial class Game
    {
        bool oldChart;
        bool OnChartRoute => QuestSky.Travelling && !oldChart;
        int CurrentLeg => Min(6,QuestSky.Leg);
        bool IrisPending => QuestSky.Wide && QuestSky.Leg==7 && !Breed(27).found;
        bool RouteActive => QuestSky.OnRoad || IrisPending;
        bool FollowingRoute => OnChartRoute && RouteActive && skyTrack==CurrentLeg;
        int FlightBreed(int i)
        {
            if (!OnChartRoute) return QuestSky.Needed(i);
            if (!QuestSky.opened) return 13;
            if (i==CurrentLeg && RouteActive) return QuestSky.Pilot;
            return Breed(10).Adult ? 10 : player.State.breed;
        }

        Vector3 FlightGoal(int i)
        {
            if (!OnChartRoute)
                return (Vector3)SkyQuest.Altar(valley.Peaks[i],QuestSky.Stage(i))+new Vector3(.5f,0,.5f);
            if (i==CurrentLeg && QuestSky.Mission)
                return Story.Guide(valley,i,player.State.feet,out _);
            if (i==CurrentLeg && RouteActive) return QuestSky.Target(valley);
            return (Vector3)valley.Destination(i)+new Vector3(.5f,6,.5f);
        }

        void AimFor(Vector3 point)
        {
            var s=player.State;
            Vector3 d=point-s.feet;
            float range=Sqrt(d.x*d.x+d.z*d.z);
            if (range>4) s.yaw=Atan2(d.x,d.z)*Rad2Deg;
            s.pitch=Clamp(-Atan2(d.y,Max(1,range))*Rad2Deg-(s.riding?10:0),-57,46);
        }

        // Returning is optional. Only completed destinations can receive the player,
        // and a safe volume is checked against the actual edited terrain.
        void ReturnToHaven()
        {
            var s=player.State;
            if (!OnChartRoute || !s.riding || !Drake.Adult || skyRow>=QuestSky.Leg) return;
            Vector3 centre=valley.Destination(skyRow);
            for (int h=22;h<=38;h+=2)
            {
                var place=centre+new Vector3(.5f,h,.5f);
                if (player.Blocked(place) || player.Blocked(place+Vector3.up*2)) continue;
                s.feet=place;
                player.ClearFall();
                player.wind=0;
                skyDestination=0;
                skyTrack=RouteActive?CurrentLeg:-1;
                if (FollowingRoute && (!QuestSky.Mission || QuestSky.story.help>=2)) AimFor(FlightGoal(skyTrack));
                else s.pitch=30;
                dirty=true;
                Play();
                SaveNow();
                Notify("Courant de retour   •   "+valley.DestinationName(skyRow));
                return;
            }
            Play();
            Notify("Il manque de la place au-dessus de ce refuge.");
        }

        string TripTitle()
        {
            var q=QuestSky;
            if (q.Mission) return "Mission "+(q.story.step+1)+" / "+SkyStory.Route(q.Leg).Length;
            if (q.InFlight) return "Anneau "+(q.gates+1)+" / "+q.GateCount;
            if (q.Listening) return "Chant du ciel";
            if (q.Guiding) return "Escorte "+(q.escort+1)+" / "+q.EscortLength;
            if (q.RainbowFlight) return "Envol "+(q.colours+1)+" / 7";
            if (q.FinalRelay) return "Relais "+(q.relay/3+1)+" / 7   •   "+(q.relay%3+1)+" / 3";
            if (q.Rescue) return "Retour au nid";
            if (IrisPending) return "Iris";
            return "Autel "+(q.Stage(CurrentLeg)+1)+" / 3";
        }

        int MissingChampion()
        {
            for (int i=0;i<14;i++) if (!Breed(i).Trained) return i;
            return -1;
        }

        string FlightHint()
        {
            var q=QuestSky;
            if (!q.opened) return "Monte à 150 m avec Zénith et appuie sur P pour ouvrir le ciel.";
            if (!RouteActive && Adoptions.CanStart(player.State)) return "U   •   Les Sept pour lancer les missions de sauvetage.";
            if (!RouteActive) return q.Rescue?"En selle sur Arc-en-ciel   •   V pour les Sept, G pour le portail.":"Tu as retrouvé Iris !";
            string who=Races[q.Pilot];
            if (q.RainbowFlight) return "Arc-en-ciel   •   Unis les sept couleurs au-dessus des quartiers.";
            if (q.Pilot==26 && !Breed(26).found) return "Comélia   •   Croise Sélène et Éternel dans trois nids voisins.";
            if (!Breed(q.Pilot).Adult) return "U   •   "+(Breed(q.Pilot).found?"Élève ":"Découvre ")+who+" avant le prochain départ.";
            if (q.Mission) return q.story.Current(q.Leg).action+"   •   Entrée pour les indices";
            if (q.InFlight) return "Traverse les anneaux avec "+who+" pour atteindre "+valley.DestinationName(CurrentLeg)+".";
            if (q.Listening) return who+"   •   P au centre, puis répète les notes avec les flèches.";
            if (q.Guiding) return who+"   •   Guide le petit à travers les anneaux autour du refuge.";
            if (q.Rescue) return "Avec Arc-en-ciel, appuie sur P au centre du refuge pour adopter le petit.";
            if (q.FinalRelay) return "Relais d’Iris   •   Trois anneaux par dragon. À toi, "+who+" !";
            if (IrisPending)
            {
                int missing=MissingChampion();
                return missing>=0?"U   •   Entraîne "+Races[missing]+" pour allumer sa statue.":"Arc-en-ciel   •   P au centre de la Citadelle pour éveiller Iris.";
            }
            int step=q.Stage(CurrentLeg);
            return step==2?"Arc-en-ciel   •   P au centre de l’île pour faire renaître ses couleurs.":
                who+"   •   "+CelestialActions[2*CurrentLeg+step]+" avec P sur la balise dorée.";
        }

        void DrawTraversals()
        {
            var q=QuestSky;
            float x=mid-366;
            Frame(mid-398,54,796,612,Ink);
            Frame(mid-394,58,788,604,RGB(0x152d41));
            Star(x+8,97,8,Gold);
            Text(x+30,96,q.Rescue?"LES SEPT REFUGES":"GRANDES TRAVERSÉES",24,Cream,TextAnchor.MiddleLeft);
            Text(mid+103,96,q.Leg+" / 7",22,Gold);
            CraftButton(new Rect(mid+212,77,154,40),"Fermer   [Échap]",MenuAction.Play);
            Text(x,142,q.Rescue?"Tab   •   Anciennes îles      Flèches   •   Choisir      Espace   •   Appeler":
                "Flèches   •   Choisir      Entrée   •   Viser      Espace   •   Appeler ou voir le dragon",16,Mint,TextAnchor.MiddleLeft);
            for (int i=0;i<7;i++)
            {
                float y=170+i*49;
                bool active=i==CurrentLeg && RouteActive;
                bool locked=i>q.Leg;
                bool done=i<q.Leg && !active;
                var r=new Rect(x,y,732,45);
                if (!locked) buttons.Add((r,MenuAction.TrackIsle,i));
                Frame(x,y,732,45,RGB(i==skyRow?0x30546e:!locked && r.Contains(overlay.Pointer)?0x23435b:0x102537));
                Color tint=locked?Soft:RGB(IsleTints[i]);
                Frame(x,y,5,45,i==skyRow?Gold:tint);
                Text(x+24,y+22,(i+1).ToString("00"),15,tint,TextAnchor.MiddleLeft);
                Text(x+64,y+22,locked?"Brume inconnue":valley.DestinationName(i),18,locked?Soft:Cream,TextAnchor.MiddleLeft);
                string step=locked?"Après l’étape "+i:done?(q.Rescue?"Adopté":"Restaurée"):!q.opened?"Zénith":TripTitle();
                Text(x+312,y+22,step,15,done?Mint:tint,TextAnchor.MiddleLeft);
                if (locked) continue;
                int distance=RoundToInt(Vector3.Distance(player.State.feet,valley.Destination(i)));
                Text(x+589,y+22,distance+" m",15,Soft,TextAnchor.MiddleRight);
                Text(x+711,y+22,i==skyTrack?"Suivie":"Viser",16,Mint,TextAnchor.MiddleRight);
            }
            int pilot=FlightBreed(skyRow);
            string hint=skyRow>q.Leg?"Termine d’abord l’étape "+(q.Leg+1)+".":
                skyRow<q.Leg && !(skyRow==6 && IrisPending)?"En selle, V te ramène sur cette île déjà visitée.":FlightHint();
            Text(mid,539,hint,16,Gold);
            string story=q.Rescue?"U   •   Les Sept pour retrouver ta famille et les pouvoirs d’Arc-en-ciel.":
                "Chaque île te confie le dragon qui te guidera jusqu’à la suivante.";
            Text(mid,568,q.Mission?"Tab   •   Revenir au carnet de l’île":story,15,Soft);
            CraftButton(new Rect(x,593,151,41),"Sans guide",MenuAction.StopIsle,skyTrack>=0);
            CraftButton(new Rect(x+162,593,257,41),"Courant de retour   [V]",MenuAction.HavenReturn,skyRow<q.Leg && player.State.riding);
            CraftButton(new Rect(mid+63,593,303,41),(Breed(pilot).Adult?"Appeler ":"Voir ")+Races[pilot]+"   [Espace]",MenuAction.FlightCall,skyRow<=q.Leg,true);
        }

        // Navigation is to the *next* objective, including altitude, not just the island.
        void TraversalHud()
        {
            var q=QuestSky;
            var s=player.State;
            if (q.Mission && (skyTrack==CurrentLeg || skyTrack<0 && skyLocal==CurrentLeg))
            { StoryHud(); return; }
            if (!q.Rescue && skyTrack<0 && Adoptions.CanStart(s))
            {
                HudLine("Sept petits se sont perdus   •   U puis Les Sept pour partir les chercher",166,Mint);
                return;
            }
            if (SevenUnlocked && OnRainbow && skyTrack<0)
            {
                if (firstFlight || !shortcutsHidden) HudLine("V   •   "+(InSquad?"Renvoyer les Sept":"Appeler les Sept")+"      G   •   Portail",166,Mint);
                return;
            }
            if (skyTrack<0)
            {
                if (firstFlight && q.Rescue && q.OnRoad) HudLine("Sept petits se sont perdus   •   Entrée puis Espace pour partir avec "+Races[q.Pilot],166,Mint);
                else if (s.feet.y>=150 || skyLocal>=0)
                    HudLine(RouteActive?"Entrée   •   "+FlightHint():q.Rescue?"Gardien des Sept   •   U pour retrouver ta famille":"Sept îles restaurées   •   Entrée pour la carte",166,Mint);
                return;
            }
            string name=valley.DestinationName(skyTrack);
            var d=FlightGoal(skyTrack)-s.feet;
            float distance=Sqrt(d.x*d.x+d.z*d.z);
            if (FollowingRoute)
            {
                if (!Breed(q.Pilot).Adult) { HudLine(FlightHint(),166,Gold); return; }
                if (!s.riding || s.breed!=q.Pilot)
                {
                    HudLine(TripTitle()+"   •   Entrée puis Espace pour appeler "+Races[q.Pilot],166,Gold);
                    return;
                }
                if (q.Listening && q.AtHeart(valley,s.feet)) { SongHud(); return; }
                if (!q.FlyingTrial && distance<=(q.Rescue?6:5) && d.y>=-7 && d.y<=5.2f)
                {
                    HudLine(FlightHint(),166,Gold);
                    return;
                }
                name=TripTitle();
            }
            else if (distance<7 && Abs(d.y)<14) { HudLine(name+"   •   Entrée pour changer de cap",166,Mint); return; }
            int altitude=RoundToInt(s.feet.y+d.y);
            // Stay above the towers until the final descent into the landing pad.
            Vector3 local=s.feet-(Vector3)valley.Destination(skyTrack);
            if (!(FollowingRoute && q.FlyingTrial) && Max(Abs(local.x),Abs(local.z))>8)
                altitude=Max(altitude+26,QuestSky.Realms?313:293);
            string turn=distance<4?"Au centre":TurnTo(d)+"   "+RoundToInt(distance)+" m";
            string climb=s.feet.y<altitude-3?"Monte":s.feet.y>altitude+3?"Descends":"Altitude";
            HudLine(name+"   •   "+turn+"   •   "+climb+"   "+FloorToInt(s.feet.y)+" / "+altitude+" m",166,Gold);
            if (distance>10)
            {
                float az=DeltaAngle(s.yaw,Atan2(d.x,d.z)*Rad2Deg);
                float needle=mid+Clamp(az*3,-179,179);
                Box(mid-181,190,362,3,Glass);
                Box(mid-1,186,2,11,Cream);
                Star(needle,191,6,Abs(az)<3?Mint:Gold);
            }
        }
    }
}
