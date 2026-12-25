using System;
using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Valcraft
{
    public sealed partial class Game
    {
        // Optional isolated Player run. No fill shortcut: use the same queues,
        // frame budgets, occlusion masks and worker jobs as a normal flight.
        IEnumerator CheckStreamingGame()
        {
            var frame=new WaitForEndOfFrame();
            yield return frame;
            var state=player.State;
            var origin=valley.Spawn+Vector3.up*160;
            double begin=Time.realtimeSinceStartupAsDouble;
            int minimum=640,frames=0,longFrames=0;
            double worst=0,flight=0;
            try
            {
                Play();
                preload=distanceChoice=0;
                ApplyGraphics(3);
                Require(terrain.StreamRadius==32 && ViewDistance==1024,"Auto 512 / 1024");
                state.feet=origin;state.yaw=90;state.pitch=23;
                eye.transform.SetPositionAndRotation(player.Eyes,player.Rotation);
                terrain.Stream(origin);
            }
            catch(Exception ex) {Debug.LogException(ex);Application.Quit(1);yield break;}

            while(!terrain.Ready || terrain.HorizonPending>0 || terrain.TransitionCount>0)
            {
                yield return frame;
                try
                {
                    Require(Time.realtimeSinceStartupAsDouble-begin<180,"Timeout on initial terrain");
                    terrain.Stream(origin);
                }
                catch(Exception ex) {Debug.LogException(ex);Application.Quit(1);yield break;}
            }
            double now=Time.realtimeSinceStartupAsDouble;
            Debug.Log($"Warmup {now-begin:F2}s, {terrain.Visible} sectors, {terrain.CompletedInBackground} prepared asynchronously");
            try
            {
                Require(terrain.CompletedInBackground>0,"CPU jobs running");
                Require(terrain.Loaded(FloorToInt(origin.x)+512,FloorToInt(origin.z)),"Detailed edge");
                Capture("0551-Depart");
            }
            catch(Exception ex) {Debug.LogException(ex);Application.Quit(1);yield break;}
            now=Time.realtimeSinceStartupAsDouble;
            while(flight<30)
            {
                yield return frame;
                try
                {
                    double stamp=Time.realtimeSinceStartupAsDouble,dt=stamp-now;
                    now=stamp;flight=Math.Min(30,flight+Math.Min(.1,dt));
                    frames++; worst=Math.Max(worst,1000*dt);
                    if(dt>.0334) longFrames++;
                    state.feet=origin+Vector3.right*(float)(flight*21);
                    eye.transform.SetPositionAndRotation(player.Eyes,player.Rotation);
                    terrain.Stream(state.feet);
                    int x=FloorToInt(state.feet.x),z=FloorToInt(state.feet.z),d=0;
                    while(d<640 && terrain.Loaded(x+d,z)) d+=16;
                    minimum=Min(minimum,d);
                    Require(d>=128 && terrain.Visible<=terrain.MaximumSectors,"Missing nearby ground or unbounded streaming");
                }
                catch(Exception ex) {Debug.LogException(ex);Application.Quit(1);yield break;}
            }
            try
            {
                Debug.Log($"Flight 630 m, {frames} frames, {longFrames} over 33.4 ms, peak {worst:F1} ms, first missing forward sample >= {minimum} m");
                Capture("0551-Vol");
                state.feet-=Vector3.right*12;
                state.yaw=-90;terrain.Stream(state.feet);
                Require(terrain.Ahead.x<0,"Turn and reverse the preload direction");
                eye.transform.SetPositionAndRotation(player.Eyes,player.Rotation);
                Capture("0551-Demi-tour");
                Debug.Log("VALCRAFT PRELOAD CHECK PASSED");
                Application.Quit(0);
            }
            catch(Exception ex) {Debug.LogException(ex);Application.Quit(1);}
        }
    }
}
