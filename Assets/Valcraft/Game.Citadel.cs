using UnityEngine;
using static UnityEngine.Mathf;

namespace Valcraft
{
    public sealed partial class Game
    {
        Transform city,eternal,eternalHead;
        readonly Transform[] districtLight=new Transform[6],spinners=new Transform[6];
        readonly Transform[] eternalWings=new Transform[2],eternalTail=new Transform[5];
        readonly float[] rising=new float[6];
        int activeDistricts;
        Transform colourCrown;
        int gateColour=-1;
        void CloseCity()
        {
            if (city) { city.gameObject.SetActive(false); Destroy(city.gameObject); }
            city=eternal=eternalHead=null;
            activeDistricts=0;
        }

        void BuildCity(int count)
        {
            city=Part(transform,"Les six quartiers",(Vector3)valley.Peaks[6]+new Vector3(.5f,1,.5f));
            activeDistricts=count;
            for(int i=0;i<6;i++)
            {
                int hue=Spectrum[i];
                rising[i]=i<count?1:0;
                var centre=Part(city,SkyStory.Districts[i],new Vector3(Valley.BoroughX[i],0,Valley.BoroughZ[i]));
                for (int k=-1;k<=1;k+=2)
                {
                    Cube(centre,0x966448,5*k,4,0,.63f,8,.63f);
                    Cube(centre,0xffd69a,5*k,8.5f,0,1.21f,1.16f,1.21f);
                }
                Cube(centre,0xffd488,0,8,0,10,.63f,.83f);
                for (int h=0;h<4;h++) Cube(centre,h==3?0xffba57:0xb17242,0,7-h*.88f,0,2+.53f*h,.94f,2+.53f*h);
                Cube(centre,0xffe98d,0,3.54f,0,.71f,.91f,.71f);
                var light=districtLight[i]=Part(centre,"Blason restauré",Vector3.zero);
                for(int k=-1;k<=1;k+=2)
                {
                    Cube(light,hue,5*k,5,.45f,1.2f,6,.22f,true);
                    Cube(light,hue,5*k,5,-.45f,1.2f,6,.22f,true);
                }
                Cube(light,hue,0,17,0,.34f,17,.34f,true);
                var emblem=spinners[i]=Part(light,"Rosace",new Vector3(0,19,0));
                for (int j=0;j<16;j++)
                {
                    float a=PI*j/8;
                    Cube(emblem,j%4==0?0xffe295:hue,4*Sin(a),4*Cos(a),0,1.24f,1.24f,1,true);
                }
                for (int j=0;j<=i;j++) Cube(emblem,0xfff3be,(j-i*.5f)*.82f,0,0,.48f,1.82f,.48f,true);
            }
        }

        void CityScene(float dt)
        {
            if (skyLocal!=6 || !QuestSky.opened)
            {
                if (city) CloseCity();
                return;
            }
            int count=Story.Done(6)?6:CurrentLeg==6 && QuestSky.Mission?Story.RestoredDistricts:0;
            if (!city) BuildCity(count);
            if (count>activeDistricts)
            {
                Notify("Tu as rendu ses couleurs au quartier « "+SkyStory.Districts[count-1]+" »   •   "+count+" / 6");
                activeDistricts=count;
            }
            for(int i=0;i<6;i++)
            {
                rising[i]=MoveTowards(rising[i],i<count?1:0,dt*.63f);
                districtLight[i].gameObject.SetActive(rising[i]>0);
                if (rising[i]<=0) continue;
                districtLight[i].localScale=new Vector3(1,Max(.01f,SmoothStep(0,1,rising[i])),1);
                spinners[i].localRotation=Quaternion.Euler(0,heartbeat*29+i*44,6*Sin(heartbeat+i));
            }
            bool wake=!QuestSky.Alive(6) && (Story.Done(6) || QuestSky.Mission && Story.step>=SkyStory.Awakening);
            if (wake && !eternal)
            {
                BuildDragon(20,out eternal,out eternalHead,eternalWings,eternalTail,true);
                eternal.SetParent(city,false);
                eternal.localScale=Vector3.one*2.7f;
                eternal.localRotation=Quaternion.Euler(0,180,0);
            }
            if (!eternal) return;
            eternal.gameObject.SetActive(wake);
            if (!wake) return;
            bool awake=Story.Done(6);
            eternal.localPosition=new Vector3(0,awake?8+Sin(heartbeat*2):2+.11f*Sin(heartbeat),31);
            eternalHead.localRotation=Quaternion.Euler(awake?Sin(heartbeat)*10:43,12*Sin(heartbeat*.4f),0);
            for (int j=0;j<2;j++)
                eternalWings[j].localRotation=Quaternion.Euler(0,0,(j==0?-1:1)*(awake?Sin(heartbeat*5)*32:-38));
            for(int j=0;j<5;j++) eternalTail[j].localRotation=Quaternion.Euler(0,Sin(heartbeat-.25f*j)*9,0);
        }

        void PrismGate()
        {
            int colour=QuestSky.RainbowFlight?QuestSky.colours:-1;
            if (gateColour==colour) return;
            if (colourCrown) { colourCrown.gameObject.SetActive(false); Destroy(colourCrown.gameObject); }
            gateColour=colour;
            if (colour<0) return;
            colourCrown=Part(hoop,"Couronne de couleur",Vector3.zero);
            for (int k=0;k<32;k++)
            {
                float a=k*PI/16;
                var petal=Part(colourCrown,"Étoile",new Vector3(Sin(a)*13,Cos(a)*13,0));
                petal.localRotation=Quaternion.Euler(0,0,-a*Rad2Deg);
                Cube(petal,Spectrum[colour],0,0,0,2.1f,k%4==0?6:2.7f,1.63f,true);
            }
        }
    }
}
