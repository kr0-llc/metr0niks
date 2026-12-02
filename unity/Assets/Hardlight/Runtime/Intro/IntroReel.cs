using System;
using System.Collections.Generic;
using Hardlight.Runtime.Ui;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using PInk = Hardlight.InkKit.Ink;

namespace Hardlight.Runtime.Intro
{
    public enum IntroBeat { Crowd, Visor, Dose, Watch, Intercept, Done }

    /// The reel's clock (pure): four scenes of the city, then the Krew's signal breaking in. A press ends the beat on screen, one beat a
    /// press; nothing skips the reel (GDD-D249).
    public sealed class IntroMachine
    {
        public static readonly float[] Times = { 4.6f, 4.2f, 4.8f, 4.8f, 1.8f };
        public static float Total { get { float s = 0f; foreach (var t in Times) s += t; return s; } }
        public IntroBeat Beat { get; private set; } = IntroBeat.Done;
        public float T { get; private set; }
        public bool Running => Beat != IntroBeat.Done;
        public float Length => Running ? Times[(int)Beat] : 0f;
        public void Start() { Beat = IntroBeat.Crowd; T = 0f; }
        /// True when the beat changed this tick.
        public bool Tick(float dt)
        {
            if (!Running) return false;
            T += dt;
            if (T < Times[(int)Beat]) return false;
            Beat++; T = 0f; return true;
        }
        /// The beat on screen ends at the next tick.
        public void Hurry() { if (Running) T = Mathf.Max(T, Times[(int)Beat]); }
    }

    // NEW CAMPAIGN's intro reel (kr0 2026-12-02): the Metr0niks world before the Krew calls. Grey citizens bowed over their phones in the
    // rain under State billboards; bays of people who never take their VR visors off; a queue at a megacorp kiosk under the EMOTION CONTROL
    // ad, each leaving with a pastel pill and a soft glow (shown as product, never as drug use on screen); the State's eye sweeping the crowd
    // and locking a reticle on every head. Then the picture tears (the brand glitch, GlitchFx) and the Krew's signal breaks in; the reel
    // hands over to Dz33's transmission. Drawn in code over canon ad art (ASSET-107 cuts in Resources/Ui/Intro), cel flat with ink rims.
    // Captions are drafts in the State-vs-Krew voice (the lore writer owns them). View only.
    public sealed class IntroReel : MonoBehaviour
    {
        /// Over the transmission canvas (90): its black waits under the reel, and the window glitches in when the reel lets go.
        public const int Order = 95;
        public const float CaptionCps = 34f;
        public static readonly string[] Captions =
        {
            "IN THIS CITY, NOBODY LOOKS UP.",
            "SOME NEVER TAKE THE VISOR OFF.",
            "THE REST BUY THEIR CALM, ONE DOSE AT A TIME.",
            "AND THE STATE WATCHES EVERY ONE OF THEM.",
            "",
        };
        public const string SignalWords = "SIGNAL INTERCEPTED · KREW CHANNEL";

        static readonly Color Grey0 = PInk.Hex("6d7079"), Grey1 = PInk.Hex("878a93"), Grey2 = PInk.Hex("a3a5ac"), Night = PInk.Hex("15171f"),
            Tower = PInk.Hex("23262e"), Sodium = PInk.Hex("ffb35c"), MegaCyan = PInk.Hex("38e1ff"), MegaMagenta = PInk.Hex("d23cff"),
            StateRed = PInk.Hex("e0283c"), Cream = PInk.Hex("f4ecdc");

        readonly IntroMachine machine = new IntroMachine();
        RectTransform root, stage, captionBox; Text caption, signal; Image black;
        readonly RectTransform[] scenes = new RectTransform[4];
        readonly List<Action<float>> posers = new List<Action<float>>();
        readonly List<Image> noise = new List<Image>();
        Action done; IntroBeat shown = IntroBeat.Done; int pressFrame = -1;

        public IntroBeat Beat => machine.Beat;
        public bool Running => machine.Running;
        public string Caption => caption != null ? caption.text : "";
        public RectTransform Stage => stage;

        public static IntroReel Create(Transform parent)
        {
            var c = HlUi.Canvas("HlIntroReel", Order); if (parent != null) c.transform.SetParent(parent, false);
            var r = c.gameObject.AddComponent<IntroReel>(); r.Build(); c.gameObject.SetActive(false);
            return r;
        }

        /// Plays the reel from its first scene; done runs once when the Krew's signal has broken in (the reel is gone by then).
        public void Play(Action onDone)
        {
            done = onDone; gameObject.SetActive(true);
            machine.Start(); shown = IntroBeat.Done; ShowBeat();
        }

        // ---- building

        void Build()
        {
            root = HlUi.Node(transform, "Reel");
            var bg = HlUi.Img(root, "Back", null, Color.black, Vector2.zero, new Vector2(4000, 3000), new Vector2(0.5f, 0.5f)); bg.raycastTarget = true;   // nothing under the reel takes a click
            stage = HlUi.Node(root, "Stage");
            scenes[0] = BuildCrowd(); scenes[1] = BuildVisor(); scenes[2] = BuildDose(); scenes[3] = BuildWatch();
            black = HlUi.Img(root, "Static", null, Color.black, Vector2.zero, new Vector2(4000, 3000), new Vector2(0.5f, 0.5f));
            for (int i = 0; i < 14; i++) noise.Add(HlUi.Img(black.rectTransform, "Noise", null, Color.white, Vector2.zero, new Vector2(2400, 6), new Vector2(0.5f, 0.5f)));
            signal = HlUi.Label(black.rectTransform, SignalWords, 44, PInk.Pink, Vector2.zero, new Vector2(1400, 80), TextAnchor.MiddleCenter, true, 2f);
            black.gameObject.SetActive(false);
            captionBox = HlUi.Img(root, "CaptionBox", null, new Color(0.03f, 0.03f, 0.05f, 0.86f), new Vector2(0, -440), new Vector2(1400, 96), new Vector2(0.5f, 0.5f)).rectTransform;
            HlUi.Img(captionBox, "Rule", null, PInk.Pink, new Vector2(-700 + 4, 0), new Vector2(8, 96), new Vector2(0.5f, 0.5f));
            caption = HlUi.Label(captionBox, "", 46, Cream, new Vector2(10, 0), new Vector2(1340, 90), TextAnchor.MiddleCenter, true, 2f);
            for (int i = 0; i < 4; i++)   // the pink corner brackets of every Metr0niks screen
            {
                var s = new Vector2(i % 2 == 0 ? -1 : 1, i < 2 ? 1 : -1); var p = new Vector2(s.x * 920, s.y * 500);
                HlUi.Img(root, "Bracket", null, PInk.Pink, p + new Vector2(-s.x * 16, 0), new Vector2(36, 6), new Vector2(0.5f, 0.5f));
                HlUi.Img(root, "Bracket", null, PInk.Pink, p + new Vector2(0, -s.y * 16), new Vector2(6, 36), new Vector2(0.5f, 0.5f));
            }
        }

        RectTransform Scene(string name) { var s = HlUi.Node(stage, name); s.gameObject.SetActive(false); return s; }

        static Image Box(Transform p, string name, Color c, Vector2 pos, Vector2 size, Sprite s = null) => HlUi.Img(p, name, s, c, pos, size, new Vector2(0.5f, 0.5f));

        /// A canon ad on a board: the art in a black ink frame (or a plain board when the art is missing).
        static RectTransform Board(Transform p, string art, Vector2 pos, Vector2 size)
        {
            var frame = Box(p, "Board", PInk.Ink0, pos, size + new Vector2(16, 16)).rectTransform;
            var go = new GameObject("Art", typeof(RectTransform), typeof(RawImage)); go.transform.SetParent(frame, false);
            var r = (RectTransform)go.transform; r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f); r.sizeDelta = size;
            var img = go.GetComponent<RawImage>(); img.raycastTarget = false;
            img.texture = Resources.Load<Texture2D>("Ui/Intro/" + art);
            if (img.texture == null) img.color = StateRed;
            return frame;
        }

        /// The far towers: dark blocks along the horizon with a few lit windows (seeded, the same every time).
        static void Skyline(Transform p, int seed, float foot, Color tower, Color window)
        {
            var rnd = new System.Random(seed);
            for (float x = -1150f; x < 1150f;)
            {
                float w = 110f + (float)rnd.NextDouble() * 140f, h = 260f + (float)rnd.NextDouble() * 480f;
                var b = Box(p, "Tower", tower, new Vector2(x + w / 2f, foot + h / 2f), new Vector2(w - 8f, h));
                int lit = rnd.Next(2, 10);
                for (int i = 0; i < lit; i++)
                {
                    float wx = ((float)rnd.NextDouble() - 0.5f) * (w - 30f), wy = ((float)rnd.NextDouble() - 0.5f) * (h - 40f);
                    var c = window; c.a = 0.35f + 0.5f * (float)rnd.NextDouble();
                    Box(b.rectTransform, "Window", c, new Vector2(wx, wy), new Vector2(8, 11));
                }
                x += w;
            }
        }

        /// A citizen: the figure, tinted grey, feet at pos (its pivot is the sprite centre, so it sits half its height up).
        static Image Citizen(Transform p, Sprite s, Color c, Vector2 feet, float scale)
        {
            var size = new Vector2(s.rect.width, s.rect.height) * 1.6f * scale;
            return Box(p, "Citizen", c, feet + new Vector2(0, size.y / 2f), size, s);
        }

        /// A child of a figure at a point of its sprite (0..1 across, 0..1 up).
        static Image On(Image fig, string name, Sprite s, Color c, Vector2 at, Vector2 size)
        {
            var r = fig.rectTransform.rect.size;
            return Box(fig.rectTransform, name, c, new Vector2((at.x - 0.5f) * r.x, (at.y - 0.5f) * r.y), size, s);
        }

        // ---- scene 1: the crowd on their phones, in the rain, under the State's boards

        RectTransform BuildCrowd()
        {
            var s = Scene("Crowd");
            Box(s, "Sky", PInk.Hex("4a5160"), Vector2.zero, new Vector2(2400, 1200), IntroArt.Sky);
            Skyline(s, 11, -260f, Tower, Sodium);
            Board(s, "state-smile", new Vector2(520, 250), new Vector2(520, 260));
            Board(s, "state-faces", new Vector2(-520, 300), new Vector2(560, 140));
            Box(s, "Street", PInk.Hex("2b2e36"), new Vector2(0, -420), new Vector2(2400, 340));
            var walkers = new List<(Image fig, float x0, float v, float y, float ph)>();
            var rnd = new System.Random(5);
            (Color c, float y, float k, int n)[] rows = { (Grey0, -250f, 0.55f, 14), (Grey1, -320f, 0.78f, 10), (Grey2, -420f, 1.05f, 6) };
            foreach (var row in rows)
                for (int i = 0; i < row.n; i++)
                {
                    float x0 = -1050f + 2100f * (i + (float)rnd.NextDouble() * 0.6f) / row.n, v = (rnd.Next(2) == 0 ? -1f : 1f) * (18f + 22f * (float)rnd.NextDouble()) * row.k;
                    var f = Citizen(s, IntroArt.Phone, row.c, new Vector2(x0, row.y), row.k);
                    if (v < 0f) f.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
                    On(f, "Face", IntroArt.Glow, new Color(MegaCyan.r, MegaCyan.g, MegaCyan.b, 0.45f), IntroArt.PhoneFace, new Vector2(46, 46) * row.k);
                    On(f, "Phone", null, MegaCyan, IntroArt.PhoneAt, new Vector2(9, 13) * row.k);
                    walkers.Add((f, x0, v, row.y, (float)rnd.NextDouble() * 6f));
                }
            var rain = new List<(Image img, float x, float y0, float v)>();
            for (int i = 0; i < 60; i++)
            {
                var r = Box(s, "Rain", new Color(0.75f, 0.82f, 0.9f, 0.18f), Vector2.zero, new Vector2(2, 34 + rnd.Next(30)));
                r.rectTransform.localEulerAngles = new Vector3(0, 0, -12f);
                rain.Add((r, -1000f + 2000f * (float)rnd.NextDouble(), 1200f * (float)rnd.NextDouble(), 900f + 500f * (float)rnd.NextDouble()));
            }
            posers.Add(t =>
            {
                s.anchoredPosition = new Vector2(Mathf.Lerp(30f, -30f, t / IntroMachine.Times[0]), 0f);
                foreach (var w in walkers)
                {
                    float x = Wrap(w.x0 + w.v * t, -1100f, 1100f), bob = Mathf.Abs(Mathf.Sin(t * 3.4f + w.ph)) * 3f;
                    var r = w.fig.rectTransform; r.anchoredPosition = new Vector2(x, w.y + r.sizeDelta.y / 2f + bob);
                }
                foreach (var d in rain) d.img.rectTransform.anchoredPosition = new Vector2(d.x + Mathf.Repeat(d.y0 + d.v * t, 1200f) * 0.2f, 600f - Mathf.Repeat(d.y0 + d.v * t, 1200f));
            });
            return s;
        }

        // ---- scene 2: the bays where people live in VR

        RectTransform BuildVisor()
        {
            var s = Scene("Visor");
            Box(s, "Room", Night, Vector2.zero, new Vector2(2400, 1400));
            var visors = new List<(Image visor, Image halo, float ph)>();
            for (int row = 0; row < 2; row++)
                for (int col = 0; col < 4; col++)
                {
                    var at = new Vector2(-660f + col * 440f, 150f - row * 340f);
                    var bay = Box(s, "Bay", PInk.Hex("232734"), at, new Vector2(400, 310));
                    Box(bay.rectTransform, "Rim", PInk.Ink0, new Vector2(0, -150), new Vector2(400, 10));
                    var halo = Box(bay.rectTransform, "Halo", MegaCyan, new Vector2(-30, 40), new Vector2(300, 260), IntroArt.Glow);
                    var fig = Citizen(bay.rectTransform, IntroArt.Seated, Grey1, new Vector2(-10, -145), 1.15f);
                    On(fig, "Cable", null, PInk.Hex("0c0d12"), IntroArt.SeatedHead + new Vector2(0f, 0.55f), new Vector2(4, 120));
                    var visor = On(fig, "Visor", null, MegaCyan, IntroArt.SeatedHead + new Vector2(0.06f, 0.0f), new Vector2(30, 11));
                    visors.Add((visor, halo, row * 1.7f + col * 0.9f));
                }
            posers.Add(t =>
            {
                float k = Mathf.Lerp(1f, 1.07f, t / IntroMachine.Times[1]); s.localScale = new Vector3(k, k, 1f);
                foreach (var v in visors)
                {
                    float u = 0.5f + 0.5f * Mathf.Sin(t * 2.3f + v.ph);
                    bool flick = Mathf.Repeat(t * 7f + v.ph * 3f, 1f) < 0.08f;   // a cut in the feed, now and then
                    var c = Color.Lerp(MegaCyan, MegaMagenta, u); v.visor.color = flick ? Cream : c;
                    c.a = flick ? 0.55f : 0.22f + 0.12f * u; v.halo.color = c;
                }
            });
            return s;
        }

        // ---- scene 3: the megacorp's kiosk under EMOTION CONTROL

        public const int Queue = 5;
        public const float ServeFirst = 0.5f, ServeGap = 0.85f, Shuffle = 0.35f;
        /// When the i-th citizen in the queue is served at the kiosk.
        public static float ServedAt(int i) => ServeFirst + i * ServeGap;

        RectTransform BuildDose()
        {
            var s = Scene("Dose");
            Box(s, "Sky", PInk.Hex("262838"), Vector2.zero, new Vector2(2400, 1200), IntroArt.Sky);
            Skyline(s, 23, -230f, PInk.Hex("1b1d27"), MegaCyan);
            Box(s, "BoardGlow", new Color(MegaMagenta.r, MegaMagenta.g, MegaMagenta.b, 0.3f), new Vector2(0, 250), new Vector2(1100, 600), IntroArt.Glow);
            Board(s, "mega-pills", new Vector2(0, 250), new Vector2(760, 380));
            Box(s, "Street", PInk.Hex("1d2029"), new Vector2(0, -420), new Vector2(2400, 340));
            var kioskAt = new Vector2(-260, -250);
            var kiosk = Box(s, "Kiosk", PInk.Hex("2b3040"), kioskAt + new Vector2(0, 150), new Vector2(200, 300));
            Box(kiosk.rectTransform, "Rim", MegaCyan, new Vector2(0, 146), new Vector2(200, 8));
            Box(kiosk.rectTransform, "Screen", new Color(MegaCyan.r, MegaCyan.g, MegaCyan.b, 0.8f), new Vector2(0, 70), new Vector2(150, 90));
            Box(kiosk.rectTransform, "Slot", MegaMagenta, new Vector2(0, -30), new Vector2(90, 12));
            var pill = Box(s, "Pill", PInk.Hex("ffd1ec"), Vector2.zero, new Vector2(32, 14), IntroArt.Pill);
            Color[] pastel = { PInk.Hex("ffd1ec"), PInk.Hex("c9f6ff"), PInk.Hex("e6d4ff"), PInk.Hex("d9ffe9"), PInk.Hex("fff1c4") };
            var people = new (Image fig, Image glow)[Queue];
            for (int i = 0; i < Queue; i++)
            {
                var f = Citizen(s, IntroArt.Standing, i % 2 == 0 ? Grey1 : Grey2, Vector2.zero, 1f);
                var g = On(f, "Calm", IntroArt.Glow, new Color(0, 0, 0, 0), IntroArt.StandingChest, new Vector2(90, 90));
                people[i] = (f, g);
            }
            posers.Add(t =>
            {
                float served = 0f; for (int j = 0; j < Queue; j++) served += Mathf.Clamp01((t - ServedAt(j)) / Shuffle);
                for (int i = 0; i < Queue; i++)
                {
                    var (f, g) = people[i]; var r = f.rectTransform; float at = ServedAt(i), x, rot = 0f;
                    if (t < at) x = kioskAt.x + 150f + Mathf.Max(0f, i - served) * 100f;   // waiting their turn, shuffling up as each is served
                    else
                    {
                        float away = t - at;
                        x = kioskAt.x + 150f - away * 150f;   // served: walks off past the kiosk, swaying, a soft pastel calm in the chest
                        rot = Mathf.Sin(away * 2.6f + i) * 4f;
                        var c = pastel[i % pastel.Length]; c.a = Mathf.Clamp01(away * 2f) * (0.45f + 0.15f * Mathf.Sin(away * 5f)); g.color = c;
                    }
                    if (t < at) g.color = new Color(0, 0, 0, 0);
                    r.anchoredPosition = new Vector2(x, kioskAt.y + r.sizeDelta.y / 2f); r.localEulerAngles = new Vector3(0, 0, rot);
                }
                int last = -1; for (int j = 0; j < Queue; j++) if (t >= ServedAt(j)) last = j;
                float since = last >= 0 ? t - ServedAt(last) : 99f;
                pill.enabled = since < 0.32f;
                if (pill.enabled) { pill.color = pastel[last % pastel.Length]; pill.rectTransform.anchoredPosition = kioskAt + new Vector2(0, 112f - since * 140f); }
            });
            return s;
        }

        // ---- scene 4: the State's eye over the crowd, a reticle on every head

        public const int Watched = 9;
        public const float SweepFrom = -38f, SweepTo = 38f;
        static readonly Vector2 EyeAt = new Vector2(0, 300);

        RectTransform BuildWatch()
        {
            var s = Scene("Watch");
            Box(s, "Sky", PInk.Hex("3a1d24"), Vector2.zero, new Vector2(2400, 1200), IntroArt.Sky);
            Skyline(s, 37, -250f, PInk.Hex("1c1215"), Sodium);
            Box(s, "EyeGlow", new Color(StateRed.r, StateRed.g, StateRed.b, 0.35f), EyeAt, new Vector2(900, 900), IntroArt.Glow);
            Board(s, "state-eye", EyeAt, new Vector2(400, 400));
            Box(s, "Street", PInk.Hex("231c20"), new Vector2(0, -420), new Vector2(2400, 340));
            var beam = Box(s, "Beam", new Color(StateRed.r, StateRed.g, StateRed.b, 0.85f), EyeAt + new Vector2(0, -150), new Vector2(560, 800), IntroArt.Beam);
            beam.rectTransform.pivot = new Vector2(0.5f, 1f);
            var marks = new (Image fig, Image ret, Text id, float ang)[Watched];
            var rnd = new System.Random(9);
            for (int i = 0; i < Watched; i++)
            {
                float x = -840f + 1680f * (i + 0.5f) / Watched + (float)(rnd.NextDouble() - 0.5) * 60f;
                bool phone = i % 3 != 1;
                var f = Citizen(s, phone ? IntroArt.Phone : IntroArt.Standing, i % 2 == 0 ? Grey1 : Grey2, new Vector2(x, -400f), 0.95f);
                if (phone) On(f, "Phone", null, MegaCyan, IntroArt.PhoneAt, new Vector2(9, 13));
                var head = (phone ? IntroArt.PhoneFace : IntroArt.StandingHead) + new Vector2(0f, 0.08f);
                var ret = On(f, "Lock", IntroArt.Reticle, StateRed, head, new Vector2(64, 64));
                var id = HlUi.Label(ret.rectTransform, $"ID {4100 + rnd.Next(5800)} · LOGGED", 15, StateRed, new Vector2(0, 46), new Vector2(220, 20), TextAnchor.MiddleCenter, false, 1f);
                var top = f.rectTransform.anchoredPosition + new Vector2(0, f.rectTransform.sizeDelta.y * 0.4f) - (EyeAt + new Vector2(0, -150));
                marks[i] = (f, ret, id, Mathf.Atan2(top.x, -top.y) * Mathf.Rad2Deg);
            }
            posers.Add(t =>
            {
                float u = Mathf.Clamp01(t / (IntroMachine.Times[3] * 0.8f)), ang = Mathf.Lerp(SweepFrom, SweepTo, Mathf.SmoothStep(0f, 1f, u));
                beam.rectTransform.localEulerAngles = new Vector3(0, 0, ang);
                beam.color = new Color(StateRed.r, StateRed.g, StateRed.b, 0.6f + 0.25f * Mathf.Sin(t * 9f));
                foreach (var m in marks)
                {
                    bool locked = ang >= m.ang;   // the beam has passed over them: locked and logged
                    m.ret.enabled = locked; m.id.enabled = locked;
                    float since = locked ? (ang - m.ang) / (SweepTo - SweepFrom) * IntroMachine.Times[3] : 0f;
                    float k = locked ? Mathf.Lerp(1.8f, 1f, Mathf.Clamp01(since / 0.2f)) : 1f;
                    m.ret.rectTransform.localScale = new Vector3(k, k, 1f);
                }
            });
            return s;
        }

        static float Wrap(float x, float lo, float hi) => lo + Mathf.Repeat(x - lo, hi - lo);

        // ---- playing

        void ShowBeat()
        {
            var b = machine.Beat;
            if (b == shown) return;
            shown = b;
            int i = (int)b;
            for (int k = 0; k < scenes.Length; k++) scenes[k].gameObject.SetActive(k == i || (b == IntroBeat.Intercept && k == 3));
            black.gameObject.SetActive(false);
            caption.text = "";
            captionBox.gameObject.SetActive(b < IntroBeat.Intercept);
            if (b < IntroBeat.Done && b != IntroBeat.Crowd) { GlitchFx.On(stage).Play(GlitchKind.Burst); Feel.UiSfx.Play(Feel.Sfx.BlackoutZap, 0.5f, 1.2f); }
            if (b < IntroBeat.Intercept) GlitchFx.On(captionBox).Play(GlitchKind.In);
            Pose(0f);
        }

        void Pose(float t)
        {
            var b = machine.Beat;
            if (b == IntroBeat.Done) return;
            int i = (int)b;
            if (i < posers.Count) posers[i](t);
            if (b < IntroBeat.Intercept)
            {
                string full = Captions[i]; int n = Mathf.Min(full.Length, (int)(Mathf.Max(0f, t - 0.25f) * CaptionCps));
                if (caption.text.Length != n) caption.text = full.Substring(0, n);
                return;
            }
            // the Krew breaks in: the State's picture shudders and tears, then static, then the signal
            posers[3](IntroMachine.Times[3] + t);
            var fx = GlitchFx.On(stage);
            if (t < 0.7f) { if (!fx.Playing) { fx.Play(GlitchKind.Burst); Feel.UiSfx.Play(Feel.Sfx.BlackoutZap, 0.6f, 0.8f + t); } return; }
            if (!black.gameObject.activeSelf)
            {
                black.gameObject.SetActive(true);
                GlitchFx.On(signal.rectTransform).Play(GlitchKind.In); Feel.UiSfx.Play(Feel.Sfx.NetIn);
            }
            var rnd = new System.Random((int)(t * 16f));   // the static changes 16 times a second
            foreach (var bar in noise)
            {
                float v = 0.15f + 0.5f * (float)rnd.NextDouble();
                bar.color = new Color(v, v, v, 0.35f + 0.4f * (float)rnd.NextDouble());
                bar.rectTransform.anchoredPosition = new Vector2(((float)rnd.NextDouble() - 0.5f) * 200f, ((float)rnd.NextDouble() - 0.5f) * 1000f);
                bar.rectTransform.sizeDelta = new Vector2(2400f, 2f + 14f * (float)rnd.NextDouble());
            }
        }

        /// Advances the reel by dt seconds (Update does it; tests step it by hand).
        public void Tick(float dt)
        {
            if (!machine.Running) return;
            bool changed = machine.Tick(dt);
            if (changed) ShowBeat();
            if (machine.Running) { Pose(machine.T); return; }
            gameObject.SetActive(false);
            var d = done; done = null; d?.Invoke();
        }

        /// A press: the beat on screen ends (one beat a press; the reel is never skipped, GDD-D249).
        public void Hurry() { if (machine.Running && pressFrame != Time.frameCount) { pressFrame = Time.frameCount; machine.Hurry(); } }

        void Update()
        {
            if (!machine.Running) return;
            var k = Keyboard.current; var m = Mouse.current;
            bool own = Metr0niks.Feedback.FeedbackModal.OwnsKeys;
            if (!own && ((k != null && (k.escapeKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame))
                || (m != null && m.leftButton.wasPressedThisFrame))) Hurry();
            Tick(Mathf.Min(Time.unscaledDeltaTime, 0.1f));
        }
    }
}
