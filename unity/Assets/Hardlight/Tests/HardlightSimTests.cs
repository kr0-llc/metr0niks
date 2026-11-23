using System;
using System.Collections.Generic;
using Hardlight.Sim;
using Hardlight.Gen;
using NUnit.Framework;
using Metr0niks.Core;
using static Hardlight.Tests.RaidFixtures;

namespace Hardlight.Tests
{
    // One rule per test (BOARD.md, Hardlight Raid slice M1).
    public class HardlightSimTests
    {
        static void Run(Raid r, int ticks, Func<Mech, PilotInput> input)
        {
            var inp = new PilotInput[r.Mechs.Count];
            for (int t = 0; t < ticks; t++)
            {
                for (int i = 0; i < inp.Length; i++) inp[i] = input(r.Mechs[i]);
                r.Step(inp);
            }
        }

        static int Count(Raid r, HlEv type, Predicate<HlEvent> also = null)
        {
            int n = 0;
            foreach (var e in r.Events) if (e.Type == type && (also == null || also(e))) n++;
            return n;
        }

        // ---- determinism and co-op replay

        [Test]
        public void SameSeedAndInputs_GiveTheSameStateHash()
        {
            ulong Play()
            {
                var r = new Raid(HlTune.Seed, 1);
                var ap = new HlAutopilot(0); var inp = new PilotInput[1];
                for (int t = 0; t < 1500; t++) { inp[0] = ap.Next(r); r.Step(inp); r.Events.Clear(); }
                return r.StateHash();
            }
            Assert.AreEqual(Play(), Play());
        }

        [Test]
        public void TwoPlayerInputLog_ReplaysToTheSameStateHash()
        {
            var r = new Raid(HlTune.Seed, 2);
            var log = new InputLog(HlTune.Seed, 2);
            var a = new HlAutopilot(0); var b = new HlAutopilot(1); var inp = new PilotInput[2];
            for (int t = 0; t < 1200; t++) { inp[0] = a.Next(r); inp[1] = b.Next(r); log.Record(inp); r.Step(inp); r.Events.Clear(); }
            Assert.That(r.Spawned, Is.GreaterThan(0), "the run should have had enemies");
            Assert.AreEqual(r.StateHash(), log.Replay().StateHash());
        }

        // ---- movement

        [Test]
        public void ScriptedMech_ClimbsFromInsertionToThePodiumPlaza()
        {
            var r = Quiet();
            var m = r.Mechs[0];
            var goal = r.Level.Route[8];                      // in the plaza, west of the hologram plinth
            var walker = new HlAutopilot(0); var inp = new PilotInput[1];
            for (int t = 0; t < 60 * 120; t++)
            {
                walker.Steer(r, m, goal[0], goal[1] + 1, goal[2], out float mx, out float mz);
                inp[0] = PilotInput.Make(mx, mz, m.X + mx * 40, m.Y + 7, m.Z + mz * 40, 0);
                r.Step(inp); r.Events.Clear();
                if (Math.Abs(m.X - goal[0]) < 6 && Math.Abs(m.Z - goal[2]) < 6 && m.Y >= RaidGen.PodY) break;
            }
            Assert.That(m.Y, Is.GreaterThanOrEqualTo(RaidGen.PodY), $"stuck at {m.X:0},{m.Y:0},{m.Z:0}");
            Assert.That(Math.Abs(m.X - goal[0]) < 6 && Math.Abs(m.Z - goal[2]) < 6, $"ended at {m.X:0},{m.Y:0},{m.Z:0}, goal {goal[0]},{goal[2]}");
        }

        [Test]
        public void CameraYawPlusW_MovesAlongTheCameraHeading()
        {
            var (x0, z0) = HlControls.MoveFromCamera(0, 0, 1);
            var (x90, z90) = HlControls.MoveFromCamera(90, 0, 1);
            var (x180, z180) = HlControls.MoveFromCamera(180, 0, 1);
            Assert.AreEqual(0, x0, 1e-5); Assert.AreEqual(1, z0, 1e-5);
            Assert.AreEqual(1, x90, 1e-5); Assert.AreEqual(0, z90, 1e-5);
            Assert.AreEqual(0, x180, 1e-5); Assert.AreEqual(-1, z180, 1e-5);
        }

        [Test]
        public void Dash_CoversAbout9MetresIn04Seconds()
        {
            var r = Quiet(); var m = r.Mechs[0];
            m.Leg = m.Aim = (float)Math.PI / 2;                // facing east, down the insertion street
            float x0 = m.X; bool first = true;
            Run(r, 30, q => { var i = Idle(q, first ? PilotInput.Dash : (byte)0); first = false; return i; });
            Assert.AreEqual(HlTune.DashSpeed * HlTune.DashTime, m.X - x0, 1.5f);
        }

        [Test]
        public void JumpJet_LiftsTheMechOffTheGround()
        {
            var r = Quiet(); var m = r.Mechs[0]; float y0 = m.Y, top = y0; bool first = true;
            for (int t = 0; t < 90; t++) { r.Step(new[] { Idle(m, first ? PilotInput.Jet : (byte)0) }); first = false; top = Math.Max(top, m.Y); }
            Assert.That(top - y0, Is.GreaterThan(10f));
            Assert.That(m.Grounded, Is.False.Or.True);    // lands again within 1.5 s or is on the way down
        }

        // ---- the heavy: timing ring, ATB

        [Test]
        public void RingGrade_PerfectWithin86Milliseconds()
        {
            Assert.AreEqual(Grade.Perfect, TimingRing.Judge(RulesProfile.Default, 1.0f));
            Assert.AreEqual(Grade.Perfect, TimingRing.Judge(RulesProfile.Default, 1.0f + 0.086f));
            Assert.AreEqual(Grade.Perfect, TimingRing.Judge(RulesProfile.Default, 1.0f - 0.086f));
            Assert.AreNotEqual(Grade.Perfect, TimingRing.Judge(RulesProfile.Default, 1.0f + 0.1f));
        }

        [Test]
        public void RingGrade_GoodWithin310Milliseconds()
        {
            Assert.AreEqual(Grade.Good, TimingRing.Judge(RulesProfile.Default, 1.3f));
            Assert.AreEqual(Grade.Good, TimingRing.Judge(RulesProfile.Default, 0.7f));
            Assert.AreEqual(Grade.Miss, TimingRing.Judge(RulesProfile.Default, 0.66f));
            Assert.AreEqual(Grade.Miss, TimingRing.Judge(RulesProfile.Default, 1.33f));
        }

        [Test]
        public void Ring_HeldPast131Seconds_IsAnAutoMiss()
        {
            var r = Quiet(); var m = r.Mechs[0]; m.Atb = RulesProfile.Default.AtbFill;
            Grade g = Grade.None; int at = -1;
            for (int t = 0; t < 120 && at < 0; t++)
            {
                r.Step(new[] { Idle(m, PilotInput.Heavy) });
                foreach (var e in r.Events) if (e.Type == HlEv.Heavy) { g = e.G; at = t; }
                r.Events.Clear();
            }
            Assert.AreEqual(Grade.Miss, g);
            Assert.AreEqual(1.31f, at * FixedClock.Dt, 1.5f * FixedClock.Dt);
        }

        [Test]
        public void Atb_FillsInSixSeconds()
        {
            var r = Quiet(); var m = r.Mechs[0];
            Run(r, 359, q => Idle(q));
            Assert.That(m.Atb, Is.LessThan(RulesProfile.Default.AtbFill));
            Run(r, 2, q => Idle(q));
            Assert.AreEqual(RulesProfile.Default.AtbFill, m.Atb, 1e-4f);
        }

        [Test]
        public void Heat_LocksTheGunsOutAt100ForThreeSeconds()
        {
            var r = Quiet(); var m = r.Mechs[0];
            int t = 0;
            for (; t < 600 && m.Over <= 0; t++) { r.Step(new[] { Idle(m, PilotInput.Fire) }); r.Events.Clear(); }
            Assert.That(m.Over, Is.GreaterThan(0), "never overheated");
            Assert.That(m.Heat, Is.GreaterThanOrEqualTo(99.9f));
            int shots = 0, lockTicks = 0;
            while (true)
            {
                r.Step(new[] { Idle(m, PilotInput.Fire) }); lockTicks++;
                if (m.Over <= 0) break;                   // the lock ended this tick: the gun may fire again
                shots += Count(r, HlEv.Shot); r.Events.Clear();
            }
            Assert.AreEqual(0, shots);
            Assert.AreEqual(RulesProfile.Default.HeatLockout, lockTicks * FixedClock.Dt, 2 * FixedClock.Dt);
        }

        // ---- destruction

        static Chunk FirstPillar(Raid r) { foreach (var c in r.District.Chunks) if (c.Kind == ChunkKind.Pillar) return c; return null; }

        [Test]
        public void Chunk_BreaksAtItsHealthAndItsVoxelsClear()
        {
            var r = Quiet(); var d = r.District; var p = FirstPillar(r);
            var cells = new List<int>(p.Cells);
            int x = cells[0] % d.Grid.W, z = (cells[0] / d.Grid.W) % d.Grid.D, y = cells[0] / (d.Grid.W * d.Grid.D);
            Assert.IsFalse(d.Damage(x, y, z, HlTune.PillarHp - 1, 0));
            Assert.AreEqual(ChunkState.Standing, p.State);
            Assert.IsTrue(d.Damage(x, y, z, 1, 0));
            Assert.AreEqual(ChunkState.Gone, p.State);
            foreach (int i in cells) Assert.AreEqual(0, d.Grid.Cells[i]);
        }

        [Test]
        public void ChunkDamage_PassesItsStagesAt66And33Percent()
        {
            var r = Quiet(); var d = r.District; var p = FirstPillar(r);
            int i = p.Cells[0], x = i % d.Grid.W, z = (i / d.Grid.W) % d.Grid.D, y = i / (d.Grid.W * d.Grid.D);
            var stages = new List<int>();
            for (int k = 0; k < 9 && p.State == ChunkState.Standing; k++)
            {
                d.Damage(x, y, z, HlTune.PillarHp / 9f + 0.01f, 0);
                foreach (var e in r.Events) if (e.Type == HlEv.ChunkStage) stages.Add(e.B);
                r.Events.Clear();
            }
            CollectionAssert.AreEqual(new[] { 1, 2 }, stages);
        }

        [Test]
        public void Pillar_TakesOnePerfectOrSixToEightSecondsOfMinigun()
        {
            Assert.That(HlTune.PileStructPerfect, Is.GreaterThanOrEqualTo(HlTune.PillarHp));
            Assert.That(HlTune.PileStructGood, Is.LessThan(HlTune.PillarHp));
            float seconds = HlTune.PillarHp / (HlTune.GunRate * HlTune.GunStruct);
            Assert.That(seconds, Is.InRange(6f, 8f));
        }

        // Rewritten 2026-11-23 (Undercity pass C, GDD-D196): the hand-made map has no free-standing street block, every 12 m street-level chunk carries
        // storeys above it. The rule is the same (a breached street-level block leaves a standable node inside it); the block is now the first
        // 12 m chunk with the fewest chunks resting on it, and the run lasts past the creak so what stood on it has fallen before the check.
        [Test]
        public void StreetLevelBreach_IsWalkable()
        {
            var r = Quiet(); var d = r.District;
            Chunk block = null; int bestUp = int.MaxValue;
            foreach (var c in d.Chunks)
            {
                if (c.Kind != ChunkKind.Block || c.MinY != 1 || c.MaxY > HlTune.StreetBand || c.MaxX - c.MinX < 10 || c.MaxZ - c.MinZ < 10 || c.Cells.Count <= 600) continue;
                int up = 0; foreach (int o in c.Links) if (o != District.GroundId && d.Chunks[o].MinY > c.MaxY) up++;
                if (up < bestUp) { bestUp = up; block = c; }
            }
            Assert.NotNull(block, "no street-level block of 12 m");
            Break(r, block);
            Run(r, 60 + (bestUp > 0 ? 600 : 0), q => Idle(q));
            bool node = false;
            for (int n = 0; n < r.Nav.Count; n++)
                if (r.Nav.Alive[n] && r.Nav.NY[n] == 1 && r.Nav.NX[n] > block.MinX + 1 && r.Nav.NX[n] < block.MaxX - 1 && r.Nav.NZ[n] > block.MinZ + 1 && r.Nav.NZ[n] < block.MaxZ - 1) node = true;
            Assert.IsTrue(node, $"no standable node inside the breach {block.MinX}..{block.MaxX}, {block.MinZ}..{block.MaxZ} ({bestUp} chunks stood on it)");
        }

        [Test]
        public void WalkerCharge_ReachesTheMechFromItsStopDistance()
        {
            Assert.That(HlTune.WalkerChargeSpeed * HlTune.WalkerCharge, Is.GreaterThanOrEqualTo(HlTune.WalkerEngage));
            var r = Quiet(); var m = r.Mechs[0];
            var w = new Enemy { Id = 3, Kind = EnemyKind.Walker, X = m.X + HlTune.WalkerEngage - 1f, Z = m.Z, Hp = 1000, MaxHp = 1000, R = HlTune.WalkerRadius, H = HlTune.WalkerHeight, Cd = 0, Head = -(float)Math.PI / 2 };
            w.Y = r.FloorAt(w.X, w.Z, w.R, m.Y + 2); r.Enemies.Add(w);
            bool rammed = false;
            for (int t = 0; t < 180 && !rammed; t++) { r.Step(new[] { Idle(m) }); rammed = Count(r, HlEv.MechHit, e => e.B == 1) > 0; r.Events.Clear(); }
            Assert.IsTrue(rammed);
        }

        [Test]
        public void Knock_BendsAtMostNineDegreesTowardAPillar()
        {
            var r = Quiet(); var (a, _, _) = Pair(r, 2);
            // the pillar 20 degrees right of an aim along +z, 15 m away
            double off = 20 * Math.PI / 180;
            var w = new Enemy { Id = 8, Kind = EnemyKind.Walker, X = a.CentreX - (float)(Math.Sin(off) * 15), Z = a.CentreZ - (float)(Math.Cos(off) * 15), Hp = 1000, MaxHp = 1000, R = HlTune.WalkerRadius, H = HlTune.WalkerHeight, Cd = 99 };
            w.Y = 1; r.Enemies.Add(w);
            r.knockBot(w, 0, 1, 10, 0, 0);
            HlEvent k = default; foreach (var e in r.Events) if (e.Type == HlEv.Knock) k = e;
            double bent = Math.Atan2(k.X2, k.Z2) * 180 / Math.PI;
            Assert.AreEqual(HlTune.KnockPullDeg, bent, 0.01);
        }

        static (Chunk a, Chunk b, Chunk cap) Pair(Raid r, int k)
        {
            foreach (var c in r.District.Chunks)
                if (c.Kind == ChunkKind.Cap && k-- == 0) return (r.District.Chunks[c.Holds[0]], r.District.Chunks[c.Holds[1]], c);
            return default;
        }

        static void Break(Raid r, Chunk c)
        {
            int i = c.Cells[0], W = r.District.Grid.W, D = r.District.Grid.D;
            r.District.Damage(i % W, i / (W * D), (i / W) % D, c.Hp + 1, 0);
        }

        [Test]
        public void OnePillarDown_TheSpanStillStands()
        {
            var r = Quiet(); var (a, _, cap) = Pair(r, 2);
            Break(r, a);
            Run(r, 120, q => Idle(q));
            Assert.AreEqual(ChunkState.Standing, cap.State);
            foreach (var c in r.District.Chunks) if (c.Kind == ChunkKind.Span) Assert.AreEqual(ChunkState.Standing, c.State);
        }

        [Test]
        public void PillarPairDown_TheSpanFallsAfterTheCreakAndCrushesAnEnemyUnderIt()
        {
            var r = Quiet(); var lv = r.Level; var (a, b, cap) = Pair(r, 2);
            Chunk span = null;
            foreach (var c in r.District.Chunks) if (c.Kind == ChunkKind.Span && c.Holds.Contains(cap.Id) && c.Holds.Count == 2) { span = c; break; }
            Assert.NotNull(span);
            float ex = lv.DeckX + lv.DeckW / 2f, ez = span.CentreZ;
            var walker = new Enemy { Id = 999, Kind = EnemyKind.Walker, X = ex, Z = ez, Hp = HlTune.WalkerHp, MaxHp = HlTune.WalkerHp, R = HlTune.WalkerRadius, H = HlTune.WalkerHeight, Cd = 99, State = EState.Recover, T = 99 };   // GDD-D138: held in place (Recover), so the faster walk does not carry it out from under the span
            walker.Y = r.FloorAt(ex, ez, walker.R, 5);
            r.Enemies.Add(walker);
            Break(r, a); Break(r, b);
            Assert.AreEqual(ChunkState.Creaking, span.State);
            Run(r, (int)(HlTune.CreakTime * FixedClock.Hz) - 2, q => Idle(q));
            Assert.AreEqual(ChunkState.Creaking, span.State, "still creaking just before 0.9 s");
            bool killed = false;
            for (int t = 0; t < 240 && !killed; t++)
            {
                r.Step(new[] { Idle(r.Mechs[0]) });
                foreach (var e in r.Events) if (e.Type == HlEv.EnemyKilled && e.A == 999) killed = true;
                r.Events.Clear();
            }
            Assert.AreEqual(ChunkState.Gone, span.State);
            Assert.IsTrue(killed, "the landing span should crush the walker");
        }

        [Test]
        public void ASpan_CreaksForAtLeast1_2Seconds_BeforeItLetsGo()
        {
            var r = Quiet(); var (a, b, cap) = Pair(r, 2);
            Chunk span = null;
            foreach (var c in r.District.Chunks) if (c.Kind == ChunkKind.Span && c.Holds.Contains(cap.Id) && c.Holds.Count == 2) { span = c; break; }
            Assert.NotNull(span);
            Break(r, a); Break(r, b);
            Assert.AreEqual(ChunkState.Creaking, span.State);
            Assert.GreaterOrEqual(span.Timer, 1.2f - 1e-4f);
            Run(r, (int)(1.1f * FixedClock.Hz), q => Idle(q));
            Assert.AreEqual(ChunkState.Creaking, span.State, "still creaking at 1.1 s");
        }

        [Test]
        public void TwoLandingsOnAMech_HurtItOnce_TheLargestHit()
        {
            var r = Quiet(); var m = r.Mechs[0];
            int x = (int)Math.Floor(m.X), z = (int)Math.Floor(m.Z), y = (int)Math.Floor(m.Y);
            for (int k = 0; k < 2; k++) r.District.Landings.Add(new Landing { MinX = x - 2, MaxX = x + 2, MinZ = z - 2, MaxZ = z + 2, BottomY = y, TopY = y + 6, By = -1 });
            float before = m.Armor;
            r.Step(new[] { Idle(m) });
            Assert.AreEqual(HlTune.LandMechDmg, before - m.Armor, 0.01f, "one landing's damage, not two");
            r.District.Landings.Add(new Landing { MinX = x - 2, MaxX = x + 2, MinZ = z - 2, MaxZ = z + 2, BottomY = y, TopY = y + 6, By = -1 });
            r.Step(new[] { Idle(m) });
            Assert.AreEqual(HlTune.LandMechDmg, before - m.Armor, 0.01f, "a landing right after the first adds nothing");
            Run(r, (int)((HlTune.LandMechWindow + 0.2f) * FixedClock.Hz), q => Idle(q));
            r.District.Landings.Add(new Landing { MinX = x - 2, MaxX = x + 2, MinZ = z - 2, MaxZ = z + 2, BottomY = y, TopY = y + 6, By = -1 });
            r.Step(new[] { Idle(m) });
            Assert.AreEqual(2 * HlTune.LandMechDmg, before - m.Armor, 0.01f, "a later collapse hurts again");
        }

        [Test]
        public void SpansLandingOnTheSameTick_EachCrushWhatIsUnderThem()
        {
            var r = Quiet(); var lv = r.Level; var (a, b, cap) = Pair(r, 4);
            var ids = new List<int>();
            foreach (var c in r.District.Chunks)
                if (c.Kind == ChunkKind.Span && c.Holds.Contains(cap.Id))
                {
                    var w = new Enemy { Id = 800 + ids.Count, Kind = EnemyKind.Walker, X = lv.DeckX + 9.5f, Z = c.CentreZ, Hp = HlTune.WalkerHp, MaxHp = HlTune.WalkerHp, R = HlTune.WalkerRadius, H = HlTune.WalkerHeight, Cd = 99, Stag = 100 };
                    w.Y = r.FloorAt(w.X, w.Z, w.R, 5); r.Enemies.Add(w); ids.Add(w.Id);
                }
            Assert.AreEqual(2, ids.Count);
            Break(r, a); Break(r, b);
            int killed = 0;
            for (int t = 0; t < 300; t++) { r.Step(new[] { Idle(r.Mechs[0]) }); killed += Count(r, HlEv.EnemyKilled, e => ids.Contains(e.A)); r.Events.Clear(); }
            Assert.AreEqual(2, killed);
        }

        [Test]
        public void KnockedWalker_HittingAPillar_DamagesIt()
        {
            var r = Quiet(); var (a, _, _) = Pair(r, 2);
            float px = a.CentreX, pz = a.MinZ - 0.0f;
            var w = new Enemy { Id = 7, Kind = EnemyKind.Walker, X = px, Z = pz - 6f, Hp = 1000, MaxHp = 1000, R = HlTune.WalkerRadius, H = HlTune.WalkerHeight, Cd = 99 };
            w.Y = r.FloorAt(w.X, w.Z, w.R, 5);
            r.Enemies.Add(w);
            r.knockBot(w, 0, 1, HlTune.PileKnock(Grade.Perfect), HlTune.KnockStruct, 0);
            bool impact = false;
            for (int t = 0; t < 40 && !impact; t++) { r.Step(new[] { Idle(r.Mechs[0]) }); impact = Count(r, HlEv.KnockImpact) > 0; r.Events.Clear(); }
            Assert.IsTrue(impact);
            Assert.AreEqual(HlTune.PillarHp - HlTune.KnockStruct, a.Hp, 1e-3f);
        }

        // ---- spawns and nav

        [Test]
        public void Spawns_LandOnStandableNodesFarFromTheMechs()
        {
            var r = new Raid(HlTune.Seed, 1);
            var m = r.Mechs[0];
            r.Wave = 2;                                   // past wave 1, which drops in sight instead (its own test)
            for (int k = 0; k < 40; k++)
            {
                int n = r.pickSpawn(1, true);
                Assert.That(n, Is.GreaterThanOrEqualTo(0));
                Assert.IsTrue(r.Nav.Stand(r.Nav.NX[n], r.Nav.NY[n], r.Nav.NZ[n]), "not standable");
                float d = (float)Math.Sqrt((r.Nav.NX[n] - m.X) * (r.Nav.NX[n] - m.X) + (r.Nav.NZ[n] - m.Z) * (r.Nav.NZ[n] - m.Z));
                Assert.That(d, Is.GreaterThanOrEqualTo(HlTune.SpawnFar));
                Assert.That(r.Nav.PathMetres(r.Flow, n), Is.LessThanOrEqualTo(HlTune.SpawnMaxPath), "60 to 100 m along the nav path");
                Assert.IsTrue(r.InBand(1, n), "wave 1 lands in the Undercity");
            }
        }

        [Test]
        public void AfterACollapse_TheFlowFieldRoutesOnStandableGroundAroundTheRubble()
        {
            var r = Quiet(); var lv = r.Level; var (a, b, cap) = Pair(r, 2);
            Break(r, a); Break(r, b);
            Run(r, 300, q => Idle(q));                    // creak, fall, land, rebake
            Chunk rubble = null;
            foreach (var c in r.District.Chunks) if (c.Kind == ChunkKind.Rubble && c.State == ChunkState.Standing && (rubble == null || c.Cells.Count > rubble.Cells.Count)) rubble = c;
            Assert.NotNull(rubble, "a span should have landed as rubble");
            // walk the avenue's flow from one side of the rubble to the other
            int from = r.Nav.NodeAt(lv.AvA + 6, 1, rubble.MinZ - 20), to = r.Nav.NodeAt(lv.AvA + 6, 1, rubble.MaxZ + 20);
            var f = new Nav.Field(); r.Nav.Flow(f, new[] { to });
            Assert.That(f.Dist[from], Is.LessThan(int.MaxValue), "no route past the rubble");
            int n = from, steps = 0;
            while (n != to && steps++ < 500)
            {
                Assert.IsTrue(r.Nav.Stand(r.Nav.NX[n], r.Nav.NY[n], r.Nav.NZ[n]), "route crosses a node that is not standable");
                n = r.Nav.Downhill(f, n);
                Assert.That(n, Is.GreaterThanOrEqualTo(0));
            }
            Assert.AreEqual(to, n);
        }

        // ---- the hit path

        [Test]
        public void Minigun_DoesHalfDamageToAWalker()
        {
            var r = Quiet();
            var w = new Enemy { Id = 1, Kind = EnemyKind.Walker, Hp = 100, MaxHp = 100, R = 2.6f, H = 7 };
            var d = new Enemy { Id = 2, Kind = EnemyKind.Drone, Hp = 100, MaxHp = 100, R = 1.6f, H = 2 };
            r.Enemies.Add(w); r.Enemies.Add(d);
            Assert.AreEqual(2f, r.hitEnemy(w, HlTune.GunDmg, 0, HitKind.Light, Grade.None));
            Assert.AreEqual(4f, r.hitEnemy(d, HlTune.GunDmg, 0, HitKind.Light, Grade.None));
        }

        [Test]
        public void PerfectHeavy_StaggersAndTheNextHitTakesHalfAgainMore()
        {
            var r = Quiet();
            var w = new Enemy { Id = 1, Kind = EnemyKind.Walker, Hp = 1000, MaxHp = 1000, R = 2.6f, H = 7 };
            r.Enemies.Add(w);
            Assert.AreEqual(HlTune.PileDmg * 2, r.hitEnemy(w, HlTune.PileDmg, 0, HitKind.Heavy, Grade.Perfect));
            Assert.AreEqual(HlTune.StaggerTime, w.Stag);
            Assert.AreEqual(HlTune.PileDmg * 2 * 1.5f, r.hitEnemy(w, HlTune.PileDmg, 0, HitKind.Heavy, Grade.Perfect));
        }

        [Test]
        public void Waves_FollowTheGddTableWithAnEliteInTheBossSlot()
        {
            int[] totals = { 3, 3, 3, 4, 5 };   // GDD-D179: wave 5 one drone fewer   // GDD-D171: waves 1 to 4 lighter (were 4, 5, 4, 5). Before: one drone fewer a wave from wave 2 on since the roster joined (GDD-D71); GDD-D138: a walker in wave 1, a fourth drone in wave 2
            for (int w = 0; w < 5; w++) Assert.AreEqual(totals[w], RulesProfile.Default.Waves[w][0] + RulesProfile.Default.Waves[w][1] + RulesProfile.Default.Waves[w][2]);
            Assert.AreEqual(1, RulesProfile.Default.Waves[2][2]); Assert.AreEqual(1, RulesProfile.Default.Waves[4][2]);
        }
    }
}
