using Hardlight.Sim;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Hardlight.Runtime
{
    // ---- the extraction zone's field (kr0, 2026-11-13: "when the extraction zone emerges it should be 3 dimensional like it's not just on the
    // floor. the edge of the extraction zone is a translucent field. like in risk of rain 2"). A dome, not a cylinder: from inside, where the
    // crew spends the charge, a dome closes over the camera and its curve shows how far the edge is in every direction, while a 20 m drum reads
    // as a ring of walls with an open top; from outside a dome tapers, so it does not blank the skyline the way a drum does, and its foot is
    // still exactly the sim's radius on the floor. Its crown sits at DomeRise x the radius (22.5 m at the full 30 m), well over a mech and the
    // terminal's dish. It grows out of the terminal with the sim's Raid.ZoneR (0 before the activation, so nothing shows), white-hot while it
    // emerges (FieldGlow), and settles to crew cyan. One unit hemisphere mesh and one material (Hardlight/ZoneField), drawn by
    // Feel.ZoneFieldPass after the ink pass; the transform carries the state (WallShown, WallRadiusShown) for the tests. Reads the raid only.
    public sealed partial class DistrictView
    {
        public const float DomeRise = 0.75f;                 // the crown's height over the radius
        const int DomeAround = 72, DomeUp = 18;              // the hemisphere's segments round and up

        Transform wall; Mesh domeMesh; Material fieldMat; Feel.ZoneFieldPass fieldPass; bool fieldHooked;
        static readonly int ColourId = Shader.PropertyToID("_Colour"), FadeId = Shader.PropertyToID("_Fade"), FillId = Shader.PropertyToID("_Fill"),
            GrowId = Shader.PropertyToID("_Grow"), DriftId = Shader.PropertyToID("_Drift"), PulseId = Shader.PropertyToID("_Pulse"), RadiusId = Shader.PropertyToID("_Radius");
        public float FieldGlowShown { get; private set; }
        public Material FieldMaterial => fieldMat;
        public Mesh FieldMesh => domeMesh;

        /// The dome's scale for a zone radius: the radius across, DomeRise of it up; never quite 0 (a scale of 0 breaks the normals).
        public static Vector3 FieldScale(float zoneR) { float r = Mathf.Max(0.01f, zoneR); return new Vector3(r, r * DomeRise, r); }

        /// The emerge glow, 1 at the activation to 0 once the zone has grown (the field is white-hot while it comes out of the node).
        public static float FieldGlow(Raid r) => r != null && r.Phase == ExtractPhase.Boss ? 1f - Mathf.Clamp01(r.ZoneGrowth) : 0f;

        /// The shader's _Grow: the emerge glow, halved under reduced effects ("calm"). _Drift: the scan and shimmer scroll, 0 under reduced effects.
        public static float FieldGrow(float glow, bool calm) => calm ? glow * 0.5f : glow;
        public static float FieldDrift(bool calm) => calm ? 0f : 1f;

        void BuildField()
        {
            fieldMat = new Material(Feel.HlPalette.ZoneField) { name = "extract field" };
            domeMesh = DomeMesh();
            wall = new GameObject("extract field").transform; wall.SetParent(transform, false);
            fieldPass = new Feel.ZoneFieldPass { Mesh = domeMesh, Material = fieldMat };
            if (Application.isPlaying) { RenderPipelineManager.beginCameraRendering += EnqueueField; fieldHooked = true; }
        }

        void TickField(Raid r, Color col, float strength, float pulse, bool calm)
        {
            float glow = FieldGlow(r);
            FieldGlowShown = glow;
            fieldMat.SetColor(ColourId, col);
            fieldMat.SetFloat(FadeId, strength);
            fieldMat.SetFloat(FillId, RingFill(r));
            fieldMat.SetFloat(GrowId, FieldGrow(glow, calm));     // reduced effects: a softer emerge, no scroll
            fieldMat.SetFloat(DriftId, FieldDrift(calm));
            fieldMat.SetFloat(PulseId, pulse);
            fieldMat.SetFloat(RadiusId, r.ZoneR);
            fieldPass.Matrix = wall.localToWorldMatrix;
        }

        // The game cameras only (not the SceneView or a preview), and only while the field is up.
        void EnqueueField(ScriptableRenderContext ctx, Camera cam)
        {
            if (wall == null || !wall.gameObject.activeInHierarchy || cam.cameraType != CameraType.Game) return;
            cam.GetUniversalAdditionalCameraData().scriptableRenderer?.EnqueuePass(fieldPass);
        }

        void OnDestroy()
        {
            Dressing.FoundryPalette.Level = false;   // the works palette flag goes with the view
            if (fieldHooked) RenderPipelineManager.beginCameraRendering -= EnqueueField;
            fieldHooked = false;
            if (fieldMat != null) Gone(fieldMat);
            if (domeMesh != null) Gone(domeMesh);
            ReleaseFoundryKit();
        }

        // A unit hemisphere (radius 1, y up, open at the floor), normals outward; scaled to the zone by FieldScale. Built once.
        Mesh DomeMesh()
        {
            var mesh = new Mesh { name = "extract field" };
            fv.Clear(); fn.Clear(); ft.Clear();
            for (int j = 0; j <= DomeUp; j++)
            {
                float el = j / (float)DomeUp * 0.5f * Mathf.PI, y = Mathf.Sin(el), rr = Mathf.Cos(el);
                for (int i = 0; i <= DomeAround; i++)
                {
                    float a = i / (float)DomeAround * 2f * Mathf.PI;
                    var v = new Vector3(Mathf.Sin(a) * rr, y, Mathf.Cos(a) * rr);
                    fv.Add(v); fn.Add(v);
                    if (i == 0 || j == 0) continue;
                    int row = DomeAround + 1, b = j * row + i, c = (j - 1) * row + i;
                    ft.Add(c - 1); ft.Add(b - 1); ft.Add(b); ft.Add(c - 1); ft.Add(b); ft.Add(c);
                }
            }
            mesh.SetVertices(fv); mesh.SetNormals(fn); mesh.SetTriangles(ft, 0); mesh.RecalculateBounds();
            return mesh;
        }
    }
}
