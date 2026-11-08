using System;

namespace Metr0niks.MetroLab
{
    // Where Showcase Street's eye shot (key 1) stands and looks, as plain numbers (metres) so the tests and the level agree.
    // A low row: 48 m out from its front, 16 m up, looking at the row. A tall row (over 96 m, game-feel GF-2): a wall of windows from
    // across the street, so the camera stands in the near lane down the street, 1.2 x the height back (at most 400 m: the indigo haze
    // thickens past that), and aims at mid-height, so the whole building reads as a silhouette before its label does.
    public static class ShowcaseShots
    {
        public const float TallRow = 96f, BackPerHeight = 1.2f, MaxBack = 400f, EyeY = 16f;
        public const int LaneSide = 12;   // metres off the axis: the median pillars stand on the axis, the lane is clear

        public static bool Tall(ShowcaseInfo.Stop s) => s.Out != 0 && s.Height > TallRow;
        public static float Back(ShowcaseInfo.Stop s) => Math.Min(BackPerHeight * s.Height, MaxBack);

        public static (float x, float y, float z) Eye(ShowcaseInfo.Stop s)
        {
            if (s.Out == 0) return (s.StandX, EyeY, s.StandZ);
            if (Tall(s)) return (s.EyeX, EyeY, s.EyeZ);   // picked at build with a clear line of sight (PickEye)
            return (s.FaceX + s.EyeDX, EyeY, s.FaceZ - s.Out * 48);
        }

        public static (float x, float y, float z) Look(ShowcaseInfo.Stop s)
        {
            if (s.Out == 0) return (s.FaceX, 24, s.FaceZ);
            float mid = s.FaceZ + s.Out * s.Depth * .5f;
            return (s.FaceX, Tall(s) ? s.Height * .5f : Math.Max(6f, Math.Min(60f, s.Height * .35f)), mid);
        }

        // A tall row's eye shot: the first candidate with a clear line of sight to the row's foot, middle and top (review R1). Candidates, nearest the ideal first:
        // 100, 85, 70 and 55 percent of the ideal back-off (1.2 x the height, at most 400 m), from the west and then from the east, in the lane across from the row
        // and then in the other lane. Each must be inside the Stage 1 plot, not in the Junction hall's footprint, not under a deck, not inside a solid, and keep
        // the row's top (24 degrees) and, up to 360 m, its foot (25 degrees) inside the 50 degree lens. If none qualifies, the ideal one stays (the test names the row).
        static readonly int[] BackPercent = { 100, 85, 70, 55 };

        public static void PickEye(MetroPlan p, ShowcaseInfo.Stop s, out int ex, out int ez)
        {
            ex = s.FaceX - (int)Back(s); ez = ShowcaseManifest.Axis - LaneSide * s.Out;
            var look = Look(s);
            float mid = look.z, h = s.Height;
            int[] ys = { 8, (int)(h * .5f), (int)h - 4 };
            foreach (int pct in BackPercent)
                foreach (int dir in new[] { -1, 1 })
                    foreach (int laneSign in new[] { 1, -1 })
                    {
                        int x = s.FaceX + dir * (int)(Back(s) * pct / 100), z = ShowcaseManifest.Axis - LaneSide * s.Out * laneSign;
                        if (x < ShowcaseManifest.Stage1X0 + 8 || x > ShowcaseManifest.Stage1X1 - 8) continue;
                        if (InJunction(x, z) || ShowcaseInfo.Solid(p, x, EyeY, z) || ShowcaseInfo.Covered(p, x, EyeY, z)) continue;
                        double ax = look.x - x, ay = look.y - EyeY, az = look.z - z;
                        if (!ShowcaseInfo.InCone(ax, ay, az, s.FaceX - x, h - EyeY, mid - z, 24)) continue;
                        if (h <= 360 && !ShowcaseInfo.InCone(ax, ay, az, s.FaceX - x, 0 - EyeY, mid - z, 25)) continue;
                        bool clear = true;
                        foreach (int y in ys)
                            if (ShowcaseInfo.Occluded(p, x, EyeY, z, s.FaceX, y, s.FaceZ)) { clear = false; break; }
                        if (clear) { ex = x; ez = z; return; }
                    }
        }

        // Inside the Junction hall's footprint (row 8's slot)?
        public static bool InJunction(float x, float z)
        {
            foreach (var r in ShowcaseManifest.Rows)
                if (r.Row == 8) foreach (var sl in r.Slots) if (x >= sl.X0 && x < sl.X1 && z >= ShowcaseManifest.Axis + sl.Z0 && z < ShowcaseManifest.Axis + sl.Z1) return true;
            return false;
        }

        // The offsets tried for a low row, nearest first: the first one with no pillar in the frame wins (0 when none does).
        static readonly int[] Offsets = { 0, -24, 24, -48, 48, -72, 72 };

        public static int PickDX(MetroPlan p, ShowcaseInfo.Stop s)
        {
            if (s.Out == 0 || Tall(s)) return 0;
            foreach (int dx in Offsets)
            {
                int x = s.FaceX + dx;
                if (x < ShowcaseManifest.Stage1X0 + 8 || x > ShowcaseManifest.Stage1X1 - 8) continue;
                var look = Look(s);
                float ez = s.FaceZ - s.Out * 48, dist = (float)Math.Sqrt((look.x - x) * (look.x - x) + (look.z - ez) * (look.z - ez));
                if (!ShowcaseInfo.PillarInView(p, x, ez, look.x, look.z, 20f, dist - 4f)) return dx;   // only pillars between the eye and the row count, in a 40 degree cone
            }
            return 0;
        }
    }
}
