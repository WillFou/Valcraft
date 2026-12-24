using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Valcraft
{
    // Reusable broad-phase index for the voxel lighting formula. Only skips zero-contribution sources.
    internal sealed class LightBands
    {
        const int BandHeight=8;
        readonly List<int>[] bands=new List<int>[Valley.Height/BandHeight+2];
        internal LightBands()
        {
            for (int i=0;i<bands.Length;i++) bands[i]=new List<int>();
        }
        int Band(float y) => Clamp(FloorToInt(y/BandHeight),0,bands.Length-1);
        internal void Build(List<(Vector3 center,Vector3 color,bool warm)> sources)
        {
            foreach (var band in bands) band.Clear();
            for (int i=0;i<sources.Count;i++)
            {
                float y=sources[i].center.y;
                for (int b=Band(y-5);b<=Band(y+5);b++) bands[b].Add(i);
            }
        }
        internal Vector3 At(Vector3 vertex,List<(Vector3 center,Vector3 color,bool warm)> sources)
        {
            var light=Vector3.zero;
            foreach (int i in bands[Band(vertex.y)])
            {
                var source=sources[i];
                float f=1-(vertex-source.center).sqrMagnitude/(source.warm ? 25 : 18);
                if (f>0) light=Vector3.Max(light,source.color*(f*f*(source.warm ? .72f : .38f)));
            }
            return light;
        }
        internal int Candidates(float y) => bands[Band(y)].Count;
    }
}
