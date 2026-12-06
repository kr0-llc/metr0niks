using System;
using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using UnityEngine;

namespace Hardlight.Runtime.Dressing
{
    // S10 of the Undercity look swarm, the last dressing pass (kr0 2026-11-24): the podium was one huge empty slab, the slum streets were black at night
    // and nothing led the eye to the hologram. View only, nothing collides, nothing is read by the sim, no voxel changes. A pure plan of flat or wall-hung
    // pieces (UndercityGround.Plan(district), tested in EditMode) that UndercityGround.View.cs merges into a few region meshes:
    //   lit   : flat ground marks (plaza joints, lane bands with chevrons, hazard hatching round the terminal, State emblems, stains, drains), wall
    //           banners and notice boards (flush on a wall, 6 cm off it, so a wall is always behind them)
    //   glow  : wall-base light strips, lit windows on the walls that face the slab (sodium and warm white; never pink or cyan)
    //   pool  : night light, additive flat discs (the NeonHalo material, as HlNightPools): cold white and State red on the podium, sodium on the slum
    //           asphalt, and the red wash that grows eastward along the route to the hologram (ground, wall faces, deck undersides)
    // Palette: red, gunmetal, white, grey, sodium orange. The ground pieces are under 0.5 m high; nothing stands on the walk lines.
    public sealed class GdAcc
    {
        public readonly List<Vector3> V = new List<Vector3>(), N = new List<Vector3>(); public readonly List<Color> C = new List<Color>(); public readonly List<int> T = new List<int>();
        public int Tris => T.Count / 3;
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, Color col)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), n) < 0f) { var t = b; b = d; d = t; }   // wind it so its front faces n
            int i = V.Count; V.Add(a); V.Add(b); V.Add(c); V.Add(d);
            for (int k = 0; k < 4; k++) { N.Add(n); C.Add(col); }
            T.Add(i); T.Add(i + 1); T.Add(i + 2); T.Add(i); T.Add(i + 2); T.Add(i + 3);
        }
        public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 n, Color col)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), n) < 0f) { var t = b; b = c; c = t; }
            int i = V.Count; V.Add(a); V.Add(b); V.Add(c); for (int k = 0; k < 3; k++) { N.Add(n); C.Add(col); }
            T.Add(i); T.Add(i + 1); T.Add(i + 2);
        }
        public void Vert(Vector3 p, Color col) { V.Add(p); N.Add(Vector3.up); C.Add(col); }
    }

    public sealed class GdPlan
    {
        public const float Region = 256f;
        public readonly Dictionary<int, GdAcc> Tone = new Dictionary<int, GdAcc>(), Lit = new Dictionary<int, GdAcc>(), Glow = new Dictionary<int, GdAcc>(), Pool = new Dictionary<int, GdAcc>();
        public readonly List<HlNightPools.Src> Sources = new List<HlNightPools.Src>();
        /// Map look wave 3: the standing pieces of the light rhythm (posts and heads in Fix, lenses and strips in FixGlow), kept apart from the flat ground layers the ground tests check.
        public readonly Dictionary<int, GdAcc> Fix = new Dictionary<int, GdAcc>(), FixGlow = new Dictionary<int, GdAcc>();
        /// The cold strips under the deck, per deck chunk id: the view hides a strip's mesh with its chunk.
        public readonly Dictionary<int, GdAcc> DeckGlow = new Dictionary<int, GdAcc>();
        public LightsReport Lights;   // map look wave 3: the masts, deck strips and floods UndercityLights added (null before Plan ran)
        public float SurfY;
        public int Slab, Emblems, Banners, Boards, Strips, Windows, Hatches, Bands, Joints, Stains, Drains, PodiumPools, SlumPools, RedGround, RedWalls, RedDecks, StreetMarks;
        public Vector2 Terminal;
        public readonly List<KeyValuePair<Vector3, Vector3>> BannerSpots = new List<KeyValuePair<Vector3, Vector3>>();   // (ground foot, outward normal) of each banner, for the captures and the tests
        /// One cell per 256 m of x and none in z: the podium (x 515 on) is one cell, so a podium frame draws three meshes, not twelve.
        public static int Key(float x, float z) => Mathf.Clamp((int)(x / Region), 0, 15);
        public static GdAcc Of(Dictionary<int, GdAcc> m, float x, float z) { int k = Key(x, z); if (!m.TryGetValue(k, out var a)) m[k] = a = new GdAcc(); return a; }
        public int TotalTris { get { int n = 0; foreach (var m in new[] { Tone, Lit, Glow, Pool }) foreach (var a in m.Values) n += a.Tris; return n; } }
    }

    public static class UndercityGround
    {
        public static bool Enabled = true;

        // ---- the palette (sRGB hex; the view converts to linear for the lit material). No pink, no cyan, no green.
        public const string PaintWhite = "e6e4dd", StateRed = "c23a2c", RedDeep = "b8283c", Joint = "454b58", JointHi = "7d8496", Grate = "353a46", StainDark = "5f6575", StainLight = "7a8092",
            Sodium = "f2b866", WarmWhite = "ffd9a0", ColdWhite = "dfe6f2", Board = "4a505e";
        public static Color Hex(string h) => HlPalette.Hex(h);

        // ---- sizes
        public const float Lift = 0.02f, MaxFlat = 0.5f, Face = 0.06f;
        public const int LatticeZ = 56, MaxPodiumPools = 1300, MaxWindows = 2600;

        static readonly int[] DX = { 1, -1, 0, 0 }, DZ = { 0, 0, 1, -1 };

        static int Hash(int a, int b, int c)
        {
            unchecked { uint h = 0x9E3779B1u ^ (uint)a * 0x85EBCA6Bu; h ^= h >> 15; h *= 0xC2B2AE35u; h ^= (uint)b * 0x27D4EB2Fu; h ^= h >> 13; h *= 0x165667B1u; h ^= (uint)c * 0x9E3779B9u; h ^= h >> 16; return (int)(h & 0x7FFFFFFF); }
        }
        static float R01(int a, int b, int c) => (Hash(a, b, c) & 1023) / 1023f;

        sealed class B
        {
            public VoxelGrid G; public RaidLevel Lv; public GdPlan P; public int Slab, Px; public float Surf; public bool[] Mask; public int MW;
            public Vector2 Term;
            public bool Bare(float x, float z) { int ix = Mathf.FloorToInt(x), iz = Mathf.FloorToInt(z); if (ix < Px || ix >= G.W || iz < 0 || iz >= G.D) return false; return Mask[(ix - Px) * G.D + iz]; }
            public bool Pad(float x, float z) { float dx = x - Term.x, dz = z - Term.y; return dx * dx + dz * dz < 6.5f * 6.5f; }
            public bool Ok(float x, float z) => Bare(x, z) && !Pad(x, z);
        }

        public static GdPlan Plan(District d)
        {
            var p = new GdPlan();
            if (d == null || d.Level == null || d.Level.Profile != ProfileId.Undercity || d.Level.Under == null || !d.Level.Under.Kit) return p;
            var lv = d.Level; var g = d.Grid;
            var b = new B { G = g, Lv = lv, P = p, Px = lv.PodX };
            b.Slab = UndercityState.SlabRow(g, lv); b.Surf = b.Slab + 1f; p.Slab = b.Slab; p.SurfY = b.Surf;
            b.Term = lv.Extract != null ? new Vector2(lv.Extract[0], lv.Extract[2]) : new Vector2(g.W - 90f, g.D * 0.5f); p.Terminal = b.Term;
            b.Mask = new bool[(g.W - b.Px) * g.D];
            for (int x = b.Px; x < g.W; x++)
                for (int z = 0; z < g.D; z++)
                    b.Mask[(x - b.Px) * g.D + z] = UndercityState.Top(g, x, z, b.Slab + 3) == b.Slab && g.Get(x, b.Slab + 1, z) == 0 && g.Get(x, b.Slab + 2, z) == 0;
            Podium(b);
            Walls(b);
            Slum(b);
            RedRoute(b);
            UndercityLights.Add(p, d, b.Slab);   // map look wave 3: the mast pools, the under-deck strips and the podium floods
            return p;
        }

        // ---------------------------------------------------------------- flat drawing primitives
        static void Flat(Dictionary<int, GdAcc> m, B b, Vector3 c, Vector2 u, float hu, float hv, float dy, Color col)
        {
            var uu = new Vector3(u.x, 0f, u.y).normalized; var vv = new Vector3(-uu.z, 0f, uu.x); float y = b.Surf + dy;
            var cc = new Vector3(c.x, y, c.z);
            GdPlan.Of(m, c.x, c.z).Quad(cc - uu * hu - vv * hv, cc + uu * hu - vv * hv, cc + uu * hu + vv * hv, cc - uu * hu + vv * hv, Vector3.up, col);
        }

        /// A painted line between two points on bare slab, merged runs, optionally dashed; segments off the bare slab are dropped.
        static int Line(B b, Dictionary<int, GdAcc> m, Vector2 a, Vector2 e, float width, float dy, Color col, float dash = 0f, float gap = 0f)
        {
            var dir = e - a; float len = dir.magnitude; if (len < 1f) return 0; dir /= len; var perp = new Vector2(-dir.y, dir.x); int n = 0;
            float runStart = -1f; float per = dash + gap; int steps = Mathf.CeilToInt(len);
            for (int i = 0; i <= steps; i++)
            {
                float t = i; bool ok = false;
                if (i < steps)
                {
                    var c = a + dir * Mathf.Min(t + 0.5f, len);
                    ok = b.Ok(c.x, c.y) && b.Ok(c.x + perp.x * width * 0.5f, c.y + perp.y * width * 0.5f) && b.Ok(c.x - perp.x * width * 0.5f, c.y - perp.y * width * 0.5f);
                    if (ok && per > 0f && (t % per) >= dash) ok = false;
                }
                if (ok && runStart < 0f) runStart = t;
                else if (!ok && runStart >= 0f)
                {
                    float endT = Mathf.Min(t, len); var mid = a + dir * ((runStart + endT) * 0.5f);
                    Flat(m, b, new Vector3(mid.x, 0f, mid.y), dir, (endT - runStart) * 0.5f, width * 0.5f, dy, col); n++; runStart = -1f;
                }
            }
            return n;
        }

        static void Disc(Dictionary<int, GdAcc> m, B b, Vector3 c, float r, float r0, float dy, Color col, int seg = 28, float a0 = 0f, float a1 = 360f, bool wholeBare = false)
        {
            // an annular sector r0..r from a0 to a1 degrees about c (x, z); skipped where the slab is not bare
            for (int i = 0; i < seg; i++)
            {
                float t0 = Mathf.Lerp(a0, a1, i / (float)seg) * Mathf.Deg2Rad, t1 = Mathf.Lerp(a0, a1, (i + 1) / (float)seg) * Mathf.Deg2Rad, tm = (t0 + t1) * 0.5f;
                var mid = new Vector2(c.x + Mathf.Cos(tm) * (r + r0) * 0.5f, c.z + Mathf.Sin(tm) * (r + r0) * 0.5f);
                if (!b.Ok(mid.x, mid.y)) continue;
                float y = b.Surf + dy; var acc = GdPlan.Of(m, mid.x, mid.y);
                Vector3 P(float t, float rr) => new Vector3(c.x + Mathf.Cos(t) * rr, y, c.z + Mathf.Sin(t) * rr);
                if (r0 <= 0.001f) acc.Tri(P(t0, r), P(t1, r), new Vector3(c.x, y, c.z), Vector3.up, col);
                else acc.Quad(P(t0, r0), P(t0, r), P(t1, r), P(t1, r0), Vector3.up, col);
            }
        }

        static void Blob(Dictionary<int, GdAcc> m, B b, float cx, float cz, float rx, float rz, float rot, int seed, Color col, float dy)
        {
            const int K = 12; var acc = GdPlan.Of(m, cx, cz); float y = b.Surf + dy; int i0 = acc.V.Count;
            float cs = Mathf.Cos(rot), sn = Mathf.Sin(rot);
            Vector3 P(float a, float j) { float lx = Mathf.Cos(a) * rx * j, lz = Mathf.Sin(a) * rz * j; return new Vector3(cx + lx * cs - lz * sn, y, cz + lx * sn + lz * cs); }
            for (int i = 0; i < K; i++)
            {
                float a0 = i * Mathf.PI * 2f / K, a1 = (i + 1) * Mathf.PI * 2f / K;
                float j0 = 0.78f + 0.22f * R01(seed, i, 1), j1 = 0.78f + 0.22f * R01(seed, (i + 1) % K, 1);
                var p0 = P(a0, j0); var p1 = P(a1, j1); var pc = new Vector3(cx, y, cz);
                if (!b.Ok(p0.x, p0.z) || !b.Ok(p1.x, p1.z)) continue;
                acc.Tri(pc, p0, p1, Vector3.up, col);
            }
        }

        // ---- the light pools (additive discs; vertex colour is the strength: centre full, half-radius 0.4, rim 0). u, v: axes of the ellipse
        static void PoolDisc(Dictionary<int, GdAcc> m, Vector3 c, Vector3 u, Vector3 v, float ru, float rv, Color col, float k)
        {
            const int K = 12; var acc = GdPlan.Of(m, c.x, c.z); int i0 = acc.V.Count; var full = col * k; full.a = 1f; var mid = col * (k * 0.4f); mid.a = 1f; var rim = new Color(0f, 0f, 0f, 1f);
            acc.Vert(c, full);
            for (int i = 0; i < K; i++) { float a = i * Mathf.PI * 2f / K; acc.Vert(c + (u * Mathf.Cos(a) * ru + v * Mathf.Sin(a) * rv) * 0.5f, mid); }
            for (int i = 0; i < K; i++) { float a = i * Mathf.PI * 2f / K; acc.Vert(c + u * Mathf.Cos(a) * ru + v * Mathf.Sin(a) * rv, rim); }
            for (int i = 0; i < K; i++)
            {
                int n = (i + 1) % K; acc.T.Add(i0); acc.T.Add(i0 + 1 + i); acc.T.Add(i0 + 1 + n);
                acc.T.Add(i0 + 1 + i); acc.T.Add(i0 + 1 + K + i); acc.T.Add(i0 + 1 + K + n);
                acc.T.Add(i0 + 1 + i); acc.T.Add(i0 + 1 + K + n); acc.T.Add(i0 + 1 + n);
            }
        }
        static void GroundPool(B b, float x, float z, float r, Color col, float k, float y = -1f, float ry = -1f)
        {
            PoolDisc(b.P.Pool, new Vector3(x, (y < 0f ? b.Surf : y) + 0.07f, z), Vector3.right, Vector3.forward, r, ry < 0f ? r : ry, col, k);
        }

        // ================================================================================================== the podium
        static void Podium(B b)
        {
            var p = b.P; var g = b.G; var lv = b.Lv; var white = Hex(PaintWhite).linear; var red = Hex(StateRed).linear; var joint = Hex(Joint).linear;
            var cold = new Color(0.6f, 0.68f, 0.8f); var redPool = new Color(1f, 0.10f, 0.05f);
            int px = b.Px; float tz = b.Term.y, tx = b.Term.x;
            // (a) stains: big patches of lighter and darker slab, so the plane is never one flat tone (view only)
            for (int cz = 8; cz < g.D - 8; cz += 14)
                for (int cx = px + 8; cx < g.W - 8; cx += 14)
                {
                    int h = Hash(cx, cz, 31);
                    if ((h & 7) > 2) continue;
                    float x = cx + (h >> 4 & 7) - 3f, z = cz + (h >> 8 & 7) - 3f;
                    if (!b.Ok(x, z)) continue;
                    Blob(p.Tone, b, x, z, 4f + (h >> 12 & 7), 3f + (h >> 16 & 7) * 0.8f, (h >> 20 & 15) * 0.4f, h, Hex((h >> 3 & 1) == 0 ? StainDark : StainLight).linear, Lift * 0.4f); p.Stains++;
                }
            // (b) plaza joints: a 16 m lattice of thin dark lines, one in four lifted a shade
            for (int x = px + 6; x < g.W - 2; x += 16)
                p.Joints += Line(b, p.Tone, new Vector2(x, 1f), new Vector2(x, g.D - 1f), 0.16f, Lift * 0.6f, joint);
            for (int z = 4; z < g.D - 2; z += 16)
                p.Joints += Line(b, p.Tone, new Vector2(px + 1f, z), new Vector2(g.W - 1f, z), 0.16f, Lift * 0.6f, joint);
            // (c) drains: dark grates at some joint crossings, with a sheen lip
            var grate = Hex(Grate).linear;
            for (int z = 4; z < g.D - 4; z += 16)
                for (int x = px + 6; x < g.W - 4; x += 16)
                {
                    if ((Hash(x, z, 9) & 3) != 0 || !b.Ok(x, z) || !b.Ok(x + 1.4f, z) || !b.Ok(x - 1.4f, z)) continue;
                    Flat(p.Tone, b, new Vector3(x, 0f, z), Vector2.right, 1.1f, 0.5f, Lift * 1.4f, grate);
                    for (int s = -1; s <= 1; s++) Flat(p.Tone, b, new Vector3(x + s * 0.65f, 0f, z), Vector2.up, 0.4f, 0.07f, Lift * 1.9f, joint);
                    p.Drains++;
                }
            // (d) walk lines: east-west bands every LatticeZ metres, through the plaza axis (z of the terminal): a red band between two white lines,
            //     with white chevrons pointing east, toward the terminal; north-south dashed white lines between them
            float z0 = tz - LatticeZ * Mathf.Floor(tz / LatticeZ);
            for (float z = z0; z < g.D - 4; z += LatticeZ)
            {
                p.Bands += Line(b, p.Lit, new Vector2(px + 2f, z), new Vector2(g.W - 2f, z), 2.6f, Lift, red);
                Line(b, p.Lit, new Vector2(px + 2f, z - 2.1f), new Vector2(g.W - 2f, z - 2.1f), 0.32f, Lift * 1.2f, white);
                Line(b, p.Lit, new Vector2(px + 2f, z + 2.1f), new Vector2(g.W - 2f, z + 2.1f), 0.32f, Lift * 1.2f, white);
                for (float x = px + 10f; x < g.W - 6f; x += 14f)
                {
                    if (!b.Ok(x, z) || !b.Ok(x + 2f, z) || !b.Ok(x - 2f, z)) continue;
                    var tip = new Vector2(x + 1.6f, z);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var back = new Vector2(x - 1.4f, z + s * 1.5f); var mid = (tip + back) * 0.5f; var d = back - tip;
                        Flat(p.Lit, b, new Vector3(mid.x, 0f, mid.y), d, d.magnitude * 0.5f + 0.1f, 0.22f, Lift * 1.6f, white);
                    }
                }
            }
            for (float x = tx - 56f; x > px + 10f; x -= 56f)
                Line(b, p.Lit, new Vector2(x, 2f), new Vector2(x, g.D - 2f), 0.45f, Lift * 1.2f, white, 4f, 4f);
            for (float x = tx + 56f; x < g.W - 10f; x += 56f)
                Line(b, p.Lit, new Vector2(x, 2f), new Vector2(x, g.D - 2f), 0.45f, Lift * 1.2f, white, 4f, 4f);
            // (e) hazard hatching round the terminal: red and white wedges 8 m to 12 m out, a white ring outside it
            for (int i = 0; i < 48; i++)
            {
                float a = i * 7.5f;
                Disc(p.Lit, b, new Vector3(tx, 0f, tz), 12.5f, 8f, Lift * 1.3f, i % 2 == 0 ? red : white, 3, a, a + 7.5f); p.Hatches++;
            }
            Disc(p.Lit, b, new Vector3(tx, 0f, tz), 13.4f, 12.9f, Lift * 1.5f, white, 48);
            Disc(p.Lit, b, new Vector3(tx, 0f, tz), 7.7f, 7.3f, Lift * 1.5f, red, 36);
            // (f) the State emblem (a ring, an inner ring and an eye), big enough to read from the chase camera: on the walk lines, the free ones nearest the terminal first
            var cand = new List<Vector3>();
            for (float z = z0; z < g.D - 20; z += LatticeZ)
                foreach (float dx in new[] { -34f, -90f, -146f, 40f })
                    cand.Add(new Vector3(tx + dx, 0f, z));
            cand.Sort((u, v) => (Mathf.Abs(u.z - tz) * 1.0f + Mathf.Abs(u.x - tx) * 0.5f).CompareTo(Mathf.Abs(v.z - tz) * 1.0f + Mathf.Abs(v.x - tx) * 0.5f));
            var done = new List<Vector3>();
            foreach (var c in cand)
            {
                if (p.Emblems >= 6) break;
                bool free = true; foreach (var o in done) if ((o - c).sqrMagnitude < 60f * 60f) free = false;
                for (int i = 0; i < 16 && free; i++) { float a = i * Mathf.PI / 8f; if (!b.Ok(c.x + Mathf.Cos(a) * 14f, c.z + Mathf.Sin(a) * 14f) || !b.Ok(c.x + Mathf.Cos(a) * 7f, c.z + Mathf.Sin(a) * 7f)) free = false; }
                if (!free || !b.Ok(c.x, c.z)) continue;
                done.Add(c); p.Emblems++;
                Disc(p.Lit, b, c, 13.3f, 12.7f, Lift * 1.4f, red, 36);
                Disc(p.Lit, b, c, 10.5f, 10.3f, Lift * 1.6f, white, 36);
                // the eye: an almond of half-width 8.5 and half-height 4, an iris and a pupil
                const int K = 14;
                for (int i = 0; i < K; i++)
                {
                    float t0 = -1f + 2f * i / K, t1 = -1f + 2f * (i + 1) / K;
                    float y0 = 2.6f * (1f - t0 * t0), y1 = 2.6f * (1f - t1 * t1);
                    var a0 = new Vector3(c.x + t0 * 6.5f, b.Surf + Lift * 1.8f, c.z); var a1 = new Vector3(c.x + t1 * 6.5f, b.Surf + Lift * 1.8f, c.z);
                    var ac = GdPlan.Of(p.Lit, c.x, c.z);
                    ac.Quad(a0 + Vector3.forward * y0, a1 + Vector3.forward * y1, a1 - Vector3.forward * y1, a0 - Vector3.forward * y0, Vector3.up, red);
                }
                Disc(p.Lit, b, c, 1.7f, 0f, Lift * 2.2f, white, 20);
                Disc(p.Lit, b, c, 0.8f, 0f, Lift * 2.6f, red, 16);
                // night light: a red pool over it, cold white round it
                GroundPool(b, c.x, c.z, 24f, redPool, 0.42f); GroundPool(b, c.x, c.z, 36f, cold, 0.12f); p.PodiumPools += 2;
            }
            // (g0) low cold-white pools along the walk lines, either side of the band every 14 m, so the grid and stains read round the mech
            for (float z = z0; z < g.D - 4; z += LatticeZ)
                for (float x = px + 12f; x < g.W - 8f; x += 14f)
                {
                    float zz = z + (((int)(x / 14f) & 1) == 0 ? 5.5f : -5.5f);
                    if (p.PodiumPools >= MaxPodiumPools || !b.Ok(x, zz) || Hash((int)x, (int)z, 91) % 4 == 0) continue;
                    GroundPool(b, x, zz, 9.5f, cold, 0.14f); p.PodiumPools++;
                }
            // (g) floodlight pools: cold white at the crossings of the walk lines and the dashed lines, red round the terminal
            GroundPool(b, tx, tz, 28f, redPool, 0.42f); GroundPool(b, tx, tz, 42f, cold, 0.14f); p.PodiumPools += 2;
            for (float z = z0; z < g.D - 4; z += LatticeZ)
                for (float x = tx - 56f * Mathf.Floor((tx - px - 20f) / 56f); x < g.W - 10f; x += 56f)
                {
                    if (p.PodiumPools >= MaxPodiumPools || !b.Ok(x, z) || Hash((int)x, (int)z, 77) % 5 == 0) continue;
                    var c = (Hash((int)x, (int)z, 78) & 1) == 0 ? cold : new Color(1f, 0.16f, 0.08f);
                    GroundPool(b, x, z, 17f, c, 0.16f); p.PodiumPools++;
                    p.Sources.Add(new HlNightPools.Src { Foot = new Vector3(x, b.Surf + 0.05f, z), H = 5f, W = 0.5f, C = c * 0.55f, Wt = 14f });
                }
        }

        // ---- wall runs round the slab: the face a bare slab cell meets, with a banner, a notice board, a light strip and lit windows on it
        struct Run { public int Dir, Coord, A0, A1, H; }

        static void Walls(B b)
        {
            var p = b.P; var g = b.G; int slab = b.Slab; var runs = new List<Run>();
            for (int d = 0; d < 4; d++)
            {
                int cLo = d < 2 ? b.Px + 1 : 1, cHi = d < 2 ? g.W - 1 : g.D - 1, aLo = d < 2 ? 1 : b.Px + 1, aHi = d < 2 ? g.D - 1 : g.W - 1;
                for (int c = cLo; c < cHi; c++)
                {
                    int start = -1, h = 99;
                    for (int a = aLo; a <= aHi; a++)
                    {
                        int wx = d < 2 ? c : a, wz = d < 2 ? a : c; bool ok = false; int hh = 0;
                        if (a < aHi)
                        {
                            int bx = wx - DX[d], bz = wz - DZ[d];
                            ok = b.Bare(bx + 0.5f, bz + 0.5f) && g.Get(wx, slab + 1, wz) != 0 && g.Get(wx, slab + 2, wz) != 0;
                            if (ok) { while (hh < 60 && g.Get(wx, slab + 1 + hh, wz) != 0 && g.Get(bx, slab + 1 + hh, bz) == 0) hh++; if (hh < 4) ok = false; }
                        }
                        if (ok) { if (start < 0) { start = a; h = hh; } else h = Mathf.Min(h, hh); }
                        else if (start >= 0) { if (a - start >= 6) runs.Add(new Run { Dir = d, Coord = c, A0 = start, A1 = a, H = h }); start = -1; h = 99; }
                    }
                }
            }
            var red = Hex(StateRed).linear; var white = Hex(PaintWhite).linear; var board = Hex(Board).linear; var cold = Hex(ColdWhite).linear;
            var redPool = new Color(1f, 0.10f, 0.05f);
            foreach (var r in runs)
            {
                int d = r.Dir; bool xFace = d < 2;   // the face runs along z when the wall is at +-x
                float face = d == 0 ? r.Coord : d == 1 ? r.Coord + 1f : d == 2 ? r.Coord : r.Coord + 1f;   // the face plane (x for d 0/1, z for d 2/3)
                var n = new Vector3(-DX[d], 0f, -DZ[d]);
                Vector3 At(float along, float y) { var pos = xFace ? new Vector3(face, y, along) : new Vector3(along, y, face); return pos + n * Face; }
                var t = xFace ? Vector3.forward : Vector3.right;
                float y0 = b.Surf;
                bool Solid(float a0, float a1, float ya, float yb)
                {
                    for (int a = Mathf.FloorToInt(a0); a <= Mathf.FloorToInt(a1); a++)
                        for (int y = Mathf.FloorToInt(ya); y <= Mathf.FloorToInt(yb); y++)
                        {
                            int wx = xFace ? r.Coord : a, wz = xFace ? a : r.Coord;
                            if (g.Get(wx, y, wz) == 0 || g.Get(wx - DX[d], y, wz - DZ[d]) != 0) return false;
                        }
                    return true;
                }
                // a light strip along the wall foot, 5 m on 1.5 m off, white (every third red)
                int k = 0;
                for (float a = r.A0 + 1f; a + 5f < r.A1; a += 6.5f, k++)
                {
                    var col = (Hash(r.Coord, (int)a, 3) % 3 == 0 ? red * 1.0f : cold);
                    var acc = GdPlan.Of(p.Glow, xFace ? face : a, xFace ? a : face);
                    var a0 = At(a, y0 + 0.18f); var a1 = At(a + 5f, y0 + 0.18f); var a2 = At(a + 5f, y0 + 0.48f); var a3 = At(a, y0 + 0.48f);
                    acc.Quad(a0, a1, a2, a3, n, col); p.Strips++;
                    if (p.PodiumPools < MaxPodiumPools)
                    {
                        var ctr = (xFace ? new Vector3(face, b.Surf, a + 2.5f) : new Vector3(a + 2.5f, b.Surf, face)) + n * 2.2f;
                        bool isRed = col.r > col.b * 2f;
                        GroundPool(b, ctr.x, ctr.z, 5f, isRed ? redPool : new Color(0.6f, 0.68f, 0.8f), isRed ? 0.34f : 0.14f, -1f, 3.4f); p.PodiumPools++;
                        p.Sources.Add(new HlNightPools.Src { Foot = new Vector3(ctr.x, b.Surf + 0.05f, ctr.z), H = 2.5f, W = 0.4f, C = (isRed ? redPool : new Color(0.6f, 0.68f, 0.8f)) * 0.5f, Wt = 5f });
                    }
                }
                int len = r.A1 - r.A0;
                // banners: red cloth, white bars, a white diamond; every 28 m where the wall stands 16 m
                if (r.H >= 16)
                    for (float a = r.A0 + 8f; a + 5f < r.A1; a += 28f)
                    {
                        if (Hash(r.Coord, (int)a, 5) % 10 > 6) continue;
                        float w = 3.4f, yb0 = y0 + 4.0f, yb1 = yb0 + 9f;
                        if (!Solid(a - w * 0.5f - 0.2f, a + w * 0.5f + 0.2f, yb0 - 0.5f, yb1 + 0.5f)) continue;
                        var acc = GdPlan.Of(p.Lit, xFace ? face : a, xFace ? a : face);
                        acc.Quad(At(a - w * 0.5f, yb0), At(a + w * 0.5f, yb0), At(a + w * 0.5f, yb1), At(a - w * 0.5f, yb1), n, red);
                        float fo = Face * 0.5f;
                        acc.Quad(At(a - w * 0.5f, yb1 - 0.7f) + n * fo, At(a + w * 0.5f, yb1 - 0.7f) + n * fo, At(a + w * 0.5f, yb1 - 0.3f) + n * fo, At(a - w * 0.5f, yb1 - 0.3f) + n * fo, n, white);
                        acc.Quad(At(a - w * 0.5f, yb0 + 0.3f) + n * fo, At(a + w * 0.5f, yb0 + 0.3f) + n * fo, At(a + w * 0.5f, yb0 + 0.7f) + n * fo, At(a - w * 0.5f, yb0 + 0.7f) + n * fo, n, white);
                        float cy = (yb0 + yb1) * 0.5f;
                        acc.Quad(At(a, cy - 1.5f) + n * fo, At(a + 1.2f, cy) + n * fo, At(a, cy + 1.5f) + n * fo, At(a - 1.2f, cy) + n * fo, n, white);
                        acc.Quad(At(a, cy - 0.6f) + n * fo * 2f, At(a + 0.45f, cy) + n * fo * 2f, At(a, cy + 0.6f) + n * fo * 2f, At(a - 0.45f, cy) + n * fo * 2f, n, red);
                        p.Banners++;
                        // night: a red wash up the wall round the banner
                        var cp = At(a, cy) + n * 0.04f; var cu = t; var cv = Vector3.up;
                        PoolDisc(p.Pool, cp, cu, cv, 9f, 14f, redPool, 0.45f); p.PodiumPools++;
                        p.BannerSpots.Add(new KeyValuePair<Vector3, Vector3>(new Vector3(cp.x, b.Surf, cp.z), n));
                    }
                // notice boards: a gunmetal board with a red head and white lines, 2 m up
                if (len >= 12)
                    for (float a = r.A0 + 14f; a + 4f < r.A1; a += 24f)
                    {
                        if (Hash(r.Coord, (int)a, 6) % 10 > 5) continue;
                        float w = 3.2f, yb0 = y0 + 1.8f, yb1 = yb0 + 2.2f;
                        if (!Solid(a - w * 0.5f - 0.2f, a + w * 0.5f + 0.2f, yb0 - 0.3f, yb1 + 0.3f)) continue;
                        var acc = GdPlan.Of(p.Lit, xFace ? face : a, xFace ? a : face); float fo = Face * 0.5f;
                        acc.Quad(At(a - w * 0.5f, yb0), At(a + w * 0.5f, yb0), At(a + w * 0.5f, yb1), At(a - w * 0.5f, yb1), n, board);
                        acc.Quad(At(a - w * 0.5f, yb1 - 0.5f) + n * fo, At(a + w * 0.5f, yb1 - 0.5f) + n * fo, At(a + w * 0.5f, yb1) + n * fo, At(a - w * 0.5f, yb1) + n * fo, n, red);
                        for (int l = 0; l < 3; l++)
                        {
                            float ly = yb1 - 0.95f - l * 0.4f, lw = w * (l == 2 ? 0.45f : 0.8f);
                            acc.Quad(At(a - w * 0.4f, ly) + n * fo, At(a - w * 0.4f + lw, ly) + n * fo, At(a - w * 0.4f + lw, ly + 0.16f) + n * fo, At(a - w * 0.4f, ly + 0.16f) + n * fo, n, white);
                        }
                        p.Boards++;
                    }
                // lit windows: sodium and warm white, 1.8 x 2.6 on a 4 x 5 lattice, a third of them
                if (r.H >= 9 && p.Windows < MaxWindows)
                    for (float a = r.A0 + 1.5f; a + 2f < r.A1; a += 4f)
                        for (float yy = y0 + 5f; yy + 3f < y0 + Mathf.Min(r.H - 1.5f, 46f); yy += 5f)
                        {
                            int hw = Hash(r.Coord * 7 + d, (int)a, (int)yy);
                            if (p.Windows >= MaxWindows || hw % 100 >= 26 || !Solid(a, a + 1.8f, yy, yy + 2.6f)) continue;
                            var col = (hw >> 8 & 1) == 0 ? Hex(Sodium).linear : Hex(WarmWhite).linear;
                            GdPlan.Of(p.Glow, xFace ? face : a, xFace ? a : face).Quad(At(a, yy), At(a + 1.8f, yy), At(a + 1.8f, yy + 2.6f), At(a, yy + 2.6f), n, col); p.Windows++;
                        }
            }
        }

        // ================================================================================================== slum asphalt: sodium pools in the open
        static bool Open(B b, float x, float z, int up = 5)
        {
            int ix = Mathf.FloorToInt(x), iz = Mathf.FloorToInt(z); var g = b.G;
            if (ix < 1 || iz < 1 || ix >= g.W - 1 || iz >= g.D - 1 || g.Get(ix, 0, iz) == 0) return false;
            for (int y = 1; y <= up; y++) if (g.Get(ix, y, iz) != 0) return false;
            return true;
        }

        /// The surface height of the first solid floor under maxY with 5 m of air over it, or -1 (a deck, a lip or a roof).
        static float Floor(B b, float x, float z, int maxY)
        {
            int ix = Mathf.FloorToInt(x), iz = Mathf.FloorToInt(z); var g = b.G;
            if (ix < 1 || iz < 1 || ix >= g.W - 1 || iz >= g.D - 1) return -1f;
            for (int y = maxY; y >= 1; y--)
            {
                if (g.Get(ix, y, iz) == 0) continue;
                for (int k = 1; k <= 5; k++) if (g.Get(ix, y + k, iz) != 0) return -1f;
                return y + 1f;
            }
            return -1f;
        }

        static void Slum(B b)
        {
            var g = b.G; var sodium = new Color(1f, 0.55f, 0.16f);
            for (int z = 8; z < g.D - 8; z += 18)
                for (int x = 8; x < b.Px - 6; x += 18)
                {
                    int h = Hash(x, z, 1234); if (h % 100 >= 60) continue;
                    float cx = x + (h >> 8 & 7) - 3f, cz = z + (h >> 12 & 7) - 3f;
                    if (!Open(b, cx, cz)) continue;
                    bool ring = true; for (int i = 0; i < 8 && ring; i++) { float a = i * Mathf.PI / 4f; if (!Open(b, cx + Mathf.Cos(a) * 5f, cz + Mathf.Sin(a) * 5f)) ring = false; }
                    if (!ring) continue;
                    PoolDisc(b.P.Pool, new Vector3(cx, 1.07f, cz), Vector3.right, Vector3.forward, 14f, 12f, sodium, 0.46f); b.P.SlumPools++;
                }
        }

        // ================================================================================================== the red wash toward the hologram
        /// The wash strength at x along the route: 0.25 in the slum, 1 at the plaza.
        public static float RedGrow(float x) => Mathf.Lerp(0.25f, 1f, Mathf.Clamp01((x - 24f) / (560f - 24f)));

        static void RedRoute(B b)
        {
            var g = b.G; var red = new Color(1f, 0.10f, 0.05f);
            // segments: the spine street z 205 from x 24 to 250, the avenue z 262 from 250 to the podium
            var segs = new[] { (x0: 24f, x1: 250f, z: 205f), (x0: 250f, x1: (float)b.Px - 2f, z: 262f) };
            int idx = 0;
            foreach (var s in segs)
                for (float x = s.x0; x < s.x1; x += 12f, idx++)
                {
                    float t = RedGrow(x);
                    bool decked = false;   // a deck or bridge over the route: pools on the ground with dark asphalt between, no flood
                    for (int y = 6; y < 40 && !decked; y++)
                        if (g.Get(Mathf.FloorToInt(x), y, Mathf.FloorToInt(s.z)) != 0 && g.Get(Mathf.FloorToInt(x), y - 1, Mathf.FloorToInt(s.z)) == 0) decked = true;
                    if (decked && (idx & 1) == 1) continue;
                    float oz = (idx & 1) == 0 ? 3.5f : -3.5f; float z = s.z;
                    float fy = 1f;
                    if (!Open(b, x, z + oz))
                    {
                        if (Open(b, x, z)) oz = 0f;
                        else { fy = Floor(b, x, z + oz, 24); if (fy < 0f) continue; }   // a deck, a lip or a roof the route crosses: the pool lies on that floor
                    }
                    GroundPool(b, x, z + oz, (5.5f + 4.5f * t) * (decked ? 0.7f : 1f), red, (0.12f + 0.7f * t) * (decked ? 0.8f : 1f), fy); b.P.RedGround++;
                    b.P.Sources.Add(new HlNightPools.Src { Foot = new Vector3(x, fy + 0.05f, z + oz), H = 4f, W = 0.5f, C = red * (0.25f + 0.5f * t), Wt = 6f + 10f * t });
                    // the walls that face the route: the first solid wall each side within 18 m, a red wash up the face
                    if (!decked)
                        for (int sg = -1; sg <= 1; sg += 2)
                        {
                            for (int dz = 1; dz <= 18; dz++)
                            {
                                int iz = Mathf.FloorToInt(z) + sg * dz; int ix = Mathf.FloorToInt(x);
                                if (iz < 1 || iz >= g.D - 1) break;
                                if (g.Get(ix, 3, iz) == 0 || g.Get(ix, 5, iz) == 0) continue;
                                if (g.Get(ix, 3, iz - sg) != 0) break;
                                float fz = sg > 0 ? iz : iz + 1f; var n = new Vector3(0f, 0f, -sg);
                                PoolDisc(b.P.Pool, new Vector3(x, 6.5f + 3f * t, fz) + n * 0.1f, Vector3.right, Vector3.up, 10f, 9f + 3f * t, red, 0.06f + 0.34f * t); b.P.RedWalls++;
                                break;
                            }
                        }
                    // under a deck or a bridge across the route: red on its underside
                    for (int y = 6; y < 40; y++)
                        if (g.Get(Mathf.FloorToInt(x), y, Mathf.FloorToInt(z)) != 0 && g.Get(Mathf.FloorToInt(x), y - 1, Mathf.FloorToInt(z)) == 0 && Open(b, x, z, y - 1))
                        {
                            PoolDisc(b.P.Pool, new Vector3(x, y - 0.1f, z), Vector3.right, Vector3.forward, 10f, 8f, red, 0.05f * t); b.P.RedDecks++; break;
                        }
                }
        }

        // ================================================================================================== a touch of marks on the open asphalt (round 5)
        static void Streets(B b)
        {
            var lv = b.Lv; var g = b.G; var white = Hex(PaintWhite).linear; int St = RaidGen.St;
            if (lv.Streets == null) return;
            foreach (int sz in lv.Streets)
            {
                float z = sz + St * 0.5f;
                for (float x = 6f; x < b.Px - 6f; x += 8f)
                {
                    if (Hash((int)x, sz, 5) % 4 == 0) continue;
                    bool ok = true; for (float dz = -1f; dz <= 1f && ok; dz += 1f) ok = Open(b, x + 1.5f, z + dz, 3) && Open(b, x - 1.5f, z + dz, 3);
                    if (!ok || !Open(b, x, z - 5f, 3) || !Open(b, x, z + 5f, 3)) continue;   // only the open middle of a wide street
                    var acc = GdPlan.Of(b.P.Lit, x, z); float y = 1.08f;
                    acc.Quad(new Vector3(x - 1.6f, y, z - 0.14f), new Vector3(x + 1.6f, y, z - 0.14f), new Vector3(x + 1.6f, y, z + 0.14f), new Vector3(x - 1.6f, y, z + 0.14f), Vector3.up, white); b.P.StreetMarks++;
                }
            }
        }
    }
}
