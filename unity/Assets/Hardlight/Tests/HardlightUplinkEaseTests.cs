using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // Undercity polish round P1 (2026-11-30, BOARD.md; the deep playtest's DP-1: op 1's drones rode roofs 20 to 31 m up, out of frame). The GDD's
    // riot drone hovers at 8 m. Step 2, the hover cap (RaidEnemies.hoverCap): a drone within its fire reach (DroneRange x 1.2) of its target flies
    // at most HlTune.DroneHoverMax (12 m) over the target's floor, and a drone over a roof too high for that flies off it toward the target.
    // Steps 3 and 4 (GDD-D226, D227) wait on kr0; their tests join this class when they land.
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
    }
}
