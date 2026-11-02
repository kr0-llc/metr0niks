using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace Hardlight.InkKit
{
    /// The full-screen ink pass (Render Graph): reads camera colour, depth and normals, writes a new colour
    /// texture with the ink lines, sky and paper, and makes that the camera colour for post-processing.
    public class InkOutlinePass : ScriptableRenderPass
    {
        readonly Material material;

        class PassData
        {
            public TextureHandle source;
            public Material material;
        }

        public InkOutlinePass(Material material, RenderPassEvent evt = RenderPassEvent.BeforeRenderingPostProcessing)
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
            desc.name = "_InkOutlineColor";
            desc.clearBuffer = false;
            desc.depthBufferBits = DepthBits.None;
            TextureHandle destination = renderGraph.CreateTexture(desc);

            using (var builder = renderGraph.AddRasterRenderPass<PassData>("Ink Outline", out var data))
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

    /// Add this to a URP renderer (Renderer asset > Add Renderer Feature > Ink Outline) to turn the ink lines on
    /// for every camera that uses that renderer. Scenes that can't touch the shared renderer asset can instead
    /// leave InkLook.injectPass on, which enqueues the same pass from script for its camera.
    public class InkOutlineFeature : ScriptableRendererFeature
    {
        public Shader shader;
        public RenderPassEvent passEvent = RenderPassEvent.BeforeRenderingPostProcessing;
        Material material;
        InkOutlinePass pass;

        /// True while a renderer feature is live, so InkLook doesn't enqueue a second pass.
        public static bool FeatureActive { get; private set; }

        public override void Create()
        {
            if (shader == null) shader = Shader.Find("Hardlight/Kit/InkOutline");
            if (shader != null) material = CoreUtils.CreateEngineMaterial(shader);
            pass = new InkOutlinePass(material, passEvent);
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            var type = renderingData.cameraData.cameraType;
            if (material == null || (type != CameraType.Game && type != CameraType.SceneView)) return;
            FeatureActive = true;
            renderer.EnqueuePass(pass);
        }

        protected override void Dispose(bool disposing)
        {
            FeatureActive = false;
            CoreUtils.Destroy(material);
        }
    }
}
