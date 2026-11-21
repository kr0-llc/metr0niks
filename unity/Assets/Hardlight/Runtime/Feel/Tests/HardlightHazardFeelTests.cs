using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // The Foundry hazards' feel (slice 8; D158 no steam): the event-to-cue map, the numbers behind the pool, the slag burn and the chimney.
    // Views only, audio off; the rules are HardlightHazardTests.
    public class HardlightHazardFeelTests
    {
        static HlEvent Ev(HlEv t, int b = 0, float v = 0f) => new HlEvent { Type = t, A = 0, B = b, V = v };
        static SlagPool Pool(int x0 = 10, int z0 = 20, float y = 1f) => new SlagPool { Id = 1, Vat = 0, By = 0, X0 = x0, Z0 = z0, X1 = x0 + 6, Z1 = z0 + 6, Y = y, Age = 0, Life = 480 };

        [Test] public void TheHazardEventsAreSilentInTheGenericTable()
        {
            foreach (var t in new[] { HlEv.PoolStart, HlEv.PoolEnd, HlEv.ChimneyTopple })
            {
                var c = FeelCues.For(Ev(t, 1));
                Assert.AreEqual(Sfx.None, c.Sound, t + " plays no generic sound"); Assert.AreEqual(Burst.None, c.Burst, t + " no generic burst"); Assert.AreEqual(0f, c.Trauma, t + " no generic shake");
                Assert.IsTrue(HazardCues.Owns(Ev(t, 1)), t + " is HazardFx's");
            }
        }

        [Test] public void ASlagPulseOnAMechHasNoFlashOrClangPerPulse()
        {
            var c = FeelCues.For(Ev(HlEv.MechHit, HazardCues.SlagHit, 2f));
            Assert.AreEqual(0f, c.Flash, "GF-8: no flash per pulse"); Assert.AreEqual(Sfx.None, c.Sound);
        }

        [Test] public void AnyOtherMechHitStillClangsAndFlashes()
        {
            var c = FeelCues.For(Ev(HlEv.MechHit, 0, 10f));
            Assert.AreEqual(Sfx.Clang, c.Sound); Assert.Greater(c.Flash, 0f); Assert.IsFalse(HazardCues.Owns(Ev(HlEv.MechHit, 0, 10f)));
        }

        [Test] public void TheFirstSlagHitIsTheEntryAndTheNextPulsesAreNot()
        {
            var b = new SlagBurn();
            Assert.IsTrue(b.Note(10f), "entry: one flash, one sizzle");
            Assert.IsFalse(b.Note(10.2f)); Assert.IsFalse(b.Note(10.4f));
            Assert.IsTrue(b.Burning(10.6f));
        }

        [Test] public void SteppingBackInAfterTheGapIsANewEntry()
        {
            var b = new SlagBurn();
            b.Note(10f);
            Assert.IsFalse(b.Burning(10f + HazardFeel.SlagGap + 0.01f), "the burn edge ends");
            Assert.IsTrue(b.Note(12f));
        }

        [Test] public void TheRimIsExactlyThePoolsSquare()
        {
            var p = Pool(); var four = new Vector3[4];
            HazardFeel.Rim(p, four);
            Assert.AreEqual(new Vector3(10, 1f + HazardFeel.RimLift, 20), four[0]); Assert.AreEqual(new Vector3(16, 1f + HazardFeel.RimLift, 26), four[2]);
            Assert.AreEqual(p.X0, four[1].x); Assert.AreEqual(p.Z1, four[1].z); Assert.AreEqual(p.X1, four[3].x); Assert.AreEqual(p.Z0, four[3].z);
        }

        [Test] public void TheRimPulsesSlowlyAndIsSteadyWithReducedEffects()
        {
            Assert.LessOrEqual(HazardFeel.PulseHz, 2f, "never a strobe");
            Assert.AreEqual(HazardFeel.RimAlpha(0.1f, 8f, true), HazardFeel.RimAlpha(0.4f, 8f, true));
            Assert.AreNotEqual(HazardFeel.RimAlpha(0f, 8f, false), HazardFeel.RimAlpha(0.2f, 8f, false));
        }

        [Test] public void APoolCoolsOverItsLastSecondAndAHalf()
        {
            Assert.AreEqual(1f, HazardFeel.Cooling(HazardFeel.CoolAt), 1e-5f);
            Assert.Less(HazardFeel.Cooling(0.5f), HazardFeel.Cooling(1f)); Assert.AreEqual(0.25f, HazardFeel.Cooling(0f), 1e-5f);
        }

        [Test] public void AKillOverALivePoolCountsAndOneBesideItDoesNot()
        {
            var p = Pool();
            Assert.IsTrue(HazardFeel.KilledIn(p, 12f, 4f, 22f, 2f), "a walker's body centre over the square");
            Assert.IsFalse(HazardFeel.KilledIn(p, 17f, 4f, 22f, 2f), "beside it");
            Assert.IsFalse(HazardFeel.KilledIn(p, 12f, 12f, 22f, 2f), "a drone high over it");
        }

        [Test] public void TheChimneyLaneIsDashedOnceChargedAndRedThroughTheCreakAndSwing()
        {
            Assert.AreEqual(HazardFeel.Lane.None, HazardFeel.LaneFor(-1, false));
            Assert.AreEqual(HazardFeel.Lane.Dashed, HazardFeel.LaneFor(-1, true), "GF-10: from the plant at site 2 (D159)");
            Assert.AreEqual(HazardFeel.Lane.Red, HazardFeel.LaneFor(0, true)); Assert.AreEqual(HazardFeel.Lane.Red, HazardFeel.LaneFor(1, false));
            Assert.AreEqual(HazardFeel.Lane.Down, HazardFeel.LaneFor(2, true));
        }

        static StrikeSite Site(int x, int z, byte state)
        {
            var s = new StrikeSite { Id = 2, State = state, Leg = 0 };
            s.Legs.Add(new[] { x, 1, z }); s.Chunks.Add(-1);
            return s;
        }

        [Test] public void AChargePlantedOnTheStackStartsTheDashedLane()
        {
            var stack = new Hardlight.Gen.Rect2(132, 368, 140, 376);
            Assert.IsTrue(HazardFeel.PlantedOnStack(Site(136, 372, StrikeSite.Planted), stack, null));
        }

        [Test] public void AnOpenOrBlownSiteOrAChargeElsewhereShowsNoLane()
        {
            var stack = new Hardlight.Gen.Rect2(132, 368, 140, 376);
            Assert.IsFalse(HazardFeel.PlantedOnStack(Site(136, 372, StrikeSite.Open), stack, null));
            Assert.IsFalse(HazardFeel.PlantedOnStack(Site(136, 372, StrikeSite.Blown), stack, null));
            Assert.IsFalse(HazardFeel.PlantedOnStack(Site(90, 12, StrikeSite.Planted), stack, null), "the gallery's leg is not the stack's");
        }

        [Test] public void TheGhostSwingsFromUprightOntoTheLaneOverTheSwing()
        {
            Assert.AreEqual(0f, HazardFeel.SwingAngle(HazardFeel.SwingProgress(0.8f, 0.8f)));
            Assert.AreEqual(90f, HazardFeel.SwingAngle(HazardFeel.SwingProgress(0f, 0.8f)), 1e-4f, "lies on the lane on the lay-down tick");
            float prev = -1f; for (float left = 0.8f; left >= 0f; left -= 0.05f) { float a = HazardFeel.SwingAngle(HazardFeel.SwingProgress(left, 0.8f)); Assert.GreaterOrEqual(a, prev); prev = a; }
        }

        [Test] public void TheGhostsTipLandsAtTheFallRectsFarEnd()
        {
            var stack = new Hardlight.Gen.Rect2(132, 368, 140, 376); var fall = new Hardlight.Gen.Rect2(132, 368, 196, 376);
            Assert.AreEqual((float)(fall.X1 - stack.X1), HazardFeel.ProxyLength(stack, fall), 1e-5f);
        }

        [Test] public void ASlagPulseOnAnEnemyIsSilentAndFlashless()
        {
            var e = Ev(HlEv.EnemyHit, Raid.SlagHitB, 5f);
            Assert.IsTrue(HazardCues.Owns(e)); Assert.IsTrue(HazardCues.IsSlagPulse(e));
            var c = FeelCues.For(e); Assert.AreEqual(Sfx.None, c.Sound, "S2: no click at 5 Hz"); Assert.AreEqual(0f, c.Flash);
        }

        [Test] public void AGunHitOnAnEnemyStillClicks()
        {
            var e = Ev(HlEv.EnemyHit, 0, 5f);
            Assert.IsFalse(HazardCues.Owns(e)); Assert.IsFalse(HazardCues.OwnsIn(e, null)); Assert.AreEqual(Sfx.Impact, FeelCues.For(e).Sound);
        }

        [Test] public void ReducedEffectsHalveTheBursts()
        {
            Assert.AreEqual(9, HazardFeel.Count(18, true)); Assert.AreEqual(18, HazardFeel.Count(18, false)); Assert.AreEqual(1, HazardFeel.Count(1, true));
        }

        [Test] public void TheViewsArePooled()
        {
            Assert.LessOrEqual(HazardFeel.MaxPools, 8); Assert.LessOrEqual(HazardFeel.MaxBurning, 8);
        }
    }
}
