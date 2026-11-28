using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace Hardlight.InkKit
{
    /// The full-screen ink pass (Render Graph): reads camera colour, depth and normals, writes a new colour
    /// texture with the ink lines, sky and paper, and makes that the camera colour for post-processing.
    /// Hardlight's ink look v2 also gives it the actor jump flood (InkJumpFlood): set JfaMaterial and ActorLines, and the
    /// mask, the flood and this composite are recorded together, the field bound to the composite as _HlActorJfa.
    public class InkOutlinePass : ScriptableRenderPass
    {
        readonly Material material;

        /// Ink look v2 (HlLook sets these each frame): the actor line on, its material (Hardlight/InkJfa), the actor rendering
        /// layer, the line width in pixels, the first flood step (a power of two), the boil (0..1), and whether to declare only
        /// the textures the composite reads instead of every global texture.
        public bool ActorLines;
        public Material JfaMaterial;
        public uint ActorLayer;
        /// Enemies' own rendering layer (0 = none: one width for every actor) and their line in pixels, which the composite
        /// reads from _HlActor.w; enemies thin out with distance from 20 m (HlLook.EnemyLinePx mirrors the shader).
        public uint EnemyLayer;
        public float EnemyLinePx;
        public float ActorLinePx = 6f;
        public int JfaFirstStep = 4;
        public float ActorBoil;
        public bool NarrowGlobals;

        class PassData
        {
            public TextureHandle source;
            public Material material;
            public TextureHandle field;
            public bool actorOn;
            public Vector4 actor;
            public Vector4 size;
        }

        static readonly int BlitTextureId = Shader.PropertyToID("_BlitTexture"), BlitScaleBiasId = Shader.PropertyToID("_BlitScaleBias"),
            ActorJfaId = Shader.PropertyToID("_HlActorJfa"), ActorId = Shader.PropertyToID("_HlActor"), ActorSizeId = Shader.PropertyToID("_HlActorSize"),
            NoNormalsTexId = Shader.PropertyToID("_HlNoNormalsTex");
        static MaterialPropertyBlock block;
        static bool SkipNormalsPrepass => Application.platform == RuntimePlatform.WebGLPlayer;

        public InkOutlinePass(Material material, RenderPassEvent evt = RenderPassEvent.BeforeRenderingPostProcessing)
        {
            this.material = material;
            renderPassEvent = evt;
            requiresIntermediateTexture = true;
            // WebGL skips DepthNormals prepass to avoid rendering the scene geometry a second time per frame.
            ConfigureInput(SkipNormalsPrepass ? ScriptableRenderPassInput.Depth : ScriptableRenderPassInput.Depth | ScriptableRenderPassInput.Normal);
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            if (material == null) return;
            var resources = frameData.Get<UniversalResourceData>();
            if (resources.isActiveTargetBackBuffer) return;

            TextureHandle source = resources.activeColorTexture;
            TextureDesc desc = renderGraph.GetTextureDesc(source);

            TextureHandle field = TextureHandle.nullHandle;
            Vector4 size = Vector4.zero;
            if (ActorLines && JfaMaterial != null)
                field = InkJumpFlood.Record(renderGraph, frameData, desc, JfaMaterial, ActorLayer, JfaFirstStep, out size, EnemyLayer);

            desc.name = "_InkOutlineColor";
            desc.clearBuffer = false;
            desc.depthBufferBits = DepthBits.None;
            TextureHandle destination = renderGraph.CreateTexture(desc);

            bool noNormals = SkipNormalsPrepass || !resources.cameraNormalsTexture.IsValid();
            material.SetFloat(NoNormalsTexId, noNormals ? 1f : 0f);

            using (var builder = renderGraph.AddRasterRenderPass<PassData>("Ink Outline", out var data))
            {
                data.source = source;
                data.material = material;
                data.field = field;
                data.actorOn = field.IsValid();
                data.actor = new Vector4(1f, ActorLinePx, ActorBoil, EnemyLayer != 0u ? EnemyLinePx : 0f);
                data.size = size;
                builder.UseTexture(source);
                if (resources.cameraDepthTexture.IsValid()) builder.UseTexture(resources.cameraDepthTexture);
                if (!noNormals && resources.cameraNormalsTexture.IsValid()) builder.UseTexture(resources.cameraNormalsTexture);
                if (data.actorOn) builder.UseTexture(field);
                if (!NarrowGlobals) builder.UseAllGlobalTextures(true);
                builder.SetRenderAttachment(destination, 0);
                builder.SetRenderFunc(static (PassData d, RasterGraphContext ctx) => Execute(d, ctx));
            }
            resources.cameraColor = destination;
        }

        static void Execute(PassData d, RasterGraphContext ctx)
        {
            if (!d.actorOn)
            {
                Blitter.BlitTexture(ctx.cmd, d.source, new Vector4(1, 1, 0, 0), d.material, 0);
                return;
            }
            // the same full-screen triangle Blitter draws, with the actor field in this pass's own property block
            if (block == null) block = new MaterialPropertyBlock();
            block.Clear();
            RTHandle src = d.source, field = d.field;
            block.SetTexture(BlitTextureId, src);
            block.SetVector(BlitScaleBiasId, new Vector4(1, 1, 0, 0));
            block.SetTexture(ActorJfaId, field);
            block.SetVector(ActorId, d.actor);
            block.SetVector(ActorSizeId, d.size);
            ctx.cmd.DrawProcedural(Matrix4x4.identity, d.material, 0, MeshTopology.Triangles, 3, 1, block);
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
