using System;
using System.IO;
using System.Linq;
using UnityEngine;
using Valcraft;

static class HonourTests
{
    static int checks;
    static void Check(bool success,string label)
    {
        if(!success) throw new Exception(label);
        checks++;
    }
    public static void Run(Valley land,string folder,string sample)
    {
        var state=new LocalSave(sample).Load();
        state.townCells=land.TownCells();
        state.riding=state.balloon=false;
        var bag=new Workshop(state,false);
        Check(!TownHonours.Wear(state,-1) && !TownHonours.Wear(state,14),"Unknown title");
        for(int seat=0;seat<3;seat++)
        {
            Check(TownHonours.Score(state,seat)==0 && !TownHonours.GuildPlan(state,16+seat),"Unrelated region");
            int expected=0;
            foreach(var t in land.Towns.Where(t=>TownOrders.Seat(t.id)==seat))
            {
                var day=new Valley.TownDay(land,t.id);
                for(int k=0;k<3;k++)
                {
                    int id=TownOrders.Id(t.id,k);
                    Check(TownOrders.Accept(state,t.id,id),"Contract");
                    if(k>0) Check(TownOrders.Take(state,day,day.targets[k-1]),"Pickup");
                    Check(TownOrders.Deliver(state,bag,TownOrders.ReturnTo(id)),"Delivery");
                    expected+=5;
                    Check(TownHonours.Score(state,seat)==expected,"Mission points");
                    Check(TownHonours.GuildPlan(state,16+seat)==(expected>=70),"Blueprint threshold");
                    for(int rank=1;rank<=4;rank++)
                    {
                        bool available=expected>=TownHonours.Threshold[rank];
                        int key=TownHonours.TitleKey(seat,rank),old=state.honour;
                        Check(TownHonours.Wear(state,key)==available && state.honour==(available?key:old),"Title gating");
                    }
                    var deal=TownMarket.Deal(state,t.id,0);
                    Check(deal.amount==TownMarket.Deal(t.id,0).amount+(expected>=15?1:0),"Visible bonus");
                }
                Check(TownMarket.Exchange(state,bag,t.id,0) && TownMarket.Exchange(state,bag,t.id,0),"Repeat barter");
                expected+=4;
                Check(TownHonours.Score(state,seat)==expected,"One market stamp");
            }
            Check(expected==95 && !TownHonours.Qualifies(state,13),"Last stamp required");
            Check(TownMarket.OnRoad(state,bag,seat,0) && TownMarket.OnRoad(state,bag,seat,1),"Caravan");
            Check(TownHonours.Score(state,seat)==100 && TownHonours.Wear(state,TownHonours.TitleKey(seat,4)),"Region capped");
            var model=BuildingPlans.Catalog[16+seat];
            Check(model.Cells.Length==model.Costs.Sum() && model.Height<=7,"Plan accounting");
            for(int r=0;r<4;r++)
            {
                var cells=model.Cells.Select(c=>model.Position(Vector3Int.zero,c.local,r));
                Check(cells.Distinct().Count()==model.Cells.Length,"No overlap after rotation");
            }
        }
        Check(TownHonours.Wear(state,TownHonours.Legend),"Global title");
        var save=new LocalSave(Path.Combine(folder,"honours.json"));
        Check(save.Write(state,land),"Full save");
        var copy=save.Load();
        Check(copy.honour==13 && TownHonours.Qualifies(copy,copy.honour),"Full reload");
        Check(TownHonours.Wear(copy,0) && copy.honour==0,"Unequip");
        var stock=new Workshop(copy,true);
        var offer=TownMarket.Deal(copy,0,0);
        copy.stock[(int)offer.cost]=offer.quantity;
        copy.stock[(int)offer.gift]=Workshop.Capacity-offer.amount+1;
        Check(!TownMarket.Exchange(copy,stock,0,0) && stock.Count(offer.cost)==offer.quantity,"Pay only if bonus fits");
        copy.stock[(int)offer.gift]--;
        Check(TownMarket.Exchange(copy,stock,0,0) && stock.Count(offer.gift)==Workshop.Capacity,"Bonus exactly fits");
        Console.WriteLine("PASS "+checks+" reputation checks, 3 capitals, 13 titles, 3 plans, bonus and save");
    }
}
