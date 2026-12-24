using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;

namespace Valcraft
{
    // Fixed-size little-endian packets. No JSON, paths, objects or arbitrary commands from the network.
    internal enum LanOp { Hello=1, Accept=2, Pose=3, Request=4, Apply=5, SnapshotBegin=6, SnapshotCell=7, SnapshotEnd=8, Reject=9, Order=10, Satchel=11, Store=12, Field=13, Pet=14, Reveal=15, Clock=16, Arrival=17, Beacon=18, Line=19, Connected=100, Closed=101 }
    internal readonly struct LanPacket
    {
        public readonly LanOp op;
        public readonly int x,y,z,a,b,c,d;
        public LanPacket(LanOp op,int x=0,int y=0,int z=0,int a=0,int b=0,int c=0,int d=0)
        { this.op=op; this.x=x; this.y=y; this.z=z; this.a=a; this.b=b; this.c=c; this.d=d; }
        public void Write(BinaryWriter writer)
        { writer.Write((int)op); writer.Write(x); writer.Write(y); writer.Write(z); writer.Write(a); writer.Write(b); writer.Write(c); writer.Write(d); }
        public static LanPacket Read(BinaryReader reader) => new LanPacket((LanOp)reader.ReadInt32(),reader.ReadInt32(),reader.ReadInt32(),reader.ReadInt32(),reader.ReadInt32(),reader.ReadInt32(),reader.ReadInt32(),reader.ReadInt32());
    }

    internal sealed class LanTransport : IDisposable
    {
        public const int Protocol=40001, WorldSeed=32021, PacketBytes=32, MaxEdits=4096;
        // Older temporary worlds understand only the first twelve materials.
        const int CreativeProtocol=40003;
        int SessionProtocol => mode==0 ? CreativeProtocol : Protocol;
        const int QueueLimit=8192;
        readonly bool host;
        readonly IPAddress address;
        readonly int port,code,mode,seed;
        readonly ConcurrentQueue<LanPacket> outgoing=new(),incoming=new();
        readonly Thread worker;
        volatile bool stopping,connected,finished;
        volatile int boundPort;
        volatile string status="Initialisation";
        volatile TcpClient peer;
        volatile TcpListener listener;
        public bool Connected => connected;
        public bool Finished => finished;
        public int BoundPort => boundPort;
        public string Status => status;
        public LanTransport(bool host,IPAddress address,int port,int code,bool adventure=false,int seed=WorldSeed)
        {
            mode=adventure?1:0; this.seed=seed;
            this.host=host; this.address=address; this.port=port; this.code=code;
            if (!PrivateIPv4(address) || port<0 || port>65535 || code<100000 || code>999999) throw new ArgumentException("Configuration LAN invalide");
            worker=new Thread(Run) { IsBackground=true,Name="Valcraft LAN" }; worker.Start();
        }
        public static bool PrivateIPv4(IPAddress ip)
        {
            if (ip==null || ip.AddressFamily!=AddressFamily.InterNetwork) return false;
            var b=ip.GetAddressBytes();
            return b[0]==127 || b[0]==10 || b[0]==172 && b[1]>=16 && b[1]<=31 || b[0]==192 && b[1]==168;
        }
        public bool Send(LanPacket packet)
        {
            if (!connected || stopping || outgoing.Count>=QueueLimit) return false;
            if ((int)packet.op<1 || (int)packet.op>(mode==0?9:(int)LanOp.Line)) return false;
            outgoing.Enqueue(packet); return true;
        }
        public bool Receive(out LanPacket packet) => incoming.TryDequeue(out packet);
        void Publish(LanPacket packet)
        {
            if (incoming.Count>=QueueLimit) throw new IOException("File LAN saturée");
            incoming.Enqueue(packet);
        }
        static void Configure(TcpClient client)
        { client.NoDelay=true; client.ReceiveTimeout=4000; client.SendTimeout=4000; }
        void Run()
        {
            try
            {
                if (stopping) return;
                if (host)
                {
                    var server=new TcpListener(address,port); listener=server;
                    server.Start(1); boundPort=((IPEndPoint)server.LocalEndpoint).Port;
                    status="En attente du compagnon";
                    while (!stopping)
                    {
                        if (!server.Pending()) { Thread.Sleep(20); continue; }
                        var candidate=server.AcceptTcpClient(); peer=candidate;
                        try
                        {
                            if (candidate.Client.RemoteEndPoint is not IPEndPoint remote || !PrivateIPv4(remote.Address)) continue;
                            Configure(candidate);
                            using var stream=candidate.GetStream();
                            using var reader=new BinaryReader(stream,System.Text.Encoding.UTF8,true);
                            using var writer=new BinaryWriter(stream,System.Text.Encoding.UTF8,true);
                            var hello=LanPacket.Read(reader);
                            if (hello.op!=LanOp.Hello || hello.x!=SessionProtocol || hello.y!=code || hello.z!=mode || hello.a!=seed) continue;
                            new LanPacket(LanOp.Accept,SessionProtocol,seed,mode).Write(writer); writer.Flush();
                            server.Stop(); // one authenticated companion per session
                            Exchange(candidate,reader,writer); break;
                        }
                        catch (Exception ex) when (ex is IOException || ex is SocketException || ex is ObjectDisposedException)
                        { if (connected || stopping) break; }
                        finally { candidate.Close(); peer=null; }
                    }
                }
                else
                {
                    var client=new TcpClient(AddressFamily.InterNetwork); peer=client;
                    var attempt=client.BeginConnect(address,port,null,null);
                    using (var completed=attempt.AsyncWaitHandle)
                    {
                        if (!completed.WaitOne(5000)) throw new IOException("Connexion trop longue");
                        client.EndConnect(attempt);
                    }
                    Configure(client);
                    using var stream=client.GetStream();
                    using var reader=new BinaryReader(stream,System.Text.Encoding.UTF8,true);
                    using var writer=new BinaryWriter(stream,System.Text.Encoding.UTF8,true);
                    new LanPacket(LanOp.Hello,SessionProtocol,code,mode,seed).Write(writer); writer.Flush();
                    var accept=LanPacket.Read(reader);
                    if (accept.op!=LanOp.Accept || accept.x!=SessionProtocol || accept.y!=seed || accept.z!=mode) throw new IOException("Version, mode, graine ou code incorrect");
                    Exchange(client,reader,writer);
                }
            }
            catch (Exception ex) { if (!stopping) status="Connexion impossible ou interrompue ("+ex.GetType().Name+")"; }
            finally
            {
                connected=false; finished=true;
                if (status=="Connecté") status="Compagnon déconnecté";
                try { peer?.Close(); } catch { }
                try { listener?.Stop(); } catch { }
                if (incoming.Count<QueueLimit) incoming.Enqueue(new LanPacket(LanOp.Closed));
            }
        }
        void Exchange(TcpClient client,BinaryReader reader,BinaryWriter writer)
        {
            if (stopping) return;
            connected=true; status="Connecté"; Publish(new LanPacket(LanOp.Connected));
            while (!stopping)
            {
                int sent=0;
                while (sent<64 && outgoing.TryDequeue(out var outgoingPacket)) { outgoingPacket.Write(writer); sent++; }
                if (sent>0) writer.Flush();
                int read=0;
                while (read<64 && client.Available>=PacketBytes)
                {
                    var packet=LanPacket.Read(reader);
                    if ((int)packet.op<3 || (int)packet.op>(mode==0?9:(int)LanOp.Line)) throw new IOException("Paquet inconnu");
                    Publish(packet); read++;
                }
                if (client.Client.Poll(0,SelectMode.SelectRead) && client.Available==0) break;
                // A peer that stops in the middle of a frame cannot make the game hang.
                if (client.Available>0 && client.Available<PacketBytes)
                {
                    var packet=LanPacket.Read(reader);
                    if ((int)packet.op<3 || (int)packet.op>(mode==0?9:(int)LanOp.Line)) throw new IOException("Paquet inconnu");
                    Publish(packet);
                }
                if (sent==0 && read==0) Thread.Sleep(4);
            }
        }
        public void Dispose()
        {
            stopping=true;
            try { peer?.Close(); } catch { }
            try { listener?.Stop(); } catch { }
        }
    }
}
