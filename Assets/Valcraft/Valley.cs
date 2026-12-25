using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Valcraft
{
    public enum Block : byte
    {
        Air, Meadow, Shale, Cedar, Planks, Sand, Pine, Blossom, Snow, Sunstone, Soil, Ice, Brick,
        Lantern, Pavers, Trellis, Frost, Sandstone, Roof, Parquet, Moss, Chest, Ladder, Fence, Gate, Wool,
        Wheat, Carrot, Tomato, Apple, Egg, Milk, OpenGate, Ruby, Sapphire, Amethyst, Diamond,
        Door, Window, Stairs, Lamp, Bed, Table, Chair, Bookshelf, Roost,
        Cactus, Magma, Polar, GlowCap, CoralStone
    }

    [Serializable]
    public struct Change
    {
        public long index;
        public Block block;
        public byte style;
    }

    [Serializable]
    public sealed class Chest
    {
        public Vector3Int position;
        public int[] stock = new int[Explorer.Slots+1];
        public int treasure;
        public int expedition; // 0 for ordinary or historical chests; 1..6 for expedition loot.
        public bool Empty => Array.TrueForAll(stock,n=>n==0);
    }

    public sealed partial class Valley
    {
        public static bool Furnishing(Block block) => block>=Block.Door && block<=Block.Roost;
        public const int Size=65536, MinCoord=-32768, Limit=MinCoord+Size, Layer=160, Height=Layer*2, Sea=17, Chunk=16;
        public const int OldSize=2048, OldMin=-928, OldLimit=OldMin+OldSize;
        public static bool OriginalLand(int x,int z) =>
            (uint)(x-OldMin)<OldSize && (uint)(z-OldMin)<OldSize;
        
        
        readonly Dictionary<long, Block> edits = new Dictionary<long, Block>();
        // Low two bits encode quarter turns. Paired furniture shares its orientation.
        public const int Second=4, Switched=8;
        readonly Dictionary<long,byte> styles=new();
        public int Style(Vector3Int p) => Inside(p.x,p.y,p.z) && styles.TryGetValue(Index(p.x,p.y,p.z),out var s) ? s : 0;
        public static Vector3Int Facing(int style) => (style&3) switch {
            0=>Vector3Int.forward,1=>Vector3Int.right,2=>Vector3Int.back,_=>Vector3Int.left };
        public static Vector3Int Offset(Block b,int style) =>
            b==Block.Door ? Vector3Int.up : b==Block.Bed ? Facing(style) : Vector3Int.zero;
        public bool Passage(Vector3Int p) => !MoonBarrier(p) && (Get(p)==Block.Air || Get(p)==Block.OpenGate ||
            Get(p)==Block.Door && (Style(p)&Switched)!=0);
        readonly Dictionary<Vector3Int, Chest> chests = new();
        
        public Vector3 Spawn { get; private set; }

        public static bool Inside(int x, int y, int z) =>
            (uint)(x-MinCoord) < Size && (uint)(z-MinCoord) < Size && (uint)y < Height;

        public Block Get(int x, int y, int z) => !Inside(x,y,z) ? Block.Air : Page(x,z).Read(Slot(x,z),y);
        public Block Get(Vector3Int p) => Get(p.x,p.y,p.z);
        public int ChestCount => chests.Count;
        public bool KnownChest(Vector3Int p) => chests.ContainsKey(p);
        public Chest[] Chests => new List<Chest>(chests.Values).ToArray();

        // Looking at a store in LAN must not allocate a persistent slot or alter the saved chest list.
        Chest preview;
        public Chest PreviewChest(Vector3Int p)
        {
            if (Get(p)!=Block.Chest) return null;
            if (chests.TryGetValue(p,out var known)) return known;
            if (preview!=null && preview.position==p) return preview;
            preview=new Chest {position=p};
            if (Natural(p)) FillNaturalChest(preview);
            return preview;
        }
        public Chest ChestAt(Vector3Int p)
        {
            if (Get(p)!=Block.Chest) return null;
            if (!chests.TryGetValue(p,out var chest))
            {
                chests[p]=chest=new Chest { position=p };
                if (Natural(p)) FillNaturalChest(chest);
            }
            return chest;
        }

        public bool Natural(Vector3Int p) => Inside(p.x,p.y,p.z) && !edits.ContainsKey(Index(p.x,p.y,p.z));
        public bool CanRemove(Vector3Int p)
        {
            if (IsLocked(p)) return false;
            if (Get(p)!=Block.Chest) return true;
            return ChestAt(p).Empty;
        }

        public uint EditVersion { get; private set; }
        public void Set(Vector3Int p, Block type,int style=0)
        {
            if (p.y <= 0 || !Inside(p.x,p.y,p.z) || !CanRemove(p)) return;
            WriteCell(p,type,style);
        }

        // A door saved before 0.49.1 must still let its owner out. Only toggle a valid
        // existing passage. Never create a block, displace a chest or bypass a quest seal.
        internal bool TogglePassage(Vector3Int p)
        {
            if (p.y<=0 || !Inside(p.x,p.y,p.z) || Natural(p) || ReservedCell(p)) return false;
            var block=Get(p);
            if (block==Block.Gate || block==Block.OpenGate)
            {
                WriteCell(p,block==Block.Gate ? Block.OpenGate : Block.Gate,0);
                return true;
            }
            if (block!=Block.Door) return false;
            var upper=p+Vector3Int.up;
            int style=Style(p);
            if ((style&Second)!=0 || Natural(upper) || ReservedCell(upper) ||
                Get(upper)!=Block.Door || Style(upper)!=(style|Second)) return false;
            WriteCell(upper,block,(style^Switched)|Second);
            WriteCell(p,block,style^Switched);
            return true;
        }

        void WriteCell(Vector3Int p,Block type,int style)
        {
            EditVersion++;
            chests.Remove(p);
            preview=null;
            long index = Index(p.x,p.y,p.z);
            if (style!=0 && (Furnishing(type) || type==Block.Pavers && Prism(style))) styles[index]=(byte)style;
            else styles.Remove(index);
            Remember(p,index,type);
            Page(p.x,p.z).UpdateTop(p.x,p.z);
        }

        public Change[] Changes()
        {
            var result = new Change[edits.Count];
            int i = 0;
            foreach (var e in edits) result[i++] = new Change { index = e.Key, block = e.Value, style=styles.TryGetValue(e.Key,out var s) ? s : (byte)0 };
            return result;
        }

        // Stable noise for the small details, independent of chunk rebuild order.
        public static int Hash(int x, int z)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + z * 668265263);
                h = (h ^ (h >> 13)) * 1274126177u;
                return (int)((h ^ (h >> 16)) & 0x7fffffff);
            }
        }

        public Valley(Change[] saved = null, Chest[] contents = null,int seed=0,SkyLayout layout=SkyLayout.Classic,
            int[] townCells=null,Vector3? previous=null,bool settlements=true)
        {
            Seed=seed==0 ? DefaultSeed : seed;
            Layout=layout;
            PlaceRegions();
            PlanWorld();
            PlanRoute();
            PlanOcean();
            PlanLowlands();
            PlanHeavens();
            if (settlements) PlanNoirecime(saved,contents);
            settlementsEnabled=settlements;
            if (settlements) PlanTowns(townCells,saved,contents,previous);
            if (saved != null)
                foreach (var change in saved)
                    if (Decode(change.index,out var p) && change.block<=Block.CoralStone)
                    {
                        RememberConstruction(p);
                        Remember(p,change.index,change.block);
                        if (change.style!=0 && (Furnishing(change.block) || change.block==Block.Pavers && Prism(change.style))) styles[change.index]=change.style;
                    }
            if (contents!=null)
                foreach (var chest in contents)
                {
                    if (chest==null || !RestoreChestCell(chest.position)) continue;
                    Workshop.Normalize(ref chest.stock);
                    chests[chest.position]=chest;
                }
        }

        bool RestoreChestCell(Vector3Int p)
        {
            if (Get(p)==Block.Chest) return true;
            // Keep the visited chest (even empty) at its saved height if the platform
            // rounds a procedural ruin one level differently. Never displace an edit.
            if (!OriginalLand(p.x,p.z) || p.y<=1 || p.y>=Height-1 || !Natural(p) ||
                !Ruin(p.x,p.z,out var center,out int floor) ||
                center.x!=p.x || center.y!=p.z || Abs(p.y-floor-1)!=1) return false;
            var old=new Vector3Int(p.x,floor+1,p.z);
            if (!Natural(old) || Get(old)!=Block.Chest || IsLocked(p) || IsLocked(old)) return false;
            var existing=Get(p);
            if (existing!=Block.Air && existing!=Block.Pavers) return false;
            // Record both halves only on a real mismatch. This also survives mining
            // the stored chest later, so a second unopened chest cannot reappear.
            Remember(old,Index(old.x,old.y,old.z),old.y<p.y ? Block.Pavers : Block.Air);
            Remember(p,Index(p.x,p.y,p.z),Block.Chest);
            Page(p.x,p.z).UpdateTop(p.x,p.z);
            return true;
        }

        public void AddTreasures()
        {
            // These three quest chests are saved edits; their contents are never regenerated.
            for (int i=0;i<TreasureSites.Length;i++)
            {
                var p=TreasureSites[i];
                Set(p,Block.Chest);
                var chest=ChestAt(p);
                if (chest==null) continue;
                chest.treasure=i+1;
                chest.stock[(int)(i==0?Block.Planks:i==1?Block.Frost:Block.Lantern)]=6+i;
                chest.stock[(int)Block.Sunstone]=i+1;
            }
        }
    }
}
