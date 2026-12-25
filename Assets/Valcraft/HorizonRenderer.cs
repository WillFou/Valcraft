using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using static Valcraft.HorizonGeometry;

namespace Valcraft
{
    // Geometry belongs to the camera. It never registers colliders, advances discovery or saves sectors.
    internal sealed class HorizonRenderer
    {
        sealed class Tile
        {
            internal readonly Mesh Mesh;
            internal readonly MeshRenderer Renderer;
            internal readonly int[] Offsets=new int[Parts+1];
            internal int Hidden;
            internal Tile(Transform root,Material material,string name)
            {
                var obj=new GameObject(name);
                obj.transform.SetParent(root,false);
                Renderer=obj.AddComponent<MeshRenderer>();
                Renderer.sharedMaterial=material;
                Renderer.shadowCastingMode=ShadowCastingMode.Off;
                Renderer.receiveShadows=false;
                Mesh=new Mesh { name=name, indexFormat=IndexFormat.UInt32 };
                obj.AddComponent<MeshFilter>().sharedMesh=Mesh;
            }
            internal void Upload(HorizonGeometry g)
            {
                Mesh.Clear(false);
                Mesh.SetVertices(g.Vertices);
                Mesh.SetColors(g.Colors);
                Mesh.RecalculateBounds();
                Hidden=-1;
            }
            internal void Show(HorizonGeometry g,int hidden)
            {
                if (Hidden==hidden) return;
                Hidden=hidden;
                Renderer.enabled=hidden!=65535;
                if (!Renderer.enabled) return;
                g.Indices(Offsets,hidden);
                Mesh.SetTriangles(g.Triangles,0,false);
            }
            internal void Destroy()
            {
                Object.Destroy(Mesh);
                Object.Destroy(Renderer.gameObject);
            }
        }

        static readonly Vector2Int[] Sides={new(-1,0),new(1,0),new(0,-1),new(0,1)};
        readonly HorizonGeometry geometry=new();
        readonly Transform root;
        readonly Dictionary<Vector2Int,Mesh> near;
        readonly Dictionary<Vector2Int,Tile> tiles=new();
        readonly Stack<Tile> pool=new();
        readonly List<Vector2Int> pending=new(), remove=new();
        readonly HashSet<Vector2Int> masks=new(), border=new(), revised=new();
        readonly Queue<Vector2Int> updates=new();
        readonly System.Comparison<Vector2Int> compare;
        Vector2Int center;
        Material material;
        Tile seam;
        int cursor, planned;
        readonly Dictionary<Vector2Int,float> cover=new();
        readonly HashSet<Vector2Int> blendTiles=new();
        readonly MaterialPropertyBlock opacity=new();
        readonly Dictionary<Vector2Int,byte[]> edges=new();
        readonly Stack<byte[]> freeEdges=new();
        static readonly int[] Rows={Shader.PropertyToID("_ValRow0"), Shader.PropertyToID("_ValRow1"),
            Shader.PropertyToID("_ValRow2"), Shader.PropertyToID("_ValRow3")};
        internal bool Available(Vector2Int key)=>Distance>128 && tiles.ContainsKey(new Vector2Int(key.x>>2,key.y>>2));
        internal void SaveEdge(Valley land,Vector2Int key)
        {
            if(!edges.TryGetValue(key,out var heights))
                edges[key]=heights=freeEdges.Count>0?freeEdges.Pop():new byte[64];
            int x=key.x*16,z=key.y*16;
            for(int i=0;i<16;i++)
            {
                heights[i]=(byte)land.GroundEdge(x,z+i);
                heights[16+i]=(byte)land.GroundEdge(x+15,z+i);
                heights[32+i]=(byte)land.GroundEdge(x+i,z);
                heights[48+i]=(byte)land.GroundEdge(x+i,z+15);
            }
        }
        internal void ForgetEdge(Vector2Int key)
        {
            if(edges.TryGetValue(key,out var heights)) { edges.Remove(key); freeEdges.Push(heights); }
        }
        internal void Blend(Vector2Int key,float amount)
        {
            cover[key]=amount;
            blendTiles.Add(new Vector2Int(key.x>>2,key.y>>2));
        }
        internal void Unblend(Vector2Int key)
        {
            if(cover.Remove(key)) blendTiles.Add(new Vector2Int(key.x>>2,key.y>>2));
        }
        void ApplyBlends()
        {
            foreach(var key in blendTiles)
            {
                if(!tiles.TryGetValue(key,out var tile)) continue;
                bool any=false;
                for(int row=0;row<4;row++)
                {
                    Vector4 v=default;
                    for(int i=0;i<4;i++)
                        if(cover.TryGetValue(new Vector2Int(key.x*4+i,key.y*4+row),out float value))
                        { v[i]=value;any=true; }
                    opacity.SetVector(Rows[row],v);
                }
                tile.Renderer.SetPropertyBlock(any?opacity:null);
            }
            blendTiles.Clear();
        }
        internal int Distance { get; set; }=128;
        internal int Count => tiles.Count;
        internal int Pending => pending.Count-cursor+updates.Count;
        internal bool Covers(int x,int z) => tiles.TryGetValue(new Vector2Int(x>>6,z>>6),out var t)
            && (t.Hidden & (1<<(((x>>4)&3)+4*((z>>4)&3))))==0;

        internal HorizonRenderer(Transform root,Dictionary<Vector2Int,Mesh> near)
        {
            this.root=root;
            this.near=near;
            compare=Compare;
        }

        void Recycle(Tile t)
        {
            t.Renderer.enabled=false;
            t.Renderer.SetPropertyBlock(null);
            pool.Push(t);
        }

        internal void Reset()
        {
            foreach (var t in tiles.Values) Recycle(t);
            tiles.Clear(); pending.Clear(); cover.Clear(); blendTiles.Clear(); revised.Clear(); updates.Clear(); masks.Clear(); border.Clear();
            if (seam!=null) seam.Renderer.enabled=false;
            cursor=planned=0;
        }

        internal void Dispose()
        {
            Reset();
            while (pool.Count>0) pool.Pop().Destroy();
            seam?.Destroy();
            if (material!=null) Object.Destroy(material);
        }

        internal void Edited(int x,int z)
        {
            var key=new Vector2Int(x>>6,z>>6);
            if (tiles.ContainsKey(key) && revised.Add(key)) updates.Enqueue(key);
        }

        bool Exposed(Vector2Int s)
        {
            if (!near.ContainsKey(s)) return false;
            foreach (var d in Sides) if (!near.ContainsKey(s+d)) return true;
            return false;
        }
        void UpdateEdge(Vector2Int s)
        {
            if (Exposed(s)) border.Add(s);
            else border.Remove(s);
        }
        internal void Changed(Vector2Int s)
        {
            if (Distance<=128) return;
            masks.Add(new(s.x>>2,s.y>>2));
            UpdateEdge(s);
            foreach (var d in Sides) UpdateEdge(s+d);
        }
        int Mask(Vector2Int key)
        {
            int mask=0;
            for (int i=0;i<Parts;i++)
                {
                    var sector=new Vector2Int(key.x*4+(i&3),key.y*4+(i>>2));
                    if(near.ContainsKey(sector) && !cover.ContainsKey(sector)) mask|=1<<i;
                }
            return mask;
        }
        void Join(Valley world)
        {
            foreach (var key in masks)
                if (tiles.TryGetValue(key,out var t)) t.Show(geometry,Mask(key));
            masks.Clear();
            geometry.Clear();
            foreach (var key in border)
                foreach (var d in Sides)
                    if (!near.ContainsKey(key+d))
                    {
                        edges.TryGetValue(key,out var heights);
                        geometry.Edge(world,key,d.x,d.y,heights);
                    }
            seam??=new Tile(root,material,"Raccord du relief");
            seam.Upload(geometry);
            geometry.AppendIndices(0,geometry.Vertices.Count);
            seam.Mesh.SetTriangles(geometry.Triangles,0,false);
            seam.Renderer.enabled=geometry.Vertices.Count!=0;
        }

        int Distance2(Vector2Int key) => (key-center).sqrMagnitude;
        int Compare(Vector2Int a,Vector2Int b) => Distance2(a).CompareTo(Distance2(b));
        // A stationary hill must not change its outline every time the
        // camera crosses a 64-block grid line. All proxies use one lattice.
        const int HorizonStep=4;

        void Plan(Vector2Int next)
        {
            bool first=planned==0;
            planned=Distance;
            center=next;
            cursor=0;
            pending.Clear();
            // The camera and a far sample can both be anywhere in their 64-block tile.
            // Two guard tiles cover their combined diagonal and allow a head start in flight.
            int r=Distance/Width+2;
            remove.Clear();
            foreach (var key in tiles.Keys)
                if (Distance2(key)>r*r) remove.Add(key);
            foreach (var key in remove)
            {
                Recycle(tiles[key]);
                tiles.Remove(key);
            }
            for (int a=-r;a<=r;a++)
            for (int b=-r;b<=r;b++)
            {
                if (a*a+b*b>r*r) continue;
                var key=center+new Vector2Int(a,b);
                if (!Valley.Inside(key.x*Width,0,key.y*Width)) continue;
                if (!tiles.ContainsKey(key)) pending.Add(key);
            }
            pending.Sort(compare);
            if (first)
            {
                foreach (var key in near.Keys) UpdateEdge(key);
                masks.Add(center);
            }
        }

        void Bake(Valley world,Vector2Int key)
        {
            if (!tiles.TryGetValue(key,out var tile))
            {
                tile=pool.Count>0 ? pool.Pop() : new Tile(root,material,"Horizon");
                tiles.Add(key,tile);
            }
            geometry.Build(world,key,HorizonStep,tile.Offsets);
            // The alpha byte is a constant local sector index on each quad.
            // RGB stays untouched. The property block is only used during handoff.
            for(int i=0;i<Parts;i++)
                for(int v=tile.Offsets[i];v<tile.Offsets[i+1];v++)
                {
                    var color=geometry.Colors[v];
                    color.a=(byte)i;
                    geometry.Colors[v]=color;
                }
            tile.Upload(geometry);
            tile.Show(geometry,Mask(key));
        }

        void TrimPool(int keep)
        {
            // Avoid destroying a thousand renderers on a single frame when switching presets.
            for (int i=0;i<12 && pool.Count>keep;i++) pool.Pop().Destroy();
        }

        internal void Tick(Valley world,Vector3 focus,bool fill)
        {
            if (Distance<=128)
            {
                if (planned!=0) Reset();
                TrimPool(0);
                return;
            }
            if (material==null) material=new Material(Resources.Load<Shader>("Horizon"));
            var next=new Vector2Int(FloorToInt(focus.x)>>6,FloorToInt(focus.z)>>6);
            if (planned!=Distance || center.x!=next.x || center.y!=next.y) Plan(next);
            if (masks.Count>0) Join(world);
            double until=Time.realtimeSinceStartupAsDouble+.002;
            int jobs=0;
            while (Pending>0 && (fill || (jobs<12 && (jobs==0 || Time.realtimeSinceStartupAsDouble<until))))
            {
                if (updates.Count>0)
                {
                    var key=updates.Dequeue();
                    revised.Remove(key);
                    if (!tiles.ContainsKey(key)) continue;
                    Bake(world,key);
                }
                else Bake(world,pending[cursor++]);
                jobs++;
            }
            if (blendTiles.Count>0) ApplyBlends();
            if (Pending==0) TrimPool(32);
        }
    }
}
