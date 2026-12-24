using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Valcraft
{
    // A created expedition has persistent coordinates and progress.
    [Serializable]
    public sealed class ExpeditionSite
    {
        public const int Kinds=6;
        public int kind;
        public Vector3Int chest;
        public bool discovered, collected;
        public bool Valid => (uint)kind<Kinds && chest.y>0 && chest.y<Valley.Height-2 &&
            Valley.Inside(chest.x,chest.y,chest.z);

        public static ExpeditionSite[] Normalize(ExpeditionSite[] source)
        {
            var sites=new List<ExpeditionSite>(Kinds);
            if (source!=null)
                foreach (var site in source)
                {
                    if (site==null || !site.Valid || sites.Exists(s=>s.kind==site.kind || s.chest==site.chest)) continue;
                    if (site.collected) site.discovered=true;
                    sites.Add(site);
                }
            sites.Sort((a,b)=>a.kind.CompareTo(b.kind));
            return sites.ToArray();
        }

        public bool Discover(Vector3 feet)
        {
            if (discovered || !((feet-((Vector3)chest+Vector3.one*.5f)).sqrMagnitude<=24*24)) return false;
            return discovered=true;
        }

        public bool Claim(Chest opened)
        {
            if (collected || opened==null || opened.expedition!=kind+1 || opened.position!=chest) return false;
            collected=discovered=true;
            return true;
        }
    }

    public sealed partial class Valley
    {
        const int ExpeditionRadius=4;

        // The landmark footprint and its southern approach must not touch reserved procedural landmarks,
        // the five regional caches or the fast-travel clearing. Called ONLY during new world creation.
        bool ExpeditionCandidate(int kind,int x,int z,int floor)
        {
            if (!Inside(x-10,floor,z-12) || !Inside(x+10,floor+9,z+10) ||
                floor<Sea+1 || floor>Height-10) return false;
            for (int a=-10;a<=10;a+=20)
            for (int b=-12;b<=10;b+=22)
                if (Reserved(x+a,z+b) || Region(x+a,z+b)!=kind-1) return false;
            for (int id=0;id<Centers.Length;id++)
            {
                var landing=Landing(id);
                var cache=Centers[id]+(id switch {
                    0=>new Vector2Int(0,40),1=>new Vector2Int(32,32),2=>new Vector2Int(0,32),
                    3=>new Vector2Int(0,14),_=>new Vector2Int(0,28) });
                // Axis-aligned exclusion with the original structures' entrance and landing margins.
                if (Abs(x-landing.x)<=17 && Abs(z-landing.y)<=19 ||
                    Abs(x-cache.x)<=18 && Abs(z-cache.y)<=24) return false;
            }
            return true;
        }

        bool FindExpedition(int kind,HashSet<Vector2Int> occupied,out Vector3Int origin)
        {
            origin=default;
            var center=kind==0?StartCell+new Vector2Int(185,0):Centers[kind-1];
            int range=kind==0?48:kind==5?116:112;
            float best=float.MaxValue;
            // Fixed grid, fixed tie-breaker, no Unity Random or dependency on sector load order.
            for (int a=-range;a<=range;a+=4)
            for (int b=-range;b<=range;b+=4)
            {
                int x=center.x+a,z=center.y+b;
                if (kind!=0 && a*a+b*b>range*range) continue;
                int natural=Relief(x,z), floor=Max(Sea+1,natural);
                if (natural<Sea-2 || !ExpeditionCandidate(kind,x,z,floor)) continue;
                int score=0;
                bool fits=true;
                for (int u=-4;u<=4;u+=4)
                for (int v=-4;v<=4;v+=4)
                {
                    int h=Relief(x+u,z+v);
                    if (Abs(h-floor)>6 || h<Sea-3) fits=false;
                    score+=Abs(h-floor);
                }
                int entrance=Relief(x,z-10);
                if (!fits || Abs(entrance-floor)>4 || entrance<Sea-2) continue;
                float cost=score+Abs(entrance-floor)*3+(Abs(a)+Abs(b))*.025f+Hash(unchecked(x+Seed),z)*.0000000001f;
                if (cost>=best) continue;
                // Full footprint check only for improving candidates. Do not write over any
                // previously generated edits (including treasure entrances and floor blocks).
                for (int u=-4;u<=4 && fits;u++)
                for (int v=-4;v<=4 && fits;v++)
                {
                    int h=Relief(x+u,z+v);
                    if (Ruin(x+u,z+v,out _,out _) || occupied.Contains(new Vector2Int(x+u,z+v)) || Abs(h-floor)>6 || h<Sea-3) fits=false;
                }
                for (int v=-5;v>=-10 && fits;v--)
                for (int u=-1;u<=1 && fits;u++)
                {
                    int level=RoundToInt((entrance-floor)*(-v-4)/6f);
                    if (Ruin(x+u,z+v,out _,out _) || occupied.Contains(new Vector2Int(x+u,z+v)) || Abs(Relief(x+u,z+v)-floor-level)>6) fits=false;
                }
                if (!fits) continue;
                best=cost;
                origin=new Vector3Int(x,floor,z);
            }
            return best<float.MaxValue;
        }

        public ExpeditionSite[] AddExpeditions()
        {
            var result=new List<ExpeditionSite>(ExpeditionSite.Kinds);
            var occupied=new HashSet<Vector2Int>();
            foreach (long key in edits.Keys)
                if (Decode(key,out var cell)) occupied.Add(new Vector2Int(cell.x,cell.z));
            for (int kind=0;kind<ExpeditionSite.Kinds;kind++)
            {
                if (!FindExpedition(kind,occupied,out var p)) continue; // Never force a structure onto unsuitable terrain.
                if (result.Exists(s=>Abs(s.chest.x-p.x)<20 && Abs(s.chest.z-p.z)<24)) continue;
                BuildExpedition(kind,p);
                result.Add(new ExpeditionSite { kind=kind,chest=p+Vector3Int.up });
                for (int x=-4;x<=4;x++)
                for (int z=-10;z<=4;z++) occupied.Add(new Vector2Int(p.x+x,p.z+z));
            }
            return result.ToArray();
        }

        void BuildExpedition(int kind,Vector3Int p)
        {
            Block wall=kind switch { 0=>Block.Shale,1=>Block.Sandstone,2=>Block.Brick,
                3=>Block.Polar,4=>Block.Moss,_=>Block.Cedar };
            Block floor=kind switch { 1=>Block.Sandstone,3=>Block.Frost,5=>Block.Planks,_=>Block.Pavers };
            Block accent=kind switch { 0=>Block.Pavers,1=>Block.Sunstone,2=>Block.Magma,
                3=>Block.Ice,4=>Block.GlowCap,_=>Block.Wool };
            void PutAt(int x,int y,int z,Block block) => Set(p+new Vector3Int(x,y,z),block);
            void Foundation(int x,int z,int level,int clear)
            {
                int a=p.x+x,b=p.z+z,y=p.y+level;
                int ground=Relief(a,b),top=Min(GroundTop(a,b),ground+12);
                for (int j=y+1;j<=Max(top,y+clear);j++)
                    if (Get(a,j,b)!=Block.Air) Set(new Vector3Int(a,j,b),Block.Air);
                for (int j=Min(ground,y);j<=y;j++) Set(new Vector3Int(a,j,b),floor);
            }
            for (int x=-ExpeditionRadius;x<=ExpeditionRadius;x++)
            for (int z=-ExpeditionRadius;z<=ExpeditionRadius;z++) Foundation(x,z,0,8);
            int end=Relief(p.x,p.z-10)-p.y;
            for (int z=-5;z>=-10;z--)
            {
                int level=RoundToInt(end*(-z-4)/6f);
                for (int x=-1;x<=1;x++) Foundation(x,z,level,3);
            }
            // All layouts have a three-wide open entrance and a clear aisle to the chest.
            for (int x=-4;x<=4;x++)
            for (int z=-4;z<=4;z++)
            {
                if (Max(Abs(x),Abs(z))!=4 || z==-4 && Abs(x)<=1) continue;
                bool corner=Abs(x)==4 && Abs(z)==4;
                int height=kind switch {
                    0=>corner?5:1+Hash(x+p.x,z+p.z)%2,
                    1=>4,2=>corner?4:2,3=>4,4=>corner?4:1, _=>z==4?2:1 };
                for (int y=1;y<=height;y++) PutAt(x,y,z,wall);
                if (corner) PutAt(x,height+1,z,Block.Lantern);
            }
            if (kind==1 || kind==3)
            {
                for (int x=-4;x<=4;x++)
                for (int z=-4;z<=4;z++) PutAt(x,5,z,wall);
                for (int x=-3;x<=3;x++)
                for (int z=-3;z<=3;z++)
                    if (kind==1 || Abs(x)==3 || Abs(z)==3) PutAt(x,6,z,accent);
                PutAt(0,4,-4,accent);
            }
            if (kind==0 || kind==4)
            {
                for (int x=-2;x<=2;x++) PutAt(x,5,3,accent);
                for (int y=1;y<5;y++) { PutAt(-2,y,3,wall); PutAt(2,y,3,wall); }
            }
            if (kind==2)
            {
                for (int x=-2;x<=2;x++) PutAt(x,1,3,accent);
                PutAt(-2,2,3,Block.Lantern); PutAt(2,2,3,Block.Lantern);
            }
            if (kind==5)
            {
                for (int y=1;y<=7;y++) PutAt(0,y,3,Block.Cedar);
                for (int x=1;x<=3;x++)
                for (int y=4;y<=7-x/2;y++) PutAt(x,y,3,Block.Wool);
            }
            PutAt(-2,1,-1,Block.Lantern); PutAt(2,1,-1,Block.Lantern);
            PutAt(0,1,0,Block.Chest);
            var chest=ChestAt(p+Vector3Int.up);
            if (chest==null) throw new InvalidOperationException("Expedition chest missing");
            chest.expedition=kind+1;
            var gifts=new[]{Block.Planks,Block.Sandstone,Block.Brick,Block.Polar,Block.GlowCap,Block.CoralStone};
            chest.stock[(int)gifts[kind]]=8;
            chest.stock[(int)Block.Lantern]=3;
            chest.stock[(int)(kind==0?Block.Sunstone:kind==5?Block.Diamond:(Block)((int)Block.Ruby+(kind-1)%4))]=1;
        }
    }
}
