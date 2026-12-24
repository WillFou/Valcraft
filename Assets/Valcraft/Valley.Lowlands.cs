using UnityEngine;
using static UnityEngine.Mathf;

namespace Valcraft
{
    public sealed partial class Valley
    {
        // Climate (Region) is independent of the shape and hydrology of the ground.
        public enum Landscape { Lake, River, Sea, Shore, Plain, ValleyFloor, Hill, Mountain, Summit }

        public Vector2Int MeadowCentre { get; private set; }
        public Vector2Int FishingPond { get; private set; }
        public Vector2Int FishingBank => FishingPond+new Vector2Int(0,17);
        public Vector2Int StarterWood { get; private set; }
        public Vector2Int NorthPeak { get; private set; }

        const int BasinsAcross=5, BasinSize=416, BasinOrigin=96-BasinsAcross*BasinSize/2;
        struct Basin
        {
            public int x,z;
            public float radius,stretch,cos,sin;
        }
        readonly Basin[] basins=new Basin[BasinsAcross*BasinsAcross];
        float axisX,axisZ,spacing;

        void PlanStartingSites()
        {
            MeadowCentre=StartCell+new Vector2Int(-137+Detail(0,0,11)%15,48+Detail(0,0,12)%17);
            FishingPond=StartCell+new Vector2Int(66+Detail(0,0,13)%8,-95+Detail(0,0,14)%9);
            StarterWood=StartCell+new Vector2Int(43+Detail(0,0,15)%9,7+Detail(0,0,16)%7);
            NorthPeak=StartCell+new Vector2Int(-52+Detail(0,0,18)%13,99+Detail(0,0,19)%11);
        }

        void PlanLowlands()
        {
            axisX=Cos(phase);
            axisZ=Sin(phase);
            spacing=406+Detail(0,0,20)%75;

            // At most one large lake per cell. All shore transitions end inside
            // the owner cell, so no search in adjacent chunks is required.
            for (int i=0;i<BasinsAcross;i++)
            for (int j=0;j<BasinsAcross;j++)
            {
                if (Detail(i,j,24)%8==0) continue;
                int x=BasinOrigin+i*BasinSize+168+Detail(i,j,25)%80;
                int z=BasinOrigin+j*BasinSize+168+Detail(i,j,26)%80;
                if (Distance(x,z,StartCell)<340 || Distance(x,z,Bay)<260) continue;
                bool nearRegion=false;
                foreach (var c in Centers)
                    if (Distance(x,z,c)<221) nearRegion=true;
                if (nearRegion) continue;
                float angle=Detail(i,j,27)%6283*.001f;
                basins[i*BasinsAcross+j]=new Basin
                {
                    x=x,z=z,radius=Detail(i,j,24)%4==1?29+Detail(i,j,28)%22:71+Detail(i,j,28)%31,
                    stretch=1.2f+Detail(i,j,29)%92*.01f,
                    cos=Cos(angle),sin=Sin(angle)
                };
            }
        }

        static float Ease(float t) => SmoothStep(0,1,t);

        float LakeHeight(int x,int z,float h,ref Landscape water)
        {
            int i=(x-BasinOrigin)/BasinSize,j=(z-BasinOrigin)/BasinSize;
            if ((uint)i>=BasinsAcross || (uint)j>=BasinsAcross) return h;
            var lake=basins[i*BasinsAcross+j];
            if (lake.radius==0) return h;
            int a=x-lake.x,b=z-lake.z;
            if (Abs(a)>=167 || Abs(b)>=167) return h;
            float radial=Sqrt(a*a+b*b);
            if (radial>=167) return h;
            float u=lake.cos*a+lake.sin*b;
            float v=(-lake.sin*a+lake.cos*b)*lake.stretch;
            v+=lake.radius*.51f*Sin(u*3.2f/lake.radius+lake.sin*2);
            float rim=Sqrt(u*u+v*v)-lake.radius;
            if (rim>=79) return h;
            float warp=Clamp(66*N(x,z,.014f,6)+12*N(x,z,.041f,7),-29,29);
            float edge=Max(rim+warp,radial-118);
            if (edge>=49) return h;
            float bed=8+9*Ease((edge+12)/17);
            float shore=Lerp(bed,22,Ease((edge-6)/12));
            float level=Lerp(shore,h,Ease((edge-17)/32));
            if (level<15.5f) water=Landscape.Lake;
            return level;
        }

        // Wide meandering troughs cut through continuous uplands. A separate
        // small-scale displacement of the watercourse leaves dry terraces.
        float Country(int x,int z,out Landscape form,out Landscape water)
        {
            float cx=x-StartCell.x,cz=z-StartCell.y;
            float along=cx*axisX+cz*axisZ;
            float across=cz*axisX-cx*axisZ;
            float bend=across+146*N(x,z,.0037f,8)+62*Sin(.0078f*along+phase);
            int band=RoundToInt(bend/spacing);
            float centre=bend-band*spacing;
            centre+=72*Sin(.011f*along+band*3.9f+phase*2)*(1-Ease((Abs(centre)/spacing-.23f)/.26f));
            float width=49+39*N(x,z,.0049f,30);
            // Short side valleys collect streams from the foothills. Fade at
            // their source, not at sector borders. Keep most interfluves open.
            float tributary=along+80*Sin(across*.015f+phase)+172*N(x,z,.0041f,37);
            tributary=Abs(tributary-681*RoundToInt(tributary/681));
            float head=Ease((N(x,z,.0025f,38)-.005f)/.18f);
            float branch=tributary*1.65f+head*115;
            float side=Min(Abs(centre),branch);
            float slope=Ease((side-width)/43);

            float field=N(x,z,.0032f,1);
            float swell=N(x,z,.0095f,2);
            float detail=N(x,z,.036f,3);
            float high=field+.26f*N(x,z,.006f,4)+.04f*Sin(across*.018f+phase);
            float rolling=Ease((high+.12f)/.22f);
            float crest=Ease((high+.017f)/.242f);
            float ridge=1-Abs(N(x,z,.013f,5)*2.1f);
            float plain=26+field*10+swell*9+detail*4.45f;
            float hills=36+field*16+swell*21+detail*6;
            float upland=Lerp(plain,hills,rolling)+crest*(18+15.7f*ridge+3*swell);
            float floor=23.5f+6.8f*swell+3.4f*detail+Ease(side/width)*2;
            float land=Lerp(floor,upland,slope);
            form=side<width+7?Landscape.ValleyFloor:high<-.034f?Landscape.Plain:Landscape.Hill;
            water=Landscape.Lake;

            // Keep the five landmark landscapes and their arrival points intact.
            float free=1;
            for (int id=0;id<Centers.Length;id++)
            {
                int dx=x-Centers[id].x,dz=z-Centers[id].y;
                if (Abs(dx)>=213 || Abs(dz)>=213) continue;
                int sq=dx*dx+dz*dz;
                if (sq>=213*213) continue;
                float d=Sqrt(sq);
                free=Ease((d-146)/67);
                if (d<164)
                {
                    form=id==3?Landscape.Plain:Landscape.Hill;
                    if (id==4) water=Landscape.Sea;
                }
                break;
            }
            land=BiomeHeight(x,z,land,swell*5+detail*1.6f);
            float natural=land;
            if (free>0)
            {
                land=LakeHeight(x,z,land,ref water);
                if (side<85)
                {
                    float stream=Min(Abs(centre+40*N(x,z,.011f,9)+5*Sin(.046f*along+band)),branch);
                    float halfWidth=10.4f+8*N(x,z,.008f,10);
                    float bank=stream-halfWidth;
                    float bed=11+6*Ease((bank+4)/6);
                    float margin=Lerp(bed,22,Ease((bank-5)/10));
                    float channel=Lerp(margin,land,Ease((bank-14)/13));
                    if (channel<15.5f && land>=15.5f) water=Landscape.River;
                    land=Min(land,channel);
                }
                land=Lerp(natural,land,free);
            }
            return land;
        }

        bool MeadowReserve(int x,int z,int extra=0) =>
            Abs(x-MeadowCentre.x)<=32+extra && Abs(z-MeadowCentre.y)<=32+extra;

        // Walk west out of the starting glade, then curve north into the meadow.
        public float MeadowPath(float x)
        {
            float t=(StartCell.x-x-56f)/(StartCell.x-MeadowCentre.x-56);
            return Lerp(StartCell.y,MeadowCentre.y,Ease(t));
        }
        float WalkDistance(int x,int z) =>
            Max(Abs(MeadowPath(x)-z),Max(x-StartCell.x,MeadowCentre.x-x));

        // This approach stops on the dry north bank. Beyond the bank the
        // profile of the pond takes over again so that a six-block cast lands in water.
        float BankDistance(int x,int z)
        {
            var bank=FishingBank;
            float t=(float)(StartCell.y-z)/(StartCell.y-bank.y);
            return Max(Abs(x-Lerp(StartCell.x,bank.x,t)),Max(z-StartCell.y,bank.y-z));
        }

        bool OpenGround(int x,int z)
        {
            if (Abs(x-StartCell.x)>200 || Abs(z-StartCell.y)>200) return false;
            return MeadowReserve(x,z,3) || WalkDistance(x,z)<=5 || BankDistance(x,z)<=4 || Distance(x,z,FishingPond)<24;
        }

        float HomeValley(int x,int z,float h,float distance,ref Landscape form,ref Landscape water)
        {
            if (distance>=254) return h;
            float a=x-StartCell.x,b=z-StartCell.y;
            float noise=N(x,z,.015f,33);
            float axis=b-13*Sin(a*.022f+phase);
            float slope=Ease((Abs(axis)-30)/72);
            float floor=25+noise*2.7f+slope*(12+noise*14);
            float dx=x-NorthPeak.x,dz=z-NorthPeak.y;
            float spine=Abs(dz+10*Sin(dx*.055f));
            float peaks=Ease(1-spine/58)*Ease(1-Abs(dx)/103);
            floor+=peaks*(36+noise*25+7*Cos(dx*.122f));
            floor=Max(floor,63*peaks);
            float south=Abs(b+125+15*Sin(a*.032f+phase));
            floor+=Ease(1-south/55)*(18+18*noise+10*Cos(.047f*a));
            if (distance<216) form=slope<.26f?Landscape.ValleyFloor:Landscape.Hill;
            h=Lerp(floor,h,Ease((distance-202)/52));

            float field=Distance(x,z,MeadowCentre);
            float path=WalkDistance(x,z);
            if (field<76 || path<17)
            {
                float weight=Min(Ease((field-46)/30),Ease((path-6)/11));
                h=Lerp(25,h,weight);
                if (field<52) form=Landscape.Plain;
            }
            float wood=Distance(x,z,StarterWood);
            h=Lerp(25,h,Ease((wood-16)/12));
            float pond=Distance(x,z,FishingPond);
            if (pond<45)
            {
                float ripple=12*noise*Ease(Abs(x-FishingPond.x)/9f);
                float r=pond+ripple;
                float shore=Lerp(11,17,Ease((r-10)/7));
                h=Lerp(shore,h,Ease((r-17)/20));
                water=Landscape.Lake;
            }
            if (z>=FishingBank.y && z<=StartCell.y)
            {
                float offset=BankDistance(x,z);
                float rise=25-8*Ease(1-(z-FishingBank.y)/32f);
                float weight=(1-Ease((offset-3)/10))*Ease((StartCell.y-z)/15f);
                h=Lerp(h,rise,weight);
            }
            return h;
        }
    }
}
