using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;
namespace Valcraft
{
    public sealed partial class Game
    {
        // The Player captures the actual URP material on a test platform above the nest.
        // Test worlds are isolated from personal saves.
        void CaptureSurfaces38()
        {
            var centre=valley.NestSite+Vector3Int.up*8;
            var materials=new[] {Block.Shale,Block.Pavers,Block.Moss,Block.Brick,Block.Roof,Block.Parquet,
                Block.Soil,Block.Ice,Block.Polar,Block.Snow,Block.Sand,Block.Cedar,Block.Planks,Block.Sandstone};
            for (int dx=-7;dx<7;dx++)
            for (int dz=-1;dz<=1;dz++)
                valley.Set(centre+new Vector3Int(dx,0,dz),materials[dx+7]);
            terrain.Refresh(centre+new Vector3Int(-7,0,-1),centre+new Vector3Int(6,0,1));
            eye.transform.SetPositionAndRotation((Vector3)centre+new Vector3(0,7,-2),Quaternion.Euler(68,0,0));
            Capture("038-Matieres");
            // Recreate the dug-out meadow: soil at the bottom, grass on all four sides.
            var soil=centre+Vector3Int.left;
            for (int dx=-1;dx<=1;dx++)
            for (int dz=-1;dz<=1;dz++)
            {
                if (dx==0 && dz==0) continue;
                valley.Set(soil+new Vector3Int(dx,1,dz),Block.Meadow);
            }
            terrain.Refresh(soil+new Vector3Int(-1,0,-1),soil+new Vector3Int(1,1,1));
            Require(valley.Get(soil)==Block.Soil,"Excavated soil");
            eye.transform.SetPositionAndRotation((Vector3)soil+new Vector3(.5f,3.2f,.5f),Quaternion.Euler(90,18,0));
            Capture("038-Terre");
        }

        IEnumerator CheckUltraPlusGame()
        {
            try {
                Require(GraphicsReady,"Ultra asset exists");
                ApplyGraphics(3);
                Require(graphicsQuality==3 && terrain.StreamRadius==32 && graphicsCamera.requiresColorOption==CameraOverrideOption.On && graphicsCamera.requiresDepthOption==CameraOverrideOption.On,"Ultra+ opts into opaque and depth textures and radius 32");
                Require(Shader.GetGlobalVector(UltraPlusId).y==1 && Shader.GetGlobalVector(UltraPlusId).z==1,"Reflections and clouds enabled");
                Require(ViewDistance==1024 && eye.farClipPlane>ViewDistance &&
                    Shader.GetGlobalFloat(ViewDistanceId)==1024 && Resources.Load<Shader>("Horizon").isSupported,"Horizon 1024");
                Require(Palette.Tile(Block.Soil,1)==10 && Palette.Tile(Block.Ice,1)==11 &&
                    Palette.Tile(Block.Polar,1)==61 && Palette.Tile(Block.Snow,1)==8,"Frost tiles");
                Play();
                weatherChoice=WeatherChoice.Off;
                player.State.elapsed=DayLength*.16f;
                Sky();
                player.State.feet=StandAt(valley.NestSite+Vector3Int.up*3);
                eye.transform.SetPositionAndRotation(player.Eyes,Quaternion.Euler(12,135,0));
                SyncLife();
                UpdateGraphicsAtmosphere();
                int seen=player.State.atlas.Count;
                terrain.Stream(player.State.feet,true);
                int x=valley.NestSite.x,z=valley.NestSite.z;
                Require(terrain.Ready && terrain.HorizonPending==0 && terrain.HorizonCount>800 &&
                    terrain.Loaded(x,z) && terrain.Loaded(x+500,z) && terrain.Loaded(x,z-500) && !terrain.Distant(x+500,z) && !terrain.Distant(x,z) && !terrain.Loaded(x+766,z) &&
                    terrain.Distant(x+766,z) && terrain.Distant(x-1024,z) && terrain.Distant(x,z+1024) &&
                    terrain.Distant(x+724,z-724),"Coverage and near mask");
                Require(player.State.atlas.Count==seen,"Horizon cannot explore the world");
                Capture("038-Horizon");
                CaptureSurfaces38();
                CycleDistance();
                Require(ViewDistance==128 && graphicsQuality==3 && terrain.StreamRadius==8,"Independent view override");
                CycleDistance(); CycleDistance(); CycleDistance(); CycleDistance();
                Require(distanceChoice==0 && ViewDistance==1024 && terrain.StreamRadius==32,"Auto restored");
                preload=1; ApplyVisuals(); Require(terrain.StreamRadius==14 && ViewDistance==1024,"Economy profile");
                preload=2; ApplyVisuals(); Require(terrain.StreamRadius==32,"Maximum profile");
                preload=0; ApplyVisuals();
                ToggleScreenReflections(); Require(Shader.GetGlobalVector(UltraPlusId).y==0 && graphicsCamera.requiresColorOption==originalColorOption,"Reflection off restores color request");
                ToggleScreenReflections(); ToggleCloudShadows(); Require(Shader.GetGlobalVector(UltraPlusId).z==0,"Clouds independent");
                ToggleCloudShadows(); ToggleWater(); Require(Shader.GetGlobalVector(UltraPlusId).y==0,"Water off disables screen reflections");
                ToggleWater(); ApplyGraphics(2);
                Require(terrain.StreamRadius==18 && Shader.GetGlobalVector(UltraPlusId)==new Vector4(1,0,0,0) && graphicsCamera.requiresColorOption==originalColorOption,"Ultra sets its preload and options");
                Require(ViewDistance==512,"Ultra 512");
                ApplyGraphics(1); Require(ViewDistance==256 && terrain.StreamRadius==12,"Balanced 256");
                ApplyGraphics(0); Require(ViewDistance==128,"Classic 128");
                terrain.Stream(player.State.feet,true);
                Require(terrain.HorizonCount==0 && terrain.HorizonPending==0,"Horizon released");
                Require(Shader.GetGlobalVector(UltraPlusId)==new Vector4(1,0,0,0),"Classic is unaffected");
                Debug.Log("VALCRAFT ULTRA PLUS CHECK PASSED"); Debug.Log("VALCRAFT HORIZON CHECK PASSED"); Application.Quit(0);
            } catch (Exception ex) { Debug.LogException(ex); Application.Quit(1); }
            yield break;
        }
    }
}
