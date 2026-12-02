using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor.Media;
using UnityEngine;

namespace NetPoc.EditorTools
{
    /// Turns a host's and a guest's recorded frames (from `-record DIR`) into one MP4, host on top and guest below,
    /// lined up by wall clock. Portrait, so it plays full width on a phone.
    /// `unity command eval --code 'NetPoc.EditorTools.NetPocVideo.Stack(hostDir, guestDir, "out.mp4")'` (via reflection).
    public static class NetPocVideo
    {
        public static string Stack(string hostDir, string guestDir, string outPath)
        {
            var host = Frames(hostDir);
            var guest = Frames(guestDir);
            if (host.Count == 0 || guest.Count == 0) return "no frames";
            var start = Math.Max(host[0].ms, guest[0].ms);
            var end = Math.Min(host[host.Count - 1].ms, guest[guest.Count - 1].ms);
            if (end <= start) return "recordings don't overlap";

            var probe = Load(host[0].path);
            int w = probe.width & ~1, h = probe.height & ~1;
            UnityEngine.Object.DestroyImmediate(probe);
            var canvas = new Texture2D(w, h * 2, TextureFormat.RGBA32, false);
            var attrs = new VideoTrackAttributes
            {
                frameRate = new MediaRational(10),
                width = (uint)w,
                height = (uint)(h * 2),
                includeAlpha = false,
                bitRateMode = UnityEditor.VideoBitrateMode.High,
            };
            var count = 0;
            using (var enc = new MediaEncoder(outPath, attrs))
            {
                for (var t = start; t <= end; t += 100)
                {
                    // Texture rows run bottom-up: the guest fills the lower half, the host the upper.
                    Blit(canvas, Nearest(guest, t), 0, w, h);
                    Blit(canvas, Nearest(host, t), h, w, h);
                    canvas.Apply();
                    enc.AddFrame(canvas);
                    count++;
                }
            }
            UnityEngine.Object.DestroyImmediate(canvas);
            return $"{count} frames, {(end - start) / 1000.0:F1} s -> {outPath}";
        }

        static List<(long ms, string path)> Frames(string dir) =>
            Directory.GetFiles(dir, "*.jpg")
                .Select(p => (ms: long.Parse(Path.GetFileNameWithoutExtension(p)), path: p))
                .OrderBy(f => f.ms).ToList();

        static string Nearest(List<(long ms, string path)> frames, long t) =>
            frames.OrderBy(f => Math.Abs(f.ms - t)).First().path;

        static Texture2D Load(string path)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.LoadImage(File.ReadAllBytes(path));
            return tex;
        }

        static void Blit(Texture2D canvas, string path, int y0, int w, int h)
        {
            var src = Load(path);
            var px = src.GetPixels32();
            var sw = src.width;
            var row = new Color32[w];
            for (var y = 0; y < h && y < src.height; y++)
            {
                Array.Copy(px, y * sw, row, 0, Math.Min(w, sw));
                canvas.SetPixels32(0, y0 + y, w, 1, row);
            }
            UnityEngine.Object.DestroyImmediate(src);
        }
    }
}
