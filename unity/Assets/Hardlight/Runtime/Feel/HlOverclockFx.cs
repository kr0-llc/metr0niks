using Hardlight.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardlight.Runtime.Feel
{
    // The Overclock pickup and the active look (GDD-D107, views only). From HlEv.Overclock: a pink ring and radial streaks thrown from the
    // mech (smaller on a partner), and on the taker's screen the word OVERCLOCK under the crosshair, a pink edge tint and a small lens punch.
    // While Mech.Overclock runs (read from the sim each frame): a pink ring pulsing round the mech's feet and rising shimmer lines (the heat
    // building faster). When it ends the aura has already faded with the last 1.5 s of the timer; the soft power-down blip comes from FeelCues.
    // Pooled lines, no garbage per frame. Reduced effects: no punch, no pulsing, no shimmer, a quieter tint.
    public sealed class HlOverclockFx : MonoBehaviour
    {
        const int Seg = 40, Pool = 4, ShimmerMax = 6;
        sealed class Flare { public LineRenderer Ring; public LineRenderer[] Streak; public float[] Yaw; public Vector3 At; public float Age = -1, Scale = 1; }
        sealed class Aura { public LineRenderer Ring; public LineRenderer[] Shimmer; }

        HlRunner runner; HlFeel feel;
        Material mat;
        readonly Flare[] flares = new Flare[Pool];
        readonly Aura[] auras = new Aura[4];
        readonly Vector3[] ringPts = new Vector3[Seg];
        int next;
        Raid seen;
        public int FlaresShowing { get; private set; }
        public int AurasShowing { get; private set; }
        public int Pickups { get; private set; }                 // Overclock events played (read by the tests)
        public int ScreenPlays { get; private set; }             // of those, the ones that played the taker's screen pieces

        public void Init(HlRunner r, HlFeel f)
        {
            runner = r; feel = f;
            mat = new Material(HlPalette.Neon) { name = "overclock neon" };
            mat.SetColor("_Back", new Color(0.05f, 0.04f, 0.12f)); mat.SetFloat("_Hum", 0f); mat.SetFloat("_Intensity", 2.8f);
            for (int i = 0; i < Pool; i++)
            {
                var fl = new Flare { Ring = Line("oc flare ring", 0.6f, true), Streak = new LineRenderer[OverclockFeel.Streaks], Yaw = new float[OverclockFeel.Streaks] };
                fl.Ring.positionCount = Seg;
                for (int s = 0; s < fl.Streak.Length; s++) { fl.Streak[s] = Line("oc streak", 0.4f, false); fl.Streak[s].positionCount = 2; }
                flares[i] = fl; Show(fl, false);
            }
            for (int i = 0; i < auras.Length; i++)
            {
                var a = new Aura { Ring = Line("oc aura ring", 0.35f, true), Shimmer = new LineRenderer[ShimmerMax] };
                a.Ring.positionCount = Seg;
                for (int s = 0; s < ShimmerMax; s++) { a.Shimmer[s] = Line("oc shimmer", 0.22f, false); a.Shimmer[s].positionCount = 2; }
                auras[i] = a; Show(a, false);
            }
        }

        LineRenderer Line(string name, float width, bool loop)
        {
            var lr = new GameObject(name).AddComponent<LineRenderer>();
            lr.transform.SetParent(transform, false); lr.sharedMaterial = mat; lr.widthMultiplier = width; lr.loop = loop;
            lr.shadowCastingMode = ShadowCastingMode.Off; lr.receiveShadows = false; lr.useWorldSpace = true;
            lr.numCornerVertices = 2; lr.alignment = LineAlignment.View;
            lr.startColor = lr.endColor = OverclockFeel.Colour;
            return lr;
        }

        static void Show(Flare f, bool on) { f.Ring.enabled = on; foreach (var s in f.Streak) s.enabled = on; }
        static void Show(Aura a, bool on) { a.Ring.enabled = on; foreach (var s in a.Shimmer) s.enabled = on; }

        int Local => runner != null && runner.Raid != null ? Mathf.Clamp(runner.LocalIdx, 0, Mathf.Max(0, runner.Raid.Mechs.Count - 1)) : 0;

        public void OnSim(in HlEvent e)
        {
            if (e.Type != HlEv.Overclock) return;
            int local = Local;
            Pickups++;
            float scale = OverclockFeel.Scale(e.A, local);
            var fl = flares[next]; next = (next + 1) % Pool;
            fl.At = new Vector3(e.X, e.Y, e.Z); fl.Age = 0; fl.Scale = scale;
            for (int i = 0; i < fl.Yaw.Length; i++) fl.Yaw[i] = (i + e.A * 0.37f) / fl.Yaw.Length * Mathf.PI * 2f;
            Show(fl, true);
            if (!OverclockFeel.ScreenPieces(e.A, local)) return;
            ScreenPlays++;
            wordIn = OverclockFeel.WordDelay;   // GF-8: staggered after the vault crack words
            feel.Hud.Tint(OverclockFeel.Colour, OverclockFeel.EdgeAlpha);
            if (!FeelSettings.Reduced) feel.CameraFx.Punch(OverclockFeel.PunchDeg);
        }

        float wordIn = -1f;
        /// The OVERCLOCK word is waiting its stagger (tests).
        public bool WordPending => wordIn >= 0f;

        public void Clear()
        {
            wordIn = -1f;
            foreach (var f in flares) { f.Age = -1; Show(f, false); }
            foreach (var a in auras) Show(a, false);
            FlaresShowing = AurasShowing = 0;
        }

        void LateUpdate()
        {
            var raid = runner.Raid;
            if (raid == null) return;
            if (raid != seen) { seen = raid; Clear(); }
            float dt = Time.unscaledDeltaTime, t = Time.unscaledTime;
            bool reduced = FeelSettings.Reduced;
            if (wordIn >= 0f && (wordIn -= dt) < 0f) { wordIn = -1f; feel.Hud.Banner(OverclockFeel.Word, OverclockFeel.Colour, OverclockFeel.StampTime); }
            int nf = 0;
            foreach (var f in flares)
            {
                if (f.Age < 0) continue;
                f.Age += dt;
                if (f.Age >= OverclockFeel.FlareTime) { f.Age = -1; Show(f, false); continue; }
                nf++; DrawFlare(f);
            }
            FlaresShowing = nf;
            int na = 0;
            for (int i = 0; i < auras.Length; i++)
            {
                bool on = false;
                if (i < raid.Mechs.Count)
                {
                    var m = raid.Mechs[i];
                    float s = m.Dead ? 0f : OverclockFeel.AuraStrength(m.Overclock, raid.Rules.OverclockTime);
                    if (s > 0f) { on = true; na++; DrawAura(auras[i], i, m, s, t, reduced); }
                }
                if (!on && auras[i].Ring.enabled) Show(auras[i], false);
            }
            AurasShowing = na;
        }

        void DrawFlare(Flare f)
        {
            float k = f.Age / OverclockFeel.FlareTime, grow = 1f - (1f - k) * (1f - k), fade = 1f - k;
            float r = OverclockFeel.FlareRadius * f.Scale * grow;
            Ring(f.At + Vector3.up * 0.3f, Mathf.Max(0.2f, r));
            f.Ring.SetPositions(ringPts); f.Ring.widthMultiplier = 0.7f * fade * f.Scale + 0.02f;
            for (int i = 0; i < f.Streak.Length; i++)
            {
                float yaw = f.Yaw[i], c = Mathf.Cos(yaw), s = Mathf.Sin(yaw);
                float r0 = r * 0.55f, r1 = r + 0.6f;
                f.Streak[i].SetPosition(0, f.At + new Vector3(c * r0, 0.5f + grow * 2f, s * r0));
                f.Streak[i].SetPosition(1, f.At + new Vector3(c * r1, 0.5f + grow * 3.2f, s * r1));
                f.Streak[i].widthMultiplier = 0.4f * fade * f.Scale + 0.02f;
            }
        }

        void DrawAura(Aura a, int idx, Mech m, float strength, float t, bool reduced)
        {
            Show(a, true);
            var at = new Vector3(m.X, m.Y, m.Z);
            if (runner.Actors != null && idx < runner.Actors.Mechs.Count) { var mv = runner.Actors.Mechs[idx]; at = Vector3.Lerp(mv.Prev, mv.Cur, runner.Alpha); }
            float pulse = OverclockFeel.Pulse(t, reduced);
            Ring(at + Vector3.up * 0.25f, OverclockFeel.AuraRadius * (reduced ? 1f : 0.95f + 0.05f * Mathf.Sin(t * 9f)));
            a.Ring.SetPositions(ringPts); a.Ring.widthMultiplier = 0.4f * strength * pulse + 0.01f;
            int n = OverclockFeel.Shimmer(reduced);
            for (int i = 0; i < ShimmerMax; i++)
            {
                var lr = a.Shimmer[i];
                lr.enabled = i < n;
                if (i >= n) continue;
                // each line climbs the mech's flank on its own phase and thins as it rises: heat shimmer
                float ph = Mathf.Repeat(t * 0.8f + i / (float)ShimmerMax, 1f);
                float yaw = i * 1.047f + t * 0.5f, r = OverclockFeel.AuraRadius * 0.7f;
                var b = at + new Vector3(Mathf.Cos(yaw) * r, 0.5f + ph * 8f, Mathf.Sin(yaw) * r);
                lr.SetPosition(0, b); lr.SetPosition(1, b + Vector3.up * 1.4f);
                lr.widthMultiplier = 0.22f * strength * (1f - ph) + 0.01f;
            }
        }

        void Ring(Vector3 c, float r)
        {
            for (int i = 0; i < Seg; i++)
            {
                float a = i / (float)Seg * Mathf.PI * 2f;
                ringPts[i] = c + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
            }
        }
    }
}
