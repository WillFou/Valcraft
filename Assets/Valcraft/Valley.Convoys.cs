using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Valcraft
{
    internal readonly struct WagonPose
    {
        public readonly Vector3 pos;
        public readonly float heading,run;
        public readonly int from,to;
        public WagonPose(Vector3 pos,float heading,float run,int from,int to)
        { this.pos=pos; this.heading=heading; this.run=run; this.from=from;this.to=to; }
    }

    // Distances, legs and timetable are independent of frame rate. Search only
    // for the two closest oncoming teams when the player is within sight.
    internal sealed class CaravanLine
    {
        readonly List<Valley.TradeRoad> legs=new();
        readonly List<int> starts=new();
        public readonly int from,to,length;
        public CaravanLine(Valley.TradeWays roads,int from,int to)
        {
            this.from=from;this.to=to;
            var here=roads.gates[from];
            length=here.distance[to];
            while(here!=roads.gates[to])
            {
                Valley.TradeRoad next=null;
                foreach(var e in here.lanes)
                    if(e.Other(here).distance[to]+e.length==here.distance[to]) {next=e;break;}
                if(next==null) throw new System.InvalidOperationException("Trajet incomplet");
                starts.Add(length-here.distance[to]);
                legs.Add(next);
                here=next.Other(here);
            }
        }
        // A 12-second halt at each market, then a pace of 3.2 blocks per second.
        public float Period=>2*(12+(length-12)/3.2f);
        public float Offset=>from*23.75f;
        public int Count=>Max(1,FloorToInt(Period/186f));
        public float Position(float time,int rank,out bool incoming)
        {
            float t=((time+Offset)%Period+rank*(Period/Count))%Period;
            incoming=t>=Period*.5f;
            if(incoming) t-=Period*.5f;
            float d=6+Max(0,t-12)*3.2f;
            return incoming?length-d:d;
        }
        public WagonPose At(Valley land,float d,bool incoming)
        {
            int k=starts.BinarySearch(FloorToInt(d));
            if(k<0) k=~k-1;
            var e=legs[k];
            int dir=e.Towards(to);
            float at=dir>0?d-starts[k]:e.length-(d-starts[k]);
            int a=FloorToInt(at);
            float y=Lerp(e.Level(land,a),e.Level(land,a+1),at-a)+1.015f;
            var p=new Vector3(e.a.x+.5f+at*e.dx,y,e.a.z+.5f+at*e.dz);
            float angle=Atan2(e.dx,e.dz)*180/PI+((dir>0)==incoming?180:0);
            return new WagonPose(p,angle,incoming?-d:d,incoming?to:from,incoming?from:to);
        }
        public void Nearby(Valley land,float time,Vector3 player,List<WagonPose> result)
        {
            // Search short distance windows on legs near the player. This avoids
            // allocating actors or sampling remote elevations on the rest of the line.
            float half=Period*.5f,stride=Period/Count,phase=(time+Offset)%Period;
            for(int i=0;i<legs.Count;i++)
            {
                var e=legs[i];
                int x=FloorToInt(player.x),z=FloorToInt(player.z),at=e.Along(x,z);
                if(Abs(e.Side(x,z))>72 || at< -72 || at>e.length+72) continue;
                float mid=starts[i]+(e.Towards(to)>0?at:e.length-at);
                for(int way=0;way<2;way++)
                {
                    float t=(way==0?mid-6:length-mid-6)/3.2f+12+way*half;
                    int rank=(RoundToInt((t-phase)/stride)%Count+Count)%Count;
                    float dist=Position(time,rank,out bool reverse);
                    if(reverse!=(way!=0)) continue;
                    if(dist<starts[i] || dist>=starts[i]+e.length || Abs(dist-mid)>72) continue;
                    var pose=At(land,dist,way!=0);
                    if((pose.pos-player).sqrMagnitude>72*72) continue;
                    if(!land.CanRoll(pose)) continue;
                    result.Add(pose);
                }
            }
        }
    }

    public sealed partial class Valley
    {
        internal bool CanRoll(WagonPose pose)
        {
            int x=FloorToInt(pose.pos.x),z=FloorToInt(pose.pos.z);
            if(!RoadSurface(x,z,out var lane,out int at,out _)) return false;
            var ground=new Vector3Int(x,lane.Level(this,at),z);
            var block=Get(ground);
            return (block==Block.Pavers || block==Block.Parquet || block==Block.Brick) &&
                Passage(ground+Vector3Int.up) && Passage(ground+Vector3Int.up+Vector3Int.up);
        }
    }

    // Geometry used both by Unity and by the offline travel preview.
    internal sealed class TradeWagon
    {
        public readonly List<TownBox> boxes=new();
        public readonly Vector3[] pivots={new(0,0,0),new(0,.39f,-1.03f),new(0,.39f,.08f),
            new(-.22f,.79f,1.33f),new(.22f,.79f,1.33f),new(-.22f,.79f,2.1f),new(.22f,.79f,2.1f)};
        static readonly int[] tops={0xb73951,0xe68c45,0x218fa2};
        void B(int j,int color,float x,float y,float z,float w,float h,float d,bool glow=false)
        { boxes.Add(new TownBox(j,color,new Vector3(x,y,z)-pivots[j],new Vector3(w,h,d),glow)); }
        public TradeWagon(int seat)
        {
            int roof=tops[seat];
            const int wood=0x77412e,iron=0x31304a,gold=0xffc33c,cream=0xffedc3;
            B(0,wood,0,.62f,-.44f,1.52f,.25f,2.42f);
            B(0,0xc58640,0,.91f,-.61f,1.58f,.39f,2);
            for(int i=0;i<7;i++)
            {
                float z=-1.52f+i*.259f;
                int color=i%2==0?roof:cream;
                B(0,color,0,2.31f,z,1.25f,.31f,.261f);
                for(int s=-1;s<=1;s+=2) B(0,color,s*.728f,2.12f,z,.29f,.42f,.261f);
            }
            for(int s=-1;s<=1;s+=2)
            {
                for(int j=1;j<=2;j++)
                {
                    float z=pivots[j].z;
                    for(int i=-1;i<=1;i++)
                    {
                        B(j,wood,s*.88f,.39f+i*.291f,z,.16f,.14f,.563f);
                        B(j,wood,s*.88f,.39f,z+i*.291f,.16f,.56f,.14f);
                    }
                    B(j,gold,s*.97f,.39f,z,.08f,.18f,.18f);
                    B(0,wood,s*.68f,1.52f,j==1?-1.48f:0,.14f,.98f,.15f);
                }
                B(0,0xffdb76,s*.65f,1.67f,.18f,.19f,.268f,.172f,true);
                B(0,wood,s*.423f,.76f,1.22f,.09f,.122f,1.68f);
                B(0,gold,s*.8f,.945f,-.52f,.045f,.105f,1.63f);
            }
            B(0,roof,0,1.21f,.31f,.60f,.62f,.437f);
            B(0,0xffb378,0,1.74f,.34f,.568f,.51f,.506f);
            B(0,0xfbc45d,0,2.013f,.34f,.86f,.08f,.76f);
            B(0,roof,0,2.112f,.34f,.51f,.148f,.482f);
            B(0,0xaa6539,0,1.035f,1.718f,.676f,.66f,1.33f);
            B(0,0x874731,0,1.399f,2.191f,.535f,.9f,.518f);
            B(0,0xac6840,0,1.697f,2.40f,.532f,.484f,.74f);
            B(0,0xebbf93,0,1.588f,2.827f,.501f,.277f,.308f);
            B(0,iron,0,1.63f,1.927f,.434f,.685f,.126f);
            B(0,0x472334,0,.82f,1.021f,.216f,.765f,.19f);
            for(int s=-1;s<=1;s+=2)
            {
                B(0,iron,s*.119f,1.744f,.60f,.071f,.086f,.021f);
                B(0,iron,s*.271f,1.757f,2.57f,.016f,.117f,.116f);
                B(0,wood,s*.19f,1.984f,2.30f,.13f,.238f,.15f);
                B(0,roof,s*.336f,1.173f,1.69f,.038f,.385f,.586f);
            }
            for(int i=3;i<7;i++)
            {
                var p=pivots[i];
                B(i,0x89462e,p.x,.481f,p.z,.191f,.708f,.193f);
                B(i,iron,p.x,.108f,p.z+.022f,.205f,.203f,.243f);
            }
        }
        public float Pitch(int joint,float run)=>joint==0?0:joint<=2?run*148:
            (joint==3 || joint==6?1:-1)*Sin(run*4.4f)*27;
    }
}
