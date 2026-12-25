using System;
using System.IO;
using System.Linq;
using UnityEngine;
using Valcraft;

static class SevenTests
{
    static int checks;
    static void Check(bool success,string label)
    {
        if (!success) throw new InvalidOperationException(label);
        checks++;
    }

    static void Normalize(Progress s, Valley world)
    {
        s.heaven.Normalize();
        Array.Resize(ref s.companions,Dragon.Species-1);
        Adoptions.Synchronize(s,world);
    }

    internal static void Run(string source)
    {
        var original=File.ReadAllBytes(source);
        var temp=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temp);
        try
        {
            foreach (var layout in new[]{SkyLayout.Rescue,SkyLayout.Wide,SkyLayout.Classic,SkyLayout.Realms})
            {
                var s=new LocalSave(source).Load();
                Array.Resize(ref s.companions,27);
                for (int i=0;i<27;i++)
                    s.companions[i] ??= new Dragon { found=true, age=20, meals=3, flight=50 };
                var family=JsonUtility.ToJson(s.dragon)+JsonUtility.ToJson(s.companions);
                var w=new Valley(s.changes,s.chests,s.worldSeed,layout);
                var initial=w.Peaks.ToArray();
                var f=new LocalSave(Path.Combine(temp,layout+".json"));
                var q=s.heaven=new SkyQuest {
                    layout=layout,opened=true,restored=127,altars=16383,relay=21
                };
                if (layout!=SkyLayout.Rescue)
                {
                    int old=s.companions[26].meals;
                    s.companions[26].meals=1;
                    Check(!Adoptions.Start(s,w) && !w.HasHavens,"An immature Iris cannot open this chapter");
                    s.companions[26].meals=old;
                    Check(Adoptions.Start(s,w),"28 adult dragons");
                }
                Check(w.HasHavens && !Adoptions.Start(s,w),"No duplicate chapter");
                Check(w.Peaks.SequenceEqual(initial) && !w.OriginsVisible,"Retain all original islands");
                for (int i=0;i<7;i++)
                {
                    Check(w.Destination(i)==w.Outposts[i] && w.Get(w.Outposts[i])==Block.Sunstone,"Outpost position");
                    Check(w.Get(initial[i])==Block.Sunstone,"Original altar");
                    Check(!Adoptions.Unlocked(s) && !Adoptions.Destination(s,w,1,out _),"No early portal");
                    var pilot=new Explorer(w);
                    while (q.InFlight)
                    {
                        Check(!pilot.Blocked(q.Target(w)),"Reachable flight ring");
                        Check(q.Fly(w,q.Pilot,true,true,q.Target(w)),"Reach refuge");
                    }
                    while (q.Listening) Check(q.Sing(w,q.Pilot,true,true,q.Heart(w),q.Note(w,q.echoes)),"Correct melody");
                    while (q.Guiding)
                    {
                        Check(!pilot.Blocked(q.Target(w)),"Reachable escort ring");
                        Check(q.Fly(w,q.Pilot,true,true,q.Target(w)),"Finish escort");
                    }
                    Check(q.RescueBaby(w,10,true,true,q.Heart(w)),"Accept adoption");
                    Check(!q.RescueBaby(w,10,true,true,q.Heart(w)),"No duplicate");
                    Normalize(s,w);
                    Check(s.companions.Count(d=>d.found)==28+i && s.companions[27+i].Hatched &&
                        !s.companions[27+i].Adult,"Only the rescued prefix is available");
                    if (i==0)
                    {
                        var first=s.companions[27];
                        first.name="Câlin"; first.meals=3; first.flight=250; first.bond=77;
                        var home=new Vector3Int(65,305,15);
                        w.Set(home,Block.Roost,2); first.roost=home;
                    }
                    if (i==1) s.companions[28].meals=2;
                    Check(f.Write(s,w),"Progress on disk");
                    s=f.Load();
                    w=new Valley(s.changes,s.chests,s.worldSeed,s.heaven.layout);
                    Normalize(s,w);
                    q=s.heaven;
                    Check(q.Rescue && q.rescues==i+1 && q.Leg==i+1 && w.Peaks.SequenceEqual(initial),
                        "Resume with same geography and the next rescue");
                    Check(s.companions[27].name=="Câlin" && s.companions[27].Trained &&
                        s.companions[27].bond==77 && w.Get(s.companions[27].roost)==Block.Roost &&
                        s.companions[27].roost.x==65,"Retain name, bond, growth, nest and training");
                    Check(JsonUtility.ToJson(s.dragon)+JsonUtility.ToJson(s.companions.Take(27).ToArray())==family,
                        "The original 28 dragons stay identical");
                }
                Check(s.companions[28].meals==2 && !s.companions[28].Adult,"No growth on loading");
                Check(Adoptions.Unlocked(s) && w.OriginsVisible && q.nestsOffered,"Origins unlocked");
                var exp=new Explorer(w); exp.State=s;
                for (int i=0;i<7;i++)
                {
                    var n=w.OriginNest(i);
                    Check(w.Get(n)==Block.Roost && w.Get(n+Vector3Int.up)==Block.Air &&
                        w.Get(n+Vector3Int.down)!=Block.Air,"Seven usable nests");
                    if (i>0) Check(s.companions[27+i].roost==n,"Place only unhoused adoptees");
                }
                for (int i=0;i<16;i++)
                {
                    Check(Adoptions.Arrival(s,w,exp,i,out var p) && !exp.Blocked(p) &&
                        !exp.Blocked(p+Vector3.up*2),"Clear arrival "+i);
                    Check(Adoptions.Destination(s,w,i,out var b) && p.x==b.x && p.z==b.z &&
                        p.y>b.y,"Correct arrival "+i);
                    if (i>=2)
                    {
                        var dest=i<9?w.Peaks[i-2]:w.Outposts[i-9];
                        Check(b.x==dest.x+.5f && b.z==dest.z+.5f,"Match menu entry");
                    }
                }
                Check(!Adoptions.Destination(s,w,16,out _) && !Adoptions.Destination(s,w,-1,out _),"Invalid selection");
                Check(w.Top(w.Origins.x,w.Origins.z)>=w.Origins.y+32,"Crystal tree");
                for (int x=18;x<=40;x++) for (int z=-11;z<=11;z++)
                    Check(w.Top(w.Origins.x+x,w.Origins.z+z)==w.Origins.y,"Flat 23 by 23 plot");
                var tile=w.Origins+new Vector3Int(20,1,-1);
                for (int i=0;i<7;i++) w.Set(tile+Vector3Int.right*i,Block.Pavers,Valley.PrismStart+i);
                var last=w.OriginNest(6); w.Set(last,Block.Air);
                s.companions[33].roost=Vector3Int.zero;
                q.guardianSeen=true;
                s.breed=34;
                Check(f.Write(s,w),"Write edits and last active");
                s=f.Load();
                w=new Valley(s.changes,s.chests,s.worldSeed,s.heaven.layout);
                Normalize(s,w);
                Check(s.breed==34 && s.Active.Hatched && s.heaven.guardianSeen &&
                    w.Get(last)==Block.Air && s.Active.roost.y==0,"Removed nest stays removed");
                for (int i=0;i<7;i++) Check(w.Style(tile+Vector3Int.right*i)==Valley.PrismStart+i,"All seven styles saved");
                var rider=new Explorer(w);
                Check(Adoptions.Arrival(s,w,rider,1,out var before),"Original landing");
                var block=new Vector3Int((int)Math.Floor(before.x),(int)Math.Floor(before.y),(int)Math.Floor(before.z));
                w.Set(block,Block.Shale);
                Check(Adoptions.Arrival(s,w,rider,1,out var raised) && raised.y>before.y,"Obstructed arrival moved up");
                for(int h=1;h<=25;h++) w.Set(block+Vector3Int.up*h,Block.Shale);
                Check(!Adoptions.Arrival(s,w,rider,1,out _),"Never teleport into solid blocks");
                Console.WriteLine($"PASS {layout}, seven rescues, reload after each one, home, Origins and 14 destinations");
            }
            // Import the previous formats via LocalSave's fallback, then write a new slot.
            foreach (int version in new[]{41,42,43,44,45,46,47,48})
            {
                var old=new LocalSave(source).Load();
                old.version=version;
                Array.Resize(ref old.companions,27);
                old.heaven=new SkyQuest {
                    layout=version==41 ? SkyLayout.Rescue : SkyLayout.Realms, opened=true,
                    altars=16383,restored=127,rescues=version==41?4:0
                };
                var path=Path.Combine(temp,"old"+version+".json");
                string json=JsonUtility.ToJson(old);
                File.WriteAllText(path,json);
                var slot=new LocalSave(Path.Combine(temp,"new"+version+".json"),path);
                var state=slot.Load();
                Check(state!=null && state.version==Valley.GenerationVersion,"Load version "+version);
                var w=new Valley(state.changes,state.chests,state.worldSeed,state.heaven.layout);
                Normalize(state,w);
                Check(state.companions.Length==Dragon.Species-1 && state.companions.Skip(27).Take(7).Count(d=>d.Hatched)==old.heaven.rescues,
                    "Old save collection "+version);
                Check(slot.Write(state,w) && File.ReadAllText(path)==json && slot.ReadPath!=path,
                    "Preserve original slot "+version);
                var copy=slot.Load();
                Check(copy.heaven.layout==old.heaven.layout && copy.heaven.rescues==old.heaven.rescues &&
                    copy.changes.Length==old.changes.Length && copy.worldSeed==old.worldSeed,
                    "New save preserves previous map "+version);
            }
            foreach (int version in new[]{44,45,46,47,48})
            foreach (int rescues in new[]{-1,0,4,7})
            {
                var old=new LocalSave(source).Load();
                old.version=version;
                Array.Resize(ref old.companions,34);
                old.companions[26]=new Dragon {found=true,name="Iris",age=20,meals=3};
                for(int i=0;i<rescues;i++)
                    old.companions[27+i]=new Dragon {found=true,name="Saved "+i,age=20,meals=2};
                old.heaven=new SkyQuest {layout=SkyLayout.Realms,opened=true,altars=16383,restored=127,
                    relay=21,extraRescues=rescues>=0,rescues=Math.Max(0,rescues),story=new SkyStory {revision=version,completed=127}};
                var path=Path.Combine(temp,"family-"+version+"-"+rescues+".json");
                string initial=JsonUtility.ToJson(old);
                File.WriteAllText(path,initial);
                var slot=new LocalSave(path+".new",path);
                var state=slot.Load();
                var w=new Valley(state.changes,state.chests,state.worldSeed,state.heaven.layout);
                Normalize(state,w);
                var q=state.heaven;
                Check(q.colours==7 && !q.RainbowFlight && q.relay==21 && state.companions[26].Adult &&
                    !q.CanReceiveIris(state),"Do not restart the Iris finale for an existing owner");
                Check(w.OriginsVisible==(rescues==7) && q.rescues==Math.Max(0,rescues) &&
                    state.companions.Skip(27).Take(7).Count(d=>d.found)==Math.Max(0,rescues),"Keep rescue progress after Iris");
                for(int i=0;i<rescues;i++) Check(state.companions[27+i].name=="Saved "+i &&
                    state.companions[27+i].meals==2,"Keep adopted babies on import");
                Check(slot.Write(state,w) && File.ReadAllText(path)==initial &&
                    slot.Load().heaven.colours==7,"Existing Iris remains saved in the copy");
            }
            // Every old completion count must backfill exactly once, including all seven.
            for (int done=0;done<=7;done++)
            {
                var s=new LocalSave(source).Load();
                s.heaven=new SkyQuest {layout=SkyLayout.Rescue,opened=true,altars=16383,restored=127,rescues=done};
                Array.Resize(ref s.companions,27);
                for (int i=0;i<27;i++) s.companions[i] ??= new Dragon {found=true,age=20,meals=3};
                var w=new Valley(s.changes,s.chests,s.worldSeed,SkyLayout.Rescue);
                Normalize(s,w);
                string json=JsonUtility.ToJson(s);
                Normalize(s,w);
                Check(s.companions.Skip(27).Take(7).Count(d=>d.Hatched)==done && JsonUtility.ToJson(s)==json,"Idempotent migration "+done);
                Check(w.OriginsVisible==(done==7),"Island unlock threshold "+done);
            }
            Check(original.SequenceEqual(File.ReadAllBytes(source)),"Source file unchanged");
            Console.WriteLine($"PASS {checks} adoption checks, all legacy milestones");
        }
        finally { Directory.Delete(temp,true); }
    }
}
