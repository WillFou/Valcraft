using UnityEngine;
using static UnityEngine.Mathf;

namespace Valcraft
{
    public sealed partial class Game
    {
        // The altar wakes up in two steps. Decorations hang from the scene root,
        // never replace blocks and are reconstructed from the saved altar bits.
        Transform windWheel;
        void WakeIsland(int i)
        {
            windWheel=null;
            if (!QuestSky.Lit(i,0)) return;
            bool both=QuestSky.Lit(i,1);
            int tint=IsleTints[i];
            for(int s=-1;s<=1;s+=2)
            {
                if (s==1 && !both) break;
                var feature=Part(skyActors,"Signe du dragon",new Vector3(6*s,.2f,4));
                switch(i)
                {
                    case 0:
                        Cube(feature,0x89503e,0,2,0,.62f,4,.62f);
                        for (int j=-3;j<=3;j++)
                        {
                            float y=4-Abs(j)*.35f;
                            Cube(feature,0xcf6596,j*.64f,y,0,.7f,1.2f,2.4f-Abs(j)*.47f);
                            Cube(feature,tint,j*.64f,y+.72f,0,.7f,.63f,2.1f-Abs(j)*.47f);
                            if (both) Cube(feature,0xffebb5,j*.63f,y-.82f,-.41f,.24f,.44f,.24f,true);
                        }
                        break;
                    case 1:
                        for (int j=-2;j<=2;j++)
                        {
                            float h=6-Abs(j)*1.6f;
                            Cube(feature,0x467aca,j*.62f,h/2,0,.58f,h,.76f);
                            Cube(feature,tint,j*.62f,h,0,.42f,1,.6f,true);
                        }
                        break;
                    case 2:
                        Cube(feature,0x543b49,0,.84f,0,1.8f,1.8f,1.8f);
                        Cube(feature,0xff7532,0,1.8f,0,2.2f,.34f,2.2f,true);
                        for(int j=0;j<7;j++)
                            Cube(feature,j<3?0xff4b1f:tint,Sin(j*1.6f)*.24f,2+j*.45f,0,1.43f-j*.18f,.6f,1.44f-j*.18f,true);
                        break;
                    case 3:
                        Cube(feature,0x505893,0,3,0,.45f,6,.45f);
                        if (s<0)
                        {
                            windWheel=Part(feature,"Roue du vent",new Vector3(0,6,-.52f));
                            for(int j=0;j<4;j++)
                            {
                                var blade=Part(windWheel,"Pale",Vector3.zero);
                                blade.localRotation=Quaternion.Euler(0,0,j*90);
                                Cube(blade,tint,.31f,1.7f,0,.7f,3.55f,.15f,true);
                            }
                        }
                        else for(int j=0;j<12;j++)
                            Cube(feature,0xffe052,Sin(j*.81f)*.73f,6+j*.4f,0,.65f,.52f,.45f,true);
                        break;
                    case 4:
                        for(int j=0;j<6;j++)
                            Cube(feature,tint,-s*j,.3f+Sin(j*.29f),0,1,.45f,1.8f,true);
                        break;
                    case 5:
                        for(int j=0;j<20;j++)
                        {
                            float a=j*.314159f;
                            Cube(feature,j%2==0?0xfff0a3:tint,Sin(a)*2.5f,5+Cos(a)*2.5f,0,.34f,.34f,.34f,true);
                        }
                        break;
                    case 6:
                        for(int j=0;j<=12;j++)
                            Cube(feature,Spectrum[j%8],-s*.5f*j,4+Sqrt(36-(6-.5f*j)*(6-.5f*j)),0,.54f,.85f,.44f,true);
                        break;
                }
            }
        }
    }
}
