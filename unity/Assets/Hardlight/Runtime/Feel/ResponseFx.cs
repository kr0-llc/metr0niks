using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardlight.Runtime.Feel
{
    // The Uplink raid's splice responses (GDD-D209, GF-10), the feel layer: a splice kicks the hornet's nest, and the 1.75 s the sim holds the
    // response's first drop (RelayTune.RespDelay) is the tell that the splice caused it. Views only (TDD-D16): it listens to SpliceResponse and
    // ResponseCancelled and reads nothing else from the sim; the sim never waits on it.
    //   the horn     the old WaveStart horn moves here (FeelCues): the drop's roster (B -1) keeps the wave-1 horn; a splice's response is a lower,
    //                farther horn that climbs a little per roster (the State answering louder each time). The cancel at the activation is silent:
    //                the activation thud owns that moment
    //   the streaks  State-red streaks fall from the sky onto the response's landing arc (X..Z) over its V seconds, staggered, each its own line,
    //                arriving as the first unit lands; a low whoosh at the arc ArriveLead before. Pooled (MaxVolleys x MaxStreaks lines, built
    //                once), never more than MaxStreaks a volley; halved under reduced effects (F8); hidden in photo mode; no shake, no flash
    //   the bark     Dz33's line for the splice (CommsPicker: ResponseFirst, ResponseSecond, ResponseOpen), so the cost is said, not only seen
    //   the keys     each relay's hold ticks and lock-in click have their own pitch (RelayFeel.Key, in RelayFx)
    // The streaks run on unscaled time and stop while the runner is paused. Nothing strobes: every alpha eases in and out once.

    /// Pure numbers behind the response feel; the EditMode tests read them.
    public static class ResponseFeel
    {
        public const int MaxStreaks = 6, MaxVolleys = 2;
        public const float Height = 140f, Back = 70f, Spread = 22f, Tail = 0.2f, Width = 1.3f;
        public const float Stagger = 0.35f, FadeIn = 0.15f, FadeOut = 0.3f, ArriveLead = 0.4f;
        public const float HornVolume = 0.5f, HornPitch = 0.85f, HornClimb = 0.05f, DropHornVolume = 0.55f;
        public const float WhooshVolume = 0.35f, WhooshPitch = 0.7f;
        /// GF-5: the landing ring stays this far inside the canvas edges, and below the HUD band (contract strip, toast, boss bar) at the top.
        public const float RingEdgeX = 110f, RingBottom = 200f, RingTop = 420f, RingSize = 72f;

        /// Where the landing ring sits (canvas units, bottom-left origin): the landing's screen point, or the nearest point of the inset box when
        /// it is off screen or up in the HUD band. Behind the camera the point is flipped through the centre first.
        public static Vector2 RingAt(Vector2 screen, bool behind, Vector2 canvas)
        {
            if (behind) screen = canvas - screen;
            return new Vector2(Mathf.Clamp(screen.x, RingEdgeX, canvas.x - RingEdgeX), Mathf.Clamp(screen.y, RingBottom, canvas.y - RingTop));
        }

        /// The event-to-cue map for the responses: the drop's roster keeps the wave-1 horn; a splice's response a lower horn climbing per roster;
        /// the cancel at the activation nothing. No shake or flash: the splice's own click and the activation's thud carry those beats.
        public static Cue For(in HlEvent e)
        {
            if (e.Type == HlEv.SpliceResponse)
            {
                if (e.B < 0) return new Cue { Sound = Sfx.WaveHorn, Volume = DropHornVolume, Pitch = 1f };
                int k = Mathf.Clamp(e.A - 2, 0, 2);
                return new Cue { Sound = Sfx.WaveHorn, Volume = HornVolume, Pitch = HornPitch + HornClimb * k };
            }
            return default;
        }

        /// The Krew's beat for a splice's response: the splice that opens the Uplink has its own line (it says both the cost and the go); else
        /// the first splice's (roster 2) and a later one's. None for the drop's roster and anything past the boss's.
        public static CommsBeat Beat(int roster, bool opensUplink)
        {
            if (roster < 2) return CommsBeat.None;
            if (opensUplink) return CommsBeat.ResponseOpen;
            return roster == 2 ? CommsBeat.ResponseFirst : CommsBeat.ResponseSecond;
        }

        /// The splice's bark already says the Uplink is open: RelayFx's UplinkOpen line stays quiet (one line, not two).
        public static bool OpenSaid(CommsBeat current, CommsBeat waiting) => current == CommsBeat.ResponseOpen || waiting == CommsBeat.ResponseOpen;

        /// The streaks a response draws: one more than its roster (3 for the first splice's, 5 for the third's), at most MaxStreaks, halved
        /// under reduced effects (at least 1). None for the drop's roster or a response with no delay.
        public static int Streaks(int roster, float delay, bool reduced)
        {
            if (roster < 2 || delay <= 0f) return 0;
            int n = Mathf.Clamp(roster + 1, 1, MaxStreaks);
            return reduced ? Mathf.Max(1, n / 2) : n;
        }

        /// When streak i of n leaves the sky (seconds after the splice): staggered over Stagger, the first at once.
        public static float StartAt(int i, int n) => n <= 1 ? 0f : Stagger * i / (n - 1);

        /// How far streak i's head has fallen at age (0 the sky, 1 the arc): accelerating, so it reads as falling; every streak lands at delay.
        public static float Fall(float age, float delay, int i, int n)
        {
            float s = Mathf.Min(StartAt(i, n), delay * 0.5f);
            if (age <= s) return 0f;
            float k = Mathf.Clamp01((age - s) / Mathf.Max(0.01f, delay - s));
            return k * k;
        }

        /// The volley's alpha at age: eases in over FadeIn, holds, fades over FadeOut after delay; once, never a blink. 0 when it is over.
        public static float Alpha(float age, float delay)
        {
            if (age < 0f) return 0f;
            if (age < FadeIn) return age / FadeIn;
            if (age <= delay) return 1f;
            float k = (age - delay) / FadeOut;
            return k >= 1f - 1e-4f ? 0f : 1f - k;   // exactly 0 at the end, whatever the float rounding of delay + FadeOut
        }

        /// A cancelled volley (the activation) fades over FadeOut from where it was.
        public static float CancelAlpha(float alpha, float sinceCancel) => sinceCancel >= FadeOut ? 0f : alpha * (1f - sinceCancel / FadeOut);

        /// The volley is over: faded after landing, or faded after a cancel.
        public static bool Done(float age, float delay, float sinceCancel) => sinceCancel >= 0f ? sinceCancel >= FadeOut : age > delay && Alpha(age, delay) <= 0f;

        /// Streak i of n lands this far from the arc's middle in plan (a golden-angle spiral inside Spread, so a volley never stacks).
        public static Vector2 Offset(int i, int n, int seed)
        {
            float a = i * 2.39996f + (seed & 255) * 0.0245f, r = Spread * Mathf.Sqrt((i + 0.5f) / Mathf.Max(1, n));
            return new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
        }
    }

    /// Draws the responses' sky streaks and plays their whoosh. Mounted by RelayFx.
    public sealed class ResponseFx : MonoBehaviour
    {
        sealed class Volley
        {
            public LineRenderer[] Lines = new LineRenderer[ResponseFeel.MaxStreaks];
            public Vector3 Land, Dir; public float Age, Delay, Cancel = -1f; public int N, Seed; public bool Live, Whooshed;
        }

        HlRunner runner; HlFeel feel; Raid seen; Material mat;
        Canvas ringCanvas; RectTransform ringCanvasRt; UnityEngine.UI.Image[] rings;
        /// The landing ring of volley i, in canvas units, while it shows (tests); null when not.
        public Vector2? RingPosition(int i) => rings != null && i < rings.Length && rings[i] != null && rings[i].gameObject.activeSelf ? rings[i].rectTransform.anchoredPosition : (Vector2?)null;
        readonly Volley[] volleys = new Volley[ResponseFeel.MaxVolleys];
        int serial;

        /// Live volleys and streaks drawn (tests and captures).
        public int LiveVolleys { get { int n = 0; foreach (var v in volleys) if (v != null && v.Live) n++; return n; } }
        public int StreaksShown { get { int n = 0; foreach (var v in volleys) if (v != null && v.Live) foreach (var l in v.Lines) if (l != null && l.gameObject.activeSelf) n++; return n; } }

        public void Init(HlRunner r)
        {
            runner = r; feel = r != null ? r.FeelLayer : null;
            if (runner != null) { runner.SimEvent -= OnSim; runner.SimEvent += OnSim; }
        }

        void OnEnable() { if (runner != null) { runner.SimEvent -= OnSim; runner.SimEvent += OnSim; } }
        void OnDisable() { if (runner != null) runner.SimEvent -= OnSim; }

        void OnSim(HlEvent e)
        {
            if (runner == null || runner.Raid == null) return;
            if (e.Type == HlEv.ResponseCancelled) { foreach (var c in volleys) if (c != null && c.Live && c.Cancel < 0f) c.Cancel = 0f; return; }
            if (e.Type != HlEv.SpliceResponse) return;
            int n = ResponseFeel.Streaks(e.A, e.V, FeelSettings.Reduced);
            if (n <= 0) return;
            var v = Take();
            v.Live = true; v.Age = 0f; v.Delay = e.V; v.Cancel = -1f; v.N = n; v.Seed = ++serial * 97 + e.B; v.Whooshed = false;
            v.Land = new Vector3(e.X, e.Y, e.Z);
            // the streaks come in from beyond the arc, as seen from the local pilot: they fall toward the street ahead of the splicer
            var raid = runner.Raid; int local = Mathf.Clamp(runner.LocalIdx, 0, Mathf.Max(0, raid.Mechs.Count - 1));
            var m = raid.Mechs.Count > 0 ? raid.Mechs[local] : null;
            var d = m != null ? new Vector3(e.X - m.X, 0f, e.Z - m.Z) : Vector3.forward;
            v.Dir = d.sqrMagnitude > 1f ? d.normalized : Vector3.forward;
        }

        Volley Take()
        {
            Volley pick = null;
            for (int i = 0; i < volleys.Length; i++)
            {
                if (volleys[i] == null) volleys[i] = Build(i);
                if (!volleys[i].Live) return volleys[i];
                if (pick == null || volleys[i].Age > pick.Age) pick = volleys[i];   // all live: the oldest gives its lines up
            }
            return pick;
        }

        Volley Build(int k)
        {
            if (mat == null) mat = new Material(HlShaderRefs.Find("Sprites/Default")) { name = "response streak" };
            var v = new Volley();
            var root = new GameObject("response volley " + k).transform; root.SetParent(transform, false);
            for (int i = 0; i < v.Lines.Length; i++)
            {
                var l = new GameObject("streak " + i).AddComponent<LineRenderer>(); l.transform.SetParent(root, false);
                l.sharedMaterial = mat; l.useWorldSpace = true; l.positionCount = 2; l.shadowCastingMode = ShadowCastingMode.Off; l.receiveShadows = false;
                l.widthCurve = new AnimationCurve(new Keyframe(0f, 0.1f), new Keyframe(1f, 1f)); l.numCapVertices = 2;
                l.gameObject.SetActive(false);
                v.Lines[i] = l;
            }
            return v;
        }

        void Update()
        {
            var raid = runner != null ? runner.Raid : null;
            if (!ReferenceEquals(raid, seen)) { seen = raid; foreach (var v in volleys) if (v != null) Stop(v); }
            if (raid == null || runner.Paused) return;
            if (feel == null) feel = runner.FeelLayer;
            float dt = Time.unscaledDeltaTime;
            bool hide = HlPhoto.On;
            foreach (var v in volleys) if (v != null && v.Live) Step(v, dt, hide);
            DrawRings(hide);
        }

        // GF-5: a ring where each live response lands, held inside the screen and under the HUD band, so a landing 60 to 100 m out still has a mark in view.
        void DrawRings(bool hide)
        {
            var cam = runner != null ? runner.Cam : null;
            if (ringCanvas == null)
            {
                if (cam == null) return;
                ringCanvas = HlUi.Canvas("HlResponseRings", 22); ringCanvas.transform.SetParent(transform, false); ringCanvasRt = (RectTransform)ringCanvas.transform;
                var gr = ringCanvas.GetComponent<UnityEngine.UI.GraphicRaycaster>(); if (gr != null) gr.enabled = false;
                rings = new UnityEngine.UI.Image[volleys.Length];
            }
            var size = ringCanvasRt.rect.size; float sc = Mathf.Max(0.01f, ringCanvas.scaleFactor);
            for (int i = 0; i < volleys.Length; i++)
            {
                var v = volleys[i]; bool on = !hide && cam != null && v != null && v.Live && v.Cancel < 0f && v.N > 0 && ResponseFeel.Alpha(v.Age, v.Delay) > 0.001f;
                if (rings[i] == null)
                {
                    if (!on) continue;
                    var im = HlUi.Img(ringCanvas.transform, "ResponseRing " + i, HlUi.Ring, HlPalette.GovGlow, Vector2.zero, Vector2.one * ResponseFeel.RingSize, new Vector2(0.5f, 0.5f));
                    im.rectTransform.anchorMin = im.rectTransform.anchorMax = Vector2.zero; rings[i] = im;
                }
                if (rings[i].gameObject.activeSelf != on) rings[i].gameObject.SetActive(on);
                if (!on) continue;
                var sp = cam.WorldToScreenPoint(v.Land);
                rings[i].rectTransform.anchoredPosition = ResponseFeel.RingAt(new Vector2(sp.x, sp.y) / sc, sp.z < 0f, size);
                var c = HlPalette.GovGlow; c.a = ResponseFeel.Alpha(v.Age, v.Delay); rings[i].color = c;
            }
        }

        void Step(Volley v, float dt, bool hide)
        {
            v.Age += dt;
            if (v.Cancel >= 0f) v.Cancel += dt;
            if (ResponseFeel.Done(v.Age, v.Delay, v.Cancel)) { Stop(v); return; }
            if (!v.Whooshed && v.Cancel < 0f && v.Age >= v.Delay - ResponseFeel.ArriveLead)
            {
                v.Whooshed = true;
                if (feel != null) feel.Audio.Play(Sfx.Whoosh, ResponseFeel.WhooshVolume, ResponseFeel.WhooshPitch, v.Land);
            }
            float a = ResponseFeel.Alpha(v.Age, v.Delay);
            if (v.Cancel >= 0f) a = ResponseFeel.CancelAlpha(a, v.Cancel);
            var col = HlPalette.GovGlow;
            for (int i = 0; i < v.Lines.Length; i++)
            {
                var l = v.Lines[i];
                bool on = !hide && i < v.N && a > 0.001f;
                if (l.gameObject.activeSelf != on) l.gameObject.SetActive(on);
                if (!on) continue;
                var o = ResponseFeel.Offset(i, v.N, v.Seed);
                var land = v.Land + new Vector3(o.x, 0.5f, o.y);
                var sky = land + Vector3.up * ResponseFeel.Height + v.Dir * ResponseFeel.Back;
                float k = ResponseFeel.Fall(v.Age, v.Delay, i, v.N);
                var head = Vector3.LerpUnclamped(sky, land, k);
                var tail = Vector3.LerpUnclamped(sky, land, Mathf.Max(0f, k - ResponseFeel.Tail));
                l.SetPosition(0, tail); l.SetPosition(1, head);
                l.widthMultiplier = ResponseFeel.Width;
                l.startColor = new Color(col.r, col.g, col.b, 0f); l.endColor = new Color(col.r, col.g, col.b, a);
            }
        }

        static void Stop(Volley v)
        {
            v.Live = false; v.Cancel = -1f;
            foreach (var l in v.Lines) if (l != null && l.gameObject.activeSelf) l.gameObject.SetActive(false);
        }

        void OnDestroy() { if (mat != null) { if (Application.isPlaying) Destroy(mat); else DestroyImmediate(mat); } }
    }
}
