using UnityEngine;
using static UnityEngine.Mathf;
using static Valcraft.Palette;

namespace Valcraft
{
    public sealed partial class Game
    {
        const float Overture=13.8f;
        Transform finale,irisSpirit,irisHead,pearl;
        readonly Transform[] irisWings=new Transform[2],irisTail=new Transform[5],sparksOfIris=new Transform[7];
        float irisClock,oldFov;
        int lastColour;
        bool ShowingIris => irisClock>0;

        void BeginIris()
        {
            if (!QuestSky.Realms || !Breed(27).found || ShowingIris) return;
            // The egg is awarded before the film starts, including when it is skipped.
            oldFov=eye.fieldOfView;
            irisClock=Overture;
            lastColour=-1;
            finale=Part(transform,"La naissance d’Iris",(Vector3)valley.Peaks[6]+new Vector3(.5f,1,.5f));
            pearl=Part(finale,"L’œuf aux sept couleurs",new Vector3(0,12,0));
            for(int j=-4;j<=4;j++)
            {
                float side=3.4f-Abs(j)*.43f-(j>1?.46f:0);
                Cube(pearl,j==-4 || j==4?0xfff9d2:Spectrum[j+3],0,j*.57f,0,side,.6f,side,true);
            }
            for (int j=0;j<7;j++)
            {
                var t=sparksOfIris[j]=Part(finale,"Voix du royaume",Vector3.zero);
                for(int n=-2;n<=2;n++)
                {
                    float w=(3-Abs(n))*.57f;
                    Cube(t,n==0?0xffffde:Spectrum[j],0,n*.51f,0,w,.57f,w,true);
                }
                for(int k=1;k<=9;k++)
                {
                    float h=1-k*.086f;
                    Cube(t,Spectrum[j],0,Sin(k*.72f),-1.6f*k,h,h,1.37f,true);
                }
            }
            BuildDragon(27,out irisSpirit,out irisHead,irisWings,irisTail,true);
            irisSpirit.SetParent(finale,false);
            irisSpirit.gameObject.SetActive(false);
            if (rainbowRoot) rainbowRoot.gameObject.SetActive(false);
            if (skyAnimal) skyAnimal.gameObject.SetActive(false);
            skyTrack=-1;
            player.wind=0;
            toastUntil=0;
            dirty=true;
            SaveNow();
        }

        void EndIris(bool returnToPlayer)
        {
            if (!ShowingIris && !finale) return;
            if (finale) { finale.gameObject.SetActive(false); Destroy(finale.gameObject); }
            finale=null;
            irisClock=0;
            Shader.SetGlobalFloat(SevenLight,0);
            if (skyAnimal) skyAnimal.gameObject.SetActive(true);
            if (eye && oldFov>0) eye.fieldOfView=oldFov;
            if (!returnToPlayer) return;
            PoseDragon();
            RideCamera();
            Notify("Œuf d’Iris reçu !   •   U puis Dragons du ciel pour l’élever.");
            toastUntil=Time.time+5;
        }

        void IrisTick(float dt)
        {
            irisClock-=dt;
            if (irisClock<=0) { EndIris(true); return; }
            float t=Overture-irisClock;
            int note=Min(6,FloorToInt(t/.73f));
            if (note>lastColour) { RingBell(SkyStory.KeyAt(SkyStory.Route(6)[23],note)); lastColour=note; }
            if (t>=5.9f && lastColour==6)
            {
                RingBell(0); RingBell(2); RingBell(4);
                lastColour=7;
            }
            float appear=SmoothStep(0,1,(t-5.3f)/1.8f);
            float farewell=SmoothStep(0,1,(t-11.4f)/2.3f);
            float flight=Clamp01((t-5.9f)/5.8f);
            float shine=SmoothStep(0,1,t/4)*(1-farewell);
            Shader.SetGlobalFloat(SevenLight,shine);
            pearl.localScale=Vector3.one*(.18f+.91f*SmoothStep(0,1,t/5)+.07f*Sin(t*4))*(1-appear*.83f+farewell*.82f);
            pearl.localRotation=Quaternion.Euler(0,t*44,6*Sin(t*2));
            pearl.localPosition=new Vector3(0,12+Sin(t*1.6f)*.38f-3*farewell,0);
            for (int j=0;j<7;j++)
            {
                float q=SmoothStep(0,1,(t-.48f*j)/3.2f);
                float theta=2*PI*j/7+t*.72f;
                Vector3 p=j<6?new Vector3(Valley.BoroughX[j],22,Valley.BoroughZ[j]):new Vector3(0,40,0);
                Vector3 orbit=new Vector3(Sin(theta)*(5+9*appear),12+appear*5+Sin(theta*3)*2,Cos(theta)*(5+9*appear));
                var spark=sparksOfIris[j];
                var before=spark.localPosition;
                var next=Vector3.Lerp(p,orbit,q)+Vector3.up*(8*Sin(PI*q));
                if ((next-before).sqrMagnitude>.0001f) spark.localRotation=Quaternion.LookRotation(next-before);
                spark.localPosition=next;
                spark.localScale=Vector3.one*Max(.02f,(1-farewell)*(.93f-.44f*appear));
            }
            float a=flight*PI*1.62f;
            irisSpirit.gameObject.SetActive(appear>0 && farewell<.996f);
            irisSpirit.localScale=Vector3.one*(2.15f*appear*(1-farewell));
            irisSpirit.localPosition=new Vector3(6*Sin(a),12+5*appear+3*Sin(flight*PI)-5*farewell,4*Cos(a));
            irisSpirit.localRotation=Quaternion.Euler(-9,180+32*Sin(a),9*Sin(a));
            irisHead.localRotation=Quaternion.Euler(Sin(t*3)*7,Sin(t*2)*16,0);
            for (int j=0;j<2;j++) irisWings[j].localRotation=Quaternion.Euler(0,0,(j==0?-1:1)*Sin(t*6)*39);
            for (int j=0;j<5;j++) irisTail[j].localRotation=Quaternion.Euler(4,13*Sin(t*3-.55f*j),0);
            float zoomIn=SmoothStep(0,1,t/5.6f),arc=(1-zoomIn)*.83f+.29f*Sin(t*.64f);
            float distance=49-28*zoomIn+8*appear-9*farewell;
            Vector3 look=finale.position+Vector3.Lerp(pearl.localPosition,irisSpirit.localPosition,appear*(1-farewell));
            var camera=finale.position+new Vector3(Sin(arc)*distance,35-22*zoomIn+2*appear,-Cos(arc)*distance);
            eye.fieldOfView=62-8*zoomIn+6*appear;
            eye.transform.SetPositionAndRotation(camera,Quaternion.LookRotation(look-camera));
        }

        void IrisHud()
        {
            float t=Overture-irisClock;
            Frame(mid-315,551,630,101,Glass);
            for (int j=0;j<7;j++) Box(mid-315+j*90,551,90,4,j<=lastColour?RGB(Spectrum[j]):Ink);
            Text(mid,588,t<5.4f?"Les six quartiers chantent ensemble…":t<11.4f?"IRIS   •   Les sept couleurs réunies":"L’œuf d’Iris rejoint ta famille",23,Gold);
            Text(mid,626,t<5.4f?"Arc-en-ciel leur offre la septième voix.":t<11.4f?"Les royaumes du ciel ont retrouvé leurs couleurs.":"U   •   Retrouve Iris parmi les dragons du ciel.",16,Cream);
            Text(uiWidth-98,684,"Échap   •   Passer",15,Cream);
        }
    }
}
