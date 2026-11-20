using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace Hardlight.Runtime.Feel
{
    // Draws Hardlight/StreetFog into the camera colour after the ink pass and before the post stack (the ZoneFieldPass pattern): pass 0
    // the height fog (one procedural full-screen triangle, no mesh), pass 1 the lamp glow mesh (HlWeather.GlowMesh, one draw for every lamp).
    // Why after the ink: the ink pass paints every pixel with no depth as sky, which would erase a halo against the sky; the bloom after it
    // still catches the halo cores. Both shaders test the camera depth texture themselves (no depth attachment here). Skipped when the
    // camera has no depth texture or draws straight to the back buffer. Nothing allocated per frame (pooled PassData, static render func).
    public sealed class HlLookFogPass : ScriptableRenderPass
    {
        public Material Material; public Mesh Glow; public bool GlowOn, FogOn = true;
        /// After the ink pass (BeforeRenderingPostProcessing) and before the extract field (ZoneFieldPass.Event): the objective is never fogged,
        /// whatever order the two subscribed to beginCameraRendering in (reviewer round 1 should-fix 1).
        public const RenderPassEvent Event = RenderPassEvent.BeforeRenderingPostProcessing + HlFogRules.FogEvent;

        sealed class PassData { public Material material; public Mesh glow; public bool fog; }

        public HlLookFogPass()
        {
            renderPassEvent = Event;
            requiresIntermediateTexture = true;
            ConfigureInput(ScriptableRenderPassInput.Depth);
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            if (Material == null || (!FogOn && !(GlowOn && Glow != null))) return;
            var res = frameData.Get<UniversalResourceData>();
            if (res.isActiveTargetBackBuffer || !res.cameraDepthTexture.IsValid()) return;
            using (var b = renderGraph.AddRasterRenderPass<PassData>("Hardlight Street Fog", out var d))
            {
                d.material = Material;
                d.glow = GlowOn && Glow != null && Glow.vertexCount > 0 ? Glow : null;
                d.fog = FogOn;
                b.SetRenderAttachment(res.activeColorTexture, 0);
                b.UseTexture(res.cameraDepthTexture);
                b.UseAllGlobalTextures(true);
                b.SetRenderFunc(static (PassData p, RasterGraphContext ctx) =>
                {
                    if (p.fog) ctx.cmd.DrawProcedural(Matrix4x4.identity, p.material, 0, MeshTopology.Triangles, 3);
                    if (p.glow != null) ctx.cmd.DrawMesh(p.glow, Matrix4x4.identity, p.material, 0, 1);
                });
            }
        }
    }
}
