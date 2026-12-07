using Hardlight.Sim;
using Metr0niks.Core;
using UnityEngine;

namespace Hardlight.Runtime.Feel
{
    // The pure motion numbers behind the raid HUD's beats (UI build S2 juice, 2026-11-16), so the EditMode tests read them.
    // Reduced effects (FeelSettings.Reduced): no slam, no slide, no pop, no pulse; the HUD's own fades and the sounds stay.
    public static partial class HudMotion
    {
        // the JUGGERNAUT banner: slams down in BannerSlam, holds (the three-frame hold is the first frames at 1) to BannerHold, then slides
        // out right over BannerOut, so the crosshair is clear by BannerGone (2 s, inside HlHud's 2.5 s; kr0 report 96e99329, 2026-12-07: "make
        // the boss banner last a little bit longer", +1 s on the hold; was 0.75 s, gone by 1 s)
        public const float BannerFrom = 1.5f, BannerSlam = 0.1f, BannerHold = 1.75f, BannerOut = 0.25f, BannerSlideX = 2400f;
        public const float BannerGone = BannerHold + BannerOut;
        // the retired Uplink strip's pop (GDD-D272: the strip is gone; kept for its tests); a Bandwidth tick lighting pulses
        public const float StripFrom = 1.08f, StripPop = 0.1f;
        public const float TickPeak = 1.6f, TickPulse = 0.25f;   // under UiMotion.MaxScale (review M1)

        static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;

        /// The banner's scale t seconds after it lands. Reduced: 1.
        public static float BannerScale(float t, bool reduced)
        {
            if (reduced || t < 0f) return 1f;
            float k = Clamp01(t / BannerSlam);
            return BannerFrom + (1f - BannerFrom) * k * k;
        }

        /// The banner's slide to the right (px) at t: 0 until BannerHold, then accelerating out over BannerOut. Reduced: 0.
        public static float BannerSlide(float t, bool reduced)
        {
            if (reduced) return 0f;
            float k = Clamp01((t - BannerHold) / BannerOut);
            return BannerSlideX * k * k;
        }

        /// The most the banner may show at t (multiplies HlHud's alpha): 1 to BannerHold; reduced effects fade it out by BannerGone instead of
        /// sliding, so the crosshair is clear at the same moment either way.
        public static float BannerAlphaCap(float t, bool reduced) => !reduced ? 1f : 1f - Clamp01((t - BannerHold) / BannerOut);

        /// The strip's pop at t seconds after a beat change. Reduced: 1.
        public static float StripScale(float t, bool reduced)
        {
            if (reduced || t < 0f || t >= StripPop) return 1f;
            float k = t / StripPop;
            return StripFrom + (1f - StripFrom) * (1f - (1f - k) * (1f - k));
        }

        /// A lit tick's pulse at t: up to TickPeak and back in TickPulse (one bump, never a strobe). Reduced: 1.
        public static float TickScale(float t, bool reduced)
        {
            if (reduced || t < 0f || t >= TickPulse) return 1f;
            return 1f + (TickPeak - 1f) * Mathf.Sin(t / TickPulse * Mathf.PI);
        }

        /// True when two strip lines say the same beat, ignoring the numbers: "HOLD THE ZONE · 40%" and "· 41%" are one beat, so the count
        /// never ticks. Walks both strings, skipping digits; allocates nothing (review S1). Null is its own beat (no strip).
        public static bool SameBeat(string a, string b)
        {
            if (a == null || b == null) return a == null && b == null;
            int i = 0, j = 0;
            while (true)
            {
                while (i < a.Length && char.IsDigit(a[i])) i++;
                while (j < b.Length && char.IsDigit(b[j])) j++;
                if (i == a.Length || j == b.Length) return i == a.Length && j == b.Length;
                if (a[i] != b[j]) return false;
                i++; j++;
            }
        }
    }

    // Once per crossing: a slot fires when its tick goes from unlit to lit. The first look after a Reset only learns the state, so a raid
    // that starts with a tick already lit, or the map closing over a lit tick, never chimes.
    public sealed class TickWatch
    {
        readonly bool?[] was;
        public TickWatch(int slots) { was = new bool?[slots]; }
        public void Reset() { for (int i = 0; i < was.Length; i++) was[i] = null; }
        /// Learns slot i's state; true when it just lit (and `live`: the HUD is on screen to see it).
        public bool Step(int i, bool lit, bool live = true)
        {
            bool fire = live && lit && was[i] == false;
            was[i] = lit;
            return fire;
        }
    }

    // Idle outside a Hardlight game (no HlGame: a lab scene with a bare HlRunner gets no HUD juice). The raid HUD's feel layer: the JUGGERNAUT banner's slam, hold and slide-out (HlHud.BannerRoot, BannerCount), the
    // soft tick on a step done (the OBJECTIVES box's DoneSerial, GDD-D272; was the Uplink strip's beat change), the Bandwidth tick's pulse and
    // chime when it lights (HlHud.TickLit). GDD-D272 mounts three more: HudDealFeel (the deal-in after DROP IN, the deal-out at the end),
    // ObjectivesBoxFeel (step done, Alert Level edge, the fold, the Extract pulse) and CommsSlideFeel (the comms card's slide and glitch).
    // Runs after HlRunner.Update has ticked the HUD (LateUpdate), so it rides on the HUD's own values. Reads only; never writes game state.
    public sealed class HudFeel : MonoBehaviour
    {
        HlRunner run; HlHud hud; Raid raid; float findT;
        RectTransform banner; CanvasGroup bannerGroup; readonly RectTransform[] tick = new RectTransform[Loadout.HandSize];
        Vector2 bannerAt; int bannerSeen; float bannerT = -1f; bool bannerMoved;
        int doneSeen; bool doneKnown; float lastBeat = -9f, lastChime = -9f;
        // GDD-D272 (HUD layout A): the three layout-A feel pieces, plain classes ticked here (one owner per HUD piece)
        readonly ObjectivesBoxFeel boxFeel = new ObjectivesBoxFeel();
        readonly HudDealFeel deal = new HudDealFeel();
        readonly CommsSlideFeel commsFeel = new CommsSlideFeel();
        readonly TickWatch watch = new TickWatch(Loadout.HandSize); readonly float[] tickT = { -1f, -1f, -1f };

        static RectTransform Find(Transform root, string name)
        {
            if (root.name == name) return root as RectTransform;
            for (int i = 0; i < root.childCount; i++) { var r = Find(root.GetChild(i), name); if (r != null) return r; }
            return null;
        }

        void Bind(HlRunner r)
        {
            run = r; hud = r.Hud; raid = null;
            banner = hud.BannerRoot; bannerGroup = banner.GetComponent<CanvasGroup>(); bannerAt = banner.anchoredPosition; bannerSeen = hud.BannerCount; bannerT = -1f; bannerMoved = false;
            for (int i = 0; i < tick.Length; i++) tick[i] = Find(hud.transform, "tick" + (i + 1));
            boxFeel.Bind(hud.Objectives, hud.AlertLevel); deal.Bind(hud, boxFeel); commsFeel.Bind(hud.Comms);
        }

        // the HUD gone (no HlGame, a lab scene): every piece back to the HUD's own values, the comms card takes its own slide back
        void Unbind() { deal.Release(); boxFeel.Release(); commsFeel.Release(); }

        void LateUpdate()
        {
            if (HlGame.Instance == null) { if (hud != null) { ResetMotion(); Unbind(); } run = null; hud = null; return; }   // review S7
            if (run == null || hud == null)
            {
                if (hud == null && run != null) Unbind();   // the HUD was destroyed under us
                run = null; hud = null;
                if ((findT -= Time.unscaledDeltaTime) > 0f) return;
                findT = 1f;
                var r = HlRunner.Instance; if (r == null || r.Hud == null) return;
                Bind(r);
            }
            if (!ReferenceEquals(run.Raid, raid)) { raid = run.Raid; watch.Reset(); doneKnown = false; ResetMotion(); }
            if (raid == null) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
            bool reduced = FeelSettings.Reduced;
            TickBanner(dt, reduced);
            TickSteps();
            TickBandwidth(dt, reduced);
            deal.Tick(raid, dt, reduced);    // first: it may start the box's deal this frame
            boxFeel.Tick(dt, reduced);
            commsFeel.Tick(dt, reduced);
        }

        // a restart, a new level or the raid ending mid-pulse never leaves a notch or the banner enlarged (review M2)
        void ResetMotion()
        {
            deal.Release(); boxFeel.Release(); commsFeel.Reset();
            for (int i = 0; i < tickT.Length; i++) { tickT[i] = -1f; if (tick[i] != null) tick[i].localScale = Vector3.one; }
            if (bannerMoved && banner != null) { banner.anchoredPosition = bannerAt; banner.localScale = Vector3.one; bannerMoved = false; }
        }

        // the banner: HlHud starts it (BannerCount), shows it and sets its alpha and a scale of 1; the slam and the slide ride on that
        void TickBanner(float dt, bool reduced)
        {
            if (hud.BannerCount != bannerSeen) { bannerSeen = hud.BannerCount; bannerT = 0f; }
            if (!hud.BannerShown || bannerT < 0f)
            {
                if (bannerMoved) { banner.anchoredPosition = bannerAt; banner.localScale = Vector3.one; bannerMoved = false; }
                if (!hud.BannerShown && bannerT >= 0f) bannerT += dt;   // under the map it runs on unseen, like the HUD's clock
                if (bannerT >= BossBanner.Seconds) bannerT = -1f;
                return;
            }
            bannerT += dt;
            banner.localScale = Vector3.one * HudMotion.BannerScale(bannerT, reduced);
            banner.anchoredPosition = bannerAt + new Vector2(HudMotion.BannerSlide(bannerT, reduced), 0f);
            if (bannerGroup != null) bannerGroup.alpha *= HudMotion.BannerAlphaCap(bannerT, reduced);   // HlHud writes its alpha each frame; this only lowers it
            bannerMoved = true;
        }

        // GDD-D272: the step tick. The Uplink strip is gone (HlHud.StripText is always null); a row of the OBJECTIVES box turning Done
        // (DoneSerial) is the beat now: one soft tick, gated. The look (the check, the mini stamp, the lift) is ObjectivesBoxFeel's. The map
        // hiding the street HUD changes nothing here: the box stays up on the map.
        void TickSteps()
        {
            var box = hud.Objectives; if (box == null) return;
            int serial = box.DoneSerial;
            bool fire = doneKnown && serial > doneSeen;
            doneSeen = serial; doneKnown = true;
            if (!fire || raid.State != RaidState.Playing) return;
            var c = UiCues.BeatTick;
            if (Time.unscaledTime - lastBeat >= c.Gap) { lastBeat = Time.unscaledTime; UiSfx.Play(c); }
        }

        // a Bandwidth tick lighting: once per crossing, the tick pulses and the chime rises with the slot (one chime a frame, the highest)
        void TickBandwidth(float dt, bool reduced)
        {
            bool live = hud.StreetShown && raid.State == RaidState.Playing;
            int chime = -1;
            for (int i = 0; i < tick.Length; i++)
            {
                if (watch.Step(i, hud.TickLit(i), live)) { chime = i; tickT[i] = 0f; }
                if (tickT[i] < 0f || tick[i] == null) continue;
                tickT[i] += dt;
                float s = HudMotion.TickScale(tickT[i], reduced);
                tick[i].localScale = new Vector3(s, s, 1f);
                if (tickT[i] >= HudMotion.TickPulse) { tickT[i] = -1f; tick[i].localScale = Vector3.one; }
            }
            if (chime < 0) return;
            var c = UiCues.BwChime(chime);
            if (Time.unscaledTime - lastChime >= c.Gap) { lastChime = Time.unscaledTime; UiSfx.Play(c); }
        }
    }
}
