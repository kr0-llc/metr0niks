using System;
using System.Collections.Generic;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D142 (Proposed, built behind its defaults): the Riot Captain's kit, one rule per test. Numbers from HlElite (with the
    // exploit-hunter and game-feel plan reviews adopted). Elites drop in through SpawnAt (the wave path, so they carry the kit), are set
    // down on the street east of the mech and face it; a still mech is an idle pilot.
    public class HardlightEliteKitTests
    {
        // Re-recorded 2026-12-01 (Undercity S1, kr0 card 16:32Z): RaidGen.DeckY 14 to 16 (transit deck cap beams 13 m clear, hump 20 m, west ramp 44 m) moves every RaidGen grid with the transit deck from tick 0.
        const float Dt = FixedClock.Dt;

        static Raid Level(int level, Loadout l = null, RulesProfile rules = null) =>
            new Raid(HlTune.Seed, 1, false, HlTune.Seed, HlTune.MechSpeed, new[] { l ?? Loadout.Starter() }, level, null, rules);

        static PilotInput Idle(Mech m, float mx = 0, float mz = 0, byte b = 0)
        { Raid.Forward(m.Aim, out float fx, out float fz); return PilotInput.Make(mx, mz, m.X + fx * 40, m.Y + HlTune.EyeHeight, m.Z + fz * 40, b); }

        // An Elite standing `east` metres east of the mech, facing it, no ram (Cd), no spear (SpearCd), no gun (GunCd) unless asked, never a sprint or stomp (GDD-D146).
        static Enemy Elite(Raid r, float east, bool ram = false, bool spear = false, bool gun = false)
        {
            var m = r.Mechs[0];
            var e = r.SpawnAt(EnemyKind.Walker, true, m.X + east, m.Z);
            e.Dropping = false; e.Y = r.FloorAt(e.X, e.Z, e.R, m.Y + 2); e.Vy = 0; e.Head = -(float)Math.PI / 2;
            e.Cd = ram ? 0 : 999; e.K.SpearCd = spear ? 0 : 999; e.K.GunCd = gun ? 0 : 999;
            e.SprintCd = 999; e.StompCd = 999;   // GDD-D146's sprint and stomp off: these tests isolate the kit
            return e;
        }

        static Loadout Fit(params string[] ids)
        {
            var l = Loadout.Starter();
            foreach (var id in ids) l.Fitted[(int)Parts.Get(id).Slot] = id;
            return l;
        }

        // Steps `ticks`, calling see(tick, event) for every event.
        static void Run(Raid r, int ticks, Action<int, HlEvent> see, Func<int, PilotInput> input = null)
        {
            for (int t = 0; t < ticks; t++)
            {
                r.Step(new[] { input != null ? input(t) : Idle(r.Mechs[0]) });
                if (see != null) foreach (var e in r.Events) see(t, e);
                r.Events.Clear();
            }
        }

        // ---- the switch

        [Test]
        public void AnElite_CarriesTheKit_APlainWalkerDoesNot()
        {
            var r = Level(2); var m = r.Mechs[0];
            Assert.IsNotNull(r.SpawnAt(EnemyKind.Walker, true, m.X + 20, m.Z).K);
            Assert.IsNull(r.SpawnAt(EnemyKind.Walker, false, m.X + 30, m.Z).K);
            Assert.IsNull(r.SpawnAt(EnemyKind.Drone, false, m.X + 40, m.Z).K);
        }

        [Test]
        public void TheSwitchOff_GivesNoKit()
        {
            var r = Level(2, null, RulesProfile.Default.With(p => p.EliteKit = false));
            Assert.IsNull(r.SpawnAt(EnemyKind.Walker, true, r.Mechs[0].X + 20, r.Mechs[0].Z).K);
        }

        // ---- riot gun

        static (int bolts, int startTick, int ventTick, int nextStart) Burst(int level)
        {
            var r = Level(level); var e = Elite(r, 28f, gun: true);
            int bolts = 0, start = -1, vent = -1, next = -1;
            Run(r, 60 * 6, (t, ev) =>
            {
                if (ev.A != e.Id) return;
                if (ev.Type == HlEv.EliteGun && ev.B == 1) { if (start < 0) start = t; else if (next < 0) next = t; }
                if (ev.Type == HlEv.EliteGun && ev.B == 0 && vent < 0) vent = t;
                if (ev.Type == HlEv.EnemyShot && ev.B == 1 && vent < 0) bolts++;
            });
            return (bolts, start, vent, next);
        }

        [Test]
        public void TheGun_FiresSixBoltsIn1Point8Seconds_FromLevel2()
        {
            var b = Burst(2);
            Assert.AreEqual(HlElite.GunShots, b.bolts);
            Assert.That((b.ventTick - b.startTick) * Dt, Is.EqualTo(HlElite.GunBurst).Within(2 * Dt));
        }

        [Test]
        public void TheGun_FiresFourBolts_AtLevel1() => Assert.AreEqual(HlElite.GunShotsL1, Burst(1).bolts);

        [Test]
        public void TheGun_VentsFor2Point4Seconds_BeforeTheNextBurst()
        {
            var b = Burst(2);
            Assert.That(b.nextStart, Is.GreaterThan(0), "a second burst");
            Assert.That((b.nextStart - b.ventTick) * Dt, Is.GreaterThanOrEqualTo(HlElite.GunVent - 2 * Dt));
        }

        [Test]
        public void TheBolts_AreRedOrbs_ThatHitTheMech()
        {
            var r = Level(2); var e = Elite(r, 20f, gun: true); var m = r.Mechs[0];
            bool red = false; int hits = 0;
            Run(r, 60 * 3, (t, ev) => { if (ev.Type == HlEv.MechHit && ev.B == 0) hits++; if (ev.Type == HlEv.EnemyShot && ev.A == e.Id) foreach (var o in r.Orbs) if (o.From == e.Id) red |= o.Red; });
            Assert.IsTrue(red, "riot bolts are red orbs");
            Assert.That(hits, Is.GreaterThan(0), "a still mech is hit");
            Assert.That(HlElite.BoltDmg, Is.EqualTo(3f));
        }

        static int BoltsIn(Raid r, Enemy e, int ticks)
        {
            int n = 0;
            Run(r, ticks, (t, ev) => { if (ev.Type == HlEv.EnemyShot && ev.A == e.Id) n++; });
            return n;
        }

        [Test]
        public void TheGun_DoesNotFire_Under12Metres()
        {
            var r = Level(2); var e = Elite(r, 10f, gun: true);
            Assert.AreEqual(0, BoltsIn(r, e, 120));
        }

        [Test]
        public void TheGun_DoesNotFire_Over30Metres()
        {
            var r = Level(2); var e = Elite(r, 36f, gun: true);
            Assert.AreEqual(0, BoltsIn(r, e, 60));
        }

        [Test]
        public void TheGun_DoesNotFire_WithoutLineOfSight()
        {
            var r = Level(2); var m = r.Mechs[0]; var e = Elite(r, 20f, gun: true);
            int wx = (int)Math.Floor(m.X + 8f), fy = (int)Math.Floor(m.Y);
            r.District.Grid.FillBox(wx, fy, (int)m.Z - 12, wx + 2, fy + 20, (int)m.Z + 12, 1);   // a wall between them
            Assert.IsFalse(r.Los(e.X, e.Y + e.H * 0.6f, e.Z, m.X, m.Y + HlTune.ChestY, m.Z));
            Assert.AreEqual(0, BoltsIn(r, e, 60));
        }

        [Test]
        public void TheGun_DoesNotFire_WhileADecoyDrawsIt()
        {
            var r = Level(2); var m = r.Mechs[0]; var e = Elite(r, 20f, gun: true);
            r.Decoys.Add(new Decoy { X = e.X + 10, Y = e.Y, Z = e.Z + 10, T = 30, By = 0 });
            Assert.AreEqual(0, BoltsIn(r, e, 120));
        }

        [Test]
        public void TheGun_DoesNotFire_WhileItTellsOrCharges()
        {
            var r = Level(2); var e = Elite(r, 13f, ram: true, gun: true);
            int inRam = 0; bool told = false;
            Run(r, 120, (t, ev) =>
            {
                if (ev.Type == HlEv.WalkerTell && ev.A == e.Id) told = true;
                if (ev.Type == HlEv.EnemyShot && ev.A == e.Id && (e.State == EState.Tell || e.State == EState.Charge)) inRam++;
            });
            Assert.IsTrue(told); Assert.AreEqual(0, inRam);
        }

        // ---- shock spear

        [Test]
        public void TheSpear_Tells0Point6Seconds_LockingForTheLast0Point2()
        {
            var r = Level(2); var e = Elite(r, 20f, spear: true);
            int tell = -1, lockAt = -1, thr = -1;
            Run(r, 90, (t, ev) =>
            {
                if (ev.A != e.Id) return;
                if (ev.Type == HlEv.SpearTell && ev.B >= 0 && tell < 0) tell = t;
                if (ev.Type == HlEv.SpearTell && ev.B == -2) lockAt = t;
                if (ev.Type == HlEv.SpearThrow && thr < 0) thr = t;
            });
            Assert.That(tell, Is.GreaterThanOrEqualTo(0));
            Assert.That((thr - tell) * Dt, Is.EqualTo(HlElite.SpearTell).Within(1.5f * Dt));
            Assert.That((thr - lockAt) * Dt, Is.EqualTo(HlElite.SpearLock).Within(1.5f * Dt));
        }

        [Test]
        public void TheSpear_IsNotThrown_Under15OrOver30Metres()
        {
            foreach (float d in new[] { 12f, 34f })
            {
                var r = Level(2); var e = Elite(r, d, spear: true); int n = 0;
                Run(r, 30, (t, ev) => { if (ev.Type == HlEv.SpearTell && ev.A == e.Id) n++; });
                Assert.AreEqual(0, n, $"{d} m");
            }
        }

        [Test]
        public void TheSpear_HitsAStillMech_For14TimesItsDamage_AndShovesIt()
        {
            var r = Level(2); var m = r.Mechs[0]; var e = Elite(r, 20f, spear: true);
            float hit = -1, shove = 0, bar = 0;
            Run(r, 90, (t, ev) => { if (ev.Type == HlEv.MechHit && ev.B == 4) { hit = ev.V; shove = m.ShoveT; bar = e.K.GunBar; } });
            Assert.That(hit, Is.EqualTo(HlElite.SpearDmg * e.DmgMul).Within(1e-3f));
            Assert.That(shove, Is.GreaterThan(0), "the walker's shove");
            Assert.AreEqual(HlElite.GunBarAfterSpear, bar, 1e-4f, "the gun is barred after a spear hit");
        }

        [Test]
        public void ADash_AtTheLock_DodgesTheSpear()
        {
            var r = Level(2); var m = r.Mechs[0]; var e = Elite(r, 22f, spear: true);
            int lockT = -1; bool hit = false, thrown = false;
            for (int t = 0; t < 120; t++)
            {
                bool dash = lockT >= 0 && t == lockT + 1;
                r.Step(new[] { Idle(m, 0, dash ? 1 : 0, dash ? PilotInput.Dash : (byte)0) });
                foreach (var ev in r.Events)
                {
                    if (ev.Type == HlEv.SpearTell && ev.B == -2 && lockT < 0) lockT = t;
                    if (ev.Type == HlEv.SpearThrow) thrown = true;
                    if (ev.Type == HlEv.SpearHit && ev.B == 0) hit = true;
                }
                r.Events.Clear();
            }
            Assert.IsTrue(thrown); Assert.IsFalse(hit, "a dash at the lock is out of the spear's line");
        }

        [Test]
        public void TheSpear_LeadsAMovingMech_AtTheLock()
        {
            var r = Level(2); var m = r.Mechs[0]; var e = Elite(r, 22f, spear: true);
            float aimZ = float.NaN, mz = 0, vz = 0;
            Run(r, 60, (t, ev) => { if (ev.Type == HlEv.SpearTell && ev.B == -2) { aimZ = ev.Z2; mz = m.Z; vz = m.Vz; } }, t => Idle(m, 0, 1));
            Assert.That(vz, Is.GreaterThan(1f), "the mech walks");
            Assert.That(aimZ - mz, Is.GreaterThan(1f), "the aim leads it");
        }

        // A spear placed by hand, 3 m east of the mech, flying west at it (thrown by `from`).
        static void SpearAt(Raid r, Mech m, int from, float dmg = 14, float slam = 8) =>
            r.Spears.Add(new Spear { X = m.X + 3, Y = m.Y + HlTune.ChestY, Z = m.Z, Vx = -HlElite.SpearSpeed, Life = 1, Dmg = dmg, Slam = slam, From = from });

        [Test]
        public void ASpearShove_IntoAWall_Slams()
        {
            var r = Level(2); var m = r.Mechs[0];
            int wx = (int)Math.Floor(m.X - HlTune.MechRadius - 3f), fy = (int)Math.Floor(m.Y);
            r.District.Grid.FillBox(wx - 2, fy, (int)m.Z - 6, wx + 1, fy + 20, (int)m.Z + 6, 1);   // a wall 3 m behind it (west)
            SpearAt(r, m, 0);
            float slam = -1;
            Run(r, 40, (t, ev) => { if (ev.Type == HlEv.MechHit && ev.B == 5) slam = ev.V; });
            Assert.AreEqual(8f, slam, 1e-3f);
            Assert.That(m.SpearImmT, Is.GreaterThan(0), "then a spear-shove immunity (review)");
        }

        [Test]
        public void ASpearShove_InTheOpen_DoesNotSlam()
        {
            var r = Level(2); var m = r.Mechs[0];
            SpearAt(r, m, 0); r.Spears[0] = WithVx(r.Spears[0], HlElite.SpearSpeed, m.X - 3);   // flying east, shoving it east down the open street
            int slams = 0;
            Run(r, 40, (t, ev) => { if (ev.Type == HlEv.MechHit && ev.B == 5) slams++; });
            Assert.AreEqual(0, slams); Assert.AreEqual(0f, m.SlamDmg, "cleared when the shove ends");
        }

        static Spear WithVx(Spear s, float vx, float x) { s.Vx = vx; s.X = x; return s; }

        [Test]
        public void SiegeTreads_AreNotShovedByTheSpear()
        {
            var r = Level(2, Fit("treads")); var m = r.Mechs[0];
            SpearAt(r, m, 0);
            bool hit = false;
            Run(r, 6, (t, ev) => { if (ev.Type == HlEv.MechHit && ev.B == 4) hit = true; });
            Assert.IsTrue(hit); Assert.AreEqual(0f, m.ShoveT); Assert.AreEqual(0f, m.SlamDmg);
        }

        [Test]
        public void AJustSlammedMech_IsNotShovedByASpear()
        {
            var r = Level(2); var m = r.Mechs[0]; m.SpearImmT = 1.5f;
            SpearAt(r, m, 0);
            Run(r, 6, null);
            Assert.AreEqual(0f, m.ShoveT);
        }

        [Test]
        public void OnlyOneElite_TellsASpearAtATime()
        {
            var r = Level(2); var a = Elite(r, 20f, spear: true); var b = Elite(r, 22f, spear: true);
            b.Z += 3; b.Y = r.FloorAt(b.X, b.Z, b.R, b.Y + 2);
            int both = 0;
            for (int t = 0; t < 40; t++) { r.Step(new[] { Idle(r.Mechs[0]) }); r.Events.Clear(); if (a.State == EState.Spear && b.State == EState.Spear) both++; }
            Assert.AreEqual(0, both);
        }

        [Test]
        public void FirstThrows_StaggerByRank()
        {
            var r = Level(2); var m = r.Mechs[0];
            var a = r.SpawnAt(EnemyKind.Walker, true, m.X + 20, m.Z); var b = r.SpawnAt(EnemyKind.Walker, true, m.X + 40, m.Z);
            Assert.AreEqual(HlElite.SpearFirst, a.K.SpearCd, 1e-4f);
            Assert.AreEqual(HlElite.SpearFirst + HlElite.SpearRankDelay, b.K.SpearCd, 1e-4f);
        }

        // ---- riot lock

        static Enemy Lockable(out Raid r)
        {
            r = Level(2); var e = Elite(r, 25f);
            e.Hp = e.MaxHp; return e;
        }

        [Test]
        public void AHit_To80Percent_StartsTheLockTell_ThenTheLock()
        {
            var e = Lockable(out var r);
            r.hitEnemy(e, (float)Math.Ceiling(e.MaxHp * 0.21f), -1, HitKind.Impact, Grade.None);
            Assert.IsTrue(e.K.LockWant);
            Run(r, 1, null);
            Assert.AreEqual(EState.Lock, e.State);
            Run(r, (int)Math.Round(HlElite.LockTell / Dt) + 1, null);
            Assert.That(e.K.LockT, Is.GreaterThan(HlElite.LockTime - 3 * Dt));
        }

        [Test]
        public void AHit_Above80Percent_DoesNotLock()
        {
            var e = Lockable(out var r);
            r.hitEnemy(e, (float)Math.Floor(e.MaxHp * 0.15f), -1, HitKind.Impact, Grade.None);
            Assert.IsFalse(e.K.LockWant);
        }

        [Test]
        public void Locked_ItTakes0Point65()
        {
            var e = Lockable(out var r); e.K.LockT = 2f;
            Assert.AreEqual(Math.Round(100 * HlElite.LockTaken), r.hitEnemy(e, 100, -1, HitKind.Impact, Grade.None));
        }

        [Test]
        public void Locked_ItIsNeitherStaggeredNorKnocked()
        {
            var e = Lockable(out var r); e.K.LockT = 2f;
            r.hitEnemy(e, 10, -1, HitKind.Heavy, Grade.Perfect);
            Assert.AreEqual(0f, e.Stag);
            r.knockBot(e, 1, 0, 10, 0, -1);
            Assert.AreEqual(0f, e.KnockT);
        }

        [Test]
        public void APerfectHeavy_InTheTell_CancelsTheLock()
        {
            var e = Lockable(out var r); e.State = EState.Lock; e.T = HlElite.LockTell; e.K.LockWant = true;
            r.hitEnemy(e, 10, -1, HitKind.Heavy, Grade.Perfect);
            Assert.AreEqual(EState.Recover, e.State); Assert.IsFalse(e.K.LockWant);
            Assert.AreEqual(HlElite.LockCdCancelled, e.K.LockCd);
            Assert.That(e.Stag, Is.GreaterThan(0));
        }

        [Test]
        public void TheLockRunsOut_ThenWaits14Seconds()
        {
            var e = Lockable(out var r); e.K.LockT = Dt * 0.5f; e.Hp = e.MaxHp * 0.5f;
            Run(r, 1, null);
            Assert.AreEqual(0f, e.K.LockT); Assert.AreEqual(HlElite.LockCd, e.K.LockCd, 2 * Dt);
            r.hitEnemy(e, 1, -1, HitKind.Impact, Grade.None);
            Assert.IsFalse(e.K.LockWant, "cooling down");
        }

        [Test]
        public void ABlackout_EndsTheLock()
        {
            var e = Lockable(out var r); e.K.LockT = 2f;
            r.Blackouts.Add(new Blackout { Id = 99, X = e.X, Z = e.Z, T = HlTune.BlackoutTime, Hit = new List<int>() });
            bool ev3 = false;
            Run(r, 1, (t, ev) => { if (ev.Type == HlEv.RiotLock && ev.B == 3) ev3 = true; });
            Assert.IsTrue(ev3); Assert.AreEqual(0f, e.K.LockT); Assert.AreEqual(HlElite.LockCd, e.K.LockCd, 2 * Dt);
        }

        [Test]
        public void APerfectHeavy_InTheSpearTell_CancelsIt_AndTheNextThrowWaitsSpearEvery()
        {
            var r = Level(2); var e = Elite(r, 20f, spear: true);
            Run(r, 10, null);
            Assert.AreEqual(EState.Spear, e.State);
            r.hitEnemy(e, 10, -1, HitKind.Heavy, Grade.Perfect);
            Assert.AreNotEqual(EState.Spear, e.State); Assert.IsFalse(e.K.Locked);
            Assert.AreEqual(HlElite.SpearEvery, e.K.SpearCd, 1e-4f);
            int thr = 0, last = (int)((HlElite.SpearEvery - 0.5f) / Dt);
            Run(r, last, (t, ev) => { if (ev.A == e.Id && ev.Type == HlEv.SpearThrow) thr++; });
            Assert.AreEqual(0, thr, "no throw before SpearEvery");
        }

        [Test]
        public void ABlackout_InTheSpearTell_IsACancelledTell_NoThrowBeforeSpearEvery()
        {
            var r = Level(2); var e = Elite(r, 20f, spear: true);
            Run(r, 10, null);
            Assert.AreEqual(EState.Spear, e.State);
            r.Blackouts.Add(new Blackout { Id = 99, X = e.X, Z = e.Z, T = HlTune.BlackoutTime, Hit = new List<int>() });
            int thr = -1;
            Run(r, 1, null);
            Assert.That(e.Off, Is.GreaterThan(0)); Assert.IsFalse(e.K.Locked);
            Assert.AreEqual(HlElite.SpearEvery, e.K.SpearCd, 2 * Dt);
            Run(r, (int)((HlElite.SpearEvery - 0.5f) / Dt), (t, ev) => { if (ev.A == e.Id && ev.Type == HlEv.SpearThrow && thr < 0) thr = t; });
            Assert.AreEqual(-1, thr, "no throw before SpearEvery, though it reboots in range and in sight");
        }

        [Test]
        public void ASpearShove_IntoAWall_DuringASurge_SlamsOnce()
        {
            var r = Level(2); var m = r.Mechs[0]; var e = Surger(r, 10f);
            int wx = (int)Math.Floor(m.X - HlTune.MechRadius - 3f), fy = (int)Math.Floor(m.Y);
            r.District.Grid.FillBox(wx - 2, fy, (int)m.Z - 6, wx + 1, fy + 20, (int)m.Z + 6, 1);
            e.State = EState.Surge; e.T = 1f; e.K.SurgeUsed = true;
            SpearAt(r, m, 99);   // another Elite's spear shoves it west into the wall while the surge draws it east
            int slams = 0; float d = 0;
            Run(r, 12, (t, ev) => { if (ev.Type == HlEv.SpearSlam) { slams++; d = ev.V; } });
            Assert.AreEqual(1, slams); Assert.AreEqual(8f, d, 1e-3f);
        }

        // ---- spear spin

        static float Taken(EState s, float fromX, float fromZ, HitKind kind)
        {
            var r = Level(2); var m = r.Mechs[0]; var e = Elite(r, 25f);
            m.X = e.X + fromX; m.Z = e.Z + fromZ;
            e.State = s; e.T = 0.3f; e.Hp = e.MaxHp = 10000;
            return r.hitEnemy(e, 100, 0, kind, Grade.Good);
        }

        [Test]
        public void TheSpin_HalvesLightHits_FromTheFront()
        {
            float front = Taken(EState.Tell, -20, 0, HitKind.Light), plain = Taken(EState.Hunt, -20, 0, HitKind.Light);
            Assert.AreEqual(Math.Round(plain * HlElite.SpinTaken), front, 1f);
        }

        [Test]
        public void TheSpin_DoesNotStopFlankHits()
        {
            Assert.AreEqual(Taken(EState.Hunt, 0, 20, HitKind.Light), Taken(EState.Charge, 0, 20, HitKind.Light));
        }

        [Test]
        public void TheSpin_DoesNotStopHeavies()
        {
            Assert.AreEqual(Taken(EState.Hunt, -20, 0, HitKind.Heavy), Taken(EState.Tell, -20, 0, HitKind.Heavy));
        }

        // ---- Riot surge

        static Enemy Surger(Raid r, float east)
        {
            var e = Elite(r, east); e.Hp = e.MaxHp * 0.5f; return e;
        }

        [Test]
        public void TheSurge_PullsAStillMech_4Point8MetresIn1Point2Seconds()
        {
            var r = Level(2); var m = r.Mechs[0]; var e = Surger(r, 10f);
            float d0 = (float)Math.Sqrt((m.X - e.X) * (m.X - e.X) + (m.Z - e.Z) * (m.Z - e.Z)), d1 = -1;
            bool started = false;
            Run(r, 80, (t, ev) => { if (ev.Type == HlEv.SurgeStart) started = true; if (ev.Type == HlEv.SurgeSlam && d1 < 0) d1 = (float)Math.Sqrt((m.X - e.X) * (m.X - e.X) + (m.Z - e.Z) * (m.Z - e.Z)); });
            Assert.IsTrue(started);
            Assert.That(d0 - d1, Is.EqualTo(HlElite.SurgePull * HlElite.SurgeTime).Within(0.3f));
        }

        [Test]
        public void TheSurgeSlam_HitsForTheFalloff()
        {
            var r = Level(2); var m = r.Mechs[0]; var e = Surger(r, 10f);
            float v = -1, d = -1;
            Run(r, 80, (t, ev) => { if (ev.Type == HlEv.MechHit && ev.B == 6) { v = ev.V; d = (float)Math.Sqrt((m.X - e.X) * (m.X - e.X) + (m.Z - e.Z) * (m.Z - e.Z)); } });
            Assert.That(v, Is.GreaterThan(0));
            Assert.That(v, Is.EqualTo(Raid.SurgeDamage(d) * e.DmgMul).Within(0.5f));
        }

        [Test]
        public void TheSlamFalloff_Is26To8Over8Metres()
        {
            Assert.AreEqual(26f, Raid.SurgeDamage(0), 1e-4f);
            Assert.AreEqual(17f, Raid.SurgeDamage(4), 1e-4f);
            Assert.AreEqual(8f, Raid.SurgeDamage(8), 1e-4f);
            Assert.AreEqual(0f, Raid.SurgeDamage(8.1f));
        }

        [Test]
        public void TheSurge_ComesOncePerLife()
        {
            var r = Level(2); var e = Surger(r, 10f); int n = 0;
            Run(r, 60 * 5, (t, ev) => { if (ev.Type == HlEv.SurgeStart) n++; });
            Assert.AreEqual(1, n); Assert.IsTrue(e.K.SurgeUsed);
        }

        [Test]
        public void NoSurge_AtLevel1()
        {
            var r = Level(1); var e = Surger(r, 10f); int n = 0;
            Run(r, 60, (t, ev) => { if (ev.Type == HlEv.SurgeStart) n++; });
            Assert.AreEqual(0, n);
        }

        [Test]
        public void ADashingMech_IsNotPulled()
        {
            var r = Level(2); var m = r.Mechs[0]; var e = Surger(r, 10f);
            Run(r, 2, null);
            Assert.AreEqual(EState.Surge, e.State);
            m.DashT = 1f; m.Vx = m.Vz = 0; float x0 = m.X, z0 = m.Z;
            r.Step(new[] { Idle(m) }); r.Events.Clear();
            Assert.AreEqual(x0, m.X, 1e-4f); Assert.AreEqual(z0, m.Z, 1e-4f);
        }

        [Test]
        public void SiegeTreads_ArePulledAtHalfSpeed_AndTakeTheSlamWithNoShove()
        {
            var r = Level(2, Fit("treads")); var m = r.Mechs[0]; var e = Surger(r, 10f);
            float d0 = (float)Math.Sqrt((m.X - e.X) * (m.X - e.X)), d1 = -1; bool slam = false;
            Run(r, 80, (t, ev) => { if (ev.Type == HlEv.SurgeSlam && d1 < 0) d1 = Math.Abs(m.X - e.X); if (ev.Type == HlEv.MechHit && ev.B == 6) slam = true; });
            Assert.That(d0 - d1, Is.EqualTo(HlElite.SurgePull * HlElite.SurgeTreadsMul * HlElite.SurgeTime).Within(0.3f));
            Assert.IsTrue(slam); Assert.AreEqual(0f, m.ShoveT);
        }

        [Test]
        public void ABlackout_CancelsTheSurge_ThatReArmsAfter10Seconds()
        {
            var r = Level(2); var e = Surger(r, 10f);
            Run(r, 2, null);
            Assert.AreEqual(EState.Surge, e.State);
            r.Blackouts.Add(new Blackout { Id = 99, X = e.X, Z = e.Z, T = HlTune.BlackoutTime, Hit = new List<int>() });
            int slams = 0;
            Run(r, 2, (t, ev) => { if (ev.Type == HlEv.MechHit && ev.B == 6) slams++; });
            Assert.AreEqual(0, slams); Assert.AreNotEqual(EState.Surge, e.State);
            Assert.IsTrue(e.K.SurgeUsed);
            e.K.SurgeRe = Dt * 0.5f; e.Off = 0;
            bool again = false;
            Run(r, 1, (t, ev) => { if (ev.Type == HlEv.SurgeStart) again = true; });
            Assert.IsTrue(again, "re-armed: it surges again");
        }

        [Test]
        public void Surging_ItTakes0Point6_AndIsNotStaggered()
        {
            var r = Level(2); var e = Elite(r, 25f); e.State = EState.Surge; e.T = 1f; e.Hp = e.MaxHp = 10000;
            Assert.AreEqual(Math.Round(100 * HlElite.SurgeTaken), r.hitEnemy(e, 100, -1, HitKind.Impact, Grade.None));
            r.hitEnemy(e, 10, -1, HitKind.Heavy, Grade.Perfect);
            Assert.AreEqual(0f, e.Stag); Assert.AreEqual(EState.Surge, e.State);
        }

        // ---- determinism and the hash

        static ulong Play(Raid r, int ticks)
        {
            var pilots = new HlAutopilot[r.Mechs.Count];
            for (int i = 0; i < pilots.Length; i++) pilots[i] = new HlAutopilot(i);
            var inp = new PilotInput[pilots.Length];
            for (int t = 0; t < ticks; t++)
            {
                for (int i = 0; i < pilots.Length; i++) inp[i] = pilots[i].Next(r);
                r.Step(inp); r.Events.Clear();
            }
            return r.StateHash();
        }

        // The Elite golden as pinned before the kit (GDD-D138): with the switch off the raid hashes exactly as it did.
        // re-recorded 2026-11-20 (Editor, interactive, Mono), cause: GDD-D147 Juggernaut chase 6.0 m/s and shoulder bash, GDD-D149 walker pack (new hashed fields), kr0: no backwards compatibility; was 8839178670838997334
        const ulong PreKitElite = 15526408045820697794UL /* Re-recorded 2026-12-10 (sim tier, .NET 8; protocol 156), cause: kr0 2026-12-09 route roofs cleared (undercity.json clear prims over every roofstep deck); was 9709222182712804775 */ /* Re-recorded 2026-12-09 (sim tier, .NET 8; protocol 155), cause: kr0 round 2 of GDD-D284: the wide first roofs of Undercity roof routes 1 and 3 (undercity.json, the slum-roof relay at 199,12,398) and the firm, 2 m deep ledge vault; was 17550064841766264138 */ /* Re-recorded 2026-12-03 (sim tier, .NET 8; protocol 138), cause: GDD-D267 Netsight redesign (time-based Bandwidth from 50, no brace, vision and map drain, NetOut and Trace fields hashed); was 12679944460153361442 */ /* Re-recorded 2026-12-01 (sim tier, .NET 8; protocol 123), cause: GDD-D247 hazard trips and GDD-D248 drone orb falloff (Orb.Flown hashed); was 3212043501579031934 */ /* Re-recorded 2026-12-01 (sim tier, .NET 8; protocol 118), cause: GDD-D236 contracts removed, contract fields left the state hash; was 17563228478214845677 */ /* Re-recorded 2026-11-30 (sim tier, .NET 8; protocol 116), cause: the review fixes (FirstA1 back to 15 s); was 889798778536250536 */ /* Re-recorded 2026-11-30 (sim tier, .NET 8, not verified under Mono; protocol 116), cause: GDD-D228, D229 the Uplink raid without waves (no roster at the drop, the Uplink director's stream, the boss stage at the hack, UplinkStage hashed); was 12807556929922812852 */   /* Re-recorded 2026-11-30 (sim tier, .NET 8, not verified under Mono; protocol 115), cause: GDD-D226 the op 1 Uplink ease (alert 1: trickle gate, 1 relay drone, response caps, send-home, enemy damage x0.75); was 14944859730809850779. Before: Re-recorded 2026-11-29 (sim tier, .NET 8, not verified under Mono; protocol 110), cause: GDD-D209 S2, the Uplink raid without counted waves (the terminal lit at the drop with its trail, wave 1 as the drop's response, Crackdown's full table from the drop); was 4539103360544843949. Before: Re-recorded 2026-11-24 (sim tier, .NET 8, not verified under Mono: feedback/synthetic/qa/2026-11-24-golden-runtime-split.md; landed at protocol 100), cause: Undercity combined set: undercity.json gains three walled lanes (S6b: x 140, x 40, x 120) and the sniper leap fix (RaidSniper, 1cd96ce5); was 1617831936749193891. Before: Re-recorded 2026-11-23 (simtest .NET 8, on main c9be609d, protocol 95), cause: S6's map rework (protocol 95: terraced slum, stacked composites, skybridge lifted, Deeper drop moved), the boss drop fit rule 6a914c40 (protocol 90) and 9d13049e (protocol 87), and the Foundry relay rules ba5f9878/5920c5ca/4217c909 where an Undercity raid meets them (relays from wave 1, relay spots); was 13595803281675479029. Before: Re-recorded 2026-11-23 (simtest .NET 8, protocol 84), cause: S2 Undercity kit voxel re-bake plus the hand-authored 768 x 512 Undercity and its 3 relays (GDD-D196, D197); was 17192559505591381733. Before: GDD-D179 (2026-11-23): mobs land at 70-90% health below Crackdown tier 3, wave 5 one drone and one tick fewer; was 11523261964719599570 */;   // re-recorded 2026-11-22 (Editor, Mono), cause: GDD-D171 waves and mob spacing; was 11948689382906263769. Before: re-recorded 2026-11-21 (Editor, interactive, Mono), cause: GDD-D159 pile-bunker Perfect (whiff = Miss, PileStun 1.5 s, PileReach 1.8; protocol 29) on top of GDD-D153 weak points and GDD-D155 lulls; was 4447618700389170873. Earlier: re-pinned 2026-11-19 for the smarter mobs (GDD-D145..D147, protocol 19..21); was 1281454133453509143

        [Test]
        public void TheSwitchOff_HashesAsBeforeTheKit()
        {
            var r = new Raid(77, 1, true, HlTune.Seed, null, null, 1, null, RulesProfile.Default.With(p => p.EliteKit = false)); r.Wave = 1; r.Spawn(2);
            Assert.AreEqual(PreKitElite, Play(r, 1800));
        }

        [Test]
        public void TwoIdenticalRunsWithAnElite_HashEqual()
        {
            ulong Run1() { var r = new Raid(77, 1, true, HlTune.Seed, null, null, 2); r.Wave = 1; r.Spawn(2); return Play(r, 1200); }
            Assert.AreEqual(Run1(), Run1());
        }
    }

}
