using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace Valcraft
{
    // Explicit RenderGraph pass; works for the normal camera and synchronous test captures.
    public sealed class OverlayRendererFeature : ScriptableRendererFeature
    {
        sealed class OverlayPass : ScriptableRenderPass
        {
            sealed class PassData { public Overlay overlay; }

            public override void RecordRenderGraph(RenderGraph renderGraph,ContextContainer frameData)
            {
                var game=Game.ActiveOverlayGame;
                var camera=frameData.Get<UniversalCameraData>().camera;
                if (!game || !game.HasOverlay(camera)) return;
                var overlay=game.PrepareOverlay(camera);
                if (overlay==null) return;
                var resources=frameData.Get<UniversalResourceData>();
                using (var builder=renderGraph.AddRasterRenderPass<PassData>("Valcraft interface",out var data))
                {
                    data.overlay=overlay;
                    // ReadWrite preserves the scene underneath the alpha-blended interface.
                    builder.SetRenderAttachment(resources.activeColorTexture,0,AccessFlags.ReadWrite);
                    builder.AllowPassCulling(false);
                    builder.SetRenderFunc((PassData pass,RasterGraphContext ctx)=>pass.overlay.Draw(ctx.cmd));
                }
            }
        }

        OverlayPass referencePass,postPass;
        public override void Create()
        {
            // Classic keeps the validated event; HDR/bloom is composed before the HUD so text stays crisp.
            referencePass=new OverlayPass { renderPassEvent=RenderPassEvent.AfterRenderingTransparents };
            postPass=new OverlayPass { renderPassEvent=RenderPassEvent.AfterRenderingPostProcessing };
        }

        public override void AddRenderPasses(ScriptableRenderer renderer,ref RenderingData renderingData)
        {
            var game=Game.ActiveOverlayGame;
            if (game && game.HasOverlay(renderingData.cameraData.camera))
                renderer.EnqueuePass(renderingData.cameraData.postProcessEnabled ? postPass : referencePass);
        }
    }
}
