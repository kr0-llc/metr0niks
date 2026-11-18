using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D118 (Proposed): the rooftop sniper aims at the body and a sidestep at the lock dodges it. One rule per test. Scripted PilotInput only.
    public class HardlightSniperLockTests
    {
        const int Hz = 60;

        [Test]
        public void TheShot_HitsWithin1_8m_OfTheLockedPoint() => Assert.AreEqual(1.8f, HlRoster.SniperHitR);

        [Test]
        public void TheLaser_LocksForTheLastHalfSecond() => Assert.AreEqual(0.5f, HlRoster.SniperLockAt);

        // A street sniper 60 m east of the mech's start (open sight down the insertion street), tough enough to live; the mech either stands (mode 0),
        // walks sideways from the lock (mode 1) or dashes sideways at the lock (mode 2). Returns shots and hits over 40 s.
        static void Dodge(int mode, out int shots, out int hits)
        {
            var r = new Raid(HlTune.Seed, 1, true, HlTune.Seed, HlTune.MechSpeed, new[] { Loadout.Starter() }, 1);
            var m = r.Mechs[0];
            r.Queue.Clear(); r.ClearEnemies(); r.Breather = 1e6f;   // GDD-D138: no next wave (its faster walker now breaks the sniper's sight within the 40 s)
            var s = r.SpawnAt(EnemyKind.Sniper, false, m.X + 60f, m.Z); s.Dropping = false; s.Y = r.FloorAt(s.X, s.Z, s.R, m.Y + 1.5f); s.Vy = 0; s.Perch = -1; s.JumpIn = 999f; s.Hops = 0; s.Street = true; s.Hp = s.MaxHp = 1e6f;
            shots = 0; hits = 0; float dir = 1; bool locked = false, dashed = false;
            for (int i = 0; i < 40 * Hz; i++)
            {
                float mz = 0; byte btn = 0;
                if (mode >= 1 && locked) { mz = dir; if (mode == 2 && !dashed) { btn = PilotInput.Dash; dashed = true; } }
                r.Step(new[] { PilotInput.Make(0, mz, s.X, s.CentreY, s.Z, btn) });
                foreach (var e in r.Events)
                {
                    if (e.Type == HlEv.SniperLock) locked = true;
                    if (e.Type == HlEv.SniperShot) { shots++; if (e.B == 1) hits++; locked = false; dashed = false; dir = -dir; }
                }
                r.Events.Clear();
                m.Armor = m.MaxArmor; m.Heat = 0;
            }
        }

        [Test]
        public void StandingStill_IsHit()
        {
            Dodge(0, out int shots, out int hits);
            Assert.GreaterOrEqual(shots, 7); Assert.AreEqual(shots, hits);
        }

        [Test]
        public void AWalkingSidestepAtTheLock_Dodges()
        {
            Dodge(1, out int shots, out int hits);
            Assert.GreaterOrEqual(shots, 7);
            Assert.LessOrEqual(hits, shots / 7, $"{hits} of {shots} hit: at least 6 of 7 dodged");
        }

        [Test]
        public void ADashAtTheLock_Dodges()
        {
            Dodge(2, out int shots, out int hits);
            Assert.Greater(shots, 0); Assert.AreEqual(0, hits);
        }

        // The autopilot decision only (one Next call on a staged state, no run): holding E at the terminal with a sniper about to lock, it keeps holding and does not dash out
        // of the terminal's reach (a dash would restart the 2 s hold, and the longer lock of GDD-D118 widened the dash window).
        [Test]
        public void TheAutopilot_HoldingEAtTheTerminal_DoesNotDashAwayFromASniperLock()
        {
            var r = BossStage.AtApproach(1, 3, freeze: false);   // wave 4 cleared, the terminal lit
            var m = r.Mechs[0]; r.DevTeleport(m, r.ExtractX + 1f, r.ExtractZ);
            var s = r.SpawnAt(EnemyKind.Sniper, false, m.X + 40f, m.Z); s.Dropping = false; s.Y = r.FloorAt(s.X, s.Z, s.R, m.Y + 1.5f); s.Wind = HlRoster.SniperLockAt - 0.1f;
            var inp = new HlAutopilot(0).Next(r);
            Assert.IsTrue(inp.Using, "it holds E"); Assert.IsFalse(inp.Has(PilotInput.Dash), "and does not dash out of reach");
        }

        // Review finding 1 (2026-11-16): the guard covers the whole walk to the terminal, not only its reach: within ApproachPull (25 m) of it a dash on a lock is skipped too.
        [Test]
        public void TheAutopilot_WithinApproachPullOfTheTerminal_DoesNotDashAtASniperLock()
        {
            var r = BossStage.AtApproach(1, 3, freeze: false);
            var m = r.Mechs[0]; r.DevTeleport(m, r.ExtractX + 15f, r.ExtractZ);
            Assert.IsFalse(r.InReach(m), "outside the reach, inside ApproachPull");
            var s = r.SpawnAt(EnemyKind.Sniper, false, m.X + 40f, m.Z); s.Dropping = false; s.Y = r.FloorAt(s.X, s.Z, s.R, m.Y + 1.5f); s.Wind = HlRoster.SniperLockAt - 0.1f;
            Assert.IsFalse(new HlAutopilot(0).Next(r).Has(PilotInput.Dash), "no dash on the way in");
            r.DevTeleport(m, r.ExtractX + 60f, r.ExtractZ); s.X = m.X + 40f; s.Z = m.Z; s.Y = r.FloorAt(s.X, s.Z, s.R, m.Y + 1.5f); s.Wind = HlRoster.SniperLockAt - 0.1f;
            Assert.IsTrue(new HlAutopilot(0).Next(r).Has(PilotInput.Dash), "far from the terminal it still dashes across the line");
        }

        // QA coop 3 (2026-11-16): with a drone in sight far from the terminal after wave 4, the pilot walks the way it walks with nothing in sight (to the terminal) and keeps firing.
        [Test]
        public void TheAutopilot_AfterWave4_WithADroneInSight_WalksToTheTerminalAndFires()
        {
            var r = BossStage.AtApproach(1, 3, freeze: true);
            var w = r.Level.Route[r.Level.Route.Length - 4];   // a Route point on the way in, well outside ApproachPull
            var m = r.Mechs[0]; r.DevTeleport(m, w[0], w[2]);
            var calm = new HlAutopilot(0).Next(r);   // nothing in sight: the walk to the terminal
            var d = r.SpawnAt(EnemyKind.Drone, false, m.X + 30f, m.Z); d.Dropping = false; d.Cd = 9999f; d.Y = m.Y + 6f;
            Assert.IsTrue(r.Los(m.X, m.Y + r.Move.EyeHeight, m.Z, d.X, d.CentreY, d.Z), "the drone is in sight");
            var fight = new HlAutopilot(0).Next(r);
            Assert.IsTrue(fight.Has(PilotInput.Fire), "it fires");
            Assert.Greater(fight.MoveXf * calm.MoveXf + fight.MoveZf * calm.MoveZf, 0.5f * (calm.MoveXf * calm.MoveXf + calm.MoveZf * calm.MoveZf), "and walks the same way as with nothing in sight");
        }
    }
}
