using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Valcraft
{
    public sealed partial class Valley
    {
        public MachineGrid Devices { get; internal set; }
    }

    public enum Mechanism { None, Lever, Gear, Gate, Lift, Rail }

    [Serializable]
    public sealed class Device
    {
        public Vector3Int cell;
        public Mechanism kind;
        public bool on, raised;
        public int facing;
        [NonSerialized] public bool powered, open;
        [NonSerialized] public Transform model, moving, glow;
        public int Height => kind==Mechanism.Lift?8:kind==Mechanism.Gate || kind==Mechanism.Rail?2:1;
    }

    [Serializable]
    public sealed class MachineGrid
    {
        public const int Limit=128, Rise=6;
        public List<Device> pieces=new();
        Dictionary<Vector3Int,Device> at=new();
        Dictionary<Vector3Int,Device> locks=new();

        public static Block Cost(Mechanism kind) => kind switch {
            Mechanism.Lever=>Block.Cedar, Mechanism.Gear=>Block.Shale, Mechanism.Gate=>Block.Planks,
            Mechanism.Lift=>Block.Sunstone, Mechanism.Rail=>Block.Shale, _=>Block.Air };
        public void Attach(Valley land)
        {
            land.Devices=this;
            locks=new Dictionary<Vector3Int,Device>();
            at=new Dictionary<Vector3Int,Device>();
            var restored=pieces;
            pieces=new List<Device>();
            if (restored!=null)
                foreach (var d in restored)
                {
                    if (d==null || !Fits(land,d,restoring:true)) continue;
                    d.open=false;
                    Register(d);
                }
            Resolve();
        }
        public Device At(Vector3Int p) => at.TryGetValue(p,out var d)?d:null;
        public bool Guards(Vector3Int p) => locks.ContainsKey(p);
        public bool Blocks(Vector3Int p)
        {
            if (!locks.TryGetValue(p,out var d)) return false;
            if (d.kind==Mechanism.Gate) return !d.open && p.y>=d.cell.y;
            return d.kind==Mechanism.Lift && d.raised && p.y==d.cell.y+Rise-1;
        }
        bool Fits(Valley land,Device d,bool restoring=false)
        {
            Vector3Int p=d.cell;
            // A working device from 0.49 can be recovered, but no new one can be installed here.
            bool OccupiedCell(Vector3Int cell) => restoring ? land.ReservedCell(cell) : land.IsLocked(cell);
            if (pieces.Count>=Limit || Cost(d.kind)==Block.Air || p.y<1 ||
                !Valley.Inside(p.x,p.y+d.Height-1,p.z) || OccupiedCell(p-Vector3Int.up)) return false;
            Block ground=land.Get(p-Vector3Int.up);
            if (ground==Block.Air || ground==Block.Chest || Valley.Furnishing(ground) ||
                ground==Block.Ladder || ground==Block.Gate || ground==Block.OpenGate) return false;
            for (int i=0;i<d.Height;i++)
            {
                var cell=p+Vector3Int.up*i;
                if (OccupiedCell(cell) || land.Get(cell)!=Block.Air) return false;
            }
            return true;
        }
        void Register(Device d)
        {
            pieces.Add(d);
            at.Add(d.cell,d);
            for (int i=-1;i<d.Height;i++) locks.Add(d.cell+Vector3Int.up*i,d);
        }
        public bool Install(Valley land, Explorer owner,Device d)
        {
            if (land.Devices!=this || owner.State.machines!=this || !Fits(land,d)) return false;
            if (d.kind==Mechanism.Gate && Occupied(d,owner.State.feet)) return false;
            if (!owner.Workshop.TakeForPlacement(Cost(d.kind))) return false;
            Register(d);
            Resolve();
            owner.CheckSelection();
            return true;
        }
        public bool Remove(Explorer owner,Device d)
        {
            if (owner.State.machines!=this || d==null || At(d.cell)!=d) return false;
            Block cost=Cost(d.kind);
            if (!owner.Workshop.Unlimited(cost) && !owner.Workshop.Collect(cost)) return false;
            for (int i=-1;i<d.Height;i++) locks.Remove(d.cell+Vector3Int.up*i);
            at.Remove(d.cell);
            pieces.Remove(d);
            Resolve();
            owner.CheckSelection();
            return true;
        }
        public static bool Occupied(Device d,Vector3 feet) =>
            Abs(feet.x-d.cell.x-.5f)<.82f && Abs(feet.z-d.cell.z-.5f)<.82f &&
            feet.y<d.cell.y+2 && feet.y+Explorer.Tall>d.cell.y;

        // Only gears relay power. A consumer shared by two lines cannot feed the second line.
        public void Resolve()
        {
            var pending=new Queue<Device>();
            foreach (var d in pieces)
            {
                d.powered=d.kind==Mechanism.Lever && d.on;
                if (d.powered) pending.Enqueue(d);
            }
            while (pending.Count>0)
            {
                var source=pending.Dequeue();
                for (int i=0;i<4;i++)
                {
                    var next=At(source.cell+Valley.Facing(i));
                    if (next==null || next.powered || next.kind==Mechanism.Lever) continue;
                    next.powered=true;
                    if (next.kind==Mechanism.Gate) next.open=true;
                    if (next.kind==Mechanism.Gear) pending.Enqueue(next);
                }
            }
        }
        public Device Track(Device from,Device previous,Vector3 view)
        {
            Device best=null;
            float score=-2;
            for (int i=0;i<4;i++)
            {
                Vector3Int delta=Valley.Facing(i);
                var next=At(from.cell+delta);
                if (next==null || next==previous || next.kind!=Mechanism.Rail) continue;
                float alignment=Vector3.Dot(view,delta);
                if (alignment>score) { best=next; score=alignment; }
            }
            return best;
        }
    }
}
