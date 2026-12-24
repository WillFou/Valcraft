using System;
using System.Collections;
using System.IO;
using System.Net;
using UnityEngine;
namespace Valcraft
{
    public sealed partial class Game
    {
        IEnumerator CheckLanGame()
        {
            LanTransport host=null,guest=null;
            string failure=null;
            try
            {
                using var buffer=new MemoryStream();
                using var writer=new BinaryWriter(buffer,System.Text.Encoding.UTF8,true);
                using var reader=new BinaryReader(buffer,System.Text.Encoding.UTF8,true);
                new LanPacket(LanOp.Apply,-1,22,17,4).Write(writer); writer.Flush(); buffer.Position=0;
                var cell=LanPacket.Read(reader);
                Require(buffer.Length==LanTransport.PacketBytes && cell.op==LanOp.Apply && cell.x==-1 && cell.y==22 && cell.z==17 && cell.a==4,"Fixed packet format");
                Require(LanTransport.PrivateIPv4(IPAddress.Loopback) && LanTransport.PrivateIPv4(IPAddress.Parse("192.168.1.1")) && !LanTransport.PrivateIPv4(IPAddress.Parse("8.8.8.8")),"Private IPv4 only");
                Require(!LanCell(new Vector3Int(0,0,0)) && LanMaterial(Block.Chest) && LanMaterial(Block.Planks) && LanMaterial(Block.CoralStone) && !LanMaterial(Block.Apple) && !LanMaterial(Block.OpenGate),"Protected base and material bounds");
                Require(DecodeLanPose(EncodeLanPose(new Vector3(96.5f,27,48),45,12),out var feet,out var yaw,out var pitch) && Vector3.Distance(feet,new Vector3(96.5f,27,48))<.002f && Mathf.Abs(yaw-45)<.01f && Mathf.Abs(pitch-12)<.01f,"Pose round trip");
                var distant=new Vector3(-32766.5f,140.5f,32766.5f);
                Require(DecodeLanPose(EncodeLanPose(distant,340,12),out var actual,out _,out _) &&
                    Vector3.Distance(distant,actual)<.01f,"Far LAN position in both axes");
                Require(!DecodeLanPose(EncodeLanPose(new Vector3(32769,30,0),0,0),out _,out _,out _),
                    "Reject position beyond the world");
                var sealedCell=valley.Havens[0].Vault;
                var denied=new LanPacket(LanOp.Request,sealedCell.x,sealedCell.y,sealedCell.z);
                var invalidApply=new LanPacket(LanOp.Apply,sealedCell.x,sealedCell.y,sealedCell.z);
                Require(ReadLanCell(denied,out _,out _) && !ReadLanCell(invalidApply,out _,out _) &&
                    !valley.CanRemove(sealedCell),"Protected cell requests are distinct from invalid authoritative edits");
                host=new LanTransport(true,IPAddress.Loopback,0,123456);
            } catch (Exception ex) { failure=ex.Message; }
            float deadline=Time.realtimeSinceStartup+8;
            while (failure==null && host!=null && host.BoundPort==0 && !host.Finished && Time.realtimeSinceStartup<deadline) yield return null;
            if (failure==null)
            {
                try { Require(host!=null && host.BoundPort>0,"Loopback host bound"); guest=new LanTransport(false,IPAddress.Loopback,host.BoundPort,123456); }
                catch (Exception ex) { failure=ex.Message; }
            }
            deadline=Time.realtimeSinceStartup+8;
            while (failure==null && (!host.Connected || !guest.Connected) && !host.Finished && !guest.Finished && Time.realtimeSinceStartup<deadline) yield return null;
            if (failure==null)
            {
                try
                {
                    Require(host.Connected && guest.Connected,"Actual loopback handshake");
                    Require(host.Send(new LanPacket(LanOp.SnapshotBegin,1)) && host.Send(new LanPacket(LanOp.SnapshotCell,96,26,48,4)) && host.Send(new LanPacket(LanOp.SnapshotEnd)),"Snapshot queued");
                    Require(guest.Send(new LanPacket(LanOp.Request,96,27,48,4)),"Guest request queued");
                } catch (Exception ex) { failure=ex.Message; }
            }
            int phase=0; bool receivedRequest=false;
            deadline=Time.realtimeSinceStartup+8;
            while (failure==null && (phase<3 || !receivedRequest) && Time.realtimeSinceStartup<deadline)
            {
                while (guest.Receive(out var packet))
                {
                    if (packet.op==LanOp.Connected) continue;
                    if (phase==0 && packet.op==LanOp.SnapshotBegin && packet.x==1) phase=1;
                    else if (phase==1 && packet.op==LanOp.SnapshotCell && packet.a==4) phase=2;
                    else if (phase==2 && packet.op==LanOp.SnapshotEnd) phase=3;
                    else { failure="Unexpected snapshot packet"; break; }
                }
                while (host.Receive(out var request)) if (request.op==LanOp.Request && request.a==4) receivedRequest=true;
                yield return null;
            }
            if (failure==null && (phase!=3 || !receivedRequest)) failure="Loopback exchange incomplete";
            guest?.Dispose(); host?.Dispose();
            if (failure!=null) { Debug.LogError(failure); Application.Quit(1); }
            else { Debug.Log("VALCRAFT LAN CHECK PASSED"); Application.Quit(0); }
        }
    }
}
