using System.Collections.Generic;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.UI;
using PInk = Hardlight.InkKit.Ink;

namespace Hardlight.Runtime.Feel
{
    // The crew Flag on screen (GDD-D91, middle mouse; never the Ping ability, so no outline on the target, no ring, no damage text).
    // Views only (TDD-D16): reads HlRunner.Instance.Flags (FlagBoard) and the raid, writes nothing. For each flag, in the owner's colour
    // (P1 orange, P2 cyan): an inked diamond on a short stem above the point, "Enemy  84 m" over it, readable across the district;
    // off screen the diamond sits on the edge with an arrow pointing the way. It pops in with a diamond burst, dims over its last 1.5 s,
    // and fades by how it ended. A two-note radio chirp on place (none while fast-forwarding; the partner's quieter and a touch lower),
    // a single low blip when you take your own off. Hidden while the Netsight map is open: the map draws the flags as pictograms.
    // Self-starting: one host object finds HlRunner.Instance each frame, so no runner or feel file has to know about it.
    public sealed class FlagView : MonoBehaviour
    {
        const int MaxViews = 8;                  // 3 per pilot x 2, plus room for two fading out
        const float StemLen = 38f, Diamond = 54f, Lift = 30f, MapHide = 0.3f;

        sealed class PinView
        {
            public RectTransform Root, Body, Arrow, Burst, Stem; public Image Fill, BurstImg, StemImg, Dot, ArrowImg;
            public Text Words; public CanvasGroup Group; public int Metres = -1, Serial = -1; public FlagKind Kind; public float TextAt = -99f;
        }

        public static FlagView Instance { get; private set; }
        HlRunner runner; FlagBoard board; Raid seenRaid;
        Canvas canvas; RectTransform root;
        readonly FlagPins pins = new FlagPins();
        readonly List<PinView> views = new List<PinView>();
        readonly List<FlagPins.Pin> order = new List<FlagPins.Pin>(MaxViews);
        AudioSource voiceA, voiceB; AudioClip chirp, off; bool flip;
        static Sprite diamond, diamondLine, arrow, dot;
        public FlagPins Pins => pins;
        public int Drawn { get; private set; }

        public static Color Colour(int slot) => PartnerCard.SlotColour(slot);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance != null) return;
            var go = new GameObject("flag view") { hideFlags = HideFlags.HideInHierarchy };   // a bare watcher: the canvas and the voices wait for a FlagBoard
            DontDestroyOnLoad(go);
            go.AddComponent<FlagView>();
        }

        void Awake() { Instance = this; }

        /// The canvas, the chirp clips and the voices, built the first time a runner (and so a FlagBoard) exists; never in a scene without one.
        public bool Built => canvas != null;
        void Build()
        {
            if (canvas != null) return;
            canvas = HlUi.Canvas("flag view canvas", 12);       // over the HUD cards (pod arrows are 11)
            canvas.transform.SetParent(transform, false);
            Destroy(canvas.GetComponent<GraphicRaycaster>());   // nothing here takes a click
            root = (RectTransform)canvas.transform;
            chirp = HlSynth.FlagChirp(); off = HlSynth.FlagOff();
            voiceA = Voice("flag chirp a"); voiceB = Voice("flag chirp b");
        }

        void OnDestroy() { Bind(null); if (Instance == this) Instance = null; }

        AudioSource Voice(string name)
        {
            var go = new GameObject(name); go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>(); s.playOnAwake = false; s.spatialBlend = 0f; s.dopplerLevel = 0f;
            return s;
        }

        void Bind(HlRunner r)
        {
            if (board != null) { board.Placed -= OnPlaced; board.Ended -= OnEnded; }
            runner = r; board = r != null ? r.Flags : null; seenRaid = null;
            pins.Clear();
            if (board != null) { Build(); board.Placed += OnPlaced; board.Ended += OnEnded; }
        }

        int Local => runner != null ? runner.LocalIdx : 0;

        void OnPlaced(Flag f)
        {
            float now = Time.unscaledTime;
            pins.Placed(f, now);
            if (pins.Chirp(f, board.Silent, Local, now, out float vol, out float pitch)) Play(chirp, vol, pitch);
        }

        void OnEnded(Flag f, FlagEnd why)
        {
            pins.Ended(f, why, Time.unscaledTime);
            if (why == FlagEnd.Removed && f.Slot == Local && !board.Silent) Play(off, FlagPins.OffVolume, 1f);   // my own flag taken off: one low blip
        }

        void Play(AudioClip c, float vol, float pitch)
        {
            var feel = runner != null ? runner.GetComponent<HlFeel>() : null;
            float master = feel != null && feel.Audio != null ? feel.Audio.Master : HlAudio.Mixed(0.8f, HlGame.EffectsVolume);
            var s = (flip = !flip) ? voiceA : voiceB;
            s.clip = c; s.volume = Mathf.Clamp01(vol) * master; s.pitch = pitch; s.Play();
        }

        void LateUpdate()
        {
            var r = HlRunner.Instance;
            if (r != runner) Bind(r);
            if (canvas == null) return;
            if (runner == null || board == null || runner.Raid == null || runner.Cam == null) { Hide(0); return; }
            if (runner.Raid != seenRaid) { seenRaid = runner.Raid; pins.Clear(); }
            var raid = runner.Raid;
            float now = Time.unscaledTime;
            pins.Sync(board.Live, now);
            var map = runner.Net != null ? runner.Net.Map : null;
            bool shown = !runner.CameraFree && !runner.Paused && raid.State == RaidState.Playing && (runner.Hud == null || !runner.Hud.TitleShown)
                         && (map == null || map.Openness < MapHide);
            if (!shown) { Hide(0); return; }
            var cam = runner.Cam; var me = raid.Mechs[Mathf.Clamp(Local, 0, raid.Mechs.Count - 1)];
            var from = new Vector3(me.X, me.Y, me.Z);
            float k = 1f - Mathf.Exp(-30f * Time.unscaledDeltaTime), scale = Mathf.Max(0.01f, canvas.scaleFactor);
            bool reduced = FeelSettings.Reduced;
            int n = pins.Order(order, MaxViews);               // live pins first, then the fading ones: a new press is never crowded out by a fade
            for (int i = 0; i < n; i++)
            {
                var p = order[i];
                var f = p.Flag; var at = new Vector3(f.X, f.Y, f.Z);
                p.Shown = p.Placed ? Vector3.Lerp(p.Shown, at, k) : at; p.Placed = true;
                Draw(View(i), p, cam, from, now, scale, raid.Tick, reduced);
            }
            Hide(n); Drawn = n;
        }

        void Draw(PinView v, FlagPins.Pin p, Camera cam, Vector3 from, float now, float scale, int tick, bool reduced)
        {
            var f = p.Flag; var col = Colour(f.Slot);
            if (v.Serial != p.Serial || v.Kind != f.Kind) { v.Serial = p.Serial; v.Kind = f.Kind; v.Metres = -1; v.TextAt = -99f; }
            float lift = f.Kind == FlagKind.Enemy ? FlagPins.EnemyLift(Vector3.Distance(cam.transform.position, p.Shown)) : 0f;
            var sp = cam.WorldToScreenPoint(p.Shown + Vector3.up * lift);
            bool edge = FlagPins.Edge(sp, Screen.width, Screen.height, out var pos, out float angle), compact = false;
            if (!edge)
                switch (FlagPins.Fit(pos.y / scale, root.rect.height, out float top))
                {
                    case FlagPins.PinFit.Compact: compact = true; break;                                  // near the top: the diamond sits on the point, words under it
                    case FlagPins.PinFit.Edge: edge = true; angle = 90f; pos.y = top * scale; break;   // the point itself at the very top: the edge, pointing up
                }
            v.Root.anchoredPosition = pos / scale;
            v.Group.alpha = FlagPins.Alpha(p, now, f.TicksLeft(tick));
            float s = FlagPins.Scale(p, now, reduced) * (edge ? 0.82f : 1f);
            v.Body.localScale = Vector3.one * s;
            v.Fill.color = col;
            // on screen: the diamond rides a stem above the point; on the edge: the diamond sits on the edge, the arrow points out
            v.Stem.gameObject.SetActive(!edge && !compact); v.Dot.gameObject.SetActive(!edge && !compact); v.Arrow.gameObject.SetActive(edge);
            Vector2 body;
            if (edge)
            {
                var dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
                body = Vector2.zero;
                v.Arrow.anchoredPosition = dir * (Diamond * 0.5f * s + 18f);
                v.Arrow.localRotation = Quaternion.Euler(0, 0, angle);
                v.ArrowImg.color = col;
                v.Words.rectTransform.anchoredPosition = -dir * 70f + new Vector2(0, dir.y > 0.5f ? -8f : 0f);   // the words sit on the centre side
            }
            else if (compact)
            {
                body = Vector2.zero;
                v.Words.rectTransform.anchoredPosition = new Vector2(0, -(Diamond * 0.5f * s + 26f));
            }
            else
            {
                body = new Vector2(0, StemLen + Diamond * 0.5f);
                v.StemImg.color = col;
                v.Words.rectTransform.anchoredPosition = body + new Vector2(0, Diamond * 0.5f * s + Lift - 6f);
            }
            v.Body.anchoredPosition = body;
            float b = FlagPins.Burst(p, now, reduced, out float bs);
            v.Burst.gameObject.SetActive(b > 0f);
            if (b > 0f) { v.Burst.anchoredPosition = body; v.Burst.localScale = Vector3.one * bs; var bc = col; bc.a = b; v.BurstImg.color = bc; }
            int m = FlagPins.Metres(Vector3.Distance(from, p.Shown));
            if (m != v.Metres && (v.Metres < 0 || now - v.TextAt >= FlagPins.TextGap)) { v.Metres = m; v.TextAt = now; v.Words.text = f.Label + "  <color=#f4ecdc>" + m + " m</color>"; }
            v.Words.color = col;
        }

        PinView View(int i)
        {
            while (views.Count <= i) views.Add(Make());
            var v = views[i];
            if (!v.Root.gameObject.activeSelf) v.Root.gameObject.SetActive(true);
            return v;
        }

        void Hide(int from)
        {
            for (int i = from; i < views.Count; i++) if (views[i].Root.gameObject.activeSelf) { views[i].Root.gameObject.SetActive(false); views[i].Serial = -1; }
            if (from == 0) Drawn = 0;
        }

        PinView Make()
        {
            var v = new PinView();
            var go = new GameObject("flag", typeof(RectTransform), typeof(CanvasGroup)); go.transform.SetParent(root, false);
            v.Root = (RectTransform)go.transform; v.Root.anchorMin = v.Root.anchorMax = Vector2.zero; v.Root.sizeDelta = Vector2.zero;
            v.Group = go.GetComponent<CanvasGroup>(); v.Group.blocksRaycasts = false; v.Group.interactable = false;
            // the stem: an ink line with the owner's colour down its middle, from the point up to the diamond
            v.Stem = Rect(v.Root, "stem", null, PInk.Ink0, new Vector2(0, 0), new Vector2(7, StemLen), new Vector2(0.5f, 0));
            v.StemImg = Rect(v.Stem, "line", null, Color.white, new Vector2(0, 1), new Vector2(3, StemLen - 2), new Vector2(0.5f, 0)).GetComponent<Image>();
            v.Dot = Rect(v.Root, "dot", Dot(), Color.white, Vector2.zero, new Vector2(14, 14), new Vector2(0.5f, 0.5f)).GetComponent<Image>();
            v.Burst = Rect(v.Root, "burst", DiamondLine(), Color.white, Vector2.zero, new Vector2(Diamond, Diamond), new Vector2(0.5f, 0.5f));
            v.BurstImg = v.Burst.GetComponent<Image>();
            v.Body = Rect(v.Root, "diamond", DiamondSprite(), Color.white, Vector2.zero, new Vector2(Diamond, Diamond), new Vector2(0.5f, 0.5f));
            v.Fill = v.Body.GetComponent<Image>();
            v.Arrow = Rect(v.Root, "arrow", Arrow(), Color.white, Vector2.zero, new Vector2(44, 44), new Vector2(0.5f, 0.5f));
            v.ArrowImg = v.Arrow.GetComponent<Image>();
            v.Words = HlUi.Label(v.Root, "", 34, Color.white, Vector2.zero, new Vector2(320, 44), TextAnchor.MiddleCenter, true, 2.5f);
            v.Words.horizontalOverflow = HorizontalWrapMode.Overflow;
            return v;
        }

        static RectTransform Rect(Transform parent, string name, Sprite s, Color c, Vector2 pos, Vector2 size, Vector2 pivot)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image)); go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform; rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = pivot; rt.anchoredPosition = pos; rt.sizeDelta = size;
            var img = go.GetComponent<Image>(); img.sprite = s; img.color = c; img.raycastTarget = false;
            return rt;
        }

        // ---- the sprites, drawn once in code as signed distances (white fill takes the tint, ink outline): no art files

        /// The flag diamond: a white fill with an ink outline and an ink pip in the middle. NetsightScreen uses it too.
        public static Sprite DiamondSprite() => diamond != null ? diamond : diamond = Draw("flag diamond", 96,
            (x, y) => Mathf.Abs(x) + Mathf.Abs(y) * 0.86f - 0.78f, (x, y) => Mathf.Sqrt(x * x + y * y) - 0.13f, 0.14f);
        static Sprite DiamondLine() => diamondLine != null ? diamondLine : diamondLine = Draw("flag burst", 96,
            (x, y) => Mathf.Abs(Mathf.Abs(x) + Mathf.Abs(y) * 0.86f - 0.8f) - 0.05f, null, 0f);
        static Sprite Arrow() => arrow != null ? arrow : arrow = Draw("flag arrow", 64,
            (x, y) => Mathf.Max(-x - 0.55f, Mathf.Max(x * 0.5f + Mathf.Abs(y) - 0.4f, -0.8f)), null, 0.16f);
        static Sprite Dot() => dot != null ? dot : dot = Draw("flag dot", 32, (x, y) => Mathf.Sqrt(x * x + y * y) - 0.6f, null, 0.25f);

        static Sprite Draw(string name, int size, System.Func<float, float, float> shape, System.Func<float, float, float> detail, float outline)
        {
            var px = new Color32[size * size]; float aa = 2.2f / size; var ink = (Color32)PInk.Ink0;
            for (int j = 0; j < size; j++)
                for (int i = 0; i < size; i++)
                {
                    float x = (i + 0.5f) / size * 2f - 1f, y = (j + 0.5f) / size * 2f - 1f, d = shape(x, y);
                    float inside = Mathf.Clamp01(0.5f - d / aa), edge = Mathf.Clamp01(0.5f - (d - outline) / aa);
                    float det = detail == null ? 0f : Mathf.Clamp01(0.5f - detail(x, y) / aa) * inside;
                    float k = Mathf.Max(edge - inside, det);
                    byte v = (byte)(255 * (1f - k));
                    px[j * size + i] = new Color32((byte)(v + ink.r * k), (byte)(v + ink.g * k), (byte)(v + ink.b * k), (byte)(255 * Mathf.Max(inside, edge)));
                }
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            tex.SetPixels32(px); tex.Apply(false, false);
            return Sprite.Create(tex, new UnityEngine.Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }
    }

    // The bookkeeping behind FlagView (crew Flag, GDD-D91; never the Ping ability): one pin per flag Serial, so an echo and its frame copy
    // stay one marker; a pin that leaves the board fades by how it ended; the chirp rule (none while the board is Silent, the partner's
    // quieter and a touch lower, never more than one in 0.12 s). Pure numbers and lists, no GameObjects: the EditMode tests read it.
    public sealed class FlagPins
    {
        public const float PopTime = 0.22f, BurstTime = 0.36f, DimTime = 1.5f, DimTo = 0.55f;
        public const float ChirpMine = 0.42f, ChirpPartner = 0.26f, PitchPartner = 0.94f, ChirpGap = 0.12f, OffVolume = 0.22f;
        public const float EdgeMargin = 92f;
        public const float PinHeight = 168f, CompactHeight = 60f, TextGap = 0.1f;   // compact: the diamond on the point (half of it and a margin)
        public const float Lift = 3.5f, LiftNear = 0.3f, LiftFull = 60f;   // canvas px from the point to the top of the words (stem 38, diamond 54, lift 30, words 44 / 2 + a little)   // px at 1080 p from the screen edge: inside the pod arrows' ring (190) so the two never sit on each other

        public sealed class Pin
        {
            public int Serial; public Flag Flag;
            public float Born, EndAt = -1f, EndLen;
            public FlagEnd Why;
            public bool Fresh;                  // came in on Placed (a live press): it gets the burst; one Sync found (a fast-forward) does not
            public Vector3 Shown; public bool Placed;   // the drawn point, eased toward the flag's (the flag steps at 60 Hz)
            public int Slot;                    // the view pool slot FlagView drew it in (-1 none)
            public bool Ending => EndAt >= 0f;
        }

        readonly List<Pin> pins = new List<Pin>();
        float lastChirp = -99f;
        public IReadOnlyList<Pin> Pins => pins;
        public int Count => pins.Count;

        public Pin Find(int serial) { for (int i = 0; i < pins.Count; i++) if (pins[i].Serial == serial) return pins[i]; return null; }

        public void Clear() { pins.Clear(); lastChirp = -99f; }

        /// The pins to draw this frame, at most max: every live pin (oldest first) before any fading one, so a new press always shows
        /// with its burst even while older flags fade. Fills into (cleared first, no allocation) and returns the count.
        public int Order(List<Pin> into, int max)
        {
            into.Clear();
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < pins.Count && into.Count < max; i++)
                    if (pins[i].Ending == (pass == 1)) into.Add(pins[i]);
            return into.Count;
        }

        /// A flag was placed (the board's Placed event): a fresh pin with the pop and the burst. A second call for the same Serial does nothing.
        public Pin Placed(Flag f, float now)
        {
            var p = Find(f.Serial);
            if (p != null) { if (p.Ending) p.EndAt = -1f; p.Flag = f; return p; }
            p = New(f, now); p.Fresh = true;
            return p;
        }

        /// A flag left the board (the board's Ended event): its pin fades for FadeFor(why).
        public void Ended(Flag f, FlagEnd why, float now)
        {
            var p = Find(f.Serial);
            if (p == null || p.Ending) return;
            p.EndAt = now; p.Why = why; p.EndLen = FadeFor(why);
        }

        /// Each frame, against the board's Live list: a pin for every live flag (keyed on Serial; one an echo hid and then gave back
        /// revives), a quick fade for a pin whose flag went without an Ended (a Clear), and finished fades dropped. Returns how many dropped.
        public int Sync(IReadOnlyList<Flag> live, float now)
        {
            for (int i = 0; i < live.Count; i++)
            {
                var f = live[i];
                var p = Find(f.Serial);
                if (p == null) p = New(f, now);
                else if (p.Ending) p.EndAt = -1f;
                p.Flag = f;
            }
            for (int i = 0; i < pins.Count; i++)
            {
                var p = pins[i];
                if (p.Ending || Has(live, p.Serial)) continue;
                p.EndAt = now; p.Why = FlagEnd.Removed; p.EndLen = FadeFor(FlagEnd.Removed);
            }
            int dropped = 0;
            for (int i = pins.Count - 1; i >= 0; i--)
                if (pins[i].Ending && now - pins[i].EndAt >= pins[i].EndLen) { pins.RemoveAt(i); dropped++; }
            return dropped;
        }

        Pin New(Flag f, float now)
        {
            var p = new Pin { Serial = f.Serial, Flag = f, Born = now, Slot = -1 };
            pins.Add(p);
            return p;
        }

        static bool Has(IReadOnlyList<Flag> live, int serial) { for (int i = 0; i < live.Count; i++) if (live[i].Serial == serial) return true; return false; }

        // ---- timing

        /// How long a pin takes to go: the kill or the take pops it (0.3 s), the time running out fades it (0.3 s), a re-flag or the
        /// 4th flag snaps it off (0.14 s, 0.18 s), an echo the frame never confirmed just goes (0.1 s).
        public static float FadeFor(FlagEnd why)
        {
            switch (why)
            {
                case FlagEnd.Expired: return 0.3f;
                case FlagEnd.TargetGone: return 0.3f;
                case FlagEnd.Replaced: return 0.18f;
                case FlagEnd.Lost: return 0.1f;
                default: return 0.14f;
            }
        }

        static float OutBack(float x) { x = Mathf.Clamp01(x) - 1f; return 1f + 2.4f * x * x * x + 1.4f * x * x; }

        /// Scale of the marker: an overshooting pop in over 0.22 s (a plain 0.1 s grow with reduced effects), then 1; going away it
        /// shrinks, except a flag whose target died or was taken, which swells a little as it fades (it got done).
        public static float Scale(Pin p, float now, bool reduced)
        {
            float age = now - p.Born;
            float s = reduced ? Mathf.Lerp(0.6f, 1f, Mathf.Clamp01(age / 0.1f)) : (age >= PopTime ? 1f : Mathf.Max(0.01f, OutBack(age / PopTime)));
            if (!p.Ending) return s;
            float k = Mathf.Clamp01((now - p.EndAt) / Mathf.Max(0.01f, p.EndLen));
            return p.Why == FlagEnd.TargetGone && !reduced ? s * (1f + 0.35f * k) : s * (1f - 0.6f * k);
        }

        /// Opacity: full, easing down to 0.55 over the last 1.5 s of its 8 s (no blink), then to 0 as it goes.
        public static float Alpha(Pin p, float now, int ticksLeft)
        {
            float left = ticksLeft / 60f;
            float a = left >= DimTime ? 1f : Mathf.Lerp(DimTo, 1f, Mathf.Clamp01(left / DimTime));
            if (p.Ending) a *= 1f - Mathf.Clamp01((now - p.EndAt) / Mathf.Max(0.01f, p.EndLen));
            return a;
        }

        /// The place burst: a diamond outline growing from 1x to 2.4x and fading over 0.36 s. 0 = none (not fresh, reduced effects, done).
        public static float Burst(Pin p, float now, bool reduced, out float scale)
        {
            float k = (now - p.Born) / BurstTime;
            scale = 1f + 1.4f * Mathf.Clamp01(k);
            if (!p.Fresh || reduced || k >= 1f || k < 0f) return 0f;
            return 0.9f * (1f - k) * (1f - k);
        }

        // ---- the chirp

        /// Chirp loudness for a placed flag: none while fast-forwarding (Silent), mine 0.42, the partner's 0.26.
        public static float ChirpVolume(bool silent, int slot, int local) => silent ? 0f : slot == local ? ChirpMine : ChirpPartner;

        /// Whether to chirp now, and how: Silent never; at most one chirp in ChirpGap (a burst of flags is one chirp, never a machine gun).
        public bool Chirp(Flag f, bool silent, int local, float now, out float volume, out float pitch)
        {
            volume = ChirpVolume(silent, f.Slot, local);
            pitch = f.Slot == local ? 1f : PitchPartner;
            if (volume <= 0f || now - lastChirp < ChirpGap) { volume = 0f; return false; }
            lastChirp = now;
            return true;
        }

        // ---- the edge arrow

        public enum PinFit { Full, Compact, Edge }

        /// How an on-screen pin fits under the top of the canvas: the full pin (stem, diamond, words: PinHeight) when there is room; else
        /// the compact pin (the diamond on the point, words under it) while the point itself is CompactHeight under the top, so a near
        /// target keeps its flag on it; else the edge mode, EdgeMargin down, pointing up (clamped is that height).
        public static PinFit Fit(float y, float canvasH, out float clamped)
        {
            clamped = y;
            if (y + PinHeight <= canvasH) return PinFit.Full;
            if (y + CompactHeight <= canvasH) return PinFit.Compact;
            clamped = Mathf.Min(y, canvasH - EdgeMargin);
            return PinFit.Edge;
        }

        /// How far over an enemy's centre its flag stands: 3.5 m from 60 m out, down to 30 % of it close in (a near body fills the
        /// screen, and a full lift would push the pin off its target).
        public static float EnemyLift(float distance) => Lift * Mathf.Clamp(distance / LiftFull, LiftNear, 1f);

        /// The distance the words show: whole metres to 100 m, then to 5 m (the text changes less while the mech runs).
        public static int Metres(float d) => d < 100f ? Mathf.RoundToInt(d) : Mathf.RoundToInt(d / 5f) * 5;

        /// An off-screen flag's place on the screen edge (EdgeMargin in from it, above the hand cards, below the P1 panel) and the arrow's
        /// angle in degrees (0 = right). A flag behind the camera points the way to turn. False when the flag is on screen (no arrow).
        public static bool Edge(Vector3 screen, float w, float h, out Vector2 pos, out float angle) =>
            PodWatch.EdgeArrow(screen, w, h, EdgeMargin * h / 1080f, out pos, out angle);
    }
}
