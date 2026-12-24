using System;
using System.Linq;
using UnityEngine;
using Valcraft;

static class ProtectionChecks
{
    static void Check(bool ok,string message)
    {
        if (!ok) throw new InvalidOperationException(message);
    }

    // Exhaust the whole volume once. The outside ring must be free even when TownAt
    // still returns the town for terrain blending and rendering.
    static int ValidateFootprint(Valley land,int x,int z,int radius,string name)
    {
        int count=0;
        for (int dx=-radius-1;dx<=radius+1;dx++)
        for (int dz=-radius-1;dz<=radius+1;dz++)
        {
            bool inside=Math.Abs(dx)<=radius && Math.Abs(dz)<=radius;
            if (inside) count++;
            for (int y=0;y<Valley.Height;y++)
            {
                var cell=new Vector3Int(x+dx,y,z+dz);
                if (land.IsLocked(cell)!=(inside && y<Valley.Layer))
                    throw new InvalidOperationException($"{name} boundary {cell.x} {cell.y} {cell.z}");
            }
        }
        return count;
    }

    static void RejectEdit(Valley land,Vector3Int p)
    {
        var before=land.Get(p);
        var style=land.Style(p);
        var version=land.EditVersion;
        Check(land.IsLocked(p) && !land.CanRemove(p),"Expected lock");
        land.Set(p,Block.Air);
        land.Set(p,Block.Lamp,Valley.Switched);
        Check(land.Get(p)==before && land.Style(p)==style && land.EditVersion==version,
            "Refused write changed the world");
    }

    public static void Run(Valley land)
    {
        var overlap=new Valley(seed:624,layout:SkyLayout.Realms);
        var wall=overlap.Peaks[1]+new Vector3Int(80,-23,-20);
        var below=new Vector3Int(wall.x,25,wall.z);
        Check(overlap.InSettlement(below) && overlap.Get(wall)==Block.Sapphire,"Quest passage over town");
        overlap.OpenCrystalPass(false,out _,out _);
        Check(overlap.Get(wall)==Block.Air && overlap.IsLocked(below),"Quest opens without exposing the town");
        Console.WriteLine("PASS Crystal passage over a protected capital, seed 624");
        int columns=0;
        foreach (var t in land.Towns)
        {
            int r=t.id<3?96:t.id<9?46:23;
            columns+=ValidateFootprint(land,t.x,t.z,r,t.Name);
            RejectEdit(land,t.Arrival);
            RejectEdit(land,t.Landing+Vector3Int.down);
            RejectEdit(land,t.Point(0,2,1));
            RejectEdit(land,t.Point(r,-r,0));
            RejectEdit(land,t.Point(0,0,1-t.floor));
            RejectEdit(land,t.Point(-r,r,Valley.Layer-1-t.floor));
            if (t.Coast) RejectEdit(land,t.Point(0,t.Quay-1,-3));
            Check(land.Changes().Length==0,"No saved edits from blocked attempts");
        }
        Console.WriteLine($"PASS 15 settlements, {columns} columns checked, {Valley.Layer} ground levels locked, {Valley.Height-Valley.Layer} sky levels independent, exterior rings free");

        foreach (var haven in land.Havens)
        {
            ValidateFootprint(land,haven.square.x,haven.square.z,13,"Route");
            RejectEdit(land,haven.square+Vector3Int.right*8);
            Check(land.IsLocked(haven.Vault),"Sanctuary remains protected");
        }
        int villages=0;
        for (int tx=-50;tx<50 && villages<4;tx++)
        {
            if (!land.FindOutpost(tx*512+256,14*512+256,128,out var village) ||
                village.kind!=Valley.Place.Village) continue;
            ValidateFootprint(land,village.x,village.z,13,"Frontier village");
            var p=new Vector3Int(village.x,village.y+1,village.z-6);
            Check(land.Get(p)==Block.Chest && !land.ChestAt(p).Empty,"Accessible village loot");
            Array.Clear(land.ChestAt(p).stock);
            RejectEdit(land,p);
            villages++;
        }
        Check(villages==4,"Frontier village sample");
        Check(land.Changes().Length==0,"No changes inside protected settlements");

        foreach (var t in land.Towns)
        {
            var p=t.Point(t.Radius+1,0,150-t.floor);
            Check(land.TownAt(p.x,p.z)==t.id && !land.IsLocked(p),"Transition zone");
            Check(land.Get(p)==Block.Air,"Open sky just outside town");
            land.Set(p,Block.Brick);
            Check(land.Get(p)==Block.Brick && land.CanRemove(p),"Can build one block outside");
            land.Set(p,Block.Air);
            Check(land.Get(p)==Block.Air,"Can remove one block outside");
        }

        // Load, retain, and re-save a pre-existing, non-empty chest and an edited floor.
        var oldTown=land.Towns[1];
        var chest=oldTown.Arrival;
        var floor=chest+Vector3Int.down;
        var old=new[] {
            new Change {index=Valley.Index(chest.x,chest.y,chest.z),block=Block.Chest},
            new Change {index=Valley.Index(floor.x,floor.y,floor.z),block=Block.Parquet}
        };
        var store=new Chest {position=chest};
        store.stock[(int)Block.Diamond]=7;
        var saved=new Valley(old,new[]{store},land.Seed,SkyLayout.Realms,land.TownCells());
        for (int i=0;i<2;i++)
        {
            Check(saved.Get(floor)==Block.Parquet && saved.ChestAt(chest).stock[(int)Block.Diamond]==7,
                "Preserve previous construction and chest stock");
            RejectEdit(saved,floor);
            RejectEdit(saved,chest);
            Check(saved.Changes().Length==2 && saved.TownCells().SequenceEqual(land.TownCells()),"Stable save");
            saved=new Valley(saved.Changes(),saved.Chests,saved.Seed,SkyLayout.Realms,saved.TownCells());
        }
        var door=chest+Vector3Int.right;
        var gate=door+Vector3Int.right;
        Change Entry(Vector3Int p,Block block,byte style=0) =>
            new Change {index=Valley.Index(p.x,p.y,p.z),block=block,style=style};
        var passage=new Valley(new[]{Entry(door,Block.Door),Entry(door+Vector3Int.up,Block.Door,Valley.Second),
            Entry(gate,Block.Gate)},null,land.Seed,SkyLayout.Realms,land.TownCells());
        for (int step=0;step<2;step++)
        {
            Check(passage.TogglePassage(door) && passage.TogglePassage(gate),"Usable saved entrances");
            bool open=step==0;
            Check(passage.Passage(door)==open && passage.Passage(door+Vector3Int.up)==open &&
                passage.Passage(gate)==open,"Both door halves and gate toggle");
            RejectEdit(passage,door);
            RejectEdit(passage,gate);
        }
        Check(!saved.TogglePassage(chest) && !passage.TogglePassage(door+Vector3Int.up),"No arbitrary toggle");
        Console.WriteLine("PASS 3 original villages, 4 frontier villages, blocked edits, outside building, retained 0.49 edits, doors and loot");
    }
}
