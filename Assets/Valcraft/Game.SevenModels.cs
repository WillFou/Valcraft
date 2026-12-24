using System.Collections.Generic;
using UnityEngine;

namespace Valcraft
{
    public sealed partial class Game
    {
        // The seven fliers reuse their nest geometry and the normal dragon art.
        // Keep all nine joints independent so a tail can still bend in flight.
        readonly Dictionary<(int breed,int crest),Mesh[]> flyerMeshes=new();
        readonly Dictionary<Transform,DragonGeometry> joints=new();
        Material flyerMaterial;
        bool assemblingFlyer,reuseFlyer;

        void RecordCube(Transform root,int color,float x,float y,float z,float w,float h,float depth,bool glow)
        {
            if (reuseFlyer) return;
            if (!joints.TryGetValue(root,out var part)) joints[root]=part=new DragonGeometry();
            bool scales=(color==Jade || color==LightJade) && Mathf.Min(w,Mathf.Min(h,depth))>=.20f;
            part.Box(new Vector3(x,y,z),w,h,depth,BreedColor(color,paintingBreed),scales,glow);
        }

        void EnsureFlyerMaterial()
        {
            if (!flyerMaterial)
            {
                flyerMaterial=new Material(Resources.Load<Shader>("Creature"));
                flyerMaterial.EnableKeyword("VALCRAFT_FLOCK");
            }
        }

        static Mesh JointMesh(DragonGeometry data,string name)
        {
            var mesh=new Mesh {name=name};
            mesh.SetVertices(data.vertices);
            mesh.SetNormals(data.normals);
            mesh.SetColors(data.colors);
            mesh.SetUVs(0,data.mapping);
            mesh.SetTriangles(data.indices,0);
            mesh.UploadMeshData(true);
            return mesh;
        }

        void BuildFlyer(int breed,Nestling model)
        {
            int crest=Breed(breed).crest;
            var key=(breed,crest>0 && crest<CrestColor.Length?crest:0);
            EnsureFlyerMaterial();
            assemblingFlyer=true;
            reuseFlyer=flyerMeshes.TryGetValue(key,out var meshes);
            try
            {
                BuildDragon(breed,out model.body,out model.head,model.wings,model.tail);
                var parts=new[]{model.body,model.head,model.wings[0],model.wings[1],
                    model.tail[0],model.tail[1],model.tail[2],model.tail[3],model.tail[4]};
                if (!reuseFlyer) meshes=new Mesh[parts.Length];
                for (int i=0;i<parts.Length;i++)
                {
                    if (!reuseFlyer)
                    {
                        var data=joints[parts[i]];
                        meshes[i]=JointMesh(data,Races[breed]+" · "+parts[i].name);
                    }
                    var target=parts[i].gameObject;
                    target.AddComponent<MeshFilter>().sharedMesh=meshes[i];
                    target.AddComponent<MeshRenderer>().sharedMaterial=flyerMaterial;
                }
                if (!reuseFlyer) flyerMeshes.Add(key,meshes);
            }
            finally
            {
                assemblingFlyer=reuseFlyer=false;
                paintingBreed=-1;
                joints.Clear();
            }
        }

        void ReleaseFlyers()
        {
            foreach (var meshes in flyerMeshes.Values)
                foreach (var mesh in meshes) if (mesh) Destroy(mesh);
            flyerMeshes.Clear();
            if (flyerMaterial) Destroy(flyerMaterial);
        }
    }
}
