using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Hardlight.Gen.Maps
{
    // The Foundry's kit provider for authored maps (design/plans/2026-11-23-foundry-authored-map.md, slice M1). Every "foundry/<kind>/<params>"
    // id the bake writes becomes a KitShape of voxel runs built with the same boxes FoundryGen, FoundryStructure, FoundryGround and
    // ConvoyLevel draw today, and the lots of a map turn back into the FoundryLevel facts the views read (Facts), so KitPlan, GroundPlan,
    // FoundryHeroes and ConvoyLevelDressing keep working on a file-built Foundry. Engine-free, integers only, no trig (TDD-D36).
    //
    // An id is kit/kind/params: params are '-' separated tokens, each a bare word ("tenement", "x") or a lower-case name and a whole
    // number ("w44"); a name may repeat ("lx172-lx214"). Every piece is drawn at rot 0 with its min corner at the lot's (X, Z) and its
    // y 0 at the lot's Y (Y -1 is the floor row: pits paint it, trenches cut it).
    //
    // Runs (MapSpec.KitShape): Runs[lz * W + lx] holds (y0, y1, ink) triples, y1 exclusive (FillBox's half-open rows), y in metres above the
    // lot's ground. Ink 0 is a cut: the stamp clears those cells (a trench's floor metre). A cell no box touched is not in any run, so a
    // stamp leaves whatever stood there (a hall's sawtooth gaps keep the air or the roof pieces drawn into them).
    public sealed class FoundryKitShapes : IKitShapes
    {
        public const string Kit = "foundry";
        readonly DistrictProfile p;
        readonly SortedDictionary<string, KitShape> cache = new SortedDictionary<string, KitShape>(StringComparer.Ordinal);

        public FoundryKitShapes(DistrictProfile profile = null) { p = profile ?? DistrictProfile.Foundry; }

        public DistrictProfile Profile => p;

        // Ink names for "block" and "container" ids, in Ink's index order (index = the ink byte).
        public static readonly string[] InkNames =
        {
            "air", "street", "pave", "cream", "stone", "indigo", "slate", "rust", "ochre", "awnred", "awnteal", "glass", "pillar", "deck",
            "rail", "garden", "tree", "neonpink", "neoncyan", "winwarm", "wincyan", "padpaint", "holo", "vault", "lane", "podium", "tram", "magenta",
        };

        public static byte InkOf(string name)
        {
            int i = Array.IndexOf(InkNames, name);
            if (i < 0) throw new FormatException("foundry id: unknown ink '" + name + "'");
            return (byte)i;
        }

        // ---- ids (the bake writes these; a hand edit may write them too)

        public static string Hall(int w, int d, int h) => Id("hall", null, "w", w, "d", d, "h", h);
        public static string Shed(int w, int d, int h) => Id("shed", null, "w", w, "d", d, "h", h);
        public static string HousingId(Housing b) =>
            Id("housing", b.Kind == HousingKind.Tenement ? "tenement" : "workshop", "w", b.Rect.W, "d", b.Rect.D, "h", b.Height, "f", b.Floors, "m", (int)b.Mass, "s", b.H);
        public static string FillerId(Filler f) =>
            Id("filler", f.Kind == FillerKind.Fence ? "fence" : f.Kind == FillerKind.YardWall ? "wall" : "gate", "w", f.Rect.W, "d", f.Rect.D, "h", f.Height);
        public static string RoofId(RoofPiece r) => Id("roof", RoofWords[(int)r.Kind], "w", r.Rect.W, "d", r.Rect.D, "h", r.Height);
        public static string BridgeId(ConveyorBridge b) => Id("bridge", null, "w", b.Rect.W, "d", b.Rect.D, "t", b.Top - b.Bottom, "j", b.Joint, "hs", b.HeldSouth ? 1 : 0);
        public static string BridgeLipId(ConveyorBridge b) => Id("bridgelip", null, "w", b.Lip.W, "d", b.Lip.D, "t", b.Top - b.Bottom);
        public static string DockId(GroundDock d) => Id("dock", null, "w", d.Rect.W, "d", d.Rect.D, "h", d.H, "b", d.Hall, "f", d.Face, "y", d.Bay);
        public static string TrenchId(GroundTrenchRun t)
        {
            var sb = new StringBuilder("foundry/trench/").Append(t.AlongX ? "x" : "z").Append("-l").Append(Inv(t.A1 - t.A0));
            foreach (var o in t.Open) sb.Append("-c").Append(Inv(o[0] - t.A0)).Append("-e").Append(Inv(o[1] - t.A0));
            return sb.Append("-b").Append(Inv(t.Hall)).Append("-f").Append(Inv(t.Face)).ToString();
        }
        // A Convoy level box (ConvoyLevel.ConvoyBoxes: x, y, z, w, h, d, part): the bay (1) or the dock's walls and crane deck (2). Cover (4) is CoverId.
        public static string ConvoyBoxId(int[] box, byte ink)
        {
            if (box[6] != ConvoyLevel.Bay && box[6] != ConvoyLevel.DockParts) throw new ArgumentException("a cover box takes CoverId");
            return Id(box[6] == ConvoyLevel.Bay ? "convoybay" : "dockwall", InkNames[ink], "w", box[3], "d", box[5], "h", box[4]);
        }
        public static string CoverId(ConvoyCover c, int h, byte ink)
        {
            if (c.Plaza) return Id("cover", InkNames[ink] + "-plaza", "w", c.Area.W, "d", c.Area.D, "h", h);
            return Id("cover", InkNames[ink] + (c.Side > 0 ? "-left" : "-right") + (c.AfterSkip ? "-skip" : ""), "w", c.Area.W, "d", c.Area.D, "h", h, "m", c.RouteM);
        }
        public static string Gallery(DistrictProfile p)
        {
            var sb = new StringBuilder(Id("gallery", null, "w", p.Gallery.W, "d", p.Gallery.D, "t", p.GalleryThick, "y", p.DeckY, "ls", p.LegSize, "lz", p.GalleryLegZ - p.Gallery.Z0));
            foreach (int lx in p.GalleryLegX) sb.Append("-lx").Append(Inv(lx - p.Gallery.X0));
            return sb.ToString();
        }
        public static string Vat(int size, int h) => Id("vat", null, "s", size, "h", h);
        public static string Stack(int w, int d, int h, int band) => Id("stack", null, "w", w, "d", d, "h", h, "b", band);
        public static string Tower(int r, int h, int waistPct, int waistIn) => Id("tower", null, "r", r, "h", h, "wp", waistPct, "wi", waistIn);
        public static string Pipe(int w, int d, int h) => Id("pipe", null, "w", w, "d", d, "h", h);
        public static string Perch(bool branch, int deck, int y, int deckT, int leg) => Id("perch", branch ? "branch" : "yard", "s", deck, "y", y, "t", deckT, "l", leg);
        public static string Pit(int size) => Id("pit", null, "s", size);
        public static string Container(byte ink, int w, int d, int h) => Id("container", InkNames[ink], "w", w, "d", d, "h", h);
        public static string Block(byte ink, int w, int d, int h) => Id("block", InkNames[ink], "w", w, "d", d, "h", h);

        static readonly string[] RoofWords = { "flue", "tank", "shack", "plant" };
        static string Inv(int n) => n.ToString(CultureInfo.InvariantCulture);

        static string Id(string kind, string words, params object[] kv)
        {
            var sb = new StringBuilder(Kit).Append('/').Append(kind).Append('/');
            bool first = true;
            if (!string.IsNullOrEmpty(words)) { sb.Append(words); first = false; }
            for (int i = 0; i < kv.Length; i += 2)
            {
                if (!first) sb.Append('-');
                sb.Append((string)kv[i]).Append(Inv((int)kv[i + 1])); first = false;
            }
            return sb.ToString();
        }

        // ---- parsing an id

        /// <summary>A parsed foundry id: its kind, its bare words in order, and its numbered tokens in order (a name may repeat).</summary>
        public sealed class Parsed
        {
            public string Kind;
            public readonly List<string> Words = new List<string>();
            public readonly List<KeyValuePair<string, int>> Nums = new List<KeyValuePair<string, int>>();
            public string Key;
            public bool Has(string word) => Words.Contains(word);
            public int Num(string name)
            {
                foreach (var kv in Nums) if (kv.Key == name) return kv.Value;
                throw new FormatException("foundry id '" + Key + "': " + name + " missing");
            }
            public int Num(string name, int def) { foreach (var kv in Nums) if (kv.Key == name) return kv.Value; return def; }
            public List<int> All(string name) { var o = new List<int>(); foreach (var kv in Nums) if (kv.Key == name) o.Add(kv.Value); return o; }
        }

        public static Parsed Parse(string key)
        {
            if (key == null || !key.StartsWith(Kit + "/", StringComparison.Ordinal)) return null;
            int slash = key.IndexOf('/', Kit.Length + 1);
            if (slash < 0) throw new FormatException("foundry id '" + key + "': kit/kind/params expected");
            var r = new Parsed { Key = key, Kind = key.Substring(Kit.Length + 1, slash - Kit.Length - 1) };
            string rest = key.Substring(slash + 1);
            if (rest.Length == 0) return r;
            foreach (var tok in rest.Split('-'))
            {
                int i = 0;
                while (i < tok.Length && tok[i] >= 'a' && tok[i] <= 'z') i++;
                if (i == 0) throw new FormatException("foundry id '" + key + "': token '" + tok + "' has no name");
                if (i == tok.Length) { r.Words.Add(tok); continue; }
                for (int k = i; k < tok.Length; k++) if (tok[k] < '0' || tok[k] > '9') throw new FormatException("foundry id '" + key + "': token '" + tok + "' is not name + whole number");
                if (!int.TryParse(tok.Substring(i), NumberStyles.None, CultureInfo.InvariantCulture, out int n)) throw new FormatException("foundry id '" + key + "': '" + tok + "' out of range");
                r.Nums.Add(new KeyValuePair<string, int>(tok.Substring(0, i), n));
            }
            return r;
        }

        // ---- shapes

        public bool TryGet(string key, out KitShape shape)
        {
            shape = null;
            var k = Parse(key);
            if (k == null) return false;
            if (cache.TryGetValue(key, out shape)) return true;
            var r = Draw(k);
            if (r == null) return false;
            shape = r.ToShape(key);
            cache.Add(key, shape);
            return true;
        }

        // A box raster for one piece: cells -1 until a box writes them (0 is a written cut).
        sealed class Raster
        {
            public readonly int W, D, H; readonly short[] c; readonly string key;
            public Raster(string key, int w, int d, int h)
            {
                if (w <= 0 || d <= 0 || h <= 0 || h > 255) throw new FormatException("foundry id '" + key + "': size " + w + " x " + d + " x " + h + " out of range");
                this.key = key; W = w; D = d; H = h; c = new short[w * d * h];
                for (int i = 0; i < c.Length; i++) c[i] = -1;
            }
            public void Box(int x, int y, int z, int w, int h, int d, byte ink)
            {
                if (w <= 0 || h <= 0 || d <= 0) return;
                if (x < 0 || y < 0 || z < 0 || x + w > W || y + h > H || z + d > D)
                    throw new FormatException("foundry id '" + key + "': a box (" + x + "," + y + "," + z + " " + w + "x" + h + "x" + d + ") leaves the " + W + " x " + H + " x " + D + " piece");
                for (int yy = y; yy < y + h; yy++) for (int zz = z; zz < z + d; zz++) for (int xx = x; xx < x + w; xx++) c[(yy * D + zz) * W + xx] = ink;
            }
            public void Set(int x, int y, int z, byte ink) => Box(x, y, z, 1, 1, 1, ink);
            public KitShape ToShape(string k)
            {
                var s = new KitShape { Key = k, W = W, D = D, H = H, Front = 0, Runs = new byte[W * D][] };
                var run = new List<byte>();
                for (int z = 0; z < D; z++)
                    for (int x = 0; x < W; x++)
                    {
                        run.Clear(); int y0 = -1; short cur = -1;
                        for (int y = 0; y <= H; y++)
                        {
                            short v = y < H ? c[(y * D + z) * W + x] : (short)-1;
                            if (v == cur) continue;
                            if (cur >= 0) { run.Add((byte)y0); run.Add((byte)y); run.Add((byte)cur); }
                            cur = v; y0 = y;
                        }
                        s.Runs[z * W + x] = run.ToArray();
                    }
                s.Hash = RunsHash(s);
                return s;
            }
        }

        /// <summary>The shape's hash: KitStamp.Hash, the shared one (FNV-1a 64 over each column's triple count and bytes).</summary>
        public static ulong RunsHash(KitShape s) => KitStamp.Hash(s);

        Raster Draw(Parsed k)
        {
            string key = k.Key;
            switch (k.Kind)
            {
                case "hall":
                {
                    // FoundryGen.Hall: iron grey, the rust band, furnace windows on the long faces, the sawtooth across the long side
                    int w = k.Num("w"), d = k.Num("d"), h = k.Num("h");
                    var r = new Raster(key, w, d, h + p.ToothH);
                    r.Box(0, 0, 0, w, h, d, Ink.Slate);
                    r.Box(0, p.HallBandY, 0, w, 1, d, Ink.Rust);
                    for (int z = 2; z + 2 <= d - 2; z += 4) { r.Box(0, 6, z, 1, 2, 2, Ink.WinWarm); r.Box(w - 1, 6, z, 1, 2, 2, Ink.WinWarm); }
                    for (int z = 0; z + p.ToothPitch <= d; z += p.ToothPitch) r.Box(0, h, z, w, p.ToothH, p.ToothD, Ink.Rust);
                    return r;
                }
                case "shed":
                {
                    int w = k.Num("w"), d = k.Num("d"), h = k.Num("h");
                    var r = new Raster(key, w, d, Math.Max(h, p.HallBandY + 1));
                    r.Box(0, 0, 0, w, h, d, Ink.Slate);
                    r.Box(0, p.HallBandY, 0, w, 1, d, Ink.Rust);
                    return r;
                }
                case "housing":
                {
                    // FoundryStructure.Paint: the mass, the base's top course, the top band's cap course
                    bool ten = k.Has("tenement");
                    if (!ten && !k.Has("workshop")) throw new FormatException("foundry id '" + key + "': tenement or workshop expected");
                    int w = k.Num("w"), d = k.Num("d"), h = k.Num("h"), bas = ten ? p.TenBase : p.ShopBase; byte mass = (byte)k.Num("m");
                    var r = new Raster(key, w, d, h);
                    r.Box(0, 0, 0, w, h, d, mass);
                    r.Box(0, bas - 1, 0, w, 1, d, Ink.Slate);
                    r.Box(0, h - 1, 0, w, 1, d, ten ? Ink.Slate : Ink.Rust);
                    return r;
                }
                case "filler":
                {
                    byte ink = k.Has("fence") ? Ink.Slate : k.Has("gate") ? Ink.Ochre : k.Has("wall") ? Ink.Rust : throw new FormatException("foundry id '" + key + "': fence, wall or gate expected");
                    return Solid(key, k.Num("w"), k.Num("d"), k.Num("h"), ink);
                }
                case "roof":
                {
                    int kind = -1; for (int i = 0; i < RoofWords.Length; i++) if (k.Has(RoofWords[i])) kind = i;
                    if (kind < 0) throw new FormatException("foundry id '" + key + "': flue, tank, shack or plant expected");
                    byte ink = kind == (int)RoofPieceKind.FlueStack ? Ink.Rust : kind == (int)RoofPieceKind.Tank ? Ink.Slate : kind == (int)RoofPieceKind.Shack ? Ink.AwnTeal : Ink.Stone;
                    return Solid(key, k.Num("w"), k.Num("d"), k.Num("h"), ink);
                }
                case "bridge":
                case "bridgelip":
                {
                    // FoundryStructure.PlaceBridge: the truss (BridgeT - 1 m of rust) and the walkable belt deck on top; the lip is the same section
                    int w = k.Num("w"), d = k.Num("d"), t = k.Num("t", p.BridgeT);
                    var r = new Raster(key, w, d, t);
                    r.Box(0, 0, 0, w, t - 1, d, Ink.Rust);
                    r.Box(0, t - 1, 0, w, 1, d, Ink.Ochre);
                    return r;
                }
                case "trench":
                {
                    // FoundryGround.Run: two cut cells across the line, open spans along it (lot Y -1: the floor row)
                    bool ax = k.Has("x"); if (!ax && !k.Has("z")) throw new FormatException("foundry id '" + key + "': x or z expected");
                    int len = k.Num("l"); var c0 = k.All("c"); var e0 = k.All("e");
                    if (c0.Count != e0.Count) throw new FormatException("foundry id '" + key + "': every c needs its e");
                    var r = ax ? new Raster(key, len, 2, 1) : new Raster(key, 2, len, 1);
                    for (int i = 0; i < c0.Count; i++)
                        for (int a = c0[i]; a < e0[i]; a++)
                            for (int b = 0; b < 2; b++) { if (ax) r.Set(a, 0, b, 0); else r.Set(b, 0, a, 0); }
                    return r;
                }
                case "dock":
                    return Solid(key, k.Num("w"), k.Num("d"), k.Num("h"), Ink.Stone);   // FoundryGround.PlaceDocks: a stone step
                case "convoybay":
                case "dockwall":
                case "cover":
                {
                    byte ink = 0; foreach (var wd in k.Words) { int i = Array.IndexOf(InkNames, wd); if (i > 0) { ink = (byte)i; break; } }
                    if (ink == 0) throw new FormatException("foundry id '" + key + "': an ink word expected");
                    return Solid(key, k.Num("w"), k.Num("d"), k.Num("h"), ink);
                }
                case "gallery":
                {
                    // FoundryGen site 1: the deck on its legs (the vats are their own lots on the deck)
                    int w = k.Num("w"), d = k.Num("d"), t = k.Num("t"), y = k.Num("y"), ls = k.Num("ls"), lz = k.Num("lz");
                    var r = new Raster(key, w, d, y);
                    r.Box(0, y - t, 0, w, t, d, Ink.Deck);
                    foreach (int lx in k.All("lx")) r.Box(lx, 0, lz, ls, y - t, ls, Ink.Rust);
                    return r;
                }
                case "vat":
                {
                    int s = k.Num("s"), h = k.Num("h");
                    var r = new Raster(key, s, s, h);
                    r.Box(0, 0, 0, s, h, s, Ink.Ochre);
                    r.Box(1, h - 1, 1, s - 2, 1, s - 2, Ink.WinWarm);   // slag glow, inside the rim
                    return r;
                }
                case "stack":
                {
                    int w = k.Num("w"), d = k.Num("d"), h = k.Num("h"), b = k.Num("b");
                    var r = new Raster(key, w, d, h);
                    r.Box(0, 0, 0, w, h, d, Ink.Rust);
                    if (b > 0) for (int y = b; y < h; y += b) r.Box(0, y, 0, w, 1, d, Ink.Ochre);
                    return r;
                }
                case "tower":
                {
                    // FoundryGen.Cylinder twice: the skirt to the waist, then the drawn-in shaft
                    int rad = k.Num("r"), h = k.Num("h"), waist = h * k.Num("wp") / 100, inr = rad - k.Num("wi");
                    int n = 2 * rad + 1; var r = new Raster(key, n, n, h);
                    void Cyl(int rr, int y, int hh)
                    {
                        for (int z = -rr; z <= rr; z++)
                            for (int x = -rr; x <= rr; x++)
                                if (FoundryGen.Dd(x, z, 0, 0) <= 4L * rr * rr) r.Box(rad + x, y, rad + z, 1, hh, 1, Ink.Stone);
                    }
                    Cyl(rad, 0, waist); Cyl(inr, waist, h - waist);
                    return r;
                }
                case "pipe":
                    return Solid(key, k.Num("w"), k.Num("d"), k.Num("h"), Ink.Slate);
                case "perch":
                {
                    // FoundryGen's perch gantries (yard and branch): a deck on four legs
                    int s = k.Num("s"), y = k.Num("y"), dt = k.Num("t"), lg = k.Num("l");
                    var r = new Raster(key, s, s, y);
                    r.Box(0, y - dt, 0, s, dt, s, Ink.Deck);
                    foreach (int cx in new[] { 0, s - lg }) foreach (int cz in new[] { 0, s - lg }) r.Box(cx, 0, cz, lg, y - dt, lg, Ink.Rust);
                    return r;
                }
                case "pit":
                {
                    // FoundryGen.PlacePits: floor glow with a rust rim (lot Y -1: the floor row)
                    int s = k.Num("s"); var r = new Raster(key, s, s, 1);
                    r.Box(0, 0, 0, s, 1, s, Ink.WinWarm);
                    r.Box(0, 0, 0, s, 1, 1, Ink.Rust); r.Box(0, 0, s - 1, s, 1, 1, Ink.Rust);
                    r.Box(0, 0, 0, 1, 1, s, Ink.Rust); r.Box(s - 1, 0, 0, 1, 1, s, Ink.Rust);
                    return r;
                }
                case "container":
                {
                    // FoundryGen's scrap yard stacks: a box and container seams on the south face every 3 m
                    int w = k.Num("w"), d = k.Num("d"), h = k.Num("h"); byte ink = InkOf(k.Words.Count > 0 ? k.Words[0] : "");
                    var r = new Raster(key, w, d, h);
                    r.Box(0, 0, 0, w, h, d, ink);
                    for (int y = 3; y < h; y += 3) r.Box(0, y, 0, w, 1, 1, Ink.Slate);
                    return r;
                }
                case "block":
                {
                    byte ink = InkOf(k.Words.Count > 0 ? k.Words[0] : "");
                    return Solid(key, k.Num("w"), k.Num("d"), k.Num("h"), ink);
                }
                default: return null;
            }
        }

        static Raster Solid(string key, int w, int d, int h, byte ink) { var r = new Raster(key, w, d, h); r.Box(0, 0, 0, w, h, d, ink); return r; }

        // ---- placing a shape

        /// <summary>The placed footprint of a W x D shape under rot (0 to 3): W x D, or D x W for an odd rot.</summary>
        public static void Footprint(KitShape s, int rot, out int w, out int d) { if ((rot & 1) == 0) { w = s.W; d = s.D; } else { w = s.D; d = s.W; } }

        /// <summary>
        /// Where a shape's column (lx, lz) lands under rot, as an offset from the placed footprint's min corner. Rot r is Unity yaw 90 r about
        /// the footprint centre (yaw 90: local +x to world -z, local +z to world +x): the inverse of UcKitShape.LocalOf, which KitStamp uses.
        /// </summary>
        public static void Turn(int rot, int w, int d, int lx, int lz, out int ox, out int oz)
        {
            switch (rot & 3)
            {
                case 0: ox = lx; oz = lz; break;
                case 1: ox = lz; oz = w - 1 - lx; break;
                case 2: ox = w - 1 - lx; oz = d - 1 - lz; break;
                default: ox = d - 1 - lz; oz = lx; break;
            }
        }

        /// <summary>
        /// Stamps one lot: the solid runs through KitStamp.Stamp (the shared stamp AuthoredMap.Build uses), then the ink 0 runs as cuts, which
        /// KitStamp skips (a trench's floor metre). A cut shape is never scaled.
        /// </summary>
        public static void Stamp(VoxelGrid g, MapLot lot, KitShape s)
        {
            int v = (int)g.VoxPerM, pct = lot.ScalePct <= 0 ? 100 : lot.ScalePct;
            KitStamp.Stamp(g, v, s, lot.X, lot.Y, lot.Z, lot.Rot, pct);
            StampCuts(g, lot, s);
        }

        /// <summary>The ink 0 runs of a lot as cleared cells (rows 1 + (lot.Y + y0) v to 1 + (lot.Y + y1) v). Returns the cells cleared.</summary>
        public static int StampCuts(VoxelGrid g, MapLot lot, KitShape s)
        {
            int v = (int)g.VoxPerM, n = 0;
            for (int lz = 0; lz < s.D; lz++)
                for (int lx = 0; lx < s.W; lx++)
                {
                    var col = s.Runs[lz * s.W + lx];
                    if (col == null) continue;
                    for (int i = 0; i + 2 < col.Length; i += 3)
                    {
                        if (col[i + 2] != 0) continue;
                        if (lot.ScalePct != 0 && lot.ScalePct != 100) throw new FormatException("lot '" + lot.Shape + "': a shape with cuts is never scaled");
                        Turn(lot.Rot, s.W, s.D, lx, lz, out int ox, out int oz);
                        int x = lot.X + ox, z = lot.Z + oz;
                        g.FillBox(x * v, 1 + (lot.Y + col[i]) * v, z * v, (x + 1) * v, 1 + (lot.Y + col[i + 1]) * v, (z + 1) * v, 0);
                        n += col[i + 1] - col[i];
                    }
                }
            return n;
        }

        // ---- the facts the views read, back from the lots

        /// <summary>
        /// The FoundryLevel facts of an authored Foundry, from its lots (in file order: a list keeps the order the lots have) and its ext
        /// blocks: halls, the shed, housing, fillers, roof cover, the bridge, trenches, docks, the Convoy boxes and cover, perches, pits, the
        /// chimney's fall; ext "marks" (the layout marks), ext "layout" (State rects, tunnel, terminal) and ext "convoy" (dock gates, crane
        /// deck). Level and Mission are the caller's.
        /// </summary>
        public FoundryLevel Facts(MapSpec spec, RaidLevel level = null)
        {
            var f = new FoundryLevel { Level = level, Profile = p };
            var roofs = new List<(MapLot lot, Parsed k)>(); MapLot? bridge = null, lip = null; Parsed bk = null;
            foreach (var lot in spec.Lots)
            {
                var k = Parse(lot.Shape);
                if (k == null) continue;
                if (!TryGet(lot.Shape, out var s)) throw new FormatException("lot '" + lot.Shape + "': unknown foundry piece");
                if (lot.ScalePct != 0 && lot.ScalePct != 100) throw new FormatException("lot '" + lot.Shape + "': foundry pieces carry their size in the id (scalePct 100)");
                Footprint(s, lot.Rot, out int w, out int d);
                var rect = new Rect2(lot.X, lot.Z, lot.X + w, lot.Z + d);
                switch (k.Kind)
                {
                    case "hall": f.Halls.Add(rect); break;
                    case "shed": f.Shed = rect; break;
                    case "housing":
                        f.Housing.Add(new Housing { Rect = rect, Kind = k.Has("tenement") ? HousingKind.Tenement : HousingKind.Workshop, H = k.Num("s"), Floors = k.Num("f"), Height = k.Num("h"), Mass = (byte)k.Num("m") });
                        break;
                    case "filler":
                        f.Fillers.Add(new Filler { Kind = k.Has("fence") ? FillerKind.Fence : k.Has("gate") ? FillerKind.YardGate : FillerKind.YardWall, Rect = rect, Height = k.Num("h") });
                        break;
                    case "roof": roofs.Add((lot, k)); break;
                    case "bridge": bridge = lot; bk = k; break;
                    case "bridgelip": lip = lot; break;
                    case "trench":
                    {
                        bool ax = k.Has("x"); int a0 = ax ? lot.X : lot.Z, line = (ax ? lot.Z : lot.X) + 1;
                        var open = new List<int[]>(); var c0 = k.All("c"); var e0 = k.All("e");
                        for (int i = 0; i < c0.Count; i++) open.Add(new[] { a0 + c0[i], a0 + e0[i] });
                        f.Trenches.Add(new GroundTrenchRun { AlongX = ax, Line = line, A0 = a0, A1 = a0 + k.Num("l"), Hall = k.Num("b"), Face = k.Num("f"), Open = open });
                        break;
                    }
                    case "dock":
                    {
                        int face = k.Num("f"), ap = p.DockApron;
                        var apron = face == FoundryGround.North ? new Rect2(rect.X0, rect.Z1, rect.X1, rect.Z1 + ap)
                            : face == FoundryGround.East ? new Rect2(rect.X1, rect.Z0, rect.X1 + ap, rect.Z1)
                            : face == FoundryGround.South ? new Rect2(rect.X0, rect.Z0 - ap, rect.X1, rect.Z0)
                            : new Rect2(rect.X0 - ap, rect.Z0, rect.X0, rect.Z1);
                        f.Docks.Add(new GroundDock { Rect = rect, Apron = apron, Hall = k.Num("b"), Face = face, Bay = k.Num("y"), H = k.Num("h") });
                        break;
                    }
                    case "convoybay":
                    case "dockwall":
                    case "cover":
                    {
                        int part = k.Kind == "convoybay" ? ConvoyLevel.Bay : k.Kind == "dockwall" ? ConvoyLevel.DockParts : ConvoyLevel.CoverParts;
                        f.ConvoyBoxes.Add(new[] { lot.X, lot.Y, lot.Z, w, k.Num("h"), d, part });
                        if (part == ConvoyLevel.CoverParts)
                        {
                            bool plaza = k.Has("plaza");
                            f.Cover.Add(new ConvoyCover { Area = rect, Plaza = plaza, RouteM = plaza ? -1 : k.Num("m"), Side = plaza ? 0 : k.Has("left") ? 1 : -1, AfterSkip = k.Has("skip") });
                        }
                        break;
                    }
                    case "stack": f.ChimneyFall = new Rect2(rect.X0, rect.Z0, rect.CX + k.Num("h"), rect.Z1); break;
                    case "perch":
                    {
                        int hd = k.Num("s") / 2; var at = new[] { lot.X + hd, k.Num("y"), lot.Z + hd };
                        (k.Has("branch") ? f.BranchPerches : f.Perches).Add(at);
                        break;
                    }
                    case "pit": { int hs = k.Num("s") / 2; f.Pits.Add(new[] { lot.X + hs, lot.Z + hs }); break; }
                }
            }
            // roof pieces name the roof they stand on: the first hall, else the first housing block, holding the piece's footprint
            foreach (var (lot, k) in roofs)
            {
                int w = k.Num("w"), d = k.Num("d"); var r = new Rect2(lot.X, lot.Z, lot.X + w, lot.Z + d);
                int hall = -1, house = -1;
                for (int i = 0; i < f.Halls.Count && hall < 0; i++) if (Holds(f.Halls[i], r)) hall = i;
                for (int i = 0; i < f.Housing.Count && hall < 0 && house < 0; i++) if (Holds(f.Housing[i].Rect, r)) house = i;
                int kind = 0; for (int i = 0; i < RoofWords.Length; i++) if (k.Has(RoofWords[i])) kind = i;
                f.RoofCover.Add(new RoofPiece { Kind = (RoofPieceKind)kind, Rect = r, Y = lot.Y, Height = k.Num("h"), Hall = hall, House = house });
            }
            if (bridge != null)
            {
                var b = bridge.Value; var r = new Rect2(b.X, b.Z, b.X + bk.Num("w"), b.Z + bk.Num("d"));
                int t = bk.Num("t", p.BridgeT), south = -1, north = -1;
                for (int i = 0; i < f.Halls.Count; i++)
                {
                    var h = f.Halls[i]; if (h.X1 <= r.X0 || h.X0 >= r.X1) continue;
                    if (h.Z1 <= r.Z0 && (south < 0 || h.Z1 > f.Halls[south].Z1)) south = i;
                    if (h.Z0 >= r.Z1 && (north < 0 || h.Z0 < f.Halls[north].Z0)) north = i;
                }
                var lr = default(Rect2);
                if (lip != null) { var l = lip.Value; TryGet(l.Shape, out var ls); lr = new Rect2(l.X, l.Z, l.X + ls.W, l.Z + ls.D); }
                f.Bridge = new ConveyorBridge { Built = true, Rect = r, Bottom = b.Y, Top = b.Y + t, South = south, North = north, Joint = bk.Num("j"), HeldSouth = bk.Num("hs") != 0, Lip = lr };
            }
            if (spec.Ext.TryGetValue("marks", out var marks))
                foreach (var m in marks)
                    f.Marks.Add(new FoundryMark(MarkKindOf(m.Str("kind")), m.Int("x"), m.Int("y", 0), m.Int("z"), m.Int("ref", -1)));
            if (spec.Ext.TryGetValue("layout", out var layout) && layout.Count > 0)
            {
                var l = layout[0];
                var sr = l.Arr("stateRects"); if (sr != null) for (int i = 0; i + 3 < sr.Length; i += 4) f.StateRects.Add(new Rect2(sr[i], sr[i + 1], sr[i + 2], sr[i + 3]));
                var tu = l.Arr("tunnel"); if (tu != null && tu.Length == 4) f.Tunnel = new Rect2(tu[0], tu[1], tu[2], tu[3]);
                f.T = l.Arr("terminal");
            }
            if (spec.Ext.TryGetValue("convoy", out var convoy) && convoy.Count > 0)
            {
                var gates = convoy[0].Arr("dockGates");
                if (gates != null && gates.Length == 8) f.DockGates = new[] { new Rect2(gates[0], gates[1], gates[2], gates[3]), new Rect2(gates[4], gates[5], gates[6], gates[7]) };
                f.DeckSpot = convoy[0].Arr("deckSpot");
            }
            return f;
        }

        static bool Holds(Rect2 o, Rect2 r) => o.X0 <= r.X0 && o.Z0 <= r.Z0 && o.X1 >= r.X1 && o.Z1 >= r.Z1;

        public static FoundryMarkKind MarkKindOf(string name)
        {
            if (name != null)
                foreach (FoundryMarkKind k in Enum.GetValues(typeof(FoundryMarkKind))) if (string.Equals(k.ToString(), name, StringComparison.Ordinal)) return k;
            throw new FormatException("foundry mark kind '" + name + "' unknown");
        }

        /// <summary>The layout marks, the State rects, the tunnel, the terminal, as ext "marks" and "layout" lists (the bake's writer).</summary>
        public static void WriteLayoutExt(MapJson j, FoundryLevel f)
        {
            j.List("marks");
            foreach (var m in f.Marks) { j.Item(); j.Str("kind", m.Kind.ToString()); j.Int("x", m.X); j.Int("y", m.Y); j.Int("z", m.Z); j.Int("ref", m.Ref); j.EndItem(); }
            j.EndList();
            j.List("layout"); j.Item();
            var sr = new List<int>(); foreach (var r in f.StateRects) { sr.Add(r.X0); sr.Add(r.Z0); sr.Add(r.X1); sr.Add(r.Z1); }
            j.Arr("stateRects", sr.ToArray());
            j.Arr("tunnel", new[] { f.Tunnel.X0, f.Tunnel.Z0, f.Tunnel.X1, f.Tunnel.Z1 });
            if (f.T != null) j.Arr("terminal", f.T);
            j.EndItem(); j.EndList();
        }

        // ---- kit pieces (slice M6): view kit placements from ext "kitPieces", tagged solid (voxels), view (never hashed) or cut (slice G's
        // alcove: its boxes cleared to air, FoundryMapLevel.StampSolids)

        public enum KitTag : byte { Solid, View, Cut }
        public struct KitPiece { public MapLot Lot; public KitTag Tag; }

        /// <summary>
        /// The kit pieces of slices E and G (M6 bakes them into ext "kitPieces": shape, x, z, y, rot, tag "solid", "view" or "cut"). Solid ones
        /// stand at or under 14 m or off every street and are stamped like lots once their shapes exist; view ones are the view's only; a cut
        /// (slice G's alcove) clears its boxes.
        /// </summary>
        public static List<KitPiece> KitPieces(MapSpec spec)
        {
            var o = new List<KitPiece>();
            if (!spec.Ext.TryGetValue("kitPieces", out var items)) return o;
            foreach (var e in items)
            {
                string tag = e.Str("tag", "solid");
                if (tag != "solid" && tag != "view" && tag != "cut") throw new FormatException("kitPieces: tag '" + tag + "' is solid, view or cut");
                o.Add(new KitPiece { Lot = new MapLot { Shape = e.Str("shape"), X = e.Int("x"), Z = e.Int("z"), Y = e.Int("y", 0), Rot = e.Int("rot", 0) }, Tag = tag == "view" ? KitTag.View : tag == "cut" ? KitTag.Cut : KitTag.Solid });
            }
            return o;
        }
    }

    // A small writer for map JSON (the shapes the strict reader takes): lists of objects whose values are integers, strings or integer
    // arrays, invariant digits, in the order written. The bake (M2) and the tests write maps through it.
    public sealed class MapJson
    {
        readonly StringBuilder sb = new StringBuilder();
        bool firstList = true, firstItem, firstField;

        public void List(string name) { if (!firstList) sb.Append(",\n"); firstList = false; Quote(name); sb.Append(": ["); firstItem = true; }
        public void EndList() => sb.Append("]");
        public void Item() { if (!firstItem) sb.Append(","); firstItem = false; sb.Append("\n  {"); firstField = true; }
        public void EndItem() => sb.Append("}");
        void Key(string k) { if (!firstField) sb.Append(", "); firstField = false; Quote(k); sb.Append(": "); }
        public void Int(string k, int v) { Key(k); sb.Append(v.ToString(CultureInfo.InvariantCulture)); }
        public void Str(string k, string v) { Key(k); Quote(v); }
        public void Arr(string k, int[] a)
        {
            Key(k); sb.Append('[');
            for (int i = 0; i < a.Length; i++) { if (i > 0) sb.Append(','); sb.Append(a[i].ToString(CultureInfo.InvariantCulture)); }
            sb.Append(']');
        }
        void Quote(string s)
        {
            sb.Append('"');
            foreach (char c in s) { if (c == '"' || c == '\\') sb.Append('\\'); sb.Append(c); }
            sb.Append('"');
        }
        /// <summary>The lists written so far as the body of an object (no braces): "a": [...], "b": [...].</summary>
        public override string ToString() => sb.ToString();
    }
}
