using System.Collections.Generic;
using Hardlight.Sim;
using UnityEngine;
using CityLabGrid = Hardlight.Gen.VoxelGrid;

namespace Hardlight.Runtime.Dressing
{
    // V3 (kr0's web playtest, 2026-11-18, feedback 20261118202128-ef6d39ef: "props and boxes sort of floating in the air"). Place hangs an
    // AC unit 12 to 19.7 m up on any wall of 13 m or more, and a trim band at 5.5 or 9.5 m on any wall of 7 m or more, so on a lower wall the
    // unit or the band hung over the roof, in the sky. Place stays as it is: the boards are placed around its list and their order is the
    // propaganda id the sim reads (PropagandaTargets), so the pins never move. Build seats the list afterwards, view only: a hanging piece comes
    // down onto its wall (its top a SeatGap under the lowest wall top across its width), and goes when the wall is too low to hold it above
    // the mech's headroom, or when the lowered piece would land on a board.
    public sealed partial class HlDressing
    {
        public const float SeatGap = 0.4f;         // metres of wall left above a seated piece's top
        public const float AcDrawHalf = 0.75f;     // half the height an AC unit draws at (the Tripo pair is 1.42 m tall, the box 1.3 m)
        public const float TrimFloor = 3f;         // a trim band seated lower than this over the street goes (it would sit on the shutters)
        public int SeatLowered { get; private set; }
        public int SeatDropped { get; private set; }

        /// True for the pieces that hang on a wall (everything but the crates at the wall foot and the cables across the street).
        public static bool Hangs(Kind k) => k != Kind.Crate && k != Kind.Cable;

        /// Half the height a piece draws at.
        public static float DrawHalf(in Item it) => it.Kind == Kind.AcUnit ? Mathf.Max(AcDrawHalf, it.Size.y * 0.5f) : it.Size.y * 0.5f;

        /// The wall's top behind a wall piece: the solid run up from its floor (Cy) on its own column, and on the two columns beside it along
        /// the wall where they stand (the lowest of them, so a 2 m piece never hangs over a lower step of the roof).
        public static int WallTop(CityLabGrid g, in Item it)
        {
            int cy = it.Cy;
            int Run(int x, int z) { int y = cy; while (y < g.H && g.Get(x, y, z) != 0) y++; return y; }
            int top = Run(it.Cx, it.Cz);
            int ax = it.Dir < 2 ? 0 : 1, az = it.Dir < 2 ? 1 : 0;
            for (int s = -1; s <= 1; s += 2)
            {
                int px = it.Cx + ax * s, pz = it.Cz + az * s;
                if (!g.InBounds(px, it.Cy, pz) || g.Get(px, it.Cy + 2, pz) == 0) continue;   // the wall ends here (a corner): the piece's own column holds it
                top = Mathf.Min(top, Run(px, pz));
            }
            return top;
        }

        /// True when the wall holds the piece: an AC unit or a trim band has the wall behind its whole height (no part over the roof); a sign,
        /// a shutter, a pipe or a tag has the wall behind its lowest metre (a blade or a vertical sign may stand proud of a low roof, as on the boards).
        /// Crates and cables are not wall pieces (true).
        public static bool Supported(CityLabGrid g, in Item it)
        {
            if (!Hangs(it.Kind)) return true;
            float half = DrawHalf(it);
            if (it.Kind == Kind.AcUnit || it.Kind == Kind.Trim) return it.Pos.y + half <= WallTop(g, it) + 0.01f && g.Get(it.Cx, Mathf.FloorToInt(it.Pos.y - half), it.Cz) != 0;
            float bottom = it.Pos.y - half;
            return g.Get(it.Cx, Mathf.FloorToInt(bottom + 0.01f), it.Cz) != 0 && g.Get(it.Cx, Mathf.FloorToInt(bottom + Mathf.Min(1f, half)), it.Cz) != 0;
        }

        /// True when Seat would bring this AC unit down onto its wall (rather than hide it): the seated piece clears the mech's headroom.
        public static bool CanSeatAc(CityLabGrid g, in Item it)
        {
            float half = DrawHalf(it), y = WallTop(g, it) - SeatGap - half;
            return y >= it.Cy + Headroom + half && y < it.Pos.y + 1e-3f;
        }

        /// Seats one wall piece on its wall. Returns false when it must go (its wall is too low for it, or it is a sign whose wall is missing).
        public static bool Seat(CityLabGrid g, ref Item it, out bool lowered)
        {
            lowered = false;
            if (Supported(g, it)) return true;
            if (it.Kind != Kind.AcUnit && it.Kind != Kind.Trim) return false;
            float half = DrawHalf(it), y = WallTop(g, it) - SeatGap - half;
            float floor = it.Kind == Kind.AcUnit ? it.Cy + Headroom + half : it.Cy + TrimFloor;   // an AC unit stays above the mech's headroom
            if (y < floor || y >= it.Pos.y) return false;
            it.Pos.y = y; lowered = true;
            return Supported(g, it);
        }

        /// True when a seated piece lands on a wall board of the same face (half a metre round it). A State plate's own picture (placed from
        /// the plate as it was, `placed`) moves with it and does not count.
        public static bool OnBoard(in Item it, IReadOnlyList<Board> boards) => OnBoard(it, it, boards);
        public static bool OnBoard(in Item it, in Item placed, IReadOnlyList<Board> boards)
        {
            float half = DrawHalf(it), w = it.Size.x * 0.5f;
            float al = it.Dir < 2 ? it.Pos.z : it.Pos.x, plane = it.Dir < 2 ? it.Pos.x : it.Pos.z;
            foreach (var b in boards)
            {
                if (b.Standalone || b.Dir != it.Dir || FieldOf(b, placed)) continue;
                float bp = b.Dir < 2 ? b.Pos.x : b.Pos.z, ba = b.Dir < 2 ? b.Pos.z : b.Pos.x;
                if (Mathf.Abs(bp - plane) > 3.5f) continue;
                if (al + w + 0.5f <= ba - b.W * 0.5f || al - w - 0.5f >= ba + b.W * 0.5f) continue;
                if (it.Pos.y + half + 0.5f <= b.Bottom || it.Pos.y - half - 0.5f >= b.Top) continue;
                return true;
            }
            return false;
        }

        /// True for the pieces Place can hang over a lower roof (AC units and trim bands); the seat pass moves only these.
        public static bool Seats(Kind k) => k == Kind.AcUnit || k == Kind.Trim;

        /// Seats the AC units and trim bands of items in place: the list keeps its order and count (the Undercity pass and the spill list key
        /// on it). A piece that cannot be held keeps its place in the list with its Hidden flag set (drawn by nothing, throws no light; the flag
        /// rides the piece itself, so no other piece can be mistaken for it). Returns how many were hidden; lowered counts the pieces brought down.
        public static int SeatAll(CityLabGrid g, List<Item> items, IReadOnlyList<Board> boards, out int lowered)
        {
            int gone = 0; lowered = 0;
            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i];
                if (!Seats(it.Kind)) continue;
                if (Seat(g, ref it, out bool down) && !(down && boards != null && OnBoard(it, items[i], boards))) { if (down) { items[i] = it; lowered++; } continue; }
                it = items[i]; it.Hidden = true; items[i] = it; gone++;
            }
            return gone;
        }

        /// True when the seat pass left this piece undrawn (its wall cannot hold it).
        public static bool SeatHides(in Item it) => it.Hidden;

        /// True when b is the State picture Billboards.Fields put in this State plate or banner's inset field (as the plate was placed).
        public static bool FieldOf(in Board b, in Item plate)
        {
            if (b.Kind != BoardKind.Field || b.Dir != plate.Dir || b.Chunk != plate.Chunk || !plate.State || plate.Glyph < 40) return false;
            float ih = plate.Size.y * 0.56f, ph = ih * 0.7f;
            float along = plate.Dir < 2 ? plate.Pos.z : plate.Pos.x, bAlong = b.Dir < 2 ? b.Pos.z : b.Pos.x;
            return Mathf.Abs(along - bAlong) < 0.05f && Mathf.Abs(b.Pos.y - (plate.Pos.y + ih * 0.5f - ph * 0.5f)) < 0.05f;
        }

        /// Moves the State pictures of the seated plates with them (view only: the board keeps its index, so the propaganda id the sim reads is
        /// unchanged); a picture whose plate is hidden is covered (not drawn), like a board on a landmark. Returns how many boards moved.
        public static int FollowPlates(IReadOnlyList<Item> before, IReadOnlyList<Item> after, List<Board> boards, HashSet<int> covered)
        {
            int moved = 0;
            for (int i = 0; i < after.Count; i++)
            {
                var a = after[i]; var o = before[i];
                if (a.Kind != Kind.Trim || !a.State || a.Glyph < 40 || (!a.Hidden && a.Pos.y == o.Pos.y)) continue;
                for (int k = 0; k < boards.Count; k++)
                {
                    if (!FieldOf(boards[k], o)) continue;
                    if (a.Hidden) { covered?.Add(k); continue; }
                    var b = boards[k]; var dy = Vector3.up * (a.Pos.y - o.Pos.y);
                    b.Pos += dy; b.Lo += dy; b.Hi += dy; b.PanelLo += dy; b.PanelHi += dy; b.Foot += dy;
                    boards[k] = b; moved++;
                }
            }
            return moved;
        }

        public int SeatBoardsMoved { get; private set; }
        public int SeatRaised { get; private set; }
        public int CratesDropped { get; private set; }

        // ---- V3 round 2 (2026-11-22): sunk wall pieces and crates over an edge. Seeds 1 to 50 of the Undercity (HardlightPropsGroundedTests):
        // about 170 trim bands and 70 AC units a raid had their bottom sunk into a ledge or a lower roof standing in front of their wall (a
        // setback, a podium step, a neighbour's roof), up to fully inside it; and about 6 crates a raid hung a corner over a step or a pit,
        // or stood into a jutting wall. A sunk piece comes up to sit on the ledge (still under its wall top, off the boards) or is not drawn;
        // a crate that does not stand on the floor under its whole footprint (the dumpster it may become included) is not drawn.

        public const float RestTol = 0.3f;   // a piece within this of a surface rests on it
        /// Captures only (the before frame): false skips GroundAll and the street props' footprint check at the next build.
        public static bool GroundPass = true;

        /// The top of the ledge in front of a wall piece at its bottom (solid in front of the wall face at the piece's bottom, up to the first
        /// open voxel; the highest across its width at three points), or float.MinValue when the air in front of its bottom is open. A piece
        /// whose bottom is more than RestTol under this is sunk into a ledge.
        public static float FrontLedge(CityLabGrid g, in Item it)
        {
            var n = Outward(it.Dir); var side = new Vector3(-n.z, 0f, n.x);
            float bottom = it.Pos.y - DrawHalf(it);
            var front = it.Pos - n * (it.Size.z * 0.5f) + n * 0.5f;   // half a metre out from the piece's back (the wall face)
            float best = float.MinValue, w = Mathf.Max(0f, it.Size.x * 0.5f - 0.15f);
            for (int k = -1; k <= 1; k++)
            {
                var p = front + side * (w * k);
                int x = Mathf.FloorToInt(p.x), z = Mathf.FloorToInt(p.z);
                int y = Mathf.FloorToInt(bottom + 0.01f);
                if (g.Get(x, y, z) == 0) continue;
                while (y < g.H && g.Get(x, y, z) != 0) y++;
                best = Mathf.Max(best, y);
            }
            return best;
        }

        /// True when a box of half size (x, z) turned by yaw, its bottom at bottom, stands on the solid under its centre and its four corners
        /// (inset 0.15 m) with no solid within RestTol over its bottom there.
        public static bool StandsOn(CityLabGrid g, Vector3 centre, Vector2 half, float yaw, float bottom)
        {
            var rot = Quaternion.Euler(0f, yaw, 0f);
            bool At(Vector3 p) => g.Get(Mathf.FloorToInt(p.x), Mathf.FloorToInt(bottom - RestTol), Mathf.FloorToInt(p.z)) != 0 && g.Get(Mathf.FloorToInt(p.x), Mathf.FloorToInt(bottom + RestTol), Mathf.FloorToInt(p.z)) == 0;
            if (!At(centre)) return false;
            float hx = Mathf.Max(0f, half.x - 0.15f), hz = Mathf.Max(0f, half.y - 0.15f);
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                    if (!At(centre + rot * new Vector3(sx * hx, 0f, sz * hz))) return false;
            return true;
        }

        /// The footprint a crate draws at: its own box turned a few degrees, or the dumpster it becomes (bigger, set out from the wall).
        public static void CrateFoot(in Item it, out Vector3 centre, out Vector2 half, out float yaw)
        {
            var n = Outward(it.Dir); float face = Quaternion.LookRotation(n, Vector3.up).eulerAngles.y;
            if (DumpsterPick(it, out int tilt))
            {
                centre = it.Pos + n * (DumpsterWidth * 0.4f - it.Size.z * 0.5f); half = new Vector2(DumpsterWidth * 0.5f, DumpsterWidth * 0.85f * 0.5f); yaw = face + tilt * 3f;
                return;
            }
            centre = it.Pos; half = new Vector2(it.Size.x * 0.5f, it.Size.z * 0.5f); yaw = face + (it.Glyph % 9 - 4) * 3f;
        }

        /// Raises the sunk AC units and trim bands of items onto the ledge in front of them, or hides them (the list keeps its order and
        /// count); hides the crates that do not stand under their whole footprint. Returns how many were hidden; raised counts the lifted.
        public static int GroundAll(CityLabGrid g, List<Item> items, IReadOnlyList<Board> boards, out int raised, out int crates)
        {
            int gone = 0; raised = 0; crates = 0;
            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i];
                if (it.Hidden) continue;
                if (it.Kind == Kind.Crate)
                {
                    CrateFoot(it, out var c, out var h, out float yaw);
                    if (StandsOn(g, c, h, yaw, it.Pos.y - it.Size.y * 0.5f)) continue;
                    it.Hidden = true; items[i] = it; gone++; crates++;
                    continue;
                }
                if (it.Kind == Kind.BladeSign)
                {
                    // S1 (float lint, FloatingPropsTests reds on seeds 4 and 92776168): a blade stands proud of its wall but its lowest metre needs wall
                    // behind it; one over a lower roof or a step has none and is not drawn (the same rule the other signs already follow)
                    if (!Supported(g, it)) { it.Hidden = true; items[i] = it; gone++; }
                    continue;
                }
                if (it.Kind == Kind.Shutter || it.Kind == Kind.VerticalSign || it.Kind == Kind.FasciaSign)
                {
                    // flat on the wall where Place put them by rule: one standing into a stair, a ledge or a jutting wall is not drawn
                    float l = FrontLedge(g, it);
                    if (l != float.MinValue && l - (it.Pos.y - DrawHalf(it)) > RestTol) { it.Hidden = true; items[i] = it; gone++; }
                    continue;
                }
                if (!Seats(it.Kind)) continue;
                float ledge = FrontLedge(g, it), half = DrawHalf(it);
                if (ledge == float.MinValue || ledge - (it.Pos.y - half) <= RestTol) continue;
                var up = it; up.Pos.y = ledge + half + 0.02f;
                if (Supported(g, up) && FrontLedge(g, up) - (up.Pos.y - half) <= RestTol && !(boards != null && OnBoard(up, items[i], boards))) { items[i] = up; raised++; continue; }
                it.Hidden = true; items[i] = it; gone++;
            }
            // a tag is painted 0.38 m out, on its shutter's face: one with no drawn shutter under it goes onto the wall itself
            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i];
                if (it.Kind != Kind.Graffiti || it.Hidden || OnShutter(items, it)) continue;
                it.Pos -= Outward(it.Dir) * TagOut;
                float l = FrontLedge(g, it);
                if (l != float.MinValue && l - (it.Pos.y - DrawHalf(it)) > RestTol) { it.Hidden = true; gone++; }   // into a jutting wall or a step
                items[i] = it;
            }
            return gone;
        }

        /// S1 (PropsGroundedTests reds, lane x 140): a tag placed 0.38 m out on its shutter's face stays there while the Undercity pass hides that
        /// shutter (an open mouth); with no shutter drawn it goes onto the wall.
        void SeatTags(District d)
        {
            var g = d.Grid;
            bool Solid(Vector3 p) => g.Get(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y), Mathf.FloorToInt(p.z)) != 0;
            for (int i = 0; i < Items.Count; i++)
            {
                var it = Items[i];
                if (it.Kind != Kind.Graffiti || it.Hidden || UcHides(it)) continue;
                var n = Outward(it.Dir);
                if (Solid(it.Pos - n * 0.2f)) continue;   // already on the wall
                float plane = it.Dir < 2 ? it.Pos.x : it.Pos.z, along = it.Dir < 2 ? it.Pos.z : it.Pos.x; bool covered = false;
                foreach (var sh in Items)
                {
                    if (sh.Kind != Kind.Shutter || sh.Hidden || UcHides(sh) || sh.Dir != it.Dir) continue;
                    float sp = sh.Dir < 2 ? sh.Pos.x : sh.Pos.z, sa = sh.Dir < 2 ? sh.Pos.z : sh.Pos.x;
                    if (Mathf.Abs(sp - plane) <= 0.6f && Mathf.Abs(sa - along) <= sh.Size.x * 0.5f && Mathf.Abs(sh.Pos.y - it.Pos.y) <= sh.Size.y * 0.5f) { covered = true; break; }
                }
                if (covered) continue;
                var moved = it; moved.Pos -= n * TagOut;
                Items[i] = moved;   // never hidden here: the hidden counts the seat tests compare stay GroundAll's
            }
        }

        public const float TagOut = 0.36f;   // a tag on a bare wall sits 0.02 m off it (Place puts it 0.38 m out, on a shutter's face)

        /// True when a drawn shutter on the same wall face covers the tag's centre.
        public static bool OnShutter(IReadOnlyList<Item> items, in Item tag)
        {
            float plane = tag.Dir < 2 ? tag.Pos.x : tag.Pos.z, along = tag.Dir < 2 ? tag.Pos.z : tag.Pos.x;
            foreach (var s in items)
            {
                if (s.Kind != Kind.Shutter || s.Hidden || s.Dir != tag.Dir) continue;
                float sp = s.Dir < 2 ? s.Pos.x : s.Pos.z, sa = s.Dir < 2 ? s.Pos.z : s.Pos.x;
                if (Mathf.Abs(sp - plane) > 0.6f || Mathf.Abs(sa - along) > s.Size.x * 0.5f || Mathf.Abs(s.Pos.y - tag.Pos.y) > s.Size.y * 0.5f) continue;
                return true;
            }
            return false;
        }

        // Build's step: Items and the spill list's copy of them seated alike (both lists keep their order and count; hidden copies throw no
        // light, HlNeonSpill skips them), and the State pictures of the seated plates follow them.
        void SeatItems(District d)
        {
            var before = new List<Item>(Items);
            SeatDropped = SeatAll(d.Grid, Items, Boards, out int lowered); SeatLowered = lowered;
            SeatAll(d.Grid, SpillItems, Boards, out _);
            SeatRaised = CratesDropped = 0;
            if (GroundPass)
            {
                SeatDropped += GroundAll(d.Grid, Items, Boards, out int raised, out int crates); SeatRaised = raised; CratesDropped = crates;
                GroundAll(d.Grid, SpillItems, Boards, out _, out _);
            }
            SeatBoardsMoved = FollowPlates(before, Items, Boards, coveredBoards);
            SeatPoles(d.Grid);
        }

        /// S1 (PropsGroundedTests reds): a pole board whose foot stands over a ledge's edge or in a step puts the foot back on the floor cell
        /// against its wall (the board's Pos, Lx and Lz stay, so the propaganda ids and the sim's pins never move; only the column moves). Returns how many moved.
        public int SeatPoles(CityLabGrid g)
        {
            int moved = 0;
            for (int i = 0; i < Boards.Count; i++)
            {
                var b = Boards[i];
                if (b.Kind != BoardKind.Pole || !b.Standalone) continue;
                bool Ok(Vector3 f) => g.Get(Mathf.FloorToInt(f.x), Mathf.FloorToInt(f.y - RestTol), Mathf.FloorToInt(f.z)) != 0 && g.Get(Mathf.FloorToInt(f.x), Mathf.FloorToInt(f.y + RestTol), Mathf.FloorToInt(f.z)) == 0;
                if (Ok(b.Foot)) continue;
                var n = Outward(b.Dir);
                foreach (float t in new[] { 0.5f, 1f, 1.5f })
                {
                    var f = b.Foot - n * t;
                    if (!Ok(f)) continue;
                    b.Foot = f; Boards[i] = b; moved++;
                    break;
                }
            }
            return moved;
        }
    }
}
