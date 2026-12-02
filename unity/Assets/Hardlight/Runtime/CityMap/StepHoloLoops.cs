using System.Collections.Generic;
using Metr0niks.Core;
using UnityEngine;
using UnityEngine.UI;
using Hardlight.Runtime.Ui;

namespace Hardlight.Runtime.CityMap
{
    // The step card's per-mission hologram loops (GDD-D230 (4), plan slice C; juicer 2026-11-30). Each loop is a small 2D diagram of how
    // its mission type plays, in the Netsight palette: cyan lines on teal, the Krew pink, the State red, the goal amber. Pure view: no
    // sim, no campaign state; every word on it is a HUD word the raid already shows. Each loop has a Length of a few seconds, poses from
    // its own clock (0 when its card shows), fades in and out at its ends and keeps every part inside the 410 x 240 holo rect.
    // Reduced effects (F8): no pop, burst or pulse grows a part past its size; the diagram's moves stay (they are the explanation).
    public abstract class HoloLoop
    {
        public const float FadeIn = 0.2f, FadeOut = 0.35f, Pop = 0.14f, PopScale = 1.6f;
        // The play area under the caption (y 85 to 115) and above the beat line (y -116 to -92).
        public static readonly Rect Field = new Rect(-198f, -90f, 396f, 174f);

        public abstract StepKind Kind { get; }
        public abstract float Length { get; }
        /// The beat line under the diagram at loop time t: a HUD word of that moment. Returns cached strings only (no per-frame garbage).
        public abstract string BeatAt(float t);
        public RectTransform Root { get; private set; }
        public CanvasGroup Group { get; private set; }
        public readonly List<Image> Parts = new List<Image>();

        public void Build(RectTransform holo)
        {
            var go = new GameObject("Loop." + Kind, typeof(RectTransform), typeof(CanvasGroup));
            go.transform.SetParent(holo, false);
            Root = (RectTransform)go.transform;
            Root.anchorMin = Root.anchorMax = Root.pivot = new Vector2(0.5f, 0.5f); Root.sizeDelta = StepHolo.Size;
            Group = go.GetComponent<CanvasGroup>(); Group.blocksRaycasts = false; Group.interactable = false;
            Make();
        }

        protected abstract void Make();
        protected abstract void PoseParts(float t, bool reduced);

        /// One frame at loop time t (wrapped into [0, Length)).
        public void Pose(float t, bool reduced)
        {
            t = Wrap(t, Length);
            Group.alpha = Mathf.Min(Seg(t, 0f, FadeIn), 1f - Seg(t, Length - FadeOut, Length));
            PoseParts(t, reduced);
        }

        // ---- helpers
        public static float Wrap(float t, float len) { t %= len; return t < 0f ? t + len : t; }
        public static float Seg(float t, float a, float b) => b <= a ? (t >= b ? 1f : 0f) : Mathf.Clamp01((t - a) / (b - a));
        public static float Ease(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }
        public static Color A(Color c, float a) { c.a = a; return c; }
        /// A part dying or landing: scale up to PopScale while it fades (reduced: it only fades). k runs 0 to 1.
        public static float PopSize(float k, bool reduced) => reduced ? 1f : Mathf.Lerp(1f, PopScale, Mathf.Clamp01(k));

        protected Image P(string name, Color c, Vector2 pos, Vector2 size, Sprite s = null)
        {
            var img = HlUi.Img(Root, name, s, c, pos, size, new Vector2(0.5f, 0.5f)); Parts.Add(img); return img;
        }
        protected Text L(string text, int size, Color c, Vector2 pos, Vector2 box, TextAnchor align = TextAnchor.MiddleCenter)
            => HlUi.Label(Root, text, size, c, pos, box, align, true, 1f);
        /// A State unit in red, drawn with the Netsight map's own pictograms (a drone, or a walker), so the holo reads like the raid's map.
        protected Image Unit(string name, float size = 16f, bool walker = false) => P(name, NetsightMesh.StateRed, Vector2.zero, new Vector2(size, size), walker ? NetsightArt.Walker() : NetsightArt.Drone());
        /// A Krew mech: the Netsight mech pictogram in pink.
        protected Image Mech() => P("Mech", NetsightMesh.Pink, Vector2.zero, new Vector2(24, 24), NetsightArt.Mech());

        protected static void At(Graphic g, Vector2 p) => g.rectTransform.anchoredPosition = p;
        protected static void Size(Graphic g, float s) => g.rectTransform.localScale = new Vector3(s, s, 1f);
        protected static void Show(Graphic g, bool on) { if (g.enabled != on) g.enabled = on; }
        /// A thin line from a to b.
        protected static void Line(Graphic g, Vector2 a, Vector2 b, float w)
        {
            var d = b - a; var rt = g.rectTransform;
            rt.anchoredPosition = (a + b) * 0.5f; rt.sizeDelta = new Vector2(d.magnitude, w);
            rt.localEulerAngles = new Vector3(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
        }
        /// A unit that lands at `land` (drops in from 24 px up), walks a share of the way to `to`, and pops at `die`.
        protected static void Lands(Image u, float t, float land, float die, Vector2 at, Vector2 to, float walk, bool reduced)
        {
            bool on = t >= land && t < die + Pop;
            Show(u, on); if (!on) return;
            float k = Ease(Seg(t, land, land + 0.2f));
            var p = Vector2.Lerp(at, to, walk * Ease(Seg(t, land + 0.2f, die)));
            At(u, p + new Vector2(0f, 24f * (1f - k)));
            float d = Seg(t, die, die + Pop);
            u.color = A(d > 0f ? NetsightMesh.Cream : NetsightMesh.StateRed, k * (1f - d));
            Size(u, d > 0f ? PopSize(d, reduced) : 1f);
        }
        /// A mover along a list of (time, point) keys, eased between keys, held at the ends.
        protected static Vector2 Track(float t, float[] times, Vector2[] pts)
        {
            if (t <= times[0]) return pts[0];
            for (int i = 1; i < times.Length; i++)
                if (t < times[i]) return Vector2.Lerp(pts[i - 1], pts[i], Ease(Seg(t, times[i - 1], times[i])));
            return pts[pts.Length - 1];
        }
    }

    public static class HoloLoops
    {
        /// The loop for a step kind; null for Hold, which keeps StepHolo's generic scan.
        public static HoloLoop For(StepKind k) =>
            k == StepKind.Uplink ? new UplinkLoop() : k == StepKind.Liberation ? new LiberationLoop() : k == StepKind.FirstLight ? new FirstLightLoop()
            : k == StepKind.Strike ? new SabotageLoop()
            : k == StepKind.Convoy ? (HoloLoop)new ConvoyLoop() : k == StepKind.Unknown ? new UnknownLoop() : null;
    }

    // ---- Uplink (GDD-D228, D229): no waves. The mech drops; a steady stream of small State groups lands near it all the way; it splices
    // three relays one by one, each splice bringing a response; then it hacks the Uplink (the stream stops), the boss drops, it holds the
    // zone and the Uplink turns pink.
    public sealed class UplinkLoop : HoloLoop
    {
        public override StepKind Kind => StepKind.Uplink;
        public override float Length => 10.6f;
        static readonly Vector2 P0 = new Vector2(-172, -62), Tower = new Vector2(148, 2), ZoneAt = new Vector2(128, -18);
        static readonly Vector2[] Relay = { new Vector2(-104, 38), new Vector2(-14, -52), new Vector2(64, 44) };
        static Vector2 Stand(int i) => Relay[i] + new Vector2(-22, -6);
        /// Splice holds, response landings, stream group landings (each group: land, first death, a point on the mech's way, its side).
        public static readonly float[] SpliceAt = { 1.2f, 3.3f, 5.4f }, ResponseAt = { 1.8f, 3.9f, 6.0f }, StreamAt = { 0.6f, 2.75f, 4.85f };
        public const float SpliceTime = 0.5f, HackAt = 7.4f, HackTime = 0.5f, BossAt = 8.0f, HoldAt = 8.4f, TakenAt = 9.6f, BossDies = 9.1f;
        static readonly float[] Keys = { 0.5f, 1.2f, 2.6f, 3.3f, 4.7f, 5.4f, 6.8f, 7.4f };
        static readonly Vector2[] Way = { P0, Stand(0), Stand(0), Stand(1), Stand(1), Stand(2), Stand(2), ZoneAt };
        public static Vector2 MechAt(float t) => Track(t, Keys, Way);

        Image mech, tower, zone, ringFx, barBack, bar, boss;
        readonly Image[] relays = new Image[3], route = new Image[4], stream = new Image[3], resp = new Image[3];

        protected override void Make()
        {
            var dim = A(NetsightMesh.Cyan, 0.35f);
            var stops = new[] { P0, Relay[0], Relay[1], Relay[2], Tower };
            for (int i = 0; i < route.Length; i++) { route[i] = P("Route", dim, Vector2.zero, Vector2.one); Line(route[i], stops[i], stops[i + 1], 2f); }
            P("Insertion", A(NetsightMesh.Pink, 0.6f), P0 + new Vector2(0, -16), new Vector2(18, 12), HlUi.Down);
            zone = P("Zone", NetsightMesh.Cyan, Tower + new Vector2(0, -4), new Vector2(92, 92), HlUi.Ring);
            tower = P("Uplink", NetsightMesh.StateRed, Tower, new Vector2(16, 62));
            barBack = P("BarBack", A(NetsightMesh.Cyan, 0.25f), Tower + new Vector2(0, -56), new Vector2(70, 6));
            bar = P("Bar", NetsightMesh.Cyan, Tower + new Vector2(-35, -56), new Vector2(0, 6)); bar.rectTransform.pivot = new Vector2(0f, 0.5f);
            for (int i = 0; i < 3; i++) relays[i] = P("Relay", NetsightMesh.Amber, Relay[i], new Vector2(22, 22), NetsightArt.Pillar());
            ringFx = P("SpliceRing", NetsightMesh.Cyan, Vector2.zero, new Vector2(40, 40), HlUi.Ring);
            for (int i = 0; i < 3; i++) stream[i] = Unit("Stream", 16f, i == 2);
            for (int i = 0; i < 3; i++) resp[i] = Unit("Response", 16f, i == 1);
            boss = Unit("Boss", 34f, true);
            mech = Mech();
        }

        protected override void PoseParts(float t, bool reduced)
        {
            // the mech: drops in at the insertion, walks relay to relay, holds the zone with a little strafe
            var m = MechAt(t);
            if (t >= HoldAt) m += new Vector2(Mathf.Sin((t - HoldAt) * 2.4f) * 6f, 0f);
            float drop = Ease(Seg(t, 0f, 0.45f));
            At(mech, m + new Vector2(0, 40f * (1f - drop))); mech.color = A(NetsightMesh.Pink, drop);
            Size(mech, reduced ? 1f : Mathf.Lerp(1.5f, 1f, drop));

            // relays: amber until spliced, then Krew pink; one ring shows the splice hold, then bursts
            Show(ringFx, false);
            for (int i = 0; i < 3; i++)
            {
                float s = SpliceAt[i], e = s + SpliceTime;
                relays[i].color = t >= e ? NetsightMesh.Pink : NetsightMesh.Amber;
                if (t >= s && t < e) { Show(ringFx, true); At(ringFx, Relay[i]); ringFx.rectTransform.sizeDelta = new Vector2(40, 40); ringFx.color = NetsightMesh.Cyan; Size(ringFx, Mathf.Lerp(0.3f, 1f, Seg(t, s, e))); }
                else if (t >= e && t < e + 0.3f) { Show(ringFx, true); At(ringFx, Relay[i]); float k = Seg(t, e, e + 0.3f); ringFx.color = A(NetsightMesh.Pink, 1f - k); Size(ringFx, PopSize(k, reduced)); }
            }
            // the Uplink taken: the same ring bursts round the tower
            if (t >= TakenAt && t < TakenAt + 0.4f) { Show(ringFx, true); At(ringFx, Tower); ringFx.rectTransform.sizeDelta = new Vector2(70, 70); float k = Seg(t, TakenAt, TakenAt + 0.4f); ringFx.color = A(NetsightMesh.Pink, 1f - k); Size(ringFx, PopSize(k * 0.6f, reduced)); }

            // the stream: a small group lands near the mech, ahead on its way, and falls; no groups once the hack starts (GDD-D229 (9))
            int g = -1; for (int i = 0; i < StreamAt.Length; i++) if (t >= StreamAt[i] && t < StreamAt[i] + 1.0f) g = i;
            for (int i = 0; i < 3; i++)
            {
                if (g < 0) { Show(stream[i], false); continue; }
                float land = StreamAt[g];
                var ahead = MechAt(land + 0.6f); var side = new Vector2(0f, ahead.y > 0f ? -30f : 30f);   // toward the middle
                var at = ahead + side + new Vector2(Mathf.Cos(i * 2.094f), Mathf.Sin(i * 2.094f)) * 10f;
                Lands(stream[i], t, land, land + 0.45f + 0.12f * i, at, MechAt(land + 0.6f), 0.4f, reduced);
            }
            // a response after each splice: three land round the relay and fall
            int r = -1; for (int i = 0; i < ResponseAt.Length; i++) if (t >= ResponseAt[i] && t < ResponseAt[i] + 1.0f) r = i;
            for (int i = 0; i < 3; i++)
            {
                if (r < 0) { Show(resp[i], false); continue; }
                float a = (60f + 120f * i) * Mathf.Deg2Rad, land = ResponseAt[r] + 0.06f * i;
                Lands(resp[i], t, land, ResponseAt[r] + 0.45f + 0.15f * i, Relay[r] + new Vector2(Mathf.Cos(a) * 36f, Mathf.Sin(a) * 24f), Stand(r), 0.3f, reduced);
            }

            // the hack, then the zone's charge on the same bar
            bool holding = t >= HoldAt;
            Show(bar, t >= HackAt);
            float fill = holding ? Seg(t, HoldAt, TakenAt) : Seg(t, HackAt, HackAt + HackTime);
            bar.rectTransform.sizeDelta = new Vector2(70f * fill, 6f); bar.color = holding ? NetsightMesh.Pink : NetsightMesh.Cyan;
            if (t >= HackAt + HackTime && t < HoldAt) bar.rectTransform.sizeDelta = new Vector2(70f, 6f);
            tower.color = t >= TakenAt ? NetsightMesh.Pink : NetsightMesh.StateRed;
            bool live = t >= HackAt + HackTime;
            zone.color = A(t >= TakenAt ? NetsightMesh.Pink : NetsightMesh.Cyan, live ? 0.9f : 0.3f);
            Size(zone, live && !reduced && t < TakenAt ? 1f - 0.04f * (0.5f + 0.5f * Mathf.Sin((t - HackAt) * 6.3f)) : 1f);

            // the boss drops by the zone, presses in and falls
            Lands(boss, t, BossAt, BossDies, new Vector2(92, 50), m, 0.45f, reduced);
        }

        public const string Splice = "SPLICE THE RELAYS", Response = "SPLICED · RESPONSE INBOUND", Hack = "HACK THE UPLINK", Hacked = "HACKED",
            Hold = "HOLD THE ZONE", Taken = "UPLINK TAKEN";
        static readonly string[] RelayN = { "RELAY 1 OF 3", "RELAY 2 OF 3", "RELAY 3 OF 3" };
        public override string BeatAt(float t)
        {
            t = Wrap(t, Length);
            if (t >= TakenAt) return Taken;
            if (t >= HoldAt) return Hold;
            if (t >= HackAt + HackTime) return Hacked;
            if (t >= Keys[6]) return Hack;
            for (int i = 2; i >= 0; i--)
            {
                if (t >= SpliceAt[i] + SpliceTime && t < ResponseAt[i] + 0.8f) return Response;
                if (t >= SpliceAt[i] && t < SpliceAt[i] + SpliceTime) return RelayN[i];
            }
            return Splice;
        }
    }

    // ---- Liberation: the mech holds the zone; five waves land round it, each from another side, and break on its edge; the ring fills
    // a segment a wave; the mech shoots the three State cameras; LIBERATED.
    public sealed class LiberationLoop : HoloLoop
    {
        public override StepKind Kind => StepKind.Liberation;
        public override float Length => 10.2f;
        public const int Waves = 5;
        public const float FirstWave = 0.9f, WaveGap = 1.6f, FreeAt = 8.9f, RingR = 52f;
        static readonly Vector2 Zone = new Vector2(0, -6), P0 = new Vector2(-176, -66);
        static readonly float[] Side = { 200f, 20f, 110f, 290f, 155f };   // each wave from another side
        static readonly float[] CamAng = { 30f, 150f, 265f }; static readonly int[] CamWave = { 0, 2, 3 };
        public static float WaveStart(int i) => FirstWave + i * WaveGap;
        static Vector2 Ell(float deg, float rx, float ry) { float a = deg * Mathf.Deg2Rad; return Zone + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry); }
        static float CamDown(int i) => WaveStart(CamWave[i]) + 1.3f;

        Image ring, disc, mech, tracer, call;
        readonly Image[] pips = new Image[Waves], cams = new Image[3], dots = new Image[3];

        protected override void Make()
        {
            disc = P("Fill", NetsightMesh.Pink, Zone, new Vector2(RingR * 2f, RingR * 2f), NetsightArt.Disc());
            ring = P("Ring", NetsightMesh.Cyan, Zone, new Vector2(RingR * 2f + 8f, RingR * 2f + 8f), HlUi.Ring);
            for (int i = 0; i < Waves; i++)
            {
                float a = 90f - i * 72f - 36f;
                pips[i] = P("Segment", NetsightMesh.Cyan, Ell(a, RingR + 12f, RingR + 12f), new Vector2(28, 6));
                pips[i].rectTransform.localEulerAngles = new Vector3(0, 0, a + 90f);
            }
            for (int i = 0; i < 3; i++) { cams[i] = P("Camera", NetsightMesh.StateRed, Ell(CamAng[i], 120f, 70f), new Vector2(16, 10)); }
            call = P("Call", NetsightMesh.StateRed, Vector2.zero, new Vector2(18, 12), HlUi.Down);
            tracer = P("Tracer", NetsightMesh.Pink, Vector2.zero, Vector2.one);
            for (int i = 0; i < 3; i++) dots[i] = Unit("Wave", 16f, i == 1);
            mech = Mech();
        }

        int WaveAt(float t) { for (int i = Waves - 1; i >= 0; i--) if (t >= WaveStart(i)) return i; return -1; }

        protected override void PoseParts(float t, bool reduced)
        {
            int w = WaveAt(t);
            // the mech walks in from the insertion, then leans a little toward each wave's side
            Vector2 Lean(int i) => i < 0 ? Zone : Ell(Side[i], 14f, 10f);
            var m = Vector2.Lerp(P0, Zone, Ease(Seg(t, 0f, 0.8f)));
            if (w >= 0) m = Vector2.Lerp(Lean(w - 1), Lean(w), Ease(Seg(t, WaveStart(w), WaveStart(w) + 0.3f)));
            if (t >= FreeAt) m = Vector2.Lerp(Lean(Waves - 1), Zone, Ease(Seg(t, FreeAt, FreeAt + 0.3f)));
            At(mech, m);

            // the fill: a segment a wave, pink as it fills
            float total = 0f;
            for (int i = 0; i < Waves; i++)
            {
                float k = Seg(t, WaveStart(i), WaveStart(i) + WaveGap - 0.1f); total += k;
                pips[i].color = k >= 1f ? NetsightMesh.Pink : Color.Lerp(A(NetsightMesh.Cyan, 0.35f), NetsightMesh.Pink, k * 0.7f);
            }
            bool free = t >= FreeAt;
            disc.color = A(NetsightMesh.Pink, 0.06f + 0.16f * total / Waves + (free ? 0.12f : 0f));
            ring.color = free ? NetsightMesh.Pink : NetsightMesh.Cyan;
            Size(ring, free ? PopSize(1f - Seg(t, FreeAt, FreeAt + 0.4f), reduced) * 0.5f + 0.5f : 1f);

            // the wave: its side is called on the ring, then three land out there, walk in and break on the edge
            if (w >= 0 && t < FreeAt)
            {
                float s = WaveStart(w);
                Show(call, t < s + 0.45f);
                var edge = Ell(Side[w], RingR + 26f, RingR + 18f);
                At(call, edge); call.rectTransform.localEulerAngles = new Vector3(0, 0, Side[w] - 90f);   // Down points at -90: turn it to point in
                call.color = A(NetsightMesh.StateRed, 1f - Seg(t, s + 0.3f, s + 0.45f));
                for (int i = 0; i < 3; i++)
                {
                    float a = Side[w] + (i - 1) * 16f;
                    Lands(dots[i], t, s + 0.3f + 0.05f * i, s + 1.0f + 0.12f * i, Ell(a, 168f, 72f), Ell(a, RingR + 20f, RingR + 14f), 1f, reduced);
                }
            }
            else { Show(call, false); foreach (var d in dots) Show(d, false); }

            // the cameras: up, red; the mech breaks one with a short line
            Show(tracer, false);
            for (int i = 0; i < 3; i++)
            {
                float down = CamDown(i);
                bool up = t < down;
                cams[i].color = up ? NetsightMesh.StateRed : A(NetsightMesh.Dim, 0.6f);
                Size(cams[i], up ? 1f : 0.8f);
                if (t >= down - 0.25f && t < down) { Show(tracer, true); Line(tracer, m, cams[i].rectTransform.anchoredPosition, 2f); }
            }
        }

        public const string GetIn = "GET IN THE ZONE", Liberated = "LIBERATED";
        static readonly string[] WaveCams = { "WAVE 1/5 · BREAK THE CAMERAS", "WAVE 2/5 · BREAK THE CAMERAS", "WAVE 3/5 · BREAK THE CAMERAS", "WAVE 4/5 · BREAK THE CAMERAS", "WAVE 5/5 · BREAK THE CAMERAS" };
        static readonly string[] WaveOnly = { "WAVE 1/5", "WAVE 2/5", "WAVE 3/5", "WAVE 4/5", "WAVE 5/5" };
        public override string BeatAt(float t)
        {
            t = Wrap(t, Length);
            if (t >= FreeAt) return Liberated;
            int w = WaveAt(t); if (w < 0) return GetIn;
            return t < CamDown(2) ? WaveCams[w] : WaveOnly[w];
        }
    }

    // ---- First Light: six State cameras spread round a wide ellipse, two pairs of patrol drones roam between them; the mech breaks the
    // cameras one by one with a short tracer (each goes dim) and the drones fall with the last two; then the zone ring lights near the
    // insertion side and three waves land round it and break on its edge, one ring segment a wave; the ring turns pink: LIBERATED.
    public sealed class FirstLightLoop : HoloLoop
    {
        public override StepKind Kind => StepKind.FirstLight;
        public override float Length => 11.2f;
        public const int Cameras = 6, Waves = 3;
        public const float ZoneOn = 6.0f, FirstWave = 6.4f, WaveGap = 1.1f, FreeAt = 9.8f, RingR = 34f;
        static readonly Vector2 Zone = new Vector2(-70, -6), Cen = new Vector2(20, 0), P0 = new Vector2(-176, -66);
        static readonly float[] CamAng = { 250f, 115f, 60f, 10f, 350f, 300f };   // in the order the mech visits them
        static readonly float[] Side = { 60f, 330f, 10f };                       // each wave from another side of the zone
        static readonly float[] DronePhase = { 0f, 0.6f, 3.14f, 3.74f }, DroneSpeed = { 0.7f, 0.7f, -0.6f, -0.6f }, DroneDie = { 4.9f, 5.0f, 5.7f, 5.8f };
        public static float BreakAt(int i) => 1.2f + 0.85f * i;
        public static float WaveStart(int i) => FirstWave + i * WaveGap;
        static Vector2 Ell(Vector2 c, float deg, float rx, float ry) { float a = deg * Mathf.Deg2Rad; return c + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry); }
        static Vector2 CamPos(int i) => Ell(Cen, CamAng[i], 148f, 68f);
        static Vector2 Stand(int i) => Cen + (CamPos(i) - Cen) * 0.6f;
        static readonly float[] KeyT = MakeKeyT();
        static readonly Vector2[] KeyP = MakeKeyP();
        static float[] MakeKeyT()
        {
            var k = new float[2 * Cameras + 2]; k[0] = 0f;
            for (int i = 0; i < Cameras; i++) { k[1 + 2 * i] = BreakAt(i) - 0.4f; k[2 + 2 * i] = BreakAt(i) + 0.1f; }
            k[k.Length - 1] = ZoneOn + 0.3f; return k;
        }
        static Vector2[] MakeKeyP()
        {
            var k = new Vector2[2 * Cameras + 2]; k[0] = P0;
            for (int i = 0; i < Cameras; i++) { k[1 + 2 * i] = Stand(i); k[2 + 2 * i] = Stand(i); }
            k[k.Length - 1] = Zone; return k;
        }

        Image ring, disc, mech, tracer;
        readonly Image[] pips = new Image[Waves], cams = new Image[Cameras], drones = new Image[4], dots = new Image[3];

        protected override void Make()
        {
            P("Insertion", A(NetsightMesh.Pink, 0.6f), P0 + new Vector2(0, -16), new Vector2(18, 12), HlUi.Down);
            disc = P("Fill", NetsightMesh.Pink, Zone, new Vector2(RingR * 2f, RingR * 2f), NetsightArt.Disc());
            ring = P("Ring", NetsightMesh.Cyan, Zone, new Vector2(RingR * 2f + 8f, RingR * 2f + 8f), HlUi.Ring);
            for (int i = 0; i < Waves; i++)
            {
                float a = 90f - i * 120f - 60f;
                pips[i] = P("Segment", NetsightMesh.Cyan, Ell(Zone, a, RingR + 12f, RingR + 12f), new Vector2(28, 6));
                pips[i].rectTransform.localEulerAngles = new Vector3(0, 0, a + 90f);
            }
            for (int i = 0; i < Cameras; i++) cams[i] = P("Camera", NetsightMesh.StateRed, CamPos(i), new Vector2(16, 10));
            tracer = P("Tracer", NetsightMesh.Pink, Vector2.zero, Vector2.one);
            for (int i = 0; i < drones.Length; i++) drones[i] = Unit("Drone", 16f);
            for (int i = 0; i < dots.Length; i++) dots[i] = Unit("Wave", 16f, i == 1);
            mech = Mech();
        }

        int WaveAt(float t) { for (int i = Waves - 1; i >= 0; i--) if (t >= WaveStart(i)) return i; return -1; }
        public static int BrokenAt(float t) { int n = 0; for (int i = 0; i < Cameras; i++) if (t >= BreakAt(i)) n++; return n; }

        protected override void PoseParts(float t, bool reduced)
        {
            int w = WaveAt(t);
            // the mech: in from the insertion, camera to camera, then to the zone, leaning a little toward each wave's side
            Vector2 Lean(int i) => i < 0 ? Zone : Ell(Zone, Side[i], 14f, 10f);
            var m = Track(t, KeyT, KeyP);
            if (w >= 0) m = Vector2.Lerp(Lean(w - 1), Lean(w), Ease(Seg(t, WaveStart(w), WaveStart(w) + 0.3f)));
            if (t >= FreeAt) m = Vector2.Lerp(Lean(Waves - 1), Zone, Ease(Seg(t, FreeAt, FreeAt + 0.3f)));
            At(mech, m);

            // the cameras: red until broken, then dim; a short tracer from the mech while it breaks one
            Show(tracer, false);
            for (int i = 0; i < Cameras; i++)
            {
                float down = BreakAt(i); bool up = t < down;
                cams[i].color = up ? NetsightMesh.StateRed : A(NetsightMesh.Dim, 0.6f);
                Size(cams[i], up ? 1f : 0.8f);
                if (t >= down - 0.25f && t < down) { Show(tracer, true); Line(tracer, m, CamPos(i), 2f); }
            }

            // the patrols: two pairs roam the ellipse between the cameras and fall as the last cameras go
            for (int i = 0; i < drones.Length; i++)
            {
                var d = drones[i]; float die = DroneDie[i];
                bool on = t >= 0.2f && t < die + Pop;
                Show(d, on); if (!on) continue;
                float ph = DronePhase[i] + DroneSpeed[i] * t;
                At(d, Cen + new Vector2(Mathf.Cos(ph) * 118f, Mathf.Sin(ph) * 50f));
                float k = Seg(t, die, die + Pop);
                d.color = A(k > 0f ? NetsightMesh.Cream : NetsightMesh.StateRed, Seg(t, 0.2f, 0.5f) * (1f - k));
                Size(d, k > 0f ? PopSize(k, reduced) : 1f);
            }

            // the zone: dim until the cameras are down, then lit; a segment a wave, pink as it fills
            bool lit = t >= ZoneOn, free = t >= FreeAt;
            float total = 0f;
            for (int i = 0; i < Waves; i++)
            {
                float k = Seg(t, WaveStart(i), WaveStart(i) + WaveGap - 0.1f); total += k;
                Show(pips[i], lit);
                pips[i].color = k >= 1f ? NetsightMesh.Pink : Color.Lerp(A(NetsightMesh.Cyan, 0.35f), NetsightMesh.Pink, k * 0.7f);
            }
            disc.color = A(NetsightMesh.Pink, lit ? 0.06f + 0.16f * total / Waves + (free ? 0.12f : 0f) : 0.02f);
            ring.color = free ? NetsightMesh.Pink : A(NetsightMesh.Cyan, lit ? 1f : 0.25f);
            Size(ring, free ? PopSize(1f - Seg(t, FreeAt, FreeAt + 0.4f), reduced) * 0.5f + 0.5f : 1f);

            // the wave: three land out on its side, walk in and break on the ring's edge
            if (w >= 0 && t < FreeAt)
            {
                float s = WaveStart(w);
                for (int i = 0; i < 3; i++)
                {
                    float a = Side[w] + (i - 1) * 16f;
                    Lands(dots[i], t, s + 0.2f + 0.05f * i, s + 0.75f + 0.1f * i, Ell(Zone, a, 150f, 70f), Ell(Zone, a, RingR + 20f, RingR + 14f), 1f, reduced);
                }
            }
            else foreach (var d in dots) Show(d, false);
        }

        public const string Liberated = "LIBERATED", Down = "CAMERAS DOWN · HOLD THE ZONE";
        static readonly string[] Broken = { "BREAK THE CAMERAS · 0/6", "BREAK THE CAMERAS · 1/6", "BREAK THE CAMERAS · 2/6", "BREAK THE CAMERAS · 3/6", "BREAK THE CAMERAS · 4/6", "BREAK THE CAMERAS · 5/6", "BREAK THE CAMERAS · 6/6" };
        static readonly string[] WaveBeat = { "HOLD THE ZONE · WAVE 1/3", "HOLD THE ZONE · WAVE 2/3", "HOLD THE ZONE · WAVE 3/3" };
        public override string BeatAt(float t)
        {
            t = Wrap(t, Length);
            if (t >= FreeAt) return Liberated;
            int w = WaveAt(t); if (w >= 0) return WaveBeat[w];
            return t >= ZoneOn ? Down : Broken[BrokenAt(t)];
        }
    }

    // ---- Sabotage: three guarded sites feed the plant; the mech clears each site's guards and plants a charge; GET CLEAR; the charges
    // blow one by one, and the plant goes with them.
    public sealed class SabotageLoop : HoloLoop
    {
        public override StepKind Kind => StepKind.Strike;
        public override float Length => 9.6f;
        static readonly Vector2 P0 = new Vector2(-178, 58), Plant = new Vector2(14, 54), Clear = new Vector2(40, -84);
        static readonly Vector2[] Site = { new Vector2(-138, -14), new Vector2(-30, -62), new Vector2(128, -30) };
        public static readonly float[] Arrive = { 1.1f, 2.8f, 4.5f };
        public const float PlantTime = 0.7f, ClearAt = 5.3f, BlowAt = 6.4f, BlowGap = 0.25f, PlantBlows = 7.2f;
        static Vector2 Stand(int i) => Site[i] + new Vector2(-26, 10);
        static readonly float[] Keys = { 0.4f, 1.1f, 2.1f, 2.8f, 3.8f, 4.5f, 5.5f, 6.1f };
        static readonly Vector2[] Way = { P0, Stand(0), Stand(0), Stand(1), Stand(1), Stand(2), Stand(2), Clear };
        public static float PlantedAt(int i) => Arrive[i] + 0.2f + PlantTime;

        Image mech, plant, plantFx, hold;
        readonly Image[] sites = new Image[3], feeds = new Image[3], charges = new Image[3], guards = new Image[6];

        protected override void Make()
        {
            for (int i = 0; i < 3; i++) { feeds[i] = P("Feed", A(NetsightMesh.Cyan, 0.3f), Vector2.zero, Vector2.one); Line(feeds[i], Site[i], Plant, 2f); }
            plant = P("Plant", A(NetsightMesh.Cyan, 0.45f), Plant, new Vector2(96, 34));
            plantFx = P("PlantBurst", NetsightMesh.Cream, Plant, new Vector2(110, 60), HlUi.Ring);
            for (int i = 0; i < 3; i++) sites[i] = P("Site", NetsightMesh.Cyan, Site[i], new Vector2(34, 40), NetsightArt.Pillar());
            hold = P("Hold", NetsightMesh.Amber, Vector2.zero, new Vector2(52, 52), HlUi.Ring);
            for (int i = 0; i < 3; i++) charges[i] = P("Charge", NetsightMesh.Amber, Site[i] + new Vector2(0, -6), new Vector2(16, 16), NetsightArt.Disc());
            for (int i = 0; i < 6; i++) guards[i] = Unit("Guard", 16f, i % 2 == 1);
            mech = Mech();
        }

        protected override void PoseParts(float t, bool reduced)
        {
            var m = Track(t, Keys, Way);
            float drop = Ease(Seg(t, 0f, 0.4f));
            At(mech, m + new Vector2(0, 30f * (1f - drop))); mech.color = A(NetsightMesh.Pink, drop);

            Show(hold, false);
            for (int i = 0; i < 3; i++)
            {
                // guards: two at each site until the mech gets there
                for (int j = 0; j < 2; j++)
                {
                    var g = guards[i * 2 + j]; var gp = Site[i] + new Vector2(j == 0 ? -28f : 26f, j == 0 ? 22f : -18f);
                    float die = Arrive[i] - 0.15f + 0.15f * j, k = Seg(t, die, die + Pop);
                    Show(g, t < die + Pop); At(g, gp);
                    g.color = A(k > 0f ? NetsightMesh.Cream : NetsightMesh.StateRed, 1f - k); Size(g, k > 0f ? PopSize(k, reduced) : 1f);
                }
                // the plant: a hold ring closes on the site, then the charge sits there (a slow beat, 1.2 Hz), then blows
                float s = Arrive[i] + 0.2f, e = PlantedAt(i), b = BlowAt + i * BlowGap;
                if (t >= s && t < e) { Show(hold, true); At(hold, Site[i]); Size(hold, Mathf.Lerp(1f, 0.35f, Seg(t, s, e))); }
                bool planted = t >= e, blown = t >= b;
                Show(charges[i], planted && t < b + 0.5f);
                if (planted && !blown) { charges[i].color = NetsightMesh.Amber; Size(charges[i], reduced ? 1f : 1f + 0.15f * (0.5f + 0.5f * Mathf.Sin((t - e) * 7.5f))); }
                else if (blown) { float k = Seg(t, b, b + 0.5f); charges[i].color = A(NetsightMesh.Cream, 1f - k); Size(charges[i], reduced ? 1f : Mathf.Lerp(1f, 3.4f, k)); }
                sites[i].color = blown ? A(NetsightMesh.Dim, 0.6f) : NetsightMesh.Cyan;
                sites[i].rectTransform.localScale = new Vector3(1f, blown ? 0.45f : 1f, 1f);
                feeds[i].color = A(blown ? NetsightMesh.Dim : NetsightMesh.Cyan, blown ? 0.2f : 0.3f);
            }
            bool down = t >= PlantBlows; float pk = Seg(t, PlantBlows, PlantBlows + 0.6f);
            plant.color = down ? A(NetsightMesh.Dim, 0.5f) : A(NetsightMesh.Cyan, 0.45f);
            plant.rectTransform.localScale = new Vector3(1f, down ? 0.5f : 1f, 1f);
            Show(plantFx, down && pk < 1f);
            plantFx.color = A(NetsightMesh.Cream, 1f - pk); Size(plantFx, reduced ? 1f : Mathf.Lerp(0.5f, 1f, pk));
        }

        public const string GetClear = "GET CLEAR";
        static readonly string[] Count = { "PLANT THE CHARGES · 0/3", "PLANT THE CHARGES · 1/3", "PLANT THE CHARGES · 2/3", "PLANT THE CHARGES · 3/3" };
        public override string BeatAt(float t)
        {
            t = Wrap(t, Length);
            if (t >= PlantedAt(2)) return GetClear;
            int n = 0; for (int i = 0; i < 3; i++) if (t >= PlantedAt(i)) n++;
            return Count[n];
        }
    }

    // ---- Convoy: the truck rolls to the dock, the FIREWALL clock running; it stops at two checkpoints, the mech clears each (+2:00),
    // the clock goes red under 0:30 and is saved by the next one; DELIVERED.
    public sealed class ConvoyLoop : HoloLoop
    {
        public override StepKind Kind => StepKind.Convoy;
        public override float Length => 8.2f;
        public const float RoadY = -24f, Rate = 60f, Start = 180f, Bonus = 120f, RollAt = 0.3f, DockAt = 6.4f;
        static readonly float[] StopX = { -64f, 62f }; public static readonly float[] ClearAt = { 2.6f, 5.1f };
        static readonly float[] Keys = { RollAt, 1.4f, 2.6f, 3.9f, 5.1f, DockAt };
        static readonly float[] TruckX = { -166f, StopX[0], StopX[0], StopX[1], StopX[1], 152f };
        public static float TruckAt(float t)
        {
            if (t <= Keys[0]) return TruckX[0];
            for (int i = 1; i < Keys.Length; i++) if (t < Keys[i]) return Mathf.Lerp(TruckX[i - 1], TruckX[i], Ease(Seg(t, Keys[i - 1], Keys[i])));
            return TruckX[TruckX.Length - 1];
        }
        /// The diagram's FIREWALL clock in seconds at loop time t: 3:00 at the start, running fast, + 2:00 a cleared checkpoint, frozen at the dock.
        public static float ClockAt(float t)
        {
            float run = Mathf.Clamp(t, RollAt, DockAt) - RollAt, v = Start - Rate * run;
            for (int i = 0; i < ClearAt.Length; i++) if (t >= ClearAt[i]) v += Bonus;
            return Mathf.Max(0f, v);
        }

        Image road, dock, truck, cab, mech; Text clock, plus;
        readonly Image[] stops = new Image[2], units = new Image[3];
        int shown = -1;

        protected override void Make()
        {
            road = P("Road", A(NetsightMesh.Cyan, 0.45f), new Vector2(0, RoadY), new Vector2(392, 4), HlUi.Dashes);
            if (road.sprite != null) road.type = Image.Type.Tiled;
            dock = P("Dock", A(NetsightMesh.Amber, 0.5f), new Vector2(170, RoadY), new Vector2(46, 54));
            for (int i = 0; i < 2; i++) stops[i] = P("Checkpoint", A(NetsightMesh.Cyan, 0.7f), new Vector2(StopX[i], RoadY), new Vector2(64, 64), HlUi.Ring);
            truck = P("Truck", NetsightMesh.Cyan, Vector2.zero, new Vector2(42, 22));
            cab = P("Cab", NetsightMesh.Cream, Vector2.zero, new Vector2(12, 18));
            for (int i = 0; i < 3; i++) units[i] = Unit("State");
            mech = Mech();
            clock = L("FIREWALL 3:00", 22, NetsightMesh.Cream, new Vector2(100, 68), new Vector2(210, 30), TextAnchor.MiddleRight);
            plus = L("+2:00", 20, NetsightMesh.Pink, new Vector2(150, 44), new Vector2(90, 28), TextAnchor.MiddleRight);
        }

        static readonly Dictionary<int, string> Words = new Dictionary<int, string>();
        public static string ClockWord(int s) { if (!Words.TryGetValue(s, out var w)) Words[s] = w = $"FIREWALL {s / 60}:{s % 60:00}"; return w; }

        protected override void PoseParts(float t, bool reduced)
        {
            float x = TruckAt(t);
            At(truck, new Vector2(x - 6f, RoadY)); At(cab, new Vector2(x + 21f, RoadY + 2f));
            int stop = -1; for (int i = 0; i < 2; i++) if (t >= Keys[1 + 2 * i] && t < ClearAt[i]) stop = i;
            // the mech rides beside the truck and steps out to fight at each checkpoint, back beside it once it is clear
            var m = new Vector2(x - 8f, RoadY - 30f);
            for (int i = 0; i < 2; i++)
            {
                float arrive = Keys[1 + 2 * i], w = Ease(Seg(t, arrive - 0.2f, arrive + 0.15f)) * (1f - Ease(Seg(t, ClearAt[i], ClearAt[i] + 0.35f)));
                if (w > 0f) m = Vector2.Lerp(m, new Vector2(StopX[i] + 30f * Mathf.Sin((t - arrive) * 3f), RoadY + 34f), w);
            }
            At(mech, m);
            for (int i = 0; i < 2; i++) stops[i].color = t >= ClearAt[i] ? NetsightMesh.Pink : A(NetsightMesh.Cyan, 0.7f);
            for (int i = 0; i < 3; i++)
            {
                if (stop < 0) { Show(units[i], false); continue; }
                float a = (30f + 120f * i) * Mathf.Deg2Rad, land = Keys[1 + 2 * stop] + 0.1f + 0.08f * i;
                Lands(units[i], t, land, ClearAt[stop] - 0.55f + 0.15f * i, new Vector2(StopX[stop], RoadY) + new Vector2(Mathf.Cos(a) * 48f, Mathf.Sin(a) * 30f), new Vector2(x, RoadY), 0.35f, reduced);
            }
            bool done = t >= DockAt;
            dock.color = A(done ? NetsightMesh.Pink : NetsightMesh.Amber, 0.5f);
            int s = Mathf.CeilToInt(ClockAt(t));
            if (s != shown) { shown = s; clock.text = ClockWord(s); }
            clock.color = s < 30 && !done ? NetsightMesh.StateRed : NetsightMesh.Cream;
            float pk = -1f; for (int i = 0; i < 2; i++) if (t >= ClearAt[i] && t < ClearAt[i] + 0.8f) pk = Seg(t, ClearAt[i], ClearAt[i] + 0.8f);
            plus.enabled = pk >= 0f;
            if (pk >= 0f) { plus.color = A(NetsightMesh.Pink, 1f - pk * pk); plus.rectTransform.anchoredPosition = new Vector2(150, 44 + (reduced ? 0f : 10f * pk)); }
        }

        public const string Escort = "ESCORT THE TRUCK", Checkpoint = "CLEAR THE CHECKPOINT", Delivered = "DELIVERED";
        public override string BeatAt(float t)
        {
            t = Wrap(t, Length);
            if (t >= DockAt) return Delivered;
            for (int i = 0; i < 2; i++) if (t >= Keys[1 + 2 * i] && t < ClearAt[i]) return Checkpoint;
            return Escort;
        }
    }

    // ---- ? stop: the card turns over to one of the three stops and back; you see which only on arrival.
    public sealed class UnknownLoop : HoloLoop
    {
        public override StepKind Kind => StepKind.Unknown;
        public override float Length => 9f;
        public static readonly string[] Stops = { "CHAPEL", "NIGHT BAZAAR", "THE DEFECTOR" };
        public const string Line = "CHAPEL · NIGHT BAZAAR · THE DEFECTOR";
        Image card; Text mark, name;

        protected override void Make()
        {
            card = P("Stop", NetsightMesh.Amber, new Vector2(0, -4), new Vector2(120, 140));
            mark = HlUi.Label(card.rectTransform, "?", 90, NetsightMesh.Ink, Vector2.zero, new Vector2(120, 140), TextAnchor.MiddleCenter, true);
            name = HlUi.Label(card.rectTransform, "", 20, NetsightMesh.Ink, Vector2.zero, new Vector2(110, 130), TextAnchor.MiddleCenter, true);
        }

        /// The card's width share at time u into a 3 s turn (1 open, 0 edge-on) and whether its back (a stop's name) shows.
        public static float Turn(float u, out bool back)
        {
            float a = Seg(u, 0.9f, 1.5f), b = Seg(u, 2.3f, 2.9f);
            back = (a >= 0.5f) && (b < 0.5f);
            float k = b > 0f ? b : a;
            return Mathf.Abs(Mathf.Cos(k * Mathf.PI));
        }

        protected override void PoseParts(float t, bool reduced)
        {
            int i = Mathf.FloorToInt(t / 3f) % Stops.Length;
            float w = Turn(t % 3f, out bool back);
            card.rectTransform.localScale = new Vector3(w, 1f, 1f);
            card.color = back ? NetsightMesh.Cream : NetsightMesh.Amber;
            mark.enabled = !back; name.enabled = back;
            if (back && name.text != Stops[i]) name.text = Stops[i];
        }

        public override string BeatAt(float t) => Line;
    }
}
