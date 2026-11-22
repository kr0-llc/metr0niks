using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hardlight.Runtime.Dressing
{
    // ASSET-102: kr0's district kitbash in the Undercity swap table (UndercityDressing.Kit). The meshes are the uc-kit-<Shape>-<n> GLBs that
    // art/hardlight/kit/kitbash/blender/resign.py exports to Hardlight/Art/Meshes/UndercityKit (re-signed, recoloured to our palette as
    // vertex colour, one material, at most 900 triangles, centred, +z out of the wall); HlMeshRefs holds them by name, so the build carries
    // those meshes only (no pack GLB, prefab or the master city). `look uckit on|off` (LookProfile.UcKit, on by default) is the A/B: off
    // draws today's placeholder boxes. Fill only the shapes nobody set (a test or tool that calls SetKit wins), clear only what this filled.
    public static class UndercityKitbash
    {
        public const string Prefix = "uc-kit-";

        /// The BigMediumSmall sign words no imported name may carry (kr0, 2026-11-22: originals, but the signage changes).
        public static readonly string[] BannedWords = { "UTGL", "JTGL", "IMPLANT", "22 STAR", "MARKET 24", "TEK", "S1B", "XEKDO", "BSTN", "LPSN", "ONNEET", "DWNTN", "MOMETRO", "BURNER", "MARTINI" };

        /// The banned word a name carries (as a whole word, with _ - . and spaces as separators), or null.
        public static string Banned(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            var u = " " + System.Text.RegularExpressions.Regex.Replace(name.ToUpperInvariant(), "[\\s_\\-.]+", " ") + " ";
            foreach (var w in BannedWords)
            {
                int i = u.IndexOf(w, StringComparison.Ordinal);
                while (i >= 0)
                {
                    bool before = i == 0 || !char.IsLetterOrDigit(u[i - 1]), after = i + w.Length >= u.Length || !char.IsLetterOrDigit(u[i + w.Length]);
                    if (before && after) return w;
                    i = u.IndexOf(w, i + 1, StringComparison.Ordinal);
                }
            }
            return null;
        }

        /// uc-kit-WaterTank-2 -> (WaterTank, 2); false for any other name.
        public static bool Parse(string name, out UcShape shape, out int variant)
        {
            shape = default; variant = -1;
            if (name == null || !name.StartsWith(Prefix, StringComparison.Ordinal)) return false;
            var rest = name.Substring(Prefix.Length); int dash = rest.LastIndexOf('-');
            return dash > 0 && Enum.TryParse(rest.Substring(0, dash), out shape) && int.TryParse(rest.Substring(dash + 1), out variant) && variant >= 0;
        }

        /// The table from (name, mesh) pairs: per shape, its meshes in variant order (gaps skipped).
        public static Dictionary<UcShape, Mesh[]> Table(IEnumerable<KeyValuePair<string, Mesh>> entries)
        {
            var by = new Dictionary<UcShape, SortedDictionary<int, Mesh>>();
            foreach (var e in entries)
            {
                if (e.Value == null || !Parse(e.Key, out var s, out var v)) continue;
                if (!by.TryGetValue(s, out var d)) by[s] = d = new SortedDictionary<int, Mesh>();
                d[v] = e.Value;
            }
            var t = new Dictionary<UcShape, Mesh[]>();
            foreach (var kv in by) { var a = new Mesh[kv.Value.Count]; kv.Value.Values.CopyTo(a, 0); t[kv.Key] = a; }
            return t;
        }

        static readonly Dictionary<UcShape, Mesh[]> owned = new Dictionary<UcShape, Mesh[]>();
        static Dictionary<UcShape, Mesh[]> shipped;

        /// The shipped table, read once from HlMeshRefs.
        public static IReadOnlyDictionary<UcShape, Mesh[]> Shipped
        {
            get
            {
                if (shipped != null) return shipped;
                var list = new List<KeyValuePair<string, Mesh>>();
                var refs = HlMeshRefs.Instance;
                if (refs != null && refs.entries != null)
                    foreach (var e in refs.entries) if (e != null && e.mesh != null) list.Add(new KeyValuePair<string, Mesh>(e.name, e.mesh));
                return shipped = Table(list);
            }
        }

        /// Before a build: with on, fills each shape nobody set from the shipped kit; with off, takes back only what this filled.
        public static void Sync(bool on) => Sync(on, Shipped);

        public static void Sync(bool on, IReadOnlyDictionary<UcShape, Mesh[]> from)
        {
            var kit = UndercityDressing.Kit;
            if (on)
            {
                foreach (var kv in from)
                {
                    if (kit.TryGetValue(kv.Key, out var have) && have != null && have.Length > 0) { if (!ReferenceEquals(have, kv.Value)) owned.Remove(kv.Key); continue; }
                    UndercityDressing.SetKit(kv.Key, kv.Value); owned[kv.Key] = kv.Value;
                }
                return;
            }
            foreach (var kv in owned)
                if (kit.TryGetValue(kv.Key, out var have) && ReferenceEquals(have, kv.Value)) UndercityDressing.SetKit(kv.Key, null);
            owned.Clear();
        }

        /// Roof clutter turns a quarter when the kit mesh's long side lies across the piece's (a long shack on a long footprint).
        public static bool QuarterTurn(Bounds kitBounds, Vector3 size)
        {
            var b = kitBounds.size;
            if (Mathf.Abs(b.x - b.z) < 0.05f * Mathf.Max(b.x, b.z) || Mathf.Abs(size.x - size.z) < 0.05f * Mathf.Max(size.x, size.z)) return false;
            return (b.x > b.z) != (size.x > size.z);
        }
    }
}
