using Hardlight.InkKit;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Rendering.RenderGraphModule;

namespace Hardlight.Runtime.Feel
{
    // The Hardlight ink look against art/boards-hardlight/ink-*.jpg. It re-tunes what HlRunner built (InkPoc's InkLook
    // globals, the Volume, fog, moon) without editing InkPoc, and swaps InkPoc's outline pass for Hardlight's
    // weighted one (heavy silhouettes, fine interior lines). It frames the chase camera over the shoulder with the
    // mech lower-left, and feeds the see-through stipple (blockers between the camera and the mech fade; GF-3).
    public sealed class HlLook : MonoBehaviour
    {
        [Header("Lines (px at 1080p)")]
        public float Silhouette = 3f, Interior = 0.9f, InteriorDarkness = 0.7f, ThinFrom = 30f;
        [Header("See-through")]
        public bool SeeThrough = true;
        public float SeeRadius = 6.5f, SeeKeep = 0.18f, SeeStop = 4.5f;
        [Header("Sky haze")]
        public Color SkyHaze = new Color(0.95f, 0.3f, 0.62f, 0.32f);

        HlRunner runner;
        Material outlineMat;
        HlInkPass pass;
        InkLook ink;
        static readonly int FocusId = Shader.PropertyToID("_HlFocus"), FadeId = Shader.PropertyToID("_HlFade"),
            LineId = Shader.PropertyToID("_HlLine"), SkyId = Shader.PropertyToID("_HlSky");

        public void Init(HlRunner r)
        {
            runner = r;
            ink = FindAnyObjectByType<InkLook>();
            if (ink != null)
            {
                ink.injectPass = false;               // Hardlight's own pass below draws the lines
                ink.lineBoil = 0.4f; ink.boilFps = 8f; ink.lineDarkness = 0.95f;
                ink.depthSensitivity = 7f; ink.normalSensitivity = 1.3f; ink.depthThreshold = 0.2f; ink.normalThreshold = 0.5f;
                ink.lineColor = new Color(0.05f, 0.04f, 0.09f);
                ink.wash = 0.38f; ink.litThreshold = 0.4f; ink.midThreshold = 0.1f; ink.rampWobble = 0.1f;
                ink.shadowTint = new Color(0.43f, 0.44f, 0.64f);
                ink.hatch = 0.3f; ink.hatchPerMetre = 2.2f; ink.hatchColor = new Color(0.1f, 0.09f, 0.2f);
                ink.paperGrain = 0.08f; ink.paperTint = 0.05f; ink.paperFibre = 0.04f;
                ink.skyTop = new Color(0.07f, 0.07f, 0.15f); ink.skyBottom = new Color(0.2f, 0.19f, 0.32f);
                ink.Apply();
            }
            outlineMat = CoreUtils.CreateEngineMaterial(HlPalette.Outline);
            pass = new HlInkPass(outlineMat);
            RenderPipelineManager.beginCameraRendering += Enqueue;

            RenderSettings.fogColor = new Color(0.17f, 0.17f, 0.28f);
            RenderSettings.fogStartDistance = 60f; RenderSettings.fogEndDistance = 380f;
            RenderSettings.ambientLight = new Color(0.27f, 0.28f, 0.4f);
            if (r.Cam != null) r.Cam.backgroundColor = new Color(0.08f, 0.08f, 0.18f);
            foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Exclude))
                if (l.type == LightType.Directional) { l.color = new Color(0.86f, 0.88f, 1f); l.intensity = 1.2f; }

            var vol = FindAnyObjectByType<Volume>();
            if (vol != null && vol.sharedProfile != null)
            {
                var p = vol.sharedProfile;
                if (p.TryGet(out Bloom bloom)) { bloom.threshold.Override(1.0f); bloom.intensity.Override(1.25f); bloom.scatter.Override(0.5f); }
                if (p.TryGet(out Vignette vig)) { vig.intensity.Override(0.36f); vig.color.Override(new Color(0.05f, 0.03f, 0.12f)); }
                if (p.TryGet(out ColorAdjustments grade)) { grade.contrast.Override(20f); grade.saturation.Override(-4f); grade.colorFilter.Override(new Color(0.98f, 0.98f, 1f)); }
                if (p.TryGet(out SplitToning split)) { split.shadows.Override(new Color(0.42f, 0.42f, 0.56f)); split.highlights.Override(new Color(0.52f, 0.5f, 0.5f)); split.balance.Override(-20f); }
            }

            // over the shoulder: the mech sits lower-left and the crosshair has the centre of the screen (ink-gameplay.jpg);
            // blockers between the lens and the mech stipple out, so the camera only pulls in for a wall right behind it
            var c = r.Chase;
            c.Distance = 22f; c.Height = 11.5f; c.Shoulder = 7.5f; c.MinDistance = 15f; c.WallGap = 1.2f; c.Fov = 56f; c.FovUnderDeck = 66f;
        }

        // a near-level look down the street at the start of a raid (the boards' eye line); the mouse takes it from there
        public const float StartPitch = 5f;

        void OnDestroy()
        {
            RenderPipelineManager.beginCameraRendering -= Enqueue;
            Shader.SetGlobalVector(FadeId, Vector4.zero);
            if (outlineMat != null) CoreUtils.Destroy(outlineMat);
            if (ink != null) ink.injectPass = true;
        }

        void Enqueue(ScriptableRenderContext ctx, Camera cam)
        {
            if (outlineMat == null || InkOutlineFeature.FeatureActive) return;
            if (cam.cameraType != CameraType.Game && cam.cameraType != CameraType.SceneView) return;
            cam.GetUniversalAdditionalCameraData().scriptableRenderer?.EnqueuePass(pass);
        }

        void LateUpdate()
        {
            float k = Screen.height / 1080f;
            Shader.SetGlobalVector(LineId, new Vector4(Silhouette * Mathf.Max(0.6f, k), Interior * Mathf.Max(0.6f, k), InteriorDarkness, ThinFrom));
            Shader.SetGlobalVector(SkyId, SkyHaze);
            if (runner == null || runner.Actors == null || runner.Actors.Mechs.Count == 0) return;
            var mv = runner.Actors.Mechs[0];
            var feet = Vector3.Lerp(mv.Prev, mv.Cur, runner.Alpha);
            Shader.SetGlobalVector(FocusId, new Vector4(feet.x, feet.y + 5.5f, feet.z, SeeRadius));
            Shader.SetGlobalVector(FadeId, new Vector4(SeeThrough ? 1 : 0, SeeKeep, SeeStop, 0));
        }
    }

    // The ink pass, as InkPoc's InkOutlinePass (Render Graph) with Hardlight's material.
    public sealed class HlInkPass : ScriptableRenderPass
    {
        readonly Material material;
        class PassData { public TextureHandle source; public Material material; }

        public HlInkPass(Material m)
        {
            material = m;
            renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
            requiresIntermediateTexture = true;
            ConfigureInput(ScriptableRenderPassInput.Depth | ScriptableRenderPassInput.Normal);
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            if (material == null) return;
            var resources = frameData.Get<UniversalResourceData>();
            if (resources.isActiveTargetBackBuffer) return;
            var source = resources.activeColorTexture;
            var desc = renderGraph.GetTextureDesc(source);
            desc.name = "_HlInkColor"; desc.clearBuffer = false; desc.depthBufferBits = DepthBits.None;
            var destination = renderGraph.CreateTexture(desc);
            using (var builder = renderGraph.AddRasterRenderPass<PassData>("Hardlight Ink", out var data))
            {
                data.source = source; data.material = material;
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
}
