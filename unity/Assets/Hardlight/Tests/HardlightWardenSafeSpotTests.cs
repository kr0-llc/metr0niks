using Hardlight.Runtime;
using Hardlight.Runtime.Feel;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // GF-2 and GF-3 (game-feel re-audit 2026-11-23), views only: the cyan safe-spot shade under the Warden's hull, its Krew landing line, and the
    // boss bar's leg and platform pips. One rule per test; nothing here writes a rule.
    public class HardlightWardenSafeSpotTests
    {

        // ---- the shade's show / hide rule
        [Test] public void Shade_IsOn_WhileARiderRidesAndTheHullIsAboveHalf()
        {
            var r = HardlightWardenTests.Quick(out var w);
            Assert.That(w.W.RidersUp, Is.GreaterThan(0));
            Assert.IsTrue(WardenSafeSpot.Show(w));
        }

        [Test] public void Shade_IsOff_AtHalfHullOrLess()
        {
            var r = HardlightWardenTests.Quick(out var w);
            w.Hp = HlWarden.Phase2 * w.MaxHp;
            Assert.IsFalse(WardenSafeSpot.Show(w), "at half the stomp wakes: no longer safe");
            w.Hp = HlWarden.Phase2 * w.MaxHp + 1f;
            Assert.IsTrue(WardenSafeSpot.Show(w), "just above half");
        }

        [Test] public void Shade_IsOff_WhenNoRiderRides()
        {
            var r = HardlightWardenTests.Quick(out var w);
            for (int p = 0; p < 2; p++) w.W.Riders[p] = null;
            Assert.IsFalse(WardenSafeSpot.Show(w));
        }

        [Test] public void Shade_IsOff_ForNoWardenAndForADownHull()
        {
            Assert.IsFalse(WardenSafeSpot.Show(null));
            var r = HardlightWardenTests.Quick(out var w);
            w.W.Down = 1;
            Assert.IsFalse(WardenSafeSpot.Show(w), "coming down");
        }

        [Test] public void ShadeComponent_CoversTheHullFootprint_AndHidesInPhotoMode()
        {
            var r = HardlightWardenTests.Quick(out var w);
            var go = new GameObject("shade test"); var sh = go.AddComponent<WardenSafeShade>();
            try
            {
                sh.Tick(r);
                Assert.IsTrue(sh.Shown);
                Assert.IsTrue(sh.Shape.Go.activeSelf);
                HlPhoto.On = true;
                sh.Tick(r);
                Assert.IsFalse(sh.Shown, "photo mode hides it");
                HlPhoto.On = false;
                sh.Tick(r);
                Assert.IsTrue(sh.Shown, "and photo off shows it again");
                w.Hp = 0.4f * w.MaxHp;
                sh.Tick(r);
                Assert.IsFalse(sh.Shown, "below half hull");
            }
            finally { HlPhoto.On = false; Object.DestroyImmediate(go); }
        }

        // ---- the Krew line
        [Test] public void TheWardenLanding_IsAKrewBeat_AndTheLineIsDz33()
        {
            var r = HardlightWardenTests.Quick(out var w);
            var p = new CommsPicker { Raid = r };
            var ev = new HlEvent { Type = HlEv.EnemyLanded, A = w.Id, B = (int)EnemyKind.Boss };
            Assert.AreEqual(CommsBeat.WardenLanded, p.Note(ev));
            Assert.AreEqual(CommsBeat.None, p.Note(ev), "once");
            var krew = KrewLines.Parse(Resources.Load<TextAsset>(KrewLines.ResourcePath).text);
            Assert.IsTrue(krew.Has(CommsBeat.WardenLanded));
            Assert.AreEqual(KrewSpeaker.Dz33, krew.Speaker(CommsBeat.WardenLanded));
            StringAssert.Contains("under the hull", krew.Variant(CommsBeat.WardenLanded, 0));
        }

        // ---- the boss bar's pips
        [Test] public void PipFill_IsThePartsHealthShare_AndBrokenIsZeroAndBroken()
        {
            var r = HardlightWardenTests.Quick(out var w);
            var s = w.W;
            s.Legs[1].Hp = 0.25f * s.Legs[1].MaxHp;
            s.Plats[0].Hp = 0.5f * s.Plats[0].MaxHp;
            Assert.AreEqual(0.25f, WardenPipLook.FillOf(s, 1), 1e-4f);
            Assert.AreEqual(0.5f, WardenPipLook.FillOf(s, WardenPipLook.Legs), 1e-4f);
            Assert.AreEqual(1f, WardenPipLook.FillOf(s, 0), 1e-4f);
            s.Legs[2] = null; s.Broken |= 1 << 2;
            Assert.IsTrue(WardenPipLook.Broken(s, 2));
            Assert.AreEqual(0f, WardenPipLook.FillOf(s, 2));
            s.Plats[1] = null;
            Assert.IsTrue(WardenPipLook.Broken(s, WardenPipLook.Legs + 1));
        }

        [Test] public void PipView_ShowsTheFill_TheCrack_AndFlashesWhenAPartIsHit()
        {
            var r = HardlightWardenTests.Quick(out var w);
            var s = w.W;
            var root = new GameObject("pips test", typeof(RectTransform));
            try
            {
                var pips = new WardenPips((RectTransform)root.transform, 0f, 4f, 700f);
                pips.Tick(w, 0.016f, false);
                Assert.IsTrue(pips.Shown);
                Assert.AreEqual(1f, pips.FillShown(0), 1e-4f);
                Assert.AreEqual(0f, pips.FlashAlphaShown, "no flash before a hit");
                s.Legs[0].Hp = 0.25f * s.Legs[0].MaxHp;
                pips.Tick(w, 0.016f, false);
                Assert.AreEqual(0.25f, pips.FillShown(0), 1e-4f, "a part at 25% shows 25%");
                Assert.Greater(pips.FlashAlphaShown, 0.9f, "the bar's edge flashes on the hit");
                for (int i = 0; i < 30; i++) pips.Tick(w, 0.016f, false);
                Assert.AreEqual(0f, pips.FlashAlphaShown, 1e-4f, "and fades");
                s.Legs[3] = null; s.Broken |= 1 << 3;
                pips.Tick(w, 0.016f, true);
                Assert.IsTrue(pips.CrackShown(3), "a broken part shows broken");
                Assert.AreEqual(0f, pips.FillShown(3));
                Assert.AreEqual(WardenPipLook.ReducedFlashAlpha, pips.FlashAlphaShown, 1e-4f, "reduced effects: a steady dim edge, no pulse");
                pips.Tick(null, 0.016f, false);
                Assert.IsFalse(pips.Shown, "no Warden, no pips");
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
