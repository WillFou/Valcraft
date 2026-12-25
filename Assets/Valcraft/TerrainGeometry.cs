using System.Collections.Generic;
using UnityEngine;
using static Valcraft.Valley;

namespace Valcraft
{
    // One reusable set of CPU buffers. No Mesh, GameObject, clock or live gameplay callback.
    internal sealed partial class TerrainGeometry
    {
        static readonly Vector3Int[] Normals = { Vector3Int.up, Vector3Int.down,
            Vector3Int.left, Vector3Int.right, Vector3Int.forward, Vector3Int.back };
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Vector2> uv = new List<Vector2>();
        readonly List<Color32> colors = new List<Color32>();
        readonly List<int> indices = new List<int>();
        Valley world;
        readonly List<(Vector3 center,Vector3 color,bool warm)> sources=new();
        readonly List<Vector3> lighting=new();
        readonly List<Vector3> normals=new();

        readonly LightBands lightBands=new();
        readonly List<Vector3> iceTops=new();
        readonly List<Vector3> waterVertices=new();
        readonly List<Vector2> waterFlags=new();
        readonly List<int> waterIndices=new();
        internal bool HasWater=>waterVertices.Count!=0;
        internal void Build(Valley valley,Vector2Int key)
        {
            world=valley;
            iceTops.Clear();
            BakeCore(key.x,key.y);
            BakeLight(key.x,key.y);
            BakeWater(key);
            // Each face owns four vertices, including decorative cutouts and furniture.
            // Keep the correct face normals for the URP shadow caster.
            normals.Clear();
            for(int i=0;i<vertices.Count;i+=4)
            {
                var a=vertices[i];
                var n=Vector3.Cross(vertices[i+1]-a,vertices[i+2]-a).normalized;
                normals.Add(n); normals.Add(n); normals.Add(n); normals.Add(n);
            }
        }

        internal void StoreEdge(HorizonRenderer render,Vector2Int key)=>render.SaveEdge(world,key);

        // Mesh objects are created and populated on the Unity thread only.
        internal void Upload(Mesh mesh)
        {
            mesh.Clear();
            mesh.indexFormat=vertices.Count<65535 ? UnityEngine.Rendering.IndexFormat.UInt16 :
                UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(vertices); mesh.SetNormals(normals); mesh.SetColors(colors);
            mesh.SetUVs(0,uv); mesh.SetUVs(1,lighting); mesh.SetTriangles(indices,0);
        }

        internal void UploadWater(Mesh mesh)
        {
            mesh.Clear();
            mesh.indexFormat=waterVertices.Count<65535 ? UnityEngine.Rendering.IndexFormat.UInt16 :
                UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(waterVertices); mesh.SetUVs(0,waterFlags);
            mesh.SetTriangles(waterIndices,0);
        }

        void BakeWater(Vector2Int key)
        {
            // Sea-level water only in naturally wet columns. Merge runs to reduce triangles.
            var verts=waterVertices; verts.Clear();
            var tris=waterIndices; tris.Clear();
            float y=Sea-.12f;
            for (int z=key.y*Chunk;z<(key.y+1)*Chunk;z++)
            {
                int x=key.x*Chunk,end=(key.x+1)*Chunk;
                while (x<end)
                {
                    if (!world.Wet(x,z)) { x++; continue; }
                    int left=x++;
                    while (x<end && world.Wet(x,z)) x++;
                    int n=verts.Count;
                    verts.Add(new Vector3(left,y,z)); verts.Add(new Vector3(left,y,z+1));
                    verts.Add(new Vector3(x,y,z+1)); verts.Add(new Vector3(x,y,z));
                    tris.Add(n); tris.Add(n+1); tris.Add(n+2);
                    tris.Add(n); tris.Add(n+2); tris.Add(n+3);
                }
            }
            // The sector containing the lip owns the whole sheet. Its pool uses normal sea water.
            for (int i=0;i<world.Vistas.Length;i+=3)
            {
                var lip=world.Vistas[i];
                if ((lip.x>>4)!=key.x || (lip.z>>4)!=key.y) continue;
                float a=lip.x-2,b=lip.x+3,z=lip.z-.06f,top=lip.y+1.08f;
                int n=verts.Count;
                verts.Add(new Vector3(a,y,z)); verts.Add(new Vector3(a,top,z));
                verts.Add(new Vector3(b,top,z)); verts.Add(new Vector3(b,y,z));
                verts.Add(new Vector3(a,top,z+5)); verts.Add(new Vector3(b,top,z+5));
                tris.AddRange(new[]{n,n+1,n+2,n,n+2,n+3,n+1,n+4,n+5,n+1,n+5,n+2});
            }
            int liquidVertices=verts.Count;
            foreach (var corner in iceTops)
            {
                int n=verts.Count;
                verts.Add(corner); verts.Add(corner+Vector3.forward);
                verts.Add(corner+Vector3.forward+Vector3.right); verts.Add(corner+Vector3.right);
                tris.Add(n); tris.Add(n+1); tris.Add(n+2);
                tris.Add(n); tris.Add(n+2); tris.Add(n+3);
            }
            waterFlags.Clear();
            for(int i=0;i<verts.Count;i++) waterFlags.Add(i<liquidVertices?Vector2.zero:Vector2.right);
        }

        void BakeCore(int cx, int cz)
        {
            vertices.Clear(); colors.Clear(); uv.Clear(); indices.Clear();
            for (int x=cx*Chunk;x<(cx+1)*Chunk;x++)
            for (int z=cz*Chunk;z<(cz+1)*Chunk;z++)
            {
                int top=world.GroundTop(x,z);
                // Lowest air, not highest surface, bounds exposed faces (including caves).
                int first=Mathf.Max(0,Mathf.Min(world.LowestAir(x,z)-1,
                    Mathf.Min(Mathf.Min(world.LowestAir(x-1,z),world.LowestAir(x+1,z)),
                    Mathf.Min(world.LowestAir(x,z-1),world.LowestAir(x,z+1)))));
                world.SkySpan(x,z,out int lo,out int hi);
                for (int y=first;y<=top || y<=hi;y++)
                {
                    if (y>top && y<lo) y=lo;
                    Block b=world.Get(x,y,z);
                    if (b==Block.Air) continue;
                    var pos=new Vector3Int(x,y,z);
                    if (Furnishing(b)) { Furniture(pos,b,world.Style(pos)); continue; }
                    foreach (var n in Normals)
                    {
                        if (y==0 && n.y<0) continue;
                        Block neighbor=world.Get(pos+n);
                        bool rail=b==Block.Fence || b==Block.Gate || b==Block.OpenGate;
                        if (rail && n.y!=0) continue;
                        if (b==Block.Ladder && (n.y!=0 || neighbor==Block.Ladder)) continue;
                        if (!rail && b!=Block.Ladder && neighbor!=Block.Air && neighbor!=Block.Ladder &&
                            neighbor!=Block.Gate && neighbor!=Block.OpenGate && neighbor!=Block.Fence && !Furnishing(neighbor)) continue;
                        var u = n.x==0 ? Vector3Int.right : Vector3Int.forward;
                        var v = n.y==0 ? Vector3Int.up : Vector3Int.forward;
                        if (Vector3.Dot(Vector3.Cross(u,v),n)<0) u=-u;
                        Vector3 middle=(Vector3)pos+Vector3.one*.5f+(Vector3)n*.5f;
                        if (b==Block.Ladder || rail) middle-=(Vector3)n*.015f;
                        var air=pos+n;
                        float shade = n.y==1 ? 1.04f : n.y==-1 ? .51f :
                            n.x<0 ? .91f : n.x>0 ? .71f : n.z<0 ? .81f : .68f;
                        if (b==Block.Meadow) shade*=.96f+.11f*Mathf.PerlinNoise(x*.14f,z*.14f);
                        if (b==Block.Sunstone) shade=1.2f;
                        Corner(middle,air,-u,-v,shade);
                        Corner(middle,air,u,-v,shade);
                        Corner(middle,air,u,v,shade);
                        Corner(middle,air,-u,v,shade);
                        if (n.y==1 && neighbor==Block.Air && (b==Block.Polar || b==Block.Ice))
                            iceTops.Add(new Vector3(x,y+1.003f,z));
                        // Vary natural surfaces without rotating horizontal strata or changing atlas IDs.
                        bool vary=b==Block.Shale || b==Block.Sand || b==Block.Snow;
                        int flip=vary ? Hash(x+73*y,z-17*y)&3 : 0;
                        if (b==Block.Pavers && Prism(world.Style(pos)))
                        {
                            Color tint=Palette.RGB(PrismColors[world.Style(pos)-PrismStart]);
                            for (int corner=colors.Count-4;corner<colors.Count;corner++)
                                colors[corner]=colors[corner]*tint;
                            Face((int)Block.Snow,flip);
                        }
                        else Face(Palette.Tile(b,n.y),flip);
                        if (n.y==1 && b==Block.Meadow && neighbor==Block.Air && y>=Sea && y<Height-1)
                            Plants(middle,world.Detail(x,z,72));
                        else if (n.y==1 && b==Block.Sand && y>=Sea-1 && y<=Sea+1 && neighbor==Block.Air &&
                            world.Detail(x,z,73)%9==0 && (world.Wet(x+1,z) || world.Wet(x-1,z) || world.Wet(x,z+1) || world.Wet(x,z-1)))
                            Tuft(middle,Palette.Grass,.77f,1.33f,new Color(.87f,.95f,.56f,1));
                    }
                }
            }
        }

        void BakeLight(int cx,int cz)
        {
            sources.Clear();
            for (int x=cx*Chunk-5;x<(cx+1)*Chunk+5;x++)
            for (int z=cz*Chunk-5;z<(cz+1)*Chunk+5;z++)
            {
            int top=world.GroundTop(x,z);
            world.SkySpan(x,z,out int lo,out int hi);
            for (int y=1;y<=top || y<=hi;y++)
            {
                if (y>top && y<lo) y=lo;
                var block=world.Get(x,y,z);
                if (block==Block.Lamp || block==Block.Lantern)
                {
                    var lamp=new Vector3Int(x,y,z);
                    if ((world.Style(lamp)&Switched)==0)
                        sources.Add(((Vector3)lamp+Vector3.one*.5f,new Vector3(1,.54f,.17f),true));
                    continue;
                }
                if (y>=20 || !Ore(block)) continue;
                var p=new Vector3Int(x,y,z);
                foreach (var n in Normals)
                {
                    if (world.Get(p+n)!=Block.Air) continue;
                    Vector3 hue=block==Block.Ruby ? new Vector3(1,.08f,.02f) :
                        block==Block.Sapphire ? new Vector3(.02f,.38f,1) :
                        block==Block.Amethyst ? new Vector3(.67f,.06f,1) : new Vector3(.04f,1,.57f);
                    sources.Add(((Vector3)p+Vector3.one*.5f,hue,false));
                    break;
                }
            }
            }
            // Always supply UV1, even in darkness. Unity can substitute the atlas UVs if absent.
            lighting.Clear();
            if (sources.Count==0)
            {
                for (int i=0;i<vertices.Count;i++) lighting.Add(Vector3.zero);
            }
            else if (sources.Count<=8)
            {
                // For very small sets, the index overhead may exceed the benefit.
                foreach (var v in vertices)
                {
                    var light=Vector3.zero;
                    foreach (var source in sources)
                    {
                        float f=1-(v-source.center).sqrMagnitude/(source.warm ? 25 : 18);
                        if (f>0) light=Vector3.Max(light,source.color*(f*f*(source.warm ? .72f : .38f)));
                    }
                    lighting.Add(light);
                }
            }
            else
            {
                // Bin sources by height (8-block bands). A source never contributes beyond 5 blocks.
                // Keep the original accumulation order and exact squared-distance formula.
                lightBands.Build(sources);
                foreach (var v in vertices) lighting.Add(lightBands.At(v,sources));
            }
        }

        void Corner(Vector3 middle, Vector3Int air, Vector3Int a, Vector3Int b, float shade)
        {
            bool s=world.Get(air+a)!=Block.Air, t=world.Get(air+b)!=Block.Air;
            int occlusion = s && t ? 3 : (s || t ? 1 : 0)+(world.Get(air+a+b)!=Block.Air ? 1 : 0);
            float light=shade*(1f-.135f*occlusion);
            vertices.Add(middle+(Vector3)(a+b)*.5f);
            // Keep the original shade in RGB; encode the independent corner occlusion in alpha.
            // Decorative/foliage vertices retain alpha=1, so their geometry is unaffected.
            colors.Add(new Color(light,light,light,1f-occlusion/3f));
        }

        void Plants(Vector3 basePoint, int seed)
        {
            if (seed%10>2) return;
            int tile=seed%7==0 ? Palette.Daisy : seed%9==0 ? Palette.Poppy : Palette.Grass;
            float size=.59f+seed%7*.067f;
            Color tint=Color.Lerp(new Color(.75f,.91f,.64f,1),new Color(.96f,.99f,.87f,1),(seed%31)/30f);
            Tuft(basePoint,tile,size,size,tile==Palette.Grass?tint:Color.white);
            if (seed%4!=0) return;
            Vector3 offset=new Vector3(.25f,0,seed%3==0?.21f:-.21f);
            Tuft(basePoint+offset,Palette.Grass,.52f,size*.53f,tint);
            Tuft(basePoint-offset,seed%11==0?Palette.Daisy:Palette.Grass,.46f,size*.72f,tint);
        }

        void Tuft(Vector3 basePoint,int tile,float width,float height,Color tint)
        {
            for (int i=-1;i<=1;i+=2)
            {
                Vector3 side=new Vector3(.38f,0,i*.38f)*width, up=Vector3.up*height;
                vertices.Add(basePoint-side); vertices.Add(basePoint+side);
                vertices.Add(basePoint+side+up); vertices.Add(basePoint-side+up);
                for (int j=0;j<4;j++) colors.Add(tint);
                Face(tile);
            }
        }

        void Face(int tile,int flip=0)
        {
            float s=1f/Palette.Columns, border=.001f;
            float x=tile%Palette.Columns*s, y=tile/Palette.Columns*s;
            float left=x+border,right=x+s-border,bottom=y+border,top=y+s-border;
            if ((flip&1)!=0) (left,right)=(right,left);
            if ((flip&2)!=0) (bottom,top)=(top,bottom);
            uv.Add(new Vector2(left,bottom)); uv.Add(new Vector2(right,bottom));
            uv.Add(new Vector2(right,top)); uv.Add(new Vector2(left,top));
            int i=vertices.Count-4;
            indices.Add(i); indices.Add(i+1); indices.Add(i+2);
            indices.Add(i); indices.Add(i+2); indices.Add(i+3);
        }
    }
}
