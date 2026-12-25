using UnityEngine;
using static UnityEngine.Mathf;
using static Valcraft.Palette;
using static Valcraft.NoirecimeQuest;

namespace Valcraft
{
    public sealed partial class Game
    {
        NoirecimeQuest NightQuest=>player.State.noirecime;
        bool InBlackrock=>lanOptions==null && valley.InNoirecime(player.State.feet);
        bool NightReady=>InBlackrock && NightQuest.step==NightStep.Trust && NightQuest.InReach(valley,player.State.feet);
        int scentTown=-1;
        float scentLeft,nightGlow;
        bool ScentActive=>scentLeft>0 && scentTown>=0 && player.State.breed==Dragon.Chapard;
        int CurrentNightStop=>NightQuest.Target(valley,player.State.feet);

        void ResetNoirecime()
        {
            scentLeft=nightGlow=nightLeap=0; scentTown=-1;
            nightRoot=nightPointer=nightBurst=null; nightFriend=null;
            nightFollower=false;
            if(nightChart) Destroy(nightChart);
            nightChart=null;
        }

        bool ScentCapital()
        {
            if(lanOptions!=null || valley.Roads==null || !NightQuest.Adopted) return false;
            if(InBlackrock) { Notify("Reviens dans le Val avec M puis R pour chercher les cités.");return false; }
            scentTown=FindCapital(valley,player.State,ScentActive?scentTown:-1);
            if(scentTown<0) return false;
            scentLeft=180;
            var delta=(Vector3)valley.Towns[scentTown].Arrival-player.State.feet;
            player.State.yaw=Atan2(delta.x,delta.z)*Rad2Deg;
            Notify(PetName+" a trouvé la piste de "+Valley.TownNames[scentTown]+" !");
            return true;
        }

        void TravelNoirecime(bool back)
        {
            if(mode!=ScreenMode.Noirecime || lanOptions!=null || !CanDepart) return;
            if(!NightQuest.Travel(valley,player,back))
            {
                Notify(back?"Retour bloqué. Monte un dragon adulte ou utilise R en jeu.":"La porte est bloquée.");
                return;
            }
            player.ClearFall();
            watchTime=0;
            targeting=false;
            hookTime=-1;
            mining.Cancel();
            scentLeft=0;
            // Do not advance or restart the player's caravan during a visit.
            if(OnPatrol) SamplePatrol();
            if(player.State.riding) { wyrm.gameObject.SetActive(true);PoseDragon(); }
            else if(player.State.followDragon && Drake.Hatched)
            {
                float tilt=player.State.pitch;
                RecallDragon();
                player.State.pitch=tilt;
            }
            else RestDragon();
            Survey();
            VisitBiome();
            dirty=true;
            Play();
            AnimateRoute();
            SaveNow();
            Notify(back?"De retour dans le Val !":"Noirecime   •   M puis R pour le plan et le voyage de retour");
        }

        void FaceNightGoal()
        {
            if(!InBlackrock || NightQuest.Adopted) return;
            var d=Point(valley,CurrentNightStop)-player.State.feet;
            player.State.yaw=Atan2(d.x,d.z)*Rad2Deg;
            player.State.pitch=Clamp(-Atan2(d.y,Sqrt(d.x*d.x+d.z*d.z))*Rad2Deg,-20,42);
            Play();
        }

        void NightCheckpoint(string line)
        {
            nightGlow=1.5f;
            dirty=true;
            SaveNow();
            Notify(save.Error??line);
        }
        bool NightAction()
        {
            var q=NightQuest;
            if(q.Adopted) return false;
            if(NightReady) {OpenNoirecime();return true;}
            var before=q.step;
            if(!q.Interact(valley,player.State.feet))
            {
                Notify(q.step==NightStep.Bells?"Cherche la cloche "+Colors[CurrentNightStop-Bell]+".":"Suis l’étoile dorée. M puis R pour le plan.");
                return true;
            }
            switch(before)
            {
                case NightStep.Meet:
                    nightLeap=5;
                    NightCheckpoint("Chapard a faim ! Retrouve ses trois pommes au marché.");
                    break;
                case NightStep.Orchard:
                    NightCheckpoint(q.step==NightStep.Snack?"Les trois pommes ! Chapard t’attend au pont.":"Pomme retrouvée   •   "+q.AppleCount+" / 3");
                    break;
                case NightStep.Snack:
                    NightCheckpoint("Chapard partage son goûter et te suit. Passe sous les arches !");
                    break;
                case NightStep.Bells:
                    NightCheckpoint(q.step==NightStep.Trust?"Les lumières sont revenues ! Rejoins Chapard dans la cour.":"La cloche s’illumine !   •   "+q.chimes+" / "+SequenceLength);
                    break;
            }
            return true;
        }

        void AcceptChapard()
        {
            if(mode!=ScreenMode.Noirecime || !NightReady || !NightQuest.Adopt(valley,player.State)) return;
            if(nightFriend!=null) nightFriend.body.gameObject.SetActive(false);
            player.State.followDragon=true;
            chosen=Dragon.Chapard;
            ChooseDragon();
            NightCheckpoint("Chapard rejoint ta famille !   H pour voler   •   M puis R pour rentrer");
        }

        void TickNoirecime(float dt)
        {
            var s=player.State;
            if(scentLeft>0)
            {
                scentLeft=Max(0,scentLeft-dt);
                if(s.breed!=Dragon.Chapard) scentLeft=0;
                else if(valley.Towns[scentTown].Range(FloorToInt(s.feet.x),FloorToInt(s.feet.z))<=18 &&
                        Abs(s.feet.y-valley.Towns[scentTown].floor)<15)
                {
                    Notify("Bienvenue à "+Valley.TownNames[scentTown]+" !");
                    scentLeft=0;
                }
            }
            nightGlow=Max(0,nightGlow-dt);
            if(!InBlackrock) return;
            // A missed bridge is recoverable even in Adventure, without a mount.
            if(!s.riding && !s.flying && !s.balloon && s.feet.y<valley.Noirecime.y-6)
            {
                s.feet=valley.Court(0,-69); s.yaw=0;s.pitch=0;player.ClearFall();
                Notify("Le vent te ramène à la porte. Tes progrès sont gardés.");
                return;
            }
            if(NightQuest.Cross(valley,s.feet))
                NightCheckpoint(NightQuest.step==NightStep.Bells?"Les cinq arches brillent ! Entre dans le beffroi.":"Arche allumée   •   "+NightQuest.arches+" / "+GateCount);
        }

        string NightObjective()
        {
            var q=NightQuest;
            bool close=q.InReach(valley,player.State.feet);
            switch(q.step)
            {
                case NightStep.Meet: return close?"F2   •   Parler à Chapard":"Rejoins Chapard derrière la grande porte";
                case NightStep.Orchard: return (close?"F2   •   Ramasser la pomme":"Pommes du marché")+"   "+q.AppleCount+" / 3";
                case NightStep.Snack: return close?"F2   •   Partager les trois pommes":"Retrouve Chapard au pont";
                case NightStep.Arches: return "Passe sous l’arche éclairée   "+(q.arches+1)+" / "+GateCount;
                case NightStep.Bells: return (close?"F2   •   Allumer la cloche ":"Cloche ")+Colors[CurrentNightStop-Bell]+"   "+(q.chimes+1)+" / "+SequenceLength;
                case NightStep.Trust: return close?"F2   •   Adopter Chapard":"Rejoins Chapard au nid royal";
                default: return "Chapard fait partie de ta famille";
            }
        }

        void DrawNightGuide()
        {
            bool here=InBlackrock;
            if(here && NightQuest.Adopted)
            {
                HudLine(NightQuest.hasReturn?"Noirecime   •   M puis R pour rentrer   •   U pour retrouver Chapard":
                    "Noirecime   •   R pour rentrer   •   U pour retrouver Chapard",42,Gold);
                return;
            }
            Vector3 dest=here?Point(valley,CurrentNightStop):(Vector3)valley.Towns[scentTown].Arrival;
            var d=dest-player.State.feet;
            float range=Sqrt(d.x*d.x+d.z*d.z);
            float diff=DeltaAngle(player.State.yaw,Atan2(d.x,d.z)*Rad2Deg);
            bool close=here && NightQuest.InReach(valley,player.State.feet);
            string way=range<5 && d.y< -6?"Descends avec C":range<5 && d.y>3?"Monte":Abs(diff)>150?"Demi-tour":
                Abs(diff)<13?"Tout droit":diff<0?"À gauche":"À droite";
            string objective=here?NightObjective():Valley.TownNames[scentTown]+"   •   P pour changer de capitale";
            Frame(mid-257,12,514,65,RGB(0x17142e));
            Box(mid-234,21,468,2,RGB(0x655581));
            Star(mid+Clamp(diff,-90,90)*2.5f,22,5,Gold);
            Text(mid,42,objective,16,close?Mint:Cream);
            Text(mid,63,close?"Noirecime   •   M puis R pour le plan":
                way+"   •   "+RoundToInt(range)+" m"+(here?"      M puis R   •   Plan":""),14,Gold);
        }
    }
}
