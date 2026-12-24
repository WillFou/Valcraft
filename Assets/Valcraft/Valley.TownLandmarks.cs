using static UnityEngine.Mathf;
using static Valcraft.Block;

namespace Valcraft
{
    public sealed partial class Valley
    {
        internal sealed partial class TownModel
        {
            void Tower(int x,int z,int w,int h,bool spire,Block tint)
            {
                Pad(x,0,z,w,w,Pavers);
                for(int a=-w;a<=w;a++) for(int b=-w;b<=w;b++)
                {
                    if(Max(Abs(a),Abs(b))!=w || Abs(a)+Abs(b)>2*w) continue;
                    bool corner=Abs(a)==w && Abs(b)==w;
                    for(int j=1;j<=h;j++)
                    {
                        if (j<=4 && Abs(a)<=1 && Abs(b)==w) continue;
                        Block m=j%7==0 || corner?stone:tint;
                        if ((a==0 || b==0) && j>4 && j%7>=3 && j%7<=5) m=j%7==4?Sunstone:Ice;
                        Put(x+a,j,z+b,m);
                    }
                }
                Pad(x,h+1,z,w+1,w+1,stone);
                for(int j=1;j<=h+1;j++) Put(x+w-1,j,z+1,Ladder);
                if(spire)
                {
                    for(int j=0;j<=2*w+2;j++)
                    {
                        int half=w+1-(j+1)/2;
                        Pad(x,h+j+2,z,half,half,roof);
                    }
                    Flag(x,h+2*w+5,z);
                }
                else
                {
                    for(int i=-w-1;i<=w+1;i+=2)
                    for(int s=-1;s<=1;s+=2)
                    {
                        Box(x+i,h+2,z+(w+1)*s,1,2,1,tint);
                        Box(x+(w+1)*s,h+2,z+i,1,2,1,tint);
                    }
                    Flag(x,h+2,z);
                }
            }

            void Curtain(int side,int center,int half,int h,bool alongX)
            {
                for(int i=-half;i<=half;i++)
                {
                    int x=alongX?i:side,z=alongX?side:i+center;
                    int first=Abs(i)<=4?9-Abs(i)/2:1;
                    for(int y=first;y<=h;y++)
                        Put(x,y,z,y==h || y==2?Pavers:stone);
                    if (i%2==0) Put(x,h+1,z,Pavers);
                    if (i%12==0) Put(x,h+2,z,Lantern);
                }
            }
            void Castle(int cx,int cz)
            {
                Block wall=theme==0?Sandstone:Brick;
                int h=theme==0?19:15;
                Pad(cx,0,cz,23,16,Pavers);
                for(int x=-21;x<=21;x++) for(int z=-14;z<=14;z++)
                {
                    if (Abs(x)!=21 && Abs(z)!=14) continue;
                    int along=Abs(x)==21?z:x;
                    for(int y=1;y<=h;y++)
                    {
                        if (Abs(along)<=3 && y<=9-Abs(along)/2) continue;
                        Block mat=y==h || y%8==0 || along%6==0?stone:wall;
                        if (y%8>2 && y%8<7 && Abs(along)%6==3) mat=y%8==4?Sunstone:Ice;
                        Put(cx+x,y,cz+z,mat);
                    }
                }
                for(int y=0;y<=9;y++) Pad(cx,h+y+1,cz,22-y,15-y,roof);
                Box(cx-2,0,cz-15,5,1,25,cloth);
                for(int s=-1;s<=1;s+=2)
                {
                    for(int j=-9;j<=10;j+=6)
                    {
                        Box(cx+10*s,1,cz+j,2,h,2,stone);
                        Put(cx+9*s,5,cz+j,Sunstone);
                        Put(cx+6*s,1,cz+j,Table);
                        Put(cx+7*s,1,cz+j+1,Chair);
                    }
                    Tower(cx+s*20,cz-14,4,h+5,theme==0,wall);
                    Tower(cx+s*20,cz+13,5,h+9,true,wall);
                    Box(cx+s*6-1,8,cz-15,3,9,1,cloth);
                    Put(cx+s*6,12,cz-15,Sunstone);
                    for(int y=1;y<=h+1;y++) Put(cx+s*16,y,cz+13,Ladder);
                    // Walkable gallery overlooking the throne room.
                    Box(cx+(s<0?-19:12),8,cz-9,8,1,19,Parquet);
                    Box(cx+s*12,9,cz-9,1,1,19,Fence);
                    Box(cx+s*17,1,cz-9,1,8,1,Ladder);
                }
                Pad(cx,1,cz+8,4,3,Sandstone);
                Box(cx-1,2,cz+8,3,1,2,Sunstone);
                Box(cx-1,3,cz+9,3,3,1,cloth);
                Put(cx,6,cz+9,Sunstone);
                Tower(cx,cz+3,6,h+19,true,wall);
                // Access from the throne room to both galleries, the tower floors and the roof terraces.
                for (int s=-1;s<=1;s+=2)
                {
                    int a=cx+s*16;
                    for(int y=1;y<=h+1;y++) Put(a,y,cz,Ladder);
                    for(int u=0;u<=7;u++)
                        Box(cx+s*(15+u),h+2,cz-1,1,3,3,Air);
                    Box(cx+s*22,h+1,cz-9,1,1,19,Pavers);
                    Box(cx+s*22,h+2,cz-9,1,1,19,Fence);
                    // Cut passages between the surrounding towers and the great hall.
                    for(int z=-14;z<=13;z+=27) Box(cx+s*20-1,1,cz+z-6,3,5,13,Air);
                }
                // Open the keep on all sides at ground level.
                for(int s=-1;s<=1;s+=2) Box(cx+s*6,1,cz+2,1,4,3,Air);
            }

            void Mill(int x,int z)
            {
                Tower(x,z,3,12,true,Wool);
                for(int s=-1;s<=1;s+=2) for(int j=1;j<=7;j++)
                {
                    Box(x+s*j,10,z-5,1,1,1,Cedar);
                    Box(x,10+s*j,z-5,1,1,1,Cedar);
                    if(j>=3)
                    {
                        Box(x+s*j,10+s,z-5,1,2,1,Wool);
                        Box(x-s,10+s*j,z-5,2,1,1,Wool);
                    }
                }
                Box(x,10,z-5,1,1,2,Sunstone);
            }
            void Lighthouse(int x,int z)
            {
                Pad(x,0,z,7,7,Pavers);
                for(int j=1;j<=33;j++)
                {
                    int w=5-j/11;
                    for(int a=-w;a<=w;a++) for(int b=-w;b<=w;b++)
                        if (Max(Abs(a),Abs(b))==w && (b!=-w || Abs(a)>1 || j>4))
                            Put(x+a,j,z+b,(j/5)%2==0?Wool:Roof);
                    Put(x+1,j,z,Ladder);
                }
                Pad(x,34,z,5,5,Shale);
                Put(x+1,34,z,Ladder);
                for(int a=-5;a<=5;a++) for(int s=-1;s<=1;s+=2)
                { Put(x+a,35,z+s*5,Fence); Put(x+s*5,35,z+a,Fence); }
                for(int i=35;i<=39;i++) Pad(x,i,z,2,2,Sunstone);
                for(int i=0;i<5;i++) Pad(x,40+i,z,4-i,4-i,Roof);
                Flag(x,45,z);
            }
            void Ship(int x,int z,int length)
            {
                int w=length/3;
                for(int a=-length;a<=length;a++)
                {
                    int d=Min(w,length-Abs(a)+1);
                    Box(x+a,0,z-d,1,1,2*d+1,Parquet);
                    for(int s=-1;s<=1;s+=2) Put(x+a,1,z+s*d,Cedar);
                    if(Abs(a)>length-4) Box(x+a,1,z-d,1,2,d*2+1,Cedar);
                }
                int high=length+6;
                Box(x,1,z,1,high,1,Cedar);
                for(int y=5;y<high;y++)
                {
                    int width=Min(length*2/3,high-y+1);
                    int bulge=RoundToInt(Sin((y-5)*PI/(high-5))*2);
                    Box(x-width,y,z-1-bulge,width*2+1,1,1,y==5 || y==high-1 || y%6==0?cloth:Wool);
                }
                for(int y=7;y<=high-2;y++)
                {
                    int bulge=RoundToInt(Sin((y-5)*PI/(high-5))*2);
                    if (length>=8 && Abs(y-10)<=2)
                        for(int a=-2;a<=2;a++) if(Abs(y-10)+Abs(a)<=2)
                            Put(x+a,y,z-1-bulge,a==0 && y==10?Sunstone:Shale);
                }
                Flag(x,high,z);
            }
            void Harbour()
            {
                int edge=town.Quay;
                Pad(0,0,edge+3,82,3,Parquet);
                for(int i=-2;i<=2;i++)
                {
                    int a=i*29;
                    Box(a-2,0,edge-37,5,1,38,Planks);
                    for(int j=0;j<=36;j+=6) for(int s=-1;s<=1;s+=2)
                    {
                        Put(a+s*2,1,edge-j,Cedar);
                        if(j%12==0) Put(a+s*2,2,edge-j,Lantern);
                    }
                }
                Ship(-14,-62,10); Ship(15,-79,11); Ship(44,-59,9); Ship(-43,-79,8);
                Lighthouse(-74,-39);
                Pad(74,0,-41,8,7,Cedar);
                Tower(74,-41,4,20,true,Sandstone);
            }
            void City()
            {
                int south=town.Coast?town.Quay:-82;
                Box(-83,0,-1,167,1,6,Pavers);
                Box(-3,0,south,7,1,83-south,Pavers);
                for(int j=-3;j<=3;j++) if(j!=0 && j*21>south)
                    Box(-82,0,j*21,165,1,3,Pavers);
                for(int s=-1;s<=1;s+=2)
                {
                    Box(s*40-2,0,south,5,1,83-south,Pavers);
                    if (!town.Coast) Curtain(s*82,0,82,10,true);
                    Curtain(s*82,0,town.Coast?38:82,10,false);
                    if(town.Coast) for(int z=38;z<=82;z++) Box(s*82,1,z,1,9+z%2,1,stone);
                    for(int j=-2;j<=2;j++)
                    {
                        if (j*40>=south) Tower(s*82,j*40,3,13,theme!=1,Pavers);
                        if (Abs(j)==1 && s*82>=south) Tower(j*40,s*82,3,14,theme!=1,Pavers);
                    }
                    if(!town.Coast) Tower(s*9,-82,4,17,true,Sandstone);
                    if(town.Coast) Tower(s*10,82,4,16,true,Sandstone);
                    for(int j=south+10;j<=71;j+=21) StreetLight(s*42,j);
                }
                if(town.Coast) { Curtain(82,0,82,10,true); Harbour(); }
                // Two protected walks inside the north curtain. The ladders end on
                // the walk, clear of the battlements, without blocking the gate.
                for (int side=-1;side<=1;side+=2)
                {
                    int first=town.Coast?15:7;
                    Box(side<0?-34:first,10,80,35-first,1,2,Pavers);
                    Box(side*(first+1),1,79,1,10,1,Ladder);
                }
                int[] rows=town.Coast?new[]{-28,-10,12,33,54,72}:new[]{-70,-50,-29,-10,12,33,54,72};
                foreach(int z in rows)
                for(int j=-3;j<=3;j++)
                {
                    if (j==0) continue;
                    int x=(j<0?-1:1)*(Abs(j)==1?26:Abs(j)==2?51:69);
                    if (Abs(j)==1 && z>=33 && !town.Coast) continue;
                    if (town.Coast && z==-28 && Abs(j)==3) continue;
                    if (town.Coast && z>=33 && Abs(j)==1) continue;
                    if ((z==12 || z==-10) && Abs(j)==2)
                    {
                        Well(x,z,3); Tree(x-5,z,6,true); Tree(x+5,z,7); continue;
                    }
                    int w=4+Pick(3),d=4+Pick(2);
                    House(x+Pick(3)-1,z,w,d,Pick(3)==0?1:2,z<0);
                    if (Pick(3)!=0) Tree(x+7,z+5,6+Pick(4),theme==0 && Pick(3)==1);
                }
                for (int s=-1;s<=1;s+=2)
                {
                    for(int j=-2;j<=2;j++)
                    {
                        int z=j*13;
                        if (Abs(j)==2 && theme==0) Tree(s*14,z,8,true);
                        else StreetLight(s*17,z);
                    }
                    for(int j=0;j<4;j++) Tree(s*31,32+j*12,6+Pick(3),theme==0);
                }
                if (theme==0)
                {
                    for(int s=-1;s<=1;s+=2)
                    {
                        for(int j=0;j<3;j++)
                        {
                            int z=-68+17*j;
                            Tree(s*11,z,7+j,true);
                            Pad(s*11,0,z,3,3,Moss);
                            Box(s*16,1,z-4,1,1,9,Trellis);
                        }
                        Box(s*8,1,20,1,1,14,Trellis);
                        for (int z=20;z<=32;z+=4) Put(s*8,2,z,Lamp);
                    }
                    Castle(0,53);
                }
                if (theme==1)
                {
                    Castle(0,55);
                    for(int i=-1;i<=1;i+=2)
                    {
                        for(int j=0;j<4;j++)
                        {
                            Box(i*(32+j),1,30,1,22+j*2,4,Brick);
                            Put(i*(32+j),23+j*2,31,Magma);
                        }
                        for(int j=0;j<5;j++) Put(i*10,1,23+j,Magma);
                    }
                    // Raised aqueduct crossing the high street, underpasses remain open.
                    for(int x=-78;x<=78;x++)
                    {
                        int gap=Abs((x+91)%14-7);
                        int baseY=gap>=6?1:14-gap*gap/5;
                        Box(x,baseY,21,1,18-baseY,3,Pavers);
                        Put(x,18,22,Ice);
                    }
                }
                if (theme==2)
                {
                    for(int i=-1;i<=1;i+=2) Tower(16*i,56,5,24,true,Sandstone);
                    Box(-15,13,54,31,2,5,Cedar);
                    House(0,42,9,6,2); House(0,28,6,4,1);
                    Pad(0,0,68,31,5,Parquet);
                    for(int i=-2;i<=2;i++) if(i!=0) House(i*11,68,4,4,1);
                }
            }
            void Rural()
            {
                bool small=town.Hamlet;
                int width=small?17:39;
                int southern=town.Coast?town.Quay:-width;
                Box(-width,0,-1,width*2+1,1,3,Pavers);
                Box(-1,0,southern,3,1,width-southern+1,Pavers);
                int side=small?14:20;
                for(int s=-1;s<=1;s+=2)
                {
                    House(s*side,7,4,4,small?1:2);
                    if(!small)
                    {
                        House(s*34,-9,4,4,1,true);
                        House(s*34,10,5,4,1);
                        House(s*24,26,4,5,2);
                        House(s*18,-13,4,4,1,true);
                        if (!town.Coast) House(s*12,-32,4,5,1,true);
                        Tree(s*11,15,7,theme==7);
                        Tree(s*37,28,8,theme==7);
                        StreetLight(s*6,11);
                        StreetLight(s*6,-15);
                    }
                    else Tree(s*15,-8,6,theme==7);
                }
                if(small) House(13,-6,3,3,1,true);
                int landmark=small?15:32;
                if(theme==3)
                {
                    Mill(0,landmark);
                    int n=small?6:11;
                    for(int i=0;i<n;i++) for(int j=0;j<n;j++)
                    {
                        int u=i-n-(small?6:19),v=j+(small?-11:-36);
                        Put(u,0,v,i%4==0?Ice:Soil);
                        if(i%4!=0) Put(u,1,v,Wheat);
                    }
                }
                if(theme==4)
                {
                    Tower(0,landmark,3,11,false,Sandstone);
                    for(int s=-1;s<=1;s+=2) Tree(s*8,landmark,7);
                    if (!small) for(int s=-1;s<=1;s+=2)
                    {
                        Tree(s*26,-24,8);
                        Tree(s*33,-30,6);
                    }
                    for(int i=-4;i<=4;i++) for(int j=-3;j<=3;j++)
                        if (i*i+j*j<=16) Put(i-10,0,j-(small?8:19),Ice);
                }
                if(theme==5)
                {
                    for(int i=-1;i<=1;i++)
                    {
                        int x=i*6;
                        Pad(x,0,landmark,2,2,Shale);
                        Box(x-2,1,landmark-2,5,6,5,Brick);
                        Box(x-1,1,landmark-2,3,3,2,Magma);
                        Box(x-1,7,landmark-1,3,6+2*(i+1),3,Shale);
                        Put(x,13+2*(i+1),landmark,Magma);
                    }
                }
                if(theme==6)
                {
                    Tower(0,landmark,3,13,true,Polar);
                    for(int s=-1;s<=1;s+=2) Tree(s*8,landmark,9);
                    for(int i=0;i<5;i++) Box(i-10,1,landmark-4,1,3+Pick(7),1,Frost);
                }
                if(theme==7)
                {
                    Tree(0,landmark,13,true);
                    for(int i=-2;i<=2;i++)
                    {
                        int x=i*5,y=3+Pick(4);
                        Box(x,1,landmark+3,1,y,1,Pine);
                        Pad(x,y,landmark+3,2,2,GlowCap);
                        Pad(x,y+1,landmark+3,1,1,Blossom);
                        Put(x+1,y-1,landmark+3,Sunstone);
                    }
                }
                if(theme==8)
                {
                    Box(-side,0,southern,side*2+1,1,3,Parquet);
                    int length=small?6:16;
                    for (int s=-1;s<=1;s+=2)
                        Box(s*12-1,0,southern-length,3,1,length+1,Cedar);
                    Ship(0,southern-(small?5:10),small?5:9);
                    if(!small) for(int s=-1;s<=1;s+=2)
                    {
                        House(s*26,-36,4,4,1,true);
                        Box(s*26-1,0,-32,3,1,6,Cedar);
                    }
                }
            }
        }
    }
}
