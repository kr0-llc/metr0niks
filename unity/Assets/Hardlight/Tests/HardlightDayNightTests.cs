using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D111 look: the district starts in day and dims to night after the activation (Raid.NightBlend). Only the sim half is here; the look half (HlLook.Blend) is the tech-artist's.
    public class HardlightDayNightTests
    {
        // GDD-D265: these tests pin the charge and the Extract prompt; the quiet Uplink ending has its own class (HardlightUplinkEndTests).
        [SetUp] public void OldUplinkEnd() => Raid.QuietUplinkEnd = false;
        [TearDown] public void QuietUplinkEndBack() => Raid.QuietUplinkEnd = true;

        const int Hz = 60;

        static PilotInput[] Frame(Raid r, bool use)
        {
            var f = new PilotInput[r.Mechs.Count];
            for (int i = 0; i < f.Length; i++)
            {
                var m = r.Mechs[i]; Raid.Forward(m.Aim, out float fx, out float fz);
                var p = PilotInput.Make(0, 0, m.X + fx * 40, m.Y + HlTune.EyeHeight, m.Z + fz * 40, 0);
                f[i] = use ? p.WithUse(true) : p;
            }
            return f;
        }

        static void Run(Raid r, int ticks, bool use = false) { for (int t = 0; t < ticks; t++) { r.Step(Frame(r, use)); r.Events.Clear(); } }

        // Wave 4 clear, the mech on the terminal holding E until wave 5 is activated.
        static Raid Activated()
        {
            var r = new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1);
            r.Dev.God = true; r.Dev.Freeze = true;
            r.DevSpliceRelays(); r.DevJumpWave(4); r.Queue.Clear(); r.Held.Clear(); r.ClearEnemies(); r.Events.Clear();
            r.Step(Frame(r, false));
            r.DevTeleport(r.Mechs[0], r.ExtractX, r.ExtractZ);
            Run(r, 2 * Hz, true);
            Assert.AreEqual(ExtractPhase.Boss, r.Phase);
            return r;
        }

        [Test]
        public void NightBlendIsZeroBeforeTheActivation()
        {
            var r = new Raid(HlTune.Seed, 1);
            Assert.AreEqual(-1, r.ActivatedAt);
            Assert.AreEqual(0f, r.NightBlend);
            Run(r, 5 * Hz);
            Assert.AreEqual(0f, r.NightBlend, "waves 1 to 4 are day");
        }

        [Test]
        public void NightBlendEasesOut_DuskAt10s_NightBy35s_AndOneAtTheNightTime()
        {
            var r = Activated();
            Assert.GreaterOrEqual(r.ActivatedAt, 0);
            int at = r.ActivatedAt;
            Assert.Less(r.NightBlend, 0.01f, "the activation tick is the start: a frame later is still day");
            foreach (var (sec, want) in new[] { (2, 0.0866f), (10, 0.3951f), (20, 0.6914f), (35, 0.9506f) })
            {
                while (r.Tick - at < Hz * sec) { r.Step(Frame(r, false)); r.Events.Clear(); r.ClearEnemies(); }
                Assert.AreEqual(want, r.NightBlend, 2e-3f, "1 - (1 - t)^2 at " + sec + " s: dimming starts as the boss lands, dusk by 10 s, night by 35 s");
            }
            while (r.Tick - at < Hz * HlTune.NightTime) { r.Step(Frame(r, false)); r.Events.Clear(); r.ClearEnemies(); }
            Assert.AreEqual(1f, r.NightBlend, 1e-6f);
            Run(r, 5 * Hz);
            Assert.AreEqual(1f, r.NightBlend, "after the night time it stays night");
        }

        [Test]
        public void NightBlendGrowsSmoothlyWithoutAPop()
        {
            var r = Activated();
            float prev = r.NightBlend;
            for (int t = 0; t < 46 * Hz; t++)
            {
                r.Step(Frame(r, false)); r.Events.Clear(); r.ClearEnemies();
                float b = r.NightBlend;
                Assert.GreaterOrEqual(b, prev, "never goes back toward day");
                Assert.LessOrEqual(b - prev, 2.01f / 2700f, "an ease-out over 45 s moves at most 2 / 2700 a tick");
                prev = b;
            }
        }

        [Test]
        public void TheSameTickGivesTheSameBlendOnTwoMachines()
        {
            var a = Activated(); var b = Activated();
            for (int t = 0; t < 20 * Hz; t++)
            {
                a.Step(Frame(a, false)); b.Step(Frame(b, false)); a.Events.Clear(); b.Events.Clear(); a.ClearEnemies(); b.ClearEnemies();
                Assert.AreEqual(a.NightBlend, b.NightBlend);
            }
            Assert.AreEqual(a.StateHash(), b.StateHash());
        }

        [Test]
        public void NightStaysOneThroughChargeAndChoose()
        {
            var r = Activated();
            Run(r, 1); r.ClearEnemies(); r.Queue.Clear();
            Run(r, 50 * Hz);
            r.ClearEnemies(); r.Queue.Clear(); Run(r, 1);
            Assert.AreEqual(ExtractPhase.Charge, r.Phase);
            Assert.AreEqual(1f, r.NightBlend, 1e-6f, "charging at night");
            for (int t = 0; t < 70 * Hz && r.Phase == ExtractPhase.Charge; t++) { r.Step(Frame(r, false)); r.Events.Clear(); r.ClearEnemies(); }
            Assert.AreEqual(ExtractPhase.Choose, r.Phase);
            Assert.AreEqual(1f, r.NightBlend, 1e-6f, "the Extract prompt at night");
        }

        [Test]
        public void ADevJumpToWaveFiveStartsTheNightClock_AndAnEarlierJumpResetsIt()
        {
            var r = new Raid(HlTune.Seed, 1);
            r.DevJumpWave(5);
            Assert.AreEqual(r.Tick, r.ActivatedAt);
            r.DevJumpWave(2);
            Assert.AreEqual(-1, r.ActivatedAt);
            Assert.AreEqual(0f, r.NightBlend);
        }

        [Test]
        public void ANewRaidStartsInDay()
        {
            var r = Activated(); Run(r, 60 * Hz);
            Assert.AreEqual(1f, r.NightBlend);
            var n = new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1);
            Assert.AreEqual(0f, n.NightBlend);
            Assert.AreEqual(-1, n.ActivatedAt);
        }

        [Test]
        public void TheActivationTickIsHashedOnlyOnceSet()
        {
            var a = new Raid(HlTune.Seed, 1); var b = new Raid(HlTune.Seed, 1);
            Assert.AreEqual(a.StateHash(), b.StateHash());
            b.ActivatedAt = 0;
            Assert.AreEqual(a.StateHash(), b.StateHash(), "Waves phase returns before the extract terms: waves 1 to 4 hash as before");
        }
    }
}
