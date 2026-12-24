using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Net;
using UnityEngine;

namespace Valcraft
{
    public sealed partial class Game
    {
        void CheckCoopRules(string path)
        {
            var c=valley.TreasureSites[0];
            var store=valley.ChestAt(c);
            var grab=new LanPacket(LanOp.Order,c.x,c.y,c.z,(int)Order.Withdraw,(int)Block.Diamond);
            Require(store.stock[(int)Block.Diamond]==0 && partner.stock[(int)Block.Diamond]==1 &&
                !CoopAction(grab,false) && player.Workshop.Count(Block.Diamond)==0,"No second withdrawal");
            Require(!CoopAction(new LanPacket(LanOp.Order,c.x+300,c.y,c.z,(int)Order.Deposit,4),true) &&
                !CoopAction(new LanPacket(LanOp.Order,c.x,c.y,c.z,(int)Order.Deposit,257),true),"Recast target and reject wrapped slot");
            Require(CoopAction(new LanPacket(LanOp.Order,c.x,c.y,c.z,(int)Order.Deposit,(int)Block.Diamond),true) &&
                CoopAction(grab,false) && partner.stock[(int)Block.Diamond]==0 && player.Workshop.Count(Block.Diamond)==1,
                "Transfer between the two real inventories");
            player.State.pitch=60; player.State.yaw=90;
            Require(player.Cast(player.Eyes,player.Rotation*Vector3.forward,out var f,out var above) &&
                above==f+Vector3Int.up,"Farm target");
            LanPacket FieldAction(Order action) => new LanPacket(LanOp.Order,f.x,f.y,f.z,(int)action,(int)Block.Carrot);
            if (valley.Get(f)!=Block.Meadow) valley.Set(f,Block.Soil);
            int before=player.Workshop.Count(Block.Carrot);
            Require(CoopAction(FieldAction(Order.Sow),false) && !CoopAction(FieldAction(Order.Sow),false) &&
                CoopAction(FieldAction(Order.Water),false) && !CoopAction(FieldAction(Order.Harvest),false),"Single watered plot");
            AdvanceCoop(23);
            Require(CoopAction(FieldAction(Order.Harvest),false) && !CoopAction(FieldAction(Order.Harvest),false) &&
                player.Workshop.Count(Block.Carrot)==before+3,"Single shared harvest");
            Require(CoopAction(FieldAction(Order.Sow),false),"Persistent plot");
            var feed=new LanPacket(LanOp.Order,0,0,0,(int)Order.Feed,(int)Block.Carrot);
            var mount=new LanPacket(LanOp.Order,0,0,0,(int)Order.Mount);
            Require(!CoopAction(mount,true),"No riding a hatchling");
            for (int i=0;i<3;i++) Require(CoopAction(feed,true),"Feed companion dragon");
            Require(CoopAction(mount,true) && partner.riding && !player.State.riding && !CoopAction(feed,true),"Independent mount");
            int count=discovered;
            lanPeerFeet=StandAt(valley.Pier); partner.feet=lanPeerFeet;
            AdvanceCoop(.2f);
            Require(discovered>count,"Guest reveals distant map sectors");
            Require(CoopAction(new LanPacket(LanOp.Order,0,0,0,(int)Order.Beacon,2),true) &&
                player.State.marked && player.State.markerX==valley.Wrecks[1].x,"Shared wreck waypoint");
            player.State.feet=StandAt(valley.Pier);
            player.State.yaw=90;
            Require(CoopAction(new LanPacket(LanOp.Order,0,0,0,(int)Order.Cast),false) && hookTime==0,"Host casts at pier");
            var gift=Logbook.Prize(hooked);
            int held=player.Workshop.Count(gift);
            lines[0].strike=Time.unscaledTime;
            var reel=new LanPacket(LanOp.Order,0,0,0,(int)Order.Reel);
            Require(CoopAction(reel,false) && CoopAction(reel,false) && player.Workshop.Count(gift)==held+1,
                "Cannot redeem one cast twice");
            var file=new LocalSave(path);
            Require(file.Write(player.State,valley),"Save both players");
            var load=file.Load();
            Require(load!=null && load.guest.riding && load.guest.dragon.Adult && load.guest.stock[(int)Block.Carrot]==0 &&
                load.stock[(int)Block.Diamond]==(gift==Block.Diamond?2:1) && load.farm.plots.Count==1 && load.atlas.Count==discovered &&
                load.guest.feet==StandAt(valley.Pier),"Read shared world, bags, mount and field");
        }

        void CheckGuestReplay(List<LanPacket> packets,string path)
        {
            lanOptions.host=false;
            lanReady=false;
            lanPeerPresent=false;
            lanPublished=false;
            lanEdits.Clear();
            SwitchWorld(new LocalSave(path),null,true,new Valley(seed:42));
            StartCoop();
            bool sawEnd=false;
            foreach (var p in packets)
            {
                if (p.op==LanOp.Connected || p.op==LanOp.Pose) continue;
                if (p.op==LanOp.SnapshotBegin) { lanSnapshot=true; continue; }
                if (p.op==LanOp.SnapshotCell)
                {
                    Require(ReadLanCell(p,out var cell,out var block),"Guest accepts terrain edit");
                    valley.Set(cell,block);
                    continue;
                }
                if (p.op==LanOp.SnapshotEnd)
                {
                    sawEnd=lanReady=true; lanSnapshot=false; ResetMap();
                    Require(discovered>0 && player.Workshop.Count(Block.Carrot)==3 &&
                        valley.ChestAt(valley.TreasureSites[0]).stock[(int)Block.Diamond]==1,"Guest sees previous exploration and chest");
                    continue;
                }
                Require(ReceiveCoop(p),"Receive "+p.op);
            }
            Require(sawEnd && player.Workshop.Count(Block.Diamond)==1 &&
                valley.ChestAt(valley.TreasureSites[0]).stock[(int)Block.Diamond]==0,"Guest receives withdrawal without duplication");
            Require(!ReceiveCoop(new LanPacket(LanOp.Satchel,1,Explorer.Slots+1,1)) &&
                !ReceiveCoop(new LanPacket(LanOp.Reveal,-1,1)) &&
                !ReceiveCoop(new LanPacket(LanOp.Pet,1,20001,3)) &&
                !CoopAction(new LanPacket(LanOp.Order,0,0,0,(int)Order.MakeChest),false),"Reject invalid updates and client-side mutation");
        }

        IEnumerator CheckCoopGame()
        {
            for (int i=0;i<3;i++) yield return new WaitForEndOfFrame();
            string path=Path.Combine(Application.temporaryCachePath,"coop-036-test-"+Guid.NewGuid().ToString("N")+".json");
            string error=null;
            LanTransport client=null;
            try
            {
                SwitchWorld(new LocalSave(path),null,true,new Valley(seed:42));
                lanOptions=new LanOptions {host=true,adventure=true,seed=42};
                Starter(player.State.stock);
                StartCoop();
                Play();
                lanReady=true;
                lanAvatar=Part(transform,"Test LAN",Vector3.zero);
                valley.ChestAt(valley.TreasureSites[0]).stock[(int)Block.Diamond]=1;
                lan=new LanTransport(true,IPAddress.Loopback,0,654321,true,42);
            }
            catch (Exception ex) { error=ex.ToString(); }
            float stop=Time.realtimeSinceStartup+15;
            bool end=false,orderSent=false,reply=false,empty=false;
            var packets=new List<LanPacket>();
            int bags=0,pets=0,stores=0,reveals=0,edits=0;
            while (error==null && (!reply || !empty) && Time.realtimeSinceStartup<stop)
            {
                try
                {
                    if (client==null && lan.BoundPort>0)
                        client=new LanTransport(false,IPAddress.Loopback,lan.BoundPort,654321,true,42);
                    PumpLan();
                    while (client!=null && client.Receive(out var message))
                    {
                        packets.Add(message);
                        if (message.op==LanOp.SnapshotCell) edits++;
                        if (end && message.op==LanOp.Store && message.a==(int)Block.Diamond && message.b==0) empty=true;
                        if (message.op==LanOp.Satchel && !end) bags++;
                        if (message.op==LanOp.Store) stores++;
                        if (message.op==LanOp.Pet) pets++;
                        if (message.op==LanOp.Reveal) reveals++;
                        if (message.op==LanOp.SnapshotEnd) end=true;
                        if (end && message.op==LanOp.Satchel && message.x==1 && message.y==(int)Block.Diamond && message.z==1)
                            reply=true;
                    }
                    if (end && !orderSent)
                    {
                        Require(edits==3 && bags==Explorer.Slots*2 && stores>=3 && pets==2 && reveals>0,"Complete join snapshot");
                        var c=valley.TreasureSites[0];
                        Require(client.Send(EncodeLanPose(valley.Spawn,0,12)) &&
                            client.Send(new LanPacket(LanOp.Order,c.x,c.y,c.z,(int)Order.Withdraw,(int)Block.Diamond)),
                            "Send remote withdrawal over loopback");
                        orderSent=true;
                    }
                }
                catch (Exception ex) { error=ex.ToString(); }
                yield return null;
            }
            try
            {
                if (error==null)
                {
                    Require(reply && empty,"Host acknowledgement over TCP");
                    CheckCoopRules(path);
                    CheckGuestReplay(packets,path);
                }
            }
            catch (Exception ex) { error=ex.ToString(); }
            finally
            {
                client?.Dispose();
                StopLan();
                foreach (string suffix in new[]{"",".tmp",".bak"}) if (File.Exists(path+suffix)) File.Delete(path+suffix);
            }
            if (error!=null) { Debug.LogError(error); Application.Quit(1); }
            else { Debug.Log("VALCRAFT COOP CHECK PASSED"); Application.Quit(0); }
        }
    }
}
