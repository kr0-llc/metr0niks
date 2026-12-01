using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace Hardlight.InkKit
{
    /// The actor jump-flood field for the ink outline (Hardlight ink look v2, finding 1 of the 2026-11-04 tech-artist review):
    /// actors (renderers in one rendering layer) are drawn into an R8 mask, the mask seeds a jump flood, and the result
    /// (the nearest actor pixel for every pixel) is handed back for InkOutlinePass to composite a constant-width line.
    /// Recorded inside InkOutlinePass.RecordRenderGraph, so mask, flood and composite go into one graph with explicit handles.
    /// Material: Hardlight/InkJfa (pass 0 ActorMask, 1 JfaInit, 2 JfaStep).
    public static class InkJumpFlood
    {
        /// The seed field's format. Seeds are pixel positions with a fraction in them (mechs .5, enemies .75, see HlInkJfa), and a half float
        /// holds a quarter exactly only below 512 (its spacing is 1 from 1024), so RG16F rounded the seeds past x 1024 and cut the outline
        /// and the mech's mask there (the garage's minigun arm at 21:9). RG16F stays only for a field no wider than 512 px; else R32G32F.
        public static GraphicsFormat FieldFormat(int width, int height) => width <= 512 && height <= 512 ? GraphicsFormat.R16G16_SFloat : GraphicsFormat.R32G32_SFloat;

        public const int MaskPass = 0, InitPass = 1, StepPass = 2, EnemyMaskPass = 3;

        class MaskData { public RendererListHandle list, enemies; public bool hasEnemies; }
        class StepData { public TextureHandle source; public Material material; public int pass; public float step; public Vector4 size; }

        static readonly List<ShaderTagId> tags = new List<ShaderTagId>
            { new ShaderTagId("UniversalForward"), new ShaderTagId("UniversalForwardOnly"), new ShaderTagId("SRPDefaultUnlit") };
        static readonly int BlitTextureId = Shader.PropertyToID("_BlitTexture"), BlitScaleBiasId = Shader.PropertyToID("_BlitScaleBias"),
            SizeId = Shader.PropertyToID("_HlJfaSize"), StepId = Shader.PropertyToID("_HlJfaStep");
        static MaterialPropertyBlock block;
        static bool warned;

        static TextureHandle Skip(string why)
        {
            if (!warned) { warned = true; Debug.LogWarning("Hardlight ink v2: no actor silhouette, " + why); }
            return TextureHandle.nullHandle;
        }

        /// Records the mask and the flood; returns the field (RG32F, pixel position of the nearest actor pixel, -1 where none)
        /// or an invalid handle when it cannot run (no depth texture, a scaled target). firstStep is a power of two (HlLook.JfaFirstStep).
        public static TextureHandle Record(RenderGraph renderGraph, ContextContainer frameData, TextureDesc colorDesc, Material material,
            uint actorLayer, int firstStep, out Vector4 size, uint enemyLayer = 0u)
        {
            size = Vector4.zero;
            var resources = frameData.Get<UniversalResourceData>();
            if (material == null) return TextureHandle.nullHandle;
            if (!resources.cameraDepthTexture.IsValid()) return Skip("the camera has no depth texture");
            if (colorDesc.sizeMode != TextureSizeMode.Explicit || colorDesc.width <= 0 || colorDesc.height <= 0)
                return Skip("the camera colour target is scaled (render scale or dynamic resolution)");
            size = new Vector4(colorDesc.width, colorDesc.height, 1f / colorDesc.width, 1f / colorDesc.height);

            var rendering = frameData.Get<UniversalRenderingData>();
            var camera = frameData.Get<UniversalCameraData>();
            var lights = frameData.Get<UniversalLightData>();

            var maskDesc = colorDesc;
            maskDesc.name = "_HlActorMask";
            maskDesc.depthBufferBits = DepthBits.None;
            maskDesc.msaaSamples = MSAASamples.None;
            maskDesc.bindTextureMS = false;
            maskDesc.clearBuffer = false;
            maskDesc.filterMode = FilterMode.Point;
            maskDesc.colorFormat = GraphicsFormat.R8_UNorm;
            var mask = renderGraph.CreateTexture(maskDesc);

            var fieldDesc = maskDesc;
            fieldDesc.name = "_HlActorJfaA";
            fieldDesc.colorFormat = FieldFormat(maskDesc.width, maskDesc.height);
            var fieldA = renderGraph.CreateTexture(fieldDesc);
            fieldDesc.name = "_HlActorJfaB";
            var fieldB = renderGraph.CreateTexture(fieldDesc);

            // the clear lives in the mask pass, which is never culled: with no actor in view the flood reads an empty mask
            using (var builder = renderGraph.AddRasterRenderPass<MaskData>("Hardlight Actor Mask", out var data))
            {
                var draw = RenderingUtils.CreateDrawingSettings(tags, rendering, camera, lights, SortingCriteria.CommonOpaque);
                draw.overrideMaterial = material;
                draw.overrideMaterialPassIndex = MaskPass;
                var filter = new FilteringSettings(RenderQueueRange.opaque, -1, actorLayer);
                data.list = renderGraph.CreateRendererList(new RendererListParams(rendering.cullResults, draw, filter));
                builder.UseRendererList(data.list);
                // enemies: a second list over their own layer, drawn after with 0.6 in the mask (a thinner line, InkOutline reads it)
                data.hasEnemies = enemyLayer != 0u;
                if (data.hasEnemies)
                {
                    var edraw = RenderingUtils.CreateDrawingSettings(tags, rendering, camera, lights, SortingCriteria.CommonOpaque);
                    edraw.overrideMaterial = material;
                    edraw.overrideMaterialPassIndex = EnemyMaskPass;
                    data.enemies = renderGraph.CreateRendererList(new RendererListParams(rendering.cullResults, edraw, new FilteringSettings(RenderQueueRange.opaque, -1, enemyLayer)));
                    builder.UseRendererList(data.enemies);
                }
                builder.UseTexture(resources.cameraDepthTexture);
                builder.SetRenderAttachment(mask, 0);
                builder.AllowPassCulling(false);
                builder.SetRenderFunc(static (MaskData d, RasterGraphContext ctx) =>
                {
                    ctx.cmd.ClearRenderTarget(false, true, Color.clear);
                    ctx.cmd.DrawRendererList(d.list);
                    if (d.hasEnemies) ctx.cmd.DrawRendererList(d.enemies);
                });
            }

            Step(renderGraph, "Hardlight JFA Init", mask, fieldA, material, InitPass, 0f, size);
            var src = fieldA; var dst = fieldB;
            for (int s = Mathf.Max(1, firstStep); s >= 1; s /= 2)
            {
                Step(renderGraph, "Hardlight JFA Step", src, dst, material, StepPass, s, size);
                var t = src; src = dst; dst = t;
            }
            return src;
        }

        static void Step(RenderGraph renderGraph, string name, TextureHandle source, TextureHandle destination, Material material, int pass, float step, Vector4 size)
        {
            using (var builder = renderGraph.AddRasterRenderPass<StepData>(name, out var data))
            {
                data.source = source; data.material = material; data.pass = pass; data.step = step; data.size = size;
                builder.UseTexture(source);
                builder.SetRenderAttachment(destination, 0);
                builder.SetRenderFunc(static (StepData d, RasterGraphContext ctx) => Draw(d, ctx));
            }
        }

        // A full-screen triangle as Blitter draws it, but with this pass's own property block, so every flood step keeps its own
        // step size (a value set on the shared material would be read when the command buffer runs, by every step alike).
        static void Draw(StepData d, RasterGraphContext ctx)
        {
            if (block == null) block = new MaterialPropertyBlock();
            block.Clear();
            RTHandle src = d.source;
            block.SetTexture(BlitTextureId, src);
            block.SetVector(BlitScaleBiasId, new Vector4(1, 1, 0, 0));
            block.SetVector(SizeId, d.size);
            block.SetFloat(StepId, d.step);
            ctx.cmd.DrawProcedural(Matrix4x4.identity, d.material, d.pass, MeshTopology.Triangles, 3, 1, block);
        }
    }
}
