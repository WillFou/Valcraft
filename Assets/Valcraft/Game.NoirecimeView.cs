using UnityEngine;
using static UnityEngine.Mathf;
using static Valcraft.NoirecimeQuest;

namespace Valcraft
{
    public sealed partial class Game
    {
        Transform nightRoot,nightPointer,nightBurst;
        Nestling nightFriend;
        readonly SkyThief[] sentries=new SkyThief[2];
        bool nightFollower;
        float nightLeap;
        readonly Transform[] courtyards=new Transform[3],lanternArcs=new Transform[GateCount],
            bellModels=new Transform[3],bellLight=new Transform[3];
        static readonly int[] ChimeColors={0x37edca,0xffbb39,0xbd79ff};

        // Same silhouette at the court, on the ground, at the refuge and in flight.
        void ChapardDetails(Transform body,Transform head,Transform[] fins,Transform[] segments)
        {
            for(int s=-1;s<=1;s+=2)
            {
                for(int j=0;j<4;j++)
                {
                    Cube(head,Deep,s*(.22f+.096f*j),.295f+.048f*j,.614f,.14f,.094f,.069f);
                    Cube(head,j==3?0xffeca3:Amber,s*(.41f+.078f*j),.52f+.125f*j,-.19f-.15f*j,
                        .215f-.034f*j,.19f,.235f-.026f*j);
                }
                Cube(head,0xffe6bf,s*.26f,-.27f,.87f,.095f,.166f,.08f);
                Cube(body,0x993c77,s*.452f,.24f,.46f,.10f,.22f,.33f);
                for(int i=1;i<8;i+=2)
                    Cube(fins[s<0?0:1],Amber,s*(i+.48f)*.225f,i<4?i*.16f-.06f:.58f-(i-4)*.085f,
                        .38f-i*.075f-(1.35f-.12f*i-.18f*(i%3)),.22f,.14f,.14f,true);
            }
            Cube(body,0xa84985,0,.3f,.64f,.90f,.15f,.58f);
            Cube(body,0xffd64b,0,.21f,.95f,.25f,.235f,.10f,true);
            for(int k=1;k<=4;k++)
            {
                var joint=segments[k];
                Cube(joint,0x93542b,0,-.17f,-.16f,.064f,.29f,.07f);
                Cube(joint,0xffb637,0,-.336f,-.16f,.188f,.173f,.18f,true);
                Cube(joint,0xffe79a,0,-.423f,-.16f,.22f,.046f,.20f,true);
                Cube(joint,0x884829,0,-.49f,-.16f,.071f,.086f,.073f);
            }
        }

        void BuildNoirecimeActors()
        {
            EnsureFlyerMaterial();
            nightRoot=Part(trailRoot,"Noirecime",Vector3.zero);
            sentries[0]=MakeThief(Raider.Enfumard,nightRoot);
            sentries[1]=MakeThief(Raider.Grappin,nightRoot);
            nightFriend=new Nestling();
            BuildFlyer(Dragon.Chapard,nightFriend);
            nightFriend.body.SetParent(nightRoot,false);
            var g=new DragonGeometry();
            void B(int c,float x,float y,float z,float w,float h,float d,bool light=false)
                =>Brick(g,c,x,y,z,w,h,d,light);
            Transform Batch(string label,Vector3 position)
            {
                var item=GuardPart(nightRoot,label,position,g);
                g=new DragonGeometry();
                return item;
            }
            for(int k=0;k<3;k++)
            {
                B(0xd3364c,0,0,0,1.12f,1.05f,1.06f);
                for(int sign=-1;sign<=1;sign+=2)
                    B(0xfc5846,sign*.31f,.29f,0,.71f,.64f,.88f);
                B(0xffc28a,-.25f,.26f,-.55f,.15f,.26f,.08f,true);
                B(0x71412f,0,.76f,0,.14f,.39f,.16f);
                B(0x70ed75,.28f,.86f,0,.49f,.17f,.36f);
                for(int j=0;j<9;j++)
                {
                    float angle=2*PI*j/9;
                    B(0xffcc61,Sin(angle)*.92f,-.81f,Cos(angle)*.92f,.12f,.1f,.14f,true);
                }
                courtyards[k]=Batch("Pomme de Chapard",Point(valley,Fruit+k));
            }
            // Inlaid light panels around the five arches. Stone pillars are real voxels.
            for(int k=0;k<GateCount;k++)
            {
                for(int s=-1;s<=1;s+=2)
                {
                    for(int j=0;j<8;j++)
                        B(0xffc654,s*4.44f,j+.5f,0,.115f,.76f,1.02f,true);
                    for(int j=0;j<6;j++)
                    {
                        float x=s*(4.42f-j*.81f),y=8.24f+j*.52f;
                        B(0xffe599,x,y,0,.84f,.64f,1.18f,true);
                    }
                }
                for(int j=-4;j<=4;j++)
                    B(0xffbc38,j,.08f,0,.86f,.13f,.29f,true);
                lanternArcs[k]=Batch("Arche de guet",Point(valley,Passage+k));
                if(k!=2) lanternArcs[k].localRotation=Quaternion.Euler(0,90,0);
            }
            for(int k=0;k<3;k++)
            {
                int c=ChimeColors[k];
                B(0x653958,0,3.8f,0,.24f,7.6f,.24f);
                B(0xffc75c,0,-.16f,0,.67f,.55f,.68f);
                B(c,0,-.85f,0,1.54f,1.05f,1.51f,true);
                B(c,0,-1.47f,0,1.97f,.61f,1.93f);
                B(0x572c56,0,-1.85f,0,2.1f,.19f,2.1f);
                B(c,0,-2.14f,0,2.69f,.48f,2.67f,true);
                B(0xffda73,0,-2.6f,0,.6f,.63f,.58f,true);
                for(int j=0;j<=k;j++) B(0xffffeb,(j-.5f*k)*.4f,-.97f,-.791f,.21f,.48f,.093f,true);
                bellModels[k]=Batch("Cloche "+Colors[k],Point(valley,Bell+k)+Vector3.up*6.9f);
                for(int j=0;j<32;j++)
                {
                    float angle=2*PI*j/32;
                    B(c,Sin(angle)*2.65f,.14f,Cos(angle)*2.65f,.5f,.14f,.52f,true);
                }
                bellLight[k]=Batch("Socle du beffroi",Point(valley,Bell+k));
            }
            // Royal nest and the broken collar laid on the floor.
            for(int i=0;i<32;i++)
            {
                float a=i*PI/16;
                B(i%2==0?0x975339:0xb16843,2.66f*Sin(a),.28f,2.66f*Cos(a),.68f,.55f,.68f);
                if(i%4==0) B(0xffca43,2.66f*Sin(a),.72f,2.66f*Cos(a),.37f,.41f,.37f,true);
            }
            Batch("Nid royal",Point(valley,Nest));
            for(int i=0;i<4;i++)
            {
                B(0xffcd38,0,1.2f-i*.39f,0,.62f+.37f*i,.41f,.58f,true);
                B(0xfff9bd,0,-.37f-i*.36f,0,1.72f-i*.38f,.37f,.53f,true);
            }
            nightPointer=Batch("Étoile guide",Vector3.zero);
            for(int j=0;j<48;j++)
            {
                float a=PI*j/24;
                B(j%2==0?0xffd864:0xff9dda,Sin(a),.24f*Sin(5*a),Cos(a),.08f,.18f,.08f,true);
            }
            nightBurst=Batch("Éclat des grelots",Vector3.zero);
        }

        // The two riders watch the gates from above and never start an escort.
        void NightWatch(float time)
        {
            for(int i=0;i<2;i++)
            {
                var m=sentries[i];
                float side=i==0?-1:1;
                float a=time*(.27f+.047f*i)+i*PI;
                var point=valley.Court(side*(44+26*Cos(a)),(i==0?-19:5)+32*Sin(a),32+3*Cos(a*2));
                float yaw=Atan2(-26*side*Sin(a),32*Cos(a))*Rad2Deg;
                m.body.SetPositionAndRotation(point,Quaternion.Euler(6*Sin(a*2),yaw,-17*side));
                m.body.localScale=Vector3.one*1.35f;
                m.head.localRotation=Quaternion.Euler(12+4*Cos(3*a),side*20,0);
                m.tail.localRotation=Quaternion.Euler(7*Sin(a*5),19*Sin(a*9),0);
                m.scarf.localRotation=Quaternion.Euler(12*Sin(7*time),3,0);
                float beat=Sin((5+i)*time)*28;
                for(int w=0;w<2;w++) m.wings[w].localRotation=Quaternion.Euler(0,0,w==0?-beat:beat);
            }
        }

        void AnimateNoirecime()
        {
            if(!InBlackrock)
            {
                if(nightRoot && nightRoot.gameObject.activeSelf) nightRoot.gameObject.SetActive(false);
                nightFollower=false;
                return;
            }
            if(!nightRoot) BuildNoirecimeActors();
            if(!nightRoot.gameObject.activeSelf) nightRoot.gameObject.SetActive(true);
            var q=NightQuest;
            var s=player.State;
            int goal=CurrentNightStop;
            float t=Time.time;
            NightWatch(t);
            for(int i=0;i<3;i++)
            {
                var fruit=courtyards[i];
                bool ripe=q.step==NightStep.Orchard && (q.apples&(1<<i))==0;
                if(fruit.gameObject.activeSelf!=ripe) fruit.gameObject.SetActive(ripe);
                if(ripe)
                {
                    fruit.position=Point(valley,Fruit+i)+Vector3.up*(1.48f+Sin(t*2.7f+i)*.32f);
                    fruit.rotation=Quaternion.Euler(0,t*56f+90*i,0);
                }
                bool lit=q.step>NightStep.Bells || (q.step==NightStep.Bells && goal==Bell+i);
                if(lit!=bellLight[i].gameObject.activeSelf) bellLight[i].gameObject.SetActive(lit);
                bellModels[i].localRotation=Quaternion.Euler(0,0,lit?Sin(t*3+i)*12:0);
            }
            for(int i=0;i<GateCount;i++)
            {
                bool show=q.step==NightStep.Arches?i<=q.arches:q.step>NightStep.Arches;
                if(lanternArcs[i].gameObject.activeSelf!=show) lanternArcs[i].gameObject.SetActive(show);
            }
            bool pointer=!q.Adopted;
            if(pointer!=nightPointer.gameObject.activeSelf) nightPointer.gameObject.SetActive(pointer);
            if(pointer)
            {
                float y=q.step==NightStep.Arches?6.9f:q.step==NightStep.Bells?3.1f:5.35f;
                nightPointer.position=Point(valley,goal)+Vector3.up*(y+.23f*Sin(3*t));
                nightPointer.rotation=Quaternion.Euler(0,t*80,0);
            }
            bool flash=nightGlow>0;
            if(nightBurst.gameObject.activeSelf!=flash) nightBurst.gameObject.SetActive(flash);
            if(flash)
            {
                float f=1-nightGlow/1.5f;
                nightBurst.position=s.feet+Vector3.up*(.2f+5*f);
                nightBurst.localScale=Vector3.one*(1+4*f);
                nightBurst.rotation=Quaternion.Euler(0,90*f,0);
            }
            var m=nightFriend;
            if(m.body.gameObject.activeSelf==q.Adopted) m.body.gameObject.SetActive(!q.Adopted);
            if(q.Adopted) return;
            bool follow=q.step==NightStep.Arches || q.step==NightStep.Bells;
            int resting=q.step==NightStep.Meet?Welcome:q.step==NightStep.Trust?Nest:Picnic;
            Vector3 p=follow?s.feet+Quaternion.Euler(0,s.yaw,0)*new Vector3(2.94f,2.55f,1.55f):
                Point(valley,resting)+Vector3.up*(resting==Nest?1.52f:1.88f);
            if(q.step==NightStep.Orchard && nightLeap>0)
            {
                nightLeap=Max(0,nightLeap-Time.deltaTime);
                float elapsed=1-nightLeap/5;
                Vector3 from=Point(valley,Welcome)+Vector3.up*1.88f;
                p=Vector3.Lerp(from,p,SmoothStep(0,1,elapsed));
                // Swing past the west tower, then glide down to the bridge.
                p.x+=13*Sin(PI*elapsed);
                p.y+=12*Sin(PI*elapsed);
            }
            p.y+=Sin(t*2.2f)*.21f;
            Vector3 dir=follow?Point(valley,goal)-p:s.feet-p;
            if(nightLeap>0 && q.step==NightStep.Orchard) dir=Point(valley,Picnic)-p;
            float yaw=Atan2(dir.x,dir.z)*Rad2Deg;
            bool smooth=nightFollower && (m.body.position-p).sqrMagnitude<24*24;
            float tween=smooth?1-Exp(-Time.deltaTime*6):1;
            m.body.position=Vector3.Lerp(m.body.position,p,tween);
            m.body.rotation=Quaternion.Slerp(m.body.rotation,Quaternion.Euler(0,yaw,follow?6*Sin(3*t):0),tween);
            m.body.localScale=Vector3.one*1.04f;
            m.head.localRotation=Quaternion.Euler(5*Sin(t*2),9*Sin(t*1.6f),q.step==NightStep.Trust?16:0);
            for(int j=0;j<5;j++) m.tail[j].localRotation=Quaternion.Euler(-5,Sin(t*3-j*.6f)*14,0);
            float flap=Sin(t*(follow?7:4.5f))*(follow?32:17);
            m.wings[0].localRotation=Quaternion.Euler(0,0,-flap);
            m.wings[1].localRotation=Quaternion.Euler(0,0,flap);
            nightFollower=true;
        }
    }
}
