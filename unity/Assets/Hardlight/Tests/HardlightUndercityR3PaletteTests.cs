using Hardlight.Runtime.Dressing;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // Round 3 palette (kr0 2026-12-01): commerce keeps pink only 35 degrees or more off the Krew pink, no cyan on commerce or State.
    public class HardlightUndercityR3PaletteTests
    {
        static Color Hsv(float deg, float s, float v) => Color.HSVToRGB(deg / 360f, s, v);

        [Test] public void CommercePink_EveryHueNearKrewPink_EndsAtLeastThirtyFiveDegreesOff()
        {
            for (float h = 285f; h <= 375f; h += 1f)
            {
                var c = BoardPalette.CommerceSafe(Hsv(h % 360f, 0.7f, 0.9f));
                Assert.GreaterOrEqual(BoardPalette.HueGap(c, BoardPalette.KrewPink), BoardPalette.MegacorpHueGap - 0.6f, "hue " + h);
            }
            var krew = BoardPalette.CommerceSafe(BoardPalette.KrewPink);
            Assert.GreaterOrEqual(BoardPalette.HueGap(krew, BoardPalette.KrewPink), 35f);
        }

        [Test] public void CommerceSafe_KeepsValueAndLeavesFarHuesAndGreysAlone()
        {
            var amber = BoardPalette.Hex("ffb03a"); Assert.AreEqual(amber, BoardPalette.CommerceSafe(amber));
            var grey = BoardPalette.Hex("808080"); Assert.AreEqual(grey, BoardPalette.CommerceSafe(grey));
            Color.RGBToHSV(BoardPalette.KrewPink, out _, out _, out float v0);
            Color.RGBToHSV(BoardPalette.CommerceSafe(BoardPalette.KrewPink), out _, out _, out float v1);
            Assert.AreEqual(v0, v1, 0.01f);
        }

        [Test] public void CommerceSafe_NoCyanBandOut_ForAnyCyanOrTeal()
        {
            for (float h = BoardPalette.CommerceCyanLo + 1f; h <= BoardPalette.CommerceCyanHi - 1f; h += 1f)   // one degree in from each edge: float round trips
                foreach (float s in new[] { 0.3f, 0.6f, 0.95f })
                {
                    var c = BoardPalette.CommerceSafe(Hsv(h, s, 0.9f));
                    Assert.IsFalse(BoardPalette.IsCyanBand(c), "hue " + h + " sat " + s + " out " + c);
                    Assert.IsFalse(BoardPalette.IsKrewCyanTone(c), "krew hue " + h + " sat " + s + " out " + c);
                }
            Assert.IsFalse(BoardPalette.IsKrewCyanTone(BoardPalette.CommerceSafe(BoardPalette.KrewCyan)));
        }

        [Test] public void StateWhiteSafe_NoCyanNoPink()
        {
            foreach (var c in new[] { BoardPalette.KrewCyan, Hsv(165f, 0.5f, 0.8f), Hsv(205f, 0.4f, 0.9f), BoardPalette.KrewPink })
            {
                var o = BoardPalette.StateWhiteSafe(c);
                Assert.IsFalse(BoardPalette.IsCyanBand(o)); Assert.IsFalse(BoardPalette.IsKrewTone(o));
            }
        }

        [Test] public void PodiumRole_NoKrewPinkOrCyanOut_MagentaIsStateRed_HoloIsWhite()
        {
            for (byte i = 1; i < Hardlight.Gen.Ink.Rgb.Length; i++)
            {
                var hex = Hardlight.Runtime.Dressing.UndercityState.PodiumRole(i); if (hex == null) continue;
                var c = BoardPalette.Hex(hex);
                Assert.IsFalse(BoardPalette.IsKrewTone(c), i + " " + hex);
                Assert.IsFalse(BoardPalette.IsCyanBand(c), i + " " + hex);
                Assert.GreaterOrEqual(BoardPalette.HueGap(c, BoardPalette.KrewPink), 12f, i + " " + hex + " is not read as the Krew pink");   // the State red (351 deg) sits 20 deg off; the Krew band test above is the rule
            }
            Assert.AreEqual("e5301e", Hardlight.Runtime.Dressing.UndercityState.PodiumRole(Hardlight.Gen.Ink.Magenta));
            Assert.AreEqual("efe9d8", Hardlight.Runtime.Dressing.UndercityState.PodiumRole(Hardlight.Gen.Ink.Holo));
        }
    }
}
