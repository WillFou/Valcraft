using UnityEngine;
using static UnityEngine.Mathf;

namespace Valcraft
{
    public sealed partial class Valley
    {

        // The spell only changes naturally generated blocks. The player's edits survive.
        public void OpenCrystalPass(bool frost,out Vector3Int lo,out Vector3Int hi)
        {
            var p=Peaks[1];
            lo=p+new Vector3Int(frost?75:72,frost?-25:-24,frost?-67:-20);
            hi=p+new Vector3Int(frost?85:88,frost?-25:-12,frost?-59:-20);
            for (int x=lo.x;x<=hi.x;x++)
            for (int y=lo.y;y<=hi.y;y++)
            for (int z=lo.z;z<=hi.z;z++)
            {
                var cell=new Vector3Int(x,y,z);
                if (!Natural(cell) || Get(cell)!=(frost?Block.Air:Block.Sapphire)) continue;
                Set(cell,frost?Block.Ice:Block.Air);
            }
        }

        static readonly int[] KingdomRadii={160,190,210,250,300,225,300};
        public int RealmRadius(int island) => Layout==SkyLayout.Realms?KingdomRadii[island]:Radii[island];
        static int Sq(int x,int z) => x*x+z*z;
        static bool Square(int x,int z,int r) => Max(Abs(x),Abs(z))<=r;
        static bool Satellite(int x,int z) => Sq(x-174,z-36)<=400;

        // Shared by the far mesh and the voxel pages. The highest spires stop below
        // the flight lanes. The underside never enters the original 160-block layer.
        bool RealmBounds(int i,int x,int z,int radius,int y,out int bottom,out int top,out Block cap)
        {
            cap=Caps[i]; top=bottom=0;
            if (i==0 && Satellite(x,z))
            {
                top=y+32; bottom=top-4-RoundToInt((20-Sqrt(Sq(x-174,z-36)))*.77f);
                return true;
            }
            float d=Sqrt(Sq(x,z)),edge=radius*(.951f+.023f*Sin(.093f*x+.055f*z)+.026f*Cos(.073f*z-.062f*x))-d;
            if (edge<=0) return false;
            float wave=Sin(.074f*x)+Cos(.063f*z)+.68f*Sin(.035f*(x+z));
            int h=RoundToInt(wave*2.7f*Clamp01((d-24)/32));
            bool road=Min(Abs(x),Abs(z))<=4;
            if (i==0)
            {
                if (d<137) h=0;
                if (z>89 && x>30 && x<61 && z<117) cap=Block.Moss;
            }
            else if (i==1)
            {
                h=RoundToInt(Clamp01((d-100)/49)*(14+wave*8));
                if (Sq(x+62,z-35)<38*38) { cap=Block.Ice; h=0; }
                if (Square(x-80,z,114) && x>49 && x<112 || Square(x+97,z+69,12) ||
                    Square(x+55,z-93,12) || Square(x-83,z-96,14)) h=0;
                if (cap!=Block.Ice && h>8) cap=Block.Snow;
            }
            else
            {
                if ((i==2 || i==3) && d<106) h=0;
                if (i==2 && d>=106 && Abs(d-126)<30) h+=RoundToInt((30-Abs(d-126))*.65f);
                if (i==3 && d>106 && wave< -1.42f && !road) return false;
                if (i==4 && d<156 || i==5 && d<142) h=0;
                if (i==4 && d>=156 && !road && wave<-.65f) return false;
                if (i==5 && d>70 && (int)d%55<9) cap=Block.Amethyst;
                if (i==6 && d<127) h=0;
                if (Square(x+76,z+52,9)||Square(x-68,z+61,9)||Square(x,z-92,8)) h=0;
            }
            if (road && d<radius*.92f) { h=0; cap=Abs(x)<=2 || Abs(z)<=2 ? Block.Pavers : Block.Parquet; }
            if (d<14) { h=0; cap=d<2?Block.Sunstone:d<3 || d>8 || road?Block.Pavers:Caps[i]; }
            if (i==4 && SkyBasin(x,z)) { h=-23; cap=Block.CoralStone; }
            top=y+h;
            bottom=Max(164,Min(top-3,y-6-RoundToInt(Min(46,edge*.76f))-Detail(x,z,54)%3));
            return true;
        }

        // All large structures are sampled by local column. A cave or a branch
        // crossing a chunk boundary is identical no matter which side loads first.
        void RealmColumn(Sector sector,int slot,int i,int x,int z,int top,int seed,Block gem)
        {
            int y=Peaks[i].y,a=Abs(x),b=Abs(z);
            void Stack(int lo,int hi,Block material)
            {
                for (int k=Max(160,lo);k<=Min(318,hi);k++) sector.Put(slot,k,material);
            }
            void Put(int h,Block material) { if (h>=160 && h<=318) sector.Put(slot,h,material); }
            void Pillar(int h,Block stone)
            {
                Stack(top+1,top+h,stone);
                Put(top+h+1,gem); Put(top+h+2,Block.Sunstone);
            }
            void Pavilion(int dx,int dz,int high,Block roof)
            {
                int side=Max(Abs(dx),Abs(dz)),inner=Min(Abs(dx),Abs(dz));
                Put(top,Block.Parquet);
                if (side==5 && inner==5) Pillar(high,Block.Cedar);
                if (side<=6) Put(top+high+1+(6-side)/2,roof);
                if (side==5 && inner==4) Put(top+high,Block.Lantern);
            }
            if (i==0)
            {
                if (Satellite(x,z))
                {
                    if (Abs(Abs(x-174)-8)<=1 && Abs(z-36)<=1) Pillar(7,Block.Sandstone);
                    else if (Sq(x-174,z-36)>190 && seed%8==0) Put(top+1,Block.Blossom);
                    return;
                }
                // Ample, walkable staircase to an underground pool and an open flight shaft.
                int gx=Abs(x-54);
                if (gx<=11 && z>=-111 && z<=-56)
                {
                    int floor=y-Clamp(z+110,0,20);
                    if (gx<=6 && z<=-85)
                    {
                        Stack(floor+1,y+6,Block.Air);
                        Put(floor,gx==6?Block.Sunstone:Block.Pavers);
                    }
                    else if (z>=-85)
                    {
                        Stack(y-19,y-5,Block.Air);
                        Put(y-20,gx==11?Block.GlowCap:Block.Moss);
                        if (gx==11 && z%5==0) Stack(y-19,y-6,Block.Sandstone);
                        if (gx==10 && z%5==0) Put(y-14,Block.Lantern);
                        if (gx<=4 && z>=-79 && z<=-71) Stack(y-4,y,Block.Air);
                    }
                    return;
                }
                // The great hollow tree has two entrances and five tiers of bare boughs.
                int u=x,v=z-62,r2=Sq(u,v);
                if (r2<35*35)
                {
                    if (r2<=121 && r2>=49)
                    {
                        int rise=36+Detail(u/3,v/3,88)%6;
                        Stack(y+(Abs(u)<=3?12:1),y+rise,Block.Cedar);
                        if (a<=4 && v<0 && r2>=93) Put(y+11,Block.Lantern);
                    }
                    if (r2>=100 && r2<25*25 && Min(Abs(u+v),Abs(u-v))<3)
                        Stack(y+1,y+Max(1,10-RoundToInt(Sqrt(r2)*.4f)),Block.Cedar);
                    for (int j=0;j<5;j++)
                    {
                        float az=j*2.4f,along=u*Sin(az)+v*Cos(az),cross=u*Cos(az)-v*Sin(az);
                        if (along<6 || along>31 || Abs(cross)>3.4f-along*.069f) continue;
                        int h=y+14+j*4+RoundToInt(along*.37f);
                        Stack(h-1,h+1,Block.Cedar);
                        if (along>26 && Abs(cross)<.7f) Stack(h+1,h+5,Block.Cedar);
                    }
                    return;
                }
                if (Square(x+89,z+51,12))
                {
                    int r=Max(Abs(x+89),Abs(z+51));
                    if (r>=8 && r<=9 && Min(Abs(x+89),Abs(z+51))>2) Pillar(15-r+seed%3,Block.Cedar);
                    if (r==11 && seed%2==0) Stack(y+1,y+2,Block.Moss);
                    return;
                }
                if (a<125 && b<123 && Sq(x,z)<137*137)
                {
                    // Open flower meadows and the three channel beds.
                    if (a<7 || b<7)
                    {
                        if (a==0 && z< -11 && z>=-45 || b==0 && a>11 && a<=45) Put(y,Block.Sandstone);
                        if (Min(a,b)==5 && Max(a,b)%12==0) Pillar(2,Block.Cedar);
                        return;
                    }
                    if ((x+159)%19==0 && (z+176)%23==0) Put(y+1,Block.GlowCap);
                    return;
                }
            }
            if (i==1)
            {
                // Three abandoned camps, a frozen lake and a lantern-lit mine.
                if (Square(x+97,z+69,10) || Square(x+55,z-93,10) || Square(x-83,z-96,10))
                {
                    int u=x< -78?x+97:x<0?x+55:x-83,v=x< -78?z+69:x<0?z-93:z-96;
                    if (Abs(u)<=4 && v>=3 && v<=9)
                    {
                        Put(top,Block.Planks); Stack(top+5-Abs(u),top+6-Abs(u),Block.Wool);
                        if (v==9) Stack(top+1,top+5-Abs(u),Block.Cedar);
                    }
                    if (u==5 && v==0) Pillar(4,Block.Cedar);
                    return;
                }
                int cx=Abs(x-80);
                if (cx<=17 && z>=-113 && z<=78)
                {
                    if (z< -80)
                    {
                        int floor=y-Clamp(z+112,0,25);
                        if (cx<=7)
                        {
                            Stack(floor+1,y+4,Block.Air);
                            Put(floor,cx==7?Block.Sunstone:Block.Pavers);
                        }
                        if (cx==8 && z%6==0) Pillar(3,Block.Cedar);
                    }
                    else
                    {
                        int width=(z>=-15 && z<=68)?16:11;
                        if (cx<=width)
                        {
                            int ceiling=y-5-cx/4;
                            Stack(y-24,ceiling,Block.Air);
                            Put(y-25,z< -20?Block.Ice:cx==width?Block.Sunstone:Block.Polar);
                            if (cx>=width-2 && z%9==0) Stack(y-24,ceiling,Block.CoralStone);
                            if (cx==width-3 && z%9==0) Put(y-19,Block.Lantern);
                            if (cx>5 && seed%9==0) Stack(ceiling-seed%6,ceiling,Block.Ice);
                            if ((z==-14 || z==7 || z==28 || z==49) && cx>=6) Stack(y-24,ceiling,Block.Sapphire);
                            if (z>=-67 && z<=-59 && cx<=7)
                            {
                                Stack(y-28,y-25,Block.Air);
                                Put(y-29,Block.Sapphire);
                            }
                            if (z==-20 && cx<=8)
                                Stack(y-24,y-12-cx/2,Block.Sapphire);
                            if (z>=68 && z<=75 && cx<=5) Stack(y-5,y,Block.Air);
                        }
                    }
                    return;
                }
                if (Sq(x+62,z-35)<38*38) return;
                if (a<115 && b<110 && Sq(x,z)<132*132) return;
            }
            if (i==4 && Sq(x,z)<156*156 || i==5 && Sq(x,z)<142*142)
            {
                HarbourColumn(sector,slot,i,x,z,top,seed);
                return;
            }
            if ((i==2 || i==3) && Sq(x,z)<106*106)
            {
                WorkshopColumn(sector,slot,i,x,z,y,seed);
                return;
            }
            if (i>=2)
            {
                if (Square(x+76,z+52,9) || Square(x-68,z+61,9) || Square(x,z-92,8)) return;
                if (i==6 && Borough(sector,slot,x,z,y)) return;
                if (i==6 && Max(a,b)<=98)
                {
                    int edge=Max(a,b),inner=Min(a,b);
                    if (edge>=85 && inner>=85) { Pillar(19-edge%4,Block.Brick); return; }
                    if (edge==90 && inner>6) { Stack(y+1,y+8+inner%2,Block.Sandstone); return; }
                    if (edge>=17 && edge<=21 && inner>=17) { Pillar(14,Block.Brick); return; }
                    if (inner==12 && edge%9==0) Pillar(6,Block.Pavers);
                    return;
                }
                if (a<5 || b<5)
                {
                    if (Min(a,b)==4 && Max(a,b)%16==0) Pillar(4,Block.Pavers);
                    return;
                }
                if (a<=58 && b<=60)
                {
                    int u=(a+10)%20-10,v=(b+10)%20-10;
                    if (a>12 && b>12 && Square(u,v,6)) Pavilion(u,v,5,i==2?Block.Brick:gem);
                    return;
                }
            }
            if (Min(a,b)<5) return;
            int dx=(x+408)%24-12,dz=(z+408)%24-12;
            int d2=Sq(dx,dz);
            if (i==0 || i==4 || i==5)
            {
                if (d2<=42)
                {
                    int crown=y+13+Detail(x-dx,z-dz,41)%7;
                    if (d2<=2) Stack(top+1,crown,Block.Cedar);
                    Stack(crown-2,crown+4-d2/7,d2<=25?gem:Block.Pine);
                }
                else if (seed%43==0) Put(top+1,Block.Blossom);
            }
            else
            {
                int up=15+Detail(x-dx,z-dz,28)%10-d2/2;
                if (up>0) Stack(top+1,Min(306,top+up),gem);
                else if (seed%27==0) Put(top+1,Block.GlowCap);
            }
        }
    }
}
