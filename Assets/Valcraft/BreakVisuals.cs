using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Valcraft
{
    // One dynamic mesh for the entire effect. No rigid bodies or GameObjects per chip.
    internal sealed class BreakVisuals
    {
        struct Chip
        {
            public Vector3 position,velocity,axis;
            public Color color;
            public float remaining,size;
        }

        readonly Chip[] chips=new Chip[96];
        readonly List<Vector3> vertices=new List<Vector3>(2560);
        readonly List<Color32> colors=new List<Color32>(2560);
        readonly List<int> triangles=new List<int>(3840);
        readonly System.Random noise=new System.Random(332);
        Mesh mesh;
        Material material;
        int cursor;
        float Range(float a,float b) => Lerp(a,b,(float)noise.NextDouble());

        public void Clear() => System.Array.Clear(chips,0,chips.Length);

        public void Dispose()
        {
            if (mesh) Object.Destroy(mesh);
            if (material) Object.Destroy(material);
        }

        static void Basis(Vector3 normal,out Vector3 u,out Vector3 v)
        {
            u=Abs(normal.x)>.5f ? Vector3.forward : Vector3.right;
            v=Vector3.Cross(normal,u);
        }

        public void Burst(Vector3Int p,Vector3Int normal,Block b,int count)
        {
            if (normal.sqrMagnitude!=1) return;
            Vector3 n=normal;
            Basis(n,out var u,out var v);
            Color tint=Palette.BreakTint(b);
            if (QualitySettings.activeColorSpace==ColorSpace.Linear) tint=tint.linear;
            for (int i=0;i<count;i++)
            {
                ref Chip c=ref chips[cursor];
                cursor=(cursor+1)%chips.Length;
                c.position=(Vector3)p+Vector3.one*.5f+n*.56f+u*Range(-.32f,.32f)+v*Range(-.32f,.32f);
                c.velocity=n*Range(.6f,2.1f)+u*Range(-1.6f,1.6f)+v*Range(-1.6f,1.6f)+Vector3.up*1.35f;
                c.axis=(n+u*Range(-1,1)+v*Range(-1,1)).normalized;
                c.size=Range(.022f,.062f);
                c.color=tint*Range(.6f,1.15f);
                c.remaining=Range(.2f,.45f);
            }
        }

        void Quad(Vector3 p,Vector3 u,Vector3 v,Color col)
        {
            int k=vertices.Count;
            vertices.Add(p-u-v); vertices.Add(p+u-v); vertices.Add(p+u+v); vertices.Add(p-u+v);
            col.a=1;
            for (int i=0;i<4;i++) colors.Add(col);
            triangles.Add(k); triangles.Add(k+1); triangles.Add(k+2);
            triangles.Add(k); triangles.Add(k+2); triangles.Add(k+3);
        }

        void Cracks(Vector3Int p,Vector3Int normal,float progress)
        {
            if (progress<=0 || normal.sqrMagnitude!=1) return;
            Vector3 n=normal;
            Basis(n,out var u,out var v);
            Vector3 center=(Vector3)p+Vector3.one*.5f+n*.504f;
            for (int arm=0;arm<6;arm++)
            {
                float angle=arm*PI/3+.21f;
                Vector3 ray=u*Cos(angle)+v*Sin(angle);
                Vector3 side=Vector3.Cross(n,ray);
                Vector3 a=center;
                float length=Clamp01(progress*1.18f-arm*.044f);
                for (int i=1;i<=5 && length>(i-1)*.2f;i++)
                {
                    Vector3 b=center+ray*(i*.088f)+side*(Sin(arm*13+i*5)*.043f);
                    b=Vector3.Lerp(a,b,length*5-i+1);
                    Vector3 width=Vector3.Cross(b-a,n).normalized*(.006f+.008f*progress);
                    Quad((a+b)*.5f,(b-a)*.53f,width,new Color(.022f,.014f,.019f));
                    a=b;
                }
            }
        }

        public void Draw(Camera eye,Vector3Int hit,Vector3Int normal,float progress,float dt)
        {
            vertices.Clear(); colors.Clear(); triangles.Clear();
            Cracks(hit,normal,progress);
            for (int i=0;i<chips.Length;i++)
            {
                ref Chip c=ref chips[i];
                if (c.remaining<=0) continue;
                c.remaining-=dt;
                if (c.remaining<=0) continue;
                c.velocity.y-=14*dt;
                c.position+=c.velocity*dt;
                Quaternion rotation=Quaternion.AngleAxis(c.remaining*630,c.axis);
                float r=c.size*Clamp01(c.remaining*8);
                Vector3 x=rotation*Vector3.right*r,y=rotation*Vector3.up*r,z=rotation*Vector3.forward*r;
                Quad(c.position+x,y,z,c.color*.78f); Quad(c.position-x,y,z,c.color*.78f);
                Quad(c.position+y,x,z,c.color); Quad(c.position-y,x,z,c.color*.48f);
                Quad(c.position+z,x,y,c.color*.64f); Quad(c.position-z,x,y,c.color*.64f);
            }
            if (vertices.Count==0) return;
            if (!mesh)
            {
                var shader=Resources.Load<Shader>("BlockChips");
                if (!shader) return;
                material=new Material(shader);
                mesh=new Mesh { name="ValCraft • éclats" };
                mesh.MarkDynamic();
            }
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles,0,true);
            var settings=new RenderParams(material) { camera=eye, receiveShadows=false,
                shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off };
            Graphics.RenderMesh(settings,mesh,0,Matrix4x4.identity);
        }
    }
}
