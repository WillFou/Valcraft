using System.Collections.Generic;
using UnityEngine;

namespace Valcraft
{
    public sealed partial class ChunkMesh
    {
        // Only sectors changing representation need a property block. Their
        // old mesh stays resident until its replacement has complete coverage.
        sealed class Transition
        {
            internal float amount;
            internal bool leaving;
        }
        const float BlendSeconds=.72f;
        readonly Dictionary<Vector2Int,Transition> transitions=new();
        readonly List<Vector2Int> settled=new();
        readonly MaterialPropertyBlock blend=new();
        static readonly int Cut=Shader.PropertyToID("_ValSectorCut");
        double lastBlend;
        internal int TransitionCount=>transitions.Count;

        void BeginTransition(Vector2Int key)
        {
            transitions[key]=new Transition();
            Strength(key,0);
        }

        bool Retire(Vector2Int key)
        {
            if(!horizon.Available(key) || horizon.Distance<=128 ||
                Range(key-center)>radius+9) return false;
            if(!transitions.TryGetValue(key,out var f))
            {
                transitions[key]=f=new Transition{amount=1};
                Strength(key,1);
                horizon.Changed(key);
            }
            f.leaving=true;
            return true;
        }

        void Resume(Vector2Int key)
        {
            if(transitions.TryGetValue(key,out var f)) f.leaving=false;
        }

        void Strength(Vector2Int key,float amount)
        {
            float t=amount*amount*(3-2*amount);
            blend.SetFloat(Cut,1-t);
            owners[active[key]].SetPropertyBlock(blend);
            if(wetMeshes.TryGetValue(key,out var wet)) owners[wet].SetPropertyBlock(blend);
            horizon.Blend(key,t);
        }

        void ClearTransitions()
        {
            transitions.Clear();
            lastBlend=Time.realtimeSinceStartupAsDouble;
        }

        void AdvanceTransitions(bool fill)
        {
            double now=Time.realtimeSinceStartupAsDouble;
            float dt=Mathf.Clamp((float)(now-lastBlend),0,.1f)/BlendSeconds;
            lastBlend=now;
            if(transitions.Count==0) return;
            settled.Clear();
            foreach(var pair in transitions)
            {
                var key=pair.Key;
                var f=pair.Value;
                f.amount=Mathf.Clamp01(f.amount+(f.leaving?-dt:dt));
                if(fill || !horizon.Available(key) || Range(key-center)<=4 ||
                    (f.leaving?f.amount<=0:f.amount>=1)) settled.Add(key);
                else Strength(key,f.amount);
            }
            foreach(var key in settled)
            {
                if(transitions[key].leaving) { Remove(key);continue; }
                owners[active[key]].SetPropertyBlock(null);
                if(wetMeshes.TryGetValue(key,out var wet)) owners[wet].SetPropertyBlock(null);
                transitions.Remove(key);
                horizon.Unblend(key);
                horizon.Changed(key);
            }
        }
    }
}
