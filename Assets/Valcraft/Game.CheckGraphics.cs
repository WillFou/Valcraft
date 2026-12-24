using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Valcraft
{
    public sealed partial class Game
    {
        void CheckDetailAtlasAndDragon()
        {
            Require(atlas && detailAtlas && atlas.width==128 && atlas.height==128 &&
                detailAtlas.width==256 && detailAtlas.height==256 && detailAtlas.filterMode==FilterMode.Point,
                "0.17 two point-sampled atlases");
            Color32[] reference=atlas.GetPixels32(), enhanced=detailAtlas.GetPixels32();
            int changed=0, protectedTiles=0;
            for (int y=0;y<atlas.height;y++)
            for (int x=0;x<atlas.width;x++)
            {
                int tile=x/Palette.N+(y/Palette.N)*Palette.Columns;
                Color32 a=reference[y*atlas.width+x];
                for (int dy=0;dy<2;dy++)
                for (int dx=0;dx<2;dx++)
                {
                    Color32 b=enhanced[(2*y+dy)*detailAtlas.width+2*x+dx];
                    if (a.a!=b.a) throw new InvalidOperationException("Atlas alpha mismatch: "+x+","+y);
                    bool same=a.r==b.r && a.g==b.g && a.b==b.b;
                    if (!same) changed++;
                    if (tile==9 || tile==13 || tile==16 || (tile>=33 && tile<=36) ||
                        (tile>=49 && tile<=51) || tile==60 || tile==62)
                    {
                        if (!same) throw new InvalidOperationException("Protected atlas tile "+tile);
                        protectedTiles++;
                    }
                }
            }
            Require(changed>0 && protectedTiles>0,"0.17 detail changes RGB only; 65536 alpha values preserved");
            foreach (string name in new[]{"Valley","Creature","Dawn","Lake"})
            {
                var shader=Resources.Load<Shader>(name);
                Require(shader && shader.isSupported,"0.17 shader supported: "+name);
            }
            bool bound=false;
            foreach (var renderer in GetComponentsInChildren<MeshRenderer>(true))
                if (renderer.sharedMaterial && renderer.sharedMaterial.shader.name=="Valcraft/Valley" &&
                    renderer.sharedMaterial.GetTexture("_ValDetailTex")==detailAtlas) { bound=true; break; }
            Require(bound,"0.17 detail atlas bound to the real terrain material");
            var block=new MaterialPropertyBlock();
            int skin=0, eyes=0;
            foreach (var renderer in wyrm.GetComponentsInChildren<MeshRenderer>(true))
            {
                renderer.GetPropertyBlock(block);
                bool scale=block.GetFloat("_ValCreatureDetail")>.5f;
                bool emission=block.GetFloat("_ValCreatureEmission")>.5f;
                if (scale) skin++;
                if (emission) eyes++;
                if (scale && emission) throw new InvalidOperationException("Dragon emission and scales overlap");
            }
            Require(skin>=4 && eyes>=2,"0.17 dragon scale tags and preserved emissive eyes");
        }

        IEnumerator CheckGraphicsProfiles()
        {
            var frame=new WaitForEndOfFrame();
            string folder="Graphics-check";
            for (int i=0;i<8;i++) yield return frame;
            try
            {
                Directory.CreateDirectory(Path.Combine(Application.dataPath,"..",folder));
                Require(GraphicsReady,"All quality and bloom assets are available");
                CheckDetailAtlasAndDragon();
                RenderPreview();
                ClickMenu(new Vector2(mid,610));
                Require(mode==ScreenMode.Graphics && previous==ScreenMode.Title,"Graphics menu from title");
                RenderPreview();
            }
            catch (Exception ex) { Debug.LogException(ex); Application.Quit(1); yield break; }
            for (int quality=0;quality<=2;quality++)
            {
                try
                {
                    ClickMenu(new Vector2(mid+(quality-1)*208,188));
                    Require(graphicsQuality==quality,"Quality selected via menu: "+quality);
                }
                catch (Exception ex) { Debug.LogException(ex); Application.Quit(1); yield break; }
                // Unity binds a changed SRP asset on the first frame that follows the selection.
                yield return frame; yield return frame;
                try
                {
                    var active=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
                    Require(active==graphicsPipelines[quality],"Active URP asset "+quality);
                    Require(active.msaaSampleCount==(quality==2 ? 4 : 2),"MSAA setting "+quality);
                    Require(active.mainLightShadowmapResolution==(quality==2 ? 4096 : 2048),"Shadow map setting "+quality);
                    Require(graphicsCamera.renderPostProcessing==(quality>0) && eye.allowHDR==(quality>0),"Camera post-processing "+quality);
                    Require(graphicsVolume.enabled==(quality>0),"Bloom volume "+quality);
                    Require(Mathf.Approximately(Shader.GetGlobalVector(GraphicsId).x,quality),"Shader profile "+quality);
                    var visuals=Shader.GetGlobalVector(VisualsId);
                    Require(visuals.x==(quality==2 ? 1f : quality==1 ? .65f : 0f) &&
                        visuals.y==(quality==2 ? .11f : quality==1 ? .065f : 0f) &&
                        visuals.z==(quality>0 ? 1f : 0f),"0.17 visual defaults "+quality);
                    Require(graphicsCamera.requiresDepthOption==(quality>0 ? CameraOverrideOption.On : originalDepthOption),
                        "0.17 depth request "+quality);
                    Capture(Path.Combine(folder,"Menu-"+quality));
                    // Same fixed position and gameplay state in all profiles; water and sky are animated.
                    mode=ScreenMode.Playing;
                    Capture(Path.Combine(folder,"Vallee-"+quality));
                    mode=ScreenMode.Graphics;
                    RenderPreview();
                }
                catch (Exception ex) { Debug.LogException(ex); Application.Quit(1); yield break; }
            }
            try
            {
                // Keep the earlier profile checks; compare 0.17 against the same Ultra settings
                // with just the two new options disabled, in a fixed view above the central lake.
                Vector3 oldPosition=eye.transform.position; Quaternion oldRotation=eye.transform.rotation;
                Vector4 oldGraphics=Shader.GetGlobalVector(GraphicsId);
                float oldWater=Shader.GetGlobalFloat(WaterId);
                ClickMenu(new Vector2(mid-156,550));
                Require(!detailEnabled && Shader.GetGlobalVector(VisualsId).x==0 &&
                    Shader.GetGlobalVector(VisualsId).z==0 && graphicsCamera.requiresDepthOption==originalDepthOption,
                    "0.17 details off, depth request restored");
                ClickMenu(new Vector2(mid+156,550));
                Require(!vegetationWind && Shader.GetGlobalVector(VisualsId)==Vector4.zero &&
                    Shader.GetGlobalFloat(AuroraId)==0 && Shader.GetGlobalVector(GraphicsId)==oldGraphics &&
                    Shader.GetGlobalFloat(WaterId)==oldWater,"0.17 both options off, previous effects retained");
                mode=ScreenMode.Playing;
                eye.transform.SetPositionAndRotation(new Vector3(96.5f,22,82),Quaternion.Euler(28,0,0));
                Capture(Path.Combine(folder,"Lac-017-effets-off"));
                mode=ScreenMode.Graphics; RenderPreview();
                ClickMenu(new Vector2(mid-156,550));
                ClickMenu(new Vector2(mid+156,550));
                Require(detailEnabled && vegetationWind && Shader.GetGlobalVector(VisualsId).z==1 &&
                    graphicsCamera.requiresDepthOption==CameraOverrideOption.On,"0.17 both options restored");
                mode=ScreenMode.Playing;
                Capture(Path.Combine(folder,"Lac-017-effets-on"));
                eye.transform.SetPositionAndRotation(oldPosition,oldRotation);
                mode=ScreenMode.Graphics; RenderPreview();
                ClickMenu(new Vector2(mid-156,317));
                Require(!bloomEnabled && !graphicsCamera.renderPostProcessing && !eye.allowHDR && !graphicsVolume.enabled,
                    "Bloom off from graphics menu");
                Require(Shader.GetGlobalVector(GraphicsId).y==0,"Emission disabled with bloom");
                ClickMenu(new Vector2(mid+156,317));
                Require(!waterEnabled && Shader.GetGlobalFloat(WaterId)==0,"Water advanced toggle");
                Require(Shader.GetGlobalVector(VisualsId).z==0 && graphicsCamera.requiresDepthOption==originalDepthOption &&
                    Shader.GetGlobalVector(VisualsId).x>0,"0.17 water depth off independently");
                ClickMenu(new Vector2(mid-156,381));
                Require(showFps,"FPS display toggle");
                ClickMenu(new Vector2(mid+156,381));
                Require(vSyncEnabled && QualitySettings.vSyncCount==1,"VSync toggle");
                ClickMenu(new Vector2(mid+156,381));
                Require(!vSyncEnabled && QualitySettings.vSyncCount==0,"VSync off");
                ClickMenu(new Vector2(mid+156,445));
                Require(Application.targetFrameRate==165,"Frame rate limit cycle");
                ClickMenu(new Vector2(mid-156,445));
                Require(!particlesEnabled,"Particles toggle");
                ClickMenu(new Vector2(mid-208,188));
                Require(graphicsQuality==0 && !eye.allowHDR && !graphicsCamera.renderPostProcessing,"Return to Classic");
                Require(Shader.GetGlobalVector(VisualsId)==Vector4.zero && Shader.GetGlobalFloat(AuroraId)==0 &&
                    graphicsCamera.requiresDepthOption==originalDepthOption,"0.17 Classic disables all new effects");
            }
            catch (Exception ex) { Debug.LogException(ex); Application.Quit(1); yield break; }
            yield return frame; yield return frame;
            try
            {
                Capture(Path.Combine(folder,"Retour-classique"));
                ClickMenu(new Vector2(mid,602));
                Require(mode==ScreenMode.Title,"Back to title");
                Debug.Log("VALCRAFT GRAPHICS CHECK PASSED");
                Application.Quit();
            }
            catch (Exception ex) { Debug.LogException(ex); Application.Quit(1); }
        }
    }
}
