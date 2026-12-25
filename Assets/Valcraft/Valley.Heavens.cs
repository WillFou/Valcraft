using UnityEngine;
using static UnityEngine.Mathf;

namespace Valcraft
{
    // Zero is the original geometry. A missing field must never move a player's builds.
    public enum SkyLayout { Classic=0, Wide=1, Rescue=2, Realms=3 }

    public sealed partial class Valley
    {
        public const int Isles=7;
        public readonly SkyLayout Layout;
        public readonly Vector3Int[] Outposts=new Vector3Int[Isles];
        public Vector3Int Peak(int id) => id==OriginId ? Origins : id<Isles ? Peaks[id] : Outposts[id-Isles];
        public Vector3Int Destination(int i) => HasHavens ? Outposts[i] : Peaks[i];
        public static readonly string[] DistantHavens={"Verger des lucioles","Falaises de verre","Dunes d’aurore",
            "Aiguilles d’orage","Lagon des nuages","Bois de minuit","Phare des couleurs"};
        public string DestinationName(int i) => HasHavens ? DistantHavens[i] : IslandNames[i];
        public readonly Vector3Int[] Peaks=new Vector3Int[Isles];
        public static readonly int[] Radii={39,33,35,34,37,35,46};
        public static readonly string[] IslandNames={"Jardins suspendus","Pics de cristal","Forge du soleil",
            "Royaume des tempêtes","Mer des brumes","Sanctuaire lunaire","Citadelle éternelle"};
        static readonly Block[] Caps={Block.Meadow,Block.Polar,Block.Sandstone,Block.Shale,Block.Moss,Block.Snow,Block.Parquet};
        static readonly Block[] Gems={Block.Blossom,Block.Ice,Block.Magma,Block.Sapphire,Block.CoralStone,Block.Amethyst,Block.Sunstone};

        internal static Block IslandGem(int i) => Gems[i%Isles];

        void PlanHeavens()
        {
            // The first garden faces the meadow. The vertical take-off lane above home is empty.
            int[] dx={0,137,208,157,-22,-161,72};
            int[] dz={104,156,24,-124,-174,-30,-24};
            int[] h={219,241,233,263,225,249,277};
            for (int i=0;i<Isles;i++)
                Peaks[i]=new Vector3Int(MeadowCentre.x+dx[i]+Detail(i,17,52)%11-5,h[i],
                    MeadowCentre.y+dz[i]+Detail(i,22,32)%11-5);
            if (Layout==SkyLayout.Classic) return;
            HasHavens=Layout==SkyLayout.Rescue;
            PlanDistant(HasHavens);
        }

        void PlanDistant(bool extra)
        {
            // Keep each route recognisable, with eight orientations and a small seeded displacement.
            int[] east={0,2030,3400,1880,-700,-3040,-3480};
            int[] north={1050,1820,-260,-2580,-3090,-1100,2650};
            int orientation=Detail(23,11,71)%8;
            for (int i=0;i<Isles;i++)
            {
                int x=east[i],z=north[i];
                if (extra) { x=x*3/2; z=z*3/2; }
                if ((orientation&4)!=0) x=-x;
                for (int j=0;j<(orientation&3);j++) (x,z)=(z,-x);
                var p=new Vector3Int(MeadowCentre.x+x+Detail(i,8,74)%193-96,Peaks[i].y,
                    MeadowCentre.y+z+Detail(i,13,75)%193-96);
                if (extra) Outposts[i]=p; else Peaks[i]=p;
            }
        }

        public int UpperIsland(int x,int z,int margin=0) => FindIsland(Peaks,x,z,margin);
        int AnyIsland(int x,int z,int margin=0)
        {
            int id=UpperIsland(x,z,margin);
            if (id>=0 || !HasHavens) return id;
            int extra=FindIsland(Outposts,x,z,margin);
            return extra<0 ? -1 : Isles+extra;
        }

        int FindIsland(Vector3Int[] points,int x,int z,int margin)
        {
            for (int i=0;i<Isles;i++)
            {
                int dx=x-points[i].x,dz=z-points[i].z,r=(points==Peaks?RealmRadius(i):Radii[i])+margin;
                if (Abs(dx)<=r && Abs(dz)<=r && dx*dx+dz*dz<=r*r) return i;
            }
            if (points==Peaks && Layout==SkyLayout.Realms)
            {
                int dx=x-Peaks[0].x-174,dz=z-Peaks[0].z-36,r=20+margin;
                if (Abs(dx)<=r && Abs(dz)<=r && dx*dx+dz*dz<=r*r) return 0;
            }
            return -1;
        }

        // All coordinates are sampled identically on either side of a sector boundary.
        // Scattered smaller islands also have a deterministic owner, independent of load order.
        internal bool SkyBounds(int x,int z,out int id,out int bottom,out int top,out Block cap)
        {
            if (HasNoirecime && Abs(x-Noirecime.x)<=96 && Abs(z-Noirecime.z)<=96 &&
                NoirecimeBounds(x-Noirecime.x,z-Noirecime.z,out bottom,out top,out cap))
            {
                id=NoirecimeId;
                return true;
            }
            if (OriginsVisible && Abs(x-Origins.x)<=58 && Abs(z-Origins.z)<=58 &&
                OriginBounds(x,z,out bottom,out top,out cap))
            {
                id=OriginId;
                return true;
            }
            id=AnyIsland(x,z);
            int r,cx,cz,y;
            if (id>=0)
            {
                var p=Peak(id);
                r=id<Isles?RealmRadius(id):Radii[id-Isles]; cx=p.x; cz=p.z; y=p.y;
                if (id<Isles && Layout==SkyLayout.Realms)
                    return RealmBounds(id,x-cx,z-cz,r,y,out bottom,out top,out cap);
            }
            else
            {
                int a=x>>7,b=z>>7;
                cx=a*128+29+Detail(a,b,62)%70;
                cz=b*128+29+Detail(a,b,63)%70;
                r=8+Detail(a,b,64)%10;
                top=bottom=0; cap=Block.Air;
                if (Abs(x-cx)>r || Abs(z-cz)>r || (Layout==SkyLayout.Wide || Layout==SkyLayout.Realms ? Detail(a,b,65)%8!=1 : Detail(a,b,65)%4==0) ||
                    AnyIsland(cx,cz,23)>=0 || MeadowReserve(cx,cz,20) ||
                    (Abs(cx-StartCell.x)<36 && Abs(cz-StartCell.y)<36)) return false;
                y=218+Detail(a,b,66)%60;
            }
            int u=x-cx,v=z-cz;
            float d=Sqrt(u*u+v*v);
            float edge=r*(.897f+.050f*Sin(u*.25f+v*.14f)+.048f*Cos(v*.3f-u*.08f))-d;
            top=bottom=0; cap=Block.Air;
            if (edge<=0) return false;
            float bump=d<14 || id<0 ? 0 : (Sin(x*.26f)+Cos(z*.27f))*1.65f;
            top=y+RoundToInt(bump);
            bottom=y-4-RoundToInt(edge*.54f)-Detail(x,z,54)%3;
            cap=id<0?Block.Meadow:Caps[id%Isles];
            if (id>=0 && d<11 && (Abs(u)<=1 || Abs(v)<=1 || d>8))
                cap=d<2?Block.Sunstone:Block.Pavers;
            return true;
        }

        void FillSky(Sector sector,int left,int back)
        {
            for (int x=left;x<left+Chunk;x++)
            for (int z=back;z<back+Chunk;z++)
            {
                if (!SkyBounds(x,z,out int id,out int bottom,out int top,out var cap)) continue;
                int slot=Slot(x,z);
                int seed=Detail(x,z,88);
                if (id==NoirecimeId)
                {
                    NoirecimeColumn(sector,slot,x-Noirecime.x,z-Noirecime.z,bottom,top,cap,seed);
                    continue;
                }
                Block gem=id<0?Block.GlowCap:IslandGem(id);
                for (int y=bottom;y<top;y++)
                {
                    bool vein=(seed%13==0 && y<bottom+4);
                    sector.Put(slot,y,vein?gem:y>=top-2?Block.Soil:Block.Shale);
                }
                sector.Put(slot,top,cap);
                if (id<0)
                {
                    if (seed%55==0) sector.Put(slot,top+1,gem);
                    continue;
                }
                var centre=Peak(id);
                int u=x-centre.x,v=z-centre.z,a=Abs(u),b=Abs(v);
                if (id<Isles && Layout==SkyLayout.Realms && Max(a,b)>11)
                {
                    RealmColumn(sector,slot,id,u,v,top,seed,gem);
                    continue;
                }
                void Stack(int low,int high,Block material)
                {
                    for (int h=low;h<=high;h++) sector.Put(slot,top+h,material);
                }
                if (id==OriginId)
                {
                    FillOrigins(sector,slot,u,v,top,seed);
                    continue;
                }
                if (id>=Isles)
                {
                    // The seven lost nurseries have an open landing pad with a ring of lights.
                    // Everything above the pad remains clear for the baby and the rider.
                    int kind=id-Isles,outer=Max(a,b),inner=Min(a,b);
                    if (outer<=11)
                    {
                        if (outer==7 && inner>1) sector.Put(slot,top,inner%3==0?Block.Sunstone:gem);
                        if (outer==9 && inner==9) { Stack(1,3,Block.Parquet); Stack(4,4,gem); }
                        continue;
                    }
                    if (kind==6 && outer<=21 && inner>=16)
                    {
                        int rise=24-Max(Abs(a-18),Abs(b-18))*4;
                        Stack(1,rise,Block.Brick); Stack(rise+1,rise+3,gem);
                        continue;
                    }
                    if (kind==0 || kind==4 || kind==5)
                    {
                        int tx=(u+60)%11-5,tz=(v+60)%11-5;
                        int d2=tx*tx+tz*tz;
                        if (d2<=14 && Max(Abs(u-tx),Abs(v-tz))>=13)
                        {
                            int crown=centre.y+7+kind-top;
                            if (d2==0) Stack(1,crown,Block.Cedar);
                            Stack(crown-1,crown+3-d2/4,gem);
                            if (d2==10) Stack(crown-2,crown-2,Block.Sunstone);
                        }
                        else if (seed%11==0) Stack(1,1,Block.GlowCap);
                    }
                    else
                    {
                        int dx=(a+5)%10-5,dz=(b+5)%10-5;
                        int rise=8+kind*2+Detail(a-dx,b-dz,27)%5-(dx*dx+dz*dz);
                        if (rise>0) { Stack(1,rise,gem); if (dx==0 && dz==0) Stack(rise+1,rise+2,Block.Sunstone); }
                    }
                    continue;
                }
                // A free centre and four entrances. Pillars form a recognisable gateway in flight.
                if (a<=11 && b<=11)
                {
                    int r=Max(a,b);
                    if (r==9 && Min(a,b)==4)
                    {
                        Stack(1,id==6?12:6,Block.Sandstone);
                        Stack(id==6?13:7,id==6?14:8,gem);
                    }
                    if (r==9 && Min(a,b)<4) Stack(id==6?12:6,id==6?12:6,Block.Sunstone);
                    continue;
                }
                if (id==6 && Max(a,b)<=21)
                {
                    int edge=Max(a,b),inner=Min(a,b);
                    if (edge>=17 && inner>=17)
                    {
                        int rise=18-Max(Abs(a-19),Abs(b-19))*2;
                        Stack(1,rise,Block.Brick); Stack(rise+1,rise+2,Block.Sunstone);
                    }
                    else if (edge==19 && inner>3)
                    {
                        Stack(1,6+inner%2,Block.Sandstone);
                        if (inner%4==0) Stack(8,8,Block.Sunstone);
                    }
                    continue;
                }
                if (id==0 || id==4 || id==5)
                {
                    // Grouped crowns use the same local origin for every column.
                    int tx=(u+5+55)%11-5,tz=(v+5+55)%11-5;
                    if (tx*tx+tz*tz<=10 && Max(Abs(u-tx),Abs(v-tz))>=14)
                    {
                        int crown=Peaks[id].y+9;
                        if (tx==0 && tz==0) Stack(1,crown-top,Block.Cedar);
                        Stack(crown-top-1,crown-top+2-(tx*tx+tz*tz)/4,gem);
                    }
                    else if (seed%14==0) Stack(1,1,Block.GlowCap);
                }
                else
                {
                    int dx=(a+4)%9-4,dz=(b+4)%9-4;
                    int rise=11+Detail(a-dx,b-dz,27)%6-(dx*dx+dz*dz)*2;
                    if (rise>0) Stack(1,rise,gem);
                    else if (seed%15==0) Stack(1,1,Block.Sunstone);
                }
            }
        }
    }
}
