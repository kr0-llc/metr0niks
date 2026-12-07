using UnityEngine;

namespace Hardlight.Runtime.Ui
{
    // A coming-soon frame's 3D model for the garage bay (kr0 2026-12-07: "when clicking, the model should show up in the center of the
    // garage and be rotatable. equip button is disabled"). The model is the paid pack's (FrameModels) when the pack is linked, else a plain
    // stand-in of boxes. It is a still pose: animators, scripts and colliders are off. GarageMech stands it on the turntable. Views only.
    public static class GarageFramePreview
    {
        /// A new model for the frame, with its parts still; `fromPack` says whether it is the pack's or the stand-in.
        public static GameObject Build(string id, out bool fromPack)
        {
            var pack = FrameModels.For(id);
            fromPack = pack != null;
            var m = fromPack ? Object.Instantiate(pack) : StandIn();
            m.name = fromPack ? "Frame " + id : "Frame " + id + " (stand-in)";
            foreach (var a in m.GetComponentsInChildren<Animator>(true)) a.enabled = false;   // the pack's bind pose, no controller
            foreach (var b in m.GetComponentsInChildren<MonoBehaviour>(true)) b.enabled = false;
            foreach (var c in m.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            return m;
        }

        /// The world bounds of every renderer under `g` (a 2 m box at its foot when it has none).
        public static Bounds Bounds(GameObject g)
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
                var r = b.GetComponent<Renderer>(); var mpb = new MaterialPropertyBlock(); var c = new Color(0.36f, 0.35f, 0.42f);
                mpb.SetColor("_BaseColor", c); mpb.SetColor("_Color", c); r.SetPropertyBlock(mpb);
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
