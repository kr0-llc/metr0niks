using System.Collections.Generic;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // Undercity polish round P1 (2026-11-30, BOARD.md; the deep playtest's DP-1: op 1's drones rode roofs 20 to 31 m up, out of frame). The GDD's
    // riot drone hovers at 8 m. Step 2, the hover cap (RaidEnemies.hoverCap): a drone within its fire reach (DroneRange x 1.2) of its target flies
    // at most HlTune.DroneHoverMax (12 m) over the target's floor, and a drone over a roof too high for that flies off it toward the target.
    // Step 3, GDD-D226 (Accepted, kr0 2026-11-30): at alert 1 (except (5)) the approach trickle waits for the first splice and keeps 1 alive until
    // the second; a relay posts 1 drone and sends 1 response alive, 2 a mission; a response's first landing sends far older roster units home;
    // every enemy hits for x0.75; at the activation (every alert) roster units 160 m from every mech lift off (QA-3). GDD-D227 is in HardlightLiberationTests.
    public class HardlightUplinkEaseTests
    {
        const int Hz = FixedClock.Hz;

        // On the relay-0 leg (the insertion to Relays[0], where the playtest's drones rode the roofs): the first spot on that line a mech stands on,
        // at street level, with a flat roof at least 20 m above it 14 to 30 m away (inside the drone's reach).
        static bool FindRoofBy(Raid r, out float sx, out float sz, out float rx, out float rz, out float roof)
        {
            var g = r.District.Grid; float top = g.H; var m0 = r.Mechs[0]; var rel = r.Relays[0];
            float x0 = m0.X, z0 = m0.Z, lx = rel.X - x0, lz = rel.Z - z0, len = (float)System.Math.Sqrt(lx * lx + lz * lz), f0 = r.FloorAt(x0, z0, HlTune.MechRadius, top);
            for (float t = 0; t <= len; t += 4f)
            {
                float x = x0 + lx / len * t, z = z0 + lz / len * t, fs = r.FloorAt(x, z, HlTune.MechRadius, top);
                if (fs > f0 + 2f || r.Nav.NodeAt(x, fs, z) < 0) continue;
                for (int a = 0; a < 8; a++)
                    for (float d = 14f; d <= 30f; d += 4f)
                    {
                        float ux = a == 0 ? 1 : a == 1 ? -1 : a == 2 || a == 3 ? 0 : a < 6 ? 0.7071f : -0.7071f;
                        float uz = a == 2 ? 1 : a == 3 ? -1 : a < 2 ? 0 : a == 4 || a == 6 ? 0.7071f : -0.7071f;
                        float qx = x + ux * d, qz = z + uz * d, fr = r.FloorAt(qx, qz, 2f, top);
                        if (fr < fs + 20f || fr > fs + 40f) continue;
                        if (r.FloorAt(qx, qz, 0.5f, top) != fr) continue;   // a flat roof, not an edge
                        sx = x; sz = z; rx = qx; rz = qz; roof = fr; return true;
                    }
            }
            sx = sz = rx = rz = roof = 0; return false;
        }

        static Raid Setup(out Enemy d, out float floor, out float roof)
        {
            var r = new Raid(HlTune.Seed, 1, false);
            Assert.Greater(r.Relays.Count, 0, "the Undercity lists its relays");
            r.Dev.God = true; r.Queue.Clear(); r.ClearEnemies(); r.Events.Clear();
            Assert.IsTrue(FindRoofBy(r, out float sx, out float sz, out float rx, out float rz, out roof), "a street spot on the relay-0 leg with a high roof beside it");
            var m = r.Mechs[0];
            m.X = sx; m.Z = sz; m.Y = r.FloorAt(sx, sz, HlTune.MechRadius, r.District.Grid.H); m.Vx = m.Vy = m.Vz = 0; m.Grounded = true;
            for (int k = 0; k < m.HistX.Length; k++) { m.HistX[k] = m.X; m.HistZ[k] = m.Z; }
            floor = m.Y;
            d = r.SpawnAt(EnemyKind.Drone, false, rx, rz);
            d.Dropping = false; d.Y = roof + 4f; d.Vy = 0;
            return r;
        }

        static void Run(Raid r, int ticks, System.Action each = null)
        {
            var inp = new PilotInput[1];
            for (int t = 0; t < ticks && r.State == RaidState.Playing; t++) { r.Step(inp); r.Events.Clear(); each?.Invoke(); }
        }

        [Test]
        public void HoverCap_IsTwelveMetres_OverTheHoverOfEight()
        {
            Assert.AreEqual(8f, HlTune.DroneHover);
            Assert.AreEqual(12f, HlTune.DroneHoverMax);
        }

        [Test]
        public void ADroneInReach_OverARoofTooHigh_LeavesTheRoof()
        {
            var r = Setup(out var d, out float floor, out float roof);
            Assert.Greater(roof - floor, HlTune.DroneHoverMax, "the roof is above the cap");
            var log = new System.Text.StringBuilder(); int t = 0; var m = r.Mechs[0];
            Run(r, 8 * Hz, () => { if (t++ % 30 == 0) log.Append($"[{d.X:0.0},{d.Y:0.0},{d.Z:0.0} f{r.FloorAt(d.X, d.Z, 1f, d.Y)} sq{d.Sq} w{d.Wind:0.0}] "); });
            TestContext.Out.WriteLine($"mech {m.X},{m.Y},{m.Z} roof {roof} " + log);
            Assert.IsTrue(d.Alive, log.ToString());
            Assert.Less(r.FloorAt(d.X, d.Z, 1f, d.Y), roof - 1f, "the drone flew off the roof instead of riding it " + log);
        }

        [Test]
        public void ADroneInReach_FliesNoMoreThanTheCap_OverItsTargetsFloor()
        {
            var r = Setup(out var d, out float floor, out _);
            var log = new System.Text.StringBuilder(); int t = 0; var m = r.Mechs[0];
            System.Action trace = () => { if (t++ % 30 == 0) log.Append($"[{d.X:0.0},{d.Y:0.0},{d.Z:0.0} f{r.FloorAt(d.X, d.Z, 1f, d.Y)} sq{d.Sq} w{d.Wind:0.0}] "); };
            Run(r, 10 * Hz, trace);
            float worst = 0f;
            Run(r, 6 * Hz, () => { trace(); float h = d.Y - floor; if (h > worst) worst = h; });   // once off the roof
            Assert.IsTrue(d.Alive);
            Assert.LessOrEqual(worst, HlTune.DroneHoverMax + 0.5f, $"an engaged drone stays in frame: at most DroneHoverMax over the mech's floor (mech {m.X},{m.Y},{m.Z}) " + log);
            Assert.GreaterOrEqual(d.Y - floor, HlTune.DroneHover - 1f, "... and still hovers at about DroneHover");
        }
        // ---- GDD-D226

        static Raid Uplink(int alert) { var r = new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, alert); r.Dev.God = true; r.Dev.Freeze = true; return r; }
        static int ApproachTrickle(Raid r) { int n = 0; foreach (var e in r.Enemies) if (e.Alive && e.Trickle && !e.Crack && !e.Relay && e.Vault < 0) n++; return n; }
        static int MaxTrickle(Raid r, float sec) { int m = 0; Run(r, (int)(sec * Hz), () => { int n = ApproachTrickle(r); if (n > m) m = n; }); return m; }

        [Test]
        public void D226_1_Alert1_NoApproachTrickleBeforeTheFirstSplice()
        {
            var r = Uplink(1);
            Assert.AreEqual(0, MaxTrickle(r, 60f), "no approach trickle in the first minute with no splice");
        }

        [Test]
        public void D226_1_Alert1_AtMostOneTrickleAlive_UntilTheSecondSplice()
        {
            var r = Uplink(1); Run(r, Hz);
            r.DevSpliceRelay(0);
            int m = MaxTrickle(r, 60f);
            Assert.AreEqual(1, m, "after the first splice the trickle comes, one alive at most");
        }

        [Test]
        public void D226_1_Alert2_TheTrickleIsAsBefore()
        {
            var r = Uplink(2);
            Assert.AreEqual(2, MaxTrickle(r, 60f), "alert 2: from the grace on, ApproachCap alive, no splice needed");
        }

        static int PostedDrones(int alert)
        {
            var r = Uplink(alert); Run(r, 2);
            var rel = r.Relays[0]; var m = r.Mechs[0];
            r.DevTeleport(m, rel.X + RelayTune.PostR - 10f, rel.Z);
            if (!rel.Posted) r.DevTeleport(m, rel.X - (RelayTune.PostR - 10f), rel.Z);
            Run(r, 30);
            Assert.IsTrue(rel.Posted, "the guards took their posts");
            int n = 0; foreach (var e in r.Enemies) if (e.Alive && e.Relay && e.RelayOf == 0 && e.Site >= 0 && e.Kind == EnemyKind.Drone) n++;
            return n;
        }

        [Test] public void D226_2_ARelayPostsOneDrone_AtAlert1() => Assert.AreEqual(1, PostedDrones(1));
        [Test] public void D226_2_ARelayPostsTwoDrones_AtAlert2() => Assert.AreEqual(2, PostedDrones(2));

        [Test]
        public void D226_2_Alert1_TheRelayCapsAre1AliveAnd2AMission()
        {
            Assert.AreEqual(1, RelayTune.DronesEase); Assert.AreEqual(1, RelayTune.RespAliveEase); Assert.AreEqual(2, RelayTune.ResponseRaidEase);
            Assert.AreEqual(2, RelayTune.Drones); Assert.AreEqual(4, RelayTune.ResponseRaid);
        }

        [Test]
        public void D226_3_AResponseLanding_SendsFarRosterUnitsHome_KeepsTheNearOneAndTheCarrier_AndPaysNothing()
        {
            var r = Uplink(1);
            Run(r, 20 * Hz);   // wave 1's roster lands at the drop (frozen in place)
            var roster = new List<Enemy>(); foreach (var e in r.Enemies) if (e.Alive && !e.Dropping && !e.Trickle && !e.Crack && e.RespOf < 0) roster.Add(e);
            Assert.GreaterOrEqual(roster.Count, 3, "wave 1's roster stands");
            var m = r.Mechs[0]; var near = roster[0];
            r.DevTeleport(m, near.X + 10f, near.Z);
            for (int k = 0; k < 2; k++)   // two more roster-like units (plain, not trickle) far off the mech
            {
                var x = r.SpawnAt(k == 0 ? EnemyKind.Walker : EnemyKind.Drone, false, m.X + 90f, m.Z + 10f * k);
                x.Dropping = false; roster.Add(x);
            }
            Enemy carrier = null; var far = new List<Enemy>();
            foreach (var e in roster) if (e != near && (e.X - m.X) * (e.X - m.X) + (e.Z - m.Z) * (e.Z - m.Z) > 46f * 46f) { if (carrier == null) carrier = e; else far.Add(e); }
            string at = ""; foreach (var e in roster) at += $" {e.Kind}@{System.Math.Sqrt((e.X - m.X) * (e.X - m.X) + (e.Z - m.Z) * (e.Z - m.Z)):0}";
            Assert.IsNotNull(carrier, "a far unit to carry the crate:" + at); Assert.Greater(far.Count, 0, "far units:" + at);
            r.CarrierId = carrier.Id;
            int scrap = m.Scrap, kills = m.Kills;
            r.DevSpliceRelay(0, 0);
            Run(r, (int)((RelayTune.RespDelay + 6f) * Hz));
            Assert.IsTrue(near.Alive, "the unit within 40 m fights on"); Assert.IsTrue(near.Kept, "... and never re-drops as a straggler");
            Assert.IsTrue(carrier.Alive, "the crate's carrier never lifts off");
            foreach (var e in far) Assert.IsFalse(e.Alive, "a far roster unit lifted off");
            Assert.AreEqual(scrap, m.Scrap, "no scrap"); Assert.AreEqual(kills, m.Kills, "no kill");
        }

        [Test]
        public void D226_3_AKeptUnit_IsNoStraggler()
        {
            var r = Uplink(1); var e = r.SpawnAt(EnemyKind.Walker, false, r.Mechs[0].X + 200f, r.Mechs[0].Z);
            e.Dropping = false; e.Marked = true; e.Kept = true; e.Strag = 99f; e.Away = 99f;
            Assert.IsFalse(r.stragglerRecall(e, 1f / Hz)); Assert.AreEqual(0f, e.Strag);
        }

        static float DroneMul(Raid r) { var e = r.SpawnAt(EnemyKind.Drone, false, r.Mechs[0].X + 30f, r.Mechs[0].Z); return e.DmgMul * HlTune.DroneShotDmg; }

        [Test] public void D226_4_ADroneOrbHitsFor525_InAnAlert1Uplink() => Assert.AreEqual(7f * 0.75f, DroneMul(Uplink(1)), 1e-4f);
        [Test] public void D226_4_ADroneOrbHitsFor7_InAnAlert1Liberation() => Assert.AreEqual(7f, DroneMul(new Raid(RaidSpec.Liberation(1), HlTune.Seed)), 1e-4f);
        [Test] public void D226_4_ADroneOrbHitsFor756_InAnAlert2Uplink() => Assert.AreEqual(7.56f, DroneMul(Uplink(2)), 1e-3f);

        [Test]
        public void D226_4_TheJuggernautsCharge_IsThreeQuarters_AtAlert1()
        {
            // the row's "28 to 21" assumed a 28 charge; at alert 1 the charge is HlRoster.BossDmg x the level's damage, 38 today, so 28.5 (the x0.75 is the rule)
            var r = Uplink(1); var b = r.SpawnAt(EnemyKind.Boss, false, r.Mechs[0].X + 60f, r.Mechs[0].Z);
            var lib = new Raid(RaidSpec.Uplink(1), HlTune.Seed, 1, false); var c = lib.SpawnAt(EnemyKind.Boss, false, lib.Mechs[0].X + 60f, lib.Mechs[0].Z);
            Assert.AreEqual(HlRoster.BossDmg * LevelScale.Dmg(r.Rules, 1) * 0.75f, HlRoster.BossDmg * b.DmgMul, 1e-3f);
            Assert.AreEqual(b.DmgMul, c.DmgMul, 1e-6f, "waves on or off, an alert-1 Uplink's boss is eased");
        }

        [Test]
        public void D226_5_QA3_AFastHack_LandsAllOfWave5()
        {
            // the repro (feedback/synthetic/qa/repro/2026-11-30-QA-3.json): alert 1, god, no fighting; every relay spliced at once, the hack done far
            // from where the rosters landed; wave 5's whole queue must land through the boss fight
            var r = Uplink(1); r.Dev.Freeze = false;
            Run(r, 20 * Hz);
            r.DevSpliceRelays();
            Run(r, 20 * Hz);
            int queued, landed = 0;
            BossStage.Activate(r);
            var before = new HashSet<int>(); foreach (var e in r.Enemies) if (e.Alive) before.Add(e.Id);
            queued = r.Queue.Count;
            Assert.Greater(queued, 1, "wave 5's queue");
            for (int t = 0; t < 150 * Hz && r.State == RaidState.Playing && r.Queue.Count > 0; t++)
            {
                r.Step(BossStage.Frame(r));
                foreach (var ev in r.Events) if (ev.Type == HlEv.EnemySpawn) landed++;
                r.Events.Clear();
                foreach (var e in r.Enemies)   // the pilot downs wave 5's minors as they land (the rosters from before the hack are left alone)
                    if (e.Alive && !e.Dropping && e.Kind != EnemyKind.Boss && e.Owner == 0 && !before.Contains(e.Id)) r.DevKill(e);
            }
            Assert.AreEqual(0, r.Queue.Count, $"every queued wave-5 unit landed ({landed} of {queued})");
        }
    }
}
