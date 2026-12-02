using System.Collections.Generic;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardlight.Runtime.Feel
{
    // kr0 2026-12-01 (desk fixes): the Undercity's six crew hazards (U1, U4 gas cages; U2 hanging sign; U5 billboard; U3, U6 transformers) get a 3D prop
    // at their trigger, so the trigger reads as a thing in the world and not a bare amber box. Views only (TDD-D16): it reads the record and the
    // hazard's state and writes nothing to the sim. Each prop is two static meshes built once from boxes and prisms (a body in gunmetal and an accent
    // in the lamp colour), so a hazard costs two draw calls and no per-frame allocation. The prop shows at any range; the amber trigger marker
    // (ConvoyHazardTells) stays the clarity tell and only shows in range. A drop's prop (sign, billboard) is what falls, so it hides once fired;
    // a cage or a transformer stays, dark and wrecked, once fired. Reduced effects stop the sign's sway.
    public enum HazardPropKind : byte { None, GasCage, HangingSign, Billboard, Transformer }

    public static class ConvoyHazardPropFeel
    {
        public const float SwayDeg = 1.4f, SwayHz = 0.35f;
        /// The sign's chains reach this far above its plate's middle.
        public const float HangY = 4.1f;
        public static readonly Color Wreck = new Color(0.12f, 0.12f, 0.13f, 1f);

        /// Which prop a record gets: by the Undercity's ids (U1 to U6) and kind; any other record (the Foundry's, a pour or a sweep) gets none.
        public static HazardPropKind For(HazardKind kind, string name)
        {
            if (string.IsNullOrEmpty(name) || name.Length != 2 || name[0] != 'U' || name[1] < '1' || name[1] > '6') return HazardPropKind.None;
            switch (kind)
            {
                case HazardKind.Burst: return HazardPropKind.GasCage;
                case HazardKind.Live: return HazardPropKind.Transformer;
                case HazardKind.Drop: return name[1] == '5' ? HazardPropKind.Billboard : HazardPropKind.HangingSign;
                default: return HazardPropKind.None;
            }
        }

        /// The prop's origin: a cage stands on its burst disc's floor, a transformer on its first rect's floor, a billboard's legs on the trigger's
        /// bottom (TY), a sign's top bar HangY over the trigger's middle (so its plate hangs at the trigger).
        public static Vector3 Place(ConvoyHazardRec rec, HazardPropKind kind)
        {
            switch (kind)
            {
                case HazardPropKind.GasCage: return rec.Kind == HazardKind.Burst ? new Vector3(rec.DX, CrewHazardFeel.Floor(rec), rec.DZ) : new Vector3(rec.CX, rec.TY, rec.CZ);
                case HazardPropKind.Transformer: return new Vector3(rec.CX, rec.Rects.Length > 0 ? rec.Rects[0].Y : rec.TY, rec.CZ);
                case HazardPropKind.Billboard: return new Vector3(rec.CX, rec.TY, rec.CZ);
                case HazardPropKind.HangingSign: return new Vector3(rec.CX, rec.CY + HangY, rec.CZ);
                default: return new Vector3(rec.CX, rec.CY, rec.CZ);
            }
        }

        /// Whether the prop is drawn in a state: a drop's prop is what falls, so it is gone once it fires; the rest stay.
        public static bool Shown(HazardPropKind kind, HazardState s)
            => kind != HazardPropKind.None && !((kind == HazardPropKind.HangingSign || kind == HazardPropKind.Billboard) && (s == HazardState.Live || s == HazardState.Spent));

        /// The accent's colour: the trigger lamp's (sodium armed, red in the tell), grey once fired.
        public static Color Accent(HazardState s) => ConvoyHazardFeel.Lamp(s);
        /// The body goes charcoal once a cage or a transformer has fired.
        public static bool Wrecked(HazardState s) => s == HazardState.Live || s == HazardState.Spent;

        /// The sign's sway angle in degrees: a slow swing, none with reduced effects.
        public static float Sway(float time, bool reduced) => reduced ? 0f : SwayDeg * Mathf.Sin(time * SwayHz * 2f * Mathf.PI);
    }

    /// One built prop: a pivot, a body and an accent renderer, and the meshes it owns.
    public sealed class ConvoyHazardProp
    {
        public readonly HazardPropKind Kind;
        public Transform Pivot;
        public Renderer Body, Accent;
        public Mesh BodyMesh, AccentMesh;
        HazardState shown = (HazardState)255;
        readonly System.Func<Color, bool, Material> mat;

        ConvoyHazardProp(HazardPropKind kind, System.Func<Color, bool, Material> m) { Kind = kind; mat = m; }

        public bool Visible => Pivot != null && Pivot.gameObject.activeSelf;

        /// The prop for a record, or null when the record has none.
        public static ConvoyHazardProp Build(Transform parent, ConvoyHazardRec rec, System.Func<Color, bool, Material> mat)
        {
            var kind = ConvoyHazardPropFeel.For(rec.Kind, rec.Name);
            if (kind == HazardPropKind.None) return null;
            var p = new ConvoyHazardProp(kind, mat);
            var go = new GameObject("hazard prop " + rec.Name); go.transform.SetParent(parent, false);
            go.transform.position = ConvoyHazardPropFeel.Place(rec, kind);
            p.Pivot = go.transform;
            var body = new BoxMesh(); var acc = new BoxMesh();
            HazardPropMeshes.Fill(kind, body, acc);
            p.BodyMesh = body.ToMesh("prop body " + rec.Name); p.AccentMesh = acc.ToMesh("prop accent " + rec.Name);
            p.Body = Part(go.transform, "body", p.BodyMesh); p.Accent = Part(go.transform, "accent", p.AccentMesh);
            p.Apply(HazardState.Armed);
            return p;
        }

        static Renderer Part(Transform parent, string name, Mesh m)
        {
            var g = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)); g.transform.SetParent(parent, false);
            g.GetComponent<MeshFilter>().sharedMesh = m;
            var mr = g.GetComponent<MeshRenderer>(); mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
            return mr;
        }

        /// Per frame: swaps materials only when the state changes; the sign sways (no allocation).
        public void Tick(HazardState s, float clock, bool reduced)
        {
            if (shown != s) Apply(s);
            if (Visible && Accent != null && (Kind == HazardPropKind.GasCage || Kind == HazardPropKind.Transformer))
            {
                // a gentle pulse of the glowing accent while armed or in the tell, so the hazard reads from range (kr0 2026-12-02); none with reduced effects
                bool lit = s == HazardState.Armed || s == HazardState.Tell;
                float k = lit && !reduced ? 1f + 0.05f * Mathf.Sin(clock * 3.2f) : 1f;
                Accent.transform.localScale = new Vector3(k, 1f, k);
            }
            if (Kind == HazardPropKind.HangingSign && Visible) Pivot.localRotation = Quaternion.Euler(0f, 0f, ConvoyHazardPropFeel.Sway(clock, reduced));
        }

        public void Apply(HazardState s)
        {
            shown = s;
            bool on = ConvoyHazardPropFeel.Shown(Kind, s);
            if (Pivot.gameObject.activeSelf != on) Pivot.gameObject.SetActive(on);
            if (!on) return;
            bool lit = s == HazardState.Armed || s == HazardState.Tell;
            Body.sharedMaterial = mat(ConvoyHazardPropFeel.Wrecked(s) ? ConvoyHazardPropFeel.Wreck : StatePalette.Gunmetal, false);
            Accent.sharedMaterial = mat(ConvoyHazardPropFeel.Accent(s), lit);
        }

        public void Destroy()
        {
            if (BodyMesh != null) Kill(BodyMesh);
            if (AccentMesh != null) Kill(AccentMesh);
        }

        static void Kill(Object o) { if (Application.isPlaying) Object.Destroy(o); else Object.DestroyImmediate(o); }
    }

    /// A box and prism soup: the pure geometry the props are made of (counts are testable without a scene).
    public sealed class BoxMesh
    {
        public readonly List<Vector3> V = new List<Vector3>(), N = new List<Vector3>(); public readonly List<int> T = new List<int>();
        public int Verts => V.Count;
        public Bounds Bounds { get { var b = new Bounds(V.Count > 0 ? V[0] : Vector3.zero, Vector3.zero); foreach (var v in V) b.Encapsulate(v); return b; } }

        static readonly Vector3[] Ax = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };

        /// A box of `size` centred on `c`.
        public void Box(Vector3 c, Vector3 size)
        {
            var h = size * 0.5f;
            for (int f = 0; f < 6; f++)
            {
                var n = Ax[f]; var u = f < 4 ? (f < 2 ? Vector3.up : Vector3.forward) : Vector3.right; var w = Vector3.Cross(n, u);
                int b = V.Count;
                for (int k = 0; k < 4; k++)
                {
                    float su = (k == 0 || k == 3) ? -1f : 1f, sw = k < 2 ? -1f : 1f;
                    V.Add(c + Vector3.Scale(n, h) + Vector3.Scale(u, h) * su + Vector3.Scale(w, h) * sw); N.Add(n);
                }
                T.Add(b); T.Add(b + 1); T.Add(b + 2); T.Add(b); T.Add(b + 2); T.Add(b + 3);
                T.Add(b); T.Add(b + 2); T.Add(b + 1); T.Add(b); T.Add(b + 3); T.Add(b + 2);   // double sided: the ink pass may cull either way
            }
        }

        /// An upright prism with `sides` sides (a stand-in for a cylinder) and a top cap, base centre `c`.
        public void Prism(Vector3 c, float radius, float height, int sides = 8)
        {
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
                var p0 = new Vector3(Mathf.Cos(a0) * radius, 0f, Mathf.Sin(a0) * radius); var p1 = new Vector3(Mathf.Cos(a1) * radius, 0f, Mathf.Sin(a1) * radius);
                var n = (p0 + p1).normalized; int b = V.Count;
                V.Add(c + p0); V.Add(c + p1); V.Add(c + p1 + Vector3.up * height); V.Add(c + p0 + Vector3.up * height);
                for (int k = 0; k < 4; k++) N.Add(n);
                T.Add(b); T.Add(b + 2); T.Add(b + 1); T.Add(b); T.Add(b + 3); T.Add(b + 2);
                T.Add(b); T.Add(b + 1); T.Add(b + 2); T.Add(b); T.Add(b + 2); T.Add(b + 3);
                int t = V.Count;
                V.Add(c + Vector3.up * height); V.Add(c + p0 + Vector3.up * height); V.Add(c + p1 + Vector3.up * height);
                for (int k = 0; k < 3; k++) N.Add(Vector3.up);
                T.Add(t); T.Add(t + 2); T.Add(t + 1); T.Add(t); T.Add(t + 1); T.Add(t + 2);
            }
        }

        public Mesh ToMesh(string name)
        {
            var m = new Mesh { name = name };
            m.SetVertices(V); m.SetNormals(N); m.SetTriangles(T, 0); m.RecalculateBounds();
            return m;
        }
    }

    /// The four props, as boxes: body (gunmetal) and accent (the lamp colour). Origins as ConvoyHazardPropFeel.Place says; y up.
    public static class HazardPropMeshes
    {
        public static void Fill(HazardPropKind kind, BoxMesh body, BoxMesh acc)
        {
            switch (kind)
            {
                case HazardPropKind.GasCage: Cage(body, acc); break;
                case HazardPropKind.HangingSign: Sign(body, acc); break;
                case HazardPropKind.Billboard: Billboard(body, acc); break;
                case HazardPropKind.Transformer: Transformer(body, acc); break;
            }
        }

        // kr0 2026-12-02 (95f5fe01 "big obvious barrels, not inside a wireframe"): a gas barrel 2.5 m across and 3.4 m tall on a base ring, a cap with a valve,
        // and three wide accent bands in the lamp colour (they glow while armed). No cage posts or rings any more.
        static void Cage(BoxMesh b, BoxMesh a)
        {
            b.Prism(new Vector3(0f, 0f, 0f), 1.5f, 0.2f, 12);
            b.Prism(new Vector3(0f, 0.2f, 0f), 1.2f, 3.0f, 12);
            b.Prism(new Vector3(0f, 3.2f, 0f), 0.9f, 0.18f, 12);
            b.Prism(new Vector3(0f, 3.38f, 0f), 0.28f, 0.45f, 6);
            b.Box(new Vector3(0.7f, 3.55f, 0f), new Vector3(0.9f, 0.14f, 0.14f));
            for (int i = 0; i < 3; i++) a.Prism(new Vector3(0f, 0.55f + i * 1.0f, 0f), 1.27f, 0.42f, 12);
        }

        // A plate 6 m by 2.2 m on two chains from a bar HangY above its middle. The origin is the bar: the plate hangs at -HangY.
        static void Sign(BoxMesh b, BoxMesh a)
        {
            float h = -ConvoyHazardPropFeel.HangY, len = -h - 1.1f;
            b.Box(new Vector3(0f, 0f, 0f), new Vector3(6.6f, 0.2f, 0.3f));
            b.Box(new Vector3(0f, h, 0f), new Vector3(6f, 2.2f, 0.3f));
            for (int s = -1; s <= 1; s += 2) b.Box(new Vector3(s * 2.6f, -len * 0.5f, 0f), new Vector3(0.14f, len, 0.14f));
            a.Box(new Vector3(0f, h, 0.18f), new Vector3(5.2f, 0.6f, 0.08f));
            a.Box(new Vector3(0f, h, -0.18f), new Vector3(5.2f, 0.6f, 0.08f));
        }

        // A billboard: two legs 3.4 m tall, a frame 8 m by 4.2 m with an amber panel each side, a catwalk strip under the frame.
        static void Billboard(BoxMesh b, BoxMesh a)
        {
            for (int s = -1; s <= 1; s += 2) b.Box(new Vector3(s * 2.8f, 1.7f, 0f), new Vector3(0.45f, 3.4f, 0.45f));
            b.Box(new Vector3(0f, 1.4f, 0f), new Vector3(6.4f, 0.2f, 0.2f));
            b.Box(new Vector3(0f, 5.6f, 0f), new Vector3(8f, 4.2f, 0.35f));
            b.Box(new Vector3(0f, 3.4f, 0.7f), new Vector3(8f, 0.15f, 1.2f));
            a.Box(new Vector3(0f, 5.6f, 0.22f), new Vector3(7.3f, 3.5f, 0.1f));
            a.Box(new Vector3(0f, 5.6f, -0.22f), new Vector3(7.3f, 3.5f, 0.1f));
        }

        // A transformer: a pad, a tank 3 by 3 by 2.2 m with four cooling fins a side, three insulators on top and an amber warning band.
        static void Transformer(BoxMesh b, BoxMesh a)
        {
            b.Box(new Vector3(0f, 0.2f, 0f), new Vector3(4f, 0.4f, 3.2f));
            b.Box(new Vector3(0f, 1.9f, 0f), new Vector3(3f, 3f, 2.2f));
            for (int s = -1; s <= 1; s += 2) for (int i = 0; i < 4; i++) b.Box(new Vector3(s * 1.7f, 1.9f, -0.8f + i * 0.53f), new Vector3(0.4f, 2.6f, 0.12f));
            for (int i = -1; i <= 1; i++)
            {
                b.Prism(new Vector3(i * 0.95f, 3.4f, 0f), 0.18f, 1.2f, 6);
                b.Prism(new Vector3(i * 0.95f, 3.8f, 0f), 0.34f, 0.12f, 6);
                b.Prism(new Vector3(i * 0.95f, 4.2f, 0f), 0.3f, 0.1f, 6);
            }
            a.Box(new Vector3(0f, 1.2f, 1.12f), new Vector3(2.4f, 0.4f, 0.06f));
            a.Box(new Vector3(0f, 1.2f, -1.12f), new Vector3(2.4f, 0.4f, 0.06f));
        }
    }
}
