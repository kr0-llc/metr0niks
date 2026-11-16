using Hardlight.Sim;
using Metr0niks.Core;
using UnityEngine;

namespace Hardlight.Runtime.Feel
{
    // The pure motion numbers behind the raid HUD's beats (UI build S2 juice, 2026-11-16), so the EditMode tests read them.
    // Reduced effects (FeelSettings.Reduced): no slam, no slide, no pop, no pulse; the HUD's own fades and the sounds stay.
    public static class HudMotion
    {
        // the JUGGERNAUT banner: slams down in BannerSlam, holds (the three-frame hold is the first frames at 1), slides out over the
        // last BannerOut of BossBanner.Seconds, so it is off the crosshair by then
        public const float BannerFrom = 1.5f, BannerSlam = 0.1f, BannerOut = 0.25f, BannerSlideX = 2400f;
        // an Uplink beat change pops its strip; a Bandwidth tick lighting pulses
        public const float StripFrom = 1.08f, StripPop = 0.1f;
        public const float TickPeak = 2.2f, TickPulse = 0.25f;

        static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;

        /// The banner's scale t seconds after it lands. Reduced: 1.
        public static float BannerScale(float t, bool reduced)
        {
            if (reduced || t < 0f) return 1f;
            float k = Clamp01(t / BannerSlam);
            return BannerFrom + (1f - BannerFrom) * k * k;
        }

        /// The banner's slide to the right (px) at t: 0 until the last BannerOut of its time, then accelerating out. Reduced: 0.
        public static float BannerSlide(float t, float seconds, bool reduced)
        {
            if (reduced) return 0f;
            float k = Clamp01((t - (seconds - BannerOut)) / BannerOut);
            return BannerSlideX * k * k;
        }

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

        /// The beat a strip line says, without its numbers: "HOLD THE ZONE · 40%" and "· 41%" are one beat, so the count never ticks.
        public static string BeatOf(string strip)
        {
            if (string.IsNullOrEmpty(strip)) return null;
            var sb = new System.Text.StringBuilder(strip.Length);
            foreach (char c in strip) if (!char.IsDigit(c)) sb.Append(c);
            return sb.ToString();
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

    // The raid HUD's feel layer: the JUGGERNAUT banner's slam, hold and slide-out (HlHud.BannerRoot, BannerCount), the Uplink strip's pop and
    // soft tick on a beat change (HlHud.StripText), the Bandwidth tick's pulse and chime when it lights (HlHud.TickLit). Runs after
    // HlRunner.Update has ticked the HUD (LateUpdate), so it rides on the HUD's own values. Reads only; never writes game state.
    public sealed class HudFeel : MonoBehaviour
    {
        HlRunner run; HlHud hud; Raid raid; float findT;
        RectTransform banner, extract; readonly RectTransform[] tick = new RectTransform[Loadout.HandSize];
        Vector2 bannerAt; int bannerSeen; float bannerT = -1f; bool bannerMoved;
        string beat, stripSeen; bool beatKnown; float stripT = -1f, lastBeat = -9f, lastChime = -9f;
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
            banner = hud.BannerRoot; bannerAt = banner.anchoredPosition; bannerSeen = hud.BannerCount; bannerT = -1f; bannerMoved = false;
            extract = Find(hud.transform, "Extract");
            for (int i = 0; i < tick.Length; i++) tick[i] = Find(hud.transform, "tick" + (i + 1));
        }

        void LateUpdate()
        {
            if (run == null || hud == null)
            {
                run = null; hud = null;
                if ((findT -= Time.unscaledDeltaTime) > 0f) return;
                findT = 1f;
                var r = HlRunner.Instance; if (r == null || r.Hud == null) return;
                Bind(r);
            }
            if (!ReferenceEquals(run.Raid, raid)) { raid = run.Raid; watch.Reset(); beatKnown = false; stripSeen = null; stripT = -1f; for (int i = 0; i < tickT.Length; i++) tickT[i] = -1f; }
            if (raid == null) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
            bool reduced = FeelSettings.Reduced;
            TickBanner(dt, reduced);
            TickStrip(dt, reduced);
            TickBandwidth(dt, reduced);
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
            banner.anchoredPosition = bannerAt + new Vector2(HudMotion.BannerSlide(bannerT, BossBanner.Seconds, reduced), 0f);
            bannerMoved = true;
        }

        // the Uplink strip: a new beat (not a new number) pops the card and ticks once; the map hiding the strip is not a change
        void TickStrip(float dt, bool reduced)
        {
            if (!hud.StreetShown) return;
            string text = hud.StripText;
            if (!ReferenceEquals(text, stripSeen)) { stripSeen = text; string now = HudMotion.BeatOf(text); if (now != beat) Beat(now); }   // the HUD builds its strings only on a change: no garbage per frame
            if (stripT < 0f || extract == null) return;
            stripT += dt;
            float s = HudMotion.StripScale(stripT, reduced);
            if (extract.gameObject.activeInHierarchy && s > extract.localScale.x) extract.localScale = new Vector3(s, s, 1f);   // never under the HUD's own pop
            if (stripT >= HudMotion.StripPop) stripT = -1f;
        }

        void Beat(string now)
        {

            bool fire = beatKnown && now != null;
            beat = now; beatKnown = true;
            if (!fire) return;
            stripT = 0f;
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
