using System;

namespace Valcraft
{
    // Presentation only. No Unity random state, world edits, saved fields or gameplay clock changes.
    internal enum WeatherKind { Clear, Rain, Storm, Snow, Sand, Ash }
    internal enum WeatherChoice { Auto, Off, Rain, Storm, Snow, Sand, Ash }

    internal static class WeatherClimate
    {
        internal const double Period=120;
        internal static WeatherKind At(int seed,int region,double seconds)
        {
            if (double.IsNaN(seconds) || double.IsInfinity(seconds) || seconds<0) seconds=0;
            int cycle=(int)(Math.Floor(seconds/Period)%1000000);
            double phase=seconds%Period;
            // Every session has a calm introduction; later intervals may remain clear.
            uint roll=Hash(seed,region,cycle);
            if (phase<28 || phase>=82 || (cycle!=0 && roll%5==0)) return WeatherKind.Clear;
            switch(region)
            {
                case 0: return WeatherKind.Sand;
                case 1: return WeatherKind.Ash;
                case 2: return WeatherKind.Snow;
                // The tropical biome sees storms more often than the temperate valley.
                case 4: return roll%2==0 ? WeatherKind.Storm : WeatherKind.Rain;
                default: return roll%4==0 ? WeatherKind.Storm : WeatherKind.Rain;
            }
        }
        internal static WeatherKind Resolve(WeatherChoice choice,int seed,int region,double seconds)
        {
            if (choice==WeatherChoice.Auto) return At(seed,region,seconds);
            if ((int)choice>=(int)WeatherChoice.Rain && (int)choice<=(int)WeatherChoice.Ash) return (WeatherKind)((int)choice-1);
            return WeatherKind.Clear;
        }
        static uint Hash(int seed,int region,int cycle)
        {
            unchecked
            {
                uint h=(uint)seed ^ ((uint)(region+2)*0x9E3779B9u) ^ ((uint)(cycle+1)*0x85EBCA6Bu);
                h^=h>>16; h*=0x7FEB352Du; h^=h>>15; h*=0x846CA68Bu; h^=h>>16;
                return h;
            }
        }
    }
}
