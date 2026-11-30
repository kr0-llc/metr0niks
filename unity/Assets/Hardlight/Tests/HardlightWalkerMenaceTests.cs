using System;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D146 (Proposed, built under ship-first 2026-11-19): the police walker sprints and stomps (RaidWalker). One rule per test; every new
    // move has its tell first, and a sidestep, a dash or a jump beats it.
    public class HardlightWalkerMenaceTests
    {
        const float Dt = FixedClock.Dt;
        static int Ticks(float s) => (int)Math.Round(s * FixedClock.Hz);

        // The old seed-4 crossing (84, 276) is a building now (GDD-D196, authored Undercity). Re-pinned 2026-11-23 to (150, 308): the open E-W street at z 308
        // runs clear from x 80 to 170, so a walker west of the mech (up to 60 m) sees it down the street. The rules under test are unchanged.
        const float CrossX = 150, CrossZ = 308;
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

        // A landed walker `dx` m along x from the mech (negative: west), facing `head` (radians; 0 = +z, pi/2 = +x), its ram cooling down.
        static Enemy Walker(Raid r, float dx, float head, float dz = 0)
        {
            var m = r.Mechs[0];
            var w = r.SpawnAt(EnemyKind.Walker, false, m.X + dx, m.Z + dz);
            w.Dropping = false; w.Vy = 0; w.Y = r.FloorAt(w.X, w.Z, w.R, m.Y + 2); w.Head = head; w.Cd = 0; w.Hp = w.MaxHp = 9999;
            return w;
        }

        static float Speed(Enemy w, float x0, float z0) => (float)Math.Sqrt((w.X - x0) * (w.X - x0) + (w.Z - z0) * (w.Z - z0)) / Dt;

        // ---- the numbers

        [Test]
        public void TheWalk_IsStill1Point3x_AndTheSprintIsUnderAMechsSpeed()
        {
            Assert.AreEqual(1.3f * HlTune.SpeedK, HlTune.WalkerSpeed, 1e-5f);
            Assert.AreEqual(3.2f * HlTune.SpeedK, HlTune.SprintSpeed, 1e-5f);
            Assert.Less(HlTune.SprintSpeed, HlTune.MechSpeed);
            Assert.AreEqual(0.7f, HlTune.SprintTell); Assert.AreEqual(0.6f, HlTune.StompTell);
            Assert.AreEqual(7f, HlTune.SprintCd); Assert.AreEqual(4.5f, HlTune.SprintCdElite); Assert.AreEqual(5f, HlTune.StompCd);
            Assert.AreEqual(7.5f, HlTune.StompR); Assert.AreEqual(14f, HlTune.StompDmg);
            Assert.AreEqual(40f, HlTune.SprintHi); Assert.AreEqual(4.6f, HlTune.SprintTime);   // reviewer F5: every sprint from SprintHi can land (4.5 s fell 4 cm short)
            Assert.That(HlTune.SprintSpeed * HlTune.SprintTime + HlTune.WalkerEngage, Is.GreaterThan(HlTune.SprintHi));
        }

        // ---- sprint

        [Test]
        public void ASprint_TellsFor0Point7s_BeforeAnySpeedAboveTheWalk()
        {
            var r = Level(god: true); var m = r.Mechs[0]; var w = Walker(r, -40, (float)Math.PI / 2);
            int tell = -1, fast = -1;
            for (int t = 0; t < Ticks(5f) && fast < 0; t++)
            {
                float x0 = w.X, z0 = w.Z;
                NoCamp(m); r.Step(new[] { Idle(m) });
                foreach (var e in r.Events) if (e.Type == HlEv.WalkerSprintTell && e.A == w.Id && tell < 0) { tell = r.Tick; Assert.AreEqual(HlTune.SprintTell, e.V, 1e-5f); }
                r.Events.Clear();
                if (Speed(w, x0, z0) > HlTune.WalkerSpeed + 0.1f) fast = r.Tick;
            }
            Assert.That(tell, Is.GreaterThan(0), "it told");
            Assert.That(fast, Is.GreaterThan(0), "it ran");
            Assert.That((fast - tell) * Dt, Is.GreaterThanOrEqualTo(HlTune.SprintTell - Dt), "nothing faster than the walk before the tell is over");
        }

        [Test]
        public void ASprint_FromSprintHi_EndsInTheOrdinaryRamTell()   // reviewer F5: 4.6 s at 5.8 m/s from 40 m brings it inside WalkerEngage
        {
            var r = Level(god: true); var m = r.Mechs[0]; var w = Walker(r, -HlTune.SprintHi, (float)Math.PI / 2);
            bool sprinted = false; int rampTell = -1;
            for (int t = 0; t < Ticks(8f) && rampTell < 0; t++)
            {
                NoCamp(m); r.Step(new[] { Idle(m) });
                foreach (var e in r.Events)
                {
                    if (e.Type == HlEv.WalkerSprint && e.A == w.Id) sprinted = true;
                    if (e.Type == HlEv.WalkerTell && e.A == w.Id && sprinted) rampTell = r.Tick;
                }
                r.Events.Clear();
            }
            Assert.IsTrue(sprinted);
            Assert.That(rampTell, Is.GreaterThan(0), "the run ends in its ram tell");
            Assert.AreEqual(EState.Tell, w.State); Assert.AreEqual(HlTune.WalkerTell, w.T, Dt * 1.5f);
            Assert.That(w.SprintCd, Is.GreaterThan(HlTune.SprintCd - 0.1f));
        }

        [Test]
        public void ASprint_DoesNoContactDamage()
        {
            var r = Level(); var m = r.Mechs[0]; var w = Walker(r, -40, (float)Math.PI / 2);
            float armor = m.Armor;
            for (int t = 0; t < Ticks(6f); t++) { NoCamp(m); r.Step(new[] { Idle(m) }); r.Events.Clear(); if (w.State == EState.Tell) break; }
            Assert.AreEqual(armor, m.Armor, "the run itself never hurts");
        }

        [Test]
        public void ADashAcrossTheStreet_AtTheSprintsStart_DodgesIt()
        {
            var r = Level(); var m = r.Mechs[0]; var w = Walker(r, -40, (float)Math.PI / 2);
            float armor = m.Armor; int dashAt = -1;
            for (int t = 0; t < Ticks(8f); t++)
            {
                NoCamp(m);
                byte b = 0;
                if (dashAt < 0 && Raid.Sprinting(w)) { dashAt = t; b = PilotInput.Dash; }
                float mz = dashAt >= 0 && t - dashAt < Ticks(2.4f) ? 1 : dashAt >= 0 ? -1 : 0;   // across the cross street into the north street, then back
                r.Step(new[] { Idle(m, 0, mz, b) }); r.Events.Clear();
            }
            Assert.That(dashAt, Is.GreaterThan(0), "it sprinted");
            Assert.AreEqual(armor, m.Armor, "the run overshot, the ram after it missed");
        }

        [Test]
        public void ACampingMech_IsSprintedAt_From60m()
        {
            var r = Level(god: true); var m = r.Mechs[0];
            var w = Walker(r, -60, (float)Math.PI / 2);
            bool before = false, after = false;
            for (int t = 0; t < Ticks(1.5f); t++) { NoCamp(m); r.Step(new[] { Idle(m) }); foreach (var e in r.Events) if (e.Type == HlEv.WalkerSprintTell) before = true; r.Events.Clear(); }
            w.X = m.X - 60; w.Z = m.Z; w.Vx = w.Vz = 0;   // hold it at 60 m (past SprintHi)
            for (int t = 0; t < Ticks(HlTune.CampAfter + 1f) && !after; t++)
            {
                if (w.State == EState.Hunt) { w.X = m.X - 60; w.Z = m.Z; }
                r.Step(new[] { Idle(m) }); foreach (var e in r.Events) if (e.Type == HlEv.WalkerSprintTell) after = true; r.Events.Clear();
            }
            Assert.IsFalse(before, "60 m is past SprintHi");
            Assert.IsTrue(m.Camping); Assert.IsTrue(after, "a camper is sprinted at from any range in sight");
        }

        // QA-2 (GF-7, a bug fix 2026-11-21): a camping mech just past WalkerEngage drew a sprint tell that went straight into the ram tell (two tells
        // for one ram). Now a camper is sprinted at only past WalkerEngage + Raid.CampSprintGap (13.75 + 3 = 16.75 m).
        static bool CampSprintTell(float dist)
        {
            var r = Level(god: true); var m = r.Mechs[0];
            var w = Walker(r, -dist, (float)Math.PI / 2); w.Cd = 999;   // its ram cooling: only the sprint could start
            bool tell = false;
            for (int t = 0; t < Ticks(HlTune.CampAfter + 1.5f) && !tell; t++)
            {
                if (w.State == EState.Hunt) { w.X = m.X - dist; w.Z = m.Z; w.Vx = w.Vz = 0; }
                r.Step(new[] { Idle(m) }); foreach (var e in r.Events) if (e.Type == HlEv.WalkerSprintTell) tell = true; r.Events.Clear();
            }
            Assert.IsTrue(m.Camping, "the mech camps");
            return tell;
        }

        [Test] public void TheCampSprintGap_Is3m() => Assert.AreEqual(3f, Raid.CampSprintGap);

        [Test]
        public void ACampingMech_At14_7m_GetsNoSprintTell_At17_5mDoes()
        {
            Assert.IsFalse(CampSprintTell(14.7f), "14.7 m: inside WalkerEngage + CampSprintGap, the ram tell is the one tell");
            Assert.IsTrue(CampSprintTell(17.5f), "17.5 m: a camper is sprinted at");
        }

        // ---- stomp

        // A walker 5 m east of the mech, facing north (the mech on its left, outside its front 90 degrees). Returns the stamp's tick and the damage taken.
        static float Stomp(float dx, float head, Func<Mech, int, PilotInput> pilot, out int tellAt, out int stampAt, bool hold = false)
        {
            var r = Level(); var m = r.Mechs[0]; var w = Walker(r, dx, head); w.Cd = 999;   // its ram cooling down: only the stomp
            float armor = m.Armor; tellAt = stampAt = -1;
            for (int t = 0; t < Ticks(2.5f); t++)
            {
                NoCamp(m);
                if (hold) { w.X = m.X + dx; w.Z = m.Z; w.Head = head; w.Vx = w.Vz = 0; }   // held where it stands
                r.Step(new[] { pilot(m, t) });
                foreach (var e in r.Events)
                {
                    if (e.Type == HlEv.WalkerStompTell && e.A == w.Id && tellAt < 0) tellAt = r.Tick;
                    if (e.Type == HlEv.Shockwave && e.A == w.Id && e.B == 2 && stampAt < 0) stampAt = r.Tick;
                }
                r.Events.Clear();
                if (w.State == EState.Hunt && stampAt > 0) { w.Cd = 999; w.X = m.X + dx; w.Vx = 0; }
            }
            return armor - m.Armor;
        }

        static PilotInput Still(Mech m, int t) => Idle(m);

        [Test]
        public void AStomp_TellsThenStamps0Point6sLater_For14xDmgMul_At5mBeside()
        {
            float took = Stomp(5f, 0f, Still, out int tell, out int stamp);
            Assert.That(tell, Is.GreaterThan(0)); Assert.That(stamp, Is.GreaterThan(0));
            Assert.AreEqual(Ticks(HlTune.StompTell), stamp - tell, 1);
            Assert.AreEqual(Math.Round(HlTune.StompDmg * LevelScale.Dmg(RulesProfile.Default, 1) * HlTune.Alert1UplinkDamage), took, 0.01f);   // GDD-D226 (4): an alert-1 Uplink's enemies hit for x0.75
        }

        [Test]
        public void AStomp_MissesAJumpingMech() =>
            Assert.AreEqual(0f, Stomp(5f, 0f, (m, t) => Idle(m, 0, 0, t >= Ticks(HlTune.StompTell) - 12 && t < Ticks(HlTune.StompTell) - 10 ? PilotInput.Jet : (byte)0), out _, out _));

        [Test]
        public void AStomp_MissesADashingMech() =>
            Assert.AreEqual(0f, Stomp(5f, 0f, (m, t) => Idle(m, 0, -1, t >= Ticks(HlTune.StompTell) - 2 && t < Ticks(HlTune.StompTell) ? PilotInput.Dash : (byte)0), out _, out _), 0f, "a dash through the wave clears it");

        [Test]
        public void AStomp_NeverStartsAt9m()
        {
            Stomp(9f, 0f, Still, out int tell, out _, hold: true);
            Assert.AreEqual(-1, tell, "out of reach");
        }

        [Test]
        public void AStomp_NeverStartsAtAMechInFront()
        {
            Stomp(5f, -(float)Math.PI / 2, Still, out int tell, out _);   // facing west, at the mech: the ram's job
            Assert.AreEqual(-1, tell);
        }

        // Reviewer F5: beside it with its ram ready, the walker rams (its tell aims at the mech); the stomp waits for the ram's cooldown.
        [Test]
        public void AMechBeside_WithTheRamReady_GetsTheRamTell_NotTheStomp()
        {
            var r = Level(); var m = r.Mechs[0]; var w = Walker(r, 5f, 0f); w.Cd = 0;
            HlEv first = HlEv.Camping; bool got = false;
            for (int t = 0; t < Ticks(1f) && !got; t++)
            {
                NoCamp(m); r.Step(new[] { Idle(m) });
                foreach (var e in r.Events) if (!got && e.A == w.Id && (e.Type == HlEv.WalkerTell || e.Type == HlEv.WalkerStompTell)) { first = e.Type; got = true; }
                r.Events.Clear();
            }
            Assert.IsTrue(got); Assert.AreEqual(HlEv.WalkerTell, first);
        }

        // Reviewer F6: each cooldown runs from its tell, so a tell a Decoy (or a stagger or a Blackout) cuts short still waits it out.
        [Test]
        public void ACancelledSprintTell_KeepsTheSprintCooldown()
        {
            var r = Level(god: true); var m = r.Mechs[0]; var w = Walker(r, -30, (float)Math.PI / 2);
            for (int t = 0; t < Ticks(2f) && !Raid.SprintTelling(w); t++) { NoCamp(m); r.Step(new[] { Idle(m) }); r.Events.Clear(); }
            Assert.IsTrue(Raid.SprintTelling(w), "it paws the ground");
            r.Decoys.Add(new Decoy { X = m.X + 20, Y = m.Y, Z = m.Z, T = 30, By = 0 });
            NoCamp(m); r.Step(new[] { Idle(m) }); r.Events.Clear();
            Assert.AreNotEqual(EState.Sprint, w.State, "the Decoy broke it off");
            Assert.That(w.SprintCd, Is.GreaterThan(HlTune.SprintCd - 1f));
        }

        [Test]
        public void ACancelledStompTell_KeepsTheStompCooldown()
        {
            var r = Level(); var m = r.Mechs[0]; var w = Walker(r, 5f, 0f); w.Cd = 999;
            for (int t = 0; t < Ticks(1f) && w.State != EState.Stomp; t++) { NoCamp(m); r.Step(new[] { Idle(m) }); r.Events.Clear(); }
            Assert.AreEqual(EState.Stomp, w.State, "it rears up");
            r.Decoys.Add(new Decoy { X = m.X - 20, Y = m.Y, Z = m.Z, T = 30, By = 0 });
            NoCamp(m); r.Step(new[] { Idle(m) }); r.Events.Clear();
            Assert.AreNotEqual(EState.Stomp, w.State, "the Decoy broke it off");
            Assert.That(w.StompCd, Is.GreaterThan(HlTune.StompCd - 1f));
        }

        // ---- a Decoy beats both

        [Test]
        public void ADecoy_BeatsTheSprintAndTheStomp()
        {
            var r = Level(god: true); var m = r.Mechs[0];
            var far = Walker(r, -40, (float)Math.PI / 2); var near = Walker(r, 5, 0f); near.Cd = 999;
            r.Decoys.Add(new Decoy { X = m.X - 20, Y = m.Y, Z = m.Z, T = 30, By = 0 });
            for (int t = 0; t < Ticks(5f); t++)
            {
                NoCamp(m); r.Step(new[] { Idle(m) });
                foreach (var e in r.Events) Assert.IsFalse(e.Type == HlEv.WalkerSprintTell || e.Type == HlEv.WalkerStompTell, e.Type.ToString());
                r.Events.Clear();
            }
        }
    }
}
