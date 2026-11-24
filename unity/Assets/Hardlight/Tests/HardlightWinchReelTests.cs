using System;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D168, the mag-winch reel: the ring shot latches (it moves nothing); each RMB press and release while latched is one reel pulse
    // (8 m at 30 m/s: a light enemy to the mech, the mech to a wall or a heavy enemy), 3 a latch, for 3 s at most; a Perfect launch stuns
    // 1.5 s, never a boss. Plus the folded plan guards (GF-4, GF-5, GF-7, GF-8, EX-3, EX-4, EX-6, EX-7). One rule per test; the launch
    // goes straight through Raid.firePile (the moment the ring resolves), the pulses through real inputs. No scene.
    public class HardlightWinchReelTests
    {
        const float Dt = FixedClock.Dt;

        static Loadout With(params string[] ids) { var l = Loadout.Starter(); foreach (var id in ids) l.Fitted[(int)Parts.Get(id).Slot] = id; return l; }

        static Raid Quiet(int level = 1, int players = 1)
        {
            var ls = new Loadout[players]; for (int i = 0; i < players; i++) ls[i] = With("winch");
            var r = new Raid(HlTune.Seed, players, false, HlTune.Seed, HlTune.MechSpeed, ls, level);
            r.Enemies.Clear(); r.Queue.Clear(); r.Events.Clear();
            return r;
        }

        static float ax, ay, az;   // where the pilot aims for the whole test (set by the setup helpers)
        static PilotInput In(bool heavy) => PilotInput.Make(0, 0, ax, ay, az, heavy ? PilotInput.Heavy : (byte)0);
        static void Step(Raid r, bool heavy) { r.Queue.Clear(); r.Step(new[] { In(heavy) }); }
        static void Idle(Raid r, int ticks) { for (int i = 0; i < ticks; i++) Step(r, false); }
        // A press on one tick and the release on the next: one click. Returns after the release tick.
        static void Click(Raid r) { Step(r, true); Step(r, false); }

        static int Count(Raid r, HlEv t) { int n = 0; foreach (var e in r.Events) if (e.Type == t) n++; return n; }
        static HlEvent First(Raid r, HlEv t) { foreach (var e in r.Events) if (e.Type == t) return e; Assert.Fail("no " + t); return default; }
        static float Flat(float x0, float z0, float x1, float z1) => (float)Math.Sqrt((x1 - x0) * (x1 - x0) + (z1 - z0) * (z1 - z0));
        static int Ticks(float metres) => (int)Math.Round(metres / HlTune.WinchPulseSpeed * FixedClock.Hz);

        // A direction along which the muzzle sees `len` metres of air and the mech has `len` metres of floor to slide on. The mech is turned to it.
        static float ClearYaw(Raid r, Mech m, float len)
        {
            for (int a = 0; a < 24; a++)
            {
                float yaw = a * (float)Math.PI / 12f; m.Aim = yaw;
                Raid.Muzzle(m, out float tx, out float ty, out float tz); Raid.Forward(yaw, out float fx, out float fz);
                if (!r.District.Ray(tx, ty, tz, fx, 0, fz, len, out _, out _, out _, out _) && !r.District.Ray(m.X, m.Y + 1.5f, m.Z, fx, 0, fz, len * 0.5f, out _, out _, out _, out _)) return yaw;
            }
            Assert.Fail("no clear line"); return 0;
        }

        // The point `dist` metres out along the muzzle line at yaw, at muzzle height; also the test's aim point.
        static void Along(Mech m, float yaw, float dist, out float x, out float y, out float z)
        {
            m.Aim = yaw; Raid.Muzzle(m, out float tx, out float ty, out float tz); Raid.Forward(yaw, out float fx, out float fz);
            x = tx + fx * dist; y = ty; z = tz + fz * dist;
            m.AimX = ax = x; m.AimY = ay = y; m.AimZ = az = z;
        }

        // A drone `dist` m out along a clear line, its AI frozen by a long stagger (a knock still moves it).
        static Enemy Drone(Raid r, float dist, bool frozen = true, float hp = 1000)
        {
            var m = r.Mechs[0]; float yaw = ClearYaw(r, m, 60f);
            Along(m, yaw, dist, out float x, out float y, out float z);
            var e = new Enemy { Id = ++r.EnemyIds, Kind = EnemyKind.Drone, X = x, Y = y, Z = z, Hp = hp, MaxHp = hp, R = HlTune.DroneRadius, H = 2, Cd = 999 };
            r.Enemies.Add(e);
            return e;
        }

        static void Freeze(Enemy e) { e.Stag = 999f; }

        // A walker standing still forever (recovering, its clock long) `dist` m out along a clear line.
        static Enemy Walker(Raid r, float dist, bool elite = false)
        {
            var m = r.Mechs[0]; float yaw = ClearYaw(r, m, 60f);
            Along(m, yaw, dist, out float x, out float y, out float z);
            var e = new Enemy { Id = ++r.EnemyIds, Kind = EnemyKind.Walker, Elite = elite, X = x, Y = m.Y, Z = z, Hp = 9999, MaxHp = 9999, R = HlTune.WalkerRadius, H = HlTune.WalkerHeight, Cd = 999, State = EState.Recover, T = 99999f };
            r.Enemies.Add(e);
            ay = e.CentreY; m.AimY = ay;
            return e;
        }

        // A standing chunk the muzzle line meets between 15 and 30 m out, with the mech on open floor; the aim point on it. False if none.
        // room > 0: the floor from the cable's stop out to the stop + room is clear and level with the mech (a test that sets the mech down
        // there needs it; Undercity pass C: authored map, where a ledge can stand in front of the first wall found).
        static bool FaceAWall(Raid r, out float wallDist, float min = 15f, float max = 30f, float room = 0f)
        {
            var m = r.Mechs[0]; wallDist = 0;
            foreach (var c in r.District.Chunks)
            {
                if (c.State != ChunkState.Standing || c.Kind == ChunkKind.Ground || c.Kind == ChunkKind.Pillar || c.MinY > 3) continue;
                for (int a = 0; a < 72; a++)
                {
                    double ang = (a % 24) * Math.PI / 12; float d = a < 24 ? 22f : a < 48 ? 30f : 36f;
                    float x = c.CentreX + (float)Math.Sin(ang) * d, z = c.CentreZ + (float)Math.Cos(ang) * d, y = r.FloorAt(x, z, HlTune.MechRadius, 1.5f);
                    if (y > 2.5f || r.Blocked(x, z, y, HlTune.MechRadius, HlTune.MechHeight)) continue;
                    m.X = x; m.Y = y; m.Z = z; m.Vx = m.Vz = m.Vy = 0; m.Grounded = true;
                    float yaw = (float)Math.Atan2(c.CentreX - x, c.CentreZ - z); m.Aim = yaw;
                    Raid.Muzzle(m, out float tx, out float ty, out float tz); Raid.Forward(yaw, out float fx, out float fz);
                    if (!r.District.Ray(tx, ty, tz, fx, 0, fz, 40f, out int hx, out int hy, out int hz, out float wd) || wd < min || wd > max) continue;
                    if (r.District.ChunkAtCell(hx, hy, hz)?.Kind == ChunkKind.Ground) continue;
                    if (r.District.Ray(m.X, m.Y + 1.5f, m.Z, fx, 0, fz, wd - 6f, out _, out _, out _, out _)) continue;   // the mech's own path is clear
                    if (room > 0f && !RoomBeforeTheWall(r, tx + fx * wd, tz + fz * wd, fx, fz, y, room)) continue;
                    m.AimX = ax = tx + fx * (wd + 1f); m.AimY = ay = ty; m.AimZ = az = tz + fz * (wd + 1f);
                    wallDist = wd; return true;
                }
            }
            return false;
        }

        static bool RoomBeforeTheWall(Raid r, float hx, float hz, float fx, float fz, float y, float room)
        {
            float stop = r.Move.MechRadius + 1f;
            for (float s = stop; s <= stop + room + 0.01f; s += 0.5f)
            {
                float x = hx - fx * s, z = hz - fz * s, fy = r.FloorAt(x, z, HlTune.MechRadius, y + 1.5f);
                if (Math.Abs(fy - y) > 0.5f || r.Blocked(x, z, y, HlTune.MechRadius, HlTune.MechHeight)) return false;
            }
            return true;
        }

        // ================================================================== the launch

        [Test]
        public void Launch_LatchesADrone_AndMovesNothing()
        {
            var r = Quiet(); var m = r.Mechs[0]; var d = Drone(r, 25f); Freeze(d);
            float mx = m.X, mz = m.Z, dx = d.X, dz = d.Z;
            r.firePile(m, Grade.Good);
            Assert.AreEqual(1, First(r, HlEv.WinchHook).B, "a light enemy latched");
            Assert.AreEqual((1, d.Id, HlTune.WinchPulses), (m.WinchOn, m.WinchId, m.WinchLeft));
            Assert.AreEqual(HlTune.WinchLatch, m.WinchT, 1e-5f);
            Assert.AreEqual(0f, d.KnockT); Assert.AreEqual(0f, m.ShoveT);
            Idle(r, 10);
            Assert.AreEqual((dx, dz), (d.X, d.Z), "the drone stays where it was");
            Assert.AreEqual(mx, m.X, 1e-3f); Assert.AreEqual(mz, m.Z, 1e-3f);
        }

        [Test]
        public void Launch_ReachIs33And41OnAPerfect()
        {
            Assert.AreEqual(32.5f, HlTune.WinchRange, 0.6f); Assert.AreEqual(40.6f, HlTune.WinchRangePerfect, 0.6f);
            var r = Quiet(); var m = r.Mechs[0]; Drone(r, HlTune.WinchRange + 3f);
            r.firePile(m, Grade.Good);
            Assert.AreEqual(0, First(r, HlEv.WinchHook).B, "past a Good's reach"); Assert.AreEqual(0, m.WinchOn);
            r.Events.Clear(); r.firePile(m, Grade.Perfect);
            Assert.AreEqual(1, First(r, HlEv.WinchHook).B, "inside a Perfect's");
        }

        [Test]
        public void Launch_Deals20TimesTheGrade_AndPulsesDealNone()
        {
            var r = Quiet(); var m = r.Mechs[0]; var d = Drone(r, 30f);
            r.firePile(m, Grade.Good);
            float after = 1000 - (float)Math.Round(HlTune.WinchDmg * m.Stats.DmgMul);
            Assert.AreEqual(after, d.Hp, 0.01f, "20 x Good");
            Freeze(d);
            Click(r); Idle(r, Ticks(8f) + 2); Click(r); Idle(r, Ticks(8f) + 2);
            Assert.AreEqual(after, d.Hp, 0.01f, "the pulses hurt nothing");
        }

        [Test]
        public void Launch_AMissLatchesToo_AndItsPulsesWork()
        {
            var r = Quiet(); var m = r.Mechs[0]; var d = Drone(r, 25f); Freeze(d);
            r.firePile(m, Grade.Miss);
            Assert.AreEqual(1, m.WinchOn); Assert.AreEqual(HlTune.PileRetract, m.Retract, 1e-5f);
            Click(r);
            Assert.AreEqual(1, Count(r, HlEv.WinchReel), "the retract never blocks a pulse");
        }

        [Test]
        public void Launch_APerfectOnAPillarTearsItOut_AndLatchesNothing()
        {
            var r = Quiet(); var m = r.Mechs[0]; Chunk c = null;
            foreach (var k in r.District.Chunks) if (k.Kind == ChunkKind.Pillar && k.MinY <= 2) { c = k; break; }
            Assert.IsNotNull(c);
            bool ok = false;
            for (int a = 0; a < 36 && !ok; a++)
            {
                double ang = a * Math.PI / 18; float x = c.CentreX + (float)Math.Sin(ang) * 20f, z = c.CentreZ + (float)Math.Cos(ang) * 20f, y = r.FloorAt(x, z, HlTune.MechRadius, 1.5f);
                if (r.Blocked(x, z, y, HlTune.MechRadius, HlTune.MechHeight)) continue;
                m.X = x; m.Y = y; m.Z = z; m.Aim = (float)Math.Atan2(c.CentreX - x, c.CentreZ - z); m.AimX = c.CentreX; m.AimY = c.CentreY; m.AimZ = c.CentreZ;
                Raid.Muzzle(m, out float tx, out float ty, out float tz);
                float dx = c.CentreX - tx, dy = c.CentreY - ty, dz = c.CentreZ - tz, dd = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
                ok = r.District.Ray(tx, ty, tz, dx / dd, dy / dd, dz / dd, dd + 3f, out int hx, out int hy, out int hz, out _) && r.District.ChunkAtCell(hx, hy, hz)?.Id == c.Id;
            }
            Assert.IsTrue(ok, "a spot with a line to a street pillar");
            r.firePile(m, Grade.Perfect);
            Assert.AreEqual(ChunkState.Gone, c.State); Assert.AreEqual(4, First(r, HlEv.WinchHook).B);
            Assert.AreEqual(0, m.WinchOn, "no latch");
        }

        // ================================================================== the pulse

        [Test]
        public void Pulse_APressAloneDoesNothing_TheReleasePulses()
        {
            var r = Quiet(); var m = r.Mechs[0]; var d = Drone(r, 25f); Freeze(d);
            r.firePile(m, Grade.Good); r.Events.Clear();
            Step(r, true);
            Assert.AreEqual(0, Count(r, HlEv.WinchReel)); Assert.AreEqual(0f, d.KnockT); Assert.IsTrue(m.WinchHeld, "the clutch is in");
            Step(r, true); Step(r, true);
            Assert.AreEqual(0, Count(r, HlEv.WinchReel), "holding does nothing either");
            Step(r, false);
            Assert.AreEqual(1, Count(r, HlEv.WinchReel), "the release pulses");
            Assert.AreEqual(HlTune.WinchPulses - 1, m.WinchLeft);
        }

        [Test]
        public void Pulse_ADroneComes8MetresIn8Over30Seconds()
        {
            var r = Quiet(); var m = r.Mechs[0]; var d = Drone(r, 25f); Freeze(d);
            r.firePile(m, Grade.Good);
            float d0 = Flat(m.X, m.Z, d.X, d.Z);
            Step(r, true); Step(r, false);   // the release tick moves it once already (the player steps before the enemies)
            int n = Ticks(HlTune.WinchPulseDist);
            Assert.AreEqual(16, n, "8/30 s is 16 ticks");
            Idle(r, n - 1);
            Assert.AreEqual(d0 - HlTune.WinchPulseDist, Flat(m.X, m.Z, d.X, d.Z), 0.05f, "8 m in");
            Assert.AreEqual(1, First(r, HlEv.WinchReel).B);
            Idle(r, 5);
            Assert.AreEqual(d0 - HlTune.WinchPulseDist, Flat(m.X, m.Z, d.X, d.Z), 0.05f, "and no further");
        }

        [Test]
        public void Pulse_ADroneStopsAtTheSevenMetreStandoff()
        {
            var r = Quiet(); var m = r.Mechs[0]; var d = Drone(r, 12f); Freeze(d);
            r.firePile(m, Grade.Good);
            Click(r); Idle(r, Ticks(8f) + 3);
            Assert.AreEqual(HlTune.WinchStandoff, Flat(m.X, m.Z, d.X, d.Z), 0.1f);
        }

        [Test]
        public void Pulse_AWallReelsTheMech8Metres_NeverIntoIt()
        {
            var r = Quiet(); var m = r.Mechs[0];
            Assert.IsTrue(FaceAWall(r, out float wd), "a wall 15-30 m out");
            r.firePile(m, Grade.Good);
            Assert.AreEqual(2, m.WinchOn, "the wall latched"); Assert.AreEqual(0f, m.ShoveT, "the launch moved nothing");
            float x0 = m.X, z0 = m.Z;
            Click(r); Idle(r, Ticks(8f));
            Assert.AreEqual(HlTune.WinchPulseDist, Flat(x0, z0, m.X, m.Z), 0.3f, "8 m toward the wall");
            for (int k = 0; k < 2; k++) { Click(r); Idle(r, Ticks(8f) + 2); }
            Assert.IsFalse(r.Blocked(m.X, m.Z, m.Y, r.Move.MechRadius, r.Move.MechHeight), "standing free");
        }

        [Test]
        public void Pulse_AWalkerReelsTheMech8Metres_StoppingShortOfIt()
        {
            var r = Quiet(); var m = r.Mechs[0]; var w = Walker(r, 26f);
            r.firePile(m, Grade.Good);
            Assert.AreEqual(3, First(r, HlEv.WinchHook).B); Assert.AreEqual(3, m.WinchOn);
            float x0 = m.X, z0 = m.Z;
            Click(r); Idle(r, Ticks(8f));
            Assert.AreEqual(HlTune.WinchPulseDist, Flat(x0, z0, m.X, m.Z), 0.3f, "8 m toward the walker");
            Assert.AreEqual(3, First(r, HlEv.WinchReel).B);
            for (int k = 0; k < 2; k++) { Click(r); Idle(r, Ticks(8f) + 2); }
            Assert.GreaterOrEqual(Flat(m.X, m.Z, w.X, w.Z), w.R + r.Move.MechRadius, "never into it (the yank stops R + MechRadius + 1 short; the mech's own slide after it eats some of the metre)");
        }

        [Test]
        public void Pulse_TheFourthReleaseDoesNothing_AndStartsNoRing()
        {
            var r = Quiet(); var m = r.Mechs[0]; var d = Drone(r, 38f);
            r.firePile(m, Grade.Perfect); Freeze(d);
            Click(r); Idle(r, Ticks(8f)); Click(r); Idle(r, Ticks(8f)); Click(r);   // the third pulse; its yank runs
            m.Atb = r.Rules.AtbFill;   // a full bar: a ring could start if the click leaked
            r.Events.Clear();
            Click(r);   // the 4th, inside the third yank
            Assert.IsFalse(m.WinchQueued, "nothing buffered"); Assert.AreEqual(0, m.WinchLeft);
            Idle(r, Ticks(8f) + 3);
            Assert.AreEqual(0, Count(r, HlEv.WinchReel)); Assert.AreEqual(0, Count(r, HlEv.RingStart)); Assert.AreEqual(-1f, m.Ring);
        }

        [Test]
        public void Pulse_TakesNoAtbHeatOrCombo_AndSaysNothingOfTheRing()
        {
            var r = Quiet(); var m = r.Mechs[0]; var d = Drone(r, 38f);
            r.firePile(m, Grade.Perfect); Freeze(d);
            int combo = m.Combo; m.Heat = 50f;
            float atb0 = m.Atb;
            r.Events.Clear();
            Click(r);
            Assert.AreEqual(1, Count(r, HlEv.WinchReel));
            Assert.Greater(m.Atb, atb0, "the bar keeps filling"); Assert.Less(m.Heat, 50f, "no heat: it only drained");
            Assert.AreEqual(combo, m.Combo);
            Assert.AreEqual(0, Count(r, HlEv.RingStart)); Assert.AreEqual(0, Count(r, HlEv.HeavyDenied));
        }

        [Test]
        public void Pulse_AReleaseDuringAYankIsBufferedOnce()
        {
            var r = Quiet(); var m = r.Mechs[0]; var d = Drone(r, 38f);
            r.firePile(m, Grade.Perfect); Freeze(d); r.Events.Clear();
            Click(r);              // pulse 1
            Click(r); Click(r);    // two more releases inside its yank: one is kept
            Assert.AreEqual(1, Count(r, HlEv.WinchReel)); Assert.IsTrue(m.WinchQueued);
            Idle(r, Ticks(8f) * 3);
            Assert.AreEqual(2, Count(r, HlEv.WinchReel), "the buffer fired once");
            Assert.AreEqual(1, m.WinchLeft);
        }

        // ================================================================== the end

        [Test]
        public void End_AfterTheThirdPulsesYank_B0()
        {
            var r = Quiet(); var m = r.Mechs[0]; var d = Drone(r, 38f);
            r.firePile(m, Grade.Perfect); Freeze(d);
            Click(r); Idle(r, Ticks(8f)); Click(r); Idle(r, Ticks(8f)); r.Events.Clear();
            Click(r);
            Assert.AreEqual(0, Count(r, HlEv.WinchRelease), "not while the third yank runs");
            float y3 = 0; foreach (var e in r.Events) if (e.Type == HlEv.WinchReel) y3 = e.Y2;
            Idle(r, (int)Math.Round(y3 * FixedClock.Hz) - 2);
            Assert.AreEqual(0, Count(r, HlEv.WinchRelease), "still reeling home");
            Idle(r, 2);
            Assert.AreEqual(0, First(r, HlEv.WinchRelease).B); Assert.AreEqual(0, m.WinchOn);
        }

        [Test]
        public void End_AtThreeSeconds_B1()
        {
            var r = Quiet(); var m = r.Mechs[0]; var d = Drone(r, 25f); Freeze(d);
            r.firePile(m, Grade.Good); r.Events.Clear();
            int ticks = (int)Math.Round(HlTune.WinchLatch * FixedClock.Hz);
            Idle(r, ticks - 2);
            Assert.AreEqual(1, m.WinchOn, "still latched just before 3 s");
            Idle(r, 3);
            Assert.AreEqual(1, First(r, HlEv.WinchRelease).B); Assert.AreEqual(0, m.WinchOn);
        }

        [Test]
        public void End_WhenTheTargetDies_B2()
        {
            var r = Quiet(); var m = r.Mechs[0]; var d = Drone(r, 25f); Freeze(d);
            r.firePile(m, Grade.Good); r.Events.Clear();
            r.hitEnemy(d, 99999f, 0, HitKind.Light, Grade.None);
            Step(r, false);
            Assert.AreEqual(2, First(r, HlEv.WinchRelease).B); Assert.AreEqual(0, m.WinchOn);
        }

        [Test]
        public void End_OnOverheat_B3()
        {
            var r = Quiet(); var m = r.Mechs[0]; var d = Drone(r, 25f); Freeze(d);
            r.firePile(m, Grade.Good); r.Events.Clear();
            m.Over = 1f;
            Step(r, false);
            Assert.AreEqual(3, First(r, HlEv.WinchRelease).B);
        }

        [Test]
        public void End_SnapsPast49Metres_B3()
        {
            Assert.AreEqual(49f, HlTune.WinchSnap, 1e-4f);
            Assert.AreEqual(HlTune.WinchRangePerfect + HlTune.WinchPulseDist, HlTune.WinchSnap, 0.5f, "a Perfect's reach plus one pulse");
            var r = Quiet(); var m = r.Mechs[0]; var d = Drone(r, 25f); Freeze(d);
            r.firePile(m, Grade.Good); r.Events.Clear();
            float ux = (d.X - m.X) / Flat(m.X, m.Z, d.X, d.Z), uz = (d.Z - m.Z) / Flat(m.X, m.Z, d.X, d.Z);
            d.X = m.X + ux * 48.5f; d.Z = m.Z + uz * 48.5f; Step(r, false);
            Assert.AreEqual(1, m.WinchOn, "48.5 m holds");
            d.X = m.X + ux * 49.5f; d.Z = m.Z + uz * 49.5f; Step(r, false);
            Assert.AreEqual(3, First(r, HlEv.WinchRelease).B);
        }

        [Test]
        public void End_OnThePilotsDeath_B4()
        {
            var r = Quiet(); var m = r.Mechs[0]; var d = Drone(r, 25f); Freeze(d);
            r.firePile(m, Grade.Good); r.Events.Clear();
            r.hitMech(m, 99999f, 0, m.X, m.Y, m.Z);
            Assert.AreEqual(4, First(r, HlEv.WinchRelease).B);
            Assert.AreEqual((0, 0, 0, false, false), (m.WinchOn, m.WinchId, m.WinchLeft, m.WinchQueued, m.WinchHeld));
        }

        // ================================================================== the stun

        [Test]
        public void Stun_APerfectStunsADrone1_5Seconds_AGoodDoesNot()
        {
            var r = Quiet(); var m = r.Mechs[0]; var d = Drone(r, 25f);
            r.firePile(m, Grade.Perfect);
            Assert.AreEqual(HlTune.PileStun, d.Stag, 1e-5f);
            var g = Quiet(); var gm = g.Mechs[0]; var gd = Drone(g, 25f);
            g.firePile(gm, Grade.Good);
            Assert.AreEqual(0f, gd.Stag);
        }

        [Test]
        public void Stun_APerfectStunsAWalker1_5Seconds()
        {
            var r = Quiet(); var m = r.Mechs[0]; var w = Walker(r, 20f);
            r.firePile(m, Grade.Perfect);
            Assert.AreEqual(HlTune.PileStun, w.Stag, 1e-5f);
        }

        [Test]
        public void Stun_OnceOnly_OneStaggerEventOf1_5_Never1Then1_5()
        {
            var r = Quiet(); var m = r.Mechs[0]; var d = Drone(r, 25f);
            r.firePile(m, Grade.Perfect);
            Assert.AreEqual(1, Count(r, HlEv.Stagger));
            Assert.AreEqual(HlTune.PileStun, First(r, HlEv.Stagger).V, 1e-5f);
        }

        // The Juggernaut, posed as the pile tests pose it: phase 1, no block, no smash.
        static Enemy Juggernaut(Raid r, float dist)
        {
            var m = r.Mechs[0]; float yaw = ClearYaw(r, m, dist + 10f); Raid.Forward(yaw, out float fx, out float fz);
            var b = r.SpawnAt(EnemyKind.Boss, false, m.X + fx * dist, m.Z + fz * dist);
            b.Dropping = false; b.X = m.X + fx * dist; b.Z = m.Z + fz * dist; b.Y = m.Y; b.Vy = 0; b.Cd = 999; b.Hp = b.MaxHp = 100000f;
            b.Head = (float)Math.Atan2(m.X - b.X, m.Z - b.Z);
            b.Phase = 1; b.Aux = 999; b.Swarm = 999; b.BlockCd = 999; b.SmashCd = 999;
            m.AimX = ax = b.X; m.AimY = ay = b.CentreY; m.AimZ = az = b.Z;
            r.Events.Clear();
            return b;
        }

        [Test]
        public void Stun_TheJuggernautIsNeverStaggeredByAWinchPerfect()
        {
            var r = Quiet(3); var m = r.Mechs[0]; var b = Juggernaut(r, 20f);
            r.firePile(m, Grade.Perfect);
            Assert.AreEqual(3, First(r, HlEv.WinchHook).B, "it latched the boss");
            Assert.AreEqual(0f, b.Stag); Assert.AreEqual(0, Count(r, HlEv.Stagger));
        }

        [Test]
        public void Stun_TheWardenIsNeverStaggeredByAWinchPerfect()
        {
            var r = HardlightWardenTests.Quick(out var w);
            var m = r.Mechs[0]; r.DevSetLoadout(m, With("winch"));
            bool seen = false;
            for (int a = 0; a < 36 && !seen; a++)
            {   // a spot 22 m out with an open line from the muzzle to the Warden
                double ang = a * Math.PI / 18;
                r.DevTeleport(m, w.X + (float)Math.Sin(ang) * 22f, w.Z + (float)Math.Cos(ang) * 22f);
                if (r.Blocked(m.X, m.Z, m.Y, r.Move.MechRadius, r.Move.MechHeight)) continue;
                m.Aim = (float)Math.Atan2(w.X - m.X, w.Z - m.Z); m.AimX = w.X; m.AimY = w.CentreY; m.AimZ = w.Z;
                Raid.Muzzle(m, out float tx, out float ty, out float tz);
                float dx = w.X - tx, dy = w.CentreY - ty, dz = w.Z - tz, dd = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
                seen = !r.District.Ray(tx, ty, tz, dx / dd, dy / dd, dz / dd, dd, out _, out _, out _, out _);
            }
            Assert.IsTrue(seen, "a spot that sees the Warden");
            r.Events.Clear();
            r.firePile(m, Grade.Perfect);
            Assert.AreEqual(3, First(r, HlEv.WinchHook).B, "it latched the Warden or a part");
            Assert.AreEqual(0, Count(r, HlEv.Stagger), "no stagger on the Warden or its parts");
            Assert.AreEqual(0f, w.Stag);
        }

        // EX-6: the pile's Juggernaut stagger stays 1 s; a winch Perfect inside it changes nothing of it, its grip or its block.
        [Test]
        public void Stun_EX6_PileThenWinchPerfectOnTheJuggernaut_KeepsThePilesOneSecond()
        {
            var r = Quiet(3); var m = r.Mechs[0];
            var b = Juggernaut(r, r.Move.PileReach);
            r.DevSetLoadout(m, Loadout.Starter());
            r.firePile(m, Grade.Perfect);
            Assert.AreEqual(HlTune.StaggerTime, b.Stag, 1e-5f, "the pile: 1 s");
            r.DevSetLoadout(m, With("winch"));
            Idle(r, 10);
            float stag = b.Stag; bool blocking = b.Blocking; int grip = b.Grip;
            r.Events.Clear();
            r.firePile(m, Grade.Perfect);
            Assert.AreEqual(stag, b.Stag, 1e-5f, "the winch adds nothing");
            Assert.AreEqual(0, Count(r, HlEv.Stagger)); Assert.AreEqual(0, Count(r, HlEv.Tandem));
            Assert.AreEqual((blocking, grip), (b.Blocking, b.Grip), "grip and block untouched");
        }

        // ================================================================== folded guards

        // GF-4: after the cable lets go, a mash click is swallowed: no ring and no DENIED.
        [Test]
        public void GF4_AMashClickAfterTheThirdPulse_IsSwallowed()
        {
            var r = Quiet(); var m = r.Mechs[0]; var d = Drone(r, 38f);
            r.firePile(m, Grade.Perfect); Freeze(d);
            for (int k = 0; k < 3; k++) { Click(r); Idle(r, Ticks(8f)); }
            for (int i = 0; i < 120 && m.WinchOn != 0; i++) Step(r, false);   // the third reels home (GDD-D170)
            Assert.AreEqual(0, m.WinchOn, "let go after the third yank");
            r.Events.Clear();
            Click(r); Click(r);   // the mash, inside WinchGrace
            Assert.AreEqual(0, Count(r, HlEv.HeavyDenied)); Assert.AreEqual(0, Count(r, HlEv.RingStart));
        }

        // GF-4, the Miss case: the grace runs as long as the Miss launch's retract.
        [Test]
        public void GF4_AfterAMissLatch_TheGraceLastsTheRetract()
        {
            var r = Quiet(); var m = r.Mechs[0]; var d = Drone(r, 25f); Freeze(d);
            r.firePile(m, Grade.Miss);
            r.hitEnemy(d, 99999f, 0, HitKind.Light, Grade.None); Step(r, false);   // the target dies at once: the retract still runs
            Assert.AreEqual(m.Retract, m.WinchGrace, 0.02f);
            Assert.Greater(m.WinchGrace, HlTune.WinchGrace);
            r.Events.Clear();
            Idle(r, (int)((HlTune.PileRetract - 0.2f) * FixedClock.Hz)); Click(r);
            Assert.AreEqual(0, Count(r, HlEv.HeavyDenied), "still swallowed late in the retract");
        }

        // GF-5: a button held from the launch (the ring's auto-Miss at 1.31 s) through the latch never pulses on its release.
        [Test]
        public void GF5_AButtonHeldFromTheLaunch_DoesNotPulse()
        {
            var r = Quiet(); var m = r.Mechs[0]; var d = Drone(r, 25f); Freeze(d);
            m.Atb = r.Rules.AtbFill;
            int guard = 0;
            while (m.WinchOn == 0 && guard++ < 200) Step(r, true);   // held through the ring to its auto-Miss
            Assert.AreEqual(1, m.WinchOn, "the auto-Miss latched");
            Assert.AreEqual(Grade.Miss, m.LastGrade);
            Step(r, true); Step(r, true); r.Events.Clear();
            Step(r, false);
            Assert.AreEqual(0, Count(r, HlEv.WinchReel)); Assert.AreEqual(HlTune.WinchMissPulses, m.WinchLeft);
        }

        // GF-7: a buffered pulse starts the tick the previous yank ends: the mech never stops between them.
        [Test]
        public void GF7_ChainedPulses_TheMechNeverStops()
        {
            var r = Quiet(); var m = r.Mechs[0]; var w = Walker(r, 30f);
            r.firePile(m, Grade.Good);
            Click(r); Click(r);   // pulse 1, and a buffered pulse 2
            int n = Ticks(8f);
            for (int i = 0; i < 2 * n - 4; i++)
            {
                Step(r, false);
                Assert.Greater(m.Speed, HlTune.WinchPulseSpeed * 0.9f, "tick " + i + " of the chain");
            }
        }

        // A perched sniper (wave 3's) with the mech on the street past its nearest roof edge, the cable latched on it by hand (the launch's
        // line of sight is not under test).
        static Raid PerchedSniperLatched(out Enemy s, bool close = false, bool latch = true)
        {
            var r = new Raid(HlTune.Seed, 1, false, HlTune.Seed, HlTune.MechSpeed, new[] { With("winch") }, 1);
            r.Spawn(3); s = r.Enemies[0];
            for (int i = 0; i < 600 && s.Dropping; i++) r.Step(null);
            Assert.AreEqual(EnemyKind.Sniper, s.Kind); Assert.GreaterOrEqual(s.Perch, 0, "perched");
            s.Cd = 999; s.JumpIn = 999; s.Retry = 999;
            var c = r.District.Chunks[s.Perch];
            float[] gaps = { s.X - c.MinX, c.MaxX + 1 - s.X, s.Z - c.MinZ, c.MaxZ + 1 - s.Z };
            float[] ux = { -1, 1, 0, 0 }, uz = { 0, 0, -1, 1 };
            var m = r.Mechs[0]; bool placed = false;
            for (int pass = 0; pass < 4 && !placed; pass++)
            {
                int k = 0; for (int j = 1; j < 4; j++) if (gaps[j] < gaps[k]) k = j;
                float g = gaps[k]; gaps[k] = 9999f;
                for (int step = 0; step < (close ? 12 : 1) && !placed; step++)
                {   // close: the nearest free street spot under the edge (inside 7 m on the flat), else the old 20 m+ spot
                    float far = close ? g + s.R + HlTune.MechRadius + 0.5f + step * 0.5f : Math.Max(HlTune.WinchStandoff + g + s.R + 4f, 20f);
                    if (close && far > HlTune.WinchStandoff) break;
                    float mx = s.X + ux[k] * far, mz = s.Z + uz[k] * far, my = r.FloorAt(mx, mz, HlTune.MechRadius, 1.5f);
                    if (my > 2f || r.Blocked(mx, mz, my, HlTune.MechRadius, HlTune.MechHeight)) continue;
                    m.X = mx; m.Y = my; m.Z = mz; placed = true;
                }
            }
            Assert.IsTrue(placed, "a street spot past a roof edge");
            if (latch) { m.WinchOn = 1; m.WinchId = s.Id; m.WinchT = 99f; m.WinchLeft = 3; m.WinchAx = s.X; m.WinchAz = s.Z; }
            ax = s.X; ay = s.CentreY; az = s.Z;
            r.Events.Clear();
            return r;
        }

        static bool PulseUntilFell(Raid r, Enemy s)
        {
            for (int k = 0; k < 3; k++)
            {
                Click(r);
                for (int i = 0; i < 120; i++) { Step(r, false); foreach (var e in r.Events) if (e.Type == HlEv.SniperFell && e.A == s.Id) return true; r.Events.Clear(); }
            }
            return false;
        }

        // GF-8: a perched sniper is light: pulses yank it off its roof and it falls by the SniperFall rule.
        [Test]
        public void GF8_APerchedSniperIsYankedOffItsPerch_AndFalls()
        {
            var r = PerchedSniperLatched(out var s); float y0 = s.Y;
            Assert.IsTrue(PulseUntilFell(r, s), "it fell: y " + s.Y + " from " + y0 + " perch " + s.Perch);
            Assert.Less(s.Y, y0 - HlRoster.SniperFallMin);
        }

        // EX-3: a revived pilot's first RMB starts nothing toward the old anchor.
        [Test]
        public void EX3_ARevivedPilotsFirstClick_StartsNothing()
        {
            var r = new Raid(HlTune.Seed, 2, false, HlTune.Seed, HlTune.MechSpeed, new[] { With("winch"), With("winch") }, 1, null, RulesProfile.Default.With(q => q.ReviveAtClear = true));
            r.Enemies.Clear(); r.Queue.Clear();
            var m = r.Mechs[0]; var d = Drone(r, 25f); Freeze(d);
            r.firePile(m, Grade.Good);
            Step2(r, true);   // the clutch in
            r.hitMech(m, 99999f, 0, m.X, m.Y, m.Z);
            Assert.IsTrue(m.Dead); Assert.AreEqual(0, m.WinchOn);
            r.Mechs[1].Scrap = 9999; r.reviveCheck();
            Assert.IsFalse(m.Dead, "revived");
            r.Events.Clear();
            Step2(r, true); Step2(r, false);
            Assert.AreEqual(0, Count(r, HlEv.WinchReel)); Assert.AreEqual(0, m.WinchOn); Assert.LessOrEqual(m.ShoveT, 0f);
        }

        static void Step2(Raid r, bool heavy) { r.Queue.Clear(); r.Step(new[] { In(heavy), PilotInput.Make(0, 0, ax, ay, az, 0) }); }

        // EX-4: a pull of the mech never overwrites a running enemy shove: it waits for it.
        [Test]
        public void EX4_AMechPullWaitsOutAnEnemyShove()
        {
            var r = Quiet(); var m = r.Mechs[0]; var w = Walker(r, 30f);
            r.firePile(m, Grade.Good); r.Events.Clear();
            Step(r, true);
            m.ShoveT = 0.3f; m.ShoveX = 0; m.ShoveZ = 0;   // a walker's shove (sideways or not, it is not ours)
            Step(r, false);
            Assert.AreEqual(0, Count(r, HlEv.WinchReel), "buffered behind the shove"); Assert.IsTrue(m.WinchQueued);
            Idle(r, (int)(0.3f * FixedClock.Hz) + 1);
            Assert.AreEqual(1, Count(r, HlEv.WinchReel), "fires once the shove ends");
        }

        // EX-4: a spear shove's pending slam never lands on the pilot's own reel into a wall.
        [Test]
        public void EX4_AReelIntoAWallNeverSlamsItsOwnPilot()
        {
            var r = Quiet(); var m = r.Mechs[0];
            Assert.IsTrue(FaceAWall(r, out _));
            r.firePile(m, Grade.Good);
            Step(r, true);
            m.ShoveT = 0.05f; m.ShoveX = 0; m.ShoveZ = 0; m.SlamDmg = 40f; m.SlamBy = 0;   // a spear shove ending, its slam still armed
            Step(r, false);
            float armor = m.Armor; r.Events.Clear();
            for (int k = 0; k < 3; k++) { Idle(r, Ticks(8f) + 2); Click(r); }
            Idle(r, Ticks(8f) + 2);
            Assert.AreEqual(0, Count(r, HlEv.SpearSlam)); Assert.AreEqual(armor, m.Armor, 1e-4f);
        }

        // EX-7: light pulses carry no structure: a drone dragged into a wall leaves the wall's health alone.
        [Test]
        public void EX7_ADroneDraggedIntoAWall_LeavesTheWallsHealth()
        {
            var r = Quiet(); var m = r.Mechs[0];
            Assert.IsTrue(FaceAWall(r, out float wd));
            // the drone sits just in front of the wall, the mech behind it: a pulse pulls it away; turn the mech round so the wall is between
            var dr = new Enemy { Id = ++r.EnemyIds, Kind = EnemyKind.Drone, Hp = 1000, MaxHp = 1000, R = HlTune.DroneRadius, H = 2, Cd = 999, Stag = 999f };
            Raid.Muzzle(m, out float tx, out float ty, out float tz); Raid.Forward(m.Aim, out float fx, out float fz);
            dr.X = tx + fx * (wd - 4f); dr.Y = ty; dr.Z = tz + fz * (wd - 4f); r.Enemies.Add(dr);
            m.AimX = ax = dr.X; m.AimY = ay = dr.Y; m.AimZ = az = dr.Z;
            r.firePile(m, Grade.Good);
            Assert.AreEqual(1, m.WinchOn);
            // now put the mech on the far side of the wall, so every pulse drags the drone into it
            m.X = dr.X + fx * 20f; m.Z = dr.Z + fz * 20f;
            float total = 0; foreach (var c in r.District.Chunks) total += c.Hp;
            for (int k = 0; k < 3; k++) { Click(r); Idle(r, Ticks(8f) + 2); }
            float after = 0; foreach (var c in r.District.Chunks) after += c.Hp;
            Assert.AreEqual(total, after, 1e-3f, "no chunk took damage");
            Assert.AreEqual(0f, dr.KStruct);
        }

        // ================================================================== GDD-D170 (accepted after the plan reviews)

        // (1) Pulses 1 and 2 pull 8 m; the third reels the target all the way in to the 7 m stop.
        [Test]
        public void D170_TheThirdPulseReelsHome()
        {
            var r = Quiet(); var m = r.Mechs[0]; var d = Drone(r, 38f);
            r.firePile(m, Grade.Perfect); Freeze(d); r.Events.Clear();
            Click(r); Idle(r, Ticks(8f)); Click(r); Idle(r, Ticks(8f)); Click(r);
            for (int i = 0; i < 120 && m.WinchOn != 0; i++) Step(r, false);
            var reels = new System.Collections.Generic.List<float>(); foreach (var e in r.Events) if (e.Type == HlEv.WinchReel) reels.Add(e.X2);
            Assert.AreEqual(3, reels.Count);
            Assert.AreEqual(HlTune.WinchPulseDist, reels[0], 1e-4f); Assert.AreEqual(HlTune.WinchPulseDist, reels[1], 1e-4f);
            Assert.Greater(reels[2], HlTune.WinchPulseDist, "the third is longer");
            Assert.AreEqual(HlTune.WinchStandoff, Flat(m.X, m.Z, d.X, d.Z), 0.1f, "home at 7 m");
        }

        // (2), reversed by kr0 2026-11-22: the Perfect launch's stun runs out with time, yank or no yank: a walker the mech is pulled to.
        [Test]
        public void D170_2_TheStunRunsThroughAPullOnAWalker()
        {
            var r = Quiet(); var m = r.Mechs[0]; var w = Walker(r, 30f);
            r.firePile(m, Grade.Perfect);
            Assert.AreEqual(HlTune.PileStun, w.Stag, 1e-5f);
            Click(r); Idle(r, Ticks(8f));
            Assert.AreEqual(HlTune.PileStun - (2 + Ticks(8f)) * Dt, w.Stag, 1e-4f, "every tick counted");
        }

        // (2), reversed: the same for a drone yanked to the mech (a knocked body skips its own clock; the winch takes the tick off).
        [Test]
        public void D170_2_TheStunRunsThroughAYankOnADrone()
        {
            var r = Quiet(); var m = r.Mechs[0]; var d = Drone(r, 30f);
            r.firePile(m, Grade.Perfect);
            Assert.AreEqual(HlTune.PileStun, d.Stag, 1e-5f);
            Click(r); Idle(r, Ticks(8f));
            Assert.AreEqual(HlTune.PileStun - (2 + Ticks(8f)) * Dt, d.Stag, 1e-4f, "every tick counted");
        }

        // (8) Two ticks ride a partner; the cable latches one: both come off that partner, both stunned; only the latched one is reeled.
        [Test]
        public void D170_8_ALatchOnARidingTickKnocksEveryTickOffThePartner()
        {
            var r = Quiet(1, 2); var m = r.Mechs[0]; var q = r.Mechs[1];
            float yaw = ClearYaw(r, m, 60f); Raid.Forward(yaw, out float fx, out float fz);
            q.X = m.X + fx * 22f; q.Z = m.Z + fz * 22f; q.Y = m.Y; q.Aim = yaw + (float)Math.PI;   // facing the pilot: its riders sit on its far side, in the cable's line (mechs do not stop it)
            var a = r.SpawnAt(EnemyKind.Tick, false, q.X, q.Z); var b = r.SpawnAt(EnemyKind.Tick, false, q.X, q.Z);
            foreach (var t in new[] { a, b }) { t.Dropping = false; t.Hp = t.MaxHp = 1000f; t.Latch = 1; t.T = 0; }
            r.Queue.Clear(); r.Step(new[] { In(false), PilotInput.Make(0, 0, q.X, q.Y, q.Z, 0) });   // they settle on its back
            m.Aim = yaw; m.AimX = ax = a.X; m.AimY = ay = a.CentreY; m.AimZ = az = a.Z;
            r.Events.Clear();
            r.firePile(m, Grade.Good);
            Assert.AreEqual(1, First(r, HlEv.WinchHook).B, "a tick latched");
            var held = m.WinchId == a.Id ? a : b; var other = held == a ? b : a;
            Assert.AreEqual(2, Count(r, HlEv.TickShaken), "both thrown off");
            Assert.AreEqual((-1, -1), (a.Latch, b.Latch));
            Assert.AreEqual(HlRoster.TickShakeStun, held.Stag, 1e-5f); Assert.AreEqual(HlRoster.TickShakeStun, other.Stag, 1e-5f);
            Assert.AreEqual(0f, held.KnockT, "the latched one is not thrown"); Assert.Greater(other.KnockT, 0f, "the other is");
            Assert.AreEqual(0, other.KnockBy, "K-4: thrown by the winch pilot");
            foreach (var e in r.Events) if (e.Type == HlEv.TickShaken) { Assert.AreEqual(1, e.B, "B: the partner they rode"); Assert.AreEqual(3f, e.V, "V 3: a partner's mag-winch"); }
            float ox = other.X, oz = other.Z; r.Events.Clear();
            Step2(r, true); Step2(r, false);
            var reel = First(r, HlEv.WinchReel);
            Assert.AreEqual(1, reel.B); Assert.AreEqual(held.Id, m.WinchId, "only the latched one reels");
        }

        // K-1: two pilots latched to one stunned drone; one pulses: the stun loses each tick once (not twice).
        [Test]
        public void K1_TwoLatchesOneYank_TheStunLosesEachTickOnce()
        {
            var r = Quiet(1, 2); var m = r.Mechs[0]; var q = r.Mechs[1]; var d = Drone(r, 30f);
            q.X = m.X; q.Y = m.Y; q.Z = m.Z;
            r.firePile(m, Grade.Perfect);
            q.WinchOn = 1; q.WinchId = d.Id; q.WinchT = 3f; q.WinchLeft = 3; q.WinchAx = d.X; q.WinchAy = d.CentreY; q.WinchAz = d.Z;   // the partner latched too
            Step2(r, true); Step2(r, false); Idle2(r, Ticks(8f));
            Assert.AreEqual(HlTune.PileStun - (2 + Ticks(8f)) * Dt, d.Stag, 1e-4f);
        }

        static void Idle2(Raid r, int n) { for (int i = 0; i < n; i++) Step2(r, false); }

        // K-2: a yank cut short by an overheat counts the rest of its knock against the stun at once.
        [Test]
        public void K2_AYankCutShort_TheStunStillRunsWithTime()
        {
            var r = Quiet(); var m = r.Mechs[0]; var d = Drone(r, 30f);
            r.firePile(m, Grade.Perfect);
            Click(r); Idle(r, 4);
            Assert.Greater(d.KnockT, 0f, "mid-yank");
            m.Over = 1f; Step(r, false);
            Idle(r, Ticks(8f));   // the yank runs out on its own
            int ticks = 2 + 4 + 1 + Ticks(8f);
            Assert.AreEqual(HlTune.PileStun - ticks * Dt, d.Stag, 1.5f * Dt, "about one tick a tick");
        }

        // K-3 (a): a Perfect on a riding tick: the hooked one has the winch stun, the others keep the shake stun.
        [Test]
        public void K3a_APerfectOnARidingTick_TheHookedOneHasTheWinchStun()
        {
            var r = RidersOnAPartner(out var a, out var b);
            var m = r.Mechs[0];
            r.firePile(m, Grade.Perfect);
            var held = m.WinchId == a.Id ? a : b; var other = held == a ? b : a;
            Assert.AreEqual(HlTune.PileStun, held.Stag, 1e-5f); Assert.IsTrue(held.WinchStun);
            Assert.AreEqual(HlRoster.TickShakeStun, other.Stag, 1e-5f); Assert.IsFalse(other.WinchStun);
        }

        // K-3 (b): the pilot's own rider is never hooked and never thrown by its own cable (the launch smashes it, the existing heavy rule).
        [Test]
        public void K3b_APilotsOwnRiderIsNeverHooked()
        {
            var r = Quiet(); var m = r.Mechs[0]; var d = Drone(r, 25f); Freeze(d);
            var t = r.SpawnAt(EnemyKind.Tick, false, m.X, m.Z); t.Dropping = false; t.Hp = t.MaxHp = 1000f; t.Latch = 0;
            r.Queue.Clear(); r.Step(new[] { In(false) });
            Raid.Muzzle(m, out float tx, out float ty, out float tz); Raid.Forward(m.Aim, out float fx, out float fz);
            t.X = tx + fx * 3f; t.Y = ty - t.H * 0.5f; t.Z = tz + fz * 3f; t.Latch = 0;   // in the cable's line, still riding its pilot
            r.Events.Clear();
            r.firePile(m, Grade.Good);
            Assert.AreEqual(d.Id, m.WinchId, "the drone behind it is hooked");
            Assert.AreEqual(-1, t.Latch); Assert.AreEqual(0f, t.KnockT, "smashed, not thrown");
            foreach (var e in r.Events) if (e.Type == HlEv.TickShaken) Assert.AreEqual(1f, e.V, "only the heavy's smash");
        }

        // Two ticks riding a partner 22 m down a clear line; the pilot aims at the first.
        static Raid RidersOnAPartner(out Enemy a, out Enemy b)
        {
            var r = Quiet(1, 2); var m = r.Mechs[0]; var q = r.Mechs[1];
            float yaw = ClearYaw(r, m, 60f); Raid.Forward(yaw, out float fx, out float fz);
            q.X = m.X + fx * 22f; q.Z = m.Z + fz * 22f; q.Y = m.Y; q.Aim = yaw + (float)Math.PI;
            a = r.SpawnAt(EnemyKind.Tick, false, q.X, q.Z); b = r.SpawnAt(EnemyKind.Tick, false, q.X, q.Z);
            foreach (var t in new[] { a, b }) { t.Dropping = false; t.Hp = t.MaxHp = 1000f; t.Latch = 1; t.T = 0; }
            r.Queue.Clear(); r.Step(new[] { In(false), PilotInput.Make(0, 0, q.X, q.Y, q.Z, 0) });
            m.Aim = yaw; m.AimX = ax = a.X; m.AimY = ay = a.CentreY; m.AimZ = az = a.Z;
            r.Events.Clear();
            return r;
        }

        // (3) A pulled target already at the 7 m stop: the drum locks and the cable lets go at once (B 5).
        [Test]
        public void D170_HomeAtSevenMetres_TheDrumLocks_B5()
        {
            var r = Quiet(); var m = r.Mechs[0]; var d = Drone(r, 12f); Freeze(d);
            r.firePile(m, Grade.Good); r.Events.Clear();
            Click(r); Idle(r, Ticks(8f) + 1);
            Assert.AreEqual(HlTune.WinchStandoff, Flat(m.X, m.Z, d.X, d.Z), 0.1f);
            Assert.AreEqual(5, First(r, HlEv.WinchRelease).B); Assert.AreEqual(0, m.WinchOn);
        }

        // (4) A yank off a perch: a flat 60 fall (no stun multiplier), credited to the winch pilot.
        [Test]
        public void D170_AYankFallIsAFlat60_ToTheWinchPilot()
        {
            var r = PerchedSniperLatched(out var s);
            s.Stag = 9f; s.Hp = s.MaxHp = 1000f;   // stunned through the fall: the stun's x1.5 must not apply
            Assert.IsTrue(PulseUntilFell(r, s));
            Assert.AreEqual(1000f - HlRoster.SniperFallDmg, s.Hp, 0.01f, "a flat 60");
            Assert.AreEqual(0, s.LastBy, "the winch pilot's");
        }

        // (5) A winch stun takes no Tandem stagger.
        [Test]
        public void D170_AWinchStunTakesNoTandemStagger()
        {
            var r = Quiet(1, 2); var a = r.Mechs[0]; var b = r.Mechs[1];
            var w = Walker(r, 20f);
            b.X = a.X; b.Y = a.Y; b.Z = a.Z; b.Aim = a.Aim; b.AimX = a.AimX; b.AimY = a.AimY; b.AimZ = a.AimZ;
            r.hitEnemy(w, 1f, 0, HitKind.Heavy, Grade.Perfect);   // the partner's Perfect anchors a chain (and staggers 1 s: not a winch stun)
            r.Events.Clear();
            r.firePile(b, Grade.Perfect);
            Assert.AreEqual(1, Count(r, HlEv.Tandem), "the chain still lands");
            Assert.AreEqual(HlTune.PileStun, w.Stag, 1e-5f, "1.5 s, not 2.5");
        }

        // (5) After a winch stun ends, no winch Perfect stuns that enemy for 1.5 s.
        [Test]
        public void D170_AWinchStunLocksOutTheNextFor1_5Seconds()
        {
            var r = Quiet(); var m = r.Mechs[0]; var d = Drone(r, 25f);
            r.firePile(m, Grade.Perfect);
            Assert.IsTrue(d.WinchStun);
            r.firePile(m, Grade.Perfect);
            Assert.AreEqual(HlTune.PileStun, d.Stag, 1e-5f, "a second Perfect inside the stun does not refresh it");
            int guard = 0; while (d.Stag > 0 && guard++ < 400) Step(r, false);
            Step(r, false);
            Assert.AreEqual(HlTune.WinchStunLock - Dt, d.WinchLock, 0.02f, "the lockout started");
            void Again() { m.WinchOn = 0; m.AimX = ax = d.X; m.AimY = ay = d.CentreY; m.AimZ = az = d.Z; r.Events.Clear(); r.firePile(m, Grade.Perfect); Assert.AreEqual(1, First(r, HlEv.WinchHook).B, "hooked"); }
            Again();
            Assert.AreEqual(0f, d.Stag, "locked out");
            Idle(r, (int)Math.Round(HlTune.WinchStunLock * FixedClock.Hz) + 2);
            Assert.AreEqual(0f, d.WinchLock);
            Again();
            Assert.AreEqual(HlTune.PileStun, d.Stag, 1e-5f, "stuns again after it");
        }

        // (6) A Miss launch latches with one pulse.
        [Test]
        public void D170_AMissLatchHasOnePulse()
        {
            var r = Quiet(); var m = r.Mechs[0]; var d = Drone(r, 25f); Freeze(d);
            r.firePile(m, Grade.Miss);
            Assert.AreEqual(1, m.WinchOn); Assert.AreEqual(HlTune.WinchMissPulses, m.WinchLeft); Assert.AreEqual(1, HlTune.WinchMissPulses);
            r.Events.Clear(); Click(r); Idle(r, Ticks(8f) + 1);
            Assert.AreEqual(1, Count(r, HlEv.WinchReel)); Assert.AreEqual(0, First(r, HlEv.WinchRelease).B, "spent after one");
        }

        // The autopilot, once latched, clicks RMB on alternate ticks (press, release) and so reels.
        [Test]
        public void Autopilot_ClicksWhileLatched()
        {
            var r = Quiet(); var m = r.Mechs[0]; var d = Drone(r, 30f);
            r.firePile(m, Grade.Perfect); Freeze(d); r.Events.Clear();
            var pilot = new HlAutopilot(0); int reels = 0;
            for (int i = 0; i < 30; i++) { r.Queue.Clear(); r.Step(new[] { pilot.Next(r) }); reels += Count(r, HlEv.WinchReel); r.Events.Clear(); }
            Assert.Greater(reels, 0);
        }

        // ================================================================== review round 1

        // Review 1 (still holds with no pause at all): a pile stagger on a walker keeps counting down while a Good latch reels the mech in.
        [Test]
        public void Review1_AnotherStaggerKeepsRunningDuringAYank()
        {
            var r = Quiet(); var m = r.Mechs[0]; var w = Walker(r, 30f);
            r.hitEnemy(w, 1f, 0, HitKind.Heavy, Grade.Perfect, false, HlTune.PileStun);   // the pile's Perfect
            Assert.IsFalse(w.WinchStun);
            r.firePile(m, Grade.Good);
            Assert.AreEqual(HlTune.PileStun, w.Stag, 1e-5f, "a Good latch writes no stun");
            Click(r); Idle(r, Ticks(8f));
            Assert.AreEqual(HlTune.PileStun - (2 + Ticks(8f)) * Dt, w.Stag, 1e-4f, "it ran through the yank");
        }

        // Review 2: a yanked sniper's fall counts from its perch, even when the knock carries it down.
        [Test]
        public void Review2_AYankedSnipersFallCountsFromThePerch_AFlat60Once()
        {
            var r = PerchedSniperLatched(out var s);
            s.Stag = 0; s.Hp = s.MaxHp = 1000f; float perchY = s.Y;
            r.Mechs[0].WinchNo = 2; r.Mechs[0].WinchLeft = 1;   // the third pulse: it reels home, the longest yank
            Click(r);
            bool sawAirborne = false; int fell = 0;
            for (int i = 0; i < 240; i++)
            {
                Step(r, false);
                if (s.KnockT > 0 && s.Y < perchY - 0.2f) { sawAirborne = true; Assert.GreaterOrEqual(s.FallFrom, perchY - 0.05f, "FallFrom holds the perch height inside the knock"); }
                foreach (var e in r.Events) if (e.Type == HlEv.SniperFell && e.A == s.Id) fell++;
                r.Events.Clear();
            }
            Assert.IsTrue(sawAirborne, "it left the perch inside the yank");
            Assert.AreEqual(1, fell, "one fall");
            Assert.AreEqual(1000f - HlRoster.SniperFallDmg, s.Hp, 0.01f, "exactly 60");
        }

        // Review 10: around the 3 m minimum fall: a yanked sniper that drops 3.2 m takes the flat 60 to the winch pilot; 2.8 m takes nothing.
        [Test]
        public void Review10_AYankFallNearTheThreeMetreMinimum()
        {
            float Fall(float drop, out int credit)
            {
                var r = Quiet(); var m = r.Mechs[0];
                var s = r.SpawnAt(EnemyKind.Sniper, false, m.X + 20f, m.Z); s.Dropping = false; s.Y = r.FloorAt(s.X, s.Z, s.R, m.Y + 1.5f); s.Vy = 0;
                s.Hp = s.MaxHp = 1000f; s.Cd = 999; s.JumpIn = 999; s.Retry = 999; s.Perch = -1;
                s.FallFrom = s.Y + drop; s.YankBy = 1;   // pilot 0 yanked it; it is touching down now
                r.Events.Clear(); Idle(r, 1);
                Assert.AreEqual(0, s.YankBy, "the landing spends the yank");
                credit = s.LastBy;
                return 1000f - s.Hp;
            }
            Assert.AreEqual(HlRoster.SniperFallDmg, Fall(HlRoster.SniperFallMin + 0.2f, out int by), 0.01f);
            Assert.AreEqual(0, by, "credited to the winch pilot");
            Assert.AreEqual(0f, Fall(HlRoster.SniperFallMin - 0.2f, out _), 0.01f, "under 3 m: no fall");
        }

        // Review 7: the wall it hooked is gone: the cable lets go (B 2).
        [Test]
        public void Review7_TheAnchorWallGone_LetsGo_B2()
        {
            var r = Quiet(); var m = r.Mechs[0];
            Assert.IsTrue(FaceAWall(r, out _));
            r.firePile(m, Grade.Good);
            Assert.AreEqual(2, m.WinchOn);
            Assert.IsTrue(r.District.Solid(m.WinchCx, m.WinchCy, m.WinchCz), "the hooked cell is solid");
            var c = r.District.ChunkAtCell(m.WinchCx, m.WinchCy, m.WinchCz); Assert.IsNotNull(c);
            r.District.Break(c); r.Events.Clear();
            bool let = false; int why = -1;
            for (int i = 0; i < 120 && !let; i++) { Step(r, false); foreach (var e in r.Events) if (e.Type == HlEv.WinchRelease) { let = true; why = e.B; } r.Events.Clear(); }
            Assert.IsTrue(let); Assert.AreEqual(2, why);
        }

        // Review 8: the stun flag is set only when the winch wrote the stun (a part that cannot be staggered, carrying a leftover stagger, is not flagged).
        [Test]
        public void Review8_NoWinchStunFlagWhenTheHitWroteNoStun()
        {
            var r = Quiet(); var m = r.Mechs[0]; var w = Walker(r, 20f);
            w.Kind = EnemyKind.Part; w.Stag = 1f;   // Fixed: a Perfect never staggers it
            r.firePile(m, Grade.Perfect);
            Assert.AreEqual(3, First(r, HlEv.WinchHook).B);
            Assert.IsFalse(w.WinchStun); Assert.AreEqual(1f, w.Stag, 1e-5f);
        }

        // Review 10: a drone the Juggernaut lifts lets go of the cable (B 2).
        [Test]
        public void Review10_ADroneLiftedByTheJuggernaut_LetsGo_B2()
        {
            var r = Quiet(); var m = r.Mechs[0]; var d = Drone(r, 25f); Freeze(d);
            r.firePile(m, Grade.Good); r.Events.Clear();
            d.HeldBy = 999;   // in a fist
            Step(r, false);
            Assert.AreEqual(2, First(r, HlEv.WinchRelease).B);
        }

        // GDD-D170 (7) (replaces the review-10 dead-pulse pin): a wall latch with the mech already at its stop lets go at once, the drum lock (B 5).
        [Test]
        public void D170_7_AtItsStopOnAWall_TheDrumLocks_B5()
        {
            var r = Quiet(); var m = r.Mechs[0];
            Assert.IsTrue(FaceAWall(r, out _));
            r.firePile(m, Grade.Good);
            float ex = m.X - m.WinchAx, ez = m.Z - m.WinchAz, l = (float)Math.Sqrt(ex * ex + ez * ez), stop = r.Move.MechRadius + 1f;
            m.X = m.WinchAx + ex / l * stop; m.Z = m.WinchAz + ez / l * stop;   // already at the stop
            r.Events.Clear();
            Click(r);
            Assert.AreEqual(0, Count(r, HlEv.WinchReel)); Assert.AreEqual(5, First(r, HlEv.WinchRelease).B); Assert.AreEqual(0, m.WinchOn);
        }

        // GDD-D170 (7): the same at a walker.
        [Test]
        public void D170_7_AtItsStopOnAWalker_TheDrumLocks_B5()
        {
            var r = Quiet(); var m = r.Mechs[0]; var w = Walker(r, 20f);
            r.firePile(m, Grade.Good);
            Assert.AreEqual(3, m.WinchOn);
            float ex = m.X - w.X, ez = m.Z - w.Z, l = (float)Math.Sqrt(ex * ex + ez * ez), stop = w.R + r.Move.MechRadius + 1f;
            m.X = w.X + ex / l * stop; m.Z = w.Z + ez / l * stop;
            r.Events.Clear();
            Click(r);
            Assert.AreEqual(0, Count(r, HlEv.WinchReel)); Assert.AreEqual(5, First(r, HlEv.WinchRelease).B);
        }

        // GDD-D170 (7): the third pulse on a wall reels the mech all the way to its stop.
        [Test]
        public void D170_7_TheThirdPulseOnAWallReelsTheMechHome()
        {
            var r = Quiet(); var m = r.Mechs[0];
            Assert.IsTrue(FaceAWall(r, out _));
            r.firePile(m, Grade.Good);
            float axw = m.WinchAx, azw = m.WinchAz;
            m.WinchLeft = 1; m.WinchNo = 2;   // the third pulse is next
            r.Events.Clear();
            Click(r);
            float x2 = First(r, HlEv.WinchReel).X2;
            Idle(r, (int)Math.Round(First(r, HlEv.WinchReel).Y2 * FixedClock.Hz));
            Assert.Greater(x2, HlTune.WinchPulseDist, "longer than a pulse");
            Assert.AreEqual(r.Move.MechRadius + 1f, Flat(m.X, m.Z, axw, azw), 0.3f, "home at the wall's stop");
            Assert.AreEqual(0, First(r, HlEv.WinchRelease).B, "spent");
        }

        // GDD-D170 (7): the third pulse on a walker reels the mech to its stop.
        [Test]
        public void D170_7_TheThirdPulseOnAWalkerReelsTheMechHome()
        {
            var r = Quiet(); var m = r.Mechs[0]; var w = Walker(r, 30f);
            r.firePile(m, Grade.Good);
            m.WinchLeft = 1; m.WinchNo = 2;
            r.Events.Clear();
            Click(r);
            Idle(r, (int)Math.Round(First(r, HlEv.WinchReel).Y2 * FixedClock.Hz));
            Assert.AreEqual(w.R + r.Move.MechRadius + 1f, Flat(m.X, m.Z, w.X, w.Z), 0.3f, "home at the walker's stop");
        }

        // GDD-D170 (7), review R-1: only the third pulse reels home: a Miss latch's single pulse on a wall pulls 8 m.
        [Test]
        public void D170_7_AMissLatchsOnePulseOnAWallPulls8Metres()
        {
            var r = Quiet(); var m = r.Mechs[0];
            Assert.IsTrue(FaceAWall(r, out _, 20f));
            r.firePile(m, Grade.Miss);
            Assert.AreEqual(2, m.WinchOn); Assert.AreEqual(1, m.WinchLeft);
            float x0 = m.X, z0 = m.Z;
            r.Events.Clear();
            Click(r);
            Assert.AreEqual(HlTune.WinchPulseDist, First(r, HlEv.WinchReel).X2, 1e-4f);
            Idle(r, Ticks(8f));
            Assert.AreEqual(HlTune.WinchPulseDist, Flat(x0, z0, m.X, m.Z), 0.3f);
        }

        // Review R-2: a walker walking into a reel home: the mech stops at the walker's stop, never in it, never past it.
        [Test]
        public void R2_AWalkerWalkingIntoTheReelIsNeverOverrun()
        {
            var r = Quiet(); var m = r.Mechs[0]; var w = Walker(r, 30f);
            r.firePile(m, Grade.Good);
            m.WinchLeft = 1; m.WinchNo = 2;               // the reel home is next
            float ux = w.X - m.X, uz = w.Z - m.Z, l0 = (float)Math.Sqrt(ux * ux + uz * uz); ux /= l0; uz /= l0;
            float wx0 = w.X, wz0 = w.Z;
            r.Events.Clear();
            Click(r);
            for (int i = 0; i < 90; i++)
            {
                if (i < 40) { w.X -= ux * 10f * Dt; w.Z -= uz * 10f * Dt; }   // it walks at the mech at 10 m/s (moved by hand: its AI is not under test)
                Step(r, false);
                float dx = w.X - m.X, dz = w.Z - m.Z;
                Assert.GreaterOrEqual((float)Math.Sqrt(dx * dx + dz * dz), w.R + r.Move.MechRadius - 0.01f, "never into it, tick " + i);
                Assert.Greater(dx * ux + dz * uz, 0f, "never past it, tick " + i);
            }
            Assert.Greater(Flat(wx0, wz0, w.X, w.Z), 1f, "the walker did walk in");
        }

        // Review N-1: a third pulse late in the 3 s finishes its yank and ends B 0 (never a mid-reel timeout), and never overruns a walker walking in.
        [Test]
        public void N1_ALateThirdPulseFinishesInsideTheLatch_B0()
        {
            var r = Quiet(); var m = r.Mechs[0]; var w = Walker(r, 30f);
            r.firePile(m, Grade.Good);
            m.WinchLeft = 1; m.WinchNo = 2; m.WinchT = 0.3f;   // the reel home is next, with 0.3 s of latch left
            float ux = w.X - m.X, uz = w.Z - m.Z, l0 = (float)Math.Sqrt(ux * ux + uz * uz); ux /= l0; uz /= l0;
            r.Events.Clear();
            Click(r);
            int why = -1;
            for (int i = 0; i < 90; i++)
            {
                if (i < 40) { w.X -= ux * 10f * Dt; w.Z -= uz * 10f * Dt; }
                Step(r, false);
                foreach (var e in r.Events) if (e.Type == HlEv.WinchRelease && why < 0) why = e.B;
                Assert.GreaterOrEqual(Flat(m.X, m.Z, w.X, w.Z), w.R + r.Move.MechRadius - 0.01f, "never into it, tick " + i);
            }
            Assert.AreEqual(0, why, "spent, not a timeout");
        }

        // Review N-1: an overheat mid-yank lets go (B 3) and stops the push at once.
        [Test]
        public void N1_AnOverheatMidYankStopsThePush()
        {
            var r = Quiet(); var m = r.Mechs[0]; var w = Walker(r, 30f);
            r.firePile(m, Grade.Good);
            Click(r); Idle(r, 4);
            Assert.Greater(m.ShoveT, 0f, "mid-yank");
            m.Over = 1f; r.Events.Clear();
            Step(r, false);
            Assert.AreEqual(3, First(r, HlEv.WinchRelease).B);
            Assert.LessOrEqual(m.ShoveT, 0f); Assert.AreEqual(0f, m.Speed, 1e-4f);
            float x0 = m.X, z0 = m.Z; Idle(r, 10);
            Assert.Less(Flat(x0, z0, m.X, m.Z), 0.5f, "no push after the drop");
        }

        // Review R-4: no drum lock while a pulse's own yank runs: a pulse landing at the stop keeps the latch until it ends, then B 5 with pulses left.
        [Test]
        public void R4_NoDrumLockDuringTheYank_ThenB5WithPulsesLeft()
        {
            var r = Quiet(); var m = r.Mechs[0];
            Assert.IsTrue(FaceAWall(r, out _, room: 5f), "a wall with 5 m of level floor before its stop");
            r.firePile(m, Grade.Good);
            float ex = m.X - m.WinchAx, ez = m.Z - m.WinchAz, l = (float)Math.Sqrt(ex * ex + ez * ez), stop = r.Move.MechRadius + 1f;
            m.X = m.WinchAx + ex / l * (stop + 5f); m.Z = m.WinchAz + ez / l * (stop + 5f);   // 5 m of room: pulse 1 lands on the stop
            r.Events.Clear();
            Click(r);
            int n = Ticks(5f);
            Idle(r, n - 1);
            Assert.AreEqual(2, m.WinchOn, "still latched while the yank runs"); Assert.AreEqual(0, Count(r, HlEv.WinchRelease));
            Idle(r, 1);
            Assert.AreEqual(5, First(r, HlEv.WinchRelease).B); Assert.AreEqual(0, m.WinchOn);
        }

        // Review R-4: no drum lock while an outside shove runs.
        [Test]
        public void R4_NoDrumLockDuringAnOutsideShove()
        {
            var r = Quiet(); var m = r.Mechs[0];
            Assert.IsTrue(FaceAWall(r, out _));
            r.firePile(m, Grade.Good);
            float ex = m.X - m.WinchAx, ez = m.Z - m.WinchAz, l = (float)Math.Sqrt(ex * ex + ez * ez), stop = r.Move.MechRadius + 1f;
            m.X = m.WinchAx + ex / l * stop; m.Z = m.WinchAz + ez / l * stop;
            m.ShoveT = 0.3f; m.ShoveX = m.ShoveZ = 0;   // a walker's shove, standing still
            r.Events.Clear();
            Idle(r, 10);
            Assert.AreEqual(2, m.WinchOn, "held while the shove runs");
            Idle(r, 12);
            Assert.AreEqual(5, First(r, HlEv.WinchRelease).B);
        }

        // Review R-5: on a wall 25 m+ out, pulses 1 and 2 pull 8 m each and the third reels the rest of the way.
        [Test]
        public void R5_AFarWall_Pulses8And8ThenHome()
        {
            var r = Quiet(); var m = r.Mechs[0];
            Assert.IsTrue(FaceAWall(r, out _, 25f, 32f), "a wall 25-32 m out");
            r.firePile(m, Grade.Good);
            float axw = m.WinchAx, azw = m.WinchAz;
            r.Events.Clear();
            Click(r); Idle(r, Ticks(8f)); Click(r); Idle(r, Ticks(8f)); Click(r);
            var reels = new System.Collections.Generic.List<HlEvent>(); foreach (var e in r.Events) if (e.Type == HlEv.WinchReel) reels.Add(e);
            Assert.AreEqual(3, reels.Count);
            Assert.AreEqual(HlTune.WinchPulseDist, reels[0].X2, 1e-4f); Assert.AreEqual(HlTune.WinchPulseDist, reels[1].X2, 1e-4f);
            Assert.Greater(reels[2].X2, HlTune.WinchPulseDist * 0.5f, "the rest of the way");
            Idle(r, (int)Math.Round(reels[2].Y2 * FixedClock.Hz));
            Assert.AreEqual(r.Move.MechRadius + 1f, Flat(m.X, m.Z, axw, azw), 0.3f);
        }

        // Review R-6: a mech pull ends dead at its stop: no slide into the 1 m clearance afterwards.
        [Test]
        public void R6_TheMechStopsWhereThePullEnds()
        {
            var r = Quiet(); var m = r.Mechs[0];
            Assert.IsTrue(FaceAWall(r, out _));
            r.firePile(m, Grade.Good);
            float axw = m.WinchAx, azw = m.WinchAz;
            m.WinchLeft = 1; m.WinchNo = 2;
            r.Events.Clear();
            Click(r);
            Idle(r, (int)Math.Round(First(r, HlEv.WinchReel).Y2 * FixedClock.Hz));
            Assert.AreEqual(0f, m.Speed, 1e-4f, "stopped");
            float d0 = Flat(m.X, m.Z, axw, azw);
            Idle(r, 30);
            Assert.AreEqual(d0, Flat(m.X, m.Z, axw, azw), 0.05f, "and stays there");
            Assert.AreEqual(r.Move.MechRadius + 1f, d0, 0.3f);
        }

        // Review 3: a fresh latch starts clean (no yank, buffer, clutch or grace carried over).
        [Test]
        public void Review3_AFreshLatchStartsClean()
        {
            var r = Quiet(); var m = r.Mechs[0]; var d = Drone(r, 25f); Freeze(d);
            m.WinchYankT = 1f; m.WinchQueued = true; m.WinchHeld = true; m.WinchGrace = 1f;
            r.firePile(m, Grade.Good);
            Assert.AreEqual((0f, false, false, 0f), (m.WinchYankT, m.WinchQueued, m.WinchHeld, m.WinchGrace));
        }

        // ================================================================== build follow-ups (game-feel and exploit-hunter build audits)

        // GF-1: aimed low at a perched sniper from the street, the cable latches the sniper, not its own roof edge.
        [Test]
        public void GF1b_TheLaunchLatchesAPerchedSniper_NotItsRoofEdge()
        {
            var r = PerchedSniperLatched(out var s, latch: false); var m = r.Mechs[0];
            // 2026-11-23 (hand-made map): the roof is several 12 m chunks of one building, so the perch chunk's bounds are not the building's edge. The case under
            // test (the line from the street grazes the sniper's own roof edge, a ledge cell) is looked for from the true edge: for each side the first column past the
            // sniper with no floor under its feet, the mech 12 to 26 m past it. The rule asserted below is unchanged.
            float tx = 0, ty = 0, tz = 0, dx = 0, dy = 0, dz = 0, d = 1, wd = 0; bool found = false;
            float[] sx = { -1, 1, 0, 0 }, sz = { 0, 0, -1, 1 };
            for (int side = 0; side < 4 && !found; side++)
            {
                float edge = 0; for (int k = 1; k < 80; k++) { if (!r.District.Solid((int)Math.Floor(s.X + sx[side] * k), (int)Math.Floor(s.Y) - 1, (int)Math.Floor(s.Z + sz[side] * k))) { edge = k; break; } }
                if (edge == 0 || edge > HlTune.WinchLedgeNear) continue;
                foreach (float past in new[] { 12f, 20f, 26f })
                {
                    float far = edge + past, mx = s.X + sx[side] * far, mz = s.Z + sz[side] * far, my = r.FloorAt(mx, mz, HlTune.MechRadius, 1.5f);
                    if (my > 2f || r.Blocked(mx, mz, my, HlTune.MechRadius, HlTune.MechHeight)) continue;
                    m.X = mx; m.Y = my; m.Z = mz;
                    m.Aim = (float)Math.Atan2(s.X - m.X, s.Z - m.Z);
                    m.AimX = ax = s.X; m.AimY = ay = s.Y + 0.3f; m.AimZ = az = s.Z;   // at its feet: the line grazes the roof
                    Raid.Muzzle(m, out tx, out ty, out tz);
                    dx = ax - tx; dy = ay - ty; dz = az - tz; d = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
                    if (r.District.Ray(tx, ty, tz, dx / d, dy / d, dz / d, d + 1f, out int ix, out int iy, out int iz, out wd) && wd < d && iy + 1 >= s.Y - HlTune.WinchLedgeDrop) { found = true; break; }
                }
            }
            Assert.IsTrue(found, "the line bites the roof first (the case under test)");
            r.District.Ray(tx, ty, tz, dx / d, dy / d, dz / d, d + 1f, out int hx, out int hy, out int hz, out _);
            var pc = r.District.Chunks[s.Perch]; var hc = r.District.ChunkAtCell(hx, hy, hz);
            string why = $"wd {wd:0.0} d {d:0.0} hit chunk {hc?.Id} kind {hc?.Kind} hy {hy} perch {pc.Id} maxY {pc.MaxY} sY {s.Y} R {s.R}";
            r.firePile(m, Grade.Good);
            Assert.AreEqual(1, First(r, HlEv.WinchHook).B, "the sniper latched: " + why); Assert.AreEqual(s.Id, m.WinchId);
        }

        // GF-1: a perched sniper is never "home" on its ledge; with the mech under the roof, the pulses carry it off and it falls.
        [Test]
        public void GF1c_APerchedSniperIsNotHomeOnItsLedge_ThePullCarriesItOff()
        {
            var r = PerchedSniperLatched(out var s, close: true); float y0 = s.Y;
            var mm = r.Mechs[0]; string why = $"hd {Flat(mm.X, mm.Z, s.X, s.Z):0.00} dy {s.Y - mm.Y:0.0} R {s.R} ";
            bool fell = false, homeOnLedge = false;
            for (int k = 0; k < 3 && !fell; k++)
            {
                Click(r);
                for (int i = 0; i < 90 && !fell; i++)
                {
                    Step(r, false);
                    foreach (var e in r.Events) { if (e.Type == HlEv.SniperFell && e.A == s.Id) fell = true; if (e.Type == HlEv.WinchRelease && e.B == 5 && s.Perch >= 0) homeOnLedge = true; if (e.Type == HlEv.WinchReel || e.Type == HlEv.WinchRelease) why += e.Type + " B" + e.B + " X2 " + e.X2 + "; "; }
                    r.Events.Clear();
                }
            }
            Assert.IsFalse(homeOnLedge, "no drum lock while it stands on its roof");
            Assert.IsTrue(fell, "it fell: y " + s.Y + " from " + y0 + " " + why);
        }

        // GF-6: the reeled drone keeps none of its speed once the drum locks.
        [Test]
        public void GF6_AReeledTargetStopsWhenTheCableLetsGo()
        {
            var r = Quiet(); var m = r.Mechs[0]; var d = Drone(r, 12f); Freeze(d);
            d.Vx = 20f; d.Vz = -20f;   // momentum from before the latch
            r.firePile(m, Grade.Good);
            Click(r); Idle(r, Ticks(8f) + 1);
            Assert.AreEqual(0, m.WinchOn, "home");
            Assert.AreEqual((0f, 0f, 0f, 0f), (d.Vx, d.Vz, d.KVx, d.KVz));
        }

        static PilotInput InMap(bool heavy) => PilotInput.Make(0, 0, ax, ay, az, (byte)(PilotInput.Netsight | (heavy ? PilotInput.Heavy : 0)));

        // EX-1: clicks in the open map pulse nothing (a press held into the map and released there neither); the latch keeps its clock.
        [Test]
        public void EX1b_InTheMapAClickPulsesNothing_TheLatchKeepsItsClock()
        {
            var r = Quiet(); var m = r.Mechs[0]; var d = Drone(r, 30f); Freeze(d);
            r.firePile(m, Grade.Good); r.Events.Clear();
            Step(r, true);                                   // the clutch in, then Tab
            float t0 = m.WinchT;
            for (int i = 0; i < 6; i++) { r.Queue.Clear(); r.Step(new[] { InMap(i % 2 == 0) }); }
            Assert.AreEqual(0, Count(r, HlEv.WinchReel)); Assert.AreEqual(HlTune.WinchPulses, m.WinchLeft);
            Assert.AreEqual(t0 - 6 * Dt, m.WinchT, 1e-4f, "its clock ran"); Assert.AreEqual(1, m.WinchOn);
        }

        // EX-1: with a full bar, a click in the open map starts no ring (no Miss heavy follows).
        [Test]
        public void EX1c_InTheMapAClickStartsNoRing()
        {
            var r = Quiet(); var m = r.Mechs[0]; Along(m, ClearYaw(r, m, 60f), 20f, out _, out _, out _);
            m.Atb = r.Rules.AtbFill;
            r.Queue.Clear(); r.Step(new[] { InMap(true) }); r.Step(new[] { InMap(false) }); r.Step(new[] { InMap(false) });
            Assert.AreEqual(0, Count(r, HlEv.RingStart)); Assert.AreEqual(0, Count(r, HlEv.WinchHook)); Assert.AreEqual(-1f, m.Ring);
        }

        // EX-2: a partner's pile Perfect on a winch-stunned walker takes the winch flag away (and its stagger runs on through later yanks).
        [Test]
        public void EX2_APileStaggerOverAWinchStun_ClearsTheFlag_AndIsNotPaused()
        {
            var r = Quiet(); var m = r.Mechs[0]; var w = Walker(r, 30f);
            r.firePile(m, Grade.Perfect);
            Assert.IsTrue(w.WinchStun);
            r.hitEnemy(w, 1f, 0, HitKind.Heavy, Grade.Perfect, false, HlTune.PileStun);   // the pile's Perfect writes a new stagger
            Assert.IsFalse(w.WinchStun);
            float stag = w.Stag;
            Click(r); Idle(r, Ticks(8f));
            Assert.AreEqual(stag - (2 + Ticks(8f)) * Dt, w.Stag, 1e-4f, "it ran through the yank");
        }

        // EX-4: a knock that is not the winch's takes the yank's fall credit away.
        [Test]
        public void EX4b_AKnockClearsTheYankCredit()
        {
            var r = Quiet(); var m = r.Mechs[0];
            var s = r.SpawnAt(EnemyKind.Sniper, false, m.X + 20f, m.Z); s.Dropping = false; s.YankBy = 1;
            r.knockBot(s, 1f, 0f, 6f, 0f, 0);
            Assert.AreEqual(0, s.YankBy);
        }

        // ================================================================== review round 3

        // R3-1: a wall taller than a perched sniper's feet, 3 m in front of it, is cover: the cable latches the wall, never the sniper.
        [Test]
        public void R3_1_CoverInFrontOfAPerchedSniperIsNotSkipped()
        {
            var r = PerchedSniperLatched(out var s, latch: false); var m = r.Mechs[0];
            m.Aim = (float)Math.Atan2(s.X - m.X, s.Z - m.Z);
            m.AimX = ax = s.X; m.AimY = ay = s.CentreY; m.AimZ = az = s.Z;
            Raid.Muzzle(m, out float tx, out float ty, out float tz);
            float dx = s.X - tx, dz = s.Z - tz, l = (float)Math.Sqrt(dx * dx + dz * dz);
            float wx = s.X - dx / l * 3f, wz = s.Z - dz / l * 3f;   // 3 m in front of it, on the line
            for (int x = (int)wx - 1; x <= (int)wx + 1; x++)
                for (int z = (int)wz - 1; z <= (int)wz + 1; z++)
                    for (int y = (int)s.Y - 1; y <= (int)(s.Y + s.H + 2); y++) r.District.Grid.Set(x, y, z, 1);
            r.firePile(m, Grade.Good);
            Assert.AreNotEqual(1, First(r, HlEv.WinchHook).B, "the cover stops the cable");
            Assert.AreNotEqual(s.Id, m.WinchId);
        }

        // R3-2: a pile stagger over a winch stun starts the winch lockout: a winch Perfect inside it stuns nothing.
        [Test]
        public void R3_2_APileOverAWinchStunStartsTheLockout()
        {
            var r = Quiet(); var m = r.Mechs[0]; var w = Walker(r, 25f);
            r.firePile(m, Grade.Perfect);
            Assert.IsTrue(w.WinchStun);
            r.hitEnemy(w, 1f, 0, HitKind.Heavy, Grade.Perfect, false, HlTune.PileStun);   // the pile's Perfect
            Assert.IsFalse(w.WinchStun); Assert.AreEqual(HlTune.WinchStunLock, w.WinchLock, 1e-5f, "the lockout starts");
            m.WinchOn = 0; r.Events.Clear();
            r.firePile(m, Grade.Perfect);
            Assert.AreEqual(3, First(r, HlEv.WinchHook).B);
            Assert.AreEqual(0, Count(r, HlEv.Stagger), "no new winch stun"); Assert.IsFalse(w.WinchStun);
        }

        // R3-3: opening the map cancels a held reel press: released in the map, or held through it and released after, it fires nothing.
        [Test]
        public void R3_3_OpeningTheMapCancelsAHeldPress()
        {
            var r = Quiet(); var m = r.Mechs[0]; var d = Drone(r, 30f); Freeze(d);
            r.firePile(m, Grade.Good); r.Events.Clear();
            Step(r, true);                                                          // the clutch in
            r.Queue.Clear(); r.Step(new[] { InMap(true) });                         // Tab, still holding
            Assert.IsFalse(m.WinchHeld, "the map cancels it");
            r.Step(new[] { InMap(false) });                                         // released in the map: nothing
            Step(r, false);                                                         // the map closed
            Step(r, true);                                                          // a fresh press, the clutch in again
            r.Queue.Clear(); r.Step(new[] { InMap(true) });                         // held into the map
            Step(r, true); Step(r, false);                                          // held out of it, released after: nothing
            Assert.AreEqual(0, Count(r, HlEv.WinchReel), "nothing fired");
            Assert.AreEqual(HlTune.WinchPulses, m.WinchLeft);
            Click(r);
            Assert.AreEqual(1, Count(r, HlEv.WinchReel), "a clean click after the map still pulses");
        }

        // ================================================================== determinism

        static ulong Run(bool pulse)
        {
            var r = Quiet(); var m = r.Mechs[0]; var d = Drone(r, 30f);
            r.firePile(m, Grade.Perfect);
            for (int i = 0; i < 60; i++) Step(r, pulse && i % 10 < 3);
            return r.StateHash();
        }

        [Test]
        public void Hash_SameSeedSameHash()
        {
            Assert.AreEqual(Run(true), Run(true));
        }

        [Test]
        public void Hash_APulseChangesTheHash()
        {
            Assert.AreNotEqual(Run(true), Run(false));
        }
    }
}
