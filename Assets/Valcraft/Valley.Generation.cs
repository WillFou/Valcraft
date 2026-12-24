using UnityEngine;
using static UnityEngine.Mathf;

namespace Valcraft
{
    // WORLDGEN-001: sampled in absolute coordinates. No mutable PRNG and no sector-order dependence.
    public sealed partial class Valley
    {
        public const int GenerationVersion=54, DefaultSeed=32001;
        public Vector2Int StartCell { get; private set; }
        public Vector3Int MineEntrance { get; private set; }
        public Vector3Int NestSite { get; private set; }
        public readonly Vector3Int[] Shrines=new Vector3Int[4];
        public readonly Vector3Int[] TreasureSites=new Vector3Int[3];
        Vector2Int mine;
        readonly Vector3Int[] sky=new Vector3Int[4];

        readonly int[] saltX=new int[100],saltZ=new int[100];
        public int Detail(int x,int z,int salt)
        {
            return Hash(x ^ saltX[salt],z ^ saltZ[salt]);
        }
        float N(int x,int z,float scale,int salt)
        {
            // Distinct salts select separate, continuous fields. Signed seeds are supported.
            return PerlinNoise(shiftX*.071f+salt*13.71f+x*scale,
                shiftZ*.073f+salt*19.13f+z*scale)-.5f;
        }
        float Distance(int x,int z,Vector2Int p)
        {
            float a=x-p.x,b=z-p.y;
            return Sqrt(a*a+b*b);
        }
        void PlanWorld()
        {
            for (int i=0;i<saltX.Length;i++) { saltX[i]=Hash(Seed,i); saltZ[i]=Hash(i,Seed); }
            StartCell=new Vector2Int(96+Detail(0,0,1)%73-36,48+Detail(0,0,2)%73-36);
            PlanStartingSites();
            mine=StartCell+new Vector2Int(-44,24+Detail(0,0,3)%15);
            Spawn=new Vector3(StartCell.x+.5f,26.01f,StartCell.y+.5f);
            MineEntrance=new Vector3Int(mine.x,25,mine.y-13);
            // Rotate the guaranteed aerial landmarks as a group, with ample horizontal clearance.
            float angle=Detail(0,0,4)*(.000001f);
            for (int i=0;i<sky.Length;i++)
            {
                float a=angle+i*PI*.5f;
                int radius=i==0?64:108;
                int x=StartCell.x+RoundToInt(radius*Cos(a)),z=StartCell.y+RoundToInt(radius*Sin(a));
                // Keep the entire sky clear above the building meadow.
                if (MeadowReserve(x,z,11))
                {
                    x=StartCell.x+RoundToInt(76*Cos(a));
                    z=StartCell.y+RoundToInt(76*Sin(a));
                }
                int y=108+Detail(x,z,5)%7;
                sky[i]=new Vector3Int(x,y,z);
                if (i>0) Shrines[i]=sky[i]+Vector3Int.up;
            }
            NestSite=sky[0]+Vector3Int.up;
            TreasureSites[0]=new Vector3Int(StartCell.x,26,StartCell.y+5);
            TreasureSites[1]=new Vector3Int(mine.x,25,mine.y+3);
            TreasureSites[2]=NestSite+new Vector3Int(3,0,0);
        }

        public int Relief(int x,int z) => Relief(x,z,out _);

        public int Relief(int x,int z,out Landscape form)
        {
            float land=Country(x,z,out form,out var water);
            float spawnDistance=Distance(x,z,StartCell);
            land=HomeValley(x,z,land,spawnDistance,ref form,ref water);
            land=OceanHeight(x,z,land,ref water);
            // The authored route has priority over the regional relief.
            float beforeRoute=land;
            land=RouteHeight(x,z,land);
            if (land<15.5f && beforeRoute>=15.5f) water=Landscape.Lake;
            for (int i=0;i<Centers.Length;i++)
                land=Lerp(i==1?42:25,land,SmoothStep(0,1,(Distance(x,z,Landing(i))-5)/13));
            int northX=x-Centers[2].x,northZ=z-Centers[2].y;
            if (Abs(northX)<64 && Abs(northZ)<80)
            {
                float basinDistance=Min(Sqrt(northX*northX+northZ*northZ)-26,
                    Sqrt(northX*northX+(northZ-32)*(northZ-32))-24);
                float blend=SmoothStep(0,1,basinDistance/21f);
                land=Lerp(Winter.Floor,land,blend);
            }
            land=Lerp(25,land,SmoothStep(0,1,(spawnDistance-11)/17));
            // Seeded drift mine: smooth mound with a level walk-in approach.
            float m=Distance(x,z,mine);
            float mound=24+17*SmoothStep(0,1,(18-m)/9);
            land=Lerp(mound,land,SmoothStep(0,1,(m-18)/10));
            if (!OriginalLand(x,z)) land=FrontierHeight(x,z,land,ref form,ref water);
            int town=TownAt(x,z);
            if (town>=0) land=TownHeight(Towns[town],x,z,land,ref form,ref water);
            int h=Clamp(RoundToInt(land),3,95);
            if (h<Sea-1) form=water;
            else if (h<=Sea+1) form=Landscape.Shore;
            else if (h>=70) form=Landscape.Summit;
            else if (h>=53) form=Landscape.Mountain;
            else if (h>=36) form=Landscape.Hill;
            return h;
        }

        bool Reserved(int x,int z)
        {
            if (!OriginalLand(x,z) && (NearTown(x,z,26) || FindOutpost(x,z,37,out _))) return true;
            if (MeadowReserve(x,z,18) || Distance(x,z,FishingPond)<39 || Distance(x,z,StarterWood)<26 ||
                (Abs(x-StartCell.x)<180 && Abs(z-StartCell.y)<100 && (WalkDistance(x,z)<16 || BankDistance(x,z)<12)) ||
                OceanZone(x,z) || RouteReserve(x,z,false) || Distance(x,z,StartCell)<29 || Distance(x,z,mine)<30) return true;
            foreach (var c in Centers) if (Distance(x,z,c)<55) return true;
            if (Distance(x,z,Centers[1]+new Vector2Int(32,32))<25) return true;
            for (int i=0;i<Centers.Length;i++) if (Distance(x,z,Landing(i))<20) return true;
            foreach (var p in sky) if (Max(Abs(x-p.x),Abs(z-p.z))<26) return true;
            return false;
        }
        // Floor division (unlike /, it also tiles negative coordinates without gaps).
        static int Tile(int a,int size) => a>=0?a/size:(a+1)/size-1;
        bool Ruin(int x,int z,out Vector2Int center,out int floor)
        {
            int tx=Tile(x,96),tz=Tile(z,96);
            center=new Vector2Int(tx*96+24+Detail(tx,tz,81)%49,tz*96+24+Detail(tx,tz,82)%49);
            floor=0;
            if (Max(Abs(x-center.x),Abs(z-center.y))>4 || Detail(tx,tz,83)%3!=0 ||
                Reserved(center.x,center.y)) return false;
            floor=Relief(center.x,center.y);
            if (floor<Sea+3 || floor>=70) return false;
            return true;
        }
        bool Protected(int x,int z)
        {
            if (!OriginalLand(x,z) && (NearTown(x,z,3) || FindOutpost(x,z,18,out _))) return true;
            if (Distance(x,z,Centers[2])<25 || Distance(x,z,Centers[2]+new Vector2Int(0,32))<20) return true;
            if (OpenGround(x,z) || OceanZone(x,z) || RouteReserve(x,z,true) || Distance(x,z,StartCell)<8 || Distance(x,z,mine)<20) return true;
            for (int i=0;i<Centers.Length;i++) if (Distance(x,z,Landing(i))<8) return true;
            return Ruin(x,z,out _,out _);
        }

        bool CaveBand(int x,int z,int h,out int floor,out int roof)
        {
            float ribbon=Abs(N(x,z,.027f,31)+N(x,z,.072f,32)*.22f);
            floor=Max(Sea+1,19+RoundToInt(N(x,z,.015f,33)*15));
            roof=floor+3+RoundToInt(6*Clamp01(1-ribbon/.065f));
            // Keep a roof under low meadows. Caves still open on higher slopes.
            if (h<34) roof=Min(roof,h-2);
            return ribbon<.065f && roof>=floor+2 && h>=floor+1 && !OpenGround(x,z) && !Reserved(x,z);
        }

        bool SurfaceIntact(int x,int z,int h) =>
            !CaveBand(x,z,h,out _,out int roof) || h>roof;

        void GenerateColumn(int x,int z,int h,Block cap,Block[] blocks,int start)
        {
            int ox=x-mine.x,oz=z-mine.y;
            bool mineArea=Abs(ox)<=9 && oz>=-16 && oz<=9;
            bool tunnel=CaveBand(x,z,h,out int cave,out int roof);
            for (int y=0;y<=h;y++)
            {
                Block b=y==h?cap:y<h-3||cap==Block.Magma?Block.Shale:cap==Block.Meadow?Block.Soil:cap;
                if (y>1 && y<h-3 && b==Block.Shale)
                {
                    int ore=Detail(x>>1,(z>>1)+y/2*109,41);
                    if (ore%91==0 && Detail(x+y*31,z,42)%4!=0)
                        b=ore%11==0 && y<26?Block.Diamond:(Block)((int)Block.Ruby+ore%3);
                }
                if (tunnel && y>=cave && y<=roof) b=Block.Air;
                blocks[start+y]=b;
            }
            // Guaranteed accessible mine, including dry, walkable chamber and four natural gems.
            if (mineArea)
            {
                bool corridor=Abs(ox)<=2 && oz<=2;
                bool chamber=Abs(ox)<=7 && oz>=-4 && oz<=7;
                if (corridor || chamber)
                {
                    blocks[start+24]=Block.Pavers;
                    for (int y=25;y<=(oz<-9?Max(30,h):30);y++) blocks[start+y]=Block.Air;
                    if (Abs(ox)==2 && oz< -4 && oz%4==0) blocks[start+29]=Block.Lantern;
                    if (chamber && ox==6 && oz>=-3 && oz<=3 && oz%2!=0)
                        blocks[start+25]=(Block)((int)Block.Ruby+(oz+3)/2);
                }
            }

            int dx=x-Centers[2].x,dz=z-Centers[2].y;
            if (Abs(dx)<=17 && dz>=20 && dz<=46)
                Winter.Carve(dx,dz,phase,Detail(x,z,96),blocks,start);
            // Group stone spires into small seeded ridges beyond the protected lake.
            long radial=(long)dx*dx+(long)dz*dz;
            if (radial>65*65 && radial<148*148 && cap==Block.Snow && h>=36 && !Protected(x,z))
            {
                float ridge=N(x,z,.067f,98)+.24f*N(x,z,.18f,96);
                int rise=Clamp(RoundToInt((ridge-.16f)*26),0,9);
                if (rise>1)
                {
                    for (int j=1;j<rise;j++) blocks[start+h+j]=Block.Shale;
                    blocks[start+h+rise]=Block.Snow;
                }
            }
            StampRoute(x,z,h,blocks,start);
            StampOcean(x,z,h,blocks,start);
            if (!OriginalLand(x,z)) FrontierStamp(x,z,h,blocks,start);
            int town=TownAt(x,z);
            if (town>=0 && NearTown(x,z,0)) Model(town).Stamp(x,z,blocks,start);
            // Grid-based islands fit within their owner tile: no lookup or mutations in neighbors.
            if (GridIsland(Tile(x,112),Tile(z,112),out var island,out int radius))
                IslandColumn(x,z,island.x,island.z,island.y,radius,-1,blocks,start);
            for (int i=0;i<sky.Length;i++)
            {
                var p=sky[i];
                IslandColumn(x,z,p.x,p.z,p.y,i==0?9:8,i,blocks,start);
            }
            if (Ruin(x,z,out var ruin,out int floor))
            {
                int a=x-ruin.x,b=z-ruin.y;
                for (int y=Min(h,floor);y<=floor;y++) blocks[start+y]=Block.Pavers;
                for (int y=floor+1;y<=Max(h,floor+5);y++) blocks[start+y]=Block.Air;
                if (Max(Abs(a),Abs(b))==4 && !(b==-4 && Abs(a)<=1))
                {
                    int height=Abs(a)==4 && Abs(b)==4?4:1+Detail(x,z,84)%3;
                    for (int y=1;y<=height;y++) blocks[start+floor+y]=Block.Brick;
                    if (height==4) blocks[start+floor+5]=Block.Lantern;
                }
                if (a==0 && b==0) blocks[start+floor+1]=Block.Chest;
            }
        }

        // A single island layout and cross-section for both voxels and the distant silhouette.
        internal bool GridIsland(int tx,int tz,out Vector3Int p,out int radius)
        {
            int cx=tx*112+24+Detail(tx,tz,51)%65,cz=tz*112+24+Detail(tx,tz,52)%65;
            radius=6+Detail(tx,tz,53)%9;
            p=new Vector3Int(cx,118+Detail(tx,tz,55)%12,cz);
            return Detail(tx,tz,54)%3==0 && !Reserved(cx,cz);
        }

        internal bool IslandBounds(int x,int z,int cx,int cz,ref int y,int r,int special,out int bottom,out float depth)
        {
            bottom=0;
            depth=0;
            int a=x-cx,b=z-cz;
            if (Abs(a)>r || Abs(b)>r) return false;
            float d=Sqrt(a*a+b*b);
            depth=r-d+N(x,z,.23f,61)*1.6f;
            if (special<0)
            {
                float direction=Atan2(b,a);
                float twist=(Detail(cx,cz,97)%628)*.01f;
                float rim=.83f+.13f*Sin(direction*3+twist)+.085f*Cos(direction*5-twist);
                depth=Max(3.2f-d,r*rim-d+N(x,z,.23f,61)*1.8f);
                if (d>3 && depth>1.5f) y+=RoundToInt(1.7f*Sin(direction*2+twist));
            }
            if (depth<=0) return false;
            float keel=special<0 ? 1.1f+.35f*Sin(a*.69f+b*.35f+phase) : 1.12f;
            bottom=y-Max(1,RoundToInt(depth*keel));
            return true;
        }

        void IslandColumn(int x,int z,int cx,int cz,int y,int r,int special,Block[] blocks,int start)
        {
            if (!IslandBounds(x,z,cx,cz,ref y,r,special,out int bottom,out float depth)) return;
            int a=x-cx,b=z-cz;
            for (int j=bottom;j<=y;j++)
                if (blocks[start+j]==Block.Air)
                    blocks[start+j]=j==y?Block.Meadow:j==y-1?Block.Soil:j==bottom && depth>r*.6f && (special>=0 || Detail(x,z,98)%5==0)?Block.Sunstone:Block.Shale;
            if (special>0)
            {
                if (b==2 && Abs(a)==3)
                    for (int j=1;j<=5;j++) blocks[start+y+j]=j==4?Block.Lantern:Block.Pavers;
                if (b==2 && Abs(a)<=3) blocks[start+y+6]=special==1?Block.Roof:special==2?Block.Ice:Block.Frost;
                if (a==0 && b==0) blocks[start+y]=Block.Parquet;
            }
            // Keep the nest and quest chest area clear, decorate other islands with a rooted tree.
            if (special==-1)
            {
                int d2=a*a+b*b;
                if (d2==0) for (int j=1;j<=5;j++) blocks[start+y+j]=Block.Cedar;
                if (d2<=5) blocks[start+y+6]=Block.Blossom;
                if (d2<=2) blocks[start+y+7]=Block.Blossom;
            }
        }

        void FillNaturalChest(Chest chest)
        {
            int wreckId=WreckAt(chest.position);
            if (wreckId>=0)
            {
                chest.stock[(int)Block.Diamond]=1;
                chest.stock[(int)Block.Ruby+wreckId]=3;
                chest.stock[(int)Block.Lantern]=5;
                chest.stock[(int)Block.Planks]=9;
                return;
            }
            for (int i=0;i<Havens.Length;i++)
            {
                if (chest.position==Havens[i].Vault)
                {
                    chest.stock[(int)Block.Roost]=1;
                    chest.stock[(int)Block.Apple]=5;
                    chest.stock[(int)Rune(i)]=2;
                    return;
                }
                if (chest.position==Havens[i].Stash)
                {
                    chest.stock[(int)Block.Diamond]=1;
                    chest.stock[(int)Block.Sunstone]=5;
                    chest.stock[(int)Block.Wool]=6;
                    return;
                }
            }
            if (FindOutpost(chest.position.x,chest.position.z,16,out var place))
            {
                chest.stock[(int)Block.Diamond]=place.kind==Place.Dungeon?3:1;
                chest.stock[(int)Block.Sunstone]=2;
                chest.stock[(int)Block.Apple]=5;
            }
            int h=Detail(chest.position.x,chest.position.z,85);
            chest.stock[(int)Block.Planks]=4+h%7;
            chest.stock[(int)Block.Lantern]=2;
            chest.stock[(int)Block.Ruby+h%4]=1;
        }
    }
}
