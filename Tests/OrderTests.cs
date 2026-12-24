using System;
using System.IO;
using System.Linq;
using UnityEngine;
using Valcraft;

static class OrderTests
{
    static int checks;
    static void Check(bool success,string label)
    {
        if(!success) throw new Exception(label);
        checks++;
    }
    public static void Run(Valley land,string folder,string sample)
    {
        var days=land.Towns.Select(t=>new Valley.TownDay(land,t.id)).ToArray();
        foreach(bool adventure in new[]{true,false})
        {
            var p=new LocalSave(sample).Load();
            p.townCells=land.TownCells(); p.riding=false;p.balloon=false;
            var bag=new Workshop(p,adventure);
            Array.Clear(p.stock,0,p.stock.Length);
            var baseline=land.EditVersion;
            var slot=new LocalSave(Path.Combine(folder,"missions.json"));
            for(int i=1;i<=TownOrders.Count;i++)
            {
                int start=TownOrders.Place(i);
                Check(!TownOrders.Accept(p,(start+1)%15,i),"Must be in town");
                Check(TownOrders.Accept(p,start,i) && !TownOrders.Accept(p,start,i),"Accept once");
                Check(TownOrders.Seat(start)==TownOrders.Seat(TownOrders.ReturnTo(i)),"Region");
                if(!p.orderPacked)
                {
                    var day=days[start];
                    var cell=day.targets[TownOrders.Kind(i)-1];
                    Check(!TownOrders.Deliver(p,bag,start),"No item yet");
                    Check(!TownOrders.Take(p,day,new Vector3(0,0,0)),"No remote rescue");
                    Check(TownOrders.Take(p,day,cell) && !TownOrders.Take(p,day,cell),"Pick up exactly once");
                    Check(land.IsLocked(cell) && land.Passage(cell),"Protected and accessible");
                }
                if(i%7==1)
                {
                    Check(slot.Write(p,land),"Save active errand");
                    p=slot.Load();TownOrders.Restore(p);
                    bag=new Workshop(p,adventure);
                    Check(p.order==i && p.orderPacked,"Keep basket");
                }
                int end=TownOrders.ReturnTo(i);
                Check(!TownOrders.Deliver(p,bag,(end+1)%15),"Correct destination only");
                Check(!TownOrders.Deliver(p,new Workshop(new Progress(),adventure),end),"Foreign bag");
                var gift=TownOrders.Gift(i);
                int old=bag.Count(gift);
                if(adventure)
                {
                    p.stock[(int)gift]=Workshop.Capacity;
                    Check(!TownOrders.Deliver(p,bag,end) && p.orderPacked && !TownOrders.Done(p,i),"Full bag");
                    p.stock[(int)gift]=old;
                }
                Check(TownOrders.Deliver(p,bag,end) && TownOrders.Done(p,i),"Delivered "+i);
                Check(!TownOrders.Deliver(p,bag,end) && !TownOrders.Accept(p,start,i),"Cannot duplicate");
                Check(bag.Count(gift)==old+(adventure?TownOrders.Amount(i):0),"Correct reward");
            }
            Check(land.EditVersion==baseline && p.objectsDone==32767 && p.lettersDone==32767 && p.petsDone==32767,"All protected");
            Check(slot.Write(p,land),"Save complete");
            var done=slot.Load();
            Check(done.order==0 && done.objectsDone==32767 && done.petsDone==32767 && done.lettersDone==32767,"Reload completion");
        }
        var invalid=new Progress{order=46,orderPacked=true};
        TownOrders.Restore(invalid);
        Check(invalid.order==0 && !invalid.orderPacked,"Unknown order");
        Check(TownOrders.Accept(invalid,0,1),"Retry");
        TownOrders.Drop(invalid);
        Check(TownOrders.Accept(invalid,0,1),"Safe cancellation");
        Console.WriteLine("PASS "+checks+" checks for 45 missions, both modes, reloading and cancellation");
    }
}
