using System;
using System.Collections.Generic;
using System.Text;

namespace Hardlight.Gen.Maps
{
    // The one entry point for authored maps (design/plans/2026-11-23-authored-maps.md). Engine-free: the Runtime hands the JSON text in
    // (Resources.Load<TextAsset>("Maps/" + name)) through Source; EditMode tests set Source to a file reader. Parse is strict: integers only
    // (fractions are millimetre integers named *Mm), unknown keys and unknown formats are refused, so a typo fails at load, never mid-raid.
    public static class AuthoredMap
    {
        /// <summary>Where map text comes from: name ("undercity") to JSON. Set once at boot by the Runtime, or by a test.</summary>
        public static Func<string, string> Source = FileSource;

        public static bool Has(string name) { if (Source == null) return false; try { return Source(name) != null; } catch { return false; } }

        public static MapSpec Load(string name)
        {
            var json = Source != null ? Source(name) : null;
            if (json == null) throw new FormatException("map '" + name + "' not found");
            return Parse(json);
        }

        /// <summary>Reads one map file. Throws FormatException with the field's path on any error.</summary>
        public static MapSpec Parse(string json)
        {
            var root = new O(new Reader(json).Value() as Dictionary<string, object>, "$");
            int format = root.Int("format");
            if (format != MapSpec.Format) throw new FormatException("map format " + format + " is not supported (this build reads " + MapSpec.Format + ")");
            var s = new MapSpec { Map = root.Str("map") };
            s.SourceHash = Fnv(json);
            var b = root.Obj("bounds"); s.L = b.Int("L"); s.D = b.Int("D"); s.H = b.Int("H"); b.Done();
            s.Bands = root.Ints("bands");
            var ins = root.Obj("insert"); s.Insert = Pt(ins);
            foreach (var o in root.Objs("lots"))
            {
                int pct = o.Int("scalePct", 100);
                if (pct != 100 && pct != 150 && pct != 200) throw new FormatException("$.lots: scalePct " + pct + " (100, 150 or 200)");
                s.Lots.Add(new MapLot { Shape = o.Str("shape"), X = o.Int("x"), Z = o.Int("z"), Rot = o.Int("rot", 0), Y = o.Int("y", 0), ScalePct = pct, Tint = o.Int("tint", 0) });
                o.Done();
            }
            foreach (var o in root.Objs("streets"))
            { s.Streets.Add(new MapRect { Kind = o.Str("kind"), X = o.Int("x"), Z = o.Int("z"), W = o.Int("w"), D = o.Int("d") }); o.Done(); }
            foreach (var o in root.Objs("decks"))
            {
                s.Decks.Add(new MapDeck { Kind = o.Str("kind"), Skin = o.Str("skin", null), AlongX = o.Bool("alongX"), A0 = o.Int("a0"), W = o.Int("w"),
                    L0 = o.Int("l0"), L1 = o.Int("l1"), Top = o.Int("top"), Floor = o.Int("floor", 0), Pairs = o.Ints("pairs") });
                o.Done();
            }
            foreach (var o in root.Objs("ramps"))
            {
                s.Ramps.Add(new MapRamp { X = o.Int("x"), Z = o.Int("z"), W = o.Int("w"), L = o.Int("l"), Y0 = o.Int("y0", 0), Y1 = o.Int("y1"), Dir = o.Int("dir"), Ink = o.Str("ink", "Pave") });
                o.Done();
            }
            foreach (var o in root.Objs("landmarks"))
            {
                s.Landmarks.Add(new MapMark { Kind = o.Str("kind"), X = o.Int("x"), Y = o.Int("y", 0), Z = o.Int("z"), W = o.Int("w", 0), D = o.Int("d", 0), H = o.Int("h", 0), R = o.Int("r", 0) });
                o.Done();
            }
            foreach (var o in root.Objs("vaults"))
            {
                var cams = new List<MapPoint>(); foreach (var c in o.Objs("cams")) cams.Add(Pt(c));
                s.Vaults.Add(new MapVault { X = o.Int("x"), Y = o.Int("y", 0), Z = o.Int("z"), Dir = o.Int("dir"), Band = o.Int("band"), Cams = cams.ToArray() });
                o.Done();
            }
            foreach (var o in root.Objs("relays"))
            {
                s.Relays.Add(new MapRelay { X = o.Int("x"), Y = o.Int("y", 0), Z = o.Int("z"), Alert = o.Int("alert", 0), Id = o.Str("id", null) });   // GDD-D197: alert ignored
                o.Done();
            }
            foreach (var o in root.Objs("pockets"))
            {
                s.Pockets.Add(new MapPocket { X = o.Int("x"), Y = o.Int("y", 0), Z = o.Int("z"), R = o.Int("r"), Band = o.Int("band"), Waves = o.Ints("waves", true) ?? new int[0] });
                o.Done();
            }
            foreach (var o in root.Objs("prims"))
            {
                s.Prims.Add(new MapPrim { Kind = o.Str("kind"), Ink = o.Str("ink"), X = o.Int("x"), Y = o.Int("y", 0), Z = o.Int("z"), W = o.Int("w"), H = o.Int("h"), D = o.Int("d"), Dir = o.Int("dir", 0) });
                o.Done();
            }
            // ext: per-map extension lists (Foundry rail, trenches, docks, zones, convoy route and stops, hazards; any map may use it).
            // Generic on purpose: ext.<name> is a list of objects whose values are integers, strings or integer arrays. The map's own
            // loader reads and validates them; this reader only keeps them integer-only and in a fixed order (names sorted ordinal, items in file order).
            if (root.TryObjRaw("ext", out var ext))
            {
                var names = new List<string>(ext.Keys); names.Sort(StringComparer.Ordinal);
                foreach (var name in names)
                {
                    if (name.StartsWith("_")) continue;
                    var list = ext[name] as List<object> ?? throw new FormatException("$.ext." + name + ": an array was expected");
                    var items = new List<MapExt>();
                    for (int i = 0; i < list.Count; i++)
                        items.Add(ExtItem(list[i] as Dictionary<string, object>, "$.ext." + name + "[" + i + "]"));
                    s.Ext.Add(name, items);
                }
            }
            root.Done();
            return s;
        }

        /// <summary>
        /// Builds the raid's level from an authored map: the voxel grid (street floor, kit lots stamped from their shapes under Rot, decks,
        /// ramps, prims), RaidLevel.Decks and Spans (so Sim/District carves chunks as today), the marks (Insert, Extract, Uplink, Vault, Camera,
        /// Relay, Pocket), the band edges and RaidLevel.Placements for the view. The seed picks only among authored options (which relays a tier
        /// uses, which pockets a wave takes); the layout never moves with it.
        /// </summary>
        public static RaidLevel Build(MapSpec spec, IKitShapes shapes, int seed)
        {
            // Undercity pass C, push 1: the slum, the megablock strip, the streets, the bands and the west ramp come from the map; the avenue,
            // the deck, the podium and the uplink area are still RaidGen's code, drawn from the map's fixed stream (MapSeed), as are the vault and
            // relay sites (VaultSites, RelaySites). So the whole district is a function of the file: the run seed moves nothing in it.
            if (spec == null) throw new ArgumentNullException(nameof(spec));
            if (spec.Map == SlumMapLevel.Name) return SlumMapLevel.Build(spec, shapes ?? UcKitShapes.Provider, seed);   // GDD-D256: First Light's walled slum, no RaidGen
            if (spec.Map != "undercity" && spec.Map != "foundry") throw new NotSupportedException("AuthoredMap.Build knows the undercity, foundry and firstlight maps");
            if (spec.Bands == null || spec.Bands.Length != 4) throw new FormatException("map bands: 4 values");
            if (spec.Map == "foundry")
            {
                // Foundry map M2 (design/plans/2026-11-23-foundry-authored-map.md): the lots through FoundryKitShapes (cuts included), the solid kit
                // pieces and prims, then the facts, the mission and the vault and relay spots from the file. The seed only names the level's dressing.
                var fs = shapes as FoundryKitShapes ?? new FoundryKitShapes();
                var flv = FoundryMapLevel.Ground(spec, seed);
                foreach (var lot in spec.Lots) FoundryKitShapes.Stamp(flv.Grid, lot, fs.TryGet(lot.Shape, out var k) || IzKitShapes.Provider.TryGet(lot.Shape, out k) ? k : throw new FormatException("foundry lot '" + lot.Shape + "': unknown piece"));
                FoundryMapLevel.StampSolids(spec, flv.Grid);
                var f = fs.Facts(spec, flv); f.Mission = FoundryMapMissions.Read(spec);
                FoundryMapLevel.Finish(spec, flv, f);
                FoundryMapMissions.SpotMarks(spec, flv);   // GDD-D197: the map's relays through RelaySites.PlaceAuthored
                flv.Marks.AddRange(MapDroids.Read(spec));  // GDD-D278: the field repair droids, last (no older mark index moves)
                return flv;
            }
            var ulv = RaidGen.Generate(MapSeed, 1, null, null, spec, shapes ?? UcKitShapes.Provider);
            ulv.Interiors = MapInteriors.Read(spec);   // TDD-D55: read, never hashed
            var lib = LiberationMark(spec); if (lib.HasValue) ulv.Marks.Add(lib.Value);   // GDD-D208: appended last, so no older mark index moves
            ulv.Marks.AddRange(LibCameraMarks(spec));   // GDD-D214: the zone's State cameras, after the zone (no older mark index moves)
            ulv.Marks.AddRange(TutorialMarks(spec));    // GDD-D213: First Light's training spots (no older mark index moves)
            ulv.Marks.AddRange(MapDroids.Read(spec));   // GDD-D278: the field repair droids, last (no older mark index moves)
            return ulv;
        }

        /// <summary>GDD-D208: the map's Liberation zone, from its `liberation` landmark (x, y, z the centre on its floor, r the radius in metres) and
        /// its `liberation-insert` landmark (x, z: where a Liberation's mechs drop in). Null without the zone; refused when a field is out of range.</summary>
        public static Mark? LiberationMark(MapSpec spec)
        {
            MapMark? zone = null, ins = null;
            foreach (var m in spec.Landmarks)
            {
                if (m.Kind == "liberation") { if (zone.HasValue) throw new FormatException("map: two 'liberation' landmarks"); zone = m; }
                else if (m.Kind == "liberation-insert") { if (ins.HasValue) throw new FormatException("map: two 'liberation-insert' landmarks"); ins = m; }
            }
            if (!zone.HasValue) { if (ins.HasValue) throw new FormatException("map: 'liberation-insert' without a 'liberation' zone"); return null; }
            var z = zone.Value;
            if (z.R <= 0) throw new FormatException("map: the 'liberation' landmark needs r (its radius in metres)");
            if (!ins.HasValue) throw new FormatException("map: the 'liberation' zone needs a 'liberation-insert' landmark");
            return new Mark(MarkKind.Liberation, z.X, z.Y, z.Z, new[] { z.R, ins.Value.X, ins.Value.Z });
        }

        /// <summary>GDD-D214: the Liberation zone's State security cameras, from the map's `lib-camera` landmarks (x, y, z the camera's cell, read as a
        /// vault Camera mark: VaultSites.CameraPoint puts the lens at its centre, 1.5 m over y), in file order. Empty without any; refused without the
        /// zone, or with a camera below the street.</summary>
        public static List<Mark> LibCameraMarks(MapSpec spec)
        {
            var list = new List<Mark>();
            foreach (var m in spec.Landmarks)
            {
                if (m.Kind != "lib-camera") continue;
                if (m.Y < 0) throw new FormatException("map: a 'lib-camera' landmark below the street");
                list.Add(new Mark(MarkKind.LibCamera, m.X, m.Y, m.Z));
            }
            if (list.Count > 0 && !LiberationMark(spec).HasValue) throw new FormatException("map: 'lib-camera' landmarks without a 'liberation' zone");
            return list;
        }

        /// <summary>GDD-D213: the `tut-*` landmark kinds in beat order, each read into a MarkKind.Tutorial mark whose Holds[0] is its index here.</summary>
        public static readonly string[] TutorialKinds = { "tut-move", "tut-drones", "tut-walker", "tut-box" };

        /// <summary>GDD-D213: First Light's training spots from the map's `tut-move`, `tut-drones`, `tut-walker` and `tut-box` landmarks (x, y, z the floor
        /// cell), in role order. Empty without any; refused without the Liberation zone, with a role twice, or with only some of the four.</summary>
        public static List<Mark> TutorialMarks(MapSpec spec)
        {
            var found = new Mark?[TutorialKinds.Length];
            foreach (var m in spec.Landmarks)
            {
                int role = Array.IndexOf(TutorialKinds, m.Kind);
                if (role < 0) continue;
                if (found[role].HasValue) throw new FormatException("map: two '" + m.Kind + "' landmarks");
                if (m.Y < 0) throw new FormatException("map: a '" + m.Kind + "' landmark below the street");
                found[role] = new Mark(MarkKind.Tutorial, m.X, m.Y, m.Z, new[] { role });
            }
            var list = new List<Mark>();
            foreach (var f in found) if (f.HasValue) list.Add(f.Value);
            if (list.Count == 0) return list;
            if (list.Count != found.Length) throw new FormatException("map: the 'tut-*' landmarks need all of " + string.Join(", ", TutorialKinds));
            if (!LiberationMark(spec).HasValue) throw new FormatException("map: 'tut-*' landmarks without a 'liberation' zone");
            return list;
        }

        /// <summary>The fixed stream the not-yet-authored parts (podium, uplink area, vault and relay sites) are drawn from.</summary>
        public const int MapSeed = 4;

        /// <summary>The Editor and test default for Source: Assets/Hardlight/Resources/Maps/&lt;name&gt;.json under the working folder (a player sets Source at boot).</summary>
        public static string FileSource(string name)
        {
            var p = System.IO.Path.Combine("Assets", "Hardlight", "Resources", "Maps", name + ".json");
            return System.IO.File.Exists(p) ? System.IO.File.ReadAllText(p) : null;
        }

        static readonly Dictionary<string, MapSpec> parsed = new Dictionary<string, MapSpec>();
        /// <summary>Load, parsed once per text (a raid builds its district on every restart).</summary>
        public static MapSpec LoadCached(string name)
        {
            var json = Source != null ? Source(name) : null;
            if (json == null) throw new FormatException("map '" + name + "' not found");
            lock (parsed) { if (!parsed.TryGetValue(json, out var s)) { s = Parse(json); parsed[json] = s; } return s; }
        }

        static MapExt ExtItem(Dictionary<string, object> d, string path)
        {
            if (d == null) throw new FormatException(path + ": an object was expected");
            var e = new MapExt();
            foreach (var kv in d)
            {
                if (kv.Key.StartsWith("_")) continue;
                if (kv.Value is long n) { if (n < int.MinValue || n > int.MaxValue) throw new FormatException(path + "." + kv.Key + ": out of int range"); e.Ints[kv.Key] = (int)n; }
                else if (kv.Value is string str) e.Strs[kv.Key] = str;
                else if (kv.Value is List<object> a)
                {
                    var r = new int[a.Count];
                    for (int i = 0; i < a.Count; i++) { if (!(a[i] is long m) || m < int.MinValue || m > int.MaxValue) throw new FormatException(path + "." + kv.Key + "[" + i + "]: an integer was expected"); r[i] = (int)m; }
                    e.Arrays[kv.Key] = r;
                }
                else throw new FormatException(path + "." + kv.Key + ": an integer, string or integer array was expected");
            }
            return e;
        }

        /// <summary>
        /// One hash over every authored map a build ships, for the co-op handshake: the map texts in name order (ordinal), each as its name,
        /// a 0 char, its FNV-1a. Two peers that disagree on any map file disagree here, whichever map the mission uses.
        /// </summary>
        public static ulong HashAll(IEnumerable<string> names)
        {
            var sorted = new List<string>(names); sorted.Sort(StringComparer.Ordinal);
            ulong h = 1469598103934665603UL;
            foreach (var n in sorted)
            {
                var json = Source != null ? Source(n) : null;
                ulong one = json == null ? 0UL : Fnv(json);
                foreach (char c in n) { h ^= c; h *= 1099511628211UL; }
                h ^= 0; h *= 1099511628211UL;
                for (int b = 0; b < 8; b++) { h ^= (one >> (8 * b)) & 0xFF; h *= 1099511628211UL; }
            }
            return h;
        }

        static MapPoint Pt(O o) { var p = new MapPoint { X = o.Int("x"), Y = o.Int("y", 0), Z = o.Int("z") }; o.Done(); return p; }

        public static ulong Fnv(string s)
        {
            ulong h = 1469598103934665603UL;
            foreach (char c in s) { h ^= c; h *= 1099511628211UL; }
            return h;
        }

        // ---- a strict object view: every key must be read once, or Done throws (catches typos in hand-written maps)

        sealed class O
        {
            readonly Dictionary<string, object> d; readonly string path; readonly HashSet<string> used = new HashSet<string>();
            public O(Dictionary<string, object> d, string path) { this.d = d ?? throw new FormatException(path + ": an object was expected"); this.path = path; }
            bool Get(string k, out object v) { used.Add(k); return d.TryGetValue(k, out v) && v != null; }
            FormatException Bad(string k, string what) => new FormatException(path + "." + k + ": " + what);

            public int Int(string k) { if (!Get(k, out var v)) throw Bad(k, "missing"); return ToInt(k, v); }
            public int Int(string k, int def) => Get(k, out var v) ? ToInt(k, v) : def;
            int ToInt(string k, object v) { if (v is long n && n >= int.MinValue && n <= int.MaxValue) return (int)n; throw Bad(k, "an integer was expected"); }
            public bool Bool(string k) { if (!Get(k, out var v)) return false; if (v is bool b) return b; throw Bad(k, "true or false was expected"); }
            public string Str(string k) { if (!Get(k, out var v)) throw Bad(k, "missing"); return v as string ?? throw Bad(k, "a string was expected"); }
            public string Str(string k, string def) => Get(k, out var v) ? (v as string ?? throw Bad(k, "a string was expected")) : def;
            public bool TryObjRaw(string k, out Dictionary<string, object> v)
            {
                if (!Get(k, out var o)) { v = null; return false; }
                v = o as Dictionary<string, object> ?? throw Bad(k, "an object was expected"); return true;
            }
            public O Obj(string k) { if (!Get(k, out var v)) throw Bad(k, "missing"); return new O(v as Dictionary<string, object>, path + "." + k); }
            public int[] Ints(string k, bool optional = false)
            {
                if (!Get(k, out var v)) { if (optional) return null; throw Bad(k, "missing"); }
                var a = v as List<object> ?? throw Bad(k, "an array was expected");
                var r = new int[a.Count]; for (int i = 0; i < a.Count; i++) r[i] = ToInt(k + "[" + i + "]", a[i]);
                return r;
            }
            public List<O> Objs(string k)
            {
                var r = new List<O>();
                if (!Get(k, out var v)) return r;   // an absent list is empty
                var a = v as List<object> ?? throw Bad(k, "an array was expected");
                for (int i = 0; i < a.Count; i++) r.Add(new O(a[i] as Dictionary<string, object>, path + "." + k + "[" + i + "]"));
                return r;
            }
            public void Done() { foreach (var k in d.Keys) if (!used.Contains(k) && !k.StartsWith("_")) throw Bad(k, "unknown key (a key starting with _ is a comment)"); }
        }

        // ---- a minimal JSON reader: objects, arrays, strings, integers, true, false, null. No fractions or exponents (use *Mm integers).

        sealed class Reader
        {
            readonly string s; int i;
            public Reader(string s) { this.s = s ?? throw new FormatException("map text is null"); }
            FormatException Err(string what) => new FormatException("JSON at char " + i + ": " + what);
            void Ws() { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }

            public object Value()
            {
                var v = Any(); Ws();
                if (i != s.Length) throw Err("trailing text");
                return v;
            }

            object Any()
            {
                Ws(); if (i >= s.Length) throw Err("unexpected end");
                char c = s[i];
                if (c == '{') return Object();
                if (c == '[') return Array();
                if (c == '"') return String();
                if (c == '-' || (c >= '0' && c <= '9')) return Number();
                if (Word("true")) return true;
                if (Word("false")) return false;
                if (Word("null")) return null;
                throw Err("unexpected '" + c + "'");
            }

            bool Word(string w) { if (string.CompareOrdinal(s, i, w, 0, w.Length) != 0) return false; i += w.Length; return true; }

            Dictionary<string, object> Object()
            {
                var d = new Dictionary<string, object>(); i++; Ws();
                if (i < s.Length && s[i] == '}') { i++; return d; }
                while (true)
                {
                    Ws(); if (i >= s.Length || s[i] != '"') throw Err("a key was expected");
                    string k = String(); Ws();
                    if (i >= s.Length || s[i] != ':') throw Err("':' was expected"); i++;
                    if (d.ContainsKey(k)) throw Err("duplicate key '" + k + "'");
                    d[k] = Any(); Ws();
                    if (i < s.Length && s[i] == ',') { i++; continue; }
                    if (i < s.Length && s[i] == '}') { i++; return d; }
                    throw Err("',' or '}' was expected");
                }
            }

            List<object> Array()
            {
                var a = new List<object>(); i++; Ws();
                if (i < s.Length && s[i] == ']') { i++; return a; }
                while (true)
                {
                    a.Add(Any()); Ws();
                    if (i < s.Length && s[i] == ',') { i++; continue; }
                    if (i < s.Length && s[i] == ']') { i++; return a; }
                    throw Err("',' or ']' was expected");
                }
            }

            string String()
            {
                var sb = new StringBuilder(); i++;
                while (true)
                {
                    if (i >= s.Length) throw Err("unterminated string");
                    char c = s[i++];
                    if (c == '"') return sb.ToString();
                    if (c != '\\') { sb.Append(c); continue; }
                    if (i >= s.Length) throw Err("bad escape");
                    char e = s[i++];
                    switch (e)
                    {
                        case '"': sb.Append('"'); break;
                        case '\\': sb.Append('\\'); break;
                        case '/': sb.Append('/'); break;
                        case 'n': sb.Append('\n'); break;
                        case 't': sb.Append('\t'); break;
                        case 'r': sb.Append('\r'); break;
                        case 'b': sb.Append('\b'); break;
                        case 'f': sb.Append('\f'); break;
                        case 'u':
                            if (i + 4 > s.Length) throw Err("bad \\u escape");
                            sb.Append((char)Convert.ToInt32(s.Substring(i, 4), 16)); i += 4; break;
                        default: throw Err("bad escape");
                    }
                }
            }

            long Number()
            {
                int start = i; if (s[i] == '-') i++;
                if (i >= s.Length || s[i] < '0' || s[i] > '9') throw Err("a digit was expected");
                while (i < s.Length && s[i] >= '0' && s[i] <= '9') i++;
                if (i < s.Length && (s[i] == '.' || s[i] == 'e' || s[i] == 'E')) throw Err("integers only (a fraction is an integer in millimetres, named *Mm)");
                if (!long.TryParse(s.Substring(start, i - start), System.Globalization.NumberStyles.AllowLeadingSign, System.Globalization.CultureInfo.InvariantCulture, out long n))
                    throw Err("number out of range");
                return n;
            }
        }
    }
}
