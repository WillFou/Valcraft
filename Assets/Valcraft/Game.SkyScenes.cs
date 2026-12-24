using UnityEngine;
using static UnityEngine.Mathf;

namespace Valcraft
{
    public sealed partial class Game
    {
        Transform islandProps,leaves,arrivalDragon,arrivalHead;
        readonly Transform[] arrivalFins=new Transform[2],arrivalTail=new Transform[5];
        readonly Transform[] streams=new Transform[3],wingsLeft=new Transform[5],wingsRight=new Transform[5],insects=new Transform[5];
        readonly Vector3[] rests=new Vector3[5];
        int islandVisual=-1,followingWing=-1;
        float bloomAge;
        bool riseLeaves;

        void ClearIsland()
        {
            if (islandProps) { islandProps.gameObject.SetActive(false); Destroy(islandProps.gameObject); }
            islandProps=leaves=arrivalDragon=arrivalHead=null;
            for (int j=0;j<5;j++) insects[j]=wingsLeft[j]=wingsRight[j]=null;
            for (int j=0;j<3;j++) streams[j]=null;
            islandVisual=followingWing=-1;
        }

        void ApplyIslandChanges(SkyVisit old)
        {
            if (old.kind==VisitKind.Frost || old.kind==VisitKind.Shatter)
            {
                bool frost=old.kind==VisitKind.Frost;
                valley.OpenCrystalPass(frost,out var lo,out var hi);
                terrain.Refresh(lo,hi);
            }
            if (CurrentLeg==0 && old.breed==0 && old.z==44) { riseLeaves=true; bloomAge=0; }
        }

        void UpdateIsland(float dt)
        {
            int id=skyLocal;
            if (id<0 || id>1 || !QuestSky.opened)
            {
                if (islandProps) ClearIsland();
                return;
            }
            int step=Story.Done(id)?SkyStory.Route(id).Length:QuestSky.Mission && CurrentLeg==id?Story.step:0;
            // Taking nectar does not move a butterfly. The same scenery stays in place.
            int stage=id==0 && step>=7 && step<22 && (step-7)%3==1 ? step-1 : step;
            int tag=id*1000+stage;
            if (islandVisual!=tag)
            {
                ClearIsland();
                islandVisual=tag;
                islandProps=Part(transform,"Les sept couleurs",(Vector3)valley.Peaks[id]+new Vector3(.5f,1,.5f));
                if (id==0) GardenProps(step);
                else MineProps(step);
            }
            if (leaves)
            {
                bloomAge+=dt;
                leaves.localScale=Vector3.one*(riseLeaves?.08f+.92f*SmoothStep(0,1,bloomAge/3.5f):1);
                if (bloomAge>=3.5f) riseLeaves=false;
            }
            for (int j=0;j<streams.Length;j++)
            {
                var current=streams[j];
                if (!current) continue;
                current.localPosition=new Vector3(0,.15f+.03f*Sin(2*heartbeat+j),-Repeat(heartbeat*4,4));
            }
            for (int j=0;j<5;j++)
            {
                if (!insects[j]) continue;
                float a=heartbeat*1.72f+j;
                var insect=insects[j];
                if (followingWing==j)
                {
                    Vector3 spot=player.State.feet+Quaternion.Euler(0,player.State.yaw,0)*new Vector3(2f,1.65f+.43f*Sin(a*3),-.54f);
                    insect.position=Vector3.Lerp(insect.position,spot,1-Exp(-dt*5));
                    insect.rotation=Quaternion.Euler(0,player.State.yaw,0);
                }
                else
                {
                    insect.localPosition=rests[j]+new Vector3(Sin(a)*1.5f,1.9f+.39f*Sin(a*2),Cos(a)*1.5f);
                    insect.localRotation=Quaternion.Euler(0,90+a*Rad2Deg,0);
                }
                float flap=34+Sin(a*7)*42;
                wingsLeft[j].localRotation=Quaternion.Euler(0,0,-flap);
                wingsRight[j].localRotation=Quaternion.Euler(0,0,flap);
            }
            if (arrivalDragon)
            {
                float a=heartbeat*2;
                arrivalHead.localRotation=Quaternion.Euler(5*Sin(a),24*Sin(a*.6f),0);
                for(int k=0;k<2;k++) arrivalFins[k].localRotation=Quaternion.Euler(0,0,(k>0?1:-1)*Sin(a*2)*24);
                for(int k=0;k<5;k++) arrivalTail[k].localRotation=Quaternion.Euler(0,Sin(a-k*.32f)*10,0);
            }
            if (id==1 && step==5 && QuestSky.Mission && CurrentLeg==id) FragileIce();
        }

        void FragileIce()
        {
            Vector3 f=player.State.feet-(Vector3)valley.Peaks[1];
            if (f.y< -24.2f || f.y> -22.6f || f.z< -54 || f.z> -31) return;
            int row=Clamp(RoundToInt((f.z+52.5f)/5f),0,4);
            int safe=80+(row==0?0:row<3?-3:3);
            int x=FloorToInt(f.x),z=FloorToInt(f.z);
            if (Abs(x-safe)<=1 || Abs(x-80)>7) return;
            var cell=valley.Peaks[1]+new Vector3Int(x,-25,z);
            if (valley.Get(cell)!=Block.Ice || !valley.Natural(cell)) return;
            valley.Set(cell,Block.Air);
            terrain.Refresh(cell);
            speaker.PlayOneShot(iceHit);
            dirty=true;
            Notify("La glace craque !   •   En selle, suis les dalles turquoise.");
        }

        void Bloom(Transform parent,float x,float y,float z,float size,int color)
        {
            Cube(parent,0x478545,x,y+.55f*size,z,.15f*size,1.1f*size,.15f*size);
            for (int j=0;j<4;j++)
                Cube(parent,color,x+.37f*size*Sin(PI*j/2),y+size,z+.37f*size*Cos(PI*j/2),.53f*size,.25f*size,.53f*size);
            Cube(parent,0xffef82,x,y+1.23f*size,z,.38f*size,.32f*size,.38f*size,true);
        }

        void Butterfly(int j,Vector3 position)
        {
            rests[j]=position;
            var bug=insects[j]=Part(islandProps,"Papillon",position+Vector3.up*2);
            Cube(bug,0x463355,0,0,0,.18f,.18f,.94f);
            for (int k=-1;k<=1;k+=2)
            {
                var wing=Part(bug,"Aile",Vector3.zero);
                if (k<0) wingsLeft[j]=wing; else wingsRight[j]=wing;
                Cube(wing,SkyStory.PetalColors[j],k*.53f,0,.21f,1.12f,.1f,.68f,true);
                Cube(wing,SkyStory.PetalColors[j],k*.38f,0,-.39f,.79f,.1f,.42f,true);
                Cube(wing,0xfffbc3,k*.87f,.06f,.28f,.22f,.13f,.24f,true);
                Cube(bug,0x372c43,k*.13f,.14f,.47f,.08f,.32f,.11f);
            }
        }

        void GardenProps(int step)
        {
            var route=SkyStory.Route(0);
            for (int j=0;j<3;j++)
            {
                var v=route[j==0?0:j+1];
                bool flowing=step>(j==0?0:j+1);
                var spring=Part(islandProps,"Fontaine",new Vector3(v.x,v.y,v.z));
                for (int k=0;k<12;k++)
                {
                    float a=PI*k/6;
                    Cube(spring,flowing?0x88e3ff:0x80553c,3*Sin(a),.32f,3*Cos(a),1.2f,.64f,1.2f);
                }
                if (flowing)
                {
                    Cube(spring,0x3eafdb,0,.22f,0,4.7f,.45f,4.7f);
                    for(int t=-1;t<=1;t++) Cube(spring,0x7cedff,t*.58f,1.25f,0,.56f,3-Abs(t),.57f,true);
                }
                else for (int k=-2;k<=2;k++)
                    Cube(spring,0x663425,k*.8f,.55f+Abs(k)*.4f,1,.67f,1+Abs(k)*.5f,4);
                var valve=route[4+j];
                var wheel=Part(islandProps,"Vanne",new Vector3(valve.x+.8f,1.1f,valve.z));
                for (int k=0;k<12;k++)
                {
                    float a=PI*k/6;
                    Cube(wheel,step>4+j?0x79efd5:0xc78953,Sin(a),Cos(a),0,.46f,.46f,.48f);
                }
                Cube(wheel,0x755337,0,0,0,.25f,2,.25f);
                Cube(wheel,0x755337,0,0,0,2,.25f,.25f);
                if (step<=4+j) continue;
                var channel=Part(islandProps,"Canal",new Vector3(valve.x,0,valve.z));
                channel.localRotation=Quaternion.Euler(0,j==0?-90:j==1?180:90,0);
                Cube(channel,0x2584c9,0,.06f,-16,1.29f,.13f,32);
                var ripple=streams[j]=Part(channel,"Filets d’eau",Vector3.zero);
                for (int k=0;k<8;k++)
                {
                    Cube(ripple,0x99ecff,Sin(k)*.25f,0,-4*k,.66f,.05f,1.45f,true);
                    Bloom(channel,k%2==0?2:-2,0,-k*4,1.14f,SkyStory.PetalColors[j]);
                }
            }
            if (step>=7)
                for (int n=0;n<5;n++)
                {
                    int first=7+3*n;
                    var flower=route[first]; var spot=route[first+1]; var bed=route[first+2];
                    Bloom(islandProps,flower.x,0,flower.z,2.4f,SkyStory.PetalColors[n]);
                    bool home=step>first+2;
                    if (step==first+2) followingWing=n;
                    Butterfly(n,home?new Vector3(bed.x,0,bed.z):new Vector3(spot.x,0,spot.z));
                    for (int k=-1;k<=1;k++)
                        Bloom(islandProps,bed.x+k*1.35f,0,bed.z+1,home?1.7f:.72f,SkyStory.PetalColors[n]);
                }
            if (step>=23)
            {
                leaves=Part(islandProps,"Cime en fleurs",new Vector3(0,31,62));
                for (int j=0;j<5;j++)
                {
                    float angle=j*2.4f;
                    var limb=Part(leaves,"Branche fleurie",new Vector3(Sin(angle)*26,-7+j*4,Cos(angle)*26));
                    limb.localRotation=Quaternion.Euler(0,angle*Rad2Deg,0);
                    Cube(limb,0x805436,0,-2,-4,4,4,18);
                    for (int k=0;k<5;k++)
                        Cube(limb,k==4?0xff99c0:0x519452+k*0x050302,0,k*2,0,19-k*2,2.2f,15-k);
                    for(int k=-2;k<=2;k++) Cube(limb,0xffb3d1,k*3.4f,1.3f,7,2.7f,3,2.6f);
                }
                for(int j=0;j<6;j++) Cube(leaves,j<4?0x61a84e:0xf8a1b5,0,8+j*2,0,31-j*3,3,30-j*3);
                if (step==23) NestFriend(14,new Vector3(0,1.3f,65));
            }
        }

        void NestFriend(int id,Vector3 pos)
        {
            BuildDragon(id,out arrivalDragon,out arrivalHead,arrivalFins,arrivalTail,true);
            arrivalDragon.SetParent(islandProps,false);
            arrivalDragon.localPosition=pos;
            arrivalDragon.localRotation=Quaternion.Euler(0,180,0);
            arrivalDragon.localScale=Vector3.one*1.48f;
        }

        void MineProps(int step)
        {
            var route=SkyStory.Route(1);
            for (int j=0;j<3;j++)
            {
                var v=route[j];
                var flag=Part(islandProps,"Feuillet",new Vector3(v.x+2,0,v.z));
                Cube(flag,0x8c4e32,0,1.85f,0,.26f,3.7f,.26f);
                Cube(flag,j<step?0x5beab8:0xff9f4b,1,3.1f,0,2.2f,1.1f,.21f,true);
                Cube(flag,0xffe6aa,-1.7f,.38f,0,1.8f,.16f,1.26f);
            }
            if (step>3)
                for (int j=0;j<=25;j+=2)
                    Bloom(islandProps,85,-j,j-112,.84f,0x4be4bd);
            if (step<=4)
            {
                for (int j=-5;j<=5;j++)
                    Cube(islandProps,j%3==0?0xacfbff:0x3dbee8,80+j,-16,-66,1.01f,18,.92f);
                Cube(islandProps,0x55abdc,80,-28.8f,-63,14,.32f,9);
            }
            if (step>=5)
                for(int j=0;j<5;j++)
                {
                    int x=j==0?80:j<3?77:83;
                    Cube(islandProps,0x68ded7,x,-24.95f,-53+j*5,3,.09f,3,true);
                }
            for (int n=0;n<3;n++)
            {
                int z=-4+21*n;
                bool lit=step>7+n;
                for (int side=-1;side<=1;side+=2)
                {
                    int x=80+side*7;
                    Cube(islandProps,0x6577a3,x,-23,z,2,4,2);
                    for (int k=-2;k<=2;k++)
                        Cube(islandProps,lit?0xffd66a:0x8acdf1,x,-19+k,z+k*side,.44f,1.12f,1.45f,true);
                }
                if (lit) Cube(islandProps,0xffdf83,80,-19,z,14,.24f,.24f,true);
            }
            if (step>=7 && step<=11)
            {
                NestFriend(15,new Vector3(80,-23.4f,63));
                for (int j=0;j<8;j++)
                {
                    float angle=j*PI/4;
                    if (step<11 && j!=4)
                        Cube(islandProps,0x89deff,80+3*Sin(angle),-21,63+3*Cos(angle),.8f,9,.8f,true);
                }
                for (int j=-1;j<=1;j++)
                {
                    Cube(islandProps,0x45607b,80+j*6,-23,54,1.7f,4,1.7f);
                    Cube(islandProps,step==11?0x92e4ff:0xff993a,80+j*6,-20,54,1.5f,2.2f,1.5f,true);
                }
            }
        }
    }
}
