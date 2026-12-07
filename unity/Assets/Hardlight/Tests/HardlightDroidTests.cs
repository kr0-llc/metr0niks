using System;
using Hardlight.Gen;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using static Hardlight.Tests.RaidFixtures;

namespace Hardlight.Tests
{
    // GDD-D278 (RaidDroids): field repair droids, one rule per test. A quiet Undercity raid (no waves); the droid under test is a dev droid 3 m in
    // front of the pilot, so the map's own droids (HardlightDroidSpotsTests) stay far away and untouched.
    public class HardlightDroidTests
    {
        static readonly int Fix = (int)Math.Round(DroidTune.FixTime * FixedClock.Hz), Use = (int)Math.Round(DroidTune.UseHold * FixedClock.Hz);
        static readonly int Rise = (int)Math.Round(DroidTune.RiseTime * FixedClock.Hz), Work = (int)Math.Round(DroidTune.WorkTime * FixedClock.Hz);

        static Raid New(int players = 1) { var r = Quiet(players); r.Step(null); return r; }

        // A droid 3 m from pilot i (+x), on its floor.
        static Droid Spawn(Raid r, PodType t, bool broken, int i = 0) { var m = r.Mechs[i]; return r.DevSpawnDroid(t, broken, m.X + 3f, m.Z, m.Y); }

        static PilotInput[] In(Raid r, params int[] use)
        {
            var a = new PilotInput[r.Mechs.Count];
            for (int i = 0; i < a.Length; i++) a[i] = Idle(r.Mechs[i]);
            foreach (int u in use) a[u] = a[u].WithUse(true);
            return a;
        }

        static void Run(Raid r, int ticks, params int[] use) { for (int t = 0; t < ticks && r.State == RaidState.Playing; t++) r.Step(In(r, use)); }

        static int Count(Raid r, HlEv t, int a = int.MinValue) { int n = 0; foreach (var e in r.Events) if (e.Type == t && (a == int.MinValue || e.A == a)) n++; return n; }

        // A working droid past its rise (a dev fix credits nobody).
        static Droid Ready(Raid r, PodType t, int i = 0) { var d = Spawn(r, t, false, i); Assert.IsTrue(r.DroidReady(d)); return d; }

        // ---- the fix

        [Test]
        public void TheFix_TakesTwoSecondsOfE_AndKeepsItsProgressOnALetGo()
        {
            var r = New(); var d = Spawn(r, PodType.Repair, true);
            Assert.AreEqual(Raid.HoldDroid, r.HoldPick(0, out int idx)); Assert.AreEqual(d.Index, idx);
            Run(r, Fix / 2, 0);
            Assert.AreEqual(DroidState.Broken, d.State); Assert.AreEqual(Fix / 2, d.HoldTicks);
            Run(r, 30);
            Assert.AreEqual(Fix / 2, d.HoldTicks, "a let-go keeps the progress");
            Assert.AreEqual(-1, d.HoldBy);
            Run(r, Fix - Fix / 2, 0);
            Assert.AreEqual(DroidState.Working, d.State, "fixed: it rises and is working");
            Assert.AreEqual(1, Count(r, HlEv.DroidFixed, d.Index));
            Assert.IsTrue(r.DroidRising(d), "still rising");
            Run(r, Rise);
            Assert.IsTrue(r.DroidReady(d), "risen");
        }

        [Test]
        public void TwoPilots_DoNotStackTheFix()
        {
            var r = New(2); var d = Spawn(r, PodType.Repair, true);
            r.DevTeleport(r.Mechs[1], d.X + 3f, d.Z, r.Mechs[0].Y);
            Assert.AreEqual(Raid.HoldDroid, r.HoldPick(1, out _), "pilot 2 is in reach too");
            Run(r, 30, 0, 1);
            Assert.AreEqual(30, d.HoldTicks, "one holder at a time");
            Assert.AreEqual(0, d.HoldBy);
        }

        [Test]
        public void ADownedPilot_CannotFix()
        {
            var r = New(2); var d = Spawn(r, PodType.Repair, true, 1);
            r.Mechs[1].Dead = true;
            Run(r, 30, 1);
            Assert.AreEqual(0, d.HoldTicks);
            Assert.AreEqual(DroidState.Broken, d.State);
        }

        // ---- the use

        [Test]
        public void AQuarterSecondOfE_UsesAWorkingDroid_AndItAppliesAfterWorkTime()
        {
            var r = New(); var m = r.Mechs[0]; var d = Ready(r, PodType.Overclock);
            Run(r, Use, 0);
            Assert.AreEqual(DroidState.Bound, d.State); Assert.AreEqual(0, d.BoundTo);
            Assert.AreEqual(1, Count(r, HlEv.DroidUsed, d.Index));
            Assert.AreEqual(0f, m.Overclock, "nothing yet: it flies to the mech and works");
            Run(r, Work - 1);
            Assert.AreEqual(0f, m.Overclock, "one tick short of WorkTime");
            Run(r, 1);
            Assert.Greater(m.Overclock, 0f, "applied after WorkTime");
            Assert.AreEqual(DroidState.Spent, d.State); Assert.AreEqual(0, d.UsedBy);
        }

        [Test]
        public void ARepairDroid_HealsFortyPercent()
        {
            var r = New(); var m = r.Mechs[0]; m.Armor = 10f; var d = Ready(r, PodType.Repair);
            Run(r, Use, 0); Run(r, Work);
            Assert.AreEqual(10f + m.MaxArmor * r.Rules.PodHeal, m.Armor, 1e-3f);
            Assert.AreEqual(DroidState.Spent, d.State);
        }

        [Test]
        public void InAPair_OnlyTheUserHeals()
        {
            var r = New(2); var a = r.Mechs[0]; var b = r.Mechs[1]; a.Armor = 50f; b.Armor = 50f;
            var d = Ready(r, PodType.Repair);
            Run(r, Use, 0); Run(r, Work);
            Assert.Greater(a.Armor, 50f, "the user");
            Assert.AreEqual(50f, b.Armor, 1e-4f, "the partner gets nothing");
            Assert.AreEqual(0, d.UsedBy);
        }

        [Test]
        public void ArmourFilledOnTheUseHoldCompletes_TheRepairDroidStaysUnused()
        {
            var r = New(); var m = r.Mechs[0]; m.Armor = m.MaxArmor - 30f; var d = Ready(r, PodType.Repair);
            Run(r, Use - 1, 0);
            Assert.AreEqual(DroidState.Working, d.State);
            m.Armor = m.MaxArmor;
            Run(r, 3, 0);
            Assert.AreEqual(DroidState.Working, d.State, "refused at completion");
            Assert.AreEqual(m.MaxArmor, m.Armor);
            Assert.AreEqual(1, Count(r, HlEv.DroidRefused, d.Index));
        }

        [Test]
        public void AtFullArmour_ARepairDroidRefusesOnce_AndStays()
        {
            var r = New(); var m = r.Mechs[0]; var d = Ready(r, PodType.Repair);
            Assert.AreEqual(m.MaxArmor, m.Armor);
            Assert.AreNotEqual(Raid.HoldDroid, r.HoldPick(0, out _), "skipped by the pick");
            Run(r, 40, 0);
            Assert.AreEqual(DroidState.Working, d.State, "it waits");
            Assert.AreEqual(0, d.HoldTicks);
            Assert.AreEqual(1, Count(r, HlEv.DroidRefused, d.Index), "told once while the hold lasts");
            Run(r, 5); Run(r, 5, 0);
            Assert.AreEqual(1, Count(r, HlEv.DroidRefused, d.Index), "a let-go in reach is the same approach");
            m.Armor = m.MaxArmor - 30f;
            Run(r, Use, 0);
            Assert.AreEqual(DroidState.Bound, d.State, "used once the pilot is hurt");
        }

        [Test]
        public void AnOverclockDroid_EndsALockout()
        {
            var r = New(); var m = r.Mechs[0]; var d = Ready(r, PodType.Overclock);
            Run(r, Use, 0);
            m.Over = 10f; m.Heat = 100f;
            Run(r, Work);
            Assert.AreEqual(0f, m.Over, "the lockout ends at the apply");
            Assert.Greater(m.Overclock, 0f);
            Assert.GreaterOrEqual(Count(r, HlEv.Cooled, 0), 1);
        }

        [Test]
        public void DownedBeforeTheApply_TheDroidIsSpentWithNoEffect()
        {
            var r = New(2); var q = r.Mechs[1]; q.Armor = 40f; var d = Ready(r, PodType.Repair, 1);
            Run(r, Use, 1);
            Assert.AreEqual(DroidState.Bound, d.State); Assert.AreEqual(1, d.BoundTo);
            q.Dead = true; q.Armor = 0f;
            Run(r, 1);
            Assert.AreEqual(DroidState.Spent, d.State);
            Assert.AreEqual(1, Count(r, HlEv.DroidSpent, d.Index));
            Assert.AreEqual(-1, d.UsedBy);
            Run(r, Work);
            Assert.AreEqual(0f, q.Armor, "no effect");
        }

        [Test]
        public void ADroid_IsUsedOnce()
        {
            var r = New(); var m = r.Mechs[0]; var d = Ready(r, PodType.Overclock);
            Run(r, Use, 0); Run(r, Work);
            Assert.AreEqual(DroidState.Spent, d.State);
            m.Overclock = 0f;
            Assert.AreNotEqual(Raid.HoldDroid, r.HoldPick(0, out _), "a spent droid is never picked");
            Run(r, Use + Work, 0);
            Assert.AreEqual(0f, m.Overclock, "no second effect");
            Assert.AreEqual(1, Count(r, HlEv.DroidUsed, d.Index));
        }

        // ---- the steal

        [Test]
        public void AHurtDrone_GoesForAWorkingDroid_AndStealsIt()
        {
            var r = New(); var d = Ready(r, PodType.Repair);
            var e = Drone(900, d.X + 6f, d.Floor + HlTune.DroneHover, d.Z, 60f); e.Hp = 20f; e.Stag = 0f; r.Enemies.Add(e);   // Stag 0: the fixture's drone is stunned
            Run(r, 1);
            Assert.AreEqual(d.Index, e.DroidId, "below half health it goes for the droid");
            for (int t = 0; t < 240 && d.State != DroidState.Spent; t++) Run(r, 1);
            Assert.AreEqual(DroidState.Spent, d.State);
            Assert.AreEqual(900, d.StolenBy);
            Assert.AreEqual(20f + 60f * HlTune.EnemyPodHeal, e.Hp, 1e-3f, "the pod's enemy effect");
            Assert.AreEqual(1, Count(r, HlEv.DroidStolen, d.Index));
        }

        [Test]
        public void AHealthyDrone_LeavesTheDroid()
        {
            var r = New(); var d = Ready(r, PodType.Repair);
            var e = Drone(901, d.X + 6f, d.Floor + HlTune.DroneHover, d.Z); e.Stag = 0f; r.Enemies.Add(e);
            Run(r, 1);
            Assert.AreEqual(-1, e.DroidId);
        }

        static Enemy Walker(Raid r, Droid d) =>
            new Enemy { Id = ++r.EnemyIds, Kind = EnemyKind.Walker, X = d.X, Y = d.Floor, Z = d.Z, Hp = 50f, MaxHp = 100f, R = 2.6f, H = 7f, Cd = 99f, Stag = 1000f };

        [Test]
        public void APassingWalker_StealsAWorkingDroid()
        {
            var r = New(); var d = Ready(r, PodType.Repair); var w = Walker(r, d); r.Enemies.Add(w);
            Run(r, 1);
            Assert.AreEqual(DroidState.Spent, d.State);
            Assert.AreEqual(w.Id, d.StolenBy);
            Assert.AreEqual(90f, w.Hp, 1e-3f, "healed 40% of its max");
        }

        [Test]
        public void ABrokenDroid_CannotBeStolen()
        {
            var r = New(); var d = Spawn(r, PodType.Repair, true); r.Enemies.Add(Walker(r, d));
            Run(r, 10);
            Assert.AreEqual(DroidState.Broken, d.State);
        }

        [Test]
        public void AFixingOrRisingDroid_CannotBeStolen_UntilItHasRisen()
        {
            var r = New(); var d = Spawn(r, PodType.Overclock, true);
            Run(r, Fix, 0);
            Assert.AreEqual(DroidState.Working, d.State);
            var w = Walker(r, d); r.Enemies.Add(w);
            Run(r, Rise - 2);
            Assert.AreEqual(DroidState.Working, d.State, "rising: not stolen");
            Run(r, 4);
            Assert.AreEqual(DroidState.Spent, d.State, "risen: the walker takes it");
            Assert.AreEqual(w.Id, d.StolenBy);
        }

        [Test]
        public void ABoundDroid_CannotBeStolen()
        {
            var r = New(); var m = r.Mechs[0]; m.Armor = 30f; var d = Ready(r, PodType.Repair);
            Run(r, Use, 0);
            Assert.AreEqual(DroidState.Bound, d.State);
            r.Enemies.Add(Walker(r, d));
            Run(r, Work);
            Assert.AreEqual(DroidState.Spent, d.State);
            Assert.AreEqual(0, d.UsedBy, "the pilot got it");
            Assert.AreEqual(-1, d.StolenBy);
        }

        // ---- the pick and the hash

        [Test]
        public void HoldPick_TakesTheAimedOf_ADroidAndARelay()
        {
            var r = New(); var m = r.Mechs[0];
            Relay g = null; foreach (var x in r.Relays) if (x.Floor <= 1.5f && (g == null || x.X > g.X)) g = x;
            Assert.IsNotNull(g, "a street relay");
            r.DevTeleport(m, g.X - 3.5f, g.Z, g.Floor);
            var d = r.DevSpawnDroid(PodType.Repair, true, m.X - 3.5f, m.Z, m.Y);
            Assert.IsTrue(r.InRelayReach(m, g), "the relay is in reach"); Assert.IsTrue(r.InDroidReach(m, d), "the droid is in reach");
            r.Step(new[] { PilotInput.Make(0, 0, m.X + 40f, m.Y + HlTune.EyeHeight, m.Z, 0) });
            Assert.AreEqual(Raid.HoldRelay, r.HoldPick(0, out _), "aimed at the relay");
            r.Step(new[] { PilotInput.Make(0, 0, m.X - 40f, m.Y + HlTune.EyeHeight, m.Z, 0) });
            Assert.AreEqual(Raid.HoldDroid, r.HoldPick(0, out int idx), "aimed at the droid");
            Assert.AreEqual(d.Index, idx);
        }

        [Test]
        public void TheHash_IsUnchanged_UntilADroidIsTouched()
        {
            // The map's droids are read and asked about (Droids, HoldPick) but never held: the hash is the same as a raid that never read them.
            var a = New(); var b = New();
            Assert.Greater(b.Droids.Count, 0, "the Undercity has droids");
            for (int t = 0; t < 30; t++) { a.Step(In(a)); b.HoldPick(0, out _); b.Step(In(b)); }
            Assert.AreEqual(a.StateHash(), b.StateHash(), "read, not touched");
            // the first tick of a hold touches it
            var c = New(); var d = Spawn(c, PodType.Repair, true); var e = New(); e.DevSpawnDroid(PodType.Repair, true, e.Mechs[0].X + 3f, e.Mechs[0].Z, e.Mechs[0].Y);
            Assert.AreEqual(c.StateHash(), e.StateHash());
            c.Step(In(c, 0)); e.Step(In(e));
            Assert.AreEqual(1, d.HoldTicks);
            Assert.AreNotEqual(c.StateHash(), e.StateHash(), "a hold is hashed");
        }

        [Test]
        public void TheDevOp_FixesEveryBrokenDroid()
        {
            var r = New(); int broken = 0; foreach (var d in r.Droids) if (d.State == DroidState.Broken) broken++;
            Assert.Greater(broken, 0);
            var inp = In(r); inp[0] = inp[0].WithDev(DevOps.Set, DevOps.Droids, DevOps.DroidsFix);
            r.Step(inp);
            foreach (var d in r.Droids) Assert.AreNotEqual(DroidState.Broken, d.State);
            Assert.AreEqual(broken, Count(r, HlEv.DroidFixed));
        }
    }
}
