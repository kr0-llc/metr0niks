using Hardlight.Runtime.Mission;
using Hardlight.Sim;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D208 (S1): the Liberation's plain objective line (LiberationWords, engine-free; S4's strip replaces it). One state per test.
    public class HardlightLiberationWordsTests
    {
        static Raid Lib() { var r = new Raid(RaidSpec.Liberation(1), 77, 1); r.Dev.God = true; r.Dev.Freeze = true; return r; }
        static void Run(Raid r, float s) { var inp = new PilotInput[r.Mechs.Count]; for (int t = 0; t < (int)(s * 60); t++) { r.Step(inp); r.Events.Clear(); } }
        static void InZone(Raid r) => r.DevTeleport(r.Mechs[0], r.LibX, r.LibZ, r.LibY);

        [Test] public void BeforeWave1_ItSaysEnterTheZone() => Assert.AreEqual(LiberationWords.Enter, LiberationWords.Ask(Lib()));

        [Test] public void ACalledWave_SaysIncoming()
        {
            var r = Lib(); InZone(r); Run(r, 0.5f);
            Assert.AreEqual("WAVE 1 INCOMING", LiberationWords.Ask(r));
        }

        [Test] public void Filling_SaysHoldTheBlock_WithSegmentsAndPercent()
        {
            var r = Lib(); r.DevLibJump(2); InZone(r); Run(r, 0.5f);
            Assert.AreEqual(LiberationWords.Hold, LiberationWords.Ask(r));
            StringAssert.StartsWith("HOLD THE BLOCK · 1/5 · 20%", LiberationWords.Line(r));
        }

        [Test] public void NobodyInside_SaysGetInTheZone()
        {
            var r = Lib(); r.DevLibJump(1); Run(r, 0.5f);
            Assert.AreEqual(LiberationWords.GetIn, LiberationWords.Ask(r));
        }

        [Test] public void AFullSegment_WithKillsLeft_SaysClearTheWave()
        {
            var r = Lib(); r.DevLibJump(1); InZone(r); r.DevLibFill(0.2f); Run(r, 0.5f);
            Assert.AreEqual(LiberationWords.Clear, LiberationWords.Ask(r));
        }

        [Test] public void AContestedZone_SaysStateInTheZone()
        {
            var r = Lib(); r.DevLibJump(1); InZone(r); r.SpawnAt(EnemyKind.Walker, false, r.LibX + 5f, r.LibZ); Run(r, 2f);
            Assert.AreEqual(LiberationWords.State, LiberationWords.Ask(r));
        }

        [Test] public void TheBreather_SaysWaveHeld()
        {
            var r = Lib(); r.DevLibJump(1); Run(r, 6f); r.DevLibFill(0.2f); r.DevKillAll(); Run(r, 0.5f);
            Assert.AreEqual("WAVE 1 HELD", LiberationWords.Ask(r));
        }

        [Test] public void Liberated_SaysSoWithTheBounty()
        {
            var r = Lib(); r.DevLibCamBreak(); r.DevLibJump(5); r.DevLibFill(1f);
            var inp = new PilotInput[1];
            for (int t = 0; t < 120 * 60 && !r.Liberated; t++) { r.Step(inp); r.Events.Clear(); if (t % 60 == 0) r.DevKillAll(); }
            Assert.AreEqual("LIBERATED · +" + r.LibBounty + " SCRAP", LiberationWords.Line(r));
        }

        [Test] public void AnotherKind_HasNoLine() => Assert.AreEqual("", LiberationWords.Line(new Raid(77, 1)));
    }
}
