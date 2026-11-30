using System.Collections.Generic;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace Hardlight.Runtime.Ui
{
    // GDD-D221 (Accepted, kr0 2026-11-30) part 1: as an Uplink boss lands, one line under its banner says what dies with it: only the units it
    // called (kr0 2026-11-30: its drones and tick swarms; the Warden's belly ticks). The words are here and only here.
    public static class BossWipeWords
    {
        public const string Juggernaut = "ITS DRONES AND TICK SWARMS DIE WITH IT";
        public const string Warden = "ITS TICKS DIE WITH IT";
        public const float Seconds = 3f, FadeOut = 0.4f, Gap = 6f;   // shown 3 s, fading over the last 0.4; 6 px under the banner
        /// The 3 s start once the boss's name card (HlHud's TickBanner, BossBanner.Seconds) has cleared, so the line is never under it.
        public const float AfterCard = BossBanner.Seconds;
        /// Juice: a dark ink plate behind the red line so it reads on a busy street; padded round the text, never wider than 1.2 bars.
        public const float PlatePadX = 18f, PlatePadY = 6f, PlateAlpha = 0.82f;

        /// The plate's size for a line of `textSize`, capped at 1.2 times the boss bar's width.
        public static Vector2 PlateSize(Vector2 textSize, float barW) =>
            new Vector2(Mathf.Min(barW * 1.2f, textSize.x + 2f * PlatePadX), textSize.y + 2f * PlatePadY);

        /// The line for this boss (the Warden has a WardenState).
        public static string For(Enemy boss) => boss != null && boss.W != null ? Warden : Juggernaut;

        /// The line's alpha t seconds after it showed (reduced effects: the same fade, no pop; there is no pulse to drop).
        public static float Alpha(float t) => t < 0f || t >= Seconds ? 0f : Mathf.Clamp01((Seconds - t) / FadeOut);

        /// The landed boss the banner is up for, or null.
        public static Enemy LandedBoss(Raid raid)
        {
            if (raid == null) return null;
            foreach (var e in raid.Enemies) if (e.Alive && e.Kind == EnemyKind.Boss && !e.Dropping) return e;
            return null;
        }
    }

    // The view: its own canvas; the line sits under HlHud's boss bar rect (canvas pixels, bottom-left origin) and shows once per boss.
    public sealed class BossWipeCallout : MonoBehaviour
    {
        HlRunner runner;
        Raid bound;
        Canvas canvas; Text line; Image plate;
        readonly HashSet<int> shown = new HashSet<int>();
        float t = -1e6f;   // seconds since the line showed; under 0 while the name card is up

        /// Tests: the line now ("" when hidden), and how many times it showed this raid.
        public string Text => line != null && line.enabled ? line.text : "";
        public int Shows { get; private set; }
        /// Tests: whether the backing plate is up now.
        public bool PlateShown => plate != null && plate.enabled;

        public void Init(HlRunner r)
        {
            runner = r;
            canvas = HlUi.Canvas("boss wipe callout", 12); canvas.transform.SetParent(transform, false);
            plate = HlUi.Img(canvas.transform, "boss wipe plate", HlUi.Panel, HlUi.Dark, Vector2.zero, new Vector2(BossBarPlace.BarW, 40f), Vector2.zero);
            plate.rectTransform.pivot = new Vector2(0.5f, 1f); plate.enabled = false;
            line = HlUi.Label(canvas.transform, "", 26, HlPalette.GovGlow, Vector2.zero, new Vector2(BossBarPlace.BarW, 40f), TextAnchor.MiddleCenter, true, 2f);
            line.horizontalOverflow = HorizontalWrapMode.Overflow;
            var rt = line.rectTransform; rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = new Vector2(0.5f, 1f);
            line.enabled = false;
        }

        void OnDestroy() { if (canvas != null) { if (Application.isPlaying) Destroy(canvas.gameObject); else DestroyImmediate(canvas.gameObject); } }

        void Update()
        {
            if (runner == null) return;
            Rect bar = runner.Hud != null ? runner.Hud.BossBarRect : default;
            Tick(runner.Paused ? 0f : Time.deltaTime, runner.Raid, bar);   // scaled game time, held while paused: never fades out behind the pause menu
        }

        /// One frame: latch a newly landed boss, then place and fade the line under `bar` (falls back to the bar's home band).
        public void Tick(float dt, Raid raid, Rect bar)
        {
            if (!ReferenceEquals(raid, bound)) { bound = raid; shown.Clear(); t = -1e6f; Shows = 0; }
            if (line == null) return;
            var boss = BossWipeWords.LandedBoss(raid);
            if (boss != null && shown.Add(boss.Id)) { line.text = BossWipeWords.For(boss); t = -BossWipeWords.AfterCard; Shows++; }
            else if (t > -1e5f && t < BossWipeWords.Seconds) t += dt;
            bool live = raid != null && raid.State == RaidState.Playing && boss != null;
            float a = live ? BossWipeWords.Alpha(t) : 0f;
            line.enabled = a > 0f;
            if (plate != null) plate.enabled = line.enabled;
            if (!line.enabled) return;
            var size = ((RectTransform)canvas.transform).rect.size;
            if (bar.y <= 0f) bar = BossBarPlace.BarAt(BossBarPlace.TopY(size), size);
            line.rectTransform.anchoredPosition = new Vector2(bar.center.x, bar.yMin - BossWipeWords.Gap);
            var c = line.color; c.a = a; line.color = c;
            if (plate != null)
            {
                var prt = plate.rectTransform;
                prt.sizeDelta = BossWipeWords.PlateSize(new Vector2(line.preferredWidth, line.rectTransform.rect.height), Mathf.Max(bar.width, BossBarPlace.BarW));
                prt.anchoredPosition = line.rectTransform.anchoredPosition + new Vector2(0f, BossWipeWords.PlatePadY);
                var pc = HlUi.Dark; pc.a = BossWipeWords.PlateAlpha * a; plate.color = pc;
            }
        }
    }
}
