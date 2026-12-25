using System;

namespace Valcraft
{
    public enum BondAction { Pet, Play, Treat }
    public enum DragonTemperament { Gentle, Playful, Curious, Brave }

    // Optional, additive progression. Growth, flight training, recharge and powers stay independent.
    public static class DragonBond
    {
        public const int Maximum=100;
        public const float InteractionDelay=18, DistanceLimit=5000;
        static readonly DragonTemperament[] Temperaments={
            DragonTemperament.Gentle,DragonTemperament.Brave,DragonTemperament.Gentle,DragonTemperament.Curious,
            DragonTemperament.Playful,DragonTemperament.Gentle,DragonTemperament.Curious,DragonTemperament.Brave,
            DragonTemperament.Brave,DragonTemperament.Curious,DragonTemperament.Playful,
            DragonTemperament.Gentle,DragonTemperament.Curious,DragonTemperament.Brave
        };
        static readonly Block[] Favorites={Block.Apple,Block.Tomato,Block.Carrot,Block.Wheat,
            Block.Apple,Block.Carrot,Block.Wheat,Block.Tomato,Block.Tomato,Block.Carrot,Block.Apple,
            Block.Apple,Block.Wheat,Block.Tomato};
        static int BreedIndex(int breed) => (uint)breed<Dragon.Species?breed%14:0;
        public static DragonTemperament Temperament(int breed) => breed==Dragon.Chapard?DragonTemperament.Playful:Temperaments[BreedIndex(breed)];
        public static Block Favorite(int breed) => breed==Dragon.Chapard?Block.Apple:Favorites[BreedIndex(breed)];
        public static int Level(int points) => points>=80?3:points>=50?2:points>=20?1:0;
        public static bool Unlocked(Dragon d,int accessory) => d.Hatched && accessory>=0 && accessory<=Level(d.bond);
        static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        static int Bound(int value,int max) => Math.Max(0,Math.Min(max,value));
        static float Bound(float value,float max) => Finite(value)?Math.Max(0,Math.Min(max,value)):0;
        public static void Normalize(Dragon d)
        {
            d.crest=Bound(d.crest,4);
            if (!d.Hatched || (uint)d.homeGift>2) d.homeGift=0;
            d.bond=Bound(d.bond,Maximum);
            d.bondCooldown=Bound(d.bondCooldown,InteractionDelay);
            d.bondMeters=Bound(d.bondMeters,DistanceLimit);
            d.bondActions=Bound(d.bondActions,999);
            d.bondPowers=Bound(d.bondPowers,999);
            if (!d.Hatched)
            {
                d.bond=d.bondActions=d.bondPowers=d.bondAccessory=0;
                d.bondCooldown=d.bondMeters=0;
            }
            if (!Unlocked(d,d.bondAccessory)) d.bondAccessory=0;
        }
        public static void Advance(Dragon d,float seconds)
        {
            if (Finite(seconds) && seconds>0 && d.bondCooldown>0)
                d.bondCooldown=Math.Max(0,d.bondCooldown-seconds);
        }
        public static bool CanInteract(Dragon d,BondAction action,bool riding,Block food)
        {
            if (!d.Hatched || riding || d.bondCooldown>0 || (uint)action>2) return false;
            return action!=BondAction.Treat || d.Adult &&
                (food==Block.Apple || food==Block.Tomato || food==Block.Carrot || food==Block.Wheat);
        }
        public static int Gain(int breed,BondAction action,Block food)
        {
            switch (action)
            {
                case BondAction.Pet: return Temperament(breed)==DragonTemperament.Gentle?7:5;
                case BondAction.Play: return Temperament(breed)==DragonTemperament.Playful || Temperament(breed)==DragonTemperament.Curious?8:6;
                case BondAction.Treat: return food==Favorite(breed)?10:7;
                default: return 0;
            }
        }
        static void Reward(Dragon d,int points) => d.bond=Math.Min(Maximum,d.bond+points);
        public static bool Interact(Dragon d,int breed,BondAction action,bool riding,Block food=Block.Air)
        {
            if (!CanInteract(d,action,riding,food)) return false;
            Reward(d,Gain(breed,action,food));
            d.bondActions=Math.Min(999,d.bondActions+1);
            d.bondCooldown=InteractionDelay;
            return true;
        }
        public static void Meal(Dragon d) { if (d.Hatched) Reward(d,3); }
        public static void Power(Dragon d,int breed)
        {
            if (!d.Adult) return;
            d.bondPowers=Math.Min(999,d.bondPowers+1);
            Reward(d,Temperament(breed)==DragonTemperament.Brave?3:2);
        }
        // Only actual displacement from Explorer.Step is counted, never teleportation or camera movement.
        public static void Fly(Dragon d,float distance)
        {
            if (!d.Adult || !Finite(distance) || distance<=0) return;
            int previous=(int)(d.bondMeters/100);
            d.bondMeters=Math.Min(DistanceLimit,d.bondMeters+distance);
            int earned=(int)(d.bondMeters/100)-previous;
            if (earned>0) Reward(d,2*earned);
        }
        public static bool Equip(Dragon d,int accessory)
        {
            if (!Unlocked(d,accessory)) return false;
            d.bondAccessory=accessory;
            return true;
        }
    }
}
