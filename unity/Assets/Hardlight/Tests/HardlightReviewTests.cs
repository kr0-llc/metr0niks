using System;
using Hardlight.Sim;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // Rules added or covered after reviewer round 1 (feedback/synthetic/2026-11-02-hardlight-m1-review.md). One rule each.
    public class HardlightReviewTests
    {
        static Raid Quiet() => new Raid(HlTune.Seed, 1, waves: false);

        static PilotInput Idle(Mech m, byte b = 0, float mx = 0, float mz = 0)
        {
            Raid.Forward(m.Aim, out float fx, out float fz);
            return PilotInput.Make(mx, mz, m.X + fx * 40, m.Y + HlTune.EyeHeight, m.Z + fz * 40, b);
        }

        static void Run(Raid r, int ticks, Func<Mech, PilotInput> input)
        {
            for (int t = 0; t < ticks; t++) r.Step(new[] { input(r.Mechs[0]) });
        }

        static int Count(Raid r, HlEv type)
        {
            int n = 0;
            foreach (var e in r.Events) if (e.Type == type) n++;
            return n;
        }

        static Enemy Drone(int id, float x, float y, float z, float hp = HlTune.DroneHp) =>
            new Enemy { Id = id, Kind = EnemyKind.Drone, X = x, Y = y, Z = z, Hp = hp, MaxHp = hp, R = HlTune.DroneRadius, H = 2, Cd = 99, Stag = 100 };

        // ---- H1: the M1 stand-in for repair pods

        [Test]
        public void WaveClear_RestoresFortyPercentOfMaxArmour()
        {
            var r = new Raid(HlTune.Seed, 1); var m = r.Mechs[0];
            m.Armor = 30;
            r.Breather = 0; r.Wave = 1; r.Queue.Clear();   // wave 1 running, nothing left to drop, nobody alive
            r.Step(new[] { Idle(m) });
            Assert.AreEqual(1, Count(r, HlEv.WaveCleared));
            Assert.AreEqual(1, Count(r, HlEv.Repaired));
            Assert.AreEqual(30 + HlTune.MechArmor * HlTune.WaveRepair, m.Armor, 1e-3f);
        }

        [Test]
        public void WaveClear_RepairStopsAtMaxArmour()
        {
            var r = new Raid(HlTune.Seed, 1); var m = r.Mechs[0];
            m.Armor = 90; r.Breather = 0; r.Wave = 1; r.Queue.Clear();
            r.Step(new[] { Idle(m) });
            Assert.AreEqual(HlTune.MechArmor, m.Armor, 1e-3f);
        }

        // ---- H2: one jet per airtime

        [Test]
        public void JumpJet_ASecondPressInTheAirDoesNotRaiseVy()
        {
            var r = Quiet(); var m = r.Mechs[0];
            r.Step(new[] { Idle(m, PilotInput.Jet) });
            Run(r, (int)(HlTune.JetCooldown * HlTune.Hz) + 2, q => Idle(q));   // the cooldown is over, the mech still in the air
            Assert.IsFalse(m.Grounded, "should still be airborne");
            float vy = m.Vy;
            r.Step(new[] { Idle(m, PilotInput.Jet) });
            Assert.That(m.Vy, Is.LessThan(vy));
            Assert.AreEqual(0, Count(r, HlEv.Jet) - 1, "only the first press jetted");
        }

        [Test]
        public void JumpJet_ResetsOnLanding()
        {
            var r = Quiet(); var m = r.Mechs[0];
            r.Step(new[] { Idle(m, PilotInput.Jet) });
            for (int t = 0; t < 400 && !m.Grounded; t++) r.Step(new[] { Idle(m) });
            Assert.IsTrue(m.Grounded);
            Run(r, 90, q => Idle(q));                   // past the cooldown
            r.Step(new[] { Idle(m, PilotInput.Jet) });
            Assert.That(m.Vy, Is.GreaterThan(0));
        }

        // ---- D1, D2: per-raid tuning and a full hash

        [Test]
        public void MechSpeed_IsAPerRaidSetting()
        {
            float Top(float s)
            {
                var r = new Raid(HlTune.Seed, 1, false, HlTune.Seed, s); var m = r.Mechs[0];
                Run(r, 60, q => Idle(q, 0, 1, 0));
                return m.Speed;
            }
            Assert.AreEqual(6f, Top(6f), 0.05f);
            Assert.AreEqual(10f, Top(10f), 0.05f);
            Assert.AreEqual(HlTune.MechSpeed, Top(HlTune.MechSpeed), 0.05f);
            Assert.AreNotEqual(new Raid(HlTune.Seed, 1, false, HlTune.Seed, 6f).StateHash(), new Raid(HlTune.Seed, 1, false).StateHash());
        }

        [Test]
        public void StateHash_SeesFieldsItOnceLeftOut()
        {
            var r = Quiet(); r.Enemies.Add(Drone(1, 30, 9, 140));
            ulong h0 = r.StateHash();
            r.Mechs[0].Cool += 0.5f; Assert.AreNotEqual(h0, r.StateHash(), "mech Cool"); r.Mechs[0].Cool -= 0.5f;
            Assert.AreEqual(h0, r.StateHash());
            r.Enemies[0].Cd += 1; Assert.AreNotEqual(h0, r.StateHash(), "enemy Cd"); r.Enemies[0].Cd -= 1;
            r.Queue.Add(1); Assert.AreNotEqual(h0, r.StateHash(), "queue contents"); r.Queue.Clear();
            r.District.Chunks[5].Timer = 0.3f; Assert.AreNotEqual(h0, r.StateHash(), "chunk timer");
        }

        // ---- T1: the end states

        [Test]
        public void Extract_BanksTheScrapOfTheMechsAndTheFloor()
        {
            var r = new Raid(HlTune.Seed, 1); var m = r.Mechs[0];
            m.Scrap = 12; r.Scraps.Add(new ScrapCube { X = m.X + 50, Y = 1, Z = m.Z, Settled = true });
            r.Breather = 0; r.Wave = HlTune.Waves.Length; r.Queue.Clear();
            Run(r, (int)(HlTune.ExtractDelay * HlTune.Hz) + 5, q => Idle(q));
            Assert.AreEqual(RaidState.Extracted, r.State);
            Assert.AreEqual(13, r.Banked);
        }

        [Test]
        public void Loss_BanksNothing()
        {
            var r = Quiet(); var m = r.Mechs[0]; m.Scrap = 12;
            r.Orbs.Add(new Orb { X = m.X, Y = m.Y + 5, Z = m.Z, Life = 1, Dmg = 1000 });
            r.Step(new[] { Idle(m) });
            Assert.AreEqual(RaidState.Lost, r.State);
            Assert.AreEqual(0, r.Banked);
        }

        // ---- T2 and M1: where waves land

        [Test]
        public void WaveN_SpawnsInBandN()
        {
            var r = new Raid(HlTune.Seed, 1);
            for (int band = 2; band <= 5; band++)
            {
                r.Wave = band;
                for (int k = 0; k < 8; k++)
                {
                    int n = r.pickSpawn(band, true);
                    Assert.IsTrue(r.InBand(band, n), $"wave {band} spawned at {r.Nav.NX[n]},{r.Nav.NY[n]},{r.Nav.NZ[n]}");
                    Assert.IsTrue(r.Nav.Stand(r.Nav.NX[n], r.Nav.NY[n], r.Nav.NZ[n]));
                }
            }
        }

        [Test]
        public void FirstWave_DropsInSightOfTheInsertion()
        {
            var r = new Raid(HlTune.Seed, 1); var m = r.Mechs[0];
            for (int k = 0; k < 20; k++)
            {
                int n = r.pickSpawn(1, true);
                float d = (float)Math.Sqrt((r.Nav.NX[n] - m.X) * (r.Nav.NX[n] - m.X) + (r.Nav.NZ[n] - m.Z) * (r.Nav.NZ[n] - m.Z));
                Assert.That(d, Is.InRange(HlTune.FirstWaveMin, HlTune.FirstWaveMax));
                Assert.IsTrue(r.Los(m.X, m.Y + HlTune.EyeHeight, m.Z, r.Nav.NX[n] + .5f, r.Nav.NY[n] + 5f, r.Nav.NZ[n] + .5f));
            }
        }

        // ---- T3: the Elite walker (GF-8)

        [Test]
        public void EliteWalker_HasDoubleHealth()
        {
            var r = new Raid(HlTune.Seed, 1); r.Wave = 3;
            r.Spawn(2);
            var e = r.Enemies[r.Enemies.Count - 1];
            Assert.IsTrue(e.Elite);
            Assert.AreEqual(320f, e.MaxHp);
        }

        [Test]
        public void EliteWalker_RamsForAQuarterMore()
        {
            var r = Quiet(); var m = r.Mechs[0];
            var w = new Enemy { Id = 4, Kind = EnemyKind.Walker, Elite = true, X = m.X + HlTune.WalkerEngage - 1f, Z = m.Z, Hp = 1000, MaxHp = 1000, R = HlTune.WalkerRadius, H = HlTune.WalkerHeight, Cd = 0, Head = -(float)Math.PI / 2 };
            w.Y = r.FloorAt(w.X, w.Z, w.R, m.Y + 2); r.Enemies.Add(w);
            float dmg = 0;
            for (int t = 0; t < 180 && dmg == 0; t++) { r.Step(new[] { Idle(m) }); foreach (var e in r.Events) if (e.Type == HlEv.MechHit && e.B == 1) dmg = e.V; r.Events.Clear(); }
            Assert.AreEqual(27.5f, dmg, 1e-3f);
        }

        // ---- T4 to T8

        [Test]
        public void TheLastTwoOfAWave_AreMarked()
        {
            var r = new Raid(HlTune.Seed, 1);
            r.Breather = 0; r.Wave = 1; r.Queue.Clear();
            for (int i = 0; i < 3; i++) r.Enemies.Add(Drone(10 + i, 20 + i * 10, 30, 20));
            r.Step(new[] { Idle(r.Mechs[0]) });
            Assert.AreEqual(0, Count(r, HlEv.Marked));
            r.Events.Clear();
            r.Enemies[0].Alive = false;
            r.Step(new[] { Idle(r.Mechs[0]) });
            Assert.AreEqual(2, Count(r, HlEv.Marked));
        }

        [Test]
        public void HeavyPress_BeforeTheAtbIsFull_IsDenied()
        {
            var r = Quiet(); var m = r.Mechs[0];
            r.Step(new[] { Idle(m, PilotInput.Heavy) });
            Assert.AreEqual(1, Count(r, HlEv.HeavyDenied));
            Assert.That(m.Ring, Is.LessThan(0));
        }

        [Test]
        public void PerfectHeavy_RaisesTheComboByOne()
        {
            var r = Quiet(); var m = r.Mechs[0]; m.Atb = HlTune.AtbFill;
            for (int t = 0; t < 60; t++) r.Step(new[] { Idle(m, PilotInput.Heavy) });
            r.Step(new[] { Idle(m) });
            Assert.AreEqual(Grade.Perfect, m.LastGrade);
            Assert.AreEqual(2, m.Combo);
        }

        [Test]
        public void PerfectHeavyKill_DoublesTheScrap()
        {
            var r = Quiet();
            var d = Drone(1, 30, 9, 140, hp: 1); r.Enemies.Add(d);
            r.hitEnemy(d, HlTune.PileDmg, 0, HitKind.Heavy, Grade.Perfect);
            int n = 0; foreach (var e in r.Events) if (e.Type == HlEv.EnemyKilled) n = (int)e.V;
            Assert.That(n, Is.InRange(HlTune.DroneScrapMin * 2, HlTune.DroneScrapMax * 2));
            Assert.AreEqual(n, r.Scraps.Count);
        }

        [Test]
        public void DroneOrb_HitsTheMechForSeven()
        {
            var r = Quiet(); var m = r.Mechs[0];
            r.Orbs.Add(new Orb { X = m.X, Y = m.Y + 5, Z = m.Z, Life = 1, Dmg = HlTune.DroneShotDmg });
            r.Step(new[] { Idle(m) });
            Assert.AreEqual(HlTune.MechArmor - 7, m.Armor, 1e-4f);
        }

        [Test]
        public void InputLogWithBrokenChunks_ReplaysToTheSameStateHash()
        {
            var r = Quiet(); var m = r.Mechs[0]; var log = new InputLog(HlTune.Seed, 1);
            var inp = new[] { PilotInput.Make(0, 0, m.X + 8, m.Y + 4, m.Z + 30, PilotInput.Fire) };   // into the shack row beside the street
            for (int t = 0; t < 60 * 90 && r.District.Broken == 0; t++) { log.Record(inp); r.Step(inp); r.Events.Clear(); }
            for (int t = 0; t < 120; t++) { log.Record(inp); r.Step(inp); r.Events.Clear(); }
            Assert.That(r.District.Broken, Is.GreaterThan(0), "the minigun should break a chunk");
            Assert.AreEqual(r.StateHash(), log.Replay(waves: false).StateHash());
        }
            // ---- drone fire tuning (dodgeable orbs, a tell) and the last enemies closing in

        static Enemy Watcher(Raid r, float dx, bool marked = false)
        {
            var m = r.Mechs[0];
            var d = new Enemy { Id = 50, Kind = EnemyKind.Drone, X = m.X + dx, Y = m.Y + HlTune.DroneHover, Z = m.Z, Hp = 999, MaxHp = 999, R = HlTune.DroneRadius, H = 2, Cd = 0, Marked = marked, Head = -(float)Math.PI / 2 };
            r.Enemies.Add(d);
            return d;
        }

        [Test]
        public void Drone_TellsForTheWindUpBeforeEachOrb()
        {
            var r = Quiet(); Watcher(r, 30);
            int tell = -1, shot = -1;
            for (int t = 0; t < 240 && shot < 0; t++)
            {
                r.Step(new[] { Idle(r.Mechs[0]) });
                foreach (var e in r.Events) { if (e.Type == HlEv.DroneTell && tell < 0) tell = t; if (e.Type == HlEv.EnemyShot) shot = t; }
                r.Events.Clear();
            }
            Assert.That(tell, Is.GreaterThanOrEqualTo(0), "no tell");
            Assert.AreEqual(HlTune.DroneWindUp, (shot - tell) * HlTune.Dt, 1.5f * HlTune.Dt);
        }

        static bool OrbHits(bool dash)
        {
            var r = Quiet(); var m = r.Mechs[0];
            float ox = m.X + 30, oy = m.Y + 9, oz = m.Z, tx = m.X - ox, ty = m.Y + 5.5f - oy, tz = 0, l = (float)Math.Sqrt(tx * tx + ty * ty);
            r.Orbs.Add(new Orb { X = ox, Y = oy, Z = oz, Vx = tx / l * HlTune.DroneShotSpeed, Vy = ty / l * HlTune.DroneShotSpeed, Vz = 0, Life = HlTune.DroneShotLife, Dmg = HlTune.DroneShotDmg });
            for (int t = 0; t < 300; t++)
            {
                // the dash goes across the orb's line (+z, along the street's width is short, so it is -x/+z mixed: here +z)
                r.Step(new[] { Idle(m, dash && t == 0 ? PilotInput.Dash : (byte)0, 0, dash && t < 2 ? 1 : 0) });
                foreach (var e in r.Events) if (e.Type == HlEv.MechHit) return true;
                r.Events.Clear();
            }
            return false;
        }

        [Test]
        public void ADashAcrossItsLine_BeatsAnOrbFrom30m()
        {
            Assert.IsTrue(OrbHits(false), "an orb at a mech that stands still hits");
            Assert.IsFalse(OrbHits(true), "a dash across its line beats it");
        }

        [Test]
        public void AMarkedDrone_ClosesInOnTheMech()
        {
            var r = Quiet(); var d = Watcher(r, 45, marked: true); var m = r.Mechs[0];
            Run(r, 60 * 10, q => Idle(q));
            float dist = (float)Math.Sqrt((d.X - m.X) * (d.X - m.X) + (d.Z - m.Z) * (d.Z - m.Z));
            Assert.That(dist, Is.LessThan(HlTune.MarkedRange + 4f));
            Assert.That(HlTune.MarkedRange, Is.LessThan(HlTune.DroneRange));
        }
    }
}
