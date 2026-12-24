using UnityEngine;
using static UnityEngine.Mathf;

namespace Valcraft
{
    public sealed partial class Valley
    {
        public bool HasHavens { get; private set; }
        public bool OriginsVisible { get; private set; }
        public Vector3Int Origins { get; private set; }
        internal const int OriginId=2*Isles;
        public const int PrismStart=128;
        public static bool Prism(int style) => (uint)(style-PrismStart)<Isles;
        public static readonly int[] PrismColors={0xff4b66,0xff8733,0xffda30,0x62db57,0x15dfbf,0x49aaff,0x884bde};
        static readonly Block[] Jewels={Block.Ruby,Block.Magma,Block.Sunstone,Block.Diamond,
            Block.Ice,Block.Sapphire,Block.Amethyst};
        static readonly int[] NestX={-12,-12,-7,0,7,12,12};
        static readonly int[] NestZ={-6,3,10,13,10,3,-6};
        public Vector3Int OriginNest(int i) => Origins+new Vector3Int(NestX[i],1,NestZ[i]);

        // Recreate only terrain sectors that could have been cached before unlocking
        // a new area. Player edits always run last in Sector.Generate.
        void InvalidateSky(Vector3Int p,int radius)
        {
            for (int x=(p.x-radius)&~15;x<=p.x+radius;x+=Chunk)
            for (int z=(p.z-radius)&~15;z<=p.z+radius;z+=Chunk)
            {
                int id=Id(x,z);
                if (!pages.TryGetValue(id,out var sector)) continue;
                System.Array.Clear(sector.blocks,0,sector.blocks.Length);
                sector.ResetSky();
                modified.TryGetValue(id,out var changes);
                sector.Generate(this,x,z,changes);
            }
        }

        public void EnableHavens()
        {
            if (HasHavens) return;
            HasHavens=true;
            PlanDistant(true);
            foreach (var point in Outposts) InvalidateSky(point,100);
        }

        public void RevealOrigins()
        {
            if (OriginsVisible || !HasHavens) return;
            // Deliberately far from both courses, including every seeded orientation.
            Origins=new Vector3Int(8192+128*(Detail(7,29,76)%8),254,-8192);
            OriginsVisible=true;
            InvalidateSky(Origins,60);
        }

        bool OriginBounds(int x,int z,out int bottom,out int top,out Block cap)
        {
            int u=x-Origins.x,v=z-Origins.z;
            float radius=Sqrt(u*u+v*v);
            float edge=52+2.6f*Sin(.21f*u+.13f*v)+2.4f*Cos(.29f*v-.11f*u)-radius;
            top=Origins.y;
            bottom=top-4-RoundToInt(Max(0,edge)*.6f)-Detail(x,z,54)%3;
            cap=Block.Meadow;
            if (edge<=0) return false;
            if (edge<2) cap=Block.Frost;
            else if (Abs(radius-13)<1.4f || (Abs(u)<=1 && v<0 && v>=-19) ||
                     (Abs(u)<=27 && Abs(v)<=1)) cap=Block.Pavers;
            else if (u>=18 && u<=40 && Abs(v)<=11) cap=Abs(v)==11 || u==18 || u==40 ? Block.Parquet : Block.Meadow;
            else if (radius<4) cap=Block.Sunstone;
            else if (Abs(radius-17)<.65f) cap=Jewels[Detail(u,v,91)%Isles];
            for (int i=0;i<Isles;i++)
                if (Max(Abs(u-NestX[i]),Abs(v-NestZ[i]))<=1)
                    cap=u==NestX[i] && v==NestZ[i] ? Jewels[i] : Block.Parquet;
            return true;
        }

        void FillOrigins(Sector sector,int slot,int u,int v,int top,int seed)
        {
            void Put(int h,Block material) => sector.Put(slot,top+h,material);
            // The eastern lawn is reserved for a player-built palace.
            if (u>=18 && u<=40 && Abs(v)<=11) return;
            for (int i=0;i<Isles;i++)
                if (u==NestX[i] && v==NestZ[i]) { Put(1,Block.Roost); return; }

            int d2=u*u+v*v;
            if (d2<=8)
            {
                int trunk=16-2*d2/3;
                for (int h=1;h<=trunk;h++) Put(h,(h+u+v)%5==0 ? Block.Amethyst : Block.Cedar);
            }
            // Seven faceted branches and crystal crowns. Same integer lattice on all chunk edges.
            if (Abs(u)<=16 && Abs(v)<=16)
            {
                for (int i=0;i<Isles;i++)
                {
                    float a=i*PI*2/Isles;
                    int x=RoundToInt(Sin(a)*10), z=RoundToInt(Cos(a)*10);
                    for (int j=1;j<=10;j++)
                        if (Abs(u-RoundToInt(x*j*.1f))<=1 && Abs(v-RoundToInt(z*j*.1f))<=1)
                        {
                            Put(10+j,Block.Cedar);
                            Put(11+j,Jewels[i]);
                        }
                    int r=Abs(u-x)+Abs(v-z);
                    if (r>6) continue;
                    int h=22+i%3*2,rise=6-r;
                    for (int k=-rise/2;k<=rise;k++) Put(h+k,k==rise && r<3 ? Block.Sunstone : Jewels[i]);
                    if (r==4 && seed%4==0)
                        for (int k=1;k<=5;k++) Put(h-1-k,k==5 ? Block.Lantern : Block.Blossom);
                }
            }
            if (d2<26)
            {
                for (int h=16;h<=34-d2/2;h++)
                    Put(h,h>30?Block.Sunstone:Jewels[(h/2+Abs(u))%Isles]);
            }
            if (d2>37*37 && seed%29==0)
                for (int h=1;h<=2+seed%5;h++) Put(h,Jewels[seed%Isles]);

            // Plinth for a gilded voxel statue facing the arrival court.
            if (Abs(u+23)<=4 && Abs(v)<=4)
            {
                Put(1,Block.Sandstone);
                if (Max(Abs(u+23),Abs(v))<=3) Put(2,Block.Sunstone);
            }
        }
    }
}
