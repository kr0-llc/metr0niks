using Hardlight.Gen;
using Hardlight.Runtime;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D207 (5) slice S5: the shared interact beats (InteractFeel). One rule per test; pure numbers, no scene.
    public class HardlightInteractFeelTests
    {
        [Test]
        public void TheStamp_NamesEachKind()
        {
            Assert.AreEqual("SPLICED", InteractFeel.Stamp(Raid.HoldRelay));
            Assert.AreEqual("CRACKED", InteractFeel.Stamp(Raid.HoldVault));
            Assert.AreEqual("HACKED", InteractFeel.Stamp(Raid.HoldTerminal));
            Assert.IsNull(InteractFeel.Stamp(Raid.HoldNone));
        }

        [Test]
        public void TheKeycap_PopsOnceFor0Point12Seconds_AndNotInReducedEffects()
        {
            Assert.Greater(InteractFeel.PopScaleAt(0.06f, false), 1.1f);
            Assert.AreEqual(1f, InteractFeel.PopScaleAt(0.12f, false));
            Assert.AreEqual(1f, InteractFeel.PopScaleAt(0.5f, false));
            Assert.AreEqual(1f, InteractFeel.PopScaleAt(0.06f, true));
        }

        [Test]
        public void AClick_EachQuarter_NotAtTheEnd()
        {
            Assert.AreEqual(0, InteractFeel.QuartersCrossed(0.1f, 0.2f));
            Assert.AreEqual(1, InteractFeel.QuartersCrossed(0.2f, 0.26f));
            Assert.AreEqual(3, InteractFeel.QuartersCrossed(0f, 0.99f));
            Assert.AreEqual(0, InteractFeel.QuartersCrossed(0.8f, 1f), "100% is the completion's beat");
            Assert.AreEqual(0, InteractFeel.QuartersCrossed(0.6f, 0.4f), "a fill going down clicks nothing");
            Assert.Greater(InteractFeel.ClickPitch(0.75f), InteractFeel.ClickPitch(0.25f), "the tone rises");
        }

        [Test]
        public void TheCompletion_StaysInsideTheShakeCap()
        {
            Assert.AreEqual(0.3f, InteractFeel.DoneShake);
            Assert.AreEqual(0.3f, InteractFeel.Shake(0.9f));
            Assert.LessOrEqual(VaultFeel.BreachTrauma, InteractFeel.DoneShake, "the breach's shake is inside the cap");
            Assert.LessOrEqual(RelayFeel.SpliceTrauma, InteractFeel.DoneShake);
            Assert.AreEqual(1.5f, InteractFeel.LensPunch); Assert.AreEqual(InteractFeel.LensPunch, VaultFeel.BreachPunch);
        }

        [Test]
        public void TheFlash_Lasts0Point08Seconds_AndNeverInReducedEffects()
        {
            Assert.Greater(InteractFeel.FlashAt(0f, false), 0f);
            Assert.AreEqual(0f, InteractFeel.FlashAt(0.08f, false));
            Assert.AreEqual(0f, InteractFeel.FlashAt(0f, true));
            Assert.LessOrEqual(InteractFeel.FlashAt(0f, false), 0.25f, "faint, never a white-out");
        }

        [Test]
        public void TheStamp_SlamsIn_HoldsAndFades()
        {
            Assert.AreEqual(0f, InteractFeel.StampAlpha(-0.01f));
            Assert.AreEqual(1f, InteractFeel.StampAlpha(0.3f));
            Assert.AreEqual(0f, InteractFeel.StampAlpha(InteractFeel.StampLife));
            Assert.Greater(InteractFeel.StampScaleAt(0f), 1f); Assert.AreEqual(1f, InteractFeel.StampScaleAt(0.2f));
        }

        [Test]
        public void ThePrompt_IsBrighterInFrontOfTheCamera_AndTheDimRingReachesTwice()
        {
            Assert.AreEqual(1f, InteractFeel.PromptAlpha(60f)); Assert.Less(InteractFeel.PromptAlpha(80f), 1f);
            Assert.IsTrue(InteractFeel.DimRing(13.9f, 7f, false)); Assert.IsFalse(InteractFeel.DimRing(14.1f, 7f, false)); Assert.IsFalse(InteractFeel.DimRing(5f, 7f, true));
        }

        // A street relay with open ground round it: stood x metres east of it.
        static Raid AtRelay(float dx, out Relay g)
        {
            var r = new Raid(Hardlight.Sim.HlTune.Seed, 1, false, Hardlight.Sim.HlTune.Seed, null, null, 1);
            g = null; foreach (var q in r.Relays) if (q.Kind == RelayKind.Street) { g = q; break; }
            Assert.IsNotNull(g);
            r.DevTeleport(r.Mechs[0], g.X + dx, g.Z, g.Floor);
            return r;
        }

        [Test]
        public void TheDimRing_ShowsBetweenTheReachAndTwiceIt_AndNotOnceThePromptShows()
        {
            var r = AtRelay(RelayTune.Reach * 1.5f, out var g);
            Assume.That(r.InRelayReach(r.Mechs[0], g), Is.False);
            Assert.AreEqual(Raid.HoldRelay, InteractFeel.DimKind(r, r.Mechs[0], out int idx)); Assert.AreEqual(g.Index, idx);
            Assert.AreEqual(-1, RelayFeel.PromptRelay(r, r.Mechs[0]), "no words out of reach");
            r.DevTeleport(r.Mechs[0], g.X + RelayTune.Reach * 0.5f, g.Z, g.Floor);
            Assert.AreEqual(g.Index, RelayFeel.PromptRelay(r, r.Mechs[0]), "in reach: the prompt");
            Assert.AreEqual(Raid.HoldNone, InteractFeel.DimKind(r, r.Mechs[0], out _), "the prompt wins over the dim ring");
            r.DevTeleport(r.Mechs[0], g.X + RelayTune.Reach * 2.2f, g.Z, g.Floor);
            Assert.AreEqual(Raid.HoldNone, InteractFeel.DimKind(r, r.Mechs[0], out _), "past twice the reach: nothing");
        }

        [Test]
        public void TheTerminalsRing_ShowsTheKeptHack_AsAPartRing()
        {
            var r = new Raid(Hardlight.Sim.HlTune.Seed, 1, true, Hardlight.Sim.HlTune.Seed, null, null, 1);
            r.DevSpliceRelays(); r.Dev.God = true; r.Dev.Freeze = true;
            r.DevJumpWave(4); r.Queue.Clear(); r.Held.Clear(); r.ClearEnemies();
            r.Step(new PilotInput[1]);
            r.DevTeleport(r.Mechs[0], r.ExtractX + 2f, r.ExtractZ, r.ExtractY);
            Assert.IsTrue(ExtractHud.HoldShown(r, r.Mechs[0]), "the pick is the terminal");
            var use = new[] { new PilotInput().WithUse(true) };
            for (int t = 0; t < 60; t++) r.Step(use);
            r.Step(new PilotInput[1]);
            Assert.AreEqual(0f, r.Mechs[0].ActivateT);
            Assert.AreEqual(0.5f, ExtractHud.HoldFill(r.Mechs[0], r, 0f), 0.02f, "1 s of 2 kept: half a ring");
        }
    }
}
