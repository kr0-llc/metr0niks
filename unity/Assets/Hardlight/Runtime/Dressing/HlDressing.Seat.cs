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

        // Build's step: Items and the spill list's copy of them seated alike (both lists keep their order and count; hidden copies throw no
        // light, HlNeonSpill skips them), and the State pictures of the seated plates follow them.
        void SeatItems(District d)
        {
            var before = new List<Item>(Items);
            SeatDropped = SeatAll(d.Grid, Items, Boards, out int lowered); SeatLowered = lowered;
            SeatAll(d.Grid, SpillItems, Boards, out _);
            SeatBoardsMoved = FollowPlates(before, Items, Boards, coveredBoards);
        }
    }
}
