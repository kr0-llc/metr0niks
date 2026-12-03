using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace Hardlight.Runtime.Dressing
{
    /// The full-screen part of the vision look (Hidden/Hardlight/NetsightPost): navy sky, soft silhouette edges, subtle scanlines and the glitch wipe that
    /// hides the material swap. Enqueued per camera from script (like InkLook), so no renderer asset is touched.
    sealed class NetsightVisionPass : ScriptableRenderPass
    {
        public Material material; public bool on; public Vector4 nw0; public float sky = 1f, sweep, time, cover;
        class Data { public TextureHandle src; public Material mat; }
        public NetsightVisionPass()
        {
            renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing; requiresIntermediateTexture = true;
            ConfigureInput(ScriptableRenderPassInput.Depth | ScriptableRenderPassInput.Normal);
        }
        public override void RecordRenderGraph(RenderGraph rg, ContextContainer frameData)
        {
            if (material == null) return;
            var res = frameData.Get<UniversalResourceData>();
            if (res.isActiveTargetBackBuffer) return;
            var src = res.activeColorTexture; var desc = rg.GetTextureDesc(src);
            desc.name = "_NetsightVisionColor"; desc.clearBuffer = false; desc.depthBufferBits = DepthBits.None;
            var dst = rg.CreateTexture(desc);
            material.SetVector("_NW0", nw0); material.SetVector("_NW1", new Vector4(sweep, sky, time, cover));
            using (var b = rg.AddRasterRenderPass<Data>("NetsightVision", out var d))
            {
                d.src = src; d.mat = material;
                b.UseTexture(src);
                if (res.cameraDepthTexture.IsValid()) b.UseTexture(res.cameraDepthTexture);
                if (res.cameraNormalsTexture.IsValid()) b.UseTexture(res.cameraNormalsTexture);
                b.UseAllGlobalTextures(true);
                b.SetRenderAttachment(dst, 0);
                b.SetRenderFunc(static (Data x, RasterGraphContext c) => Blitter.BlitTexture(c.cmd, x.src, new Vector4(1, 1, 0, 0), x.mat, 0));
            }
            res.cameraColor = dst;
        }
    }
}
