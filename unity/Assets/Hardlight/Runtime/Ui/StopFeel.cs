using Hardlight.Runtime.Feel;
using Metr0niks.Core;
using UnityEngine;

namespace Hardlight.Runtime.Ui
{
    // GDD-D153 juicer pass (game-feel audit 2026-11-20, GF-2, GF-3): the pure numbers behind the Unknown stop's feel, so EditMode reads them.
    // The stop screen (SafehouseScreen) and the city map only apply them; nothing here decides a buy or a deal. Times are seconds of unscaled
    // time. Reduced effects (FeelSettings.Reduced): no scale, no shake; what is left is a fade, and the flash at a third.
    //   The reveal: the report fades into ink with a big "?" on it; the "?" swells and the ink lifts off the stop (RevealTime), then the stop's
    //   own sound plays once (RevealCue). It never blocks a click: the screen is live under it, so it is skippable by playing on.
    //   A buy or a deal: Dao's register (the garage's GarageSound.Register), a stamp (SOLD at the stall, TAKEN for a deal or a vow) slammed on
    //   with the report stamp's thud, and the bank line counting down to the new bank with the garage's scrap ticks (GarageCues.CountShown).
    //   A malfunction: a MALFUNCTION stamp in the State's red, a short shake of the panel and one red flash (never a strobe).
    public static class StopFeel
    {
        /// The route chip and the route line show an Unknown step as "?" (GDD-D153 (11): UNKNOWN is its label, "?" its mark on the route).
        public const string UnknownMark = "?";
        public static string RouteName(StepKind k) => k == StepKind.Unknown ? UnknownMark : OpFlow.Name(k);

        // ---- the "?" on the city map's route (kr0 2026-11-21: the "?" stops must read as animated): each "?" chip breathes, a little apart
        public const float ChipHz = 1.2f, ChipScale = 0.07f, ChipGlow = 0.5f, ChipStagger = 0.35f;
        public const int ChipMarkSize = 26;   // the "?" is drawn larger than the chip's 17 pt step names

        /// The route chip's text for step i: missions keep their names; an Unknown step's "?" is larger and bold (rich text).
        public static string ChipText(int i, StepKind k) => k == StepKind.Unknown ? $"{i + 1}  <size={ChipMarkSize}><b>{UnknownMark}</b></size>" : $"{i + 1}  {OpFlow.Name(k)}";

        /// The breath of a "?" chip, 0 to 1, at real time t for chip i (staggered so two "?" chips do not pulse as one). Reduced effects: 0, steady.
        public static float ChipBreath(float t, int i, bool reduced) => reduced ? 0f : 0.5f - 0.5f * Mathf.Cos((t + i * ChipStagger) * 2f * Mathf.PI * ChipHz);

        /// The chip's scale for a breath: 1 to 1 + ChipScale.
        public static float ChipPulseScale(float breath) => 1f + ChipScale * breath;

        /// The chip's colour for a breath: the stop amber, up to ChipGlow of the way to white at the top of the breath.
        public static Color ChipColour(Color amber, float breath) => Color.Lerp(amber, Color.white, ChipGlow * breath);

        // ---- the "?" reveal
        public const float RevealTime = 0.8f, RevealHold = 0.25f, ReducedReveal = 0.3f, MarkFrom = 1f, MarkTo = 1.6f;

        /// The ink cover over the stop, 1 to 0: it holds RevealHold, then lifts (ease-in-out) by RevealTime. Reduced: a plain fade over ReducedReveal.
        public static float RevealCover(float t, bool reduced)
        {
            if (t <= 0f) return 1f;
            if (reduced) return Mathf.Clamp01(1f - t / ReducedReveal);
            if (t < RevealHold) return 1f;
            float k = Mathf.Clamp01((t - RevealHold) / (RevealTime - RevealHold));
            return 1f - k * k * (3f - 2f * k);
        }

        /// The "?" mark's scale as the cover lifts: MarkFrom swelling to MarkTo. Reduced: 1.
        public static float MarkScale(float t, bool reduced)
        {
            if (reduced || t <= RevealHold) return MarkFrom;
            float k = Mathf.Clamp01((t - RevealHold) / (RevealTime - RevealHold));
            return Mathf.Min(UiMotion.MaxScale, MarkFrom + (MarkTo - MarkFrom) * k);
        }

        // ---- the slow intro (kr0 2026-11-23: "the chapel scene slowly fading in and then cards fade in, or when the player presses space"):
        // the stop's picture rises out of black over SceneFade, the panel (title, cards, repair, continue) waits until PanelAt and fades in over
        // PanelFade; Space brings the panel at once. Reduced effects: a short plain fade, never a wait.
        public const float SceneFade = 3f, PanelAt = 3.2f, PanelFade = 0.7f, ReducedSceneFade = 0.3f, ReducedPanelAt = 0.3f, ReducedPanelFade = 0.2f;
        public static float PanelAtFor(bool reduced) => reduced ? ReducedPanelAt : PanelAt;
        public static float IntroEnd(bool reduced) => reduced ? ReducedPanelAt + ReducedPanelFade : PanelAt + PanelFade;
        /// The black veil over the picture, 1 to 0 (smooth).
        public static float SceneVeil(float t, bool reduced)
        {
            float k = Mathf.Clamp01(t / (reduced ? ReducedSceneFade : SceneFade));
            return 1f - k * k * (3f - 2f * k);
        }
        /// The panel's alpha, 0 until PanelAt, then up over PanelFade.
        public static float PanelAlpha(float t, bool reduced)
        {
            float at = PanelAtFor(reduced), len = reduced ? ReducedPanelFade : PanelFade;
            return Mathf.Clamp01((t - at) / len);
        }

        /// True once the reveal is over (the stop's sound plays at this moment, once).
        public static bool Revealed(float t, bool reduced) => t >= (reduced ? ReducedReveal : RevealTime);

        /// The sound the stop opens on: the Chapel a soft chime, the Night Bazaar the brass bell's bright ding, the Defector a radio click in the rain.
        public static Cue RevealCue(StopType type)
        {
            switch (type)
            {
                case StopType.Bazaar: return new Cue { Sound = Sfx.UiConfirm, Volume = 0.55f, Pitch = 1.45f };
                case StopType.Defector: return new Cue { Sound = Sfx.CommsClick, Volume = 0.6f, Pitch = 0.8f };
                default: return new Cue { Sound = Sfx.TipChime, Volume = 0.55f, Pitch = 0.9f };
            }
        }

        // ---- the stamp on a buy, a deal or a malfunction
        public const string Sold = "SOLD", Taken = "TAKEN", Malfunction = "MALFUNCTION";
        public const float StampHold = 1.1f, StampFade = 0.25f, StampTilt = -8f;

        /// The stamp's scale t seconds after the press: the report stamp's slam (UiMotion.Slam). Reduced: 1.
        public static float StampScale(float t, bool reduced) => UiMotion.Slam(t, UiMotion.StampFrom, UiMotion.StampSlam, reduced);

        /// The stamp's alpha: in at once (a fade under reduced effects), held, then gone over StampFade. 0 before and after.
        public static float StampAlpha(float t, bool reduced)
        {
            if (t < 0f || t >= StampHold + StampFade) return 0f;
            if (t >= StampHold) return 1f - (t - StampHold) / StampFade;
            return UiMotion.Appear(t, reduced);
        }

        /// The stamp's colour: crew pink for the pilot's buy or deal, the State's red for a malfunction (art/style/hardlight-ink.md).
        public static Color StampColour(bool malfunction) => malfunction ? HlPalette.GovRed : Brand.Pink;

        // ---- the malfunction's shake and flash
        public const float ShakeTime = 0.35f, ShakePx = 12f, ShakeHz = 22f, FlashTime = 0.3f, FlashPeak = 0.35f;

        /// The panel's offset (canvas px) t seconds after a malfunction: a decaying side-to-side jolt, at most ShakePx. Reduced: none.
        public static Vector2 Shake(float t, bool reduced)
        {
            if (reduced || t < 0f || t >= ShakeTime) return Vector2.zero;
            float k = 1f - t / ShakeTime, a = ShakePx * k * k;
            return Vector2.ClampMagnitude(new Vector2(Mathf.Sin(t * ShakeHz * 2f * Mathf.PI) * a, Mathf.Sin(t * ShakeHz * 1.3f * 2f * Mathf.PI) * a * 0.35f), ShakePx);
        }

        /// The red flash's alpha: one flash from FlashPeak to 0 over FlashTime (a third under reduced effects). Never a second flash.
        public static float Flash(float t, bool reduced) => t < 0f || t >= FlashTime ? 0f : FlashPeak * (1f - t / FlashTime) * (reduced ? 0.35f : 1f);

        /// The bank line during and after the count-down.
        public static string InfoLine(int bank) => $"Checkpoint saved here.   Bank {bank} scrap";
    }
}
