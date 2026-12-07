using Hardlight.Sim;
using UnityEngine;

namespace Hardlight.Runtime.Feel
{
    // GDD-D272 (HUD layout A) juice: the deal-in after DROP IN and the deal-out at the mission's end. The pure numbers, so the EditMode tests
    // read them (HardlightHudDealFeelTests). Reduced effects: no slide, no unroll, no pop, no rise; the same timings as alpha fades.
    public static partial class HudMotion
    {
        // deal-in, seconds from the HUD showing for a new raid (First Light keeps its own reveal, GDD-D250)
        public const float DealAlertX = 440f, DealAlertTime = 0.25f;                                    // the Alert Level panel slides in from the right
        public const float DealUnrollAt = 0.1f, DealUnroll = 0.15f;                                    // the OBJECTIVES head unrolls (scale y 0 to 1)
        public const float DealRowsAt = DealUnrollAt + DealUnroll, DealRowGap = 0.08f, RowWrite = 0.15f, RowWriteX = 24f;   // rows write in, 0.08 s apart
        public const float DealScrapAt = 0.05f, DealScrapTime = 0.2f, ScrapFrom = 0.6f, ScrapOver = 1.08f, ScrapPeakAt = 0.6f;   // the scrap plate pops
        public const float DealVitalsAt = 0.1f, DealVitalsTime = 0.2f, DealVitalsY = -60f;            // the vitals rise
        public const float DealTilesAt = 0.2f, DealTileGap = 0.05f, DealTileTime = 0.15f, DealTileY = -40f;   // the tiles deal in left to right
        public const int DealTileMax = 6, DealRowMax = Ui.ObjectivesBox.Slots;
        public const float DealInTotal = DealRowsAt + (DealRowMax - 1) * DealRowGap + RowWrite;      // 0.8 s: the last row written
        // deal-out, seconds from the raid leaving Playing; all of it inside 0.2 s, before the receipt (HlGame shows it 1.6 s later)
        public const float DealOutTotal = 0.2f;
        public const float OutAlertAt = 0f, OutAlertTime = 0.15f, OutBoxAt = 0f, OutBoxTime = 0.12f, OutScrapAt = 0.02f, OutScrapTime = 0.15f;
        public const float OutVitalsAt = 0.05f, OutVitalsTime = 0.15f, OutTileGap = 0.015f, OutTileTime = 0.12f;
        // the Netsight map closing: the street pieces it hid fade back (the HUD's SetShown stays the truth; it hides them at once)
        public const float MapFade = 0.15f;

        /// Ease-out cubic (Clamp01 lives in HudFeel.cs's part) of k in 0..1.
        public static float EaseOut(float k) { k = Clamp01(k); float u = 1f - k; return 1f - u * u * u; }
        /// Linear progress of a piece that starts at `at` and lasts `dur` (0 before, 1 after): every alpha fade.
        public static float Fade(float t, float at, float dur) => dur <= 0f ? (t >= at ? 1f : 0f) : Clamp01((t - at) / dur);
        /// The eased progress (0 to 1) of a dealt piece at t: ease-out over [at, at + dur].
        public static float Deal(float t, float at, float dur) => EaseOut(Fade(t, at, dur));
        /// The eased progress of a piece dealt out: ease-in (it accelerates away).
        public static float DealOut(float t, float at, float dur) { float k = Fade(t, at, dur); return k * k; }

        public static float AlertInX(float t, bool reduced) => reduced ? 0f : DealAlertX * (1f - Deal(t, 0f, DealAlertTime));
        public static float AlertInAlpha(float t, bool reduced) => reduced ? Fade(t, 0f, DealAlertTime) : 1f;
        public static float BoxUnrollY(float t, bool reduced) => reduced ? 1f : Deal(t, DealUnrollAt, DealUnroll);
        public static float BoxInAlpha(float t, bool reduced) => reduced ? Fade(t, DealUnrollAt, DealUnroll) : 1f;
        public static float RowAt(int i) => DealRowsAt + i * DealRowGap;
        public static float RowInX(int i, float t, bool reduced) => reduced ? 0f : RowWriteX * (1f - Deal(t, RowAt(i), RowWrite));
        public static float RowInAlpha(int i, float t) => Fade(t, RowAt(i), RowWrite);
        /// The scrap plate's pop: 0.6 up to 1.08 at 60% of its time, then down to 1. Reduced: 1.
        public static float ScrapInScale(float t, bool reduced)
        {
            if (reduced) return 1f;
            float k = Fade(t, DealScrapAt, DealScrapTime);
            if (k < ScrapPeakAt) return ScrapFrom + (ScrapOver - ScrapFrom) * EaseOut(k / ScrapPeakAt);
            return ScrapOver + (1f - ScrapOver) * EaseOut((k - ScrapPeakAt) / (1f - ScrapPeakAt));
        }
        public static float ScrapInAlpha(float t, bool reduced) => Fade(t, DealScrapAt, reduced ? DealScrapTime : DealScrapTime * 0.4f);
        public static float VitalsInY(float t, bool reduced) => reduced ? 0f : DealVitalsY * (1f - Deal(t, DealVitalsAt, DealVitalsTime));
        public static float VitalsInAlpha(float t) => Fade(t, DealVitalsAt, DealVitalsTime);
        public static float TileAt(int i) => DealTilesAt + i * DealTileGap;
        public static float TileInY(int i, float t, bool reduced) => reduced ? 0f : DealTileY * (1f - Deal(t, TileAt(i), DealTileTime));
        public static float TileInAlpha(int i, float t) => Fade(t, TileAt(i), DealTileTime);

        public static float AlertOutX(float t, bool reduced) => reduced ? 0f : DealAlertX * DealOut(t, OutAlertAt, OutAlertTime);
        public static float AlertOutAlpha(float t, bool reduced) => reduced ? 1f - Fade(t, OutAlertAt, OutAlertTime) : 1f;
        public static float BoxOutY(float t, bool reduced) => reduced ? 1f : 1f - DealOut(t, OutBoxAt, OutBoxTime);
        public static float BoxOutAlpha(float t) => 1f - Fade(t, OutBoxAt, OutBoxTime);
        public static float ScrapOutScale(float t, bool reduced) => reduced ? 1f : 1f + (ScrapFrom - 1f) * DealOut(t, OutScrapAt, OutScrapTime);
        public static float ScrapOutAlpha(float t) => 1f - Fade(t, OutScrapAt, OutScrapTime);
        public static float VitalsOutY(float t, bool reduced) => reduced ? 0f : DealVitalsY * DealOut(t, OutVitalsAt, OutVitalsTime);
        public static float VitalsOutAlpha(float t) => 1f - Fade(t, OutVitalsAt, OutVitalsTime);
        /// Tiles leave right to left: the rightmost of n first.
        public static float TileOutAt(int i, int n) => OutTileGap * Mathf.Max(0, n - 1 - i);
        public static float TileOutY(int i, int n, float t, bool reduced) => reduced ? 0f : DealTileY * DealOut(t, TileOutAt(i, n), OutTileTime);
        public static float TileOutAlpha(int i, int n, float t) => 1f - Fade(t, TileOutAt(i, n), OutTileTime);
        /// When the last piece of the deal-out is gone (tests: at most DealOutTotal).
        public static float DealOutEnd => Mathf.Max(Mathf.Max(OutAlertAt + OutAlertTime, OutBoxAt + OutBoxTime), Mathf.Max(Mathf.Max(OutScrapAt + OutScrapTime, OutVitalsAt + OutVitalsTime), TileOutAt(0, DealTileMax) + OutTileTime));

        /// UiNudge: did someone else write the value? Half a pixel (0.001 of scale or alpha) of slack: reading anchoredPosition back off a RectTransform
        /// near x 1500 drifts by float rounding, past Vector2's 1e-5 equality, and one such frame used to adopt the dealt offset as the base for
        /// good (capture 2026-12-07: the Alert Level panel stuck 63 px right, the vitals 60 px low, after an Uplink deal-in).
        public static bool NudgeMoved(Vector2 now, Vector2 wrote) => (now - wrote).sqrMagnitude > 0.25f;
        public static bool NudgeScaled(Vector3 now, Vector3 wrote) => (now - wrote).sqrMagnitude > 1e-6f;
        public static bool NudgeFaded(float now, float wrote) => Mathf.Abs(now - wrote) > 1e-3f;
        // the deal's two sounds: a soft paper whoosh in, a softer one out (no click per piece: the drop is already loud)
        public static Cue DealInCue => new Cue { Sound = Sfx.Whoosh, Volume = 0.25f, Pitch = 1.4f, Gap = 0.5f };
        public static Cue DealOutCue => new Cue { Sound = Sfx.Whoosh, Volume = 0.2f, Pitch = 1.6f, Gap = 0.5f };
    }

    /// <summary>One HUD piece the feel layer moves without owning it: an offset, a scale and an alpha multiplier laid on the piece's own
    /// values. When the HUD rewrites a value (a relayout, a tile's alpha each frame), the nudge takes that as the new base, so it never
    /// fights the HUD; Release puts back only the values the HUD has not rewritten since. Allocates nothing per frame.</summary>
    sealed class UiNudge
    {
        RectTransform rt; CanvasGroup g; bool addGroup;
        Vector2 basePos, wrotePos; Vector3 baseScale, wroteScale; float baseA = 1f, wroteA = -1f; bool on;

        public UiNudge(bool addGroup = false) { this.addGroup = addGroup; }
        public RectTransform Rt => rt;
        public bool On => on;
        /// The piece's alpha before the nudge (its group's own alpha now when idle).
        public float BaseAlpha => on ? baseA : g != null ? g.alpha : 1f;

        /// Follows this piece (releases the last one if it changed). GetComponent only on a change.
        public void Track(RectTransform r)
        {
            if (ReferenceEquals(r, rt)) return;
            Release();
            rt = r; g = null;
            if (r == null) return;
            g = r.GetComponent<CanvasGroup>();
            if (g == null && addGroup) { g = r.gameObject.AddComponent<CanvasGroup>(); g.interactable = false; g.blocksRaycasts = false; }
        }

        public void Apply(Vector2 off, Vector2 scale, float alphaMul)
        {
            if (rt == null) return;
            if (!on) { basePos = rt.anchoredPosition; baseScale = rt.localScale; baseA = g != null ? g.alpha : 1f; on = true; }
            else
            {
                if (HudMotion.NudgeMoved(rt.anchoredPosition, wrotePos)) basePos = rt.anchoredPosition;   // the HUD laid it out again
                if (HudMotion.NudgeScaled(rt.localScale, wroteScale)) baseScale = rt.localScale;
                if (g != null && HudMotion.NudgeFaded(g.alpha, wroteA)) baseA = g.alpha;
            }
            wrotePos = basePos + off; rt.anchoredPosition = wrotePos;
            wroteScale = new Vector3(baseScale.x * scale.x, baseScale.y * scale.y, baseScale.z); rt.localScale = wroteScale;
            if (g != null) { wroteA = Mathf.Clamp01(baseA * alphaMul); g.alpha = wroteA; }
        }

        public void Release()
        {
            if (on && rt != null)
            {
                if (!HudMotion.NudgeMoved(rt.anchoredPosition, wrotePos)) rt.anchoredPosition = basePos;
                if (!HudMotion.NudgeScaled(rt.localScale, wroteScale)) rt.localScale = baseScale;
                if (g != null && !HudMotion.NudgeFaded(g.alpha, wroteA)) g.alpha = baseA;
            }
            on = false;
        }
    }

    /// <summary>GDD-D272 juice: the HUD dealt in after DROP IN (Alert Level panel, scrap plate, vitals, power tiles; the OBJECTIVES box through
    /// ObjectivesBoxFeel) and dealt out in 0.2 s when the raid ends. First Light keeps its own reveal (GDD-D250): no deal-in there. Also the
    /// Netsight map closing fades the scrap plate and the vitals back in. Reads HlHud's public hooks; writes only offsets, scales and group
    /// alphas over the HUD's own values (UiNudge); never text, colour or layout. Ticked by HudFeel.</summary>
    public sealed class HudDealFeel
    {
        HlHud hud; ObjectivesBoxFeel box;
        readonly UiNudge alert = new UiNudge(), scrap = new UiNudge(), vitals = new UiNudge(addGroup: true);
        readonly UiNudge[] tiles = new UiNudge[HudMotion.DealTileMax];
        object dealtFor, outFor;
        float inT = -1f, outT = -1f, mapT = -1f; int outTiles; bool street = true;

        public HudDealFeel() { for (int i = 0; i < tiles.Length; i++) tiles[i] = new UiNudge(); }
        /// Tests and the verifier: seconds into the deal-in (negative: none running), into the deal-out.
        public float InT => inT;
        public float OutT => outT;

        public void Bind(HlHud h, ObjectivesBoxFeel b) { Release(); hud = h; box = b; dealtFor = null; outFor = null; }

        /// Puts every piece back (a new raid, the HUD gone).
        public void Release()
        {
            alert.Release(); scrap.Release(); vitals.Release();
            for (int i = 0; i < tiles.Length; i++) tiles[i].Release();
            inT = -1f; outT = -1f; mapT = -1f; street = true;
        }

        public void Tick(Raid r, float dt, bool reduced)
        {
            if (hud == null || r == null) return;
            bool shown = hud.isActiveAndEnabled;
            if (shown && r.State == RaidState.Playing && !ReferenceEquals(dealtFor, r))
            {
                dealtFor = r; outFor = null; outT = -1f;
                if (!r.FlOn) { inT = 0f; box?.StartDeal(); UiSfx.Play(HudMotion.DealInCue); }   // GDD-D250: First Light reveals piece by piece
            }
            else if (shown && r.State != RaidState.Playing && ReferenceEquals(dealtFor, r) && !ReferenceEquals(outFor, r))
            {
                outFor = r; inT = -1f; mapT = -1f; outT = 0f; outTiles = Mathf.Min(hud.TilesShown, tiles.Length);
                box?.StartDealOut(); UiSfx.Play(HudMotion.DealOutCue);
            }
            if (!shown) return;
            // the map closing: scrap and vitals fade back (not during a deal)
            bool st = hud.StreetShown;
            if (st && !street && inT < 0f && outT < 0f) mapT = 0f;
            street = st;
            if (outT >= 0f) { outT += dt; DealOutFrame(reduced); return; }   // held at the end until the raid changes (the HUD may rewrite)
            if (inT >= 0f)
            {
                inT += dt; DealInFrame(reduced);
                if (inT >= HudMotion.DealInTotal) { inT = -1f; ReleasePieces(); }
                return;
            }
            if (mapT >= 0f)
            {
                mapT += dt;
                float a = HudMotion.Fade(mapT, 0f, HudMotion.MapFade);
                scrap.Track(hud.ScrapRoot); vitals.Track(hud.Vitals);
                scrap.Apply(Vector2.zero, Vector2.one, a); vitals.Apply(Vector2.zero, Vector2.one, a);
                if (mapT >= HudMotion.MapFade) { mapT = -1f; scrap.Release(); vitals.Release(); }
            }
        }

        void ReleasePieces() { alert.Release(); scrap.Release(); vitals.Release(); for (int i = 0; i < tiles.Length; i++) tiles[i].Release(); }

        void DealInFrame(bool reduced)
        {
            float t = inT;
            alert.Track(hud.AlertLevel != null ? hud.AlertLevel.Root : null);
            alert.Apply(new Vector2(HudMotion.AlertInX(t, reduced), 0f), Vector2.one, HudMotion.AlertInAlpha(t, reduced));
            scrap.Track(hud.ScrapRoot);
            float s = HudMotion.ScrapInScale(t, reduced);
            scrap.Apply(Vector2.zero, new Vector2(s, s), HudMotion.ScrapInAlpha(t, reduced));
            vitals.Track(hud.Vitals);
            vitals.Apply(new Vector2(0f, HudMotion.VitalsInY(t, reduced)), Vector2.one, HudMotion.VitalsInAlpha(t));
            int n = Mathf.Min(hud.TilesShown, tiles.Length);
            for (int i = 0; i < tiles.Length; i++)
            {
                if (i >= n) { tiles[i].Release(); continue; }
                tiles[i].Track(hud.Tile(i));
                tiles[i].Apply(new Vector2(0f, HudMotion.TileInY(i, t, reduced)), Vector2.one, HudMotion.TileInAlpha(i, t));
            }
        }

        void DealOutFrame(bool reduced)
        {
            float t = outT;
            alert.Track(hud.AlertLevel != null ? hud.AlertLevel.Root : null);
            alert.Apply(new Vector2(HudMotion.AlertOutX(t, reduced), 0f), Vector2.one, HudMotion.AlertOutAlpha(t, reduced));
            scrap.Track(hud.ScrapRoot);
            float s = HudMotion.ScrapOutScale(t, reduced);
            scrap.Apply(Vector2.zero, new Vector2(s, s), HudMotion.ScrapOutAlpha(t));
            vitals.Track(hud.Vitals);
            vitals.Apply(new Vector2(0f, HudMotion.VitalsOutY(t, reduced)), Vector2.one, HudMotion.VitalsOutAlpha(t));
            for (int i = 0; i < tiles.Length; i++)
            {
                if (i >= outTiles) { tiles[i].Release(); continue; }
                var rt = hud.Tile(i); if (rt != null) tiles[i].Track(rt);
                tiles[i].Apply(new Vector2(0f, HudMotion.TileOutY(i, outTiles, t, reduced)), Vector2.one, HudMotion.TileOutAlpha(i, outTiles, t));
            }
        }
    }
}
