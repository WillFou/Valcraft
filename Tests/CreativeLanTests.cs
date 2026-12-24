using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace UnityEngine
{
    // Tests face the floor, rotating the furniture by yaw.
    struct Quaternion
    {
        public static Quaternion Euler(float pitch,float yaw,float roll)
        {
            if(pitch!=90) throw new Exception("Test ray must point down");
            return new Quaternion();
        }
        public static Vector3 operator *(Quaternion q, Vector3 v)=>new(0,-1,0);
    }
}
namespace Valcraft
{
    class Palette { public static string[] Names=Enum.GetNames(typeof(Block)); }
    public sealed class Progress { public int[] stock; public Tool equipped; public int tools; public Vector3 feet; }
    public partial class Explorer
    {
        public Progress State=new();
        readonly Valley world;
        public Explorer(Valley land){ world=land; }
    }
    public sealed partial class Game
    {
        sealed class Sink
        {
            public bool Connected=>true;
            public void Refresh(Vector3Int lo,Vector3Int hi){}
            public void PlayOneShot(int id){}
        }
        readonly Sink terrain=new(),lan=new(),speaker=new();
        readonly Valley valley=new(seed:32021);
        readonly Valley client=new(seed:32021);
        readonly List<Vector3Int> workArea=new();
        readonly Dictionary<Vector3Int,Block> lanEdits=new();
        Explorer player;
        int checks;
        const int chip=1,set=2;
        float strike;
        bool lanPublished=true,lanPeerPresent=true,Coop;
        Vector3 lanPeerFeet=new(200.5f,145,200.5f);
        void Test(bool ok,string s) { if(!ok) throw new Exception(s); checks++; }
        bool LanSend(LanPacket p)
        {
            Test(ReadLanCell(p,out var cell,out var block),"client accepts host");
            client.Set(cell,block,p.b);
            Test(client.Get(cell)==block && client.Style(cell)==valley.Style(cell),"replicated block and style");
            return true;
        }
        void Run()
        {
            player=new Explorer(valley);
            player.State.feet=new Vector3(205,145,205);
            var ground=new Vector3Int(200,140,200);
            var place=ground+Vector3Int.up;
            valley.Set(ground,Block.Shale); client.Set(ground,Block.Shale);
            int materials=0;
            foreach(Block b in Enum.GetValues(typeof(Block)))
            {
                if(!LanMaterial(b))continue;
                materials++;
                for(int rotation=0;rotation<4;rotation++)
                {
                    Test(TryLanEdit(lanPeerFeet,90*rotation,90,place,b,true),"place "+b);
                    Test(client.Get(place)==b,"guest sees "+b);
                    var mate=Valley.Offset(b,rotation);
                    if(mate!=Vector3Int.zero)Test(client.Get(place+mate)==b && client.Style(place+mate)==(rotation|Valley.Second),"paired "+b);
                    var selected=b==Block.Door ? place+mate : place;
                    Test(TryLanEdit(lanPeerFeet,90*rotation,90,selected,Block.Air,true),"remove "+b);
                    Test(client.Get(place)==Block.Air && client.Get(place+mate)==Block.Air,"no orphans");
                }
            }
            Test(materials==43,"43 placeable blocks");
            Test(!TryLanEdit(lanPeerFeet,0,90,place,Block.Apple,true),"no food blocks");
            Test(!TryLanEdit(lanPeerFeet,0,90,place+Vector3Int.right,Block.Shale,true),"wrong target");
            Test(TryLanEdit(lanPeerFeet,0,90,ground,Block.Moss,true,Tool.Trowel) && workArea.Count==9,"trowel");
            Test(TryLanEdit(lanPeerFeet,0,90,place,Block.Shale,true,Tool.Brush) && workArea.Count==9,"brush");
            Test(TryLanEdit(lanPeerFeet,0,90,place,Block.Air,true,Tool.Pick) && workArea.Count==9,"pick");
            Test(!TryLanEdit(lanPeerFeet,0,90,ground,Block.Air,true,Tool.Saw),"incompatible");
            Test(!ReadLanCell(new LanPacket(LanOp.Request,200,141,200,257),out _,out _),"invalid item");
            Test(!ReadLanCell(new LanPacket(LanOp.Apply,200,141,200,(int)Block.Shale,4),out _,out _),"invalid style");
            Test(!ReadLanCell(new LanPacket(LanOp.Request,200,141,200,(int)Block.Shale,99),out _,out _),"invalid tool");
            Test(!CoopMaterial(Block.Bed) && !CoopMaterial(Block.Roost) && CoopMaterial(Block.Ladder),"adventure unchanged");
            player.State.feet=new Vector3(200.5f,141,201.5f);
            Test(!TryLanEdit(lanPeerFeet,0,90,place,Block.Bed,true) && valley.Get(place)==Block.Air,"no overlap with host");
            player.State.feet=new Vector3(205,145,205);
            lanEdits.Clear();
            for(int i=1;i<LanTransport.MaxEdits;i++)lanEdits[new Vector3Int(i,50,45)]=Block.Shale;
            Test(!TryLanEdit(lanPeerFeet,0,90,place,Block.Bed,true) && valley.Get(place)==Block.Air,"atomic limit");
            player.State.feet=lanPeerFeet;
            lanPeerPresent=false;
            Test(TryLanEdit(player.State.feet,0,90,place,Block.Lantern,false) && strike==1,"host action");
            Coop=true;
            Test(!TryLanEdit(player.State.feet,0,90,place,Block.Air,false),"isolated modes");
            Console.WriteLine($"PASS creative LAN, {checks} checks, {materials} materials, paired furniture, stroke, bounds and guest replay");
        }
        static void Main()=>new Game().Run();
    }
}
