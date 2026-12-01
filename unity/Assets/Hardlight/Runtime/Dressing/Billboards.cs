using UnityEngine;

namespace Hardlight.Runtime.Dressing
{
    /// Paste-up posters (groups of 1 to 3), the State picture in today's civic banners and podium plates, wall billboards, rooftop
    /// billboards on scaffolds, pole billboards at the kerb, the one plaza screen and the faces of the one megacorp ad tower.
    public enum BoardKind : byte { PasteUp, Field, Wall, Rooftop, Pole, PlazaScreen, AdTower }

    /// One board face. Pos is the centre of its picture on the face plane; the text slot (Slot metres, a glyph block until kr0 accepts
    /// wording) hangs under the picture. Lo and Hi bound the whole board (frame, scaffold, pole) in world metres: the keep-out, the lens
    /// check and the tests read them. View only: nothing here is a rule.
    public struct Board
    {
        public BoardKind Kind; public Faction Fac; public int Cut;
        public Vector3 Pos; public float W, H, Slot;
        public int Dir, Chunk, StreetY, Group;
        public long Bkey; public Band Band; public BuildingKind Bld;
        public bool Torn, Tagged, Lit, Upgraded, PodiumPlate;
        public Color Tag; public int TagGlyph; public uint Hash;
        public float Out;                 // how far the board juts from its wall into the street (0 for a poster, a roof or a pole)
        public Vector3 Foot;              // a pole's foot or a scaffold's base (on the roof)
        public Vector3 Lo, Hi;
        public Vector3 PanelLo, PanelHi;   // a pole's panel alone (its post stands in the street, clear of any roof)
        public bool Standalone => Kind == BoardKind.Rooftop || Kind == BoardKind.Pole;
        public float Bottom => Pos.y - H * 0.5f - Slot;
        public float Top => Pos.y + H * 0.5f;
    }

    // Board placement and its rules (BOARD.md, Propaganda, billboards and street props, items 3 to 5 and 9). Pure: the same district,
    // seed and dressing items always give the same list, placed with HlDressing.Hash under its own salt (never the sim's RNG), so both
    // co-op machines agree and HlDressing.Items (and its seed pins) never move. Placement in Billboards.Place.cs, meshes in Billboards.Mesh.cs.
    public static partial class Billboards
    {
        public const int Salt = 0x0B0A2D;                 // this list's hash salt, apart from the dressing's
        public const int UcMaxPasteGroups = 25, UcMaxPosters = 45;   // K2: the Undercity's caps (the Foundry keeps the two below)
        public const int MaxPasteGroups = 40, MaxPosters = 90, MaxWall = 12, MaxRoof = 8, MaxPole = 6, MaxStandalone = MaxRoof + MaxPole;
        public const float FactionGap = 40f;              // no megacorp face this close to a State face on the same street side or across it
        public const float KeepOut = 6f, CornerGap = 15f;                  // from a sniper perch, an enemy spawn or a landing point
        public const float ShutterGap = 4f;               // a paste-up group from a shutter, a fascia or a corner sign
        public const float ConeHalf = 30f, ConeRange = 150f;   // the drop-in view: 60 degrees forward of the insertion, 150 m
        public const int MaxLitFaces = 10; public const float MaxEmission = 1f;
        public const float PoleBottom = 14f;

        /// Budget fallbacks (plan item 10): paste-up groups drop to 24, then pole boards go. The defaults are the plan's caps.
        public static int PasteCap = MaxPasteGroups;
        public static bool PolesOn = true;

        static readonly int[] DX = { 1, -1, 0, 0 }, DZ = { 0, 0, 1, -1 };
        public static Vector3 Outward(int dir) => new Vector3(DX[dir], 0, DZ[dir]);
        /// The viewer's right on a face that looks along Outward(dir).
        public static Vector3 Tangent(int dir) => Vector3.Cross(Outward(dir), Vector3.up);
        /// The coordinate of a face's plane (x for an east or west face, z for a north or south one).
        public static float Plane(int dir, Vector3 p) => dir < 2 ? p.x : p.z;
        public static float Along(int dir, Vector3 p) => dir < 2 ? p.z : p.x;
        static bool Opposite(int a, int b) => (a ^ 1) == b;

        /// Distance from a point to an axis-aligned box.
        public static float DistToBox(Vector3 p, Vector3 lo, Vector3 hi)
        {
            float dx = Mathf.Max(lo.x - p.x, 0f, p.x - hi.x), dy = Mathf.Max(lo.y - p.y, 0f, p.y - hi.y), dz = Mathf.Max(lo.z - p.z, 0f, p.z - hi.z);
            return Mathf.Sqrt(dx * dx + dy * dy + dz * dz);
        }

        /// The box a keep-out point is measured to: a sniper perch (on a roof) against a pole's or a rooftop board's panel only (a pole's post and a scaffold's legs
        /// are not measured: the perch lattice (chunk centre and eight 3 m offsets, chunks about 6 m wide) puts a perch within 0.5 to 1.6 m of every roof edge, so a board that stands on a roof
        /// can only keep 6 m from perches by hanging its panel 6 m or more above them), everything else against the whole board.
        public static void KeepBox(in Board b, bool perch, out Vector3 lo, out Vector3 hi)
        {
            if (perch && (b.Kind == BoardKind.Pole || b.Kind == BoardKind.Rooftop)) { lo = b.PanelLo; hi = b.PanelHi; } else { lo = b.Lo; hi = b.Hi; }
        }

        /// One printed face for the faction rules: its faction, centre, facing, the floor height of the street it looks over, and whether it
        /// is a State plate on the podium wall.
        public struct Face { public Faction Fac; public Vector3 Pos; public int Dir, StreetY; public bool PodiumPlate; }

        /// The faction rule between two faces of different families (plan item 4 and narrative-consistency NC-9): closer than FactionGap
        /// and on the same side of the same street, or facing each other across it; and a State podium plate never shares the podium face
        /// (the same plane, at any height) with a megacorp face. Same family never conflicts.
        public static bool Conflicts(in Face a, in Face b)
        {
            if (a.Fac == b.Fac) return false;
            float dx = a.Pos.x - b.Pos.x, dz = a.Pos.z - b.Pos.z;
            if (dx * dx + dz * dz >= FactionGap * FactionGap) return false;
            float dp = Mathf.Abs(Plane(a.Dir, a.Pos) - Plane(b.Dir, b.Pos));
            if ((a.PodiumPlate || b.PodiumPlate) && a.Dir == b.Dir && dp <= 2f) return true;
            if (Mathf.Abs(a.StreetY - b.StreetY) > 3) return false;
            if (a.Dir == b.Dir) return dp <= 10f;
            if (Opposite(a.Dir, b.Dir))
                return Vector3.Dot(Outward(a.Dir), b.Pos - a.Pos) > 0f && Vector3.Dot(Outward(b.Dir), a.Pos - b.Pos) > 0f;
            return dx * dx + dz * dz < CornerGap * CornerGap;   // faces at right angles: round a corner of two streets (round 2 review)
        }

        public static Face FaceOf(in Board b) => new Face { Fac = b.Fac, Pos = b.Pos, Dir = b.Dir, StreetY = b.StreetY, PodiumPlate = b.PodiumPlate };

        /// In the drop-in view: within ConeRange of the insertion, within ConeHalf of its forward (east, the way the raid climbs), and
        /// facing back toward the insertion side.
        public static bool InCone(Vector3 insert, Vector3 pos, int dir)
        {
            var d = pos - insert; d.y = 0f;
            float len = d.magnitude;
            if (len > ConeRange || len < 1f) return false;
            if (Vector3.Angle(Vector3.right, d) > ConeHalf) return false;
            return Vector3.Dot(Outward(dir), -d) > 0f;
        }
    }
}
