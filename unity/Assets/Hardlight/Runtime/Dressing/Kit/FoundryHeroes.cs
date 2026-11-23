using System.Collections.Generic;
using UnityEngine;
using RInk = Hardlight.Gen.Ink;

namespace Hardlight.Runtime.Dressing
{
    /// <summary>The heroes, in mesh order (one part each in HeroMesh): slice A's three, then slice B's nuclear plant (FoundryHeroes.Plant.cs):
    /// its two new cooling towers (the pair), the containment dome, the turbine hall with its pipe bridge, the switchyard with its pylons
    /// and cables, the fence with its masts; then slice C's blast furnace works (FoundryHeroes.Furnace.cs): the furnace with its head frame,
    /// skip bridge, cast house, uptakes and downcomer; the three stoves with their flues and the hot-blast main; the chimney; the gas plant (dust
    /// catcher, scrubbers, the gas main on its trestles, the ore bunkers; fix pass 2026-11-21); then slice D's assembly bay across the water east
    /// (FoundryHeroes.Bay.cs): the bay with its far quay and flatcars, the gantry crane with its hook and plate, the half-built war machine;
    /// last the water of the channel between the grid's east edge and the far quay (grow pass 2026-11-21, owed by slice D).</summary>
    public enum HeroPart : byte { Tower, Stack, PipeRun, PlantTowerA, PlantTowerB, Dome, TurbineHall, Switchyard, Fence, Furnace, Stoves, Chimney, GasPlant, AssemblyBay, GantryCrane, WarMachine, Water }

    /// <summary>The Foundry heroes, slice A (BOARD.md "Foundry industrial scale plan", items 1, 2 and 5; design/city-planning.md section 13
    /// "Industrial scale"): a 150 m banded stack, a 140 m hyperbolic cooling tower on raking legs with a ladder and a riser on its south face,
    /// and a 134 m double pipe run on 14 m trestles from the stack's foot to a filter box under the tower, all past the grid's north edge.
    /// View only (TDD-D52): no voxel, no collider, no Gen or Sim state (only Gen's ink role constants), never hashed. Pure placement and code-built shapes (lathe shells,
    /// box trestles, tubes): fixed tunables, no Rng, no clock, so both co-op machines draw the same skyline. The kit pipeline's Blender heroes
    /// may replace these shapes later; the plain view never waits on art.</summary>
    public static partial class FoundryHeroes
    {
        /// <summary>The A/B switch in code (tests; `look heroes on|off` is LookProfile.Heroes). Off: no hero mounts.</summary>
        public static bool On = true;
        /// <summary>Plan item 5's web gate: false folds the Sodium lamps into the F submesh as plain vertex colour on WebGL (one submesh, 3
        /// draws). The verifier flips it if the landmarks plus 6 pass 12 draws on web.</summary>
        public static bool GlowOnWeb = true;

        // ---- where and how big (world metres; x east, z north; heights over the street top, world y Ground)
        /// <summary>The street top (world y; FoundryLandmarks.G) and how far every footing sinks under it (no floating base on the skirt).</summary>
        public const float Ground = 1f, Sink = 1f;
        /// <summary>The hero stack: centre (x 102, not the plan's 70: from run x 250 the plan's spot sat 0.1 degrees behind the s12 stack, so
        /// the two read as one; at 102 every run point sees them 3.3 degrees or more apart), height, base and top diameter, its six Ochre bands, two galleries.</summary>
        public const float StackX = 102f, StackZ = 545f, StackH = 150f, StackBaseD = 16f, StackTopD = 10f, StackBandH = 3f, StackBandOut = 0.35f;
        public static readonly float[] StackBandY = { 36f, 58f, 80f, 102f, 124f, 144f };
        public static readonly float[] StackGalleryY = { 66f, 132f };
        public const float StackGalleryOut = 2.5f;
        public const int StackSegs = 16;
        /// <summary>The hero cooling tower: centre, height, base (the basin wall's diameter is TowerBaseD + 2 x 1.5), waist diameter and height,
        /// lip diameter, the raking-leg skirt's height, the shell's thickness.</summary>
        public const float TowerX = 270f, TowerZ = 600f, TowerH = 140f, TowerBaseD = 100f, TowerWaistD = 62f, TowerWaistY = 108f, TowerLipD = 68f, TowerSkirtH = 10f, TowerShellT = 0.6f;
        public const int TowerSegs = 32;
        /// <summary>The south face's pair of risers (2 m pipes, ASSET-089 r2) and the ladder run in the vertical planes x = RiserXs and x = LadderX (scale cues: s13).</summary>
        public static readonly float[] RiserXs = { 262f, 266f };
        public const float LadderX = 274f, RiserD = 2f, RiserY0 = 28f, RiserY1 = 98f;
        /// <summary>The hero pipe run: its strip (z), its span (x, stack foot to the filter box), the trestle deck, pitch and the pipes.</summary>
        /// PipeX0 is the first trestle, under the west elbow (reviewer round 1: the run used to end 11 m south of the stack, open, over 10 m of air).
        public const float PipeZ0 = 520f, PipeZ1 = 528f, PipeX0 = StackX, PipeX1 = 252f, DeckY = 14f, TrestlePitch = 12f, PipeD = 3.5f, LineD = 1.5f;
        /// <summary>The west end: each pipe turns north at its own x (the north pipe first, so they never cross; the line between them) and runs
        /// into the stack's shell to ElbowEndZ, inside its south face (StackZ - StackR(DeckY) is about z 537.3), so the run reads as leaving
        /// the stack. A cross trestle at HeaderZ carries the north legs over the plinth's south edge (z 535).</summary>
        public const float LineZ = 524f, ElbowSouthX = StackX - 2.4f, ElbowNorthX = StackX + 2.4f, ElbowLineX = StackX, ElbowEndZ = 541f, HeaderZ = 532.5f;
        /// <summary>The filter box on legs at the run's east end, under the tower (its body BoxH tall, on BoxLegH legs).</summary>
        public const float BoxX0 = 252f, BoxX1 = 270f, BoxZ0 = 520f, BoxZ1 = 534f, BoxH = 16f, BoxLegH = 4f;

        // ---- the budget (plan item 5)
        public const int MaxTris = 6000, TowerTris = 2400, StackTris = 1200, PipeTris = 2400;
        /// <summary>Every part stands at least this far past the grid's edge (plan item 1).</summary>
        public const float MinPastEdge = 40f;
        /// <summary>Sodium (#ff9a2e, the street fog's lamp glow, HlFogRules.WarmHex), linear, at this HDR level, for the service lamps.</summary>
        public const float LampLevel = 1.6f, LampSize = 1.6f;

        /// <summary>The mass inks the heroes may draw with (K13, K24: no GovRed, no neon on a chimney, tower or pipe).</summary>
        public static readonly byte[] MassInks = { RInk.Stone, RInk.Rust, RInk.Ochre, RInk.Slate };

        /// <summary>The tower shell's radius at height y (a hyperboloid through the waist, fitted to the base just over the skirt).</summary>
        public static float TowerR(float y)
        {
            float a = TowerWaistD * 0.5f, r0 = TowerBaseD * 0.5f - 1.5f;
            float b = (TowerWaistY - TowerSkirtH) / Mathf.Sqrt((r0 / a) * (r0 / a) - 1f);
            float t = (y - TowerWaistY) / b;
            return a * Mathf.Sqrt(1f + t * t);
        }

        /// <summary>The stack's radius at height y (a straight taper).</summary>
        public static float StackR(float y) => Mathf.Lerp(StackBaseD, StackTopD, Mathf.Clamp01(y / StackH)) * 0.5f;

        /// <summary>Each hero's ground footprint (xz rects, x and y = world x and z): the tower's basin wall, the stack's plinth, the pipe run with
        /// its header trestle and filter box. HlOutskirts keeps its cards out of these plus its margin (plan item 1).</summary>
        public static Rect[] Footprints()
        {
            var l = new List<Rect>(SliceAFootprints()); l.AddRange(PlantFootprints()); l.AddRange(CableCorridors());
            l.AddRange(FurnaceFootprints());   // slice C's sight corridor is no keep-out since the fix pass: HlOutskirts caps its cards instead
            l.AddRange(BayFootprints());       // slice D: the far quay east of the water
            l.AddRange(WaterFootprints());     // and the water itself (grow pass): no card stands in the channel
            return l.ToArray();
        }

        /// <summary>Slice A's three footprints (tower, stack, pipe run; the last two touch: the run leaves the stack).</summary>
        public static Rect[] SliceAFootprints()
        {
            float rb = TowerBaseD * 0.5f + 1.5f;
            return new[]
            {
                Rect.MinMaxRect(TowerX - rb, TowerZ - rb, TowerX + rb, TowerZ + rb),
                Rect.MinMaxRect(StackX - 10f, StackZ - 10f, StackX + 10f, StackZ + 10f),
                Rect.MinMaxRect(PipeX0 - 3.5f, PipeZ0, BoxX1 + 0.4f, Mathf.Max(BoxZ1 + 0.4f, HeaderZ + 1.2f)),
            };
        }

        /// <summary>The ground x of each trestle (every TrestlePitch from PipeX0, the last short of the filter box).</summary>
        public static List<float> TrestleXs()
        {
            var l = new List<float>();
            for (float x = PipeX0; x < PipeX1 - 4f; x += TrestlePitch) l.Add(x);
            return l;
        }

        /// <summary>The top of a hero (world point): the tower's lip centre, the stack's mouth, the run's deck middle.</summary>
        public static Vector3 Top(HeroPart p) =>
            p >= HeroPart.Water ? WaterTop() : p >= HeroPart.AssemblyBay ? BayTop(p) : p >= HeroPart.Furnace ? FurnaceTop(p) : p >= HeroPart.PlantTowerA ? PlantTop(p) : p == HeroPart.Tower ? new Vector3(TowerX, Ground + TowerH, TowerZ) : p == HeroPart.Stack ? new Vector3(StackX, Ground + StackH, StackZ)
            : new Vector3((PipeX0 + PipeX1) * 0.5f, Ground + DeckY + PipeD, (PipeZ0 + PipeZ1) * 0.5f);

        /// <summary>Builds the merged hero mesh data. colour(ink, tone, x) is the kit's vertex colour of a role (DistrictView.KitColour); lamp
        /// the Sodium glow vertex; glowSub false puts the lamps on the set list (the web gate).</summary>
        /// worksPalette (kr0 2026-11-23, "Soot rust and gunmetal", the tech-artist's option B): the blast furnace works take their own colours
        /// by role (WorksRole) instead of the kit's district map; off, the works use colour() as before (tests and pins built without it).
        public static HeroMesh Build(System.Func<byte, int, float, Color32> colour, Color32 lamp, bool glowSub, Vector2 uv, Vector2 glowUv, bool worksPalette = false)
        {
            var m = new HeroMesh(colour, lamp, glowSub, uv, glowUv) { WorksPalette = worksPalette };
            m.Begin(HeroPart.Tower); Tower(m); m.End();
            m.Begin(HeroPart.Stack); Stack(m); m.End();
            m.Begin(HeroPart.PipeRun); PipeRun(m); m.End();
            Plant(m);
            Furnace(m);
            Bay(m);
            m.Begin(HeroPart.Water); Water(m); m.End();
            return m;
        }

        // ---------------------------------------------------------------- the cooling tower (ref-2: hyperbolic shell, lattice skirt, ladder line)

        static readonly float[] TowerRingY = { TowerSkirtH, 22f, 36f, 52f, RingA0, RingA1, 68f, 84f, 98f, TowerWaistY, RingB1, 118f, 128f, 136f };
        static readonly float[] LadderY = { TowerSkirtH, 22f, 36f, 52f, 68f, 84f, 98f, TowerWaistY, 118f, 128f, 136f };
        public const float LipY0 = 136f;
        public const int LipLamps = 8;
        /// <summary>The two thin Slate rings on the shell (ASSET-089: at 42 and 78 percent of the height; the second sits on the waist).</summary>
        public const float RingA0 = 58f, RingA1 = 60.5f, RingB0 = TowerWaistY, RingB1 = 110.5f;

        // ---- form (fix pass 2026-11-21, tech-artist: by day the tower read flat grey, the Foundry day key's shadow tint is 0.86). Baked into
        // the vertex colour on the existing F material, no new material or triangle: the shell's quads facing away from the key (HlRunner's
        // directional light, Euler 50, -38) take ShadowShade, a hard ink step on segment lines; grime streaks run down from the lip on a fixed
        // pattern of segments (GrimeShade at their top, fading out at their foot); the foot band darkens toward the skirt; the lit side
        // above the waist takes the light tone, so the top reads paler, as far things do.
        /// <summary>The key light's direction toward the light, flattened to the ground (HlRunner: the directional light at Euler 50, -38).</summary>
        public static readonly Vector2 KeyFlat = KeyOf();
        static Vector2 KeyOf() { var f = -(Quaternion.Euler(50f, -38f, 0f) * Vector3.forward); return new Vector2(f.x, f.z).normalized; }
        /// <summary>The shade on a shell quad facing away from the key (dot with KeyFlat under ShadowDot: about where HlInkLit's own lit band ends
        /// for a wall under a key 50 degrees up), and on a grime streak (linear multipliers).</summary>
        public const float ShadowShade = 0.45f, MidShade = 0.74f, GrimeShade = 0.55f, ShadowDot = 0.15f, MidDot = 0.6f;
        /// <summary>Every shade a hero vertex colour may take over its role tone (the colour-role test reads it).</summary>
        public static readonly float[] Shades = { 1f, ShadowShade, MidShade, GrimeShade, ShadowShade * GrimeShade, MidShade * GrimeShade };
        /// <summary>A role colour (linear vertex colour) at a shade.</summary>
        public static Color32 Shade(Color32 c, float k) =>
            k >= 1f ? c : new Color32((byte)Mathf.RoundToInt(c.r * k), (byte)Mathf.RoundToInt(c.g * k), (byte)Mathf.RoundToInt(c.b * k), c.a);
        /// <summary>Whether a shell segment (its centre angle a, radians, x = cos, z = sin) faces away from the key.</summary>
        public static bool InShadow(float a) => KeyDot(a) < ShadowDot;
        static float KeyDot(float a) => Mathf.Cos(a) * KeyFlat.x + Mathf.Sin(a) * KeyFlat.y;
        /// <summary>The side shade of a shell segment at angle a: the shadow, a mid step (the turn toward the terminator, MidDot), or lit.</summary>
        public static float SideShade(float a) { float d = KeyDot(a); return d < ShadowDot ? ShadowShade : d < MidDot ? MidShade : 1f; }
        /// <summary>How many shell bands a grime streak runs down from the lip on segment j (0: none); a fixed pattern, no Rng.</summary>
        public static int StreakBands(int j) { int k = (j * 7 + 3) % 5; return k == 0 ? 0 : k == 1 ? 2 : k == 2 ? 4 : k == 3 ? 0 : 3; }

        static void Tower(HeroMesh m) => CoolingTower(m, TowerX, TowerZ, 1f, 0, true);

        /// <summary>The cooling tower generator (slice A's tower at s 1; slice B's plant pair at their own centres and scales): every height
        /// and radius of the 140 m tower times s, the grime pattern turned by `streak` segments so two towers never wear the same streaks.
        /// primary: slice A's tower, which also logs its rings (the size tests) and carries the risers from the filter box.</summary>
        static void CoolingTower(HeroMesh m, float cx, float cz, float s, int streak, bool primary)
        {
            float g = Ground, x = cx;
            var stone = m.Col(RInk.Stone, 1, x); var slate = m.Col(RInk.Slate, 1, x); var lipCol = m.Col(RInk.Slate, 2, x);
            // the outer shell, skirt top to the lip
            var rings = new List<Vector2>();
            foreach (float y in TowerRingY) { rings.Add(new Vector2(g + y * s, TowerR(y) * s)); if (primary) m.TowerRings.Add(new Vector2(y, TowerR(y))); }
            var stoneLit = m.Col(RInk.Stone, 2, x); var stoneLow = m.Col(RInk.Stone, 0, x); var ringCol = m.Col(RInk.Slate, 0, x);
            int nb = TowerRingY.Length - 1;
            m.LatheShaded(cx, cz, rings, TowerSegs, (band, seg, upper) =>
            {
                float y0 = TowerRingY[band];
                bool ring = y0 == RingA0 || y0 == RingB0;
                float k = SideShade((seg + 0.5f) * Mathf.PI * 2f / TowerSegs);
                var c = ring ? ringCol : band == 0 ? (upper ? stone : stoneLow) : (k >= 1f && y0 >= TowerWaistY ? stoneLit : stone);
                int st = StreakBands((seg + streak) % TowerSegs), fromTop = nb - 1 - band;   // a streak covers the top st bands, its lowest band fading to nothing
                if (!ring && fromTop < st && (fromTop < st - 1 || upper)) k *= GrimeShade;
                return Shade(c, k);
            });
            // the lip: a Slate band flared out to TowerLipD, its underside step, its top rim back to the inner shell
            float rIn = (TowerR(TowerH) - TowerShellT) * s, rLip = TowerLipD * 0.5f * s, rStep = (TowerR(LipY0) + 0.8f) * s;
            m.Annulus(cx, g + LipY0 * s, cz, TowerR(LipY0) * s, rStep, TowerSegs, lipCol, false);
            m.Lathe(cx, cz, new List<Vector2> { new Vector2(g + LipY0 * s, rStep), new Vector2(g + TowerH * s, rLip) }, TowerSegs, lipCol, false);
            m.Annulus(cx, g + TowerH * s, cz, rIn, rLip, TowerSegs, lipCol, true);
            if (primary) m.TowerRings.Add(new Vector2(TowerH, rLip));
            // the inner shell from the waist up (seen from the jet apex and the high orbit) and a dark floor at the waist
            var inner = new List<Vector2>();
            foreach (float y in new[] { TowerWaistY, 124f, TowerH }) inner.Add(new Vector2(g + y * s, (TowerR(y) - TowerShellT) * s));
            m.Lathe(cx, cz, inner, TowerSegs, m.Col(RInk.Slate, 0, x), true);
            m.Annulus(cx, g + TowerWaistY * s, cz, 0f, (TowerR(TowerWaistY) - TowerShellT) * s, TowerSegs, m.Col(RInk.Slate, 0, x), true);
            // the skirt (ASSET-089 r2 ink: an X lattice): a post at each shell vertex and two crossing braces in each bay between posts
            float rFoot = TowerBaseD * 0.5f * s, rTop = TowerR(TowerSkirtH) * s, da = Mathf.PI * 2f / TowerSegs;
            for (int j = 0; j < TowerSegs; j++)
            {
                float a0 = j * da, a1 = a0 + da;
                Vector3 Foot(float a) => new Vector3(cx + rFoot * Mathf.Cos(a), g - Sink, cz + rFoot * Mathf.Sin(a));
                Vector3 Head(float a) => new Vector3(cx + rTop * Mathf.Cos(a), g + (TowerSkirtH + 0.3f) * s, cz + rTop * Mathf.Sin(a));
                m.Beam(Foot(a0), Head(a0), 1.0f, slate);
                m.Beam(Foot(a0), Head(a1), 0.6f, slate);
                m.Beam(Foot(a1), Head(a0), 0.6f, slate);
            }
            // the skirt's ceiling (the shell's underside, seen between the legs)
            m.Annulus(cx, g + TowerSkirtH * s, cz, 0f, rTop, TowerSegs, m.Col(RInk.Slate, 0, x), false);
            // the basin wall round the skirt
            float rb = rFoot + 1.5f * s;
            m.Lathe(cx, cz, new List<Vector2> { new Vector2(g - Sink, rb), new Vector2(g + 2f, rb) }, TowerSegs, m.Col(RInk.Stone, 0, x), false);
            m.Annulus(cx, g + 2f, cz, rFoot + 0.5f * s, rb, TowerSegs, m.Col(RInk.Stone, 0, x), true);
            // the ladder on the south face (two Ochre rails in the plane x = LadderX, rest landings) and, on slice A's tower, the two Rust
            // risers in x = RiserXs
            var ochre = m.Col(RInk.Ochre, 2, x);
            float lx = cx + (LadderX - TowerX) * s;
            for (int i = 0; i + 1 < LadderY.Length; i++)
            {
                float y0 = LadderY[i], y1 = LadderY[i + 1];
                foreach (float dx in new[] { -0.45f, 0.45f })
                {
                    var p0 = FaceAt(cx, cz, s, lx + dx, y0, 1.0f); var p1 = FaceAt(cx, cz, s, lx + dx, y1, 1.0f);
                    m.Quad(p0 + Vector3.left * 0.14f, p0 + Vector3.right * 0.14f, p1 + Vector3.right * 0.14f, p1 + Vector3.left * 0.14f, Vector3.back, ochre);
                }
            }
            foreach (float y in new[] { 52f, 98f }) { var p = FaceAt(cx, cz, s, lx, y, 1.0f); m.Box(p.x - 1.5f, p.y - 0.3f, p.z - 2f, p.x + 1.5f, p.y, p.z + 0.4f, ochre, true); }
            if (primary)
            {
                var rust = m.Col(RInk.Rust, 0, x);
                foreach (float rx in RiserXs)
                {
                    var riser = new List<Vector3>();
                    for (float y = RiserY0; y <= RiserY1 + 0.1f; y += 14f) riser.Add(FacePoint(rx, y, RiserD * 0.5f + 0.3f));
                    m.Tube(riser, RiserD * 0.5f, 6, rust, false, true);
                }
            }
            // the lip's Sodium service lamps (eight, a beacon ring: at 140 m the lit points give the lip its size at night)
            for (int k = 0; k < LipLamps; k++)
            {
                float a = k * Mathf.PI * 2f / LipLamps + Mathf.PI * 0.125f, r = rLip - 0.6f;
                m.Lamp(new Vector3(cx + r * Mathf.Cos(a), g + TowerH * s, cz + r * Mathf.Sin(a)));
            }
        }

        /// <summary>A point on a tower's south face (centre cx, cz, scale s) in the vertical plane x, `off` metres off the shell, at unit height
        /// y (world height y x s over the street).</summary>
        static Vector3 FaceAt(float cx, float cz, float s, float x, float y, float off)
        {
            float r = TowerR(y) * s + off, dx = x - cx;
            return new Vector3(x, Ground + y * s, cz - Mathf.Sqrt(Mathf.Max(0f, r * r - dx * dx)));
        }

        /// <summary>A point on the tower's south face in the vertical plane x (off the shell by `off` metres), at height y over the street.</summary>
        public static Vector3 FacePoint(float x, float y, float off) => FaceAt(TowerX, TowerZ, 1f, x, y, off);

        // ---------------------------------------------------------------- the stack (ref: banded chimney with platforms)

        static void Stack(HeroMesh m)
        {
            float cx = StackX, cz = StackZ, g = Ground, x = StackX;
            var rust = m.Col(RInk.Rust, 1, x);
            var rings = new List<Vector2>();
            for (int i = 0; i <= 6; i++) { float y = StackH * i / 6f; rings.Add(new Vector2(g + (i == 0 ? -Sink : y), StackR(y))); }
            m.LatheShaded(cx, cz, rings, StackSegs, (band, seg, upper) => Shade(rust, SideShade((seg + 0.5f) * Mathf.PI * 2f / StackSegs)));
            // the mouth: a rim, a short inner wall and a dark floor
            float rt = StackR(StackH), ri = rt - 0.5f;
            m.Annulus(cx, g + StackH, cz, ri, rt, StackSegs, m.Col(RInk.Slate, 1, x), true);
            m.Lathe(cx, cz, new List<Vector2> { new Vector2(g + StackH - 4f, ri), new Vector2(g + StackH, ri) }, StackSegs, m.Col(RInk.Slate, 0, x), true);
            m.Annulus(cx, g + StackH - 4f, cz, 0f, ri, StackSegs, m.Col(RInk.Slate, 0, x), true);
            // six Ochre bands, proud of the shell
            var ochre = m.Col(RInk.Ochre, 2, x);
            foreach (float y in StackBandY)
            {
                float y1 = Mathf.Min(y + StackBandH, StackH - 0.2f), r0 = StackR(y) + StackBandOut, r1 = StackR(y1) + StackBandOut;
                m.Lathe(cx, cz, new List<Vector2> { new Vector2(g + y, r0), new Vector2(g + y1, r1) }, StackSegs, ochre, false);
                m.Annulus(cx, g + y1, cz, StackR(y1), r1, StackSegs, ochre, true);
                m.Annulus(cx, g + y, cz, StackR(y), r0, StackSegs, ochre, false);
            }
            // two galleries (Slate decks with a rail edge) and the ladder line (an Ochre strip on the south face) between them and the ground
            var slate = m.Col(RInk.Slate, 1, x);
            foreach (float y in StackGalleryY)
            {
                float r0 = StackR(y), r1 = r0 + StackGalleryOut;
                m.Annulus(cx, g + y, cz, r0, r1, StackSegs, slate, true);
                m.Annulus(cx, g + y - 0.4f, cz, r0, r1, StackSegs, slate, false);
                m.Lathe(cx, cz, new List<Vector2> { new Vector2(g + y - 0.4f, r1), new Vector2(g + y + 1.1f, r1) }, StackSegs, slate, false);
            }
            for (int i = 0; i < 6; i++)
            {
                float y0 = StackH * i / 6f, y1 = Mathf.Min(StackH * (i + 1) / 6f, StackGalleryY[1]);
                if (y0 >= y1) break;
                foreach (float dx in new[] { -0.4f, 0.4f })
                {
                    var p0 = new Vector3(cx + dx, g + y0, cz - StackR(y0) - 0.6f); var p1 = new Vector3(cx + dx, g + y1, cz - StackR(y1) - 0.6f);
                    m.Quad(p0 + Vector3.left * 0.12f, p0 + Vector3.right * 0.12f, p1 + Vector3.right * 0.12f, p1 + Vector3.left * 0.12f, Vector3.back, ochre);
                }
            }
            // the plinth
            m.Box(cx - 10f, g - Sink, cz - 10f, cx + 10f, g + 3f, cz + 10f, m.Col(RInk.Stone, 0, x), false);
            // Sodium service lamps: four at the mouth, two on the upper gallery
            for (int k = 0; k < 4; k++) { float a = k * Mathf.PI * 0.5f; m.Lamp(new Vector3(cx + (rt + 0.4f) * Mathf.Cos(a), g + StackH - 1f, cz + (rt + 0.4f) * Mathf.Sin(a))); }
            float rg = StackR(StackGalleryY[1]) + StackGalleryOut - 0.8f;
            m.Lamp(new Vector3(cx + rg, g + StackGalleryY[1] + 0.2f, cz)); m.Lamp(new Vector3(cx - rg, g + StackGalleryY[1] + 0.2f, cz));
        }

        // ---------------------------------------------------------------- the pipe run (ref-3: double pipe on trestles with ring bands, a filter box on legs)

        static void PipeRun(HeroMesh m)
        {
            float g = Ground, xm = (PipeX0 + PipeX1) * 0.5f;
            var slate = m.Col(RInk.Slate, 0, xm); var rust = m.Col(RInk.Rust, 1, xm); var ochre = m.Col(RInk.Ochre, 1, xm);
            float zl0 = PipeZ0 + 0.5f, zl1 = PipeZ1 - 0.5f, deck = g + DeckY, lw = 0.8f;
            var xs = TrestleXs(); int k = 0;
            foreach (float tx in xs)
            {
                m.TrestleX.Add(tx);
                m.Box(tx - lw * 0.5f, g - Sink, zl0 - lw * 0.5f, tx + lw * 0.5f, deck - 0.8f, zl0 + lw * 0.5f, slate, false, false);
                m.Box(tx - lw * 0.5f, g - Sink, zl1 - lw * 0.5f, tx + lw * 0.5f, deck - 0.8f, zl1 + lw * 0.5f, slate, false, false);
                m.Box(tx - 1.2f, deck - 0.8f, PipeZ0, tx + 1.2f, deck, PipeZ1, slate, true);                       // the cap beam
                m.Beam(new Vector3(tx, g + 0.5f, zl0), new Vector3(tx, deck - 1.2f, zl1), 0.45f, slate);            // the brace
                m.Box(tx + 0.7f, deck, LineZ - 0.2f, tx + 1.1f, deck + PipeD + 0.2f, LineZ + 0.2f, slate, false);   // the line's post, beside the bands
                if (k % 3 == 1) m.Lamp(new Vector3(tx + 1.2f, deck - 0.8f - FoundryHeroes.LampSize, PipeZ0 + FoundryHeroes.LampSize * 0.5f));   // a Sodium lamp under every third deck
                k++;
            }
            // two stringers under the pipes
            m.Box(PipeX0 - 3.5f, deck - 0.6f, PipeZ0 + 0.6f, BoxX0, deck - 0.1f, PipeZ0 + 1.2f, slate, true);
            m.Box(PipeX0 - 3.5f, deck - 0.6f, PipeZ1 - 1.2f, BoxX0, deck - 0.1f, PipeZ1 - 0.6f, slate, true);
            // the header trestle: a cross frame at HeaderZ (legs east and west of the elbows, south of the plinth) under the north legs
            float hz = HeaderZ;
            m.Box(StackX - 5f - lw * 0.5f, g - Sink, hz - lw * 0.5f, StackX - 5f + lw * 0.5f, deck - 0.8f, hz + lw * 0.5f, slate, false, false);
            m.Box(StackX + 5f - lw * 0.5f, g - Sink, hz - lw * 0.5f, StackX + 5f + lw * 0.5f, deck - 0.8f, hz + lw * 0.5f, slate, false, false);
            m.Box(StackX - 5.6f, deck - 0.8f, hz - 1.2f, StackX + 5.6f, deck, hz + 1.2f, slate, true);
            m.TrestleEnds.Add(new Vector3(StackX, deck, hz));
            // the two 3.5 m pipes from the filter box face west along the deck, each turning north at its elbow into the stack's shell;
            // Ochre ring bands at each trestle; the 1.5 m line on its posts, turning between them
            float r = PipeD * 0.5f, yc = deck + r;
            float zS = PipeZ0 + 0.3f + r, zN = PipeZ1 - 0.3f - r;
            foreach (var (zc, ex) in new[] { (zS, ElbowSouthX), (zN, ElbowNorthX) })
            {
                var run = new List<Vector3> { new Vector3(BoxX0, yc, zc), new Vector3(ex + 2.5f, yc, zc), new Vector3(ex, yc, zc + 2.5f), new Vector3(ex, yc, ElbowEndZ) };
                m.Tube(run, r, 10, rust, false, false);
                m.PipeEnds.Add(run[0]); m.PipeEnds.Add(run[run.Count - 1]);
                foreach (float tx in xs) if (tx > ex + 3f) m.Tube(new List<Vector3> { new Vector3(tx - 0.35f, yc, zc), new Vector3(tx + 0.35f, yc, zc) }, r + 0.25f, 10, ochre, false, false);
            }
            float lr = LineD * 0.5f, ly = deck + PipeD + 0.2f + lr;
            var line = new List<Vector3> { new Vector3(BoxX0, ly, LineZ), new Vector3(ElbowLineX + 1.5f, ly, LineZ), new Vector3(ElbowLineX, ly, LineZ + 1.5f), new Vector3(ElbowLineX, ly, ElbowEndZ) };
            m.Tube(line, lr, 8, rust, false, false);
            m.PipeEnds.Add(line[0]); m.PipeEnds.Add(line[line.Count - 1]);
            // the filter box on four legs, its roof trim, and the riser from its top to the tower's south face (the tower's riser continues it)
            var boxCol = m.Col(RInk.Slate, 1, BoxX0); var trim = m.Col(RInk.Rust, 2, BoxX0);
            float by0 = g + BoxLegH, by1 = by0 + BoxH;
            m.Box(BoxX0, by0, BoxZ0, BoxX1, by1, BoxZ1, boxCol, true, true);
            m.Box(BoxX0 - 0.4f, by1 - 1f, BoxZ0, BoxX1 + 0.4f, by1 + 0.3f, BoxZ1 + 0.4f, trim, true, true);   // no overhang on the south: 40 m holds
            foreach (float lx in new[] { BoxX0 + 1f, BoxX1 - 1f })
                foreach (float lz in new[] { BoxZ0 + 1f, BoxZ1 - 1f })
                    m.Box(lx - 0.6f, g - Sink, lz - 0.6f, lx + 0.6f, by0, lz + 0.6f, slate, false, false);
            foreach (float rx in RiserXs)
            {
                var riser = new List<Vector3> { new Vector3(rx, by1, BoxZ1 - 3f), new Vector3(rx, g + RiserY0, BoxZ1 - 3f), FacePoint(rx, RiserY0, RiserD * 0.5f + 0.3f) };
                m.Tube(riser, RiserD * 0.5f, 6, m.Col(RInk.Rust, 0, BoxX0), false, false);
            }
            m.Lamp(new Vector3(BoxX0 + 1f, by1 + 0.3f, BoxZ0 + 1f)); m.Lamp(new Vector3(BoxX1 - 1f, by1 + 0.3f, BoxZ0 + 1f));
        }
    }

    /// <summary>A site transform (grow pass 2026-11-21): world = To + (design - From) x S, uniform about From on the street, so a slice built
    /// at its design sizes stands grown S times and moved by To - From, every joint inside it kept (a pipe still meets its drum). Heights
    /// scale over the street top (From.y is the street).</summary>
    public readonly struct HeroSite
    {
        public readonly Vector3 From, To; public readonly float S;
        public HeroSite(Vector3 from, Vector3 to, float s) { From = from; To = to; S = s; }
        public static HeroSite None => default;
        public bool IsNone => S == 0f;
        public Vector3 Apply(Vector3 p) => IsNone ? p : To + (p - From) * S;
        /// <summary>A design xz rect (x, y = world x, z) through the site.</summary>
        public Rect Apply(Rect r)
        {
            if (IsNone) return r;
            var a = Apply(new Vector3(r.xMin, From.y, r.yMin)); var b = Apply(new Vector3(r.xMax, From.y, r.yMax));
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.z, b.z), Mathf.Max(a.x, b.x), Mathf.Max(a.z, b.z));
        }
        /// <summary>A design height over the street, through the site.</summary>
        public float H(float h) => IsNone ? h : h * S;
    }

    /// <summary>The merged hero mesh as lists (district space): positions, normals, colours, uvs, the set and glow triangles, and per part
    /// its triangle count and bounds (tests).</summary>
    public sealed class HeroMesh
    {
        public readonly List<Vector3> V = new List<Vector3>(), N = new List<Vector3>();
        public readonly List<Color32> C = new List<Color32>();
        public readonly List<Vector2> Uv = new List<Vector2>();
        public readonly List<int> Set = new List<int>(), Glow = new List<int>();
        public readonly int[] Tris = new int[FoundryHeroes.Parts];
        public readonly Bounds[] PartBounds = new Bounds[FoundryHeroes.Parts];
        public readonly int[] V0 = new int[FoundryHeroes.Parts], V1 = new int[FoundryHeroes.Parts];
        /// <summary>The tower's outer rings (height over the street, radius) and the run's trestle x (the size tests).</summary>
        public readonly List<Vector2> TowerRings = new List<Vector2>();
        public readonly List<float> TrestleX = new List<float>();
        /// <summary>The pipe run's tube end points (each pipe and the line: the filter box end, then the stack end) and the cross trestle's deck
        /// centre under the elbows (the pipe-end tests).</summary>
        public readonly List<Vector3> PipeEnds = new List<Vector3>(), TrestleEnds = new List<Vector3>();
        public int Triangles => (Set.Count + Glow.Count) / 3;

        readonly System.Func<byte, int, float, Color32> colour; readonly Color32 lamp; readonly bool glowSub; readonly Vector2 uv, glowUv;
        int part, t0, vStart;
        HeroSite site = HeroSite.None;

        /// <summary>The site transform End applies to the part being built (grow pass 2026-11-21: slices B and C are drawn at their design
        /// sizes and placed, grown, by their site; HeroSite.None leaves a part as built). Uniform, so the normals hold.</summary>
        public void Site(HeroSite s) => site = s;

        public HeroMesh(System.Func<byte, int, float, Color32> colour, Color32 lamp, bool glowSub, Vector2 uv, Vector2 glowUv)
        { this.colour = colour; this.lamp = lamp; this.glowSub = glowSub; this.uv = uv; this.glowUv = glowUv; }

        public Color32 Col(byte ink, int tone, float x) => colour(ink, tone, x);
        /// <summary>The works' own palette is on (FoundryHeroes.Build's worksPalette).</summary>
        public bool WorksPalette;
        /// <summary>A works colour by role: the role's fixed colour with the works' palette on, else the kit's colour(ink, tone, x).</summary>
        public Color32 Works(WorksRole role, byte ink, int tone, float x) => WorksPalette ? FoundryHeroes.WorksColour(role) : colour(ink, tone, x);

        public void Begin(HeroPart p) { part = (int)p; t0 = Set.Count + Glow.Count; vStart = V.Count; }
        public void End()
        {
            if (!site.IsNone) for (int i = vStart; i < V.Count; i++) V[i] = site.Apply(V[i]);
            Tris[part] = (Set.Count + Glow.Count - t0) / 3; V0[part] = vStart; V1[part] = V.Count;
            var b = new Bounds(V[vStart], Vector3.zero); for (int i = vStart; i < V.Count; i++) b.Encapsulate(V[i]);
            PartBounds[part] = b;
        }

        int Vert(Vector3 p, Vector3 n, Color32 c, bool glow) { V.Add(p); N.Add(n); C.Add(c); Uv.Add(glow ? glowUv : uv); return V.Count - 1; }

        // A triangle wound to face `want` (Unity's front face: cross(b - a, c - a) along the normal); a degenerate one is left out.
        void Tri(int a, int b, int c, Vector3 want, List<int> to)
        {
            var gn = Vector3.Cross(V[b] - V[a], V[c] - V[a]);
            if (gn.sqrMagnitude < 1e-10f) return;
            if (Vector3.Dot(gn, want) < 0f) { to.Add(a); to.Add(c); to.Add(b); } else { to.Add(a); to.Add(b); to.Add(c); }
        }

        void QuadIdx(int a, int b, int c, int d, Vector3 want, List<int> to) { Tri(a, b, c, want, to); Tri(a, c, d, want, to); }

        /// <summary>A flat quad (corners in order round it) facing `facing`.</summary>
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 facing, Color32 col)
        {
            var n = Vector3.Cross(b - a, c - a).normalized; if (Vector3.Dot(n, facing) < 0f) n = -n;
            int i = Vert(a, n, col, false); Vert(b, n, col, false); Vert(c, n, col, false); Vert(d, n, col, false);
            QuadIdx(i, i + 1, i + 2, i + 3, n, Set);
        }

        /// <summary>A surface of revolution round (cx, cz) through rings (world y, radius), smooth, facing out (or in).</summary>
        public void Lathe(float cx, float cz, List<Vector2> rings, int segs, Color32 col, bool inward)
        {
            int b = V.Count, n = rings.Count;
            for (int i = 0; i < n; i++)
            {
                int ia = Mathf.Max(0, i - 1), ib = Mathf.Min(n - 1, i + 1);
                float dy = rings[ib].x - rings[ia].x, dr = rings[ib].y - rings[ia].y, s = dy > 1e-4f ? -dr / dy : 0f;
                for (int j = 0; j < segs; j++)
                {
                    float a = j * Mathf.PI * 2f / segs, co = Mathf.Cos(a), si = Mathf.Sin(a);
                    var nr = new Vector3(co, s, si).normalized; if (inward) nr = -nr;
                    Vert(new Vector3(cx + rings[i].y * co, rings[i].x, cz + rings[i].y * si), nr, col, false);
                }
            }
            for (int i = 0; i + 1 < n; i++)
                for (int j = 0; j < segs; j++)
                {
                    int j1 = (j + 1) % segs, a = b + i * segs + j, b1 = b + i * segs + j1, c = b + (i + 1) * segs + j1, d = b + (i + 1) * segs + j;
                    QuadIdx(a, b1, c, d, N[a] + N[b1] + N[c] + N[d], Set);
                }
        }

        /// <summary>As Lathe, but each quad has its own four vertices (smooth normals kept), so its colour is its own: colour(band, segment,
        /// upper vertex) gives a hard ink step between quads and a fade within one (the shell's shadow side, rings and grime streaks).</summary>
        public void LatheShaded(float cx, float cz, List<Vector2> rings, int segs, System.Func<int, int, bool, Color32> colour)
        {
            int n = rings.Count;
            for (int i = 0; i + 1 < n; i++)
            {
                for (int j = 0; j < segs; j++)
                {
                    int j1 = (j + 1) % segs;
                    Vector3 P(int ri, int sj) { float a = sj * Mathf.PI * 2f / segs; return new Vector3(cx + rings[ri].y * Mathf.Cos(a), rings[ri].x, cz + rings[ri].y * Mathf.Sin(a)); }
                    Vector3 Nrm(int ri, int sj)
                    {
                        int ia = Mathf.Max(0, ri - 1), ib = Mathf.Min(n - 1, ri + 1);
                        float dy = rings[ib].x - rings[ia].x, dr = rings[ib].y - rings[ia].y, s = dy > 1e-4f ? -dr / dy : 0f, a = sj * Mathf.PI * 2f / segs;
                        return new Vector3(Mathf.Cos(a), s, Mathf.Sin(a)).normalized;
                    }
                    Color32 lo = colour(i, j, false), hi = colour(i, j, true);
                    int a0 = Vert(P(i, j), Nrm(i, j), lo, false), b0 = Vert(P(i, j1), Nrm(i, j1), lo, false);
                    int c0 = Vert(P(i + 1, j1), Nrm(i + 1, j1), hi, false), d0 = Vert(P(i + 1, j), Nrm(i + 1, j), hi, false);
                    QuadIdx(a0, b0, c0, d0, N[a0] + N[b0] + N[c0] + N[d0], Set);
                }
            }
        }

        /// <summary>A flat ring at world y between radii r0 and r1 (r0 0: a disc), facing up (or down).</summary>
        public void Annulus(float cx, float y, float cz, float r0, float r1, int segs, Color32 col, bool up)
        {
            var n = up ? Vector3.up : Vector3.down; int b = V.Count;
            if (r0 <= 0f)
            {
                int c = Vert(new Vector3(cx, y, cz), n, col, false);
                for (int j = 0; j < segs; j++) { float a = j * Mathf.PI * 2f / segs; Vert(new Vector3(cx + r1 * Mathf.Cos(a), y, cz + r1 * Mathf.Sin(a)), n, col, false); }
                for (int j = 0; j < segs; j++) Tri(c, b + 1 + j, b + 1 + (j + 1) % segs, n, Set);
                return;
            }
            for (int j = 0; j < segs; j++)
            {
                float a = j * Mathf.PI * 2f / segs, co = Mathf.Cos(a), si = Mathf.Sin(a);
                Vert(new Vector3(cx + r0 * co, y, cz + r0 * si), n, col, false); Vert(new Vector3(cx + r1 * co, y, cz + r1 * si), n, col, false);
            }
            for (int j = 0; j < segs; j++) { int j1 = (j + 1) % segs; QuadIdx(b + 2 * j, b + 2 * j + 1, b + 2 * j1 + 1, b + 2 * j1, n, Set); }
        }

        /// <summary>An axis box with hard normals; bottom false leaves the underside out, top false the lid.</summary>
        public void Box(float x0, float y0, float z0, float x1, float y1, float z1, Color32 col, bool bottom, bool top = true) => BoxTo(x0, y0, z0, x1, y1, z1, col, bottom, top, false);

        void BoxTo(float x0, float y0, float z0, float x1, float y1, float z1, Color32 col, bool bottom, bool top, bool glow)
        {
            var to = glow ? Glow : Set;
            void F(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n)
            {
                int i = Vert(a, n, col, glow); Vert(b, n, col, glow); Vert(c, n, col, glow); Vert(d, n, col, glow);
                QuadIdx(i, i + 1, i + 2, i + 3, n, to);
            }
            F(new Vector3(x0, y0, z0), new Vector3(x1, y0, z0), new Vector3(x1, y1, z0), new Vector3(x0, y1, z0), Vector3.back);
            F(new Vector3(x1, y0, z1), new Vector3(x0, y0, z1), new Vector3(x0, y1, z1), new Vector3(x1, y1, z1), Vector3.forward);
            F(new Vector3(x0, y0, z1), new Vector3(x0, y0, z0), new Vector3(x0, y1, z0), new Vector3(x0, y1, z1), Vector3.left);
            F(new Vector3(x1, y0, z0), new Vector3(x1, y0, z1), new Vector3(x1, y1, z1), new Vector3(x1, y1, z0), Vector3.right);
            if (top) F(new Vector3(x0, y1, z0), new Vector3(x1, y1, z0), new Vector3(x1, y1, z1), new Vector3(x0, y1, z1), Vector3.up);
            if (bottom) F(new Vector3(x0, y0, z1), new Vector3(x1, y0, z1), new Vector3(x1, y0, z0), new Vector3(x0, y0, z0), Vector3.down);
        }

        /// <summary>A square beam of width w from a to b (its four sides; the ends are buried or hidden).</summary>
        public void Beam(Vector3 a, Vector3 b, float w, Color32 col)
        {
            var ax = (b - a).normalized; var u = Vector3.Cross(ax, Mathf.Abs(ax.y) < 0.9f ? Vector3.up : Vector3.right).normalized; var v = Vector3.Cross(ax, u).normalized;
            u *= w * 0.5f; v *= w * 0.5f;
            var c = new[] { u + v, -u + v, -u - v, u - v };
            for (int k = 0; k < 4; k++)
            {
                var p = c[k]; var q = c[(k + 1) % 4]; var n = (p + q).normalized;
                int i = Vert(a + p, n, col, false); Vert(a + q, n, col, false); Vert(b + q, n, col, false); Vert(b + p, n, col, false);
                QuadIdx(i, i + 1, i + 2, i + 3, n, Set);
            }
        }

        /// <summary>A round tube of radius r through the points (smooth sides; caps at the start and end when asked).</summary>
        public void Tube(List<Vector3> pts, float r, int sides, Color32 col, bool cap0, bool cap1)
        {
            int b = V.Count, n = pts.Count;
            Vector3 prevU = Vector3.zero;
            for (int i = 0; i < n; i++)
            {
                var d0 = i > 0 ? (pts[i] - pts[i - 1]).normalized : (pts[1] - pts[0]).normalized;
                var d1 = i + 1 < n ? (pts[i + 1] - pts[i]).normalized : d0;
                var ax = (d0 + d1).normalized; if (ax.sqrMagnitude < 1e-6f) ax = d1;
                var u = i == 0 ? Vector3.Cross(ax, Mathf.Abs(ax.y) < 0.9f ? Vector3.up : Vector3.right).normalized : Vector3.ProjectOnPlane(prevU, ax).normalized;
                var v = Vector3.Cross(ax, u).normalized; prevU = u;
                for (int j = 0; j < sides; j++)
                {
                    float a = j * Mathf.PI * 2f / sides; var dir = u * Mathf.Cos(a) + v * Mathf.Sin(a);
                    Vert(pts[i] + dir * r, dir, col, false);
                }
            }
            for (int i = 0; i + 1 < n; i++)
                for (int j = 0; j < sides; j++)
                {
                    int j1 = (j + 1) % sides, a = b + i * sides + j, b1 = b + i * sides + j1, c = b + (i + 1) * sides + j1, d = b + (i + 1) * sides + j;
                    QuadIdx(a, b1, c, d, N[a] + N[b1] + N[c] + N[d], Set);
                }
            for (int e = 0; e < 2; e++)
            {
                if ((e == 0 && !cap0) || (e == 1 && !cap1)) continue;
                int i = e == 0 ? 0 : n - 1; var nn = e == 0 ? (pts[0] - pts[1]).normalized : (pts[n - 1] - pts[n - 2]).normalized;
                int c0 = Vert(pts[i], nn, col, false), cb = V.Count;
                for (int j = 0; j < sides; j++) Vert(V[b + i * sides + j], nn, col, false);
                for (int j = 0; j < sides; j++) Tri(c0, cb + j, cb + (j + 1) % sides, nn, Set);
            }
        }

        /// <summary>A Sodium service lamp: a small lit box (the glow submesh, or the set list as plain vertex colour under the web gate).</summary>
        public void Lamp(Vector3 p)
        {
            float h = FoundryHeroes.LampSize * 0.5f;
            BoxTo(p.x - h, p.y, p.z - h, p.x + h, p.y + FoundryHeroes.LampSize, p.z + h, lamp, false, true, glowSub);
        }

        /// <summary>A flat lit quad (corners in order round it) facing `facing`, in a glow hue on the shared glow material (the dome's green
        /// slits, the hall's glazing and ribbon); the set list as plain vertex colour under the web gate, as the lamps.</summary>
        public void GlowQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 facing, Color32 col)
        {
            var n = Vector3.Cross(b - a, c - a).normalized; if (Vector3.Dot(n, facing) < 0f) n = -n;
            int i = Vert(a, n, col, glowSub); Vert(b, n, col, glowSub); Vert(c, n, col, glowSub); Vert(d, n, col, glowSub);
            QuadIdx(i, i + 1, i + 2, i + 3, n, glowSub ? Glow : Set);
        }

        /// <summary>A flat triangle facing `facing` (a sawtooth gable).</summary>
        public void Triangle(Vector3 a, Vector3 b, Vector3 c, Vector3 facing, Color32 col)
        {
            var n = Vector3.Cross(b - a, c - a).normalized; if (Vector3.Dot(n, facing) < 0f) n = -n;
            int i = Vert(a, n, col, false); Vert(b, n, col, false); Vert(c, n, col, false);
            Tri(i, i + 1, i + 2, n, Set);
        }
    }
}
