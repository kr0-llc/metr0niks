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
            if (Tall(s)) return (s.FaceX - Back(s), EyeY, ShowcaseManifest.Axis - LaneSide * s.Out);   // north rows from the south lane, south rows from the north lane
            return (s.FaceX + s.EyeDX, EyeY, s.FaceZ - s.Out * 48);
        }

        public static (float x, float y, float z) Look(ShowcaseInfo.Stop s)
        {
            if (s.Out == 0) return (s.FaceX, 24, s.FaceZ);
            float mid = s.FaceZ + s.Out * s.Depth * .5f;
            return (s.FaceX, Tall(s) ? s.Height * .5f : Math.Max(6f, Math.Min(60f, s.Height * .35f)), mid);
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
