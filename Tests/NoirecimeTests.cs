using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using Valcraft;
using static Valcraft.NoirecimeQuest;

// Runs without the Unity editor on the production terrain, collision, quest,
// flight roster, slot reader and save writer. No user file is ever written.
static class NoirecimeTests
{
    static int checks;
    static void Check(bool ok,string name)
    {
        if(!ok) throw new Exception("Noirecime: "+name);
        checks++;
    }

    static void Walk(Valley w)
    {
        var p=new Explorer(w);
        var reached=new HashSet<(int x,int z)>();
        var next=new Queue<(int x,int z)>();
        next.Enqueue((0,-69));
        while(next.Count>0)
        {
            var (x,z)=next.Dequeue();
            if(Math.Abs(x)>95 || Math.Abs(z)>95 || reached.Contains((x,z))) continue;
            var at=w.Court(x,z);
            if(p.Blocked(at) || !p.Blocked(at-Vector3.up*.08f)) continue;
            reached.Add((x,z));
            next.Enqueue((x-1,z));next.Enqueue((x+1,z));next.Enqueue((x,z+1));next.Enqueue((x,z-1));
        }
        Check(reached.Count>11500,"walkable area "+reached.Count);
        for(int i=0;i<=Nest;i++)
        {
            var pos=Point(w,i);
            var u=(int)Math.Floor(pos.x)-w.Noirecime.x;
            var v=(int)Math.Floor(pos.z)-w.Noirecime.z;
            Check(reached.Contains((u,v)),"unreachable objective "+i+" for "+w.Seed+" at "+u+", "+v);
            Check(!p.Blocked(pos+Vector3.up*3),"flight path "+i);
        }
        // Follow the recommended route in short, collision-tested steps. Each
        // sample accounts for the pilot's width, even between block centres.
        Vector3 prev=w.Court(0,-69);
        foreach(int node in new[]{Welcome,Fruit,Fruit+1,Fruit+2,Picnic,Passage,Passage+1,Passage+2,Passage+3,Passage+4,Bell,Bell+1,Bell+2,Bell+1,Nest})
        {
            Vector3 stop=Point(w,node);
            for(int j=1;j<=256;j++)
            {
                var at=prev+(stop-prev)*(j/256f);
                Check(!p.Blocked(at) && p.Blocked(at-Vector3.up*.08f),"direct path to "+node+" at "+at.x+", "+at.z);
            }
            prev=stop;
        }
        Console.WriteLine("PASS Noirecime walk, seed "+w.Seed+" / "+w.Layout+", "+reached.Count+" connected walkable columns");
    }

    static void Landscape()
    {
        var shapes=new[]{SkyLayout.Realms,SkyLayout.Classic,SkyLayout.Rescue,SkyLayout.Wide};
        int[] seeds={1683533928,42,-72,int.MaxValue,int.MinValue,110,32001,2017,6487,13,170,676766};
        for(int j=0;j<seeds.Length;j++)
        {
            var w=new Valley(seed:seeds[j],layout:shapes[j%4]);
            Check(w.HasNoirecime && w.Noirecime.y==236,"site planned");
            var p=w.Noirecime;
            Check(w.UpperIsland(p.x,p.z,300)<0,"outside the sky story");
            Check(w.SkyBounds(p.x,p.z,out int island,out int lo,out int hi,out _) &&
                island==Valley.NoirecimeId && lo>=Valley.Layer && hi==p.y,"LOD");
            var pilot=new Explorer(w);
            var landing=w.Court(0,-69);
            Check(!pilot.Blocked(landing) && pilot.Blocked(landing-Vector3.up*.08f),"landing on foot");
            Check(!w.BlackrockCell(new Vector3Int(p.x,70,p.z)),"lower layer remains free");
            for(int i=0;i<=Nest;i++)
            {
                var point=Point(w,i);
                var tile=new Vector3Int((int)Math.Floor(point.x),p.y,(int)Math.Floor(point.z));
                Check(w.Get(tile)!=Block.Air && w.IsLocked(tile) && w.IsLocked(tile+Vector3Int.up),"locked "+i);
                Check(!pilot.Blocked(point) && !pilot.Blocked(point+Vector3.up*3),"clear objective "+i+", seed "+seeds[j]);
                Block b=w.Get(tile);w.Set(tile,Block.Air);Check(w.Get(tile)==b,"mining blocked");
                w.Set(tile+Vector3Int.up,Block.Brick);Check(w.Get(tile+Vector3Int.up)==Block.Air,"placement blocked");
            }
            if(j<4) Walk(w);
            if(j==0)
            {
                var legacy=new[]{new Change{index=Valley.Index(p.x,p.y,p.z),block=Block.Ruby}};
                var copy=new Valley(legacy,null,seeds[j],w.Layout,w.TownCells());
                Check(copy.HasNoirecime && copy.Noirecime!=p && copy.Get(p)==Block.Ruby && !copy.BlackrockCell(p),"old build kept");
                var again=new Valley(copy.Changes(),null,seeds[j],w.Layout,copy.TownCells());
                Check(copy.Noirecime==again.Noirecime,"alternate location durable");
            }
        }
        Check(!new Valley(settlements:false).HasNoirecime,"no solo site in simple LAN");
    }
    static void Route(Valley w,Progress s,string folder,string fileLabel)
    {
        var slot=new LocalSave(Path.Combine(folder,fileLabel+".json"));
        var hero=new Explorer(w){State=s};
        var q=s.noirecime;
        var home=s.feet;
        int checkpoints=0;
        float heading=s.yaw,pitch=s.pitch;
        bool riding=s.riding;
        int previous=s.breed,markX=s.markerX,markZ=s.markerZ,seals=s.caravanSeals;
        int jobs=s.escort.jobs,courageProgress=s.escort.wavesDone;
        var escortStage=s.escort.stage;
        float distance=s.escort.distance;
        string changes=JsonUtility.ToJson(w.Changes().OrderBy(a=>a.index).ToArray());
        var family=JsonUtility.ToJson(s.companions.Take(34).ToArray());
        var quest=JsonUtility.ToJson(s.heaven);
        void Reload()
        {
            checkpoints++;
            var step=q.step;
            var before=JsonUtility.ToJson(q);
            Check(slot.Write(s,w),"write "+step);
            s=slot.Load();
            Check(s!=null && s.version==55,"read back");
            hero.State=s;
            Adoptions.Synchronize(s,w);
            q=s.noirecime;
            Check(q.step==step && JsonUtility.ToJson(q)==before,"checkpoint "+step);
            Check(JsonUtility.ToJson(s.companions.Take(34).ToArray())==family,"original 34 companion slots");
            Check(JsonUtility.ToJson(s.heaven)==quest,"original sky milestones");
        }
        Check(!q.Adopted && !q.hasReturn && !q.Travel(w,hero,true),"no invented return");
        Check(!q.Adopt(w,s),"no early adoption");
        Check(q.Travel(w,hero,false) && w.InNoirecime(s.feet) && q.hasReturn,"travel");
        Check(q.Travel(w,hero,false) && (q.departure-home).sqrMagnitude<.0001f,"no overwritten return");
        Check(!q.Interact(w,s.feet),"remote interaction");
        s.feet=Point(w,Welcome);
        Check(q.Interact(w,s.feet) && q.step==NightStep.Orchard,"meet");
        Check(!q.Interact(w,s.feet) && !q.Adopt(w,s),"no duplicates");
        Reload();
        s.feet=Point(w,Fruit+1);
        Check(q.Interact(w,s.feet) && !q.Interact(w,s.feet),"pick once, any order");
        Check(q.Travel(w,hero,true) && (s.feet-home).sqrMagnitude<.0001f && s.riding==riding && s.breed==previous,"early return");
        Check(q.Travel(w,hero,false) && q.AppleCount==1,"revisit");
        s.feet=Point(w,Fruit);
        Check(q.Interact(w,s.feet),"second apple");
        Reload();
        s.feet=Point(w,Fruit+2);
        Check(q.Interact(w,s.feet) && q.step==NightStep.Snack,"third apple");
        s.feet=Point(w,Picnic);
        Check(q.Interact(w,s.feet) && q.step==NightStep.Arches,"share lunch");
        Check(!q.Cross(w,Point(w,Passage+1)) && !q.Cross(w,Point(w,Passage)+Vector3.up*12),"gate order and height");
        for(int j=0;j<GateCount;j++)
        {
            s.feet=Point(w,Passage+j)+Vector3.up*(s.riding?3:0);
            Check(q.Cross(w,s.feet) && !q.Cross(w,s.feet),"gate "+j);
            Reload();
        }
        Check(q.step==NightStep.Bells && !q.Interact(w,Point(w,Bell+2)),"wrong bell");
        foreach(int j in new[]{0,1,2,1})
        {
            s.feet=Point(w,Bell+j);
            Check(q.Interact(w,s.feet),"bell "+j);
            Reload();
        }
        Check(q.step==NightStep.Trust && !q.Adopt(w,s),"in-person adoption only");
        s.feet=Point(w,Nest);
        Check(q.Adopt(w,s) && !q.Adopt(w,s) && q.Adopted,"exactly once");
        s.breed=Dragon.Chapard;
        Check(s.Active.Adult && DragonBond.Favorite(s.breed)==Block.Apple && !Dragon.IsSeven(s.breed),"adult with independent slot");
        s.Active.name="Grelot";s.Active.flight=180;s.Active.bond=42;
        var nest=new Vector3Int(371,137,-512);
        w.Set(nest,Block.Roost);s.Active.roost=nest;
        Reload();
        Check(s.Active.roost==nest && s.Active.name=="Grelot" && s.Active.flight==180 && s.Active.bond==42,"kept name, nest and training");
        Check(s.escort.friendOfChapard && s.escort.Enemy!=Raider.Chapard &&
            s.escort.jobs==jobs && s.escort.stage==escortStage && s.escort.wavesDone==courageProgress && s.escort.distance==distance,"escort resumes");
        Check(q.Travel(w,hero,true) && (s.feet-home).sqrMagnitude<.0001f && s.yaw==heading && s.pitch==pitch && s.riding==riding,"return position");
        Check(!q.Travel(w,hero,true),"return consumed");
        Check(markX==s.markerX && markZ==s.markerZ && s.caravanSeals==seals,"private marker and seals");
        Reload();
        Check(changes==JsonUtility.ToJson(w.Changes().Where(c=>c.index!=Valley.Index(nest.x,nest.y,nest.z)).OrderBy(c=>c.index).ToArray()),"old edits");
        var restored=new Valley(s.changes,s.chests,s.worldSeed,s.heaven.layout,s.townCells,s.feet);
        s.heaven.ResumeIn(restored);
        Adoptions.Synchronize(s,restored);
        Check(restored.Noirecime==w.Noirecime && restored.Get(nest)==Block.Roost && s.Active.Adult && s.noirecime.Adopted,"full reload");
        for(int mask=0;mask<=7;mask++)
        {
            s.townsSeen=mask;
            int first=FindCapital(w,s,-1),second=FindCapital(w,s,first),third=FindCapital(w,s,second);
            Check((mask==7 || (mask&(1<<first))==0) && first!=second && first!=third && second!=third &&
                FindCapital(w,s,third)==first,"capital cycle "+mask);
        }
        for(int origin=0;origin<15;origin++) for(int wave=0;wave<3;wave++)
        {
            var ambush=new RoadEscort{friendOfChapard=true,line=origin,wavesDone=wave};
            Check(ambush.Enemy!=Raider.Chapard,"no hostile Chapard");
            ambush.shortTrip=true;
            Check(ambush.Enemy!=Raider.Chapard,"no roadside double");
        }
        Console.WriteLine("PASS Noirecime "+fileLabel+", "+checkpoints+" checkpoints, companion, nest, return, original roster and escort");
    }
    public static void Run(string source=null)
    {
        string temp=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temp);
        try
        {
            Landscape();
            foreach(bool adventure in new[]{false,true})
            {
                var w=new Valley(seed:1683533928,layout:SkyLayout.Realms);
                var s=new Progress{changes=Array.Empty<Change>(),worldSeed=w.Seed,townCells=w.TownCells(),
                    dragon=new Dragon(),heaven=new SkyQuest{layout=w.Layout},adventureMode=adventure,
                    feet=w.Spawn,escort=new RoadEscort(),pitch=13,yaw=105};
                s.heaven.ResumeIn(w);
                Adoptions.Synchronize(s,w);
                Route(w,s,temp,adventure?"Aventure":"Creatif");
            }
            if(source!=null)
            {
                byte[] original=File.ReadAllBytes(source);
                string copy=Path.Combine(temp,"Mondes-054","creatif-import.json");
                Directory.CreateDirectory(Path.GetDirectoryName(copy));
                File.WriteAllBytes(copy,original);
                Application.persistentDataPath=temp;
                var file=new Game().ReadNoirecimeFixture(Path.GetFileName(copy));
                Check(file.ReadPath==copy && file.PathName.EndsWith(Path.Combine("Mondes-055",Path.GetFileName(copy))),"real slot precedence");
                var s=file.Load();
                Check(s!=null && s.version==55 && s.noirecime==null && s.companions.Length==34,"actual 0.54");
                var w=new Valley(s.changes,s.chests,s.worldSeed,s.heaven.layout,s.townCells,s.feet);
                s.heaven.ResumeIn(w);Adoptions.Synchronize(s,w);
                Check(s.escort!=null && s.escort.committed && s.heaven.rescues==7 && s.breed==10,"active escort and Seven");
                Check(file.Write(s,w) && file.ReadPath!=copy,"new world copy");
                Route(w,s,temp,"import-054");
                Check(File.ReadAllBytes(copy).SequenceEqual(original) && File.ReadAllBytes(source).SequenceEqual(original),"source unchanged");
            }
            Console.WriteLine("PASS "+checks+" Noirecime checks");
        }
        finally {Directory.Delete(temp,true);}
    }
}
