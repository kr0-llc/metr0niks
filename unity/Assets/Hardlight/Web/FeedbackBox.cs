using System;

namespace Hardlight.Web
{
    // The one box a player drags on the frozen screenshot (feedback tool, TDD-D44), and the size the PNG is sent at. Engine-free.
    public struct FeedbackBox
    {
        public float X, Y, W, H;   // 0..1 of the image, origin top left
        public bool Valid;

        /// A drag from (x0,y0) to (x1,y1) in image pixels (any corner order) as fractions of the image, clamped to it. A box under 2% of
        /// either side is a click, not a box: Valid false.
        public static FeedbackBox Normalise(float x0, float y0, float x1, float y1, float imgW, float imgH)
        {
            if (imgW <= 0 || imgH <= 0) return default;
            float ax = Clamp01(Math.Min(x0, x1) / imgW), bx = Clamp01(Math.Max(x0, x1) / imgW);
            float ay = Clamp01(Math.Min(y0, y1) / imgH), by = Clamp01(Math.Max(y0, y1) / imgH);
            var b = new FeedbackBox { X = ax, Y = ay, W = bx - ax, H = by - ay };
            b.Valid = b.W >= 0.02f && b.H >= 0.02f;
            return b;
        }
        static float Clamp01(float v) => float.IsNaN(v) ? 0 : v < 0 ? 0 : v > 1 ? 1 : v;

        public void Write(HlJson j)
        {
            if (!Valid) { j.Raw("null"); return; }
            j.Obj().Prop("x", X, 3).Prop("y", Y, 3).Prop("w", W, 3).Prop("h", H, 3).EndObj();
        }
    }

    public static class ShotSize
    {
        public const int MaxWidth = 1280;
        /// The size to send a w x h screenshot at: unchanged up to MaxWidth wide, else scaled to MaxWidth keeping the aspect.
        public static void Fit(int w, int h, out int outW, out int outH)
        {
            if (w <= MaxWidth || w <= 0) { outW = w; outH = h; return; }
            outW = MaxWidth; outH = Math.Max(1, (int)Math.Round(h * (double)MaxWidth / w));
        }
    }
}

namespace Hardlight.Web
{
    // The body POSTed to /api/feedback (field names are the server's: build, shot as base64 PNG, text).
    public static class FeedbackPost
    {
        public struct Context { public bool InRaid; public int Level, RaidSeed, DistrictSeed, Tick; public float MechX, MechZ; }

        public static string Build(string build, string uid, string text, FeedbackBox box, string system, Context c, string shotBase64, string labJson = null)
        {
            var j = new HlJson().Obj();
            j.Prop("build", build ?? "").Prop("uid", uid ?? "").Prop("surface", HlWeb.FeedbackSurface).Prop("text", text ?? "");
            j.Key("box"); box.Write(j);
            j.Prop("system", system ?? "");
            j.Prop("inRaid", c.InRaid);
            if (c.InRaid)
            {
                j.Prop("level", c.Level).Prop("raidSeed", c.RaidSeed).Prop("districtSeed", c.DistrictSeed).Prop("tick", c.Tick);
                j.Key("mech").Obj().Prop("x", c.MechX, 1).Prop("z", c.MechZ, 1).EndObj();
            }
            if (!string.IsNullOrEmpty(labJson)) j.Key("lab").Raw(labJson);   // the Hardlight Lab's own context (surface "lab"), already JSON
            j.Prop("shot", shotBase64 ?? "");
            return j.EndObj().ToString();
        }
    }
}
