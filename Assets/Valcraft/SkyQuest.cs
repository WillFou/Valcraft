using System;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Valcraft
{
    // One bit per altar, two per island. Each Val species has exactly one duty.
    [Serializable]
    public sealed class SkyQuest
    {
        // A course is independent of the old altar mask. The rescue chapter never
        // clears a single old bit. Wide worlds derive the current leg from the altars.
        public SkyLayout layout;
        public int rescues, gates, echoes, escort, relay, colours;
        public bool guided, extraRescues, nestsOffered, guardianSeen;
        public bool Rescue => layout==SkyLayout.Rescue || extraRescues;
        public bool Realms => layout==SkyLayout.Realms;
        public bool Wide => (layout==SkyLayout.Wide || Realms) && !extraRescues;
        public SkyStory story=new SkyStory();
        public bool Mission => Realms && !Rescue && OnRoad && !InFlight && !Listening && !story.Done(Leg);
        public bool Travelling => Rescue || Wide;
        public int Leg => Rescue ? rescues : Count;
        public bool OnRoad => Travelling && opened && Leg<7;
        public bool FinalRelay => Wide && Count==7 && relay<RelayLength;
        public const int RelayLength=21;
        public int GateCount => 6+Min(6,Leg)+(Rescue?3:0);
        public int SongLength => 3+Min(3,Leg/2);
        public int EscortLength => 4+Min(6,Leg);
        public bool InFlight => OnRoad && gates<GateCount;
        public bool Listening => OnRoad && !InFlight && echoes<SongLength;
        public bool Guiding => Rescue && OnRoad && !InFlight && !Listening && escort<EscortLength;
        public bool RainbowFlight => Realms && Wide && restored==127 && relay==RelayLength && colours<7;
        public bool FlyingTrial => InFlight || Guiding || FinalRelay || RainbowFlight;
        public int Lead => (Rescue?14:13)+Min(6,Leg);
        public int Pilot => FinalRelay ? 20+relay/3 : !OnRoad ? 10 :
            InFlight || Listening ? Lead : Mission ? story.Current(Leg).breed : Guiding ? 21+Leg : Rescue ? 10 : Needed(Leg);

        void NormalizeTrip()
        {
            if (!Realms && layout!=SkyLayout.Wide && layout!=SkyLayout.Rescue) layout=SkyLayout.Classic;
            if (restored!=127) extraRescues=false;
            rescues=Rescue && restored==127?Clamp(rescues,0,7):0;
            relay=(layout==SkyLayout.Wide || Realms) && restored==127 ? Clamp(relay,0,RelayLength) : 0;
            colours=Realms && relay==RelayLength ? Clamp(colours,0,7) : 0;
            gates=OnRoad ? Clamp(gates,0,GateCount) : 0;
            echoes=OnRoad && !InFlight ? Clamp(echoes,0,SongLength) : 0;
            escort=Rescue && OnRoad && !InFlight && !Listening ? Clamp(escort,0,EscortLength) : 0;
        }

        // A different pattern for each seed. Later verses include repeated notes.
        public bool Mirror => Leg==2 || Leg==5;
        public bool Reverse => Leg==3 || Leg==6;
        public int Cue(Valley land,int index) => land.Detail(Leg,index,83)%3;
        public int Note(Valley land,int index)
        {
            int cue=Cue(land,Reverse ? SongLength-1-index : index);
            return Mirror ? 2-cue : cue;
        }

        public Vector3 Heart(Valley land)
        {
            var p=land.Destination(Min(Leg,6));
            return new Vector3(p.x+.5f,p.y+6,p.z+.5f);
        }

        public bool AtHeart(Valley land,Vector3 feet)
        {
            Vector3 offset=feet-Heart(land);
            return offset.x*offset.x+offset.z*offset.z<=36 && offset.y>=-5.2f && offset.y<=7;
        }

        // High gates clear the incidental islands. The small circuits stay clear of
        // the spires and are always below the flight ceiling, even at the Citadel.
        public Vector3 Target(Valley land)
        {
            Vector3 end=Heart(land);
            if (InFlight)
            {
                var a=Leg==0 ? new Vector3(land.MeadowCentre.x+.5f,0,land.MeadowCentre.y+.5f) :
                    (Vector3)land.Destination(Leg-1)+new Vector3(.5f,0,.5f);
                float t=(gates+1f)/(GateCount+1);
                float dx=end.x-a.x,dz=end.z-a.z;
                float length=Max(1,Sqrt(dx*dx+dz*dz));
                float crest=Sin(PI*t);
                float side=crest*((85+Leg*25)*Sin((3+Leg%4)*PI*t)+land.Detail(Leg,gates,78)%83-41);
                if (Rescue) side*=1.6f;
                float h=300+13*Sin((gates+Leg)*2.1f);
                // The old citadel has 20-block towers. Fly above them on departure.
                if (Rescue && Leg==0 && gates<2) h=314;
                float fx=a.x+t*dx-side*dz/length, fz=a.z+t*dz+side*dx/length;
                if (Realms)
                {
                    int here=land.UpperIsland(FloorToInt(fx),FloorToInt(fz),12);
                    if (here>=0) h=Max(h,Min(315,land.Peaks[here].y+57));
                }
                return new Vector3(fx,h,fz);
            }
            if (RainbowFlight)
            {
                if (colours<6) return SkyStory.ParadePoint(land,1,colours)+Vector3.up*3;
                return (Vector3)land.Peaks[6]+new Vector3(.5f,41,.5f);
            }
            if (Guiding || FinalRelay)
            {
                int n=FinalRelay ? relay : escort;
                float angle=(n+1)*(FinalRelay ? 1.18f : 1.42f)*(Leg%2==0?1:-1);
                float radius=FinalRelay ? 95+32*Sin(n*1.7f) : 65+12*Cos(2.1f*n);
                return new Vector3(end.x+Cos(angle)*radius,Realms?315+4*Cos(n*1.65f):298+12*Cos(n*1.65f),end.z+Sin(angle)*radius);
            }
            if (Mission) return story.Waypoint(land,Leg);
            if (Wide && OnRoad && !Listening)
                return (Vector3)Altar(land.Peaks[Leg],Stage(Leg))+new Vector3(.5f,5,.5f);
            return end;
        }

        public bool Fly(Valley land,int breed,bool mounted,bool adult,Vector3 feet)
        {
            if (!FlyingTrial || !mounted || !adult || breed!=Pilot || land.Layout!=layout ||
                (feet-Target(land)).sqrMagnitude>100) return false;
            if (InFlight) gates++;
            else if (Guiding) escort++;
            else if (RainbowFlight) colours++;
            else relay++;
            return true;
        }

        // An incorrect answer leaves already learned notes intact.
        public bool Sing(Valley land,int breed,bool mounted,bool adult,Vector3 feet,int note)
        {
            if (!Listening || breed!=Lead || !mounted || !adult || land.Layout!=layout ||
                !AtHeart(land,feet) || note!=Note(land,echoes)) return false;
            echoes++;
            return true;
        }

        public bool RescueBaby(Valley land,int breed,bool mounted,bool adult,Vector3 feet)
        {
            if (!Rescue || !OnRoad || restored!=127 || InFlight || Listening || Guiding ||
                breed!=10 || !mounted || !adult || land.Layout!=layout || !AtHeart(land,feet)) return false;
            rescues++;
            gates=echoes=escort=0;
            return true;
        }

        public bool opened;
        public int altars,restored;
        static readonly int[] Guides={11,0,2,5,1,7,4,6,12,9,3,8,13,10};
        static readonly (int a,int b)[] Pairs={(14,15),(14,16),(16,17),(17,18),(18,19),(19,20)};
        public static (int a,int b) Cross(int child) => Pairs[child-21];
        public static int Guide(int i,int side) => Guides[2*i+side];
        public bool Lit(int i,int side) => (altars & (1<<(2*i+side)))!=0;
        public bool Alive(int i) => (restored & (1<<i))!=0;
        public bool Accessible(int i) => (uint)i<7 && (i!=6 || (restored&63)==63) &&
            (!Wide || Alive(i) || (i==Leg && OnRoad && !InFlight && !Listening && !Mission));
        public int Count
        {
            get { int total=0; for(int i=0;i<7;i++) if(Alive(i)) total++; return total; }
        }
        public void ResumeIn(Valley land)
        {
            layout=land.Layout;
            bool upgrading=Realms && story?.revision==42;
            Normalize();
            // The survey had an open corridor. Preserve that route if the
            // player has already reached the altars or finished the Peaks.
            if (Realms) land.SetMoon(story.shadow);
            if (upgrading && story.Done(1))
            {
                land.OpenCrystalPass(true,out _,out _);
                land.OpenCrystalPass(false,out _,out _);
            }
        }

        public void Normalize()
        {
            altars&=16383; restored&=127;
            if (!opened) altars=restored=0;
            for(int i=0;i<7;i++)
                if (!Lit(i,0) || !Lit(i,1)) restored &= ~(1<<i);
            if ((restored&63)!=63) { altars&=4095; restored&=63; }
            if (Wide)
            {
                int first=0;
                while (first<7 && Alive(first)) first++;
                restored&=(1<<first)-1;
                altars&=(1<<(2*Min(7,first+1)))-1;
            }
            NormalizeTrip();
            story ??= new SkyStory();
            if (Realms) story.Repair(Count,Stage(Min(6,Count)));
        }

        public int Stage(int i) => Alive(i)?3:!Lit(i,0)?0:!Lit(i,1)?1:2;
        public int Needed(int i) => !opened ? 13 : Stage(i)<2 ? Guide(i,Stage(i)):10;
        public static Vector3Int Altar(Vector3Int p,int stage) =>
            p+new Vector3Int(stage==0?-6:stage==1?6:0,1,0);

        public bool Open(int breed,bool mounted,bool adult,float y)
        {
            if (opened || breed!=13 || !mounted || !adult || y<150) return false;
            return opened=true;
        }

        // Must fly close enough to an actual altar. Wrong powers, repeat presses
        // and attempts to visit the citadel first do not spend a power or an egg.
        public bool Cast(Valley land,int i,int breed,bool adult,Vector3 feet)
        {
            if (land.Layout!=layout || !opened || !adult || !Accessible(i) || Alive(i) || Needed(i)!=breed) return false;
            int stage=Stage(i);
            var p=Altar(land.Peaks[i],stage);
            float x=feet.x-p.x-.5f,z=feet.z-p.z-.5f;
            if (x*x+z*z>25 || feet.y<p.y-2 || feet.y>p.y+12) return false;
            if (stage<2) altars|=1<<(2*i+stage);
            else { restored|=1<<i; gates=echoes=escort=0; }
            return true;
        }

        public bool CanReceiveIris(Progress s)
        {
            if (FinalRelay || RainbowFlight || restored!=127 || !s.dragon.Trained || s.companions.Length<27 || s.companions[26].found) return false;
            for (int j=0;j<13;j++) if (!s.companions[j].Trained) return false;
            return true;
        }
    }
}
