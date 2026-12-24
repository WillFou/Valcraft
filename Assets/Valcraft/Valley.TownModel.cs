using System;
using UnityEngine;
using static UnityEngine.Mathf;
using static Valcraft.Block;

namespace Valcraft
{
    public sealed partial class Valley
    {
        // Small, immutable local volume per visited settlement. Y is relative to the market square.
        // This is also the source of the distant silhouettes and of the off-engine trailer.
        internal sealed partial class TownModel
        {
            readonly Town town;
            readonly int r,span,height,theme;
            readonly Block[] voxels;
            readonly byte[] tops;
            readonly Block stone,roof,cloth,accent;
            int random;
            public int Houses {get; private set;}
            int Pick(int n)
            {
                random=unchecked(random*1664525+1013904223);
                return ((random>>4)&0x7ffffff)%n;
            }
            int ColumnAt(int x,int z)=>(x+r)*span+z+r;
            void Put(int x,int y,int z,Block block)
            {
                if (y<0 || y>=height || Abs(x)>r || Abs(z)>r) throw new InvalidOperationException("Volume de "+town.Name+" dépassé");
                voxels[ColumnAt(x,z)*height+y]=block;
            }
            void Box(int x,int y,int z,int w,int h,int d,Block block)
            {
                for(int u=x;u<x+w;u++) for(int v=z;v<z+d;v++) for(int j=y;j<y+h;j++) Put(u,j,v,block);
            }
            void Pad(int x,int y,int z,int a,int b,Block tile)=>Box(x-a,y,z-b,2*a+1,1,2*b+1,tile);
            public void Stamp(int x,int z,Block[] page,int start)
            {
                int col=ColumnAt(x-town.x,z-town.z);
                int top=tops[col],off=col*height;
                if (top==0 && voxels[off]==Air) return;
                int first=voxels[off]==Air?1:0;
                Array.Copy(voxels,off+first,page,start+town.floor+first,top+1-first);
                if (town.Coast && z<town.z+town.Quay && voxels[off]!=Air)
                {
                    int depth=(x+z)%4==0 || voxels[off]==Planks?6:2;
                    for(int k=1;k<=depth;k++) page[start+town.floor-k]=Cedar;
                }
            }
            public Block Surface(int x,int z,ref int h,Block cap)
            {
                int col=ColumnAt(x-town.x,z-town.z);
                int top=tops[col];
                var b=voxels[col*height+top];
                if (b==Air) return cap;
                h=town.floor+top;
                return b;
            }
            public TownModel(Town site,int seed)
            {
                town=site; random=seed; r=site.Radius; span=r*2+1;
                height=site.Capital?68:40;
                voxels=new Block[span*span*height];
                tops=new byte[span*span];
                theme=site.id<9?site.id:site.id-6;
                stone=theme==4 || theme==2?Sandstone:theme==1 || theme==5?Shale:theme==6?Polar:Pavers;
                roof=theme switch {0=>Roof,1=>Shale,2=>CoralStone,3=>Roof,4=>Sandstone,5=>Brick,6=>Snow,7=>Pine,_=>Planks};
                cloth=theme switch {0=>Brick,1=>Sunstone,2=>CoralStone,3=>Wheat,4=>Cactus,5=>Roof,6=>Frost,7=>Blossom,_=>CoralStone};
                accent=theme==1 || theme==5?Brick:theme==7?Moss:theme==2 || theme==8?CoralStone:Cedar;
                if (site.Capital) City();
                else Rural();
                Square();
                // Open the existing east tower at ground level. Preserve the upper
                // storeys, furnished homes, square and market counters.
                int east=site.Capital?76:site.Hamlet?17:39;
                for(int i=east;i<=r;i++) for(int k=-1;k<=1;k++)
                {
                    Put(i,0,k,Pavers);
                    for(int y=1;y<=4;y++) Put(i,y,k,Air);
                }
                for(int c=0;c<tops.Length;c++)
                {
                    int y=height-1;
                    while (y>0 && voxels[c*height+y]==Air) y--;
                    tops[c]=(byte)y;
                }
            }

            void Flag(int x,int y,int z)
            {
                Box(x,y,z,1,6,1,Cedar);
                Box(x+1,y+3,z,3,3,1,cloth);
                Put(x+2,y+4,z,Sunstone);
                Put(x+4,y+5,z+1,cloth); Put(x+4,y+4,z+1,cloth);
            }
            void StreetLight(int x,int z)
            {
                Box(x,1,z,1,3,1,Fence); Put(x,4,z,Lantern); Put(x,5,z,Roof);
            }
            void Tree(int x,int z,int h,bool flower=false)
            {
                if (theme==4 || theme==8 || theme==2)
                {
                    Box(x,1,z,1,h,1,Cedar);
                    for(int i=-4;i<=4;i++)
                    {
                        int high=h+1-Abs(i)/2;
                        Put(x+i,high,z,Pine); Put(x,high,z+i,Pine);
                        if (Abs(i)<3) {Put(x+i,high,z+i,Pine); Put(x+i,high,z-i,Pine);}
                    }
                    return;
                }
                Box(x,1,z,1,h,1,Cedar);
                if (theme==6 || theme==1)
                {
                    for(int j=0;j<7;j++)
                    {
                        int radius=(7-j)/2;
                        Pad(x,h-3+j,z,radius,radius,j==6 || j%2==1?Snow:Pine);
                    }
                    return;
                }
                for(int a=-3;a<=3;a++) for(int b=-3;b<=3;b++) for(int c=-2;c<=3;c++)
                    if (a*a+b*b+c*c<10+Pick(4)) Put(x+a,h+c,z+b,flower?Blossom:Pine);
            }
            void Well(int x,int z,int size)
            {
                for(int a=-size;a<=size;a++) for(int b=-size;b<=size;b++)
                {
                    int d=a*a+b*b;
                    if (d<=size*size) Put(x+a,1,z+b,d<=(size-1)*(size-1)?Ice:stone);
                }
                Box(x,1,z,1,size+1,1,stone);
                if (size>2) {Pad(x,3,z,1,1,Ice); Put(x,4,z,Frost);}
                Put(x,size+2,z,Sunstone);
            }
            void Square()
            {
                int u=town.Aisle;
                int size=town.Capital?17:town.Hamlet?8:11;
                for(int a=-size;a<=size;a++) for(int b=-size;b<=size;b++)
                    Put(a,0,b,Max(Abs(a),Abs(b))==size?stone:(Abs(a)+Abs(b))%9==0?Sandstone:Pavers);
                Well(0,2,town.Capital?4:2);
                for(int i=0;i<town.Shops;i++)
                {
                    var p=town.Counter(i);
                    int x=p.x-town.x,z=p.z-town.z,side=x<0?-1:1;
                    int left=x-2;
                    Pad(x,0,z,2,3,Parquet);
                    for(int a=-2;a<=2;a+=4) for(int b=-3;b<=3;b+=6)
                        Box(x+a,1,z+b,1,5,1,Cedar);
                    Box(x+side*2,1,z-2,1,2,5,Planks);
                    for(int b=-3;b<=3;b++)
                    {
                        Block hue=(b&1)==0?Wool:i==0?cloth:i==1?Roof:i==2?CoralStone:GlowCap;
                        Box(left,5,z+b,5,1,1,hue);
                        Box(x-1,6,z+b,3,1,1,hue);
                        Put(x-side*2,4,z+b,hue);
                    }
                    for(int b=-2;b<=2;b++) Put(x-side,1,z+b,b==0?Air:Planks);
                    Put(x-side,2,z-2,Lantern); Put(x-side,2,z+2,cloth);
                }
                // Golden approach and clear landing disc for a mounted dragon.
                int l=town.Landing.z-town.z, radius=town.Capital?6:3;
                for(int a=-radius;a<=radius;a++) for(int b=-radius;b<=radius;b++)
                {
                    int d=a*a+b*b;
                    if(d<=radius*radius) Put(a,0,l+b,d>(radius-1)*(radius-1) || Abs(a)+Abs(b)<=1?Sunstone:Parquet);
                }
            }

            void House(int x,int z,int w,int d,int levels,bool turn=false)
            {
                Houses++;
                homes.Add(new Dwelling(x,z,w,d,levels,turn));
                int facing=turn?-1:1;
                int h=levels*5+1;
                Block wall=theme==4?Sandstone:theme==6?Snow:theme==5?Pavers:Pick(3)==0?Sandstone:Wool;
                Block timber=theme==1 || theme==5?Brick:Cedar;
                Block top=theme==0 && Pick(4)==0?Shale:roof;
                Pad(x,0,z,w,d,Parquet);
                for(int a=-w;a<=w;a++) for(int b=-d;b<=d;b++)
                {
                    if (Abs(a)<w && Abs(b)<d) continue;
                    bool post=Abs(a)==w && Abs(b)==d;
                    int stride=Abs(b)==d?a:b;
                    for(int j=1;j<=h;j++)
                    {
                        Block m=post || j%5==1 || stride==0?timber:wall;
                        if (!post && Abs(stride)==2 && (j%5==3 || j%5==4)) m=Ice;
                        if (b==-d*facing && Abs(a)<=1 && j<=3) continue;
                        Put(x+a,j,z+b,m);
                    }
                }
                if (theme==4)
                {
                    Pad(x,h+1,z,w+1,d+1,Sandstone);
                    for(int i=-w;i<=w;i+=2) for(int j=-1;j<=1;j+=2) Put(x+i,h+2,z+j*d,Sandstone);
                    Pad(x,h+2,z,2,2,CoralStone); Pad(x,h+3,z,1,1,CoralStone);
                    Put(x,h+4,z,Sunstone);
                }
                else
                {
                    for(int a=-w-1;a<=w+1;a++)
                    {
                        int rise=w+1-Abs(a);
                        for(int j=1;j<rise;j++) for(int s=-1;s<=1;s+=2)
                            Put(x+a,h+j,z+s*d,a==0?timber:wall);
                        Box(x+a,h+rise,z-d-1,1,1,d*2+3,a==0?accent:top);
                    }
                    if (w>=4) Box(x+w-2,h+2,z+1,1,5,1,Brick);
                }
                int front=z-d*facing;
                for(int s=-1;s<=1;s+=2)
                {
                    Put(x+2*s,2,front-facing,Trellis);
                    Put(x+2*s,4,front-facing,Lantern);
                }
                Box(x-w+1,1,z+d*facing-facing,3,3,1,Bookshelf);
                Put(x+w-1,1,z,Table); Put(x+w-2,1,z+1,Chair);
                Put(x-w+1,1,z,Lamp);
                // Windowsills, shutters and a porch break up the bare timber walls.
                if (w>=4)
                {
                    for(int s=-1;s<=1;s+=2)
                    {
                        Put(x+3*s,3,front-facing,accent);
                        Put(x+3*s,4,front-facing,accent);
                    }
                    if(levels==2)
                    {
                        Box(x-w+1,6,front-facing,2*w-1,1,1,Parquet);
                        Box(x-w+1,7,front-facing,2*w-1,1,1,Fence);
                        Box(x-1,7,front,3,3,1,Air);
                        Put(x,10,front-facing,Sunstone);
                    }
                    else Box(x-1,4,front-facing,3,1,1,roof);
                }
                if(levels==2)
                {
                    for(int a=1-w;a<w;a++) for(int b=1-d;b<d;b++)
                        if(a!=w-1 || b!=d-2) Put(x+a,6,z+b,Parquet);
                    for(int j=1;j<=6;j++) Put(x+w-1,j,z+d-2,Ladder);
                    Put(x,7,z,Lamp);
                }
            }
        }
    }
}
