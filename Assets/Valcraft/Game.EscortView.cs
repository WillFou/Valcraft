using UnityEngine;
using static UnityEngine.Mathf;

namespace Valcraft
{
    public sealed partial class Game
    {
        sealed class SkyThief
        {
            public Transform body,head,tail,scarf;
            public Transform[] wings=new Transform[2];
        }
        readonly SkyThief[] bandits=new SkyThief[3];
        Transform guardProps, appleCrate, escortGoal, convoyFlag, harness, callWave;
        readonly Transform[] soot=new Transform[9];

        void ClearGuardView()
        {
            // Models belong to trailRoot, and their meshes to wagonMeshes.
            System.Array.Clear(bandits,0,bandits.Length);
            System.Array.Clear(soot,0,soot.Length);
            guardProps=appleCrate=escortGoal=convoyFlag=callWave=null;
        }
        void RefreshGuardTrim()
        {
            if(harness) {harness.gameObject.SetActive(false);Destroy(harness.gameObject);}
            harness=null;
            if(lanOptions!=null || !wyrm || Patrol==null || Patrol.hideBells || Patrol.Bells==0) return;
            harness=Part(wyrm,"Grelots des convoyeurs",Vector3.zero);
            for(int s=-1;s<=1;s+=2)
            {
                Cube(harness,0x6a364d,s*.468f,.20f,-.21f,.09f,.10f,.68f);
                for(int k=0;k<Patrol.Stars;k++)
                {
                    float z=-.43f+k*.215f;
                    Cube(harness,0xffcb53,s*.535f,.07f,z,.134f,.174f,.145f,true);
                    Cube(harness,0xda7821,s*.535f,.015f,z,.16f,.046f,.17f);
                    Cube(harness,0xfff0a2,s*.535f,-.04f,z,.064f,.061f,.063f,true);
                }
            }
        }
        Transform GuardPart(Transform parent,string label,Vector3 position,DragonGeometry g)
        {
            var t=Part(parent,label,position);
            var mesh=JointMesh(g,label);
            wagonMeshes.Add(mesh);
            Dress(t,mesh);
            return t;
        }
        static void Brick(DragonGeometry g,int c,float x,float y,float z,float w,float h,float d,bool glow=false)
        {
            g.Box(new Vector3(x,y,z),w,h,d,c,false,glow);
        }
        // Separate articulated meshes. Only hostile riders use this rig.
        SkyThief MakeThief(Raider kind,Transform parent=null)
        {
            int scale=kind==Raider.Chapard?0x483364:kind==Raider.Enfumard?0x334170:0x843353;
            int sail=kind==Raider.Chapard?0xbf62d4:kind==Raider.Enfumard?0x928af9:0xef695d;
            int trim=kind==Raider.Chapard?0xffbe38:kind==Raider.Enfumard?0x86ece0:0xffe6aa;
            const int dark=0x251d41;
            var model=new SkyThief();
            var g=new DragonGeometry();
            void B(int c,float x,float y,float z,float w,float h,float d,bool glow=false)=>Brick(g,c,x,y,z,w,h,d,glow);
            B(scale,0,0,0,1.02f,.91f,1.54f);
            B(dark,0,-.25f,0,.91f,.56f,1.45f);
            B(sail,0,-.4f,.22f,.79f,.31f,1.39f);
            B(scale,0,.22f,.72f,.81f,.82f,.62f);
            B(0x643146,0,.45f,-.24f,.94f,.22f,.87f);
            for(int s=-1;s<=1;s+=2)
            {
                for(int j=-1;j<=1;j+=2)
                {
                    B(scale,s*.36f,-.5f,j*.47f,.31f,.42f,.32f);
                    B(dark,s*.36f,-.71f,j*.47f+.06f,.34f,.19f,.44f);
                    B(trim,s*.36f,-.77f,j*.47f+.28f,.22f,kind==Raider.Grappin?.33f:.1f,.12f);
                }
                // Little toll collector in a charcoal riding coat.
                B(0x252447,s*.39f,.49f,-.18f,.22f,.33f,.34f);
                B(0x492958,s*.39f,.91f,.03f,.20f,.30f,.51f);
                B(0xbd7449,s*.39f,.9f,.31f,.19f,.23f,.16f);
            }
            B(0x402b50,0,.87f,-.18f,.59f,.69f,.39f);
            B(trim,0,.69f,.03f,.13f,.13f,.05f,true);
            B(0xe4a16d,0,1.47f,-.16f,.56f,.54f,.56f);
            B(dark,0,1.48f,.135f,.625f,.205f,.06f);
            for(int s=-1;s<=1;s+=2) B(0xffdf83,s*.135f,1.48f,.175f,.1f,.067f,.03f,true);
            B(0x2d2145,0,1.73f,-.14f,.83f,.11f,.81f);
            B(0x3f2a58,0,1.91f,-.19f,.61f,.31f,.54f);
            B(sail,0,1.81f,-.19f,.64f,.08f,.57f);
            B(trim,0,1.84f,.118f,.15f,.14f,.044f,true);
            model.body=GuardPart(parent?parent:guardProps,raiders[(int)kind],Vector3.zero,g);
            g=new DragonGeometry();
            B(sail,0,0,0,.66f,.14f,.62f);
            for(int i=1;i<=5;i++) B(i==4?trim:sail,0,.013f*i,-.16f*i-.25f,.31f,.10f,.18f);
            model.scarf=GuardPart(model.body,"Foulard",new Vector3(0,1.21f,-.17f),g);

            g=new DragonGeometry();
            B(scale,0,0,.16f,1.16f,.86f,1.03f);
            B(dark,0,-.15f,.79f,.88f,.34f,.54f);
            B(sail,0,-.4f,.78f,.79f,.135f,.51f);
            for(int s=-1;s<=1;s+=2)
            {
                B(0x241733,s*.34f,.122f,.665f,.37f,.4f,.069f);
                B(0xffbe47,s*.34f,.1f,.709f,.255f,.273f,.054f,true);
                B(dark,s*.30f,.11f,.749f,.093f,.224f,.04f);
                B(0xfffffa,s*.27f,.17f,.779f,.065f,.08f,.035f,true);
                for(int k=0;k<3;k++) B(dark,s*(.24f+.113f*k),.245f+k*.052f,.739f,.138f,.105f,.088f);
                B(0x151126,s*.24f,-.05f,1.064f,.13f,.08f,.045f);
                B(0xffefb5,s*.33f,-.32f,1,.092f,.127f,.1f);
                for(int k=0;k<4;k++)
                {
                    float w=.235f-.042f*k;
                    B(k==3?0xffe5a0:trim,s*(.39f+k*.085f),.49f+.138f*k,-.05f-k*.168f,w,.19f,w+.07f);
                }
                B(dark,s*.665f,.14f,-.11f,.28f,.33f,.18f);
                B(sail,s*.747f,.24f,-.21f,.17f,.27f,.15f);
            }
            model.head=GuardPart(model.body,"Museau",new Vector3(0,.52f,.99f),g);
            for(int i=0;i<2;i++)
            {
                g=new DragonGeometry();
                int s=i==0?-1:1;
                for(int k=0;k<10;k++)
                {
                    float x=s*(.12f+.237f*k),y=.15f*Min(k,5)-.085f*Max(0,k-5);
                    float d=1.62f-k*.12f+(k%4==0?.23f:0),z=.53f-k*.07f;
                    B(dark,x,y,z,.27f,.225f,.26f);
                    B(k%4==0?scale:sail,x,y-.044f,z-d/2,.247f,.13f,d);
                    B(k%4==0?trim:dark,x,y-.079f,z-d,.25f,.158f,.18f);
                }
                model.wings[i]=GuardPart(model.body,"Aile",new Vector3(.38f*s,.15f,0),g);
            }
            g=new DragonGeometry();
            for(int i=0;i<8;i++)
            {
                float w=.48f-i*.039f,y=i*i*.022f,z=-.23f*i;
                B(scale,0,y,z,w,w,.37f);
                B(sail,0,y+w*.55f,z,.107f,.19f,.13f);
                if(i%2==0) continue;
                if(kind==Raider.Chapard)
                {
                    B(0xa0662e,0,y-.20f,z,.19f,.43f,.11f);
                    B(0xffbc2c,0,y-.46f,z,.30f,.27f,.27f,true);
                    B(0xffe07b,0,y-.577f,z,.36f,.071f,.349f,true);
                    B(0xa45a30,0,y-.64f,z,.14f,.13f,.14f);
                }
                else B(trim,0,y-.15f,z,.145f,.25f,.15f);
            }
            model.tail=GuardPart(model.body,"Queue",new Vector3(0,-.07f,-.68f),g);
            model.body.localScale=Vector3.one*(kind==Raider.Chapard?.88f:1.04f);
            return model;
        }

        void BuildGuardProps()
        {
            EnsureFlyerMaterial();
            guardProps=Part(trailRoot,"Les grelots du Val",Vector3.zero);
            var g=new DragonGeometry();
            void B(int c,float x,float y,float z,float w,float h,float d,bool glow=false)=>Brick(g,c,x,y,z,w,h,d,glow);
            B(0xb67840,0,0,0,1.14f,.76f,.91f);
            for(int i=-1;i<=1;i+=2)
            {
                B(0x71412f,0,i*.34f,0,1.23f,.13f,1);
                B(0xffbd3a,i*.423f,0,0,.1f,.9f,1.022f,true);
            }
            for(int i=0;i<6;i++)
            {
                float x=(i%3-1)*.321f,z=i<3?.21f:-.21f;
                B(i%2==0?0xc63834:0xff6935,x,.45f,z,.269f,.26f,.26f);
                B(0x78a03a,x+.052f,.598f,z,.109f,.066f,.079f);
            }
            appleCrate=GuardPart(guardProps,"Caisse de pommes",Vector3.zero,g);
            g=new DragonGeometry();
            B(0x603829,0,0,0,.058f,1.56f,.061f);
            B(0xffc64a,0,.8f,0,.153f,.16f,.153f,true);
            for(int j=0;j<5;j++) B(j==1?0xffdf6c:0x773b9e,.08f+j*.14f,.39f,0,.14f,.59f-.08f*j,.053f,true);
            convoyFlag=GuardPart(guardProps,"Fanion d’escorte",Vector3.zero,g);
            g=new DragonGeometry();
            for(int s=-1;s<=1;s+=2)
            {
                B(0x714633,s*1.72f,2.1f,0,.22f,4.2f,.23f);
                B(0xffb32a,s*1.72f,3.98f,0,.55f,.49f,.5f,true);
                B(0x4d315b,s*1.72f,4.27f,0,.70f,.16f,.64f);
            }
            for(int j=-4;j<=4;j++)
                B(j%2==0?0xffc14b:0x8632a1,j*.35f,4.6f+.041f*j*j,0,.36f,.25f,.204f,true);
            escortGoal=GuardPart(guardProps,"Relais du Val",Vector3.zero,g);
            g=new DragonGeometry();
            for(int k=0;k<28;k++)
            {
                float a=2*PI*k/28;
                B(k%3==0?0xffba39:0xffefad,Sin(a),.05f*Sin(2*a),Cos(a),.12f,.09f,.12f,true);
            }
            callWave=GuardPart(guardProps,"Écho du cor",Vector3.zero,g);
            for(int j=0;j<soot.Length;j++)
            {
                g=new DragonGeometry();
                B(j%2==0?0x765390:0x483664,0,0,0,1,.86f,1.24f);
                B(0xae86ce,.2f,.48f,0,.62f,.22f,.58f);
                soot[j]=GuardPart(guardProps,"Brume d’Enfumard",Vector3.zero,g);
            }
        }

        void DrawGuardActors(bool visible)
        {
            if(!visible)
            {
                if(guardProps && guardProps.gameObject.activeSelf) guardProps.gameObject.SetActive(false);
                return;
            }
            if(!guardProps) BuildGuardProps();
            if(!guardProps.gameObject.activeSelf) guardProps.gameObject.SetActive(true);
            var e=Patrol;
            var cart=protectedCart;
            float t=e.clock;
            var heading=Quaternion.Euler(0,cart.heading,0);
            convoyFlag.SetPositionAndRotation(cart.pos+heading*new Vector3(-.69f,2.6f,-1.23f),heading);
            bool relay=e.Remaining<85 && e.committed;
            escortGoal.gameObject.SetActive(relay);
            if(relay)
            {
                var end=e.At(valley,guardLine,e.Remaining);
                escortGoal.SetPositionAndRotation(end.pos,Quaternion.Euler(0,end.heading,0));
            }
            float pulse=gustTime>0?1-gustTime/.76f:Clamp01((1.65f-e.shoutDelay)/.58f);
            callWave.gameObject.SetActive(pulse>0 && pulse<1);
            callWave.position=player.State.feet+Vector3.up*1.5f;
            callWave.localScale=new Vector3(1+(gustTime>0?23:8)*pulse,1,1+(gustTime>0?23:8)*pulse);
            var chest=appleCrate;
            if(e.stage==GuardStage.Crate)
            {
                float fall=SmoothStep(0,1,t/.5f);
                chest.position=parcelPoint+Vector3.up*((1-fall)*1.8f+.17f*Sin(t*4));
                chest.rotation=Quaternion.Euler(0,t*55,0);
            }
            else if(e.stage==GuardStage.Chase)
            {
                chest.position=raiderPoint-Vector3.up*1.2f;
                chest.rotation=Quaternion.Euler(0,lookout.heading,8*Sin(t*4));
            }
            else
            {
                chest.position=cart.pos+heading*new Vector3(0,1.07f,-1.62f);
                chest.rotation=heading;
            }
            bool smoke=e.stage==GuardStage.Dive && e.Enemy==Raider.Enfumard && !e.spoiled;
            for(int j=0;j<soot.Length;j++)
            {
                var bit=soot[j];
                if(bit.gameObject.activeSelf!=smoke) bit.gameObject.SetActive(smoke);
                if(!smoke) continue;
                float a=j*2.39f+t*.77f;
                bit.position=raiderPoint+new Vector3(Sin(a)*1.85f,.7f*Cos(3*a)-.39f,Cos(a)*1.25f);
                bit.localScale=Vector3.one*(.59f+.24f*Sin(t*3+j));
                bit.localRotation=Quaternion.Euler(0,67*j+t*13,0);
            }
            bool flee=e.stage==GuardStage.Flee && !e.wasStolen || e.stage==GuardStage.Crate;
            int which=e.Attack || flee && t<3.45f?(int)e.Enemy:-1;
            for(int i=0;i<3;i++)
                if(bandits[i]!=null && i!=which && bandits[i].body.gameObject.activeSelf) bandits[i].body.gameObject.SetActive(false);
            if(which<0) return;
            var m=bandits[which]??=MakeThief(e.Enemy);
            bool reset=!m.body.gameObject.activeSelf || t<.09f && e.stage==GuardStage.Dive;
            if(!m.body.gameObject.activeSelf) m.body.gameObject.SetActive(true);
            Vector3 point=raiderPoint;
            bool towards=e.stage==GuardStage.Dive?e.wavesDone%2==1:e.stage==GuardStage.Chase && t>7?Sin((t-7)*.46f)<0:true;
            float bank=Sin(3*t)*11;
            if(flee)
            {
                float up=Clamp01(t/3.45f);
                point+=Quaternion.Euler(0,lookout.heading,0)*new Vector3(5*Sin(t),up*up*37,35*up);
                bank=Sin(t*8)*38;
                m.body.localScale=Vector3.one*(e.Enemy==Raider.Chapard?.88f:1.04f)*(1-SmoothStep(0,1,(up-.55f)/.45f));
            }
            else m.body.localScale=Vector3.one*(e.Enemy==Raider.Chapard?.88f:1.04f);
            var rotation=Quaternion.Euler(flee?-27:e.stage==GuardStage.Dive?9:-6,lookout.heading+(towards?0:180),bank);
            m.body.position=point;
            m.body.rotation=reset?rotation:Quaternion.Slerp(m.body.rotation,rotation,1-Exp(-Time.deltaTime*9));
            float beat=t*(flee?14:e.Enemy==Raider.Grappin?8:6.7f);
            m.head.localRotation=Quaternion.Euler(flee?-19:5+6*Sin(beat*.46f),flee?42:16*Sin(t*2.5f),0);
            m.scarf.localRotation=Quaternion.Euler(Sin(beat)*17,6*Sin(beat*.64f),0);
            m.tail.localRotation=Quaternion.Euler(5*Cos(beat),Sin(beat*.51f)*24,0);
            float flap=Sin(beat)*(flee?42:29);
            m.wings[0].localRotation=Quaternion.Euler(0,0,-flap);
            m.wings[1].localRotation=Quaternion.Euler(0,0,flap);
        }
    }
}
