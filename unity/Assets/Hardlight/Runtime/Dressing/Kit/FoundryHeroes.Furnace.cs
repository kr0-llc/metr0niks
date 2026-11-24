using System.Collections.Generic;
using UnityEngine;
using RInk = Hardlight.Gen.Ink;

namespace Hardlight.Runtime.Dressing
{
    /// <summary>Slice C, the blast furnace works past the grid's west edge (BOARD.md "Foundry industrial scale slices B-D plan", item 4;
    /// design/city-planning.md s13 O2, K21, K25; look ASSET-090 r2 ink, key art ASSET-093 r2): the furnace (hearth, bosh, shaft cone, a 70 m
    /// lattice head frame with its decks, uptakes, a stair, a skip bridge down toward the city, a bustle ring, a 20 m cast house with a lit
    /// roof monitor, its tap holes glowing on the west and north faces only), three fat domed stoves in a row to its north with their
    /// inverted-U flues into the hot-blast main and a hot ring under each dome, an 84 m banded chimney to its south-west fed by a downcomer
    /// arc on two support towers, and the gas plant: a dust catcher and two scrubbers to the south, a 4 m gas main on 20 m trestles that runs
    /// north along the works' city side and west to the stoves, and the ore bunkers north of the stoves.
    /// Fix pass (tech-artist, 2026-11-21; kr0: "the industrial part should look and feel huge"; capture set: from every street the works
    /// read as a small far band): under K25 (the objective panel) nothing past the edge stands more than about 10 degrees over the horizon,
    /// so the works grow in width and near-ground bulk, not height: a bigger furnace (hearth 32, bosh 36, a 28 m head frame), a real cast
    /// house, stoves 20 across, the gas plant and the gas main crossing the street ends at 22 m, every tall part moved as close as K25 lets
    /// it from the four west street points (the west road at 260 and 400, the north street's west end, the smelter yard). Night heat (r2):
    /// the cast house monitor and the stoves' hot rings glow in HeatGlow on the existing glow material; the shells carry grime streaks.
    /// Merged into slice A's one mesh on the kit's F and glow materials: no new material, no caster, no collider, no voxel, never hashed
    /// (TDD-D52). Fixed tunables, no Rng.</summary>
    /// <summary>The blast furnace works' colour roles (kr0 2026-11-23, "Soot rust and gunmetal"; FoundryHeroes.WorksColour).</summary>
    public enum WorksRole : byte { SootRust, Hearth, GunmetalDark, GunmetalLight, DomeGrey, Bone }

    public static partial class FoundryHeroes
    {
        /// <summary>The first of slice C's parts in HeroPart order (slices A and B's are below it).</summary>
        public const HeroPart FurnaceFirst = HeroPart.Furnace;

        // ---- the works' site (grow pass, tech-artist 2026-11-21, under the relaxed K25; kr0: "the industrial part must look and feel HUGE").
        // Every size and place below is the design; the works are drawn WorksS times bigger about (WorksFromX, WorksFromZ) on the street,
        // so the furnace, stoves and chimney stand 1.3 times taller while the gas main on the city side stays 40 m or more past the west
        // edge (the anchor is as far east as that allows: the works grow west and both ways along z). Every joint inside holds.
        public const float WorksS = 1.3f, WorksFromX = -130f, WorksFromZ = 400f, WorksToX = -130f, WorksToZ = 400f;
        public static HeroSite WorksSite => new HeroSite(new Vector3(WorksFromX, Ground, WorksFromZ), new Vector3(WorksToX, Ground, WorksToZ), WorksS);
        /// <summary>A design point of the works where it stands (world).</summary>
        public static Vector3 WorksW(Vector3 design) => WorksSite.Apply(design);
        /// <summary>A design xz rect of the works where it stands (world).</summary>
        public static Rect WorksRect(Rect design) => WorksSite.Apply(design);

        // ---- the furnace (hearth 32 across, bosh to 36 at 26 m, shaft cone to 18 at 48, throat to 53), its cast house and head frame
        public const float FurnX = -220f, FurnZ = 405f;
        public const float HearthR = 16f, HearthH = 14f, BoshR = 18f, BoshY = 26f, ShaftTopR = 9f, ShaftTopY = 55f, ThroatR = 7f, ThroatTopY = 60f;   // kr0 2026-11-23 "Taller furnace only": shaft and throat 7 m up (were 48, 53)
        public const int FurnSegs = 20;
        /// <summary>The shell's rings over the street (hearth, bosh, shaft), fine enough for the grime streaks to step on quad lines.</summary>
        public static readonly float[] ShellRingY = { HearthH, 20f, BoshY, 32f, 38f, 43f, ShaftTopY };
        /// <summary>The head frame: four columns FrameHalf off the axis (28 m square, so the columns clear the 36 m bosh), girts and X braces
        /// in three bays, a mid deck at the shaft's top and the top deck at 70 with its rail.</summary>
        public const float FrameHalf = 14f, FrameMidY = 55f, FrameDeckY = 77f,   /* kr0 2026-11-23: the K25 exception, about 14 degrees (were 48, 70) */ FrameColW = 1.4f, FrameBraceW = 0.8f, RailH = 1.2f, DeckOver = 2f;
        public static readonly float[] FrameBayY = { 0f, BoshY, FrameMidY, FrameDeckY };
        /// <summary>The cast house: a 52 x 80 m shed round the hearth, its long casting floor running south toward the chimney, walls CastH;
        /// a roof monitor (CastMonX half-width, CastMonH tall) over the floor's south wing, lit along its sides and south end (HeatGlow);
        /// the tap holes on its west and north faces only.</summary>
        public const float CastWest = 26f, CastEast = 26f, CastSouth = 60f, CastNorth = 20f, CastH = 20f, CastMonX = 7f, CastMonH = 6f, CastMonZ0 = 56f, CastMonZ1 = 22f;
        public const float CastGlowY0 = 1.5f, CastGlowY1 = 4.5f, TapW = 4f, TapH = 3f, TapY = 0.6f;
        public static float CastX0 => FurnX - CastWest;
        public static float CastX1 => FurnX + CastEast;
        public static float CastZ0 => FurnZ - CastSouth;
        public static float CastZ1 => FurnZ + CastNorth;
        public static readonly float[] TapWestZs = { FurnZ - 7f, FurnZ + 7f };
        public const float TapNorthX = FurnX - 6f;
        /// <summary>The bustle ring round the bosh (outside the head frame's columns), fed from the hot-blast main.</summary>
        public const float BustleY = 22f, BustleR = 23f, BustlePipeR = 1.4f;
        /// <summary>The skip bridge: an inclined truss from the head frame's east face (SkipTopY) down east to the ground at SkipFootX, a skip pit there.</summary>
        public const float SkipTopY = 73f,   /* was 66: the deck rose 7 m */ SkipFootX = FurnX + 66f, SkipHalfW = 2.2f, SkipDepth = 3.4f;
        public const int SkipBays = 8;
        /// <summary>The stair: flights zigzag up the head frame's south face from the cast house roof to the mid deck.</summary>
        public const int StairFlights = 5;
        public const float StairW = 1.4f;
        /// <summary>The uptakes meet at UptakeY over the throat, where the downcomer leaves west and arcs down into the chimney's side at
        /// DowncomerInY, held by a support tower at each of SupportTs (reviewer round 1, should fix 6: one tower at 0.7 left about 50 m hanging).</summary>
        public const float UptakeY = 69f,   /* was 62 */ UptakeR = 1.3f, DowncomerR = 1.8f, DowncomerInY = 30f, DowncomerBow = 6f, SupportHalf = 2.2f;
        public static readonly float[] SupportTs = { 0.4f, 0.72f };
        public static readonly float[] FurnBandY = { 30f, 40f };

        // ---- the three stoves (20 across, 50 to the dome top) in a row north of the furnace, their flues and the hot-blast main
        public const float StoveX = -242f, StoveR = 10f, StoveDrumH = 40f, StovePlinthHalf = 11.9f, StovePlinthH = 3f;
        public static float StoveTop => StoveDrumH + StoveR;
        public static readonly float[] StoveZs = { 448f, 472f, 496f };
        public static readonly float[] StoveRingY = { 10f, 20f, 30f, StoveDrumH };
        public static readonly float[] StoveBandY = { 14f, 28f };
        public const int StoveSegs = 16;
        /// <summary>The hot ring under each dome (r2's stoves are hot at night): a band HotRingH tall at the drum's top (2 m: about 3 px at 1080
        /// from the west road, 400 m off), HeatGlow.</summary>
        public const float HotRingY = StoveDrumH - 2.6f, HotRingH = 2f;
        /// <summary>The hot-blast main along z at MainX (3.5 m), on trestles at MainLegZs, its south end dropping into the bustle ring.</summary>
        public const float MainX = FurnX, MainY = 24f, MainR = 1.75f, FlueR = 1.75f, FlueRise = 56f, MainZ1 = 508f;
        /// <summary>Each flue leaves its dome FlueOut east of the stove's axis; its U's apex (centreline) over the gap to the main.</summary>
        public const float FlueOut = 6f;
        public static float FlueApex => FlueRise + (MainX - StoveX - FlueOut) * 0.5f;
        public static readonly float[] MainLegZs = { 436f, 460f, 484f, 504f };

        // ---- the chimney (10 to 6.4 across, 84 tall, Ochre bands every 15 m)
        public const float ChimX = -270f, ChimZ = 350f, ChimH = 84f, ChimBaseD = 10f, ChimTopD = 6.4f, ChimBandEvery = 15f, ChimBandH = 2.5f, ChimPlinthHalf = 8f;
        public const int ChimSegs = 16;
        public static float ChimR(float y) => Mathf.Lerp(ChimBaseD, ChimTopD, Mathf.Clamp01(y / ChimH)) * 0.5f;

        // ---- the gas plant (dust catcher, two scrubbers, the gas main on its trestles, the ore bunkers): the works' near-ground bulk
        /// Grow pass: the catcher and the scrubbers 8 and 11 m lower in design, so grown with the works they stay under the objective panel
        /// straight ahead of the west road at z 260 (they stand on its axis, about 215 m out, on the relaxed K25's capture heading there).
        public const float CatchX = -104f, CatchZ = 270f, CatchR = 8f, CatchLegH = 10f, CatchDrumH = 22f, CatchTopH = 28f;
        public const float ScrubX = -82f, ScrubR = 6.5f, ScrubDrumH = 27f;
        public static readonly float[] ScrubZs = { 248f, 278f };
        public static float ScrubTop => ScrubDrumH + ScrubR;
        /// <summary>The gas main: GasMainR, its centreline GasMainY up, north along x GasMainX from z GasMainZ0, west along z GasMainZ to the
        /// valve house at x GasMainEndX by the north stove; a trestle every GasTrestlePitch metres along each leg.</summary>
        public const float GasMainR = 2f, GasMainY = 22f, GasMainX = -66f, GasMainZ0 = 244f, GasMainZ = 515f, GasMainEndX = -226f, GasTrestlePitch = 24f, GasLegHalf = 2.6f;
        /// <summary>The ore bunkers north of the stoves: a block BunkerH tall with BunkerBins gabled hopper roofs to BunkerRidge.</summary>
        public const float BunkerX0 = -266f, BunkerX1 = -214f, BunkerZ0 = 524f, BunkerZ1 = 548f, BunkerH = 22f, BunkerRidge = 28f;
        public const int BunkerBins = 4;

        // ---- the budget (plan item 7: slice C 5,000; raised to 7,000 in the fix pass for the gas plant, the cast house and the grime rings)
        public const int FurnaceMaxTris = 7000, FurnaceTris = 2500, StovesTris = 1800, ChimneyTris = 700, GasPlantTris = 2000;

        /// <summary>The tap holes' glow: the ladle pits' slag hue (the pits paint Ink.WinWarm; the kit draws it as its furnace amber), always lit.</summary>
        public static Color32 SlagGlow { get { var c = KitMeshes.AmberGlow; c.a = Feel.HlLook.KitAlwaysLit; return c; } }
        /// <summary>The works' heat (fix pass, r2's molten light): the kit amber at HeatLevel, always lit (amber: dimmer by day, full at
        /// night), on the cast house monitor's glazing and the stoves' hot rings only. Not the slag (the tap holes keep their own rule).</summary>
        public const float HeatLevel = 2.4f;
        public static Color32 HeatGlow => KitMeshes.GlowVertex(DistrictView.KitAmber.linear * HeatLevel, Feel.HlLook.KitAlwaysLit);
        /// <summary>The furnace in-play read (Foundry thread 2026-11-23, art/hardlight/playtest/2026-11-23-foundry-furnace): at 300 to 450 m
        /// the monitor's HeatGlow did not read at night, so the cast house monitor burns MonitorBoost times the heat (the glow byte clamps at
        /// the material's gain), and a gas flare stands on the head frame's top deck: a FlareStackH stub and a FlareH flame of two crossed
        /// lit quads (both faces, so it reads from every street), in FlareGlow, white-hot amber. Always lit, like the heat. View only.</summary>
        public const float MonitorBoost = 2.2f, FlareH = 8f, FlareW = 5.5f, FlareStackH = 3f, FlareStackR = 0.7f;   // tech-artist 2026-11-23: was 2.5, 6, 2.6
        public static Color32 MonitorGlow => KitMeshes.GlowVertex(DistrictView.KitAmber.linear * (HeatLevel * MonitorBoost), Feel.HlLook.KitAlwaysLit);
        public static Color32 FlareGlow => KitMeshes.GlowVertex(new Color(1f, 0.74f, 0.36f).linear * KitMeshes.GlowGain, Feel.HlLook.KitAlwaysLit);
        /// <summary>The flare's white-hot core (tech-artist 2026-11-23): an inner crossed pair at FlareCoreW of the width and FlareCoreH of the
        /// height, (1, 0.92, 0.75) sRGB at the glow cap, so the flame outshines the monitor.</summary>
        public static Color32 FlareCoreGlow => KitMeshes.GlowVertex(new Color(1f, 0.92f, 0.75f).linear * KitMeshes.GlowGain, Feel.HlLook.KitAlwaysLit);
        public const float FlareCoreW = 0.45f, FlareCoreH = 0.7f, FlareTaper = 0.5f;

        /// <summary>kr0 2026-11-23, "Soot rust and gunmetal" (the tech-artist's option B, feedback/synthetic/tech-artist/2026-11-23-foundry-
        /// furnace-look.md): the works' own colours, sRGB hex, as linear vertex colour. Soot rust is Rust 40 % into GunmetalDark; the State's
        /// gunmetals, grey and bone from the art bible.</summary>
        public static Color32 WorksColour(WorksRole r) => (Color32)Lin(r switch
        {
            WorksRole.SootRust => "643834", WorksRole.Hearth => "4a2c2a", WorksRole.GunmetalDark => "22232e",
            WorksRole.GunmetalLight => "5c6074", WorksRole.DomeGrey => "8a8f9c", _ => "e8dcc4",
        });
        static Color Lin(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out var c); return c.linear; }

        static void Furnace(HeroMesh m)
        {
            m.Site(WorksSite);   // the works: built at design sizes, drawn grown by their site (grow pass)
            m.Begin(HeroPart.Furnace); FurnaceBody(m); m.End();
            m.Begin(HeroPart.Stoves); Stoves(m); m.End();
            m.Begin(HeroPart.Chimney); Chimney(m); m.End();
            m.Begin(HeroPart.GasPlant); GasPlant(m); m.End();
            m.Site(HeroSite.None);
        }

        /// <summary>Slice C's key points: the head frame's top deck centre, the middle stove's dome top, the chimney's mouth, the near scrubber's top.</summary>
        static Vector3 FurnaceTop(HeroPart p) => p switch
        {
            HeroPart.Furnace => WorksW(new Vector3(FurnX, Ground + FrameDeckY, FurnZ)),
            HeroPart.Stoves => WorksW(new Vector3(StoveX, Ground + StoveTop, StoveZs[1])),
            HeroPart.Chimney => WorksW(new Vector3(ChimX, Ground + ChimH, ChimZ)),
            _ => WorksW(new Vector3(ScrubX, Ground + ScrubTop, ScrubZs[1])),
        };

        /// <summary>The downcomer's centreline (design space; WorksW places it) (a quadratic arc from the uptakes' meeting point over the throat, bowed west out of the head
        /// frame, into the chimney's side at DowncomerInY), DowncomerSegs segments.</summary>
        public const int DowncomerSegs = 12;
        public static List<Vector3> DowncomerPath()
        {
            var p0 = new Vector3(FurnX, Ground + UptakeY, FurnZ);
            var d = new Vector2(FurnX - ChimX, FurnZ - ChimZ).normalized; float rIn = ChimR(DowncomerInY) - 0.4f;
            var p2 = new Vector3(ChimX + d.x * rIn, Ground + DowncomerInY, ChimZ + d.y * rIn);
            var p1 = new Vector3(FurnX - 24f, Ground + UptakeY + DowncomerBow, FurnZ - 6f);
            var l = new List<Vector3>();
            for (int i = 0; i <= DowncomerSegs; i++) { float t = i / (float)DowncomerSegs; l.Add((1 - t) * (1 - t) * p0 + 2 * t * (1 - t) * p1 + t * t * p2); }
            return l;
        }

        /// <summary>A downcomer support tower's centre under the arc at t (xz centre; y the arc's centreline).</summary>
        public static Vector3 SupportAt(float t)
        {
            var l = DowncomerPath(); float f = t * DowncomerSegs; int i = Mathf.Min(DowncomerSegs - 1, Mathf.FloorToInt(f));
            return Vector3.Lerp(l[i], l[i + 1], f - i);
        }

        /// <summary>Whether a downcomer support stands on the cast house's roof (inside its walls) rather than on the ground.</summary>
        public static bool SupportOnRoof(Vector3 s) => s.x > CastX0 + SupportHalf && s.x < CastX1 - SupportHalf && s.z > CastZ0 + SupportHalf && s.z < CastZ1 - SupportHalf;

        /// <summary>Slice C's solid footprints: the furnace with its cast house and the skip pit, the stove row with the main's trestles and the
        /// valve house, the chimney's plinth, each ground-standing downcomer support, the gas cleaning (catcher and scrubbers), the gas main's
        /// two trestle lines, the ore bunkers. The works are one site: these may touch each other (never overlap), and keep 10 m from slices A and B.
        /// World rects (through the works' site); FurnaceFootprintsDesign are the same in design space.</summary>
        public static Rect[] FurnaceFootprints()
        {
            var d = FurnaceFootprintsDesign(); var w = new Rect[d.Length];
            for (int i = 0; i < d.Length; i++) w[i] = WorksRect(d[i]);
            return w;
        }

        /// <summary>Slice C's footprints in design space (before the works' site).</summary>
        public static Rect[] FurnaceFootprintsDesign()
        {
            var l = new List<Rect>
            {
                Rect.MinMaxRect(CastX0, CastZ0, SkipFootX + 4f, CastZ1),
                Rect.MinMaxRect(StoveX - StovePlinthHalf - 0.1f, Mathf.Min(StoveZs[0] - StovePlinthHalf, MainLegZs[0]) - 1f, MainX + 4f, GasMainZ + 5f),
                Rect.MinMaxRect(ChimX - ChimPlinthHalf, ChimZ - ChimPlinthHalf, ChimX + ChimPlinthHalf, ChimZ + ChimPlinthHalf),
            };
            foreach (float t in SupportTs)
            {
                var s = SupportAt(t); if (SupportOnRoof(s)) continue;
                float sh = SupportHalf + 0.8f; l.Add(Rect.MinMaxRect(s.x - sh, s.z - sh, s.x + sh, s.z + sh));
            }
            l.AddRange(GasPlantFootprints());
            return l.ToArray();
        }

        /// <summary>The gas plant's footprints: the gas cleaning (catcher, scrubbers, the main's south end), the main's north leg, its west
        /// leg (to the stove row's footprint), the ore bunkers.</summary>
        public static Rect[] GasPlantFootprints() => new[]
        {
            Rect.MinMaxRect(CatchX - CatchR - 2f, GasMainZ0 - 8f, GasMainX + GasLegHalf + 0.6f, ScrubZs[1] + ScrubR + 7.5f),
            Rect.MinMaxRect(GasMainX - GasLegHalf - 0.6f, ScrubZs[1] + ScrubR + 7.5f, GasMainX + GasLegHalf + 0.6f, GasMainZ + GasLegHalf + 0.6f),
            Rect.MinMaxRect(MainX + 4f, GasMainZ - GasLegHalf - 0.6f, GasMainX - GasLegHalf - 0.6f, GasMainZ + GasLegHalf + 0.6f),
            Rect.MinMaxRect(BunkerX0, BunkerZ0, BunkerX1, BunkerZ1),
        };

        /// <summary>The works' sight corridor (not solid; fix pass: no longer a keep-out): the ground between the grid's west edge and the
        /// works that the lines from the K25 street points cross on their way to the chimney, the head frame and the stoves. HlOutskirts caps
        /// its cards here at CorridorCap (under every such line) instead of clearing them, so the works stand in a yard of low sheds, not on
        /// an empty field.</summary>
        public static Rect[] FurnaceSightCorridors() { var r = WorksRect(Rect.MinMaxRect(-290f, 290f, -40f, 530f)); r.xMax = -MinPastEdge; return new[] { r }; }

        /// <summary>The works' halo (xz): from the west streets every outskirts card in it stands lower than the works (HlOutskirts.WorksHaloCap).</summary>
        public static Rect FurnaceHalo() { var r = WorksRect(Rect.MinMaxRect(-440f, 140f, 20f, 920f)); r.xMax = 20f; return r; }

        // ---------------------------------------------------------------- the furnace (ASSET-090 r2: rust shell, lattice head frame, skip bridge)

        /// <summary>F3 molten glow (`look smog`, HlMoltenGlow): the tap holes as hot faces, where the kit draws them (the two on the west face, the one on the north;
        /// design numbers through the works' site, so they stand on the furnace where it stands). Appends to into; view only, nothing is built here.</summary>
        public static void TapFaces(List<Feel.HotFace> into)
        {
            float g = Ground, wx = CastX0 - 0.1f, nz = CastZ1 + 0.1f, cy = g + TapY + TapH * 0.5f;
            var half = new Vector2(TapW * 0.5f * WorksS, TapH * 0.5f * WorksS);
            foreach (float tz in TapWestZs) into.Add(new Feel.HotFace { Centre = WorksW(new Vector3(wx, cy, tz)), Normal = Vector3.left, Half = half, Exponent = 4f });
            into.Add(new Feel.HotFace { Centre = WorksW(new Vector3(TapNorthX, cy, nz)), Normal = Vector3.forward, Half = half, Exponent = 4f });
        }

        static void FurnaceBody(HeroMesh m)
        {
            float g = Ground, cx = FurnX, cz = FurnZ, x = FurnX;
            var rust = m.Works(WorksRole.SootRust, RInk.Rust, 1, x); var rustLow = m.Works(WorksRole.Hearth, RInk.Rust, 0, x);
            // the shell: hearth, bosh, shaft cone, shaded as the towers (shadow and mid steps), grime streaks down from the throat (the
            // towers' fixed pattern), the hearth band darker
            var rings = new List<Vector2> { new Vector2(g - Sink, HearthR) };
            foreach (float y in ShellRingY) rings.Add(new Vector2(g + y, ShellR(y)));
            int nb = rings.Count - 1;
            m.LatheShaded(cx, cz, rings, FurnSegs, (band, seg, upper) =>
            {
                float k = SideShade((seg + 0.5f) * Mathf.PI * 2f / FurnSegs);
                int st = StreakBands((seg + 3) % FurnSegs), fromTop = nb - 1 - band;
                if (fromTop < st && (fromTop < st - 1 || upper)) k *= GrimeShade;
                return Shade(band == 0 ? rustLow : rust, k);
            });
            // the throat and its cap
            var slate = m.Works(WorksRole.GunmetalDark, RInk.Slate, 1, x); var dark = m.Works(WorksRole.GunmetalDark, RInk.Slate, 0, x);
            m.Lathe(cx, cz, new List<Vector2> { new Vector2(g + ShaftTopY, ThroatR), new Vector2(g + ThroatTopY, ThroatR) }, FurnSegs, slate, false);
            m.Annulus(cx, g + ThroatTopY, cz, 0f, ThroatR, FurnSegs, dark, true);
            // Ochre bands, proud of the shell
            var ochre = m.Col(RInk.Ochre, 2, x);
            foreach (float y in FurnBandY)
            {
                float r = ShellR(y) + 0.35f;
                m.Lathe(cx, cz, new List<Vector2> { new Vector2(g + y, r), new Vector2(g + y + 1.4f, r) }, FurnSegs, ochre, false);
            }
            // the cast house: a shed round the hearth, its casting floor running south; Rust walls, a dark Slate roof and monitor; the monitor's
            // glazing lit (HeatGlow) on its two long sides and its south end; the tap holes on the west and north faces (slag; never toward the city)
            var wall = m.Works(WorksRole.SootRust, RInk.Rust, 0, x); var roof = m.Works(WorksRole.GunmetalDark, RInk.Slate, 0, x);
            m.Box(CastX0, g - Sink, CastZ0, CastX1, g + CastH - 0.6f, CastZ1, wall, false, false);
            m.Box(CastX0 - 0.6f, g + CastH - 0.6f, CastZ0 - 0.6f, CastX1 + 0.6f, g + CastH, CastZ1 + 0.6f, roof, false);
            float mz0 = cz - CastMonZ0, mz1 = cz - CastMonZ1, my0 = g + CastH, my1 = my0 + CastMonH;
            m.Box(cx - CastMonX, my0, mz0, cx + CastMonX, my1, mz1, roof, false);
            m.Box(cx - CastMonX - 1f, my1, mz0 - 1f, cx + CastMonX + 1f, my1 + 0.5f, mz1 + 1f, roof, true);
            var heat = MonitorGlow; float gy0 = my0 + CastGlowY0, gy1 = my0 + CastGlowY1;
            foreach (float s in new[] { -1f, 1f })
            {
                float px = cx + s * (CastMonX + 0.06f);
                m.GlowQuad(new Vector3(px, gy0, mz0 + 1.5f), new Vector3(px, gy0, mz1 - 1.5f), new Vector3(px, gy1, mz1 - 1.5f), new Vector3(px, gy1, mz0 + 1.5f), Vector3.right * s, heat);
            }
            float pz = mz0 - 0.06f;
            m.GlowQuad(new Vector3(cx - CastMonX + 1.5f, gy0, pz), new Vector3(cx + CastMonX - 1.5f, gy0, pz), new Vector3(cx + CastMonX - 1.5f, gy1, pz), new Vector3(cx - CastMonX + 1.5f, gy1, pz), Vector3.back, heat);
            var slag = SlagGlow; float wx = CastX0 - 0.06f, nz = CastZ1 + 0.06f, h = TapW * 0.5f;
            foreach (float tz in TapWestZs)
                m.GlowQuad(new Vector3(wx, g + TapY, tz - h), new Vector3(wx, g + TapY, tz + h), new Vector3(wx, g + TapY + TapH, tz + h), new Vector3(wx, g + TapY + TapH, tz - h), Vector3.left, slag);
            m.GlowQuad(new Vector3(TapNorthX - h, g + TapY, nz), new Vector3(TapNorthX + h, g + TapY, nz), new Vector3(TapNorthX + h, g + TapY + TapH, nz), new Vector3(TapNorthX - h, g + TapY + TapH, nz), Vector3.forward, slag);
            // the head frame: four columns, girts at each bay line, X braces on every face, the mid deck and the top deck with its rail
            float f = FrameHalf, top = g + FrameDeckY;
            var corners = new[] { new Vector2(-f, -f), new Vector2(f, -f), new Vector2(f, f), new Vector2(-f, f) };
            foreach (var c in corners) m.Beam(new Vector3(cx + c.x, g - Sink, cz + c.y), new Vector3(cx + c.x, top, cz + c.y), FrameColW, slate);
            for (int b = 0; b + 1 < FrameBayY.Length; b++)
            {
                float y0 = g + Mathf.Max(FrameBayY[b], CastH), y1 = g + FrameBayY[b + 1];
                for (int k = 0; k < 4; k++)
                {
                    var a = corners[k]; var e = corners[(k + 1) % 4];
                    var a0 = new Vector3(cx + a.x, y0, cz + a.y); var e0 = new Vector3(cx + e.x, y0, cz + e.y);
                    var a1 = new Vector3(cx + a.x, y1, cz + a.y); var e1 = new Vector3(cx + e.x, y1, cz + e.y);
                    m.Beam(a1, e1, FrameBraceW, slate);
                    m.Beam(a0, e1, FrameBraceW, dark); m.Beam(e0, a1, FrameBraceW, dark);
                }
            }
            float dh = f + DeckOver;
            m.Box(cx - dh, g + FrameMidY - 0.6f, cz - dh, cx + dh, g + FrameMidY, cz + dh, dark, true);
            m.Box(cx - dh, top - 0.6f, cz - dh, cx + dh, top, cz + dh, dark, true);
            var rail = new[] { new Vector3(cx - dh, top + RailH, cz - dh), new Vector3(cx + dh, top + RailH, cz - dh), new Vector3(cx + dh, top + RailH, cz + dh), new Vector3(cx - dh, top + RailH, cz + dh) };
            for (int k = 0; k < 4; k++) m.Beam(rail[k], rail[(k + 1) % 4], 0.25f, ochre);
            foreach (var r in rail) m.Beam(new Vector3(r.x, top, r.z), r, 0.25f, ochre);
            // the gas flare on the top deck (furnace read 2026-11-23): a stub, then the flame as two crossed quads, each lit on both faces
            float fx = cx + f * 0.5f, fz = cz - f * 0.5f, fy0 = top + FlareStackH, fy1 = fy0 + FlareH, fw = FlareW * 0.5f;
            m.Tube(new List<Vector3> { new Vector3(fx, top, fz), new Vector3(fx, fy0, fz) }, FlareStackR, 6, m.Works(WorksRole.SootRust, RInk.Rust, 0, x), false, true);
            var flare = FlareGlow;
            foreach (var fc in new[] { Vector3.right, Vector3.forward })
            {
                var side = Vector3.Cross(Vector3.up, fc) * fw;
                var q0 = new Vector3(fx, fy0, fz) - side; var q1 = new Vector3(fx, fy0, fz) + side;
                var q2 = new Vector3(fx, fy1, fz) + side * FlareTaper; var q3 = new Vector3(fx, fy1, fz) - side * FlareTaper;
                m.GlowQuad(q0, q1, q2, q3, fc, flare); m.GlowQuad(q0, q1, q2, q3, -fc, flare);
                // the white-hot core, a hair in front of the outer flame on each face so it draws over it
                var cs = side * FlareCoreW; float cy1 = fy0 + FlareH * FlareCoreH; var nudge = fc * 0.05f;
                var c0 = new Vector3(fx, fy0, fz) - cs; var c1 = new Vector3(fx, fy0, fz) + cs; var c2 = new Vector3(fx, cy1, fz) + cs * FlareTaper; var c3 = new Vector3(fx, cy1, fz) - cs * FlareTaper;
                m.GlowQuad(c0 + nudge, c1 + nudge, c2 + nudge, c3 + nudge, fc, FlareCoreGlow); m.GlowQuad(c0 - nudge, c1 - nudge, c2 - nudge, c3 - nudge, -fc, FlareCoreGlow);
            }
            // the uptakes: two pipes from the throat's rim rising to meet over it at UptakeY
            var rustPipe = m.Works(WorksRole.SootRust, RInk.Rust, 0, x);
            foreach (float s in new[] { -1f, 1f })
                m.Tube(new List<Vector3> { new Vector3(cx + s * (ThroatR - 1.5f), g + ThroatTopY - 0.5f, cz), new Vector3(cx + s * (ThroatR - 1.5f), g + UptakeY - 4f, cz), new Vector3(cx, g + UptakeY, cz) }, UptakeR, 8, rustPipe, false, false);
            // the downcomer arc to the chimney, and its support towers (four legs and two X braces each; the one over the cast house
            // stands on its roof)
            var path = DowncomerPath();
            m.Tube(path, DowncomerR, 10, rust, true, false);
            foreach (float t in SupportTs)
            {
                var sp = SupportAt(t); float sy = sp.y - DowncomerR, sw = SupportHalf, foot = SupportOnRoof(sp) ? g + CastH : g - Sink, brace = Mathf.Max(foot, g);
                var legs = new[] { new Vector2(-sw, -sw), new Vector2(sw, -sw), new Vector2(sw, sw), new Vector2(-sw, sw) };
                foreach (var l in legs) m.Beam(new Vector3(sp.x + l.x, foot, sp.z + l.y), new Vector3(sp.x + l.x * 0.5f, sy, sp.z + l.y * 0.5f), 0.8f, slate);
                m.Beam(new Vector3(sp.x - sw, brace, sp.z - sw), new Vector3(sp.x + sw * 0.5f, sy - 2f, sp.z + sw * 0.5f), 0.5f, dark);
                m.Beam(new Vector3(sp.x + sw, brace, sp.z - sw), new Vector3(sp.x - sw * 0.5f, sy - 2f, sp.z + sw * 0.5f), 0.5f, dark);
            }
            // the bustle ring round the bosh, at BustleY
            var ring = new List<Vector3>();
            for (int j = 0; j <= 16; j++) { float a = j * Mathf.PI * 2f / 16f; ring.Add(new Vector3(cx + BustleR * Mathf.Cos(a), g + BustleY, cz + BustleR * Mathf.Sin(a))); }
            m.Tube(ring, BustlePipeR, 6, rustPipe, false, false);
            // the skip bridge: two side trusses (bottom and top chords, verticals, diagonals) from the head frame's east face to the skip pit
            var b0 = new Vector3(cx + f, g + SkipTopY, cz); var b1 = new Vector3(SkipFootX, g, cz);
            var along = (b1 - b0).normalized; var upN = Vector3.Cross(along, Vector3.forward).normalized; if (upN.y < 0f) upN = -upN;
            foreach (float s in new[] { -SkipHalfW, SkipHalfW })
            {
                var o = Vector3.forward * s; var t0 = b0 + o + upN * SkipDepth; var t1 = b1 + o + upN * SkipDepth;
                m.Beam(b0 + o, b1 + o, 0.8f, slate); m.Beam(t0, t1, 0.7f, slate);
                for (int i = 0; i <= SkipBays; i++)
                {
                    float t = i / (float)SkipBays; var lo = Vector3.Lerp(b0, b1, t) + o; var hi = lo + upN * SkipDepth;
                    m.Beam(lo, hi, 0.45f, dark);
                    if (i < SkipBays) { var lo1 = Vector3.Lerp(b0, b1, (i + 1) / (float)SkipBays) + o; m.Beam(hi, lo1, 0.45f, dark); }
                }
            }
            for (int i = 0; i <= SkipBays; i += 2) { var p = Vector3.Lerp(b0, b1, i / (float)SkipBays); m.Beam(p - Vector3.forward * SkipHalfW, p + Vector3.forward * SkipHalfW, 0.45f, dark); }
            m.Box(SkipFootX - 6f, g - Sink, cz - 6f, SkipFootX + 4f, g + 5f, cz + 6f, m.Col(RInk.Stone, 0, x), false);   // the skip pit's head house
            // the stair: flights zigzag up the south face, outside the columns, from the cast house roof to the mid deck, with landings
            float sz = cz - f - 2.2f, sx0 = cx - f + 1.5f, sx1 = cx + f - 1.5f, rise = (FrameMidY - CastH) / StairFlights;
            var stair = m.Col(RInk.Ochre, 1, x);
            for (int i = 0; i < StairFlights; i++)
            {
                float y0 = g + CastH + i * rise, y1 = y0 + rise; bool east = i % 2 == 0;
                m.Beam(new Vector3(east ? sx0 : sx1, y0, sz), new Vector3(east ? sx1 : sx0, y1, sz), StairW, stair);
                float lx = east ? sx1 : sx0;
                m.Box(lx - 1.2f, y1 - 0.3f, sz - 1f, lx + 1.2f, y1, sz + 1f, stair, true);
            }
            // Sodium service lamps: the top deck's four corners, two on the mid deck, one at the skip pit, two on the cast house's east eave
            foreach (var c in corners) m.Lamp(new Vector3(cx + c.x * 1.1f, top, cz + c.y * 1.1f));
            m.Lamp(new Vector3(cx + dh - 0.8f, g + FrameMidY, cz)); m.Lamp(new Vector3(cx - dh + 0.8f, g + FrameMidY, cz));
            m.Lamp(new Vector3(SkipFootX - 2f, g + 5f, cz + 7.5f));
            for (int i = 2; i < SkipBays; i += 2) m.Lamp(Vector3.Lerp(b0, b1, i / (float)SkipBays) + upN * (SkipDepth + 0.2f) + Vector3.forward * (SkipHalfW + 0.6f));   // the skip bridge's walkway lamps
            m.Lamp(new Vector3(CastX1 - 1f, g + CastH, cz - 40f)); m.Lamp(new Vector3(CastX1 - 1f, g + CastH, cz - 10f));
        }

        /// <summary>The furnace shell's radius at height y (hearth, bosh, shaft cone).</summary>
        public static float ShellR(float y) =>
            y <= HearthH ? HearthR : y <= BoshY ? Mathf.Lerp(HearthR, BoshR, (y - HearthH) / (BoshY - HearthH)) : Mathf.Lerp(BoshR, ShaftTopR, Mathf.Clamp01((y - BoshY) / (ShaftTopY - BoshY)));

        // ---------------------------------------------------------------- the stoves (fat drums, hemisphere domes, inverted-U flues, the main)

        static void Stoves(HeroMesh m)
        {
            float g = Ground, x = StoveX;
            var steel = m.Works(WorksRole.GunmetalLight, RInk.Slate, 1, x); var steelLit = m.Works(WorksRole.DomeGrey, RInk.Slate, 2, x); var rustBand = m.Works(WorksRole.SootRust, RInk.Rust, 1, x); var streak = m.Works(WorksRole.Hearth, RInk.Rust, 0, x);
            var plinth = m.Col(RInk.Stone, 0, x); var flueCol = m.Works(WorksRole.GunmetalDark, RInk.Slate, 1, x); var mainCol = m.Works(WorksRole.SootRust, RInk.Rust, 1, x); var dark = m.Works(WorksRole.GunmetalDark, RInk.Slate, 0, x);
            var heat = HeatGlow;
            int k = 0;
            foreach (float zc in StoveZs)
            {
                // the drum and the dome, one shaded shell (the dome paler on the lit side), grime streaks down from under the dome
                var rings = new List<Vector2> { new Vector2(g - Sink, StoveR) };
                foreach (float y in StoveRingY) rings.Add(new Vector2(g + y, StoveR));
                int drumBands = rings.Count - 1;
                foreach (int e in new[] { 30, 60, 90 }) { float a = e * Mathf.Deg2Rad; rings.Add(new Vector2(g + StoveDrumH + StoveR * Mathf.Sin(a), e == 90 ? 0f : StoveR * Mathf.Cos(a))); }
                int kk = k;
                m.LatheShaded(StoveX, zc, rings, StoveSegs, (band, seg, upper) =>
                {
                    float sh = SideShade((seg + 0.5f) * Mathf.PI * 2f / StoveSegs);
                    int st = StreakBands((seg + 5 * kk) % StoveSegs), fromTop = drumBands - 1 - band;
                    if (band < drumBands && fromTop < st && (fromTop < st - 1 || upper)) sh *= GrimeShade;
                    return Shade(band >= drumBands && sh >= 1f ? steelLit : steel, sh);
                });
                // two Rust bands, proud of the drum, and the hot ring under the dome (HeatGlow)
                foreach (float y in StoveBandY)
                {
                    float r = StoveR + 0.3f;
                    m.Lathe(StoveX, zc, new List<Vector2> { new Vector2(g + y, r), new Vector2(g + y + 1.4f, r) }, StoveSegs, rustBand, false);
                }
                for (int j = 0; j < StoveSegs; j++)
                {
                    float a0 = j * Mathf.PI * 2f / StoveSegs, a1 = (j + 1) * Mathf.PI * 2f / StoveSegs, rr = StoveR + 0.12f;
                    var p0 = new Vector3(StoveX + rr * Mathf.Cos(a0), g + HotRingY, zc + rr * Mathf.Sin(a0)); var p1 = new Vector3(StoveX + rr * Mathf.Cos(a1), g + HotRingY, zc + rr * Mathf.Sin(a1));
                    var n = new Vector3(Mathf.Cos((a0 + a1) * 0.5f), 0f, Mathf.Sin((a0 + a1) * 0.5f));
                    m.GlowQuad(p0, p1, p1 + Vector3.up * HotRingH, p0 + Vector3.up * HotRingH, n, heat);
                }
                // two rust streaks down from under the dome (a fixed pattern a stove)
                for (int s = 0; s < 2; s++)
                {
                    float a = (40f + 75f * s + 25f * k) * Mathf.Deg2Rad; var n = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); var t = new Vector3(-n.z, 0f, n.x) * 1.4f;
                    var c = new Vector3(StoveX, 0f, zc) + n * (StoveR + 0.08f); float y1 = g + HotRingY - 0.4f, y0 = y1 - (14f + 6f * ((k + s) % 3));
                    m.Quad(c - t + Vector3.up * y0, c + t + Vector3.up * y0, c + t * 0.6f + Vector3.up * y1, c - t * 0.6f + Vector3.up * y1, n, streak);
                }
                // the plinth
                m.Box(StoveX - StovePlinthHalf, g - Sink, zc - StovePlinthHalf, StoveX + StovePlinthHalf, g + StovePlinthH, zc + StovePlinthHalf, plinth, false);
                // the inverted-U flue: up out of the dome's east shoulder, over in a half circle, down into the hot-blast main's top
                float x0 = StoveX + FlueOut, y0f = g + StoveDrumH + Mathf.Sqrt(StoveR * StoveR - FlueOut * FlueOut) - 0.6f, ux = (x0 + MainX) * 0.5f, ur = (MainX - x0) * 0.5f;
                var flue = new List<Vector3> { new Vector3(x0, y0f, zc) };
                for (int i = 0; i <= 8; i++) { float a = Mathf.PI * (1f - i / 8f); flue.Add(new Vector3(ux + ur * Mathf.Cos(a), g + FlueRise + ur * Mathf.Sin(a), zc)); }
                flue.Add(new Vector3(MainX, g + MainY + MainR * 0.5f, zc));
                m.Tube(flue, FlueR, 8, flueCol, false, false);
                // a Sodium lamp on the dome's top and four round the drum's top (at night the lit points give the stoves their size)
                m.Lamp(new Vector3(StoveX, g + StoveTop - 0.3f, zc));
                for (int q = 0; q < 4; q++) { float a = (q + 0.5f) * Mathf.PI * 0.5f; m.Lamp(new Vector3(StoveX + (StoveR + 0.9f) * Mathf.Cos(a), g + StoveBandY[1] + 1.6f, zc + (StoveR + 0.9f) * Mathf.Sin(a))); }
                k++;
            }
            // the hot-blast main along z on its trestles, its south end bending down into the bustle ring's north point
            var main = new List<Vector3> { new Vector3(MainX, g + MainY, MainZ1), new Vector3(MainX, g + MainY, FurnZ + BustleR + 7f), new Vector3(MainX, g + BustleY + 0.5f, FurnZ + BustleR + 1.5f), new Vector3(MainX, g + BustleY, FurnZ + BustleR - 0.4f) };
            m.Tube(main, MainR, 10, mainCol, true, false);
            foreach (float lz in MainLegZs)
            {
                m.Beam(new Vector3(MainX - 1.5f, g - Sink, lz), new Vector3(MainX - 1.5f, g + MainY - MainR, lz), 0.7f, dark);
                m.Beam(new Vector3(MainX + 1.5f, g - Sink, lz), new Vector3(MainX + 1.5f, g + MainY - MainR, lz), 0.7f, dark);
                m.Box(MainX - 2.4f, g + MainY - MainR - 0.6f, lz - 0.5f, MainX + 2.4f, g + MainY - MainR, lz + 0.5f, dark, true);
            }
            // the gas main's valve house by the north stove (the gas plant's main drops into it)
            m.Box(GasMainEndX - 5f, g - Sink, GasMainZ - 5f, GasMainEndX + 5f, g + 10f, GasMainZ + 4f, plinth, false);
        }

        // ---------------------------------------------------------------- the chimney (banded, 84 m, a ladder line on its city face)

        static void Chimney(HeroMesh m)
        {
            float g = Ground, cx = ChimX, cz = ChimZ, x = ChimX;
            var rust = m.Works(WorksRole.SootRust, RInk.Rust, 1, x);
            var rings = new List<Vector2>();
            for (int i = 0; i <= 6; i++) { float y = ChimH * i / 6f; rings.Add(new Vector2(g + (i == 0 ? -Sink : y), ChimR(y))); }
            m.LatheShaded(cx, cz, rings, ChimSegs, (band, seg, upper) =>
            {
                float k = SideShade((seg + 0.5f) * Mathf.PI * 2f / ChimSegs);
                int st = StreakBands((seg + 1) % ChimSegs), fromTop = 5 - band;   // soot down from the mouth
                if (fromTop < st && (fromTop < st - 1 || upper)) k *= GrimeShade;
                return Shade(rust, k);
            });
            // the mouth: a rim, a short inner wall and a dark floor
            float rt = ChimR(ChimH), ri = rt - 0.4f;
            m.Annulus(cx, g + ChimH, cz, ri, rt, ChimSegs, m.Works(WorksRole.GunmetalDark, RInk.Slate, 1, x), true);
            m.Lathe(cx, cz, new List<Vector2> { new Vector2(g + ChimH - 3f, ri), new Vector2(g + ChimH, ri) }, ChimSegs, m.Works(WorksRole.GunmetalDark, RInk.Slate, 0, x), true);
            m.Annulus(cx, g + ChimH - 3f, cz, 0f, ri, ChimSegs, m.Works(WorksRole.GunmetalDark, RInk.Slate, 0, x), true);
            // Ochre bands every ChimBandEvery metres
            var ochre = m.Works(WorksRole.Bone, RInk.Ochre, 2, x);   // the chimney's bands: Bone in the works' palette
            for (float y = ChimBandEvery; y < ChimH - 2f; y += ChimBandEvery)
            {
                float r0 = ChimR(y) + 0.3f, r1 = ChimR(y + ChimBandH) + 0.3f;
                m.Lathe(cx, cz, new List<Vector2> { new Vector2(g + y, r0), new Vector2(g + y + ChimBandH, r1) }, ChimSegs, ochre, false);
                m.Annulus(cx, g + y + ChimBandH, cz, ChimR(y + ChimBandH), r1, ChimSegs, ochre, true);
            }
            // the ladder line on the face toward the city (east): an Ochre pair of rails, the scale cue
            foreach (float dz in new[] { -0.4f, 0.4f })
            {
                var p0 = new Vector3(cx + ChimR(0f) + 0.5f, g, cz + dz); var p1 = new Vector3(cx + ChimR(ChimH - 2f) + 0.5f, g + ChimH - 2f, cz + dz);
                m.Quad(p0 + Vector3.back * 0.12f, p0 + Vector3.forward * 0.12f, p1 + Vector3.forward * 0.12f, p1 + Vector3.back * 0.12f, Vector3.right, ochre);
            }
            // the plinth
            m.Box(cx - ChimPlinthHalf, g - Sink, cz - ChimPlinthHalf, cx + ChimPlinthHalf, g + 3f, cz + ChimPlinthHalf, m.Col(RInk.Stone, 0, x), false);
            // three Sodium lamps just under the mouth
            for (int k = 0; k < 3; k++) { float a = k * Mathf.PI * 2f / 3f; m.Lamp(new Vector3(cx + (rt + 0.5f) * Mathf.Cos(a), g + ChimH - 2.2f, cz + (rt + 0.5f) * Mathf.Sin(a))); }
        }

        // ---------------------------------------------------------------- the gas plant (dust catcher, scrubbers, gas main, ore bunkers)

        static void GasPlant(HeroMesh m)
        {
            float g = Ground, x = ScrubX;
            var steel = m.Works(WorksRole.GunmetalDark, RInk.Slate, 1, x); var steelLit = m.Works(WorksRole.GunmetalLight, RInk.Slate, 2, x); var dark = m.Works(WorksRole.GunmetalDark, RInk.Slate, 0, x);
            var rust = m.Works(WorksRole.SootRust, RInk.Rust, 1, x); var rustLow = m.Works(WorksRole.Hearth, RInk.Rust, 0, x); var ochre = m.Col(RInk.Ochre, 1, x); var stone = m.Col(RInk.Stone, 0, x);
            // the dust catcher: a Rust drum on four legs, a hopper under it, a cone over it to the raw-gas pipe
            float cx = CatchX, cz = CatchZ, cr = CatchR;
            var crings = new List<Vector2> { new Vector2(g + CatchLegH - 4f, 2f), new Vector2(g + CatchLegH, cr), new Vector2(g + 16f, cr), new Vector2(g + CatchDrumH, cr), new Vector2(g + CatchTopH, 1.6f) };
            m.LatheShaded(cx, cz, crings, 16, (band, seg, upper) => Shade(band == 0 ? rustLow : rust, SideShade((seg + 0.5f) * Mathf.PI * 2f / 16)));
            foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f })
                m.Beam(new Vector3(cx + sx * cr * 0.75f, g - Sink, cz + sz * cr * 0.75f), new Vector3(cx + sx * cr * 0.7f, g + CatchLegH + 0.5f, cz + sz * cr * 0.7f), 1f, dark);
            // the two scrubbers: tall Slate drums with domes, grime down from the dome, an Ochre band
            int k = 0;
            foreach (float sz in ScrubZs)
            {
                var r = new List<Vector2> { new Vector2(g - Sink, ScrubR), new Vector2(g + 9f, ScrubR), new Vector2(g + 18f, ScrubR), new Vector2(g + ScrubDrumH, ScrubR) };
                int drum = r.Count - 1;
                foreach (int e in new[] { 35, 70, 90 }) { float a = e * Mathf.Deg2Rad; r.Add(new Vector2(g + ScrubDrumH + ScrubR * Mathf.Sin(a), e == 90 ? 0f : ScrubR * Mathf.Cos(a))); }
                int kk = k;
                m.LatheShaded(ScrubX, sz, r, 16, (band, seg, upper) =>
                {
                    float sh = SideShade((seg + 0.5f) * Mathf.PI * 2f / 16);
                    int st = StreakBands((seg + 7 * kk) % 16), fromTop = drum - 1 - band;
                    if (band < drum && fromTop < st && (fromTop < st - 1 || upper)) sh *= GrimeShade;
                    return Shade(band >= drum && sh >= 1f ? steelLit : steel, sh);
                });
                m.Lathe(ScrubX, sz, new List<Vector2> { new Vector2(g + 21f, ScrubR + 0.3f), new Vector2(g + 22.4f, ScrubR + 0.3f) }, 16, ochre, false);
                // the clean-gas stub east into the gas main's south leg
                m.Tube(new List<Vector3> { new Vector3(ScrubX + ScrubR - 0.8f, g + GasMainY, sz), new Vector3(GasMainX, g + GasMainY, sz) }, 1.2f, 8, rust, false, false);
                m.Lamp(new Vector3(ScrubX, g + ScrubTop - 0.3f, sz));
                k++;
            }
            // the raw-gas pipe from the catcher's top over to the scrubbers' header
            float hz = (ScrubZs[0] + ScrubZs[1]) * 0.5f;
            m.Tube(new List<Vector3> { new Vector3(cx, g + CatchTopH - 1f, cz), new Vector3(cx, g + CatchTopH + 4f, cz - 3f), new Vector3(cx + 8f, g + CatchTopH + 5f, hz), new Vector3(ScrubX, g + CatchTopH + 5f, hz), new Vector3(ScrubX, g + ScrubDrumH - 2f, hz) }, 1.6f, 8, rust, false, false);
            // the gas main: north along x GasMainX on trestles, a bend, west along z GasMainZ to the valve house by the north stove
            float y = g + GasMainY, rb = 6f;
            var mainPts = new List<Vector3>
            {
                new Vector3(GasMainX, y, GasMainZ0), new Vector3(GasMainX, y, GasMainZ - rb), new Vector3(GasMainX - rb * 0.3f, y, GasMainZ - rb * 0.3f),
                new Vector3(GasMainX - rb, y, GasMainZ), new Vector3(GasMainEndX + rb, y, GasMainZ), new Vector3(GasMainEndX, y - 2f, GasMainZ), new Vector3(GasMainEndX, g + 9f, GasMainZ),
            };
            m.Tube(mainPts, GasMainR, 10, rust, true, false);
            // the trestles: two legs, a cap beam and a brace; an Ochre band on the main at every other one; a Sodium lamp under each cap
            int n = 0;
            void Trestle(Vector3 at, bool alongZ)
            {
                var side = alongZ ? Vector3.right : Vector3.forward; float capY = y - GasMainR - 0.3f;
                var l0 = at - side * GasLegHalf; var l1 = at + side * GasLegHalf;
                m.Beam(new Vector3(l0.x, g - Sink, l0.z), new Vector3(l0.x, capY, l0.z), 0.9f, dark);
                m.Beam(new Vector3(l1.x, g - Sink, l1.z), new Vector3(l1.x, capY, l1.z), 0.9f, dark);
                m.Beam(new Vector3(l0.x, capY, l0.z) - side * 0.6f, new Vector3(l1.x, capY, l1.z) + side * 0.6f, 1f, dark);
                m.Beam(new Vector3(l0.x, g + 1f, l0.z), new Vector3(l1.x, capY - 1.5f, l1.z), 0.5f, dark);
                var dir = alongZ ? Vector3.forward : Vector3.right;
                if (n % 2 == 0) m.Tube(new List<Vector3> { new Vector3(at.x, y, at.z) - dir * 0.4f, new Vector3(at.x, y, at.z) + dir * 0.4f }, GasMainR + 0.25f, 8, ochre, false, false);
                m.Lamp(new Vector3(at.x, capY - 2.2f, at.z) + side * (GasLegHalf + 1.2f));   // every trestle: a line of lights along the works' city side
                n++;
            }
            for (float z = GasMainZ0 + 12f; z < GasMainZ - rb - 2f; z += GasTrestlePitch) Trestle(new Vector3(GasMainX, 0f, z), true);
            for (float xx = GasMainX - rb - 10f; xx > GasMainEndX + rb + 4f; xx -= GasTrestlePitch) Trestle(new Vector3(xx, 0f, GasMainZ), false);
            // the ore bunkers north of the stoves: a Rust block, BunkerBins gabled hopper roofs (ridges along z), a Slate trim
            float bx0 = BunkerX0, bx1 = BunkerX1, bz0 = BunkerZ0, bz1 = BunkerZ1, by = g + BunkerH, bw = (bx1 - bx0) / BunkerBins;
            m.Box(bx0, g - Sink, bz0, bx1, by, bz1, rust, false, false);
            m.Box(bx0 - 0.4f, by - 1.2f, bz0 - 0.4f, bx1 + 0.4f, by, bz1 + 0.4f, dark, false, false);
            for (int i = 0; i < BunkerBins; i++)
            {
                float a = bx0 + i * bw, b = a + bw, mid = (a + b) * 0.5f, ry = g + BunkerRidge;
                var w0 = new Vector3(a, by, bz0); var w1 = new Vector3(a, by, bz1); var r0 = new Vector3(mid, ry, bz0); var r1 = new Vector3(mid, ry, bz1);
                var e0 = new Vector3(b, by, bz0); var e1 = new Vector3(b, by, bz1);
                m.Quad(w0, w1, r1, r0, new Vector3(-1f, 1f, 0f), i % 2 == 0 ? steel : dark);
                m.Quad(r0, r1, e1, e0, new Vector3(1f, 1f, 0f), i % 2 == 0 ? dark : steel);
                m.Triangle(w0, r0, e0, Vector3.back, rustLow); m.Triangle(w1, r1, e1, Vector3.forward, rustLow);
            }
            m.Lamp(new Vector3(bx1 - 1f, by, bz0 + 1f)); m.Lamp(new Vector3(bx0 + 1f, by, bz0 + 1f));
            // the catcher's lamp and a stone plinth under the gas cleaning
            m.Lamp(new Vector3(cx, g + CatchTopH - 0.3f, cz + 2f));
            m.Box(CatchX - CatchR - 1.5f, g - Sink, ScrubZs[0] - ScrubR - 3f, ScrubX + ScrubR + 1.5f, g + 1.6f, ScrubZs[1] + ScrubR + 3f, stone, false);
        }
    }
}
