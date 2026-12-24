using UnityEngine;
using static UnityEngine.Mathf;

namespace Valcraft
{
    public sealed partial class Game
    {
        static readonly int MediumId=Shader.PropertyToID("_ValMedium");
        static readonly int WakeId=Shader.PropertyToID("_ValWake");
        float chamber,immersion,wakeStrength;
        Vector3 lastDepthEye;
        bool shaftsEnabled=true;

        float StoneCover(Vector3 point)
        {
            // Probe overhead and the four exit directions. Ignore distant floating islands.
            Vector3Int cell=Vector3Int.FloorToInt(point);
            if (cell.y>=Valley.Height-1 || cell.y<0) return 0;
            int occluded=0;
            for (int i=0;i<5;i++)
            {
                var origin=i==4?cell:cell+Valley.Facing(i)*2;
                for (int y=1;y<=24 && y+cell.y<Valley.Height;y++)
                {
                    Block b=valley.Get(origin+Vector3Int.up*y);
                    if (b==Block.Air) continue;
                    if (b==Block.Shale || b==Block.Soil || b==Block.Moss || b==Block.Sandstone ||
                        b==Block.Meadow || b==Block.Pavers || b==Block.Ice || b==Block.Polar || b==Block.Snow || b==Block.Sand || Valley.Ore(b)) occluded++;
                    break;
                }
            }
            if (occluded==0) return 0;
            float sky=0;
            for (int i=0;i<4;i++)
            {
                var direction=Valley.Facing(i);
                for (int j=1;j<=10;j++)
                {
                    var p=cell+direction*j;
                    if (valley.Get(p)!=Block.Air) break;
                    if ((cell.y<Valley.Layer?valley.GroundTop(p.x,p.z):valley.Top(p.x,p.z))<cell.y)
                    {
                        sky+=1f-j*.07f;
                        break;
                    }
                }
            }
            return SmoothStep(0,1,occluded*.2f)*(1-Clamp01(sky*.48f));
        }
        void DepthLight(Vector3 camera,float dt)
        {
            bool jump=(camera-lastDepthEye).sqrMagnitude>100;
            float under=waterEnabled && camera.y<valley.Waterline(camera)-.12f && valley.WaterAt(camera)?1:0;
            float cover=under>0?0:StoneCover(camera);
            float speed=jump?0:Clamp01((camera-lastDepthEye).magnitude/Max(.001f,dt)/6);
            chamber=Lerp(chamber,cover,jump?1:1-Exp(-dt*3));
            immersion=MoveTowards(immersion,under,jump?1:dt*5);
            wakeStrength=MoveTowards(wakeStrength,sailing?speed:0,dt*3);
            lastDepthEye=camera;
            var s=player.State;
            Vector3 f=Quaternion.Euler(0,s.yaw,0)*Vector3.forward;
            Shader.SetGlobalVector(WakeId,new Vector4(s.feet.x,s.feet.z,f.x,f.z));
            Shader.SetGlobalVector(MediumId,new Vector4(chamber,immersion,sailing?wakeStrength:0,
                graphicsQuality>=2 && shaftsEnabled?(graphicsQuality==3?6:4):0));
        }

        void ToggleShafts()
        {
            shaftsEnabled=!shaftsEnabled;
            SaveGraphics();
            Notify(shaftsEnabled?"Rayons volumétriques actifs en Ultra et Ultra+":"Rayons volumétriques coupés");
        }
    }
}
