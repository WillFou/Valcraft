using System;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Valcraft
{
    public enum NightStep { Meet, Orchard, Snack, Arches, Bells, Trust, Family }

    [Serializable]
    public sealed class NoirecimeQuest
    {
        public NightStep step;
        public int apples,arches,chimes;
        public bool hasReturn;
        public Vector3 departure;
        public float heading,look;
        public bool saddle,flight,balloon;

        public const int Welcome=0, Fruit=1, Picnic=4, Passage=5, Bell=10, Nest=13, GateCount=5;
        static readonly Vector2Int[] Stops={
            new(0,-39),
            Valley.NightFruit[0],Valley.NightFruit[1],Valley.NightFruit[2],
            new(-26,9),
            Valley.NightArches[0], Valley.NightArches[1], Valley.NightArches[2], Valley.NightArches[3], Valley.NightArches[4],
            new(-9,55), new(0,55), new(9,55), new(0,65)
        };
        // Turquoise, amber, violet, amber. A mistake never deletes a success.
        static readonly int[] Pattern={0,1,2,1};
        public static readonly string[] Colors={"turquoise","dorée","violette"};
        public static int SequenceLength=>Pattern.Length;
        public int AppleCount=>(apples&1)+((apples>>1)&1)+((apples>>2)&1);
        public bool Adopted=>step==NightStep.Family;

        public static Vector3 Point(Valley land,int i)=>land.Court(Stops[i].x,Stops[i].y);
        static bool Close(Vector3 here,Vector3 there,float radius,float height)
        {
            float x=here.x-there.x,z=here.z-there.z;
            return x*x+z*z<=radius*radius && here.y>=there.y-1 && here.y<=there.y+height;
        }
        public static void Restore(Progress state)
        {
            var q=state.noirecime??=new NoirecimeQuest();
            var d=state.companions[Dragon.Chapard-1]??=new Dragon();
            if ((uint)q.step>(uint)NightStep.Family) q.step=NightStep.Meet;
            if(d.found || q.Adopted)
            {
                q.step=NightStep.Family;
                d.found=true;
                d.age=Dragon.HatchTime;
                d.meals=3;
            }
            q.apples=q.step>NightStep.Orchard?7:q.step==NightStep.Orchard?q.apples&7:0;
            if(q.step==NightStep.Orchard && q.apples==7) q.step=NightStep.Snack;
            q.arches=q.step>NightStep.Arches?GateCount:q.step==NightStep.Arches?Clamp(q.arches,0,GateCount-1):0;
            q.chimes=q.step>NightStep.Bells?Pattern.Length:q.step==NightStep.Bells?Clamp(q.chimes,0,Pattern.Length-1):0;
            if(!ValidPoint(q.departure) || !(q.look>=-90 && q.look<=90) ||
                float.IsNaN(q.heading) || float.IsInfinity(q.heading)) q.hasReturn=false;
            if(state.escort!=null) state.escort.friendOfChapard=q.Adopted;
        }
        static bool ValidPoint(Vector3 p)=>p.x>=Valley.MinCoord+Explorer.Radius &&
            p.x<=Valley.Limit-Explorer.Radius && p.z>=Valley.MinCoord+Explorer.Radius &&
            p.z<=Valley.Limit-Explorer.Radius && p.y>0 && p.y<=Valley.Height+12;

        public int Target(Valley land,Vector3 here)
        {
            if(step==NightStep.Meet) return Welcome;
            if(step==NightStep.Orchard)
            {
                int target=Fruit;
                float best=float.MaxValue;
                for(int i=0;i<3;i++)
                {
                    if((apples&(1<<i))!=0) continue;
                    float d=(Point(land,Fruit+i)-here).sqrMagnitude;
                    if(d<best) { target=Fruit+i;best=d; }
                }
                return target;
            }
            if(step==NightStep.Snack) return Picnic;
            if(step==NightStep.Arches) return Passage+arches;
            if(step==NightStep.Bells) return Bell+Pattern[chimes];
            return Nest;
        }

        public bool InReach(Valley land,Vector3 here)=>land.InNoirecime(here) && !Adopted &&
            Close(here,Point(land,Target(land,here)),step==NightStep.Arches?3.7f:4.4f,step==NightStep.Arches?8.2f:6);
        public bool Cross(Valley land,Vector3 here)
        {
            if(step!=NightStep.Arches || !InReach(land,here)) return false;
            if(++arches==GateCount) step=NightStep.Bells;
            return true;
        }

        // F2 on a physical object. No trade item, reputation, quest inventory or toll.
        public bool Interact(Valley land,Vector3 here)
        {
            if(!InReach(land,here)) return false;
            switch(step)
            {
                case NightStep.Meet: step=NightStep.Orchard;break;
                case NightStep.Orchard:
                    apples|=1<<(Target(land,here)-Fruit);
                    if(apples==7) step=NightStep.Snack;
                    break;
                case NightStep.Snack: step=NightStep.Arches;break;
                case NightStep.Bells:
                    if(++chimes==Pattern.Length) step=NightStep.Trust;
                    break;
                default: return false;
            }
            return true;
        }
        public bool Adopt(Valley land,Progress state)
        {
            if(state.noirecime!=this || step!=NightStep.Trust || !InReach(land,state.feet) ||
               state.companions[Dragon.Chapard-1].found) return false;
            step=NightStep.Family;
            Restore(state);
            return true;
        }

        // Only journeys launched through the map create a return point. It is
        // independent of the player's personal anchor, route and map marker.
        public bool Travel(Valley land,Explorer pilot,bool back)
        {
            if(!land.HasNoirecime) return false;
            var s=pilot.State;
            if(back && (!hasReturn || !ValidPoint(departure))) return false;
            bool ride=back?saddle && s.Active.Adult:s.riding && s.Active.Adult;
            bool fly=back && !ride && flight && !s.adventureMode;
            bool floatBack=back && !ride && !fly && balloon && pilot.Workshop.Owns(Tool.Balloon);
            Vector3 dest=back?departure:land.Court(0,-69,ride?3:0);
            if(!ValidPoint(dest) || pilot.Blocked(dest) || (!back && !ride && !pilot.Blocked(dest-Vector3.up*.08f)))
                return false;
            if(!back && !land.InNoirecime(s.feet) && ValidPoint(s.feet))
            {
                departure=s.feet; heading=s.yaw; look=s.pitch;
                saddle=s.riding;flight=s.flying;balloon=s.balloon;hasReturn=true;
            }
            if(back && (saddle || balloon || flight) && !ride && !floatBack && !fly && !pilot.Blocked(dest-Vector3.up*.2f)) return false;
            s.feet=dest; s.yaw=back?heading:0; s.pitch=back?look:ride?5:0;
            s.riding=ride; s.flying=fly; s.balloon=floatBack;
            if(back) hasReturn=false;
            return true;
        }

        // Prefer capitals the player hasn't visited. After discovery the power
        // cycles through all three, even when a personal marker already exists.
        public static int FindCapital(Valley land,Progress s,int previous)
        {
            int best=-1;
            float limit=float.MaxValue;
            if(previous>=0 && previous<3) return (previous+1)%3;
            bool all=(s.townsSeen&7)==7;
            for(int i=0;i<3;i++)
            {
                if(!all && (s.townsSeen&(1<<i))!=0) continue;
                float d=((Vector3)land.Towns[i].Arrival-s.feet).sqrMagnitude;
                if(d<limit) {best=i;limit=d;}
            }
            return best;
        }
    }
}
