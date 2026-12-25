using UnityEngine;
using static UnityEngine.Mathf;

namespace Valcraft
{
    public sealed partial class Game
    {
        RoadEscort Patrol=>player.State.escort;
        bool OnPatrol=>lanOptions==null && Patrol!=null && Patrol.Present;
        bool GuardFlying=>OnPatrol && Patrol.Active && OnRainbow && InSquad && reunion<=0 && portalClock<=0;
        CaravanLine guardLine, departing;
        float departureAt, departureTime;
        bool departureReverse;
        WagonPose protectedCart, lookout;
        Vector3 raiderPoint, parcelPoint;
        float ambientWait, diveWindow, lastBell, guideDistance, guardPan, gustTime;
        int checkedRoad;
        bool guardVisible;
        AudioClip guardHorn, guardGrowl, jingle;
        static readonly string[] raiders={"Chapard","Enfumard","Grappin"};

        void RestoreEscort()
        {
            guardLine=departing=null;
            guardVisible=confirmGuard=false;
            checkedRoad=-1; guideDistance=guardPan=gustTime=0; diveWindow=0; lastBell=-10; ambientWait=4;
            if(lanOptions!=null || valley.Roads==null) return;
            player.State.escort ??= new RoadEscort();
            var e=Patrol;
            e.friendOfChapard=player.State.noirecime.Adopted;
            if(e.Present && (uint)e.line<15) guardLine=new CaravanLine(valley.Roads,e.line,TownOrders.To[e.line]);
            e.Restore(guardLine);
            if(e.Present) SamplePatrol();
        }

        // Positions on a road are independent of frame rate, even after turning around.
        // Keeping encounters over the centre line leaves the six-block tunnel clearance usable.
        void SamplePatrol()
        {
            var e=Patrol;
            protectedCart=e.At(valley,guardLine);
            guardVisible=(player.State.feet-protectedCart.pos).sqrMagnitude<128*128;
            if(!guardVisible) return;
            float offset=e.TargetOffset;
            lookout=e.At(valley,guardLine,offset);
            Vector3 local=lookout.pos;
            float lift=e.stage==GuardStage.Dive ? Lerp(4.55f,3.35f,e.Approach):4.05f;
            float side=Sin(e.clock*1.65f)*.76f;
            raiderPoint=local+Vector3.up*(lift+.22f*Sin(e.clock*3.1f))+
                Quaternion.Euler(0,lookout.heading,0)*Vector3.right*side;
            parcelPoint=local+Vector3.up*1.05f;
        }
        float CartRange=>Vector3.Distance(player.State.feet,protectedCart.pos);
        float GuardRange=>Vector3.Distance(player.State.feet+Vector3.up,GuardTarget);
        Vector3 GuardTarget=>Patrol.stage==GuardStage.Crate ? parcelPoint : Patrol.Attack ? raiderPoint : protectedCart.pos;

        // Use the ordinary stepped collision solver, not a transform snap. Release for free flight.
        bool GuardCruise(out Vector3 velocity)
        {
            velocity=Vector3.zero;
            if(!OnPatrol || !Patrol.Active || !guardVisible || !player.State.riding || OnWhale ||
                !Input.GetMouseButton(1) || waitForRelease || reunion>0 || playingSong || planPreview)
            { guideDistance=0;return false; }
            velocity=Patrol.Follow(valley,guardLine,player.State.feet,ref guideDistance);
            if(Abs(Input.GetAxisRaw("Mouse X"))>.03f) guardPan=1.6f;
            guardPan=Max(0,guardPan-Time.deltaTime);
            var aim=(Patrol.Loot?GuardTarget:protectedCart.pos)-player.State.feet;
            if(guardPan<=0 && aim.x*aim.x+aim.z*aim.z>6)
                player.State.yaw=MoveTowardsAngle(player.State.yaw,Atan2(aim.x,aim.z)*Rad2Deg,Time.deltaTime*112);
            return true;
        }

        bool EscortGustInput=>OnPatrol && guardVisible && Patrol.Attack && player.State.riding &&
            !playingSong && !OnWhale && Patrol.committed && (CartRange<=48 || Patrol.Loot);
        bool EscortBreath()
        {
            if(!EscortGustInput) return false;
            if(Drake.recharge>0) {Notify("Ton dragon reprend son souffle…");return true;}
            if(!Patrol.Gust(GuardRange,Drake.Trained)) {Notify("Approche à moins de 30 m.");return true;}
            Drake.recharge=Drake.Trained?7:10;
            DragonBond.Power(Drake,player.State.breed);
            gustTime=.76f;
            Chime(0);
            Notify(Patrol.Attack?"Grand battement d’ailes !":raiders[(int)Patrol.Enemy]+" s’enfuit !");
            dirty=true;
            return true;
        }

        // A released driver rolls on from the relay until out of view. Timetabled
        // traffic for the rest of the world never needs to be moved or rescheduled.
        void ReleaseTeam()
        {
            if(guardLine==null || !guardVisible) return;
            departing=guardLine;
            departureTime=player.State.elapsed;
            departureAt=Abs(protectedCart.run);
            departureReverse=protectedCart.run<0;
        }
        bool ContinueTeam()
        {
            if(departing==null) return false;
            float d=departureAt+(departureReverse?-1:1)*3.2f*Max(0,player.State.elapsed-departureTime);
            if(d>=6 && d<=departing.length-6)
            {
                var cart=departing.At(valley,d,departureReverse);
                if((cart.pos-player.State.feet).sqrMagnitude<88*88 && valley.CanRoll(cart))
                {
                    travellers.Insert(0,cart);
                    return true;
                }
            }
            departing=null;
            return false;
        }

        void WarnBells()
        {
            if(!speaker || testing) return;
            if(!jingle) jingle=Tone(1380,.32f,.001f);
            speaker.PlayOneShot(jingle,.48f);
            lastBell=Patrol.clock;
        }
        // Select an actual visible trader. Until the player acts the encounter is optional.
        void TryRoadside(float dt)
        {
            var e=Patrol;
            if(services==null || e.quiet || e.calm>0 || travellers.Count==0 || playingSong || reunion>0 ||
                planPreview || sailing || RidingMachine || player.State.feet.y>=120) return;
            ambientWait-=dt;
            if(ambientWait>0) return;
            ambientWait=.85f;
            foreach(var cart in travellers)
            {
                if((cart.pos-player.State.feet).sqrMagnitude>52*52) continue;
                var route=services[RoadEscort.Service(cart)];
                float d=RoadEscort.FromGate(route,cart);
                if(d<26 || d>route.length-160 || !e.Start(route,cart.run<0,d,true)) continue;
                departing=null;guardLine=route;
                checkedRoad=-1;diveWindow=0;
                SamplePatrol();
                WarnBells();
                return;
            }
        }

        void GuardTick(float dt,bool useKeys,float vertical)
        {
            gustTime=Max(0,gustTime-dt);
            if(lanOptions!=null || valley.Roads==null || Patrol==null) return;
            var e=Patrol;
            if(!e.Present)
            {
                e.Tick(dt,0,0,false,false);
                TryRoadside(dt);
                return;
            }
            if(reunion>0 || playingSong || OnWhale || InBlackrock) return;
            SamplePatrol();
            var was=e.stage;
            bool flying=player.State.riding;
            float cart=CartRange, range=guardVisible?GuardRange:9999;
            if(guardVisible && useKeys && e.Active && (cart<=48 || e.Loot && range<46))
            {
                if(GuardFlying)
                {
                    int n=PressedSlotKey();
                    if(n>=0 && n<4)
                    {
                        if(e.Command((FlightOrder)n,range))
                        {
                            Chime(n%3);
                            Notify(formationNames[n]+" !");
                        }
                        else Notify(n==2?"Aucune caisse à récupérer":!e.Attack?"Attends l’attaque":e.paradeDelay>0?
                            "Parade dans "+CeilToInt(e.paradeDelay)+" s":"Approche à moins de 45 m");
                    }
                }
                if(e.Attack && (Input.GetKeyDown(KeyCode.UpArrow) || flying && Input.GetMouseButtonDown(0)))
                {
                    if(e.Roar(range,flying))
                    {
                        if(!guardGrowl) guardGrowl=Tone(137,.64f,.30f);
                        if(!guardHorn) guardHorn=Tone(405,.55f,.015f);
                        speaker.PlayOneShot(flying?guardGrowl:guardHorn,.82f);
                    }
                    else if(e.shoutDelay<=0) Notify("Approche-toi de "+raiders[(int)e.Enemy]+" !");
                }
            }
            diveWindow=flying && guideDistance==0 && vertical< -5.3f?.34f:Max(0,diveWindow-dt);
            int step=FloorToInt(e.distance+.5f);
            if(guardVisible && step!=checkedRoad)
            {
                checkedRoad=step;
                // Old worlds may already have a player building on a road. Preserve every block.
                if(!valley.CanRoll(e.At(valley,guardLine,step-e.distance)))
                {
                    int ahead=1;
                    while(ahead<=64 && ahead<e.Remaining && !valley.CanRoll(e.At(valley,guardLine,step+ahead-e.distance))) ahead++;
                    if(ahead>64 || ahead>=e.Remaining)
                    {
                        e.Cancel();
                        Notify("Route coupée par une construction. Choisis un autre départ.");
                        return;
                    }
                    e.distance=step+ahead;
                    Notify("Passage encombré. Le convoi t’attend juste après.");
                    SamplePatrol();
                    return;
                }
            }
            e.Tick(dt,cart,range,flying,GuardFlying,diveWindow>0 && useKeys);
            if(e.Present) SamplePatrol();
            if(e.stage==GuardStage.Dive && (was!=e.stage || e.Enemy==Raider.Chapard && e.clock-lastBell>2.65f)
                && guardVisible) WarnBells();
            if(was==e.stage) return;
            if(!e.Present) { ReleaseTeam();guardVisible=false;return; }
            if(e.stage==GuardStage.Chase) Notify("La caisse ! Rattrape "+raiders[(int)e.Enemy]+" !");
            if(e.stage==GuardStage.Crate) Notify("La caisse est tombée. Passe tout près !");
            if(e.stage==GuardStage.Flee)
            {
                Chime(1);
                Notify(was==GuardStage.Crate?"Caisse récupérée !":raiders[(int)e.Enemy]+" prend la fuite !");
            }
            if(e.stage==GuardStage.Finish) { Chime(2);RefreshGuardTrim(); }
            if(e.committed) { dirty=true; SaveNow(); }
        }

        // The adopted dragons keep their existing identities, ribbons and nest assignments.
        bool EscortWing(int i,ref Vector3 target)
        {
            if(!GuardFlying || !guardVisible || CartRange>96 || !Patrol.committed) return false;
            var e=Patrol;
            float a=2*PI*i/7+groupTime;
            if(e.flight==FlightOrder.Scout)
                target=e.At(valley,guardLine,12+i*3).pos+Vector3.up*(3.7f+.48f*Sin(a));
            else if(e.flight==FlightOrder.Fetch && e.Loot)
                target=GuardTarget+new Vector3(2.1f*Sin(a),1.25f+.65f*Sin(2*a),2.1f*Cos(a));
            else if(e.flight==FlightOrder.Parade)
                target=protectedCart.pos+new Vector3(6*Sin(a),5+2.6f*Sin(2*a),6*Cos(a));
            else
                target=protectedCart.pos+new Vector3(4.8f*Sin(a),3.7f+.6f*Sin(2*a),4.8f*Cos(a));
            return true;
        }
    }
}
