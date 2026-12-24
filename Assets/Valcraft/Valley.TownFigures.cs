using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Valcraft
{
    // Geometry and joint poses are shared by the runtime and the scene exporter.
    internal readonly struct TownBox
    {
        public readonly Vector3 center, size;
        public readonly int joint, color;
        public readonly bool glow;
        public TownBox(int j,int tint,Vector3 c,Vector3 s,bool lit)
        { joint=j; color=tint; center=c; size=s; glow=lit; }
    }

    internal sealed class TownFigure
    {
        public readonly List<TownBox> boxes=new();
        public readonly Vector3[] pivots;
        public readonly float scale;
        public readonly Citizen person;
        static readonly int[] wool={0x157e7b,0xbb4336,0x4467ac,0x50854d,0xc35329,0x82539a,0x224272,0x963c46,0xe68c37};
        static readonly int[] skins={0xffc48d,0xc98152,0xed9e6d,0x955537,0xf7b888};
        static readonly int[] hair={0x442f30,0x934626,0x352a3e,0xdda442,0x754133,0xdac6af};
        static readonly int[] coats={0xef9648,0x9c5e40,0x363749,0xf1d8ae,0xad6d3b};
        void B(int j,int color,float x,float y,float z,float w,float h,float d,bool glow=false)
        {
            boxes.Add(new TownBox(j,color,new Vector3(x,y,z)-pivots[j],new Vector3(w,h,d),glow));
        }
        public TownFigure(Citizen c)
        {
            person=c;
            int k=c.town*7+c.number;
            var role=c.role;
            if (c.Pet)
            {
                bool dog=role==Occupation.Dog;
                scale=dog?1:.76f;
                pivots=new[]{default(Vector3),new Vector3(0,.52f,.31f),new Vector3(-.14f,.38f,.24f),
                    new Vector3(.14f,.38f,.24f),new Vector3(-.14f,.38f,-.24f),new Vector3(.14f,.38f,-.24f),
                    new Vector3(0,.47f,-.32f)};
                int fur=coats[k%coats.Length],dark=dog?0x57372c:0x493b48;
                B(0,fur,0,.415f,0,.46f,.36f,.81f);
                B(0,0xffeed4,0,.38f,.37f,.37f,.28f,.13f);
                B(0,dark,0,.55f,-.17f,.467f,.11f,.29f);
                B(1,fur,0,.645f,.425f,.51f,.45f,.46f);
                B(1,0xffedcc,0,.58f,.67f,.33f,.21f,dog?.24f:.09f);
                B(1,dog?0x2d2330:0xf39386,0,.64f,dog?.794f:.73f,.12f,.09f,.055f);
                B(1,0xd33232,0,.43f,.36f,.55f,.08f,.32f);
                B(1,0xffce44,0,.37f,.505f,.09f,.12f,.06f);
                for (int j=0;j<4;j++)
                {
                    float x=j%2==0?-.14f:.14f,z=j<2?.24f:-.24f;
                    B(2+j,fur,x,.2f,z,.13f,.36f,.14f);
                    B(2+j,0xffedd5,x,.058f,z+.028f,.154f,.116f,.2f);
                }
                for (int s=-1;s<=1;s+=2)
                {
                    B(1,dark,s*(dog?.27f:.17f),dog?.69f:.91f,.38f,.14f,dog?.37f:.22f,.24f);
                    if(!dog) B(1,0xf6a390,s*.17f,.91f,.51f,.071f,.12f,.04f);
                    B(1,0x201c2b,s*.148f,.713f,.669f,.079f,.092f,.04f);
                    B(1,0xffffff,s*.14f,.74f,.692f,.033f,.035f,.015f);
                }
                B(6,fur,0,.57f,-.445f,.14f,.15f,.31f);
                B(6,fur,0,.74f,-.55f,.135f,.32f,.14f);
                B(6,0xffecd4,0,.94f,-.55f,.135f,.14f,.14f);
                return;
            }
            scale=role==Occupation.Child?.67f:role==Occupation.Leader?1.06f:1;
            pivots=new[]{default(Vector3),new Vector3(0,1.13f,0),new Vector3(-.414f,1.04f,0),new Vector3(.414f,1.04f,0),
                new Vector3(-.15f,.56f,0),new Vector3(.15f,.56f,0)};
            const int cream=0xfff0cc,ink=0x251e30,gold=0xffbf39,leather=0x653828;
            int fabric=role==Occupation.Child?wool[(k+2)%6]:role==Occupation.Leader?
                (c.town==0?0xaf2441:c.town==1?0x93472d:0x157b93):wool[(int)role];
            int skin=skins[k%5],locks=hair[(k*5+1)%6];
            B(0,fabric,0,.83f,0,.63f,.69f,.439f);
            B(0,leather,0,.64f,0,.65f,.095f,.46f);
            B(0,gold,0,.64f,.236f,.139f,.096f,.02f);
            B(0,cream,0,1.118f,0,.66f,.098f,.46f);
            B(0,gold,0,1.05f,.24f,.105f,.126f,.043f);
            B(1,skin,0,1.444f,0,.656f,.583f,.628f);
            B(1,locks,0,1.719f,-.012f,.703f,.173f,.69f);
            B(1,locks,0,1.49f,-.27f,.685f,.42f,.15f);
            B(1,locks,-.185f,1.619f,.307f,.23f,.127f,.056f);
            B(1,0x9d453b,0,1.267f,.321f,.138f,.035f,.028f);
            for (int j=0;j<2;j++)
            {
                int s=j*2-1;
                B(4+j,0x273953,s*.15f,.315f,0,.261f,.496f,.318f);
                B(4+j,0x533023,s*.15f,.102f,.035f,.274f,.204f,.39f);
                B(4+j,0xa66c3a,s*.15f,.2f,0,.278f,.056f,.33f);
                B(2+j,fabric,s*.414f,.884f,0,.191f,.422f,.323f);
                B(2+j,cream,s*.414f,.695f,0,.199f,.072f,.32f);
                B(2+j,skin,s*.414f,.581f,0,.18f,.186f,.266f);
                B(1,ink,s*.137f,1.427f,.32f,.086f,.11f,.033f);
                B(1,0xffffff,s*.132f,1.46f,.344f,.034f,.037f,.013f,true);
                B(1,0xe4896c,s*.223f,1.351f,.322f,.099f,.044f,.017f);
                B(1,locks,s*.323f,1.544f,-.044f,.082f,.245f,.533f);
                if (role==Occupation.Leader || k%4==0) B(1,locks,s*.323f,1.273f,-.145f,.105f,.38f,.24f);
            }
            switch(role)
            {
                case Occupation.Trader:
                case Occupation.Grower:
                    B(1,0xe7a342,0,1.8f,0,1.1f,.097f,.97f);
                    B(1,0xffd778,0,1.96f,0,.728f,.255f,.66f);
                    B(1,fabric,0,1.89f,0,.745f,.087f,.685f);
                    if (role==Occupation.Trader)
                    {
                        B(0,cream,0,.831f,.242f,.477f,.534f,.07f);
                        B(1,gold,0,2.38f,0,.23f,.23f,.23f,true);
                        B(1,cream,0,2.38f,0,.115f,.42f,.12f,true);
                    }
                    else for(int i=-1;i<=1;i++)
                    {
                        B(3,0xba8d36,.42f+i*.065f,.68f,.19f,.032f,.53f,.04f);
                        B(3,0xffca41,.42f+i*.065f,.99f-.09f*Abs(i),.19f,.06f,.23f,.07f);
                    }
                    break;
                case Occupation.Baker:
                    B(1,cream,0,1.91f,0,.746f,.24f,.70f);
                    for(int i=-1;i<=1;i++) B(1,0xfffdf3,i*.262f,2.095f,0,.293f,i==0?.33f:.226f,.76f);
                    B(0,cream,0,.783f,.24f,.49f,.54f,.047f);
                    B(3,0xc87429,.415f,.552f,.251f,.312f,.206f,.58f);
                    B(3,0xffc768,.415f,.56f,.265f,.267f,.22f,.49f);
                    for(int i=0;i<3;i++) B(3,0xffedb5,.415f,.55f,.16f+i*.141f,.28f,.23f,.042f);
                    break;
                case Occupation.Smith:
                    B(0,0x58372d,0,.81f,.246f,.51f,.62f,.063f);
                    B(1,0xa3412a,0,1.65f,0,.757f,.095f,.737f);
                    B(1,locks,0,1.245f,.303f,.45f,.16f,.08f);
                    B(3,leather,.414f,.75f,.2f,.09f,.682f,.09f);
                    B(3,0x405264,.414f,1.1f,.2f,.24f,.225f,.46f);
                    B(3,0xadcad4,.414f,1.1f,.43f,.255f,.254f,.06f);
                    break;
                case Occupation.Fisher:
                    B(1,0x193e55,0,1.826f,0,.76f,.19f,.7f);
                    B(1,0xf9ad44,0,1.779f,.294f,.766f,.098f,.44f);
                    B(3,0x55c6cf,.44f,.56f,.257f,.144f,.202f,.54f);
                    B(3,0x267d91,.44f,.56f,.571f,.11f,.26f,.13f);
                    B(3,ink,.52f,.604f,.117f,.026f,.044f,.04f);
                    break;
                case Occupation.Innkeeper:
                    B(0,0xf6bd57,0,.913f,.254f,.29f,.056f,.04f);
                    B(3,0x9a5621,.416f,.64f,.222f,.223f,.29f,.211f);
                    B(3,cream,.416f,.8f,.222f,.236f,.056f,.221f);
                    break;
                case Occupation.Guard:
                    B(1,0x687d96,0,1.756f,0,.781f,.298f,.784f);
                    B(1,0xd34a34,0,1.998f,-.014f,.125f,.265f,.605f);
                    B(0,0x91abb9,0,.899f,.207f,.663f,.305f,.115f);
                    B(2,0x162f52,-.426f,.65f,.268f,.521f,.749f,.127f);
                    B(2,gold,-.426f,.65f,.355f,.116f,.661f,.047f);
                    B(2,gold,-.426f,.704f,.355f,.414f,.11f,.047f);
                    B(3,leather,.54f,.921f,.114f,.07f,1.679f,.07f);
                    B(3,0xb6dce2,.54f,1.845f,.114f,.113f,.286f,.116f);
                    break;
                case Occupation.Leader:
                    if(c.town==0)
                    {
                        B(1,gold,0,1.854f,0,.77f,.146f,.751f);
                        for(int i=-1;i<=1;i++) B(1,gold,i*.287f,1.976f,.319f,.123f,i==0?.291f:.213f,.113f);
                        B(1,0x47f3e8,0,1.864f,.396f,.119f,.131f,.045f,true);
                        for(int s=-1;s<=1;s+=2)
                        {
                            B(1,locks,s*.337f,1.273f,-.21f,.134f,.7f,.28f);
                            B(1,gold,s*.36f,1.303f,.124f,.076f,.127f,.09f);
                        }
                    }
                    else if(c.town==1)
                    {
                        // Burnished copper helmet and a forked beard.
                        B(1,0x683845,0,1.857f,0,.78f,.24f,.744f);
                        B(1,0xe68c47,0,1.774f,0,.83f,.114f,.799f);
                        B(1,gold,0,1.878f,.006f,.117f,.307f,.81f);
                        B(1,0xff7840,0,1.806f,.433f,.123f,.114f,.05f,true);
                        B(1,0x673738,0,1.222f,.276f,.623f,.131f,.211f);
                        for(int s=-1;s<=1;s+=2)
                        {
                            B(1,0x673738,s*.281f,1.334f,.263f,.116f,.218f,.153f);
                            B(1,0x823c2a,s*.134f,1.099f,.324f,.238f,.176f,.163f);
                            B(1,0x7d3929,s*.126f,1.297f,.384f,.228f,.082f,.064f);
                            B(1,gold,s*.134f,1.044f,.325f,.241f,.045f,.168f);
                        }
                    }
                    else
                    {
                        // Navy bicorne with a feather and brass epaulettes.
                        B(1,0x152950,0,1.873f,0,1.044f,.223f,.762f);
                        B(1,gold,0,1.786f,0,1.052f,.055f,.777f);
                        B(1,0x152950,0,1.999f,0,.569f,.11f,.694f);
                        B(1,cream,.28f,2.01f,.132f,.164f,.247f,.128f);
                        B(1,cream,.385f,2.104f,.132f,.167f,.132f,.128f);
                        B(1,0x41e9ed,0,1.893f,.395f,.100f,.125f,.05f,true);
                        for(int s=-1;s<=1;s+=2)
                        {
                            B(0,gold,s*.403f,1.102f,0,.243f,.081f,.379f);
                            B(1,locks,s*.351f,1.191f,-.032f,.13f,.531f,.237f);
                            B(1,0x2cccdb,s*.358f,1.055f,-.032f,.14f,.079f,.25f);
                        }
                    }
                    B(0,fabric,0,.682f,-.261f,.727f,1.014f,.123f);
                    for(int s=-1;s<=1;s+=2) B(0,gold,s*.256f,.807f,.244f,.067f,.646f,.047f);
                    break;
                case Occupation.Child:
                    B(0,0xf44150,0,1.142f,0,.731f,.14f,.475f);
                    B(0,0xd83243,-.201f,1.016f,-.396f,.19f,.124f,.437f);
                    B(1,0xffdc54,.23f,1.75f,.33f,.116f,.12f,.082f);
                    break;
            }
        }

        public float Bob(StreetPose p,float time)
        {
            if(p.speed==0) return .009f*(1+Sin(3*time+person.number));
            float beat=Sin(p.walk*(person.Pet?7.2f:4.7f));
            return beat*beat*(person.role==Occupation.Child?.115f:.044f);
        }
        // Angles in degrees relative to the pivot of each rigid body part.
        public Vector3 Turn(int joint,StreetPose p,float time)
        {
            float beat=Sin(p.walk*(person.Pet?7.2f:4.7f)),breath=Sin(2.4f*time+person.number);
            if(joint==0) return default(Vector3);
            if(joint==1) return new Vector3(3*breath,9*Sin(time*.87f+person.number),0);
            if(joint==6) return new Vector3(0,(person.role==Occupation.Cat?21:34)*Sin(time*6),0);
            float swing=beat*(person.role==Occupation.Child?42:person.Pet?31:26);
            float pitch=(joint==2 || joint==5?swing:-swing);
            if(joint==3 && !person.Pet)
            {
                if(person.role==Occupation.Guard) pitch*=.06f;
                if(person.role==Occupation.Baker || person.role==Occupation.Fisher) pitch=-51+breath*5;
                if(person.role==Occupation.Smith) pitch=-23-(p.speed==0?37*(1+Sin(time*5)):0);
                if(person.role==Occupation.Trader) pitch=-34+breath*13;
            }
            return new Vector3(pitch,0,0);
        }
    }
}
