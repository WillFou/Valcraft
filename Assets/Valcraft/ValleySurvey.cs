using System;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Valcraft
{
    // Compiled alongside the Player's checks. No survey runs during normal play.
    internal static class ValleySurvey
    {
        public static void CheckHome(Valley land)
        {
            void Check(bool success,string what,int x,int z)
            {
                if (!success) throw new InvalidOperationException(
                    $"Lowlands {land.Seed}, {what} at X={x}, Z={z}");
            }

            var home=land.StartCell;
            var meadow=land.MeadowCentre;
            for (int dx=-32;dx<32;dx++)
            for (int dz=-32;dz<32;dz++)
            {
                int x=meadow.x+dx,z=meadow.y+dz;
                int a=x-home.x,b=z-home.y;
                Check(a*a+b*b<=200*200 && land.GroundTop(x,z)==25 && !land.Wet(x,z) &&
                    land.Get(x,25,z)==Block.Meadow && land.Get(x,24,z)==Block.Soil &&
                    !land.IsLocked(new Vector3Int(x,26,z)), "open meadow",x,z);
            }
            // Check every step, including the lateral moves in the bend.
            int last=home.y;
            for (int x=home.x;x>=meadow.x;x--)
            {
                int next=RoundToInt(land.MeadowPath(x));
                for (int z=Min(last,next);z<=Max(last,next);z++)
                    Check(land.Get(x,25,z)==Block.Meadow && land.Get(x,26,z)==Block.Air &&
                        land.Get(x,27,z)==Block.Air && !land.Wet(x,z),"walk to meadow",x,z);
                last=next;
            }
            var wood=land.StarterWood;
            int trunks=0;
            for (int x=wood.x-12;x<=wood.x+12;x++)
            for (int z=wood.y-12;z<=wood.y+12;z++)
                if (land.Get(x,26,z)==Block.Cedar) trunks++;
            Check(trunks>=12,"nearby wood",wood.x,wood.y);
            var peak=land.NorthPeak;
            Check(land.Relief(peak.x,peak.y)>=53,"ridge",peak.x,peak.y);
            var bank=land.FishingBank;
            int previousX=home.x,lastHeight=25;
            for (int z=home.y;z>=bank.y;z--)
            {
                int next=RoundToInt(Lerp(home.x,bank.x,(float)(home.y-z)/(home.y-bank.y)));
                for (int x=previousX;x<=next;x++)
                {
                    int h=land.Relief(x,z);
                    Check(Abs(h-lastHeight)<=1 && !land.Wet(x,z) &&
                        land.Get(x,h,z)!=Block.Air && land.Get(x,h+1,z)==Block.Air &&
                        land.Get(x,h+2,z)==Block.Air,"path to north bank",x,z);
                    lastHeight=h;
                }
                previousX=next;
            }
            Check(land.Get(bank.x,17,bank.y)==Block.Sand && land.Get(bank.x,18,bank.y)==Block.Air &&
                land.Get(bank.x,19,bank.y)==Block.Air && !land.Wet(bank.x,bank.y) &&
                land.Navigable(new Vector3(bank.x+.5f,Valley.Sea,bank.y-5.5f)),
                "fishing from north bank",bank.x,bank.y);
        }

        // Radius is expressed in samples. Exclude windows that cross the boundary.
        public static double Flat(byte[] height,int width,int radius)
        {
            bool Fits(int x,int z)
            {
                int min=96,max=0;
                for (int i=z-radius;i<=z+radius;i++)
                for (int k=i*width+x-radius;k<=i*width+x+radius;k++)
                {
                    int h=height[k];
                    if (h<Valley.Sea-1) return false;
                    if (h<min) min=h;
                    if (h>max) max=h;
                    if (max-min>4) return false;
                }
                return true;
            }
            int count=0;
            for (int z=radius;z<width-radius;z++)
            for (int x=radius;x<width-radius;x++)
                if (Fits(x,z)) count++;
            return count*100.0/((width-2*radius)*(width-2*radius));
        }

        public static string Measure(Valley land)
        {
            const int step=4, width=Valley.OldSize/step;
            var map=new byte[width*width];
            int wet=0,local=0,flooded=0;
            var counts=new int[9];
            for (int z=Valley.OldMin,i=0;z<Valley.OldLimit;z+=step)
            for (int x=Valley.OldMin;x<Valley.OldLimit;x+=step,i++)
            {
                int h=land.Relief(x,z,out var type);
                map[i]=(byte)h;
                counts[(int)type]++;
                if (h<Valley.Sea-1) wet++;
                int a=x-land.StartCell.x,b=z-land.StartCell.y;
                if (a*a+b*b<=200*200) { local++; if (h<Valley.Sea-1) flooded++; }
            }
            double share=wet*100.0/map.Length, near=flooded*100.0/local;
            double plains=100.0*counts[(int)Valley.Landscape.Plain]/map.Length;
            double valleys=100.0*counts[(int)Valley.Landscape.ValleyFloor]/map.Length;
            double f17=Flat(map,width,2),f33=Flat(map,width,4),f49=Flat(map,width,6);
            string result=$"LOWLANDS {land.Seed} water={share:F2}% water200={near:F2}% "+
                $"plains={plains:F2}% valleys={valleys:F2}% flat17={f17:F2}% flat33={f33:F2}% flat49={f49:F2}%";
            // Broad per-seed bounds: the design targets apply to the mean of many worlds.
            if (near>10 || share<6 || share>25 || plains+valleys<26 || f33<5 || f49<1)
                throw new InvalidOperationException(result);
            return result;
        }
    }
}
