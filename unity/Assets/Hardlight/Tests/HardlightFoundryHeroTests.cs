using System.Collections.Generic;
using System.Text;
using Hardlight.Gen;
using Hardlight.Runtime;
using Hardlight.Runtime.Dressing;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using RInk = Hardlight.Gen.Ink;

namespace Hardlight.Tests
{
    // Foundry industrial scale, slice A (BOARD.md "Foundry industrial scale plan", item 6; design/city-planning.md section 13 "Industrial scale"):
    // the hero stack, the hero cooling tower and the hero pipe run past the north edge, view only. One rule per test: their sizes, nothing
    // inside the grid, the skyline order, each seen from the streets, never read as the s12 stack or the uplink tower, the budget, the colour
    // roles, the sim hash with heroes on and off, the Undercity, photo mode, the hologram, and `look heroes`.
    public sealed class HardlightFoundryHeroTests
    {
        const int ViewSeed = 4242;
        static District shared;
        static District D => shared ?? (shared = new District(ViewSeed, new List<HlEvent>(), ProfileId.FoundryBelt));

        [SetUp] public void Defaults() { FoundryHeroes.On = true; FoundryHeroes.GlowOnWeb = true; LookProfile.Heroes = true; HlPhoto.On = false; LookProfile.Works = false; }   // these pin the district's own colour roles; the works palette has its own tests
        [TearDown] public void Back() { FoundryHeroes.On = true; FoundryHeroes.GlowOnWeb = true; LookProfile.Heroes = true; HlPhoto.On = false; LookProfile.Works = true; }
        [OneTimeTearDown] public void Forget() { shared = null; KitMeshes.ResetSources(); KitMeshes.SetStrips(null); KitCover.Forget(); }

        static DistrictView View(District d, bool kit)
        {
            bool old = LookProfile.Kit; LookProfile.Kit = kit;
            var dv = new GameObject("district").AddComponent<DistrictView>();
            try { dv.Init(d); } finally { LookProfile.Kit = old; }
            return dv;
        }

        static void Drop(DistrictView dv) { if (dv == null) return; dv.ReleaseFoundryKit(); Object.DestroyImmediate(dv.gameObject); }

        // The pure build with plain role colours (ink, tone in the bytes), for the geometry tests.
        static HeroMesh Plain(bool glowSub = true) =>
            FoundryHeroes.Build((ink, tone, x) => new Color32(ink, (byte)tone, 0, 255), new Color32(255, 154, 46, 255), glowSub, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.9f));

        static float Over(float worldY) => worldY - FoundryHeroes.Ground;

        // ---- sizes (plan item 2; s13 scale ladder)

        [Test]
        public void TheHeroes_HaveThePlannedSizes()
        {
            var m = Plain();
            var tw = m.PartBounds[(int)HeroPart.Tower]; var st = m.PartBounds[(int)HeroPart.Stack]; var pr = m.PartBounds[(int)HeroPart.PipeRun];
            Assert.That(Over(tw.max.y), Is.InRange(130f, 150f), "tower height");
            Assert.That(tw.size.x, Is.InRange(90f, 110f), "tower base across (x)"); Assert.That(tw.size.z, Is.InRange(90f, 110f), "tower base across (z)");
            Vector2 waist = m.TowerRings[0]; foreach (var r in m.TowerRings) if (r.y < waist.y) waist = r;
            Assert.That(waist.x / FoundryHeroes.TowerH, Is.InRange(0.75f, 0.8f), "the waist at 0.75-0.8 of the height");
            Assert.That(waist.y * 2f, Is.InRange(56f, 68f), "waist across");
            Assert.That(m.TowerRings[m.TowerRings.Count - 1].y * 2f, Is.InRange(64f, 72f), "lip across");
            Assert.That(Over(st.max.y), Is.InRange(140f, 151f), "stack height (its lamps sit on the mouth)");
            Assert.That(FoundryHeroes.StackR(0f) * 2f, Is.EqualTo(16f).Within(0.01f), "stack base"); Assert.That(FoundryHeroes.StackR(FoundryHeroes.StackH) * 2f, Is.EqualTo(10f).Within(0.01f), "stack top");
            Assert.AreEqual(6, FoundryHeroes.StackBandY.Length, "six Ochre bands");
            Assert.That(FoundryHeroes.PipeX1 - FoundryHeroes.PipeX0, Is.InRange(120f, 200f), "pipe run length");
            Assert.That(FoundryHeroes.DeckY, Is.InRange(12f, 16f), "deck height");
            Assert.Greater(m.TrestleX.Count, 8);
            for (int i = 1; i < m.TrestleX.Count; i++) Assert.AreEqual(FoundryHeroes.TrestlePitch, m.TrestleX[i] - m.TrestleX[i - 1], 1e-3f, "trestle pitch");
            Assert.AreEqual(12f, FoundryHeroes.TrestlePitch);
            Assert.That(pr.min.x, Is.LessThanOrEqualTo(FoundryHeroes.StackX + FoundryHeroes.StackR(16f)), "the run starts at the stack's foot");
            Assert.That(pr.max.x, Is.GreaterThanOrEqualTo(FoundryHeroes.BoxX1), "and ends at the filter box under the tower");
        }

        // ---- the pipe run's two ends (reviewer round 1, must fix 2): the west end turns north into the stack's shell, the east end meets the
        // filter box face, both in x and in z, and a trestle stands under each end (no open pipe over the air)

        [Test]
        public void PipeRun_BothEnds_MeetTheirStructures_InXAndZ_WithATrestleUnderEach()
        {
            var m = Plain(); float r = FoundryHeroes.PipeD * 0.5f, lr = FoundryHeroes.LineD * 0.5f;
            Assert.AreEqual(6, m.PipeEnds.Count, "two pipes and the line, each with a box end and a stack end");
            for (int k = 0; k < 3; k++)
            {
                var east = m.PipeEnds[2 * k]; var west = m.PipeEnds[2 * k + 1]; float tr = k < 2 ? r : lr;
                // east: on the filter box's west face, inside its z and its height
                Assert.AreEqual(FoundryHeroes.BoxX0, east.x, 1e-3f, $"tube {k} east end x on the box face");
                Assert.That(east.z - tr, Is.GreaterThanOrEqualTo(FoundryHeroes.BoxZ0), $"tube {k} east end z inside the box (south)");
                Assert.That(east.z + tr, Is.LessThanOrEqualTo(FoundryHeroes.BoxZ1), $"tube {k} east end z inside the box (north)");
                float by0 = FoundryHeroes.Ground + FoundryHeroes.BoxLegH, by1 = by0 + FoundryHeroes.BoxH;
                Assert.That(east.y - tr, Is.GreaterThanOrEqualTo(by0)); Assert.That(east.y + tr, Is.LessThanOrEqualTo(by1), $"tube {k} east end inside the box's height");
                // west: the whole end disc inside the stack's shell at that height, in x and z
                float sr = FoundryHeroes.StackR(Over(west.y)), dx = west.x - FoundryHeroes.StackX, dz = west.z - FoundryHeroes.StackZ;
                Assert.That(Mathf.Abs(dx) + tr, Is.LessThan(sr), $"tube {k} west end x inside the stack (dx {dx:0.0}, r {sr:0.0})");
                Assert.That(Mathf.Abs(dz), Is.LessThan(sr), $"tube {k} west end z inside the stack (dz {dz:0.0})");
                Assert.That(Mathf.Sqrt(dx * dx + dz * dz) + tr, Is.LessThan(sr), $"tube {k} west end disc wholly inside the shell");
                Assert.That(west.z, Is.GreaterThan(FoundryHeroes.StackZ - sr), $"tube {k} reaches past the stack's south face");
            }
            // a trestle under each end: the first deck trestle at the west elbows (cantilever under 4 m), the cross trestle under the north
            // legs between the plinth and the run, and the last trestle within a bay of the box (whose own legs carry the east end)
            float westMost = Mathf.Min(FoundryHeroes.ElbowSouthX, FoundryHeroes.ElbowLineX);
            Assert.That(Mathf.Abs(m.TrestleX[0] - westMost), Is.LessThan(4f), "the first trestle stands under the west elbows");
            Assert.AreEqual(1, m.TrestleEnds.Count, "one cross trestle under the north legs");
            var h = m.TrestleEnds[0];
            Assert.That(h.z, Is.InRange(FoundryHeroes.PipeZ1, FoundryHeroes.StackZ - 10f), "the cross trestle between the run and the plinth (z 535)");
            Assert.That(FoundryHeroes.StackZ - FoundryHeroes.StackR(FoundryHeroes.DeckY) - h.z, Is.LessThan(8f), "the north legs' free span to the stack face");
            Assert.That(FoundryHeroes.BoxX0 - m.TrestleX[m.TrestleX.Count - 1], Is.LessThanOrEqualTo(FoundryHeroes.TrestlePitch), "the last trestle within a bay of the box");
            var pr = m.PartBounds[(int)HeroPart.PipeRun];
            Assert.That(pr.min.x, Is.GreaterThanOrEqualTo(FoundryHeroes.StackX - 10f), "no stringer past the plinth's west side");
        }

        // ---- placement (plan item 1: view only past the edge, its nearest part 40 m or more out, none over a grid cell)

        [Test]
        public void EveryVertex_Is40MetresOrMoreOutsideTheGrid_AndNoneOverAGridCell()
        {
            var m = Plain(); var g = D.Grid; float worst = float.MaxValue; Vector3 at = default;
            int w0 = m.V0[(int)HeroPart.Water], w1 = m.V1[(int)HeroPart.Water];
            // the water (grow pass, slice D owed) fills the channel between the grid's east edge and the far quay: on the edge, never over a cell
            for (int i = w0; i < w1; i++)
            {
                var v = m.V[i];
                Assert.That(v.x, Is.InRange(g.W, g.W + FoundryHeroes.MinPastEdge), $"water vertex {v} in the channel (x {g.W}-{g.W + FoundryHeroes.MinPastEdge})");
                Assert.AreEqual(FoundryHeroes.Ground + FoundryHeroes.WaterY, v.y, 1e-4f, "flat, a hair over the street");
            }
            for (int i = 0; i < m.V.Count; i++)
            {
                if (i >= w0 && i < w1) continue;
                var v = m.V[i];
                float dx = Mathf.Max(Mathf.Max(-v.x, 0f), v.x - g.W), dz = Mathf.Max(Mathf.Max(-v.z, 0f), v.z - g.D), d = Mathf.Sqrt(dx * dx + dz * dz);
                if (d < worst) { worst = d; at = v; }
                Assert.IsFalse(v.x >= 0f && v.x <= g.W && v.z >= 0f && v.z <= g.D, $"vertex {v} over the grid");
            }
            Assert.GreaterOrEqual(worst, FoundryHeroes.MinPastEdge - 1e-3f, $"nearest vertex {at} is {worst:0.00} m past the edge");
            // and within 400 m of it (s13 K17)
            foreach (var v in m.V) { Assert.LessOrEqual(v.z - g.D, 400f, "within 400 m of the grid"); Assert.GreaterOrEqual(v.x, -400f, "within 400 m of the grid (west, slice C)"); Assert.LessOrEqual(v.x - g.W, 400f, "within 400 m of the grid (east, slice D)"); Assert.GreaterOrEqual(v.z, -400f, "within 400 m of the grid (south, slice D)"); }
        }

        // ---- skyline order (plan item 1: mech 8 < hall < works towers < spire 96 < heroes 120-150)

        [Test]
        public void EachHeroTop_StandsOver120m_AboveTheSpire()
        {
            var p = FoundryGen.Generate(ViewSeed).Profile;
            foreach (var h in new[] { HeroPart.Tower, HeroPart.Stack })
            {
                float top = Over(FoundryHeroes.Top(h).y);
                Assert.GreaterOrEqual(top, 120f, h + " top");
                Assert.Greater(top, p.UplinkTop + 2, h + " over the uplink tower");
                Assert.Greater(top, 2f * p.TowerHHi, h + " at least twice the works towers (s13 K16)");
            }
            Assert.Greater(FoundryHeroes.StackH, 2f * p.ChimneyH, "the hero stack is the s12 stack's big sister");
        }

        // ---- sight (plan item 6, eye 6 m, each hero top clear from at least 3 street points). Foundry map M4 walled the lane (24 m
        // streets, 8 m walls), so the street points are the ones a pilot walks: the Convoy lane every 100 m of its route, then the 9 truck
        // spots (was 5 points on the run, two of them now behind the spine's east wall, and the truck spots).

        static List<(string, Vector3)> Eyes(District d)
        {
            var p = d.Level.Foundry != null ? d.Level.Foundry.Profile : DistrictProfile.Foundry;
            var l = new List<(string, Vector3)>(); var r = p.ConvoyRoute;
            float y = FoundryHeroes.Ground + 6f, cum = 0f, next = 100f;
            for (int i = 0; i + 1 < r.Length; i++)
            {
                float dx = r[i + 1][0] - r[i][0], dz = r[i + 1][1] - r[i][1], len = Mathf.Abs(dx) + Mathf.Abs(dz);
                for (; next <= cum + len; next += 100f) { float t = (next - cum) / len; l.Add(($"lane {next:0}", new Vector3(r[i][0] + dx * t + 0.5f, y, r[i][1] + dz * t + 0.5f))); }
                cum += len;
            }
            for (int i = 1; i < p.TruckAt.Length; i++) l.Add(($"truck {i}", new Vector3(p.TruckAt[i][0] + 0.5f, y, p.TruckAt[i][1] + 0.5f)));
            return l;
        }

        static bool Clear(VoxelGrid g, Vector3 eye, Vector3 t)
        {
            var d = t - eye;
            return !g.Raycast(eye.x, eye.y, eye.z, d.x, d.y, d.z, d.magnitude, out _, out _, out _);
        }

        [Test]
        public void EachHeroTop_IsInSight_FromAtLeast3StreetPoints_OnTheLaneAndTheTruckSpots()
        {
            var g = D.Grid; var eyes = Eyes(D);
            Assert.AreEqual(21, eyes.Count, "12 lane points (every 100 m of the 1b route) and 9 truck spots");
            var log = new StringBuilder("hero sight (eye 6 m, seed 4242):\n");
            foreach (var h in new[] { HeroPart.Tower, HeroPart.Stack, HeroPart.PipeRun })
            {
                // the run's top is its deck line: any of its trestle tops counts
                var targets = new List<Vector3> { FoundryHeroes.Top(h) + Vector3.up };
                if (h == HeroPart.PipeRun) { targets.Clear(); foreach (float tx in FoundryHeroes.TrestleXs()) targets.Add(new Vector3(tx, FoundryHeroes.Ground + FoundryHeroes.DeckY + FoundryHeroes.PipeD + 1.5f, FoundryHeroes.LineZ)); }
                int seen = 0; log.Append(h).Append(':');
                foreach (var (name, eye) in eyes)
                {
                    bool ok = false; foreach (var t in targets) if (Clear(g, eye, t)) { ok = true; break; }
                    if (ok) seen++;
                    log.Append(' ').Append(name).Append(ok ? " Y" : " n").Append(',');
                }
                log.Append($" = {seen} of {eyes.Count}\n");
                Assert.GreaterOrEqual(seen, 3, h + " in sight from 3 or more street points\n" + log);
            }
            Debug.Log(log.ToString());
        }

        // ---- never read as one (plan item 6; place.extraction-point: the lit tower is the Uplink node)

        static float Bearing(Vector3 eye, float x, float z) => Mathf.Atan2(x - eye.x, z - eye.z) * Mathf.Rad2Deg;

        [Test]
        public void FromTheRun_TheHeroStack_SitsAtLeast3DegreesOffTheS12StackAndTheUplinkTower()
        {
            var p = FoundryGen.Generate(ViewSeed).Profile; var log = new StringBuilder();
            float runZ = p.Streets[0].Area.CZ + 0.5f;
            for (int k = 0; k < 5; k++)
            {
                var eye = new Vector3(150 + 100 * k + 0.5f, 7f, runZ);
                foreach (var (hx, hz, hn) in new[] { (FoundryHeroes.StackX, FoundryHeroes.StackZ, "hero stack"), (FoundryHeroes.TowerX, FoundryHeroes.TowerZ, "hero tower") })
                {
                    float hb = Bearing(eye, hx, hz);
                    float ds = Mathf.Abs(Mathf.DeltaAngle(hb, Bearing(eye, p.Stack.CX, p.Stack.CZ)));
                    float du = Mathf.Abs(Mathf.DeltaAngle(hb, Bearing(eye, p.Spire.CX, p.Spire.CZ)));
                    log.AppendLine($"run x {eye.x - 0.5f}: {hn} {ds:0.0} deg off the s12 stack, {du:0.0} off the uplink tower");
                    Assert.GreaterOrEqual(ds, 3f, $"{hn} vs the s12 stack from run x {eye.x}");
                    Assert.GreaterOrEqual(du, 3f, $"{hn} vs the uplink tower from run x {eye.x}");
                }
            }
            Debug.Log(log.ToString());
        }

        // ---- budget (plan item 5)

        [Test]
        public void TheHeroes_AreOneRenderer_TwoSubmeshesOnTheKitsOwnMaterials_UnderTheTriangleBudget_NoColliderNoCaster()
        {
            DistrictView dv = null;
            try
            {
                dv = View(D, true);
                Assert.IsTrue(dv.FoundryHeroesMounted, "mounted with the kit on the Foundry");
                var root = dv.FoundryHeroesRoot;
                Assert.AreEqual(1, root.GetComponentsInChildren<Renderer>(true).Length, "one renderer");
                Assert.AreEqual(0, root.GetComponentsInChildren<Collider>(true).Length, "no collider");
                var mr = dv.FoundryHeroRenderer; var mesh = dv.FoundryHeroMesh;
                Assert.AreEqual(ShadowCastingMode.Off, mr.shadowCastingMode, "no shadow caster");
                Assert.AreEqual(2, mesh.subMeshCount, "set and glow");
                Assert.AreEqual(IndexFormat.UInt16, mesh.indexFormat);
                Assert.AreEqual(2, mr.sharedMaterials.Length);
                Assert.IsTrue(ReferenceEquals(dv.FoundryKitSetMaterial, mr.sharedMaterials[0]), "the kit's own F material");
                Assert.IsTrue(ReferenceEquals(dv.FoundryKitGlowMaterial, mr.sharedMaterials[1]), "the kit's own glow material");
                int tris = dv.FoundryHeroTriangles, a = 0, b = 0, c = 0, dd = 0; var log = new StringBuilder($"[heroes] {tris} triangles, {mesh.vertexCount} vertices:");
                for (int i = 0; i < FoundryHeroes.Parts; i++)
                {
                    var hp = (HeroPart)i; int t = dv.FoundryHeroTrianglesOf(hp); log.Append($" {hp} {t}/{FoundryHeroes.CapOf(hp)},");
                    Assert.LessOrEqual(t, FoundryHeroes.CapOf(hp), hp + " under its cap");
                    if (hp < FoundryHeroes.PlantFirst) a += t; else if (hp < FoundryHeroes.FurnaceFirst) b += t; else if (hp < FoundryHeroes.BayFirst) c += t; else dd += t;
                }
                Debug.Log(log.Append($" slice A {a}/{FoundryHeroes.MaxTris}, slice B {b}/{FoundryHeroes.PlantMaxTris}, slice C {c}/{FoundryHeroes.FurnaceMaxTris}, slice D {dd}/{FoundryHeroes.BayMaxTris}").ToString());
                Assert.LessOrEqual(a, FoundryHeroes.MaxTris, "slice A under its cap");
                Assert.LessOrEqual(b, FoundryHeroes.PlantMaxTris, "slice B under its cap (9,900 with the tower pair)");
                Assert.LessOrEqual(c, FoundryHeroes.FurnaceMaxTris, "slice C under its cap (7,000 since the fix pass)");
                Assert.AreEqual(FoundryHeroes.FurnaceMaxTris, FoundryHeroes.FurnaceTris + FoundryHeroes.StovesTris + FoundryHeroes.ChimneyTris + FoundryHeroes.GasPlantTris, "slice C's part caps sum to its cap");
                Assert.LessOrEqual(dd, FoundryHeroes.BayMaxTris, "slice D under its cap (6,000)");
                Assert.AreEqual(FoundryHeroes.BayMaxTris, FoundryHeroes.AssemblyBayTris + FoundryHeroes.CraneTris + FoundryHeroes.MachineTris + FoundryHeroes.WaterTris, "slice D's part caps (and the water's) sum to its cap");
                Assert.AreEqual(FoundryHeroes.AllSlicesMaxTris, FoundryHeroes.MaxTris + FoundryHeroes.PlantMaxTris + FoundryHeroes.FurnaceMaxTris + FoundryHeroes.BayMaxTris, "A-D's cap is the slices' caps");
                Assert.LessOrEqual(tris, FoundryHeroes.AllSlicesMaxTris, "A-D under 28,900");
                Assert.Less(mesh.vertexCount, 60000, "vertices under 60,000 (UInt16 with room for C and D)");
                int idx = 0; for (int s = 0; s < mesh.subMeshCount; s++) idx += (int)mesh.GetIndexCount(s);
                Assert.AreEqual(tris * 3, idx, "the counted triangles are the drawn ones");
                // no new material: the heroes add none to what the kit made
                int before = Resources.FindObjectsOfTypeAll<Material>().Length;
                LookProfile.Heroes = false; dv.FoundryKitLookChanged(); Assert.IsFalse(dv.FoundryHeroesMounted);
                int off = Resources.FindObjectsOfTypeAll<Material>().Length;
                LookProfile.Heroes = true; dv.FoundryKitLookChanged(); Assert.IsTrue(dv.FoundryHeroesMounted);
                Assert.AreEqual(off, Resources.FindObjectsOfTypeAll<Material>().Length, "heroes on adds no material");
                Assert.AreEqual(before, off, "heroes off frees none either (they own none)");
            }
            finally { Drop(dv); }
        }

        [Test]
        public void UnderTheWebGate_TheLampsFoldIntoTheSetSubmesh()
        {
            bool? oldWeb = DistrictView.FoundryKitWeb; DistrictView dv = null;
            try
            {
                DistrictView.FoundryKitWeb = true; FoundryHeroes.GlowOnWeb = false;
                dv = View(D, true);
                Assert.AreEqual(1, dv.FoundryHeroMesh.subMeshCount); Assert.AreEqual(1, dv.FoundryHeroRenderer.sharedMaterials.Length);
                Assert.IsTrue(ReferenceEquals(dv.FoundryKitSetMaterial, dv.FoundryHeroRenderer.sharedMaterials[0]));
            }
            finally { DistrictView.FoundryKitWeb = oldWeb; Drop(dv); }
        }

        // ---- colour roles (K13, K24: Stone, Rust, Ochre, Slate mass; the glow Sodium only; no GovRed, pink or cyan)

        [Test]
        public void TheHeroes_DrawOnlyStoneRustOchreSlate_AndSodiumLamps()
        {
            DistrictView dv = null;
            try
            {
                dv = View(D, true);
                var mesh = dv.FoundryHeroMesh; var cols = mesh.colors32;
                var allowed = new HashSet<Color32>(new C32Eq());
                var xs = new[] { (int)FoundryHeroes.TowerX, (int)FoundryHeroes.StackX, (int)((FoundryHeroes.PipeX0 + FoundryHeroes.PipeX1) * 0.5f), (int)FoundryHeroes.BoxX0, (int)FoundryHeroes.PlantBX, (int)FoundryHeroes.PlantAX, (int)FoundryHeroes.DomeX, D.Grid.W - 1 };
                // the role tones at the shell's baked shades (the shadow side, the grime streaks: FoundryHeroes.Shades), never a new hue; every
                // grid column (the kit tints a role by x; the plant's parts sit over x 64 to 599, clamped)
                foreach (byte ink in FoundryHeroes.MassInks) for (int x = 0; x < D.Grid.W; x++) for (int t = 0; t < 3; t++) foreach (float k in FoundryHeroes.Shades) allowed.Add(FoundryHeroes.Shade(dv.KitColourOf(ink, x, t), k));
                var banned = new HashSet<Color32>(new C32Eq());
                foreach (byte ink in new[] { RInk.AwnRed, RInk.NeonPink, RInk.NeonCyan }) foreach (int x in xs) for (int t = 0; t < 3; t++) foreach (float k in FoundryHeroes.Shades) banned.Add(FoundryHeroes.Shade(dv.KitColourOf(ink, x, t), k));
                // slice D (the State's works): gunmetal on the bay, the crane's plate and the machine; State red on the machine only (K24)
                var gunmetal = new HashSet<Color32>(new C32Eq()); var stateRed = new HashSet<Color32>(new C32Eq());
                for (int t = 0; t < 3; t++) foreach (float k in FoundryHeroes.Shades) { gunmetal.Add(FoundryHeroes.Shade(FoundryHeroes.Gunmetal(t), k)); stateRed.Add(FoundryHeroes.Shade(FoundryHeroes.StateRed(t), k)); }
                var works = new HashSet<Color32>(new C32Eq()); int worksCols = 0;
                foreach (WorksRole role in System.Enum.GetValues(typeof(WorksRole))) foreach (float k in FoundryHeroes.Shades) works.Add(FoundryHeroes.Shade(FoundryHeroes.WorksColour(role), k));
                var setParts = Plain(); int reds = 0, guns = 0, waters = 0;
                foreach (int i in mesh.GetTriangles(0))
                {
                    var hp = PartOf(setParts, i);
                    if (hp == HeroPart.Water) { Assert.IsTrue(new C32Eq().Equals(FoundryHeroes.Shade(dv.KitColourOf(RInk.Indigo, D.Grid.W - 1, 0), FoundryHeroes.WaterShade), cols[i]), $"the water is the district's water ink (Indigo) at its deep shade, not {cols[i]}"); waters++; continue; }
                    if (hp >= FoundryHeroes.BayFirst && gunmetal.Contains(cols[i])) { guns++; continue; }
                    if (hp >= FoundryHeroes.FurnaceFirst && hp < FoundryHeroes.BayFirst && works.Contains(cols[i])) { worksCols++; continue; }   // kr0 2026-11-23: the works' own palette
                    if (stateRed.Contains(cols[i])) { Assert.AreEqual(HeroPart.WarMachine, hp, "State red only on the war machine"); reds++; continue; }
                    Assert.IsTrue(allowed.Contains(cols[i]), $"set vertex colour {cols[i]} on {hp} is not a Stone, Rust, Ochre or Slate role (or slice D's gunmetal)");
                    Assert.IsFalse(banned.Contains(cols[i]), "no GovRed, pink or cyan");
                }
                Assert.Greater(guns, 0, "the State's gunmetal on slice D"); Assert.Greater(reds, 0, "the machine's red bands"); Assert.Greater(waters, 0, "the water");
                // the glow: Sodium lamps anywhere; the reactor green only on the dome's slits; the kit's amber only on the hall's glazing and ribbon
                var lamp = DistrictView.HeroLamp; int lamps = 0, greens = 0, warms = 0; var parts = Plain();
                var green = FoundryHeroes.ReactorGlow; var glaze = FoundryHeroes.HallGlazingGlow; var ribbon = FoundryHeroes.HallRibbonGlow; var eq = new C32Eq();
                var slag = FoundryHeroes.SlagGlow; int slags = 0; var heat = FoundryHeroes.HeatGlow; int heats = 0; var chest = FoundryHeroes.MachineLampGlow; int chests = 0;
                var mon = FoundryHeroes.MonitorGlow; int mons = 0; var flare = FoundryHeroes.FlareGlow; int flares = 0; var core = FoundryHeroes.FlareCoreGlow; int cores = 0;
                foreach (int i in mesh.GetTriangles(1))
                {
                    var hp = PartOf(parts, i);
                    if (eq.Equals(cols[i], lamp)) { lamps++; continue; }
                    if (eq.Equals(cols[i], green)) { Assert.AreEqual(HeroPart.Dome, hp, "green only on the dome"); greens++; continue; }
                    if (eq.Equals(cols[i], slag)) { Assert.AreEqual(HeroPart.Furnace, hp, "the slag glow only at the furnace's tap holes"); slags++; continue; }
                    if (eq.Equals(cols[i], heat)) { Assert.AreEqual(HeroPart.Stoves, hp, "the works' heat only on the stoves' hot rings"); heats++; continue; }
                    if (eq.Equals(cols[i], mon)) { Assert.AreEqual(HeroPart.Furnace, hp, "the boosted heat only on the cast house monitor"); mons++; continue; }
                    if (eq.Equals(cols[i], flare)) { Assert.AreEqual(HeroPart.Furnace, hp, "the flare only on the head frame"); flares++; continue; }
                    if (eq.Equals(cols[i], core)) { Assert.AreEqual(HeroPart.Furnace, hp, "the flare's core only on the head frame"); cores++; continue; }
                    if (eq.Equals(cols[i], glaze) || eq.Equals(cols[i], ribbon)) { Assert.AreEqual(HeroPart.TurbineHall, hp, "the warm glazing only on the hall"); warms++; continue; }
                    if (eq.Equals(cols[i], chest)) { Assert.AreEqual(HeroPart.WarMachine, hp, "the red chest lamps only on the war machine"); chests++; continue; }
                    Assert.Fail($"glow vertex colour {cols[i]} on {hp} is not Sodium, the reactor green, the hall's amber, the tap holes' slag or the works' heat");
                }
                Assert.AreEqual((FoundryHeroes.TapWestZs.Length + 1) * 6, slags, "the three tap holes glow (slice C), nothing else in slag");
                Assert.AreEqual(FoundryHeroes.StoveZs.Length * FoundryHeroes.StoveSegs * 6, heats, "each stove's hot ring");
                Assert.AreEqual(3 * 6, mons, "the monitor's three lit faces (furnace read 2026-11-23: MonitorBoost)");
                Assert.AreEqual(4 * 6, flares, "the flare's two crossed quads, both faces");
                Assert.AreEqual(4 * 6, cores, "the flare's white-hot core: two crossed quads, both faces (tech-artist 2026-11-23)");
                Assert.IsFalse(eq.Equals(mon, heat) || eq.Equals(flare, mon) || eq.Equals(flare, slag) || eq.Equals(core, flare), "the monitor, the flare and its core are their own levels");
                Assert.IsFalse(eq.Equals(heat, slag), "the heat is its own hue level, not the tap holes' slag");
                Assert.AreEqual(6 * 6, chests, "six chest lamps, one lit quad each (slice D)");
                Assert.Greater(lamps, 0, "there are service lamps"); Assert.Greater(greens, 0, "the dome's slits glow green"); Assert.Greater(warms, 0, "the hall's glazing is lit");
                Color.RGBToHSV(Hardlight.Runtime.Feel.HlFogRules.WarmHex, out float h, out _, out _);
                Color.RGBToHSV(DistrictView.KitAmber, out float ha, out _, out _);
                Assert.Greater(Mathf.Abs(h - ha) * 360f, 5f, "Sodium, not the kit's furnace amber");
                Color.RGBToHSV(DistrictView.LandmarkGovRed, out float hg, out _, out _);
                Assert.Greater(Mathf.Abs(Mathf.DeltaAngle(h * 360f, hg * 360f)), 20f, "Sodium is not GovRed");
            }
            finally { Drop(dv); }
        }

        sealed class C32Eq : IEqualityComparer<Color32>
        {
            public bool Equals(Color32 a, Color32 b) => a.r == b.r && a.g == b.g && a.b == b.b && a.a == b.a;
            public int GetHashCode(Color32 c) => c.r | (c.g << 8) | (c.b << 16) | (c.a << 24);
        }

        // ---- K3: the sim never sees them

        static void Play(bool heroes, int ticks, out ulong state, out ulong grid, out ulong chunks, out bool mounted)
        {
            bool old = LookProfile.Kit; LookProfile.Kit = true; LookProfile.Heroes = heroes;
            var dv = new GameObject("district").AddComponent<DistrictView>();
            try
            {
                var r = new Raid(RaidSpec.Strike(2), ViewSeed, 1, true, ViewSeed);
                dv.Init(r.District);
                mounted = dv.FoundryHeroesMounted;
                var pilots = new HlAutopilot[r.Mechs.Count];
                for (int i = 0; i < pilots.Length; i++) pilots[i] = new HlAutopilot(i);
                var inp = new PilotInput[pilots.Length];
                for (int t = 0; t < ticks; t++)
                {
                    for (int i = 0; i < pilots.Length; i++) inp[i] = pilots[i].Next(r);
                    r.Step(inp);
                    foreach (var e in r.Events) if (e.Type == HlEv.ChunkFall || e.Type == HlEv.ChunkBroken) dv.OnEvent(e);
                    r.Events.Clear();
                    if (t % 30 == 0) { dv.SetKitEye(new Vector3(r.Mechs[0].X, r.Mechs[0].Y, r.Mechs[0].Z)); dv.FoundryKitTick(); }
                }
                state = r.StateHash(); grid = r.District.Grid.Hash(); chunks = r.District.Hash();
            }
            finally { LookProfile.Kit = old; LookProfile.Heroes = true; dv.ReleaseFoundryKit(); Object.DestroyImmediate(dv.gameObject); }
        }

        [Test]
        public void K3_HeroesOnAndOff_GiveTheSameSimHashGridAndChunkBytes_Strike4242_240Ticks()
        {
            Play(false, 240, out ulong s0, out ulong g0, out ulong c0, out bool m0);
            Play(true, 240, out ulong s1, out ulong g1, out ulong c1, out bool m1);
            Assert.IsFalse(m0, "heroes off mounts none"); Assert.IsTrue(m1, "heroes on mounts them");
            Assert.AreEqual(s0, s1, "sim state hash"); Assert.AreEqual(g0, g1, "grid bytes"); Assert.AreEqual(c0, c1, "chunk state");
        }

        // ---- where they mount and what keeps them

        [Test]
        public void OnTheUndercity_NoHeroMounts()
        {
            var dv = View(new District(HlTune.Seed, null), true);
            try { Assert.IsFalse(dv.FoundryHeroesMounted); }
            finally { Drop(dv); }
        }

        [Test]
        public void LookKitOff_OrLookHeroesOff_MountsNone_AndOnMountsThemAgain()
        {
            DistrictView dv = null;
            try
            {
                dv = View(D, false); Assert.IsFalse(dv.FoundryHeroesMounted, "`look kit off`: no heroes");
                Drop(dv); dv = View(D, true); Assert.IsTrue(dv.FoundryHeroesMounted);
                LookProfile.Set("heroes", false); dv.FoundryKitLookChanged();
                Assert.IsFalse(dv.FoundryHeroesMounted, "`look heroes off`"); Assert.IsTrue(dv.FoundryKitMounted, "the kit stays");
                LookProfile.Set("heroes", true); dv.FoundryKitLookChanged();
                Assert.IsTrue(dv.FoundryHeroesMounted, "`look heroes on`");
                for (int i = 0; i < FoundryHeroes.Parts; i++) Assert.Greater(dv.FoundryHeroTrianglesOf((HeroPart)i), 0, $"`look heroes on` brings {(HeroPart)i} back with the rest");
                Assert.AreEqual(1, dv.FoundryHeroesRoot.GetComponentsInChildren<Renderer>(true).Length, "all of A and B on one renderer: one toggle");
                FoundryHeroes.On = false; dv.FoundryKitLookChanged(); Assert.IsFalse(dv.FoundryHeroesMounted, "the A/B static");
            }
            finally { Drop(dv); }
        }

        // reviewer round 1, should fix 5: a mount never leaks its mesh (heroes off/on five times, a kit re-mount, a drop)
        static int HeroMeshes() { int n = 0; foreach (var me in Resources.FindObjectsOfTypeAll<Mesh>()) if (me != null && me.name == "foundry heroes") n++; return n; }

        [Test]
        public void RepeatedMountAndUnmount_FreesTheHeroMesh_CountStaysFlat()
        {
            DistrictView dv = null; int before = HeroMeshes();
            try
            {
                dv = View(D, true);
                Assert.AreEqual(before + 1, HeroMeshes(), "one hero mesh once mounted");
                for (int i = 0; i < 5; i++)
                {
                    LookProfile.Heroes = false; dv.FoundryKitLookChanged(); Assert.AreEqual(before, HeroMeshes(), $"off {i}: freed");
                    LookProfile.Heroes = true; dv.FoundryKitLookChanged(); Assert.AreEqual(before + 1, HeroMeshes(), $"on {i}: exactly one");
                }
                bool kw = LookProfile.KitWarm;   // `look kitwalls`: re-merges the whole kit through MountFoundryKit
                try { LookProfile.KitWarm = !kw; dv.FoundryKitLookChanged(); Assert.AreEqual(before + 1, HeroMeshes(), "after the re-mount"); }
                finally { LookProfile.KitWarm = kw; }
                dv.FoundryKitLookChanged();
                Assert.AreEqual(before + 1, HeroMeshes(), "a kit re-mount keeps exactly one");
            }
            finally { Drop(dv); }
            Assert.AreEqual(before, HeroMeshes(), "none after the drop");
        }

        // fix pass 2026-11-21 (tech-artist, look item 4): the tower shell has form by day: a shadow side facing away from the key, two Slate
        // rings, grime streaks from the lip; all on the existing F material, inside the tower's triangle budget
        [Test]
        public void TheTowerShell_HasAShadowSide_TwoRings_AndGrimeStreaks()
        {
            var m = Plain(); int v0 = m.V0[(int)HeroPart.Tower], v1 = m.V1[(int)HeroPart.Tower];
            int shadow = 0, lit = 0, ringV = 0, grime = 0, mid = 0;
            for (int i = v0; i < v1; i++)
            {
                var c = m.C[i]; var p = m.V[i]; float y = Over(p.y);
                if (c.r == RInk.Slate && (Mathf.Abs(y - FoundryHeroes.RingA0) < 0.01f || Mathf.Abs(y - FoundryHeroes.RingB1) < 0.01f)) ringV++;
            }
            // the shade per vertex from a coloured build: Stone tone 1 is 200 grey here, its shades are distinct bytes
            var shaded = FoundryHeroes.Build((ink, tone, x) => new Color32(200, 200, 200, 255), new Color32(255, 154, 46, 255), true, Vector2.zero, Vector2.one);
            for (int i = shaded.V0[0]; i < shaded.V1[0]; i++)
            {
                byte r = shaded.C[i].r;
                if (r == FoundryHeroes.Shade(new Color32(200, 0, 0, 0), FoundryHeroes.ShadowShade).r) shadow++;
                else if (r == FoundryHeroes.Shade(new Color32(200, 0, 0, 0), FoundryHeroes.GrimeShade).r || r == FoundryHeroes.Shade(new Color32(200, 0, 0, 0), FoundryHeroes.ShadowShade * FoundryHeroes.GrimeShade).r
                    || r == FoundryHeroes.Shade(new Color32(200, 0, 0, 0), FoundryHeroes.MidShade * FoundryHeroes.GrimeShade).r) grime++;
                else if (r == FoundryHeroes.Shade(new Color32(200, 0, 0, 0), FoundryHeroes.MidShade).r) mid++;
                else if (r == 200) lit++;
            }
            Assert.Greater(ringV, 0, "the Slate rings at 42 and 78 percent of the height");
            Assert.Greater(shadow, 100, "a shadow side"); Assert.Greater(mid, 40, "a mid step at the turn"); Assert.Greater(lit, 100, "and a lit side");
            Assert.Greater(grime, 40, "grime streaks down from the lip");
            Assert.That(FoundryHeroes.RingA0 / FoundryHeroes.TowerH, Is.InRange(0.4f, 0.44f)); Assert.That(FoundryHeroes.RingB0 / FoundryHeroes.TowerH, Is.InRange(0.75f, 0.8f));
            Assert.IsTrue(FoundryHeroes.InShadow(Mathf.Atan2(-FoundryHeroes.KeyFlat.y, -FoundryHeroes.KeyFlat.x)), "the side away from the key is the shadow side");
            Assert.IsFalse(FoundryHeroes.InShadow(Mathf.Atan2(FoundryHeroes.KeyFlat.y, FoundryHeroes.KeyFlat.x)), "the side toward it is lit");
            Assert.LessOrEqual(m.Tris[(int)HeroPart.Tower], FoundryHeroes.TowerTris, "inside the tower's budget");
        }

        [Test]
        public void PhotoMode_AndTheHologram_KeepThemDrawn_InTheirOwnMaterials()
        {
            DistrictView dv = null; var holo = new Material(Hardlight.Runtime.Feel.HlPalette.Lit) { name = "holo" };
            try
            {
                dv = View(D, true); dv.FoundryKitTick();
                HlPhoto.On = true; dv.FoundryKitTick();
                Assert.IsTrue(dv.FoundryHeroesRoot.activeInHierarchy, "photo mode keeps them (city, not a guide)");
                HlPhoto.On = false;
                dv.Override = holo; dv.FoundryKitTick();
                Assert.IsTrue(dv.FoundryKitHidden, "the kit's skins hide under the hologram");
                Assert.IsTrue(dv.FoundryHeroesRoot.activeInHierarchy, "the heroes stay, as HlOutskirts does");
                Assert.IsTrue(ReferenceEquals(dv.FoundryKitSetMaterial, dv.FoundryHeroRenderer.sharedMaterials[0]), "in their own material");
                var swap = new ColumnSwap(); swap.Begin(dv.transform, holo);
                Assert.IsTrue(ReferenceEquals(dv.FoundryKitSetMaterial, dv.FoundryHeroRenderer.sharedMaterials[0]), "the column swap leaves them too");
                swap.End(); dv.Override = null; dv.FoundryKitTick();
            }
            finally { Drop(dv); Object.DestroyImmediate(holo); }
        }

        static HeroPart PartOf(HeroMesh m, int vertex)
        {
            for (int p = 0; p < FoundryHeroes.Parts; p++) if (vertex >= m.V0[p] && vertex < m.V1[p]) return (HeroPart)p;
            Assert.Fail($"vertex {vertex} in no part"); return default;
        }

        // ================================================================ slice B: the nuclear plant (BOARD.md "Foundry industrial scale slices
        // B-D plan", items 2, 3, 6 and 7; s13 O1, K24, K25; orchestrator ruling: the cooling tower pair is two new towers beside slice A's)

        static readonly HeroPart[] PlantParts = { HeroPart.PlantTowerA, HeroPart.PlantTowerB, HeroPart.Dome, HeroPart.TurbineHall, HeroPart.Switchyard, HeroPart.Fence };

        [Test]
        public void ThePlant_HasThePlannedSizes()
        {
            var m = Plain();
            var a = m.PartBounds[(int)HeroPart.PlantTowerA]; var b = m.PartBounds[(int)HeroPart.PlantTowerB];
            Assert.AreEqual(FoundryHeroes.PlantAH, Over(a.max.y) - FoundryHeroes.LampSize, 0.05f, "tower A 104 m (its lip lamps on the rim)");
            Assert.AreEqual(FoundryHeroes.PlantBH, Over(b.max.y) - FoundryHeroes.LampSize, 0.05f, "tower B 96 m");
            Assert.That(FoundryHeroes.PlantAH, Is.InRange(60f, 150f), "tower A in the Hero class"); Assert.That(FoundryHeroes.PlantBH, Is.InRange(60f, 150f), "tower B too");
            Assert.Greater(FoundryHeroes.PlantAH, FoundryHeroes.PlantBH, "A is the taller of the pair");
            Assert.AreEqual(2f * FoundryHeroes.BasinR(FoundryHeroes.PlantAH / FoundryHeroes.TowerH), a.size.x, 0.5f, "tower A's base scaled with its height");
            Assert.AreEqual(2f * FoundryHeroes.BasinR(FoundryHeroes.PlantBH / FoundryHeroes.TowerH), b.size.x, 0.5f, "tower B's base scaled with its height");
            // the compound is built at its design sizes and drawn PlantS times bigger by its site (grow pass 2026-11-21, relaxed K25)
            float s = FoundryHeroes.PlantS;
            Assert.That(s, Is.InRange(1.2f, 1.35f), "the grow pass's compound scale");
            var d = m.PartBounds[(int)HeroPart.Dome];
            Assert.AreEqual(70f, FoundryHeroes.DomeCrown, 1e-3f, "crown 70 in design"); Assert.AreEqual(52f, FoundryHeroes.DomeR * 2f, 1e-3f, "52 across in design");
            Assert.That(Over(d.max.y), Is.InRange(70f * s, 72f * s), "the dome's top as drawn (its crown lamps)");
            var dc = FoundryHeroes.PlantW(new Vector3(FoundryHeroes.DomeX, FoundryHeroes.Ground, FoundryHeroes.DomeZ));
            Assert.That(d.center.x, Is.EqualTo(dc.x).Within(4f * s)); Assert.That(d.max.z, Is.LessThanOrEqualTo(dc.z + (FoundryHeroes.DomeR + 4f) * s), "the ring pipe hugs the drum");
            var h = m.PartBounds[(int)HeroPart.TurbineHall];
            Assert.AreEqual(96f, FoundryHeroes.HallX1 - FoundryHeroes.HallX0); Assert.AreEqual(40f, FoundryHeroes.HallZ1 - FoundryHeroes.HallZ0);
            Assert.AreEqual(FoundryHeroes.HallTop * s, Over(h.max.y), 0.01f, "the sawtooth top as drawn"); Assert.AreEqual(8, Mathf.RoundToInt((FoundryHeroes.HallX1 - FoundryHeroes.HallX0) / FoundryHeroes.ToothPitch), "8 teeth");
            Assert.That(Over(h.max.y), Is.LessThan(Over(d.max.y) - 15f), "the ladder holds: the hall stands well under the dome");
            Assert.That(h.min.x, Is.LessThanOrEqualTo(FoundryHeroes.PlantW(new Vector3(FoundryHeroes.DomeX + FoundryHeroes.DomeR, 0f, 0f)).x), "the pipe bridge reaches the drum");
            var y = m.PartBounds[(int)HeroPart.Switchyard];
            Assert.AreEqual(FoundryHeroes.PylonH * s, Over(y.max.y), 0.01f, "the pylons as drawn"); Assert.AreEqual(6, FoundryHeroes.Pylons.Length);
            var f = m.PartBounds[(int)HeroPart.Fence];
            Assert.That(Over(f.max.y), Is.InRange(16f * s, 18f * s), "the masts are the fence's tallest (16 m and a lamp, as drawn)");
            Assert.AreEqual(12f, FoundryHeroes.FenceWallH + FoundryHeroes.FenceMeshH, "4 m wall and 8 m posts and rails (look fix)");
            Assert.AreEqual(68f, FoundryHeroes.PlantDz, "the compound 68 m north of the plan's site (K25 under the panel)");
        }

        static float Gap(Rect a, Rect b) => Mathf.Max(Mathf.Max(a.xMin - b.xMax, b.xMin - a.xMax), Mathf.Max(a.yMin - b.yMax, b.yMin - a.yMax));

        [Test]
        public void ThePlantFootprints_Keep10mFromEachOtherAndSliceA_AndThePlantStandsInsideItsFence_AndTheOutskirtsKeepOutFollows()
        {
            var a = FoundryHeroes.SliceAFootprints(); var b = FoundryHeroes.PlantFootprints();
            for (int i = 0; i < b.Length; i++)
            {
                foreach (var r in a) Assert.GreaterOrEqual(Gap(b[i], r), 10f, $"plant footprint {b[i]} vs slice A {r}");
                for (int j = i + 1; j < b.Length; j++) Assert.GreaterOrEqual(Gap(b[i], b[j]), 10f, $"plant footprints {b[i]} and {b[j]}");
            }
            // the dome, airlock, hall and bridge and the switchyard's ground pieces stand inside the fence
            var fence = FoundryHeroes.FenceRect();
            var m = Plain();
            foreach (var hp in new[] { HeroPart.Dome, HeroPart.TurbineHall })
            {
                var bb = m.PartBounds[(int)hp];
                Assert.IsTrue(bb.min.x > fence.xMin && bb.max.x < fence.xMax && bb.min.z > fence.yMin && bb.max.z < fence.yMax, $"{hp} {bb} inside the fence");
            }
            Assert.IsTrue(FoundryHeroes.YardX0 > FoundryHeroes.FenceX0 && FoundryHeroes.YardX1 < FoundryHeroes.FenceX1 && FoundryHeroes.YardZ0 > FoundryHeroes.FenceZ0 && FoundryHeroes.YardZ1 < FoundryHeroes.FenceZ1, "the switchyard inside the fence");
            // the gate on the east lane axis, closed and unlit (no glow vertex near it)
            Assert.That((FoundryHeroes.GateX0 + FoundryHeroes.GateX1) * 0.5f, Is.EqualTo(FoundryHeroes.DomeX).Within(0.5f));
            // HlOutskirts keeps its cards out of every footprint and cable corridor plus its margin
            var all = FoundryHeroes.Footprints(); var keep = Hardlight.Runtime.Feel.HlOutskirts.KeepOutRects();
            Assert.AreEqual(all.Length, keep.Length);
            Assert.AreEqual(a.Length + b.Length + FoundryHeroes.CableCorridors().Length + FoundryHeroes.FurnaceFootprints().Length + FoundryHeroes.BayFootprints().Length + FoundryHeroes.WaterFootprints().Length, all.Length);
            for (int i = 0; i < all.Length; i++) Assert.IsTrue(keep[i].xMin <= all[i].xMin - 19.9f && keep[i].yMax >= all[i].yMax + 19.9f, $"keep-out {i} grows its footprint by 20 m");
            foreach (var c in FoundryHeroes.CableCorridors()) Assert.GreaterOrEqual(c.yMin, D.Grid.D + FoundryHeroes.MinPastEdge, "no cable corridor over the grid");
        }

        // ---- K25: the play frame (fix pass 2026-11-21, reviewer round 1 must fix 1 and the orchestrator's ruling). The lens is the live one,
        // ChaseCamera.Play* (HlRunner.InkGrade sets exactly these on every raid camera: FOV 60, height 7.5, distance 19, shoulder 7), at the
        // resting pitch ChaseCamera.RestPitch (12) and HlFeel's start pitch HlLook.StartPitch (5). The limit is not the frame top: it is the
        // bottom edge of the top-centre objective panel (StrikeHud's box; the Convoy's MissionHudText box is the same), at 1920 x 1080 and at
        // 16:10, less PanelMarginPx. Each plant part's every vertex stands under it from each of its street points, camera turned toward it.

        struct Lens { public float Pitch, Fov, Height, Distance, Shoulder; }

        static Lens Live(float pitch) => new Lens { Pitch = pitch, Fov = ChaseCamera.PlayFov, Height = ChaseCamera.PlayHeight, Distance = ChaseCamera.PlayDistance, Shoulder = ChaseCamera.PlayShoulder };

        /// <summary>The lens of a mech standing at feet (xz, on the street top) with the camera turned toward `at` (ChaseCamera.Follow's
        /// placement with no wall in the way: pivot over the feet, then the shoulder and the distance in the camera's frame).</summary>
        static Vector3 LensAt(Lens l, Vector2 feet, Vector3 at, out Quaternion rot)
        {
            float yaw = Mathf.Atan2(at.x - feet.x, at.z - feet.y) * Mathf.Rad2Deg;
            rot = Quaternion.Euler(l.Pitch, yaw, 0f);
            var pivot = new Vector3(feet.x, FoundryHeroes.Ground + l.Height, feet.y);
            return pivot + rot * new Vector3(l.Shoulder, 0f, -l.Distance);
        }

        /// <summary>How far under the objective panel's bottom edge a key point must stay (canvas units, 1080 high).</summary>
        const float PanelMarginPx = 8f;

        /// <summary>The canvas a screen of this size gets (HlUi.Canvas: 1920 x 1080 reference, Expand).</summary>
        static Vector2 Canvas(float sw, float sh) { float k = Mathf.Min(sw / 1920f, sh / 1080f); return new Vector2(sw / k, sh / k); }

        /// <summary>The objective panel's bottom edge, less the margin, as a viewport y (-1..1) on a screen of this size.</summary>
        static float PanelLimit(float sw, float sh)
        {
            var c = Canvas(sw, sh);
            float bottom = Mathf.Min(Hardlight.Runtime.Mission.StrikeHud.BoxRect(c, false).yMin, Hardlight.Runtime.Mission.MissionHudText.BoxRect(c, false).yMin) - PanelMarginPx;
            return bottom / c.y * 2f - 1f;
        }

        /// <summary>The play-frame limit: the lower of the panel's edge at 16:9 and at 16:10.</summary>
        static float FrameLimit() => Mathf.Min(PanelLimit(1920f, 1080f), PanelLimit(1920f, 1200f));

        /// <summary>The north street's centreline z (the street named so in the profile; z 305 on today's map).</summary>
        static float RunZ()
        {
            foreach (var st in FoundryGen.Generate(ViewSeed).Profile.Streets) if (st.Name == "north street") return (st.Area.Z0 + st.Area.Z1) * 0.5f;
            Assert.Fail("no north street"); return 0f;
        }

        /// <summary>Slice B's street points (plan item 3, the orchestrator's four): the north street at the plate store (260), at the east lane
        /// (384) and east of it (416) for the compound; the north street's west end (140) and 260 for the tower pair.</summary>
        static List<(string, Vector2)> PlantPoints(HeroPart hp)
        {
            float z = RunZ(); Assert.That(z, Is.InRange(295f, 315f), "the north street at z 305 (slice B's street points)");
            if (hp == HeroPart.PlantTowerA || hp == HeroPart.PlantTowerB) return new List<(string, Vector2)> { ("north 140", new Vector2(140, z)), ("north 260", new Vector2(260, z)) };
            return new List<(string, Vector2)> { ("north 260", new Vector2(260, z)), ("north 384", new Vector2(384, z)), ("north 416", new Vector2(416, z)) };
        }

        [Test]
        public void K25_TheLens_IsTheLiveOne_AndThePanelEdge_Is16By9sAndLooserAt16By10()
        {
            var go = new GameObject("lens");
            try { Assert.AreEqual(ChaseCamera.RestPitch, go.AddComponent<ChaseCamera>().Pitch, "a fresh chase camera rests at RestPitch"); }
            finally { Object.DestroyImmediate(go); }
            Assert.Less(Hardlight.Runtime.Feel.HlLook.StartPitch, ChaseCamera.RestPitch, "the start look is the flatter one; the rest pitch binds");
            float wide = PanelLimit(1920f, 1080f), tall = PanelLimit(1920f, 1200f);
            Assert.That(wide, Is.EqualTo(1f - 2f * (16f + 134f + PanelMarginPx) / 1080f).Within(1e-4f), "the box spans y 16-150 from the top at 1080");
            Assert.Greater(tall, wide, "16:10 has more room over the panel's edge, so 16:9 binds");
            Assert.AreEqual(wide, FrameLimit());
            Debug.Log($"K25 limit: viewport y {wide:0.000} at 16:9, {tall:0.000} at 16:10; at pitch {ChaseCamera.RestPitch} and FOV {ChaseCamera.PlayFov} that is " +
                      $"{Mathf.Atan(wide * Mathf.Tan(ChaseCamera.PlayFov * 0.5f * Mathf.Deg2Rad)) * Mathf.Rad2Deg - ChaseCamera.RestPitch:0.0} deg over the horizon");
        }

        // K25 for slice B: since the grow pass (2026-11-21) the relaxed rule binds (K25_Relaxed_EachPlantAndWorksPart_... below); the strict
        // "under the panel's bottom edge, turned toward it" test retired with it (the compound and the pair now rise beside the panel).

        /// <summary>Whether the lens-to-target line passes through slice A's tower (its shell's radius at each sample's height).</summary>
        static bool BehindSliceATower(Vector3 lens, Vector3 t)
        {
            for (int i = 1; i < 400; i++)
            {
                var p = Vector3.Lerp(lens, t, i / 400f); float y = Over(p.y);
                if (y < 0f || y > FoundryHeroes.TowerH) continue;
                float r = y < FoundryHeroes.TowerSkirtH ? FoundryHeroes.TowerBaseD * 0.5f : FoundryHeroes.TowerR(y);
                if (Vector2.Distance(new Vector2(p.x, p.z), new Vector2(FoundryHeroes.TowerX, FoundryHeroes.TowerZ)) < r) return true;
            }
            return false;
        }

        /// <summary>The dome's one street point with no clear line at seed 4242, at the 6 m eye or the resting lens (BOARD.md, slice B notes:
        /// the grid's buildings cut it). Named, and asserted blocked, so the exception goes stale loudly when the map or the dome moves.</summary>
        const string DomeBlockedPoint = "north 260";

        [Test]
        public void ThePlant_IsInSight_FromItsStreets_DomeFromAllButItsNamedException_AndFrom3Of14_TowersFrom3_AndThePairClearOfSliceAsTower()
        {
            var g = D.Grid; var eyes = Eyes(D); var log = new StringBuilder("plant sight (eye 6 m, seed 4242):\n"); float y = FoundryHeroes.Ground + 6f;
            var plantEyes = new List<(string, Vector3)>();
            foreach (var (n, f) in PlantPoints(HeroPart.Dome)) plantEyes.Add((n, new Vector3(f.x + 0.5f, y, f.y + 0.5f)));
            plantEyes.Add(("east lane", new Vector3(384.5f, y, 330.5f)));
            // the dome's top third: its crown, and points on its face toward each eye at 50 and 70 degrees of elevation (all over 52 m)
            Vector3[] Dome(Vector3 eye)
            {
                // as drawn: through the compound's site (grow pass)
                var c = FoundryHeroes.PlantW(new Vector3(FoundryHeroes.DomeX, FoundryHeroes.Ground + FoundryHeroes.DrumH, FoundryHeroes.DomeZ)); var to = new Vector3(eye.x - c.x, 0f, eye.z - c.z).normalized;
                var l = new List<Vector3> { FoundryHeroes.Top(HeroPart.Dome) + Vector3.up }; float rr = (FoundryHeroes.DomeR + 1f) * FoundryHeroes.PlantS;
                foreach (float e in new[] { 50f, 70f }) { float el = e * Mathf.Deg2Rad; l.Add(c + to * (rr * Mathf.Cos(el)) + Vector3.up * (rr * Mathf.Sin(el))); }
                return l.ToArray();
            }
            bool Sees(Vector3 eye, Vector3[] ts) { foreach (var t in ts) if (Clear(g, eye, t)) return true; return false; }
            var rest = Live(ChaseCamera.RestPitch); var miss = new List<string>(); var fallback = new List<string>(); int byEye = 0; bool exceptionSeen = false;
            foreach (var (n, e) in plantEyes)
            {
                bool ok = Sees(e, Dome(e)), lensOk = false;
                if (ok) byEye++;
                else
                {
                    var lens = LensAt(rest, new Vector2(e.x, e.z), FoundryHeroes.Top(HeroPart.Dome), out _);
                    lensOk = Sees(lens, Dome(lens));
                    if (lensOk) fallback.Add(n);
                }
                log.Append($"dome from {n}: {(ok ? "Y (6 m eye)" : lensOk ? "Y (resting lens fallback)" : "n")}\n");
                if (n == DomeBlockedPoint)
                {
                    exceptionSeen = true;
                    Assert.IsFalse(ok || lensOk, $"the dome is now in sight from {DomeBlockedPoint}: drop the DomeBlockedPoint exception\n{log}");
                }
                else if (!ok && !lensOk) miss.Add(n);
            }
            Assert.IsTrue(exceptionSeen, "the named exception is one of the dome's street points");
            Assert.IsEmpty(miss, $"the dome's top third from every listed street point but {DomeBlockedPoint}\n{log}");
            Assert.GreaterOrEqual(byEye, 2, $"at least 2 of the 4 points see the dome from the 6 m eye, not only the lens\n{log}");
            log.Append($"resting lens fallback used at: {(fallback.Count == 0 ? "none" : string.Join(", ", fallback))}\n");
            int seen = 0; foreach (var (n, e) in eyes) if (Sees(e, Dome(e))) seen++;
            log.Append($"dome from slice A's street points: {seen}\n"); Assert.GreaterOrEqual(seen, 3, "the dome from 3 or more of slice A's street points\n" + log);
            var towerEyes = new List<(string, Vector3)>(plantEyes); towerEyes.Add(("north 140", new Vector3(140.5f, y, RunZ() + 0.5f)));
            foreach (var hp in new[] { HeroPart.PlantTowerA, HeroPart.PlantTowerB })
            {
                var lip = new[] { FoundryHeroes.Top(hp) + Vector3.up }; int k = 0;
                foreach (var (n, e) in towerEyes) if (Sees(e, lip)) k++;
                foreach (var (n, e) in eyes) if (Sees(e, lip)) k++;
                log.Append($"{hp} lip from the plant's 5 and slice A's street points: {k}\n");
                Assert.GreaterOrEqual(k, 3, $"{hp} from 3 or more street points\n{log}");
                // never behind slice A's tower from its own K25 points (the pair reads as two towers, not one)
                foreach (var (n, f) in PlantPoints(hp))
                    Assert.IsFalse(BehindSliceATower(LensAt(rest, f, FoundryHeroes.Top(hp), out _), FoundryHeroes.Top(hp)), $"{hp}'s lip hidden behind slice A's tower from {n}");
            }
            Debug.Log(log.ToString());
        }

        static float HueDeg(Color c) { Color.RGBToHSV(c, out float h, out _, out _); return h * 360f; }
        static Color Raw(uint k) => new Color(((k >> 16) & 255) / 255f, ((k >> 8) & 255) / 255f, (k & 255) / 255f);

        [Test]
        public void TheReactorGreen_IsFaint_Hue120To150_And40DegreesOffEveryCyan()
        {
            var g = FoundryHeroes.ReactorGreen; Color.RGBToHSV(g, out float h, out _, out float v);
            Assert.That(h * 360f, Is.InRange(120f, 150f), "hue"); Assert.LessOrEqual(v, 0.6f, "value 60 percent or less");
            Color32 gv = FoundryHeroes.ReactorGlow; float hv = HueDeg(gv);
            Assert.That(hv, Is.InRange(120f, 150f), "the glow vertex keeps the hue");
            foreach (byte ink in new[] { RInk.NeonCyan, RInk.WinCyan, RInk.Holo })
            {
                float hc = HueDeg(Raw(RInk.Rgb[ink]));
                Assert.GreaterOrEqual(Mathf.Abs(Mathf.DeltaAngle(h * 360f, hc)), 40f, $"40 degrees off ink {ink}");
                Assert.GreaterOrEqual(Mathf.Abs(Mathf.DeltaAngle(hv, hc)), 40f, $"the vertex 40 degrees off ink {ink}");
            }
            Assert.Less(Mathf.Max(gv.r, Mathf.Max(gv.g, gv.b)), DistrictView.HeroLamp.r, "fainter than a Sodium lamp");
        }

        // ---- the uplink tower stays the one read (plan item 6: every glowing plant part 3 degrees or more off it in azimuth from the 5 run
        // points and the insertion; its top's line to the sky clear of every plant piece). From run x 450 and 550 the hall's glazing, the
        // switchyard's gantry lamps and the east masts stand right behind the uplink tower. Fix pass (reviewer round 1, should fix 4; the rule
        // change goes to the architect): a glow within 3 degrees of its azimuth passes only if the line from the eye to it runs through the
        // uplink's body (the 48 m spire base or the 8 m mast over it), not merely under its top, so nothing glows beside the mast.

        /// <summary>The uplink's solid body (world boxes): the spire base and the mast over it (FoundryGen's boxes, on the street top).</summary>
        static Bounds[] UplinkBody(DistrictProfile p)
        {
            float g = FoundryHeroes.Ground; int ux = p.Spire.CX - p.UplinkW / 2, uz = p.Spire.CZ - p.UplinkW / 2;
            var b = new Bounds(); b.SetMinMax(new Vector3(p.Spire.X0, g, p.Spire.Z0), new Vector3(p.Spire.X1, g + p.SpireH, p.Spire.Z1));
            var mast = new Bounds(); mast.SetMinMax(new Vector3(ux, g + p.SpireH, uz), new Vector3(ux + p.UplinkW, g + p.UplinkTop, uz + p.UplinkW));
            return new[] { b, mast };
        }

        static bool Hidden(Bounds[] body, Vector3 eye, Vector3 v)
        {
            var d = v - eye; float len = d.magnitude; var ray = new Ray(eye, d / len);
            foreach (var b in body) if (b.IntersectRay(ray, out float t) && t < len - 0.5f) return true;
            return false;
        }

        [Test]
        public void FromTheRunAndTheInsertion_EveryPlantGlow_Is3DegreesOffTheUplinkTower_OrBehindItsBody_AndItsSkyLineIsClear()
        {
            var p = FoundryGen.Generate(ViewSeed).Profile; var m = Plain(); float runZ = p.Streets[0].Area.CZ + 0.5f; var body = UplinkBody(p);
            var eyes = new List<Vector3>(); for (int k = 0; k < 5; k++) eyes.Add(new Vector3(150 + 100 * k + 0.5f, 7f, runZ));
            eyes.Add(new Vector3(p.Insert[0] + 0.5f, 7f, p.Insert[1] + 0.5f));
            var top = new Vector3(p.Spire.CX + 0.5f, FoundryHeroes.Ground + p.UplinkTop, p.Spire.CZ + 0.5f);
            int lo = m.V0[(int)FoundryHeroes.PlantFirst], behind = 0; float worst = 999f;
            // the body test bites: from the insertion, a point 150 m past the spire straight behind its base is hidden; one 2.5 degrees off its
            // azimuth whose line crosses the spire's distance at 70 m (beside the 8 m mast, inside the old "3 degrees under its top" pass) is not
            var e0 = eyes[eyes.Count - 1]; var to = new Vector2(top.x - e0.x, top.z - e0.z); float dist = to.magnitude; to /= dist;
            var behindBase = new Vector3(e0.x + to.x * (dist + 150f), e0.y + (FoundryHeroes.Ground + 20f - e0.y) * (dist + 150f) / dist, e0.z + to.y * (dist + 150f));
            var side = (Vector2)(Quaternion.Euler(0f, 0f, 2.5f) * to); float yBeside = e0.y + (FoundryHeroes.Ground + 70f - e0.y) * (dist + 150f) / dist;
            var beside = new Vector3(e0.x + side.x * (dist + 150f), yBeside, e0.z + side.y * (dist + 150f));
            Assert.IsTrue(Hidden(body, e0, behindBase), "a glow straight behind the spire base is hidden");
            Assert.IsFalse(Hidden(body, e0, beside), "a glow beside the mast at 70 m is not");
            foreach (var eye in eyes)
            {
                float sb = Bearing(eye, top.x, top.z);
                foreach (int i in m.Glow)
                {
                    if (i < lo) continue;
                    float d = Mathf.Abs(Mathf.DeltaAngle(Bearing(eye, m.V[i].x, m.V[i].z), sb));
                    if (d >= 3f) { worst = Mathf.Min(worst, d); continue; }
                    behind++;
                    Assert.IsTrue(Hidden(body, eye, m.V[i]), $"a {PartOf(m, i)} glow at {m.V[i]} is {d:0.0} deg off the uplink tower from {eye} and not behind its body");
                }
                var ray = new Ray(top, (top - eye).normalized);
                foreach (var hp in PlantParts) Assert.IsFalse(m.PartBounds[(int)hp].IntersectRay(ray), $"{hp} stands in the uplink tower's sky line from {eye}");
                foreach (var hp in FurnaceParts) Assert.IsFalse(m.PartBounds[(int)hp].IntersectRay(ray), $"{hp} stands in the uplink tower's sky line from {eye}");
                foreach (var hp in BayParts) Assert.IsFalse(m.PartBounds[(int)hp].IntersectRay(ray), $"{hp} stands in the uplink tower's sky line from {eye}");
            }
            Debug.Log($"plant glows: nearest clear one {worst:0.0} deg off the uplink tower; {behind} glow vertices within 3 deg sit behind its body");
        }

        // ---- s13 K21(d) (reviewer round 1, should fix 5): from the insertion pad centre every hero stands 15 degrees or more off the bearing to
        // the uplink tower (T): slice A's tower and stack, the plant pair, the dome, the works and the bay's parts. The hall and switchyard are
        // Big class, not heroes (plan item 3), and are held to 13 since the grow pass (hall 13.4, switchyard 16.4 as measured).

        [Test]
        public void K21d_FromTheInsertionPad_HeroesAre15DegreesOrMore_AndBigClassHallAndSwitchyard13_OffTheBearingToTheUplink()
        {
            var p = FoundryGen.Generate(ViewSeed).Profile; var pad = new Vector3(p.Insert[0] + 0.5f, 7f, p.Insert[1] + 0.5f);
            float t = Bearing(pad, p.Spire.CX + 0.5f, p.Spire.CZ + 0.5f); var log = new StringBuilder($"K21(d) from the pad ({p.Insert[0]}, {p.Insert[1]}), T at {t:0.0} deg:\n");
            foreach (var hp in new[] { HeroPart.Tower, HeroPart.Stack, HeroPart.PlantTowerA, HeroPart.PlantTowerB, HeroPart.Dome, HeroPart.TurbineHall, HeroPart.Switchyard, HeroPart.Furnace, HeroPart.Stoves, HeroPart.Chimney, HeroPart.GasPlant, HeroPart.AssemblyBay, HeroPart.GantryCrane, HeroPart.WarMachine })
            {
                // the hall and the switchyard are Big class, not heroes (plan item 3: "the hall's nearest corner 13, Big class"): since the grow
                // pass moved the compound east of slice A's tower they are held to the plan's 13, the heroes to K21(d)'s 15
                bool big = hp == HeroPart.TurbineHall || hp == HeroPart.Switchyard; float need = big ? 13f : 15f;
                var c = FoundryHeroes.Top(hp); float d = Mathf.Abs(Mathf.DeltaAngle(Bearing(pad, c.x, c.z), t));
                log.Append($"{hp}: {d:0.0} deg off T{(big ? " (Big class)" : "")}\n");
                Assert.GreaterOrEqual(d, need, $"{hp} from the insertion pad\n{log}");
            }
            Debug.Log(log.ToString());
        }

        // ---- slice A unchanged (reviewer round 1, must fix 2): slice A's mesh data (positions, normals, colours, uvs and its set and glow
        // triangles) hash to the value its builder gave on main d5a5e540 (recorded in the Editor from that commit's FoundryHeroes.cs, built
        // alone, with the colour function below). Slices C and D move the shared builder again; this pin says whether slice A moved with it.

        /// <summary>Slice A's hash from main d5a5e540 (FoundryHeroes.cs at that commit, built in the Editor 2026-11-21).</summary>
        const ulong SliceAPin = 0xf47989e6fd8d4c50UL;

        static Color32 PinColour(byte ink, int tone, float x) => new Color32(ink, (byte)tone, (byte)(Mathf.FloorToInt(x) & 255), 255);

        /// <summary>FNV-1a over the first vEnd vertices (position, normal, colour, uv) and every set and glow triangle whose first index is under vEnd.</summary>
        public static ulong MeshHash(List<Vector3> v, List<Vector3> n, List<Color32> c, List<Vector2> uv, List<int> set, List<int> glow, int vEnd)
        {
            ulong h = 14695981039346656037UL;
            void U(uint x) { for (int k = 0; k < 4; k++) { h ^= (x >> (8 * k)) & 255u; h *= 1099511628211UL; } }
            void F(float x) => U((uint)System.BitConverter.SingleToInt32Bits(x));
            U((uint)vEnd);
            for (int i = 0; i < vEnd; i++) { F(v[i].x); F(v[i].y); F(v[i].z); F(n[i].x); F(n[i].y); F(n[i].z); U((uint)(c[i].r | c[i].g << 8 | c[i].b << 16 | c[i].a << 24)); F(uv[i].x); F(uv[i].y); }
            foreach (var list in new[] { set, glow })
            {
                int tris = 0;
                for (int i = 0; i + 2 < list.Count; i += 3) if (list[i] < vEnd) { U((uint)list[i]); U((uint)list[i + 1]); U((uint)list[i + 2]); tris++; }
                U((uint)tris);
            }
            return h;
        }

        [Test]
        public void SliceA_MeshData_IsByteIdentical_ToMainD5a5e540()
        {
            var m = FoundryHeroes.Build(PinColour, new Color32(255, 154, 46, 255), true, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.9f));
            int vEnd = m.V1[(int)HeroPart.PipeRun];
            Assert.AreEqual(0, m.V0[(int)HeroPart.Tower], "slice A is built first");
            ulong h = MeshHash(m.V, m.N, m.C, m.Uv, m.Set, m.Glow, vEnd);
            Debug.Log($"slice A: {vEnd} vertices, hash 0x{h:x16} (pin 0x{SliceAPin:x16})");
            Assert.AreEqual(SliceAPin, h, "slice A's mesh data moved: a shared builder change leaked into it");
        }

        // ---- slice B pinned: slices A and B's mesh data (every vertex up to the fence's last, and their set and glow triangles) hash to the
        // recorded value (PinColour). First recorded on 8acd37bb (slice B's tip): 0x842d8bc4e85ae840. Re-recorded 2026-11-21, cause: the grow
        // pass under the relaxed K25 (tech-artist; orchestrator: "pins for B and C move on purpose"): the pair 132 and 122 m, the compound
        // through PlantSite (S 1.25), the hall 38 + 8 m in design, the north pylons re-pitched. Batch EditMode on the grow-pass tree.

        /// <summary>Slices A and B's hash, grow pass (batch EditMode, 2026-11-21).</summary>
        const ulong SliceABPin = 0x43f0fe560e8a6180UL;

        [Test]
        public void SliceB_MeshData_IsPinned_GrowPass20261121()
        {
            var m = FoundryHeroes.Build(PinColour, new Color32(255, 154, 46, 255), true, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.9f));
            int vEnd = m.V1[(int)HeroPart.Fence];
            Assert.AreEqual(m.V1[(int)HeroPart.PipeRun], m.V0[(int)FoundryHeroes.PlantFirst], "slice B follows slice A");
            ulong h = MeshHash(m.V, m.N, m.C, m.Uv, m.Set, m.Glow, vEnd);
            Debug.Log($"slices A and B: {vEnd} vertices, hash 0x{h:x16} (pin 0x{SliceABPin:x16})");
            Assert.AreEqual(SliceABPin, h, "slice B's mesh data moved (pin re-recorded once in the grow pass, 2026-11-21): record it again only with a dated cause line");
        }

        // ---- slice C pinned: slices A, B and C's mesh data (every vertex up to the gas plant's last, and their set and glow triangles) hash
        // to the recorded value (PinColour). First recorded on cf641eb2 (slice C's fix-pass tip): 0xee9eb488b6c8bdf3. Re-recorded 2026-11-21,
        // cause: the grow pass under the relaxed K25 (tech-artist; orchestrator: "pins for B and C move on purpose"): the works through
        // WorksSite (S 1.3 about (-130, 400)), the catcher and scrubbers lower in design. Slice D and the water append after the gas plant.

        // Re-recorded 2026-11-23 (batch EditMode), cause: the tech-artist's flare (FlareH 8, FlareW 5.5, taper 0.5, a white-hot core pair) and
        // MonitorBoost 2.2; was 0x9a078e5cc5b648c0. Before: kr0's "Taller furnace only" (K25's furnace exception): the shaft to 55, the head
        // frame's deck to 77, the skip bridge and uptakes with them; was 0x08dac1c8500b5bdb. Before (2026-11-23): the furnace in-play read: the
        // cast house monitor in MonitorGlow (HeatLevel x MonitorBoost 2.5) and the gas flare on the deck (FlareGlow). Was 0x727b6cd1724da386.
        /// <summary>Slices A, B and C's hash, the taller furnace (batch EditMode, 2026-11-23).</summary>
        const ulong SliceABCPin = 0xa05a52c28db29884UL;

        [Test]
        public void SliceC_MeshData_IsPinned_GrowPass20261121()
        {
            var m = FoundryHeroes.Build(PinColour, new Color32(255, 154, 46, 255), true, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.9f));
            int vEnd = m.V1[(int)HeroPart.GasPlant];
            Assert.AreEqual(m.V1[(int)HeroPart.Fence], m.V0[(int)FoundryHeroes.FurnaceFirst], "slice C follows slice B");
            ulong h = MeshHash(m.V, m.N, m.C, m.Uv, m.Set, m.Glow, vEnd);
            Debug.Log($"slices A, B and C: {vEnd} vertices, hash 0x{h:x16} (pin 0x{SliceABCPin:x16})");
            Assert.AreEqual(SliceABCPin, h, "slice C's mesh data moved (pin re-recorded once in the grow pass, 2026-11-21): record it again only with a dated cause line");
        }

        // ---- the look fix (2026-11-21, ASSET-088 r2): the dome is rusted and streaked, its green is panels, the airlock is not Slate, the
        // pylons and the fence read at distance; all vertex colour and widths on the existing materials

        [Test]
        public void ThePlantLook_DomeRustAndGrime_GreenPanels_StoneAirlock_ThickPylons_TallPostedFence()
        {
            var m = Plain(); int d0 = m.V0[(int)HeroPart.Dome], d1 = m.V1[(int)HeroPart.Dome];
            // rust strips: Rust tone 0 (the ring pipe is tone 1) on the drum and the dome
            int rust = 0; for (int i = d0; i < d1; i++) if (m.C[i].r == RInk.Rust && m.C[i].g == 0) rust++;
            int rustStrips = 0; for (int k = 0; k < FoundryHeroes.DrumStreaks; k++) if (FoundryHeroes.DrumStreakRust(k)) rustStrips++;
            Assert.GreaterOrEqual(rust, rustStrips * 4 + 8, "rust strips down the drum and the dome");
            // grime strips: a build where Stone tone 0 is a distinct grey, so the grime shade shows as one byte value
            var shaded = FoundryHeroes.Build((ink, tone, x) => ink == RInk.Stone && tone == 0 ? new Color32(200, 200, 200, 255) : new Color32(ink, (byte)tone, 0, 255), new Color32(255, 154, 46, 255), true, Vector2.zero, Vector2.one);
            byte gr = FoundryHeroes.Shade(new Color32(200, 0, 0, 0), FoundryHeroes.GrimeShade).r; int grime = 0;
            for (int i = shaded.V0[(int)HeroPart.Dome]; i < shaded.V1[(int)HeroPart.Dome]; i++) { var c = shaded.C[i]; if (c.r == gr && c.g == gr && c.b == gr) grime++; }
            Assert.GreaterOrEqual(grime, (FoundryHeroes.DrumStreaks - rustStrips) * 4, "grime strips on the drum and the dome");
            Assert.Less(FoundryHeroes.StreakW, 2f * Mathf.PI * FoundryHeroes.DomeR / FoundryHeroes.DomeSegs, "strips narrower than a shell quad (streaks, not patches)");
            // the green: panels PanelW wide, not 1.2 m lines; on the dome only
            Assert.GreaterOrEqual(FoundryHeroes.PanelW, 3f, "panels, not slits");
            int greens = 0; var gv = FoundryHeroes.ReactorGlow;
            foreach (int i in m.Glow) if (m.C[i].r == gv.r && m.C[i].g == gv.g && m.C[i].b == gv.b) { greens++; Assert.AreEqual(HeroPart.Dome, PartOf(m, i)); }
            Assert.AreEqual((FoundryHeroes.DrumPanels + FoundryHeroes.DomePanels * 2) * 6, greens, "12 drum panels and 8 two-step dome panels");
            // the airlock: no Slate vertex at its foot (it read teal)
            var al0 = FoundryHeroes.PlantW(new Vector3(FoundryHeroes.AirlockX0, FoundryHeroes.Ground + FoundryHeroes.AirlockH, FoundryHeroes.AirlockZ0)); var al1 = FoundryHeroes.PlantW(new Vector3(FoundryHeroes.AirlockX1, 0f, 0f));
            for (int i = d0; i < d1; i++)
            {
                var v = m.V[i];
                if (v.x >= al0.x && v.x <= al1.x && v.z <= al0.z + 0.01f && v.y <= al0.y)
                    Assert.AreNotEqual(RInk.Slate, m.C[i].r, $"airlock vertex {v} is Slate");
            }
            // the pylons: legs 1 m or more, cables 0.3 m or more (they read past 150 m)
            Assert.GreaterOrEqual(FoundryHeroes.PylonLegW, 1f); Assert.GreaterOrEqual(FoundryHeroes.CableR, 0.3f); Assert.GreaterOrEqual(FoundryHeroes.PylonBraceW, 0.6f);
            // the fence: 12 m with its outrigger over it, a post every 18 m or closer
            var f = m.PartBounds[(int)HeroPart.Fence];
            Assert.GreaterOrEqual(FoundryHeroes.FenceWallH + FoundryHeroes.FenceMeshH, 12f, "a 12 m security fence");
            Assert.LessOrEqual(FoundryHeroes.PostPitch, 18f, "posts read as a fence, not a rail");
            Assert.LessOrEqual(m.Tris[(int)HeroPart.Fence], FoundryHeroes.FenceTris);
            Assert.That(Over(f.max.y), Is.InRange(16f * FoundryHeroes.PlantS, 18f * FoundryHeroes.PlantS), "the masts still stand over the fence (as drawn)");
        }
    
        // ================================================================ slice C: the blast furnace works past the west edge (BOARD.md
        // "Foundry industrial scale slices B-D plan", items 2, 4, 6 and 7; s13 O2, K21, K25; look ASSET-090 r2 ink, key art ASSET-093 r2).
        // Placement is the implementer's (the coordinator's guidance: seen from the west streets and the smelter yard in the gameplay frame):
        // the furnace at (-230, 400), the stoves north of it at x -248, the chimney south-west at (-290, 355), every vertex under the
        // objective panel from the three street points below.

        static readonly HeroPart[] FurnaceParts = { HeroPart.Furnace, HeroPart.Stoves, HeroPart.Chimney, HeroPart.GasPlant };
        /// <summary>Slice C's heroes (the sight and camera-turned K25 rules); the gas plant is their near-ground bulk, held to K25 at any yaw.</summary>
        static readonly HeroPart[] FurnaceHeroes = { HeroPart.Furnace, HeroPart.Stoves, HeroPart.Chimney };

        /// <summary>The west road's centreline x (x 118-142 on today's map).</summary>
        static float WestRoadX()
        {
            foreach (var st in FoundryGen.Generate(ViewSeed).Profile.Streets) if (st.Name == "west road") return (st.Area.X0 + st.Area.X1) * 0.5f;
            Assert.Fail("no west road"); return 0f;
        }

        /// <summary>Slice C's street points: the west road at z 260 (the plan's), the north street's west end at 140 (the plan's), and the
        /// smelter yard's east lane at (144, 340), between the smelter (x 92-132) and the yard's gate side (the plan's "inside Strike site 2"
        /// at (110, 372) is the smelter's own floor plan).</summary>
        static List<(string, Vector2)> FurnacePoints()
        {
            Assert.That(WestRoadX(), Is.InRange(125f, 135f), "the west road at x 130 (slice C's street points)");
            Assert.Greater(144f, (float)FoundryGen.Generate(ViewSeed).Profile.Smelter.X1, "the smelter yard point stands east of the smelter, in its yard");
            return new List<(string, Vector2)>
        {
            ("west road 260", new Vector2(WestRoadX(), 260f)), ("north 140", new Vector2(140f, RunZ())), ("smelter yard", new Vector2(144f, 340f)),
        };
        }

        /// <summary>Slice C's K25 points (fix pass, 2026-11-21): the three street points and the west road at z 400, the capture set's best
        /// gameplay read (the road runs straight at the works).</summary>
        static List<(string, Vector2)> FurnaceFramePoints() { var l = FurnacePoints(); l.Add(("west road 400", new Vector2(WestRoadX(), 400f))); return l; }

        [Test]
        public void TheFurnaceWorks_HaveThePlannedSizes()
        {
            // the fix pass's sizes (2026-11-21, kr0 "huge": wider and bulkier, not taller; the plan's hearth 24, bosh 28, shaft 14, stoves 14)
            var m = Plain();
            Assert.AreEqual(32f, 2f * FoundryHeroes.HearthR, "hearth 32 across"); Assert.AreEqual(36f, 2f * FoundryHeroes.BoshR, "bosh 36 across");
            Assert.AreEqual(26f, FoundryHeroes.BoshY, "at 26 m"); Assert.AreEqual(18f, 2f * FoundryHeroes.ShaftTopR, "the shaft cone to 18");
            Assert.AreEqual(55f, FoundryHeroes.ShaftTopY, "at 55 (kr0 2026-11-23, taller furnace only; was 48)"); Assert.AreEqual(77f, FoundryHeroes.FrameDeckY, "the head frame's deck at 77 (was 70)");
            Assert.AreEqual(28f, 2f * FoundryHeroes.FrameHalf, "a 28 m head frame (its corners clear the bosh)");
            Assert.Greater(FoundryHeroes.FrameHalf * Mathf.Sqrt(2f) - FoundryHeroes.FrameColW, FoundryHeroes.BoshR, "the columns stand outside the bosh");
            Assert.Greater(FoundryHeroes.BustleR - FoundryHeroes.BustlePipeR, FoundryHeroes.FrameHalf * Mathf.Sqrt(2f) + FoundryHeroes.FrameColW, "the bustle ring passes outside the columns");
            var f = m.PartBounds[(int)HeroPart.Furnace];
            float ws = FoundryHeroes.WorksS;
            Assert.That(ws, Is.InRange(1.2f, 1.45f), "the grow pass's works scale");
            float flareTip = FoundryHeroes.FrameDeckY + FoundryHeroes.FlareStackH + FoundryHeroes.FlareH;   // the furnace read (2026-11-23): the flare stands over the rail and lamps
            Assert.That(Over(f.max.y), Is.InRange((flareTip - 0.5f) * ws, (flareTip + 0.5f) * ws), "the flare's tip as drawn, over the head frame's deck");
            Assert.AreEqual(52f, FoundryHeroes.CastX1 - FoundryHeroes.CastX0, "the cast house 52 m wide"); Assert.AreEqual(80f, FoundryHeroes.CastZ1 - FoundryHeroes.CastZ0, "and 80 m long");
            Assert.AreEqual(20f, FoundryHeroes.CastH, "20 m walls (they read over the edge wall from the streets)");
            var st = m.PartBounds[(int)HeroPart.Stoves];
            Assert.AreEqual(3, FoundryHeroes.StoveZs.Length, "three stoves"); Assert.AreEqual(20f, 2f * FoundryHeroes.StoveR, "20 across"); Assert.AreEqual(50f, FoundryHeroes.StoveTop, "50 to the dome top");
            Assert.That(Over(st.max.y), Is.InRange(56f * ws, 66f * ws), "the flues' inverted U stands over the domes");
            Assert.AreEqual(3.5f, 2f * FoundryHeroes.FlueR, 1e-3f, "3.5 m flues");
            for (int i = 0; i + 1 < FoundryHeroes.StoveZs.Length; i++) Assert.Greater(FoundryHeroes.StoveZs[i + 1] - FoundryHeroes.StoveZs[i], 2f * FoundryHeroes.StoveR + 3f, "the stoves stand apart");
            var c = m.PartBounds[(int)HeroPart.Chimney];
            Assert.AreEqual(84f, FoundryHeroes.ChimH); Assert.AreEqual(10f, 2f * FoundryHeroes.ChimR(0f), 1e-3f, "10 across at the foot"); Assert.AreEqual(6.4f, 2f * FoundryHeroes.ChimR(FoundryHeroes.ChimH), 1e-3f, "6.4 at the mouth");
            Assert.AreEqual(84f * ws, Over(c.max.y), 0.05f * ws, "the chimney's mouth is its top as drawn (the lamps hang under it)");
            float frameTop = Over(f.max.y) - (FoundryHeroes.FlareStackH + FoundryHeroes.FlareH) * ws;   // the flare is a light on the deck, not mass
            Assert.That(Over(c.max.y), Is.GreaterThan(frameTop), "the chimney is the works' tallest mass (over the taller head frame, kr0 2026-11-23)");
            // the gas plant: low and wide, never over the heroes
            var gp = m.PartBounds[(int)HeroPart.GasPlant];
            Assert.That(Over(gp.max.y), Is.InRange(32f * ws, FoundryHeroes.StoveTop * ws), "the scrubbers stand under the stove tops (grow pass: 11 m lower in design, under the panel from the west road)");
            Assert.Greater(gp.size.z, 250f, "the gas main runs the works' length (z)"); Assert.Greater(gp.size.x, 150f, "and across to the stoves (x)");
            Assert.AreEqual(4f, 2f * FoundryHeroes.GasMainR, "a 4 m gas main"); Assert.AreEqual(22f, FoundryHeroes.GasMainY, "at 22 m");
            // every part at x -40 or less (plan item 4)
            foreach (var hp in FurnaceParts) Assert.LessOrEqual(m.PartBounds[(int)hp].max.x, -FoundryHeroes.MinPastEdge, $"{hp} at x -40 or less");
            // the downcomer leaves over the throat at UptakeY and ends inside the chimney's shell at DowncomerInY
            var dc = FoundryHeroes.DowncomerPath(); var end = dc[dc.Count - 1];
            Assert.AreEqual(FoundryHeroes.Ground + FoundryHeroes.UptakeY, dc[0].y, 1e-3f); Assert.AreEqual(FoundryHeroes.FurnX, dc[0].x, 1e-3f);
            Assert.AreEqual(FoundryHeroes.Ground + FoundryHeroes.DowncomerInY, end.y, 1e-3f);
            Assert.Less(Vector2.Distance(new Vector2(end.x, end.z), new Vector2(FoundryHeroes.ChimX, FoundryHeroes.ChimZ)), FoundryHeroes.ChimR(FoundryHeroes.DowncomerInY), "the downcomer ends inside the chimney's shell");
            foreach (var p in dc) Assert.Less(Over(p.y), FoundryHeroes.FrameDeckY - 0.6f - FoundryHeroes.DowncomerR, "the arc passes under the top deck");
            // it leaves the head frame between two columns (never through one)
            for (int i = 0; i + 1 < dc.Count; i++)
                foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f })
                {
                    var col = new Vector2(FoundryHeroes.FurnX + sx * FoundryHeroes.FrameHalf, FoundryHeroes.FurnZ + sz * FoundryHeroes.FrameHalf);
                    for (int k = 0; k <= 8; k++) { var q = Vector3.Lerp(dc[i], dc[i + 1], k / 8f); Assert.Greater(Vector2.Distance(new Vector2(q.x, q.z), col), FoundryHeroes.DowncomerR + FoundryHeroes.FrameColW * 0.75f, "the downcomer clears the head frame's columns"); }
                }
            // reviewer round 1, should fix 6: no span of the arc hangs more than 30 m (horizontal) between the head frame, its supports and the chimney
            var holds = new List<Vector2> { new Vector2(FoundryHeroes.FurnX - FoundryHeroes.FrameHalf, FoundryHeroes.FurnZ) };
            foreach (float t in FoundryHeroes.SupportTs) { var s = FoundryHeroes.SupportAt(t); holds.Add(new Vector2(s.x, s.z)); }
            holds.Add(new Vector2(end.x, end.z));   // the arc's end in the chimney's side
            for (int i = 0; i + 1 < holds.Count; i++) Assert.LessOrEqual(Vector2.Distance(holds[i], holds[i + 1]), 30f, $"downcomer span {i} hangs {Vector2.Distance(holds[i], holds[i + 1]):0} m");
            foreach (float t in FoundryHeroes.SupportTs)
            {
                var s = FoundryHeroes.SupportAt(t);
                foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f })
                    Assert.Greater(Vector2.Distance(new Vector2(s.x, s.z), new Vector2(FoundryHeroes.FurnX + sx * FoundryHeroes.FrameHalf, FoundryHeroes.FurnZ + sz * FoundryHeroes.FrameHalf)), FoundryHeroes.SupportHalf * 1.5f + FoundryHeroes.FrameColW, "a support clears the head frame's columns");
            }
            // the hot-blast main's south end meets the bustle ring's north point; the skip bridge lands at SkipFootX
            Assert.AreEqual(FoundryHeroes.FurnX, FoundryHeroes.MainX, "the main runs on the furnace's axis into the ring's north point");
            Assert.That(f.max.x, Is.InRange(FoundryHeroes.WorksW(new Vector3(FoundryHeroes.SkipFootX - 1f, 0f, 0f)).x, FoundryHeroes.WorksW(new Vector3(FoundryHeroes.SkipFootX + 4.5f, 0f, 0f)).x), "the skip bridge's foot and its pit are the furnace's east end");
        }

        // fix pass (r2: grime on the shells, heat at night): the furnace, stoves, chimney and scrubbers carry grime streaks (the towers' baked
        // GrimeShade on their own role tone); the cast house monitor's glazing faces the city and the sky at the roof, the stoves' hot rings
        // run all round under the domes, both in HeatGlow on the glow submesh; the monitor glows above the edge wall from the streets
        [Test]
        public void TheWorks_CarryGrime_AndGlowWithHeat_OnTheMonitorAndTheStovesHotRings()
        {
            // a colour function with roomy bytes (ink and tone apart), so a grimed vertex is told from a plain one by value
            Color32 Big(byte ink, int tone, float x) => new Color32((byte)(40 + ink * 9), (byte)(60 + tone * 50), 90, 255);
            var m = FoundryHeroes.Build(Big, new Color32(255, 154, 46, 255), true, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.9f));
            var plainSet = new HashSet<Color32>(new C32Eq()); var grimeSet = new HashSet<Color32>(new C32Eq());
            foreach (byte ink in FoundryHeroes.MassInks) for (int tone = 0; tone < 3; tone++)
                foreach (float k in new[] { 1f, FoundryHeroes.ShadowShade, FoundryHeroes.MidShade })
                { plainSet.Add(FoundryHeroes.Shade(Big(ink, tone, 0f), k)); grimeSet.Add(FoundryHeroes.Shade(Big(ink, tone, 0f), k * FoundryHeroes.GrimeShade)); }
            foreach (var hp in new[] { HeroPart.Furnace, HeroPart.Stoves, HeroPart.Chimney, HeroPart.GasPlant })
            {
                int grimed = 0, plain = 0;
                for (int i = m.V0[(int)hp]; i < m.V1[(int)hp]; i++) { if (grimeSet.Contains(m.C[i]) && !plainSet.Contains(m.C[i])) grimed++; else if (plainSet.Contains(m.C[i])) plain++; }
                Assert.Greater(grimed, 0, $"{hp} carries grime streaks"); Assert.Greater(plain, grimed, $"{hp}: streaks, not a dirty shell");
            }
            var heat = FoundryHeroes.HeatGlow; var mon = FoundryHeroes.MonitorGlow; int up = 0, ring = 0;
            bool Same(Color32 c, Color32 k) => c.r == k.r && c.g == k.g && c.b == k.b && c.a == k.a;
            for (int t = 0; t < m.Glow.Count; t += 3)
            {
                int i = m.Glow[t]; var c = m.C[i]; if (!Same(c, heat) && !Same(c, mon)) continue;
                var hp = PartOf(m, i);
                float ws = FoundryHeroes.WorksS;
                if (hp == HeroPart.Furnace) { Assert.That(Over(m.V[i].y), Is.InRange(FoundryHeroes.CastH * ws, (FoundryHeroes.CastH + FoundryHeroes.CastMonH) * ws), "on the monitor"); up++; }
                else { Assert.AreEqual(HeroPart.Stoves, hp); Assert.That(Over(m.V[i].y), Is.InRange((FoundryHeroes.HotRingY - 0.01f) * ws, FoundryHeroes.StoveDrumH * ws), "under the dome"); ring++; }
            }
            Assert.AreEqual(3 * 2, up, "the monitor's two long sides and its south end"); Assert.AreEqual(FoundryHeroes.StoveZs.Length * FoundryHeroes.StoveSegs * 2, ring);
            // the monitor's glazing faces east (toward the west road) on one long side; its top stands over the line from the 6 m eye over
            // the grid's west edge at 12 m (the edge wall), so it reads from the street (the wall hides the cast house's foot)
            var eye = new Vector3(WestRoadX() + 19f, FoundryHeroes.Ground + 12.45f, 380f);
            float glowTop = FoundryHeroes.Ground + (FoundryHeroes.CastH + FoundryHeroes.CastGlowY1) * FoundryHeroes.WorksS, at = FoundryHeroes.WorksW(new Vector3(FoundryHeroes.FurnX + FoundryHeroes.CastMonX, 0f, 0f)).x;
            float wallLine = eye.y + (FoundryHeroes.Ground + 12f - eye.y) * (eye.x - at) / eye.x;
            Assert.Greater(glowTop, wallLine, "the monitor's glow clears the edge wall's line from the west road");
            Assert.Greater(FoundryHeroes.HeatLevel, FoundryHeroes.LampLevel, "the heat reads over a service lamp");
        }

        [Test]
        public void TheFurnaceFootprints_TouchNeverOverlap_Keep10mFromSlicesAAndB_PastTheWestEdge_AndTheOutskirtsCapUnderTheirSightLines()
        {
            var c = FoundryHeroes.FurnaceFootprints(); var ab = new List<Rect>(FoundryHeroes.SliceAFootprints()); ab.AddRange(FoundryHeroes.PlantFootprints()); ab.AddRange(FoundryHeroes.CableCorridors());
            Assert.GreaterOrEqual(c.Length, 7, "furnace, stoves, chimney, a ground support, gas cleaning, the main's two legs, the bunkers");
            for (int i = 0; i < c.Length; i++)
            {
                Assert.LessOrEqual(c[i].xMax, -FoundryHeroes.MinPastEdge, $"furnace footprint {c[i]} 40 m or more past the west edge");
                foreach (var r in ab) Assert.GreaterOrEqual(Gap(c[i], r), 10f, $"furnace footprint {c[i]} vs slice A or B {r}");
                for (int j = i + 1; j < c.Length; j++) Assert.GreaterOrEqual(Gap(c[i], c[j]), -0.001f, $"furnace footprints {c[i]} and {c[j]} overlap (the works are one site: they may touch)");
            }
            // every footing (a vertex at or under the street top) of the works stands inside one of its footprints
            var m = Plain();
            foreach (var hp in FurnaceParts)
                for (int i = m.V0[(int)hp]; i < m.V1[(int)hp]; i++)
                {
                    var v = m.V[i]; if (v.y > FoundryHeroes.Ground + 0.01f) continue;
                    bool inside = false; foreach (var r in c) if (v.x >= r.xMin - 0.01f && v.x <= r.xMax + 0.01f && v.z >= r.yMin - 0.01f && v.z <= r.yMax + 0.01f) { inside = true; break; }
                    Assert.IsTrue(inside, $"{hp} footing {v} outside every slice C footprint");
                }
            // the sight corridor is no keep-out now (fix pass): HlOutskirts' keep-outs are the footprints alone, and the corridor caps its cards
            var all = FoundryHeroes.Footprints(); var keep = Hardlight.Runtime.Feel.HlOutskirts.KeepOutRects();
            Assert.AreEqual(all.Length, keep.Length);
            Assert.AreEqual(ab.Count + c.Length + FoundryHeroes.BayFootprints().Length + FoundryHeroes.WaterFootprints().Length, all.Length, "slice C adds its footprints only (slice D its far quay and the water)");
            foreach (var r in FoundryHeroes.FurnaceSightCorridors())
            {
                Assert.LessOrEqual(r.xMax, -FoundryHeroes.MinPastEdge + 0.01f, "the corridor stops 40 m past the edge");
                foreach (var q in ab) Assert.GreaterOrEqual(Gap(r, q), 10f, $"the corridor {r} vs slice A or B {q}");
            }
            // every line from the K25 points (6 m eye) to the head frame's deck, each stove's dome top and the chimney's mouth crosses, wherever a
            // card could stand (60 m or more past the edge), a keep-out or the corridor, and there it runs over the corridor's cap
            var corr = FoundryHeroes.FurnaceSightCorridors(); float cap = FoundryHeroes.Ground + Hardlight.Runtime.Feel.HlOutskirts.CorridorCap; float tightest = 999f;
            var targets = new List<Vector3> { FoundryHeroes.Top(HeroPart.Furnace), FoundryHeroes.Top(HeroPart.Chimney) };
            foreach (float z in FoundryHeroes.StoveZs) targets.Add(FoundryHeroes.WorksW(new Vector3(FoundryHeroes.StoveX, FoundryHeroes.Ground + FoundryHeroes.StoveTop, z)));
            foreach (var (name, feet) in FurnaceFramePoints())
                foreach (var t in targets)
                {
                    var eye = new Vector3(feet.x, FoundryHeroes.Ground + 6f, feet.y);
                    for (int k = 0; k <= 200; k++)
                    {
                        var q = Vector3.Lerp(eye, t, k / 200f); if (q.x > -Hardlight.Runtime.Feel.HlOutskirts.Ring1In) continue;
                        bool kept = false; foreach (var r in keep) if (r.Contains(new Vector2(q.x, q.z))) { kept = true; break; }
                        if (kept) continue;
                        bool inCorr = false; foreach (var r in corr) if (r.Contains(new Vector2(q.x, q.z))) { inCorr = true; break; }
                        Assert.IsTrue(inCorr, $"the line from {name} to {t} crosses ({q.x:0}, {q.z:0}) outside every keep-out and the corridor: a full card could stand in front of the works");
                        Assert.Greater(q.y, cap, $"the line from {name} to {t} runs under the corridor's card cap at ({q.x:0}, {q.z:0})");
                        tightest = Mathf.Min(tightest, q.y - cap);
                    }
                }
            Debug.Log($"slice C corridor: the lowest sight line clears the {Hardlight.Runtime.Feel.HlOutskirts.CorridorCap} m card cap by {tightest:0.0} m");
        }

        // K25 for slice C: since the grow pass (2026-11-21) the relaxed rule binds (K25_Relaxed_EachPlantAndWorksPart_... below); the strict
        // tests (under the panel's bottom edge turned toward a hero, the gas plant at any yaw in the panel's columns) retired with it.

        /// <summary>Slice C's street points with no clear line from the 6 m eye to a part's top at seed 4242 (the grid's own buildings cut
        /// them), each asserted blocked so the exception goes stale loudly when the map or the works move. From the west road at z 260 the (since kr0's taller furnace, 2026-11-23, only the)
        /// head frame and the chimney's mouth sit behind the grid's west buildings at the 6 m eye; from the smelter yard the smelter (28 m)
        /// hides the stoves. Each part is still in sight from 2 of its 3 points and from 3 or more of all 17.</summary>
        static readonly (HeroPart part, string point)[] FurnaceBlocked =
        {
            (HeroPart.Stoves, "smelter yard"),   // the furnace's exception dropped (taller, kr0 2026-11-23) and the chimney's (H1 narrowed to 28 m, the city-planner, 2026-11-23)
        };

        [Test]
        public void TheFurnaceWorks_AreInSight_FromTheirStreetPoints_ButTheNamedExceptions_AndEachFrom3OrMore()
        {
            var g = D.Grid; var y = FoundryHeroes.Ground + 6f; var log = new StringBuilder("slice C sight (eye 6 m, seed 4242):\n");
            Vector3[] Targets(HeroPart hp)
            {
                var l = new List<Vector3>();
                if (hp == HeroPart.Furnace) { float f = FoundryHeroes.FrameHalf, t = FoundryHeroes.Ground + FoundryHeroes.FrameDeckY + 1f; l.Add(new Vector3(FoundryHeroes.FurnX, t, FoundryHeroes.FurnZ)); foreach (float sx in new[] { -f, f }) foreach (float sz in new[] { -f, f }) l.Add(new Vector3(FoundryHeroes.FurnX + sx, t, FoundryHeroes.FurnZ + sz)); }
                else if (hp == HeroPart.Stoves)
                    foreach (float z in FoundryHeroes.StoveZs)
                    {
                        l.Add(new Vector3(FoundryHeroes.StoveX, FoundryHeroes.Ground + FoundryHeroes.StoveTop + 1f, z));
                        l.Add(new Vector3((FoundryHeroes.StoveX + FoundryHeroes.FlueOut + FoundryHeroes.MainX) * 0.5f, FoundryHeroes.Ground + FoundryHeroes.FlueApex + 1f, z));   // the flue's U
                    }
                else l.Add(new Vector3(FoundryHeroes.ChimX, FoundryHeroes.Ground + FoundryHeroes.ChimH + 1f, FoundryHeroes.ChimZ));
                for (int i = 0; i < l.Count; i++) l[i] = FoundryHeroes.WorksW(l[i]);   // as drawn: through the works' site (grow pass)
                return l.ToArray();
            }
            bool Sees(Vector3 eye, Vector3[] ts) { foreach (var t in ts) if (Clear(g, eye, t)) return true; return false; }
            var fails = new List<string>();
            foreach (var hp in FurnaceHeroes)
            {
                int k = 0;
                foreach (var (name, feet) in FurnacePoints())
                {
                    bool ok = Sees(new Vector3(feet.x + 0.5f, y, feet.y + 0.5f), Targets(hp)), named = false;
                    foreach (var b in FurnaceBlocked) if (b.part == hp && b.point == name) named = true;
                    log.Append($"{hp} from {name}: {(ok ? "Y" : "n")}{(named ? " (named exception)" : "")}\n");
                    if (ok) k++;
                    if (named && ok) fails.Add($"{hp} is now in sight from {name}: drop its exception");
                    if (!named && !ok) fails.Add($"{hp} not in sight from {name}");
                }
                foreach (var (n, e) in Eyes(D)) if (Sees(e, Targets(hp))) k++;
                log.Append($"{hp}: {k} of {FurnacePoints().Count + 14} street points\n");
                if (k < 3) fails.Add($"{hp} from fewer than 3 street points");
            }
            Debug.Log(log.ToString());
            Assert.IsEmpty(fails, log.ToString());
        }

        [Test]
        public void TheTapHoles_GlowOnlyOnTheCastHousesWestAndNorthFaces_NeverTowardTheCity()
        {
            var m = Plain(); var slag = FoundryHeroes.SlagGlow; var seen = new HashSet<int>();
            var eyes = new List<Vector3>(); foreach (var (n, f) in FurnacePoints()) eyes.Add(new Vector3(f.x, FoundryHeroes.Ground + 12f, f.y)); foreach (var (n, e) in Eyes(D)) eyes.Add(e);
            foreach (int i in m.Glow)
            {
                var c = m.C[i]; if (c.r != slag.r || c.g != slag.g || c.b != slag.b || c.a != slag.a) continue;
                if (!seen.Add(i)) continue;
                Assert.AreEqual(HeroPart.Furnace, PartOf(m, i));
                var n = m.N[i]; Assert.IsTrue(n.x < -0.99f || n.z > 0.99f, $"tap hole normal {n} faces west or north");
                foreach (var e in eyes) Assert.Less(Vector3.Dot(n, e - m.V[i]), 0f, $"tap hole at {m.V[i]} faces away from {e}");
            }
            Assert.AreEqual((FoundryHeroes.TapWestZs.Length + 1) * 4, seen.Count, "two tap holes west, one north");
        }

        // ================================================================ slice D: the assembly bay across the water east (BOARD.md "Foundry
        // industrial scale slices B-D plan", items 5-7; s13 O3, K21, K24, K25 as relaxed by the orchestrator on 2026-11-21: kr0 "make it feel
        // huge"). The bay stands south-east of Stop 8 on the far quay, its axis on the bearing from Stop 8's camera, its open front to the city.

        static readonly HeroPart[] BayParts = { HeroPart.AssemblyBay, HeroPart.GantryCrane, HeroPart.WarMachine };

        /// <summary>A world point in the bay's frame: u into the bay from its open front, v to its right.</summary>
        static Vector2 BayUV(Vector3 p)
        {
            var d = new Vector2(p.x - FoundryHeroes.BayFX, p.z - FoundryHeroes.BayFZ);
            return new Vector2(Vector2.Dot(d, FoundryHeroes.BayU), Vector2.Dot(d, FoundryHeroes.BayV));
        }

        /// <summary>Whether a bay-part vertex is the building (walls, columns, roof, lintel, lamps), not the far quay or a flatcar.</summary>
        static bool BayBuilding(Vector3 p)
        {
            var uv = BayUV(p);
            return uv.x > -FoundryHeroes.BayOver - 1.6f && uv.x < FoundryHeroes.BayL + FoundryHeroes.BayOver + 0.1f && Mathf.Abs(uv.y) < FoundryHeroes.BayW * 0.5f + 1.6f && p.y > FoundryHeroes.Ground + FoundryHeroes.BayQuayTop + 0.6f;
        }

        [Test]
        public void TheBay_HasThePlannedSizes_TheMachineUnderTheCraneUnderTheRoof()
        {
            var m = Plain(); float g = FoundryHeroes.Ground;
            var mb = m.PartBounds[(int)HeroPart.WarMachine]; var cb = m.PartBounds[(int)HeroPart.GantryCrane]; var bb = m.PartBounds[(int)HeroPart.AssemblyBay];
            // the machine: about seven and a half mechs tall (the mech 8 m, s13 scale ladder), its top the collar
            Assert.That(Over(mb.max.y), Is.EqualTo(FoundryHeroes.MachineTop).Within(0.05f), "the machine's top is its collar");
            Assert.That(FoundryHeroes.MachineH / 8f, Is.InRange(7f, 8f), "seven to eight mechs tall");
            Assert.Greater(FoundryHeroes.MachineH, 36f * 1.5f, "half again the plan's 36 m (the relaxed K25)");
            // the crane over it, the roof over the crane (the trolley clears the roof's underside at the hook's line)
            Assert.Greater(FoundryHeroes.RunwayH, FoundryHeroes.MachineTop + 1f, "the runway over the machine's top");
            float roofAtHook = FoundryHeroes.BayEave + (FoundryHeroes.BayRidge - FoundryHeroes.BayEave) * (1f - Mathf.Abs(FoundryHeroes.HookV) / (FoundryHeroes.BayW * 0.5f));
            Assert.Less(Over(cb.max.y), roofAtHook, "the trolley under the roof");
            Assert.That(Over(bb.max.y), Is.LessThanOrEqualTo(FoundryHeroes.BayRidge + 1f), "the roof's ribs at the ridge");
            Assert.AreEqual(12f, FoundryHeroes.PlateW); Assert.AreEqual(4f, FoundryHeroes.PlateT); Assert.AreEqual(5f, FoundryHeroes.PlateH);
            // the bridge girders between frames 2 and 3, clear of the trusses at u 30 and 45
            Assert.Greater(FoundryHeroes.CraneU - FoundryHeroes.CraneGap * 0.5f - 3.6f, 2f * FoundryHeroes.BayFramePitch + 0.5f);
            Assert.Less(FoundryHeroes.CraneU + FoundryHeroes.CraneGap * 0.5f + 3.6f, 3f * FoundryHeroes.BayFramePitch - 0.5f);
            // the machine and the crane stand inside the bay's walls, under the open front's lintel line or behind it
            foreach (var hp in new[] { HeroPart.WarMachine, HeroPart.GantryCrane })
                for (int i = m.V0[(int)hp]; i < m.V1[(int)hp]; i++)
                {
                    var uv = BayUV(m.V[i]);
                    Assert.That(uv.x, Is.InRange(0f, FoundryHeroes.BayL), $"{hp} vertex {m.V[i]} inside the bay's length");
                    Assert.Less(Mathf.Abs(uv.y), FoundryHeroes.BayW * 0.5f - FoundryHeroes.BayColW * 0.5f + 0.01f, $"{hp} vertex {m.V[i]} inside the walls");
                }
            // the open front faces Stop 8's resting camera (the axis is the bearing from it, within 3 degrees)
            var p = FoundryGen.Generate(ViewSeed).Profile; var feet = new Vector2(p.TruckAt[8][0], p.TruckAt[8][1]);
            var cam = LensAt(Live(ChaseCamera.RestPitch), feet, new Vector3(feet.x + 100f, 0f, feet.y), out _);
            float toCam = Mathf.Atan2(cam.x - FoundryHeroes.BayFX, cam.z - FoundryHeroes.BayFZ) * Mathf.Rad2Deg;
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(toCam, FoundryHeroes.BayAxisDeg + 180f)), Is.LessThan(3f), "the open front faces Stop 8");
            Debug.Log($"slice D: machine top {Over(mb.max.y):0.0} m ({FoundryHeroes.MachineH / 8f:0.0} mechs), crane to {Over(cb.max.y):0.0}, roof to {Over(bb.max.y):0.0}; front {Mathf.DeltaAngle(toCam, FoundryHeroes.BayAxisDeg + 180f):0.0} deg off Stop 8");
        }

        [Test]
        public void TheFarQuay_IsPastTheWater_HoldsEverySliceDVertex_Keeps10mFromSlicesAToC_AndTheOutskirtsKeepOutFollows()
        {
            var m = Plain(); var g = D.Grid; var quay = FoundryHeroes.BayFootprints();
            Assert.AreEqual(1, quay.Length, "one footprint: the far quay");
            var q = quay[0];
            Assert.GreaterOrEqual(q.xMin, g.W + FoundryHeroes.MinPastEdge - 0.01f, "the far quay starts 40 m past the east edge: the water (x 600-640) stays open");
            Assert.LessOrEqual(q.xMax, g.W + 400f); Assert.GreaterOrEqual(q.yMin, -400f);
            for (int i = m.V0[(int)FoundryHeroes.BayFirst]; i < m.V1[(int)HeroPart.WarMachine]; i++)
            {
                var v = m.V[i];
                Assert.GreaterOrEqual(v.x, g.W + FoundryHeroes.MinPastEdge - 0.01f, $"slice D vertex {v} over the water or the grid");
                Assert.IsTrue(v.x >= q.xMin - 0.01f && v.x <= q.xMax + 0.01f && v.z >= q.yMin - 0.01f && v.z <= q.yMax + 0.01f, $"slice D vertex {v} on the far quay");
            }
            var all = FoundryHeroes.Footprints(); var keep = Hardlight.Runtime.Feel.HlOutskirts.KeepOutRects();
            Assert.AreEqual(all.Length, keep.Length, "a keep-out per footprint");
            Assert.AreEqual(q, all[all.Length - 2], "slice D's footprint, then the water's, last");
            var water = FoundryHeroes.WaterFootprints()[0]; Assert.AreEqual(water, all[all.Length - 1]);
            Assert.AreEqual(q.xMin, water.xMax, 1e-3f, "the water runs to the far quay's edge"); Assert.AreEqual(g.W, water.xMin, 1e-3f, "from the grid's east edge");
            Assert.That(water.yMin, Is.LessThan(q.yMin), "past the quay's south end"); Assert.That(water.yMax, Is.GreaterThanOrEqualTo(q.yMax));
            for (int i = 0; i < all.Length - 2; i++) Assert.GreaterOrEqual(Gap(q, all[i]), 10f, $"the far quay vs footprint {all[i]}");
            var k = keep[keep.Length - 2];
            Assert.IsTrue(k.xMin <= q.xMin - 19.9f && k.xMax >= q.xMax + 19.9f && k.yMin <= q.yMin - 19.9f && k.yMax >= q.yMax + 19.9f, "the keep-out grows the far quay by 20 m");
            // every line from Stop 8's eye to the bay's open front crosses the far quay's keep-out wherever an outskirts card could stand (60 m
            // or more past the east edge), so no card stands between Stop 8 and the door
            var p = FoundryGen.Generate(ViewSeed).Profile; var eye = new Vector3(p.TruckAt[8][0] + 0.5f, FoundryHeroes.Ground + 6f, p.TruckAt[8][1] + 0.5f);
            foreach (float v in new[] { -FoundryHeroes.BayW * 0.5f, 0f, FoundryHeroes.BayW * 0.5f })
            {
                var t = FoundryHeroes.BayP(0f, v, FoundryHeroes.BayDoorH);
                for (int s = 0; s <= 200; s++)
                {
                    var r = Vector3.Lerp(eye, t, s / 200f); if (r.x < g.W + Hardlight.Runtime.Feel.HlOutskirts.Ring1In) continue;
                    Assert.IsTrue(k.Contains(new Vector2(r.x, r.z)), $"the line from Stop 8 to the door at v {v} crosses ({r.x:0}, {r.z:0}) outside the keep-out");
                }
            }
        }

        // ---- K25 as relaxed (orchestrator, 2026-11-21): no hero vertex may sit behind the objective panel's rectangle (its columns plus
        // PanelMarginXPx each side, over its bottom edge less PanelMarginPx), at pitch 12 and 5, 16:9 and 16:10, from each hero's street points
        // on each point's named heading; outside the panel's columns a hero may rise to the frame's top. The rect is the HUD's own
        // (StrikeHud.BoxRect; the Convoy's MissionHudText box is the same constants). Slice A keeps its stricter "turned toward it,
        // under the bottom edge" tests (pinned); slices B and C use this rule since the grow pass; slice D's headings are the play's own: the truck's heading at each point.

        /// <summary>How far past the panel's columns, each side, a vertex still counts as behind it (canvas units).</summary>
        const float PanelMarginXPx = 24f;

        /// <summary>The panel's rect on a screen of this size as viewport x (left, right, with the margin) and its bottom edge less the margin (y).</summary>
        static Vector3 PanelNdc(float sw, float sh)
        {
            var c = Canvas(sw, sh); var r = Hardlight.Runtime.Mission.StrikeHud.BoxRect(c, false);
            return new Vector3((r.xMin - PanelMarginXPx) / c.x * 2f - 1f, (r.xMax + PanelMarginXPx) / c.x * 2f - 1f, PanelLimit(sw, sh));
        }

        /// <summary>A point through the lens of a mech at feet with the camera on this yaw (degrees from north), as viewport (x, y) on a screen of
        /// this size; false when it is behind the camera.</summary>
        static bool Project(Lens l, Vector2 feet, float yaw, Vector3 p, float sw, float sh, out Vector2 vp)
        {
            var rot = Quaternion.Euler(l.Pitch, yaw, 0f);
            var cam = new Vector3(feet.x, FoundryHeroes.Ground + l.Height, feet.y) + rot * new Vector3(l.Shoulder, 0f, -l.Distance);
            var c = Quaternion.Inverse(rot) * (p - cam); float t = Mathf.Tan(l.Fov * 0.5f * Mathf.Deg2Rad);
            vp = c.z > 0.01f ? new Vector2(c.x / (c.z * t * sw / sh), c.y / (c.z * t)) : default;
            return c.z > 0.01f;
        }

        /// <summary>How far (viewport y) a vertex stands over the panel's bottom edge while in its columns: over 0 means it is behind the panel.</summary>
        static float BehindPanel(Vector2 vp, Vector3 panel) => vp.x >= panel.x && vp.x <= panel.y ? vp.y - panel.z : -9f;

        static readonly (float w, float h)[] Screens = { (1920f, 1080f), (1920f, 1200f) };

        /// <summary>Slice D's street points with the truck's heading at each (ConvoyRoute, round 1b: the dock road leg is gone, GDD-D183):
        /// the quay apron street's west end where the truck turns east off the spine, Stop 8's truck spot on it (east), and the dock (Stop 9)
        /// at its east end, where the truck parks facing east.</summary>
        static List<(string, Vector2, float)> BayPoints()
        {
            var p = DistrictProfile.Foundry; var r = p.ConvoyRoute; int n = r.Length;
            float Head(int a, int b) => Mathf.Atan2(r[b][0] - r[a][0], r[b][1] - r[a][1]) * Mathf.Rad2Deg;
            Assert.AreEqual(new[] { 480, 184 }, p.TruckAt[8], "Stop 8's truck spot"); Assert.AreEqual(p.TruckAt[9], r[n - 1], "the dock ends the route");
            Assert.AreEqual(r[n - 2][1], p.TruckAt[8][1], "Stop 8 on the leg east along the quay apron street");
            return new List<(string, Vector2, float)>
            {
                ("stop 8", new Vector2(p.TruckAt[8][0], p.TruckAt[8][1]), Head(n - 2, n - 1)),
                ("apron corner", new Vector2(r[n - 2][0], r[n - 2][1]), Head(n - 2, n - 1)),
                ("dock", new Vector2(p.TruckAt[9][0], p.TruckAt[9][1]), Head(n - 2, n - 1)),
            };
        }

        [Test]
        public void K25_ThePanelRect_IsOneHudSource_ForTheStrikeAndTheConvoy()
        {
            Assert.AreEqual(Hardlight.Runtime.Mission.StrikeHud.W, Hardlight.Runtime.Mission.MissionHudText.BoxW);
            Assert.AreEqual(Hardlight.Runtime.Mission.StrikeHud.H, Hardlight.Runtime.Mission.MissionHudText.BoxH);
            Assert.AreEqual(Hardlight.Runtime.Mission.StrikeHud.Top, Hardlight.Runtime.Mission.MissionHudText.BoxTop);
            foreach (var (w, h) in Screens) Assert.AreEqual(Hardlight.Runtime.Mission.StrikeHud.BoxRect(Canvas(w, h), false), Hardlight.Runtime.Mission.MissionHudText.BoxRect(Canvas(w, h), false), $"one rect at {w} x {h}");
            var pn = PanelNdc(1920f, 1080f);
            Assert.That(pn.y, Is.EqualTo((380f + PanelMarginXPx) / 960f).Within(1e-4f), "the panel's columns: 760 wide, centred, plus the margin");
            Assert.That(pn.x, Is.EqualTo(-pn.y).Within(1e-4f));
        }

        [Test]
        public void K25_TheBay_NeverStandsBehindTheObjectivePanel_OnItsPointsHeadings_AndFromStop8_StandsWholeBesideIt_OverThePanelsEdgeLine()
        {
            var m = Plain(); var log = new StringBuilder("K25 slice D (relaxed rule; live lens, truck headings):\n"); var fails = new List<string>();
            float ridgeOver = -9f, crane = -9f;
            foreach (float pitch in new[] { ChaseCamera.RestPitch, Hardlight.Runtime.Feel.HlLook.StartPitch })
            {
                var l = Live(pitch);
                foreach (var (name, feet, yaw) in BayPoints())
                    foreach (var hp in BayParts)
                        foreach (var (w, h) in Screens)
                        {
                            var pn = PanelNdc(w, h); float worst = -9f, x0 = 9f, x1 = -9f, top = -9f; int inFrame = 0, n = 0;
                            for (int i = m.V0[(int)hp]; i < m.V1[(int)hp]; i++)
                            {
                                var v = m.V[i]; bool building = hp != HeroPart.AssemblyBay || BayBuilding(v); n++;
                                if (!Project(l, feet, yaw, v, w, h, out var vp)) { if (name == "stop 8" && building) fails.Add($"{hp} vertex {v} behind Stop 8's camera"); continue; }
                                worst = Mathf.Max(worst, BehindPanel(vp, pn));
                                bool inside = Mathf.Abs(vp.x) <= 1f && Mathf.Abs(vp.y) <= 1f; if (inside) inFrame++;
                                if (name != "stop 8" || !building) continue;
                                if (!inside) fails.Add($"{hp} vertex {v} out of frame from Stop 8 at pitch {pitch}, {w}x{h}: ({vp.x:0.00}, {vp.y:0.00})");
                                if (vp.x <= pn.y) fails.Add($"{hp} vertex {v} not beside the panel from Stop 8 at pitch {pitch}, {w}x{h}: x {vp.x:0.00}");
                                x0 = Mathf.Min(x0, vp.x); x1 = Mathf.Max(x1, vp.x); top = Mathf.Max(top, vp.y);
                                if (pitch == ChaseCamera.RestPitch && hp == HeroPart.AssemblyBay) ridgeOver = Mathf.Max(ridgeOver, vp.y - pn.z);
                                if (pitch == ChaseCamera.RestPitch && hp == HeroPart.GantryCrane) crane = Mathf.Max(crane, vp.y - pn.z);
                            }
                            log.Append($"pitch {pitch}, {w}x{h}, {name} (heading {yaw:0}): {hp} {inFrame}/{n} vertices in frame; behind the panel by {worst * 540f:0} px (under 0 passes)");
                            if (name == "stop 8") log.Append($"; x {x0:0.00} to {x1:0.00}, top y {top:0.00} ({(1f - top) * 540f:0} px under the frame top)");
                            log.Append('\n');
                            if (worst > 0f) fails.Add($"{hp} stands behind the objective panel from {name} at pitch {pitch}, {w}x{h} ({worst * 540f:0} px)");
                        }
            }
            // the relaxation earns its keep: from Stop 8 at rest the bay's roof and the crane rise over the panel's bottom-edge line, beside it
            Assert.Greater(ridgeOver, 0f, "the bay's roof stands over the panel's edge line from Stop 8 (it could not under the old K25)");
            Assert.Greater(crane, 0f, "and the crane");
            // logged, not asserted: turned across the water from the run's east end and from the dock, the bay stands behind the panel (the
            // turn the relaxed rule lets pass: only the named headings bind)
            foreach (var (name, feet, yaw) in new[] { ("run east end", new Vector2(588f, 66f), 90f), ("dock, turned east", new Vector2(552f, 104f), 90f) })
            {
                float worst = -9f; var pn = PanelNdc(1920f, 1080f);
                foreach (var hp in BayParts) for (int i = m.V0[(int)hp]; i < m.V1[(int)hp]; i++) if (Project(Live(ChaseCamera.RestPitch), feet, yaw, m.V[i], 1920f, 1080f, out var vp)) worst = Mathf.Max(worst, BehindPanel(vp, pn));
                log.Append($"(logged) {name} heading {yaw:0} at rest: behind the panel by {worst * 540f:0} px\n");
            }
            Debug.Log(log.ToString());
            Assert.IsEmpty(fails, string.Join("\n", fails.GetRange(0, Mathf.Min(12, fails.Count))) + "\n" + log);
        }

        /// <summary>Slice D's sight exceptions: points with no clear line from the 6 m eye to a part's targets at seed 4242, asserted blocked.</summary>
        static readonly (HeroPart part, string point)[] BayBlocked = { };

        [Test]
        public void TheBay_IsInSight_FromStop8AndTheEastStreets_ButTheNamedExceptions_AndEachFrom3OrMoreStreetPoints()
        {
            var g = D.Grid; var y = FoundryHeroes.Ground + 6f; var log = new StringBuilder("slice D sight (eye 6 m, seed 4242):\n"); var fails = new List<string>();
            Vector3[] Targets(HeroPart hp)
            {
                float b = FoundryHeroes.BayQuayTop, k = FoundryHeroes.MachineK;
                if (hp == HeroPart.WarMachine) return new[] { FoundryHeroes.BayP(FoundryHeroes.MachineU, 0f, FoundryHeroes.MachineTop + 0.5f), FoundryHeroes.BayP(FoundryHeroes.MachineU - 7f * k, 6f * k, b + 50f * k) };   // the collar, the chest plate
                if (hp == HeroPart.GantryCrane) return new[] { FoundryHeroes.BayP(FoundryHeroes.CraneU, 0f, FoundryHeroes.CraneChordHi + 0.6f), FoundryHeroes.BayP(FoundryHeroes.CraneU, FoundryHeroes.HookV, FoundryHeroes.PlateY0 + FoundryHeroes.PlateH) };
                return new[] { FoundryHeroes.BayP(-FoundryHeroes.BayOver, 0f, FoundryHeroes.BayRidge + 0.5f), FoundryHeroes.BayP(-1.5f, 0f, FoundryHeroes.BayDoorH + 1f) };
            }
            bool Sees(Vector3 eye, Vector3[] ts) { foreach (var t in ts) if (Clear(g, eye, t)) return true; return false; }
            foreach (var hp in BayParts)
            {
                int k = 0;
                foreach (var (name, feet, _) in BayPoints())
                {
                    bool ok = Sees(new Vector3(feet.x + 0.5f, y, feet.y + 0.5f), Targets(hp)), named = false;
                    foreach (var b in BayBlocked) if (b.part == hp && b.point == name) named = true;
                    log.Append($"{hp} from {name}: {(ok ? "Y" : "n")}{(named ? " (named exception)" : "")}\n");
                    if (ok) k++;
                    if (named && ok) fails.Add($"{hp} is now in sight from {name}: drop its exception");
                    if (!named && !ok) fails.Add($"{hp} not in sight from {name}");
                }
                foreach (var (n, e) in Eyes(D)) if (Sees(e, Targets(hp))) k++;
                log.Append($"{hp}: {k} of {BayPoints().Count + Eyes(D).Count} street points\n");
                if (k < 3) fails.Add($"{hp} from fewer than 3 street points");
            }
            Debug.Log(log.ToString());
            Assert.IsEmpty(fails, log.ToString());
        }

        [Test]
        public void TheWarMachine_IsGunmetal_RedOnlyOnItsBandsAndChestLamps_AndTheBayCarriesNoRed()
        {
            var m = Plain(); var eq = new C32Eq(); var lamp = FoundryHeroes.MachineLampGlow;
            var red = new HashSet<Color32>(eq); for (int t = 0; t < 3; t++) foreach (float k in FoundryHeroes.Shades) red.Add(FoundryHeroes.Shade(FoundryHeroes.StateRed(t), k));
            int reds = 0, lamps = 0;
            for (int i = m.V0[(int)FoundryHeroes.BayFirst]; i < m.V1[(int)HeroPart.WarMachine]; i++)
            {
                bool isRed = red.Contains(m.C[i]) || eq.Equals(m.C[i], lamp); var hp = PartOf(m, i);
                if (!isRed) continue;
                Assert.AreEqual(HeroPart.WarMachine, hp, $"red at {m.V[i]} on {hp}");
                if (eq.Equals(m.C[i], lamp)) lamps++; else reds++;
            }
            Assert.AreEqual(6 * 4, lamps, "six chest lamps");
            Assert.AreEqual((2 * 2 + 2) * 20, reds, "two bands on each shin, one on the pelvis and one on the forearm (20 vertices a box)");
            Color.RGBToHSV(Hardlight.Runtime.Feel.HlPalette.GovRed, out float hr, out _, out _); Color.RGBToHSV(DistrictView.LandmarkGunmetal, out _, out float sg, out float vg);
            Assert.Less(vg, 0.4f, "gunmetal is dark"); Assert.Less(sg, 0.4f, "and grey");
        }

        // ---- the relaxed K25's headroom for slices A to C (orchestrator, 2026-11-21: report, do not move them; their pins hold). For each part,
        // from each of its street points, the camera turned so the part stands beside the panel (the best yaw within 60 degrees of its bearing):
        // how many times taller (vertical scale about the street) it could stand with every vertex in frame (under the frame's top, inside its
        // sides) and none behind the panel, at pitch 12 and 5, 16:9 and 16:10 (about the same factor nearer, for parts well over the eye).
        // Logged only; slice D's own test logs its margins to the frame's top.

        static float HeadroomK(Lens[] lenses, Vector2 feet, HeroMesh m, HeroPart hp, out float bestYaw)
        {
            var c = FoundryHeroes.Top(hp); float b = Mathf.Atan2(c.x - feet.x, c.z - feet.y) * Mathf.Rad2Deg, best = 0f; bestYaw = b;
            for (int s = -60; s <= 60; s += 2)
            {
                float yaw = b + s; if (!Fits(lenses, feet, m, hp, yaw, Mathf.Max(best, 0.05f) + 0.01f)) continue;
                float k = HeadroomAt(lenses, feet, m, hp, yaw);
                if (k > best) { best = k; bestYaw = yaw; }
            }
            return best;
        }

        /// <summary>How many times taller (vertical scale about the street) a part could stand from feet with the camera on this yaw, every
        /// vertex in frame and none behind the panel, at each lens and screen (0: it does not fit even as it is).</summary>
        static float HeadroomAt(Lens[] lenses, Vector2 feet, HeroMesh m, HeroPart hp, float yaw, bool inFrame = true)
        {
            if (!Fits(lenses, feet, m, hp, yaw, 0.05f, inFrame)) return 0f;
            float lo = 0.05f, hi = 6f;
            for (int it = 0; it < 14; it++) { float mid = (lo + hi) * 0.5f; if (Fits(lenses, feet, m, hp, yaw, mid, inFrame)) lo = mid; else hi = mid; }
            return lo;
        }

        /// <summary>Whether a part, its heights times k, stands with no vertex behind the panel (and, inFrame, every vertex in frame) from feet
        /// on this yaw, at each lens and screen, testing every vertex.</summary>
        static bool Fits(Lens[] lenses, Vector2 feet, HeroMesh m, HeroPart hp, float yaw, float k, bool inFrame = true)
        {
            const int step = 1;   // every vertex (grow pass: a sample of 400 let a named heading pass that a full check failed)
            {
                foreach (var l in lenses)
                    foreach (var (w, h) in Screens)
                    {
                        var pn = PanelNdc(w, h);
                        for (int i = m.V0[(int)hp]; i < m.V1[(int)hp]; i += step)
                        {
                            var v = m.V[i]; v.y = FoundryHeroes.Ground + (v.y - FoundryHeroes.Ground) * k;
                            if (!Project(l, feet, yaw, v, w, h, out var vp)) { if (inFrame) return false; continue; }
                            if (inFrame && (Mathf.Abs(vp.x) > 1f || vp.y > 1f)) return false;
                            if (BehindPanel(vp, pn) > 0f) return false;
                        }
                    }
                return true;
            }
        }

        // kr0 2026-11-23, "Soot rust and gunmetal" (the tech-artist's option B): with the works' palette on (the live view), each works part wears
        // its roles (shaded by the lathes' steps) and none keeps the kit's district colours; off (tests, pins), the works use colour() as before.
        [Test]
        public void TheWorks_WearSootRustAndGunmetal_WithTheWorksPaletteOn()
        {
            Color32 Big(byte ink, int tone, float x) => new Color32((byte)(40 + ink * 9), (byte)(60 + tone * 50), 90, 255);
            var on = FoundryHeroes.Build(Big, new Color32(255, 154, 46, 255), true, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.9f), worksPalette: true);
            var eq = new C32Eq();
            bool Wears(HeroPart hp, WorksRole role)
            {
                var c = FoundryHeroes.WorksColour(role);
                for (int i = on.V0[(int)hp]; i < on.V1[(int)hp]; i++)
                    foreach (float k in new[] { 1f, FoundryHeroes.ShadowShade, FoundryHeroes.MidShade, FoundryHeroes.GrimeShade, FoundryHeroes.ShadowShade * FoundryHeroes.GrimeShade, FoundryHeroes.MidShade * FoundryHeroes.GrimeShade })
                        if (eq.Equals(on.C[i], k == 1f ? c : FoundryHeroes.Shade(c, k))) return true;
                return false;
            }
            Assert.IsTrue(Wears(HeroPart.Furnace, WorksRole.SootRust), "the furnace shell and cast house in soot rust #643834");
            Assert.IsTrue(Wears(HeroPart.Furnace, WorksRole.Hearth), "the hearth band #4a2c2a");
            Assert.IsTrue(Wears(HeroPart.Furnace, WorksRole.GunmetalDark), "the head frame, throat and roofs in GunmetalDark #22232e");
            Assert.IsTrue(Wears(HeroPart.Stoves, WorksRole.GunmetalLight), "the stove drums in GunmetalLight #5c6074");
            Assert.IsTrue(Wears(HeroPart.Stoves, WorksRole.DomeGrey), "the stove dome caps in grey #8a8f9c");
            Assert.IsTrue(Wears(HeroPart.Chimney, WorksRole.SootRust), "the chimney in soot rust");
            Assert.IsTrue(Wears(HeroPart.Chimney, WorksRole.Bone), "the chimney's bands in Bone #e8dcc4");
            // no works vertex keeps the kit's Rust or Slate (the district map's brick and teal)
            var kit = new HashSet<Color32>(eq);
            foreach (byte ink in new[] { Hardlight.Gen.Ink.Rust, Hardlight.Gen.Ink.Slate }) for (int t = 0; t < 3; t++) kit.Add(Big(ink, t, 0f));
            foreach (var hp in new[] { HeroPart.Furnace, HeroPart.Stoves, HeroPart.Chimney, HeroPart.GasPlant })
                for (int i = on.V0[(int)hp]; i < on.V1[(int)hp]; i++) Assert.IsFalse(kit.Contains(on.C[i]), $"{hp}: a kit Rust or Slate vertex left");
        }

        [Test]
        public void K25_Relaxed_HeadroomReport_SlicesAToC()
        {
            var m = Plain(); var lenses = new[] { Live(ChaseCamera.RestPitch), Live(Hardlight.Runtime.Feel.HlLook.StartPitch) };
            var log = new StringBuilder("K25 relaxed headroom (x taller with the camera turned so each part stands beside the panel; 0: too wide to stand whole beside it):\n");
            var sets = new List<(string, HeroPart[], List<(string, Vector2)>)>
            {
                ("A", new[] { HeroPart.Tower, HeroPart.Stack, HeroPart.PipeRun }, PlantPoints(HeroPart.PlantTowerA)),
                ("B", PlantParts, null),
                ("C", FurnaceParts, FurnaceFramePoints()),
            };
            foreach (var (slice, parts, pts) in sets)
                foreach (var hp in parts)
                {
                    float worst = 99f; var line = new StringBuilder();
                    foreach (var (name, feet) in pts ?? PlantPoints(hp))
                    {
                        float k = HeadroomK(lenses, feet, m, hp, out float yaw);
                        worst = Mathf.Min(worst, k); line.Append($" {name} {k:0.00}x (yaw {yaw:0});");
                    }
                    log.Append($"slice {slice} {hp}: {worst:0.00}x at its tightest point (top {Over(m.PartBounds[(int)hp].max.y):0} m could be {Over(m.PartBounds[(int)hp].max.y) * worst:0} m):{line}\n");
                }
            Debug.Log(log.ToString());
        }

        // ---- K25 as relaxed, for slices B and C (grow pass, tech-artist 2026-11-21; orchestrator: "use the headroom", kr0: "the industrial
        // part must look and feel HUGE"). Each part, from each of its street points, on its named heading (NamedHeadings: the turn of the
        // play camera that stands it whole beside the objective panel, degrees from north), has every vertex in frame and none behind the
        // panel's rect (its columns plus 24 px, over its bottom edge less 8 px) at pitch 12 and 5, 16:9 and 16:10, and room to spare: it
        // could still stand GrowMargin times taller there, so a capture keeps a margin (the grow used about 70-85 percent of the headroom).
        // Logged, not asserted: on the capture heading (north from the north street, west from the west road and the smelter yard) how far
        // the part stands behind the panel (the relaxed rule lets that turn pass).

        const float GrowMargin = 1.1f;
        /// <summary>K25's one exception (kr0 2026-11-23, "Taller furnace only"): the furnace and head frame up to about 14 degrees.</summary>
        const float FurnaceMaxDeg = 14.2f;
        /// <summary>Ceiling (px at 1080) on how far a B or C part may sit behind the panel on its capture heading; today's worst is 54-63.</summary>
        const float MaxCaptureOverlapPx = 64f;

        /// <summary>The named heading (degrees from north) of each slice B and C part at each of its street points.</summary>
        static readonly Dictionary<(HeroPart, string), float> NamedHeadings = new Dictionary<(HeroPart, string), float>
        {
            { (HeroPart.PlantTowerA, "north 140"), 31f }, { (HeroPart.PlantTowerA, "north 260"), 18f },
            { (HeroPart.PlantTowerB, "north 140"), 18f }, { (HeroPart.PlantTowerB, "north 260"), 5f },
            { (HeroPart.Dome, "north 260"), 51f }, { (HeroPart.Dome, "north 384"), 29.4f }, { (HeroPart.Dome, "north 416"), 24f },
            { (HeroPart.TurbineHall, "north 260"), 4f }, { (HeroPart.TurbineHall, "north 384"), -11.7f }, { (HeroPart.TurbineHall, "north 416"), 42f },
            { (HeroPart.Switchyard, "north 260"), 65f }, { (HeroPart.Switchyard, "north 384"), 7f }, { (HeroPart.Switchyard, "north 416"), 3f },
            { (HeroPart.Fence, "north 260"), 40f }, { (HeroPart.Fence, "north 384"), 30f }, { (HeroPart.Fence, "north 416"), 9f },
            { (HeroPart.Furnace, "west road 260"), -40.8f }, { (HeroPart.Furnace, "north 140"), -49f }, { (HeroPart.Furnace, "smelter yard"), -54f }, { (HeroPart.Furnace, "west road 400"), -63f },
            { (HeroPart.Stoves, "west road 260"), -90f }, { (HeroPart.Stoves, "north 140"), -96f }, { (HeroPart.Stoves, "smelter yard"), -100f }, { (HeroPart.Stoves, "west road 400"), -107f },
            { (HeroPart.Chimney, "west road 260"), -56f }, { (HeroPart.Chimney, "north 140"), -62f }, { (HeroPart.Chimney, "smelter yard"), -67f }, { (HeroPart.Chimney, "west road 400"), -74f },
        };

        static List<(string, Vector2)> RelaxedPoints(HeroPart hp) => hp >= HeroPart.Furnace ? FurnaceFramePoints() : PlantPoints(hp);
        static float CaptureHeading(string point) => point.StartsWith("north") ? 0f : 270f;

        [Test]
        public void K25_Relaxed_EachPlantAndWorksPart_StandsWholeBesideThePanel_OnItsNamedHeading_WithRoomToSpare()
        {
            var m = Plain(); var lenses = new[] { Live(ChaseCamera.RestPitch), Live(Hardlight.Runtime.Feel.HlLook.StartPitch) };
            var log = new StringBuilder($"K25 relaxed, slices B and C (named heading: whole beside the panel; margin {GrowMargin}x):\n"); var fails = new List<string>(); var missing = new StringBuilder();
            var parts = new List<HeroPart>(PlantParts); parts.AddRange(FurnaceParts);
            foreach (var hp in parts)
                foreach (var (name, feet) in RelaxedPoints(hp))
                {
                    if (hp == HeroPart.GasPlant)
                    {
                        // the works' low bulk (not a hero; it spans up to 80 degrees from the west road, so it never stands whole beside the
                        // panel): on the capture heading no vertex behind the panel, with the same room to spare
                        float kg = HeadroomAt(lenses, feet, m, hp, CaptureHeading(name), false);
                        log.Append($"{hp} from {name}: capture heading {CaptureHeading(name):0}, none behind the panel with room {kg:0.00}x\n");
                        if (kg < GrowMargin) fails.Add($"{hp} from {name} on its capture heading: room {kg:0.00}x under the {GrowMargin}x margin (or behind the panel)");
                        continue;
                    }
                    if (hp == HeroPart.Furnace)
                    {
                        // K25's exception (kr0 2026-11-23, "Taller furnace only"; design/city-planning.md s13 K25): the furnace and its head
                        // frame may rise to about FurnaceMaxDeg over the horizon from each west street point, from the play lens's height
                        // over the point, so they clear the blocks in front; the flare (a light, not mass) stands on the deck over it
                        var c = FoundryHeroes.WorksW(new Vector3(FoundryHeroes.FurnX, 0f, FoundryHeroes.FurnZ));
                        float top = FoundryHeroes.Ground + (FoundryHeroes.FrameDeckY + FoundryHeroes.RailH) * FoundryHeroes.WorksS, eyeY = FoundryHeroes.Ground + ChaseCamera.PlayHeight;
                        float deg = Mathf.Atan2(top - eyeY, Vector2.Distance(feet, new Vector2(c.x, c.z))) * Mathf.Rad2Deg;
                        log.Append($"{hp} from {name}: the head frame's rail {deg:0.0} degrees over the horizon (K25 exception, at most {FurnaceMaxDeg})\n");
                        if (deg > FurnaceMaxDeg) fails.Add($"{hp} from {name}: {deg:0.0} degrees, over the K25 exception's {FurnaceMaxDeg}");
                        continue;
                    }
                    float best = HeadroomK(lenses, feet, m, hp, out float bestYaw);
                    if (!NamedHeadings.TryGetValue((hp, name), out float yaw)) { missing.Append($"{{ (HeroPart.{hp}, \"{name}\"), {Mathf.Round(bestYaw)}f }}, // best {best:0.00}x\n"); continue; }
                    bool whole = Fits(lenses, feet, m, hp, yaw, 1f); float k = HeadroomAt(lenses, feet, m, hp, yaw);
                    float behind = -9f; var pn = PanelNdc(1920f, 1080f);
                    for (int i = m.V0[(int)hp]; i < m.V1[(int)hp]; i++) if (Project(lenses[0], feet, CaptureHeading(name), m.V[i], 1920f, 1080f, out var vp)) behind = Mathf.Max(behind, BehindPanel(vp, pn));
                    // ceiling on the capture heading's overlap (kr0's open item (b)): today's worst is 54-63 px at 1080; a later grow may not deepen it
                    Assert.LessOrEqual(behind * 540f, MaxCaptureOverlapPx, $"{hp} from {name} on the capture heading sits deeper behind the panel than today's worst");
                    log.Append($"{hp} from {name}: heading {yaw:0} -> {(whole ? "whole beside the panel" : "NOT whole")}, room {k:0.00}x (best {best:0.00}x at {bestYaw:0.0}); capture heading {CaptureHeading(name):0}: {(behind > 0f ? $"{behind * 540f:0} px behind the panel" : "clear of the panel")}\n");
                    if (!whole) fails.Add($"{hp} from {name} on its heading {yaw:0}: not whole in frame beside the panel");
                    else if (k < GrowMargin) fails.Add($"{hp} from {name} on its heading {yaw:0}: room {k:0.00}x under the {GrowMargin}x margin");
                }
            Debug.Log(log.ToString());
            Assert.IsEmpty(missing.ToString(), "name a heading for:\n" + missing);
            Assert.IsEmpty(fails, string.Join("\n", fails) + "\n" + log);
        }
    }
}
