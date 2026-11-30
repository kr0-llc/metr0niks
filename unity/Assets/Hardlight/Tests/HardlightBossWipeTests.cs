using System;
using System.Collections.Generic;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D221 (Accepted, kr0 2026-11-30): the boss fight says what dies with the boss. The sim's only part is HlEv.BossWipe, one per
    // unit the boss called, emitted in RaidRoster.rosterDown before that unit's EnemyKilled and before BossDown. Who dies is unchanged
    // (the boss's called drones and ticks only; kr0 2026-11-30 kept that set). One rule per test.
    public class HardlightBossWipeTests
    {
        // A landed Juggernaut 50 m west of the mech (seed 4's open street, as HardlightJuggernautThreatTests).
        static Raid Level(out Enemy b)
        {
            var r = new Raid(HlTune.Seed, 1, false, HlTune.Seed, HlTune.MechSpeed, new[] { Loadout.Starter() }, 1);
            r.Dev.God = true;
            var m = r.Mechs[0];
            m.X = 150; m.Z = 308; m.Y = r.FloorAt(m.X, m.Z, HlTune.MechRadius, 40);
            for (int k = 0; k < m.HistX.Length; k++) { m.HistX[k] = m.X; m.HistZ[k] = m.Z; }
            b = r.SpawnAt(EnemyKind.Boss, false, m.X - 50, m.Z);
            for (int t = 0; t < 600 && b.Dropping; t++) r.Step(new[] { PilotInput.Make(0, 0, m.X - 40, m.Y + HlTune.EyeHeight, m.Z, 0) });
            Assert.IsFalse(b.Dropping, "the boss landed");
            r.Events.Clear();
            return r;
        }

        static Enemy Unit(Raid r, EnemyKind kind, float x, float z, int owner)
        {
            var e = r.SpawnAt(kind, false, x, z); e.Dropping = false; e.Vy = 0;
            if (owner != 0) { e.Owner = owner; e.Called = true; }
            return e;
        }

        // Two called drones and a called tick swarm of two, plus a wave drone and a wave tick (Owner 0) that are not its.
        static Raid Fight(out Enemy b, out List<Enemy> called, out List<Enemy> wave)
        {
            var r = Level(out b); var m = r.Mechs[0];
            called = new List<Enemy> { Unit(r, EnemyKind.Drone, m.X - 20, m.Z, b.Id), Unit(r, EnemyKind.Drone, m.X - 30, m.Z, b.Id),
                Unit(r, EnemyKind.Tick, m.X - 25, m.Z + 4, b.Id), Unit(r, EnemyKind.Tick, m.X - 25, m.Z - 4, b.Id) };
            wave = new List<Enemy> { Unit(r, EnemyKind.Drone, m.X - 35, m.Z, 0), Unit(r, EnemyKind.Tick, m.X - 15, m.Z, 0) };
            return r;
        }

        static void Kill(Raid r, Enemy b) => r.hitEnemy(b, 1e6f, 0, HitKind.Collapse, Grade.None);

        static List<HlEvent> Of(Raid r, HlEv t) { var l = new List<HlEvent>(); foreach (var e in r.Events) if (e.Type == t) l.Add(e); return l; }

        [Test]
        public void TheJuggernautKill_EmitsOneWipePerCalledUnit()
        {
            var r = Fight(out var b, out var called, out _);
            Kill(r, b);
            var wipes = Of(r, HlEv.BossWipe);
            Assert.AreEqual(called.Count, wipes.Count);
            var ids = new HashSet<int>(); foreach (var w in wipes) { ids.Add(w.A); Assert.AreEqual(b.Id, w.B); }
            foreach (var c in called) { Assert.IsTrue(ids.Contains(c.Id), "wiped: " + c.Kind); Assert.IsFalse(c.Alive); }
        }

        [Test]
        public void WaveUnits_GetNoWipeAndFightOn()
        {
            var r = Fight(out var b, out _, out var wave);
            Kill(r, b);
            foreach (var w in Of(r, HlEv.BossWipe)) foreach (var u in wave) Assert.AreNotEqual(u.Id, w.A, "a wave unit is not the boss's");
            foreach (var u in wave) Assert.IsTrue(u.Alive, "wave units live on (kr0 2026-11-30: only its called units die)");
        }

        [Test]
        public void TheWipe_CarriesTheUnitAndTheBossCentres()
        {
            var r = Fight(out var b, out var called, out _);
            var d = called[0]; float dx = d.X, dz = d.Z, bx = b.X, bz = b.Z;
            Kill(r, b);
            var w = Of(r, HlEv.BossWipe).Find(e => e.A == d.Id);
            Assert.AreEqual(dx, w.X, 1e-4f); Assert.AreEqual(dz, w.Z, 1e-4f);
            Assert.AreEqual(bx, w.X2, 1e-4f); Assert.AreEqual(bz, w.Z2, 1e-4f);
        }

        [Test]
        public void EachWipe_PrecedesItsKill_AndAllPrecedeBossDown()
        {
            var r = Fight(out var b, out _, out _);
            Kill(r, b);
            int down = r.Events.FindIndex(e => e.Type == HlEv.BossDown);
            Assert.GreaterOrEqual(down, 0);
            for (int i = 0; i < r.Events.Count; i++)
            {
                if (r.Events[i].Type != HlEv.BossWipe) continue;
                Assert.Less(i, down, "before BossDown");
                Assert.AreEqual(HlEv.EnemyKilled, r.Events[i + 1].Type); Assert.AreEqual(r.Events[i].A, r.Events[i + 1].A, "its own kill next");
            }
        }

        [Test]
        public void TheWardenKill_WipesItsTicks_NotItsParts()
        {
            var r = HardlightWardenTests.Quick(out var w);
            var ticks = new List<Enemy> { Unit(r, EnemyKind.Tick, w.X + 8, w.Z, w.Id), Unit(r, EnemyKind.Tick, w.X - 8, w.Z, w.Id) };
            r.Events.Clear();
            r.hitEnemy(w, w.Hp + 1e5f, 0, HitKind.Impact, Grade.None);
            Assert.IsFalse(w.Alive);
            var wipes = Of(r, HlEv.BossWipe);
            Assert.AreEqual(ticks.Count, wipes.Count);
            foreach (var x in wipes) { Assert.AreEqual(w.Id, x.B); Assert.IsTrue(ticks.Exists(t => t.Id == x.A)); }
        }

        [Test]
        public void TheWipeEvent_ChangesNoState()
        {
            // The kill lands inside a Step (the host's killall dev op, applied at the top of the tick), so every in-tick scan of Events sees the
            // wipes. The twin run strips them right after that tick; 30 ticks later both hashes still agree.
            var a = Fight(out _, out _, out _); var c = Fight(out _, out _, out _);
            var m = a.Mechs[0];
            PilotInput Idle() => PilotInput.Make(0, 0, m.X - 40, m.Y + HlTune.EyeHeight, m.Z, 0);
            var kill = Idle().WithDev((byte)(DevOps.Set | DevOps.God), DevOps.KillAll, 0);
            a.Step(new[] { kill }); c.Step(new[] { kill });
            Assert.Greater(Of(a, HlEv.BossWipe).Count, 0, "the wipes fired inside the tick");
            Assert.AreEqual(a.StateHash(), c.StateHash());
            c.Events.RemoveAll(e => e.Type == HlEv.BossWipe);
            for (int t = 0; t < 30; t++) { a.Step(new[] { Idle() }); c.Step(new[] { Idle() }); }
            Assert.AreEqual(a.StateHash(), c.StateHash());
        }
    }
}
