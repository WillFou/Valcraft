using UnityEngine;
using static UnityEngine.Mathf;
using static Valcraft.Palette;

namespace Valcraft
{
    public sealed partial class Game
    {
        bool arrivalPending,firstArrival;
        double arrivalStarted;
        float arrivalProgress;
        Vector3 arrivalLast;

        // Only the first view and long jumps can wait for the landing area.
        // Free flight, turns, quality changes, LAN and automated checks never pause.
        void UpdateLandingPreload()
        {
            if(mode!=ScreenMode.Playing || preload==1 || terrain.StreamRadius<=8)
            {
                arrivalPending=false;
                if(mode==ScreenMode.Playing) { arrivalLast=player.State.feet;firstArrival=false; }
                return;
            }
            Vector3 p=player.State.feet;
            float dx=p.x-arrivalLast.x,dz=p.z-arrivalLast.z;
            double now=Time.realtimeSinceStartupAsDouble;
            if(firstArrival || dx*dx+dz*dz>192*192)
            {
                firstArrival=false;
                arrivalStarted=now;
                arrivalPending=true;
            }
            arrivalLast=p;
            if(!arrivalPending) return;
            arrivalProgress=terrain.LandingProgress;
            if(arrivalProgress>=1 || now-arrivalStarted>=4) arrivalPending=false;
        }

        bool WaitingForArrival()
        {
            if(!arrivalPending || mode!=ScreenMode.Playing) return false;
            if(Input.GetKeyDown(KeyCode.Escape)) { arrivalPending=false;Pause();return true; }
            if(Input.GetKeyDown(KeyCode.Space)) arrivalPending=false;
            if(toastUntil>Time.time) toastUntil+=Time.deltaTime;
            return true;
        }

        void ArrivalPanel(float height)
        {
            float y=height*.5f;
            Box(0,-height,uiWidth,3*height,RGB(InBlackrock?0x201932:0x10263a));
            for(int j=-2;j<=2;j++)
            {
                float v=Sin(Time.unscaledTime*3.4f-j*.76f);
                Star(mid+37*j,y-59-v*6,j==0?10:5,Abs(j)==1?Mint:Gold);
            }
            Text(mid,y-4,InBlackrock?"Noirecime":"Arrivée dans le Val",26,Cream);
            Box(mid-168,y+32,336,5,RGB(0x33465a));
            Box(mid-168,y+32,336*arrivalProgress,5,Gold);
            Text(mid,y+71,"Espace   •   Commencer tout de suite",15,Soft);
        }
    }
}
