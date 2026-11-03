using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace Metr0niks.MetroLab.Rendering
{
    // Metro Lab's own ink stack (view only). The InkPoc idea, owned by this lab so it can change:
    // a Sobel outline on depth and normals with distance-scaled width, pigment pooling, indigo haze, sky and paper.

    /// The full-screen ink pass (Render Graph): reads camera colour, depth and normals, writes a new colour texture.
    public sealed class MetroInkOutlinePass : ScriptableRenderPass
    {
        readonly Material material;

        class PassData { public TextureHandle source; public Material material; }

        public MetroInkOutlinePass(Material material, RenderPassEvent evt = RenderPassEvent.BeforeRenderingPostProcessing)
        {
            this.material = material;
            renderPassEvent = evt;
            requiresIntermediateTexture = true;
            ConfigureInput(ScriptableRenderPassInput.Depth | ScriptableRenderPassInput.Normal);
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            if (material == null) return;
            var resources = frameData.Get<UniversalResourceData>();
            if (resources.isActiveTargetBackBuffer) return;

            TextureHandle source = resources.activeColorTexture;
            TextureDesc desc = renderGraph.GetTextureDesc(source);
            desc.name = "_MetroInkColor";
            desc.clearBuffer = false;
            desc.depthBufferBits = DepthBits.None;
            TextureHandle destination = renderGraph.CreateTexture(desc);

            using (var builder = renderGraph.AddRasterRenderPass<PassData>("Metro Ink Outline", out var data))
            {
                data.source = source;
                data.material = material;
                builder.UseTexture(source);
                if (resources.cameraDepthTexture.IsValid()) builder.UseTexture(resources.cameraDepthTexture);
                if (resources.cameraNormalsTexture.IsValid()) builder.UseTexture(resources.cameraNormalsTexture);
                builder.UseAllGlobalTextures(true);
                builder.SetRenderAttachment(destination, 0);
                builder.SetRenderFunc((PassData d, RasterGraphContext ctx) =>
                    Blitter.BlitTexture(ctx.cmd, d.source, new Vector4(1, 1, 0, 0), d.material, 0));
            }
            resources.cameraColor = destination;
        }
    }

    /// Add this to a URP renderer to turn the Metro ink pass on for every camera of that renderer. Metro Lab does not
    /// edit the shared renderer asset: MetroInkLook enqueues the same pass from script for its camera.
    public sealed class MetroInkOutlineFeature : ScriptableRendererFeature
    {
        public Shader shader;
        Material material;
        MetroInkOutlinePass pass;

        public override void Create()
        {
            if (shader == null) shader = Shader.Find("MetroLab/InkOutline");
            if (shader != null) material = CoreUtils.CreateEngineMaterial(shader);
            pass = new MetroInkOutlinePass(material);
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            var type = renderingData.cameraData.cameraType;
            if (material == null || (type != CameraType.Game && type != CameraType.SceneView)) return;
            renderer.EnqueuePass(pass);
        }

        protected override void Dispose(bool disposing) => CoreUtils.Destroy(material);
    }
}
