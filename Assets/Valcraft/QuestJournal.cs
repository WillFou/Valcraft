using System;

namespace Valcraft
{
    // Stable IDs are persisted as bits. Never reorder or reuse an existing ID.
    public enum QuestId { Treasure, TwoBiomes, AllBiomes, FirstSeal, ThreeSeals, Harvest, Place, Craft, Plan, Hatch, Friend, Flight, Powers }
    public enum QuestEvent { Harvest, Place, Craft, Plan }

    [Serializable]
    public sealed class QuestProgress
    {
        public int harvested, placed, crafted, plans;
        public int completed, claimed;
        public int tracked; // zero = no tracked quest, otherwise stable ID + 1
    }

    public sealed class QuestDefinition
    {
        public readonly QuestId Id;
        public readonly int Category, Target, RewardCount;
        public readonly string Name, Hint;
        public readonly Block Reward;
        public QuestDefinition(QuestId id,int category,string name,string hint,int target,Block reward,int count)
        {
            Id=id; Category=category; Name=name; Hint=hint; Target=target; Reward=reward; RewardCount=count;
        }
        public int Bit => 1<<(int)Id;
    }

    public static class QuestJournal
    {
        public const int Count=13;
        const int Mask=(1<<Count)-1;
        public static readonly QuestDefinition[] Catalog={
            new(QuestId.Treasure,0,"Un trésor du Val","Ouvre un coffre au trésor de la vallée.",1,Block.Lantern,3),
            new(QuestId.TwoBiomes,0,"L’appel du grand monde","Visite deux biomes sur une carte aléatoire.",2,Block.Apple,4),
            new(QuestId.AllBiomes,0,"Aux cinq horizons","Visite les cinq biomes de ton monde.",5,Block.Diamond,1),
            new(QuestId.FirstSeal,0,"Un secret retrouvé","Obtiens un sceau d’expédition [L].",1,Block.Lantern,4),
            new(QuestId.ThreeSeals,0,"Collectionneur de sceaux","Obtiens trois sceaux d’expédition.",3,Block.Amethyst,2),
            new(QuestId.Harvest,1,"Premiers matériaux","Récolte vingt blocs, à la main ou avec un outil.",20,Block.Pavers,8),
            new(QuestId.Place,1,"Les mains du bâtisseur","Pose vingt objets à la main ou avec un outil.",20,Block.Window,4),
            new(QuestId.Craft,1,"Apprenti artisan","Réussis trois fabrications à l’atelier [E].",3,Block.Lantern,4),
            new(QuestId.Plan,1,"Architecte du Val","Construis un modèle du catalogue [O].",1,Block.Bookshelf,2),
            new(QuestId.Hatch,2,"Une nouvelle amitié","Fais éclore un dragon [J].",1,Block.Apple,3),
            new(QuestId.Friend,2,"Compagnons de cœur","Atteins 20 points de complicité avec un dragon.",20,Block.Carrot,5),
            new(QuestId.Flight,2,"Les ailes du Val","Parcours 250 m en selle avec un même dragon.",250,Block.Sapphire,1),
            new(QuestId.Powers,2,"Un peu de magie","Réussis trois pouvoirs avec un même dragon.",3,Block.Ruby,1)
        };

        public static bool ValidId(int id) => (uint)id<Count;
        public static QuestProgress Ensure(Progress state) => state.quests ??= new QuestProgress();
        public static void Normalize(Progress state)
        {
            var q=Ensure(state);
            q.harvested=Math.Clamp(q.harvested,0,20);
            q.placed=Math.Clamp(q.placed,0,20);
            q.crafted=Math.Clamp(q.crafted,0,3);
            q.plans=Math.Clamp(q.plans,0,1);
            q.claimed=Math.Max(0,q.claimed)&Mask;
            q.completed=(Math.Max(0,q.completed)|q.claimed)&Mask;
            if (!ValidId(q.tracked-1) || !Available(state,Catalog[q.tracked-1]) || (q.claimed&Catalog[q.tracked-1].Bit)!=0)
                q.tracked=0;
        }

        static int Bits(int value,int mask)
        {
            int total=0;
            for (int v=value&mask;v!=0;v&=v-1) total++;
            return total;
        }
        static int Sites(Progress s,bool collected)
        {
            int mask=0;
            if (s.expeditions!=null) foreach (var e in s.expeditions)
                if (e!=null && e.Valid && (!collected || e.collected)) mask|=1<<e.kind;
            return Bits(mask,(1<<ExpeditionSite.Kinds)-1);
        }
        public static bool Available(Progress s,QuestDefinition d) => d.Id switch {
            QuestId.Treasure=>s.adventureMode,
            QuestId.TwoBiomes or QuestId.AllBiomes=>s.worldSeed!=0,
            QuestId.FirstSeal=>Sites(s,false)>=1,
            QuestId.ThreeSeals=>Sites(s,false)>=3,
            _=>true
        };
        public static string UnavailableHint(QuestDefinition d) => d.Id switch {
            QuestId.Treasure=>"Réservé au mode Aventure.",
            QuestId.TwoBiomes or QuestId.AllBiomes=>"Nécessite un monde avec une graine aléatoire.",
            _=>"Pas assez de lieux d’expédition dans ce monde."
        };

        static int DragonMetric(Dragon d,QuestId id)
        {
            if (d==null || !d.Hatched) return 0;
            if (id==QuestId.Hatch) return 1;
            if (id==QuestId.Friend) return Math.Clamp(d.bond,0,100);
            if (id==QuestId.Powers) return Math.Max(0,d.bondPowers);
            if (id!=QuestId.Flight || !d.Adult) return 0;
            float meters=Math.Max(FiniteMeters(d.flight),FiniteMeters(d.bondMeters));
            return (int)Math.Clamp(meters,0,250);
        }
        static float FiniteMeters(float value) => float.IsNaN(value) || float.IsInfinity(value)?0:Math.Max(0,value);
        static int BestDragon(Progress s,QuestId id)
        {
            int best=DragonMetric(s.dragon,id);
            if (s.companions!=null) foreach (var d in s.companions) best=Math.Max(best,DragonMetric(d,id));
            return best;
        }
        public static bool Claimed(Progress s,QuestDefinition d) => ((s.quests?.claimed??0)&d.Bit)!=0;
        public static int Value(Progress s,QuestDefinition d)
        {
            if (!Available(s,d)) return 0;
            var q=s.quests;
            if (((q?.completed??0)&d.Bit)!=0) return d.Target;
            int value=d.Id switch {
                QuestId.Treasure=>Bits(s.discoveries,7),
                QuestId.TwoBiomes or QuestId.AllBiomes=>Bits(s.visited,31),
                QuestId.FirstSeal or QuestId.ThreeSeals=>Sites(s,true),
                QuestId.Harvest=>q?.harvested??0,
                QuestId.Place=>q?.placed??0,
                QuestId.Craft=>q?.crafted??0,
                QuestId.Plan=>q?.plans??0,
                _=>BestDragon(s,d.Id)
            };
            return Math.Clamp(value,0,d.Target);
        }
        public static bool Ready(Progress s,QuestDefinition d) => Available(s,d) && !Claimed(s,d) && Value(s,d)>=d.Target;

        // Observations are monotone and recorded in the same Progress object as the world and bag.
        public static bool Observe(Progress s)
        {
            var q=Ensure(s);
            int before=q.completed;
            foreach (var d in Catalog) if (Available(s,d) && Value(s,d)>=d.Target) q.completed|=d.Bit;
            return q.completed!=before;
        }
        static int Add(int value,int amount,int max) => Math.Clamp(value,0,max)+Math.Min(amount,max-Math.Clamp(value,0,max));
        public static void Record(Progress s,QuestEvent evt,int amount=1)
        {
            if (amount<=0) return;
            var q=Ensure(s);
            switch (evt)
            {
                case QuestEvent.Harvest: q.harvested=Add(q.harvested,amount,20); break;
                case QuestEvent.Place: q.placed=Add(q.placed,amount,20); break;
                case QuestEvent.Craft: q.crafted=Add(q.crafted,amount,3); break;
                case QuestEvent.Plan: q.plans=Add(q.plans,amount,1); break;
            }
        }
        public static bool Track(Progress s,int id)
        {
            if (!ValidId(id) || !Available(s,Catalog[id]) || Claimed(s,Catalog[id])) return false;
            var q=Ensure(s);
            q.tracked=q.tracked==id+1?0:id+1;
            return true;
        }
        public static bool TryClaim(Progress s,Workshop bag,int id)
        {
            if (!ValidId(id)) return false;
            var d=Catalog[id];
            if (!Ready(s,d) || !bag.TryGrantQuestReward(s,d.Reward,d.RewardCount)) return false;
            var q=Ensure(s);
            q.completed|=d.Bit; q.claimed|=d.Bit;
            if (q.tracked==id+1) q.tracked=0;
            return true;
        }
        public static int Total(Progress s,bool claimedOnly=false)
        {
            int n=0;
            foreach (var d in Catalog) if (Available(s,d) && (!claimedOnly || Claimed(s,d))) n++;
            return n;
        }
    }
}
