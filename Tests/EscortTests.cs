using System;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using Valcraft;
using UnityEngine;

static class EscortTests
{
    static int checks;
    static void Check(bool ok,string s) { if(!ok) throw new Exception("Escort: "+s); checks++; }
    static void Interrupted(ref RoadEscort e, CaravanLine line)
    {
        string json=JsonUtility.ToJson(e);
        e=JsonUtility.FromJson<RoadEscort>(json);
        e.Restore(line);
        Check(json==JsonUtility.ToJson(e),"resumable at "+e.stage);
    }
    static void CheckFlight(Valley land,CaravanLine route,bool reverse)
    {
        var e=new RoadEscort();
        e.Start(route,reverse,9,false);
        var pilot=new Explorer(land);
        var state=pilot.State;
        float guide=0,dt=.08f;
        state.feet=e.At(land,route,-5).pos+Vector3.up*3.35f;
        Check(!pilot.Blocked(state.feet),"departure");
        for(int tick=0;e.Active && tick<4800;tick++)
        {
            var motion=e.Follow(land,route,state.feet,ref guide);
            int steps=Math.Max(1,(int)Math.Ceiling(Math.Sqrt(motion.sqrMagnitude)*dt/.23f));
            var d=motion*(dt/steps);
            for(int j=0;j<steps;j++)
            {
                pilot.Glide(new Vector3(d.x,0,0));pilot.Glide(new Vector3(0,0,d.z));pilot.Glide(new Vector3(0,d.y,0));
            }
            float wagon=Mathf.Sqrt((state.feet-e.At(land,route).pos).sqrMagnitude);
            var target=e.At(land,route,e.TargetOffset).pos+Vector3.up*(e.stage==GuardStage.Crate?1:4);
            float reach=Mathf.Sqrt((target-state.feet-Vector3.up).sqrMagnitude);
            if(e.stage==GuardStage.Chase && e.clock>5 && reach<12) e.Roar(reach,true);
            if(e.stage==GuardStage.Dive && e.wavesDone>0 && reach<20 && e.courage==e.MaxCourage) e.Gust(reach,true);
            e.Tick(dt,wagon,reach,true,false);
        }
        Check(e.stage==GuardStage.Finish && e.recovered>0,"guided flight "+route.from+" reverse="+reverse+
            " "+e.stage+" at "+e.distance+" frame goal="+guide+" y="+state.feet.y+" road="+e.At(land,route).pos.y);
    }
    public static void Run(Progress sample,Valley world,string target,string root,Func<string,LocalSave> open)
    {
        var before=world.EditVersion;
        for(int i=0;i<15;i++)
        {
            var route=new CaravanLine(world.Roads,i,TownOrders.To[i]);
            foreach(bool back in new[]{false,true})
            {
                CheckFlight(world,route,back);
                var e=new RoadEscort();
                var w=route.At(world,back?route.length-13:13,back);
                Check(RoadEscort.Service(w)==i && RoadEscort.FromGate(route,w)==13,"direction");
                Check(e.Start(route,back,13,false) && e.Origin==w.from && e.Destination==w.to,"origin");
                Check(!e.Start(route,back,13,false) && e.length==RoadEscort.Leg(w.from),"one job");
                var cart=e.At(world,route);
                Check((cart.pos-w.pos).sqrMagnitude<.001f,"real wagon");
                float initial=e.distance;
                e.Tick(.1f,81,75,true,false);
                Check(e.distance==initial && e.clock==0,"wait");
                var seen=new bool[7];
                float time=0;
                int attacks=0;
                while(e.Active && time<400)
                {
                    if(!seen[(int)e.stage]) { seen[(int)e.stage]=true;Interrupted(ref e,route); }
                    var prev=e.stage;
                    int at=(int)e.distance;
                    if(e.stage==GuardStage.Chase)
                    {
                        Check(!e.Roar(50,true),"range");
                        if(e.clock>6 && e.shoutDelay<=0)
                        {
                            Check(e.Roar(6,back) && !e.Roar(6,back),"normal repel");
                        }
                    }
                    e.Tick(.05f,12,e.stage==GuardStage.Crate?4:20,back,false);
                    if(prev==GuardStage.Road && e.stage==GuardStage.Dive) attacks++;
                    if((int)e.distance!=at)
                    {
                        var p=e.At(world,route,(int)e.distance-e.distance);
                        Check(world.CanRoll(p),"road "+i+"/"+back+" at "+at);
                    }
                    time+=.05f;
                }
                Check(time<400 && e.stage==GuardStage.Finish && e.recovered==e.Waves && attacks==e.Waves,"all crates");
                Check(e.jobs==1 && e.Bells==3 && e.protectedTowns==(1<<w.from),"one prize");
                Interrupted(ref e,route);
                e.Tick(8,0,0,false,false);
                Check(!e.Present && e.jobs==1 && e.rescues==0,"no double reward");
                Check(e.Start(route,back,6,false),"repeat");
                time=0;
                while(e.Active && time<300)
                {
                    if(e.Attack && e.shoutDelay==0) e.Roar(7,true);
                    e.Tick(.08f,7,5,true,false);
                    time+=.08f;
                }
                Check(time>180 && time<270 && e.jobs==2 && e.recovered==attacks,"3-5 min, no theft");
                e.Cancel(); e.calm=0;
                Check(e.Start(route,back,12,true) && !e.committed,"natural encounter");
                e.Tick(.05f,75,60,false,false);
                Check(!e.Active && e.rescues==0 && !e.Start(route,back,12,true),"optional, cooldown");
                e.calm=0; e.quiet=true;
                Check(!e.Start(route,back,12,true) && !e.Start(route,back,route.length-10,false),"quiet roads and near arrival");
                e.quiet=false;
                Check(e.Start(route,back,12,true) && e.Command(FlightOrder.Parade,30),"formation");
                Check(e.stage==GuardStage.Flee && !e.Command(FlightOrder.Parade,30),"one flight");
                for(int k=0;k<1100;k++) e.Tick(.05f,10,10,true,true);
                Check(e.rescues==1 && e.jobs==2 && e.Bells==7,"assistance prize");
                e.calm=0; e.Start(route,back,12,true);e.Join();
                for(int t=0;t<380;t++) e.Tick(.05f,12,22,true,false);
                Check(e.stage==GuardStage.Chase && e.Command(FlightOrder.Fetch,42),"fetch");
                for(int k=0;k<125;k++) e.Tick(.05f,10,50,true,true);
                Check(e.recovered==attacks+1 && e.stage==GuardStage.Flee,"remote retrieval");
                e.Cancel();e.calm=0;e.Start(route,back,12,true);e.Join();
                e.Tick(.1f,12,6,true,false,true);
                Check(e.stage==GuardStage.Flee,"dive");
                e.line=44; e.Restore(null);
                Check(!e.Active && e.Bells==7,"invalid record isolated");
            }
        }
        Check(world.EditVersion==before,"no terrain edits");
        foreach(bool adventure in new[]{true,false})
        {
            var p=JsonUtility.FromJson<Progress>(JsonUtility.ToJson(sample));
            p.adventureMode=adventure;
            p.heaven=new SkyQuest { opened=true,layout=SkyLayout.Realms,restored=127,altars=16383,relay=21,
                colours=7,extraRescues=true,rescues=7,guardianSeen=true,escort=3 };
            p.dragon.found=true; p.dragon.age=Dragon.HatchTime; p.dragon.meals=3;
            Array.Resize(ref p.companions,Dragon.Species-1);
            for(int j=0;j<27;j++)
            {
                p.companions[j] ??= new Dragon();
                p.companions[j].found=true;p.companions[j].age=Dragon.HatchTime;p.companions[j].meals=3;
            }
            Adoptions.Synchronize(p,world);
            p.companions[33].name="Violette du Val";p.companions[33].meals=2;p.companions[33].bond=12;
            p.breed=10;p.riding=true;
            Check(Adoptions.Unlocked(p) && p.companions.Skip(27).Take(7).All(d=>d.Hatched),"seven live adoptions");
            p.townTrades=32767;p.caravanSeals=7;p.lettersDone=32766;p.objectsDone=123;p.petsDone=345;
            p.order=1;p.orderPacked=true;p.marked=true;p.markerOrigin=3;p.markerX=759;p.markerZ=319;
            p.worldName="Essai 0.53";p.version=53;
            var obj=JsonNode.Parse(JsonUtility.ToJson(p)).AsObject();
            obj.Remove("escort");
            string legacy=obj.ToJsonString();
            string name=(adventure?"aventure-":"creatif-")+"ancienne.json";
            string old=Path.Combine(root,"Mondes-053",name);
            Directory.CreateDirectory(Path.GetDirectoryName(old));File.WriteAllText(old,legacy);
            string dest=Path.Combine(target,name);
            var file=open(dest);
            Check(file.ReadPath==old && target.EndsWith("Mondes-055"),"read-only 053");
            var q=file.Load(); Check(q!=null && q.version==55 && q.escort==null,"053 migration");
            TownOrders.Restore(q);
            Adoptions.Synchronize(q,world);
            q.escort=new RoadEscort();
            var route=new CaravanLine(world.Roads,0,TownOrders.To[0]);
            q.escort.Start(route,false,6,false);
            while(q.escort.stage!=GuardStage.Chase)q.escort.Tick(.05f,5,20,false,false);
            Check(file.Write(q,world) && File.ReadAllText(old)==legacy,"053 intact");
            var saved=open(dest).Load();saved.escort.Restore(route);
            Adoptions.Synchronize(saved,world);
            Check(saved.companions.Length==Dragon.Species-1 && saved.companions[33].name=="Violette du Val" &&
                saved.companions[33].meals==2 && saved.companions[33].bond==12 && saved.riding &&
                saved.breed==10 && Adoptions.Unlocked(saved) && saved.heaven.escort==3,"family, powers and sky escort");
            Check(saved.escort.stage==GuardStage.Chase && saved.adventureMode==adventure && saved.worldSeed==p.worldSeed &&
              saved.marked && saved.markerOrigin==3 && saved.markerX==759 && saved.markerZ==319 && saved.order==1 && saved.orderPacked &&
              saved.heaven.rescues==7 && saved.worldName==p.worldName && saved.townCells.SequenceEqual(p.townCells) &&
              JsonUtility.ToJson(saved.companions)==JsonUtility.ToJson(p.companions) && saved.stock.SequenceEqual(p.stock) &&
              JsonUtility.ToJson(saved.changes)==JsonUtility.ToJson(world.Changes()) && JsonUtility.ToJson(saved.chests)==JsonUtility.ToJson(world.Chests) &&
              Enumerable.Range(0,3).All(n=>TownHonours.Score(saved,n)==TownHonours.Score(p,n)),"restored state and reputation");
            Check(file.Write(saved,world) && File.Exists(dest+".bak") && File.ReadAllText(old)==legacy,"055 backup only");
        }
        Console.WriteLine("PASS "+checks+" escort checks, 15 lines both ways, interrupted flights, 053 to 055 in both modes");
    }
}
