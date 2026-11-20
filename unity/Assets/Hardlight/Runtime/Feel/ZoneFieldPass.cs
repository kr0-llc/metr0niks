using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace Hardlight.Runtime.Feel
{
    // Draws the extraction zone's field (Hardlight/ZoneField, DistrictView.Field) into the camera colour after the ink pass and before the
    // post-processing, so the bloom still catches its seams. Why after the ink: the ink pass paints every pixel with no depth as night sky,
    // which would erase the dome wherever the sky is behind it, and a field that writes depth would get ink lines and the paper grade.
    // One mesh, one material, one draw; the shader tests depth itself against the camera depth texture. Nothing is allocated per frame
    // (the render graph pools PassData; the render func is static).
    public sealed class ZoneFieldPass : ScriptableRenderPass
    {
        public Mesh Mesh; public Material Material; public Matrix4x4 Matrix;

        sealed class PassData { public Mesh mesh; public Material material; public Matrix4x4 matrix; }

        /// After the ink pass and after the street fog (HlLookFogPass.Event, + 1): its own event, so the field is never fogged and never
        /// depends on the order the passes subscribed in.
        public const RenderPassEvent Event = RenderPassEvent.BeforeRenderingPostProcessing + HlFogRules.FieldEvent;

        public ZoneFieldPass()
        {
            renderPassEvent = Event;
            requiresIntermediateTexture = true;
            ConfigureInput(ScriptableRenderPassInput.Depth);
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            if (Mesh == null || Material == null) return;
            var res = frameData.Get<UniversalResourceData>();
            if (res.isActiveTargetBackBuffer) return;
            using (var b = renderGraph.AddRasterRenderPass<PassData>("Hardlight Zone Field", out var d))
            {
                d.mesh = Mesh; d.material = Material; d.matrix = Matrix;
                b.SetRenderAttachment(res.activeColorTexture, 0);
                if (res.cameraDepthTexture.IsValid()) b.UseTexture(res.cameraDepthTexture);
                b.UseAllGlobalTextures(true);
                b.SetRenderFunc(static (PassData p, RasterGraphContext ctx) => ctx.cmd.DrawMesh(p.mesh, p.matrix, p.material, 0, 0));
            }
        }
    }
}
