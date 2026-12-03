using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace Hardlight.Runtime.Dressing
{
    /// NetWorld, a look MOCK (kr0 2026-12-03: "Netsight look for the whole world", nothing ships): technique 1 Edge (a full-screen navy grade with
    /// depth and normal edge lines, world materials unchanged), 2 Wire (every opaque world renderer on Hardlight/NetsightWire, actors bright cyan or
    /// magenta wire), 3 Hybrid (Wire plus the screen pass: scanlines, sweep band, chromatic offset, a few extra edge lines). Off() puts everything back.
    /// View only, no compile-time pack dependency. The screen pass is enqueued per camera from script (like InkLook), so no renderer asset is touched.
    public static class HlNetWorld
    {
        public const int EdgeT = 1, WireT = 2, HybridT = 3;
        public static int Technique { get; private set; }
        static HlNetWorldDriver driver;

        public static void Apply(int technique)
        {
            if (technique < 1 || technique > 3) { Off(); return; }
            Technique = technique;
            if (driver == null) driver = new GameObject("networld").AddComponent<HlNetWorldDriver>();
            driver.Set(technique);
        }

        public static void Off()
        {
            Technique = 0;
            if (driver != null) { driver.Clear(); Object.Destroy(driver.gameObject); driver = null; }
        }
    }

    public sealed class HlNetWorldDriver : MonoBehaviour
    {
        readonly Dictionary<Renderer, Material[]> originals = new Dictionary<Renderer, Material[]>();
        readonly Dictionary<(Material, int), Material> copies = new Dictionary<(Material, int), Material>();
        readonly HashSet<Renderer> seen = new HashSet<Renderer>();
        Material post; Shader wire; NetWorldPass pass;
        int tech; float next;
        readonly Dictionary<Camera, (CameraClearFlags, Color)> clears = new Dictionary<Camera, (CameraClearFlags, Color)>();

        public void Set(int t)
        {
            tech = t; wire = Shader.Find("Hardlight/NetsightWire");
            var ps = Shader.Find("Hidden/Hardlight/NetWorldPost");
            if (post == null && ps != null) post = new Material(ps) { name = "NetWorld post" };
            if (pass == null) pass = new NetWorldPass { material = post };
            // grade, edges, scan, chromatic px | sweep, sky, time
            pass.nw0 = t == 1 ? new Vector4(1f, 1.0f, 1f, 1.5f) : t == 3 ? new Vector4(0f, 0.55f, 0.8f, 1.2f) : new Vector4(0f, 0f, 0f, 0f);
            pass.nw1y = 1f; pass.sweep = t == 2 ? 0f : 1f; pass.on = true;
            RenderPipelineManager.beginCameraRendering -= Enqueue; RenderPipelineManager.beginCameraRendering += Enqueue;
            Restore(); next = 0;
            if (t != 1) Scan();
            foreach (var c in Camera.allCameras) if (c.targetTexture == null || true) { if (!clears.ContainsKey(c)) clears[c] = (c.clearFlags, c.backgroundColor); if (t != 1) { c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(0.01f, 0.025f, 0.07f); } }
        }

        public void Clear()
        {
            RenderPipelineManager.beginCameraRendering -= Enqueue;
            Restore();
            foreach (var kv in clears) if (kv.Key != null) { kv.Key.clearFlags = kv.Value.Item1; kv.Key.backgroundColor = kv.Value.Item2; }
            clears.Clear();
            if (pass != null) pass.on = false;
            if (post != null) Destroy(post);
        }

        void OnDestroy() { RenderPipelineManager.beginCameraRendering -= Enqueue; }

        void Enqueue(ScriptableRenderContext ctx, Camera cam)
        {
            if (pass == null || !pass.on || post == null || cam.cameraType != CameraType.Game) return;
            cam.GetUniversalAdditionalCameraData().scriptableRenderer?.EnqueuePass(pass);
        }

        void Update()
        {
            if (pass != null) pass.time = Time.unscaledTime;
            if (tech == 1 || Time.unscaledTime < next) return;
            next = Time.unscaledTime + 0.5f; Scan();
        }

        void Scan()
        {
            if (wire == null) return;
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsInactive.Include))
            {
                if (r == null || !seen.Add(r)) continue;
                if (r is ParticleSystemRenderer || r is LineRenderer || r is TrailRenderer) continue;
                if (r.gameObject.layer == 5) continue;   // UI
                int actor = (r.renderingLayerMask & 0x200u) != 0 ? 2 : (r.gameObject.layer == 8 || (r.renderingLayerMask & 0x100u) != 0) ? 1 : 0;
                var mats = r.sharedMaterials; Material[] orig = null;
                for (int i = 0; i < mats.Length; i++)
                {
                    var src = mats[i];
                    if (src == null || src.shader == null || src.renderQueue >= 2450 || src.shader == wire) continue;
                    if (!copies.TryGetValue((src, actor), out var t))
                    {
                        t = new Material(wire) { name = src.name + " (networld)" };
                        t.SetFloat("_Actor", actor);
                        if (src.IsKeywordEnabled("_EMISSION") && src.HasProperty("_EmissionColor")) { var e = src.GetColor("_EmissionColor"); t.SetFloat("_Glow", Mathf.Clamp01(Mathf.Max(e.r, e.g, e.b))); }
                        copies[(src, actor)] = t;
                    }
                    if (orig == null) orig = (Material[])mats.Clone();
                    mats[i] = t;
                }
                if (orig != null) { originals[r] = orig; r.sharedMaterials = mats; }
            }
        }

        void Restore()
        {
            foreach (var kv in originals) if (kv.Key != null) kv.Key.sharedMaterials = kv.Value;
            originals.Clear(); seen.Clear();
            foreach (var c in copies.Values) if (c != null) Destroy(c);
            copies.Clear();
        }
    }

    sealed class NetWorldPass : ScriptableRenderPass
    {
        public Material material; public bool on; public Vector4 nw0; public float nw1y, sweep, time;
        class Data { public TextureHandle src; public Material mat; }
        public NetWorldPass()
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
            desc.name = "_NetWorldColor"; desc.clearBuffer = false; desc.depthBufferBits = DepthBits.None;
            var dst = rg.CreateTexture(desc);
            material.SetVector("_NW0", nw0); material.SetVector("_NW1", new Vector4(sweep, nw1y, time, 0));
            using (var b = rg.AddRasterRenderPass<Data>("NetWorld", out var d))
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
