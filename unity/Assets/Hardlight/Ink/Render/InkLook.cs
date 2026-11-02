using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Hardlight.InkKit
{
    /// The live-tunable ink look. Put one in a scene: every field is pushed to the ink shaders as a global each
    /// frame, so tweak it in the Inspector during Play. With injectPass on it also enqueues the outline pass for
    /// the game cameras, so no renderer asset has to change.
    [ExecuteAlways]
    public class InkLook : MonoBehaviour
    {
        [Header("Outline")]
        [Range(0.5f, 6f)] public float lineWidth = 2.3f;
        [Range(0f, 1f)] public float lineBoil = 0.55f;
        [Range(1f, 24f)] public float boilFps = 8f;
        [Range(0f, 1f)] public float lineDarkness = 0.92f;
        public float depthSensitivity = 6f;
        public float normalSensitivity = 1.2f;
        public float depthThreshold = 0.22f;
        public float normalThreshold = 0.45f;
        public Color lineColor = new Color(0.07f, 0.06f, 0.11f);

        [Header("Wash and ramp")]
        [Range(0f, 1f)] public float wash = 0.85f;
        [Range(0f, 1f)] public float litThreshold = 0.42f;
        [Range(0f, 1f)] public float midThreshold = 0.12f;
        [Range(0f, 0.3f)] public float rampWobble = 0.12f;
        public Color shadowTint = new Color(0.45f, 0.45f, 0.76f);

        [Header("Hatching")]
        [Range(0f, 1f)] public float hatch = 0.7f;
        public float hatchPerMetre = 4f;
        public Color hatchColor = new Color(0.14f, 0.13f, 0.26f);

        [Header("Paper and sky")]
        [Range(0f, 0.4f)] public float paperGrain = 0.12f;
        [Range(0f, 1f)] public float paperTint = 0.18f;
        [Range(0f, 0.3f)] public float paperFibre = 0.06f;
        public Color paperColor = new Color(0.98f, 0.94f, 0.86f);
        public Color skyTop = new Color(0.16f, 0.17f, 0.34f);
        public Color skyBottom = new Color(0.47f, 0.42f, 0.62f);
        [Tooltip("Cream comic-panel margin in pixels; 0 is off")]
        public float panelFrame = 0f;

        [Header("Netsight")]
        [Range(0f, 1f)] public float netsight = 0f;
        public Color netLineColor = new Color(0.2f, 1f, 0.95f);

        [Header("Pass")]
        public bool injectPass = true;

        InkOutlinePass pass;
        Material material;

        static readonly int Line = Shader.PropertyToID("_InkLine"), Edge = Shader.PropertyToID("_InkEdge"),
            LineColor = Shader.PropertyToID("_InkLineColor"), NetLineColor = Shader.PropertyToID("_InkNetLineColor"),
            Paper = Shader.PropertyToID("_InkPaper"), PaperColor = Shader.PropertyToID("_InkPaperColor"),
            SkyTop = Shader.PropertyToID("_InkSkyTop"), SkyBottom = Shader.PropertyToID("_InkSkyBottom"),
            Netsight = Shader.PropertyToID("_InkNetsight"), Wash = Shader.PropertyToID("_InkWash"),
            Hatch = Shader.PropertyToID("_InkHatch"), HatchScale = Shader.PropertyToID("_InkHatchScale"),
            Ramp = Shader.PropertyToID("_InkRamp"), ShadowTint = Shader.PropertyToID("_InkShadowTint"),
            HatchColor = Shader.PropertyToID("_InkHatchColor");

        void OnEnable()
        {
            var shader = Shader.Find("Hardlight/Kit/InkOutline");
            if (shader != null) material = CoreUtils.CreateEngineMaterial(shader);
            pass = new InkOutlinePass(material);
            RenderPipelineManager.beginCameraRendering += OnBeginCamera;
            Apply();
        }

        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCamera;
            CoreUtils.Destroy(material);
            Shader.SetGlobalFloat(Netsight, 0f);
        }

        void Update() => Apply();

        void OnValidate() => Apply();

        void OnBeginCamera(ScriptableRenderContext context, Camera cam)
        {
            if (!injectPass || InkOutlineFeature.FeatureActive || material == null) return;
            if (cam.cameraType != CameraType.Game && cam.cameraType != CameraType.SceneView) return;
            var data = cam.GetUniversalAdditionalCameraData();
            data.scriptableRenderer?.EnqueuePass(pass);
        }

        public void Apply()
        {
            Shader.SetGlobalVector(Line, new Vector4(lineWidth, lineBoil, boilFps, lineDarkness));
            Shader.SetGlobalVector(Edge, new Vector4(depthSensitivity, normalSensitivity, depthThreshold, normalThreshold));
            Shader.SetGlobalColor(LineColor, lineColor);
            Shader.SetGlobalColor(NetLineColor, netLineColor);
            Shader.SetGlobalVector(Paper, new Vector4(paperGrain, paperTint, paperFibre, panelFrame));
            Shader.SetGlobalColor(PaperColor, paperColor);
            Shader.SetGlobalColor(SkyTop, skyTop);
            Shader.SetGlobalColor(SkyBottom, skyBottom);
            Shader.SetGlobalFloat(Netsight, netsight);
            Shader.SetGlobalFloat(Wash, wash);
            Shader.SetGlobalFloat(Hatch, hatch);
            Shader.SetGlobalFloat(HatchScale, hatchPerMetre);
            Shader.SetGlobalVector(Ramp, new Vector4(litThreshold, midThreshold, rampWobble, 0));
            Shader.SetGlobalColor(ShadowTint, shadowTint);
            Shader.SetGlobalColor(HatchColor, hatchColor);
        }
    }
}
