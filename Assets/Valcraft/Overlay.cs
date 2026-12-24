using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Valcraft
{
    // Build the original immediate-mode UI into ordered, reusable mesh batches.
    // The URP renderer feature draws them into the same target as the game camera.
    sealed class Overlay
    {
        sealed class Batch
        {
            public Texture texture;
            public bool text;
            public readonly List<int> indices=new List<int>();
        }

        readonly Material material=new Material(Resources.Load<Shader>("Overlay"));
        readonly Font font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        readonly TextGenerator generator=new TextGenerator();
        readonly Mesh mesh=new Mesh { name="Valcraft UI", indexFormat=IndexFormat.UInt32 };
        readonly MaterialPropertyBlock properties=new MaterialPropertyBlock();
        readonly List<Vector3> positions=new List<Vector3>();
        readonly List<Vector2> uvs=new List<Vector2>();
        readonly List<Color> colors=new List<Color>();
        readonly List<Batch> batches=new List<Batch>();
        static readonly int MainTex=Shader.PropertyToID("_MainTex");
        static readonly int FontMask=Shader.PropertyToID("_FontMask");
        int batchCount;
        Batch current;
        float scale,offset,width,height;
        public Vector2 Pointer { get; private set; }
        public bool AtlasChanged { get; private set; }

        public Overlay()
        {
            mesh.MarkDynamic();
            Font.textureRebuilt+=FontRebuilt;
        }

        void FontRebuilt(Font rebuilt)
        {
            if (rebuilt==font) AtlasChanged=true;
        }

        public void Begin(float factor)
        {
            scale=factor;
            width=Screen.width;
            height=Screen.height;
            offset=(height-720*scale)*.5f;
            Pointer=ToUI(Input.mousePosition);
            positions.Clear(); uvs.Clear(); colors.Clear();
            batchCount=0; current=null; AtlasChanged=false;
            generator.Invalidate();
        }

        // The screen-space layout and input transform are unchanged.
        public Vector2 ToUI(Vector2 point) => new Vector2(point.x,Screen.height-point.y-offset)/scale;

        void Use(Texture texture,bool isText=false)
        {
            if (!texture) texture=Texture2D.whiteTexture;
            if (current!=null && current.texture==texture && current.text==isText) return;
            if (batchCount==batches.Count) batches.Add(new Batch());
            current=batches[batchCount++];
            current.indices.Clear(); current.texture=texture; current.text=isText;
        }

        void Vertex(float x,float y,Vector2 uv,Color color)
        {
            positions.Add(new Vector3(2*x/width-1,1-2*y/height,0));
            uvs.Add(uv); colors.Add(color);
        }

        void Quad(int first)
        {
            var indices=current.indices;
            indices.Add(first); indices.Add(first+1); indices.Add(first+2);
            indices.Add(first); indices.Add(first+2); indices.Add(first+3);
        }

        public void End()
        {
            mesh.Clear(false);
            mesh.SetVertices(positions); mesh.SetUVs(0,uvs); mesh.SetColors(colors);
            mesh.subMeshCount=batchCount;
            for (int i=0;i<batchCount;i++) mesh.SetTriangles(batches[i].indices,i,false);
            mesh.bounds=new Bounds(Vector3.zero,new Vector3(2,2,2));
            // Avoid retaining textures from old menus after a world switch.
            for (int i=batchCount;i<batches.Count;i++) batches[i].texture=null;
            current=null;
        }

        internal void Draw(RasterCommandBuffer cmd)
        {
            // Preserve submission order: translucent boxes, images and text may overlap.
            for (int i=0;i<batchCount;i++)
            {
                var batch=batches[i];
                if (batch.indices.Count==0 || !batch.texture) continue;
                properties.Clear();
                properties.SetTexture(MainTex,batch.texture);
                properties.SetFloat(FontMask,batch.text ? 1f : 0f);
                cmd.DrawMesh(mesh,Matrix4x4.identity,material,i,0,properties);
            }
        }

        public void Rectangle(Rect r,Texture image,Color color)
        {
            Use(image);
            int first=positions.Count;
            float l=r.x*scale,t=r.y*scale+offset,right=r.xMax*scale,b=r.yMax*scale+offset;
            Vertex(l,t,new Vector2(0,1),color);
            Vertex(right,t,new Vector2(1,1),color);
            Vertex(right,b,new Vector2(1,0),color);
            Vertex(l,b,new Vector2(0,0),color);
            Quad(first);
        }

        public void Label(float x,float y,string value,int size,Color color,TextAnchor anchor)
        {
            var settings=new TextGenerationSettings {
                font=font, fontSize=Mathf.RoundToInt(size*scale), fontStyle=FontStyle.Bold,
                color=Color.white, lineSpacing=1, scaleFactor=1, textAnchor=anchor,
                horizontalOverflow=HorizontalWrapMode.Overflow, verticalOverflow=VerticalWrapMode.Overflow,
                pivot=new Vector2(anchor==TextAnchor.MiddleCenter ? .5f : anchor==TextAnchor.MiddleRight ? 1 : 0,.5f),
                generationExtents=new Vector2(width,height)
            };
            if (!generator.Populate(value,settings)) return;
            Use(font.material.mainTexture,true);
            var vertices=generator.verts;
            for (int i=0;i+3<vertices.Count;i+=4)
            {
                int first=positions.Count;
                for (int j=0;j<4;j++)
                {
                    var v=vertices[i+j];
                    Vertex(Mathf.Round(x*scale+v.position.x),Mathf.Round(y*scale+offset-v.position.y),v.uv0,color);
                }
                Quad(first);
            }
        }

        public void Dispose()
        {
            Font.textureRebuilt-=FontRebuilt;
            ((System.IDisposable)generator).Dispose();
            Object.Destroy(mesh);
            Object.Destroy(material);
        }
    }
}
