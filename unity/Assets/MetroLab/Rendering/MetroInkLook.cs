using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Metr0niks.MetroLab.Rendering
{
    /// The live-tunable Metro ink look. Every field is pushed to the MetroLab ink shaders as a global each frame, and
    /// the outline pass is enqueued for the game cameras from script, so no renderer asset has to change.
    [ExecuteAlways]
    public sealed class MetroInkLook : MonoBehaviour
    {
        [Header("Outline (Sobel on depth + normals)")]
        [Tooltip("Line width in pixels at 1080p, near and far")] public float widthNear = 4.2f, widthFar = 1f;
        [Tooltip("Metres where the line starts thinning and where it reaches the far width")] public float thinFrom = 45f, thinTo = 650f;
        public float depthThreshold = 0.035f;
        public float normalLow = 0.35f, normalHigh = 0.8f;
        public Color lineColor = new Color(0x1b / 255f, 0x1a / 255f, 0x24 / 255f);   // #1b1a24

        [Header("Wash")]
        [Range(0f, 1f)] public float pool = 0.30f;
        public float poolWidth = 7f;
        public Color paperColor = new Color(0.96f, 0.93f, 0.86f);
        [Range(0f, 0.4f)] public float paperGrain = 0.10f;
        [Range(0f, 1f)] public float paperTint = 0.22f;
        public Color shadowTint = new Color(0.64f, 0.64f, 0.88f);
        public float litThreshold = 0.46f, midThreshold = 0.14f, rampWobble = 0.03f;

        [Header("Hatching")]
        [Range(0f, 1f)] public float hatch = 0.8f;
        public float hatchPerMetre = 1.4f;
        public float hatchPixels = 8f;
        public float hatchNear = 34f;
        public Color hatchColor = new Color(0.09f, 0.09f, 0.22f);

        [Header("Windows")]
        [Range(0f, 1f)] public float windowLit = 0.55f;
        public Color windowWarm = new Color(1f, 0.66f, 0.30f);
        public Color windowGlass = new Color(0.12f, 0.14f, 0.27f);
        public float frameMetres = 0.2f, frameFadeFrom = 70f, frameFadeTo = 260f;

        [Header("Haze and sky")]
        public Color hazeLow = new Color(0.30f, 0.28f, 0.50f);
        public Color hazeHigh = new Color(0.12f, 0.12f, 0.30f);
        public float hazePerMetre = 1f / 2400f;
        public float hazeHeightGain = 0.6f, hazeHeightMetres = 600f;
        public Color skyTop = new Color(0.07f, 0.07f, 0.18f), skyBottom = new Color(0.27f, 0.25f, 0.45f);

        [Header("Pass")]
        public bool injectPass = true;

        MetroInkOutlinePass pass;
        Material material;

        static readonly int Line = Shader.PropertyToID("_MLine"), Edge = Shader.PropertyToID("_MEdge"), LineColor = Shader.PropertyToID("_MLineColor"),
            Pool = Shader.PropertyToID("_MPool"), Paper = Shader.PropertyToID("_MPaper"), PaperColor = Shader.PropertyToID("_MPaperColor"),
            Ramp = Shader.PropertyToID("_MRamp"), ShadowTint = Shader.PropertyToID("_MShadowTint"),
            Hatch = Shader.PropertyToID("_MHatch"), HatchColor = Shader.PropertyToID("_MHatchColor"),
            Win = Shader.PropertyToID("_MWin"), WinWarm = Shader.PropertyToID("_MWinWarm"), WinGlass = Shader.PropertyToID("_MWinGlass"),
            HazeA = Shader.PropertyToID("_MHazeLow"), HazeB = Shader.PropertyToID("_MHazeHigh"), HazeP = Shader.PropertyToID("_MHaze"),
            SkyTop = Shader.PropertyToID("_MSkyTop"), SkyBottom = Shader.PropertyToID("_MSkyBottom");

        void OnEnable()
        {
            var shader = Shader.Find("MetroLab/InkOutline");
            if (shader != null) material = CoreUtils.CreateEngineMaterial(shader);
            pass = new MetroInkOutlinePass(material);
            RenderPipelineManager.beginCameraRendering += OnBeginCamera;
            Apply();
        }

        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCamera;
            CoreUtils.Destroy(material);
        }

        void Update() => Apply();
        void OnValidate() => Apply();

        void OnBeginCamera(ScriptableRenderContext context, Camera cam)
        {
            if (!injectPass || material == null) return;
            if (cam.cameraType != CameraType.Game && cam.cameraType != CameraType.SceneView) return;
            cam.GetUniversalAdditionalCameraData().scriptableRenderer?.EnqueuePass(pass);
        }

        public void Apply()
        {
            Shader.SetGlobalVector(Line, new Vector4(widthNear, widthFar, thinFrom, thinTo));
            Shader.SetGlobalVector(Edge, new Vector4(depthThreshold, normalLow, normalHigh, 0));
            Shader.SetGlobalColor(LineColor, lineColor);
            Shader.SetGlobalVector(Pool, new Vector4(pool, poolWidth, 0, 0));
            Shader.SetGlobalVector(Paper, new Vector4(paperGrain, paperTint, 0, 0));
            Shader.SetGlobalColor(PaperColor, paperColor);
            Shader.SetGlobalVector(Ramp, new Vector4(litThreshold, midThreshold, rampWobble, 0));
            Shader.SetGlobalColor(ShadowTint, shadowTint);
            Shader.SetGlobalVector(Hatch, new Vector4(hatch, hatchPerMetre, hatchPixels, hatchNear));
            Shader.SetGlobalColor(HatchColor, hatchColor);
            Shader.SetGlobalVector(Win, new Vector4(windowLit, frameMetres, frameFadeFrom, frameFadeTo));
            Shader.SetGlobalColor(WinWarm, windowWarm);
            Shader.SetGlobalColor(WinGlass, windowGlass);
            Shader.SetGlobalColor(HazeA, hazeLow);
            Shader.SetGlobalColor(HazeB, hazeHigh);
            Shader.SetGlobalVector(HazeP, new Vector4(hazePerMetre, hazeHeightGain, hazeHeightMetres, 0));
            Shader.SetGlobalColor(SkyTop, skyTop);
            Shader.SetGlobalColor(SkyBottom, skyBottom);
        }
    }
}
