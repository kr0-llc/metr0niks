using System.Collections.Generic;
using Hardlight.Runtime.Mission;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardlight.Runtime.Feel
{
    // kr0 2026-12-01 (desk fixes): the Undercity's six crew hazards (U1, U4 gas cages; U2 hanging sign; U5 billboard; U3, U6 transformers) get a 3D prop
    // at their trigger, so the trigger reads as a thing in the world and not a bare amber box. Views only (TDD-D16): it reads the record and the
    // hazard's state and writes nothing to the sim.
    // kr0 2026-12-07 (reports 95f5fe01, 5f156e16, 09508d2a, bb87ab33: "big obvious barrels", "obviously destroyable", "make them glow"): every prop
    // carries its charge, the explosive thing you shoot, sized to fill the sim's trigger box at the trigger (what you see is what you shoot): a
    // cluster of three fuel drums (gas cage, billboard), a fat gas tank strapped to the sign's plate, the transformer's tank. Three static meshes a
    // prop: a body in gunmetal, the charge in the hazard orange (ColorVision.Hazard, so the colourblind setting holds) and glowing bands. The glow
    // pulses gently while armed, steps hotter with the trip's progress (Hit / HazTripHits), flashes white and the prop jolts on each hit, blinks red
    // through the tell, and goes grey once fired. A drop's prop (sign, billboard) is what falls, so it hides once fired; a cage or a transformer stays,
    // dark and wrecked. Reduced effects: no sway, no pulse, no flash, no jolt. No per-frame allocation; a material swap only when the colour changes.
    public enum HazardPropKind : byte { None, GasCage, HangingSign, Billboard, Transformer }

    public static class ConvoyHazardPropFeel
    {
        public const float SwayDeg = 1.4f, SwayHz = 0.35f;
        /// The sign's chains reach this far above its plate's middle.
        public const float HangY = 4.1f;
        public static readonly Color Wreck = new Color(0.12f, 0.12f, 0.13f, 1f);
        /// The glow's hot end (a near-white amber) and the dark half of the tell's blink.
        public static readonly Color HotWhite = new Color(1f, 0.95f, 0.8f, 1f), TellDark = new Color(0.32f, 0.04f, 0.05f, 1f);
        /// The glow steps hotter in GlowSteps steps of trip progress, up to HotMax of the way to HotWhite (few materials, a clear step a hit).
        public const int GlowSteps = 3;
        public const float HotMax = 0.75f;
        /// A hit on an armed prop: a white flash of HitFlashTime and a jolt of HitShakeM metres fading over HitShakeTime.
        public const float HitFlashTime = 0.08f, HitShakeTime = 0.16f, HitShakeM = 0.14f;
        /// The gentle armed pulse of the glow bands (their girth), none with reduced effects.
        public const float PulseAmp = 0.05f, PulseRate = 3.2f;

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

        /// The prop's origin. kr0 2026-12-07 (95f5fe01): a cage stands under its trigger (x, z of the trigger box) on the burst disc's floor, so the
        /// drums are the thing you shoot; a transformer on its first rect's floor under the trigger; a billboard's legs on the trigger's bottom (TY);
        /// a sign's top bar HangY over the trigger's middle (so its plate and tank hang at the trigger).
        public static Vector3 Place(ConvoyHazardRec rec, HazardPropKind kind)
        {
            switch (kind)
            {
                case HazardPropKind.GasCage: return new Vector3(rec.CX, rec.Kind == HazardKind.Burst ? CrewHazardFeel.Floor(rec) : rec.TY, rec.CZ);
                case HazardPropKind.Transformer: return new Vector3(rec.CX, rec.Rects.Length > 0 ? rec.Rects[0].Y : rec.TY, rec.CZ);
                case HazardPropKind.Billboard: return new Vector3(rec.CX, rec.TY, rec.CZ);
                case HazardPropKind.HangingSign: return new Vector3(rec.CX, rec.CY + HangY, rec.CZ);
                default: return new Vector3(rec.CX, rec.CY, rec.CZ);
            }
        }

        /// The trigger box's centre in the prop's own frame (where its charge goes).
        public static Vector3 TriggerLocal(ConvoyHazardRec rec, HazardPropKind kind) => new Vector3(rec.CX, rec.CY, rec.CZ) - Place(rec, kind);
        /// The trigger box's size (the sim's TW, TH, TD).
        public static Vector3 TriggerSize(ConvoyHazardRec rec) => new Vector3(Mathf.Max(0.5f, rec.TW), Mathf.Max(0.5f, rec.TH), Mathf.Max(0.5f, rec.TD));

        /// Whether the prop is drawn in a state: a drop's prop is what falls, so it is gone once it fires; the rest stay.
        public static bool Shown(HazardPropKind kind, HazardState s)
            => kind != HazardPropKind.None && !((kind == HazardPropKind.HangingSign || kind == HazardPropKind.Billboard) && (s == HazardState.Live || s == HazardState.Spent));

        /// The charge's shell: the hazard orange of the colour-vision setting, a step darker so the glowing bands stand out on it.
        public static Color Shell() { var c = ColorVision.Hazard * 0.8f; c.a = 1f; return c; }

        /// The trip's progress rounded down to a glow step (0, 1/3, 2/3, 1).
        public static float GlowStep(float progress) => Mathf.Floor(Mathf.Clamp01(progress) * GlowSteps + 1e-4f) / GlowSteps;

        /// The glow bands' colour: hazard orange armed, hotter with each step of progress, white for HitFlashTime after a hit (not with reduced
        /// effects); red blinking with the tell (blinkOn), grey once fired.
        public static Color Glow(HazardState s, float progress, float sinceHit, bool blinkOn, bool reduced)
        {
            if (s == HazardState.Tell) return blinkOn ? ConvoyLook.Red : TellDark;
            if (s != HazardState.Armed) return ConvoyLook.Grey;
            if (!reduced && sinceHit >= 0f && sinceHit < HitFlashTime) return Color.white;
            var c = Color.Lerp(ColorVision.Hazard, HotWhite, GlowStep(progress) * HotMax); c.a = 1f;
            return c;
        }

        /// The bands glow (an emissive material) while armed and on the tell's lit beats.
        public static bool Lit(HazardState s, bool blinkOn) => s == HazardState.Armed || (s == HazardState.Tell && blinkOn);

        /// The bands' girth: a gentle pulse while armed, none otherwise or with reduced effects.
        public static float Pulse(HazardState s, float clock, bool reduced) => s == HazardState.Armed && !reduced ? 1f + PulseAmp * Mathf.Sin(clock * PulseRate) : 1f;

        /// The prop's jolt after a hit: a quick fading shake, zero once HitShakeTime has passed, with no hit, or with reduced effects.
        public static Vector3 Jolt(float sinceHit, bool reduced)
        {
            if (reduced || sinceHit < 0f || sinceHit >= HitShakeTime) return Vector3.zero;
            float a = HitShakeM * (1f - sinceHit / HitShakeTime);
            return new Vector3(Mathf.Sin(sinceHit * 95f) * a, 0f, Mathf.Cos(sinceHit * 81f) * a);
        }

        /// The body and charge go charcoal once a cage or a transformer has fired.
        public static bool Wrecked(HazardState s) => s == HazardState.Live || s == HazardState.Spent;

        /// The sign's sway angle in degrees: a slow swing, none with reduced effects.
        public static float Sway(float time, bool reduced) => reduced ? 0f : SwayDeg * Mathf.Sin(time * SwayHz * 2f * Mathf.PI);
    }

    /// One built prop: a pivot, its body, charge and glow renderers, and the meshes it owns.
    public sealed class ConvoyHazardProp
    {
        public readonly HazardPropKind Kind;
        public Transform Pivot;
        public Renderer Body, Charge, Accent;
        public Mesh BodyMesh, ChargeMesh, AccentMesh;
        HazardState shown = (HazardState)255;
        Color glowShown; bool litShown;
        Vector3 home;
        readonly System.Func<Color, bool, Material> mat;

        ConvoyHazardProp(HazardPropKind kind, System.Func<Color, bool, Material> m) { Kind = kind; mat = m; }

        public bool Visible => Pivot != null && Pivot.gameObject.activeSelf;
        /// The glow colour drawn now (tests).
        public Color GlowShown => glowShown;

        /// The prop for a record, or null when the record has none.
        public static ConvoyHazardProp Build(Transform parent, ConvoyHazardRec rec, System.Func<Color, bool, Material> mat)
        {
            var kind = ConvoyHazardPropFeel.For(rec.Kind, rec.Name);
            if (kind == HazardPropKind.None) return null;
            var p = new ConvoyHazardProp(kind, mat);
            var go = new GameObject("hazard prop " + rec.Name); go.transform.SetParent(parent, false);
            go.transform.position = ConvoyHazardPropFeel.Place(rec, kind);
            p.Pivot = go.transform; p.home = go.transform.localPosition;
            var body = new BoxMesh(); var charge = new BoxMesh(); var acc = new BoxMesh();
            HazardPropMeshes.Fill(kind, body, charge, acc, ConvoyHazardPropFeel.TriggerLocal(rec, kind), ConvoyHazardPropFeel.TriggerSize(rec));
            p.BodyMesh = body.ToMesh("prop body " + rec.Name); p.ChargeMesh = charge.ToMesh("prop charge " + rec.Name); p.AccentMesh = acc.ToMesh("prop accent " + rec.Name);
            p.Body = Part(go.transform, "body", p.BodyMesh); p.Charge = Part(go.transform, "charge", p.ChargeMesh); p.Accent = Part(go.transform, "accent", p.AccentMesh);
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

        /// Per frame: swaps materials only when the state or the glow colour changes; the glow pulses, the prop jolts on a hit, the sign sways (no
        /// allocation). progress: Hit / HazTripHits; sinceHit: seconds since the last hit on the armed trigger (-1 none).
        public void Tick(HazardState s, float clock, bool reduced, float progress = 0f, float sinceHit = -1f)
        {
            if (shown != s) Apply(s);
            if (!Visible) return;
            bool blink = ConvoyHazardFeel.BlinkOn(clock, reduced);
            SetGlow(ConvoyHazardPropFeel.Glow(s, progress, sinceHit, blink, reduced), ConvoyHazardPropFeel.Lit(s, blink));
            float k = ConvoyHazardPropFeel.Pulse(s, clock, reduced);
            Accent.transform.localScale = new Vector3(k, 1f, k);
            Pivot.localPosition = home + ConvoyHazardPropFeel.Jolt(s == HazardState.Armed ? sinceHit : -1f, reduced);
            if (Kind == HazardPropKind.HangingSign) Pivot.localRotation = Quaternion.Euler(0f, 0f, ConvoyHazardPropFeel.Sway(clock, reduced));
        }

        public void Apply(HazardState s)
        {
            shown = s;
            bool on = ConvoyHazardPropFeel.Shown(Kind, s);
            if (Pivot.gameObject.activeSelf != on) Pivot.gameObject.SetActive(on);
            if (!on) return;
            bool wreck = ConvoyHazardPropFeel.Wrecked(s);
            Body.sharedMaterial = mat(wreck ? ConvoyHazardPropFeel.Wreck : StatePalette.Gunmetal, false);
            Charge.sharedMaterial = mat(wreck ? ConvoyHazardPropFeel.Wreck : ConvoyHazardPropFeel.Shell(), false);
            litShown = !ConvoyHazardPropFeel.Lit(s, true);   // force the swap below
            SetGlow(ConvoyHazardPropFeel.Glow(s, 0f, -1f, true, true), ConvoyHazardPropFeel.Lit(s, true));
        }

        void SetGlow(Color c, bool lit)
        {
            if (c == glowShown && lit == litShown && Accent.sharedMaterial != null) return;
            glowShown = c; litShown = lit;
            Accent.sharedMaterial = mat(c, lit);
        }

        public void Destroy()
        {
            if (BodyMesh != null) Kill(BodyMesh);
            if (ChargeMesh != null) Kill(ChargeMesh);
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

    /// The four props: body (gunmetal), charge (the hazard orange shell) and glow bands. Origins as ConvoyHazardPropFeel.Place says; y up.
    /// trig and size are the sim's trigger box (centre in the prop's frame, and its size): the charge fills it.
    public static class HazardPropMeshes
    {
        public static void Fill(HazardPropKind kind, BoxMesh body, BoxMesh charge, BoxMesh acc, Vector3 trig, Vector3 size)
        {
            switch (kind)
            {
                case HazardPropKind.GasCage: Cage(body, charge, acc, trig, size); break;
                case HazardPropKind.HangingSign: Sign(body, charge, acc, trig, size); break;
                case HazardPropKind.Billboard: Billboard(body, charge, acc, trig, size); break;
                case HazardPropKind.Transformer: Transformer(body, charge, acc, trig, size); break;
            }
        }

        /// Three fuel drums in a triangle filling a w-wide footprint, from `foot` up `h`, each with two glowing bands and a dark lid.
        public static void Drums(BoxMesh body, BoxMesh charge, BoxMesh acc, Vector3 foot, float w, float h)
        {
            float r = w * 0.25f, d = w * 0.5f - r;
            for (int i = 0; i < 3; i++)
            {
                float a = (90f + i * 120f) * Mathf.Deg2Rad;
                var c = foot + new Vector3(Mathf.Cos(a) * d, 0f, Mathf.Sin(a) * d);
                charge.Prism(c, r, h, 12);
                acc.Prism(c + Vector3.up * (h * 0.22f), r * 1.07f, h * 0.13f, 12);
                acc.Prism(c + Vector3.up * (h * 0.66f), r * 1.07f, h * 0.13f, 12);
                body.Prism(c + Vector3.up * h, r * 0.82f, 0.1f, 12);
                body.Prism(c + Vector3.up * (h + 0.1f), r * 0.16f, 0.14f, 6);   // the bung
            }
        }

        // kr0 2026-12-07 (95f5fe01): three big fuel drums on a pallet under the trigger, as tall as the trigger box's top (2.6 to 5 m). No cage.
        static void Cage(BoxMesh b, BoxMesh c, BoxMesh a, Vector3 trig, Vector3 size)
        {
            float w = Mathf.Clamp(Mathf.Min(size.x, size.z), 2f, 4f), top = Mathf.Clamp(trig.y + size.y * 0.5f, 2.6f, 5f);
            b.Box(new Vector3(trig.x, 0.1f, trig.z), new Vector3(w + 0.3f, 0.2f, w + 0.3f));
            Drums(b, c, a, new Vector3(trig.x, 0.2f, trig.z), w, top - 0.2f);
        }

        // A plate 6 m by 2.2 m on two chains from a bar HangY above its middle, a fat gas tank strapped through the plate at the trigger.
        static void Sign(BoxMesh b, BoxMesh c, BoxMesh a, Vector3 trig, Vector3 size)
        {
            float h = -ConvoyHazardPropFeel.HangY, len = -h - 1.1f;
            b.Box(new Vector3(0f, 0f, 0f), new Vector3(6.6f, 0.2f, 0.3f));
            b.Box(new Vector3(0f, h, 0f), new Vector3(6f, 2.2f, 0.3f));
            for (int s = -1; s <= 1; s += 2) b.Box(new Vector3(s * 2.6f, -len * 0.5f, 0f), new Vector3(0.14f, len, 0.14f));
            float th = Mathf.Clamp(size.y, 2.4f, 3.4f), r = Mathf.Clamp(Mathf.Min(size.x, size.z) * 0.32f, 0.7f, 1.1f);
            var foot = new Vector3(trig.x, trig.y - th * 0.5f, trig.z);
            c.Prism(foot, r, th, 12);
            a.Prism(foot + Vector3.up * (th * 0.2f), r * 1.07f, th * 0.14f, 12);
            a.Prism(foot + Vector3.up * (th * 0.66f), r * 1.07f, th * 0.14f, 12);
            b.Prism(foot + Vector3.up * th, r * 0.4f, 0.3f, 6);   // the valve
            a.Box(new Vector3(0f, h, 0.18f), new Vector3(5.2f, 0.4f, 0.08f));
            a.Box(new Vector3(0f, h, -0.18f), new Vector3(5.2f, 0.4f, 0.08f));
        }

        // A billboard: two legs 3.4 m tall, a frame 8 m by 4.2 m with a glowing panel each side, a catwalk strip under the frame, and three fuel
        // drums between its legs at the trigger (the thing that brings it down).
        static void Billboard(BoxMesh b, BoxMesh c, BoxMesh a, Vector3 trig, Vector3 size)
        {
            for (int s = -1; s <= 1; s += 2) b.Box(new Vector3(s * 2.8f, 1.7f, 0f), new Vector3(0.45f, 3.4f, 0.45f));
            float dh = Mathf.Clamp(size.y, 2f, 3.1f), w = Mathf.Clamp(Mathf.Min(size.x, size.z), 2f, 4.4f);
            b.Box(new Vector3(0f, Mathf.Min(dh + 0.2f, 3.25f), 0f), new Vector3(6.4f, 0.15f, 0.2f));
            b.Box(new Vector3(0f, 5.6f, 0f), new Vector3(8f, 4.2f, 0.35f));
            b.Box(new Vector3(0f, 3.4f, 0.7f), new Vector3(8f, 0.15f, 1.2f));
            a.Box(new Vector3(0f, 5.6f, 0.22f), new Vector3(7.3f, 3.5f, 0.1f));
            a.Box(new Vector3(0f, 5.6f, -0.22f), new Vector3(7.3f, 3.5f, 0.1f));
            Drums(b, c, a, new Vector3(trig.x, Mathf.Max(0f, trig.y - size.y * 0.5f), trig.z), w, dh);
        }

        // A transformer: a pad, its tank (the charge, 3 by 2.2 m, as tall as the trigger box's top, 3 to 5 m) with four cooling fins a side, two
        // glowing bands round it and three insulators on top.
        static void Transformer(BoxMesh b, BoxMesh c, BoxMesh a, Vector3 trig, Vector3 size)
        {
            float top = Mathf.Clamp(trig.y + size.y * 0.5f, 3.4f, 5f), th = top - 0.4f;
            b.Box(new Vector3(0f, 0.2f, 0f), new Vector3(4f, 0.4f, 3.2f));
            c.Box(new Vector3(0f, 0.4f + th * 0.5f, 0f), new Vector3(3f, th, 2.2f));
            for (int s = -1; s <= 1; s += 2) for (int i = 0; i < 4; i++) b.Box(new Vector3(s * 1.7f, 0.4f + th * 0.5f, -0.8f + i * 0.53f), new Vector3(0.4f, th - 0.4f, 0.12f));
            for (int i = -1; i <= 1; i++)
            {
                b.Prism(new Vector3(i * 0.95f, top, 0f), 0.18f, 1.2f, 6);
                b.Prism(new Vector3(i * 0.95f, top + 0.4f, 0f), 0.34f, 0.12f, 6);
                b.Prism(new Vector3(i * 0.95f, top + 0.8f, 0f), 0.3f, 0.1f, 6);
            }
            foreach (float y in new[] { 0.4f + th * 0.3f, 0.4f + th * 0.72f })
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    a.Box(new Vector3(0f, y, s * 1.13f), new Vector3(3.08f, 0.4f, 0.06f));
                    a.Box(new Vector3(s * 1.53f, y, 0f), new Vector3(0.06f, 0.4f, 2.32f));
                }
            }
        }
    }
}
