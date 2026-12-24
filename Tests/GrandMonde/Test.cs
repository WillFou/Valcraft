using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Valcraft;
using UnityEngine;
using static Valcraft.Valley;

namespace UnityEngine
{
    static class Debug { public static void LogWarning(object e) => Console.Error.WriteLine(e); }
    static class JsonUtility
    {
        internal static readonly JsonSerializerOptions Opt=new(){IncludeFields=true,IgnoreReadOnlyProperties=true};
        public static T FromJson<T>(string text) => JsonSerializer.Deserialize<T>(text,Opt);
        public static string ToJson<T>(T obj) => JsonSerializer.Serialize(obj,Opt);
    }
}
namespace Valcraft
{
    static class Palette { public static string[] Names=Enum.GetNames(typeof(Block)); }
    public sealed class Progress
    {
        public int version=GenerationVersion,worldSeed,selection,tools,markerX,markerZ,markerOrigin;
        public Change[] changes;
        public Chest[] chests;
        public int[] explored,stock,hotbar;
        public bool adventureMode,marked;
        public Tool equipped;
        public Vector3 feet;
        [JsonIgnore] public WorldAtlas atlas;
    }
}

internal static class Test
{
    static int checks;
    static void Check(bool success,string label)
    {
        if (!success) throw new Exception(label);
        checks++;
    }

    static void Import(string path,string destination)
    {
        string original=File.ReadAllText(path);
        var originalState=JsonUtility.FromJson<Progress>(original);
        Check(originalState.version==36,"input version");
        var f=new LocalSave(Path.Combine(destination,Path.GetFileName(path)),path);
        Check(!File.Exists(f.PathName),"refusing to overwrite an existing migration");
        var state=f.Load();
        Check(state.version==GenerationVersion && state.worldSeed==originalState.worldSeed,"save version and seed");
        QuickSlots.Initialize(state,new Workshop(state,state.adventureMode));
        int count=0;
        for (int i=0;i<originalState.changes.Length;i++)
        {
            var c=originalState.changes[i];
            int old=(int)c.index;
            Check(Decode(state.changes[i].index,out var p),"decode 37");
            Check(old==((p.x+928)*2048+p.z+928)*160+p.y && state.changes[i].style==c.style &&
                state.changes[i].block==c.block,"exact 36 voxel, type and style");
        }
        for (int j=0;j<originalState.explored.Length;j++)
        for (int k=0;k<32;k++)
        {
            int id=j*32+k, sx=id/128, sz=id%128;
            bool expected=(originalState.explored[j]&(1<<k))!=0;
            Check(state.atlas.Seen(sx+(OldMin-MinCoord)/16,sz+(OldMin-MinCoord)/16)==expected,"uncovered sector");
            if (expected) count++;
        }
        Check(state.atlas.Count==count,"chart has no ghost sectors");
        // Preserve all unmodified JSON nodes (including the full save graph outside these doubles).
        var doc=JsonNode.Parse(original);
        doc["version"]=state.version;
        doc["changes"]=JsonSerializer.SerializeToNode(state.changes,JsonUtility.Opt);
        doc["explored"]=JsonSerializer.SerializeToNode(state.explored);
        doc["hotbar"]=JsonSerializer.SerializeToNode(state.hotbar);
        Directory.CreateDirectory(destination);
        File.WriteAllText(f.PathName,doc.ToJsonString());
        var copy=f.Load();
        Check(copy.atlas.Count==count && copy.hotbar.SequenceEqual(state.hotbar) &&
            copy.changes.SequenceEqual(state.changes) && copy.chests.Length==state.chests.Length,"reload");
        Check(File.ReadAllText(path)==original,"original unchanged");
        var terrain=new Valley(copy.changes,copy.chests,copy.worldSeed);
        foreach (var e in copy.changes)
            Check(Decode(e.index,out var p) && terrain.Get(p)==e.block && terrain.Style(p)==e.style,"edit applied after worldgen");
        foreach(var c in copy.chests.Where(c=>!terrain.KnownChest(c.position)))
        {
            var p=c.position;
            Console.WriteLine($"Terrain differs at {p.x} {p.y} {p.z}, ground {terrain.Relief(p.x,p.z)}, block {terrain.Get(p)}, natural {terrain.Natural(p)}");
            for(int y=1;y<Height;y++) if(terrain.Get(p.x,y,p.z)==Block.Chest) Console.WriteLine("Simulated chest height: "+y);
        }
        int found=copy.chests.Count(c=>terrain.KnownChest(c.position));
        Check(found==copy.chests.Length,"every stored chest resolved");
        var roundDir=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
        Valley second;
        try
        {
            var round=new LocalSave(Path.Combine(roundDir,"replay.json"));
            Check(round.Write(copy,terrain),"game save after import");
            var replay=round.Load();
            Check(replay.hotbar.SequenceEqual(state.hotbar) && replay.explored.SequenceEqual(state.explored),"round trip atlas/bar");
            second=new Valley(replay.changes,replay.chests,replay.worldSeed);
            foreach (var e in state.changes) Check(Decode(e.index,out var p) && second.Get(p)==e.block && second.Style(p)==e.style,"round trip edits");
        }
        finally { if (Directory.Exists(roundDir)) Directory.Delete(roundDir,true); }
        foreach (var c in copy.chests)
        {
            Check(second.Get(c.position)==Block.Chest && second.KnownChest(c.position) &&
                second.ChestAt(c.position).stock.SequenceEqual(c.stock),"chest stock after second load");
            if (c.Empty && second.CanRemove(c.position))
            {
                second.Set(c.position,Block.Air);
                var third=new Valley(second.Changes(),second.Chests,terrain.Seed);
                Check(third.Get(c.position)!=Block.Chest && !third.KnownChest(c.position),"empty chest mined");
                if (c.position.x==-28 && c.position.z==507)
                    Check(third.Get(c.position+Vector3Int.down)!=Block.Chest,"no duplicate below");
            }
        }
        Console.WriteLine($"PASS {Path.GetFileName(path)} {count} sectors, {state.changes.Length} imported edits, {copy.changes.Length} after simulated round trip, {copy.chests.Length} chests, {found} resolved in simulated terrain");
    }

    static void Travel()
    {
        var world=new Valley(seed:1683533928);
        var pilot=new Explorer(world);
        foreach (int heading in new[]{0,1,2,3})
        {
            pilot.State.feet=new Vector3(heading==1?1119:heading==3?-927:208,133,heading==0?1119:heading==2?-927:208);
            var delta=new Vector3(heading==1?.2f:heading==3?-.2f:0,0,heading==0?.2f:heading==2?-.2f:0);
            for (int i=0;i<320;i++) Check(pilot.Glide(delta),"old boundary crossing");
            var p=pilot.State.feet;
            Check(!OriginalLand((int)p.x,(int)p.z),"flight extends 64m beyond previous edge");
        }
        pilot.State.feet=new Vector3(Limit-1,143,MinCoord+1);
        for (int n=0;n<8;n++) pilot.Glide(new Vector3(.2f,0,-.2f));
        Check(!pilot.Blocked(pilot.State.feet) && pilot.State.feet.x<Limit && pilot.State.feet.z>MinCoord,"outer corner collision");
        var positions=new[]{MinCoord,MinCoord+1,-30000,-16001,-15984,-929,-928,-1,0,1,1119,1120,16480,31000,Limit-1};
        var expected=new Dictionary<long,Vector3Int>();
        foreach (int x in positions)
        foreach (int z in positions)
        {
            Check(Inside(x,0,z),"world bounds");
            foreach (int y in new[]{1,17,26,125,159,160,161,255,256,318,319})
            {
                var cell=new Vector3Int(x,y,z);
                long index=Index(x,y,z);
                expected.Add(index,cell);
                Check(Decode(index,out var p) && cell==p,"wide key");
            }
            var loc=new Vector3Int(x,155,z);
            Check(world.Get(loc)==Block.Air && world.Get(x,0,z)!=Block.Air,"generated solid column");
            world.Set(loc,Block.Stairs,3);
        }
        Check(!Inside(MinCoord-1,5,0) && !Inside(0,5,Limit),"outer limit");
        Check(!Decode(-1,out _) && !Decode(65535,out _) && !Decode(1L<<40,out _),"bad indices");
        var keyPos=new Vector3Int(-32600,151,32000);
        world.Set(keyPos,Block.Chest);
        world.ChestAt(keyPos).stock[(int)Block.Diamond]=7;
        for (int i=0;i<CacheLimit+25;i++) world.Get(MinCoord+16*i,0,1734);
        Check(world.Cached==CacheLimit,"bounded cache");
        Check(world.Get(keyPos)==Block.Chest,"evicted changes");
        string dir=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
        try
        {
            var file=new LocalSave(Path.Combine(dir,"a.json"));
            var state=new Progress{atlas=new WorldAtlas(),hotbar=new[]{0,1,2,-1,0,0,0,3,7,-4}};
            state.atlas.Merge(0,1);
            state.atlas.Merge(WorldAtlas.WordCount-1,int.MinValue);
            Check(file.Write(state,world),"write");
            Check(file.Write(state,world) && File.Exists(file.PathName+".bak"),"atomic replacement");
            var data=file.Load();
            Check(data.atlas.Count==2 && data.atlas.Seen(0,0) && data.atlas.Seen(Across-1,Across-1) &&
                data.hotbar.SequenceEqual(state.hotbar),"opposite corners and mixed shortcuts");
            var replay=new Valley(data.changes,data.chests,data.worldSeed);
            foreach (int x in positions)
            foreach (int z in positions)
            {
                var cell=new Vector3Int(x,155,z);
                Check(replay.Get(cell)==Block.Stairs && replay.Style(cell)==3,"facing after reload");
            }
            Check(replay.ChestAt(keyPos).stock[(int)Block.Diamond]==7,"remote stock");
            var previous=Path.Combine(dir,"old.json");
            var newer=Path.Combine(dir,"next","new.json");
            var old=new Progress{version=36,worldSeed=1,changes=new[]{new Change{index=5,block=Block.Ruby}},explored=new int[512]};
            File.WriteAllText(previous,JsonUtility.ToJson(old));
            byte[] baseline=File.ReadAllBytes(previous);
            var upgraded=new LocalSave(newer,previous);
            var migrated=upgraded.Load();
            Check(migrated.version==GenerationVersion && !File.Exists(newer),"lazy import");
            var target=new Valley(migrated.changes,null,1);
            Check(target.Get(-928,5,-928)==Block.Ruby && upgraded.Write(migrated,target),"migration to a sibling file");
            Check(File.ReadAllBytes(previous).SequenceEqual(baseline) && upgraded.Load().version==GenerationVersion,"old file intact");
            old.changes[0].index=-1;
            File.WriteAllText(previous,JsonUtility.ToJson(old));
            bool refused=false;
            try { SaveUpgrade.ReadWorld(old); } catch (InvalidDataException) { refused=true; }
            Check(refused,"refuse corrupt records");
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir,true); }

        var marker=new Progress{markerX=209,markerZ=1120,marked=true,feet=new Vector3(215,133,1120.5f)};
        Check(!Waypoint.Arrived(marker,false,default) && marker.marked,"outside marker");
        marker.feet=new Vector3(214.5f,133,1120.5f);
        Check(Waypoint.Arrived(marker,false,default) && !marker.marked,"arrival at 5m by air");
        Check(!Waypoint.Arrived(marker,false,default),"no retrigger");
        marker.marked=true; marker.markerOrigin=1;
        Check(!Waypoint.Arrived(marker,false,default),"beacon of present sender");
        Check(Waypoint.Arrived(marker,true,marker.feet),"companion arrival");
        Console.WriteLine($"PASS {expected.Count} unique keys, cache capped at {CacheLimit}, saves and arrival");
    }

    static void Sites()
    {
        var world=new Valley(seed:1683533928);
        var found=new HashSet<Place>();
        bool grove=false,ocean=false;
        for (int x=-31000;x<31000;x+=64)
        for (int z=2100;z<7200;z+=64)
        {
            grove|=world.MoonGrove(x,z);
            ocean|=world.Relief(x,z,out var type)<Sea-1 && type==Landscape.Sea;
            if (!world.FindOutpost(x,z,64,out var site) || !found.Add(site.kind)) continue;
            Console.WriteLine($"PASS test seed site {site.kind} ({site.x},{site.y},{site.z})");
            Check(world.Relief(site.x,site.z)==site.y,"site on ground");
            var chest=new Vector3Int(site.x,site.y+(site.kind==Place.Shrine?2:1),
                site.z+(site.kind==Place.Village?-6:site.kind==Place.Dungeon?13:0));
            Check(world.Get(chest)==Block.Chest && !world.ChestAt(chest).Empty,"reachable loot");
            if (site.kind==Place.Dungeon)
            {
                var queue=new Queue<(int x,int z)>();
                var seen=new HashSet<(int x,int z)>();
                queue.Enqueue((0,-11));
                while (queue.Count>0)
                {
                    var (a,b)=queue.Dequeue();
                    if (Math.Abs(a)>10 || b< -11 || b>14 || !seen.Add((a,b))) continue;
                    if (world.Get(site.x+a,site.y+1,site.z+b)!=Block.Air ||
                        world.Get(site.x+a,site.y+2,site.z+b)!=Block.Air) continue;
                    queue.Enqueue((a+1,b)); queue.Enqueue((a-1,b)); queue.Enqueue((a,b+1)); queue.Enqueue((a,b-1));
                }
                Check(seen.Contains((0,13)),"walkable route to vault");
            }
            Array.Clear(world.ChestAt(chest).stock);
            var reloaded=new Valley(world.Changes(),world.Chests,world.Seed);
            Check(reloaded.ChestAt(chest).Empty,"no respawn");
            reloaded.Set(chest,Block.Air);
            var later=new Valley(reloaded.Changes(),reloaded.Chests,world.Seed);
            if (site.kind==Place.Village)
                Check(later.Get(chest)==Block.Chest && later.ChestAt(chest).Empty,"Protected village chest stays empty");
            else Check(later.Get(chest)==Block.Air,"removal");
            if (found.Count==4 && grove && ocean) break;
        }
        Check(found.Count==4 && grove && ocean,"four places, moon grove and ocean");
    }

    // A real 0.37 file can be read explicitly. Never save back to the supplied path.
    static void Check37(string path)
    {
        byte[] source=File.ReadAllBytes(path);
        string dir=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            string target=Path.Combine(dir,"copy.json");
            File.WriteAllBytes(target,source);
            var file=new LocalSave(target);
            var data=file.Load();
            Check(data!=null && data.version==GenerationVersion && data.worldSeed!=0,"read existing 0.37 file");
            var edits=data.changes.ToArray();
            int[] hotbar=data.hotbar.ToArray(), atlas=data.atlas.Pack();
            var stock=data.chests.ToDictionary(c=>c.position,c=>c.stock.ToArray());
            var map=new Valley(data.changes,data.chests,data.worldSeed);
            foreach (var e in edits)
                Check(Decode(e.index,out var p) && map.Get(p)==e.block && map.Style(p)==e.style,"loaded voxel and orientation");
            Check(file.Write(data,map) && File.ReadAllBytes(target+".bak").SequenceEqual(source),"atomic backup");
            var replay=file.Load();
            Check(replay.version==GenerationVersion && replay.worldSeed==data.worldSeed && replay.atlas.Pack().SequenceEqual(atlas)
                && replay.hotbar.SequenceEqual(hotbar) && replay.feet.Equals(data.feet),"seed, position, exploration and bar");
            var restored=new Valley(replay.changes,replay.chests,replay.worldSeed);
            foreach(var e in edits)
                Check(Decode(e.index,out var p) && restored.Get(p)==e.block && restored.Style(p)==e.style,"restored edit");
            foreach(var item in stock)
                Check(restored.KnownChest(item.Key) && restored.ChestAt(item.Key).stock.SequenceEqual(item.Value),"chest stock");
            Check(File.ReadAllBytes(path).SequenceEqual(source),"original unchanged");
            Console.WriteLine($"PASS direct 0.37 {Path.GetExtension(path)}, {edits.Length} edits preserved, {stock.Count} chests, {data.atlas.Count} explored sectors, {replay.changes.Length} after simulated round trip");
        }
        finally { Directory.Delete(dir,true); }
    }

    public static void Main(string[] args)
    {
        if (args.Length==1) Check37(args[0]);
        else if (args.Length>0)
        {
            if (args.Length!=2) throw new ArgumentException("Expected 0.36 file and empty output folder");
            Import(args[0],args[1]);
        }
        else { Travel(); Sites(); }
        Console.WriteLine($"PASS {checks} checks");
    }
}
