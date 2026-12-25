using System.Collections.Generic;
using UnityEngine;
using Unity.Profiling;
using static Valcraft.Valley;

namespace Valcraft
{
    public sealed partial class ChunkMesh
    {
        Valley world;
        readonly TerrainGeometry direct=new();
        int radius=8;
        public int StreamRadius => radius;
        public void SetRadius(int requested)
        {
            int next=Mathf.Clamp(requested,8,32);
            if (radius==next) return;
            radius=next; dirtyPlan=true; anchored=false;
        }
        readonly Dictionary<Vector2Int,Mesh> active=new();
        readonly Stack<Mesh> pool=new();
        readonly List<Vector2Int> release=new();
        readonly Queue<Vector2Int> pending=new();
        readonly HorizonRenderer horizon;
        public int HorizonCount => horizon.Count;
        public int HorizonPending => horizon.Pending;
        internal bool Distant(int x,int z) => horizon.Covers(x,z);
        internal void SetViewDistance(int distance) => horizon.Distance=distance;
        internal void ReleaseHorizon()
        {
            ResetWork();
            foreach(var pair in owners) Object.Destroy(pair.Key);
            owners.Clear();
            horizon.Dispose();
        }
        readonly Transform root;
        readonly Material blocks,water;
        readonly Dictionary<Vector2Int,Mesh> wetMeshes=new();
        readonly Stack<Mesh> waterPool=new();
        Vector2Int center;
        static readonly ProfilerMarker StreamMarker=new ProfilerMarker("Valcraft.Chunks.Stream");
        static readonly ProfilerMarker RefreshMarker=new ProfilerMarker("Valcraft.Chunks.Refresh");
        static readonly ProfilerMarker BakeMarker=new ProfilerMarker("Valcraft.Chunks.Bake");
        public int Visible => active.Count;
        public int PendingCount => pending.Count+running.Count;
        public int TotalBakes { get; private set; }
        public int LastStreamBakes { get; private set; }
        public double LastBakeMs { get; private set; }
        public double PeakBakeMs { get; private set; }
        public double LastStreamMs { get; private set; }
        public double LastRefreshMs { get; private set; }
        public bool Ready => !dirtyPlan && PendingCount==0;
        public bool Loaded(int x,int z) => active.ContainsKey(new Vector2Int(x>>4,z>>4));

        public ChunkMesh(Valley valley, Transform parent, Material material,Material waterMaterial,bool immediate=false)
        {
            root=parent;
            horizon=new HorizonRenderer(root,active);
            blocks=material; water=waterMaterial;
            Load(valley,immediate);
        }

        public void Refresh(Vector3Int p) => Refresh(p,p);

        public void Load(Valley valley,bool immediate=false)
        {
            foreach(var key in active.Keys) horizon.ForgetEdge(key);
            horizon.Reset();
            world=valley;
            TotalBakes=LastStreamBakes=0;
            LastBakeMs=PeakBakeMs=LastStreamMs=LastRefreshMs=0;
            foreach (var mesh in active.Values) { Park(mesh,pool); }
            active.Clear();
            foreach (var mesh in wetMeshes.Values) { Park(mesh,waterPool); }
            wetMeshes.Clear();
            ResetWork();
            center=new Vector2Int(int.MinValue,int.MinValue);
            Stream(world.Spawn,immediate);
        }

        readonly Dictionary<Mesh,MeshRenderer> owners=new();
        Mesh Acquire(bool wet)
        {
            var free=wet?waterPool:pool;
            if(free.Count>0)
            {
                var ready=free.Pop();
                owners[ready].enabled=true;
                return ready;
            }
            var chunk=new GameObject(wet?"Eau du secteur":"Secteur");
            chunk.transform.SetParent(root,false);
            var renderer=chunk.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=wet?water:blocks;
            if(wet) renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            var mesh=chunk.AddComponent<MeshFilter>().sharedMesh=new Mesh { name=chunk.name };
            owners.Add(mesh,renderer);
            return mesh;
        }

        void Park(Mesh mesh,Stack<Mesh> free)
        {
            var renderer=owners[mesh];
            renderer.enabled=false;
            renderer.SetPropertyBlock(null);
            free.Push(mesh);
        }

        void Trim(Stack<Mesh> free,int keep)
        {
            for(int i=0;i<12 && free.Count>keep;i++)
            {
                var mesh=free.Pop();
                var renderer=owners[mesh];
                owners.Remove(mesh);
                Object.Destroy(mesh);
                Object.Destroy(renderer.gameObject);
            }
        }

        void Remove(Vector2Int key)
        {
            Park(active[key],pool);
            active.Remove(key);
            horizon.ForgetEdge(key);
            transitions.Remove(key);
            horizon.Unblend(key);
            horizon.Changed(key);
            if(wetMeshes.TryGetValue(key,out var wet))
            {
                Park(wet,waterPool);wetMeshes.Remove(key);
            }
        }

        void Install(Vector2Int key,TerrainGeometry data,bool fade)
        {
            active.Add(key,Acquire(false));
            Bake(key.x,key.y,data);
            if(fade && Range(key-center)>4 && horizon.Covers(key.x*Chunk,key.y*Chunk))
                BeginTransition(key);
            horizon.Changed(key);
        }

        void Bake(int cx,int cz,TerrainGeometry data=null)
        {
            using var marker=BakeMarker.Auto();
            double start=Time.realtimeSinceStartupAsDouble;
            var key=new Vector2Int(cx,cz);
            if(data==null)
            {
                direct.Build(world,key);
                data=direct;
            }
            data.StoreEdge(horizon,key);
            data.Upload(active[key]);
            wetMeshes.TryGetValue(key,out var wet);
            if(data.HasWater)
            {
                if(wet==null) wetMeshes[key]=wet=Acquire(true);
                data.UploadWater(wet);
                if(transitions.TryGetValue(key,out var f)) Strength(key,f.amount);
            }
            else if(wet!=null)
            {
                Park(wet,waterPool);wetMeshes.Remove(key);
            }
            LastBakeMs=(Time.realtimeSinceStartupAsDouble-start)*1000;
            PeakBakeMs=System.Math.Max(PeakBakeMs,LastBakeMs);
            TotalBakes++;
        }

        public void Stream(Vector3 focus,bool fill=false)
        {
            using var marker=StreamMarker.Auto();
            double start=Time.realtimeSinceStartupAsDouble;
            int before=TotalBakes;
            StreamCore(focus,fill);
            horizon.Tick(world,focus,fill);
            LastStreamBakes=TotalBakes-before;
            LastStreamMs=(Time.realtimeSinceStartupAsDouble-start)*1000;
        }

        public void Refresh(Vector3Int min, Vector3Int max)
        {
            using var marker=RefreshMarker.Auto();
            double start=Time.realtimeSinceStartupAsDouble;
            for (int x=(min.x-5)>>4;x<=(max.x+5)>>4;x++)
            for (int z=(min.z-5)>>4;z<=(max.z+5)>>4;z++)
                if (active.ContainsKey(new Vector2Int(x,z))) Bake(x,z);
            for (int x=min.x>>6;x<=max.x>>6;x++)
            for (int z=min.z>>6;z<=max.z>>6;z++) horizon.Edited(x*64,z*64);
            LastRefreshMs=(Time.realtimeSinceStartupAsDouble-start)*1000;
        }

    }
}
