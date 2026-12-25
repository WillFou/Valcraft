// Free flight, no obstacles. See test_grand_envol.py for the production methods under test.
// P is used in the open sky, away from story and altar interactions.
using System;
using System.Collections.Generic;
using UnityEngine;
namespace Valcraft {
public class State{
 public Dragon Active=new();
 public bool riding=true,balloon,flying;
 public int breed=20;
 public Vector3 feet;
 public float yaw;
}
public class Valley{
 public Block Get(Vector3Int p)=>Block.Air;
 public float Waterline(Vector3 p)=>0;
}
public partial class Game {
 public Explorer player=new();
 Dragon Drake=>player.State.Active;
 public TrailData Trail=new();
 int CurrentRegion=>0;
 bool dirty;
 float sight,wingTime;
 class Plot { public Block crop; public float age, Duration; public Vector3 ground; }
 List<Plot> plots=new();
 void DrawPlot(Plot p){}
 void Notify(string msg){last=msg;}
 string last;
 class Guardian {public Quaternion localRotation; public Vector3 position;}
 Guardian[] guardians={null,new(),new(),new()};
 Vector3 Sanctuary(int i)=>Vector3.zero;
 void AdvanceRefuge(float dt){}
 bool UseSkyPower()=>false;
 bool AdoptedPower(int i)=>throw new NotSupportedException();
 bool WildPower(int i)=>throw new NotSupportedException();
 bool Bridge(int l=7)=>throw new NotSupportedException();
 bool GemPulse(bool b,int i=0)=>throw new NotSupportedException();
 HavenGift CurrentGift()=>HavenGift.None;
 class Speaker{public void PlayOneShot(int t){}}
 Speaker speaker=new(); int tap;
 void SaveNow(){}

 enum TextAnchor{ MiddleLeft,MiddleCenter,MiddleRight }
 bool shortcutsHidden,guardVisible,playingSong,OnWhale;
 const int Gold=1,Cream=2,Mint=3,Glass=4,Ink=5;
 float mid=640,CartRange=12,GuardRange=15,gustTime;
 class Escort {
   public bool Attack=true,committed=true,Loot;
   public int Enemy=0;
   public bool Gust(float dist,bool trained){return dist<=30;}
 }
 Escort Patrol;
 bool OnPatrol=>Patrol!=null;
 string[] raiders={"Chapard"};
 void Chime(int index){}
 List<string> messages=new();
 void Frame(float x,float y,float a,float b,int c){}
 float bar;
 void Box(float x,float y,float a,float b,int c){bar=a;}
 void Text(float x,float y,string msg,int s,int c,TextAnchor anchor=TextAnchor.MiddleCenter){messages.Add(msg);}
 static void Assert(bool v,string label){if(!v) throw new Exception(label);}
 string Panel(){
   messages.Clear();if(GrandFlightActive)GrandFlightHud();
   return string.Join(" / ",messages);
 }

 static Game New(){
    var g=new Game();
    // An adult champion, all three relics, no nest cooldown modifier.
    g.player.State.Active=new Dragon{found=true,age=Dragon.HatchTime,meals=3,flight=Dragon.Goal};
    g.Trail.relics=7;
    return g;
 }
 static void Step(Game g,float dt,Vector3 input,bool sprint=false){
    g.player.Step(input,sprint,false,dt);
    g.AdvanceKingdom(dt);
 }
 static void Timing(int hz){
    var g=New();
    float dt=1f/hz;
    g.UsePower();
    Assert(g.last.Contains("Grand envol") && g.last.Contains("30 s"),"activation");
    for(int tick=0;tick<30*hz;tick++){
       Assert(g.GrandFlightActive,"ended before 30 s at "+hz);
       Step(g,dt,Vector3.forward);
    }
    Assert(!g.GrandFlightActive && g.player.wind==0,"expired at "+hz);
    float dist=g.player.State.feet.z;
    Assert(Math.Abs(dist-630)<.25f,"boosted travel");
    for(int i=0;i<hz;i++)Step(g,dt,Vector3.forward);
    Assert(Math.Abs(g.player.State.feet.z-dist-11)<.1f,"normal speed after expiry");
    Console.WriteLine($"{hz} FPS, Grand envol 30 s, {dist:F2} m");
 }
 static void Main(){
    foreach(int hz in new[]{30,60,144,240,500,1000}) Timing(hz);
    var g=New();
    for(int i=0;i<60*30;i++)Step(g,1f/60,Vector3.forward);
    Assert(Math.Abs(g.player.State.feet.z-330)<.12,"baseline");
    g=New();g.UsePower();
    Assert(g.Panel().Contains("30 s") && g.Drake.recharge==5 && g.player.wind==30 && g.bar==370,"initial state");
    for(int i=0;i<60*5;i++)Step(g,1f/60,Vector3.forward);
    g.shortcutsHidden=true;
    Assert(g.Panel()=="Grand envol   25 s / 21 m/s / P prêt","cooldown independent");
    Assert(Math.Abs(g.bar-370*25f/30)<.01,"gauge follows time");
    g.followingCart=true; g.Patrol=new Escort(); g.guardVisible=true;
    Assert(g.EscortGustInput && g.Panel().Contains("Rafale") && g.EscortBreath(),"defence");
    float remaining=g.player.wind;
    for(int i=0;i<60*8;i++){
        g.player.Step(Vector3.zero,false,false,1f/60,Vector3.forward*3.2f);
        g.AdvanceKingdom(1f/60);
    }
    Assert(g.player.wind==remaining && g.Drake.recharge==0 && g.Panel().Contains("pause"),"follow freezes effect only");
    g.followingCart=false; g.Patrol=null;
    for(int i=0;i<60*24;i++)Step(g,1f/60,Vector3.forward);
    Assert(g.GrandFlightActive && g.Panel().Contains("1 s"),"resumed with 1 s left");
    for(int i=0;i<61;i++)Step(g,1f/60,Vector3.forward);
    Assert(g.Panel()=="" && Math.Abs(g.player.HorizontalSpeed-11)<.03,"back to normal");
    g.UsePower(); Step(g,1f/60,Vector3.forward,true);
    Assert(Math.Abs(g.player.HorizontalSpeed-34.65)<.03,"sprint");
    Step(g,1f/60,Vector3.up);
    Assert(g.Panel().Contains("Z pour avancer"),"vertical only");
    g.player.State.riding=false;
    Step(g,1f/60,Vector3.zero);
    Assert(g.player.wind==0,"dismount");
    g.UsePower();
    Assert(!g.GrandFlightActive,"no boost on foot");
    g=New(); g.UsePower();
    for(int i=0;i<60*7;i++)Step(g,1f/60,Vector3.forward);
    g.UsePower();
    Assert(g.player.wind==30,"refresh");
    g=New(); g.player.State.breed=17; g.UsePower(); g.followingCart=true; Step(g,1f/60,Vector3.forward);
    Assert(g.player.wind<18 && g.player.wind>17 && g.Panel()=="","Fulgur unchanged");
    Console.WriteLine("PASS Grand envol, cooldown, speed, escort, reactivation and HUD");
 }
}
}
