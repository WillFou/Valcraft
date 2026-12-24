using System;
using System.IO;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Valcraft;
using UnityEngine;
using static Valcraft.Valley;

internal static class Program
{
    static double[] Survey(int seed,int stride,string export)
    {
        var world=new Valley(seed:seed);
        int width=OldSize/stride;
        byte[] heights=new byte[width*width];
        var terrain=new int[9];
        var climate=new int[6];
        int wet=0,local=0,flooded=0;
        for (int z=OldMin,i=0;z<OldLimit;z+=stride)
        for (int x=OldMin;x<OldLimit;x+=stride,i++)
        {
            int h=world.Relief(x,z,out var type);
            terrain[(int)type]++;
            if (((int)type<=2)!=(h<Sea-1)) throw new Exception("Inconsistent water mask");
            if (h<3 || h>95) throw new Exception("Invalid terrain height");
            heights[i]=(byte)h;
            climate[world.Region(x,z)+1]++;
            if (h<Sea-1) wet++;
            int dx=x-world.StartCell.x,dz=z-world.StartCell.y;
            if (dx*dx+dz*dz<=200*200) { local++; if (h<Sea-1) flooded++; }
        }
        if (export!=null)
        {
            File.WriteAllBytes(Path.Combine(export,seed+".raw"),heights);
            var markers=new[]{world.StartCell,world.Bay}.Concat(world.Centers).ToList();
            markers.Add(world.MeadowCentre);
            markers.Add(world.FishingPond);
            File.WriteAllLines(Path.Combine(export,seed+".csv"),markers.Select(p=>p.x+","+p.y));
        }
        return new[]{100.0*wet/heights.Length,100.0*flooded/local}
            .Concat(terrain.Concat(climate).Select(n=>n*100.0/heights.Length))
            .Concat(new[]{8,16,24}.Select(r=>ValleySurvey.Flat(heights,width,r/stride))).ToArray();
    }
    static string Csv(double[] values) => string.Join(",",values.Select(x=>x.ToString("F4",CultureInfo.InvariantCulture)));
    static void Main(string[] args)
    {
        if (args.Length==2 && args[0]=="--homes")
        {
            int number=int.Parse(args[1]);
            if (number<=0) throw new ArgumentOutOfRangeException(nameof(number));
            Parallel.For(1,number+1,new ParallelOptions{MaxDegreeOfParallelism=4},seed=>
                ValleySurvey.CheckHome(new Valley(seed:seed)));
            Console.WriteLine($"PASS {number} starting areas");
            return;
        }
        int count=args.Length==0?50:int.Parse(args[0]);
        int stride=args.Length<2?4:int.Parse(args[1]);
        string export=args.Length>2?args[2]:null;
        if (stride!=1 && stride!=2 && stride!=4 && stride!=8) throw new ArgumentException("Stride must divide 8.");
        if (export!=null) Directory.CreateDirectory(export);
        int[] seeds=args.Length>3?args.Skip(3).Select(int.Parse).ToArray():Enumerable.Range(1,count).ToArray();
        if (seeds.Length==0 || seeds.Any(s=>s==0)) throw new ArgumentException("Use nonzero seeds.");
        var values=new double[seeds.Length][];
        Parallel.For(0,seeds.Length,new ParallelOptions{MaxDegreeOfParallelism=6},i=>values[i]=Survey(seeds[i],stride,export));
        Console.WriteLine("seed,water,water200,lake,river,sea,shore,plain,valley,hill,mountain,summit,temperate,desert,volcanic,snow,forest,tropical,flat17,flat33,flat49");
        for (int i=0;i<values.Length;i++) Console.WriteLine(seeds[i]+","+Csv(values[i]));
        double[] mean=Enumerable.Range(0,values[0].Length).Select(j=>values.Average(t=>t[j])).ToArray();
        Console.WriteLine("mean,"+Csv(mean));
        if (args.Length==0)
        {
            TerrainTests.Run();
            // Targets are ensemble means, with free variation between seeds.
            double[] targets={5,4,6,5,30,15,25,8,2,55,8,4,12,15,6};
            for (int j=0;j<targets.Length;j++)
                if (Math.Abs(mean[j+2]-targets[j])>1.5)
                    throw new Exception("Distribution outside tolerance at index "+j);
            if (Math.Abs(mean[0]-15)>1 || values.Any(t=>t[1]>10) ||
                mean[17]<30 || mean[18]<12 || mean[19]<5) throw new Exception("Survey outside acceptance limits");
        }
    }
}
