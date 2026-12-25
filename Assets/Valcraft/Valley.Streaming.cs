using UnityEngine;

namespace Valcraft
{
    public sealed partial class Valley
    {
        // Copy immutable placement decisions on the game thread. Each geometry worker
        // rebuilds its OWN generator, roads, town models, dictionaries and FIFO pages.
        // Changes and styled blocks are never read from a live save by a worker.
        internal sealed class StreamSeed
        {
            readonly int seed;
            readonly SkyLayout layout;
            readonly int[] towns;
            readonly Vector3Int noirecime;
            readonly bool havens,origins;
            readonly long[] occupied;
            internal StreamSeed(Valley land)
            {
                seed=land.Seed;
                layout=land.Layout;
                towns=land.settlementsEnabled?land.TownCells():null;
                noirecime=land.Noirecime;
                havens=land.HasHavens;
                origins=land.OriginsVisible;
                occupied=new long[land.savedFootprints.Count];
                land.savedFootprints.CopyTo(occupied);
            }
            internal bool Matches(Valley land)=>havens==land.HasHavens && origins==land.OriginsVisible;
            internal Valley Open()
            {
                var copy=new Valley(seed:seed,layout:layout,townCells:towns,settlements:towns!=null);
                copy.Noirecime=noirecime;
                copy.pageLimit=384;
                foreach(long p in occupied) copy.savedFootprints.Add(p);
                if(havens) copy.EnableHavens();
                if(origins) copy.RevealOrigins();
                return copy;
            }
        }
    }
}
