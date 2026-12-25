using UnityEngine;

namespace Valcraft
{
    // One stable slot per rescue. The original 28 indices (and their parents) never change.
    internal static class Adoptions
    {
        internal static bool FamilyReady(Progress s)
        {
            if (s.heaven==null || !s.heaven.opened || s.heaven.restored!=127 ||
                s.dragon==null || !s.dragon.Adult || s.companions==null ||
                s.companions.Length<Dragon.FirstRescue-1) return false;
            for (int i=0;i<Dragon.FirstRescue-1;i++)
                if (s.companions[i]==null || !s.companions[i].Adult) return false;
            return true;
        }

        internal static bool CanStart(Progress s) => FamilyReady(s) && !s.heaven.Rescue && !s.heaven.FinalRelay;

        internal static bool Start(Progress s,Valley world)
        {
            if (!CanStart(s) || world.Layout!=s.heaven.layout) return false;
            var q=s.heaven;
            q.extraRescues=true;
            q.gates=q.echoes=q.escort=q.rescues=0;
            q.guided=true;
            world.EnableHavens();
            return true;
        }

        // Old saves only have a completed prefix in heaven.rescues. Replaying a load must
        // never reset a name, a meal, a roost, a bond or a champion's training.
        internal static void Synchronize(Progress s,Valley world)
        {
            if (s.companions==null || s.companions.Length<Dragon.Species-1)
                System.Array.Resize(ref s.companions,Dragon.Species-1);
            NoirecimeQuest.Restore(s);
            var q=s.heaven;
            // Older saves with Iris already in their collection keep the finale completed.
            if (q.Realms && q.restored==127 && s.companions[26]!=null && s.companions[26].found)
            {
                q.relay=SkyQuest.RelayLength;
                q.colours=7;
            }
            if (q.Rescue) world.EnableHavens();
            int completed=q.Rescue && q.restored==127 ? Mathf.Clamp(q.rescues,0,Valley.Isles) : 0;
            for (int i=0;i<Valley.Isles;i++)
            {
                int slot=Dragon.FirstRescue-1+i;
                var d=s.companions[slot];
                if (i>=completed)
                {
                    if (d==null || d.found) s.companions[slot]=new Dragon();
                    continue;
                }
                if (d==null || !d.found)
                    d=s.companions[slot]=new Dragon { found=true, age=Dragon.HatchTime };
                d.age=Dragon.HatchTime;
                d.meals=Mathf.Clamp(d.meals,0,3);
            }
            if (completed==Valley.Isles)
            {
                world.RevealOrigins();
                if (!q.nestsOffered)
                {
                    for (int i=0;i<Valley.Isles;i++)
                    {
                        var d=s.companions[Dragon.FirstRescue-1+i];
                        var pos=world.OriginNest(i);
                        if (d.roost.y==0 && world.Get(pos)==Block.Roost && !Occupied(s,pos))
                            d.roost=pos;
                    }
                    // If the player later removes a nest or moves its occupant, respect that choice.
                    q.nestsOffered=true;
                }
            }
        }

        static bool Occupied(Progress s,Vector3Int p)
        {
            if (s.dragon.roost==p) return true;
            foreach (var d in s.companions) if (d!=null && d.found && d.roost==p) return true;
            return false;
        }

        internal static bool Unlocked(Progress s) =>
            s.heaven.Rescue && s.heaven.restored==127 && s.heaven.rescues==Valley.Isles;

        // Entries 0 and 1 are home and Origins, then seven islands and seven havens.
        public const int Portals=2+2*Valley.Isles;
        internal static bool Destination(Progress s,Valley world,int index,out Vector3 target)
        {
            target=default;
            if (!Unlocked(s) || world.Layout!=s.heaven.layout || !world.OriginsVisible ||
                (uint)index>=Portals) return false;
            if (index==0)
            {
                target=s.championHome ? new Vector3(world.MeadowCentre.x+.5f,26.01f,world.MeadowCentre.y-21.5f)
                    : world.Spawn;
            }
            else if (index==1) target=(Vector3)world.Origins+new Vector3(.5f,1,-17.5f);
            else
            {
                int i=(index-2)%Valley.Isles;
                bool haven=index>=2+Valley.Isles;
                if (haven ? i>=s.heaven.rescues : !s.heaven.Alive(i)) return false;
                target=(Vector3)(haven?world.Outposts[i]:world.Peaks[i])+new Vector3(.5f,1,.5f);
            }
            return true;
        }

        // The player remains in the saddle. Check the arrival column again at the moment of travel.
        internal static bool Arrival(Progress s,Valley world,Explorer rider,int index,out Vector3 place)
        {
            place=default;
            if (!Destination(s,world,index,out var target)) return false;
            int first=index==0 ? 2 : index==1 ? 7 : 20;
            for (int dy=first;dy<=first+24;dy++)
            {
                Vector3 p=target+Vector3.up*dy;
                if (p.y>Valley.Height+8) break;
                if (rider.Blocked(p) || rider.Blocked(p+Vector3.up*2)) continue;
                place=p;
                return true;
            }
            return false;
        }
    }
}
