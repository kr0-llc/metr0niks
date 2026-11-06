using Hardlight.InkKit;
using Hardlight.Runtime.Feel;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FrameMech
{
    // Hardlight's ink look v2 on this scene: the same outline pass (heavy actor silhouette from the jump flood, one-sided world
    // lines, paper, sky), the InkLit surfaces (FmLooks swaps the materials) and the post stack, with HlRunner.InkGrade's values.
    // Nothing of Hardlight's rules or runner is involved: this only borrows the render pieces.
    public class FmInk : MonoBehaviour
    {
        public Camera Cam;
        public float ActorLine = 6f, Silhouette = 2.5f, Interior = 1.2f, ThinFrom = 70f;

        public bool On { get; private set; }

        InkLook ink;
        Material outlineMat, jfaMat;
        Texture2D paper;
        InkOutlinePass pass;
        Volume vol;

        static readonly int LineId = Shader.PropertyToID("_HlLine"), SkyId = Shader.PropertyToID("_HlSky"),
            V2Id = Shader.PropertyToID("_HlInkV2"), PaperId = Shader.PropertyToID("_HlPaperTex");

        void Awake()
        {
            ink = gameObject.AddComponent<InkLook>();
            ink.injectPass = false;
            ink.lineBoil = 0.5f; ink.boilFps = 8f; ink.lineDarkness = 1f;
            ink.depthSensitivity = 6f; ink.depthThreshold = 0.36f; ink.normalSensitivity = 1.7f; ink.normalThreshold = 0.7f;
            ink.lineColor = new Color(0.12f, 0.09f, 0.10f).linear;
            ink.wash = 0.2f; ink.litThreshold = 0.46f; ink.midThreshold = 0.16f; ink.rampWobble = 0.1f;
            ink.shadowTint = new Color(0.78f, 0.82f, 0.92f).linear;
            ink.hatch = 0.35f; ink.hatchPerMetre = 2f; ink.hatchColor = new Color(0.03f, 0.035f, 0.07f);
            ink.paperGrain = 0.07f; ink.paperTint = 0.2f; ink.paperFibre = 0.04f;
            ink.skyTop = new Color(0.4f, 0.46f, 0.62f).linear; ink.skyBottom = new Color(0.64f, 0.67f, 0.79f).linear;
            ink.Apply();

            outlineMat = CoreUtils.CreateEngineMaterial(Hardlight.Runtime.HlShaderRefs.Find("Hardlight/InkOutline"));
            jfaMat = CoreUtils.CreateEngineMaterial(Hardlight.Runtime.HlShaderRefs.Find("Hardlight/InkJfa"));
            paper = HlLook.MakePaper(512);
            outlineMat.SetTexture(PaperId, paper);
            pass = new InkOutlinePass(outlineMat) { JfaMaterial = jfaMat, ActorLayer = HlLook.ActorLayer, NarrowGlobals = true };

            vol = new GameObject("InkVolume").AddComponent<Volume>();
            vol.transform.SetParent(transform);
            vol.isGlobal = true; vol.weight = 0f;
            vol.sharedProfile = InkVolumeFactory.CreateProfile();
            var p = vol.sharedProfile;
            if (p.TryGet(out Bloom bloom)) { bloom.threshold.Override(1f); bloom.intensity.Override(0.7f); bloom.scatter.Override(0.55f); }
            if (p.TryGet(out ColorAdjustments g)) { g.contrast.Override(6f); g.saturation.Override(0f); g.colorFilter.Override(new Color(0.99f, 0.99f, 1f)); }
            if (p.TryGet(out Vignette vg)) { vg.intensity.Override(0.2f); vg.color.Override(new Color(0.05f, 0.05f, 0.14f)); }
            Cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            ink.enabled = false;
        }

        void OnEnable() { RenderPipelineManager.beginCameraRendering += Enqueue; }

        void OnDisable() { RenderPipelineManager.beginCameraRendering -= Enqueue; }

        void OnDestroy()
        {
            Shader.SetGlobalFloat(V2Id, 0f);
            CoreUtils.Destroy(outlineMat); CoreUtils.Destroy(jfaMat);
            if (paper != null) Destroy(paper);
        }

        public void Set(bool on)
        {
            On = on;
            vol.weight = on ? 1f : 0f;
            ink.enabled = on;
            if (!on) Shader.SetGlobalFloat(V2Id, 0f);
        }

        void Enqueue(ScriptableRenderContext ctx, Camera cam)
        {
            if (!On || cam != Cam) return;
            pass.ActorLines = true;
            cam.GetUniversalAdditionalCameraData().scriptableRenderer?.EnqueuePass(pass);
        }

        void LateUpdate()
        {
            if (!On) return;
            float k = Mathf.Max(0.6f, Screen.height / 1080f);
            Shader.SetGlobalVector(LineId, new Vector4(Silhouette * k, Interior * k, 1f, ThinFrom));
            Shader.SetGlobalFloat(V2Id, 1f);
            Shader.SetGlobalVector("_HlGrade", new Vector4(0.36f, 1.34f, 0.95f, 0.075f));
            Shader.SetGlobalVector("_HlHatch", new Vector4(0.22f, 0.06f, 0.3f, 0f));
            Shader.SetGlobalVector(SkyId, new Color(1f, 0.5f, 0.78f, 0.12f));
            float px = HlLook.ActorLinePx(ActorLine, Screen.height);
            pass.ActorLinePx = px;
            pass.JfaFirstStep = HlLook.JfaFirstStep(px + 2f);
            pass.ActorBoil = ink.lineBoil;
        }
    }
}
