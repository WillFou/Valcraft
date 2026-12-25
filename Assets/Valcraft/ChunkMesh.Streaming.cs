using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using static UnityEngine.Mathf;
using static Valcraft.Valley;

namespace Valcraft
{
    public sealed partial class ChunkMesh
    {
        // Radii in 16-block sectors. Distance and preload are independent, with
        // a hard cap at the selected horizon. The smallest view needs no LOD.
        internal static int RadiusFor(int quality,int view,int profile)
        {
            int auto=quality>=3?32:quality==2?18:quality==1?12:8;
            int requested=profile==1?(quality==3?14:8):profile==2?32:auto;
            return Clamp(requested,8,Min(32,Max(8,view/Chunk)));
        }

        // A lane only sees its own replica. Three adjacent sectors amortize one
        // dispatch and reuse the neighbour columns needed by lighting and trees.
        sealed class Lane
        {
            readonly StreamSeed seed;
            Valley land;
            internal readonly Vector2Int[] keys=new Vector2Int[3];
            internal readonly TerrainGeometry[] data={new(),new(),new()};
            internal int count,read;
            internal Task job;
            internal Lane(StreamSeed source) { seed=source; }
            internal void Submit() { read=0;job=Task.Run(Run); }
            void Run()
            {
                land??=seed.Open();
                for(int i=0;i<count;i++) data[i].Build(land,keys[i]);
            }
        }

        StreamSeed planSeed;
        Lane[] lanes;
        bool synchronous,dirtyPlan;
        readonly HashSet<Vector2Int> running=new();
        Vector2Int lead;
        Vector3 anchor;
        bool anchored;
        int plannedRadius,plannedView;
        internal float LandingProgress
        {
            get
            {
                int r=Min(radius,10),ready=0,total=0;
                for(int x=-r;x<=r;x++)
                for(int z=-r;z<=r;z++)
                {
                    var p=center+new Vector2Int(x,z);
                    if(!Inside(p.x*Chunk,0,p.y*Chunk)) continue;
                    total++;
                    if(active.ContainsKey(p) && !transitions.ContainsKey(p)) ready++;
                }
                return total==0?1:ready/(float)total;
            }
        }
        internal int InFlight=>running.Count;
        internal int MaximumSectors=>radius==8 && horizon.Distance==128?289:(2*radius+19)*(2*radius+19);
        internal int CompletedInBackground {get; private set;}
        internal Vector2Int Ahead=>lead;
        static Vector2Int At(Vector3 p)=>new(FloorToInt(p.x)>>4,FloorToInt(p.z)>>4);
        static int Range(Vector2Int p)=>Max(Abs(p.x),Abs(p.y));

        void ResetWork()
        {
            // Abandoned jobs own only managed data, never scene objects. They
            // finish their current short batch and have no completion callback.
            lanes=null;
            planSeed=null;
            running.Clear();
            pending.Clear();
            dirtyPlan=true;
            lead=default;
            anchored=false;
            plannedRadius=plannedView=0;
            CompletedInBackground=0;
            ClearTransitions();
        }

        void PrepareLanes()
        {
            if(lanes!=null || synchronous) return;
            planSeed=new StreamSeed(world);
            int available=Max(1,SystemInfo.processorCount/3);
            int count=Min(radius>=18?4:radius>=12?2:1,available);
            lanes=new Lane[count];
            for(int i=0;i<count;i++) lanes[i]=new Lane(planSeed);
        }

        Vector2Int Predict(Vector3 p)
        {
            int extent=Min(radius>=24?6:radius>=16?4:2,horizon.Distance/Chunk-radius);
            if(!anchored || extent<=0)
            {
                anchored=true;anchor=p;return default;
            }
            float x=p.x-anchor.x,z=p.z-anchor.z;
            float length=Sqrt(x*x+z*z);
            if(length<6) return lead;
            anchor=p;
            // Do not mistake a portal, respawn or map journey for flight.
            if(length>48) return default;
            return new Vector2Int(RoundToInt(extent*x/length),RoundToInt(extent*z/length));
        }

        bool Wanted(Vector2Int key,int extra=0)
        {
            Vector2Int d=key-center;
            return Range(d)<=radius+extra || Range(d-lead)<=radius+extra;
        }

        void Plan(Vector2Int next,Vector2Int ahead,bool fill)
        {
            bool jump=plannedRadius==0 || Range(next-center)>radius ||
                plannedView!=horizon.Distance || plannedRadius!=radius;
            center=next;lead=ahead;
            plannedRadius=radius;plannedView=horizon.Distance;
            dirtyPlan=false;
            release.Clear();
            int keep=fill || jump || radius==8?0:1;
            foreach(var key in active.Keys)
            {
                if(Wanted(key,keep)) Resume(key);
                else if(fill || jump || !Retire(key)) release.Add(key);
            }
            foreach(var key in release) Remove(key);
            pending.Clear();
            // Priority is distance to the predicted flight path, with a fully
            // symmetric safety square under the player. Walk each row once.
            int reach=radius+Range(ahead);
            for(int r=0;r<=reach;r++) priority[r].Clear();
            for(int z=-reach;z<=reach;z++)
            for(int x=-reach;x<=reach;x++)
            {
                var key=center+new Vector2Int(x,z);
                if(!Wanted(key) || !Inside(key.x*Chunk,0,key.y*Chunk) || active.ContainsKey(key)) continue;
                int distance=Max(Abs(x),Abs(z));
                if(distance<=2)
                {
                    Install(key,null,false);
                    continue;
                }
                if(running.Contains(key)) continue;
                int cost=Max(distance/2,Min(distance,Range(key-center-ahead)));
                priority[cost].Add(key);
            }
            for(int r=0;r<=reach;r++) foreach(var key in priority[r]) pending.Enqueue(key);
        }

        static List<Vector2Int>[] Buckets()
        {
            var result=new List<Vector2Int>[40];
            for(int i=0;i<result.Length;i++) result[i]=new List<Vector2Int>();
            return result;
        }
        readonly List<Vector2Int>[] priority=Buckets();

        void Pump(double until)
        {
            PrepareLanes();
            int uploads=0;
            if(lanes!=null)
            {
                foreach(var lane in lanes)
                {
                    if(lane.job!=null)
                    {
                        if(!lane.job.IsCompleted) continue;
                        if(lane.job.IsFaulted || lane.job.IsCanceled)
                        {
                            Debug.LogWarning("Préchargement sur le fil principal. "+lane.job.Exception?.GetBaseException().Message);
                            synchronous=true;running.Clear();lanes=null;dirtyPlan=true;
                            return;
                        }
                        while(lane.read<lane.count)
                        {
                            if(uploads>0 && Time.realtimeSinceStartupAsDouble>=until) return;
                            int i=lane.read++;
                            var key=lane.keys[i];
                            running.Remove(key);
                            if(active.ContainsKey(key) || !Wanted(key)) continue;
                            // Edits can land while a batch is running, including
                            // across a seam. Only publish untouched neighbourhoods.
                            bool clean=world.Untouched(key.x,key.y);
                            Install(key,clean?lane.data[i]:null,true);
                            uploads++;
                            if(clean) CompletedInBackground++;
                        }
                        lane.job=null;lane.count=0;
                    }
                    while(pending.Count>0 && lane.count<lane.keys.Length)
                    {
                        var key=pending.Peek();
                        if(!world.Untouched(key.x,key.y))
                        {
                            if(uploads>0 && Time.realtimeSinceStartupAsDouble>=until) break;
                            pending.Dequeue();
                            Install(key,null,true);
                            uploads++;
                            continue;
                        }
                        lane.keys[lane.count++]=pending.Dequeue();
                        running.Add(key);
                    }
                    if(lane.count>0) lane.Submit();
                }
            }
            else while(pending.Count>0 && (uploads++==0 || Time.realtimeSinceStartupAsDouble<until))
                Install(pending.Dequeue(),null,true);
        }

        void StreamCore(Vector3 focus,bool fill)
        {
            var next=At(focus);
            var ahead=Predict(focus);
            if((planSeed!=null && !planSeed.Matches(world)) || plannedRadius!=radius || (fill && lanes!=null))
            {
                lanes=null;running.Clear();planSeed=null;dirtyPlan=true;
            }
            if(fill || dirtyPlan || next!=center || ahead!=lead || plannedView!=horizon.Distance)
                Plan(next,ahead,fill);
            if(fill)
            {
                while(pending.Count>0) Install(pending.Dequeue(),null,false);
            }
            else if(pending.Count!=0 || running.Count!=0)
                Pump(Time.realtimeSinceStartupAsDouble+.0027);
            AdvanceTransitions(fill);
            Trim(pool,96);Trim(waterPool,48);
        }
    }
}
