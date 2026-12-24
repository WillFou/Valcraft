using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Valcraft
{
    public sealed partial class Valley
    {
        internal sealed class Crossroad
        {
            public readonly int x,z;
            public readonly int[] distance=new int[TownCount];
            public readonly List<TradeRoad> lanes=new();
            public Crossroad(int x,int z) {this.x=x;this.z=z; Array.Fill(distance,-1);}
        }

        // Levels are sampled once per road, without requesting voxel pages.
        internal sealed class TradeRoad
        {
            public readonly Crossroad a,b;
            public readonly int length,dx,dz;
            public readonly bool eastWest;
            public readonly int index;
            public int origin,stop;
            int[] heights;
            public TradeRoad(Crossroad a,Crossroad b,int index)
            {
                this.a=a;this.b=b;this.index=index;
                eastWest=a.z==b.z;
                length=Abs(b.x-a.x)+Abs(b.z-a.z);
                dx=(b.x-a.x)/length; dz=(b.z-a.z)/length;
                a.lanes.Add(this);b.lanes.Add(this);
            }
            public int Along(int x,int z)=>(x-a.x)*dx+(z-a.z)*dz;
            public int Side(int x,int z)=>(x-a.x)*dz-(z-a.z)*dx;
            public int X(int d,int side=0)=>a.x+d*dx+side*dz;
            public int Z(int d,int side=0)=>a.z+d*dz-side*dx;
            public Crossroad Other(Crossroad node)=>a==node?b:a;
            public int Towards(int target)=>a.distance[target]<b.distance[target]?-1:1;
            public int Miles(int at,int target)=>Min(at+a.distance[target],length-at+b.distance[target]);
            public int Level(Valley land,int pos)
            {
                if(heights==null)
                {
                    // A knot every 48–95 metres, with a landing at each junction.
                    // Even the largest allowed difference fits into a single step per block.
                    int count=Max(1,length/48);
                    heights=new int[length+1];
                    int last=0,start=0;
                    for(int j=0;j<=count;j++)
                    {
                        int d=j*length/count, x=X(d),z=Z(d);
                        int city=land.TownAt(x,z);
                        bool approach=city>=0 && z==land.Towns[city].z && Abs(x-land.Towns[city].x)<=112;
                        int y=approach?land.Towns[city].floor:Clamp(land.Relief(x,z),19,58);
                        if(j>0)
                        {
                            for(int k=last;k<=d;k++)
                                heights[k]=RoundToInt(Lerp(start,y,(k-last-3f)/(d-last-6)));
                        }
                        start=y;last=d;
                    }
                }
                return heights[Clamp(pos,0,length)];
            }
            public Vector3Int Cell(Valley land,int pos,int side=0)
                =>new Vector3Int(X(pos,side),Level(land,pos),Z(pos,side));
            public bool Board(int d)=>d>=5 && d<=length-5 && (d==6 || (d-6)%128==0 || d==length-6 && (d-6)%128>14);
        }

        internal sealed class TradeWays
        {
            public readonly List<TradeRoad> lanes=new();
            public readonly Crossroad[] gates=new Crossroad[TownCount];
            readonly Dictionary<long,Crossroad> nodes=new();
            readonly Dictionary<long,List<TradeRoad>> sectors=new();
            readonly HashSet<long> nearby=new();
            public bool WithinSight(int x,int z)=>nearby.Contains(Key(x>>6,z>>6));
            static long Key(int x,int z)=>((long)x<<32)|(uint)z;
            Crossroad Junction(int x,int z)
            {
                long key=Key(x,z);
                if(!nodes.TryGetValue(key,out var node)) nodes[key]=node=new Crossroad(x,z);
                return node;
            }
            void Link(Crossroad from,Crossroad to)
            {
                foreach(var e in from.lanes) if(e.Other(from)==to) return;
                var road=new TradeRoad(from,to,lanes.Count);
                lanes.Add(road);
                for(int x=(Min(from.x,to.x)-72)>>6;x<=(Max(from.x,to.x)+72)>>6;x++)
                for(int z=(Min(from.z,to.z)-72)>>6;z<=(Max(from.z,to.z)+72)>>6;z++)
                    nearby.Add(Key(x,z));
                for(int x=(Min(from.x,to.x)-6)>>6;x<=(Max(from.x,to.x)+6)>>6;x++)
                for(int z=(Min(from.z,to.z)-6)>>6;z<=(Max(from.z,to.z)+6)>>6;z++)
                {
                    long key=Key(x,z);
                    if(!sectors.TryGetValue(key,out var list)) sectors[key]=list=new List<TradeRoad>();
                    list.Add(road);
                }
            }
            // Corridors run 112 blocks inside tile boundaries. The nearest frontier
            // structure is at least 144 in, and even a capital ends at 96.
            static int Grid(int x,int z)=>((x+64)<<7)+(z+64);
            static int GridX(int key)=>((key>>7)-64)*512+112;
            static int GridZ(int key)=>((key&127)-64)*512+112;
            Crossroad Node(int key)=>Junction(GridX(key),GridZ(key));
            void Join(int key,int next)
            {
                var a=Node(key);var b=Node(next);
                if(a.z==b.z) Link(a,b);
                else
                {
                    var elbow=Junction(a.x,Max(a.z,b.z)-112);
                    Link(a,elbow);Link(elbow,b);
                }
            }
            static bool Free(int key)
            {
                int x=GridX(key),z=GridZ(key);
                return (x<OldMin-16 || x>OldLimit+16 || z<OldMin-16 || z>OldLimit+16) &&
                    x>=MinCoord+8 && z>=MinCoord+8 && x<Limit-8 && z<Limit-8;
            }

            public TradeWays(Town[] towns)
            {
                var stops=new Dictionary<int,int>();
                foreach(var t in towns)
                {
                    int key=Grid(t.x>>9,t.z>>9);
                    stops.Add(key,t.id);
                    var elbow=Junction(t.x+112,t.z);
                    gates[t.id]=Junction(t.x+t.Radius+1,t.z);
                    Link(gates[t.id],elbow);Link(elbow,Node(key));
                }
                // Multi-source BFS joins the nearest unserved market to the existing tree.
                var tree=new List<int>{Grid(towns[0].x>>9,towns[0].z>>9)};
                stops.Remove(tree[0]);
                var step=new[]{128,1,-128,-1};
                var parent=new int[128*128];
                var queue=new int[parent.Length];
                while(stops.Count>0)
                {
                    Array.Fill(parent,-1);
                    int n=0,found=-1;
                    foreach(int h in tree) {queue[n++]=h;parent[h]=h;}
                    for(int k=0;k<n && found<0;k++)
                    {
                        int here=queue[k];
                        foreach(int delta in step)
                        {
                            int next=here+delta;
                            if((uint)next>=parent.Length || parent[next]!=-1 || !Free(next) ||
                                Abs(GridZ(next)-GridZ(here))>512) continue;
                            parent[next]=here; queue[n++]=next;
                            if(stops.ContainsKey(next)) {found=next;break;}
                        }
                    }
                    if(found<0) throw new InvalidOperationException("Route commerciale inaccessible");
                    stops.Remove(found);
                    for(int k=found;k!=parent[k];k=parent[k])
                    {tree.Add(k); Join(k,parent[k]);}
                }
                // A market approached only from the south is already served at
                // its elbow. Trim the unused northern stub before computing signs.
                bool removed;
                do
                {
                    removed=false;
                    foreach(var node in nodes.Values)
                    {
                        if(node.lanes.Count!=1 || Array.IndexOf(gates,node)>=0) continue;
                        var edge=node.lanes[0];
                        edge.Other(node).lanes.Remove(edge);
                        node.lanes.Clear(); lanes.Remove(edge);
                        foreach(var cells in sectors.Values) cells.Remove(edge);
                        removed=true;
                    }
                } while(removed);
                var work=new Queue<Crossroad>();
                for(int id=0;id<TownCount;id++)
                {
                    gates[id].distance[id]=0;
                    work.Enqueue(gates[id]);
                    while(work.Count>0)
                    {
                        var junction=work.Dequeue();
                        foreach(var lane in junction.lanes)
                        {
                            var other=lane.Other(junction);
                            int d=junction.distance[id]+lane.length;
                            if(other.distance[id]>=0 && other.distance[id]<=d) continue;
                            other.distance[id]=d;
                            work.Enqueue(other);
                        }
                    }
                }
                foreach(var lane in lanes)
                {
                    int first=int.MaxValue,last=int.MaxValue;
                    for(int j=0;j<TownCount;j++)
                    {
                        if(lane.Towards(j)<0 && lane.a.distance[j]<first)
                        {first=lane.a.distance[j];lane.origin=j;}
                        if(lane.Towards(j)>0 && lane.b.distance[j]<last)
                        {last=lane.b.distance[j];lane.stop=j;}
                    }
                }
            }
            public TradeRoad Find(int x,int z,int width,out int offset,out int side)
            {
                offset=side=0;
                if(!sectors.TryGetValue(Key(x>>6,z>>6),out var bucket)) return null;
                TradeRoad best=null;
                int score=width+1;
                foreach(var route in bucket)
                {
                    int u=route.Along(x,z),v=route.Side(x,z);
                    int d=Max(Abs(v),Max(-u,u-route.length));
                    if(d>=score) continue;
                    score=d; best=route; offset=Clamp(u,0,route.length);side=v;
                }
                return best;
            }
        }

        TradeWays ways;
        internal TradeWays Roads=>settlementsEnabled ? ways??=new TradeWays(Towns) : null;
        static bool RoadZone(int x,int z,int width)
        {
            int u=x&511,v=z&511;
            return Abs(u-112)<=width || Abs(v-112)<=width ||
                (u>=21 && u<=112+width && (v<=width || v>=512-width));
        }
        internal TradeRoad StreetAt(int x,int z,int width,out int d,out int side)
        {
            d=side=0;
            if(!settlementsEnabled || !RoadZone(x,z,width) || OriginalLand(x,z)) return null;
            return Roads.Find(x,z,width,out d,out side);
        }
        // Keep any previously modified surface column. The upper floating layer
        // does not prevent a road from passing below it.
        readonly HashSet<long> savedFootprints=new();
        static long RoadKey(int x,int z)=>((long)x<<32)|(uint)z;
        void RememberConstruction(Vector3Int p)
        {
            if(p.y<=0 || p.y>=Layer || !RoadZone(p.x,p.z,2)) return;
            var lane=StreetAt(p.x,p.z,2,out int d,out _);
            if(lane==null || p.y<lane.Level(this,d)-3 || p.y>lane.Level(this,d)+6) return;
            savedFootprints.Add(RoadKey(p.x,p.z));
        }
        internal bool RoadProtected(Vector3Int p)
        {
            if(!settlementsEnabled || p.y<14 || p.y>64 || !RoadZone(p.x,p.z,2)) return false;
            var lane=StreetAt(p.x,p.z,2,out int d,out _);
            if(lane==null || NearTown(p.x,p.z,1) || savedFootprints.Contains(RoadKey(p.x,p.z))) return false;
            int k=p.y-lane.Level(this,d);
            return k>=-3 && k<=6;
        }
        internal bool RoadSurface(int x,int z,out TradeRoad road,out int at,out int side)
        {
            road=StreetAt(x,z,2,out at,out side);
            return road!=null && !NearTown(x,z,0) && !savedFootprints.Contains(RoadKey(x,z));
        }
        void StampWay(int x,int z,int ground,Block[] blocks,int start)
        {
            if(!RoadSurface(x,z,out var lane,out int at,out int side)) return;
            int h=lane.Level(this,at);
            bool water=ground<Sea-1, rim=Abs(side)==2 && at>3 && at<lane.length-3;
            // Keep the sea floor, natural caverns and all high islands. Only cut
            // through the near side of a hill. Taller crossings become tunnels.
            if(!water && h>ground)
                for(int i=ground;i<h;i++) blocks[start+i]=rim?Block.Shale:Block.Soil;
            if(water && (at%9==0 && rim || at<=1 || at>=lane.length-1))
                for(int i=ground;i<h;i++) blocks[start+i]=Block.Cedar;
            blocks[start+h]=water?Block.Parquet:rim?Block.Brick:Block.Pavers;
            for(int j=1;j<=6;j++) blocks[start+h+j]=Block.Air;
            if(!rim) return;
            if(water) blocks[start+h+1]=Block.Fence;
            if(lane.Board(at) && side==2)
            {
                blocks[start+h+1]=Block.Cedar;blocks[start+h+2]=Block.Planks;
                blocks[start+h+3]=Block.Lantern;
            }
            else if(at%24==0)
            {
                blocks[start+h+1]=Block.Cedar;
                blocks[start+h+2]=Block.Lantern;
            }
        }
    }
}
