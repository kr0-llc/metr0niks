using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace Hardlight.Runtime.Feel
{
    // Draws the molten glow's one mesh (HlMoltenGlow, Hardlight/Molten) into the camera colour after the ink pass and before the post stack, as
    // ZoneFieldPass does: the ink pass paints every pixel with no depth as sky, which would erase a card against the sky, and the bloom after it
    // still catches the hot cores. One mesh, one material, one draw; the shader tests the camera depth texture itself. Nothing is allocated per
    // frame (the render graph pools PassData; the render func is static).
    public sealed class HlMoltenPass : ScriptableRenderPass
    {
        public Mesh Mesh; public Material Material;

        sealed class PassData { public Mesh mesh; public Material material; }

        /// Beside the street fog (the same event): the glow is a lamp of its own, drawn over the haze, never fogged by it.
        public const RenderPassEvent Event = RenderPassEvent.BeforeRenderingPostProcessing + HlFogRules.FogEvent;

        public HlMoltenPass()
        {
            renderPassEvent = Event;
            requiresIntermediateTexture = true;
            ConfigureInput(ScriptableRenderPassInput.Depth);
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            if (Mesh == null || Material == null || Mesh.vertexCount == 0) return;
            var res = frameData.Get<UniversalResourceData>();
            if (res.isActiveTargetBackBuffer || !res.cameraDepthTexture.IsValid()) return;
            using (var b = renderGraph.AddRasterRenderPass<PassData>("Hardlight Molten Glow", out var d))
            {
                d.mesh = Mesh; d.material = Material;
                b.SetRenderAttachment(res.activeColorTexture, 0);
                b.UseTexture(res.cameraDepthTexture);
                b.UseAllGlobalTextures(true);
                b.SetRenderFunc(static (PassData p, RasterGraphContext ctx) => ctx.cmd.DrawMesh(p.mesh, Matrix4x4.identity, p.material, 0, 0));
            }
        }
    }
}
