using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace Hardlight.Runtime.Feel
{
    // Draws the Strike beacons' near shafts (StrikeView) after the ink pass, the street fog and the extract field. Why: the shaft is alpha
    // blended with ZWrite off, so as a transparent it left no depth; the ink pass painted every depthless pixel of it as sky and the fog
    // tinted the rest with the far slabs behind it (tech-artist look pass 2026-11-21). Drawn here it is composited over the finished
    // picture, tested against the scene depth (read-only depth attachment), so buildings in front still hide it. One draw per live shaft,
    // nothing allocated per frame (pooled PassData, static render func).
    public sealed class BeaconLatePass : ScriptableRenderPass
    {
        public sealed class Item { public Transform T; public Material Mat; public Mesh Mesh; }
        public readonly List<Item> Items = new List<Item>();

        public const RenderPassEvent Event = RenderPassEvent.BeforeRenderingPostProcessing + HlFogRules.BeaconEvent;

        sealed class PassData { public List<Item> items; }

        public BeaconLatePass()
        {
            renderPassEvent = Event;
            requiresIntermediateTexture = true;
            ConfigureInput(ScriptableRenderPassInput.Depth);
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            bool any = false;
            foreach (var i in Items) if (i.T != null && i.T.gameObject.activeInHierarchy && i.Mat != null) { any = true; break; }
            if (!any) return;
            var res = frameData.Get<UniversalResourceData>();
            if (res.isActiveTargetBackBuffer) return;
            using (var b = renderGraph.AddRasterRenderPass<PassData>("Hardlight Beacon Late", out var d))
            {
                d.items = Items;
                b.SetRenderAttachment(res.activeColorTexture, 0);
                if (res.activeDepthTexture.IsValid()) b.SetRenderAttachmentDepth(res.activeDepthTexture, AccessFlags.Read);
                b.UseAllGlobalTextures(true);   // the shaft's shader reads globals only; no UseTexture on the camera depth (URP may alias it to the depth attachment, and RenderGraph rejects a pass that reads and attaches one texture)
                b.SetRenderFunc(static (PassData p, RasterGraphContext ctx) =>
                {
                    foreach (var i in p.items)
                        if (i.T != null && i.T.gameObject.activeInHierarchy && i.Mat != null) ctx.cmd.DrawMesh(i.Mesh, i.T.localToWorldMatrix, i.Mat, 0, 0);
                });
            }
        }
    }
}
