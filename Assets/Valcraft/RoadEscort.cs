using System;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Valcraft
{
    // One extra record per solo world. No inventory slot, quest marker or town order is borrowed.
    public enum GuardStage { Free, Road, Dive, Chase, Crate, Flee, Finish }
    public enum Raider { Chapard, Enfumard, Grappin }
    public enum FlightOrder { Guard, Scout, Fetch, Parade }

    [Serializable]
    public sealed class RoadEscort
    {
        public GuardStage stage;
        public int line, wavesDone, protectedTowns, jobs, rescues, recovered;
        public bool friendOfChapard;
        public bool reverse, shortTrip, committed, quiet, hideBells, spoiled, wasStolen;
        public float start, distance, length, clock, courage, shoutDelay, paradeDelay, calm, drop;
        public FlightOrder flight;
        public bool Active=>stage>=GuardStage.Road && stage<=GuardStage.Flee;
        public bool Present=>stage!=GuardStage.Free;
        public bool Attack=>stage==GuardStage.Dive || stage==GuardStage.Chase;
        public bool Loot=>stage==GuardStage.Chase || stage==GuardStage.Crate;
        public int Origin=>reverse?TownOrders.To[line]:line;
        public int Destination=>reverse?line:TownOrders.To[line];
        public int Province=>TownOrders.Seat(Origin);
        public int Waves=>shortTrip?1:Province==0?2:3;
        public float Remaining=>Max(0,start+length-distance);
        public int Bells=>jobs*3+rescues;
        public int Stars=>Bells>=15?3:Bells>=6?2:Bells>0?1:0;
        public static float Leg(int origin)=>600+TownOrders.Seat(origin)*64;
        Raider Attacker=>shortTrip?(Raider)((Origin+rescues)%3):
            Province==0?Raider.Chapard:Province==1?
            (wavesDone==1?Raider.Grappin:Raider.Enfumard):
            wavesDone==1?Raider.Enfumard:Raider.Grappin;
        public Raider Enemy=>friendOfChapard && Attacker==Raider.Chapard?
            (wavesDone%2==0?Raider.Enfumard:Raider.Grappin):Attacker;
        public float MaxCourage=>Enemy==Raider.Chapard?100:Enemy==Raider.Enfumard?110:125;
        public float DiveTime=>Enemy==Raider.Grappin?11:Enemy==Raider.Enfumard?15:18;
        public float NextAmbush=>start+(wavesDone==0?42:Waves==2?length*.62f:wavesDone==1?length*.42f:length*.76f);
        public float Approach=>stage==GuardStage.Dive?Clamp01(clock/DiveTime):0;
        public float TargetOffset
        {
            get
            {
                if(stage==GuardStage.Crate || stage==GuardStage.Flee) return drop;
                if(stage==GuardStage.Chase)
                {
                    float reach=Enemy==Raider.Grappin?60:46;
                    return clock<7?SmoothStep(0,reach,clock/7):reach*(.62f+.38f*Cos((clock-7)*.46f));
                }
                float sign=wavesDone%2==0?1:-1;
                return sign*SmoothStep(0,38,1-Approach);
            }
        }

        // A signed run belongs to the timetabled line, including on its homebound trip.
        internal static int Service(WagonPose pose)=>pose.run<0?pose.to:pose.from;
        internal static float FromGate(CaravanLine route,WagonPose pose)=>pose.run<0?route.length+pose.run:pose.run;
        internal WagonPose At(Valley land,CaravanLine route,float offset=0)
        {
            float d=Clamp(distance+offset,1,route.length-1);
            return route.At(land,reverse?route.length-d:d,reverse);
        }
        // A look-ahead distance measured on the road prevents cutting across a hillside
        // during a chase. The player still goes through Explorer.Step and voxel collision.
        internal Vector3 Follow(Valley land,CaravanLine route,Vector3 feet,ref float guide)
        {
            float aim=distance+(Loot?TargetOffset-(stage==GuardStage.Crate?2:6):-7);
            aim=Clamp(aim,1,route.length-1);
            if(guide<1 || Abs(guide-distance)>85)
            {
                guide=aim;
                float closest=float.MaxValue;
                for(int j=-18;j<=66;j+=2)
                {
                    float d=(At(land,route,j).pos-feet).sqrMagnitude;
                    if(d<closest) {closest=d;guide=Clamp(distance+j,1,route.length-1);}
                }
            }
            var p=At(land,route,guide-distance).pos;
            float dx=p.x-feet.x,dz=p.z-feet.z;
            if(dx*dx+dz*dz<1.6f)
                guide+=Clamp(aim-guide,-1.65f,1.65f);
            var delta=At(land,route,guide-distance).pos+Vector3.up*(stage==GuardStage.Crate?2.45f:3.03f)-feet;
            var speed=delta*5.2f;
            return speed.sqrMagnitude<=144?speed:speed*(12/Sqrt(speed.sqrMagnitude));
        }

        internal bool Start(CaravanLine route,bool incoming,float fromGate,bool roadside)
        {
            if(Active || route==null || (uint)route.from>=15 || route.to!=TownOrders.To[route.from] ||
                !(fromGate>=6 && fromGate<=route.length-100) || (roadside && (quiet || calm>0))) return false;
            line=route.from;
            reverse=incoming;
            start=distance=fromGate;
            shortTrip=roadside;
            committed=!roadside;
            length=Min(roadside?108:Leg(Origin),route.length-6-start);
            clock=shoutDelay=paradeDelay=drop=courage=0;
            flight=FlightOrder.Guard;
            wavesDone=0;
            spoiled=false;
            stage=GuardStage.Road;
            if(roadside) Ambush();
            return true;
        }

        static bool Valid(float f,float max)=>f>=0 && f<=max;
        internal void Restore(CaravanLine route)
        {
            protectedTowns&=32767;
            jobs=Clamp(jobs,0,999999); rescues=Clamp(rescues,0,999999); recovered=Clamp(recovered,0,999999);
            if(!Valid(calm,300)) calm=0;
            if(!Present) return;
            if(route==null || (uint)line>=15 || route.from!=line || route.to!=TownOrders.To[line] ||
                (uint)stage>(uint)GuardStage.Finish || !Valid(start,route.length-100) || start<6 ||
                !Valid(length,Leg(Origin)) || length<90 || start+length>route.length-5 ||
                !(distance>=start && distance<=start+length+.01f) ||
                !Valid(courage,150) || !Valid(clock,1e7f) || !Valid(shoutDelay,4) || !Valid(paradeDelay,60) ||
                !Valid(Abs(drop),64) || (uint)flight>3 || (uint)wavesDone>Waves ||
                (stage!=GuardStage.Road && stage!=GuardStage.Finish && wavesDone>=Waves) ||
                (!shortTrip && !committed))
                Cancel();
        }
        internal void Cancel()
        {
            stage=GuardStage.Free; calm=100; committed=false; line=0; reverse=false;
        }
        void Ambush()
        {
            stage=GuardStage.Dive;
            courage=MaxCourage;
            wasStolen=spoiled=false; drop=clock=0;
        }
        internal bool Join()
        {
            if(!Active || committed) return false;
            committed=true;
            return true;
        }
        void Recover()
        {
            stage=GuardStage.Flee; clock=0;
            recovered=Min(999999,recovered+1);
            flight=FlightOrder.Guard;
        }
        void Scare(float amount)
        {
            if(!Attack) return;
            courage=Max(0,courage-amount);
            if(courage>0) return;
            drop=TargetOffset;
            stage=stage==GuardStage.Chase ? GuardStage.Crate : GuardStage.Flee;
            clock=0;
        }
        internal bool Roar(float range,bool mounted)
        {
            if(!Attack || shoutDelay>0 || range>(mounted?21:18)) return false;
            Join();
            shoutDelay=1.65f;
            float power=mounted?55:48;
            if(range<9) power+=16;
            if(Enemy==Raider.Enfumard && !spoiled) { power=32; spoiled=true; }
            Scare(power);
            return true;
        }
        internal bool Gust(float range,bool champion)
        {
            if(!Attack || range>30) return false;
            Join();
            spoiled=true;
            Scare(champion?80:60);
            return true;
        }
        internal bool Command(FlightOrder choice,float range)
        {
            if(!Active || (uint)choice>3 || (choice==FlightOrder.Fetch && !Loot)) return false;
            if(choice==FlightOrder.Parade)
            {
                if(!Attack || paradeDelay>0 || range>45) return false;
                paradeDelay=35;
                spoiled=true;
                Scare(150);
            }
            Join();
            flight=choice;
            return true;
        }
        // The game calls this once per simulation step, never from rendering or a menu.
        // Far-away contracted teams wait, even when the ordinary traffic clock keeps running.
        internal void Tick(float dt,float riderToCart,float riderToTarget,bool mounted,bool squad,bool dive=false)
        {
            if(dt<=0) return;
            calm=Max(0,calm-dt);
            if(!Present) return;
            if(stage==GuardStage.Finish)
            {
                clock+=dt;
                if(clock>7) stage=GuardStage.Free;
                return;
            }
            if(!committed && (riderToCart>72 || (stage==GuardStage.Chase && clock>10))) { Cancel();return; }
            if(riderToCart>48 && !(Loot && riderToTarget<46)) return;
            clock+=dt;
            shoutDelay=Max(0,shoutDelay-dt);
            paradeDelay=Max(0,paradeDelay-dt);
            if(!squad || (flight==FlightOrder.Parade && paradeDelay<31)) flight=FlightOrder.Guard;
            switch(stage)
            {
                case GuardStage.Road:
                    distance=Min(start+length,distance+3.2f*dt);
                    if(wavesDone<Waves && distance>=NextAmbush-(squad && flight==FlightOrder.Scout?26:0))
                        Ambush();
                    else if(Remaining<=.01f && wavesDone==Waves)
                    {
                        if(shortTrip) rescues=Min(999999,rescues+1);
                        else { jobs=Min(999999,jobs+1);protectedTowns|=1<<Origin; }
                        stage=GuardStage.Finish; clock=0; calm=150;
                    }
                    break;
                case GuardStage.Dive:
                    distance=Min(start+length-10,distance+dt*1.6f);
                    if(committed && mounted && riderToTarget<=8 && riderToCart<24 && dive)
                    {
                        spoiled=true;
                        Scare(150);
                    }
                    else if(committed && mounted && riderToTarget<7 && riderToCart<17) Scare(dt*25);
                    if(stage!=GuardStage.Dive) break;
                    if(committed && squad && flight==FlightOrder.Guard && Approach>.45f)
                        Scare(dt*8);
                    if(stage==GuardStage.Dive && clock>=DiveTime)
                    {
                        wasStolen=true; stage=GuardStage.Chase; clock=0;
                    }
                    break;
                case GuardStage.Chase:
                    if(squad && flight==FlightOrder.Fetch && clock>=2) Scare(dt*65);
                    break;
                case GuardStage.Crate:
                    if(riderToTarget<=6 || (squad && flight==FlightOrder.Fetch && clock>2)) Recover();
                    break;
                case GuardStage.Flee:
                    if(clock>3.5f)
                    {
                        wavesDone++; clock=0; stage=GuardStage.Road;
                    }
                    break;
            }
        }
    }
}
