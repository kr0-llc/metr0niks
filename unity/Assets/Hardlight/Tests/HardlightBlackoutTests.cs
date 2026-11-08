using System;
using System.Collections.Generic;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // Blackout shut-off and the Structural mark's removal (GDD-D74, D75, D76, D77; BOARD.md "Blackout shutoff and Structural mark removal: plan").
    // One rule per test. Enemies are placed by hand 12 m east of the mech (on the insertion plaza), the circle is cast through the real
    // Netsight path (slot 1 of the default hand is Blackout), and the raid is stepped at 60 Hz.
    public class HardlightBlackoutTests
    {
        static Raid Quiet(int players = 1) { var r = new Raid(HlTune.Seed, players, waves: false); r.Dev.God = true; return r; }

        static PilotInput Idle(Mech m, byte b = 0)
        {
            Raid.Forward(m.Aim, out float fx, out float fz);
            return PilotInput.Make(0, 0, m.X + fx * 40, m.Y + HlTune.EyeHeight, m.Z + fz * 40, b);
        }

        static void Steps(Raid r, int ticks) { for (int i = 0; i < ticks; i++) r.Step(new[] { Idle(r.Mechs[0]) }); }
        static void Seconds(Raid r, float s) => Steps(r, (int)Math.Round(s * FixedClock.Hz));
        static int Count(Raid r, HlEv t) { int n = 0; foreach (var e in r.Events) if (e.Type == t) n++; return n; }

        // Casts Blackout (hand slot 1) at the point through the Netsight overlay; two ticks (the press, then the release).
        static void Cast(Raid r, float x, float z)
        {
            var m = r.Mechs[0]; r.Mechs[0].Bw.Value = 100;
            r.Step(new[] { Idle(m, PilotInput.Netsight).WithSlot(1, x, m.Y, z) });
            r.Step(new[] { Idle(m) });
        }

        // A landed enemy of the kind standing dx metres east of the mech, on the floor (a drone at its hover height).
        static Enemy Put(Raid r, EnemyKind kind, float dx = 12f, float dz = 0f)
        {
            var m = r.Mechs[0]; float x = m.X + dx, z = m.Z + dz;
            var e = r.SpawnAt(kind, false, x, z);
            e.Dropping = false; e.Vy = 0; e.Cd = 0; e.Head = 0;
            e.Y = r.FloorAt(x, z, e.R, m.Y + 1.5f) + (kind == EnemyKind.Drone ? HlTune.DroneHover : 0f);
            e.Hp = e.MaxHp = 5000f;
            r.Events.Clear();
            return e;
        }

        static void CastOver(Raid r, Enemy e) => Cast(r, e.X, e.Z);

        // ---- the numbers

        [Test]
        public void TheCircle_Is24MetresTenSecondsForForty_AndBossesShutOffFor30Percent()
        {
            Assert.AreEqual(24f, HlTune.BlackoutRadius); Assert.AreEqual(10f, HlTune.BlackoutTime); Assert.AreEqual(40f, HlTune.BlackoutCost);
            Assert.AreEqual(0.3f, HlTune.BossBlackoutFrac, 1e-6f); Assert.AreEqual(0.5f, HlTune.BlackoutMinOff); Assert.AreEqual(3f, HlTune.BlackoutLandCap); Assert.AreEqual(0.6f, HlTune.BlackoutGrace);
        }

        [Test]
        public void TheNewEvents_AreAppendedAtTheEnd_SoNoIdMoves()
        {
            Assert.AreEqual((int)HlEv.JetDenied + 1, (int)HlEv.EnemyOff);
            Assert.AreEqual((int)HlEv.JetDenied + 2, (int)HlEv.EnemyOn);
            Assert.AreEqual((int)HlEv.JetDenied + 3, (int)HlEv.DroneDown);
            Assert.AreEqual((int)HlEv.DroneDown + 2, Enum.GetValues(typeof(HlEv)).Length - 1, "only the two crate events (GDD-D88) come after them");
        }

        // ---- shut-off

        [Test]
        public void EveryKindInsideTheCircle_ShutsOff_AndStopsWhereItStands()
        {
            foreach (var kind in new[] { EnemyKind.Drone, EnemyKind.Walker, EnemyKind.Sniper, EnemyKind.Tick, EnemyKind.Bulwark, EnemyKind.Boss })
            {
                var r = Quiet(); var e = Put(r, kind);
                CastOver(r, e);
                Assert.Greater(e.Off, 0f, kind + " is shut off");
                Assert.AreEqual(1, Count(r, HlEv.EnemyOff), kind + " says so once");
                float x = e.X, z = e.Z; Seconds(r, 1f);
                Assert.AreEqual(x, e.X, 1e-3f, kind + " x"); Assert.AreEqual(z, e.Z, 1e-3f, kind + " z");
                Assert.AreEqual(Math.Abs(e.Vx) + Math.Abs(e.Vz), 0f, 1e-3f, kind + " is not moving");
            }
        }

        [Test]
        public void ANonBossShutOff_LastsUntilTheCircleEnds_AndEveryoneRebootsTogether()
        {
            var r = Quiet(); var a = Put(r, EnemyKind.Walker, 10f); var b = Put(r, EnemyKind.Bulwark, 14f, 3f);
            Cast(r, a.X, a.Z);
            Assert.AreEqual(HlTune.BlackoutTime, a.Off, 0.1f); Assert.AreEqual(HlTune.BlackoutTime, b.Off, 0.1f);
            Seconds(r, 9.5f);
            Assert.Greater(a.Off, 0f, "still off just before 10 s"); Assert.AreEqual(a.Off > 0, b.Off > 0);
            Seconds(r, 0.7f);
            Assert.AreEqual(0f, a.Off); Assert.AreEqual(0f, b.Off);
            Assert.AreEqual(0, r.Blackouts.Count);
            Assert.AreEqual(2, Count(r, HlEv.EnemyOn), "each says it is back");
        }

        [Test]
        public void Reboot_ResetsAChargeAndAWindUp_AndGivesAGraceBeforeItActs()
        {
            var r = Quiet(); var w = Put(r, EnemyKind.Walker); var d = Put(r, EnemyKind.Drone, 8f, 5f);
            w.State = EState.Charge; w.T = 0.5f; w.Cd = 0;
            Cast(r, w.X, w.Z);
            d.Wind = 0.4f;   // a wind-up the instant before the sleep, as if cut off mid-way
            Seconds(r, 10.3f);
            Assert.AreEqual(EState.Hunt, w.State, "the charge is gone"); Assert.AreEqual(0f, d.Wind, "the wind-up is gone");
            Assert.Greater(w.Cd + d.Cd, 0f, "a grace: neither may act at once");
        }

        [Test]
        public void ADrone_FallsThenLandsDisabled_AndStaysOnTheFloorUntilTheReboot()
        {
            var r = Quiet(); var d = Put(r, EnemyKind.Drone);
            float hover = d.Y, x = d.X, z = d.Z;
            CastOver(r, d);
            Assert.IsTrue(d.OffFall, "it is falling");
            Seconds(r, 3f);
            Assert.Less(d.Y, hover - HlTune.DroneHover + d.R + 0.5f, "it came down to the floor");
            Assert.IsFalse(d.OffFall); Assert.AreEqual(1, Count(r, HlEv.DroneDown));
            float landed = d.Y; Seconds(r, 3f);
            Assert.AreEqual(landed, d.Y, 1e-3f, "disabled on the ground, not hovering"); Assert.AreEqual(x, d.X, 1e-3f); Assert.AreEqual(z, d.Z, 1e-3f);
            Assert.Greater(d.Off, 0f);
            Seconds(r, 5f);
            Assert.AreEqual(0f, d.Off);
            Seconds(r, 3f);
            Assert.Greater(d.Y, landed + 1f, "after the reboot it climbs back to its hover");
        }

        [Test]
        public void AnEntrant_ShutsOffOnContact_ForTheTimeTheCircleHasLeft()
        {
            var r = Quiet(); var m = r.Mechs[0];
            var w = Put(r, EnemyKind.Walker, 12f);
            Cast(r, m.X + 12f + 60f, m.Z);            // a circle 60 m beyond it: the walker is outside
            Assert.AreEqual(0f, w.Off, "outside it is awake");
            Seconds(r, 4f);
            var c = r.Blackouts[0]; c.X = w.X; c.Z = w.Z; r.Blackouts[0] = c;   // the circle reaches it (the same as it walking in) with about 6 s left
            Steps(r, 2);
            float left = r.Blackouts[0].T;
            Assert.AreEqual(left, w.Off, 0.1f, "off for the time the circle has left, not the full ten");
            Assert.Less(w.Off, 6.2f);
        }

        [Test]
        public void AnEntrant_WithAlmostNothingLeft_ShutsOffForAtLeastHalfASecond()
        {
            var r = Quiet(); var w = Put(r, EnemyKind.Walker);
            r.Blackouts.Add(new Blackout { Id = 9, X = w.X, Z = w.Z, T = 0.2f, Hit = new List<int>() });
            Steps(r, 1);
            Assert.AreEqual(HlTune.BlackoutMinOff, w.Off + FixedClock.Dt, 0.02f);
        }

        [Test]
        public void AnEnemyThatLandsInsideTheCircle_ShutsOffForAtMostThreeSeconds()
        {
            var r = Quiet(); var m = r.Mechs[0];
            Cast(r, m.X + 12f, m.Z);
            var w = r.SpawnAt(EnemyKind.Walker, false, m.X + 12f, m.Z);   // drops in from 45 m, into the circle
            Assert.IsTrue(w.Dropping);
            Assert.AreEqual(0f, w.Off, "nothing happens in the air");
            for (int i = 0; i < 400 && w.Dropping; i++) Steps(r, 1);
            Assert.IsFalse(w.Dropping);
            Assert.Greater(w.Off, 0f); Assert.LessOrEqual(w.Off, HlTune.BlackoutLandCap + 1e-4f);
            Assert.Greater(r.Blackouts[0].T, HlTune.BlackoutLandCap, "the circle had far longer to run");
        }

        [Test]
        public void ARebootedEnemy_IsNotShutOffAgainByTheSameCircle()
        {
            var r = Quiet(); var m = r.Mechs[0];
            Cast(r, m.X + 12f, m.Z);
            var w = r.SpawnAt(EnemyKind.Walker, false, m.X + 12f, m.Z);
            for (int i = 0; i < 400 && w.Dropping; i++) Steps(r, 1);
            Seconds(r, 3.3f);
            Assert.AreEqual(0f, w.Off, "its 3 s are over");
            Assert.AreEqual(1, r.Blackouts.Count, "while the circle still stands");
            Seconds(r, 1f);
            Assert.AreEqual(0f, w.Off, "and it stays awake");
        }

        // ---- what a shut-off enemy cannot do

        [Test]
        public void ADroneShutOff_CannotFire()
        {
            var r = Quiet(); var d = Put(r, EnemyKind.Drone, 20f);
            CastOver(r, d); r.Events.Clear();
            int shots = 0; for (int i = 0; i < 300; i++) { r.Step(new[] { Idle(r.Mechs[0]) }); shots += Count(r, HlEv.EnemyShot); r.Events.Clear(); }
            Assert.AreEqual(0, shots);
            Assert.AreEqual(0, r.Orbs.Count);
        }

        [Test]
        public void AWalkerShutOff_CannotTellOrCharge()
        {
            var r = Quiet(); var w = Put(r, EnemyKind.Walker, 9f);
            CastOver(r, w); r.Events.Clear();
            int tells = 0; for (int i = 0; i < 300; i++) { r.Step(new[] { Idle(r.Mechs[0]) }); tells += Count(r, HlEv.WalkerTell) + Count(r, HlEv.WalkerCharge); r.Events.Clear(); }
            Assert.AreEqual(0, tells);
        }

        [Test]
        public void ATickShutOff_LetsGoOfItsMech_AndAddsNoHeat()
        {
            var r = Quiet(); var m = r.Mechs[0]; var t = Put(r, EnemyKind.Tick, 6f);
            t.Latch = 0; t.T = 1f;
            CastOver(r, t);
            Assert.AreEqual(-1, t.Latch, "released"); Assert.Greater(t.Off, 0f);
            float heat = m.Heat; Seconds(r, 2f);
            Assert.AreEqual(heat, m.Heat, 1e-3f, "a tick that is off adds none");
            Assert.AreEqual(0, Count(r, HlEv.TickBoom), "and does not blow");
        }

        [Test]
        public void ASniperShutOff_StaysOnItsPerch()
        {
            var r = Quiet();
            r.Spawn(3); var s = r.Enemies[0];
            for (int i = 0; i < 600 && s.Dropping; i++) r.Step(null);
            Assert.GreaterOrEqual(s.Perch, 0, "it found a roof");
            s.JumpIn = 999; s.Cd = 0;
            int perch = s.Perch; float x = s.X, y = s.Y, z = s.Z;
            Cast(r, s.X, s.Z);
            Seconds(r, 3f);
            Assert.Greater(s.Off, 0f); Assert.AreEqual(perch, s.Perch);
            Assert.AreEqual(x, s.X, 1e-3f); Assert.AreEqual(y, s.Y, 1e-3f); Assert.AreEqual(z, s.Z, 1e-3f);
        }

        [Test]
        public void ADroneShutOff_TakesNoPod_AndAnAwakeOneStillDoes()
        {
            int Taken(bool blackout)
            {
                var r = Quiet(); var d = Put(r, EnemyKind.Drone);
                r.Pods.Add(new Pod { Id = 1, Type = PodType.Repair, X = d.X, Y = r.FloorAt(d.X, d.Z, 1f, d.Y), Z = d.Z, Landed = true });
                d.PodId = 1;
                if (blackout) CastOver(r, d);
                Seconds(r, 2f);
                return r.PodsStolen;
            }
            Assert.AreEqual(1, Taken(false), "an awake drone over the pod takes it");
            Assert.AreEqual(0, Taken(true), "a shut-off one does not");
        }

        // ---- what still works

        [Test]
        public void ShutOffEnemies_TakeDamageNormally_AndAPerfectStaggersThem()
        {
            var r = Quiet(); var w = Put(r, EnemyKind.Walker);
            CastOver(r, w);
            float hp = w.Hp;
            float d = r.hitEnemy(w, 40, 0, HitKind.Light, Grade.None);
            Assert.Greater(d, 0f); Assert.AreEqual(hp - d, w.Hp, 1e-3f);
            r.hitEnemy(w, 40, 0, HitKind.Heavy, Grade.Perfect);
            Assert.Greater(w.Stag, 0f, "a Perfect staggers it"); Assert.Greater(w.Off, 0f, "and it is still off");
            Assert.AreEqual(1, Count(r, HlEv.Stagger));
            float s0 = w.Stag; Steps(r, 10);
            Assert.Less(w.Stag, s0, "the stagger still ticks down");
        }

        [Test]
        public void AKillOfAShutOffEnemy_PaysTheNormalHalf_EvenOnAPerfect()
        {
            int Cubes(bool off)
            {
                var r = Quiet(); var w = Put(r, EnemyKind.Walker);
                if (off) w.Off = 5f;
                w.Hp = 1;
                r.Events.Clear();
                r.hitEnemy(w, 999, 0, HitKind.Heavy, Grade.Perfect);
                foreach (var e in r.Events) if (e.Type == HlEv.EnemyKilled) return (int)e.V;
                Assert.Fail("it did not die"); return -1;
            }
            int awake = Cubes(false), shut = Cubes(true);
            Assert.Less(shut, awake, "a Perfect kill on an awake enemy pays more");
        }

        [Test]
        public void MechsPodsAndTheCity_AreUnaffectedByACircle()
        {
            var r = Quiet(); var m = r.Mechs[0];
            Cast(r, m.X, m.Z);                                   // the mech stands in the middle
            Assert.AreEqual(1, r.Blackouts.Count);
            float x0 = m.X;
            for (int i = 0; i < 60; i++) r.Step(new[] { PilotInput.Make(1, 0, m.X + 40, m.Y + HlTune.EyeHeight, m.Z, 0) });
            Assert.AreNotEqual(x0, m.X, "the mech still walks");
            r.Pods.Add(new Pod { Id = 1, Type = PodType.Repair, X = m.X + 30, Y = m.Y, Z = m.Z, T = 0.5f });
            Seconds(r, 1f);
            Assert.IsTrue(r.Pods.Count == 0 || r.Pods[0].Landed, "the pod still lands (or has been taken)");
            Chunk pillar = null; foreach (var c in r.District.Chunks) if (c.Kind == ChunkKind.Pillar && c.State == ChunkState.Standing) { pillar = c; break; }
            float hp = pillar.Hp; int i0 = pillar.Cells[0], W = r.District.Grid.W, D = r.District.Grid.D;
            r.District.Damage(i0 % W, i0 / (W * D), (i0 / W) % D, 10f, 0);
            Assert.Less(pillar.Hp, hp, "the city still takes damage");
        }

        // ---- bosses

        [Test]
        public void ABoss_ShutsOffFor30PercentOfTheCircle_AndOnlyOncePerCircle()
        {
            var r = Quiet(); var b = Put(r, EnemyKind.Boss, 20f);
            CastOver(r, b);
            Assert.AreEqual(HlTune.BossBlackoutFrac * HlTune.BlackoutTime, b.Off, 0.05f);
            Seconds(r, 3.3f);
            Assert.AreEqual(0f, b.Off, "it woke");
            Assert.AreEqual(1, r.Blackouts.Count, "the circle is still up");
            Seconds(r, 1f);
            Assert.AreEqual(0f, b.Off, "and the same circle does not shut it off again");
        }

        [Test]
        public void ABoss_IsImmuneCircleByCircle_NotJustToTheLastOne()
        {
            var r = Quiet(); var b = Put(r, EnemyKind.Boss, 20f);
            CastOver(r, b);                                        // circle 1
            Seconds(r, 3.5f);
            CastOver(r, b);                                        // circle 2 shuts it again
            Assert.Greater(b.Off, 0f, "a new circle is a new shut-off");
            Seconds(r, 3.5f);
            Assert.AreEqual(2, r.Blackouts.Count);
            Assert.AreEqual(0f, b.Off, "and circle 1, which already had it, cannot take it a third time");
            Assert.IsTrue(r.Blackouts[0].Hit.Contains(b.Id) && r.Blackouts[1].Hit.Contains(b.Id), "each circle remembers it");
        }

        [Test]
        public void ABossShutOff_IsClampedToTheCircleTimeLeft_WithAHalfSecondMinimum()
        {
            var r = Quiet(); var b = Put(r, EnemyKind.Boss, 20f);
            r.Blackouts.Add(new Blackout { Id = 5, X = b.X, Z = b.Z, T = 1.5f, Hit = new List<int>() });
            Steps(r, 1);
            Assert.AreEqual(1.5f, b.Off + FixedClock.Dt * 2, 0.05f, "1.5 s left is less than the 3 s share");
            var r2 = Quiet(); var b2 = Put(r2, EnemyKind.Boss, 20f);
            r2.Blackouts.Add(new Blackout { Id = 5, X = b2.X, Z = b2.Z, T = 0.2f, Hit = new List<int>() });
            Steps(r2, 1);
            Assert.AreEqual(HlTune.BlackoutMinOff, b2.Off + FixedClock.Dt, 0.02f);
        }

        [Test]
        public void TheBossRiders_AreOrdinaryEnemies_AndShutOffForTheFullTime()
        {
            var r = Quiet(); var b = Put(r, EnemyKind.Boss, 25f); var t = Put(r, EnemyKind.Tick, 20f);
            t.Owner = b.Id;
            Cast(r, b.X, b.Z);
            Assert.AreEqual(HlTune.BlackoutTime, t.Off, 0.1f);
            Assert.Less(b.Off, t.Off);
        }

        // ---- circles together

        [Test]
        public void OverlappingCircles_DoNotStack_TheLongestRemainingWins()
        {
            var r = Quiet(); var w = Put(r, EnemyKind.Walker);
            CastOver(r, w);
            Seconds(r, 3f);
            float before = w.Off;
            CastOver(r, w);
            Assert.Greater(w.Off, before, "the fresher circle has longer to run");
            Assert.LessOrEqual(w.Off, HlTune.BlackoutTime + 1e-3f, "never more than one circle's worth");
        }

        // ---- determinism and the hash

        [Test]
        public void SameSeedAndInputs_GiveTheSameHash_WithACircleAndShutOffEnemies()
        {
            ulong Run()
            {
                var r = new Raid(HlTune.Seed, 1, waves: true);
                var m = r.Mechs[0];
                for (int i = 0; i < 1500; i++)
                {
                    var inp = Idle(m);
                    if (i % 7 == 0) inp = Idle(m, PilotInput.Fire);
                    if (i == 600) { r.Mechs[0].Bw.Value = 100; inp = Idle(m, PilotInput.Netsight).WithSlot(1, m.X + 10, m.Y, m.Z); }
                    r.Step(new[] { inp });
                }
                return r.StateHash();
            }
            Assert.AreEqual(Run(), Run());
        }

        [Test]
        public void TheHash_SeesAShutOffEnemy()
        {
            var a = Quiet(); var b = Quiet();
            Put(a, EnemyKind.Walker); var w = Put(b, EnemyKind.Walker);
            Assert.AreEqual(a.StateHash(), b.StateHash());
            w.Off = 2f;
            Assert.AreNotEqual(a.StateHash(), b.StateHash());
        }

        // ---- GDD-D77: a Perfect heavy pays its Bandwidth only when it connects

        [Test]
        public void APerfectHeavy_PaysItsBandwidthOnlyWhenItHitsAnEnemyOrAChunk()
        {
            var r = Quiet(); var m = r.Mechs[0];
            m.Y += 150f;                                          // up in empty air: nothing in reach
            r.Mechs[0].Bw.Value = 0;
            r.firePile(m, Grade.Perfect);
            Assert.AreEqual(0f, r.Mechs[0].Bw.Value, 1e-4f, "a Perfect swung at nothing pays nothing");
            var r2 = Quiet(); var m2 = r2.Mechs[0]; r2.Mechs[0].Bw.Value = 0;
            Raid.Forward(m2.Aim, out float fx, out float fz);
            var w = r2.SpawnAt(EnemyKind.Walker, false, m2.X + fx * 4f, m2.Z + fz * 4f);
            w.Dropping = false; w.Y = m2.Y; w.Hp = w.MaxHp = 9999;
            r2.firePile(m2, Grade.Perfect);
            Assert.AreEqual(HlTune.BwPerfect, r2.Mechs[0].Bw.Value, 1e-4f, "one that hits an enemy pays the +10");
        }

        // ---- the sight rule is gone

        [Test]
        public void TheCircleNoLongerBlinds_ADroneOutsideTheCircleSeesAsFarAsEver()
        {
            Assert.IsNull(typeof(HlTune).GetField("BlackoutSight"), "BlackoutSight is removed");
            Assert.IsNull(typeof(Raid).GetMethod("SightAt"), "SightAt is removed");
        }

        // ---- the Structural mark is gone: id 2 is kept, never cast, and old hands migrate (one test per entry point)

        [Test]
        public void TheRetiredPower_KeepsId2_CostsNothing_AndCastsNothing()
        {
            Assert.AreEqual(2, (int)Power.Retired2); Assert.AreEqual(0f, Bandwidth.Cost(Power.Retired2, 1));
            var r = Quiet(); var m = r.Mechs[0]; r.Mechs[0].Bw.Value = 50;
            m.Loadout.Hand = new byte[] { 2, 4, 5 };            // forced past the checks: the sim migrates the hand before it casts
            r.Step(new[] { Idle(m, PilotInput.Netsight).WithSlot(1, m.X + 10, m.Y, m.Z) });
            foreach (var e in r.Events) if (e.Type == HlEv.PowerCast) Assert.AreNotEqual(2, e.B, "id 2 is never cast");
            // the hand {2,4,5} is invalid now (id 2 is retired, Supply is locked), so the sim falls back to the default hand and slot 1 may cast Blackout: that is not id 2
            Assert.IsNull(typeof(Chunk).GetField("Marked"), "chunks carry no mark");
        }

        [Test]
        public void Migrate_LoadoutMigrateHand_TurnsAHandWithId2IntoOneWithout()
        {
            CollectionAssert.AreEqual(new byte[] { 1, 4, 5 }, Loadout.MigrateHand(new byte[] { 1, 2, 5 }));
            Assert.IsFalse(Loadout.HandValid(new byte[] { 1, 2, 5 }));
        }

        [Test]
        public void Migrate_CampaignSaveMigrate_TurnsASavedHandWithId2IntoOneWithout()
        {
            var s = CampaignSave.NewCampaign(5); s.Hand = new byte[] { 1, 2, 5 }; s.Migrate();
            CollectionAssert.AreEqual(new byte[] { 1, 4, 0 }, s.Hand);
            Assert.IsNull(s.Validate(RulesProfile.Default));
        }

        [Test]
        public void Migrate_CampaignToLoadout_NeverHandsTheSimAnId2()
        {
            var s = CampaignSave.NewCampaign(5); s.Hand = new byte[] { 1, 2, 5 };
            var c = new Campaign(s);
            Assert.IsFalse(Array.IndexOf(c.ToLoadout().Hand, (byte)2) >= 0, "the loadout keeps its default hand");
            Assert.IsTrue(Loadout.HandValid(c.ToLoadout().Hand));
        }

        [Test]
        public void Migrate_CampaignCodeDecode_TurnsACodeCarryingId2IntoAValidHand()
        {
            var s = CampaignSave.NewCampaign(5);
            var bytes = DecodeBody(CampaignCode.Encode(s));
            int h = bytes.Length - 10;   // the hand (3 bytes) sits before the salvaged count (1 byte, zero) and the version 2 tail (4 levels, Supply flag, open slots)
            bytes[h] = 1; bytes[h + 1] = 2; bytes[h + 2] = 0;
            string code = Rebuild(bytes);
            Assert.IsNull(CampaignCode.Decode(code, RulesProfile.Default, out var back), "the code is accepted");
            CollectionAssert.AreEqual(new byte[] { 1, 4, 0 }, back.Hand);
        }

        // The code's body with the trailing 4-byte checksum removed (a new campaign has no salvaged parts, so the body ends: hand(3), count(1) = 0, then the version 2 tail of 6 bytes).
        static byte[] DecodeBody(string code)
        {
            var b64 = code.Substring(CampaignCode.Prefix.Length).Replace('-', '+').Replace('_', '/');
            b64 = b64.PadRight((b64.Length + 3) / 4 * 4, '=');
            var all = Convert.FromBase64String(b64);
            var body = new byte[all.Length - 4]; Array.Copy(all, body, body.Length);
            return body;
        }

        static string Rebuild(byte[] body)
        {
            uint h = 2166136261u; foreach (var x in body) { h ^= x; h *= 16777619u; }
            var all = new byte[body.Length + 4]; Array.Copy(body, all, body.Length);
            for (int i = 0; i < 4; i++) all[body.Length + i] = (byte)(h >> (8 * i));
            return CampaignCode.Prefix + Convert.ToBase64String(all).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        }
    }
}
