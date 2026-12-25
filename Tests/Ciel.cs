using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using static Valcraft.Valley;
using UnityEngine;
using Valcraft;

static class Ciel
{
    static int checks;
    public static void Check(bool ok,string label) {if(!ok) throw new Exception(label); checks++;}
    public static void Main(string[] args)
    {
        if(args.Length>=2 && args[1]=="--noirecime") { NoirecimeTests.Run(args.Length>2?args[2]:null);return; }
        if (args.Length==3 && args[1]=="--rescue") { CheckPersonal(args[2]); SevenTests.Run(args[2]); return; }
        var path=args[0];
        var state=new LocalSave(path).Load();
        Check(state.worldSeed!=0 && state.championHome && !state.adventureMode && state.breed==10,"Welcome");
        var world=new Valley(state.changes,state.chests,state.worldSeed);
        state.route.Restore(world);
        Check(state.route.Total==3 && state.route.Solved(2),"Relics");
        var pilot=new Explorer(world);
        pilot.State=state;
        Check(!pilot.Blocked(state.feet) && pilot.Blocked(state.feet-Vector3.up*.03f),"House spawn");
        Check((int)state.feet.x==world.MeadowCentre.x+1 || (int)Math.Floor(state.feet.x)==world.MeadowCentre.x,"Meadow");
        var group=new[]{state.dragon}.Concat(state.companions).ToArray();
        var homes=new HashSet<Vector3Int>();
        Check(group.Count(d=>d.Trained)==14 && group.Count(d=>d.found)==14,"Exactly fourteen");
        for (int i=0;i<14;i++)
        {
            var d=group[i]; DragonBond.Normalize(d);
            Check(d.Trained && homes.Add(d.roost) && world.Get(d.roost)==Block.Roost,"Champion with nest "+i);
            Check(world.Get(d.roost+Vector3Int.up)==Block.Air && world.Get(d.roost+Vector3Int.down)!=Block.Air,"Clear nest");
        }
        var bag=new Workshop(state,false);
        for(int i=1;i<=Explorer.Slots;i++) if(Workshop.IsItem((Block)i)) Check(bag.Unlimited((Block)i),"Creative item "+i);
        for(int i=1;i<=16;i++) Check(bag.Owns((Tool)i),"Creative tool "+i);
        for(int z=-21;z<=10;z++) Check(!pilot.Blocked(new Vector3(world.MeadowCentre.x+.5f,26.01f,world.MeadowCentre.y+z+.5f)),"Clear hall");
        for(int h=26;h<=331;h++) Check(!pilot.Blocked(new Vector3(state.feet.x,h+.05f,state.feet.z)),"Lift off "+h);
        Check(pilot.Blocked(new Vector3(state.feet.x,332.2f,state.feet.z)),"Flight cap");
        Console.WriteLine("PASS 14 adult champions, 14 distinct nests, Arc-en-ciel, 3 relics, house, creative inventory, flight");
        if(args.Length>1) Export(world,args[1]);
        state.heaven=new SkyQuest();
        var q=state.heaven;
        Check(!q.Open(10,true,true,180) && !q.Open(13,false,true,175) && !q.Open(13,true,false,175) && !q.Open(13,true,true,149),"Pass locked");
        Check(!q.Cast(world,0,11,true,world.Peaks[0]),"No bypass");
        Check(q.Open(13,true,true,150) && !q.Open(13,true,true,177),"Zénith once");
        Check(!q.Accessible(6) && !q.Cast(world,6,13,true,SkyQuest.Altar(world.Peaks[6],0)),"Sealed citadel");
        var seen=new HashSet<int>();
        Array.Resize(ref state.companions,27);
        for(int i=13;i<27;i++) state.companions[i] ??= new Dragon();
        for(int j=0;j<7;j++)
        {
            int i=new[]{2,0,4,3,5,1,6}[j];
            Check(q.Accessible(i) && !q.CanReceiveIris(state),"Island order");
            for(int step=0;step<3;step++)
            {
                int breed=q.Needed(i);
                if(step!=2) Check(seen.Add(breed),"Distinct role");
                else Check(breed==10,"Printemps");
                var f=(Vector3)SkyQuest.Altar(world.Peaks[i],step)+new Vector3(.5f,5,.5f);
                Check(!q.Cast(world,i,breed,false,f) && !q.Cast(world,i,(breed+1)%14,true,f),"No wrong dragon");
                Check(!q.Cast(world,i,breed,true,f+Vector3.up*20) && !q.Cast(world,i,breed,true,f+new Vector3(6,0,0)),"Proximity");
                Check(q.Cast(world,i,breed,true,f),"Accepted power");
                Check(!q.Cast(world,i,breed,true,f),"No duplicate");
                q=state.heaven=JsonUtility.FromJson<SkyQuest>(JsonUtility.ToJson(q));
                q.Normalize();
                Check(q.Stage(i)==step+1,"Save between powers");
            }
            Check(q.Alive(i) && q.Count==j+1,"Island restored");
            if (j==1)
            {
                var checkpoint=new LocalSave(Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString()+".json"));
                try
                {
                    Check(checkpoint.Write(state,world),"Write two restored islands");
                    var again=checkpoint.Load();
                    Check(again.heaven.Count==2 && again.heaven.restored==q.restored &&
                        again.heaven.altars==q.altars && again.heaven.opened,"2/7 and beacons retained");
                    Check(again.dragon.Trained && again.companions.Take(13).All(d=>d.Trained),"Champions retained");
                }
                finally { File.Delete(checkpoint.PathName); }
            }
        }
        Check(seen.Count==14 && q.CanReceiveIris(state),"14 statues");
        state.dragon.flight=249; Check(!q.CanReceiveIris(state),"Missing champion"); state.dragon.flight=250;
        state.companions[26].found=true;
        Check(!q.CanReceiveIris(state),"Only one Iris");
        for (int child=21;child<=26;child++)
        {
            var pair=SkyQuest.Cross(child);
            Check(pair.a>=14 && pair.a<pair.b && pair.b<=20,"Sky mating");
        }
        for(int i=0;i<Dragon.Species;i++) Check(DragonBond.Favorite(i)!=Block.Air,"Feed every species");
        Console.WriteLine("PASS 7 restorations, 21 powers, 14 distinct guides, 6 crosses, champions and Iris");
        var points=new List<Vector3Int>();
        foreach(int h in new[]{1,159,160,161,255,256,318,319})
        {
            var p=new Vector3Int(179,h,-201);
            points.Add(p); world.Set(p,Block.Stairs,3);
        }
        var chest=new Vector3Int(194,319,-199);
        world.Set(chest,Block.Chest); world.ChestAt(chest).stock[35]=19;
        for(int n=0;n<CacheLimit+5;n++) world.Get(n*16,160,-899);
        foreach(var p in points) Check(world.Get(p)==Block.Stairs && world.Style(p)==3,"Eviction");
        var file=new LocalSave(Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString()+".json"));
        try
        {
            Check(file.Write(state,world),"Write");
            var replay=file.Load();
            Check(replay.heaven.restored==127 && replay.companions[26].found,"Restored universe");
            var restored=new Valley(replay.changes,replay.chests,replay.worldSeed);
            foreach(var p in points) Check(restored.Get(p)==Block.Stairs && restored.Style(p)==3,"Vertical edits");
            Check(restored.ChestAt(chest).stock[35]==19,"High chest");
            Check(replay.dragon.Trained && replay.companions.Take(13).All(d=>d.Trained),"Load champions");
        }
        finally { File.Delete(file.PathName); }
        foreach(int seed in new[]{1,-1,int.MinValue,int.MaxValue,42,1683533928,12345})
        {
            var w=new Valley(seed:seed);
            foreach(var p in w.Peaks)
            {
                Check(w.Get(p)==Block.Sunstone && w.Get(p+Vector3Int.up)==Block.Air,"Safe heart");
                Check(w.SkySpan(p.x,p.z,out int lo,out int hi) && lo>=Layer && hi==p.y,"Span");
                Check(w.GroundTop(p.x,p.z)<Layer,"Land");
                Check(w.SkyBounds(p.x,p.z,out int id,out int bottom,out int top,out _) && top==p.y && bottom==lo,"LOD");
            }
            Check(!w.SkySpan(w.MeadowCentre.x,w.MeadowCentre.y-22,out _,out _),"Home open sky");
        }
        HabitatTests.Run(Path.Combine(Path.GetDirectoryName(path),"ChampionsCiel.json"));
        CheckFlights(state);
        CheckKingdom(Path.Combine(Path.GetDirectoryName(path),"ChampionsCiel.json"));
        SevenTests.Run(path);
        NoirecimeTests.Run();
        Console.WriteLine($"PASS {checks} sky checks with simulated Perlin noise and JSON");
    }

    static float DistanceXZ(Vector3 a,Vector3 b)
    {
        float dx=a.x-b.x,dz=a.z-b.z;
        return MathF.Sqrt(dx*dx+dz*dz);
    }

    static SkyQuest Resume(SkyQuest q)
    {
        var replay=JsonUtility.FromJson<SkyQuest>(JsonUtility.ToJson(q));
        replay.Normalize();
        Check(q.layout==replay.layout && q.echoes==replay.echoes && q.gates==replay.gates &&
            q.escort==replay.escort && q.rescues==replay.rescues && q.relay==replay.relay && q.colours==replay.colours &&
            replay.altars==q.altars && replay.restored==q.restored && replay.Pilot==q.Pilot,"Checkpoint");
        return replay;
    }

    static void CheckFlights(Progress champions)
    {
        Check(JsonUtility.FromJson<SkyQuest>("{\"opened\":true,\"altars\":16383,\"restored\":127}").layout==SkyLayout.Classic,"0.40 default");
        foreach (var mode in new[]{SkyLayout.Rescue,SkyLayout.Wide})
        {
            bool rescue=mode==SkyLayout.Rescue;
            float min=float.MaxValue, max=0;
            for (int seedStep=0;seedStep<72;seedStep++)
            {
                int seed=seedStep switch {0=>1683533928,1=>int.MinValue,2=>int.MaxValue,3=>-1,_=>Valley.Hash(seedStep,232)};
                var land=new Valley(seed:seed,layout:mode);
                var other=new Valley(seed:seed,layout:rescue ? SkyLayout.Classic:mode);
                var last=new Vector3(land.MeadowCentre.x,0,land.MeadowCentre.y);
                float total=0,nearest=float.MaxValue;
                for(int i=0;i<7;i++)
                {
                    Vector3Int point=land.Destination(i);
                    Check(land.Peaks[i]==other.Peaks[i],"Seed stability or untouched originals");
                    Check(land.SkyBounds(point.x,point.z,out int id,out int bottom,out int top,out _) &&
                        id==(rescue?i+7:i) && top==point.y && bottom>160,"Flight LOD indexing");
                    Check(land.UpperIsland(point.x,point.z)==(rescue?-1:i),"Never mix altar and rescue indices");
                    if (seedStep<5)
                    {
                        Check(land.Get(point)==Block.Sunstone && land.Get(point+Vector3Int.up)==Block.Air,"Landing");
                        Check(land.SkySpan(point.x,point.z,out _,out int actual) && actual==top,"LOD agrees with sector");
                    }
                    if (rescue) Check(land.Get(land.Peaks[i])==Block.Sunstone,"Base remains intact");
                    for(int j=0;j<i;j++)
                    {
                        float gap=DistanceXZ(point,land.Destination(j));
                        Check(gap>=(rescue?2900:1900),"Minimum island spacing");
                        nearest=Math.Min(nearest,gap);
                    }
                    if (i==0) Check(DistanceXZ(point,last)>(rescue?1470:950),"First island");
                    total+=DistanceXZ(point,last);
                    last=point;
                }
                min=Math.Min(min,nearest); max=Math.Max(max,nearest);
                if (seedStep==0) Console.WriteLine($"{mode} example, closest {nearest:F1}, route {total:F1} m");
            }
            Console.WriteLine($"PASS {mode}, 72 seeds, closest pair range {min:F0} to {max:F0} m");
            var w=new Valley(seed:1683533928,layout:mode);
            var q=new SkyQuest {layout=mode,opened=rescue,altars=rescue?16383:0,restored=rescue?127:0};
            q.Normalize();
            if (!rescue)
            {
                Check(!q.Fly(w,13,true,true,q.Target(w)) && q.Open(13,true,true,150),"Launch");
                Check(!q.Accessible(0) && !q.Accessible(1),"No instant restoration");
            }
            var pilots=new HashSet<int>();
            var pilot=new Explorer(w); int flights=0,songs=0;
            void Flight()
            {
                var point=q.Target(w);
                Check(!pilot.Blocked(point) && point.y<330 && point.y>279,"Passable marker");
                int key=q.Pilot;
                pilots.Add(key);
                Check(!q.Fly(w,(key+1)%28,true,true,point) && !q.Fly(w,key,false,true,point) &&
                    !q.Fly(w,key,true,false,point) && !q.Fly(w,key,true,true,point+Vector3.up*11),"Gate validation");
                Check(q.Fly(w,key,true,true,point),"Gate passed");
                Check(!q.Fly(w,key,true,true,point),"No duplicate");
                q=Resume(q);
                flights++;
            }
            for(int i=0;i<7;i++)
            {
                Check(q.Leg==i && q.InFlight && q.Pilot==(rescue?14:13)+i,"Adult pilot");
                var centre=q.Heart(w);
                var altar=(Vector3)SkyQuest.Altar(w.Peaks[i],0)+new Vector3(.5f,4,.5f);
                Check(!q.Cast(w,i,q.Needed(i),true,altar),"No skipping the route");
                Check(!q.RescueBaby(w,10,true,true,centre),"No skipping a rescue");
                for(int k=0;k<q.GateCount;k++) Flight();
                Check(q.Listening && !q.Cast(w,i,q.Needed(i),true,altar),"No skipping a song");
                int length=q.SongLength;
                for(int k=0;k<length;k++)
                {
                    int n=q.Note(w,k);
                    int cue=q.Cue(w,i==3 || i==6?length-k-1:k);
                    Check(n==(i==2 || i==5?2-cue:cue),"Mirror and reverse rules");
                    Check(!q.Sing(w,q.Pilot,true,true,centre,(n+1)%3) &&
                        !q.Sing(w,q.Pilot,true,true,centre+Vector3.up*10,n) &&
                        !q.Sing(w,q.Pilot,false,true,centre,n) && q.echoes==k,"Keep partial melody");
                    Check(q.Sing(w,q.Pilot,true,true,centre,n),"Note");
                    q=Resume(q); songs++;
                }
                if (rescue)
                {
                    Check(q.Guiding && q.Pilot==21+i && !q.RescueBaby(w,10,true,true,centre),"Escort needed");
                    for(int k=0;k<q.EscortLength;k++) Flight();
                    Check(!q.RescueBaby(w,12,true,true,centre) && !q.RescueBaby(w,10,false,true,centre) &&
                        !q.RescueBaby(w,10,true,true,centre+new Vector3(10,0,0)),"Need rainbow at haven");
                    Check(q.RescueBaby(w,10,true,true,centre) && !q.RescueBaby(w,10,true,true,centre),"Baby safe once");
                    Check(q.restored==127 && q.altars==16383,"Never touch the old altars");
                    q=Resume(q);
                }
                else
                {
                    Check(q.Accessible(i) && !q.Accessible(i+1),"Only current temple available");
                    for(int stage=0;stage<3;stage++)
                    {
                        Check(q.Stage(i)==stage && q.Pilot==q.Needed(i),"Restoring");
                        Check(q.Cast(w,i,q.Pilot,true,q.Target(w)),"Power");
                        q=Resume(q);
                    }
                }
                Check(q.Leg==i+1 && q.echoes==0 && q.gates==0 && q.escort==0,"Next leg");
            }
            if (!rescue)
            {
                champions.companions[26].found=false;
                for(int k=0;k<SkyQuest.RelayLength;k++)
                {
                    Check(!q.CanReceiveIris(champions) && q.Pilot==20+k/3,"Iris relay");
                    Flight();
                }
                Check(q.CanReceiveIris(champions),"Iris available after seven pilots");
                champions.companions[26].found=true;
            }
            Check(!q.FlyingTrial && !q.OnRoad && q.Leg==7 && q.restored==127 && pilots.Count==14,"Chapter done");
            Check(flights==(rescue?133:84) && songs==30,"Route lengths");
            Console.WriteLine($"PASS {mode} completed, {flights} gates, {songs} notes, all checkpoints reloaded");
        }
    }

    static void CheckPersonal(string path)
    {
        new Game().TryImport(path);
        byte[] untouched=File.ReadAllBytes(path);
        var state=new LocalSave(path).Load();
        Check(state.heaven.Rescue && state.heaven.restored==127,"Extension");
        var group=new[]{state.dragon}.Concat(state.companions).ToArray();
        Check(group.Length==28 && group.All(d=>d.Adult),"28 adults");
        var world=new Valley(state.changes,state.chests,state.worldSeed,state.heaven.layout);
        var old=new Valley(state.changes,state.chests,state.worldSeed);
        var pilot=new Explorer(world);
        Check(!pilot.Blocked(state.feet),"Personal spawn clear");
        Check(!pilot.Blocked(state.heaven.Target(world)),"First ring accessible");
        Check(state.heaven.Pilot==14,"Floréal leads");
        int bridge=0;
        foreach(var c in state.changes)
        {
            Check(Valley.Decode(c.index,out var p) && world.Get(p)==old.Get(p) && old.Style(p)==world.Style(p),"All edits and styles");
            if (p.y>=160) bridge++;
        }
        foreach(var c in state.chests) Check(world.Get(c.position)==Block.Chest && world.ChestAt(c.position).stock.SequenceEqual(c.stock),"Chest");
        foreach(var d in group.Where(d=>d.roost.y>0)) Check(world.Get(d.roost)==Block.Roost,"Roost");
        Check(world.Peaks.SequenceEqual(old.Peaks) && bridge>0,"Original landmarks");
        int first=state.heaven.Pilot;
        Check(state.heaven.Fly(world,first,true,true,state.heaven.Target(world)),"Real world checkpoint");
        var file=new LocalSave(Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString()+".json"));
        try
        {
            Check(file.Write(state,world),"Personal replay");
            var after=file.Load();
            Check(after.heaven.Rescue && after.heaven.gates==1 && after.heaven.restored==127 && after.companions.All(d=>d.Adult),"Reopen personal replay");
            Check(File.ReadAllBytes(path).SequenceEqual(untouched),"Original unchanged");
        }
        finally { File.Delete(file.PathName); }
        Console.WriteLine($"PASS 28 adults including {group.Count(d=>d.Trained)} champions, {state.changes.Length} changes, {bridge} high, {state.chests.Length} chests, {group.Count(d=>d.roost.y>0)} nests");
    }

    static void CheckMine(Valley w)
    {
        var p=w.Peaks[1];
        var plank=p+new Vector3Int(75,-25,-67);
        var playerGem=p+new Vector3Int(74,-24,-20);
        var wall=p+new Vector3Int(80,-23,-20);
        var bridge=p+new Vector3Int(80,-25,-64);
        Check(w.Get(bridge)==Block.Air && w.Get(wall)==Block.Sapphire,"Cave before quest");
        w.Set(plank,Block.Planks);
        w.Set(playerGem,Block.Sapphire);
        w.OpenCrystalPass(true,out var lo,out var hi);
        Check(hi-lo==new Vector3Int(10,0,8) && w.Get(wall)==Block.Sapphire,"Freeze only the gap");
        for (int x=lo.x;x<=hi.x;x++)
        for (int z=lo.z;z<=hi.z;z++)
        {
            var c=new Vector3Int(x,lo.y,z);
            Check(w.Get(c)==(c==plank?Block.Planks:Block.Ice),"Bridge with prior building");
        }
        w.OpenCrystalPass(false,out lo,out hi);
        Check(hi-lo==new Vector3Int(16,12,0) && w.Get(wall)==Block.Air && w.Get(playerGem)==Block.Sapphire,"Clear the natural wall only");
        var saved=new Valley(w.Changes(),w.Chests,w.Seed,w.Layout);
        Check(saved.Get(bridge)==Block.Ice && saved.Get(wall)==Block.Air && saved.Get(plank)==Block.Planks && saved.Get(playerGem)==Block.Sapphire,"Mine persists");
        var hero=new Explorer(saved);
        for (int z=-113;z<=71;z++)
        {
            float y=2-Math.Clamp(z+112,0,25);
            Check(!hero.Blocked((Vector3)p+new Vector3(80.5f,y,z+.5f)),"Clear cave axis "+z);
        }
        for (int y=-23;y<=4;y++)
            Check(!hero.Blocked((Vector3)p+new Vector3(80.5f,y,71.5f)),"Clear mine exit");
        p=w.Peaks[0];
        for (int z=-111;z<=-64;z++)
        {
            float y=2-Math.Clamp(z+110,0,20);
            Check(!hero.Blocked((Vector3)p+new Vector3(54.5f,y,z+.5f)),"Clear fountain access "+z);
        }
        for (int y=-18;y<=4;y++)
            Check(!hero.Blocked((Vector3)p+new Vector3(54.5f,y,-74.5f)),"Clear spring exit");
        for (int z=40;z<=82;z++)
            Check(!hero.Blocked((Vector3)p+new Vector3(.5f,2,z+.5f)),"Hollow trunk");
        for (int island=0;island<2;island++)
        {
            p=w.Peaks[island];
            var story=new SkyStory{step=island==0?3:11};
            var start=SkyStory.Route(island)[story.step-1].Position(w,island);
            var below=story.Guide(w,island,start,out int phase);
            Check(phase==1 && !hero.Blocked(below),"Guide to skylight");
            var above=story.Guide(w,island,below,out phase);
            Check(phase==2 && !hero.Blocked(above) && above.y==p.y+5 && above.x==below.x && above.z==below.z,"Straight ascent");
            var next=story.Guide(w,island,above,out phase);
            Check(phase==0 && (next-story.Goal(w,island)).sqrMagnitude==0,"Resume objective outdoors");
        }
        Console.WriteLine("PASS bridge, geode, edits, cave passages, exits and hollow tree");
    }

    static void CheckSurveyUpgrade()
    {
        for(int count=0;count<=2;count++)
        for(int stage=0;stage<3;stage++)
        {
            var q=new SkyQuest{layout=SkyLayout.Realms, opened=true, restored=(1<<count)-1, altars=(1<<(2*count+stage))-1,
                gates=6+count,echoes=3+count/2,story=new SkyStory{step=2,revision=42,help=2}};
            var world=new Valley(seed:42,layout:SkyLayout.Realms);
            var barrier=world.Peaks[1]+new Vector3Int(80,-23,-20);
            var bridge=world.Peaks[1]+new Vector3Int(80,-25,-63);
            q.ResumeIn(world);
            bool alreadyClear=count>=2 || count==1 && stage>0;
            Check(world.Get(barrier)==(alreadyClear?Block.Air:Block.Sapphire) &&
                world.Get(bridge)==(alreadyClear?Block.Ice:Block.Air),"Preserve access to completed mine");
            Check(q.Count==count && q.Stage(count)==stage && q.story.help==2 && q.story.revision==Valley.GenerationVersion,"Keep restores and altars");
            Check(q.story.step==(stage==0 && count==2?2:0) && q.Mission==(stage==0),"Survey conversion");
            var r=Resume(q);
            Check(q.story.step==r.story.step && q.story.completed==r.story.completed,"Upgrade is stable");
        }
    }

    static void CheckCarryover()
    {
        foreach (int version in new[]{44,45,46,47,48})
        for(int island=0;island<7;island++)
        for(int stage=0;stage<3;stage++)
        {
            var w=new Valley(seed:42,layout:SkyLayout.Realms);
            int past=(1<<island)-1;
            var q=new SkyQuest {
                layout=SkyLayout.Realms, opened=true, restored=past,
                altars=(1<<(2*island+stage))-1,gates=6+island,echoes=3+island/2,
                story=new SkyStory{step=2,revision=version,completed=past,help=3}
            };
            q.ResumeIn(w);
            Check(q.Count==island && q.Stage(island)==stage && q.story.step==(stage==0?2:0) &&
                q.story.Done(island)==(stage!=0) && q.Mission==(stage==0),"Keep chapter and altar from "+version);
            var copy=Resume(q);
            Check(copy.altars==q.altars && copy.restored==past && copy.story.completed==q.story.completed &&
                copy.story.step==q.story.step && copy.story.help==3,"Repeat import "+version);
        }
        foreach (var scene in new[]{(45,2,8,2),(45,3,7,3),(46,4,8,4),(46,5,9,3)})
        {
            var (revision,island,step,progress)=scene;
            var w=new Valley(seed:42,layout:SkyLayout.Realms);
            var q=new SkyQuest {
                layout=SkyLayout.Realms,opened=true,restored=(1<<island)-1,
                altars=(1<<(island*2))-1,gates=6+island,echoes=3+island/2,
                story=new SkyStory {step=step,revision=revision,progress=progress,
                    shadow=island==5,aboard=island==4,ferryTravel=island==3?.5f:0}
            };
            q.ResumeIn(w);
            Check(q.Mission && q.story.progress==progress && q.story.step==step &&
                q.story.aboard==(island==4) && q.story.ferryTravel==(island==3?.5f:0) &&
                w.MoonNight==(island==5),"Keep vehicle or maze from "+revision);
        }
        Console.WriteLine("PASS 0.44–0.48 chapter, altar, cart, airship, whale and maze imports");
    }

    // Optional offline guide for the same world seed and objectives as the player.
    static object ExportChapter(Valley w,int i)
    {
        var p=w.Peaks[i];
        int r=w.RealmRadius(i), bound=i==0?202:r+6;
        var caps=new List<string>();
        var tiles=new byte[156*156*2];
        for (int row=0;row<156;row++) for (int col=0;col<156;col++)
        {
            int x=p.x+(int)Math.Round((col-77.5)*bound/78);
            int z=p.z+(int)Math.Round((77.5-row)*bound/78);
            if (!w.SkyBounds(x,z,out int id,out _,out int top,out var cap) || id!=i) continue;
            string name=cap.ToString();
            if (!caps.Contains(name)) caps.Add(name);
            int offset=2*(row*156+col);
            tiles[offset]=(byte)(caps.IndexOf(name)+1);
            tiles[offset+1]=(byte)(top-p.y+64);
        }
        object Entry(SkyVisit v,int j)
        {
            var story=new SkyStory{step=j};
            var points=new List<int[]>();
            void Point(Vector3 pos) => points.Add(new[] {
                (int)Math.Floor(pos.x-p.x),
                (int)Math.Floor(pos.z-p.z),
                (int)Math.Floor(pos.y-p.y)
            });
            if (v.kind==VisitKind.Cart)
                for(int k=0;k<=SkyStory.RailLegs*4;k++) Point(SkyStory.RailAt(w,k*.25f));
            if (v.kind==VisitKind.Whale) { Point(SkyStory.Buoy(w,0)); story.aboard=true; }
            if (v.kind==VisitKind.Convoy) Point(story.Ferry(w));
            for(int n=0;n<SkyStory.Stops(v);n++)
            {
                story.progress=n;
                Point(story.Waypoint(w,i));
            }
            story.ClearDevice();
            var keys=new List<int>();
            if (v.kind==VisitKind.Choir)
                for(int n=0;n<SkyStory.Chords(v);n++) keys.Add(SkyStory.KeyAt(v,n)+1);
            if (SkyStory.Rotary(v) || v.kind==VisitKind.Chart)
            {
                while(!story.Solved(v) && keys.Count<32)
                {
                    int n=v.kind==VisitKind.Chart?story.MapHint(v):story.NextPiece(v);
                    if (n<0 || !story.Adjust(v,n)) throw new InvalidDataException(v.title);
                    keys.Add(n+1);
                }
                if (!story.Solved(v)) throw new InvalidDataException(v.title);
            }
            return new {v.title,v.action,v.clue,v.solution,v.breed,v.x,y=v.y+2,v.z,
                kind=v.kind.ToString(),v.number,points,keys};
        }
        return new {island=IslandNames[i],cx=p.x,cy=p.y,cz=p.z,r,bound,caps,
            grid=Convert.ToBase64String(tiles),visits=SkyStory.Route(i).Select(Entry)};
    }

    static void CheckKingdom(string path)
    {
        new Game().TryChampionButton(path);
        var s=new LocalSave(path).Load();
        Check(s!=null && s.worldSeed==1683533928 && s.championHome && !s.adventureMode && s.breed==10,"Campaign save");
        var w=new Valley(s.changes,s.chests,s.worldSeed,s.heaven.layout);
        var q=s.heaven;
        q.Normalize();
        Check(q.Realms && !q.opened && q.Count==0 && !q.Mission && q.story.completed==0,"New geography untouched");
        var flock=new[]{s.dragon}.Concat(s.companions).ToArray();
        Check(flock.Length==28 && flock.Take(14).All(d=>d.Trained) && flock.Skip(14).All(d=>!d.found),"Only the original 14");
        var pilot=new Explorer(w); pilot.State=s;
        Check(!pilot.Blocked(s.feet) && pilot.Blocked(s.feet-Vector3.up*.03f),"House spawn");
        Check(flock.Take(14).Select(d=>d.roost).Distinct().Count()==14 && flock.Take(14).All(d=>w.Get(d.roost)==Block.Roost),"14 usable nests");
        for (int h=26;h<332;h++) Check(!pilot.Blocked(new Vector3(s.feet.x,h+.05f,s.feet.z)),"Flight from the house");
        CheckMine(w);
        var basin=(Vector3)w.Peaks[4]+new Vector3(0,-12,-100);
        Check(w.WaterAt(basin) && w.Waterline(basin)>basin.y && !pilot.Blocked(basin),"Flooded city");
        Check(!w.InBasin(basin+Vector3.up*50),"No water in upper flight");
        for (int row=0;row<8;row+=2)
        {
            int from=new[]{4,1,7,2}[row/2],to=new[]{1,7,2,4}[row/2];
            w.SetMoon((row/2)%2!=0);
            for (int step=0;step<8;step++)
                Check(!pilot.Blocked((Vector3)w.Peaks[5]+new Vector3(29.5f+8*from,2,-43.5f+row*8+step)),"Can exit maze gate");
            w.SetMoon((row/2)%2==0);
            for(int col=Math.Min(from,to)*8;col<=Math.Max(from,to)*8;col++)
                Check(!pilot.Blocked((Vector3)w.Peaks[5]+new Vector3(29.5f+col,2,-43.5f+(row+1)*8)),"Maze corridor traversable");
        }
        w.SetMoon(false);
        CheckSurveyUpgrade();
        CheckCarryover();
        Check(!SkyBasin(34000,33900) && !SkyBasin(-34000,-34100) && SkyBasin(43,-100) &&
            !SkyBasin(44,-100),"No basin beyond island limits");
        if (Environment.GetEnvironmentVariable("VALCRAFT_CARNET") is string export && export.Length>0)
        {
            var guide=Enumerable.Range(0,7).Select(i=>ExportChapter(w,i));
            File.WriteAllText(export,System.Text.Json.JsonSerializer.Serialize(guide));
        }
        int tasks=0;
        Check(q.Open(13,true,true,150),"Sky opens");
        int[] diam={320,380,420,500,600,450,600};
        for(int i=0;i<7;i++)
        {
            Check(w.RealmRadius(i)*2==diam[i] && w.Get(w.Peaks[i])==Block.Sunstone,"Area and landing");
            Check(q.Leg==i,"Leg");
            var point=w.Peaks[i];
            Check(!w.SkyBounds(point.x+w.RealmRadius(i)+5,point.z,out _,out _,out _,out _) || w.UpperIsland(point.x+w.RealmRadius(i)+5,point.z)<0,"Outer edge");
            for (int j=0;j<q.GateCount;j++)
            {
                var goal=q.Target(w);
                Check(!pilot.Blocked(goal) && q.Fly(w,q.Pilot,true,true,goal),"Accessible ring "+i+"/"+j);
            }
            int song=q.SongLength;
            for (int k=0;k<song;k++) Check(q.Sing(w,q.Pilot,true,true,q.Heart(w),q.Note(w,k)),"Song before quest");
            Check(q.Mission && !q.Accessible(i),"No bypass before mission");
            int count=SkyStory.Route(i).Length;
            for(int j=0;j<count;j++)
            {
                var v=q.story.Current(i);
                Check(q.Mission && q.story.step==j && q.Pilot==v.breed,"Required pilot");
                var f=v.Position(w,i);
                Check(!pilot.Blocked(f) && !pilot.Blocked(f+Vector3.up*2),"Clear site "+i+"/"+j+" "+v.title);
                Check(w.Get((int)Math.Floor(f.x),(int)Math.Floor(f.y)-2,(int)Math.Floor(f.z))!=Block.Air,"Support "+v.title);
                var a=(Vector3)SkyQuest.Altar(point,0)+new Vector3(.5f,4,.5f);
                Check(!q.Cast(w,i,q.Needed(i),true,a),"Cannot skip "+v.title);
                Check(!q.story.Visit(w,q,(v.breed+1)%28,true,true,f) && !q.story.Visit(w,q,v.breed,true,false,f) &&
                    !q.story.Visit(w,q,v.breed,false,true,f) && !q.story.Visit(w,q,v.breed,true,true,f+Vector3.up*12),"Reject wrong actions");
                q.story.help=3;
                if (v.kind==VisitKind.Phase)
                {
                    q.story.shadow=v.number==0;
                    Check(!q.story.Visit(w,q,v.breed,true,true,f),"Phase mismatch");
                    q.story.shadow=!q.story.shadow; w.SetMoon(q.story.shadow);
                    q=Resume(q);
                }
                if (SkyStory.Panel(v) || SkyStory.Stops(v)>0 || v.kind==VisitKind.Cart)
                {
                    Check(!q.story.Visit(w,q,v.breed,true,true,f),"No interaction bypass "+v.title);
                    if (SkyStory.Stops(v)>0)
                    {
                        for(int n=0;n<SkyStory.Stops(v);n++)
                        {
                            if (v.kind==VisitKind.Whale)
                            {
                                q.story.aboard=false;
                                var buoy=q.story.Waypoint(w,i);
                                Check(!q.story.Pass(w,q,v.breed,true,true,buoy) && !pilot.Blocked(buoy),"Cannot fly instead of riding the whale");
                                q.story.aboard=true;
                            }
                            if (v.kind==VisitKind.VeilMaze)
                            {
                                var gate=q.story.Waypoint(w,i);
                                q.story.shadow=n%2==0;
                                w.SetMoon(q.story.shadow);
                                Check(pilot.Blocked(gate) && !q.story.Pass(w,q,v.breed,true,true,gate),"Closed dimension");
                                q.story.shadow=!q.story.shadow; w.SetMoon(q.story.shadow);
                            }
                            var waypoint=q.story.Waypoint(w,i);
                            Check(!pilot.Blocked(waypoint),"Passable path "+v.title+" "+n);
                            Check(!q.story.Pass(w,q,(v.breed+1)%28,true,true,waypoint) &&
                                !q.story.Pass(w,q,v.breed,true,true,waypoint+Vector3.up*10),"Reject wrong path");
                            if (v.kind==VisitKind.Convoy)
                            {
                                Check(!q.story.Pass(w,q,v.breed,true,true,waypoint),"Do not abandon the airship");
                                q.story.FollowFerry(w,waypoint+Vector3.up*100,1);
                                Check(q.story.ferryTravel==0,"Airship waits");
                                for(int t=0;t<200 && q.story.ferryTravel<1;t++)
                                {
                                    var ferry=q.story.Ferry(w);
                                    Check(!pilot.Blocked(ferry),"Airship passage");
                                    q.story.FollowFerry(w,ferry,.1f);
                                    if(t==3) q=Resume(q);
                                }
                            }
                            if (v.kind==VisitKind.Airway && v.number>0)
                                Check(SkyStory.Wind(v,n,new Vector3(15,0,9)).sqrMagnitude>0 &&
                                    SkyStory.Wind(v,n,new Vector3(100,0,0)).sqrMagnitude==0,"Local wind");
                            Check(q.story.Pass(w,q,v.breed,true,true,waypoint),"Waypoint "+v.title);
                            q=Resume(q);
                            Check(q.story.progress==n+1,"Save progress");
                        }
                    }
                    else if (v.kind==VisitKind.Cart)
                    {
                        for(int k=0;k<SkyStory.RailLegs;k++)
                        {
                            float t=0;
                            int signal=SkyStory.Signal(k);
                            if (signal!=0) Check(!q.story.Drive(-signal,12,.1f,ref t) && t==0,"Wrong switch stays safe");
                            for(int m=0;m<90 && q.story.progress==k;m++)
                            {
                                var place=SkyStory.RailAt(w,k+t);
                                Check(!pilot.Blocked(place),"Clear train route");
                                Check(q.story.Drive(signal,14,.05f,ref t),"Train movement");
                            }
                            q=Resume(q);
                            Check(q.story.progress==k+1,"Save each station");
                        }
                    }
                    else if (v.kind==VisitKind.Choir)
                    {
                        for(int n=0;n<SkyStory.Chords(v);n++)
                        {
                            int key=SkyStory.KeyAt(v,n);
                            Check(!q.story.Adjust(v,(key+1)%7) && q.story.progress==n,"Keep the correct prefix");
                            Check(q.story.Adjust(v,key),"Right chime");
                            q=Resume(q);
                        }
                        Check(!q.story.Adjust(v,0) && q.story.Solved(v),"Full score");
                    }
                    else if (v.kind==VisitKind.Chart)
                    {
                        for(int k=0;k<22 && !q.story.MapComplete(v);k++)
                        {
                            Check(q.story.Adjust(v,q.story.MapHint(v)),"Chart hint");
                            q=Resume(q);
                        }
                        Check(q.story.MapComplete(v),"Eight chart pieces");
                    }
                    else if (SkyStory.Rotary(v))
                    {
                        Check(!q.story.Adjust(v,7),"Ignore an invalid gear");
                        for(int n=0;n<40 && !q.story.Solved(v);n++)
                        {
                            int choice=q.story.NextPiece(v);
                            Check(choice>=0 && q.story.Adjust(v,choice),"Hint turns a real wheel");
                            q=Resume(q);
                        }
                        Check(q.story.Solved(v),"Mechanical puzzle "+v.title);
                    }
                    else if (v.kind==VisitKind.Camp) q.story.Adjust(v,0);
                    else if (v.kind==VisitKind.Trust)
                    {
                        for(int n=0;n<3;n++)
                        {
                            int choice=SkyStory.TrustChoice[n];
                            Check(!q.story.Adjust(v,(choice+1)%3) && q.story.progress==n,"No penalty");
                            Check(q.story.Adjust(v,choice),"Trust");
                            q=Resume(q);
                        }
                    }
                    else if (v.kind==VisitKind.Heat)
                    {
                        for(int n=0;n<3;n++)
                        {
                            for (int c=0;c<SkyStory.Temperatures[n];c++) q.story.Adjust(v,n);
                            q=Resume(q);
                            Check(q.story.Warmth(n)==SkyStory.Temperatures[n],"Thermal puzzle");
                        }
                    }
                    else
                    {
                        var puzzle=SkyStory.Circuit(v);
                        int[] flow=new int[35];
                        Check(!puzzle.Trace(0,flow),"Scrambled");
                        for(int k=0;k<puzzle.parts.Length;k++)
                        {
                            int turns=0;
                            while (puzzle.Rotation(q.story.turns,k)!=0 && turns++<4)
                                Check(q.story.Adjust(v,k),"Pipe/Mirror turn");
                            int value=q.story.turns;
                            q=Resume(q);
                            Check(value==q.story.turns,"Piece state on reload");
                        }
                        Check(puzzle.Trace(q.story.turns,flow) && flow[puzzle.finish*7+6]!=0,"Solved "+v.title);
                        int solved=q.story.turns;
                        for(int k=0;k<puzzle.parts.Length;k++)
                            Check(!puzzle.Trace(puzzle.Rotate(solved,k)),"Indispensable piece "+v.title+" "+k);
                    }
                }

                Check(q.story.Visit(w,q,v.breed,true,true,f),"Mission "+v.title);
                q=Resume(q);
                Check(q.story.help==3 && (q.story.step==j+1 || q.story.Done(i)),"Story checkpoint "+v.title);
                tasks++;
            }
            Check(!q.Mission && q.Accessible(i),"Altars ready");
            for (int k=0;k<3;k++) Check(q.Cast(w,i,q.Pilot,true,q.Target(w)),"Three powers");
            q=Resume(q);
        }
        for(int k=0;k<SkyQuest.RelayLength;k++)
        {
            var f=q.Target(w);
            Check(!pilot.Blocked(f) && q.Fly(w,q.Pilot,true,true,f),"Final flight");
        }
        Check(q.story.RestoredDistricts==6 && q.RainbowFlight,"Six restored districts");
        for (int j=0;j<7;j++)
        {
            var f=q.Target(w);
            Check(!q.CanReceiveIris(s) && q.Pilot==10 && !pilot.Blocked(f),"Crown "+j);
            Check(!q.Fly(w,20,true,true,f) && !q.Fly(w,10,false,true,f) && !q.Fly(w,10,true,false,f),"Only mounted Arc-en-ciel");
            Check(q.Fly(w,10,true,true,f),"Colour "+j);
            q=Resume(q);
            Check(q.colours==j+1,"Flight checkpoint");
        }
        Check(q.CanReceiveIris(s) && q.story.completed==127 && !q.FlyingTrial,"Final");
        s.companions[26].found=true;
        Check(!q.CanReceiveIris(s),"No duplicate Iris");
        s.companions[26].found=false;
        Console.WriteLine("PASS 14-champion save on large islands, "+tasks+" encounters and final relay");
        foreach(int seed in new[]{42,-1,int.MaxValue,int.MinValue,57323,1683533928})
        {
            var world=new Valley(seed:seed,layout:SkyLayout.Realms);
            for (int i=0;i<7;i++)
            {
                var p=world.Peaks[i]; int r=world.RealmRadius(i);
                for (int x=-r;x<=r;x+=11) for(int z=-r;z<=r;z+=11)
                {
                    if (world.SkyBounds(p.x+x,p.z+z,out var id,out var bottom,out var top,out _) && id>=0)
                        Check(id==i && bottom>160 && bottom<top && top<310,"Altitude");
                }
            }
        }
    }

    static void Export(Valley v,string dir)
    {
        Directory.CreateDirectory(dir);
        using var file=new BinaryWriter(File.Create(Path.Combine(dir,"voxels.dat")));
        foreach(var p in v.Peaks) {file.Write(p.x);file.Write(p.y);file.Write(p.z);}
        void Write(int x,int y,int z)
        {
            var b=v.Get(x,y,z);
            if (b==Block.Air) return;
            int mask=0,k=1;
            foreach(var delta in directions)
            {
                if (v.Get(x+delta.x,y+delta.y,z+delta.z)==Block.Air) mask|=k;
                k*=2;
            }
            if (mask==0) return;
            file.Write((short)x);file.Write((short)y);file.Write((short)z);file.Write((byte)b);file.Write((byte)mask);
        }
        for(int x=-290;x<300;x++) for(int z=-186;z<401;z++)
        {
            if (v.SkySpan(x,z,out int lo,out int hi)) for(int y=lo;y<=hi;y++) Write(x,y,z);
            if (x>=-130 && x<100 && z>=-14 && z<270)
            {
                int top=v.GroundTop(x,z);
                for(int y=Math.Max(12,v.Relief(x,z)-6);y<=top;y++) Write(x,y,z);
            }
        }
    }
    static readonly Vector3Int[] directions={Vector3Int.left,Vector3Int.right,Vector3Int.down,Vector3Int.up,Vector3Int.back,Vector3Int.forward};
}
