using UnityEngine;
using static UnityEngine.Mathf;

namespace Valcraft
{
    public sealed partial class Game
    {
        Transform port,beaconRay,whale,seaRider,tailStock,fluke;
        readonly Transform[] seaFins=new Transform[2],spray=new Transform[9],wreckFlags=new Transform[3];
        Mesh basinSurface;
        Material lagoon;
        Vector3 whaleMotion;
        float whaleYaw;
        bool OnWhale => QuestSky.Mission && CurrentLeg==4 && Visit.kind==VisitKind.Whale &&
            Story.WhaleRide && player.State.riding && player.State.breed==Visit.breed && skyLocal==4;
        void ClosePort()
        {
            if (port) { port.gameObject.SetActive(false); Destroy(port.gameObject); }
            if (basinSurface) Destroy(basinSurface);
            if (lagoon) Destroy(lagoon);
            port=whale=seaRider=beaconRay=null;
            whaleMotion=Vector3.zero;
        }
        void Shipwreck(int n,Vector3 position,int tone)
        {
            var ship=Part(port,"Épave",position);
            ship.localRotation=Quaternion.Euler(0,39*n-32,0);
            for (int j=-8;j<=8;j++)
            {
                float beam=5-.042f*j*j;
                Cube(ship,0x86462d,0,.03f,j,beam*2,.24f,1);
                for (int side=-1;side<=1;side+=2)
                {
                    if (side==1 && j>0 && j<4) continue;
                    Cube(ship,j%3==0?0xab6038:0x62382b,side*beam,.7f,j,.65f,1.4f+j*j*.035f,1);
                }
            }
            var mast=Part(ship,"Mât",new Vector3(1,0,5));
            mast.localRotation=Quaternion.Euler(0,0,19);
            Cube(mast,0x663829,0,5,0,.55f,11,.55f);
            Cube(mast,0xca9651,0,9,0,8,.35f,.35f);
            for (int j=-3;j<=3;j++)
                Cube(mast,j%2==0?0xffefb8:tone,j,7+.2f*(j%3),.25f,1,4-.4f*Abs(j),.25f);
            var pennant=wreckFlags[n]=Part(mast,"Fragment",new Vector3(0,11,0));
            Cube(pennant,0xffdda1,1.5f,0,0,3,1.9f,.22f,true);
            Cube(pennant,tone,1.3f,0,-.15f,1,.65f,.14f);
        }
        void BuildPort()
        {
            port=Part(transform,"Mer des brumes",(Vector3)valley.Peaks[4]+new Vector3(.5f,1,.5f));
            var water=Part(port,"Vasque",new Vector3(0,-.24f,-100));
            const int sides=128;
            var pts=new Vector3[sides+1];
            var triangles=new int[sides*3];
            for(int j=0;j<sides;j++)
            {
                float a=j*2*PI/sides;
                pts[j+1]=new Vector3(44.3f*Sin(a),0,44.3f*Cos(a));
                triangles[3*j+1]=j+1; triangles[3*j+2]=(j+1)%sides+1;
            }
            basinSurface=new Mesh{name="Cité engloutie",vertices=pts,triangles=triangles};
            water.gameObject.AddComponent<MeshFilter>().sharedMesh=basinSurface;
            lagoon=new Material(Resources.Load<Shader>("TidalGlass"));
            water.gameObject.AddComponent<MeshRenderer>().sharedMaterial=lagoon;
            beaconRay=Part(port,"Feu du port",new Vector3(-86,34,-52));
            for(int j=0;j<20;j++) Cube(beaconRay,0xffdd85,0,0,2+j*3,.66f+.18f*j,.45f+.08f*j,2.4f,true);
            for(int j=0;j<3;j++)
            {
                var wreck=SkyStory.Route(4)[3+j];
                Shipwreck(j,new Vector3(wreck.x,0,wreck.z),j==0?0xe49832:j==1?0x2a88b4:0xdb3e41);
            }
            BuildWhale();
        }

        // Head, two swimming fins and caudal peduncle use separate pivots.
        void BuildWhale()
        {
            whale=Part(port,"Nacreline",Vector3.zero);
            for(int z=-6;z<=8;z++)
            {
                float w=Sqrt(Max(1,81-z*z))*.58f;
                Cube(whale,0x24476d,0,-3,z,2*w,4.7f-.023f*z*z,1.08f);
                Cube(whale,0x4e8fab,0,-1.47f,z,w*1.86f,2.68f-.028f*z*z,1.08f);
                Cube(whale,0xb6e5e9,0,-5+.01f*z*z,z,w*1.8f,1.58f,1.08f);
                if (z%3==0) Cube(whale,0xa0ffe4,0,-.14f-.012f*z*z,z,.46f,.23f,.58f,true);
            }
            tailStock=Part(whale,"Queue",new Vector3(0,-3,-6));
            for(int i=1;i<=6;i++)
                Cube(tailStock,0x325779,0,.07f*i,-i,7-i*.78f,4.6f-i*.5f,1.24f);
            fluke=Part(tailStock,"Nageoire caudale",new Vector3(0,.4f,-6));
            for(int s=-1;s<=1;s+=2)
            {
                var fin=seaFins[s<0?0:1]=Part(whale,"Nageoire pectorale",new Vector3(4.4f*s,-3.3f,2));
                for (int j=0;j<7;j++)
                {
                    Cube(fin,j==6?0xa9f4f3:0x426b91,s*j,0,-.58f*j,1.22f,1.26f-.12f*j,4.9f-.53f*j);
                    Cube(fluke,0x376c89,s*j,.1f*j,-.4f*j,1.25f,.76f,5.1f-.62f*j);
                }
                Cube(whale,0x0c2036,4.59f*s,-2.61f,4,.78f,.94f,.99f);
                Cube(whale,0xedffff,4.99f*s,-2.41f,4.16f,.14f,.33f,.34f,true);
                for (int k=0;k<4;k++) Cube(whale,0x77eddd,s*(5.2f-.086f*k),-2,-k,.38f,.34f,.45f,true);
            }
            Cube(whale,0xde9d56,0,.12f,-.5f,2.4f,.42f,2.7f);
            seaRider=Instantiate(rider,whale,false);
            seaRider.localPosition=new Vector3(0,.5f,-.5f);
            seaRider.localScale=Vector3.one*1.35f;
            for(int k=0;k<9;k++)
            {
                var drop=spray[k]=Part(whale,"Évent",Vector3.zero);
                Cube(drop,0x9ffffe,0,0,0,.27f,.64f,.27f,true);
            }
        }

        void TideScene(float dt)
        {
            if (skyLocal!=4 || !QuestSky.opened)
            {
                if (port) ClosePort();
                if (QuestSky.Mission && Visit.kind==VisitKind.Whale) Story.aboard=false;
                return;
            }
            if (!port) BuildPort();
            int step=Story.Done(4)?100:QuestSky.Mission && CurrentLeg==4?Story.step:0;
            beaconRay.gameObject.SetActive(step>0);
            beaconRay.Rotate(0,dt*38,0);
            for(int k=0;k<3;k++) wreckFlags[k].gameObject.SetActive(step<=3+k);
            bool riding=OnWhale;
            if (!riding && step==8) Story.aboard=false;
            whale.gameObject.SetActive(step>=7);
            if (!whale.gameObject.activeSelf) return;
            float t=heartbeat*2;
            seaRider.gameObject.SetActive(riding);
            if (riding) whale.position=player.State.feet;
            else
            {
                var berth=step<=8?SkyStory.Buoy(valley,step==7?0:Story.progress):(Vector3)valley.Peaks[4]+new Vector3(38,21,-40);
                whale.position=berth+Vector3.up*Sin(t*.42f);
            }
            whaleYaw=riding?LerpAngle(whaleYaw,player.State.yaw,1-Exp(-dt*5)):310;
            whale.rotation=Quaternion.Euler((riding?-whaleMotion.y*1.3f:0)+Sin(t)*2,whaleYaw,Sin(t*.62f)*3);
            tailStock.localRotation=Quaternion.Euler(Sin(t-.6f)*14,0,0);
            fluke.localRotation=Quaternion.Euler(Sin(t-1.6f)*21,0,0);
            for(int k=0;k<2;k++) seaFins[k].localRotation=Quaternion.Euler(0,0,(k==0?-1:1)*(Sin(t-.3f)*13-15));
            for(int j=0;j<9;j++)
            {
                float a=Repeat(heartbeat*.4f+j*.07f,2);
                spray[j].gameObject.SetActive(a<1);
                spray[j].localPosition=new Vector3(Sin(j*2.4f)*a*3,20*a*(1-a),4+Cos(j*2.4f)*a*3);
            }
        }

        bool EmbarkWhale()
        {
            var s=player.State;
            var p=SkyStory.Buoy(valley,Story.progress);
            if (!s.riding || s.breed!=Visit.breed || !Drake.Adult || (s.feet-p).sqrMagnitude>7*7 || player.Blocked(p))
            { Notify("Avec Nacré, approche du dos de Nacreline au dernier repère."); return true; }
            Story.aboard=true;
            whaleMotion=Vector3.zero;
            whaleYaw=s.yaw;
            s.feet=p;
            player.ClearFall();
            dirty=true;
            Chime(1);
            SaveNow();
            return true;
        }

        void SwimSky(Vector3 input,bool sprint,float dt)
        {
            var s=player.State;
            s.yaw=Repeat(s.yaw+input.x*75*dt,360);
            var goal=Quaternion.Euler(0,s.yaw,0)*new Vector3(0,input.y*10,input.z*(sprint?23:15));
            whaleMotion=Vector3.MoveTowards(whaleMotion,goal,dt*24);
            if ((s.feet-(Vector3)valley.Peaks[4]).sqrMagnitude>=252*252 && Vector3.Dot(s.feet-(Vector3)valley.Peaks[4],whaleMotion)>0)
                whaleMotion=Vector3.zero;
            float floor=valley.Peaks[4].y+11;
            if (s.feet.y<=floor && whaleMotion.y<0) whaleMotion.y=0;
            player.Step(Vector3.zero,false,false,dt,whaleMotion);
        }

        void SeaCamera()
        {
            wyrm.gameObject.SetActive(false);
            var s=player.State;
            var view=Quaternion.Euler(Clamp(s.pitch+13,-25,54),s.yaw,0);
            var eyeAt=s.feet+Vector3.up*2.8f;
            var arm=view*new Vector3(0,3.8f,-23);
            float reach=1;
            for (int n=1;n<60;n++)
            {
                if (valley.Passage(Vector3Int.FloorToInt(eyeAt+arm*(n/60f)))) continue;
                reach=(n-1)/60f; break;
            }
            eye.transform.SetPositionAndRotation(eyeAt+arm*reach,view);
            focusBox.SetActive(false);
        }
    }
}
