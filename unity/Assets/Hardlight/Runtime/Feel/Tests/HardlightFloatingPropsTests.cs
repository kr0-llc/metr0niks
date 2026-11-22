using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Runtime.Dressing;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // V3, kr0's web playtest (2026-11-18, feedback 20261118202128-ef6d39ef, Undercity raid seed 92776168 on district seed 4): "the map is
    // full of these props and boxes that are sort of floating in the air". AC units and trim bands hung over lower roofs. Every built
    // dressing piece now stands on a solid voxel: wall pieces on their wall, roof props and the Undercity roof clutter on their roof, street
    // props and pole and rooftop boards on their floor. View rules only; the propaganda targets (the sim's pin) are unchanged.
    public class HardlightFloatingPropsTests
    {
        [SetUp] public void Up() { LookProfile.SetAll(true); UndercityDressing.ClearKit(); }
        [TearDown] public void Down() { LookProfile.SetAll(true); UndercityDressing.ClearKit(); }

        static readonly Dictionary<(int, ProfileId), District> districts = new Dictionary<(int, ProfileId), District>();
        static District D(int seed, ProfileId p)
        {
            if (!districts.TryGetValue((seed, p), out var d)) districts[(seed, p)] = d = new District(seed, new List<HlEvent>(), p);
            return d;
        }

        // (district seed, profile, dressing seed): the report's raid, the default seed, the Foundry op 2 seed
        static readonly object[] Cases =
        {
            new object[] { 4, ProfileId.Undercity, 92776168 },
            new object[] { 4, ProfileId.Undercity, 4 },
            new object[] { 4242, ProfileId.FoundryBelt, 4242 },
        };

        static bool Solid(VoxelGrid g, float x, float y, float z) => g.Get(Mathf.FloorToInt(x), Mathf.FloorToInt(y), Mathf.FloorToInt(z)) != 0;

        [TestCaseSource(nameof(Cases))]
        public void EveryBuiltDressingPieceStandsOnASolidSurface(int districtSeed, ProfileId profile, int seed)
        {
            var d = D(districtSeed, profile); var g = d.Grid;
            var go = new GameObject("dressing");
            try
            {
                var dr = go.AddComponent<HlDressing>();
                dr.Build(d, seed);
                var bad = new List<string>();
                foreach (var it in dr.Items)
                {
                    if (it.Kind == HlDressing.Kind.Cable || dr.SeatHides(it)) continue;   // a piece the seat pass left undrawn
                    if (it.Kind == HlDressing.Kind.Crate)
                    {
                        if (!Solid(g, it.Pos.x, it.Pos.y - it.Size.y * 0.5f - 0.5f, it.Pos.z)) bad.Add($"crate at {it.Pos}");
                        continue;
                    }
                    if (!HlDressing.Supported(g, it)) bad.Add($"{it.Kind} at {it.Pos} (wall top {HlDressing.WallTop(g, it)})");
                }
                foreach (var r in dr.Roofs)
                {
                    var h = HlDressing.RoofHalf(r.Prop); if (r.Yaw != 0f) h = new Vector2(h.y, h.x);
                    foreach (var sx in new[] { -1f, 1f })
                        foreach (var sz in new[] { -1f, 1f })
                            if (!Solid(g, r.Pos.x + sx * (h.x - 0.1f), r.Pos.y - 0.5f, r.Pos.z + sz * (h.y - 0.1f))) { bad.Add($"roof {r.Prop} at {r.Pos}"); goto nextRoof; }
                    nextRoof:;
                }
                foreach (var p in dr.Uc)
                {
                    if (p.Band == UcBand.Line || p.Shape == UcShape.Puddle) continue;
                    if (p.Band == UcBand.RoofClutter)
                    {
                        foreach (var sx in new[] { -1f, 1f })
                            foreach (var sz in new[] { -1f, 1f })
                                if (!Solid(g, p.Pos.x + sx * (p.Size.x * 0.5f - 0.1f), p.Floor - 0.5f, p.Pos.z + sz * (p.Size.z * 0.5f - 0.1f))) { bad.Add($"uc {p.Shape} at {p.Pos}"); goto nextUc; }
                    }
                    else if (p.Band == UcBand.Roof) { if (!Solid(g, p.Pos.x, p.Base - 0.5f, p.Pos.z)) bad.Add($"uc frame at {p.Pos}"); }
                    else if (!Solid(g, p.Cx + 0.5f, p.Pos.y, p.Cz + 0.5f)) bad.Add($"uc {p.Shape} at {p.Pos} off its wall");
                    nextUc:;
                }
                foreach (var p in dr.StreetPropList)
                {
                    float foot = p.Kind == StreetPropKind.StencilPlate ? p.Pos.y - 0.75f : p.Pos.y;   // a stencil plate is fixed 0.75 m up a barricade standing on the street
                    if (!Solid(g, p.Pos.x, foot - 0.5f, p.Pos.z)) bad.Add($"street {p.Kind} at {p.Pos}");
                }
                foreach (var b in dr.Boards)
                    if (b.Standalone && !Solid(g, b.Foot.x, b.Foot.y - 0.5f, b.Foot.z)) bad.Add($"{b.Kind} board foot at {b.Foot}");
                Assert.IsEmpty(bad, $"district {districtSeed} {profile}, seed {seed}: {bad.Count} floating, first: {string.Join("; ", bad.GetRange(0, Mathf.Min(6, bad.Count)))}");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void TheReportedRaidHadFloatingAcUnitsThatNowSitUnderTheirRoof()
        {
            var d = D(4, ProfileId.Undercity); var g = d.Grid;
            var items = HlDressing.Place(d, 92776168);
            int floating = 0;
            foreach (var it in items) if (it.Kind == HlDressing.Kind.AcUnit && !HlDressing.Supported(g, it)) floating++;
            Assert.Greater(floating, 20, "Place alone still hangs AC units over lower roofs (the report's raid)");
            int before = items.Count;
            var hidden = new HashSet<(HlDressing.Kind, Vector3)>();
            int dropped = HlDressing.SeatAll(g, items, Billboards.Place(d, 92776168, HlDressing.Place(d, 92776168)), hidden, out int lowered);
            Assert.GreaterOrEqual(lowered, floating - dropped, "most come down onto their wall rather than go");
            Assert.Less(dropped, floating / 4 + 1, "few go");
            Assert.AreEqual(before, items.Count, "the list keeps its order and count (the undrawn ones stay in it, hidden)");
            Assert.AreEqual(dropped, hidden.Count);
            foreach (var it in items)
            {
                if (it.Kind != HlDressing.Kind.AcUnit || hidden.Contains((it.Kind, it.Pos))) continue;
                Assert.IsTrue(HlDressing.Supported(g, it), $"AC at {it.Pos}");
                Assert.GreaterOrEqual(it.Pos.y - HlDressing.DrawHalf(it), it.Cy + HlDressing.Headroom - 0.01f, $"AC at {it.Pos} stays over the mech's headroom");
            }
        }

        [Test]
        public void SeatingLeavesThePropagandaTargetsAlone()
        {
            var d = D(4, ProfileId.Undercity);
            var a = PropagandaTargets.Build(d, 92776168);
            var go = new GameObject("dressing");
            try
            {
                var dr = go.AddComponent<HlDressing>(); dr.Build(d, 92776168);
                Assert.Greater(dr.SeatLowered, 0, "the report's raid seats pieces");
                var b = PropagandaTargets.FromBoards(dr.Boards);   // the boards the seated dressing draws are the sim's targets, in the same order
                Assert.AreEqual(a.Count, b.Count);
                for (int i = 0; i < a.Count; i++) { Assert.AreEqual(a[i].Place, b[i].Place); Assert.AreEqual(a[i].Chunk, b[i].Chunk); Assert.AreEqual(a[i].Lx, b[i].Lx); Assert.AreEqual(a[i].Hy, b[i].Hy); }
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
