using UnityEngine;
using static UnityEngine.Mathf;

namespace Valcraft
{
    public sealed partial class Game
    {
        Transform foundry,solarOrb,railCart,cartRider,courlis,turbine,flue,whirl;
        readonly Transform[] shafts=new Transform[4],gauges=new Transform[4],railGaps=new Transform[3];
        readonly Transform[] propellers=new Transform[2],axles=new Transform[2];
        Mesh trackMesh;
        int workshopId=-1;
        float cartFraction,cartSpeed;
        int switchSide;
        bool driving;

        void CloseWorkshop()
        {
            if (foundry) { foundry.gameObject.SetActive(false); Destroy(foundry.gameObject); }
            if (trackMesh) Destroy(trackMesh);
            trackMesh=null;
            foundry=solarOrb=railCart=cartRider=courlis=turbine=flue=whirl=null;
            workshopId=-1; driving=false;
        }

        // A single mesh for the sleepers and the unbroken spans of the viaduct.
        void ForgeModel()
        {
            var g=new DragonGeometry();
            for(int j=0;j<3;j++)
            {
                var joint=railGaps[j]=Part(foundry,"Aiguillage",new Vector3((j-1)*56,4.14f,48+12*j));
                joint.localRotation=Quaternion.Euler(0,j==1?-27:14,0);
                for(int s=-1;s<=1;s+=2) Cube(joint,0xffd865,0,0,s*.71f,6,.17f,.18f,true);
                Cube(joint,0x854d22,0,-.08f,0,5,.15f,2);
            }
            for (int k=0;k<=336;k++)
            {
                float x=k*.5f-84,z=Valley.RailZ(k/56f);
                if (k%4==0) g.Box(new Vector3(x,4.02f,z),.42f,.14f,2.38f,0x763e30,false,false);
                if (Abs(x)<2.5f || Abs(Abs(x)-56)<2.5f) continue;
                for(int side=-1;side<=1;side+=2)
                    g.Box(new Vector3(x,4.14f,z+side*.71f),.61f,.18f,.33f,0xcabdb5,false,false);
            }
            var track=Part(foundry,"Chemin de fer",Vector3.zero);
            EnsureFlyerMaterial();
            trackMesh=JointMesh(g,"Rails de cuivre");
            track.gameObject.AddComponent<MeshFilter>().sharedMesh=trackMesh;
            track.gameObject.AddComponent<MeshRenderer>().sharedMaterial=flyerMaterial;
            var cart=railCart=Part(foundry,"Wagonnet du soleil",Vector3.zero);
            Cube(cart,0x764531,0,.37f,0,1.94f,.31f,2.85f);
            for (int s=-1;s<=1;s+=2)
            {
                Cube(cart,0xbc4e30,s*.91f,.86f,0,.18f,.83f,2.9f);
                Cube(cart,0xffd777,s*.91f,1.3f,0,.24f,.13f,2.98f);
                Cube(cart,0xcc6a35,0,.86f,s*1.35f,1.8f,.83f,.18f);
                Cube(cart,0xffe890,s*.58f,1,1.48f,.33f,.34f,.18f,true);
                var axle=axles[s<0?0:1]=Part(cart,"Essieu",new Vector3(0,.29f,s*.92f));
                for (int k=-1;k<=1;k+=2)
                {
                    Cube(axle,0x372f3e,k*.76f,0,0,.29f,.51f,.53f);
                    Cube(axle,0xf7a63b,k*.92f,0,0,.06f,.46f,.11f);
                }
            }
            cartRider=Instantiate(rider,cart,false);
            cartRider.localPosition=new Vector3(0,.89f,0);
            cartRider.gameObject.SetActive(false);
            flue=Part(foundry,"Fumée",new Vector3(-76,20,-48));
            for(int j=0;j<10;j++)
                Cube(flue,j<4?0xf9a04b:0x9e8792,(j%2==0?8:-8)+j*.34f,j*1.22f,0,1.3f+j*.14f,1.5f,1.7f);
            turbine=Rotor(foundry,new Vector3(71,5,14),0xff904d);
            solarOrb=Part(foundry,"Soleil miniature",new Vector3(0,6,-80));
            for (int j=-3;j<=3;j++)
            {
                float side=6-Abs(j)*.82f;
                Cube(solarOrb,j>1?0xffef99:0xffae34,0,j*.9f,0,side,1,side,true);
            }
            for (int j=0;j<14;j++)
            {
                var ray=Part(solarOrb,"Rayon",Vector3.zero);
                ray.localRotation=Quaternion.Euler(0,0,360*j/14f);
                Cube(ray,0xffce44,0,4.6f,0,.42f,j%2==0?2.3f:1.4f,.42f,true);
            }
        }

        Transform Rotor(Transform parent,Vector3 position,int tone)
        {
            var hub=Part(parent,"Rotor",position);
            Cube(hub,0xffd891,0,0,0,1.73f,1.73f,1.19f,true);
            for(int j=0;j<4;j++)
            {
                var blade=Part(hub,"Pale",Vector3.zero);
                blade.localRotation=Quaternion.Euler(0,0,j*90);
                Cube(blade,0x77533b,0,2.8f,0,.44f,5.6f,.37f);
                Cube(blade,tone,.83f,3.8f,0,1.36f,3.8f,.31f);
                Cube(blade,0xffe5a1,.83f,5.63f,0,1.4f,.34f,.41f);
            }
            return hub;
        }

        void StormModel()
        {
            int[] indices={0,1,2,4};
            for (int k=0;k<4;k++)
            {
                var spot=SkyStory.Route(3)[indices[k]];
                float h=k==2?21:k==1?18:16;
                var tower=Part(foundry,"Mât",new Vector3(spot.x,0,spot.z+6));
                Cube(tower,0x473d64,0,h*.5f,0,.7f,h,.7f);
                shafts[k]=Rotor(tower,new Vector3(0,h,-1),Spectrum[k+1]);
                gauges[k]=Part(tower,"Feu",new Vector3(0,h+7,0));
                Cube(gauges[k],0x64fffb,0,0,0,2,2,2,true);
            }
            courlis=Part(foundry,"Le Courlis",Vector3.zero);
            for (int j=-6;j<=6;j++)
            {
                float w=Sqrt(49-j*j)*.72f;
                Cube(courlis,Abs(j)==4?0xe35b43:j%3==0?0xffc266:0xffedbb,0,5,j*1.55f,w*2,w*1.72f,1.63f);
                Cube(courlis,0xb37448,0,5+w*.85f,j*1.55f,1,.27f,1.62f);
            }
            Cube(courlis,0x913e29,0,0,0,3.8f,1.76f,8.2f);
            Cube(courlis,0xf8b746,0,-.9f,0,3.3f,.39f,7.6f);
            Cube(courlis,0xa64139,0,7,-10,.6f,7,3.7f);
            for(int s=-1;s<=1;s+=2)
            {
                Cube(courlis,0xf9a152,s*2.7f,4.6f,-10,5.38f,.44f,4.5f);
                for(int j=-1;j<=1;j++)
                {
                    Cube(courlis,0x76d7f0,s*1.94f,.22f,j*2,.15f,.72f,1.12f,true);
                    Cube(courlis,0x715031,s*1.63f,1.8f,j*2,.15f,3,.15f);
                }
                var prop=propellers[s<0?0:1]=Part(courlis,"Hélice",new Vector3(s*2.5f,0,-4));
                Cube(prop,0xedc166,0,0,0,3,.23f,.14f);
                Cube(prop,0xedc166,0,0,0,.23f,3,.14f);
            }
            whirl=Part(foundry,"Mur des vents",new Vector3(0,0,34));
            for (int r=0;r<4;r++)
            for (int j=0;j<20;j++)
            {
                var curl=Part(whirl,"Nuage",Vector3.zero);
                curl.localRotation=Quaternion.Euler(0,j*18+r*11,0);
                Cube(curl,j%5==1?0x9aeafa:0x91abc6,0,9+r*11+Sin(j*.628f)*3.1f,9+10*r,4+2*r,1.2f,1.5f,j%5==1);
            }
        }

        void UpdateWorkshop(int id,float dt)
        {
            if (id!=2 && id!=3 || !QuestSky.opened)
            {
                if (foundry) CloseWorkshop();
                return;
            }
            if (id!=workshopId)
            {
                CloseWorkshop();
                workshopId=id;
                foundry=Part(transform,Valley.IslandNames[id],(Vector3)valley.Peaks[id]+new Vector3(.5f,1,.5f));
                if (id==2) ForgeModel(); else StormModel();
            }
            int stage=Story.Done(id)?100:QuestSky.Mission && CurrentLeg==id?Story.step:0;
            if (id==2)
            {
                flue.gameObject.SetActive(stage>0);
                flue.localPosition=new Vector3(-76,20+Sin(heartbeat*2),-48);
                if (stage>4) turbine.Rotate(0,0,dt*113);
                for(int i=0;i<3;i++) railGaps[i].gameObject.SetActive(stage>5+i);
                solarOrb.gameObject.SetActive(stage>11);
                solarOrb.localPosition=new Vector3(0,8+Sin(heartbeat*2),stage>12?-37:-80);
                solarOrb.Rotate(0,dt*27,dt*10);
                if (stage==12) solarOrb.position=player.State.feet+Vector3.up*6;
                PoseCart(stage>8?6:stage==8?Story.progress+cartFraction:0);
                return;
            }
            for(int i=0;i<4;i++)
            {
                bool active=stage>(i==3?4:i);
                gauges[i].gameObject.SetActive(active);
                if (active) shafts[i].Rotate(0,0,dt*(50+12*i));
            }
            foreach (var prop in propellers) prop.Rotate(0,0,dt*520);
            courlis.position=stage==7?Story.Ferry(valley):(Vector3)valley.Peaks[3]+new Vector3(stage>7?88:-88,9,0);
            courlis.position+=new Vector3(-4,Sin(heartbeat*1.53f)*.61f,-3);
            courlis.rotation=Quaternion.Euler(0,stage==7?Story.progress*24:90,3*Sin(heartbeat));
            whirl.gameObject.SetActive(stage>=8 && stage<=10);
            whirl.Rotate(0,dt*37,0);
        }

        Vector3 AirForce()
        {
            if (!QuestSky.Mission || !player.State.riding || player.State.breed!=Visit.breed ||
                Visit.kind!=VisitKind.Airway) return Vector3.zero;
            return SkyStory.Wind(Visit,Story.progress,player.State.feet-Story.Waypoint(valley,CurrentLeg));
        }

        void PoseCart(float leg)
        {
            Vector3 p=SkyStory.RailAt(valley,leg);
            Vector3 dir=SkyStory.RailAt(valley,leg+.03f)-p;
            railCart.SetPositionAndRotation(p-Vector3.up*.51f,Quaternion.LookRotation(dir));
            foreach(var ax in axles) ax.localRotation=Quaternion.Euler(leg*3520,0,0);
            if (!driving) return;
            wyrm.gameObject.SetActive(false);
            player.State.feet=p;
            player.State.yaw=railCart.eulerAngles.y;
            eye.transform.position=p-dir.normalized*6.2f+Vector3.up*3.4f;
            eye.transform.LookAt(p+dir.normalized*7+Vector3.up);
        }

        bool BoardTrain()
        {
            var s=player.State;
            if (player.Blocked(SkyStory.RailAt(valley,Story.progress)))
            { Notify("Dégage la voie avant de repartir."); return true; }
            if (!railCart || (s.feet-SkyStory.RailAt(valley,Story.progress)).sqrMagnitude>36)
            { Notify("Rejoins le wagonnet sur le viaduc."); return true; }
            if (!s.riding || s.breed!=Visit.breed || !Drake.Adult)
            { Notify("Appelle Obsidienne depuis le carnet."); return true; }
            driving=true;
            switchSide=0;
            cartFraction=cartSpeed=0;
            player.ClearFall();
            cartRider.gameObject.SetActive(true);
            PoseCart(Story.progress);
            Chime(1);
            return true;
        }

        void EndTrain()
        {
            driving=false;
            cartRider.gameObject.SetActive(false);
            cartFraction=cartSpeed=0;
            player.ClearFall();
            PoseDragon();
            RideCamera();
            dirty=true;
            SaveNow();
        }

        void TrainTick(float dt)
        {
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.H))
            { EndTrain(); Notify("Vol libre   •   Reprends le train au dernier signal."); return; }
            if (Key(KeyCode.Q,KeyCode.A)>0 || Input.GetKey(KeyCode.LeftArrow)) switchSide=-1;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) switchSide=1;
            float target=Input.GetKey(KeyCode.S)?0:Key(KeyCode.Z,KeyCode.W)>0?15:0;
            cartSpeed=MoveTowards(cartSpeed,target,dt*(target>0?8:16));
            int last=Story.progress;
            float t=cartFraction;
            if (!Story.Drive(switchSide,cartSpeed,dt,ref t)) return;
            var p=SkyStory.RailAt(valley,Story.progress+t);
            if (player.Blocked(p))
            {
                Story.progress=last;
                EndTrain();
                Notify("Voie obstruée. Dégage le passage avant de repartir.");
                return;
            }
            cartFraction=t;
            PoseCart(Story.progress+t);
            dirty=true;
            if (Story.progress==last) return;
            switchSide=0;
            Chime(Story.progress%3);
            SaveNow();
            if (Story.progress==SkyStory.RailLegs) { EndTrain(); FinishVisit(); }
        }

        void TrainHud()
        {
            int signal=SkyStory.Signal(Story.progress);
            string cue=signal==0 || switchSide==signal?"Voie libre   •   Z pour avancer":signal<0?"Aiguillage à gauche   •   Q":"Aiguillage à droite   •   D";
            HudLine("Le train du soleil   •   "+Story.progress+" / 6   •   "+cue,93,Gold);
            HudLine("S pour freiner   •   H ou Échap pour descendre",627);
        }
    }
}
