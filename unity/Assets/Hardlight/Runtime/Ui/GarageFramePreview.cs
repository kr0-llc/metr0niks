using UnityEngine;

namespace Hardlight.Runtime.Ui
{
    // A coming-soon frame's 3D preview on its garage card (kr0 2026-12-07: Bell-E "with a 3D model preview in the garage but equip
    // disabled"). The card shows a RenderTexture from the start; the rig (model and camera, far under the bay on its own layer) is built
    // the first time the frame list is open, and its camera renders only while the list shows, so a raid never pays for it. The model is
    // the paid pack's (FrameModels) when the pack is linked, else a plain stand-in of boxes. It turns slowly; reduced effects hold it still.
    // Views only: it never reads or writes the campaign.
    public sealed class GarageFramePreview
    {
        public const int W = 256, H = 320, Layer = 30;
        public const float Fov = 26f, Turn = 24f;   // degrees per second
        public static readonly Vector3 Spot = new Vector3(0f, -400f, 0f);   // far below the bay, out of every other camera's view

        public readonly string Id;
        public readonly RenderTexture Texture;
        public GameObject Rig { get; private set; }
        public Transform Model { get; private set; }
        public Camera Cam { get; private set; }
        /// True when the model is the pack's, false for the stand-in.
        public bool FromPack { get; private set; }

        public GarageFramePreview(string id, Color ground)
        {
            Id = id; this.ground = ground;
            Texture = new RenderTexture(W, H, 16, RenderTextureFormat.ARGB32) { name = "frame preview " + id, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            Texture.Create();
            Clear();
        }
        readonly Color ground;

        void Clear() { var was = RenderTexture.active; RenderTexture.active = Texture; GL.Clear(true, true, ground); RenderTexture.active = was; }

        /// Builds the rig once (model, or stand-in, and its camera framed on the model's bounds).
        public void Ensure()
        {
            if (Rig != null) return;
            Rig = new GameObject("FramePreview " + Id) { hideFlags = HideFlags.DontSave };
            Rig.transform.position = Spot;
            var pack = FrameModels.For(Id);
            FromPack = pack != null;
            var m = FromPack ? Object.Instantiate(pack) : StandIn();
            m.name = FromPack ? "Model" : "StandIn";
            foreach (var a in m.GetComponentsInChildren<Animator>(true)) a.enabled = false;   // the pack's bind pose, no controller
            foreach (var b in m.GetComponentsInChildren<MonoBehaviour>(true)) b.enabled = false;
            foreach (var c in m.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            Model = m.transform; Model.SetParent(Rig.transform, false); Model.localPosition = Vector3.zero; Model.localRotation = Quaternion.Euler(0f, 200f, 0f);
            foreach (var t in m.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Layer;

            var b0 = Bounds(m);
            Model.localPosition = new Vector3(-(b0.center.x - Spot.x), -(b0.min.y - Spot.y), -(b0.center.z - Spot.z));   // feet on the spot, centred
            float h = Mathf.Max(0.5f, b0.size.y), r = Mathf.Max(b0.size.x, b0.size.z) * 0.5f;
            float dist = h * 0.6f / Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad) + r;
            var cg = new GameObject("Cam"); cg.transform.SetParent(Rig.transform, false);
            cg.transform.localPosition = new Vector3(0f, h * 0.55f, -dist);
            cg.transform.LookAt(Rig.transform.position + Vector3.up * h * 0.5f);
            Cam = cg.AddComponent<Camera>();
            Cam.fieldOfView = Fov; Cam.nearClipPlane = 0.1f; Cam.farClipPlane = dist + r * 4f + 10f; Cam.allowMSAA = false; Cam.allowHDR = false;
            Cam.clearFlags = CameraClearFlags.SolidColor; Cam.backgroundColor = ground; Cam.cullingMask = 1 << Layer;
            Cam.targetTexture = Texture; Cam.enabled = false;
        }

        /// The list is open (render and turn) or not (no camera).
        public void SetLive(bool on, float dt)
        {
            if (on) Ensure();
            if (Cam != null) Cam.enabled = on;
            if (on && Model != null && !Hardlight.Runtime.Feel.FeelSettings.Reduced) Model.Rotate(0f, Turn * dt, 0f, Space.World);
        }

        public void Dispose()
        {
            if (Rig != null) { if (Application.isPlaying) Object.Destroy(Rig); else Object.DestroyImmediate(Rig); Rig = null; }
            if (Texture != null) { Texture.Release(); if (Application.isPlaying) Object.Destroy(Texture); else Object.DestroyImmediate(Texture); }
        }

        static Bounds Bounds(GameObject g)
        {
            var rs = g.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return new Bounds(g.transform.position + Vector3.up, Vector3.one * 2f);
            var b = rs[0].bounds; for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }

        /// A plain stand-in when the pack is missing: a squat walker of boxes (hull, cockpit, two legs, two gun arms), ink-dark grey.
        public static GameObject StandIn()
        {
            var root = new GameObject("StandIn");
            void Box(string n, Vector3 at, Vector3 size)
            {
                var b = GameObject.CreatePrimitive(PrimitiveType.Cube); b.name = n;
                Object.DestroyImmediate(b.GetComponent<Collider>());
                b.transform.SetParent(root.transform, false); b.transform.localPosition = at; b.transform.localScale = size;
                var r = b.GetComponent<Renderer>(); var mpb = new MaterialPropertyBlock();
                mpb.SetColor("_BaseColor", new Color(0.36f, 0.35f, 0.42f)); mpb.SetColor("_Color", new Color(0.36f, 0.35f, 0.42f)); r.SetPropertyBlock(mpb);
            }
            Box("Hull", new Vector3(0f, 2.6f, 0f), new Vector3(2.4f, 1.4f, 2.0f));
            Box("Cockpit", new Vector3(0f, 3.5f, 0.5f), new Vector3(1.2f, 0.6f, 1.0f));
            Box("LegL", new Vector3(-0.8f, 1.0f, 0f), new Vector3(0.6f, 2.0f, 0.7f));
            Box("LegR", new Vector3(0.8f, 1.0f, 0f), new Vector3(0.6f, 2.0f, 0.7f));
            Box("ArmL", new Vector3(-1.6f, 2.6f, 0.6f), new Vector3(0.5f, 0.5f, 2.0f));
            Box("ArmR", new Vector3(1.6f, 2.6f, 0.6f), new Vector3(0.5f, 0.5f, 2.0f));
            return root;
        }
    }
}
