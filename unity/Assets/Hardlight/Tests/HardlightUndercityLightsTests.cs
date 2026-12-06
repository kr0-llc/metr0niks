using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Runtime.Dressing;
using Hardlight.Runtime;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // Map look wave 3 (L1 masts, L2 zone keys): the light rhythm's placement and the plan UndercityGround takes from UndercityLights. View rules only. One rule per test.
    public class HardlightUndercityLightsTests
    {
        static District dist; static GdPlan plan;
        static District D() => dist ?? (dist = new District(HlTune.Seed, new List<HlEvent>()));
        static GdPlan P() => plan ?? (plan = UndercityGround.Plan(D()));

        [SetUp] public void On() => LookProfile.SetAll(true);
        [TearDown] public void Off() => LookProfile.SetAll(true);

        static Dictionary<(int line, int kerb), List<LightMast>> ByKerb()
        {
            var m = new Dictionary<(int, int), List<LightMast>>();
            foreach (var k in UndercityLightPlan.Masts(D()))
            {
                if (!m.TryGetValue((k.Line, k.Kerb), out var l)) m[(k.Line, k.Kerb)] = l = new List<LightMast>();
                l.Add(k);
            }
            return m;
        }

        [Test] public void Masts_AreDeterministicAndEveryServedStreetHasBothKerbs()
        {
            var a = UndercityLightPlan.Masts(D()); var b = UndercityLightPlan.Masts(new District(HlTune.Seed, new List<HlEvent>()));
            Assert.AreEqual(a.Count, b.Count); for (int i = 0; i < a.Count; i++) Assert.AreEqual(a[i].Pos, b[i].Pos);
            var by = ByKerb();
            for (int line = 0; line < 3; line++) for (int k = 0; k < 2; k++) Assert.IsTrue(line == 2 && k == 1 || by.ContainsKey((line, k)) && by[(line, k)].Count >= (line == 2 ? 2 : 3), $"{UndercityLightPlan.LineNames[line]} kerb {k} has a rhythm of masts");
        }

        [Test] public void Masts_StandThirtyMetresApartAlongEachKerb()
        {
            int near = 0, gaps = 0;
            foreach (var kv in ByKerb())
            {
                var l = kv.Value; bool z = kv.Key.line < 2; l.Sort((p, q) => (z ? p.Pos.z : p.Pos.x).CompareTo(z ? q.Pos.z : q.Pos.x));
                for (int i = 1; i < l.Count; i++)
                {
                    float gap = (z ? l[i].Pos.z - l[i - 1].Pos.z : l[i].Pos.x - l[i - 1].Pos.x);
                    Assert.GreaterOrEqual(gap, UndercityLightPlan.Spacing - 2f * UndercityLightPlan.Window - 1f, $"{kv.Key} masts never crowd (gap {gap:0.0})");
                    gaps++; if (gap <= UndercityLightPlan.Spacing + 2f * UndercityLightPlan.Window + 1f) near++;
                }
            }
            Assert.Greater(gaps, 25);
            Assert.GreaterOrEqual(near / (float)gaps, 0.5f, $"{near} of {gaps} gaps are one station (30 m, 3 m slack); the rest skip a mouth or a crossing");
        }

        [Test] public void Masts_FootOnTheFloorAndArmClearOfTheStreetOver11m()
        {
            var g = D().Grid; var lv = D().Level;
            Assert.GreaterOrEqual(UndercityLightPlan.HeadY - 2f, UndercityLightPlan.ArmLow, "the lamp head and the arm under it are over the 11 m headroom");
            foreach (var m in UndercityLightPlan.Masts(D()))
            {
                int x = Mathf.FloorToInt(m.Pos.x), y = Mathf.FloorToInt(m.Pos.y), z = Mathf.FloorToInt(m.Pos.z);
                Assert.AreNotEqual(0, g.Get(m.Cx, y - 1, m.Cz), $"foot at {m.Pos} on a floor");
                Assert.AreEqual(0, g.Get(m.Cx, y, m.Cz), $"foot at {m.Pos} in open air");
                int lx = Mathf.FloorToInt(m.Lamp.x), lz = Mathf.FloorToInt(m.Lamp.z);
                for (int k = 0; k <= (int)UndercityLightPlan.Height; k++) Assert.AreEqual(0, g.Get(lx, y + k, lz), $"the arm over {m.Lamp} has open sky to {UndercityLightPlan.Height} m");
                Assert.AreEqual(1f, m.Pos.y, "the ground floor, never a deck");
            }
        }

        static Mesh MastMesh() { return HlMeshRefs.TryGet("street-mast", out var m, out _) && m != null && m.isReadable ? m : null; }
        static Vector3 CentreOf(LightMast m) { var lv = D().Level; int hc = ((lv.AvB + lv.PodX) / 2 - RaidGen.St / 2) & ~3, St = RaidGen.St; return m.Line == 0 ? new Vector3((lv.AvA + lv.AvB) * 0.5f, 0, 0) : m.Line == 1 ? new Vector3(hc + St * 0.5f, 0, 0) : new Vector3(0, 0, lv.StairSt + St * 0.5f); }

        [Test] public void Masts_LampIsWhereTheRealMeshHangsItsHead()
        {
            var mesh = MastMesh(); Assume.That(mesh != null, "the street-mast GLB loads readable");
            var vs = mesh.vertices; var head = Vector3.zero; int n = 0;
            foreach (var v in vs) if (v.y > 12.5f && v.z < -2.2f) { head += v; n++; }   // the lamp head: top slice at the arm's far end (glTFast's mirrored x)
            Assert.Greater(n, 20); head /= n;
            foreach (var m in UndercityLightPlan.Masts(D()))
            {
                var world = Matrix4x4.TRS(m.Pos, Quaternion.Euler(0, m.Yaw, 0), Vector3.one).MultiplyPoint3x4(head);
                Assert.Less(Vector3.Distance(world, m.Lamp), 1f, $"the plan's lamp for the mast at {m.Pos} is within 1 m of the mesh's own head");
            }
        }

        [Test] public void Masts_PoleFootprintNeverInsideTheWalkLane()
        {
            var mesh = MastMesh(); Assume.That(mesh != null);
            var vs = mesh.vertices; var d = D(); int n = 0;
            foreach (var m in UndercityLightPlan.Masts(d))
            {
                var mat = Matrix4x4.TRS(m.Pos, Quaternion.Euler(0, m.Yaw, 0), Vector3.one); var c = CentreOf(m); bool z = m.Line < 2; n++;
                foreach (var v in vs)
                {
                    if (v.y > 11f) continue;   // the pole and its footing, under the arm
                    var w = mat.MultiplyPoint3x4(v); float off = Mathf.Abs((z ? w.x - c.x : w.z - c.z));
                    if (m.Line == 0) Assert.IsTrue(w.x <= D().Level.AvA + 0.05f || w.x >= D().Level.AvB - 0.05f, $"the avenue mast at {m.Pos} keeps its footing out of the ramp and deck lanes (x {w.x:0.0})");
                    Assert.GreaterOrEqual(off, HlDressing.LaneWidth * 0.5f - 0.05f, $"the mast at {m.Pos} (line {m.Line}) keeps its footing outside the {HlDressing.LaneWidth} m lane");
                }
            }
            Assert.Greater(n, 40);
        }

        static IEnumerable<Vector3> Footing(LightMast m)
        {
            var mesh = MastMesh(); var mat = Matrix4x4.TRS(m.Pos, Quaternion.Euler(0, m.Yaw, 0), Vector3.one);
            foreach (var v in mesh.vertices) if (v.y <= 11f) yield return mat.MultiplyPoint3x4(v);
        }
        static Vector3 Into(LightMast m) { var d = new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back }; return d[m.Dir]; }

        [Test] public void Masts_NeverOnOrWithin2mOfAZebraCrossing()
        {
            Assume.That(MastMesh() != null);
            var floor = UndercityFloor.Lay(D()); var zones = UndercityLightPlan.CrossingZones(floor, D().Level);
            Assert.Greater(zones.Count, 10, "the map has crossings to keep clear of");
            foreach (var m in UndercityLightPlan.Masts(D()))
                foreach (var w in Footing(m)) foreach (var z in zones) Assert.IsFalse(z.Contains(new Vector2(w.x, w.z)), $"the footing of the mast at {m.Pos} is on or within {UndercityLightPlan.CrossingPad} m of the crossing at {z}");
        }

        [Test] public void Masts_FootingIs15mBeyondThePaintedCarriageway()
        {
            Assume.That(MastMesh() != null);
            var floor = UndercityFloor.Lay(D()); var lv = D().Level;
            foreach (var m in UndercityLightPlan.Masts(D()))
                foreach (var w in Footing(m))
                {
                    var q = w + Into(m) * UndercityLightPlan.PaintClear * 0.97f;
                    Assert.IsFalse(UndercityLightPlan.InLane(floor, q.x, q.z), $"the footing of the mast at {m.Pos} reaches within {UndercityLightPlan.PaintClear} m of a painted lane cell at {q}");
                    if (m.Line == 0) Assert.IsTrue(w.x <= lv.AvA - UndercityLightPlan.PaintClear + 0.5f || w.x >= lv.AvB + UndercityLightPlan.PaintClear - 0.5f, $"avenue mast footing x {w.x} is beyond the band's painted edge");
                }
        }

        [Test] public void Masts_WearTheDeckColumnsGunmetalAndThePoolCoreMissesTheFoot()
        {
            var tint = StreetPropKit.MastTint; var gm = HlPalette.Hex(UndercityState.Gunmetal);
            Assert.AreEqual(gm.r, tint.r, 1e-4f); Assert.AreEqual(gm.g, tint.g, 1e-4f); Assert.AreEqual(gm.b, tint.b, 1e-4f);
            Assert.Less(tint.grayscale, 0.5f, "darker than the near-white it was");
            foreach (var m in UndercityLightPlan.Masts(D()))
            {
                var c = UndercityLights.PoolCentre(m); var foot = m.Pos - Into(m) * ((UndercityLightPlan.FootFront + UndercityLightPlan.FootBack) * 0.5f);
                Assert.Greater(new Vector2(c.x - foot.x, c.z - foot.z).magnitude, 5.5f, $"the pool's core is off the footing of {m.Pos}");
                Assert.Greater(Vector3.Dot(c - m.Pos, Into(m)), UndercityLightPlan.HeadStreet, "the pool lies on the street side of the lamp head");
            }
        }

        [Test] public void Masts_NoneNearARelayVaultOrTheLiberationRing()
        {
            var lv = D().Level; var rings = UndercityLightPlan.KeepOut(lv); Assert.GreaterOrEqual(rings.Count, 3, "the map has relays and vaults to keep clear of");
            bool relay = false; foreach (var mk in lv.Marks) if (mk.Kind == MarkKind.Relay) relay = true; Assert.IsTrue(relay);
            foreach (var m in UndercityLightPlan.Masts(D()))
                foreach (var r in rings) Assert.Greater(new Vector2(m.Pos.x - r.x, m.Pos.z - r.y).magnitude, r.z, $"mast {m.Pos} outside the ring at ({r.x}, {r.y}) r {r.z}");
        }

        [Test] public void Masts_NeverStandInTheExtractionRingOrAtTheInsertion()
        {
            var lv = D().Level; var ins = Billboards.InsertPoint(lv);
            foreach (var m in UndercityLightPlan.Masts(D()))
            {
                if (lv.Extract != null) { var e = new Vector2(m.Pos.x - lv.Extract[0], m.Pos.z - lv.Extract[2]); Assert.Greater(e.magnitude, lv.ExtractR, $"mast {m.Pos} outside the ring"); }
                var q = m.Pos - ins; q.y = 0; Assert.Greater(q.magnitude, 12f);
            }
        }

        [Test] public void StreetProps_TakesTheMastsFromThePlanNotFromChance()
        {
            var props = StreetProps.Place(D(), HlTune.Seed, HlDressing.Place(D(), HlTune.Seed));
            var plan = UndercityLightPlan.Masts(D()); int masts = 0;
            foreach (var p in props) if (p.Kind == StreetPropKind.Mast) { masts++; bool found = false; foreach (var m in plan) if ((m.Pos - p.Pos).sqrMagnitude < 0.01f) found = true; Assert.IsTrue(found, $"mast {p.Pos} is the plan's"); }
            Assert.Greater(masts, 6, "the cap of 6 is gone");
            Assert.GreaterOrEqual(masts, plan.Count - 4, "a prop in the way costs a station, not the rhythm");
        }

        [Test] public void Pools_OneSodiumPoolAndOneSourcePerMast()
        {
            var lp = P().Lights; Assert.IsNotNull(lp);
            Assert.AreEqual(UndercityLightPlan.Masts(D()).Count, lp.Masts);
            Assert.AreEqual(lp.Masts, lp.MastPools);
            int srcs = 0; foreach (var s in P().Sources) if (s.C.r > s.C.b * 2f && Mathf.Abs(s.C.g - s.C.r * 0.55f) < 0.05f) srcs++;
            Assert.GreaterOrEqual(srcs, lp.Masts, "each mast adds a sodium wet-street source through Plan.Sources");
foreach (var m in UndercityLightPlan.Masts(D()))
            {   // the wet street takes the nearest WetMax sources: a station is never in a field of more than that
                int near = 0; foreach (var q in P().Sources) { if (new Vector2(q.Foot.x - m.Lamp.x, q.Foot.z - m.Lamp.z).magnitude < 60f) near++; }
                Assert.LessOrEqual(near, HlNightPools.WetMax * 2, $"sources within 60 m of the mast at {m.Pos}");
            }
        }

        [Test] public void DeckStrips_OnlyUnderTheSlabWithHeadroom()
        {
            var lp = P().Lights; Assert.Greater(lp.DeckStrips, 20, "the deck has its cold white strips");
            var g = D().Grid; var lv = D().Level; int checkedN = 0;
            foreach (var kv in P().DeckGlow) for (int i = 0; i + 3 < kv.Value.V.Count; i += 1)
            {
                if (kv.Value.N[i] != Vector3.down) continue;
                var v = kv.Value.V[i]; var c = kv.Value.C[i]; if (c.b <= c.r || c.r < 0.6f * c.b) continue;   // the cold white quads face down
                int x = Mathf.FloorToInt(v.x), z = Mathf.FloorToInt(Mathf.Min(v.z, g.D - 1)); if (x < lv.DeckX || x >= lv.DeckX + lv.DeckW) continue;
                int u = UndercityLights.Underside(g, x, z); if (u < 0) continue;
                Assert.AreEqual(u - 0.05f, v.y, 0.01f, $"strip vertex {v} hangs under the slab"); checkedN++;
            }
            Assert.Greater(checkedN, 20);
        }

        [Test] public void Floods_OnlyOnPodiumCellsAndOnlyTheStatesRedAndWhite()
        {
            var lp = P().Lights; Assert.Greater(lp.Floods, 4, "the podium has its floods");
            var g = D().Grid; var lv = D().Level; int slab = UndercityState.SlabRow(g, lv); int posts = 0;
            foreach (var kv in P().Pool) foreach (var c in kv.Value.C)
            {   // no pink and no cyan in any flood, strip or mast pool colour: the pool colours are red, white and sodium only
                if (c.r + c.g + c.b < 0.05f) continue; Color.RGBToHSV(new Color(c.r, c.g, c.b) / Mathf.Max(c.r, c.g, c.b), out float h, out float s, out _);
                bool cyan = s > 0.35f && h > 0.46f && h < 0.56f, pink = s > 0.3f && h > 0.8f && h < 0.96f;
                Assert.IsFalse(cyan || pink, $"pool colour {c} is neither cyan nor pink");
            }
            foreach (var s in P().Sources) { if (s.Foot.x < lv.PodX) continue; Assert.GreaterOrEqual(s.Foot.y, slab + 1f - 0.5f, "podium sources lie on the slab"); posts++; }
            Assert.Greater(posts, 4);
        }

        [Test] public void Floods_RimSkipsTheStairStreetAndEveryStreetMouth()
        {
            var lv = D().Level;
            Assert.IsTrue(UndercityLights.InStreetMouth(lv, lv.StairSt + 5), "the stair street");
            foreach (int sz in lv.Streets) Assert.IsTrue(UndercityLights.InStreetMouth(lv, sz + 3), "street " + sz);
            int slab = UndercityState.SlabRow(D().Grid, lv); int rim = lv.PodX + 4;
            foreach (var kv in P().Fix) foreach (var v in kv.Value.V)
            {
                if (Mathf.Abs(v.x - (rim + 0.5f)) > 1f || v.y < slab + 2f) continue;   // a rim post's vertices
                Assert.IsFalse(UndercityLights.InStreetMouth(lv, Mathf.FloorToInt(v.z)), $"rim post at z {v.z} stands in a street mouth");
            }
        }

        [Test] public void DeckStrips_GoWithTheirSpansChunk()
        {
            var d = new District(HlTune.Seed, new List<HlEvent>()); var plan = UndercityGround.Plan(d);
            Assert.Greater(plan.DeckGlow.Count, 2, "strips are grouped per deck chunk");
            foreach (var kv in plan.DeckGlow) { Assert.Less(kv.Key, d.Chunks.Count); Assert.AreEqual(ChunkState.Standing, d.Chunks[kv.Key].State); }
            var v = UndercityGroundView.Sync(d);
            try
            {
                Assert.IsNotNull(v);
                int before = v.DeckStripVerts; Assert.Greater(before, 0);
                int hit = -1; foreach (var kv in plan.DeckGlow) { hit = kv.Key; break; }
                int gone = plan.DeckGlow[hit].V.Count;
                d.Chunks[hit].State = ChunkState.Gone; v.RefreshDeckStrips();
                Assert.AreEqual(before - gone, v.DeckStripVerts, "the collapsed span's strips left the mesh, the rest stay");
                UndercityGroundView.Clear(); var late = UndercityGroundView.Sync(d);   // a peer's view built after the collapse
                Assert.AreEqual(before - gone, late.DeckStripVerts, "a view built after the collapse shows what the host shows");
            }
            finally { UndercityGroundView.Clear(); }
        }

        [Test] public void Palette_NoPinkOrCyanInTheFixtures()
        {
            foreach (var c in new[] { UndercityLights.Sodium, UndercityLights.Cold, UndercityLights.FloodRed, UndercityLights.FloodWhite })
            {
                Color.RGBToHSV(c, out float h, out float s, out _);
                Assert.IsFalse(s > 0.35f && ((h > 0.46f && h < 0.56f) || (h > 0.8f && h < 0.96f)), $"{c} is not cyan or pink");
            }
        }

        [Test] public void Mount_AddsNoRealTimeLight()
        {
            int before = Object.FindObjectsByType<Light>(FindObjectsInactive.Include).Length;
            var v = UndercityGroundView.Sync(D());
            try
            {
                Assert.IsNotNull(v, "the ground view mounted");
                Assert.AreEqual(before, Object.FindObjectsByType<Light>(FindObjectsInactive.Include).Length, "no new Light component after the mount");
                Assert.AreEqual(0, v.GetComponentsInChildren<Light>(true).Length);
            }
            finally { UndercityGroundView.Clear(); }
        }
    }
}
