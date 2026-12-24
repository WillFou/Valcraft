using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Valcraft
{
    public sealed partial class Valley
    {
        internal readonly struct Dwelling
        {
            public readonly int x,z,w,d,levels,front;
            public Dwelling(int x,int z,int w,int d,int levels,bool turn)
            {
                this.x=x; this.z=z; this.w=w; this.d=d;
                this.levels=levels; front=turn?1:-1;
            }
        }

        internal sealed partial class TownModel
        {
            internal readonly List<Dwelling> homes=new();
            internal Block Local(int x,int y,int z) => voxels[ColumnAt(x,z)*height+y];
            internal int RoofAt(int x,int z) => tops[ColumnAt(x,z)];
            internal bool Walkable(int x,int z)
            {
                if (town.id==1 && z>80) return false;
                int index=ColumnAt(x,z)*height;
                if (town.Coast && z<town.Quay && voxels[index]==Block.Air) return false;
                return voxels[index]!=Block.Magma && voxels[index+1]==Block.Air && voxels[index+2]==Block.Air;
            }
        }

        // Temporary padded grid. Read the building model without generating or loading
        // all the terrain chunks in a capital. Keep only the finished paths in play.
        internal sealed class Streets
        {
            readonly int stride,center;
            readonly Town t;
            readonly TownModel model;
            readonly bool[] free,reachable,taken;
            readonly int[] queue,prev,visits,step;
            int search;
            int IndexAt(int x,int z)=>center+x*stride+z;
            Vector3Int Point(int i)=>t.Point(i/stride-stride/2,i%stride-stride/2);
            public Streets(Valley land,Town town)
            {
                t=town;
                model=land.Model(t.id);
                int r=t.Radius;
                stride=r*2+3;
                center=stride*stride/2;
                free=new bool[stride*stride]; reachable=new bool[free.Length]; taken=new bool[free.Length];
                queue=new int[free.Length]; prev=new int[free.Length]; visits=new int[free.Length];
                step=new[]{stride,1,-stride,-1};
                for(int x=-r;x<=r;x++)
                for(int z=-r;z<=r;z++) free[IndexAt(x,z)]=model.Walkable(x,z);
                // Old hand-built terrain can cover a doorstep. Recheck just edited columns.
                for(int x=(t.x-r)&~15;x<=t.x+r;x+=Chunk)
                for(int z=(t.z-r)&~15;z<=t.z+r;z+=Chunk)
                {
                    if(!land.modified.TryGetValue(Id(x,z),out var changes)) continue;
                    foreach(var edit in changes)
                    {
                        int y=edit.Key%Height-t.floor;
                        if(y<0 || y>2) continue;
                        int column=edit.Key/Height;
                        int a=(x&~15)+column/Chunk,b=(z&~15)+column%Chunk;
                        if (t.Range(a,b)>r) continue;
                        var p=new Vector3Int(a,t.floor+1,b);
                        free[IndexAt(a-t.x,b-t.z)]=land.Get(p)==Block.Air && land.Get(p+Vector3Int.up)==Block.Air &&
                            land.Get(p+Vector3Int.down)!=Block.Air && land.Get(p+Vector3Int.down)!=Block.Magma;
                    }
                }
                int start=IndexAt(t.Arrival.x-t.x,t.Arrival.z-t.z);
                if (!free[start]) start=IndexAt(0,-5);
                if (!free[start]) start=Array.IndexOf(free,true);
                if (start<0) return;
                int end=1; queue[0]=start; reachable[start]=true;
                for(int j=0;j<end;j++)
                {
                    foreach(int off in step)
                    {
                        int next=queue[j]+off;
                        if (!free[next] || reachable[next]) continue;
                        reachable[next]=true;
                        queue[end++]=next;
                    }
                }
            }

            public bool Access(int x,int z)=>Abs(x)<=t.Radius && Abs(z)<=t.Radius && reachable[IndexAt(x,z)];
            public Vector3Int Spot(int x,int z,bool reserve=false,bool outdoors=false)
            {
                for(int ring=0;ring<=t.Radius*2;ring++)
                for(int a=-ring;a<=ring;a++)
                for(int b=-ring;b<=ring;b++)
                {
                    if (Max(Abs(a),Abs(b))!=ring || !Access(x+a,z+b)) continue;
                    int i=IndexAt(x+a,z+b);
                    if (reserve && taken[i]) continue;
                    if (outdoors && model.RoofAt(x+a,z+b)>0) continue;
                    if (reserve) taken[i]=true;
                    return Point(i);
                }
                return t.Arrival;
            }
            public Vector3Int[] Path(Vector3Int start,Vector3Int goal)
            {
                int first=IndexAt(start.x-t.x,start.z-t.z),last=IndexAt(goal.x-t.x,goal.z-t.z);
                if (first==last || !reachable[first] || !reachable[last]) return new[]{start};
                search++;
                int end=1;
                queue[0]=first; visits[first]=search;
                for (int j=0;j<end && visits[last]!=search;j++)
                {
                    int here=queue[j];
                    foreach(int off in step)
                    {
                        int q=here+off;
                        if (!reachable[q] || visits[q]==search) continue;
                        prev[q]=here; visits[q]=search; queue[end++]=q;
                    }
                }
                if(visits[last]!=search) return new[]{start};
                int count=1;
                for(int i=last;i!=first;i=prev[i]) count++;
                var result=new Vector3Int[count];
                for(int i=last;count>0;i=prev[i]) result[--count]=Point(i);
                return result;
            }
        }
    }
}
