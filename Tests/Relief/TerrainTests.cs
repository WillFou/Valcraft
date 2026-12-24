using System;
using System.Collections.Generic;
using System.Net;
using System.Threading;
using Valcraft;
using UnityEngine;

internal static class TerrainTests
{
    static int checks;
    static void Check(bool ok,string name)
    {
        if (!ok) throw new InvalidOperationException(name);
        checks++;
    }

    static void CheckTrail(Valley land,int id)
    {
        var town=land.Havens[id];
        var dirs=new[]{Vector3Int.forward,Vector3Int.left,Vector3Int.back,Vector3Int.right};
        for (int pass=0;pass<2;pass++)
        {
            if (pass==1) land.OpenPassages(id);
            var positions=new HashSet<Vector3Int>();
            var queue=new Queue<Vector3Int>();
            queue.Enqueue(town.Door);
            while (queue.Count>0)
            {
                var cell=queue.Dequeue();
                var d=cell-town.temple;
                if (d.x< -10 || d.x>15 || d.z< -11 || d.z>15 || land.Get(cell)!=Block.Air ||
                    land.Get(cell+Vector3Int.up)!=Block.Air || land.Get(cell+Vector3Int.down)==Block.Air ||
                    !positions.Add(cell)) continue;
                foreach (var dir in dirs) queue.Enqueue(cell+dir);
            }
            for (int i=0;i<Labyrinth.Count;i++)
                Check(positions.Contains(town.temple+new Vector3Int(Labyrinth.X(i)+1,1,Labyrinth.Z(i))),"room "+i);
            Check(positions.Contains(town.Vault+Vector3Int.back)==(pass==1),"vault");
            Check(positions.Contains(town.Stash+Vector3Int.left)==(pass==1),"stash");
        }
    }

    static void CheckPoints(Valley land)
    {
        int seed=land.Seed;
        var start=land.StartCell;
        Check(land.Get(start.x+8,26,start.y)==Block.Cedar,"initial tree");
        Check(land.Get(land.MineEntrance)==Block.Air && land.Get(land.MineEntrance+Vector3Int.down)==Block.Pavers,
            "mine entrance");
        for (int j=0;j<4;j++) Check(land.Get(land.MineEntrance+new Vector3Int(6,0,10+j*2))==
            (Block)((int)Block.Ruby+j),"mine ores");
        Check(land.Get(land.NestSite+Vector3Int.down)==Block.Meadow,"nest");
        for (int i=1;i<=3;i++)
            Check(land.Get(land.Shrines[i]+Vector3Int.down)==Block.Parquet &&
                land.Get(land.Shrines[i])==Block.Air,"shrine");
        for (int i=0;i<5;i++)
        {
            var p=land.Landing(i);
            Check(land.Region(p.x,p.y)==i && !land.Wet(p.x,p.y) &&
                land.Get(p.x,land.Relief(p.x,p.y),p.y)==(i==2?Block.Snow:Block.Meadow),"landing "+i);
        }
        Check(land.Get(land.Pier+Vector3Int.down)==Block.Planks &&
            land.Navigable((Vector3)(land.Pier+Vector3Int.right*4)),"pier");
        foreach (var p in land.Wrecks)
        {
            Check(land.ChestAt(p)?.stock[(int)Block.Diamond]==1 && land.Wet(p.x,p.z),"wreck treasure");
            for (int y=10;y<=19;y++) Check(land.Get(p.x,y,p.z)==Block.Air,"dive path");
        }
        for (int i=0;i<land.Vistas.Length;i+=3)
        {
            var f=land.Vistas[i]; var a=land.Vistas[i+1]; var c=land.Vistas[i+2];
            Check(land.Relief(f.x,f.z)==f.y && land.Wet(f.x,f.z-4),"waterfall "+i);
            Check(land.Get(a)==Block.Sandstone && land.Get(a+Vector3Int.down*6)==Block.Air,"arch "+i);
            Check(land.Get(c)==Block.Moss && land.Get(c+Vector3Int.up*12)==Block.Air &&
                land.Get(c+Vector3Int.up*20)!=Block.Air,"cavern "+i);
        }
        var ice=land.Centers[2];
        Check(land.Get(ice.x,Winter.Floor,ice.y)==Block.Polar,"winter lake");
        for (int dz=-24;dz<32;dz++)
            Check(land.Get(ice.x,Winter.Floor,ice.y+dz)!=Block.Air &&
                land.Get(ice.x,Winter.Floor+1,ice.y+dz)==Block.Air &&
                land.Get(ice.x,Winter.Floor+2,ice.y+dz)==Block.Air,"winter vault path");
        foreach (var t in land.Havens)
            Check(land.Get(t.Vault)==Block.Chest && land.Get(t.Stash)==Block.Chest && land.IsLocked(t.Vault),"temple chests");
        var copy=new Valley(seed:seed);
        for (int i=0;i<80;i++)
        {
            int x=Valley.MinCoord+Valley.Hash(seed,i)%Valley.Size;
            int z=Valley.MinCoord+Valley.Hash(i,seed)%Valley.Size;
            int h=land.Relief(x,z);
            Check(h==copy.Relief(x,z) && land.Region(x,z)==copy.Region(x,z) && land.Wet(x,z)==(h<Valley.Sea-1),"replay");
        }
        for (int i=0;i<3;i++) CheckTrail(land,i);
    }

    static void CheckEdits(Valley land)
    {
        land.AddTreasures();
        land.AddCaches();
        var expeditions=land.AddExpeditions();
        var habitats=land.AddNatureHabitats();
        Check(expeditions.Length>0 && habitats.Length>0,"saved sites");
        if (land.Seed==20261215) Check(expeditions.Length==6,"six reference expeditions");
        foreach (var site in expeditions)
            Check(land.Get(site.chest)==Block.Chest && land.ChestAt(site.chest).expedition==site.kind+1,"expedition");
        foreach (var t in land.TreasureSites) Check(land.Get(t)==Block.Chest,"treasure");
        ValleySurvey.CheckHome(land);
        var p=new Vector3Int(land.MeadowCentre.x,26,land.MeadowCentre.y);
        land.Set(p,Block.Planks);
        land.Set(p+Vector3Int.up,Block.Window);
        var saved=new Valley(land.Changes(),land.Chests,land.Seed);
        Check(saved.Get(p)==Block.Planks && saved.Get(p+Vector3Int.up)==Block.Window,"restored construction");
        Check(saved.Changes().Length==land.Changes().Length && saved.ChestCount==land.ChestCount,"restored inventory");
        var fresh=new Valley(seed:land.Seed);
        Check(fresh.Get(p)==Block.Air,"clean replay");
        Console.Error.WriteLine($"PASS seed {land.Seed}, {expeditions.Length} expeditions, {habitats.Length} habitats");
    }

    static void Loopback(bool adventure)
    {
        int seed=adventure?-42:LanTransport.WorldSeed;
        using var host=new LanTransport(true,IPAddress.Loopback,0,123456,adventure,seed);
        Check(SpinWait.SpinUntil(()=>host.BoundPort>0,5000),"host");
        using (var other=new LanTransport(false,IPAddress.Loopback,host.BoundPort,123456,adventure,seed+1))
            Check(SpinWait.SpinUntil(()=>other.Finished,5000) && !host.Connected,"seed mismatch");
        using var client=new LanTransport(false,IPAddress.Loopback,host.BoundPort,123456,adventure,seed);
        Check(SpinWait.SpinUntil(()=>host.Connected && client.Connected,5000),"connection");
        var world=new Valley(seed:seed);
        var m=world.MeadowCentre;
        Check(host.Send(new LanPacket(LanOp.Apply,m.x,26,m.y,(int)Block.Planks)),"apply");
        Check(SpinWait.SpinUntil(()=>client.Receive(out var p) && p.op==LanOp.Apply && p.x==m.x &&
            p.y==26 && p.z==m.y && p.a==(int)Block.Planks,5000),"apply received");
    }

    static void CheckGeneration()
    {
        var a=new Valley(seed:42);
        var b=new Valley(seed:43);
        int different=0;
        for (int x=0;x<192;x+=4)
        for (int z=0;z<192;z+=4)
            if (a.Relief(x,z)!=b.Relief(x,z)) different++;
        Check(different>1200 && (a.StartCell-b.StartCell).sqrMagnitude>0,"variation near start");
        bool cave=false,ruin=false;
        for (int x=-640;x<=640 && !cave;x+=32)
        for (int z=-640;z<=640 && !cave;z+=32)
            cave=a.Relief(x,z)>35 && a.Get(x,25,z)==Block.Air && a.Get(x,35,z)!=Block.Air;
        Check(cave,"underground cave");
        for (int tx=-7;tx<=7 && !ruin;tx++)
        for (int tz=-7;tz<=7 && !ruin;tz++)
        {
            int x=tx*96+24+a.Detail(tx,tz,81)%49,z=tz*96+24+a.Detail(tx,tz,82)%49;
            var p=new Vector3Int(x,a.Relief(x,z)+1,z);
            if (a.IsLocked(p) || a.Get(p)!=Block.Chest || !a.Natural(p)) continue;
            var chest=a.ChestAt(p);
            Check(!chest.Empty && !a.CanRemove(p),"natural loot");
            Array.Clear(chest.stock,0,chest.stock.Length);
            var restored=new Valley(a.Changes(),a.Chests,a.Seed);
            Check(restored.ChestAt(p).Empty,"empty ruin chest after reload");
            restored.Set(p,Block.Air);
            var after=new Valley(restored.Changes(),restored.Chests,a.Seed);
            Check(after.Get(p)==Block.Air,"removed ruin chest after reload");
            ruin=true;
        }
        Check(ruin,"procedural ruin");
        foreach (int seed in new[]{1,29,42,1234567})
        {
            var sample=new Valley(seed:seed);
            sample.AddCaches();
            Check(sample.AddExpeditions().Length==ExpeditionSite.Kinds,"expeditions "+seed);
            for (int i=0;i<5;i++)
            {
                var c=sample.Centers[i];
                bool found=false;
                for (int x=c.x-60;x<c.x+60 && !found;x++)
                for (int z=c.y-60;z<c.y+60 && !found;z++)
                    found=sample.Get(x,sample.GroundTop(x,z),z)==(Block)((int)Block.Cactus+i);
                Check(found,"regional resource "+seed+" "+i);
            }
        }
    }

    public static void Run()
    {
        int[] reference={1,42,-1,22021,32021,32001,20261215,20261216,int.MinValue,int.MaxValue};
        for (int i=1;i<=50;i++) ValleySurvey.CheckHome(new Valley(seed:i));
        foreach (int seed in reference)
        {
            try
            {
                var land=new Valley(seed:seed);
                ValleySurvey.CheckHome(land);
                Console.Error.WriteLine(ValleySurvey.Measure(land));
                CheckPoints(land);
                CheckEdits(land);
            }
            catch(Exception e) { throw new Exception("Seed "+seed,e); }
        }
        CheckGeneration();
        Loopback(false);
        Loopback(true);
        Console.Error.WriteLine($"PASS 50 meadows + 10 reference worlds, {checks} additional checks including TCP loopback");
    }
}
