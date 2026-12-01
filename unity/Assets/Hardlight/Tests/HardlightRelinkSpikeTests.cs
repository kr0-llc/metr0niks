using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D162, GDD-D240 (kr0 2026-12-01): the Relink spike in a solo raid (Campaign.StopRules sets Relinks 1 while one is carried): instead of going
    // down the mech reboots 1.5 s, then stands up where it fell with 50% of max armour and 3 s of no damage. One rule per test. No scene.
    public class HardlightRelinkSpikeTests
    {
        static RulesProfile Vowed => RulesProfile.Default.With(p => p.Relinks = 1);

        static Raid Quiet(RulesProfile rules, int players = 1)
        {
            var r = new Raid(HlTune.Seed, players, false, HlTune.Seed, HlTune.MechSpeed, null, 1, null, rules);
            r.Enemies.Clear(); r.Queue.Clear(); r.Events.Clear();
            return r;
        }
        static void Idle(Raid r, float seconds)
        {
            int n = (int)System.Math.Round(seconds * FixedClock.Hz);
            for (int i = 0; i < n; i++) { r.Queue.Clear(); var ins = new PilotInput[r.Mechs.Count]; r.Step(ins); }
        }
        static void Kill(Raid r, Mech m) => r.hitMech(m, 99999f, 0, m.X, m.Y, m.Z);
        static int Count(Raid r, HlEv t, int b) { int n = 0; foreach (var e in r.Events) if (e.Type == t && e.B == b) n++; return n; }

        [Test] public void NoSpike_ADeathIsADeath()
        {
            var r = Quiet(RulesProfile.Default); var m = r.Mechs[0];
            Assert.AreEqual(0, m.RelinkLeft);
            Kill(r, m); Assert.IsTrue(m.Dead);
        }

        [Test] public void TheSpike_CatchesTheFall_TheMechRebootsInsteadOfGoingDown()
        {
            var r = Quiet(Vowed); var m = r.Mechs[0];
            Assert.AreEqual(1, m.RelinkLeft);
            Kill(r, m);
            Assert.IsFalse(m.Dead); Assert.IsTrue(m.RelinkUsed); Assert.AreEqual(0, m.RelinkLeft);
            Assert.AreEqual(1, Count(r, HlEv.Relinked, 0)); Assert.AreEqual(0, Count(r, HlEv.MechDead, 0));
            Idle(r, 0.5f); Assert.AreEqual(RaidState.Playing, r.State, "a rebooting mech is not down: the raid goes on");
        }

        [Test] public void AfterTheReboot_ItStandsUpWithHalfArmour_WhereItFell()
        {
            var r = Quiet(Vowed); var m = r.Mechs[0]; float x = m.X, z = m.Z;
            Kill(r, m); Idle(r, 1.4f);
            Assert.AreEqual(0f, m.Armor, "still rebooting at 1.4 s");
            Idle(r, 0.2f);
            Assert.AreEqual(m.MaxArmor * 0.5f, m.Armor, 1e-3f); Assert.AreEqual(1, Count(r, HlEv.Relinked, 1));
            Assert.AreEqual(x, m.X, 1e-3f); Assert.AreEqual(z, m.Z, 1e-3f);
        }

        [Test] public void TheRebootAndThreeSecondsAfter_TakeNoDamage()
        {
            var r = Quiet(Vowed); var m = r.Mechs[0];
            Kill(r, m); Kill(r, m); Assert.IsFalse(m.Dead, "no damage while rebooting");
            Idle(r, 1.6f); float a = m.Armor;
            Kill(r, m); Assert.IsFalse(m.Dead); Assert.AreEqual(a, m.Armor, "no damage in the guard");
            Idle(r, 3.1f);
            r.hitMech(m, 5f, 0, m.X, m.Y, m.Z); Assert.AreEqual(a - 5f, m.Armor, 1e-3f, "the guard is over");
        }

        [Test] public void ItFiresOnce_TheSecondFallIsADeath()
        {
            var r = Quiet(Vowed); var m = r.Mechs[0];
            Kill(r, m); Idle(r, 5f); Kill(r, m);
            Assert.IsTrue(m.Dead); Idle(r, 0.1f); Assert.AreEqual(RaidState.Lost, r.State);
        }

        [Test] public void CoOp_GivesNoCharge()   // the partner jack is backlog; the Raid gives charges to a lone mech only
        {
            var r = Quiet(Vowed, 2);
            foreach (var m in r.Mechs) Assert.AreEqual(0, m.RelinkLeft);
        }

        [Test] public void TheDefaultProfile_HashesAsBefore()   // no charge, no hash change: goldens and replays stay as they were
        {
            var a = Quiet(RulesProfile.Default); var b = Quiet(RulesProfile.Default.With(p => p.RelinkReboot = 9f));
            Assert.AreEqual(a.StateHash(), b.StateHash());
        }
    }
}
