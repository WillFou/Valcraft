using UnityEngine;
using static UnityEngine.Mathf;

namespace Valcraft
{
    public sealed partial class Valley
    {
        public Vector2Int Bay { get; private set; }
        public Vector3Int Pier => new Vector3Int(Bay.x-74,18,Bay.y);
        public readonly Vector3Int[] Wrecks=new Vector3Int[3];

        void PlanOcean()
        {
            // Search the outer ring for the widest gap between existing biome landmarks.
            int best=-1;
            for (int i=0;i<48;i++)
            {
                float a=(i+Detail(0,0,96)%48)*PI/24;
                var p=new Vector2Int(96+RoundToInt(715*Cos(a)),96+RoundToInt(715*Sin(a)));
                int score=int.MaxValue;
                foreach (var center in Centers) score=Min(score,(p-center).sqrMagnitude);
                if (score>best) { Bay=p; best=score; }
            }
            float offset=Detail(0,0,97)%628*.01f;
            for (int i=0;i<3;i++)
            {
                float a=offset+i*2*PI/3;
                int radius=36+Detail(i,0,98)%17;
                Wrecks[i]=new Vector3Int(Bay.x+RoundToInt(Cos(a)*radius),9,Bay.y+RoundToInt(Sin(a)*radius));
            }
        }

        bool OceanZone(int x,int z) => Abs(x-Bay.x)<=117 && Abs(z-Bay.y)<=117;
        // A wide, irregular inlet runs to the outer coast. Its axis follows the
        // seed-selected gap, away from the five quest regions and starting valley.
        float OceanHeight(int x,int z,float normal,ref Landscape water)
        {
            int a=x-Bay.x,b=z-Bay.y;
            float dx=(Bay.x-96)/715f,dz=(Bay.y-96)/715f;
            float outwards=a*dx+b*dz;
            float cross=b*dx-a*dz;
            if (outwards< -230 || Abs(cross)>300) return normal;
            float noise=N(x,z,.009f,77);
            float curve=cross+45*Sin(.014f*outwards+phase)*Ease(outwards/175);
            float tip=Min(0,outwards)*1.25f;
            float edge=Sqrt(tip*tip+curve*curve)-169+76*noise+22*N(x,z,.025f,76);
            foreach (var c in Centers) edge=Max(edge,214-Distance(x,z,c));
            if (edge>32) return normal;
            float bottom=6+N(x,z,.071f,78)*5;
            float beach=Lerp(bottom,20,Ease((edge+19)/26));
            float h=Lerp(beach,normal,Ease((edge-4)/28));
            if (OceanZone(x,z))
            {
                // Western spit protects the dock, without closing the harbour in a ring.
                float radius=Sqrt(a*a+b*b);
                float point=Max(Max(a+92,-a-104),Abs(b)-14+noise*14);
                h=Lerp(h,21,1-Ease((point+5)/13));
                h=Lerp(bottom,h,Ease((radius-76)/15));
                if (a<=-66 && a>=-95 && Abs(b)<=4)
                    h=a<=-88?17:a<=-83?14:7;
                foreach (var wreck in Wrecks) if (Radius(x,z,wreck)<=10) h=6;
            }
            if (h<15.5f) water=Landscape.Sea;
            return h;
        }

        void StampOcean(int x,int z,int h,Block[] data,int start)
        {
            if (!OceanZone(x,z)) return;
            int dx=x-Bay.x,dz=z-Bay.y;
            if (dx>=-90 && dx<=-72 && Abs(dz)<=2)
            {
                data[start+17]=Block.Planks;
                if (Abs(dz)==2 && dx%4==0)
                {
                    for (int y=h+1;y<=18;y++) data[start+y]=Block.Cedar;
                    data[start+19]=Block.Lantern;
                }
                return;
            }
            for (int k=0;k<Wrecks.Length;k++)
            {
                var wreck=Wrecks[k];
                int u=x-wreck.x,v=z-wreck.z;
                int a=k==1?v:u,b=k==1?u:v;
                if (Abs(a)>10 || Abs(b)>10) continue;
                data[start+6]=Block.Sand;
                int width=Abs(a)>=7?1:Abs(a)>=5?2:3;
                if (Abs(a)<=8 && Abs(b)<=width)
                {
                    data[start+7]=Block.Cedar;
                    data[start+8]=Block.Planks;
                    if ((Abs(b)==width || Abs(a)==8) && !(b<0 && Abs(a)<=2))
                    {
                        int tall=1+Detail(x,z,76)%3;
                        for (int j=1;j<=tall;j++) data[start+8+j]=j==tall?Block.Moss:Block.Cedar;
                    }
                    if (a==3 && b==0)
                        for (int j=9;j<=14;j++) data[start+j]=Block.Cedar;
                    if (a==3 && Abs(b)<=2) data[start+13]=Block.Planks;
                    if (a==-4 && Abs(b)==2) data[start+10]=Block.Lantern;
                    if (a==0 && b==0) data[start+9]=Block.Chest;
                }
                return;
            }
            if (h>10 || h<3 || dx*dx+dz*dz>78*78 || (dx< -55 && Abs(dz)<6)) return;
            float reef=N(x,z,.095f,79);
            if (reef<.085f) return;
            int tip=Min(14,h+1+Detail(x,z,70)%4);
            for (int y=h+1;y<=tip;y++)
                data[start+y]=y==tip && (x+z)%4==0?Block.GlowCap:Block.CoralStone;
        }

        public int WreckAt(Vector3Int p)
        {
            for (int i=0;i<Wrecks.Length;i++) if (p==Wrecks[i]) return i;
            return -1;
        }
        public bool Navigable(Vector3 pos)
        {
            int x=FloorToInt(pos.x),z=FloorToInt(pos.z);
            if (!Inside(x,Sea,z) || !Wet(x,z)) return false;
            for (int y=Sea-1;y<=Sea+2;y++) if (Get(x,y,z)!=Block.Air) return false;
            return true;
        }
    }
}
