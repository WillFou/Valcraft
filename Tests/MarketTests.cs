using System;
using System.IO;
using System.Linq;
using Valcraft;

static class MarketTests
{
    static int checks;
    static void Check(bool success,string label)
    {
        if (!success) throw new InvalidOperationException(label);
        checks++;
    }
    public static void Run(string source)
    {
        var mode=new Progress();
        var infinity=new Workshop(mode,false);
        for(int id=0;id<15;id++) for(int row=0;row<4;row++)
        {
            var trade=TownMarket.Deal(id,row);
            var paid=new Progress();
            var bag=new Workshop(paid,true);
            Check(trade.Plan==(id<3 && row==3),"Rare plan");
            Check(!TownMarket.Exchange(paid,bag,id,row) && paid.townTrades==0,"No stock");
            Check(TownMarket.Exchange(mode,infinity,id,row),"Unlimited");
            Check(mode.stock.All(n=>n==0),"Creative unchanged");
            paid.stock[(int)trade.cost]=trade.quantity;
            if(!trade.Plan)
            {
                paid.stock[(int)trade.gift]=Workshop.Capacity-trade.amount+1;
                Check(!TownMarket.Exchange(paid,bag,id,row) && bag.Count(trade.cost)==trade.quantity,"Bag full");
                paid.stock[(int)trade.gift]=0;
            }
            Check(!TownMarket.Exchange(mode,bag,id,row) && bag.Count(trade.cost)==trade.quantity,"Wrong bag");
            Check(TownMarket.Exchange(paid,bag,id,row) && bag.Count(trade.cost)==0,"Exact exchange");
            Check(paid.townTrades==(1<<id),"Visit stamp");
            if(trade.Plan)
            {
                Check(TownMarket.Learned(paid,id) && TownMarket.Learned(mode,id),"Learned");
                paid.stock[(int)trade.cost]=trade.quantity;
                Check(!TownMarket.Exchange(paid,bag,id,row) && bag.Count(trade.cost)==trade.quantity,"No duplicate");
                var plan=BuildingPlans.LocalPlan(id);
                Check(plan.Costs.Sum()==plan.Cells.Length && plan.Height<=7,"Buildable plan");
            }
            else Check(bag.Count(trade.gift)==trade.amount,"Reward amount");
        }
        Check(mode.townPlans==7 && mode.townTrades==32767,"All markets and all plans");
        Check(!TownMarket.Exchange(mode,infinity,-1,2) && !TownMarket.Exchange(mode,infinity,0,4),"Invalid slot");
        for(int town=0;town<15;town++) for(int row=0;row<3;row++)
        {
            var offer=TownMarket.Cart(town,row);
            var customer=new Progress();
            var wallet=new Workshop(customer,true);
            Check(!TownMarket.OnRoad(customer,wallet,town,row),"No credit");
            customer.stock[(int)offer.cost]=offer.quantity;
            customer.stock[(int)offer.gift]=Workshop.Capacity;
            Check(!TownMarket.OnRoad(customer,wallet,town,row) && wallet.Count(offer.cost)==offer.quantity,"Full bag");
            customer.stock[(int)offer.gift]=0;
            Check(TownMarket.OnRoad(customer,wallet,town,row) && wallet.Count(offer.gift)==offer.amount &&
                wallet.Count(offer.cost)==0 && customer.townTrades==0 && customer.caravanSeals==(1<<TownOrders.Seat(town)),"Road exchange");
        }
        var state=new LocalSave(source).Load();
        Check(state.townCells==null && state.townPlans==0 && state.townTrades==0,"No implicit gain");
        var w=new Valley(state.changes,state.chests,state.worldSeed,SkyLayout.Realms);
        state.townCells=w.TownCells(); state.townPlans=mode.townPlans; state.townTrades=mode.townTrades; state.townsSeen=32767;
        var folder=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
        try
        {
            var slot=new LocalSave(Path.Combine(folder,"towns.json"));
            OrderTests.Run(w,folder,source);
            HonourTests.Run(w,folder,source);
            var cell=w.Towns[0].Arrival;
            var oldEdits=w.Changes().Append(new Change {index=Valley.Index(cell.x,cell.y,cell.z),block=Block.Chest}).ToArray();
            var legacy=new Valley(oldEdits,w.Chests,w.Seed,SkyLayout.Realms,w.TownCells());
            legacy.ChestAt(cell).stock[(int)Block.Diamond]=6;
            Check(slot.Write(state,legacy),"Save markets");
            // Version 0.49 and the 0.49.1 patch use the same world data version.
            state.version=49;
            state.elapsed=571.25f;
            var oldPath=Path.Combine(folder,"previous.json");
            var oldJson=UnityEngine.JsonUtility.ToJson(state);
            File.WriteAllText(oldPath,oldJson);
            var upgradedSlot=new LocalSave(Path.Combine(folder,"new.json"),oldPath);
            var previous=upgradedSlot.Load();
            Check(previous!=null && previous.version==Valley.GenerationVersion && previous.elapsed==571.25f &&
                previous.townCells.SequenceEqual(w.TownCells()) && previous.townPlans==7 &&
                previous.townTrades==32767 && previous.townsSeen==32767,"Upgrade 0.49 and preserve the clock");
            var resumed=new Valley(previous.changes,previous.chests,previous.worldSeed,SkyLayout.Realms,previous.townCells,previous.feet);
            var roster=new Valley.TownDay(resumed,0);
            Check(roster.people.Where(p=>!p.OnDuty).All(p=>!p.commute.Contains(cell)),"Detour around an old chest");
            Check(upgradedSlot.Write(previous,resumed) && File.ReadAllText(oldPath)==oldJson,"Preserve old save bytes");
            var reloaded=upgradedSlot.Load();
            var again=new Valley.TownDay(new Valley(reloaded.changes,reloaded.chests,reloaded.worldSeed,SkyLayout.Realms,reloaded.townCells,reloaded.feet),0);
            Check(roster.people.All(p=>(p.At(previous.elapsed).point-again.people[p.number].At(reloaded.elapsed).point).sqrMagnitude<.0001f),
                "NPC positions survive an actual save round trip");
            var copy=slot.Load();
            Check(copy.townPlans==7 && copy.townTrades==32767 && copy.townsSeen==32767 &&
                copy.townCells.SequenceEqual(w.TownCells()),"Restore markets and locations");
            var loaded=new Valley(copy.changes,copy.chests,copy.worldSeed,SkyLayout.Realms,copy.townCells,copy.feet);
            Check(loaded.IsLocked(cell) && loaded.ChestAt(cell).stock[(int)Block.Diamond]==6,"Preserve 0.49 chest");
            copy.stock[(int)Block.Diamond]=0;
            var inventory=new Workshop(copy,true);
            Check(inventory.Transfer(loaded.ChestAt(cell),Block.Diamond,false,true)==6,"Take saved loot");
            loaded.Set(cell,Block.Air);
            Check(loaded.ChestAt(cell).Empty && slot.Write(copy,loaded),"Empty chest remains protected");
            var next=slot.Load();
            Check(next.chests.Single(c=>c.position==cell).Empty && next.townCells.SequenceEqual(w.TownCells()),
                "No duplicated loot or moved towns");
        }
        finally { if(Directory.Exists(folder)) Directory.Delete(folder,true); }
        Console.WriteLine($"PASS {checks} market checks, 60 offers, 3 permanent plans, Adventure and Creative");
    }
}
