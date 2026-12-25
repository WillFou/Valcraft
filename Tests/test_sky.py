"""Run on the actual terrain and save code, with Unity vector, JSON and noise substitutes."""
import re, subprocess, sys, tempfile
from pathlib import Path
tests=Path(__file__).resolve().parent
src=tests.parent/'Assets'/'Valcraft'
args=[str(src.parent/"Resources"/"Champions.json")]+[f if f in ("--rescue","--noirecime") else str(Path(f).resolve()) for f in sys.argv[1:]]
with tempfile.TemporaryDirectory() as folder:
    tmp=Path(folder)
    for f in [*src.glob('Valley*.cs'),*(src/(n+'.cs') for n in ('Workshop','LocalSave','RoadEscort','NoirecimeQuest','WorldAtlas','Waypoint','QuickSlots','Labyrinth','Winter')), tests/'GrandMonde/Test.cs']:
        (tmp/f.name).write_bytes(f.read_bytes())
    (tmp/'SevenTests.cs').write_bytes((tests/'SevenTests.cs').read_bytes())
    (tmp/'MarketTests.cs').write_bytes((tests/'MarketTests.cs').read_bytes())
    (tmp/'EscortTests.cs').write_bytes((tests/'EscortTests.cs').read_bytes())
    (tmp/'OrderTests.cs').write_bytes((tests/'OrderTests.cs').read_bytes())
    (tmp/'HonourTests.cs').write_bytes((tests/'HonourTests.cs').read_bytes())
    (tmp/'HabitatTests.cs').write_bytes((tests/'HabitatTests.cs').read_bytes())
    (tmp/'NoirecimeTests.cs').write_bytes((tests/'NoirecimeTests.cs').read_bytes())
    (tmp/'Ciel.cs').write_bytes((tests/'Ciel.cs').read_bytes())
    # Exercise the game's sidecar import and old-slot lookup against a throwaway folder.
    worlds=(src/'Game.Worlds.cs').read_text(encoding="utf-8-sig")
    slots=worlds[worlds.index('string DirectoryPath =>'):worlds.index('        void ContinueWorld()')]
    (tmp/'Game.Champions.cs').write_bytes((src/'Game.Champions.cs').read_bytes())
    # Use the runtime lines directly, with an isolated F9 copy as the player.
    talk=(src/'Game.Conversations.cs').read_text(encoding="utf-8-sig")
    tales=talk[talk.index('static readonly string[] stories'):talk.index('// Looking directly')]
    words=talk[talk.index('string LocalWords('):talk.index('void DrawConversation(')]
    (tmp/'TownTales.cs').write_text("""using System; using Valcraft;
sealed class TownTales
{
    Progress State;
    TownTales player => this;
    int topic;
    Dragon Drake => State.Active;
    string PetName=>Drake.name;
    Valley.TownDay townDay;
    """+tales+words+"""
    public void Read(Progress copy,Valley terrain)
    {
        State=copy;
        State.elapsed=96;
        State.breed=0;
        Drake.name="Mistral";
        int count=0;
        var places=new System.Collections.Generic.HashSet<string>();
        foreach(var t in terrain.Towns)
        {
            townDay=new Valley.TownDay(terrain,t.id);
            foreach(var c in townDay.people)
            {
                if(c.Pet || c.role==Occupation.Trader) continue;
                for(topic=0;topic<3;topic++)
                {
                    var line=LocalWords(c);
                    if(string.IsNullOrEmpty(line) || line.Length>160) throw new Exception("Dialogue "+c.job);
                    if(topic==1) places.Add(line);
                    if(topic==2 && !line.Contains(Drake.name)) throw new Exception("Renamed dragon "+t.Name);
                    count++;
                }
            }
        }
        if(places.Count!=15) throw new Exception("Regional lines");
        topic=2;
        Drake.found=false;
        if(!LocalWords(townDay.people[1]).Contains("ombre")) throw new Exception("No dragon");
        Drake.found=true;
        Drake.age=0;
        if(!LocalWords(townDay.people[1]).Contains("œuf")) throw new Exception("Egg");
        Drake.age=Dragon.HatchTime;
        Drake.meals=0;
        if(!LocalWords(townDay.people[1]).Contains("petites ailes")) throw new Exception("Baby");
        State.heaven.extraRescues=true;
        State.heaven.restored=127;
        State.heaven.rescues=6;
        if(LocalWords(townDay.people[1]).Contains("sept petits")) throw new Exception("Six rescues");
        State.heaven.rescues=7;
        if(!LocalWords(townDay.people[1]).Contains("sept petits")) throw new Exception("Seven adoptions");
        Console.WriteLine("PASS "+count+" dialogue responses, 15 settlements, named dragon, egg, hatchling, 6 and 7 rescues");
    }
}
""")
    (tmp/'Slots.cs').write_text("""using System; using System.IO; using System.Collections.Generic; using UnityEngine;
namespace Valcraft {
 static class Application {public static string dataPath, persistentDataPath;}
 public sealed partial class Game {
   bool testing;
""" +slots+"""
   public LocalSave ReadNoirecimeFixture(string name)=>SlotFile(Path.Combine(DirectoryPath,name));
   public class TextAsset {
     public string text;
     public static bool operator !(TextAsset t) => t==null;
   }
   static class Resources {
     public static string root;
     public static TextAsset Load<T>(string name) => new TextAsset{text=File.ReadAllText(Path.Combine(root,name+".json"))};
   }
   LocalSave save;
   Progress playing;
   Valley land;
   bool dirty;
   string worldError;
   bool tour;
   void BeginHavenVisit(int breed,bool demo){tour=demo && breed==14;}
   void Notify(string message){}
   void Play(){}
   void SaveNow()
   {
     if(dirty) dirty=!save.Write(playing,land);
   }
   bool SwitchWorld(LocalSave slot,Progress s,bool adventure,Valley terrain)
   {
     save=slot; playing=s; land=terrain;
     Ciel.Check(!adventure && !s.adventureMode && s.championHome && terrain.Layout==SkyLayout.Realms,"Champion button");
     s.heaven.Normalize();
     terrain.AddCaches();
     terrain.AddExpeditions();
     terrain.AddNatureHabitats();
     Ciel.Check(terrain.Get(s.dragon.roost)==Block.Roost,"First nest after terrain initialization");
     for(int i=0;i<13;i++) Ciel.Check(terrain.Get(s.companions[i].roost)==Block.Roost,"Other nests after terrain initialization");
     return true;
   }
   public void TryChampionButton(string resource)
   {
     var temp=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
     try {
       Application.persistentDataPath=temp;
       Resources.root=Path.GetDirectoryName(resource);
       byte[] copy=File.ReadAllBytes(resource);
       StartChampions();
       Ciel.Check(worldError==null && !dirty && save!=null && save.Exists,"Create the first copy "+worldError);
       var before=save;
       var v=before.Load();
       Ciel.Check(v.heaven.Realms && !v.heaven.opened && v.dragon.Trained && v.companions[12].Trained,"Open created slot");
       playing.heaven.opened=true;
       dirty=true; SaveNow();
       string body=File.ReadAllText(before.PathName);
       string second=before.PathName.Substring(0,before.PathName.Length-6)+"2.json";
       File.WriteAllText(second+".bak","reserved");
       StartChampions();
       Ciel.Check(worldError==null && !dirty && save.PathName!=before.PathName && save.PathName!=second && !save.Load().heaven.opened,"Create another copy");
       Ciel.Check(before.Load().heaven.opened && File.ReadAllText(before.PathName)==body && File.ReadAllText(second+".bak")=="reserved","No overwritten saves or backups");
       var normal=save;
       StartChampions(cities:true);
       var towns=save.Load();
       var world49=new Valley(towns.changes,towns.chests,towns.worldSeed,towns.heaven.layout,towns.townCells);
       Ciel.Check(worldError==null && !dirty && towns.townTour && !towns.riding && !new Explorer(world49).Blocked(towns.feet) &&
         !normal.Load().townTour && world49.TownAt((int)towns.feet.x,(int)towns.feet.z)==0,"F9 by the market");
       new TownTales().Read(towns,world49);
       EscortTests.Run(towns,world49,DirectoryPath,temp,SlotFile);
       StartChampions(habitats:true);
       Ciel.Check(worldError==null && tour && !dirty && save.PathName!=normal.PathName,"Standalone habitat tour");
       var gardens=save.Load();
       var display=new Valley(gardens.changes,gardens.chests,gardens.worldSeed,gardens.heaven.layout);
       Ciel.Check(!gardens.riding && !new Explorer(display).Blocked(gardens.feet) &&
         !normal.Load().heaven.opened && gardens.companions[26].Adult,"Habitat landing and separate campaign");
       for(int id=0;id<7;id++)
       {
           var d=gardens.companions[13+id];
           Ciel.Check(d.Adult && DragonHabitat.Survey(display,d.roost,(HavenType)id).Complete((HavenType)id),"All demo habitats ready");
       }
       Console.WriteLine("PASS 7 furnished habitats in a new slot");

       StartChampions(true);
       Ciel.Check(worldError==null && !dirty && save.PathName!=normal.PathName && !normal.Load().heaven.opened,
           "Separate demo and regular slots");
       var demo=save.Load();
       var w=new Valley(demo.changes,demo.chests,demo.worldSeed,demo.heaven.layout);
       demo.heaven.ResumeIn(w);
       Adoptions.Synchronize(demo,w);
       var q=demo.heaven;
       Ciel.Check(q.Rescue && q.Realms && !q.Mission && q.Pilot==10 && demo.riding && demo.breed==10 &&
           q.rescues==6 && !Adoptions.Unlocked(demo) && !new Explorer(w).Blocked(demo.feet) &&
           demo.companions[32].Hatched && !demo.companions[33].found,"Preview position before adoption");
       Ciel.Check(q.RescueBaby(w,demo.breed,demo.riding,demo.Active.Adult,demo.feet),"One press for Violette");
       Adoptions.Synchronize(demo,w);
       Ciel.Check(Adoptions.Unlocked(demo) && demo.companions[33].Hatched && w.OriginsVisible,"Preview victory");
       Ciel.Check(System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(resource),copy),"Template intact");
       for (int scene=0;scene<SkyStory.PreviewCount;scene++)
       {
           StartChampions(false,scene);
           var entry=save.Load();
           var land2=new Valley(entry.changes,entry.chests,entry.worldSeed,entry.heaven.layout);
           entry.heaven.ResumeIn(land2);
           Ciel.Check(entry.riding && entry.Active.Adult && entry.heaven.Pilot==entry.breed &&
              (scene>=7 || entry.heaven.Mission && entry.heaven.Leg==scene) &&
              !new Explorer(land2).Blocked(entry.feet),"Independent editor preview "+scene);
       }
       int[] entries={23,6,8,7,7,9,23,0,1};
       for(int scene=0;scene<entries.Length;scene++)
       {
           if (entries[scene]==0) continue;
           StartChampions(false,scene,entries[scene]);
           var entry=save.Load();
           var land2=new Valley(entry.changes,entry.chests,entry.worldSeed,entry.heaven.layout);
           entry.heaven.ResumeIn(land2);
           Ciel.Check(entry.riding && entry.Active.Adult && entry.heaven.Pilot==entry.breed &&
              (scene==8 ? entry.heaven.RainbowFlight : entry.heaven.Mission && entry.heaven.story.step==entries[scene]) &&
              !new Explorer(land2).Blocked(entry.feet),"Independent editor scene "+scene);
       }
       Console.WriteLine("PASS "+SkyStory.PreviewCount+" chapter starts, 8 set pieces and separate seventh adoption");
       Console.WriteLine("PASS 14-champion button, independent slots, preserved backups and 14 nests");
     } finally {if (Directory.Exists(temp)) Directory.Delete(temp,true);}
   }
   public void TryImport(string path)
   {
     var temp=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
     try {
       Application.dataPath=Path.Combine(temp,"Assets");
       Application.persistentDataPath=Path.Combine(temp,"LocalLow");
       Directory.CreateDirectory(Application.dataPath);
       ImportVoyage();
       Ciel.Check(!Directory.Exists(DirectoryPath),"No sidecar means no preset");
       string name="creatif-val-grandes-traversees.json";
       string target=Path.Combine(DirectoryPath,name);
       string existing=Path.Combine(OldDirectory,"creatif-original.json");
       Directory.CreateDirectory(OldDirectory);
       File.Copy(path,existing);
       File.Copy(path,Path.Combine(temp,name));
       var fallback=SlotFile(Path.Combine(DirectoryPath,"creatif-original.json"));
       Ciel.Check(fallback.ReadPath==existing && fallback.PathName!=existing,"Old save remains read-only");
       string last=Path.Combine(Application.persistentDataPath,"Mondes-052",name);
       Directory.CreateDirectory(Path.GetDirectoryName(last));
       File.WriteAllText(last,"recent");
       ImportVoyage();
       Ciel.Check(!File.Exists(target) && SlotFile(target).ReadPath==last && File.ReadAllText(last)=="recent",
           "Never hide a more recent slot with an old sidecar");
       File.Delete(last);
       ImportVoyage();
       Ciel.Check(File.ReadAllText(target)==File.ReadAllText(path),"Import saved as supplied");
       File.WriteAllText(target,"newer");
       ImportVoyage();
       Ciel.Check(File.ReadAllText(target)=="newer","Never overwrite subsequent progress");
       Ciel.Check(File.ReadAllText(existing)==File.ReadAllText(path),"Old save untouched");
       File.Move(target,target+".bak");
       ImportVoyage();
       Ciel.Check(!File.Exists(target),"Leave backup slot untouched");
     } finally {Directory.Delete(temp,true);}
   }
 }
}
""")
    original=(tmp/'Test.cs').read_text().split('internal static class Test')[0]
    extra="""
        public int[] townCells; public bool townTour; public int townsSeen,townTrades,townPlans;
        public int caravanSeals,honour; public RoadEscort escort; public NoirecimeQuest noirecime;
        public int order,lettersDone,objectsDone,petsDone; public bool orderPacked;
        public Dragon dragon;
        public Dragon[] companions;
        public int breed;
        public string worldName;
        public bool championHome,riding,followDragon,flying,balloon; public float elapsed,yaw,pitch; public SkyQuest heaven;
        public SourceTrail route;
        public Dragon Active => breed==0?dragon:companions[breed-1];
    """
    (tmp/'Test.cs').write_text(original.replace('public Tool equipped;',extra+'public Tool equipped;'))
    dragon=(src/'Game.Dragon.cs').read_text().split("public sealed partial class Game")[0]+'}'
    (tmp/'Dragon.cs').write_text(dragon)
    for name in ['DragonBond','DragonHabitat','BuildingPlans','BuildingPlans.Habitats','HabitatExhibit','TownMarket','TownHonours','TownOrders','SourceTrail','SkyQuest','Adoptions']+[p.stem for p in src.glob('SkyStory*.cs')]:
        f=src/(name+'.cs')
        if f.exists(): (tmp/f.name).write_bytes(f.read_bytes())
    math=(tests/'Relief/Compatibility.cs').read_text(encoding="utf-8-sig")
    math=re.sub(r'    static class Workshop.*?\n','',math)
    math=math.replace('public readonly struct Vector3','public struct Vector3').replace('public readonly int x,y,z;', 'public int x,y,z;').replace('public readonly float x,y,z;','public float x,y,z;')
    # Use the actual movement and collision methods at cruise height.
    math=math.replace('public static readonly Vector3 one=', 'public static readonly Vector3 up=new(0,1,0),one=')
    math=math.replace('sealed class NoMachines {','sealed class NoMachines { public bool Blocks(UnityEngine.Vector3Int p)=>false;')
    math=math.replace('static class Explorer {', 'public partial class Explorer {')
    math=math.replace('sealed class NoMachines','internal sealed class NoMachines').replace('NoMachines Devices =>','internal NoMachines Devices =>')
    math=math.replace('public float sqrMagnitude','public static float Dot(Vector3 a,Vector3 b)=>a.x*b.x+a.y*b.y+a.z*b.z; public float sqrMagnitude')
    explorer=(src/'Explorer.cs').read_text(encoding="utf-8-sig")
    parts=[re.search(pattern,explorer,re.S)[0] for pattern in
           (r'public const float Eye=.*?;',r'public bool Blocked\(.*?\n        \}',r'bool Move\(.*?\n        \}')]
    (tmp/'Pilot.cs').write_text("""using UnityEngine; using static UnityEngine.Mathf;
namespace Valcraft {
  public partial class Explorer {
    Valley world;
    float fall=0;
    internal Progress State=new(); public Workshop Workshop=>new Workshop(State,false); public void CheckSelection(){}
    public Explorer(Valley valley){world=valley;}
    public bool Glide(Vector3 delta)=>Move(delta);
""" + '\n'.join(parts)+'}}')
    math=math.replace('public static Vector3Int operator -(Vector3Int a,Vector3Int b)', 'public static Vector3Int operator -(Vector3Int a)=>new(-a.x,-a.y,-a.z); public static Vector3Int operator -(Vector3Int a,Vector3Int b)')
    (tmp/'Math.cs').write_text(math)
    (tmp/'Checks.csproj').write_text('''<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup>
      <TargetFramework>net8.0</TargetFramework><OutputType>Exe</OutputType><LangVersion>9</LangVersion>
      <NuGetAudit>false</NuGetAudit><NoWarn>CS0649</NoWarn></PropertyGroup></Project>''')
    subprocess.run(['dotnet','run','--configuration','Release','--',*args],cwd=tmp,check=True)
