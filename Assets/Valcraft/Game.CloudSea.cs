using UnityEngine;

namespace Valcraft
{
    public sealed partial class Game
    {
        Transform cloudSea;
        Material cloudSurface;
        void MakeClouds()
        {
            var shader=Resources.Load<Shader>("CloudSea");
            if (!shader) return;
            cloudSurface=new Material(shader);
            cloudSea=Part(transform,"Mer de nuages",Vector3.zero);
            for (int i=0;i<3;i++)
            {
                var plane=GameObject.CreatePrimitive(PrimitiveType.Quad);
                Destroy(plane.GetComponent<Collider>());
                var view=plane.GetComponent<MeshRenderer>();
                view.sharedMaterial=cloudSurface;
                view.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                view.receiveShadows=false;
                plane.transform.SetParent(cloudSea,false);
                plane.transform.localPosition=new Vector3(0,173+i*10,0);
                plane.transform.localRotation=Quaternion.Euler(90,0,0);
                plane.transform.localScale=new Vector3(2400,2400,1);
            }
        }
        void MoveClouds()
        {
            if (!cloudSea) return;
            var cam=eye.transform.position;
            cloudSea.position=new Vector3(cam.x,0,cam.z);
            cloudSurface.SetVector("_Pass",new Vector4(passCenter.x,passCenter.y,QuestSky.opened || lanOptions!=null?1:0,0));
        }
    }
}
