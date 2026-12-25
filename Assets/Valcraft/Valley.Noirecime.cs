using UnityEngine;
using static UnityEngine.Mathf;

namespace Valcraft
{
    // A separate sky site. No eighth sky quest, no reindexing of existing islands.
    public sealed partial class Valley
    {
        internal const int NoirecimeId=-2;
        public Vector3Int Noirecime { get; private set; }
        public bool HasNoirecime => Noirecime.y>0;

        void PlanNoirecime(Change[] saved,Chest[] contents)
        {
            // Centre on a corner of four 128 m tiles. Prefer an empty part of the upper
            // layer, well outside all orientations of the seven routes and Origins.
            int start=Detail(55,37,93)%256;
            for(int j=0;j<512;j++)
            {
                int n=(start+j)%256;
                int x=-13312+256*(n%16), z=9216+256*(n/16);
                bool busy=false;
                if(j<256)
                {
                    bool sparse=Layout==SkyLayout.Wide || Layout==SkyLayout.Realms;
                    for(int i=-1;i<=0;i++) for(int k=-1;k<=0;k++)
                    {
                        int f=Detail((x>>7)+i,(z>>7)+k,65);
                        if(sparse?f%8==1:f%4!=0) busy=true;
                    }
                    if(busy) continue;
                }
                bool Conflict(Vector3Int p)=>p.y>=Layer && Abs(p.x-x)<=100 && Abs(p.z-z)<=100;
                if(saved!=null) foreach(var c in saved)
                    if((c.index&UpperLayer)!=0 && Decode(c.index,out var p) && Conflict(p)) { busy=true; break; }
                if(contents!=null) foreach(var c in contents)
                    if(c!=null && Conflict(c.position)) { busy=true; break; }
                if(busy) continue;
                Noirecime=new Vector3Int(x,236,z);
                return;
            }
        }

        public bool BlackrockCell(Vector3Int p) => HasNoirecime && p.y>=Layer &&
            Abs(p.x-Noirecime.x)<=100 && Abs(p.z-Noirecime.z)<=100;
        public bool InNoirecime(Vector3 p) => HasNoirecime && p.y>=Layer &&
            Abs(p.x-Noirecime.x)<=110 && Abs(p.z-Noirecime.z)<=110;
        public Vector3 Court(float u,float v,float lift=0) =>
            new Vector3(Noirecime.x+u+.5f,Noirecime.y+1.015f+lift,Noirecime.z+v+.5f);

        // Circular courts connected by wide bridges. The deck is level from the
        // landing to every interaction, including the three chimes at the keep.
        static float Rock(int x,int z,int r)=>r-Sqrt(x*x+z*z);
        static bool Causeway(int u,int v) => Abs(u)<=6 && v>=-71 && v<=66 ||
            u>=-54 && u<=0 && Abs(v+30)<=5 || u>=-55 && u<=64 && Abs(v-9)<=5 ||
            Abs(u-54)<=6 && v>=9 && v<=40 || u>=0 && u<=56 && Abs(v-42)<=5;
        bool NoirecimeBounds(int u,int v,out int bottom,out int top,out Block cap)
        {
            float depth=Max(Max(Rock(u,v+8,35),Rock(u,v+59,23)),
                Max(Rock(u+54,v+14,31),Rock(u-55,v-20,29)));
            depth=Max(depth,Max(Rock(u,v-57,32),Rock(u-52,v-40,13)));
            float edge=depth+1.2f*Sin(.37f*u+.28f*v)+1.4f*Cos(.29f*v-.17f*u);
            top=Noirecime.y;
            bottom=top-2;
            cap=Block.Planks;
            if(edge<=0) return Causeway(u,v);
            int hash=Detail(u,v,63);
            bottom=top-5-RoundToInt(edge*.96f)-hash%4;
            if(hash%13==0) bottom-=6;
            bool way=Causeway(u,v);
            float ring=Sqrt(u*u+(v+8)*(v+8));
            bool lane=Abs(u)<=3 || Abs(v-9)<=2 || Abs(v+30)<=2 && u<0 ||
                      Abs(v-42)<=2 && v>0 || Abs(u-54)<=2 && v>=5;
            if(way) cap=lane?Block.Pavers:Block.Shale;
            else if(edge<2) cap=hash%11==0?Block.Amethyst:Block.Shale;
            else if(Abs(ring-14)<.85f || Abs(ring-23)<.7f) cap=Block.Amethyst;
            else if(u<-30) cap=hash%4==0?Block.Meadow:Block.Moss;
            else if(v>32) cap=(u+v)%4==0?Block.Pavers:Block.Shale;
            else cap=hash%5==1?Block.Pavers:Block.Shale;
            if(way && (Abs(u)==3 && v%6==0 || Abs(v-9)==3 && u%6==0 ||
                Abs(v+30)==3 && u%6==0 || Abs(v-42)==3 && u%6==0)) cap=Block.Sunstone;
            if(Abs(u)<=4 && Abs(v+69)<=4) cap=Abs(u)+Abs(v+69)==4?Block.Sunstone:Block.Parquet;
            if(Abs(u)<=12 && v>=49 && v<=69)
                cap=(Abs(u)==12 || v==49 || v==69)?Block.Amethyst:Block.Parquet;
            return true;
        }

        // Towers are shared by the distant silhouette and the full-detail sector.
        static readonly (int x,int z,int r,int height)[] Spires={
            (-12,-56,5,16),(12,-56,5,16),(-20,-14,5,21),(20,-14,5,21),
            (-19,21,5,24),(19,21,5,24),(-22,56,6,27),(22,56,6,27),
            (-13,72,5,31),(13,72,5,31),(0,78,7,40),
            (-73,-14,4,14),(-54,9,4,17),(76,20,4,22),(41,29,4,15)
        };
        internal static int BlackrockSilhouette(int u,int v)
        {
            foreach(var t in Spires)
            {
                int d=Max(Abs(u-t.x),Abs(v-t.z));
                if(d<=t.r) return t.height+2*(t.r-d)+3;
            }
            return 0;
        }

        void NoirecimeColumn(Sector s,int slot,int u,int v,int low,int y,Block cap,int seed)
        {
            void Put(int h,Block b)=>s.Put(slot,y+h,b);
            void Stack(int a,int b,Block tile){ for(int h=a;h<=b;h++) Put(h,tile); }
            bool bridge=cap==Block.Planks;
            for(int h=low;h<y;h++)
                s.Put(slot,h,bridge?Block.Cedar:
                    h<=low+2 && seed%8==0?Block.Amethyst:h==y-4?Block.Brick:Block.Shale);
            Put(0,cap);
            int a=Abs(u);
            for(int i=0;i<NightArches.Length;i++)
            {
                var centre=NightArches[i];
                int x=Abs(u-centre.x),z=Abs(v-centre.y);
                int side=i==2?x:z,front=i==2?z:x;
                if(front!=0 || side>5) continue;
                if(side==5) { Stack(1,9,Block.Shale); Put(7,Block.Amethyst); }
                int roof=11-side/2;
                Stack(roof,roof+1,Block.Shale);Put(roof+2,side==0?Block.Sunstone:Block.Amethyst);
                return;
            }
            if(bridge)
            {
                bool rim=!Causeway(u-1,v)||!Causeway(u+1,v)||!Causeway(u,v-1)||!Causeway(u,v+1);
                if(rim)
                {
                    Put(1,Block.Fence);
                    if((u+v)%5==0) {Stack(1,3,Block.Cedar);Put(4,Block.Lantern);}
                }
                return;
            }
            foreach(var t in Spires)
            {
                int x=Abs(u-t.x),z=Abs(v-t.z),d=Max(x,z);
                if(d>t.r+1 || x+z>2*t.r) continue;
                int r=t.r,b=t.height;
                if(d==r+1)
                {
                    Stack(1,2,Block.Brick);
                    Stack(b-1,b,Block.Shale);
                    if((x+z)%2==0) Put(b+1,Block.Pavers);
                    if(Min(x,z)==0) { Put(b-3,Block.Sunstone); Put(b-4,Block.Amethyst); }
                    return;
                }
                // Pointed lancets, stepped parapets, a violet roof and a gilded finial.
                for(int h=1;h<=b;h++)
                {
                    bool window=d==r && h>3 && h<b-2 && h%8<=4 && Min(x,z)<=(h%8==4?0:1);
                    Put(h,window?(h%8==0?Block.Sunstone:Block.Amethyst):
                        h==3 || h==b-2 || h%8==6?Block.Pavers:d==r && x==z?Block.Brick:Block.Shale);
                }
                int peak=b+2*(r-d)+2;
                Stack(b+1,peak,Block.Roof);
                Put(peak,Min(x,z)==0?Block.Amethyst:Block.Shale);
                if(d==0) {Stack(peak+1,peak+4,Block.Cedar);Put(peak+5,Block.Sunstone);}
                else if(z==0 && u>t.x && x<=4) Stack(b+2*r+4,b+2*r+6-x/2,Block.Amethyst);
                return;
            }
            // The south arch and the open vaulted throne room in the north.
            if(a<=11 && Abs(v+56)<=1)
            {
                int lintel=13-Max(0,a-2);
                if(a>=7) Stack(1,14,Block.Shale);
                Stack(lintel,15,Block.Brick);
                Put(lintel,Block.Amethyst);
                Put(15,Block.Pavers);
                if(u%2==0) Put(16,Block.Shale);
                if(a<=1) Put(14,Block.Sunstone);
                return;
            }
            if(a<=20 && v>=47 && v<=71)
            {
                if(a>=15 && (v-47)%6<=1)
                {
                    Stack(1,17,Block.Shale); Stack(3,13,Block.Amethyst);
                    Put(14,Block.Sunstone);
                }
                if(v>=70 && a<=14)
                {
                    Stack(1,18,Block.Shale);
                    if(a%4<=1) Stack(4,15-a/3,Block.Amethyst);
                    if(a==0 || a==4 || a==8) Put(9,Block.Sunstone);
                }
                if(v==47 || v==48 || v==65)
                {
                    int h=22-a/2;
                    Stack(h,h+2,Block.Shale); Put(h,Block.Amethyst);
                    if(a%5==0) {Stack(h-3,h-1,Block.Cedar);Put(h-4,Block.Lantern);}
                }
                if(a>=15) Stack(17,19,Block.Roof);
                return;
            }
            // Covered stalls in the apple market. Open central aisles.
            if(u<-34 && v<=0)
            {
                foreach(var stall in Stalls)
                {
                    int x=Abs(u-stall.x),z=Abs(v-stall.z);
                    if(x>5 || z>4) continue;
                    if(x<=4 && z<=3) Put(0,Block.Parquet);
                    if(x==4 && z==3) Stack(1,5,Block.Cedar);
                    if(x<=3 && z==0) {Put(1,Block.Planks);if(x%2==1) Put(2,Block.Apple);}
                    int roof=7-z/2;
                    Put(roof,u%2==0?Block.Wool:Block.Ruby);
                    if(x==0 && z==4) Put(roof-1,Block.Lantern);
                    return;
                }
            }
            // Gardens and beacon pillars leave a clear route between all courtyards.
            if((a==7 && v>=-47 && v<=38 && (v+44)%10==0) ||
               (u>=25 && u<=65 && u%10==0 && Abs(v-9)==6))
            {
                Stack(1,3,Block.Shale);Put(4,Block.Amethyst);Put(5,Block.Lantern);
                return;
            }
            if(Causeway(u,v) || a<10 || v>41) return;
            // Keep the walk between the stalls clear even on a different seed.
            if(u<=-25 && u>=-68 && v>=-33 && v<=15) return;
            if(seed%53==0 && (u<-30 && v<-32 || u>63 && v<10 || a>=23 && a<=30 && v<-10))
            {
                int h=2+seed%5;
                Stack(1,h,Block.Amethyst); Put(h+1,Block.GlowCap);
            }
            if(a>=26 && seed%43==0 && cap==Block.Moss) Put(1,Block.Blossom);
        }
        internal static readonly Vector2Int[] NightFruit={new(-39,-30),new(-64,-22),new(-50,-6)};
        internal static readonly Vector2Int[] NightArches={
            new(12,9),new(41,9),new(54,29),new(37,42),new(8,42)};
        static readonly (int x,int z)[] Stalls={(-48,-35),(-67,-12),(-42,-9),(-56,-31)};
    }
}
