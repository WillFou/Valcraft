using UnityEngine;
using static UnityEngine.Mathf;

namespace Valcraft
{
    public sealed partial class Valley
    {
        public sealed class Haven
        {
            public Vector3Int square,temple;
            public Labyrinth maze;
            public int style;
            public Vector3Int Person(int role) => square+new Vector3Int(role==0?-3:3,1,-2);
            public Vector3Int Stone(int index)
            {
                int cell=maze.Stones[index];
                return temple+new Vector3Int(Labyrinth.X(cell),1,Labyrinth.Z(cell));
            }
            public Vector3Int Door => temple+new Vector3Int(0,1,-11);
            public Vector3Int Vault => temple+new Vector3Int(0,1,13);
            public Vector3Int Stash => temple+new Vector3Int(13,1,0);
        }

        public readonly Haven[] Havens=new Haven[3];
        public readonly Vector3Int[] Vistas=new Vector3Int[12];
        public readonly Vector3Int[] Aeries=new Vector3Int[2];

        void PlanRoute()
        {
            for (int i=0;i<3;i++)
            {
                int sign=i==1?-1:1;
                int x=StartCell.x+(i==0?Detail(i,0,86)%31-15:sign*135+Detail(i,0,86)%13-6);
                int z=StartCell.y+(i==0?56:-70)+Detail(i,1,86)%15-7;
                int h=i==0?25:25+Detail(i,2,86)%9;
                Havens[i]=new Haven {
                    square=new Vector3Int(x,h,z),
                    temple=new Vector3Int(x+sign*(56+Detail(i,3,86)%14),h,z),
                    maze=new Labyrinth(Detail(x,z,87)),style=Detail(x,z,88)%12
                };
            }
            // Each cluster contains a fall, a sandstone arch and a crystal cavern.
            // Outlying groups sit outside the central route, inside the ring of biome camps.
            for (int i=0;i<Vistas.Length;i++)
            {
                int j=i%3, k=i/3;
                int x=k==0?(j==1?137:0):k==1?-256:k==2?250:(j-1)*100;
                int z=k==0?(j==0?-95:j==1?68:161):k==3?-249:(j-1)*87+96;
                x+=StartCell.x+Detail(i,0,89)%25-12;
                z+=StartCell.y+Detail(i,1,89)%23-11;
                Vistas[i]=new Vector3Int(x,j==0?47+Detail(i,3,89)%14:j==1?33:26,z);
            }
            Aeries[0]=Vistas[0]+new Vector3Int(0,1,6);
            Aeries[1]=Vistas[2]+new Vector3Int(0,1,-4);
        }

        // Distance to the nearest protected footprint, with no lookups of adjacent pages.
        static int Radius(int x,int z,Vector3Int p) => Max(Abs(x-p.x),Abs(z-p.z));
        static int Lane(int x,int z,int x0,int x1,int z0) =>
            Max(Abs(z-z0),Max(Min(x0,x1)-x,x-Max(x0,x1)));
        // The two southern hamlets have a graded path back to spawn.
        int Approach(int x,int z,Haven v,out float t)
        {
            int dx=x-StartCell.x;
            int span=v.square.x-StartCell.x;
            t=Clamp01((float)dx/span);
            int center=StartCell.y+RoundToInt((v.square.z-StartCell.y)*t+4*Sin(t*PI*2));
            return Lane(x,z,StartCell.x,v.square.x,center);
        }
        int Road(int x,int z,Haven v)
        {
            int d=Lane(x,z,v.square.x,v.temple.x,v.square.z-13);
            d=Min(d,Lane(z,x,v.square.z-13,v.square.z,v.square.x));
            if (v==Havens[0])
            {
                int a=StartCell.y+10,b=v.square.z-13;
                int bend=StartCell.x+RoundToInt((v.square.x-StartCell.x)*Clamp01((float)(z-a)/(b-a)));
                d=Min(d,Lane(z,x,a,b,bend));
            }
            else if (Abs(x-StartCell.x)>10) d=Min(d,Approach(x,z,v,out _));
            return d;
        }
        bool RouteReserve(int x,int z,bool plants)
        {
            if (Abs(x-StartCell.x)>310 || Abs(z-StartCell.y)>300) return false;
            int margin=plants?0:6;
            foreach (var v in Havens)
                if (Radius(x,z,v.square)<=14+margin || Radius(x,z,v.temple)<=16+margin ||
                    Road(x,z,v)<=2+margin) return true;
            foreach (var p in Vistas) if (Radius(x,z,p)<=24+margin) return true;
            return false;
        }
        float RouteHeight(int x,int z,float h)
        {
            if (Abs(x-StartCell.x)>310 || Abs(z-StartCell.y)>300) return h;
            for (int i=0;i<Vistas.Length;i++)
            {
                var p=Vistas[i];
                if (Radius(x,z,p)>35) continue;
                int a=x-p.x,b=z-p.z;
                float r=Sqrt(a*a+b*b);
                float ripple=N(x,z,.087f,90)*5;
                float local;
                if (i%3==0)
                {
                    float edge=b+(Abs(a)<5?0:ripple);
                    float shelf=p.y+(Abs(a)<6 && b<=10?0:ripple);
                    float pool=12+SmoothStep(0,1,(r-10+ripple)/11)*12;
                    local=edge>=0?shelf:pool;
                }
                else if (i%3==1)
                {
                    float ravine=Abs(a+Sin(b*.17f)*3+ripple);
                    local=Lerp(18+ripple,p.y+ripple,SmoothStep(0,1,(ravine-6)/5));
                    if (Abs(b)<=3 && Abs(a)<=15) local=Abs(a)<10?18:p.y;
                }
                else
                {
                    local=p.y+SmoothStep(0,1,(25-r+ripple*.5f)/8)*(24+ripple);
                    if (Abs(a)<=4 && b< -14) local=Max(local,p.y);
                }
                h=Lerp(local,h,SmoothStep(0,1,(r-22)/12));
            }
            foreach (var v in Havens)
            {
                int d=Min(Min(Radius(x,z,v.square)-14,Radius(x,z,v.temple)-16),Road(x,z,v)-2);
                if (d>=13) continue;
                float level=v.square.y;
                if (v!=Havens[0] && Approach(x,z,v,out float t)<=d+2)
                    level=Lerp(25,level,SmoothStep(0,1,(t-.15f)/.65f));
                h=Lerp(level,h,SmoothStep(0,1,d/13f));
            }
            return h;
        }

        void StampRoute(int x,int z,int h,Block[] blocks,int start)
        {
            if (Abs(x-StartCell.x)>310 || Abs(z-StartCell.y)>300) return;
            for (int i=0;i<Vistas.Length;i++)
            {
                var p=Vistas[i];
                if (Radius(x,z,p)>23) continue;
                int a=x-p.x,b=z-p.z;
                if (i%3==0)
                {
                    if (b<0 && h<Sea+2) blocks[start+h]=Block.Sand;
                    else if (b>=0 && Abs(a)<=2 && b<6) blocks[start+h]=Block.Moss;
                }
                else if (i%3==1)
                {
                    for (int y=13;y<=h;y++) blocks[start+y]=y%6==0?Block.Brick:Block.Sandstone;
                    if (Abs(b)<=2 && Abs(a)<=10)
                    {
                        int foot=p.y-2-RoundToInt(a*a*.135f);
                        for (int y=Max(h+1,foot);y<=p.y;y++) blocks[start+y]=Block.Sandstone;
                        if (Abs(b)==2 && Abs(a)%5==0) blocks[start+p.y+1]=Block.Lantern;
                    }
                }
                else
                {
                    float r=Sqrt(a*a+b*b);
                    if (r<16 || (Abs(a)<=3 && b<0))
                    {
                        int roof=p.y+Max(6,RoundToInt(19-r*r*.055f));
                        blocks[start+p.y]=Block.Moss;
                        for (int y=p.y+1;y<=roof;y++) blocks[start+y]=Block.Air;
                        if (r>8 && Abs(a)>3 && Detail(x,z,91)%9==0)
                        {
                            int length=2+Detail(x,z,92)%6;
                            for (int j=0;j<length;j++)
                            {
                                blocks[start+roof-j]=j==length-1?Block.Lantern:Block.Ice;
                                blocks[start+p.y+1+j/2]=j<length/2?Block.GlowCap:Block.Sunstone;
                            }
                        }
                    }
                }
            }
            foreach (var p in Aeries)
            {
                int r=Radius(x,z,p);
                if (r<=2) blocks[start+p.y-1]=r==2?Block.Sunstone:Block.Parquet;
                if (r==2 && Abs(x-p.x)==2 && Abs(z-p.z)==2) blocks[start+p.y]=Block.Lantern;
            }
            for (int i=0;i<Havens.Length;i++)
            {
                var v=Havens[i];
                int floor=start+v.square.y;
                int road=Road(x,z,v);
                if (road<=1) blocks[start+h]=Block.Pavers;
                if (road==2 && x%11==0 && z==v.square.z-15) blocks[floor+1]=Block.Lantern;
                if (Radius(x,z,v.square)<=OldVillageRadius) StampTown(i,x-v.square.x,z-v.square.z,blocks,floor);
                if (Radius(x,z,v.temple)<=15) StampMaze(i,x-v.temple.x,z-v.temple.z,blocks,floor);
            }
        }

        void StampTown(int id,int a,int b,Block[] blocks,int ground,int localStyle=-1)
        {
            int style=localStyle<0 ? Havens[id].style : localStyle;
            Block roof=id==0?Block.Roof:id==1?Block.Frost:Block.Moss;
            Block wall=style%3==0?Block.Brick:style%3==1?Block.Planks:Block.Sandstone;
            blocks[ground]=Abs(a)<=4 || Abs(b)<=2?Block.Pavers:Block.Meadow;
            if (Max(Abs(a),Abs(b-3))==1) blocks[ground+1]=Block.Brick;
            if (a==0 && b==3)
            {
                for (int k=1;k<=4;k++) blocks[ground+k]=k==4?Block.Lantern:Block.Sunstone;
            }
            // Gabled houses with corner beams, glazed windows, a loft and a working doorway.
            for (int j=0;j<4;j++)
            {
                int sign=j%2==0?1:-1;
                int cx=8*sign,cz=(j<2?-1:1)*(6+(style+j)%3);
                int u=(a-cx)*sign,w=b-cz;
                if (Abs(u)>4 || Abs(w)>4) continue;
                int height=4+(j+style)%2;
                if (Abs(u)<=3 && Abs(w)<=3)
                {
                    blocks[ground]=Block.Parquet;
                    for (int y=1;y<=height;y++)
                    {
                        if (u==-3 && w==0 && y<=2) continue;
                        if (Abs(u)==3 && Abs(w)==3) blocks[ground+y]=Block.Cedar;
                        else if (Abs(u)==3 || Abs(w)==3)
                            blocks[ground+y]=y==2 && (Abs(w)==1 || Abs(u)==1)?Block.Window:wall;
                        else if (y==height && u==0 && w==0) blocks[ground+y]=Block.Lantern;
                        else if (y==1 && u==2 && w==2) blocks[ground+y]=Block.Bookshelf;
                    }
                }
                int slope=height+1+(4-Abs(w))/2;
                blocks[ground+slope]=roof;
                if (Abs(u)==3) for (int y=height+1;y<slope;y++) blocks[ground+y]=wall;
                if (u==2 && w==-2) for (int y=slope;y<=height+4;y++) blocks[ground+y]=Block.Brick;
            }
            if (b>=-4 && b<=-1 && Abs(a)>=2 && Abs(a)<=4)
            {
                blocks[ground+4]=Abs(a)%2==0?Block.Wool:roof;
                if (b==-1 && Abs(a)==4)
                    for (int y=1;y<4;y++) blocks[ground+y]=Block.Cedar;
            }
            if (Abs(a)==3 && b==-6) blocks[ground+1]=Block.Lantern;
            // Small gardens, differing with the local building plan.
            if (b>=7 && b<=11 && Abs(a)<=2)
            {
                if (Abs(a)==2 || b==11) blocks[ground+1]=Block.Moss;
                else if (Abs(a)==1 && b%2==0) blocks[ground+1]=style%2==0?Block.Blossom:Block.GlowCap;
                else blocks[ground]=Block.Soil;
            }
            if (a==9 && b==0)
            {
                int tower=6+style%4;
                for (int y=1;y<=tower;y++) blocks[ground+y]=y==tower?Block.Lantern:Block.Cedar;
                blocks[ground+tower+1]=roof;
            }
        }

        public static Block Rune(int i) => i==0?Block.Ruby:i==1?Block.Sapphire:Block.Amethyst;
        void StampMaze(int id,int a,int b,Block[] blocks,int ground,Labyrinth remote=null)
        {
            var maze=remote ?? Havens[id].maze;
            bool main=Abs(a)<=10 && Abs(b)<=10;
            bool vault=Abs(a)<=4 && b>10 && b<=15;
            bool secret=a>10 && a<=15 && Abs(b)<=3;
            Block stone=id==0?Block.Brick:id==1?Block.Sandstone:Block.CoralStone;
            if (!(main || vault || secret))
            {
                if (Abs(a)==3 && b==-11)
                    for (int y=1;y<=6;y++) blocks[ground+y]=y==5?Block.Lantern:stone;
                if (Abs(a)<=3 && b==-11) blocks[ground+6]=Block.Sunstone;
                return;
            }
            bool wall=main?maze.Wall(a,b):vault?Abs(a)==4 || b==15:Abs(b)==3 || a==15;
            blocks[ground]=Block.Pavers;
            for (int y=1;y<=5;y++)
            {
                if (wall) blocks[ground+y]=y==4?Block.Shale:stone;
                if (b==10 && Abs(a)<=1 && y<=3) blocks[ground+y]=Block.Trellis;
                if (a==10 && b==0 && y==3) blocks[ground+y]=Block.Moss;
            }
            blocks[ground+5]=Block.Shale;
            if (!wall && ((a%4==0 && b%4==0) || a==13 || b==13))
                blocks[ground+4]=Block.Lantern;
            if (Abs(a)==10 && Abs(b)==10)
                for (int y=6;y<10;y++) blocks[ground+y]=y==9?Block.Lantern:stone;
            for (int i=0;i<3;i++)
                if (a==Labyrinth.X(maze.Stones[i]) && b==Labyrinth.Z(maze.Stones[i]))
                    blocks[ground+1]=Rune(i);
            if ((a==0 && b==13) || (a==13 && b==0)) blocks[ground+1]=Block.Chest;
        }

        public bool IsLocked(Vector3Int p) => InSettlement(p) || RoadProtected(p) || ReservedCell(p);

        // Existing machines still need collision checks when loading a pre-protection save.
        internal bool ReservedCell(Vector3Int p)
        {
            if (BlackrockCell(p)) return true;
            if (Devices!=null && Devices.Guards(p)) return true;
            foreach (var v in Havens)
            {
                int y=p.y-v.temple.y;
                if (y<0 || y>9) continue;
                int a=p.x-v.temple.x,b=p.z-v.temple.z;
                if ((Abs(a)<=10 && Abs(b)<=10) || (Abs(a)<=4 && b>=-11 && b<=15) ||
                    (a>=10 && a<=15 && Abs(b)<=3)) return true;
                if (y<=4 && Abs(p.x-v.square.x)<=4 && Abs(p.z-v.square.z+2)<=2) return true;
            }
            foreach (var p0 in Aeries)
                if (Radius(p.x,p.z,p0)<=2 && p.y>=p0.y-1 && p.y<=p0.y+2) return true;
            return false;
        }
        public void OpenPassages(int id)
        {
            var t=Havens[id].temple;
            for (int j=1;j<=3;j++)
            for (int i=-1;i<=1;i++)
            {
                Unseal(t+new Vector3Int(i,j,10));
                Unseal(t+new Vector3Int(10,j,i));
            }
        }
        void Unseal(Vector3Int p)
        {
            Remember(p,Index(p.x,p.y,p.z),Block.Air);
            Page(p.x,p.z).UpdateTop(p.x,p.z);
        }
    }
}
