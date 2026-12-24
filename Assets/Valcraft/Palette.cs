using UnityEngine;
using static UnityEngine.Mathf;

namespace Valcraft
{
    // One point-sampled, hand-pixelled atlas shared by the terrain and inventory.
    public static class Palette
    {
        public const int N=16, Side=53, Rings=48, Grass=49, Daisy=50, Poppy=51, Lid=52, Columns=8;
        public static readonly string[] Names = { "", "Prairie", "Ardoise", "Cèdre", "Planches",
            "Sable", "Sapin", "Cerisier", "Neige", "Pierre solaire", "Terre", "Glace", "Briques",
            "Lanterne solaire", "Pavés taillés", "Treillis fleuri", "Cristal de givre",
            "Grès sculpté", "Tuiles d’argile", "Parquet en cèdre", "Pierre moussue", "Coffre", "Échelle",
            "Clôture","Portillon","Laine","Blé","Carotte","Tomate","Pomme","Œuf","Lait","Portillon ouvert",
            "Rubis","Saphir","Améthyste","Diamant",
            "Porte en cèdre","Fenêtre","Escalier","Lampe solaire","Lit douillet","Table","Chaise","Bibliothèque","Nid de dragon",
            "Cactus","Magma","Glace polaire","Chapeau magique","Corail" };
        static readonly int[] Colors = { 0,0x89c455,0x79849b,0x84543d,0xc58249,0xead393,0x348563,
            0xf694b2,0xedfaff,0xffbb39,0x956147,0x7adadd,0xb55d47,0xffd854,0x929eb2,0x358564,0x498dd6,
            0xf6d395,0xd86042,0xba713d,0x858678,0xb85a29,0xc17a39,
            0xc07b40,0xb2622d,0xfff8ec,0xffc745,0xff8126,0xff4036,0xdf2940,0xffefcd,0xb2d9ed,0xcb8844,
            0xff5238,0x329bff,0xd358ff,0x32ffbf,
            0xa96434,0xb7faff,0xcf854b,0xffd074,0xe34953,0xbd7538,0xbd7538,0x84492b,0xa35a2e,0,0,
            0xc48e59,0x76ba46,0x76ba46,0x76ba46,0xde8536,0x956147,0xd53545,0xf6b541,0x218b80,0x4168b3,0x982e47,
            0x429653,0x41273a,0x78d9fa,0xb64ed4,0xff796b };

        internal static Color32 BreakTint(Block b) => RGB(Colors[Tile(b,1)]);
        public static Color32 RGB(int c) => new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
        public static int Tile(Block b, int up)
        {
            if (b>=Block.Cactus) return 59+(int)b-(int)Block.Cactus;
            if (b==Block.Meadow && up<=0) return up==0 ? Side : (int)Block.Soil;
            if (b==Block.Cedar && up!=0) return Rings;
            if (b==Block.Chest && up!=0) return Lid;
            return (int)b;
        }

        // Ice stays on a 16 x 16 grid, including at the highest detail setting.
        // A short bevel separates neighbours. The glints end inside each face.
        static readonly int[] ClearIce = {
            0x4ca3ba,0x52bbce,0x64ceda,0x7adadd,0x95e7eb,0xb7f3f5,0xe5ffff };
        static readonly int[] PolarIce = {
            0x467cbb,0x5094d4,0x61afe8,0x78c6f5,0x95dbfd,0xbdeeff,0xecfcff };
        static readonly string[] ClearPattern = {
            "5444443444443442",
            "4533333433322231",
            "4333334322223531",
            "4333443222236541",
            "4334433222365431",
            "3344332223654331",
            "3433322234533321",
            "4333222344332231",
            "4332223433322341",
            "4322234333223441",
            "3222353332234431",
            "4223653322344331",
            "4235533222333331",
            "4354332223333341",
            "4433322333333431",
            "2111111011111110" };
        static readonly string[] PolarPattern = {
            "5444344444334442",
            "4533344433222431",
            "4334455332222431",
            "4346633222223431",
            "4454332222334431",
            "4433322233443321",
            "3332223444332221",
            "4322344433222251",
            "4334433322224651",
            "3443332222345431",
            "3333222233553321",
            "4322223444332231",
            "4222344433223331",
            "4235543322333341",
            "4454332233333441",
            "2111011111111010" };

        static Color Pixel(int tile, int x, int y)
        {
            int k = Valley.Hash(x+102,y+73);
            int patch = Valley.Hash(x/2+17,y/2+25);
            float light = .90f + (patch%6)*.035f + (k%5)*.014f;
            int color = Colors[tile];
            int d = Max(Abs(x*2-15), Abs(y*2-15))/2;
            switch(tile)
            {
                case 59:
                    if (x%4==0) color=0x235943;
                    else if (k%17==0) color=0xffef99;
                    break;
                case 60:
                    int crack=Min(Abs((x+y/3+patch%2)%8-4),Abs((y+x/3)%7-3));
                    color=crack==0 ? 0xffc33a : crack==1 ? 0xf64b16 : 0x401c32;
                    break;
                case 61: return RGB(PolarIce[PolarPattern[N-1-y][x]-'0']);
                case 62:
                    if (patch%5==0) color=0x79fff2;
                    else if (k%11==0) color=0xf08eff;
                    break;
                case 63:
                    if ((x+y/4)%6<2) color=0xf84f67;
                    if (k%6==0) color=0xffcf9a;
                    break;
                case (int)Block.Roost:
                    int dx=Abs(2*x-15);
                    if (y<2 || y<6 && dx>y*2+4) return Color.clear;
                    if (y>=7)
                    {
                        if (dx+Abs(y-9)>8 || y>14) return Color.clear;
                        color=y==10 ? 0xffe576 : x<7 ? 0x7affdd : 0x239898;
                    }
                    else if (y==6 || (x+y)%5==0) color=0xffbd51;
                    break;
                case (int)Block.Door:
                    if (x<3 || x>12) return Color.clear;
                    if (x==3 || x==12 || y%7==0) color=0x663521;
                    else if (y>8 && x>4 && x<11) color=0x8be4f3;
                    if (x==10 && y==6) color=0xffdb44;
                    break;
                case (int)Block.Window:
                    if (d>=6 || x==7 || y==7) color=d==7 ? 0x79432a : 0xe7a25e;
                    else if ((x-y+16)%8!=2) return Color.clear;
                    break;
                case (int)Block.Stairs:
                    if (y>12 || y>7 && x<8 || y<2) return Color.clear;
                    if (y==7 || y==12) color=0xffce81;
                    else if (x%5==1 || y==2) color=0x894627;
                    break;
                case (int)Block.Lamp:
                    if (Abs(2*x-15)>(y<2 ? 9 : y<6 ? 3 : y<14 ? 11 : 5)) return Color.clear;
                    color=y<7 || y>=13 ? 0x673c32 : x<4 || x>11 ? 0xf69137 : 0xfff593;
                    break;
                case (int)Block.Bed:
                    if (y>10 || y<3 && x>2 && x<13) return Color.clear;
                    if (y<4) color=0x76422a;
                    else if (x>10 || y==10) color=0xfff3cf;
                    break;
                case (int)Block.Table: case (int)Block.Chair:
                    bool chair=tile==(int)Block.Chair;
                    if (chair && (x<3 || x>12)) return Color.clear;
                    int seat=chair ? 6 : 10;
                    if (y>seat+2 && (!chair || x<11) || y<seat && Abs(x*2-15)<(chair?6:11)) return Color.clear;
                    color=y==seat+2 ? 0xffc672 : y<seat ? 0x7d4429 : color;
                    break;
                case (int)Block.Bookshelf:
                    if (x>1 && x<14 && y%7>1)
                        color=x%3==0 ? 0x532e2a : x<5 ? 0x46c6b6 : x<9 ? 0xffb837 : 0xd74550;
                    break;
                case (int)Block.Fence: case (int)Block.Gate: case (int)Block.OpenGate:
                    if (x<2 || x>13) color=y>=14 ? 0xfed48a : 0x94502c;
                    else if (tile==(int)Block.OpenGate) return Color.clear;
                    else if (tile==(int)Block.Gate && Abs(x-y)<2) color=0xffce68;
                    else if (y%7<3 && y<14) color=y%7==2 ? 0xffc879 : 0xc17839;
                    else return Color.clear;
                    break;
                case (int)Block.Wheat:
                    if (Abs(x-8)>1 && (y<5 || Abs(x-8)>4 || y%3==0)) return Color.clear;
                    break;
                case (int)Block.Carrot:
                    if (y>11 && Abs(x-8)<4) color=0x70ba42;
                    else if (Abs(x-8)>y/3 || y>11) return Color.clear;
                    break;
                case (int)Block.Tomato: case (int)Block.Apple:
                    if (y>=13 && Abs(x-9)<3) color=0x65b33c;
                    else if ((x-8)*(x-8)+(y-7)*(y-7)>39) return Color.clear;
                    else if (x<7 && y>8) color=0xff9977;
                    break;
                case (int)Block.Egg:
                    if ((x-8)*(x-8)*2+(y-7)*(y-7)>49 || y>10 && Abs(x-8)>2) return Color.clear;
                    break;
                case (int)Block.Milk:
                    if (Abs(x-8)>(y>10 ? 2 : 5)) return Color.clear;
                    if (y>13) color=0xec5151;
                    else if (y<10 && Abs(x-8)<5) color=0xffffff;
                    break;
                case (int)Block.Ruby: case (int)Block.Sapphire: case (int)Block.Amethyst: case (int)Block.Diamond:
                    int gem=Abs(x*2-15)+Abs(y*2-15);
                    if (gem>14) color=patch%3==0 ? 0x383450 : 0x282740;
                    else if (gem==14) light*=.55f;
                    else if (gem<=4 || (x<8 && y>8 && gem==10)) color=0xfffce7;
                    else if (x+y>16) light*=1.35f;
                    else if (y<8) light*=.75f;
                    break;
                case (int)Block.Ladder:
                    if (x==1 || x==14) color=0xffd479;
                    else if (x==2 || x==13) color=0x713b28;
                    else if (y%4==2) color=0xffce68;
                    else if (y%4==1) color=0x92502c;
                    else return Color.clear;
                    break;
                case (int)Block.Chest: case Lid:
                    bool lid=tile==Lid;
                    if (y%4==2) light*=.77f;
                    if (y%4==1) light*=1.22f;
                    if (!lid && y>=10) color=0xe69238;
                    if (d==7 || !lid && y==9) color=0x392438;
                    else if (x==1 || x==14 || y==1 || y==14 || !lid && y==10)
                        color=0xffbb43;
                    else if (x==2 || x==13) color=0x673340;
                    if (!lid && x>=5 && x<=10 && y>=5 && y<=11)
                        color=x==5 || x==10 || y==5 || y==11 ? 0x412739 :
                            (x==7 || x==8) && y>=7 && y<=8 ? 0x48293a : y>=9 ? 0xfff59e : 0xffb025;
                    if (lid && Abs(x*2-15)+Abs(y*2-15)<=8)
                        color=d==0 ? 0xfffce0 : d==1 ? 0x5ff2c2 : 0x563444;
                    break;
                case Side:
                    int edge = 12-Valley.Hash(x/2,125)%3;
                    if (y>=edge) color = Colors[1];
                    if (y==edge-1 || k%23==1) light*=.76f;
                    break;
                case 1:
                    if (k%43==0) color=0xb6df61;
                    break;
                case 2:
                    // Broad slate flakes with broken, offset edges, no masonry joints.
                    int band=(y+(x<4 ? 1 : x<12 ? 0 : x<14 ? -1 : 0)+16)&15;
                    int flake=(x+(band/3)*5)&15;
                    if ((band==3 && x>4 && x<12) || (band==10 && (x<4 || x>13))) return RGB(0x606d85);
                    if (band==4 && x>4 && x<10 || band==11 && x<4) return RGB(0x929eb2);
                    if (band<3 || band>=9 && band<11) return RGB(flake<7 ? 0x728097 : 0x6a7890);
                    if (band<7 || band>=13) return RGB(flake<6 ? 0x8592a7 : 0x7d8ca2);
                    return RGB(patch%4==0 ? 0x78859c : 0x758199);
                case 3:
                    int bark=(x+(y<5 && x>=9 && x<13?1:0))&15;
                    if (bark==1 || bark==10 && y>3 || bark==6 && y<7) return RGB(0x643e34);
                    if (bark==2 && y>7 || bark==11 && y>5 || bark==15 && y<6) return RGB(0xa46b47);
                    return RGB(bark<5 || bark>10 && bark<14 ? 0x915c40 : patch%4==0 ? 0x764936 : 0x805038);
                case 4:
                    int plank=(x+5*(y/4))&15;
                    if (y%4==0 || plank==0) return RGB(0x925c3e);
                    if (y%4==3 && plank<13) return RGB(0xd99c5f);
                    if (y%4==1 && plank>=4 && plank<9) return RGB(0xb87544);
                    return RGB(y/4%2==0 ? 0xcb8b51 : 0xc48148);
                case 5:
                    int sand=(x+y/2)&15;
                    if (y==4 && sand<4 || y==11 && sand>8 && sand<13) return RGB(0xe1c47f);
                    if (y==5 && sand<3 || y==12 && sand>=10 && sand<14) return RGB(0xf9e8af);
                    return RGB(patch%4==0 ? 0xf0db9e : patch%3==1 ? 0xe9cf8e : 0xedd596);
                case 8:
                    int drift=(y+(x>10?1:0)+(x<4?1:0))&15;
                    return RGB(drift==3 && x>5 && x<12 || drift==10 && x<5 ? 0xd1e8f4 :
                        drift<4 || drift>=9 && drift<11 ? 0xe1f2fb : patch%4==0 ? 0xf7feff : 0xeffaff);
                case 6: case 7:
                    light *= .82f + (patch%7)*.055f;
                    if (k%15==1) color=tile==6 ? 0x7bbb6b : 0xffd0c0;
                    break;
                case 9:
                    color = d==7 ? 0xa9602f : d==6 ? 0xffdc64 : Abs(x*2-15)+Abs(y*2-15)<9 ? 0xfffdb0 : 0xffad31;
                    break;
                case 11: return RGB(ClearIce[ClearPattern[N-1-y][x]-'0']);
                case 12:
                    int course=y/4, brick=(x+4*course)&15;
                    if (y%4==0 || brick%8==0) return RGB(0xce9370);
                    int clay=(course+(brick/8)*3)&3;
                    if (y%4==3 && brick%8<6) return RGB(clay<2 ? 0xd77b55 : 0xcd6a49);
                    if (y%4==1 && brick%8>=5) return RGB(0xab513f);
                    return RGB(clay==0 ? 0xbf5d43 : clay==1 ? 0xc96848 : clay==2 ? 0xb55743 : 0xc25f41);
                case (int)Block.Lantern:
                    color=d==7 ? 0x422840 : d==6 ? 0xa65730 :
                        d==5 || x==3 || x==12 ? 0xf58a28 : d<3 ? 0xffffe0 : 0xffda54;
                    if (d>=6 && (x==1 || x==14) && (y==1 || y==14)) color=0xffcf61;
                    break;
                case (int)Block.Pavers:
                    // Two unequal courses in sixteen texels, with interrupted one-pixel chamfers.
                    int row=y<7?0:1, v=row==0 ? y : y-7, last=row==0?6:8;
                    int slab=(x+5*row)&15, size=slab<9?9:7, u=slab<9?slab:slab-9;
                    if (u==0 || v==0 || v==last && u==size-1 || u==1 && v==1) return RGB(0x697991);
                    if (v==last && u<size-2 || u==1 && v>last-3) return RGB(0xaab8ca);
                    if (v==1 || u==size-1 && v<4) return RGB(0x7d8da5);
                    int face=slab<9 ? (row==0 ? 0x96a6bb : 0x8c9db4) : (row==0 ? 0x8799b1 : 0x9baabd);
                    return RGB(patch%7==0 && v>2 ? 0x92a2b9 : face);
                case (int)Block.Trellis:
                    if ((x+y)%8<2 || (x-y+16)%8<2) color=0x965333;
                    int petal=Abs(x%8-4)+Abs(y%8-4);
                    if (petal<=2) color=petal==0 ? 0xffdf7c : (y>7 ? 0xff8dad : 0xffccd1);
                    break;
                case (int)Block.Frost:
                    int diamond=Abs(x*2-15)+Abs(y*2-15);
                    color=diamond<8 ? 0xf6ffff : diamond<12 ? 0x79f5ff :
                        diamond<16 ? 0x4185d8 : diamond<20 ? 0x99daff : 0x4248a7;
                    break;
                case (int)Block.Sandstone:
                    int star=Abs(x*2-15)+Abs(y*2-15);
                    if (d==6 && star<24 || star==10) return RGB(0xd9a568);
                    if (d==5 && y>8 || star==8 && x<8) return RGB(0xffe6aa);
                    if (star<6) return RGB(0xe4b574);
                    return RGB(d==7 ? 0xe7bd7d : 0xf1ce8b);
                case (int)Block.Roof:
                    // Stagger the scalloped lower lip of each clay tile. Wrap at both atlas edges.
                    int roofX=(x+(y/8)*4)&7, roofY=y&7;
                    int lip=roofX==0 || roofX==7 ? 2 : roofX==1 || roofX==6 ? 1 : 0;
                    if (roofY<lip) return RGB(0xc2563a);
                    if (roofY==lip || roofX==0) return RGB(0x943e35);
                    if (roofY==lip+1) return RGB(0xb54934);
                    if (roofX==2 && roofY>3 || roofX==3 && roofY==4) return RGB(0xf48a54);
                    return RGB(roofX<5 ? 0xe16b41 : roofX==7 ? 0xbd503a : 0xcf5939);
                case (int)Block.Parquet:
                    int board=y/8, grain=(x+8*board)&15, line=y&7;
                    if (line==0 || grain==0) return RGB(0xa66539);
                    if (line==7 && grain<14 || grain==1 && line>4) return RGB(0xe9ac62);
                    if (line==2 && grain>=8 && grain<=13 || line==5 && grain>=3 && grain<7)
                        return RGB(0xbd7841);
                    if (line==4 && grain>7 && grain<12 || line==3 && grain<5) return RGB(0xe5a25c);
                    return RGB(board==0 ? 0xd99551 : 0xcf8947);
                case (int)Block.Moss:
                    int stone=(x+5*(y/8))&15, joint=stone%8, level=y%8;
                    int tuft=Min(Abs(stone-8),Min(stone,16-stone));
                    int moss=Min(level+tuft-2,Min(8-level+Abs(stone-6)-3,Abs(level-4)+Abs(stone-15)-1));
                    if (moss<1) return RGB(level==0 || joint==0 ? 0x456246 : 0x60843f);
                    if (moss==1 || moss==2 && patch%3==0) return RGB(level>4 ? 0x91b652 : 0x78a147);
                    if (joint==0 || level==0) return RGB(0x606d65);
                    return RGB(level==7 || joint==1 && level>=4 ? 0xa2aa91 : patch%4==0 ? 0x828e7d : 0x919a86);
                case Rings:
                    int ring=Max(Abs(2*x-15),Abs(2*y-15))/2;
                    return RGB(ring==7 ? 0x74452f : ring==6 ? 0x995b39 :
                        ring==4 || ring==1 ? 0xb87642 : ring==0 ? 0x9c5d3b : 0xdba05b);
                case Grass: case Daisy: case Poppy:
                    if (tile!=Grass && Abs(x-8)+Abs(y-10)<=3)
                        color = Abs(x-8)+Abs(y-10)<=1 ? 0xffb526 : tile==Daisy ? 0xfff9d3 : 0xff5353;
                    else if (x==8 && y<10 || y<6 && Abs(x-8)==y || y<4 && x%5==1)
                        light*=.68f+y*.064f;
                    else return Color.clear;
                    break;
            }
            Color c = RGB(color);
            return new Color(c.r*light,c.g*light,c.b*light,1);
        }

        public static Texture2D Atlas()
        {
            var t = new Texture2D(N*Columns,N*Columns,TextureFormat.RGBA32,false);
            t.filterMode=FilterMode.Point;
            for (int tile=1;tile<Colors.Length;tile++)
            for (int x=0;x<N;x++)
            for (int y=0;y<N;y++)
                t.SetPixel(tile%Columns*N+x,tile/Columns*N+y,Pixel(tile,x,y));
            t.Apply();
            return t;
        }

        public const int DetailN=N*2;
        // Every old texel is subdivided into a 2x2 group. Preserve alpha exactly,
        // including the silhouettes of flowers, windows, fences and furniture.
        public static Texture2D DetailAtlas(Texture2D original)
        {
            int width=N*Columns, detailedWidth=DetailN*Columns;
            if (original.width!=width || original.height!=width)
                throw new System.ArgumentException("Valcraft atlas dimensions",nameof(original));
            var pixels=original.GetPixels32();
            var detailed=new Color32[detailedWidth*detailedWidth];
            for (int y=0;y<width;y++)
            for (int x=0;x<width;x++)
            {
                int tile=x/N+(y/N)*Columns;
                var c=pixels[y*width+x];
                // No change to emissive surfaces or delicate icons. Directional subpixels
                // evoke grain on cedar, cloth, snow, grass, masonry and stone.
                float amount=DetailAmount(tile);
                int h=Valley.Hash(x+tile*41,y+tile*67);
                for (int dy=0;dy<2;dy++)
                for (int dx=0;dx<2;dx++)
                {
                    float pattern;
                    if (tile==3 || tile==Rings || tile==4 || tile==19)
                        pattern=((tile==19 ? dy : dx)==(h&1) ? 1f : -1f);
                    else if (tile==25 || tile>=54 && tile<=58)
                        pattern=((dx+dy+(h&1))%2==0 ? 1f : -1f);
                    else
                        pattern=((dx+2*dy+(h&3))%4-1.5f)/1.5f;
                    float factor=1+amount*pattern;
                    detailed[(2*y+dy)*detailedWidth+2*x+dx]=c.a==0 || amount==0 ? c :
                        new Color32(DetailChannel(c.r,factor),DetailChannel(c.g,factor),DetailChannel(c.b,factor),c.a);
                }
            }
            var t=new Texture2D(detailedWidth,detailedWidth,TextureFormat.RGBA32,false) {
                name="Valcraft atlas 32",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp };
            t.SetPixels32(detailed); t.Apply(); return t;
        }
        static byte DetailChannel(byte c,float factor) => (byte)Clamp(RoundToInt(c*factor),0,255);
        static float DetailAmount(int tile)
        {
            switch (tile)
            {
                case 1: case 10: case Side: return .16f;
                case 2: case 3: case 20: return .055f;
                case 4: case 12: case 14: case 17: case 18: case 19: case Rings: return .035f;
                case 5: case 8: return .025f;
                case 25: case 54: case 55: case 56: case 57: case 58: return .12f;
                case 6: case 7: case 59: case 63: return .10f;
                default: return 0;
            }
        }

        public static Texture2D Icon(Block b)
        {
            var t = new Texture2D(32,32,TextureFormat.RGBA32,false);
            t.filterMode=FilterMode.Point;
            for (int px=0;px<32;px++)
            for (int py=0;py<32;py++)
            {
                float x=px-15.5f, y=py+.5f, slope=Abs(x)*.5f;
                Color c=Color.clear;
                if ((b>=Block.Ladder && b<=Block.Roost && b!=Block.Wool && !Valley.Ore(b)) || y>=slope && y<32-slope)
                {
                    if (b>=Block.Ladder && b<=Block.Roost && b!=Block.Wool && !Valley.Ore(b)) c=Pixel((int)b,px/2,py/2);
                    else if (y>=16+slope)
                        c=Pixel(Tile(b,1),FloorToInt(y-16+x*.5f),FloorToInt(y-16-x*.5f));
                    else
                    {
                        c=Pixel(Tile(b,0),px%16,FloorToInt(y-slope))*(x<0 ? .87f : .65f);
                        c.a=1;
                    }
                }
                t.SetPixel(px,py,c);
            }
            t.Apply();
            return t;
        }
    }
}
