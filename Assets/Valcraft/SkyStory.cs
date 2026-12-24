using System;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Valcraft
{
    public enum VisitKind { Beacon, Spring, Water, Nectar, Butterfly, Escort, Trust, Camp, Frost, Tiles, Shatter, Mirror, Heat, Gear, Vane, Rays, Airway, Cart, Convoy, Chart, Phase, VeilMaze, Whale, Choir, Parade }
    public sealed class SkyVisit
    {
        public readonly int breed,x,y,z,number;
        public readonly string title,action,clue,solution;
        public readonly VisitKind kind;
        public SkyVisit(int breed,int x,int z,string title,string action,string clue,string solution,
            int y=0,VisitKind kind=VisitKind.Beacon,int number=0)
        {
            this.breed=breed; this.x=x; this.y=y; this.z=z;
            this.title=title; this.action=action; this.clue=clue; this.solution=solution;
            this.kind=kind; this.number=number;
        }
        public Vector3 Position(Valley land,int i) => (Vector3)land.Peaks[i]+new Vector3(x+.5f,y+2,z+.5f);
        public bool Near(Valley land,int i,Vector3 feet)
        {
            var d=feet-Position(land,i);
            return d.x*d.x+d.z*d.z<=36 && d.y>=-1.3f && d.y<=6;
        }
    }

    [Serializable]
    public sealed partial class SkyStory
    {
        public int step,completed,help,revision;
        public static SkyVisit[] Route(int i) => i==0?Garden:i==1?Glacier:i==2?Forge:i==3?Storm:i==4?Mists:i==5?Moon:Citadel;
        public bool Done(int i) => (completed&(1<<i))!=0;
        public SkyVisit Current(int i) => Route(i)[Clamp(step,0,Route(i).Length-1)];
        public Vector3 Goal(Valley land,int i) => Current(i).Position(land,i);
        public void Repair(int count,int altar)
        {
            // Preserve a restored island or an altar already started in 0.42.
            // An unfinished survey opens the full narrative at its first objective.
            if (revision==42 && count<2 && altar==0)
            {
                completed&=(1<<count)-1;
                step=0;
                ClearDevice();
            }
            // The first three landmarks keep the old coordinates. Completed surveys
            // and lit altars are never replayed, even if a chapter gains new scenes.
            if (revision<45 && count>=2 && count<=3 && !Done(count) && altar==0)
            {
                step=Clamp(step,0,2);
                ClearDevice();
            }
            if (revision<46 && (count==4 || count==5) && !Done(count) && altar==0)
            {
                step=Clamp(step,0,2);
                shadow=false;
                ClearDevice();
            }
            if (revision<47 && count==6 && !Done(count) && altar==0)
            {
                step=Clamp(step,0,2);
                ClearDevice();
            }
            help=Clamp(help,0,3);
            int past=(1<<count)-1;
            completed=past | (count<7 && (Done(count) || altar!=0)?1<<count:0);
            step=count>=7 || Done(count) ? 0 : Clamp(step,0,Route(count).Length-1);
            revision=Valley.GenerationVersion;
            RepairDevice(count);
        }
        public bool Ready(Valley land,SkyQuest q,int breed,bool adult,bool mounted,Vector3 feet)
        {
            if (land.Layout!=SkyLayout.Realms || q.story!=this || !q.Mission || !mounted || !adult) return false;
            var target=Current(q.Leg);
            return InPhase(target) && target.breed==breed && target.Near(land,q.Leg,feet);
        }
        public bool Visit(Valley land,SkyQuest q,int breed,bool adult,bool mounted,Vector3 feet)
        {
            if (!Ready(land,q,breed,adult,mounted,feet)) return false;
            int i=q.Leg;
            if (!Solved(Current(i))) return false;
            ClearDevice();
            if (++step>=Route(i).Length) { completed|=1<<i; step=0; }
            return true;
        }
    }
}
