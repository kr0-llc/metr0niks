using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Runtime.Dressing;
using Hardlight.Runtime.Feel;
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
                    if (it.Kind == HlDressing.Kind.Cable || it.Hidden) continue;   // a piece the seat pass left undrawn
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
            int dropped = HlDressing.SeatAll(g, items, Billboards.Place(d, 92776168, HlDressing.Place(d, 92776168)), out int lowered);
            Assert.GreaterOrEqual(lowered, floating - dropped, "most come down onto their wall rather than go");
            int acGone = 0; foreach (var it in items) if (it.Kind == HlDressing.Kind.AcUnit && it.Hidden) acGone++;   // K2 (2026-12-01): the seat pass also hides trim bands and pipes; the Undercity now places fewer of every kind, so the AC units are counted alone
            Assert.Less(acGone, floating / 4 + 1, "few go");
            Assert.AreEqual(before, items.Count, "the list keeps its order and count (the undrawn ones stay in it, hidden)");
            int flagged = 0; foreach (var it in items) if (it.Hidden) flagged++;
            Assert.AreEqual(dropped, flagged, "the hidden flag rides the piece itself (no key another piece could share)");
            foreach (var it in items)
            {
                if (it.Kind != HlDressing.Kind.AcUnit || it.Hidden) continue;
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
                for (int i = 0; i < a.Count; i++) { Assert.AreEqual(a[i].Place, b[i].Place); Assert.AreEqual(a[i].Chunk, b[i].Chunk); Assert.AreEqual(a[i].Kind, b[i].Kind); Assert.AreEqual(a[i].Lx, b[i].Lx); Assert.AreEqual(a[i].Lz, b[i].Lz); }   // a State picture may move down with its plate (y only)
            }
            finally { Object.DestroyImmediate(go); }
        }

        // review note 2: a hidden piece's spill copy throws no neon light
        [Test]
        public void HiddenPiecesThrowNoSpillLight()
        {
            var sign = new HlDressing.Item { Kind = HlDressing.Kind.BladeSign, Pos = new Vector3(10, 12, 10), Size = new Vector3(0.7f, 6f, 2.8f), Dir = 0, Chunk = 1 };
            var list = new List<HlDressing.Item> { sign };
            var idx = new int[4]; var dist = new float[4];
            Assert.AreEqual(1, HlNeonSpill.SelectNearest(list, null, new Vector3(12, 10, 10), idx, dist), "a drawn sign is a spill candidate");
            sign.Hidden = true; list[0] = sign;
            Assert.AreEqual(0, HlNeonSpill.SelectNearest(list, null, new Vector3(12, 10, 10), idx, dist), "a hidden one is not");

            var d = D(4, ProfileId.Undercity);
            var go = new GameObject("dressing");
            try
            {
                var dr = go.AddComponent<HlDressing>(); dr.Build(d, 92776168);
                int hiddenItems = 0, hiddenSpill = 0;
                foreach (var it in dr.Items) if (it.Hidden) hiddenItems++;
                foreach (var it in dr.SpillItems) if (it.Hidden) hiddenSpill++;
                Assert.AreEqual(dr.SeatDropped, hiddenItems);
                Assert.AreEqual(hiddenItems, hiddenSpill, "the spill list's copies are hidden alike");
                // review note 3: no neon pool hangs off a hidden piece
                foreach (var l in dr.PoolLights)
                    foreach (var it in dr.Items)
                        if (it.Hidden) Assert.Greater((l.transform.position - (it.Pos + HlDressing.Outward(it.Dir) * 3f)).sqrMagnitude, 0.0001f, $"pool at a hidden piece {it.Pos}");
            }
            finally { Object.DestroyImmediate(go); }
        }

        // review note 4: a State plate's picture moves with the plate (same board index, so the same propaganda id), or is covered when it hides
        [Test]
        public void AStatePlatesPictureFollowsItsSeatedPlate()
        {
            var plate = new HlDressing.Item { Kind = HlDressing.Kind.Trim, State = true, Glyph = 41, Chunk = 7, Dir = 2, Pos = new Vector3(20.5f, 10f, 30.5f), Size = new Vector3(1.5f, 4.2f, 0.26f) };
            float ih = plate.Size.y * 0.56f, ph = ih * 0.7f;
            var pos = plate.Pos + HlDressing.Outward(2) * (0.05f + plate.Size.z * 0.5f + 0.02f) + Vector3.up * (ih * 0.5f - ph * 0.5f);
            var field = new Board { Kind = BoardKind.Field, Dir = 2, Chunk = 7, Pos = pos, W = plate.Size.x * 0.72f, H = ph, Lo = pos - Vector3.one, Hi = pos + Vector3.one };
            var other = new Board { Kind = BoardKind.Wall, Dir = 2, Chunk = 7, Pos = pos + Vector3.right * 30f, W = 4f, H = 3f };
            Assert.IsTrue(HlDressing.FieldOf(field, plate)); Assert.IsFalse(HlDressing.FieldOf(other, plate));
            Assert.IsFalse(HlDressing.OnBoard(plate, plate, new List<Board> { field }), "a plate's own picture does not block its seat");

            var before = new List<HlDressing.Item> { plate };
            var lowered = plate; lowered.Pos.y -= 1.5f;
            var boards = new List<Board> { other, field }; var covered = new HashSet<int>();
            Assert.AreEqual(1, HlDressing.FollowPlates(before, new List<HlDressing.Item> { lowered }, boards, covered));
            Assert.AreEqual(pos.y - 1.5f, boards[1].Pos.y, 1e-4f, "the picture moved down with its plate");
            Assert.AreEqual(pos.y - 1.5f + 1f, boards[1].Hi.y, 1e-4f);
            Assert.AreEqual(other.Pos, boards[0].Pos, "other boards stay"); Assert.AreEqual(BoardKind.Field, boards[1].Kind, "same index");
            Assert.IsEmpty(covered);

            var hidden = plate; hidden.Hidden = true;
            boards = new List<Board> { other, field };
            Assert.AreEqual(0, HlDressing.FollowPlates(before, new List<HlDressing.Item> { hidden }, boards, covered));
            CollectionAssert.AreEquivalent(new[] { 1 }, covered, "a hidden plate's picture is covered, not drawn");

            // on the built district, every seated State plate's picture sits on the plate as seated
            foreach (var c in Cases)
            {
                var a = (object[])c; var d = D((int)a[0], (ProfileId)a[1]);
                var go = new GameObject("dressing");
                try
                {
                    var dr = go.AddComponent<HlDressing>(); dr.Build(d, (int)a[2]);
                    foreach (var it in dr.Items)
                    {
                        if (it.Kind != HlDressing.Kind.Trim || !it.State || it.Glyph < 40 || it.Hidden) continue;
                        float al = it.Dir < 2 ? it.Pos.z : it.Pos.x, want = it.Pos.y + it.Size.y * 0.56f * 0.15f;
                        foreach (var bd in dr.Boards)
                        {
                            if (bd.Kind != BoardKind.Field || bd.Dir != it.Dir || bd.Chunk != it.Chunk || Mathf.Abs((bd.Dir < 2 ? bd.Pos.z : bd.Pos.x) - al) > 0.05f || Mathf.Abs(bd.Pos.y - want) > 3f) continue;
                            Assert.IsTrue(HlDressing.FieldOf(bd, it), $"the picture of the plate at {it.Pos} sits on it ({bd.Pos.y} vs {want})");
                        }
                    }
                }
                finally { Object.DestroyImmediate(go); }
            }
        }
    }
}
