// Instrumented CPU test doubles for the rendering API, outside Unity's Assets folder.
using System;
using System.Collections.Generic;
namespace UnityEngine
{
    public struct Color32
    {
        public byte r,g,b,a;
        public Color32(byte r, byte g,byte b,byte a){this.r=r;this.g=g;this.b=b;this.a=a;}
        public static implicit operator Color(Color32 c)=>new(c.r/255f,c.g/255f,c.b/255f,c.a/255f);
        public static implicit operator Color32(Color c)=>new(Chan(c.r),Chan(c.g),Chan(c.b),Chan(c.a));
        static byte Chan(float c)=>(byte)Math.Clamp(Mathf.RoundToInt(c*255f),0,255);
    }
    public struct Color
    {
        public float r,g,b,a;
        public Color(float r,float g,float b,float a=1){this.r=r;this.g=g;this.b=b;this.a=a;}
        public static Color clear=>default;
        public static Color operator *(Color c,float f)=>new(c.r*f,c.g*f,c.b*f,c.a*f);
    }
    public enum TextureFormat {RGBA32}
    public enum FilterMode {Point}
    public enum TextureWrapMode {Clamp}
    public class Texture2D
    {
        public int width,height;
        public string name;
        public FilterMode filterMode;
        public TextureWrapMode wrapMode;
        Color32[] pixels;
        public Texture2D(int w,int h,TextureFormat f,bool mipmap){width=w;height=h;pixels=new Color32[w*h];}
        public void SetPixel(int x,int y,Color c)=>pixels[x+y*width]=c;
        public void SetPixels32(Color32[] p)=>pixels=p;
        public Color32[] GetPixels32()=>pixels;
        public void Apply(){}
    }
    public class Object { public static void Destroy(Object obj) { } }
    public class Shader : Object { public static int PropertyToID(string s)=>s.GetHashCode(); }
    public struct Vector4
    {
        public float x,y,z,w;
        public float this[int i]
        {
            get=>i==0?x:i==1?y:i==2?z:w;
            set{if(i==0)x=value;else if(i==1)y=value;else if(i==2)z=value;else w=value;}
        }
    }
    public class MaterialPropertyBlock
    {
        internal readonly Dictionary<int,Vector4> rows=new();
        internal float cutoff;
        public void SetVector(int id, Vector4 v)=>rows[id]=v;
        public void SetFloat(int id,float f)=>cutoff=f;
    }
    public class Material : Object { public Material(Shader s) { } }
    public class Transform { public void SetParent(Transform root,bool keep) { } }
    public class GameObject : Object
    {
        public Transform transform=new();
        public string name; public GameObject(string text) { name=text; }
        public T AddComponent<T>() where T:new() => new();
    }
    public static class Resources { public static T Load<T>(string text) where T:new() => new(); }
    public static class Time
    {
        static readonly System.Diagnostics.Stopwatch Clock=System.Diagnostics.Stopwatch.StartNew();
        public static double Advance;
        public static double realtimeSinceStartupAsDouble => Clock.Elapsed.TotalSeconds+Advance;
    }
    public class MeshFilter { public Mesh sharedMesh; }
    public class MeshRenderer
    {
        public GameObject gameObject;
        public Material sharedMaterial;
        public void SetPropertyBlock(MaterialPropertyBlock block)
        {
            if(block!=null && (block.cutoff<0 || block.cutoff>1)) throw new Exception("blend");
        }
        public Rendering.ShadowCastingMode shadowCastingMode;
        public bool enabled,receiveShadows;
    }
    public class Mesh : Object
    {
        public string name;
        public Rendering.IndexFormat indexFormat;
        public static long Total,Uploads,Water,Sky,Edits;
        int count;
        public int vertexCount=>count;
        public void Clear(bool keep=true) => count=0;
        public void SetVertices(List<Vector3> vertices)
        {
            if (vertices.Count%4!=0 && name!="Eau du secteur") throw new Exception("incomplete quads");
            count=vertices.Count;
            Total+=count;
            Uploads++;
            foreach(var p in vertices)
            {
                if (p.y==Valcraft.Valley.Sea-.12f) Water++;
                if (p.y>106) Sky++;
                if (p.y==157) Edits++;
                if (p.y<0 || p.y>Valcraft.Valley.Height || p.x < -32768 || p.x > 32768 || p.z < -32768 || p.z > 32768)
                    throw new Exception("outside world");
            }
        }
        public void SetColors(List<Color32> colors)
        {
            if (colors.Count!=count) throw new Exception("colors");
            if(name=="Horizon")
            {
                for(int i=0;i<colors.Count;i+=4)
                    for(int j=0;j<4;j++) if(colors[i].a>15 || colors[i+j].a!=colors[i].a)
                        throw new Exception("inconsistent sector mask");
            }
            if(name=="Raccord du relief" && colors.Exists(c=>c.a!=255)) throw new Exception("seam colors");
        }
        public void SetTriangles(List<int> t,int submesh,bool bounds=true)
        {
            if (t.Count%6!=0 || t.Exists(v=>v<0 || v>=count)) throw new Exception("indices");
        }
        public void RecalculateBounds() { }
    }
    namespace Rendering
    {
        public enum IndexFormat { UInt16,UInt32 }
        public enum ShadowCastingMode { Off }
    }
}
