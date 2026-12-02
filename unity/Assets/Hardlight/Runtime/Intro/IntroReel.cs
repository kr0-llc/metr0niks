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

        /// A painted plate (Scenario, ASSET-116) filling the 1920 x 1080 canvas with 8 % of room to move in; null art falls back to a dark card.
        static (RectTransform rt, RawImage img) Plate(Transform p, string art)
        {
            var go = new GameObject("Plate", typeof(RectTransform), typeof(RawImage)); go.transform.SetParent(p, false);
            var r = (RectTransform)go.transform; r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f); r.sizeDelta = new Vector2(1920f, 1080f) * 1.08f;
            var img = go.GetComponent<RawImage>(); img.raycastTarget = false;
            img.texture = Resources.Load<Texture2D>("Ui/Intro/" + art);
            if (img.texture == null) img.color = PInk.Hex("15171f");
            return (r, img);
        }

        /// A soft light on the plate at a point (0..1 across, 0..1 up of the plate), pulsing in time with its own phase.
        static Image Light(RectTransform plate, Color c, Vector2 at, float size)
        {
            var r = plate.sizeDelta;
            return Box(plate, "Light", c, new Vector2((at.x - 0.5f) * r.x, (at.y - 0.5f) * r.y), new Vector2(size, size), IntroArt.Glow);
        }

        static Color A(Color c, float a) { c.a = a; return c; }

        /// A slow push-in and drift of a plate over the beat (the camera move of a motion comic).
        static void Move(RectTransform plate, float t, float len, float zoom0, float zoom1, Vector2 drift0, Vector2 drift1)
        {
            float u = Mathf.Clamp01(t / len), k = Mathf.Lerp(zoom0, zoom1, u);
            plate.localScale = new Vector3(k, k, 1f);
            plate.anchoredPosition = Vector2.Lerp(drift0, drift1, Mathf.SmoothStep(0f, 1f, u));
        }

        /// Rain over a plate: thin slanted streaks falling at their own speeds.
        List<Action<float>> Rain(RectTransform s, int n, int seed)
        {
            var rnd = new System.Random(seed); var list = new List<Action<float>>();
            for (int i = 0; i < n; i++)
            {
                var d = Box(s, "Rain", new Color(0.75f, 0.85f, 0.95f, 0.16f), Vector2.zero, new Vector2(2, 40 + rnd.Next(40)));
                d.rectTransform.localEulerAngles = new Vector3(0, 0, -10f);
                float x = -1000f + 2000f * (float)rnd.NextDouble(), y0 = 1300f * (float)rnd.NextDouble(), v = 1000f + 600f * (float)rnd.NextDouble();
                list.Add(t => { float y = Mathf.Repeat(y0 + v * t, 1300f); d.rectTransform.anchoredPosition = new Vector2(x + y * 0.18f, 650f - y); });
            }
            return list;
        }

        // ---- scene 1: the crowd on their phones, in the rain, under the State's boards

        RectTransform BuildCrowd()
        {
            var s = Scene("Crowd"); var (pl, _) = Plate(s, "crowd");
            var rain = Rain(s, 70, 5);
            var glows = new List<(Image g, float ph)>();
            for (int i = 0; i < 7; i++) glows.Add((Light(pl, A(MegaCyan, 0.0f), new Vector2(0.06f + 0.14f * i, 0.16f + 0.03f * (i % 3)), 260f), i * 1.3f));
            posers.Add(t =>
            {
                Move(pl, t, IntroMachine.Times[0], 1f, 1.05f, new Vector2(40f, -6f), new Vector2(-40f, 6f));
                foreach (var d in rain) d(t);
                foreach (var g in glows) g.g.color = A(MegaCyan, 0.10f + 0.07f * Mathf.Sin(t * 2.2f + g.ph));   // the phones breathe
            });
            return s;
        }

        // ---- scene 2: the bays where people live in VR

        RectTransform BuildVisor()
        {
            var s = Scene("Visor"); var (pl, _) = Plate(s, "visor");
            var lights = new List<(Image g, Color c, float ph)>();
            Vector2[] at = { new Vector2(0.10f, 0.76f), new Vector2(0.33f, 0.70f), new Vector2(0.60f, 0.73f), new Vector2(0.88f, 0.75f), new Vector2(0.10f, 0.28f), new Vector2(0.33f, 0.27f), new Vector2(0.60f, 0.27f), new Vector2(0.88f, 0.26f) };
            for (int i = 0; i < at.Length; i++) { var c = i % 2 == 0 ? MegaCyan : MegaMagenta; lights.Add((Light(pl, A(c, 0f), at[i], 360f), c, i * 1.7f)); }
            var flash = Box(s, "Cut", Color.white, Vector2.zero, new Vector2(4000, 3000)); flash.color = A(Color.white, 0f);
            posers.Add(t =>
            {
                Move(pl, t, IntroMachine.Times[1], 1.0f, 1.09f, new Vector2(-30f, 0f), new Vector2(30f, -10f));
                foreach (var l in lights) { float u = 0.5f + 0.5f * Mathf.Sin(t * 2.3f + l.ph); l.g.color = A(Color.Lerp(l.c, MegaCyan, 1f - u), 0.14f + 0.18f * u); }
                bool cut = Mathf.Repeat(t * 0.9f, 1f) < 0.04f; flash.color = A(MegaCyan, cut ? 0.12f : 0f);   // a cut in the feed, now and then
            });
            return s;
        }

        // ---- scene 3: the megacorp's kiosk under EMOTION CONTROL

        public const int Queue = 5;
        public const float ServeFirst = 0.5f, ServeGap = 0.85f;
        /// When the i-th citizen in the queue is served at the kiosk.
        public static float ServedAt(int i) => ServeFirst + i * ServeGap;

        RectTransform BuildDose()
        {
            var s = Scene("Dose"); var (pl, _) = Plate(s, "dose");
            var board = Light(pl, A(MegaMagenta, 0f), new Vector2(0.5f, 0.88f), 900f);
            var kiosk = Light(pl, A(MegaCyan, 0f), new Vector2(0.52f, 0.48f), 420f);
            var calm = Light(pl, A(PInk.Hex("ffd1ec"), 0f), new Vector2(0.80f, 0.40f), 480f);
            posers.Add(t =>
            {
                Move(pl, t, IntroMachine.Times[2], 1.0f, 1.07f, new Vector2(30f, 0f), new Vector2(-30f, 0f));
                board.color = A(MegaMagenta, 0.14f + 0.08f * Mathf.Sin(t * 3.1f));
                kiosk.color = A(MegaCyan, 0.12f + 0.07f * Mathf.Sin(t * 4.4f + 1f));
                calm.color = A(PInk.Hex("ffd1ec"), Mathf.Clamp01((t - 1f) * 0.5f) * (0.16f + 0.08f * Mathf.Sin(t * 2f)));   // the served walk off calm and glowing
            });
            return s;
        }

        // ---- scene 4: the State's eye over the crowd, a reticle on every head

        public const float SweepFrom = -38f, SweepTo = 38f;

        RectTransform BuildWatch()
        {
            var s = Scene("Watch"); var (pl, _) = Plate(s, "watch");
            var eye = Light(pl, A(StateRed, 0f), new Vector2(0.52f, 0.88f), 520f);
            var scan = Box(s, "Scan", A(StateRed, 0.22f), Vector2.zero, new Vector2(2600, 60));
            var sweep = Box(s, "Sweep", A(StateRed, 0.10f), Vector2.zero, new Vector2(240, 1400));
            posers.Add(t =>
            {
                Move(pl, t, IntroMachine.Times[3] + IntroMachine.Times[4], 1.0f, 1.12f, new Vector2(0f, -10f), new Vector2(0f, 30f));
                eye.color = A(StateRed, 0.22f + 0.12f * Mathf.Sin(t * 5f));
                float u = Mathf.Clamp01(t / IntroMachine.Times[3]);
                scan.rectTransform.anchoredPosition = new Vector2(0f, Mathf.Lerp(520f, -420f, Mathf.Repeat(u * 1.6f, 1f)));   // the State's scan line sweeping the street
                sweep.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(-900f, 900f, u), -380f);
                sweep.color = A(StateRed, 0.08f + 0.06f * Mathf.Sin(t * 9f));
            });
            return s;
        }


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
