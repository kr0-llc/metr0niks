using System;
using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D145 (Proposed, built under ship-first 2026-11-19): riot drones fight as a squad and punish a pilot who stands still (RaidSquad).
    // With the exploit-hunter's plan findings (EX-1 trailing camp window, EX-4 hide on a hit only and floor(n/3), EX-5 zone after 10 s,
    // EX-6 CoverMax and Marked clears cover). One rule per test; every scenario is engine-free and runs the real Raid.Step.
    public class HardlightSquadTests
    {
        // GDD-D265: these tests pin the charge and the Extract prompt; the quiet Uplink ending has its own class (HardlightUplinkEndTests).
        [SetUp] public void OldUplinkEnd() => Raid.QuietUplinkEnd = false;
        [TearDown] public void QuietUplinkEndBack() => Raid.QuietUplinkEnd = true;

        const float Dt = FixedClock.Dt;
        static int Ticks(float s) => (int)Math.Round(s * FixedClock.Hz);


        static bool haveSpot; static (float x, float z) found;
        static bool OpenAt(Raid r, int x, int z) { for (int y = 1; y <= 12; y++) if (r.District.Solid(x, y, z)) return false; return true; }
        // The fight spot as pure map queries, no behaviour run: the first street cell (scanning the slum west to east) with open air over a 44 m square around it and a
        // corner a drone can duck behind (CoverSpot: a spot 24 to 36 m out in the mech's sight with a hidden open spot CoverStep to its side).
        static (float x, float z) Spot(Raid r)
        {
            if (haveSpot) return found;
            var m = r.Mechs[0];
            for (int z = 40; z < RaidGen.D - 40; z += 4)
                for (int x = 40; x < 300; x += 4)
                {
                    bool ok = true;
                    for (int a = -22; a <= 22 && ok; a += 4) for (int c = -22; c <= 22 && ok; c += 4) ok = OpenAt(r, x + a, z + c);
                    if (!ok) continue;
                    m.X = x + 0.5f; m.Z = z + 0.5f; m.Y = r.FloorAt(m.X, m.Z, HlTune.MechRadius, 40);
                    if (m.Y <= 1.5f && CoverSpot(r, m, out _, out _, out _)) { found = (m.X, m.Z); haveSpot = true; return found; }
                }
            Assert.Fail("no clear street crossing with a corner to duck behind on the map");
            return (0, 0);
        }

        static Raid Level(int level = 1)
        {
            var r = new Raid(HlTune.Seed, 1, false, HlTune.Seed, HlTune.MechSpeed, new[] { Loadout.Starter() }, level);
            r.Dev.God = true;   // the rules under test are the drones' moves, not the mech's armour
            var m = r.Mechs[0];
            // 2026-11-23: the spot is read from the map, not hard-coded (every map edit moved the old one): a street crossing, open air (nothing solid 1 to 12 m up) over a 44 m
            // square and a corner to duck behind (map queries only, see Spot).
            var spot = Spot(r);
            m.X = spot.x; m.Z = spot.z;
            m.Y = r.FloorAt(m.X, m.Z, HlTune.MechRadius, 40);
            for (int k = 0; k < m.HistX.Length; k++) { m.HistX[k] = m.X; m.HistZ[k] = m.Z; }
            m.AimX = m.X + 40; m.AimY = m.Y + HlTune.EyeHeight; m.AimZ = m.Z;
            return r;
        }

        static PilotInput Idle(Mech m, byte buttons = 0)
        {
            Raid.Forward(m.Aim, out float fx, out float fz);
            return PilotInput.Make(0, 0, m.X + fx * 40, m.Y + HlTune.EyeHeight, m.Z + fz * 40, buttons);
        }

        // A landed drone `dist` m from the mech at bearing `deg` (0 = +z, 90 = +x), at hover height, ready to fire.
        static Enemy Drone(Raid r, float deg, float dist)
        {
            var m = r.Mechs[0];
            float a = deg * (float)Math.PI / 180f;
            var d = r.SpawnAt(EnemyKind.Drone, false, m.X + (float)Math.Sin(a) * dist, m.Z + (float)Math.Cos(a) * dist);
            d.Dropping = false; d.Vy = 0; d.Y = m.Y + HlTune.DroneHover; d.Hp = d.MaxHp = 9999; d.Cd = 0;
            return d;
        }

        static void NoCamp(Mech m) { m.CampN = 0; m.CampT = 0; }

        static float Bearing(Mech m, Enemy d) => (float)(Math.Atan2(d.X - m.X, d.Z - m.Z) * 180 / Math.PI);

        // The arc the drones cover round the mech: 360 minus the largest gap between neighbouring bearings.
        static float Span(Mech m, List<Enemy> ds)
        {
            var b = new List<float>(); foreach (var d in ds) b.Add((Bearing(m, d) + 360) % 360);
            b.Sort(); float gap = 360 - b[b.Count - 1] + b[0];
            for (int i = 1; i < b.Count; i++) gap = Math.Max(gap, b[i] - b[i - 1]);
            return 360 - gap;
        }

        static bool Sees(Raid r, Mech m, Enemy d) => r.Los(m.X, m.Y + HlTune.EyeHeight, m.Z, d.X, d.Y, d.Z);

        // ---- spread

        [Test]
        public void FourDrones_RoundAStillMech_Span150Degrees_After6s()
        {
            var r = Level(); var m = r.Mechs[0];
            var ds = new List<Enemy>(); foreach (float deg in new[] { -30f, -10f, 10f, 30f }) ds.Add(Drone(r, deg, 30f));   // a clump up the street
            float before = Span(m, ds);
            for (int t = 0; t < Ticks(6f); t++) { r.Step(new[] { Idle(m) }); r.Events.Clear(); }
            Assert.That(Span(m, ds), Is.GreaterThanOrEqualTo(150f), $"spread from {before} degrees");
        }

        // ---- turns

        // Reviewer F1: the starts of wind-ups at one mech are SquadFireGap apart, nobody holds a turn.
        [Test]
        public void NoTwoWindUps_AtOneMech_StartCloserThanSquadFireGap()
        {
            var r = Level(); var m = r.Mechs[0];
            for (int k = 0; k < 4; k++) Drone(r, -30 + k * 20, 28f);
            var tells = new List<int>();
            for (int t = 0; t < Ticks(20f); t++)
            {
                r.Step(new[] { Idle(m) });
                foreach (var e in r.Events) if (e.Type == HlEv.DroneTell) tells.Add(r.Tick);
                r.Events.Clear();
            }
            Assert.That(tells.Count, Is.GreaterThan(8), "the squad fires");
            for (int i = 1; i < tells.Count; i++) Assert.That(tells[i] - tells[i - 1], Is.GreaterThanOrEqualTo(Ticks(HlTune.SquadFireGap)), "tell " + i);
        }

        // Reviewer F1: the spacing never throttles a squad. Four drones at a still mech fire at about their own cadence (one orb per
        // DroneFireEvery x 0.85..1.15 + DroneWindUp each, about 2.15 s), so 20 s brings at least 30 orbs (a one-tell-at-a-time turn gave about 25).
        [Test]
        public void FourDrones_KeepTheirOwnCadence_TheSpacingDoesNotThrottle()
        {
            var r = Level(); var m = r.Mechs[0];
            for (int k = 0; k < 4; k++) Drone(r, -30 + k * 20, 28f);
            int orbs = 0;
            for (int t = 0; t < Ticks(20f); t++)
            {
                NoCamp(m); r.Step(new[] { Idle(m) });
                foreach (var e in r.Events) if (e.Type == HlEv.EnemyShot) orbs++;
                r.Events.Clear();
            }
            Assert.That(orbs, Is.GreaterThanOrEqualTo(30));
        }

        // A burst still fires its second orb, and another drone may tell between its orbs (nothing is held, reviewer F1).
        [Test]
        public void ABurst_FiresItsSecondOrb_AndAnotherDroneMayTellBetween()
        {
            var r = Level(HlTune.DroneBurstFrom); var m = r.Mechs[0];
            var a = Drone(r, -10, 28f); var b = Drone(r, 10, 28f); b.Cd = 999;
            string seq = "";
            for (int t = 0; t < Ticks(6f) && seq.Replace("b", "").Length < 4; t++)
            {
                NoCamp(m); r.Step(new[] { Idle(m) });
                foreach (var e in r.Events)
                {
                    if (e.Type == HlEv.DroneTell && e.A == a.Id) seq += "T";
                    if (e.Type == HlEv.EnemyShot && e.A == a.Id) seq += "S";
                    if (e.Type == HlEv.DroneTell && e.A == b.Id) seq += "b";
                }
                r.Events.Clear();
                if (seq == "TS") b.Cd = 0;
            }
            Assert.AreEqual("TSTS", seq.Replace("b", ""));
            StringAssert.Contains("TSb", seq, "the second drone tells between the burst's orbs");
        }

        // Reviewer F2: a burst drone pushed out of fire range mid-burst drops the burst (full cooldown) and holds nothing; a second drone in
        // range and ready tells within 1.5 s.
        [Test]
        public void ABurstDrone_OutOfRange_DropsItsBurst_AndASecondDroneStillTells()
        {
            var r = Level(HlTune.DroneBurstFrom); var m = r.Mechs[0];
            var a = Drone(r, 0, 28f); var b = Drone(r, -10, 25f); b.Cd = 999;
            bool shot = false;
            for (int t = 0; t < Ticks(4f) && !shot; t++)
            {
                NoCamp(m); r.Step(new[] { Idle(m) });
                foreach (var e in r.Events) if (e.Type == HlEv.EnemyShot && e.A == a.Id) shot = true;
                r.Events.Clear();
            }
            Assert.IsTrue(shot, "the burst's first orb"); Assert.AreEqual(1, a.Burst);
            a.X = m.X; a.Z = m.Z + 55f; a.Vx = a.Vz = 0;   // up the open street, past DroneRange x 1.2 (48.75 m)
            b.Cd = 0; int told = -1;
            for (int t = 0; t < Ticks(1.5f) && told < 0; t++)
            {
                NoCamp(m); a.Z = m.Z + 55f; r.Step(new[] { Idle(m) });
                foreach (var e in r.Events) if (e.Type == HlEv.DroneTell && e.A == b.Id) told = t;
                r.Events.Clear();
            }
            Assert.AreEqual(0, a.Burst, "out of range: the burst is off");
            Assert.That(a.Cd, Is.GreaterThan(HlTune.DroneBurstGap), "and the full cooldown runs");
            Assert.That(told, Is.GreaterThanOrEqualTo(0), "the second drone tells");
        }

        // ---- cover and peek

        // A spot 24 to 36 m from the mech, open air at drone height and in the mech's sight, with a hidden open spot CoverStep to one side
        // (what seekCover looks for): searched on the district, so the test does not hang on one street's shape.
        static bool CoverSpot(Raid r, Mech m, out float x, out float z, out float deg)
        {
            float ey = m.Y + HlTune.EyeHeight, y = m.Y + HlTune.DroneHover;
            for (deg = 0; deg < 360; deg += 5)
                for (float dist = 24; dist <= 36; dist += 2)
                {
                    float a = deg * (float)Math.PI / 180f; x = m.X + (float)Math.Sin(a) * dist; z = m.Z + (float)Math.Cos(a) * dist;
                    if (r.DroneSolid(x, y, z, HlTune.DroneRadius) || !r.Los(m.X, ey, m.Z, x, y, z)) continue;
                    float ux = (float)Math.Sin(a), uz = (float)Math.Cos(a);
                    foreach (float s in new[] { 1f, -1f })
                    {
                        float cx = x - uz * s * HlTune.CoverStep, cz = z + ux * s * HlTune.CoverStep;
                        if (!r.DroneSolid(cx, y, cz, HlTune.DroneRadius) && !r.Los(m.X, ey, m.Z, cx, y, cz)) return true;
                    }
                }
            x = z = deg = 0; return false;
        }

        // Three drones at the mech (floor(3/3) = 1 may hide); the one by a corner is shot. Ticks from the hit to its ducking (SquadMove B 1),
        // to its losing sight of the mech's eye, to its next orb.
        static void ShotDrone(out Raid r, out Enemy d, out int hidAt, out int firedAt, out int coverAt)
        {
            r = Level(); var m = r.Mechs[0];
            Assert.IsTrue(CoverSpot(r, m, out float x, out float z, out float deg), "a corner near the crossing");
            d = r.SpawnAt(EnemyKind.Drone, false, x, z); d.Dropping = false; d.Vy = 0; d.Y = m.Y + HlTune.DroneHover; d.Hp = d.MaxHp = 9999; d.Cd = 1f;   // it fired a moment ago (not winding up at its think)
            Drone(r, deg - 30, 30f); Drone(r, deg + 30, 30f);
            d.SqHp = d.Hp;
            r.hitEnemy(d, 10, 0, HitKind.Light, Grade.None);
            hidAt = firedAt = coverAt = -1; int t0 = r.Tick;
            for (int t = 0; t < Ticks(8f) && firedAt < 0; t++)
            {
                NoCamp(m); r.Step(new[] { Idle(m) });
                foreach (var e in r.Events)
                {
                    if (e.Type == HlEv.SquadMove && e.A == d.Id && e.B == 1 && coverAt < 0) coverAt = r.Tick - t0;
                    if (e.Type == HlEv.EnemyShot && e.A == d.Id && hidAt >= 0) firedAt = r.Tick - t0;
                }
                r.Events.Clear();
                if (hidAt < 0 && coverAt >= 0 && !Sees(r, m, d)) hidAt = r.Tick - t0;
            }
        }

        [Test]
        public void AShotDrone_LosesSightOfTheMech_Within1Point2s_OfItsThink_AndFiresAgainWithin5s()
        {
            ShotDrone(out _, out _, out int hid, out int fired, out int cover);
            Assert.That(cover, Is.InRange(1, Ticks(HlTune.SquadThink) + 1), "it ducks at its next think");
            Assert.That(hid, Is.InRange(0, cover + Ticks(1.2f)), "out of the mech's sight within 1.2 s of ducking");
            Assert.That(fired, Is.InRange(0, Ticks(5f)), "and fires again within 5 s");
        }

        [Test]
        public void AimingAlone_NeverSendsADroneToCover()   // EX-4
        {
            var r = Level(); var m = r.Mechs[0];
            var d = Drone(r, 0, 30f); Drone(r, -25, 30f); Drone(r, 25, 30f);
            for (int t = 0; t < Ticks(4f); t++)
            {
                NoCamp(m);
                r.Step(new[] { PilotInput.Make(0, 0, d.X, d.Y, d.Z, 0) });   // the crosshair on it, the trigger not pulled
                foreach (var e in r.Events) Assert.IsFalse(e.Type == HlEv.SquadMove && e.B == 1, "no cover without a hit");
                r.Events.Clear();
            }
        }

        [Test]
        public void AtMostAThirdOfASquad_HidesAtOnce()   // EX-4
        {
            var r = Level(); var m = r.Mechs[0];
            var ds = new List<Enemy>(); for (int k = 0; k < 7; k++) ds.Add(Drone(r, k < 4 ? -30 + k * 20 : 150 + (k - 4) * 30, 30f));   // up and down the street
            int most = 0, ever = 0;
            for (int t = 0; t < Ticks(10f); t++)
            {
                NoCamp(m);
                if (t % 10 == 0) foreach (var d in ds) r.hitEnemy(d, 1, 0, HitKind.Light, Grade.None);
                r.Step(new[] { Idle(m) }); r.Events.Clear();
                int hidden = 0; foreach (var d in ds) if (d.Sq == 1) hidden++;
                most = Math.Max(most, hidden); ever += hidden;
            }
            Assert.That(ever, Is.GreaterThan(0), "some hide");
            Assert.That(most, Is.LessThanOrEqualTo(7 / HlTune.CoverShare));
        }

        [Test]
        public void ASquadOfTwo_NeverHides() => Assert.AreEqual(0, 2 / HlTune.CoverShare);

        [Test]
        public void AMarkedDrone_NeverHides_AndMarkingClearsCover()   // EX-6
        {
            var r = Level(); var m = r.Mechs[0];
            Assert.IsTrue(CoverSpot(r, m, out float x, out float z, out float deg));
            var a = r.SpawnAt(EnemyKind.Drone, false, x, z); a.Dropping = false; a.Vy = 0; a.Y = m.Y + HlTune.DroneHover; a.Hp = a.MaxHp = 9999; a.SqHp = a.Hp;
            Drone(r, deg - 30, 30f); Drone(r, deg + 30, 30f);
            r.hitEnemy(a, 10, 0, HitKind.Light, Grade.None);
            for (int t = 0; t < Ticks(1f) && a.Sq != 1; t++) { NoCamp(m); r.Step(new[] { Idle(m) }); }
            Assert.AreEqual(1, a.Sq, "in cover");
            a.Marked = true;
            NoCamp(m); r.Step(new[] { Idle(m) });
            Assert.AreNotEqual(1, a.Sq, "out of cover at once");
            for (int t = 0; t < Ticks(6f); t++)
            {
                if (t % 20 == 0) r.hitEnemy(a, 10, 0, HitKind.Light, Grade.None);
                NoCamp(m); r.Step(new[] { Idle(m) }); Assert.AreNotEqual(1, a.Sq, "a Marked drone never hides");
            }
        }

        [Test]
        public void CoverAndPeek_EndWithinCoverMax_ThenTheCooldownRuns()   // EX-4, EX-6
        {
            ShotDrone(out var r, out var d, out _, out _, out int cover);
            Assert.That(cover, Is.GreaterThan(0));
            var r2 = Level(); var m2 = r2.Mechs[0];
            Assert.IsTrue(CoverSpot(r2, m2, out float x, out float z, out float deg));
            var a = r2.SpawnAt(EnemyKind.Drone, false, x, z); a.Dropping = false; a.Vy = 0; a.Y = m2.Y + HlTune.DroneHover; a.Hp = a.MaxHp = 9999; a.SqHp = a.Hp;
            Drone(r2, deg - 30, 30f); Drone(r2, deg + 30, 30f);
            r2.hitEnemy(a, 10, 0, HitKind.Light, Grade.None);
            int inCover = 0;
            for (int t = 0; t < Ticks(6f); t++)
            {
                NoCamp(m2); r2.Step(new[] { Idle(m2) });
                if (a.Sq == 1 || a.Sq == 2) inCover++; else if (inCover > 0) break;
            }
            Assert.That(inCover, Is.InRange(1, Ticks(HlTune.CoverMax) + 1));
            Assert.That(a.CoverCd, Is.GreaterThan(HlTune.CoverCd - 0.1f), "the cooldown starts as the peek ends");
        }

        [Test]
        public void ASquadHuntingACampingPilot_NeverHides()   // EX-4
        {
            var r = Level(); var m = r.Mechs[0];
            var ds = new List<Enemy>(); for (int k = 0; k < 6; k++) ds.Add(Drone(r, k < 3 ? -25 + k * 25 : 155 + (k - 3) * 25, 30f));
            for (int t = 0; t < Ticks(HlTune.CampAfter + 0.5f); t++) r.Step(new[] { Idle(m) });
            Assert.IsTrue(m.Camping);
            for (int t = 0; t < Ticks(4f); t++)
            {
                if (t % 10 == 0) foreach (var d in ds) r.hitEnemy(d, 1, 0, HitKind.Light, Grade.None);
                r.Step(new[] { Idle(m) });
                foreach (var d in ds) Assert.AreNotEqual(1, d.Sq);
            }
        }

        [Test]
        public void SightRaysPerDecision_AtMost4()
        {
            var r = Level(); var m = r.Mechs[0];
            var ds = new List<Enemy>(); for (int k = 0; k < 9; k++) ds.Add(Drone(r, k < 5 ? -30 + k * 15 : 150 + (k - 5) * 20, 25f + k));
            for (int t = 0; t < Ticks(12f); t++)
            {
                NoCamp(m);
                if (t % 7 == 0) foreach (var d in ds) r.hitEnemy(d, 1, 0, HitKind.Light, Grade.None);
                r.Step(new[] { Idle(m) }); r.Events.Clear();
            }
            Assert.That(r.SquadRaysPeak, Is.InRange(1, HlTune.SquadRays));
        }

        // ---- camping (EX-1, EX-5)

        [Test]
        public void AStillPilot_CampsAfter5s()
        {
            var r = Level(); var m = r.Mechs[0]; int at = -1;
            for (int t = 0; t < Ticks(8f) && at < 0; t++)
            {
                r.Step(new[] { Idle(m) });
                foreach (var e in r.Events) if (e.Type == HlEv.Camping && e.B == 1) at = r.Tick;
                r.Events.Clear();
            }
            Assert.That(at * Dt, Is.InRange(HlTune.CampAfter - HlTune.StillSample, HlTune.CampAfter + 2 * HlTune.StillSample));
            Assert.IsTrue(r.IsCamping(m));
        }

        [Test]
        public void StillFor6s_ADroneSitsWithin45Degrees_OfBehindTheAim()
        {
            var r = Level(); var m = r.Mechs[0];
            var ds = new List<Enemy>(); foreach (float deg in new[] { -30f, -10f, 10f, 30f }) ds.Add(Drone(r, deg, 30f));   // all up the street, the aim east (+x): behind is west
            int flank = 0;
            for (int t = 0; t < Ticks(HlTune.CampAfter + 5f); t++)
            {
                r.Step(new[] { Idle(m) });
                foreach (var e in r.Events) if (e.Type == HlEv.SquadMove && e.B == 3) flank++;
                r.Events.Clear();
            }
            Assert.That(flank, Is.GreaterThan(0), "a drone takes the flank slot");
            float back = (float)(m.Aim * 180 / Math.PI) + 180, best = 999;
            foreach (var d in ds) { float o = Math.Abs(((Bearing(m, d) - back) % 360 + 540) % 360 - 180); best = Math.Min(best, o); }
            Assert.That(best, Is.LessThanOrEqualTo(45f));
        }

        // GDD-D157 (1): the circle is 9 m. A dash (about 10.4 m here) no longer fits inside it, so dashing back and forth every 2.5 s now leaves the
        // circle and is not camping (D145's "a dash-hop inside the circle does not reset" holds only for a hop shorter than CampBox; flagged for kr0).
        [Test]
        public void ADashHopBackAndForth_SpansMoreThanTheNineMetreCircle()   // EX-1, re-read at GDD-D157
        {
            var r = Level(); var m = r.Mechs[0];
            bool hopped = false; float lo = m.X, hi = m.X;
            for (int t = 0; t < Ticks(12f); t++)
            {
                byte b = 0; float mx = 0;
                int ph = t % Ticks(2.5f);
                if (ph < 2) { b = PilotInput.Dash; mx = (t / Ticks(2.5f)) % 2 == 0 ? 1 : -1; }   // a dash every 2.5 s, back and forth
                var i = Idle(m, b); i = PilotInput.Make(mx, 0, i.AimXf, i.AimYf, i.AimZf, b);
                r.Step(new[] { i }); r.Events.Clear();
                if (m.DashT > 0) hopped = true;
                lo = Math.Min(lo, m.X); hi = Math.Max(hi, m.X);
            }
            Assert.IsTrue(hopped, "it dashed");
            Assert.Greater(hi - lo, HlTune.CampBox, "a dash is longer than the circle");
            Assert.IsFalse(m.Camping, "so the hops leave it");
        }

        // Strafes a circle of `diameter` round the crossing for `seconds` (the tangent, steered back onto the circle); true when it camped at any point.
        static bool Circle(float diameter, float seconds, out float across)
        {
            var r = Level(); var m = r.Mechs[0]; float cx = m.X, cz = m.Z, R = diameter * 0.5f; bool camped = false; across = 0;
            m.X = cx + R; m.Y = r.FloorAt(m.X, m.Z, HlTune.MechRadius, 40);
            for (int k = 0; k < m.HistX.Length; k++) { m.HistX[k] = m.X; m.HistZ[k] = m.Z; }
            for (int t = 0; t < Ticks(seconds); t++)
            {
                float dx = m.X - cx, dz = m.Z - cz, d = (float)Math.Sqrt(dx * dx + dz * dz) + 1e-4f;
                float ux = -dz / d + (R - d) / R * dx / d, uz = dx / d + (R - d) / R * dz / d;   // round, and back onto the circle
                float l = (float)Math.Sqrt(ux * ux + uz * uz); if (l > 1f) { ux /= l; uz /= l; }
                var i = Idle(m); i = PilotInput.Make(ux, uz, i.AimXf, i.AimYf, i.AimZf, 0);
                r.Step(new[] { i }); r.Events.Clear();
                camped |= m.Camping; across = Math.Max(across, 2f * d);
            }
            return camped;
        }

        [Test]
        public void StrafingRoundATwelveMetreCircle_IsNotCamping_RoundAnEightIs()   // GDD-D157 (1), GF-6 and QA-1
        {
            Assert.IsFalse(Circle(12f, 15f, out float wide), "strafing round a fight 12 m across never camps");
            Assert.GreaterOrEqual(wide, 11f, "it kept to the circle");
            Assert.IsTrue(Circle(8f, 15f, out float narrow), "circling an 8 m patch camps");
            Assert.LessOrEqual(narrow, 9f);
        }

        [Test]
        public void APilotOnTheMove_NeverCamps_ThenCampsOnceItStops()   // EX-1: CampBox is a radius round where it stands, so pacing a 28 m strip camps too
        {
            var r = Level(); var m = r.Mechs[0]; int stop = -1;
            for (int t = 0; t < Ticks(10f); t++)
            {
                bool walk = t < Ticks(3.5f);   // 28 m west along the cross street, then it stands
                var i = Idle(m); i = PilotInput.Make(walk ? -1 : 0, 0, i.AimXf, i.AimYf, i.AimZf, 0);
                r.Step(new[] { i }); r.Events.Clear();
                if (walk) Assert.IsFalse(m.Camping, "moving, t " + t);
                else if (m.Camping && stop < 0) stop = t - Ticks(3.5f);
            }
            Assert.That(stop * Dt, Is.InRange(HlTune.CampAfter - 2.5f, HlTune.CampAfter + 0.5f), "camping about CampAfter after it stopped (the end of the walk is inside the box)");
        }

        // EX-5 (reviewer F10: a behaviour test): a mech holding the charging zone is not camping after 8 s, and is by 11 s.
        [Test]
        public void InTheChargingZone_NotCampingAt8s_CampingBy11s()
        {
            var r = new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1);
            r.Dev.God = true; r.Dev.Freeze = true;
            r.DevSpliceRelays(); r.DevJumpWave(4); r.Queue.Clear(); r.Held.Clear(); r.ClearEnemies(); r.Events.Clear();
            var m = r.Mechs[0];
            r.Step(new[] { Idle(m) });
            r.DevTeleport(m, r.ExtractX, r.ExtractZ);
            for (int t = 0; t < 2 * 60; t++) { r.Step(new[] { Idle(m).WithUse(true) }); r.Events.Clear(); }   // activate the uplink
            r.Queue.Clear(); r.ClearEnemies();
            r.Step(new[] { Idle(m) }); r.Events.Clear();
            Assert.IsTrue(r.Charging, "the charge runs"); Assert.IsTrue(r.InZone(m), "in the zone");
            NoCamp(m); m.Camping = false;
            for (int t = 0; t < Ticks(8f); t++) { r.Step(new[] { Idle(m) }); r.Events.Clear(); }
            Assert.IsTrue(r.Charging && r.InZone(m)); Assert.IsFalse(m.Camping, "8 s in the zone");
            for (int t = 0; t < Ticks(3f); t++) { r.Step(new[] { Idle(m) }); r.Events.Clear(); }
            Assert.IsTrue(r.InZone(m)); Assert.IsTrue(m.Camping, "11 s in the zone");
        }

        // GDD-D267: no brace, so standing still in the Netsight map camps like anywhere else.
        [Test]
        public void StillInTheNetsightMap_Camps()
        {
            var r = Level(); var m = r.Mechs[0]; r.Dev.InfBandwidth = true;
            for (int t = 0; t < Ticks(8f); t++) { r.Step(new[] { Idle(m, PilotInput.Netsight) }); r.Events.Clear(); }
            Assert.IsTrue(m.InMap); Assert.IsTrue(m.Camping);
        }

        // Reviewer F10: the Convoy truck is a hunt target but never camps (never sampled, IsCamping false), however long it stands.
        [Test]
        public void TheConvoyTruck_NeverCamps()
        {
            var r = new Raid(RaidSpec.Convoy(2), 4, 1, true, 4); r.Dev.God = true;
            for (int t = 0; t < Ticks(12f); t++)
            {
                r.Step(new[] { Idle(r.Mechs[0]) });
                foreach (var e in r.Events) Assert.IsFalse(e.Type == HlEv.Camping && e.A < 0, "no camping event for the truck");
                r.Events.Clear();
            }
            Assert.IsNotNull(r.TruckMech); Assert.IsFalse(r.TruckMech.Camping); Assert.IsFalse(r.IsCamping(r.TruckMech));
        }

        [Test]
        public void TheCampNumbers()
        {
            Assert.AreEqual(12f, HlTune.CampWindow); Assert.AreEqual(9f, HlTune.CampBox); Assert.AreEqual(5f, HlTune.CampAfter);   // GDD-D157 (1): CampBox 9 m (was 14)
            Assert.AreEqual(0.2f, HlTune.SquadFireGap); Assert.AreEqual(4, HlTune.SquadRays); Assert.AreEqual(0.5f, HlTune.SquadThink);
            Assert.AreEqual(3f, HlTune.CoverMax); Assert.AreEqual(4f, HlTune.CoverCd);
        }

        [Test]
        public void TheOrbs_AreUnchanged()
        {
            Assert.AreEqual(1.7f, HlTune.DroneFireEvery); Assert.AreEqual(10f, HlTune.DroneShotSpeed); Assert.AreEqual(7f, HlTune.DroneShotDmg); Assert.AreEqual(0.45f, HlTune.DroneWindUp);
        }

        // ---- determinism

        static ulong Run(int seed)
        {
            var r = new Raid(seed, 1, true, HlTune.Seed, HlTune.MechSpeed, new[] { Loadout.Starter() }, 3);
            var ap = new HlAutopilot(0);
            for (int t = 0; t < Ticks(60f) && r.State == RaidState.Playing; t++) { r.Step(new[] { ap.Next(r) }); r.Events.Clear(); }
            return r.StateHash();
        }

        [Test]
        public void SameSeedTwice_SameHash() => Assert.AreEqual(Run(5), Run(5));

        // Reviewer F10: two pilots, one camping and one moving, with the level-3 boss down and its drones called: the same seed twice, the same hash.
        static ulong RunPair(int seed)
        {
            var r = new Raid(seed, 2, true, HlTune.Seed, HlTune.MechSpeed, new[] { Loadout.Starter(), Loadout.Starter() }, 3);
            r.Dev.God = true; r.DevJumpWave(5);
            var ap = new HlAutopilot(0); bool camped = false;
            for (int t = 0; t < Ticks(40f) && r.State == RaidState.Playing; t++)
            {
                var b = r.Mechs[1]; camped |= b.Camping;
                Raid.Forward(b.Aim, out float fx, out float fz);
                r.Step(new[] { ap.Next(r), PilotInput.Make(0, 0, b.X + fx * 40, b.Y + HlTune.EyeHeight, b.Z + fz * 40, PilotInput.Fire) });   // pilot 2 stands and fires
                r.Events.Clear();
            }
            Assert.IsTrue(camped || r.Mechs[1].Dead, "pilot 2 camps");   // camped during the run: a late Bulwark bash may shove it off its spot (seen after the drone orb falloff, kr0 2026-12-01)
            return r.StateHash();
        }

        [Test]
        public void TwoPilots_OneCamping_BossCalling_SameSeedTwice_SameHash() => Assert.AreEqual(RunPair(4), RunPair(4));
    }
}
