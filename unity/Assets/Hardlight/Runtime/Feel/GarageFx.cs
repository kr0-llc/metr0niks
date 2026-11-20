using Hardlight.Runtime.Garage;
using Hardlight.Runtime.Ui;
using Metr0niks.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Hardlight.Runtime.Feel
{
    // The pure motion numbers of the garage bay (Garage finish slice b), so GarageFxTests read them. Times are seconds of unscaled time.
    // Reduced effects (FeelSettings.Reduced): every motion here is 0 (or its rest value); what is left is a fade.
    public static class GarageMotion
    {
        // title to garage: the camera starts pulled back and up (the title diorama's wider framing) and pushes in onto FrontPose
        public const float IntroTime = 1.2f, IntroPush = 9f, IntroRise = 2.4f, IntroFov = 9f;
        // the held title frame dissolves over the bay; the garage <-> city map ink fade
        public const float Dissolve = 0.5f, ReducedDissolve = 0.3f, MapFade = 0.25f;
        // a fit: the mech drops on its slings in JoltDown, then settles back with one small overshoot over JoltBack
        public const float JoltDrop = 0.22f, JoltDown = 0.06f, JoltBack = 0.38f;
        public const float GlintTime = 0.6f;   // round 4 GF-2: a longer pink glint at the mount
        public const float ScrollRate = 0.32f;                     // holo lines, metres a second
        public const float IdleBob = 0.035f;

        static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;

        /// How far the push still has to go: 1 on the first frame, 0 at IntroTime and after (ease-out cubic). Reduced: 0.
        public static float IntroK(float t, bool reduced)
        {
            if (reduced || t >= IntroTime) return 0f;
            if (t <= 0f) return 1f;
            float u = 1f - t / IntroTime;
            return u * u * u;
        }

        /// The intro's camera pose over the pose HlGame set this frame (FrontPose): back along the view and up, still looking at the same
        /// point lookDist ahead; the FOV opened by fovAdd. At IntroTime and after (and reduced) it is the given pose, exactly.
        public static void IntroPose(Vector3 pos, Quaternion rot, float lookDist, float t, bool reduced, out Vector3 outPos, out Quaternion outRot, out float fovAdd)
        {
            float k = IntroK(t, reduced);
            if (k <= 0f) { outPos = pos; outRot = rot; fovAdd = 0f; return; }
            var fwd = rot * Vector3.forward; var look = pos + fwd * lookDist;
            outPos = pos - fwd * (IntroPush * k) + Vector3.up * (IntroRise * k);
            outRot = Quaternion.LookRotation(look - outPos, Vector3.up);
            fovAdd = IntroFov * k;
        }

        /// The held title frame's alpha over the bay, 1 to 0. A fade in both modes (reduced is a little shorter).
        /// The garage UI's alpha during the intro (round 3: it popped in over the title): held back UiDelay, then up over UiFade, so the
        /// bay arrives first. Reduced effects: there at once.
        public const float UiDelay = 0.6f, UiFade = 0.4f;
        public static float UiAlpha(float t, bool reduced) => reduced || t < 0f ? 1f : Clamp01((t - UiDelay) / UiFade);
        /// Round 4 GF-3: Title to Garage is an ink wipe, not a cross of two rooms. Ink sweeps in from the left over WipeIn, holds, and
        /// sweeps out to the right by WipeTime; the title frame goes under the ink. The ink's left and right edges (0..1 of the screen) at t.
        public const float WipeIn = 0.16f, WipeHold = 0.05f, WipeTime = 0.42f;
        public static void WipeEdges(float t, out float xMin, out float xMax)
        {
            if (t < 0f || t >= WipeTime) { xMin = xMax = 0f; return; }
            if (t < WipeIn) { xMin = 0f; xMax = Ease(t / WipeIn); return; }
            xMax = 1f; xMin = t < WipeIn + WipeHold ? 0f : Ease((t - WipeIn - WipeHold) / (WipeTime - WipeIn - WipeHold));
        }
        /// True once the ink covers the screen: the title frame can go.
        public static bool WipeCovered(float t) => t >= WipeIn;
        static float Ease(float u) { u = Clamp01(u); return u * u * (3f - 2f * u); }
        public static float DissolveAlpha(float t, bool reduced) => t <= 0f ? 1f : Clamp01(1f - t / (reduced ? ReducedDissolve : Dissolve));

        /// The ink cover between the garage and the city map, 1 to 0 over MapFade.
        public static float MapCover(float t) => t <= 0f ? 1f : Clamp01(1f - t / MapFade);

        /// A neon tube's brightness: a soft hum round 0.94; a tube with a bad ballast dips twice early in every 8 s cycle (never below
        /// 0.35, two dips a second at most: no strobe). Reduced: steady 1.
        public static float Neon(float t, float phase, bool bad, bool reduced)
        {
            if (reduced) return 1f;
            float hum = 0.94f + 0.06f * Mathf.PerlinNoise(t * 3f, phase);
            if (!bad) return hum;
            float c = Mathf.Repeat(t + phase, 8f);
            return (c < 0.08f || (c > 0.33f && c < 0.41f)) ? 0.35f : hum;
        }

        /// A hook's swing (degrees) from its trolley's speed (m/s, smoothed by the caller) and a slow drift. Reduced: 0.
        public static float Sway(float speed, float t, bool reduced) => reduced ? 0f : -speed * 9f + Mathf.Sin(t * 1.3f) * 2f;

        /// The holo lines' scroll speed. Reduced: 0 (the lines hold still).
        public static float Scroll(bool reduced) => reduced ? 0f : ScrollRate;

        /// The mech's drop on its slings t seconds after a fit (metres, negative is down). Reduced, before and after: 0.
        public static float Jolt(float t, bool reduced)
        {
            if (reduced || t < 0f || t >= JoltDown + JoltBack) return 0f;
            if (t < JoltDown) return -JoltDrop * (t / JoltDown);
            float u = (t - JoltDown) / JoltBack;
            return -JoltDrop * (1f - u) * (1f - u) * Mathf.Cos(u * Mathf.PI * 1.5f);
        }

        /// The hanging mech's breath (metres). Reduced: 0.
        public static float Idle(float t, bool reduced) => reduced ? 0f : Mathf.Sin(t * 0.9f) * IdleBob;

        /// The mech's chest lamp, 0..1. Reduced: steady.
        public static float Lamp(float t, bool reduced) => reduced ? 0.8f : 0.65f + 0.35f * (0.5f + 0.5f * Mathf.Sin(t * 2.1f));

        /// A glint at the chosen slot: up in 60 ms, gone by GlintTime (a fade in both modes).
        public static float Glint(float t) => t < 0f || t >= GlintTime ? 0f : t < 0.06f ? t / 0.06f : 1f - (t - 0.06f) / (GlintTime - 0.06f);
    }

    // The garage's feel layer (Garage finish slice b): a watcher like UiFeel. It reads the garage through its hooks (GarageScreen.OnFit,
    // OnSelect, OnTab, GarageMech.OnShown) and moves only views: the bay's beats (sparks, the clamp jolt, Dao's drawer, the crew looking
    // up), the scrap count-down on a buy, the title-to-garage push-in over FrontPose with the title frame dissolving, the garage <-> city
    // map ink fade, the bay's sound (room tone and rain, the crane, the welder) and its own one-shots. It never decides a buy.
    // Unscaled time; no allocation per frame; muted runs build no clip and play nothing.
    public sealed class GarageFx : MonoBehaviour
    {
        public static GarageFx Instance { get; private set; }
        public const int OverlayOrder = 29, FadeOrder = 88;         // the dissolve sits under the garage UI (30); the map fade over every screen but the wipe (89)

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance != null) return;
            var go = new GameObject("garage feel") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(go);
            go.AddComponent<GarageFx>();
        }

        HlGame game; Phase was = (Phase)(-1);
        GarageScreen screen; GarageMech mech; GarageStage stage;
        int lastBank = int.MinValue;

        /// Beats fired since boot, and the last one (the tests read them: one hook, one beat).
        public int Fired { get; private set; }
        public GarageHook Last { get; private set; }

        // the beats in flight
        float countT = -1f, popT = -1f, glintT = -1f, thenAt = -1f, ventT = 3f, lastTick = -99f;
        int countFrom, countTo, countShown = int.MinValue;
        GarageSound thenSound; float thenVol;
        Light glint;
        // the intro and the fades
        float introT = -1f, dissolveT = -1f, mapT = -1f;
        Canvas overlay, fade; RawImage held; AspectRatioFitter heldFit; Image fadeImg;
        // audio: four one-shot voices and three loops (room, crane, welder)
        const int Voices = 4;
        readonly AudioSource[] voices = new AudioSource[Voices];
        readonly float[] started = new float[Voices];
        readonly bool[] busy = new bool[Voices];
        readonly AudioClip[] clips = new AudioClip[8];
        AudioSource bed, crane, weld; float bedGain;

        void Awake() { Instance = this; }
        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Unbind();
            foreach (var c in clips) if (c != null) Destroy(c);
            if (bed != null && bed.clip != null) Destroy(bed.clip);
            if (crane != null && crane.clip != null) Destroy(crane.clip);
        }

        // ---- binding

        /// Binds to a garage (null parts are allowed: the tests bind only what they need).
        public void Bind(GarageScreen s, GarageMech m, GarageStage st)
        {
            Unbind();
            screen = s; mech = m; stage = st;
            if (screen != null) { screen.OnFit += OnFit; screen.OnSelect += OnSelect; screen.OnTab += OnTab; }
            if (mech != null) mech.OnShown += OnShown;
        }

        void Unbind()
        {
            if (screen != null) { screen.OnFit -= OnFit; screen.OnSelect -= OnSelect; screen.OnTab -= OnTab; }
            if (mech != null) mech.OnShown -= OnShown;
            screen = null; mech = null; stage = null;
        }

        void BindGame(HlGame g)
        {
            game = g; was = (Phase)(-1);
            Bind(g.GetComponentInChildren<GarageScreen>(true), g.GarageMech, g.GetComponentInChildren<GarageStage>(true));
            lastBank = g.Campaign != null ? g.Campaign.Save.Bank : int.MinValue;
        }

        // ---- the hooks (public so the tests can call them without a game)

        public void OnFit(Slot slot, string id)
        {
            int now = game != null && game.Campaign != null ? game.Campaign.Save.Bank : lastBank;
            var kind = lastBank == int.MinValue ? GarageHook.Fit : GarageCues.FitKind(lastBank, now);
            if (kind == GarageHook.Buy) { countFrom = lastBank; countTo = now; countT = 0f; popT = 0f; countShown = int.MinValue; }
            lastBank = now;
            Fire(GarageCues.For(kind), slot);
        }

        public void OnSelect(Slot slot, string id) => Fire(GarageCues.For(GarageHook.Select), slot);

        public void OnShown(Slot slot, bool previewing)
        {
            if (!previewing) return;                       // the fitted set coming back (a fit, the entry) is the fit's beat, not a second one
            Fire(GarageCues.For(GarageHook.Preview), slot);
        }

        public void OnTab(GarageScreen.Tab t)
        {
            Fire(GarageCues.For(GarageHook.Tab), Slot.Core);
            var crew = stage != null ? stage.CrewMotion : null;
            if (crew != null) crew.Beat(t == GarageScreen.Tab.Parts ? GarageCrew.Work.Weld : t == GarageScreen.Tab.Powers ? GarageCrew.Work.Rig : GarageCrew.Work.Counter);
            if (t == GarageScreen.Tab.Powers && stage != null && stage.Ambient != null) stage.Ambient.Rush(GarageAmbient.RigScreens);
        }

        void Fire(GarageBeat b, Slot slot)
        {
            Fired++; Last = b.Hook;
            bool reduced = FeelSettings.Reduced;
            b = GarageCues.Reduce(b, reduced);
            if (b.Sound != GarageSound.None) Play(b.Sound, b.Volume, b.Pitch);
            if (b.Then != GarageSound.None) { thenSound = b.Then; thenVol = b.ThenVolume; thenAt = b.ThenAfter; }
            if (mech != null && mech.Mech != null)
            {
                var at = mech.SlotWorld(slot);
                if (b.Jolt > 0f) mech.Jolt(b.Jolt);
                if (b.Sparks > 0 && stage != null && stage.Ambient != null) stage.Ambient.Sparks(at, b.Sparks, (at - mech.transform.position).normalized);
                if (b.Glint > 0f) { PlaceGlint(at, b.Glint); glintT = 0f; }
                if (b.Hook == GarageHook.Buy || b.Hook == GarageHook.Fit) lineT = 0f;   // the BOUGHT / FITTED line pops
            }
            if (b.Drawer && stage != null && stage.CrewMotion != null) stage.CrewMotion.Ring();
        }

        void PlaceGlint(Vector3 at, float strength)
        {
            if (glint == null)
            {
                var go = new GameObject("garage glint"); go.transform.SetParent(transform, false);
                glint = go.AddComponent<Light>(); glint.type = LightType.Point; glint.shadows = LightShadows.None; glint.color = Brand.Pink; glint.range = 7f;
            }
            glint.transform.position = at + Vector3.back * 1.2f;   // in front of the part, toward the lens
            glint.intensity = 0f; glint.enabled = true; glintPeak = 6f * strength;
        }
        float glintPeak;

        // ---- every frame

        void LateUpdate()
        {
            var g = HlGame.Instance;
            if (g == null) { if (game != null) { Unbind(); game = null; } StopLoops(); return; }
            if (!ReferenceEquals(g, game)) BindGame(g);
            if (mech == null && g.GarageMech != null) BindGame(g);   // the garage is built after the screens
            float dt = Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
            bool reduced = FeelSettings.Reduced;
            var ph = g.Phase;
            if (ph != was)
            {
                if (ph == Phase.Garage && was == Phase.Title) StartIntro(g, reduced);
                if ((ph == Phase.CityMap && was == Phase.Garage) || (ph == Phase.Garage && was == Phase.CityMap)) StartMapFade();
                if (ph == Phase.Garage && g.Campaign != null) lastBank = g.Campaign.Save.Bank;
                was = ph;
            }
            bool inBay = ph == Phase.Garage;
            TickIntro(g, dt, reduced);
            TickFades(dt, reduced);
            TickCount(dt, reduced);
            TickLine(dt, reduced);
            TickBeats(dt, inBay);
            TickLoops(dt, inBay);
            if (inBay && g.Campaign != null && countT < 0f) lastBank = g.Campaign.Save.Bank;   // a repair or an upgrade moves the bank too
        }

        // the push: HlGame.CameraFor posed the lens on FrontPose in its Update; this rides on top of it until IntroTime
        void StartIntro(HlGame g, bool reduced)
        {
            introT = 0f; SetUiAlpha(GarageMotion.UiAlpha(0f, reduced));
            var tex = g.Title != null && g.Title.Backdrop != null && g.Title.Backdrop.Image != null ? g.Title.Backdrop.Image.texture : null;
            if (tex == null) return;                     // the live-garage title: the bay was already showing, the push alone carries it
            BuildOverlay();
            held.texture = tex; heldFit.aspectRatio = tex.width / (float)Mathf.Max(1, tex.height);
            held.color = Color.white; overlay.gameObject.SetActive(true);
            if (reduced) { dissolveT = 0f; return; }   // reduced effects: the short fade, no sweep
            wipeT = 0f; fadeImg.color = HlUi.Ink0; SetInk(0f, 0f); fade.gameObject.SetActive(true);
        }

        CanvasGroup uiGroup;
        void SetUiAlpha(float a)
        {
            if (screen == null) return;
            if (uiGroup == null) { uiGroup = screen.GetComponent<CanvasGroup>(); if (uiGroup == null) uiGroup = screen.gameObject.AddComponent<CanvasGroup>(); }
            uiGroup.alpha = a;
        }

        void TickIntro(HlGame g, float dt, bool reduced)
        {
            if (introT < 0f) { if (uiGroup != null && uiGroup.alpha < 1f) uiGroup.alpha = 1f; return; }
            if (g.Phase != Phase.Garage) { introT = -1f; SetUiAlpha(1f); return; }
            introT += dt;
            SetUiAlpha(GarageMotion.UiAlpha(introT, reduced));
            var run = HlRunner.Instance; var cam = run != null ? run.Cam : null;
            if (cam == null || introT >= GarageMotion.IntroTime) { introT = -1f; SetUiAlpha(1f); return; }   // the last frame is HlGame's own FrontPose, untouched
            var tr = cam.transform;
            float lookDist = (GarageStage.FrontLook - GarageStage.FrontPos).magnitude;
            GarageMotion.IntroPose(tr.position, tr.rotation, lookDist, introT, reduced, out var p, out var r, out float fov);
            tr.SetPositionAndRotation(p, r);
            cam.fieldOfView = GarageStage.FrontFov + fov;
        }

        void StartMapFade()
        {
            BuildOverlay();
            mapT = 0f; wipeT = -1f; SetInk(0f, 1f); fadeImg.color = HlUi.Ink0; fade.gameObject.SetActive(true);
        }

        float wipeT = -1f;
        void SetInk(float xMin, float xMax) { var rt = fadeImg.rectTransform; rt.anchorMin = new Vector2(xMin, 0f); rt.anchorMax = new Vector2(xMax, 1f); rt.offsetMin = rt.offsetMax = Vector2.zero; }

        void TickFades(float dt, bool reduced)
        {
            if (wipeT >= 0f && fadeImg != null)
            {
                wipeT += dt;
                if (game == null || game.Phase != Phase.Garage) wipeT = GarageMotion.WipeTime;
                GarageMotion.WipeEdges(wipeT, out float a0, out float a1);
                SetInk(a0, a1);
                if (GarageMotion.WipeCovered(wipeT) && held != null && held.texture != null) { overlay.gameObject.SetActive(false); held.texture = null; }
                if (wipeT >= GarageMotion.WipeTime) { wipeT = -1f; SetInk(0f, 1f); fade.gameObject.SetActive(false); if (overlay != null) overlay.gameObject.SetActive(false); }
            }
            if (dissolveT >= 0f && held != null)
            {
                dissolveT += dt;
                float a = game != null && game.Phase == Phase.Garage ? GarageMotion.DissolveAlpha(dissolveT, reduced) : 0f;
                held.color = new Color(1f, 1f, 1f, a);
                if (a <= 0f) { dissolveT = -1f; overlay.gameObject.SetActive(false); held.texture = null; }
            }
            if (mapT >= 0f && fadeImg != null)
            {
                mapT += dt;
                var c = HlUi.Ink0; c.a = GarageMotion.MapCover(mapT); fadeImg.color = c;
                if (c.a <= 0f) { mapT = -1f; fade.gameObject.SetActive(false); }
            }
        }

        void BuildOverlay()
        {
            if (overlay != null) return;
            overlay = HlUi.Canvas("HlGarageDissolve", OverlayOrder); overlay.transform.SetParent(transform, false);
            Destroy(overlay.GetComponent<GraphicRaycaster>());
            var go = new GameObject("Held", typeof(RectTransform), typeof(RawImage));
            go.transform.SetParent(overlay.transform, false);
            var rt = (RectTransform)go.transform; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            heldFit = go.AddComponent<AspectRatioFitter>(); heldFit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            held = go.GetComponent<RawImage>(); held.raycastTarget = false;
            overlay.gameObject.SetActive(false);
            fade = HlUi.Canvas("HlGarageFade", FadeOrder); fade.transform.SetParent(transform, false);
            Destroy(fade.GetComponent<GraphicRaycaster>());
            var f = new GameObject("Ink", typeof(RectTransform), typeof(Image));
            f.transform.SetParent(fade.transform, false);
            var frt = (RectTransform)f.transform; frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one; frt.offsetMin = frt.offsetMax = Vector2.zero;
            fadeImg = f.GetComponent<Image>(); fadeImg.raycastTarget = false;
            fade.gameObject.SetActive(false);
        }

        // round 4 GF-2: the BOUGHT / FITTED line pops (1.35x, back over 0.3 s); reduced effects: no scale
        float lineT = -1f;
        public const float LinePop = 0.35f, LinePopTime = 0.3f;
        public static float LineScale(float t, bool reduced) => reduced || t < 0f || t >= LinePopTime ? 1f : 1f + LinePop * (1f - t / LinePopTime) * (1f - t / LinePopTime);
        void TickLine(float dt, bool reduced)
        {
            if (lineT < 0f || screen == null || screen.Message == null) return;
            lineT += dt;
            screen.Message.rectTransform.localScale = Vector3.one * LineScale(lineT, reduced);
            if (lineT >= LinePopTime) { lineT = -1f; screen.Message.rectTransform.localScale = Vector3.one; }
        }

        // the scrap chip counts down to the new bank (a scrap tick as it moves) and pops when it lands
        void TickCount(float dt, bool reduced)
        {
            var chip = screen != null ? screen.Scrap : null;
            if (countT >= 0f)
            {
                countT += dt;
                int v = GarageCues.CountShown(countFrom, countTo, countT);
                if (v != countShown && chip != null)
                {
                    countShown = v; chip.text = PlayerWords.ScrapChip(v);                  // a string per new value, during the count only
                    float progress = countFrom == countTo ? 1f : (countFrom - v) / (float)(countFrom - countTo);
                    var tick = UiCues.CountTick(progress);                                  // UiSfx ignores Cue.Gap: keep it by hand, as UiFeel does
                    if (v != countTo && Time.unscaledTime - lastTick >= tick.Gap) { lastTick = Time.unscaledTime; UiSfx.Play(tick); }
                }
                if (countT >= GarageCues.CountTime) { countT = -1f; if (chip != null) chip.text = PlayerWords.ScrapChip(countTo); }
            }
            if (popT >= 0f && chip != null)
            {
                popT += dt;
                chip.rectTransform.localScale = Vector3.one * UiMotion.Pop(popT - GarageCues.CountTime, UiMotion.CountPopFrom, UiMotion.CountPop, reduced);
                if (popT >= GarageCues.CountTime + UiMotion.CountPop) { popT = -1f; chip.rectTransform.localScale = Vector3.one; }
            }
        }

        void TickBeats(float dt, bool inBay)
        {
            if (thenAt >= 0f && (thenAt -= dt) <= 0f) { thenAt = -1f; Play(thenSound, thenVol, 1f); }
            if (glintT >= 0f && glint != null)
            {
                glintT += dt;
                glint.intensity = glintPeak * GarageMotion.Glint(glintT);
                if (glintT >= GarageMotion.GlintTime) { glintT = -1f; glint.intensity = 0f; glint.enabled = false; }   // off between fits: it lives on into the raid
            }
            // the mech's vents puff now and then while it hangs in the bay
            if (inBay && mech != null && mech.Mech != null && stage != null && stage.Ambient != null && (ventT -= dt) <= 0f)
            {
                ventT = 3.2f + Mathf.PerlinNoise(Time.unscaledTime * 0.37f, 3.1f) * 2.5f;
                stage.Ambient.Puff(mech.VentWorld, Vector3.up * 0.45f + Vector3.right * 0.35f + Vector3.forward * 0.3f, 2, 0.6f);   // round 3: smaller, drifting back and aside, not toward the lens
            }
        }

        // ---- sound: own voices so the menus' four are never stolen by the bay

        bool CanSound => Application.isPlaying && !AudioGate.Muted;

        AudioClip Clip(GarageSound s)
        {
            int i = (int)s;
            if (i <= 0 || i >= clips.Length) return null;
            return clips[i] != null ? clips[i] : clips[i] = HlSynth.Garage(s);
        }

        public void Play(GarageSound s, float volume, float pitch)
        {
            if (s == GarageSound.None || !CanSound) return;
            float level = GarageCues.Level(volume, HlGame.EffectsVolume, false);
            if (level <= 0.001f) return;
            if (voices[0] == null) for (int i = 0; i < Voices; i++) { var a = gameObject.AddComponent<AudioSource>(); a.playOnAwake = false; a.spatialBlend = 0f; voices[i] = a; }
            for (int i = 0; i < Voices; i++) busy[i] = voices[i].isPlaying;
            int v = UiSfx.Pick(busy, started); var src = voices[v];
            if (src.isPlaying) src.Stop();
            started[v] = Time.unscaledTime;
            src.pitch = pitch; src.PlayOneShot(Clip(s), level);
        }

        AudioSource Loop(string name, AudioClip clip)
        {
            var go = new GameObject(name); go.transform.SetParent(transform, false);
            var a = go.AddComponent<AudioSource>(); a.clip = clip; a.loop = true; a.playOnAwake = false; a.spatialBlend = 0f; a.volume = 0f; a.dopplerLevel = 0f;
            return a;
        }

        // the bed fades in with the bay and out when it closes; the crane follows the spare trolley's speed; the welder crackles while the arc burns
        void TickLoops(float dt, bool inBay)
        {
            if (!CanSound) { StopLoops(); return; }
            if (!inBay && bed == null) return;
            if (bed == null)
            {
                bed = Loop("garage bed", HlSynth.BuildBed(HlSynth.Bed.Garage)); crane = Loop("garage crane", HlSynth.BuildBed(HlSynth.Bed.Crane));
                weld = Loop("garage weld", Clip(GarageSound.WeldCrackle));
            }
            float fx = Mathf.Clamp01(HlGame.EffectsVolume);
            bedGain = Mathf.MoveTowards(bedGain, inBay ? 1f : 0f, dt / 0.5f);
            var amb = stage != null ? stage.Ambient : null;
            var crew = stage != null ? stage.CrewMotion : null;
            Set(bed, GarageCues.BedVolume * bedGain * fx);
            Set(crane, GarageCues.CraneVolume * bedGain * fx * (amb != null ? amb.CraneMotion : 0f));
            Set(weld, GarageCues.WeldVolume * bedGain * fx * (crew != null ? crew.ArcLevel : 0f));
            if (crane.isPlaying && amb != null) crane.pitch = 0.85f + 0.3f * amb.CraneMotion;
        }

        static void Set(AudioSource a, float v)
        {
            if (a == null) return;
            a.volume = v;
            if (v > 0.0005f && !a.isPlaying) a.Play();
            else if (v <= 0.0005f && a.isPlaying) a.Pause();
        }

        void StopLoops() { Set(bed, 0f); Set(crane, 0f); Set(weld, 0f); bedGain = 0f; }
    }
}
