using System.Collections.Generic;
using UnityEngine;

namespace Valcraft
{
    // One rigid mesh per animated joint. Alpha stores the surface type, not opacity.
    internal sealed class DragonGeometry
    {
        internal readonly List<Vector3> vertices=new(), normals=new(), mapping=new();
        internal readonly List<Color32> colors=new();
        internal readonly List<int> indices=new();

        void Face(Vector3 center,Vector3 n,Vector3 u,Vector3 v,Color32 tint)
        {
            int k=vertices.Count;
            vertices.Add(center-u-v); vertices.Add(center+u-v);
            vertices.Add(center+u+v); vertices.Add(center-u+v);
            mapping.Add(new Vector3(0,0,0)); mapping.Add(new Vector3(1,0,0));
            mapping.Add(new Vector3(1,1,0)); mapping.Add(new Vector3(0,1,0));
            for (int j=0;j<4;j++) { colors.Add(tint); normals.Add(n); }
            indices.Add(k); indices.Add(k+1); indices.Add(k+2);
            indices.Add(k); indices.Add(k+2); indices.Add(k+3);
        }

        internal void Box(Vector3 center,float width,float height,float depth,int rgb,bool scales,bool glow)
        {
            var tint=Palette.RGB(rgb);
            tint.a=(byte)(glow?255:scales?128:0);
            var x=new Vector3(width*.5f,0,0);
            var y=new Vector3(0,height*.5f,0);
            var z=new Vector3(0,0,depth*.5f);
            Face(center+x,new Vector3(1,0,0),z*(-1),y,tint);
            Face(center-x,new Vector3(-1,0,0),z,y,tint);
            Face(center+y,new Vector3(0,1,0),x,z*(-1),tint);
            Face(center-y,new Vector3(0,-1,0),x,z,tint);
            Face(center+z,new Vector3(0,0,1),x,y,tint);
            Face(center-z,new Vector3(0,0,-1),x*(-1),y,tint);
        }
    }
}
