using System;
using System.IO;
using System.Collections;
using UnityEngine;

namespace Valcraft
{
    public sealed partial class Game
    {
        // Player-only smoke test. Use the actual Unity serializer, meshes, HUD and URP camera.
        IEnumerator CheckEscortGame()
        {
            yield return new WaitForEndOfFrame();
            string path=Path.Combine(Application.temporaryCachePath,"escorte-"+Guid.NewGuid().ToString("N")+".json");
            try
            {
                var file=new LocalSave(path);
                var state=JsonUtility.FromJson<Progress>(Resources.Load<TextAsset>("ChampionsCiel").text);
                // Simulate the absence of the new record in an older world.
                state.version=53;state.escort=null; state.order=1;state.orderPacked=true;
                state.marked=true;state.markerOrigin=3;state.markerX=789;state.markerZ=321;
                state.townsSeen=32767;state.townTrades=32767; state.caravanSeals=7;
                state.breed=10; state.riding=true;
                SaveUpgrade.ReadWorld(state);
                Require(SwitchWorld(file,state,false),"Import 053 for the escort");
                Play();
                int reputation=TownHonours.Score(state,0);
                Require(!Patrol.Active && Drake.Adult && OnRainbow,"Idle ledger and active champion");
                OpenEscorts();
                guardTown=0;
                Capture("Escorte-01-Carnet");
                StartGuard();
                Require(Patrol.Active && mode==ScreenMode.Playing && Patrol.Origin==0 &&
                    !player.Blocked(state.feet) && CartRange<12 && convoyFlag,"Departure at Valéria");
                var cart=protectedCart;
                state.feet=cart.pos+Vector3.up*160;
                GuardTick(.05f,false,0);
                Require(Patrol.distance==9,"Wait for rider");
                int savedOrder=state.order;
                OpenEscorts(); MeetGuard();
                Require(CartRange<12 && state.order==savedOrder && state.orderPacked,"Rejoin with a parcel");
                for(int wave=0;wave<2;wave++)
                {
                    var e=Patrol;
                    e.distance=e.NextAmbush;
                    SamplePatrol();
                    Require(PositionGuard(),"Clear departure at attack "+wave);
                    GuardTick(.05f,false,0);
                    Require(e.stage==GuardStage.Dive && e.Enemy==Raider.Chapard,"Chapard");
                    e.clock=wave==0?11:13;
                    SamplePatrol();
                    state.feet=e.At(valley,guardLine,-6).pos+Vector3.up*3;
                    state.yaw=protectedCart.heading;state.pitch=1;
                    PoseDragon();RideCamera();AnimateRoute();
                    Require(bandits[0].body.gameObject.activeInHierarchy && appleCrate.gameObject.activeInHierarchy,"Actor meshes");
                    if(wave==0)
                    {
                        terrain.Stream(state.feet,true);
                        Capture("Escorte-02-Chapard");
                        e.clock=e.DiveTime-.02f;GuardTick(.05f,false,0);
                        Require(e.stage==GuardStage.Chase && file.Write(state,valley),"Save stolen crate");
                        state=file.Load();
                        Require(state!=null && SwitchWorld(file,state,false),"Load stolen crate");
                        Play();
                        e=Patrol;
                        Require(e.stage==GuardStage.Chase && e.committed && state.orderPacked &&
                            state.markerX==789 && state.markerOrigin==3,"Separate patrol, parcel and pin");
                        state.feet=lookout.pos+Vector3.up*3;
                        Require(e.Roar(GuardRange,true),"Mounted roar");
                        Drake.recharge=0;
                        Require(EscortBreath() && e.stage==GuardStage.Crate,"Force release");
                        GuardTick(.05f,false,0);
                        Require(e.stage==GuardStage.Flee && e.recovered==1,"Recover dropped crate");
                    }
                    else
                    {
                        Require(e.Gust(10,true) && e.Roar(5,true) && !e.wasStolen,"Repel second pass");
                    }
                    e.clock=3.48f; GuardTick(.05f,false,0);
                    Require(e.stage==GuardStage.Road && e.wavesDone==wave+1,"Clear section");
                }
                Patrol.distance=Patrol.start+Patrol.length-.05f;
                Require(PositionGuard(),"Safe arrival");
                GuardTick(.05f,false,0); AnimateRoute();
                Require(Patrol.stage==GuardStage.Finish && Patrol.Bells==3 && harness &&
                    escortGoal.gameObject.activeInHierarchy && TownHonours.Score(state,0)==reputation,"Relay, trim and honour");
                Require(file.Write(state,valley) && file.Load().escort.jobs==1,"Single reward saved");
                Patrol.Tick(8,0,0,false,false);
                foreach(int origin in new[]{1,2})
                {
                    OpenEscorts(); guardTown=origin;StartGuard();
                    Require(Patrol.Active,"Alternate departure "+origin);
                    Patrol.distance=Patrol.NextAmbush;
                    Require(PositionGuard(),"Safe road "+origin);
                    GuardTick(.05f,false,0); AnimateRoute();
                    Require(Patrol.Attack && (int)Patrol.Enemy==origin && bandits[origin].body.gameObject.activeInHierarchy,"Alternate raider "+origin);
                    OpenEscorts();ReleaseGuard();
                    Require(Patrol.Active,"Confirm dismissal");
                    ReleaseGuard();
                    Require(!Patrol.Active && Patrol.Bells==3,"No repeat payout");
                }
                Debug.Log("VALCRAFT ESCORT CHECK PASSED");
                Application.Quit(0);
            }
            catch(Exception e) {Debug.LogException(e);Application.Quit(1);}
            finally
            {
                foreach(string suffix in new[]{"",".tmp",".bak"}) if(File.Exists(path+suffix)) File.Delete(path+suffix);
            }
        }
    }
}
