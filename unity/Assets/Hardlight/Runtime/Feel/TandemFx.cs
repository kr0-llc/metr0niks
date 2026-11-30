using System.Collections.Generic;
using Hardlight.InkKit;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using Metr0niks.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Hardlight.Runtime.Feel
{
    // The Tandem (GDD-D98; GDD Feel "Grade stamps"): a Perfect chained onto the partner's Perfect on the same enemy. Pure, so the EditMode
    // tests read it. The sim emits, in one tick, the chaining mech's Heavy (Perfect), its EnemyHit (Perfect) and then Tandem; the feel layer
    // plays the Tandem INSTEAD of the Perfect for that hit (Chained, Absorb), so it never reads as a plain Perfect: its own stamp in both
    // pilots' colours, its own two-note sound, the full five-frame hold and the deepest lens punch, and a 0.3 s tether.
    public static class TandemCues
    {
        public const float HitStop = 5f / 60f;          // the Feel cap (GDD Feel: never more than five frames); a Perfect holds 0.08 s
        public const float Punch = -8f;                 // FOV degrees in; a Perfect is -6, the camera clamps at -9
        public const float NoteA = 784f;                // the partner's Perfect note: the root of the Perfect chord (G5)
        public const float NoteB = NoteA * 1.5f;        // answered a fifth up (D6)
        public const float NoteGap = 0.11f;             // seconds between the two notes
        public const float TetherLife = 0.3f, TetherWidth = 0.35f;
        public const int MaxTethers = 2;
        public const float StampSize = 1.6f;            // the stamp's size against PERFECT's (HlHud's PERFECT! is PerfectFont)
        public const int PerfectFont = 72;
        public static int StampFont => Mathf.RoundToInt(PerfectFont * StampSize);
        public const float StampSlam = 0.1f, StampHold = 0.65f, StampFade = 0.25f;

        public static Cue For(in HlEvent e) => new Cue
        {
            Sound = Sfx.Tandem, Volume = 1f, Pitch = 1f, Burst = Burst.Shards, Count = 44, Trauma = 0.6f,
            HitStop = HitStop, Punch = Punch, Flash = 1f, World = true,
        };

        /// True when e is the Perfect half of a hit that chains into a Tandem in the same tick: the chaining mech's Heavy, or its EnemyHit
        /// on the chained enemy. Never true without a Tandem in the tick, so a plain Perfect keeps its own cue.
        public static bool Chained(IReadOnlyList<HlEvent> tick, in HlEvent e)
        {
            if (tick == null || e.G != Grade.Perfect || (e.Type != HlEv.Heavy && e.Type != HlEv.EnemyHit)) return false;
            for (int i = 0; i < tick.Count; i++)
            {
                var t = tick[i];
                if (t.Type != HlEv.Tandem) continue;
                if (e.Type == HlEv.Heavy && e.A == t.B) return true;
                if (e.Type == HlEv.EnemyHit && e.A == t.A && e.B == t.B) return true;
            }
            return false;
        }

        /// The chained Perfect's cue once the Tandem takes its place: the world burst stays, the sound, hold, punch, flash and shake go.
        public static Cue Absorb(Cue c) { c.Sound = Sfx.None; c.HitStop = 0f; c.Punch = 0f; c.Flash = 0f; c.Trauma = 0f; return c; }

        /// The cue this machine plays for e in its tick (what HlFeel plays).
        public static Cue CueFor(in HlEvent e, IReadOnlyList<HlEvent> tick, int local, Raid raid = null)
        {
            var c = FeelCues.For(e, local, raid);
            return Chained(tick, e) ? Absorb(c) : c;
        }

        /// The mech whose Perfect anchored the chain (the event's X2).
        public static int Anchor(in HlEvent e) => Mathf.RoundToInt(e.X2);

        /// The stamp's halves: TAN in the anchoring pilot's colour, DEM in the chaining pilot's (host orange, guest cyan).
        public static Color Left(in HlEvent e) => PartnerCard.SlotColour(Anchor(e));
        public static Color Right(in HlEvent e) => PartnerCard.SlotColour(e.B);

        /// The stamp's scale over its life (seconds since the slam), -1 once it is gone: it slams down from big, then holds. One slam,
        /// no flicker. Reduced effects: no slam, it appears at size.
        public static float StampScale(float t, bool reduced)
        {
            if (t < 0 || t > StampSlam + StampHold + StampFade) return -1f;
            if (reduced || t >= StampSlam) return StampSize;
            float k = t / StampSlam;
            return Mathf.Lerp(StampSize * 1.8f, StampSize, k * k);
        }

        public static float StampAlpha(float t) => t < 0 ? 0f : 1f - Mathf.Clamp01((t - StampSlam - StampHold) / StampFade);
    }

    // Draws the Tandem: the TANDEM stamp over the impact point (two halves, one per pilot, bigger than PERFECT, slammed once and never
    // flashing), and a thin tether through the struck enemy between the two pilots' strike points, thinning out over 0.3 s. Sound, hold,
    // punch and shake go through HlFeel with TandemCues.For. Remembers each mech's last Perfect strike from the Heavy events. View only.
    public sealed class TandemFx : MonoBehaviour
    {
        HlRunner runner;
        RectTransform stampRoot, canvasRt; Text tan, dem; Image barL, barR;
        float stampT = -1f; Vector3 stampAt;
        readonly Dictionary<int, Vector3> lastPerfect = new Dictionary<int, Vector3>();
        readonly Stack<LineRenderer> free = new Stack<LineRenderer>();
        readonly List<Tether> tethers = new List<Tether>();
        struct Tether { public LineRenderer A, B; public float T; }
        public int Plays { get; private set; }
        public int ActiveTethers => tethers.Count;
        public bool Stamping => stampT >= 0;

        public void Init(HlRunner r)
        {
            runner = r;
            var c = HlUi.Canvas("HlTandem", 9); c.transform.SetParent(transform, false);   // with the feel layer's stamp, under the HUD
            canvasRt = (RectTransform)c.transform;
            stampRoot = HlUi.Node(c.transform, "TandemStamp");
            stampRoot.anchorMin = stampRoot.anchorMax = stampRoot.pivot = new Vector2(0.5f, 0.5f); stampRoot.sizeDelta = new Vector2(520, 160);
            barL = HlUi.Img(stampRoot, "BarL", HlUi.Fill, Color.white, new Vector2(-122, -58), new Vector2(240, 14), new Vector2(0.5f, 0.5f));
            barR = HlUi.Img(stampRoot, "BarR", HlUi.Fill, Color.white, new Vector2(122, -58), new Vector2(240, 14), new Vector2(0.5f, 0.5f));
            tan = HlUi.Label(stampRoot, "TAN", TandemCues.StampFont, Color.white, new Vector2(-112, 0), new Vector2(224, 130), TextAnchor.MiddleRight, true, 5f);
            dem = HlUi.Label(stampRoot, "DEM", TandemCues.StampFont, Color.white, new Vector2(112, 0), new Vector2(224, 130), TextAnchor.MiddleLeft, true, 5f);
            stampRoot.gameObject.SetActive(false);
        }

        public void Clear()
        {
            stampT = -1f; lastPerfect.Clear();
            if (stampRoot != null) stampRoot.gameObject.SetActive(false);
            foreach (var t in tethers) Release(t);
            tethers.Clear();
        }

        // Every event, before HlFeel plays it: a Perfect heavy's tip is where that pilot struck.
        public void Note(in HlEvent e)
        {
            if (e.Type == HlEv.Heavy && e.G == Grade.Perfect) lastPerfect[e.A] = new Vector3(e.X, e.Y, e.Z);
        }

        static readonly System.Action<bool> NoOp = _ => { };

        public void Play(in HlEvent e)
        {
            Plays++;
            stampAt = new Vector3(e.X, e.Y, e.Z); stampT = 0f;
            Color l = TandemCues.Left(e), r = TandemCues.Right(e);
            tan.color = l; dem.color = r; barL.color = l; barR.color = r;
            stampRoot.localRotation = Quaternion.Euler(0, 0, -5f);
            var lane = runner != null && runner.Hud != null ? runner.Hud.Lane : null;   // P2 (DP-14): the stamp holds the centre lane like a grade
            if (lane != null) lane.Push(Ui.LaneKind.Tandem, NoOp, null, TandemCues.StampSlam + TandemCues.StampHold + TandemCues.StampFade);
            var raid = runner != null ? runner.Raid : null;
            AddTether(Strike(TandemCues.Anchor(e), raid), stampAt, Strike(e.B, raid), l, r);
        }

        Vector3 Strike(int mech, Raid raid)
        {
            if (lastPerfect.TryGetValue(mech, out var p)) return p;
            if (raid != null && mech >= 0 && mech < raid.Mechs.Count) { var m = raid.Mechs[mech]; return new Vector3(m.X, m.Y + raid.Move.EyeHeight * 0.7f, m.Z); }
            return stampAt;
        }

        void AddTether(Vector3 a, Vector3 mid, Vector3 b, Color ca, Color cb)
        {
            if (tethers.Count >= TandemCues.MaxTethers) { Release(tethers[0]); tethers.RemoveAt(0); }
            var la = Line(); Set(la, a, mid, ca);
            var lb = Line(); Set(lb, mid, b, cb);
            tethers.Add(new Tether { A = la, B = lb, T = TandemCues.TetherLife });
        }

        static void Set(LineRenderer lr, Vector3 p, Vector3 q, Color c)
        {
            lr.positionCount = 2; lr.SetPosition(0, p); lr.SetPosition(1, q);
            lr.sharedMaterial.SetColor("_Tint", c * 1.6f);
            lr.widthMultiplier = TandemCues.TetherWidth;
        }

        LineRenderer Line()
        {
            var lr = free.Count > 0 ? free.Pop() : null;
            if (lr == null)
            {
                lr = new GameObject("tandem tether").AddComponent<LineRenderer>();
                lr.transform.SetParent(transform, false); lr.shadowCastingMode = ShadowCastingMode.Off; lr.useWorldSpace = true;
                lr.sharedMaterial = InkVolumeFactory.Blob(Color.white, 1f, 0f);   // its own material: the tint is the pilot's colour
            }
            lr.gameObject.SetActive(true);
            return lr;
        }

        void Release(Tether t)
        {
            t.A.gameObject.SetActive(false); free.Push(t.A);
            t.B.gameObject.SetActive(false); free.Push(t.B);
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            for (int i = tethers.Count - 1; i >= 0; i--)
            {
                var t = tethers[i]; t.T -= dt;
                if (t.T <= 0) { Release(t); tethers.RemoveAt(i); continue; }
                float w = TandemCues.TetherWidth * t.T / TandemCues.TetherLife;
                t.A.widthMultiplier = w; t.B.widthMultiplier = w; tethers[i] = t;
            }
            if (stampT < 0 || stampRoot == null) return;
            stampT += dt;
            float s = TandemCues.StampScale(stampT, FeelSettings.Reduced);
            if (s < 0 || runner == null || runner.Cam == null) { stampT = -1f; stampRoot.gameObject.SetActive(false); return; }
            // over the impact point, kept on screen
            var vp = runner.Cam.WorldToViewportPoint(stampAt + Vector3.up * 5f);
            if (vp.z < 0) vp = new Vector3(0.5f, 0.62f, 1f);
            var size = canvasRt.rect.size;
            stampRoot.anchoredPosition = new Vector2((Mathf.Clamp(vp.x, 0.2f, 0.8f) - 0.5f) * size.x, (Mathf.Clamp(vp.y, 0.2f, 0.85f) - 0.5f) * size.y);
            stampRoot.localScale = Vector3.one * (s / TandemCues.StampSize);
            float a = TandemCues.StampAlpha(stampT);
            SetAlpha(tan, a); SetAlpha(dem, a); SetAlpha(barL, a); SetAlpha(barR, a);
            if (!stampRoot.gameObject.activeSelf) stampRoot.gameObject.SetActive(true);
        }

        static void SetAlpha(Graphic g, float a) { var c = g.color; c.a = a; g.color = c; }
    }
}
