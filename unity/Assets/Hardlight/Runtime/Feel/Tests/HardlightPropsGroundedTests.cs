using System.Collections.Generic;
using System.Text;
using Hardlight.Gen;
using Hardlight.Runtime.Dressing;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // V3 round 2 (kr0's web playtest, feedback 20261118202128-ef6d39ef: "props and boxes float in the air"). Every dressing and kit piece the
    // Undercity build draws either stands on the voxel surface under its footprint (its bottom within Tol of the top of the solid under each
    // corner and its centre: not hanging over an edge, not sunk into the floor) or hangs on a wall (its back within Tol of a solid wall face,
    // the wall behind it). Undercity district seeds 1 to 50, the dressing seeded alike, with the shipped kitbash in the swap table.
    public class HardlightPropsGroundedTests
    {
        public const float Tol = 0.3f;

        [SetUp] public void Up() { LookProfile.SetAll(true); UndercityDressing.ClearKit(); }
        [TearDown] public void Down() { LookProfile.SetAll(true); UndercityDressing.ClearKit(); }

        static bool Solid(VoxelGrid g, float x, float y, float z) => g.Get(Mathf.FloorToInt(x), Mathf.FloorToInt(y), Mathf.FloorToInt(z)) != 0;

        /// True when a bottom at y over (x, z) sits within Tol of the top of the voxel column there: solid just under it, open just over it.
        public static bool OnSurface(VoxelGrid g, float x, float y, float z) => Solid(g, x, y - Tol, z) && !Solid(g, x, y + Tol, z);

        /// The footprint check: the centre and the four corners (inset 0.15 m) of a box of half size (hx, hz) turned by yaw degrees.
        public static string Footprint(VoxelGrid g, Vector3 centre, float hx, float hz, float yaw, float bottom)
        {
            var rot = Quaternion.Euler(0f, yaw, 0f);
            if (!OnSurface(g, centre.x, bottom, centre.z)) return Solid(g, centre.x, bottom + Tol, centre.z) ? "sunk" : "floats";
            hx = Mathf.Max(0f, hx - 0.15f); hz = Mathf.Max(0f, hz - 0.15f);
            foreach (var sx in Signs)
                foreach (var sz in Signs)
                {
                    var p = centre + rot * new Vector3(sx * hx, 0f, sz * hz);
                    if (!Solid(g, p.x, bottom - Tol, p.z)) return "overhangs";
                    if (Solid(g, p.x, bottom + Tol, p.z)) return "in a wall";
                }
            return null;
        }
        static readonly float[] Signs = { -1f, 1f };

        /// The wall check: the wall behind the piece's back (its centre less half its depth along the facing) at its bottom (and at its
        /// top, for a piece that must not stand over its roof), and open air in front of the wall over its height: a ledge or a lower roof in
        /// front may meet its bottom (within Tol: it rests on it) but not stand into it.
        public static string OnWall(VoxelGrid g, Vector3 pos, Vector3 size, int dir, bool topToo)
        {
            var n = HlDressing.Outward(dir); var side = new Vector3(-n.z, 0f, n.x);
            var back = pos - n * (size.z * 0.5f);
            float bottom = pos.y - size.y * 0.5f, top = pos.y + size.y * 0.5f, lo = bottom + 0.05f, hi = top - 0.05f;
            var behind = back - n * Tol;
            if (!Solid(g, behind.x, lo, behind.z)) return Solid(g, back.x - n.x * 1.2f, lo, back.z - n.z * 1.2f) ? "off its wall" : "no wall behind";
            if (topToo && !Solid(g, behind.x, hi, behind.z)) return "over its roof";
            float w = Mathf.Max(0f, size.x * 0.5f - 0.15f);
            foreach (var k in new[] { -1f, 0f, 1f })
            {
                var f = back + n * 0.5f + side * (w * k);
                int fx = Mathf.FloorToInt(f.x), fz = Mathf.FloorToInt(f.z), y = Mathf.FloorToInt(bottom + 0.01f);
                if (g.Get(fx, y, fz) == 0) continue;   // open at its bottom: nothing it stands into
                while (y < g.H && g.Get(fx, y, fz) != 0) y++;   // the top of the ledge it meets
                if (y - bottom > Tol) return y >= top ? "buried in front" : "sunk into a ledge";
            }
            return null;
        }

        public struct Bad { public string What, Why; public Vector3 At; public override string ToString() => $"{What} at {At} {Why}"; }

        /// Every drawn piece of a built Undercity dressing that neither stands on the surface nor hangs on a wall.
        public static List<Bad> Check(HlDressing dr, VoxelGrid g)
        {
            var bad = new List<Bad>();
            void Add(string what, Vector3 at, string why) { if (why != null) bad.Add(new Bad { What = what, At = at, Why = why }); }
            foreach (var it in dr.Items)
            {
                if (it.Kind == HlDressing.Kind.Cable || it.Hidden || dr.UcHidesItem(it)) continue;
                var n = HlDressing.Outward(it.Dir);
                if (it.Kind == HlDressing.Kind.Crate)
                {
                    HlDressing.CrateFoot(it, out var c, out var h, out float yaw);   // the crate as drawn, or the bigger dumpster it becomes
                    Add("crate", it.Pos, Footprint(g, c, h.x, h.y, yaw, it.Pos.y - it.Size.y * 0.5f));
                    continue;
                }
                if (it.Kind == HlDressing.Kind.Graffiti)
                {
                    // a flat tag: on a drawn shutter's face (the same wall, the shutter's box around its centre), or on the wall itself
                    bool onShutter = false;
                    foreach (var s in dr.Items)
                        if (s.Kind == HlDressing.Kind.Shutter && !s.Hidden && !dr.UcHidesItem(s) && s.Dir == it.Dir
                            && Mathf.Abs(Vector3.Dot(s.Pos - it.Pos, n)) < 0.6f && Mathf.Abs(Vector3.Dot(s.Pos - it.Pos, new Vector3(-n.z, 0f, n.x))) <= s.Size.x * 0.5f && Mathf.Abs(s.Pos.y - it.Pos.y) <= s.Size.y * 0.5f)
                            onShutter = true;
                    if (!onShutter) Add("tag", it.Pos, OnWall(g, it.Pos, new Vector3(it.Size.x, it.Size.y, 0f), it.Dir, false));
                    continue;
                }
                bool jut = it.Kind == HlDressing.Kind.BladeSign;
                var size = it.Size; if (it.Kind == HlDressing.Kind.AcUnit) size.y = HlDressing.DrawHalf(it) * 2f;
                Add(it.Kind.ToString(), it.Pos, OnWall(g, jut ? it.Pos - n * (it.Size.z * 0.5f + 0.15f) : it.Pos, jut ? new Vector3(size.x, size.y, 0.3f) : size, it.Dir,
                    it.Kind == HlDressing.Kind.AcUnit || it.Kind == HlDressing.Kind.Trim));
            }
            foreach (var r in dr.Roofs)
            {
                var h = HlDressing.RoofHalf(r.Prop);
                Add("roof " + r.Prop, r.Pos, Footprint(g, r.Pos, h.x, h.y, r.Yaw, r.Pos.y));
            }
            foreach (var p in dr.Uc)
            {
                if (p.Band == UcBand.Line) continue;
                string what = "uc " + p.Shape;
                switch (p.Band)
                {
                    case UcBand.RoofClutter:
                        Add(what, p.Pos, Footprint(g, new Vector3(p.Pos.x, 0f, p.Pos.z), p.Size.x * 0.5f, p.Size.z * 0.5f, 0f, p.Group >= UndercityPlan.KitGroup ? p.Floor : p.Bottom));   // S7: a slum kit roof piece stands sunk into the voxel roof (to meet the kit mesh); Floor is the voxel surface
                        break;
                    case UcBand.Roof:   // a frame on legs: the legs' feet on the roof under the panel's plan
                        {
                            var right = new Vector3(-p.Normal.z, 0f, p.Normal.x);
                            string why = null;
                            foreach (var s in Signs)
                            {
                                var leg = p.Pos + right * (s * (p.Size.x * 0.5f - 0.3f));
                                if (!OnSurface(g, leg.x, p.Base, leg.z)) why = "leg off its roof";
                            }
                            Add(what, p.Pos, why);
                            break;
                        }
                    case UcBand.Ground:   // a puddle lies flat on the street
                        Add(what, p.Pos, OnSurface(g, p.Pos.x, p.Floor, p.Pos.z) && Mathf.Abs(p.Pos.y - p.Floor) < Tol ? null : "off the street");
                        break;
                    default:
                        if (p.Shape == UcShape.Counter)
                        {
                            float yaw = Quaternion.LookRotation(p.Normal, Vector3.up).eulerAngles.y;
                            Add(what, p.Pos, Footprint(g, p.Pos, p.Size.x * 0.5f, p.Size.z * 0.5f, yaw, p.Bottom));
                        }
                        else Add(what, p.Pos, OnWall(g, p.Pos, p.Size, p.Dir, false));   // signs, blades (arms at the wall), awnings, mouths: back on the face
                        break;
                }
            }
            foreach (var p in dr.StreetPropList)
            {
                var row = StreetPropKit.Row(p.Kind);
                if (p.Kind == StreetPropKind.StencilPlate) continue;   // fixed 0.75 m up a barricade's face (the barricade stands on the street)
                if (p.Kind == StreetPropKind.Mast) { Add("street Mast", p.Pos, OnSurface(g, p.Pos.x, p.Pos.y, p.Pos.z) ? null : "floats"); continue; }   // a pole: its foot
                Add("street " + p.Kind, p.Pos, Footprint(g, p.Pos, row.Size.x * 0.5f, row.Size.z * 0.5f, p.Yaw, p.Pos.y));
            }
            foreach (var b in dr.Boards)
                if (b.Standalone) Add(b.Kind + " board", b.Foot, OnSurface(g, b.Foot.x, b.Foot.y, b.Foot.z) ? null : "foot floats");
            return bad;
        }

        static IEnumerable<int> Seeds() { for (int s = 1; s <= 50; s++) yield return s; }

        [TestCaseSource(nameof(Seeds))]
        public void EveryUndercityPieceStandsOnItsSurfaceOrHangsOnAWall(int seed)
        {
            var d = new District(seed, new List<HlEvent>(), ProfileId.Undercity);
            var go = new GameObject("dressing");
            try
            {
                var dr = go.AddComponent<HlDressing>();
                dr.Build(d, seed);
                Assert.IsTrue(dr.UndercityOn, "the Undercity pass is on");
                var bad = Check(dr, d.Grid);
                Debug.Log($"V3GROUND seed {seed}: lowered {dr.SeatLowered} raised {dr.SeatRaised} hidden {dr.SeatDropped} (crates {dr.CratesDropped}) street props dropped {dr.StreetPropsDropped}");
                var by = new SortedDictionary<string, int>();
                foreach (var b in bad) { var k = b.What + " " + b.Why; by.TryGetValue(k, out int c); by[k] = c + 1; }
                var sb = new StringBuilder();
                foreach (var kv in by) sb.Append(kv.Key).Append(' ').Append(kv.Value).Append("; ");
                Assert.IsEmpty(bad, $"seed {seed}: {bad.Count} pieces float or sink ({sb}) first: {string.Join("; ", bad.GetRange(0, Mathf.Min(6, bad.Count)))}");
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
