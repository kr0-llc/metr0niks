using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace Hardlight.Runtime.Ui
{
    /// <summary>
    /// GDD-D234 (juicer 2026-11-30): the numbers of the Alert Level panel's beat. Pure, so the caps and the timing are tested without a scene.
    /// The name strip scrolls with the Alert points (the Alert Level strip decision, RoR2): its place eases toward level + share (StripRate)
    /// and a level up adds no move of its own; the slide is the scroll catching up (from at most one name behind, settled under MaxBeat).
    /// A level up: the number punches
    /// (CrackdownStrip.Pulse: x1.3 over 0.6 s, from level 5 x1.5 over 0.8 s), the plate flashes once (one fade, never a strobe: a second
    /// flash waits FlashGap) and the pointer goes red to white. The whole beat is over in MaxBeat (0.8 s). The x2 switching on: the tag
    /// pops once and a quiet tick plays. The bar eases toward the share and its edge has a slow glint (1.2 Hz, CrackdownStrip.ShimmerHz,
    /// wider near the next level). Reduced effects: nothing moves, the flash is at a third, the glint holds still, the fill and the strip snap.
    /// </summary>
    public static class AlertBeat
    {
        public const float MaxBeat = 0.8f;
        public const float StripRate = 9f, StripSnap = 0.002f;                      // the strip's ease (1/s) and its snap (levels: under half a pixel)
        public const float FlashTime = 0.4f, FlashPeak = 0.45f, HardFlashTime = 0.6f, HardFlashPeak = 0.65f, FlashGap = 0.5f;
        public const float PointerTime = 0.35f;
        public const float LateTime = 0.3f, LateScale = 0.35f;
        public const float EdgeW = 6f, EdgeBase = 0.35f, EdgeSwell = 0.2f, EdgeSwellNear = 0.45f, ReducedShare = 0.35f;
        /// <summary>The x2 tick: quiet and low (the level up's siren stays in RosterCues).</summary>
        public static readonly Cue LateTick = new Cue { Sound = Sfx.BwTick, Volume = 0.45f, Pitch = 0.8f };

        /// <summary>The longest part of a level-up beat (the punch at level 5+); never past MaxBeat.</summary>
        public static float Duration(bool hard) => Mathf.Max(PointerTime, hard ? HardFlashTime : FlashTime, hard ? CrackdownStrip.HardPulseTime : CrackdownStrip.PulseTime);

        /// <summary>The strip's shown place (in levels: level + share at rest) one frame on: never more than one name behind the shown level,
        /// eased toward the target (level + share), snapped once within StripSnap. Reduced effects: the target, no smoothing.</summary>
        public static float Strip(float shown, float target, int level, float dt, bool reduced)
        {
            if (reduced || float.IsNaN(shown) || shown > target) return target;   // never runs ahead; a level down (dev) snaps
            float s = Mathf.Max(shown, level - 1f);
            s += (target - s) * (1f - Mathf.Exp(-StripRate * Mathf.Max(0f, dt)));
            return target - s < StripSnap ? target : s;
        }

        /// <summary>Seconds the strip takes to settle from one name behind (a level up the scroll had not started on).</summary>
        public static float CatchUpTime => Mathf.Log(1f / StripSnap) / StripRate;

        /// <summary>The number's scale (CrackdownStrip.Pulse; 1 under reduced effects).</summary>
        public static float Punch(float t, bool reduced, bool hard) => CrackdownStrip.Pulse(t, reduced, hard);

        /// <summary>The plate flash's alpha: one fade from the peak, a third under reduced effects.</summary>
        public static float Flash(float t, bool reduced, bool hard)
        {
            float time = hard ? HardFlashTime : FlashTime, peak = hard ? HardFlashPeak : FlashPeak;
            if (t < 0f || t >= time) return 0f;
            float k = 1f - t / time;
            return peak * k * k * (reduced ? 0.35f : 1f);
        }

        /// <summary>A new flash only FlashGap after the last one started (two quick levels give one flash, never a strobe).</summary>
        public static bool CanFlash(float sinceLast) => sinceLast >= FlashGap;

        /// <summary>The pointer: State red at the level up, back to white over PointerTime; white under reduced effects.</summary>
        public static Color Pointer(float t, bool reduced) => reduced || t < 0f || t >= PointerTime ? Color.white : Color.Lerp(CrackdownStrip.Red, Color.white, t / PointerTime);

        /// <summary>The x2 tag's pop: x1.35 easing to 1 over 0.3 s; 1 under reduced effects.</summary>
        public static float LatePop(float t, bool reduced)
        {
            if (reduced || t < 0f || t >= LateTime) return 1f;
            float k = 1f - t / LateTime;
            return 1f + LateScale * k * k;
        }

        /// <summary>The x2 tag's colour: white at the switch, its light red after LateTime; light red under reduced effects.</summary>
        public static Color LateColour(float t, bool reduced) => reduced || t < 0f || t >= LateTime ? CrackdownStrip.Hot : Color.Lerp(Color.white, CrackdownStrip.Hot, t / LateTime);

        /// <summary>The fill edge's alpha at clock t: a slow glint, wider near the next level; steady under reduced effects; none on an empty bar.</summary>
        public static float Edge(float clock, float share, bool reduced)
        {
            if (share <= 0.005f) return 0f;
            if (reduced) return EdgeBase;
            bool near = share >= CrackdownStrip.NearShare;
            return EdgeBase + (near ? EdgeSwellNear : EdgeSwell) * CrackdownStrip.Shimmer(clock, true, false);
        }

        /// <summary>The bar's shown fill: eased toward the share (CrackdownStrip.Ease); snaps under reduced effects.</summary>
        public static float Fill(float shown, float target, float dt, bool reduced)
        {
            float f = CrackdownStrip.Ease(shown, target, dt, reduced);
            return Mathf.Abs(f - target) < 0.0015f ? target : f;
        }
    }

    /// <summary>
    /// GDD-D234 (juicer 2026-11-30): drives the beat on the plain AlertLevelPanel. Reads the panel (LevelShown, FillShown) and the raid
    /// (CrackdownTierShare, CrackdownLate) after the panel's Tick; writes only view state (the strip's place through panel.SetStrip, the number's and the tag's scale,
    /// the flash overlay, the pointer's colour, the fill, the top-edge glow). The sim never waits for it (TDD-D16). Alphas go through
    /// CanvasRenderer.SetAlpha so the glint, the flash and the glow do not rebuild meshes; once a beat is over and the fill has settled only
    /// the fill edge's glint alpha is still written each frame (no layout or mesh change).
    /// Top-edge glow (kr0's Review Desk ruling 2026-11-20, item 6; review 2026-11-30 must-fix 2): on a level up a full-width State-red glow
    /// along the screen's top edge (CrackdownStrip.GlowH tall, behind the rest of the HUD), CrackdownStrip.Glow: one fade over 0.4 s (0.6 s
    /// from level 5), a third under reduced effects, none on the raid-start punch (GF-5), off between beats.
    /// </summary>
    public sealed class AlertLevelBeat
    {
        const float Idle = 99f;
        readonly AlertLevelPanel panel;
        readonly RectTransform fillRt, edge;
        readonly Image flash, edgeImg, pointerImg, topGlow;
        object raidFor;
        int level = -1; bool late, hard, flashHard;
        float beatT = Idle, flashT = Idle, punchT = Idle, lateT = Idle, glowT = Idle, shownFill, clock, strip = float.NaN; bool glowHard;
        bool pointerOn;

        public float BeatT => beatT;
        public float FlashT => flashT;
        public float FlashAlpha => flash.enabled ? flash.canvasRenderer.GetAlpha() : 0f;
        public float EdgeAlpha => edgeImg.canvasRenderer.GetAlpha();
        /// <summary>The top-edge glow image (null when the panel has no HUD root above the scrap count).</summary>
        public Image TopGlow => topGlow;
        /// <summary>The top-edge glow's alpha now (0 while it is off).</summary>
        public float TopGlowAlpha => topGlow != null && topGlow.gameObject.activeSelf ? topGlow.canvasRenderer.GetAlpha() : 0f;

        public AlertLevelBeat(AlertLevelPanel panel)
        {
            Debug.Assert(panel != null, nameof(panel));
            this.panel = panel;
            panel.StripDriven = true;   // the beat eases the strip; the panel stops snapping it
            pointerImg = panel.Pointer.GetComponent<Image>();
            // the number and the x2 tag punch from their left middle, not their top-left corner
            Repivot(panel.NumberText.rectTransform); Repivot(panel.LateText.rectTransform);
            // the plate flash: one State-red overlay behind the text (first child), off between beats (never the crew pink)
            flash = HlUi.Img(panel.Root, "LevelFlash", null, CrackdownStrip.Red, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            var fr = flash.rectTransform; fr.anchorMin = Vector2.zero; fr.anchorMax = Vector2.one; fr.offsetMin = fr.offsetMax = Vector2.zero;
            fr.SetSiblingIndex(0); flash.raycastTarget = false; flash.enabled = false;
            // the fill's edge glint: a thin light-red bar riding the fill's right end
            fillRt = (RectTransform)panel.Bar.Find("Fill");
            Debug.Assert(fillRt != null, "AlertLevelPanel bar has no Fill");
            edgeImg = HlUi.Img(fillRt, "Edge", null, CrackdownStrip.Hot, Vector2.zero, new Vector2(AlertBeat.EdgeW, 0f), new Vector2(0.5f, 0.5f));
            edge = edgeImg.rectTransform; edge.anchorMin = new Vector2(1f, 0f); edge.anchorMax = new Vector2(1f, 1f); edge.pivot = new Vector2(1f, 0.5f);
            edge.sizeDelta = new Vector2(AlertBeat.EdgeW, 0f); edge.anchoredPosition = Vector2.zero; edgeImg.raycastTarget = false;
            edgeImg.canvasRenderer.SetAlpha(0f);
            // the top-edge glow: across the whole screen on the HUD root (the scrap count's parent), first child so it sits behind the HUD
            var host = panel.Root.parent != null ? panel.Root.parent.parent : null;
            if (host != null)
            {
                topGlow = HlUi.Img(host, "AlertLevelGlow", EdgeSprite(), CrackdownStrip.Red, Vector2.zero, Vector2.zero, new Vector2(0.5f, 1f));
                var g = topGlow.rectTransform; g.anchorMin = new Vector2(0f, 1f); g.anchorMax = new Vector2(1f, 1f); g.pivot = new Vector2(0.5f, 1f);
                g.anchoredPosition = Vector2.zero; g.sizeDelta = new Vector2(0f, CrackdownStrip.GlowH);
                topGlow.type = Image.Type.Simple; topGlow.raycastTarget = false; g.SetAsFirstSibling(); topGlow.gameObject.SetActive(false);
            }
        }

        // A soft vertical fade: opaque at the top, gone at the bottom (built once; tinted by the Image).
        static Sprite edgeSprite;
        static Sprite EdgeSprite()
        {
            if (edgeSprite != null) return edgeSprite;
            const int n = 32; var t = new Texture2D(1, n, TextureFormat.RGBA32, false) { name = "alert level edge", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            for (int y = 0; y < n; y++) { float a = y / (float)(n - 1); t.SetPixel(0, y, new Color(1, 1, 1, a * a)); }
            t.Apply();
            return edgeSprite = Sprite.Create(t, new Rect(0, 0, 1, n), new Vector2(0.5f, 0.5f), 100f);
        }

        static void Repivot(RectTransform rt)
        {
            var size = rt.sizeDelta; var p = rt.anchoredPosition;
            rt.pivot = new Vector2(0f, 0.5f); rt.anchoredPosition = new Vector2(p.x, p.y - size.y * 0.5f);
        }

        /// <summary>Once a frame, after AlertLevelPanel.Tick; dt unscaled (the beat finishes through a client hit-stop).</summary>
        public void Tick(Raid r, float dt, bool reduced)
        {
            if (!panel.Visible || r == null) return;
            dt = Mathf.Max(0f, dt); clock += dt;
            float share = Mathf.Clamp01(r.CrackdownTierShare);
            if (!ReferenceEquals(r, raidFor))
            {
                // a new raid: no level-up beat for the start level; the GF-5 drop pulse (number only, silent) when it starts above 0
                raidFor = r; level = panel.LevelShown; late = CrackdownStrip.LateShown(r); shownFill = share;
                hard = CrackdownStrip.Hard(level); beatT = Idle; flashT = Idle; lateT = Idle; pointerOn = false;
                punchT = level > 0 ? 0f : Idle;
                strip = level + share;   // the strip starts where the raid is: no scroll in from level 0
                pointerImg.color = Color.white;
                panel.LateText.color = CrackdownStrip.Hot; panel.LateText.rectTransform.localScale = Vector3.one;
                flash.enabled = false;
                glowT = Idle; if (topGlow != null && topGlow.gameObject.activeSelf) topGlow.gameObject.SetActive(false);   // GF-5: the start punch is silent
            }
            else
            {
                beatT += dt; flashT += dt; punchT += dt; lateT += dt; glowT += dt;
                int now = panel.LevelShown;
                if (now > level)
                {
                    hard = CrackdownStrip.Hard(now);
                    beatT = 0f; punchT = 0f; pointerOn = true; shownFill = 0f;   // the bar is spent and refills; no reel move here: the strip catches up
                    if (AlertBeat.CanFlash(flashT)) { flashT = 0f; flashHard = hard; flash.enabled = true; }
                    glowT = 0f; glowHard = hard;
                }
                else if (now < level) { hard = CrackdownStrip.Hard(now); shownFill = share; strip = float.NaN; }
                level = now;
                bool lateNow = CrackdownStrip.LateShown(r);
                if (lateNow && !late) { lateT = 0f; UiSfx.Play(AlertBeat.LateTick); }
                late = lateNow;
            }

            // the strip: eased toward level + share (the panel writes the reel and the fades only when the place changed)
            int lvl = panel.LevelShown;
            strip = AlertBeat.Strip(strip, lvl + share, lvl, dt, reduced);
            panel.SetStrip(strip - lvl);
            // the pointer
            if (pointerOn)
            {
                pointerImg.color = AlertBeat.Pointer(beatT, reduced);
                if (beatT >= AlertBeat.PointerTime || reduced) pointerOn = false;
            }
            // the number punch (also the drop pulse)
            if (punchT <= AlertBeat.MaxBeat + 0.05f)
                panel.NumberText.rectTransform.localScale = Vector3.one * AlertBeat.Punch(punchT, reduced, hard);
            // the plate flash
            if (flash.enabled)
            {
                float a = AlertBeat.Flash(flashT, reduced, flashHard);
                if (a <= 0f) flash.enabled = false; else flash.canvasRenderer.SetAlpha(a);
            }
            // the top-edge glow
            if (topGlow != null)
            {
                float ga = CrackdownStrip.Glow(glowT, reduced, glowHard);
                bool lit = ga > 0.001f;
                if (topGlow.gameObject.activeSelf != lit) topGlow.gameObject.SetActive(lit);
                if (lit) topGlow.canvasRenderer.SetAlpha(ga);
            }
            // the x2 tick
            if (lateT <= AlertBeat.LateTime + 0.05f)
            {
                panel.LateText.rectTransform.localScale = Vector3.one * AlertBeat.LatePop(lateT, reduced);
                panel.LateText.color = AlertBeat.LateColour(lateT, reduced);
            }
            // the eased fill and its glint (the panel set the raw share this frame only if it changed; the beat owns what is shown)
            float f = AlertBeat.Fill(shownFill, share, dt, reduced);
            if (f != shownFill || fillRt.anchorMax.x != f) { shownFill = f; fillRt.anchorMax = new Vector2(f, 1f); }
            edgeImg.canvasRenderer.SetAlpha(AlertBeat.Edge(clock, f, reduced));
        }
    }
}
