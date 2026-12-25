using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;
using UnityEngine;
using Valcraft;

static class HabitatTests
{
    static int checks;
    static void Check(bool success,string label)
    {
        if (!success) throw new InvalidOperationException(label);
        checks++;
    }

    static void Layout(Valley map,BuildingPlan plan,Vector3Int corner,int rotation)
    {
        var unique=new HashSet<Vector3Int>();
        foreach(var c in plan.Cells)
        {
            var p=plan.Position(corner,c.local,rotation);
            Check(unique.Add(p) && map.Get(p)==Block.Air,"Unique and free "+plan.Name);
            map.Set(p,c.block,plan.Style(c,rotation));
            Check(map.Get(p)==c.block,"Place material "+plan.Name);
        }
    }

    static void TestStock(BuildingPlan plan)
    {
        var state=new Progress();
        var finite=new Workshop(state,true);
        var free=new Workshop(new Progress(),false);
        Check(free.TryTakePlanMaterials(plan.Costs) && free.TryTakePlanMaterials(plan.Costs),"Creative");
        Check(!finite.TryTakePlanMaterials(plan.Costs),"No free adventure building");
        int total=0;
        for(int i=1;i<plan.Costs.Length;i++)
        {
            Check(free.Count((Block)i)==0,"No creative cost");
            for(int j=0;j<plan.Costs[i];j++)
            {
                if ((Block)i!=Block.Roost) Check(finite.Collect((Block)i),"Collect materials");
                total++;
            }
        }
        Check(total==plan.Cells.Length && plan.Costs[(int)Block.Roost]==1,"Exactly one nest");
        var before=(int[])state.stock.Clone();
        Check(!finite.TryTakePlanMaterials(plan.Costs) && state.stock.SequenceEqual(before),"Missing nest does not debit");
        Check(finite.Collect(Block.Roost) && finite.TryTakePlanMaterials(plan.Costs) && state.stock.All(n=>n==0),"Exact cost");
    }

    static void CheckChoice(int breed,Vector3Int p,HavenReport report)
    {
        var dragon=new Dragon {roost=p,found=true,homeGift=1,bond=97};
        Check(DragonHabitat.Active(dragon,breed,report)==HavenGift.None,"No bonus to eggs");
        dragon.age=Dragon.HatchTime;
        Check(DragonHabitat.Active(dragon,breed,report)==HavenGift.Breath,"Breath");
        Check(DragonHabitat.Recharge(9,HavenGift.Breath)==8 && DragonHabitat.Recharge(1,HavenGift.Breath)==1 && DragonHabitat.Recharge(1.25f,HavenGift.Breath)==1,"Cooldown");
        dragon.homeGift=2;
        Check(DragonHabitat.Active(dragon,breed,report)==HavenGift.Friendship,"Friendship");
        DragonHabitat.Bond(dragon,HavenGift.Friendship);
        Check(dragon.bond==99 && dragon.meals==0 && !dragon.Adult,"Optional, no growth shortcut");
        DragonHabitat.Bond(dragon,HavenGift.Friendship);
        Check(dragon.bond==100 && DragonHabitat.Recharge(9,HavenGift.Friendship)==9,"No stacking");
        Check(DragonHabitat.Active(dragon,breed,default)==HavenGift.None,"Missing requirements");
        dragon.roost=Vector3Int.zero;
        Check(DragonHabitat.Active(dragon,breed,report)==HavenGift.None,"Moved dragon");
        dragon.homeGift=100;
        DragonBond.Normalize(dragon);
        Check(dragon.homeGift==0,"Invalid saved enum");
    }

    internal static void Run(string source)
    {
        MarketTests.Run(source);
        var seen=new HashSet<int>();
        var world=new Valley(seed:42,layout:SkyLayout.Realms);
        var s=new LocalSave(source).Load();
        Check(BuildingPlans.Catalog.Length==19,"Plan groups");
        var jewels=new[]{Block.Lamp,Block.Sapphire,Block.Ruby,Block.Lamp,Block.GlowCap,Block.Bookshelf,Block.Lamp};
        for(int i=0;i<7;i++)
        {
            var kind=(HavenType)i;
            var plan=BuildingPlans.For(kind);
            TestStock(plan);
            for (int j=0;j<DragonHabitat.FamilySize(kind);j++)
            {
                int who=DragonHabitat.Member(kind,j);
                Check(seen.Add(who) && DragonHabitat.Favorite(who)==kind,"Unique favorite");
            }
            for(int rotation=0;rotation<4;rotation++)
            {
                var origin=new Vector3Int(260+i*13,117,330+rotation*13);
                Layout(world,plan,origin,rotation);
                var nest=BuildingPlans.Nest(plan,origin,rotation);
                var full=DragonHabitat.Survey(world,nest,kind);
                Check(full.Complete(kind),"Ready in all directions "+plan.Name);
                Check(!new Explorer(world).Blocked((Vector3)nest+new Vector3(.5f,1.04f,.5f)),"Room for dragon");
                for(int j=0;j<DragonHabitat.FamilySize(kind);j++) CheckChoice(DragonHabitat.Member(kind,j),nest,full);
                var ornament=plan.Cells.First(c=>c.block==jewels[i]);
                var spot=plan.Position(origin,ornament.local,rotation);
                uint version=world.EditVersion;
                world.Set(spot,Block.Air);
                var basic=DragonHabitat.Survey(world,nest,kind);
                Check(world.EditVersion!=version && basic.Ready(kind) && !basic.Complete(kind),"Optional ornament "+plan.Name);
                world.Set(spot,ornament.block);
                Check(DragonHabitat.Survey(world,nest,kind).Complete(kind),"Restore bonus by hand");
                world.Set(nest+Vector3Int.up,Block.Brick);
                Check(!DragonHabitat.Survey(world,nest,kind).Ready(kind),"Blocked nest");
                world.Set(nest+Vector3Int.up,Block.Air);
                world.Set(nest,Block.Air);
                Check(!DragonHabitat.Survey(world,nest,kind).nest,"Removed nest");
                world.Set(nest,Block.Roost);
                if(rotation==0)
                {
                    var d=s.companions[13+i];
                    d.found=true; d.age=20; d.meals=3; d.homeGift=1+i%2; d.roost=nest;
                }
            }
        }
        Check(seen.Count==Dragon.Species,"All 36 companions");
        // No plan metadata. Test an asymmetric, manually assembled garden.
        var p=new Vector3Int(77,118,233);
        world.Set(p,Block.Roost);
        for(int x=-1;x<=1;x++) for(int z=-1;z<=1;z++) world.Set(p+new Vector3Int(x,-1,z),Block.Meadow);
        for(int j=0;j<4;j++) world.Set(p+new Vector3Int(3,0,j-2),Block.Pine);
        for(int j=0;j<4;j++) world.Set(p+new Vector3Int(-2,0,j-3),Block.Trellis);
        world.Set(p+new Vector3Int(-4,0,0),Block.Blossom);
        Check(!DragonHabitat.Survey(world,p,HavenType.Garden).Ready(HavenType.Garden),"Outside radius");
        world.Set(p+new Vector3Int(-3,0,1),Block.Blossom);
        Check(DragonHabitat.Survey(world,p,HavenType.Garden).Ready(HavenType.Garden),"Free building");
        // Only exposed water near the nest counts. No coral blocks or recorded plan required.
        var pool=world.Peaks[4]+new Vector3Int(0,0,-100);
        world.Set(pool,Block.Roost);
        for(int x=-2;x<=1;x++) world.Set(pool+new Vector3Int(x,0,2),Block.Moss);
        for(int x=-1;x<=1;x++) world.Set(pool+new Vector3Int(x,1,2),Block.Blossom);
        var basin=DragonHabitat.Survey(world,pool,HavenType.Lagoon);
        Check(basin.a==44 && basin.Ready(HavenType.Lagoon),"Natural basin as a lagoon");
        world.Set(pool+new Vector3Int(1,1,1),Block.Pavers);
        Check(DragonHabitat.Survey(world,pool,HavenType.Lagoon).a==43,"Covered water excluded");
        world.Set(pool+new Vector3Int(1,1,1),Block.Air);
        world.Set(pool+new Vector3Int(1,0,1),Block.CoralStone);
        Check(DragonHabitat.Survey(world,pool,HavenType.Lagoon).a==44,"Coral fills a single square");
        world.Set(pool+new Vector3Int(1,1,1),Block.Moss);
        Check(DragonHabitat.Survey(world,pool,HavenType.Lagoon).a==43,"Covered coral excluded");
        var upper=pool+new Vector3Int(0,5,0);
        world.Set(upper,Block.Roost);
        Check(DragonHabitat.Survey(world,upper,HavenType.Lagoon).a==0,"High nest above water");
        // Load-bearing posts must work even under the absolute height threshold.
        var low=new Vector3Int(world.MeadowCentre.x,29,world.MeadowCentre.y);
        var tower=BuildingPlans.For(HavenType.Spire);
        Layout(world,tower,low,0);
        var high=BuildingPlans.Nest(tower,low,0);
        Check(DragonHabitat.Survey(world,high,HavenType.Spire).Complete(HavenType.Spire),"Tower on the plains");
        world.Set(low+new Vector3Int(2,2,1),Block.Air);
        Check(!DragonHabitat.Survey(world,high,HavenType.Spire).Ready(HavenType.Spire),"Broken pillar");
        var ceiling=high+Vector3Int.up*6;
        world.Set(ceiling,Block.Brick);
        Check(DragonHabitat.Survey(world,high,HavenType.Spire).c==5,"Sky opening");
        // Temple test must require pillars as well as a stone floor and crystals.
        var temple=BuildingPlans.For(HavenType.Temple);
        var corner=new Vector3Int(338,117,330);
        var spire=BuildingPlans.Nest(temple,corner,0);
        world.Set(corner+new Vector3Int(2,3,1),Block.Air);
        Check(!DragonHabitat.Survey(world,spire,HavenType.Temple).Ready(HavenType.Temple),"Temple pillar");
        world.Set(corner+new Vector3Int(2,3,1),Block.Pavers);
        var cave=new Vector3Int(273,117,330);
        world.Set(cave+new Vector3Int(0,5,3),Block.Air);
        world.Set(cave+new Vector3Int(0,6,3),Block.Air);
        Check(!DragonHabitat.Survey(world,cave+new Vector3Int(0,1,3),HavenType.Glacier).Ready(HavenType.Glacier),"Roof must cover nest");
        world.Set(cave+new Vector3Int(0,5,3),Block.Ice);

        var root=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var slot=new LocalSave(Path.Combine(root,"home.json"));
            Check(slot.Write(s,world),"Write homes");
            var copy=slot.Load();
            var restored=new Valley(copy.changes,copy.chests,copy.worldSeed,SkyLayout.Realms);
            for(int i=0;i<7;i++)
            {
                var d=copy.companions[13+i];
                Check(d.homeGift==1+i%2 && DragonHabitat.Active(d,i+14,DragonHabitat.Survey(restored,d.roost,(HavenType)i))==(HavenGift)d.homeGift,"Gift and actual blocks on load");
            }
            var json=JsonUtility.ToJson(copy);
            var prior=System.Text.RegularExpressions.Regex.Replace(json.Replace("\"version\":"+Valley.GenerationVersion,"\"version\":47"),"\"homeGift\":[0-9]+,","");
            Check(!prior.Contains("homeGift") && prior.Contains("\"version\":47"),"Legacy format");
            string old=Path.Combine(root,"legacy.json");
            File.WriteAllText(old,prior);
            var upgraded=new LocalSave(Path.Combine(root,"copy.json"),old);
            var legacy=upgraded.Load();
            Check(legacy.version==Valley.GenerationVersion && legacy.companions.All(d=>d.homeGift==0) && legacy.dragon.homeGift==0,"No implicit bonus on migration");
            Check(upgraded.Write(legacy,restored) && File.ReadAllText(old)==prior,"Source unchanged");
        }
        finally {Directory.Delete(root,true);}
        if (Environment.GetEnvironmentVariable("VALCRAFT_HOMES") is string target && target.Length>0)
        {
            var entries=Enumerable.Range(0,7).Select(i=>{
                var kind=(HavenType)i;
                var plan=BuildingPlans.For(kind);
                return new {title=plan.Name,desc=plan.Description,
                    members=Enumerable.Range(0,DragonHabitat.FamilySize(kind)).Select(j=>DragonHabitat.Member(kind,j)),
                    needs=Enumerable.Range(0,4).Select(j=>new {name=DragonHabitat.Label(kind,j),count=DragonHabitat.Target(kind,j)}),
                    cells=plan.Cells.Select(c=>new[]{c.local.x,c.local.y,c.local.z,(int)c.block,c.style})};
            });
            File.WriteAllText(target,JsonSerializer.Serialize(entries));
        }
        Console.WriteLine($"PASS {checks} habitat checks, 36 dragons, all rotations, custom homes, bonuses and 0.47 imports");
    }
}
