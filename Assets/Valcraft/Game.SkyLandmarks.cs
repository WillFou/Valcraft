using UnityEngine;
using static UnityEngine.Mathf;
using static Valcraft.Palette;

namespace Valcraft
{
    public sealed partial class Game
    {
        readonly Vector4[] skyRegions=new Vector4[Valley.Isles];
        Transform skyActors,skyPointer,skyAnimal,skyHead,skyFalls,skyRipple;
        readonly Transform[] skyFins=new Transform[2],skySegments=new Transform[5];
        int showIsland=-1,showState=-1,restoring=-1,oldCrowns=-1;
        float returnTime;
        Vector2 passCenter;
        void ResetCelestial()
        {
            CloseWorkshop();
            ClosePort();
            CloseSanctuary();
            EndIris(false);
            CloseCity();
            ResetTraversal();
            ResetStory();
            ClearIsland();
            if (skyActors) { skyActors.gameObject.SetActive(false); Destroy(skyActors.gameObject); }
            skyActors=skyPointer=skyAnimal=skyFalls=skyRipple=null;
            restoring=showIsland=showState=skyLocal=oldCrowns=-1;
            returnTime=0;
            passCenter=new Vector2(valley.MeadowCentre.x,valley.MeadowCentre.y);
            SetSkyRegions();
        }
        void StartWave(int i)
        {
            returnTime=Time.time;
            restoring=i;
        }
        void SetSkyRegions()
        {
            for (int i=0;i<Valley.Isles;i++)
            {
                var p=valley.Peaks[i];
                float wave=QuestSky.Alive(i) || lanOptions!=null ? 1:0;
                if (restoring==i) wave=Clamp01((Time.time-returnTime)/3.2f);
                skyRegions[i]=new Vector4(p.x+.5f,p.z+.5f,valley.RealmRadius(i)+2,wave);
            }
            Shader.SetGlobalVectorArray("_ValRealms",skyRegions);
        }

        int CrownMask()
        {
            int mask=0;
            for(int j=0;j<14;j++)
            {
                int breed=SkyQuest.Guide(j/2,j%2);
                if (Breed(breed).Trained && QuestSky.Lit(j/2,j%2)) mask|=1<<breed;
            }
            return mask;
        }
        void CrownStatues(Transform parent,int lit)
        {
            for(int j=0;j<14;j++)
            {
                bool on=(lit&(1<<j))!=0;
                int a=on?Scales[j,0]:0x717887,b=on?Scales[j,3]:0x9ba4a7;
                float sign=j<7?-1:1;
                var figure=Part(parent,Races[j],new Vector3(sign*13,1,(j%7-3)*3.9f));
                figure.localRotation=Quaternion.Euler(0,-sign*90,0);
                Cube(figure,0x354665,0,-.55f,0,2,1.2f,2);
                Cube(figure,b,0,.08f,0,2.1f,.15f,2.1f,on);
                Cube(figure,a,0,.87f,0,.93f,1.4f,1.15f);
                Cube(figure,a,0,1.88f,.28f,1.3f,.93f,1.07f);
                Cube(figure,b,0,1.63f,.99f,1.04f,.47f,.49f);
                for (int k=-1;k<=1;k+=2)
                {
                    Cube(figure,b,k*.46f,2.52f,.09f,.24f,.56f,.38f);
                    Cube(figure,on?0xfff9cd:0x394659,k*.43f,2,.86f,.22f,.2f,.11f,on);
                    Cube(figure,a,k*.73f,1.05f,-.27f,.61f,.93f,.57f);
                    Cube(figure,b,k*1.14f,1.69f,-.4f,.42f,1.26f,.39f,on);
                    Cube(figure,a,k*.49f,.31f,.55f,.5f,.36f,.56f);
                }
            }
        }

        // The last note can activate a previously grey altar without changing its stage.
        int ShrineStage(int i) => i<0 ? -1 : QuestSky.Accessible(i) ? QuestSky.Stage(i) : -2;

        void BuildShrine(int i,int mask)
        {
            if (skyActors) { skyActors.gameObject.SetActive(false); Destroy(skyActors.gameObject); }
            skyActors=skyPointer=skyAnimal=skyFalls=skyRipple=null;
            showIsland=i; showState=ShrineStage(i);
            oldCrowns=mask;
            if (i<0) return;
            Vector3 basePoint=(Vector3)valley.Peaks[i]+new Vector3(.5f,1,.5f);
            skyActors=Part(transform,Valley.IslandNames[i],basePoint);
            if (i==6) CrownStatues(skyActors,mask);
            for (int j=0;j<3;j++)
            {
                float x=j==0?-6:j==1?6:0;
                bool on=j<2?QuestSky.Lit(i,j):QuestSky.Alive(i);
                int color=on?IsleTints[i]:j==showState?0xfedd80:0x9fa7bc;
                Cube(skyActors,0x33415a,x,.07f,0,2.5f,.14f,2.5f);
                for (int k=0;k<8;k++)
                {
                    float a=PI*k*.25f;
                    Cube(skyActors,on && j==2?Spectrum[k]:color,x+Sin(a)*1.5f,.14f,Cos(a)*1.5f,.39f,.24f,.39f,on);
                }
                if (j!=showState || !QuestSky.Accessible(i)) continue;
                skyPointer=Part(skyActors,"Balise",new Vector3(x,0,0));
                for (int k=0;k<5;k++)
                {
                    float width=.38f*(3-Abs(k-2));
                    Cube(skyPointer,k==2?0xfff7ce:0xffbd36,0,k*.34f,0,width,.35f,width,true);
                }
                for (int k=0;k<5;k++) Cube(skyPointer,color,0,3+k*1.4f,0,.18f,.31f,.18f,true);
            }
            WakeIsland(i);
            if (!QuestSky.Alive(i)) return;
            BuildDragon(14+i,out skyAnimal,out skyHead,skyFins,skySegments,true);
            skyAnimal.SetParent(skyActors,false);
            skyAnimal.localScale=Vector3.one*1.42f;
            skyFalls=Part(skyActors,"Sources du ciel",Vector3.zero);
            // Follow the actual rim instead of using a fixed radius.
            for(int side=-1;side<=1;side+=2)
            {
                var p=valley.Peaks[i];
                int x=side*12,z=0;
                while (z>-valley.RealmRadius(i)-2 && valley.SkyBounds(p.x+x,p.z+z,out _,out _,out _,out _)) z--;
                for(int stream=0;stream<3;stream++)
                {
                    float length=Max(7,p.y-192-stream*4);
                    Cube(skyFalls,stream==1?0x8febff:0x51b9f5,x+stream-1,.4f-length*.5f,z+.14f,
                        1.01f,length,1.03f,true);
                    Cube(skyFalls,0xb7f7ff,x+stream-1,.21f,z+1,1,.72f,2,true);
                }
            }
            skyRipple=Part(skyActors,"Printemps",Vector3.zero);
            for(int j=0;j<40;j++)
            {
                float a=j*PI/20;
                Cube(skyRipple,Spectrum[j%8],Cos(a)*4,0,Sin(a)*4,.16f,.23f,.16f,true);
            }
        }
        void AnimateShrine(int here)
        {
            if (restoring>=0)
            {
                SetSkyRegions();
                if (Time.time-returnTime>3.25f) restoring=-1;
            }
            int i=here;
            if (i<0 && player.State.feet.y>185)
                i=valley.UpperIsland(FloorToInt(player.State.feet.x),FloorToInt(player.State.feet.z),52);
            int mask=i==6?CrownMask():0;
            if (i!=showIsland || i>=0 && (showState!=ShrineStage(i) || mask!=oldCrowns)) BuildShrine(i,mask);
            if (i<0) return;
            if (windWheel) windWheel.localRotation=Quaternion.Euler(0,0,heartbeat*68);
            if (skyPointer)
            {
                var p=skyPointer.localPosition;
                skyPointer.localPosition=new Vector3(p.x,2.8f+Sin(heartbeat*2)*.34f,0);
                skyPointer.localRotation=Quaternion.Euler(0,heartbeat*54,0);
            }
            if (!skyAnimal) return;
            float a=heartbeat*.32f;
            skyAnimal.localPosition=new Vector3(Sin(a)*17,18+Sin(a*3)*2,Cos(a)*17);
            skyAnimal.localRotation=Quaternion.Euler(-Cos(a*3)*9,90+a*Rad2Deg,-14);
            skyHead.localRotation=Quaternion.Euler(6,Sin(heartbeat)*12,0);
            for (int k=0;k<2;k++)
                skyFins[k].localRotation=Quaternion.Euler(0,0,(k==0?-1:1)*Sin(heartbeat*4)*33);
            for (int k=0;k<5;k++)
                skySegments[k].localRotation=Quaternion.Euler(Sin(heartbeat*2-k*.27f)*7,Sin(a*6-k*.28f)*9,0);
            skyFalls.localPosition=Vector3.up*(.12f*Sin(heartbeat*2));
            skyRipple.localRotation=Quaternion.Euler(0,heartbeat*20,0);
            skyRipple.localPosition=Vector3.up*(.65f+.33f*Sin(heartbeat*2));
            skyRipple.localScale=Vector3.one*(restoring==i?1+9f*Clamp01((Time.time-returnTime)/3.2f):1);
        }
    }
}
