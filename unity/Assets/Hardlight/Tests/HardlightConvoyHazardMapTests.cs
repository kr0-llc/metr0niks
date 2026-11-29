using System;
using System.Collections.Generic;
using System.Linq;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using static Hardlight.Tests.ConvoyFixtures;

namespace Hardlight.Tests
{
    // GDD-D195 step 4: the one-shot hazards on the real map (foundry.json through Raid.ConvoyMapFor). A pilot on the lane fires real minigun rounds at a
    // hazard's trigger until it trips; State walkers standing in its area then take damage credited to that pilot. An unreachable trigger is reported by
    // name and reason, never edited around. One rule per test.
    public class HardlightConvoyHazardMapTests
    {
        const int MaxFireTicks = 600;   // 10 s of trigger

        // The lane's centreline, sampled every 2 m (the route the truck drives; the lane is 24 m wide round it).
        static List<float[]> Centre(Raid r)
        {
            var c = new List<float[]>();
            for (float a = 0f; a <= r.DockArc; a += 2f) { r.RoutePoint(a, out float x, out float z); c.Add(new[] { x, z }); }
            return c;
        }

        static bool OnLane(List<float[]> centre, float x, float z)
        {
            foreach (var p in centre) if ((p[0] - x) * (p[0] - x) + (p[1] - z) * (p[1] - z) <= 12f * 12f) return true;
            return false;
        }

        // A stand on the lane 8 to 35 m from the trigger (nearest 20 m) that a mech fits, with a clear line from its muzzle to the trigger's centre.
        static bool FindStand(Raid r, ConvoyHazardRec h, out float sx, out float sz, out float floor, out string why)
        {
            sx = sz = floor = 0f; why = null;
            var centre = Centre(r); float best = float.MaxValue; bool anyLane = false, anyOpen = false;
            float mr = r.Move.MechRadius, mh = r.Move.MechHeight, ly = r.Truck.Y;
            for (float x = h.CX - 36f; x <= h.CX + 36f; x += 2f)
                for (float z = h.CZ - 36f; z <= h.CZ + 36f; z += 2f)
                {
                    float dx = h.CX - x, dz = h.CZ - z, d = (float)Math.Sqrt(dx * dx + dz * dz);
                    if (d < 8f || d > 35f || !OnLane(centre, x, z)) continue;
                    anyLane = true;
                    float f = r.FloorAt(x, z, mr, ly + 0.5f);
                    if (Math.Abs(f - ly) > 1f || r.Blocked(x, z, f, mr, mh)) continue;
                    anyOpen = true;
                    var m = new Mech { X = x, Y = f, Z = z, Aim = DetMath.Atan2(dx, dz) };
                    Raid.Muzzle(m, out float tx, out float ty, out float tz, r.Move);
                    float ex = h.CX - tx, ey = h.CY - ty, ez = h.CZ - tz, el = (float)Math.Sqrt(ex * ex + ey * ey + ez * ez);
                    if (el > r.Move.GunRange - 2f) continue;
                    if (r.District.Ray(tx, ty, tz, ex / el, ey / el, ez / el, el, out _, out _, out _, out float wd) && wd < el - 2f) continue;   // a wall in the way
                    if (Math.Abs(d - 20f) < best) { best = Math.Abs(d - 20f); sx = x; sz = z; floor = f; }
                }
            if (best == float.MaxValue) { why = anyLane ? (anyOpen ? "no clear line of fire from the lane (a wall or roof in the way)" : "the lane stands within 8 to 35 m but is closed for a mech") : "no lane point within 8 to 35 m of the trigger"; return false; }
            return true;
        }

        // Real rounds from the stand until the hazard leaves Armed; false if it never does.
        static bool FireAt(Raid r, ConvoyHazard hz, float sx, float sz, float floor)
        {
            var m = r.Mechs[0]; var h = hz.Rec;
            m.X = sx; m.Z = sz; m.Y = floor; m.Vx = m.Vz = 0; m.Aim = DetMath.Atan2(h.CX - sx, h.CZ - sz);
            for (int t = 0; t < MaxFireTicks && r.State == RaidState.Playing && hz.State == HazardState.Armed; t++)
            {
                m.Heat = 0; var inp = new PilotInput[r.Mechs.Count];
                for (int i = 0; i < inp.Length; i++) inp[i] = i == 0 ? PilotInput.Make(0, 0, h.CX, h.CY, h.CZ, PilotInput.Fire) : RaidFixtures.Idle(r.Mechs[i]);
                r.Step(inp);
            }
            return hz.State != HazardState.Armed;
        }

        static Enemy Walker(Raid r, float x, float z, float y)
        {
            var w = new Enemy { Id = ++r.EnemyIds, Kind = EnemyKind.Walker, X = x, Y = y, Z = z, Hp = 1e6f, MaxHp = 1e6f, R = 2.6f, H = 7f, Cd = 99f, Stag = 1000f };
            r.Enemies.Add(w); return w;
        }

        static void Idle(Raid r, int ticks, Action pin = null)
        {
            for (int t = 0; t < ticks && r.State == RaidState.Playing; t++)
            {
                var inp = new PilotInput[r.Mechs.Count];
                for (int i = 0; i < inp.Length; i++) { r.Mechs[i].Heat = 0; inp[i] = RaidFixtures.Idle(r.Mechs[i]); }
                r.Step(inp); pin?.Invoke();
            }
        }

        static ConvoyHazard Find(Raid r, string name)
        {
            var h = r.Hazards.FirstOrDefault(x => x.Rec.Name == name);
            if (h == null) Assert.Inconclusive($"foundry.json has no hazard {name}");
            return h;
        }

        // Trip `hz` with real rounds, stand a State walker in each area (or in the arm's band) and run the hazard out; returns the walkers and one outside.
        static List<Enemy> TripAndCook(Raid r, ConvoyHazard hz, string tag, out Enemy outside)
        {
            if (!FindStand(r, hz.Rec, out float sx, out float sz, out float floor, out string why)) { Assert.Inconclusive($"{tag} is unreachable from the lane: {why}"); }
            Assert.IsTrue(FireAt(r, hz, sx, sz, floor), $"{tag}: {MaxFireTicks} real rounds from ({sx:0},{sz:0}) never tripped it");
            Assert.AreEqual(0, hz.By, "the pilot who fired is credited");
            var walkers = new List<Enemy>();
            var h = hz.Rec;
            if (h.Kind == HazardKind.Sweep)
            {
                foreach (float deg in new[] { 30f, 90f, 150f })
                {
                    float rad = deg * (float)(Math.PI / 180.0);
                    float x = h.PX + 6f * (float)Math.Cos(rad), z = h.PZ + 6f * (float)Math.Sin(rad);
                    walkers.Add(Walker(r, x, z, h.PY));
                }
            }
            else foreach (var a in h.Rects) walkers.Add(Walker(r, (a.X0 + a.X1) * 0.5f, (a.Z0 + a.Z1) * 0.5f, a.Y));
            outside = Walker(r, h.Kind == HazardKind.Sweep ? h.PX : h.Rects[0].X0 - 30f, h.Kind == HazardKind.Sweep ? h.PZ - h.Arm - 12f : h.Rects[0].Z0 - 30f, h.Kind == HazardKind.Sweep ? h.PY : h.Rects[0].Y);
            var at = walkers.Select(w => new[] { w.X, w.Z }).ToList();   // State walkers stand where they were put (their AI would walk them off)
            int sweeps = 0; float a0 = float.NaN, a1 = float.NaN;
            Idle(r, 60 * 16, () =>
            {
                for (int i = 0; i < walkers.Count; i++) { walkers[i].X = at[i][0]; walkers[i].Z = at[i][1]; }
                foreach (var e in r.Events) if (e.Type == HlEv.HazardSweep) { sweeps++; if (float.IsNaN(a0)) a0 = e.V; a1 = e.V; }
            });
            TestContext.Out.WriteLine($"{tag}: state {hz.State}, {sweeps} sweep ticks, angle {a0} to {a1}; walkers " + string.Join(" ", walkers.Select(w => $"({w.X:0.0},{w.Y:0.0},{w.Z:0.0}) hp {w.Hp:0} alive {w.Alive}")) + $"; rec pivot ({h.PX},{h.PY},{h.PZ}) arm {h.Arm} {h.From}..{h.To} h {h.Height} w {h.Width}");
            Assert.AreEqual(HazardState.Spent, hz.State, $"{tag} ran its course");
            return walkers;
        }

        [Test]
        public void H7_TheSlagPour_BurnsStateWalkersInItsArea_ForThePilotWhoTrippedIt()
        {
            var r = Make(); var hz = Find(r, "H7");
            var walkers = TripAndCook(r, hz, "H7", out var outside);
            Assert.AreEqual(HazardKind.Pour, hz.Rec.Kind);
            foreach (var w in walkers) { Assert.Less(w.Hp, w.MaxHp, "H7: a walker in the pour took damage"); Assert.AreEqual(0, w.LastBy, "credited to the pilot"); }
            Assert.AreEqual(outside.MaxHp, outside.Hp, "one outside the rect is untouched");
        }

        [Test]
        public void H8_TheCraneSweep_HitsStateWalkersInItsArmBand_ForThePilotWhoTrippedIt()
        {
            var r = Make(); var hz = Find(r, "H8");
            var walkers = TripAndCook(r, hz, "H8", out var outside);
            Assert.AreEqual(HazardKind.Sweep, hz.Rec.Kind);
            foreach (var w in walkers) { Assert.Less(w.Hp, w.MaxHp, "H8: a walker in the arm's band took damage"); Assert.AreEqual(0, w.LastBy, "credited to the pilot"); }
            Assert.AreEqual(outside.MaxHp, outside.Hp, "one past the arm's reach is untouched");
        }

        [Test]
        public void EveryMapHazard_IsReachableFromTheLane_OrIsReportedByName()
        {
            var r = Make(); var lines = new List<string>();
            foreach (var hz in r.Hazards)
                lines.Add(FindStand(r, hz.Rec, out float sx, out float sz, out _, out string why) ? $"{hz.Rec.Name}: reachable from ({sx:0},{sz:0})" : $"{hz.Rec.Name}: UNREACHABLE, {why}");
            TestContext.WriteLine(string.Join("\n", lines));
            Assert.Greater(r.Hazards.Count, 0);
            Assert.IsTrue(lines.Any(l => l.StartsWith("H7") && l.Contains("reachable from")), "H7 can be shot from the lane\n" + string.Join("\n", lines));
            Assert.IsTrue(lines.Any(l => l.StartsWith("H8") && l.Contains("reachable from")), "H8 can be shot from the lane\n" + string.Join("\n", lines));
        }

        // 2026-11-24 (Convoy thread's act 3 re-measure): every hazard is tripped by real minigun rounds from a lane stand a mech fits on, aimed at the
        // trigger's centre from the muzzle (the old L13 lint cast from 4.5 m and stopped 1.5 m short, so a lamp behind the lane wall passed).
        [Test, Timeout(900000)]
        public void EveryMapHazard_IsTrippedByRealRoundsFromALaneStand()
        {
            var lines = new List<string>(); var bad = new List<string>();
            var names = Make().Hazards.Select(h => h.Rec.Name).ToList();
            foreach (var name in names)
            {
                var r = Make(); var hz = Find(r, name);
                if (!FindStand(r, hz.Rec, out float sx, out float sz, out float f, out string why)) { bad.Add($"{name}: {why}"); continue; }
                bool ok = FireAt(r, hz, sx, sz, f);
                lines.Add($"{name}: stand ({sx:0},{sz:0}) {(ok ? "tripped" : "NOT tripped")}"); if (!ok) bad.Add($"{name} not tripped from ({sx:0},{sz:0})");
            }
            TestContext.WriteLine(string.Join("\n", lines));
            Assert.AreEqual(0, bad.Count, string.Join("; ", bad) + "\n" + string.Join("\n", lines));
        }

        // H5 from where a pilot stands beside the truck when door D6's second walker comes out (truck about z 280 on the x 200 leg).
        [Test, Timeout(900000)]
        public void H5_IsTrippedFromTheLaneBesideTheTruck_Z280To310()
        {
            var tripped = new List<string>(); var missed = new List<string>();
            foreach (float z in new[] { 280f, 290f, 300f, 310f })
                foreach (float x in new[] { 194f, 198f, 204f })
                {
                    var r = Make(); var hz = Find(r, "H5");
                    float f = r.FloorAt(x, z, r.Move.MechRadius, r.Truck.Y + 0.5f);
                    if (r.Blocked(x, z, f, r.Move.MechRadius, r.Move.MechHeight)) { missed.Add($"({x},{z}) closed"); continue; }
                    (FireAt(r, hz, x, z, f) ? tripped : missed).Add($"({x},{z})");
                }
            TestContext.WriteLine("tripped " + string.Join(" ", tripped) + "; missed " + string.Join(" ", missed));
            Assert.GreaterOrEqual(tripped.Count, 6, "tripped " + string.Join(" ", tripped) + "; missed " + string.Join(" ", missed));
        }
    }
}
