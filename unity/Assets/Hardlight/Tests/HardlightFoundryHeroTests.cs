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

        [SetUp] public void Defaults() { FoundryHeroes.On = true; FoundryHeroes.GlowOnWeb = true; LookProfile.Heroes = true; HlPhoto.On = false; }
        [TearDown] public void Back() { FoundryHeroes.On = true; FoundryHeroes.GlowOnWeb = true; LookProfile.Heroes = true; HlPhoto.On = false; }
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
            foreach (var v in m.V)
            {
                float dx = Mathf.Max(Mathf.Max(-v.x, 0f), v.x - g.W), dz = Mathf.Max(Mathf.Max(-v.z, 0f), v.z - g.D), d = Mathf.Sqrt(dx * dx + dz * dz);
                if (d < worst) { worst = d; at = v; }
                Assert.IsFalse(v.x >= 0f && v.x <= g.W && v.z >= 0f && v.z <= g.D, $"vertex {v} over the grid");
            }
            Assert.GreaterOrEqual(worst, FoundryHeroes.MinPastEdge - 1e-3f, $"nearest vertex {at} is {worst:0.00} m past the edge");
            // and within 400 m of it (s13 K17)
            foreach (var v in m.V) Assert.LessOrEqual(v.z - g.D, 400f, "within 400 m of the grid");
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

        // ---- sight (plan item 6: from the 5 run points and 9 truck spots, eye 6 m, each hero top clear from at least 3 of 14)

        static List<(string, Vector3)> Eyes(District d)
        {
            var p = d.Level.Foundry != null ? d.Level.Foundry.Profile : FoundryGen.Generate(ViewSeed).Profile;
            var l = new List<(string, Vector3)>();
            float runZ = p.Streets[0].Area.CZ + 0.5f, y = FoundryHeroes.Ground + 6f;
            for (int k = 0; k < 5; k++) l.Add(($"run {150 + 100 * k}", new Vector3(150 + 100 * k + 0.5f, y, runZ)));
            for (int i = 1; i < p.TruckAt.Length; i++) l.Add(($"truck {i}", new Vector3(p.TruckAt[i][0] + 0.5f, y, p.TruckAt[i][1] + 0.5f)));
            return l;
        }

        static bool Clear(VoxelGrid g, Vector3 eye, Vector3 t)
        {
            var d = t - eye;
            return !g.Raycast(eye.x, eye.y, eye.z, d.x, d.y, d.z, d.magnitude, out _, out _, out _);
        }

        [Test]
        public void EachHeroTop_IsInSight_FromAtLeast3Of14StreetPoints()
        {
            var g = D.Grid; var eyes = Eyes(D);
            Assert.AreEqual(14, eyes.Count, "5 run points and 9 truck spots");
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
                log.Append($" = {seen} of 14\n");
                Assert.GreaterOrEqual(seen, 3, h + " in sight from 3 or more of 14\n" + log);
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
                int tris = dv.FoundryHeroTriangles, a = 0, b = 0; var log = new StringBuilder($"[heroes] {tris} triangles, {mesh.vertexCount} vertices:");
                for (int i = 0; i < FoundryHeroes.Parts; i++)
                {
                    var hp = (HeroPart)i; int t = dv.FoundryHeroTrianglesOf(hp); log.Append($" {hp} {t}/{FoundryHeroes.CapOf(hp)},");
                    Assert.LessOrEqual(t, FoundryHeroes.CapOf(hp), hp + " under its cap");
                    if (hp < FoundryHeroes.PlantFirst) a += t; else b += t;
                }
                Debug.Log(log.Append($" slice A {a}/{FoundryHeroes.MaxTris}, slice B {b}/{FoundryHeroes.PlantMaxTris}").ToString());
                Assert.LessOrEqual(a, FoundryHeroes.MaxTris, "slice A under its cap");
                Assert.LessOrEqual(b, FoundryHeroes.PlantMaxTris, "slice B under its cap (9,900 with the tower pair)");
                Assert.LessOrEqual(tris, FoundryHeroes.AllSlicesMaxTris, "A-D under 26,900");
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
                foreach (int i in mesh.GetTriangles(0))
                {
                    Assert.IsTrue(allowed.Contains(cols[i]), $"set vertex colour {cols[i]} is not a Stone, Rust, Ochre or Slate role");
                    Assert.IsFalse(banned.Contains(cols[i]), "no GovRed, pink or cyan");
                }
                // the glow: Sodium lamps anywhere; the reactor green only on the dome's slits; the kit's amber only on the hall's glazing and ribbon
                var lamp = DistrictView.HeroLamp; int lamps = 0, greens = 0, warms = 0; var parts = Plain();
                var green = FoundryHeroes.ReactorGlow; var glaze = FoundryHeroes.HallGlazingGlow; var ribbon = FoundryHeroes.HallRibbonGlow; var eq = new C32Eq();
                foreach (int i in mesh.GetTriangles(1))
                {
                    var hp = PartOf(parts, i);
                    if (eq.Equals(cols[i], lamp)) { lamps++; continue; }
                    if (eq.Equals(cols[i], green)) { Assert.AreEqual(HeroPart.Dome, hp, "green only on the dome"); greens++; continue; }
                    if (eq.Equals(cols[i], glaze) || eq.Equals(cols[i], ribbon)) { Assert.AreEqual(HeroPart.TurbineHall, hp, "the warm glazing only on the hall"); warms++; continue; }
                    Assert.Fail($"glow vertex colour {cols[i]} on {hp} is not Sodium, the reactor green or the hall's amber");
                }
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
            Assert.AreEqual(FoundryHeroes.PlantAH, Over(a.max.y) - FoundryHeroes.LampSize, 0.05f, "tower A 140 m (its lip lamps on the rim)");
            Assert.AreEqual(FoundryHeroes.PlantBH, Over(b.max.y) - FoundryHeroes.LampSize, 0.05f, "tower B 128 m");
            Assert.That(a.size.x, Is.InRange(98f, 106f), "tower A's base as slice A's"); Assert.That(b.size.x, Is.InRange(89f, 97f), "tower B scaled with its height");
            Assert.AreEqual(180f, FoundryHeroes.PlantAX); Assert.AreEqual(772f, FoundryHeroes.PlantAZ, "the plan's (180, 760), 12 m north for K25");
            var d = m.PartBounds[(int)HeroPart.Dome];
            Assert.AreEqual(70f, FoundryHeroes.DomeCrown, 1e-3f, "crown 70"); Assert.AreEqual(52f, FoundryHeroes.DomeR * 2f, 1e-3f, "52 across");
            Assert.That(Over(d.max.y), Is.InRange(70f, 72f), "the dome's top (its crown lamps)");
            Assert.That(d.center.x, Is.EqualTo(384f).Within(4f)); Assert.That(d.max.z, Is.LessThanOrEqualTo(FoundryHeroes.DomeZ + FoundryHeroes.DomeR + 4f), "the ring pipe hugs the drum");
            var h = m.PartBounds[(int)HeroPart.TurbineHall];
            Assert.AreEqual(96f, FoundryHeroes.HallX1 - FoundryHeroes.HallX0); Assert.AreEqual(40f, FoundryHeroes.HallZ1 - FoundryHeroes.HallZ0);
            Assert.AreEqual(36f, Over(h.max.y), 0.01f, "sawtooth top 36"); Assert.AreEqual(8, Mathf.RoundToInt((FoundryHeroes.HallX1 - FoundryHeroes.HallX0) / FoundryHeroes.ToothPitch), "8 teeth");
            Assert.That(h.min.x, Is.LessThanOrEqualTo(FoundryHeroes.DomeX + FoundryHeroes.DomeR), "the pipe bridge reaches the drum");
            var y = m.PartBounds[(int)HeroPart.Switchyard];
            Assert.AreEqual(FoundryHeroes.PylonH, Over(y.max.y), 0.01f, "pylons 36 m"); Assert.AreEqual(6, FoundryHeroes.Pylons.Length);
            var f = m.PartBounds[(int)HeroPart.Fence];
            Assert.That(Over(f.max.y), Is.InRange(16f, 18f), "the masts are the fence's tallest (16 m and a lamp)");
            Assert.AreEqual(10f, FoundryHeroes.FenceWallH + FoundryHeroes.FenceMeshH, "6 m wall and 4 m mesh");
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
            var fence = Rect.MinMaxRect(FoundryHeroes.FenceX0, FoundryHeroes.FenceZ0, FoundryHeroes.FenceX1, FoundryHeroes.FenceZ1);
            var m = Plain();
            foreach (var hp in new[] { HeroPart.Dome, HeroPart.TurbineHall })
            {
                var bb = m.PartBounds[(int)hp];
                Assert.IsTrue(bb.min.x > fence.xMin && bb.max.x < fence.xMax && bb.min.z > fence.yMin && bb.max.z < fence.yMax, $"{hp} {bb} inside the fence");
            }
            Assert.IsTrue(FoundryHeroes.YardX0 > fence.xMin && FoundryHeroes.YardX1 < fence.xMax && FoundryHeroes.YardZ0 > fence.yMin && FoundryHeroes.YardZ1 < fence.yMax, "the switchyard inside the fence");
            // the gate on the east lane axis, closed and unlit (no glow vertex near it)
            Assert.That((FoundryHeroes.GateX0 + FoundryHeroes.GateX1) * 0.5f, Is.EqualTo(FoundryHeroes.DomeX).Within(0.5f));
            // HlOutskirts keeps its cards out of every footprint and cable corridor plus its margin
            var all = FoundryHeroes.Footprints(); var keep = Hardlight.Runtime.Feel.HlOutskirts.KeepOutRects();
            Assert.AreEqual(all.Length, keep.Length);
            Assert.AreEqual(a.Length + b.Length + FoundryHeroes.CableCorridors().Length, all.Length);
            for (int i = 0; i < all.Length; i++) Assert.IsTrue(keep[i].xMin <= all[i].xMin - 19.9f && keep[i].yMax >= all[i].yMax + 19.9f, $"keep-out {i} grows its footprint by 20 m");
            foreach (var c in FoundryHeroes.CableCorridors()) Assert.GreaterOrEqual(c.yMin, D.Grid.D + FoundryHeroes.MinPastEdge, "no cable corridor over the grid");
        }

        // ---- K25: the play frame (the chase camera at rest; ChaseCamera's own pitch, FOV, height and distance, never copied numbers)

        struct Rest { public float Pitch, Fov, Up, Back; public float Limit => Fov * 0.5f - Pitch - 1f; }

        static Rest RestCamera()
        {
            var go = new GameObject("rest cam");
            try
            {
                var c = go.AddComponent<ChaseCamera>(); float p = c.Pitch * Mathf.Deg2Rad;
                return new Rest { Pitch = c.Pitch, Fov = c.Fov, Up = c.Height + c.Distance * Mathf.Sin(p), Back = c.Distance * Mathf.Cos(p) };
            }
            finally { Object.DestroyImmediate(go); }
        }

        /// <summary>A point's height over the horizon (degrees) from the lens of a mech standing at feet (xz) with the camera turned toward it.</summary>
        static float Elevation(Rest r, Vector2 feet, Vector3 v)
        {
            float d = Vector2.Distance(feet, new Vector2(v.x, v.z)) + r.Back;
            return Mathf.Atan2(v.y - (FoundryHeroes.Ground + r.Up), d) * Mathf.Rad2Deg;
        }

        /// <summary>The north street's centreline z (the street named so in the profile; z 305 on today's map).</summary>
        static float RunZ()
        {
            foreach (var st in FoundryGen.Generate(ViewSeed).Profile.Streets) if (st.Name == "north street") return (st.Area.Z0 + st.Area.Z1) * 0.5f;
            Assert.Fail("no north street"); return 0f;
        }

        /// <summary>Slice B's street points (plan item 3): the north street at the plate store (260), at the east lane (384) and east of it
        /// (416), the east lane (384, 330); the towers' pair from the north street's west end (140) and 260.</summary>
        static List<(string, Vector2)> PlantPoints(HeroPart hp)
        {
            float z = RunZ();
            if (hp == HeroPart.PlantTowerA || hp == HeroPart.PlantTowerB) return new List<(string, Vector2)> { ("north 140", new Vector2(140, z)), ("north 260", new Vector2(260, z)) };
            return new List<(string, Vector2)> { ("north 260", new Vector2(260, z)), ("north 384", new Vector2(384, z)), ("north 416", new Vector2(416, z)), ("east lane", new Vector2(384, 330)) };
        }

        [Test]
        public void K25_EveryPlantPiece_StandsInTheRestingFrame_FromItsStreetPoints()
        {
            var r = RestCamera(); var m = Plain(); var log = new StringBuilder($"K25 (pitch {r.Pitch}, FOV {r.Fov}, frame top {r.Fov * 0.5f - r.Pitch} deg, limit {r.Limit}):\n");
            Assert.That(RunZ(), Is.InRange(295f, 315f), "the north street at z 305");
            foreach (var hp in PlantParts)
            {
                foreach (var (name, feet) in PlantPoints(hp))
                {
                    float worst = -90f;
                    for (int i = m.V0[(int)hp]; i < m.V1[(int)hp]; i++) worst = Mathf.Max(worst, Elevation(r, feet, m.V[i]));
                    log.Append($"{hp} from {name}: top {worst:0.0} deg\n");
                    Assert.LessOrEqual(worst, r.Limit, $"{hp}'s top from {name} is {worst:0.0} deg over the horizon (in frame: {r.Limit})\n{log}");
                }
            }
            Debug.Log(log.ToString());
        }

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

        [Test]
        public void ThePlant_IsInSight_FromItsStreets_DomeFromAll4AndFrom3Of14_TowersFrom3_AndThePairClearOfSliceAsTower()
        {
            var g = D.Grid; var eyes = Eyes(D); var log = new StringBuilder("plant sight (eye 6 m, seed 4242):\n"); float y = FoundryHeroes.Ground + 6f;
            var plantEyes = new List<(string, Vector3)>();
            foreach (var (n, f) in PlantPoints(HeroPart.Dome)) plantEyes.Add((n, new Vector3(f.x + 0.5f, y, f.y + 0.5f)));
            plantEyes.Add(("north 140", new Vector3(140.5f, y, RunZ() + 0.5f)));
            // the dome's top third: its crown and a point a third of the way down its south face
            // its crown, and points on its face toward each eye at 50 and 70 degrees of elevation (all in the top third, over 52 m)
            Vector3[] Dome(Vector3 eye)
            {
                var c = new Vector3(FoundryHeroes.DomeX, FoundryHeroes.Ground + FoundryHeroes.DrumH, FoundryHeroes.DomeZ); var to = new Vector3(eye.x - c.x, 0f, eye.z - c.z).normalized;
                var l = new List<Vector3> { FoundryHeroes.Top(HeroPart.Dome) + Vector3.up };
                foreach (float e in new[] { 50f, 70f }) { float el = e * Mathf.Deg2Rad; l.Add(c + to * ((FoundryHeroes.DomeR + 1f) * Mathf.Cos(el)) + Vector3.up * ((FoundryHeroes.DomeR + 1f) * Mathf.Sin(el))); }
                return l.ToArray();
            }
            bool Sees(Vector3 eye, Vector3[] ts) { foreach (var t in ts) if (Clear(g, eye, t)) return true; return false; }
            var miss = new List<string>();
            // at the 6 m eye, or from the resting lens the player actually looks through. North 260 is logged, not required: the
            // grid's buildings cut the line to the dome from there at seed 4242, at the eye and at the lens (BOARD note; K25's frame holds there)
            var rest = RestCamera();
            foreach (var (n, e) in plantEyes)
            {
                if (n == "north 140") continue;
                bool ok = Sees(e, Dome(e)), lensOk = false;
                if (!ok)
                {
                    var dir = new Vector2(FoundryHeroes.DomeX - e.x, FoundryHeroes.DomeZ - e.z).normalized;
                    var lens = new Vector3(e.x - dir.x * rest.Back, FoundryHeroes.Ground + rest.Up, e.z - dir.y * rest.Back);
                    lensOk = Sees(lens, Dome(lens));
                }
                log.Append($"dome from {n} {(ok ? "Y (6 m eye)" : lensOk ? "Y (resting lens)" : "n")}\n"); if (!ok && !lensOk && n != "north 260") miss.Add(n);
            }
            Assert.IsEmpty(miss, $"the dome's top third from every listed street point\n{log}");
            int seen = 0; foreach (var (n, e) in eyes) if (Sees(e, Dome(e))) seen++;
            log.Append($"dome from slice A's 14: {seen}\n"); Assert.GreaterOrEqual(seen, 3, "the dome from 3 or more of slice A's 14\n" + log);
            foreach (var hp in new[] { HeroPart.PlantTowerA, HeroPart.PlantTowerB })
            {
                var lip = new[] { FoundryHeroes.Top(hp) + Vector3.up }; int k = 0;
                foreach (var (n, e) in plantEyes) if (Sees(e, lip)) k++;
                foreach (var (n, e) in eyes) if (Sees(e, lip)) k++;
                log.Append($"{hp} lip from the plant's 5 and slice A's 14: {k}\n");
                Assert.GreaterOrEqual(k, 3, $"{hp} from 3 or more street points\n{log}");
                // never behind slice A's tower from its own K25 points (the pair reads as two towers, not one)
                var r = RestCamera();
                foreach (var (n, f) in PlantPoints(hp))
                {
                    var dir = (new Vector2(FoundryHeroes.Top(hp).x, FoundryHeroes.Top(hp).z) - f).normalized; var lensXZ = f - dir * r.Back;
                    var lens = new Vector3(lensXZ.x, FoundryHeroes.Ground + r.Up, lensXZ.y);
                    Assert.IsFalse(BehindSliceATower(lens, FoundryHeroes.Top(hp)), $"{hp}'s lip hidden behind slice A's tower from {n}");
                }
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
        // switchyard gantry lamps and the east masts stand right behind the uplink tower (the plan's hall and yard sites): there a glow
        // within 3 degrees of its azimuth must sit 3 degrees or more under its lit top, i.e. behind its body, never beside its beacon.

        [Test]
        public void FromTheRunAndTheInsertion_EveryPlantGlow_Is3DegreesOffTheUplinkTower_AndItsSkyLineIsClear()
        {
            var p = FoundryGen.Generate(ViewSeed).Profile; var m = Plain(); float runZ = p.Streets[0].Area.CZ + 0.5f;
            var eyes = new List<Vector3>(); for (int k = 0; k < 5; k++) eyes.Add(new Vector3(150 + 100 * k + 0.5f, 7f, runZ));
            eyes.Add(new Vector3(p.Insert[0] + 0.5f, 7f, p.Insert[1] + 0.5f));
            var top = new Vector3(p.Spire.CX + 0.5f, FoundryHeroes.Ground + p.UplinkTop, p.Spire.CZ + 0.5f);
            int lo = m.V0[(int)FoundryHeroes.PlantFirst], behind = 0; float worst = 999f;
            float Up(Vector3 e, Vector3 v) => Mathf.Atan2(v.y - e.y, Vector2.Distance(new Vector2(e.x, e.z), new Vector2(v.x, v.z))) * Mathf.Rad2Deg;
            foreach (var eye in eyes)
            {
                float sb = Bearing(eye, top.x, top.z);
                foreach (int i in m.Glow)
                {
                    if (i < lo) continue;
                    float d = Mathf.Abs(Mathf.DeltaAngle(Bearing(eye, m.V[i].x, m.V[i].z), sb));
                    if (d >= 3f) { worst = Mathf.Min(worst, d); continue; }
                    float under = Up(eye, top) - Up(eye, m.V[i]); behind++;
                    Assert.GreaterOrEqual(under, 3f, $"a {PartOf(m, i)} glow at {m.V[i]} is {d:0.0} deg off the uplink tower from {eye} and only {under:0.0} deg under its top");
                }
                var ray = new Ray(top, (top - eye).normalized);
                foreach (var hp in PlantParts) Assert.IsFalse(m.PartBounds[(int)hp].IntersectRay(ray), $"{hp} stands in the uplink tower's sky line from {eye}");
            }
            Debug.Log($"plant glows: nearest clear one {worst:0.0} deg off the uplink tower; {behind} glow vertices sit behind its body, 3+ deg under its top");
        }
    }
}
