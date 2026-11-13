using System.Reflection;
using Hardlight.Runtime;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // The sim relations JuggernautPose.ClocksOf reads its clocks from (H3 round 3). The view infers "ticks since" from the boss's own timers:
    // these tests run the real sim (no Sim edit) and fail if a tuning or code change breaks a relation, instead of the boss silently showing
    // the wrong animation. They also check the clocks the view then reads off the live Enemy.
    public class HardlightJuggernautClockTests
    {
        const float Dt = 1f / 60f;
        static Raid Quiet() => new Raid(HlTune.Seed, 1, false, HlTune.Seed, HlTune.MechSpeed, new[] { Loadout.Starter() }, 1);
        static PilotInput Stand(Mech m) { Raid.Forward(m.Aim, out float fx, out float fz); return PilotInput.Make(0, 0, m.X + fx * 40, m.Y + HlTune.EyeHeight, m.Z + fz * 40, 0); }
        static void Step(Raid r) { r.Step(new[] { Stand(r.Mechs[0]) }); r.Events.Clear(); }

        // A boss dropped in 40 m from the mech (outside BossTellRange, so it hunts and blocks before it would charge), stepped until it lands.
        static Enemy Landed(Raid r, out int landTick)
        {
            var m = r.Mechs[0];
            var b = r.SpawnAt(EnemyKind.Boss, false, m.X + 40f, m.Z);
            landTick = -1;
            for (int i = 0; i < 600 && landTick < 0; i++) { Step(r); if (!b.Dropping) landTick = r.Tick; }
            Assert.That(landTick, Is.GreaterThanOrEqualTo(0), "the boss lands");
            return b;
        }

        static void Call(Raid r, string method, params object[] args)
        {
            var mi = typeof(Raid).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(mi, Is.Not.Null, "Raid." + method + " (the sim step the view's clock is read from)");
            mi.Invoke(r, args);
        }

        // landRoster sets BlockCd = BlockFirst and Aux = BossSlamEvery / 2 together, and bossAI counts both down together: the landing clock.
        [Test]
        public void Landing_SetsBlockCdAndAuxTogether_AndTheyCountDownTogether()
        {
            var r = Quiet(); var b = Landed(r, out int land);
            for (int k = 0; k < 40; k++)
            {
                float sinceCd = HlRoster.BlockFirst - b.BlockCd, sinceAux = HlRoster.BossSlamEvery * 0.5f - b.Aux;
                Assert.That(sinceCd, Is.EqualTo(sinceAux).Within(0.5f / 60f), "BlockCd and Aux agree, k " + k);
                Assert.That(JuggernautPose.ClocksOf(b).Land, Is.EqualTo(r.Tick - land).Within(1), "the view's landing clock, k " + k);
                Step(r);
            }
        }

        // doSlam sets Weak = BossWeakTime and T = 2 x BossRecover on the same tick; bossClock and bossAI count both down per tick, so
        // Weak - T is BossWeakTime - 2 x BossRecover through the whole Recover: that is how the view tells a slam's Recover from a charge's.
        [Test]
        public void Slam_SetsWeakAndTTogether_AndTheirGapHoldsThroughRecover()
        {
            var r = Quiet(); var b = Landed(r, out _);
            b.Phase = 2; b.Perch = -1;
            Call(r, "doSlam", b);
            int start = r.Tick;
            Assert.That(b.State, Is.EqualTo(EState.Recover));
            for (int k = 0; b.State == EState.Recover && k < 200; k++)
            {
                Assert.That(b.Weak - b.T, Is.EqualTo(HlRoster.BossWeakTime - 2f * HlRoster.BossRecover).Within(2f / 60f), "k " + k);
                var c = JuggernautPose.ClocksOf(b);
                Assert.That(c.SlamRecover, Is.True, "read as a slam's Recover, k " + k);
                Assert.That(c.Impact, Is.EqualTo(r.Tick - start).Within(1), "the impact clock, k " + k);
                Step(r);
            }
            Assert.That(b.State, Is.Not.EqualTo(EState.Recover), "Recover ended inside 2 x BossRecover");
            Assert.That(r.Tick - start, Is.EqualTo(Mathf2.Ticks(2f * HlRoster.BossRecover)).Within(2), "Recover lasts 2 x BossRecover");
        }

        // bossCharge sets Cd = BossCooldown (x BossEnrageCooldown in phase 3) and T = BossRecover as a charge ends; bossAI counts both down,
        // so the view reads the charge's Recover (Rise) from T and the return to Hunt (HuntIn) from Cd.
        [Test]
        public void ChargeEnd_SetsCdAndT_SoTheViewKnowsWhenHuntResumes()
        {
            var r = Quiet(); var b = Landed(r, out _);
            b.State = EState.Charge; b.T = Dt; b.Cx = 0; b.Cz = 1; b.HitDone = false; b.Retry = 0;
            for (int i = 0; i < 5 && b.State == EState.Charge; i++) Step(r);
            Assert.That(b.State, Is.EqualTo(EState.Recover), "the charge ran out");
            int end = r.Tick;
            Assert.That(b.Cd, Is.EqualTo(JuggernautPose.BossCooldownAt(b)).Within(Dt), "Cd set as the charge ends");
            Assert.That(JuggernautPose.ClocksOf(b).SlamRecover, Is.False, "a charge's Recover is not a slam's");
            while (b.State == EState.Recover) Step(r);
            Assert.That(b.State, Is.EqualTo(EState.Hunt));
            Assert.That(r.Tick - end, Is.EqualTo(Mathf2.Ticks(HlRoster.BossRecover)).Within(2), "Recover lasts BossRecover");
            Assert.That(JuggernautPose.ClocksOf(b).HuntIn, Is.InRange(0, JuggernautPose.StrideIn - 1), "the view sees Hunt resume");
        }

        // dropBlock sets Weak = max(Weak, CoreTime) as the block ends, BlockTell + BlockHold after startBlock set BlockCd = BlockEvery; the view
        // reads the drop from Weak inside that BlockCd window, and nothing else in a block's life sets Weak.
        [Test]
        public void BlockDrop_SetsWeakToCoreTime_InsideTheBlockCdWindow()
        {
            var r = Quiet(); var b = Landed(r, out _);
            b.BlockCd = 0f;   // block on the next tick it hunts
            int started = -1, dropped = -1;
            for (int i = 0; i < 600 && dropped < 0; i++)
            {
                Step(r);
                if (started < 0 && b.State == EState.Block) started = r.Tick;
                if (started >= 0 && b.State != EState.Block) dropped = r.Tick;
                if (b.State == EState.Block) Assert.That(b.Weak, Is.EqualTo(0f), "no core window during the block");
            }
            Assert.That(started, Is.GreaterThanOrEqualTo(0), "it blocked"); Assert.That(dropped, Is.GreaterThan(started), "and dropped it");
            Assert.That(b.Weak, Is.EqualTo(HlRoster.CoreTime).Within(Dt), "the drop opens the core for CoreTime");
            Assert.That(dropped - started, Is.EqualTo(Mathf2.Ticks(HlRoster.BlockTell + HlRoster.BlockHold)).Within(2), "a full block lasts BlockTell + BlockHold");
            for (int k = 0; k < 10; k++)
            {
                Assert.That(JuggernautPose.ClocksOf(b).Drop, Is.EqualTo(r.Tick - dropped).Within(1), "the view's drop clock, k " + k);
                Step(r);
            }
        }

        static class Mathf2 { public static int Ticks(float s) => (int)System.Math.Round(s * 60f); }
    }
}
