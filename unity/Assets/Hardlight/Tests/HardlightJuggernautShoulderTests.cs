using System;
using System.Collections.Generic;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D147 (6) and (7), kr0's change on the Review Desk 2026-11-20 ("I think it should chase and run slightly faster. If I'm next it for too long
    // it should bash me and push me fast back."): the Juggernaut's walk and charge speeds, and the shoulder bash (RaidShoulder). One rule per test.
    public class HardlightJuggernautShoulderTests
    {
        const float Dt = FixedClock.Dt;
        static int Ticks(float s) => (int)Math.Round(s * FixedClock.Hz);

        // Re-pinned 2026-11-23 (GDD-D196, authored Undercity): the old seed-4 crossing (84, 276) is a building now. The crossing is (150, 308) on the open
        // E-W street at z 308 (clear x 80 to 170), so a mech pushed west from the boss has 16 m of street. A tall block faces the street on its north side (x 138 to 148);
        // its face z is read off the grid by FaceOf (it stood at z 301 until S6's map passes moved it to 297; the test asserts the block's shape, not a number).
        const float CrossX = 150, CrossZ = 308;

        /// The z of the block's face on the street at column x: scanning north from the street, the first solid cell at least 8 m tall; the block must be at least 8 m
        /// tall on a 4 m run of the cells behind it (the shape this test needs: a wall, not a kerb).
        static float FaceOf(Raid r, int x)
        {
            var g = r.District.Grid; int z = (int)CrossZ;
            for (; z > 200; z--) if (ColumnTop(g, x, z) >= 8) break;
            Assert.Greater(z, 200, "a tall block north of the street at x " + x);
            for (int d = 0; d < 4; d++) for (int dx = -2; dx <= 2; dx++) Assert.GreaterOrEqual(ColumnTop(g, x + dx, z - d), 8, "the block stands behind its face at " + (x + dx) + "," + (z - d));
            return z + 1;
        }
        static int ColumnTop(Hardlight.Gen.VoxelGrid g, int x, int z) { int top = 0; for (int y = 0; y < g.H; y++) if (g.Get(x, y, z) != 0) top = y + 1; return top; }
        static Raid Level(int level = 1, bool god = false)
        {
            var r = new Raid(HlTune.Seed, 1, false, HlTune.Seed, HlTune.MechSpeed, new[] { Loadout.Starter() }, level);
            r.Dev.God = god;
            var m = r.Mechs[0];
            m.X = CrossX; m.Z = CrossZ; m.Y = r.FloorAt(m.X, m.Z, HlTune.MechRadius, 40);
            for (int k = 0; k < m.HistX.Length; k++) { m.HistX[k] = m.X; m.HistZ[k] = m.Z; }
            m.AimX = m.X - 40; m.AimY = m.Y + HlTune.EyeHeight; m.AimZ = m.Z; m.Aim = -(float)Math.PI / 2;
            return r;
        }

        static PilotInput Idle(Mech m, float mx = 0, float mz = 0, byte b = 0) => PilotInput.Make(mx, mz, m.X - 40, m.Y + HlTune.EyeHeight, m.Z, b);
        static void NoCamp(Mech m) { m.CampN = 0; m.CampT = 0; }

        // A landed Juggernaut `dx` m east of the mech (Dread, the first timers). Returns it.
        static Enemy Boss(Raid r, float dx)
        {
            var m = r.Mechs[0];
            var b = r.SpawnAt(EnemyKind.Boss, false, m.X + dx, m.Z);
            for (int t = 0; t < 600 && b.Dropping; t++) { NoCamp(m); r.Step(new[] { Idle(m) }); }
            r.Events.Clear();
            Assert.IsFalse(b.Dropping); Assert.IsTrue(b.Dread);
            return b;
        }

        // Only the walk (and the bash): every other wait pinned, the boss held where it stands while it walks.
        static void Quiet(Enemy b, float x, float z)
        {
            b.LeapCd = b.SmashCd = b.BlockCd = b.CallCd = b.HurlCd = b.QuakeCd = b.ThrowCd = b.Aux = b.Swarm = 99; b.Cd = 99;
            if (b.State == EState.Hunt || b.State == EState.Recover) { b.X = x; b.Z = z; b.Vx = b.Vz = 0; }
        }

        // Steps with the mech still (or moved by `pilot`) until the bash or `secs`; the tell's tick, the bash's tick (-1 none) and the events.
        static void Run(Raid r, Enemy b, float secs, out int tellAt, out int bashAt, Func<Mech, int, PilotInput> pilot = null, List<HlEvent> seen = null)
        {
            var m = r.Mechs[0]; float bx = b.X, bz = b.Z; tellAt = bashAt = -1; int t0 = r.Tick;
            for (int t = 0; t < Ticks(secs) && bashAt < 0; t++)
            {
                NoCamp(m); Quiet(b, bx, bz);
                r.Step(new[] { pilot != null ? pilot(m, tellAt < 0 ? -1 : r.Tick - tellAt) : Idle(m) });
                foreach (var e in r.Events)
                {
                    if (e.Type == HlEv.BossTell && e.B == 7 && e.V > 0 && tellAt < 0) tellAt = r.Tick;
                    if (e.Type == HlEv.BulwarkBash && e.A == b.Id) bashAt = r.Tick;
                    seen?.Add(e);
                }
                r.Events.Clear();
            }
        }

        // ---- (6) the speeds

        [Test]
        public void TheWalkIs6_TheChargeIs13Point8_TheGallopStillUnderTheCap()
        {
            Assert.AreEqual(6.0f, HlRoster.BossSpeed, 0.01f, "3.3 x SpeedK (was 3.0, 5.46 m/s)");
            Assert.AreEqual(13.8f, HlRoster.BossChargeSpeed, 0.05f, "7.6 x SpeedK (was 7, 12.7 m/s)");
            Assert.AreEqual(8.1f, HlRoster.BossSpeed * HlRoster.BossGallop, 0.02f, "the gallop x1.35 as before");
            Assert.LessOrEqual(HlRoster.BossSpeed * HlRoster.BossGallop, HlRoster.BossMaxSpeed);
            Assert.Less(HlRoster.BossSpeed, HlTune.MechSpeed, "a mech on foot can still open a gap");
        }

        [Test]
        public void TheShoulderNumbers()
        {
            Assert.AreEqual(9f, HlRoster.ShoulderNear); Assert.AreEqual(12f, HlRoster.ShoulderRise); Assert.AreEqual(2.0f, HlRoster.ShoulderDwell); Assert.AreEqual(2f, HlRoster.ShoulderDrain);
            Assert.AreEqual(0.7f, HlRoster.ShoulderTell); Assert.AreEqual(9.5f, HlRoster.ShoulderR); Assert.AreEqual(16f, HlRoster.ShoulderDmg);
            Assert.AreEqual(16f, HlRoster.ShoulderPush); Assert.AreEqual(0.35f, HlRoster.ShoulderPushTime);
            Assert.AreEqual(6f, HlRoster.ShoulderCd); Assert.AreEqual(4f, HlRoster.ShoulderCdRage);
        }

        [Test]
        public void TheBoss_WalksAt6_WhenTheMechIsNear()
        {
            var r = Level(god: true); var m = r.Mechs[0]; var b = Boss(r, 20);
            b.LeapCd = b.SmashCd = b.BlockCd = b.CallCd = b.HurlCd = b.QuakeCd = b.ThrowCd = b.Aux = 99; b.Cd = 99;
            float best = 0;
            for (int t = 0; t < Ticks(1.5f); t++)
            {
                float x0 = b.X, z0 = b.Z; NoCamp(m); b.Cd = 99;
                r.Step(new[] { Idle(m) }); r.Events.Clear();
                best = Math.Max(best, (float)Math.Sqrt((b.X - x0) * (b.X - x0) + (b.Z - z0) * (b.Z - z0)) / Dt);
            }
            Assert.AreEqual(HlRoster.BossSpeed, best, 0.05f, "its walk inside the gallop range");
        }

        // ---- (7) the count

        [Test]
        public void TheCount_ClimbsNear_AndFallsTwiceAsFastOutOfRange()
        {
            var r = Level(god: true); var m = r.Mechs[0]; var b = Boss(r, 6);
            float bx = b.X, bz = b.Z;
            for (int t = 0; t < Ticks(1f); t++) { NoCamp(m); Quiet(b, bx, bz); b.ShoulderCd = 99; r.Step(new[] { Idle(m) }); r.Events.Clear(); }
            Assert.AreEqual(1f, b.ShoulderN, 0.05f, "a second near: a second on the count");
            b.X = bx = m.X + 30; b.Z = bz = m.Z;
            for (int t = 0; t < Ticks(0.25f); t++) { NoCamp(m); Quiet(b, bx, bz); b.ShoulderCd = 99; r.Step(new[] { Idle(m) }); r.Events.Clear(); }
            Assert.AreEqual(0.5f, b.ShoulderN, 0.05f, "a quarter second away takes half a second off");
        }

        [Test]
        public void TheCount_IsFrozen_WhileAnOpeningIsUp()
        {
            var r = Level(god: true); var m = r.Mechs[0]; var b = Boss(r, 6);
            float bx = b.X, bz = b.Z; b.ShoulderN = 1.5f;
            for (int t = 0; t < Ticks(2f); t++) { NoCamp(m); Quiet(b, bx, bz); b.Weak = 1f; r.Step(new[] { Idle(m) }); r.Events.Clear(); }
            Assert.AreEqual(1.5f, b.ShoulderN, 1e-4f, "close in an opening is the reward");
            Assert.AreEqual(0f, b.ShoulderT, "and no bash while it is open");
        }

        // ---- (7) the bash

        [Test]
        public void AMechThatHugsIt_GetsTheRingFirst_Then16AndA16mPushIn0Point35s()
        {
            var r = Level(); var m = r.Mechs[0]; var b = Boss(r, 6);
            var seen = new List<HlEvent>(); float armor = m.Armor;
            Run(r, b, 4f, out int tell, out int bash, null, seen);
            Assert.That(tell, Is.GreaterThan(0), "it dropped its shoulder");
            Assert.AreEqual(HlRoster.ShoulderTell, (bash - tell) * Dt, Dt * 1.5f, "the ring shows 0.7 s first");
            var te = seen.Find(e => e.Type == HlEv.BossTell && e.B == 7);
            Assert.AreEqual(HlRoster.ShoulderR, te.X2, 1e-4f, "the ring's radius"); Assert.AreEqual(HlRoster.ShoulderTell, te.V, 1e-4f);
            Assert.AreEqual((float)Math.Round(HlRoster.ShoulderDmg * LevelScale.Dmg(RulesProfile.Default, 1) * HlTune.Alert1UplinkDamage), armor - m.Armor, 0.51f, "16 x the level's damage");   // GDD-D226 (4): an alert-1 Uplink's enemies hit for x0.75
            Assert.IsTrue(seen.Exists(e => e.Type == HlEv.MechHit && e.B == 7), "a MechHit B 7");
            float x0 = m.X;
            for (int t = 0; t < Ticks(HlRoster.ShoulderPushTime) + 1; t++) { NoCamp(m); r.Step(new[] { Idle(m) }); r.Events.Clear(); }
            Assert.AreEqual(HlRoster.ShoulderPush, x0 - m.X, 1.0f, "thrown 16 m straight out from it");
        }

        [Test]
        public void SteppingOutOfTheRing_DuringTheTell_DodgesIt()
        {
            var r = Level(); var m = r.Mechs[0]; var b = Boss(r, 6); float armor = m.Armor;
            Run(r, b, 4f, out int tell, out int bash, (q, since) => since < 0 ? Idle(q) : Idle(q, -1, 0, since == 1 ? PilotInput.Dash : (byte)0));
            Assert.That(bash, Is.GreaterThan(0), "it bashed");
            Assert.AreEqual(armor, m.Armor, "a dash out of the ring");
        }

        [Test]
        public void SiegeTreads_TakeTheDamage_AndStay()
        {
            var r = Level(); var m = r.Mechs[0]; var b = Boss(r, 6); m.Stats.Immune = true; float armor = m.Armor;
            Run(r, b, 4f, out _, out int bash);
            Assert.That(bash, Is.GreaterThan(0));
            Assert.Less(m.Armor, armor, "the damage");
            Assert.AreEqual(0f, m.ShoveT, "no push");
        }

        [Test]
        public void APerfectStagger_CancelsTheTell()
        {
            var r = Level(god: true); var m = r.Mechs[0]; var b = Boss(r, 6);
            var seen = new List<HlEvent>(); bool staggered = false; int bashAt = -1; float bx = b.X, bz = b.Z;
            for (int t = 0; t < Ticks(4f); t++)
            {
                NoCamp(m); Quiet(b, bx, bz);
                if (!staggered && Raid.ShoulderTelling(b)) { r.hitEnemy(b, 20f, 0, HitKind.Heavy, Grade.Perfect); staggered = true; }
                r.Step(new[] { Idle(m) });
                foreach (var e in r.Events) { seen.Add(e); if (e.Type == HlEv.BulwarkBash && e.A == b.Id && bashAt < 0) bashAt = r.Tick; }
                r.Events.Clear();
                if (staggered && t > Ticks(1f) + 1 && bashAt < 0 && !Raid.ShoulderTelling(b)) break;
            }
            Assert.IsTrue(staggered, "it told");
            Assert.AreEqual(-1, bashAt, "no bash from that tell");
            Assert.IsTrue(seen.Exists(e => e.Type == HlEv.BossTell && e.B == 7 && e.V == 0f), "the cancel (BossTell B 7, V 0)");
        }

        [Test]
        public void ABlackout_CancelsTheTell()
        {
            var r = Level(god: true); var m = r.Mechs[0]; var b = Boss(r, 6);
            int bashAt = -1; bool cast = false; float bx = b.X, bz = b.Z;
            for (int t = 0; t < Ticks(2.5f); t++)
            {
                NoCamp(m); Quiet(b, bx, bz);
                if (!cast && Raid.ShoulderTelling(b)) { r.Blackouts.Add(new Blackout { Id = 99, X = b.X, Z = b.Z, T = HlTune.BlackoutTime, Hit = new List<int>() }); cast = true; }
                r.Step(new[] { Idle(m) });
                foreach (var e in r.Events) if (e.Type == HlEv.BulwarkBash && e.A == b.Id) bashAt = r.Tick;
                r.Events.Clear();
            }
            Assert.IsTrue(cast);
            Assert.AreEqual(-1, bashAt, "shut off, no bash");
            Assert.AreEqual(0f, b.ShoulderT);
        }

        [Test]
        public void NotMidCharge_ItWaitsForItsWalk()
        {
            var r = Level(god: true); var m = r.Mechs[0]; var b = Boss(r, 6);
            b.ShoulderN = HlRoster.ShoulderDwell; b.ShoulderCd = 0;
            b.State = EState.Charge; b.T = 0.5f; b.Cx = 0; b.Cz = 1; b.HitDone = true;   // running past along z
            int tellAt = -1;
            for (int t = 0; t < Ticks(2.5f) && tellAt < 0; t++)
            {
                var was = b.State;
                b.LeapCd = b.SmashCd = b.BlockCd = b.CallCd = b.HurlCd = b.QuakeCd = b.ThrowCd = b.Aux = b.Swarm = 99;
                NoCamp(m); r.Step(new[] { Idle(m) });
                foreach (var e in r.Events) if (e.Type == HlEv.BossTell && e.B == 7) { tellAt = r.Tick; Assert.AreEqual(EState.Hunt, was, "the tell starts from the walk"); }
                r.Events.Clear();
            }
            Assert.That(tellAt, Is.GreaterThan(0), "then, from its walk, it bashes");
        }

        [Test]
        public void TheCooldown_Is6s_And4sEnraged_FromTheTell()
        {
            foreach (bool rage in new[] { false, true })
            {
                var r = Level(god: true); var m = r.Mechs[0]; var b = Boss(r, 6);
                if (rage) { b.Phase = 3; b.Hp = b.MaxHp * 0.4f; }
                var tells = new List<int>(); float bx = b.X, bz = b.Z;
                for (int t = 0; t < Ticks(14f) && tells.Count < 2; t++)
                {
                    NoCamp(m); Quiet(b, bx, bz);
                    m.X = CrossX; m.Z = CrossZ; m.Vx = m.Vz = 0; m.ShoveT = 0;   // it keeps hugging
                    r.Step(new[] { Idle(m) });
                    foreach (var e in r.Events) if (e.Type == HlEv.BossTell && e.B == 7 && e.V > 0) tells.Add(r.Tick);
                    r.Events.Clear();
                }
                Assert.AreEqual(2, tells.Count, rage ? "enraged" : "calm");
                Assert.AreEqual(rage ? HlRoster.ShoulderCdRage : HlRoster.ShoulderCd, (tells[1] - tells[0]) * Dt, Dt * 1.5f);
            }
        }

        // Exploit audit EX-5: a jet hop inside the tell is hit (ShoulderRise 12 m): the counterplay is the dash out of the ring. Only a 14 m roof is out
        // of reach, and a jet on the tell's first few ticks (it is ~12.5 m up when the bash lands 0.7 s later; see the edge test below).
        [TestCase(0.05f), TestCase(0.1f), TestCase(0.2f), TestCase(0.3f), TestCase(0.45f)]
        public void AJetHop_DuringTheTell_IsStillHit(float jetAt)
        {
            var r = Level(); var m = r.Mechs[0]; var b = Boss(r, 6); float armor = m.Armor; float top = 0;
            Run(r, b, 4f, out int tell, out int bash, (q, since) => { top = Math.Max(top, q.Y); return Idle(q, 0, 0, since == Ticks(jetAt) ? PilotInput.Jet : (byte)0); });
            Assert.That(bash, Is.GreaterThan(0), "it bashed");
            Assert.Greater(top, r.FloorAt(CrossX, CrossZ, HlTune.MechRadius, 40) + 1f, "the mech did jet");
            Assert.Less(m.Armor, armor, "the hop does not clear the bash");
        }

        // The edge of ShoulderRise 12 (pinned, flagged): a jet on the tell's very first tick is ~12.5 m up when the bash lands and clears it.
        // ShoulderRise past ~13 m would catch it too, but a 14 m roof is the camper's floor; the architect's 12 m stands.
        [Test]
        public void AJetOnTheTellsFirstTick_IsTheOneHopThatClears12m()
        {
            var r = Level(); var m = r.Mechs[0]; var b = Boss(r, 6); float armor = m.Armor, atBash = 0;
            float floor = m.Y;
            Run(r, b, 4f, out int tell, out int bash, (q, since) => { if (since >= 0) atBash = q.Y - floor; return Idle(q, 0, 0, since == 0 ? PilotInput.Jet : (byte)0); });
            Assert.That(bash, Is.GreaterThan(0));
            Assert.That(atBash, Is.InRange(HlRoster.ShoulderRise, 14f), "just above the bash's reach, below a roof");
            Assert.AreEqual(armor, m.Armor);
        }

        [Test]
        public void ABashIntoAWall_StopsAtTheWall_NeverInsideIt()   // review round 1 (10)
        {
            // the block faces the street: the boss south of the mech throws it north into the block's face
            var r = Level(); var m = r.Mechs[0]; float FaceZ = FaceOf(r, 142);
            m.X = 142; m.Z = FaceZ + 6; m.Y = r.FloorAt(m.X, m.Z, HlTune.MechRadius, 40); float floor = m.Y;
            var b = r.SpawnAt(EnemyKind.Boss, false, 142, FaceZ + 13);
            for (int t = 0; t < 600 && b.Dropping; t++) { NoCamp(m); r.Step(new[] { Idle(m) }); }
            r.Events.Clear();
            m.X = 142; m.Z = FaceZ + 6; m.Vx = m.Vz = 0;
            Run(r, b, 4f, out _, out int bash);
            Assert.That(bash, Is.GreaterThan(0));
            for (int t = 0; t < Ticks(0.6f); t++) { NoCamp(m); r.Step(new[] { Idle(m) }); r.Events.Clear(); }
            Assert.Greater(m.Z, FaceZ, "stopped at the block's face");
            Assert.AreEqual(floor, m.Y, 0.6f, "on the street, not inside or on top of the block");
            Assert.AreEqual(floor, r.FloorAt(m.X, m.Z, HlTune.MechRadius, m.Y + 1f), 0.6f, "its footprint is clear");
        }

        [Test]
        public void TheBash_ClearsAPendingSpearSlam()   // review round 1 (9)
        {
            var r = Level(); var m = r.Mechs[0]; var b = Boss(r, 6);
            Run(r, b, 4f, out int tell, out int bash, (q, since) => { if (since == Ticks(0.6f)) { q.SlamDmg = 20f; q.SlamBy = 99; } return Idle(q); });
            Assert.That(bash, Is.GreaterThan(0));
            Assert.AreEqual(0f, m.SlamDmg, "no spear wall slam rides on the bash");
        }

        [Test]
        public void TheOverpassJuggernaut_Bashes()
        {
            var r = Level(god: true); var m = r.Mechs[0]; var b = Boss(r, 6);
            b.Deck3 = true; b.DeckStep = 0;
            Run(r, b, 4f, out int tell, out int bash);
            Assert.That(bash, Is.GreaterThan(0), "the wave-3 Juggernaut takes (7)");
        }

        [Test]
        public void TheWarden_NeverBashes()
        {
            // GDD-D133's switch: a dev jump to wave 5 lands the Warden by the terminal (HardlightWardenTests.Quick, engine-free here)
            var r = new Raid(HlTune.Seed, 1, true, HlTune.Seed, HlTune.MechSpeed, new[] { Loadout.Starter() }, 1, null, RulesProfile.WardenUplink);
            r.Dev.God = true; r.DevJumpWave(5); r.Events.Clear();
            var m = r.Mechs[0]; Enemy w = null;
            for (int t = 0; t < Ticks(14f); t++)
            {
                r.Step(new[] { Idle(m) }); r.Events.Clear();
                foreach (var e in r.Enemies) if (e.Alive && e.W != null && !e.Dropping) w = e;
                if (w != null) break;
            }
            Assert.IsNotNull(w, "the Warden landed");
            for (int t = 0; t < Ticks(4f); t++)
            {
                m.X = w.X + 5; m.Z = w.Z; m.Y = r.FloorAt(m.X, m.Z, HlTune.MechRadius, w.Y + 4f); m.Vx = m.Vz = 0;
                r.Step(new[] { Idle(m) });
                foreach (var e in r.Events) { Assert.IsFalse(e.Type == HlEv.BossTell && e.B == 7, "no shoulder tell"); Assert.IsFalse(e.Type == HlEv.BulwarkBash && e.A == w.Id); }
                r.Events.Clear();
            }
            Assert.AreEqual(0f, w.ShoulderN);
        }

        [Test]
        public void AHandBuiltBoss_FightsAsBefore()
        {
            var r = Level(god: true); var m = r.Mechs[0]; var b = Boss(r, 6);
            b.Dread = false; float bx = b.X, bz = b.Z;
            for (int t = 0; t < Ticks(3f); t++) { NoCamp(m); Quiet(b, bx, bz); r.Step(new[] { Idle(m) }); r.Events.Clear(); }
            Assert.AreEqual(0f, b.ShoulderN, "the dread kit only");
        }
    }
}
