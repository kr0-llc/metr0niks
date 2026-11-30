using System;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D147 (Proposed, built under ship-first 2026-11-19): the Juggernaut reaches every pilot (the rubble hurl, the drone call) and gives
    // shorter openings; the exploit-hunter's EX-2 and EX-3 (a called unit pays nothing). One rule per test.
    public class HardlightJuggernautThreatTests
    {
        const float Dt = FixedClock.Dt;
        static int Ticks(float s) => (int)Math.Round(s * FixedClock.Hz);

        // Re-pinned 2026-11-23 (GDD-D196, authored Undercity): the old seed-4 crossing (84, 276) is a building now; (150, 308) is on the open E-W street at
        // z 308 (clear x 80 to 170). The cross street open to the west: the boss lands `dx` m west of the mech and sees it down the street.
        static Raid Level(int level = 1, bool god = false, int players = 1)
        {
            var lo = new Loadout[players]; for (int i = 0; i < players; i++) lo[i] = Loadout.Starter();
            var r = new Raid(HlTune.Seed, players, false, HlTune.Seed, HlTune.MechSpeed, lo, level);
            r.Dev.God = god;
            var m = r.Mechs[0];
            m.X = 150; m.Z = 308; m.Y = r.FloorAt(m.X, m.Z, HlTune.MechRadius, 40);
            for (int k = 0; k < m.HistX.Length; k++) { m.HistX[k] = m.X; m.HistZ[k] = m.Z; }
            m.AimX = m.X - 40; m.AimY = m.Y + HlTune.EyeHeight; m.AimZ = m.Z; m.Aim = -(float)Math.PI / 2;
            return r;
        }

        static PilotInput Idle(Mech m, float mx = 0, float mz = 0, byte b = 0) => PilotInput.Make(mx, mz, m.X - 40, m.Y + HlTune.EyeHeight, m.Z, b);
        static void NoCamp(Mech m) { m.CampN = 0; m.CampT = 0; }

        // A Juggernaut dropped `dx` m along x from the mech and landed (landRoster: Dread, the first timers). Returns it.
        static Enemy Boss(Raid r, float dx)
        {
            var m = r.Mechs[0];
            var b = r.SpawnAt(EnemyKind.Boss, false, m.X + dx, m.Z);
            for (int t = 0; t < 600 && b.Dropping; t++) { NoCamp(m); r.Step(new[] { Idle(m) }); }
            r.Events.Clear();
            Assert.IsFalse(b.Dropping); Assert.IsTrue(b.Dread);
            return b;
        }

        static void Hold(Enemy b, float x, float z) { if (b.State == EState.Hunt || b.State == EState.Recover) { b.X = x; b.Z = z; b.Vx = b.Vz = 0; } }

        // ---- the numbers

        [Test]
        public void TheWindows_AreShorter()
        {
            Assert.AreEqual(3.0f, HlRoster.BossWeakTime); Assert.AreEqual(1.8f, HlRoster.SmashCore);
            Assert.AreEqual(1.5f, HlRoster.CoreTime); Assert.AreEqual(0.7f, HlRoster.BossRecover);
        }

        [Test]
        public void TheHurlAndCallNumbers()
        {
            Assert.AreEqual(30f, HlRoster.HurlLo); Assert.AreEqual(70f, HlRoster.HurlHi); Assert.AreEqual(12f, HlRoster.HurlCampLo);
            Assert.GreaterOrEqual(HlRoster.HurlTell, 1.2f); Assert.AreEqual(5f, HlRoster.HurlFirst); Assert.AreEqual(7f, HlRoster.HurlEvery); Assert.AreEqual(5f, HlRoster.HurlEveryRage);
            Assert.AreEqual(1.0f, HlRoster.CallTell); Assert.AreEqual(8f, HlRoster.CallFirst); Assert.AreEqual(16f, HlRoster.CallEvery); Assert.AreEqual(11f, HlRoster.CallEveryRage);
            Assert.AreEqual(4, HlRoster.CallMax); Assert.AreEqual(2, HlRoster.CallSize); Assert.AreEqual(2, HlRoster.ChainPhase); Assert.AreEqual(0f, HlRoster.HurlLead);
        }

        // ---- the rubble hurl

        // A still mech 50 m down the street; the boss held where it landed. Ticks from landing to the tell, to the lock, and the damage taken.
        static float Hurl(Func<Mech, int, int, PilotInput> pilot, out int tellAt, out int lockAt, out int impactAt, out float tellV)
        {
            var r = Level(); var m = r.Mechs[0]; var b = Boss(r, -50);
            float bx = b.X, bz = b.Z, armor = m.Armor; tellAt = lockAt = impactAt = -1; tellV = 0; int t0 = r.Tick;
            for (int t = 0; t < Ticks(HlRoster.HurlFirst + 4f) && impactAt < 0; t++)
            {
                NoCamp(m); Hold(b, bx, bz); b.LeapCd = b.SmashCd = b.BlockCd = b.CallCd = 99; b.Cd = 99;   // only the hurl
                r.Step(new[] { pilot(m, r.Tick - t0, lockAt < 0 ? -1 : r.Tick - lockAt) });
                foreach (var e in r.Events)
                {
                    if (e.Type == HlEv.BossHurlTell && e.B >= 0 && tellAt < 0) { tellAt = r.Tick - t0; tellV = e.V; }
                    if (e.Type == HlEv.BossHurlTell && e.B == -2) lockAt = r.Tick;
                    if (e.Type == HlEv.LobImpact && e.B == 1) impactAt = r.Tick - t0;
                }
                r.Events.Clear();
            }
            foreach (var e in r.Enemies) Assert.AreNotEqual(EnemyKind.Drone, e.Kind, "no drone needed");
            return armor - m.Armor;
        }

        [Test]
        public void AStillMechAt50m_GetsAHurlRing_ByHurlFirstPlus1Point5s_AndTheHit()
        {
            float took = Hurl((m, t, sinceLock) => Idle(m), out int tell, out int lk, out int impact, out float v);
            Assert.That(tell, Is.InRange(1, Ticks(HlRoster.HurlFirst + 1.5f)), "the ring comes");
            Assert.That(impact, Is.GreaterThan(tell));
            Assert.AreEqual((float)Math.Round(HlRoster.LobDmgNear * LevelScale.Dmg(RulesProfile.Default, 1) * HlTune.Alert1UplinkDamage), took, 0.01f, "the slab lands on it");   // GDD-D226 (4): an alert-1 Uplink's enemies hit for x0.75
        }

        [Test]
        public void TheHurlTells_AtLeast1Point2s()
        {
            Hurl((m, t, sinceLock) => Idle(m), out int tell, out _, out int impact, out float v);
            Assert.GreaterOrEqual(v, 1.2f);
            Assert.That((impact - tell) * Dt, Is.GreaterThanOrEqualTo(HlRoster.HurlTell + HlRoster.LobFlightMin - Dt));
        }

        [Test]
        public void LeavingTheRing_AfterTheLock_TakesNothing()
        {
            float took = Hurl((m, t, sinceLock) => sinceLock < 0 ? Idle(m) : Idle(m, 0, 1, sinceLock < 2 ? PilotInput.Dash : (byte)0), out _, out int lk, out int impact, out _);
            Assert.That(impact, Is.GreaterThan(0));
            Assert.AreEqual(0f, took, "a dash and a walk out of the locked ring");
        }

        // ---- the drone call (and EX-2, EX-3)

        [Test]
        public void TheCall_RoarsThenLandsTwoDrones_CapsAt4_AndTheyPayNothing()
        {
            var r = Level(god: true); var m = r.Mechs[0]; var b = Boss(r, -50);
            float bx = b.X, bz = b.Z; int roars = 0, calls = 0, most = 0;
            for (int t = 0; t < Ticks(60f); t++)
            {
                NoCamp(m); Hold(b, bx, bz); b.HurlCd = b.LeapCd = b.SmashCd = 99;
                r.Step(new[] { Idle(m) });
                foreach (var e in r.Events)
                {
                    if (e.Type == HlEv.BossTell && e.B == 6) { roars++; Assert.AreEqual(HlRoster.CallTell, e.V, 1e-5f); }
                    if (e.Type == HlEv.BossCall && e.X2 == 1) calls++;
                }
                r.Events.Clear();
                int n = 0; foreach (var d in r.Enemies) if (d.Alive && d.Kind == EnemyKind.Drone && d.Owner == b.Id) { n++; Assert.IsTrue(d.Called); }
                most = Math.Max(most, n);
            }
            Assert.That(roars, Is.GreaterThanOrEqualTo(2)); Assert.That(calls, Is.GreaterThanOrEqualTo(2));
            Assert.AreEqual(HlRoster.CallMax, most, "four at most");
        }

        static Enemy CalledDrone(Raid r, Mech m, float ahead)
        {
            var d = r.SpawnAt(EnemyKind.Drone, false, m.X - ahead, m.Z); d.Dropping = false; d.Vy = 0; d.Y = m.Y + HlTune.DroneHover - 1f; d.Owner = 999; d.Called = true; d.Cd = 99;
            return d;
        }

        [Test]
        public void ACalledDroneKill_PaysNoScrap_NoBandwidth_NoKillStats()   // EX-2
        {
            var r = Level(god: true); var m = r.Mechs[0];
            var d = CalledDrone(r, m, 20);
            float bw = m.Bw.Value; int kills = m.Kills, scraps = r.Scraps.Count;
            r.hitEnemy(d, 9999, 0, HitKind.Light, Grade.None);
            Assert.IsFalse(d.Alive);
            Assert.AreEqual(scraps, r.Scraps.Count, "no cubes"); Assert.AreEqual(bw, m.Bw.Value, "no Bandwidth"); Assert.AreEqual(kills, m.Kills, "no kill stats");
        }

        [Test]
        public void ACalledTick_PaysNothingEither()   // EX-2: the enraged swarm
        {
            var r = Level(god: true); var m = r.Mechs[0];
            var t = r.SpawnAt(EnemyKind.Tick, false, m.X - 20, m.Z); t.Dropping = false; t.Owner = 999; t.Called = true;
            float bw = m.Bw.Value; int scraps = r.Scraps.Count;
            r.hitEnemy(t, 9999, 0, HitKind.Light, Grade.None);
            Assert.AreEqual(scraps, r.Scraps.Count); Assert.AreEqual(bw, m.Bw.Value);
        }

        [Test]
        public void APerfectHeavy_OnACalledDrone_PaysNoPerfectBandwidth()   // EX-3
        {
            float Gain(bool called)
            {
                var r = Level(god: true); var m = r.Mechs[0];
                var d = CalledDrone(r, m, 3f); d.Called = called; d.Owner = called ? 999 : 0; d.Hp = d.MaxHp = 9999;
                float bw = m.Bw.Value;
                r.firePile(m, Grade.Perfect);
                Assert.Less(d.Hp, 9999f, "the pile connected");
                return m.Bw.Value - bw;
            }
            Assert.AreEqual(HlTune.BwPerfect, Gain(false), 1e-4f, "a wave drone pays the Perfect");
            Assert.AreEqual(0f, Gain(true), 1e-4f, "a called one does not");
        }

        [Test]
        public void NoTandem_OnACalledUnit()   // EX-3
        {
            var r = Level(god: true, players: 2); var m = r.Mechs[0];
            var d = CalledDrone(r, m, 10f); d.Hp = d.MaxHp = 9999;
            r.Events.Clear();
            r.hitEnemy(d, 10, 0, HitKind.Heavy, Grade.Perfect);
            r.hitEnemy(d, 10, 1, HitKind.Heavy, Grade.Perfect);
            foreach (var e in r.Events) Assert.AreNotEqual(HlEv.Tandem, e.Type);
            Assert.AreEqual(-1, d.PerfBy, "never anchored");
        }

        [Test]
        public void CalledDrones_FallWithTheBoss()
        {
            var r = Level(god: true); var m = r.Mechs[0]; var b = Boss(r, -50);
            var d = CalledDrone(r, m, 20); d.Owner = b.Id;
            r.hitEnemy(b, 1e6f, 0, HitKind.Collapse, Grade.None);
            Assert.IsFalse(b.Alive); Assert.IsFalse(d.Alive, "it falls with its caller");
        }

        // ---- the chain and the camping waits

        // A landed boss ends a charge (pointed away) with the mech 15 m off; returns its state right after.
        static EState AfterCharge(int phase)
        {
            var r = Level(god: true); var m = r.Mechs[0]; var b = Boss(r, -15);
            b.Phase = phase; b.Hp = b.MaxHp * (phase == 1 ? 0.9f : 0.6f);
            b.State = EState.Charge; b.T = Dt * 0.5f; b.Cx = -1; b.Cz = 0; b.HitDone = false; b.Retry = 0;
            NoCamp(m); r.Step(new[] { Idle(m) });
            return b.State;
        }

        [Test]
        public void TheChargeChainsIntoTheSmash_FromPhase2() { Assert.AreEqual(EState.Smash, AfterCharge(2)); Assert.AreEqual(EState.Recover, AfterCharge(1)); }

        // One second of the boss's hurl, leap and smash waits, held 50 m west of mech 0 (in the hurl's reach, nothing ready).
        static void Spent(Raid r, Enemy b, Func<int, PilotInput[]> frame, bool keepCamp, out float hurl, out float leap, out float smash)
        {
            var m = r.Mechs[0];
            b.HurlCd = b.LeapCd = b.SmashCd = 50;
            for (int t = 0; t < 60; t++) { if (!keepCamp) NoCamp(m); b.X = m.X - 50; b.Z = m.Z; b.Vx = b.Vz = 0; b.State = EState.Hunt; r.Step(frame(t)); r.Events.Clear(); }
            hurl = 50 - b.HurlCd; leap = 50 - b.LeapCd; smash = 50 - b.SmashCd;
        }

        [Test]
        public void ACampingMech_HalvesTheHurlLeapAndSmashWaits()
        {
            foreach (bool camp in new[] { false, true })
            {
                var r = Level(god: true); var m = r.Mechs[0]; var b = Boss(r, -50);
                if (camp) for (int t = 0; t < Ticks(HlTune.CampAfter + 0.5f); t++) { b.X = m.X - 50; b.Z = m.Z; b.State = EState.Hunt; b.HurlCd = b.LeapCd = b.SmashCd = b.CallCd = 50; r.Step(new[] { Idle(m) }); r.Events.Clear(); }
                Assert.AreEqual(camp, m.Camping);
                Spent(r, b, t => new[] { Idle(m) }, camp, out float hurl, out float leap, out float smash);
                float want = camp ? HlRoster.CampWaitMul : 1f;
                Assert.AreEqual(want, hurl, 0.05f, "hurl, camp " + camp); Assert.AreEqual(want, leap, 0.05f, "leap"); Assert.AreEqual(want, smash, 0.05f, "smash");
            }
        }

        // Reviewer F4: a partner camping 150 m away does not speed the boss up against the pilot who fights it on the move.
        [Test]
        public void APartnerCamping150mAway_LeavesTheWaitsAlone()
        {
            var r = Level(god: true, players: 2); var m = r.Mechs[0]; var q = r.Mechs[1]; var b = Boss(r, -50);
            r.DevTeleport(q, m.X + 100f, m.Z);
            PilotInput[] Frame(int t) => new[] { Idle(m), PilotInput.Make(0, 0, q.X + 40, q.Y + HlTune.EyeHeight, q.Z, 0) };
            for (int t = 0; t < Ticks(HlTune.CampAfter + 0.5f); t++) { NoCamp(m); b.X = m.X - 50; b.Z = m.Z; b.State = EState.Hunt; b.HurlCd = b.LeapCd = b.SmashCd = b.CallCd = 50; r.Step(Frame(t)); r.Events.Clear(); }
            Assert.IsTrue(q.Camping, "the partner camps"); Assert.IsFalse(m.Camping, "the fighter does not");
            Assert.That(Math.Sqrt((q.X - b.X) * (q.X - b.X) + (q.Z - b.Z) * (q.Z - b.Z)), Is.GreaterThan(HlRoster.HurlHi), "out of the hurl's reach");
            Spent(r, b, Frame, false, out float hurl, out float leap, out float smash);
            Assert.AreEqual(1f, hurl, 0.05f); Assert.AreEqual(1f, leap, 0.05f); Assert.AreEqual(1f, smash, 0.05f);
        }

        // Reviewer F7: called drones do not count against the enraged tick swarm's cap.
        [Test]
        public void FourCalledDrones_DoNotShrinkTheEnragedSwarm()
        {
            var r = Level(god: true); var m = r.Mechs[0]; var b = Boss(r, -50);
            b.Phase = 3; b.Hp = b.MaxHp * 0.3f;
            for (int k = 0; k < HlRoster.CallMax; k++) { var d = CalledDrone(r, m, 30 + k * 3); d.Owner = b.Id; }
            float bx = b.X, bz = b.Z; int landed = -1;
            b.Swarm = 0;
            for (int t = 0; t < Ticks(4f) && landed < 0; t++)
            {
                NoCamp(m); Hold(b, bx, bz); b.HurlCd = b.LeapCd = b.SmashCd = b.CallCd = b.QuakeCd = b.ThrowCd = b.BlockCd = 99;
                r.Step(new[] { Idle(m) });
                foreach (var e in r.Events) if (e.Type == HlEv.BossCall && e.X2 == 0) landed = e.B;
                r.Events.Clear();
            }
            Assert.AreEqual(HlRoster.BossSwarmSize, landed);
        }

        // Reviewer F10: the slab's ring sits on the mech (no lead), so a pilot walking a straight line is not caught where it will be.
        [Test]
        public void TheHurlRing_SitsOnTheMech_NoLead()
        {
            var r = Level(); var m = r.Mechs[0]; var b = Boss(r, -50);
            float bx = b.X, bz = b.Z; bool told = false;
            for (int t = 0; t < Ticks(HlRoster.HurlFirst + 2f) && !told; t++)
            {
                NoCamp(m); Hold(b, bx, bz); b.LeapCd = b.SmashCd = b.BlockCd = b.CallCd = 99; b.Cd = 99;
                r.Step(new[] { Idle(m, b.HurlCd < 0.5f ? 1 : 0, 0) });   // walking east (away, down the open street) as the hurl comes
                foreach (var e in r.Events) if (e.Type == HlEv.BossHurlTell && e.B >= 0) told = true;
                r.Events.Clear();
            }
            Assert.IsTrue(told); Assert.That(Math.Abs(m.Vx), Is.GreaterThan(1f), "it walks");
            Assert.AreEqual(m.X, b.Ax, 0.25f); Assert.AreEqual(m.Z, b.Az, 0.25f);
        }

        // Reviewer F10: a stagger in the hurl's tell clears its target.
        [Test]
        public void AStaggerInTheHurlTell_ClearsItsTarget()
        {
            var r = Level(god: true); var m = r.Mechs[0]; var b = Boss(r, -50);
            float bx = b.X, bz = b.Z;
            for (int t = 0; t < Ticks(HlRoster.HurlFirst + 2f) && b.State != EState.Hurl; t++) { NoCamp(m); Hold(b, bx, bz); b.LeapCd = b.SmashCd = b.BlockCd = b.CallCd = 99; b.Cd = 99; r.Step(new[] { Idle(m) }); r.Events.Clear(); }
            Assert.AreEqual(EState.Hurl, b.State); Assert.AreEqual(m.Idx, b.HurlAt);
            r.hitEnemy(b, 1, 0, HitKind.Heavy, Grade.Perfect);
            Assert.AreNotEqual(EState.Hurl, b.State); Assert.AreEqual(-1, b.HurlAt);
        }

        // ---- the wave-3 Juggernaut takes only the windows

        [Test]
        public void TheDeck3Juggernaut_NeitherHurlsNorCalls()
        {
            var r = Level(god: true); var m = r.Mechs[0]; var b = Boss(r, -50);
            b.Deck3 = true; b.DeckStep = 0; b.HurlCd = 0; b.CallCd = 0;
            float bx = b.X, bz = b.Z;
            for (int t = 0; t < Ticks(6f); t++)
            {
                NoCamp(m); Hold(b, bx, bz); r.Step(new[] { Idle(m) });
                foreach (var e in r.Events) { Assert.AreNotEqual(HlEv.BossHurlTell, e.Type); Assert.IsFalse(e.Type == HlEv.BossTell && e.B == 6); }
                r.Events.Clear();
            }
        }
    }
}
