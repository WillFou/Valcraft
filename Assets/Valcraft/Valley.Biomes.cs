using UnityEngine;
using static UnityEngine.Mathf;

namespace Valcraft
{
    public sealed partial class Valley
    {
        public readonly int Seed;
        public readonly Vector2Int[] Centers=new Vector2Int[5];
        int shiftX,shiftZ;
        float phase;

        void PlaceRegions()
        {
            shiftX=1000+Hash(Seed,13)%19000;
            shiftZ=1000+Hash(Seed,83)%19000;
            phase=Hash(Seed,27)%6283*.001f;
            for (int i=0;i<Centers.Length;i++)
            {
                float angle=phase+i*PI*.4f+(Hash(Seed,i)%100-50)*.002f;
                int radius=i==4?805:435+Hash(Seed,100+i)%205;
                Centers[i]=new Vector2Int(96+RoundToInt(radius*Cos(angle)),96+RoundToInt(radius*Sin(angle)));
            }
        }

        public int Region(int x,int z)
        {
            int town=TownAt(x,z);
            if (town>=0 && !Towns[town].Capital && NearTown(x,z,14)) return Towns[town].RegionId;
            for (int i=0;i<Centers.Length;i++)
            {
                int dx=x-Centers[i].x,dz=z-Centers[i].y;
                if (Abs(dx)<=164 && Abs(dz)<=164 && dx*dx+dz*dz<=164*164) return i;
            }
            if (MoonGrove(x,z)) return 3;
            if (Distance(x,z,StartCell)<205) return -1;
            float heat=N(x,z,.0037f,21),wet=N(x,z,.0045f,22);
            if (heat>.184f && wet<.04f) return 0;
            if (N(x,z,.006f,23)>.227f && heat>.02f) return 1;
            if (heat<-.244f) return 2;
            if (wet>.13f) return 3;
            if (wet<-.172f && heat>.05f) return 4;
            return -1;
        }

        float BiomeHeight(int x,int z,float land,float fine)
        {
            for (int i=0;i<Centers.Length;i++)
            {
                int a=x-Centers[i].x,b=z-Centers[i].y;
                if (Abs(a)>206 || Abs(b)>206) continue;
                int square=a*a+b*b;
                if (square>206*206) continue;
                float r=Sqrt(square), h;
                switch (i)
                {
                    case 0:
                        float dunes=29+fine+5*Sin(a*.106f+Sin(b*.055f)*2);
                        h=Lerp(11,dunes,SmoothStep(0,1,(r-10)/22));
                        break;
                    case 1:
                        h=Max(28,114-r*.85f)+fine*1.35f+N(x,z,.023f,39)*Min(r*.18f,9);
                        h=Lerp(87,h,SmoothStep(0,1,(r-12)/7));
                        break;
                    case 2:
                        float crest=Abs(N(x,z,.010f,39));
                        h=Lerp(32,68+fine*4-crest*67+11*Cos(a*.029f+fine*.22f),Ease((r-20)/67));
                        break;
                    case 3:
                        h=28+fine*1.4f+8*N(x,z,.013f,40);
                        break;
                    default:
                        float tide=N(x,z,.026f,40)*33+N(x,z,.063f,39)*9;
                        float island=Max(0,1-(r+tide)/58);
                        for (int k=0;k<6;k++)
                        {
                            float t=k*PI/3+phase+(Detail(k,0,43)%51-25)*.01f;
                            float dist=85+Detail(k,0,44)%45;
                            float dx=a-dist*Cos(t),dz=b-dist*Sin(t);
                            float radius=34+Detail(k,0,45)%30;
                            island=Max(island,1-(Sqrt(dx*dx+dz*dz)+tide)/radius);
                        }
                        h=7+island*25+fine+Max(0,1-r/42)*4;
                        break;
                }
                return Lerp(land,h,SmoothStep(0,1,(206-r)/50));
            }
            return land;
        }

        Block SurfaceBlock(int x,int z,int h,Block fallback)
        {
            if (h<Sea+2) return Block.Sand;
            if (MeadowReserve(x,z,3) || Distance(x,z,StartCell)<18 || Distance(x,z,mine)<20) return Block.Meadow;
            for (int j=0;j<Centers.Length;j++) if (Distance(x,z,Landing(j))<7 && j!=2) return Block.Meadow;
            int id=Region(x,z);
            if (id<0) return fallback;
            int a=x-Centers[id].x,b=z-Centers[id].y;
            switch (id)
            {
                case 0: return Block.Sand;
                case 1:
                    if ((long)a*a+(long)b*b<225 || Abs(a+6*Sin(b*.12f))<2 && Abs(b)<100 ||
                        Abs(b-5*Sin(a*.19f))<2 && Abs(a)<86) return Block.Magma;
                    return Block.Shale;
                case 2: return Winter.Frozen(a,b,phase) ? Block.Polar : Block.Snow;
                case 3: return Block.Meadow;
                default: return h<=20 ? Block.Sand : Block.Meadow;
            }
        }

        sealed partial class Sector
        {
            void Plant(Valley world,int id,int x,int h,int z,int left,int bottom,int seed)
            {
                void Place(int a,int y,int b,Block type)
                {
                    if (world.Protected(a,b) || a<left || a>=left+Chunk || b<bottom || b>=bottom+Chunk || y>=Height) return;
                    int slot=Slot(a,b)+y;
                    if (blocks[slot]!=Block.Air) return;
                    blocks[slot]=type;
                    int c=Column(a,b);
                    if (y>tops[c]) tops[c]=(byte)y;
                }
                if (id==4 && h<Sea && h>=Sea-4)
                {
                    Place(x,h+1,z,Block.CoralStone);
                    Place(x,h+2,z,Block.CoralStone);
                    Place(x+1,h+1,z,Block.CoralStone);
                    return;
                }
                if (h<Sea || id==1 && h>76) return;
                if (id==0 || id==1)
                {
                    if (seed%3!=0) return;
                    int tip=h+3+seed%3;
                    for (int j=h+1;j<=tip;j++) Place(x,j,z,id==0?Block.Cactus:j==tip?Block.Sunstone:Block.Brick);
                    if (id==0) { Place(x+1,h+2,z,Block.Cactus); Place(x+1,h+3,z,Block.Cactus); }
                    return;
                }
                if (id==2)
                {
                    if (seed%2!=0) return;
                    int tip=h+8+(seed/3)%5;
                    for (int j=h+1;j<tip;j++) Place(x,j,z,Block.Cedar);
                    for (int level=0;level<3;level++)
                    {
                        int layer=tip-6+level*2;
                        for (int dx=-2;dx<=2;dx++)
                        for (int dz=-2;dz<=2;dz++)
                        {
                            int d2=dx*dx+dz*dz;
                            if (d2==0 || d2>(level==0?5:level==1?4:2)) continue;
                            int edge=layer+(d2<=2?1:0);
                            Place(x+dx,edge,z+dz,Block.Pine);
                            if (d2<=2) Place(x+dx,edge-1,z+dz,Block.Pine);
                            if (world.Detail(x+dx,z+dz,99)%5!=0) Place(x+dx,edge+1,z+dz,Block.Snow);
                        }
                    }
                    Place(x,tip,z,Block.Pine);
                    Place(x,tip+1,z,Block.Snow);
                    return;
                }
                int crown=h+5+seed%4;
                bool grove=id==3 && world.MoonGrove(x,z);
                bool mushroom=id==3 && (grove || seed%2==0);
                if (grove) crown+=6+seed%4;
                for (int y=h+1;y<crown;y++) Place(x,y,z,mushroom?Block.Wool:Block.Cedar);
                for (int a=-2;a<=2;a++)
                for (int b=-2;b<=2;b++)
                {
                    int d=a*a+b*b;
                    if (d>5) continue;
                    if (id==4)
                    {
                        if (a*b==0 || d<=2) Place(x+a,crown-(d>=4?1:0),z+b,Block.Pine);
                    }
                    else
                    {
                        Place(x+a,crown,z+b,mushroom?Block.GlowCap:Block.Blossom);
                        if (d<3) Place(x+a,crown+1,z+b,mushroom?Block.GlowCap:Block.Blossom);
                        if (d==4 && !mushroom) Place(x+a,crown-1,z+b,Block.Lantern);
                    }
                }
            }
        }

        public Vector2Int Landing(int id) => Centers[id]+(id switch {
            0=>new Vector2Int(0,-35),1=>new Vector2Int(27,-60),2=>new Vector2Int(0,-24),
            3=>new Vector2Int(0,-14),_=>new Vector2Int(0,-17) });

        // Built once as ordinary edits so treasure, mining and demolition survive reloads.
        public void AddCaches()
        {
            for (int i=0;i<5;i++)
            {
                var c=Centers[i]+(i switch {
                    0=>new Vector2Int(0,40),1=>new Vector2Int(32,32),2=>new Vector2Int(0,32),
                    3=>new Vector2Int(0,14),_=>new Vector2Int(0,28) });
                int y=Max(Sea+1,Relief(c.x,c.y));
                void PutAt(int a,int b,int z,Block block) => Set(new Vector3Int(c.x+a,y+b,c.y+z),block);
                // The winter vault is natural terrain. Only its treasure is a saved edit.
                if (i!=2)
                {
                    int r=i==0?8:3;
                    for (int a=-r;a<=r;a++)
                    for (int b=-r;b<=r;b++)
                    {
                        int surface=GroundTop(c.x+a,c.y+b);
                        for (int j=y+1;j<=surface;j++) PutAt(a,j-y,b,Block.Air);
                        for (int j=Min(surface,y);j<=y;j++)
                            PutAt(a,j-y,b,i==0?Block.Sandstone:i==4?Block.Planks:Block.Pavers);
                        int d=Max(Abs(a),Abs(b));
                        if (i==0)
                        {
                            int height=9-d;
                            for (int j=1;j<=height;j++)
                            {
                                if (j<=3 && (d<=2 || b<0 && Abs(a)<=1)) continue;
                                PutAt(a,j,b,j==9?Block.Sunstone:Block.Sandstone);
                            }
                        }
                        if (i==4 && d==3 && (b!=-3 || a!=0)) PutAt(a,1,b,Block.Cedar);
                        if ((i==1 || i==3) && Abs(a)==2 && Abs(b)==2)
                            for (int j=1;j<=4;j++) PutAt(a,j,b,j==4?Block.Lantern:i==1?Block.Brick:Block.GlowCap);
                    }
                    if (i==0)
                    {
                        // Open the entrance even when a dune or a snowbank rises in front of it.
                        for (int a=-1;a<=1;a++)
                        for (int b=-r-5;b< -r;b++)
                        {
                            int surface=GroundTop(c.x+a,c.y+b);
                            for (int j=y+1;j<=surface;j++) PutAt(a,j-y,b,Block.Air);
                            for (int j=Min(surface,y);j<=y;j++) PutAt(a,j-y,b,Block.Sandstone);
                        }
                        PutAt(-2,1,-r-1,Block.Lantern);
                        PutAt(2,1,-r-1,Block.Lantern);
                    }
                    if (i==4)
                    {
                        for (int j=1;j<10;j++) PutAt(0,j,2,Block.Cedar);
                        for (int a=-2;a<=2;a++)
                        for (int j=4;j<=8;j++) if (a!=0 && j+Abs(a)<10) PutAt(a,j,2,Block.Wool);
                    }
                }
                if (i!=2) PutAt(0,1,1,Block.Lantern);
                PutAt(0,1,0,Block.Chest);
                var chest=ChestAt(new Vector3Int(c.x,y+1,c.y));
                if (chest==null) continue;
                chest.stock[(int)Block.Cactus+i]=6;
                chest.stock[(int)Block.Ruby+i%4]=1;
            }
        }
    }
}
