using System.Collections.Generic;
using UnityEngine;
using RInk = Hardlight.Gen.Ink;

namespace Hardlight.Runtime.Dressing
{
    /// <summary>Slice D, the assembly bay across the water east of the grid (BOARD.md "Foundry industrial scale slices B-D plan", item 5;
    /// design/city-planning.md s13 O3, K21, K24, K25 as relaxed 2026-11-21; look ASSET-092 r2 ink, key art ASSET-093 r2): on a far-quay
    /// plinth past the water, a 60 x 120 m bay with stone walls and a gunmetal gable roof, its open front turned toward the quay apron
    /// street, seven frames of 2.5 m columns, trusses and Sodium floods inside; a gantry crane on runway girders at 60 m with an Ochre lattice
    /// bridge, a trolley and a hook carrying the missing chest plate; and, under it, a half-built war machine seven and a half mechs tall facing the
    /// city: two finished legs with State red bands, ball knees and hips, a pelvis, an open torso cage with one chest plate and a row of red
    /// chest lamps, one arm, no head, two scaffold towers. Three flatcars of plates on the far quay.
    /// Placement (implementer, 2026-11-21, after the orchestrator's K25 ruling: "make it feel huge"): the plan's site (x 660-724, z 120-250)
    /// stood straight ahead of Stop 8's truck heading east, so it sat behind the objective panel and had to stay under its bottom edge. The
    /// bay now stands south-east, its axis on the bearing from Stop 8's camera (122.5 degrees), so from the truck heading east it stands
    /// beside the panel, whole in frame, its open front facing the player: the machine framed by the door. K25 fix (tech-artist, 2026-11-23,
    /// on the fixed map, the Convoy route since round 1b): from the apron corner (416, 184), heading east, the front's north eave corner stood
    /// 19 px behind the panel; the bay moved 12 m east and 15 m south along the water (front (693, 29) to (705, 14)), its axis 122.5 to 122
    /// degrees (1.8 off the bearing from Stop 8's camera), and narrowed 64 to 60 m (runways, bridge and hook line in by 2 m), so that corner
    /// clears the panel's columns by about 15 px while Stop 8's 16:10 frame still holds the whole roof (right edge x 0.98).
    /// View only (TDD-D52): merged into
    /// slice A's one mesh on the kit's F and glow materials (the gunmetal and the State red are vertex colours, the chest lamps a vertex hue
    /// on the glow material): no new material, no caster, no collider, no voxel, never hashed. Fixed tunables, no Rng.</summary>
    public static partial class FoundryHeroes
    {
        /// <summary>The first of slice D's parts in HeroPart order (slices A to C's are below it).</summary>
        public const HeroPart BayFirst = HeroPart.AssemblyBay;

        // ---- the bay's frame: the open front's centre (on the plinth), the axis bearing (degrees from north, into the bay), width, length
        /// <summary>The open front's centre (xz) and the axis's bearing: within 2 degrees of the bearing from Stop 8's resting camera, so the
        /// front faces the quay apron street (K25 fix 2026-11-23: see the class summary). U runs into the bay, V to its right (seen from the front, looking in).</summary>
        public const float BayFX = 705f, BayFZ = 14f, BayAxisDeg = 122f;
        public const float BayW = 60f, BayL = 120f, BayEave = 73f, BayRidge = 81f, BayFramePitch = 15f, BayColW = 2.5f, BayDoorH = 62f, BayOver = 2f;
        public const int BayFrames = 9;
        /// <summary>The side walls' girts and the grime line (heights over the street).</summary>
        public static readonly float[] BayGirtY = { 24f, 48f };
        /// <summary>The far quay: an axis-aligned plinth past the water (x 600-640 stays open), top BayQuayTop over the street.</summary>
        public const float BayQuayX0 = 640f, BayQuayX1 = 830f, BayQuayZ0 = -80f, BayQuayZ1 = 110f, BayQuayTop = 1.5f;
        /// <summary>The three flatcars of plates on the far quay (x 646-650), their z centres.</summary>
        public const float CarX = 648f, CarW = 4f, CarL = 20f, CarDeckY = 3.2f;
        public static readonly float[] CarZs = { 48f, 70f, 92f };
        /// <summary>Hazard stripes along the lintel's foot (Ochre and dark Slate), StripeW wide.</summary>
        public const float StripeW = 4f, StripeH = 2f;

        // ---- the gantry crane (runway girders on the columns' inner faces, an Ochre lattice bridge, trolley, hook and the chest plate)
        public const float RunwayH = 65f, RunwayTop = 67.5f, RunwayV = 27.5f, RunwayHalfW = 1f;
        /// <summary>The bridge: two lattice girders CraneGap apart along U, centred mid-bay between frames 2 and 3 (clear of the trusses).</summary>
        public const float CraneU = 37.5f, CraneGap = 6f, CraneChordLo = 68f, CraneChordHi = 71.5f, CraneHalfSpan = 26.5f;
        public const int CranePanels = 8;
        /// <summary>The hook's line (V), the hook block's foot, and the plate it carries (12 x 4 x 5, the machine's missing chest plate).</summary>
        public const float HookV = -21f, HookY = 52f, PlateW = 12f, PlateT = 4f, PlateH = 5f, PlateY0 = 46f;

        // ---- the war machine (about seven and a half mechs tall: 61.6 m over the plinth), centred under the bridge, facing the open front.
        // Drawn at MachineK times a 56 m design (every local size: the plan's 36 m machine grown by the relaxed K25, kr0: "make it feel huge"),
        // so its top stands over the objective panel's bottom-edge line beside the panel from Stop 8.
        public const float MachineU = 40f, MachineK = 1.1f, LegV = 7.5f, ArmV = 14.5f;
        public const float MachineH = 56f * MachineK;
        public static float MachineTop => BayQuayTop + MachineH;
        /// <summary>The scaffold towers (5 x 12 in plan, ScaffoldH tall), right of the arm and behind the plate.</summary>
        public const float ScaffoldH = 52.5f, ScaffoldDeck = 7.5f;

        // ---- the budget (plan item 7: slice D 6,000)
        public const int BayMaxTris = 6000, AssemblyBayTris = 2592, CraneTris = 1000, MachineTris = 2400, WaterTris = 8;   // grow pass: the water's 8 from the bay's unused share

        // ---- the water (grow pass, tech-artist 2026-11-21; owed by slice D): a flat view-only plane over the channel between the grid's
        // east edge (x 600 on the Foundry's 600 x 480 map) and the far quay, from WaterZ0 (past the quay's south end) to the grid's north
        // edge, WaterY over the street (a hair over the skirt, never fighting it; the quay stands 1.5 m over it). The district's own water
        // ink (FoundryGen paints the dock's barge water Indigo) on the kit's F material; no collider, no new material, Foundry only (it
        // mounts with the heroes). Its footprint keeps every outskirts card out of it.
        public const float WaterX0 = 600f, WaterX1 = BayQuayX0, WaterZ0 = -120f, WaterZ1 = 480f, WaterY = 0.06f;
        public const int WaterStrips = 4;
        /// <summary>The water's shade over the ink's dark tone (one of Shades: deep water, not a lit blue floor; the orbit capture read the plain
        /// tone as a saturated stripe). Foundry floor F1 (2026-11-22): the shadow shade under the grime shade, as the dock's in-grid water
        /// (DistrictView.GroundWater) now draws it: the before captures read the 0.45 water as a flat royal-blue band beside the dock.</summary>
        public const float WaterShade = ShadowShade * GrimeShade;
        /// <summary>The water's footprint (world xz): HlOutskirts keeps its cards out of it.</summary>
        public static Rect[] WaterFootprints() => new[] { Rect.MinMaxRect(WaterX0, WaterZ0, WaterX1, WaterZ1) };
        static Vector3 WaterTop() => new Vector3((WaterX0 + WaterX1) * 0.5f, Ground + WaterY, (WaterZ0 + WaterZ1) * 0.5f);

        static void Water(HeroMesh m)
        {
            var c = Shade(m.Col(RInk.Indigo, 0, WaterX0), WaterShade); float y = Ground + WaterY, dz = (WaterZ1 - WaterZ0) / WaterStrips;
            for (int i = 0; i < WaterStrips; i++)
            {
                float z0 = WaterZ0 + i * dz, z1 = z0 + dz;
                m.Quad(new Vector3(WaterX0, y, z0), new Vector3(WaterX0, y, z1), new Vector3(WaterX1, y, z1), new Vector3(WaterX1, y, z0), Vector3.up, c);
            }
        }

        /// <summary>The bay's halo (world xz, grow pass): the harbour east of the water, from the far south ring to the water's north end. From
        /// Stop 8 and the dock its cards stand behind or beside the bay (the capture set: 60-120 m cards east-north-east of Stop 8 dwarfed it),
        /// so they stop at HlOutskirts.BayHaloCap and never out-top it: across the water only the bay stands tall.</summary>
        public static Rect BayHalo() => Rect.MinMaxRect(WaterX0, -440f, 1040f, WaterZ1);

        // ---- the State's colours (K24: GovRed only on the machine): vertex colours on the kit's F material, not district inks
        /// <summary>State gunmetal (DistrictView.LandmarkGunmetal, the Vault ink) at a tone step, linear, as KitColour.</summary>
        public static Color32 Gunmetal(int tone) => Tone(DistrictView.LandmarkGunmetal, tone);
        /// <summary>State red (HlPalette.GovRed, canon) at a tone step: the machine's bands only.</summary>
        public static Color32 StateRed(int tone) => Tone(Feel.HlPalette.GovRed, tone);
        static Color32 Tone(Color c, int tone) { int t = tone < 0 ? 0 : tone > 2 ? 2 : tone; c *= 0.88f + 0.12f * t; c.a = 1f; c = c.linear; c.a = 1f; return c; }
        /// <summary>The chest lamps: GovRed at MachineLampLevel on the glow material, always lit.</summary>
        public const float MachineLampLevel = 2f;
        public static Color32 MachineLampGlow => KitMeshes.GlowVertex(Feel.HlPalette.GovRed.linear * MachineLampLevel, Feel.HlLook.KitAlwaysLit);

        /// <summary>The bay's axis (into the bay) and its right (xz, unit).</summary>
        public static Vector2 BayU => new Vector2(Mathf.Sin(BayAxisDeg * Mathf.Deg2Rad), Mathf.Cos(BayAxisDeg * Mathf.Deg2Rad));
        public static Vector2 BayV => new Vector2(Mathf.Cos(BayAxisDeg * Mathf.Deg2Rad), -Mathf.Sin(BayAxisDeg * Mathf.Deg2Rad));
        /// <summary>A point in the bay's frame (u into the bay from the front, v to the right, h over the street) in world space.</summary>
        public static Vector3 BayP(float u, float v, float h)
        {
            var U = BayU; var V = BayV;
            return new Vector3(BayFX + U.x * u + V.x * v, Ground + h, BayFZ + U.y * u + V.y * v);
        }

        static void Bay(HeroMesh m)
        {
            m.Begin(HeroPart.AssemblyBay); AssemblyBay(m); m.End();
            m.Begin(HeroPart.GantryCrane); GantryCrane(m); m.End();
            m.Begin(HeroPart.WarMachine); WarMachine(m); m.End();
        }

        /// <summary>Slice D's key points: the front gable's ridge, the crane bridge's middle, the machine's chest top (the collar).</summary>
        static Vector3 BayTop(HeroPart p) => p switch
        {
            HeroPart.AssemblyBay => BayP(0f, 0f, BayRidge),
            HeroPart.GantryCrane => BayP(CraneU, 0f, CraneChordHi),
            _ => BayP(MachineU, 0f, MachineTop),
        };

        /// <summary>Slice D's footprint: the far quay (the bay, the crane, the machine and the flatcars all stand on it).</summary>
        public static Rect[] BayFootprints() => new[] { Rect.MinMaxRect(BayQuayX0, BayQuayZ0, BayQuayX1, BayQuayZ1) };

        // ---------------------------------------------------------------- helpers (the bay's own frame: oriented boxes, shaded faces)

        /// <summary>The side shade of a face with this normal under the key (tops lit, undersides in shadow; sides as the tower's segments).</summary>
        static float FaceShade(Vector3 n)
        {
            if (n.y > 0.5f) return 1f;
            if (n.y < -0.5f) return ShadowShade;
            var f = new Vector2(n.x, n.z).normalized; float d = f.x * KeyFlat.x + f.y * KeyFlat.y;
            return d < ShadowDot ? ShadowShade : d < MidDot ? MidShade : 1f;
        }

        /// <summary>A quad in a role colour at its face shade; grime true darkens it by GrimeShade (still one of FoundryHeroes.Shades).</summary>
        static void Face(HeroMesh m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, Color32 col, bool grime = false) =>
            m.Quad(a, b, c, d, n, Shade(col, FaceShade(n) * (grime ? GrimeShade : 1f)));

        static Vector3 Dir(float du, float dv) { var U = BayU; var V = BayV; return new Vector3(U.x * du + V.x * dv, 0f, U.y * du + V.y * dv); }

        /// <summary>An oriented box in the bay's frame (u, v, h ranges), its faces shaded by the key; bottom false leaves the underside out.</summary>
        static void OBox(HeroMesh m, float u0, float u1, float v0, float v1, float h0, float h1, Color32 col, bool bottom = false, bool top = true)
        {
            Face(m, BayP(u0, v0, h0), BayP(u0, v1, h0), BayP(u0, v1, h1), BayP(u0, v0, h1), Dir(-1f, 0f), col);
            Face(m, BayP(u1, v0, h0), BayP(u1, v1, h0), BayP(u1, v1, h1), BayP(u1, v0, h1), Dir(1f, 0f), col);
            Face(m, BayP(u0, v0, h0), BayP(u1, v0, h0), BayP(u1, v0, h1), BayP(u0, v0, h1), Dir(0f, -1f), col);
            Face(m, BayP(u0, v1, h0), BayP(u1, v1, h0), BayP(u1, v1, h1), BayP(u0, v1, h1), Dir(0f, 1f), col);
            if (top) Face(m, BayP(u0, v0, h1), BayP(u1, v0, h1), BayP(u1, v1, h1), BayP(u0, v1, h1), Vector3.up, col);
            if (bottom) Face(m, BayP(u0, v0, h0), BayP(u1, v0, h0), BayP(u1, v1, h0), BayP(u0, v1, h0), Vector3.down, col);
        }

        /// <summary>A two-sided wall panel in the bay's frame (both faces drawn: it is seen from outside and, through the open front, from inside).</summary>
        static void Panel(HeroMesh m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outN, Color32 outCol, Color32 inCol, bool grime = false)
        {
            Face(m, a, b, c, d, outN, outCol, grime);
            m.Quad(a, b, c, d, -outN, Shade(inCol, ShadowShade));
        }

        /// <summary>A ball (low lathe sphere) of radius r at a bay-frame point.</summary>
        static void Ball(HeroMesh m, float u, float v, float h, float r, Color32 col, int segs = 8)
        {
            var c = BayP(u, v, h); var rings = new List<Vector2>();
            foreach (float e in new[] { -90f, -54f, -18f, 18f, 54f, 90f }) rings.Add(new Vector2(c.y + r * Mathf.Sin(e * Mathf.Deg2Rad), Mathf.Max(0.01f, r * Mathf.Cos(e * Mathf.Deg2Rad))));
            m.Lathe(c.x, c.z, rings, segs, col, false);
        }

        // ---------------------------------------------------------------- the bay (ASSET-092 r2: stone walls, lattice columns, gunmetal roof)

        static void AssemblyBay(HeroMesh m)
        {
            float g = Ground, x = BayQuayX1;
            var stone = m.Col(RInk.Stone, 1, x); var stoneLow = m.Col(RInk.Stone, 0, x); var slate = m.Col(RInk.Slate, 1, x); var slateDark = m.Col(RInk.Slate, 0, x);
            var ochre = m.Col(RInk.Ochre, 2, x); var roof = Gunmetal(1); var roofIn = slateDark;
            // the far quay: a plinth past the water, a Slate coping on its two water edges (west and north)
            m.Box(BayQuayX0, g - Sink, BayQuayZ0, BayQuayX1, g + BayQuayTop, BayQuayZ1, stoneLow, false, true);
            m.Box(BayQuayX0, g + BayQuayTop, BayQuayZ0, BayQuayX0 + 1.5f, g + BayQuayTop + 0.5f, BayQuayZ1, slate, false, true);
            m.Box(BayQuayX0 + 1.5f, g + BayQuayTop, BayQuayZ1 - 1.5f, BayQuayX1, g + BayQuayTop + 0.5f, BayQuayZ1, slate, false, true);
            float hw = BayW * 0.5f, cw = BayColW * 0.5f, inV = hw - cw;
            // the columns: a frame every BayFramePitch on both sides, from the plinth to the eave
            for (int k = 0; k < BayFrames; k++)
            {
                float u = k * BayFramePitch;
                foreach (float s in new[] { -1f, 1f }) OBox(m, u - cw, u + cw, s * hw - cw, s * hw + cw, 0f, BayEave, slate);
            }
            // the side walls, bay by bay (two-sided), the upper third grimed on the towers' streak pattern; girts outside
            for (int j = 0; j < BayFrames - 1; j++)
            {
                float u0 = j * BayFramePitch + cw, u1 = (j + 1) * BayFramePitch - cw; float gy = BayGirtY[1];
                bool grime = StreakBands(j) > 0;
                foreach (float s in new[] { -1f, 1f })
                {
                    float v = s * hw; var n = Dir(0f, s);
                    Panel(m, BayP(u0, v, BayQuayTop), BayP(u1, v, BayQuayTop), BayP(u1, v, gy), BayP(u0, v, gy), n, stone, stoneLow);
                    Panel(m, BayP(u0, v, gy), BayP(u1, v, gy), BayP(u1, v, BayEave), BayP(u0, v, BayEave), n, stone, stoneLow, grime);
                }
            }
            foreach (float s in new[] { -1f, 1f })
                foreach (float gy in BayGirtY) OBox(m, 0f, BayL, s * (hw + 0.1f), s * (hw + 0.7f), gy - 0.6f, gy + 0.6f, slateDark);
            // the lattice inside (r2: braced column towers): an X brace in each bay of the inner walls, under the lower girt
            for (int j = 0; j < BayFrames - 1; j++)
            {
                float u0 = j * BayFramePitch + cw, u1 = (j + 1) * BayFramePitch - cw, y0 = BayQuayTop + 1f, y1 = BayGirtY[0];
                foreach (float s in new[] { -1f, 1f })
                {
                    float v = s * (inV - 0.4f);
                    m.Beam(BayP(u0, v, y0), BayP(u1, v, y1), 0.6f, slateDark);
                    m.Beam(BayP(u1, v, y0), BayP(u0, v, y1), 0.6f, slateDark);
                }
            }
            // the back wall and the gables (two-sided)
            Panel(m, BayP(BayL, -hw, BayQuayTop), BayP(BayL, hw, BayQuayTop), BayP(BayL, hw, BayEave), BayP(BayL, -hw, BayEave), Dir(1f, 0f), stone, stoneLow);
            foreach (float u in new[] { 0f, BayL })
            {
                var n = Dir(u > 0f ? 1f : -1f, 0f); var a = BayP(u, -hw, BayEave); var b = BayP(u, hw, BayEave); var c = BayP(u, 0f, BayRidge);
                m.Triangle(a, b, c, n, Shade(stone, FaceShade(n))); m.Triangle(a, b, c, -n, Shade(stoneLow, ShadowShade));
            }
            // the open front's lintel truss over the door and its hazard stripes (Ochre and dark Slate) along the foot
            OBox(m, -1.2f, 1.2f, -hw, hw, BayDoorH, BayEave, stoneLow, true);
            int stripes = Mathf.RoundToInt(BayW / StripeW);
            for (int i = 0; i < stripes; i++)
            {
                float v0 = -hw + i * StripeW, v1 = v0 + StripeW;
                Face(m, BayP(-1.35f, v0, BayDoorH), BayP(-1.35f, v1, BayDoorH), BayP(-1.35f, v1, BayDoorH + StripeH), BayP(-1.35f, v0, BayDoorH + StripeH), Dir(-1f, 0f), i % 2 == 0 ? ochre : slateDark);
            }
            // the roof: two gunmetal slopes over the eaves to the ridge, front and back overhangs, dark undersides; a rib over each frame
            foreach (float s in new[] { -1f, 1f })
            {
                float ve = s * (hw + 1f), ye = BayEave - (BayRidge - BayEave) / hw;   // the slope carried 1 m past the wall
                var a = BayP(-BayOver, ve, ye); var b = BayP(BayL + BayOver, ve, ye); var c = BayP(BayL + BayOver, 0f, BayRidge); var d = BayP(-BayOver, 0f, BayRidge);
                var n = Vector3.Cross(c - b, a - b).normalized; if (n.y < 0f) n = -n;
                m.Quad(a, b, c, d, n, Shade(roof, FaceShade(n)));
                m.Quad(a, b, c, d, -n, Shade(roofIn, ShadowShade));
                for (int k = 0; k < BayFrames; k++)
                {
                    float u = k * BayFramePitch;
                    m.Beam(BayP(u, ve, ye + 0.35f), BayP(u, 0f, BayRidge + 0.35f), 0.8f, slateDark);
                }
            }
            // the trusses inside (seen through the open front): a bottom chord and two struts at each frame
            for (int k = 0; k < BayFrames; k++)
            {
                float u = k * BayFramePitch, yc = BayEave - 1.5f;
                m.Beam(BayP(u, -inV, yc), BayP(u, inV, yc), 1f, slateDark);
                m.Beam(BayP(u, -hw * 0.5f, yc), BayP(u, 0f, BayRidge - 0.6f), 0.7f, slateDark);
                m.Beam(BayP(u, hw * 0.5f, yc), BayP(u, 0f, BayRidge - 0.6f), 0.7f, slateDark);
            }
            // Sodium floods inside: on each inner column at 44 m, and three under the lintel
            for (int k = 1; k < BayFrames - 1; k++)
                foreach (float s in new[] { -1f, 1f }) m.Lamp(BayP(k * BayFramePitch, s * (inV - LampSize), 48f));
            foreach (float v in new[] { -20f, 0f, 20f }) m.Lamp(BayP(2.5f, v, BayDoorH - LampSize - 0.5f));
            // the flatcars on the far quay: rails, a Slate deck on two bogies, a stack of gunmetal plates
            float gq = g + BayQuayTop, rz0 = CarZs[0] - CarL * 0.5f - 4f, rz1 = CarZs[CarZs.Length - 1] + CarL * 0.5f + 4f;
            foreach (float rx in new[] { CarX - 0.9f, CarX + 0.9f }) m.Box(rx - 0.2f, gq, rz0, rx + 0.2f, gq + 0.3f, rz1, slateDark, false, true);
            foreach (float cz in CarZs)
            {
                float z0 = cz - CarL * 0.5f, z1 = cz + CarL * 0.5f, x0 = CarX - CarW * 0.5f, x1 = CarX + CarW * 0.5f;
                m.Box(x0, gq + 1.6f, z0, x1, gq + CarDeckY, z1, slate, true, true);
                foreach (float bz in new[] { z0 + 3f, z1 - 3f }) m.Box(x0 + 0.4f, gq + 0.3f, bz - 1.6f, x1 - 0.4f, gq + 1.6f, bz + 1.6f, slateDark, false, false);
                m.Box(x0 + 0.3f, gq + CarDeckY, z0 + 1.5f, x1 - 0.3f, gq + CarDeckY + 1.4f, z1 - 1.5f, Shade(Gunmetal(1), MidShade), false, true);
            }
        }

        // ---------------------------------------------------------------- the gantry crane (r2: runway, Ochre lattice bridge, hook and load)

        static void GantryCrane(HeroMesh m)
        {
            float x = BayQuayX1;
            var slate = m.Col(RInk.Slate, 1, x); var slateDark = m.Col(RInk.Slate, 0, x); var ochre = m.Col(RInk.Ochre, 1, x); var ochreLit = m.Col(RInk.Ochre, 2, x);
            // the runway girders on the columns' inner faces
            foreach (float s in new[] { -1f, 1f }) OBox(m, 0.5f, BayL - 0.5f, s * (RunwayV - RunwayHalfW), s * (RunwayV + RunwayHalfW), RunwayH, RunwayTop, slate, true);
            // the bridge: two lattice girders (chords, posts, diagonals) across the bay
            foreach (float du in new[] { -CraneGap * 0.5f, CraneGap * 0.5f })
            {
                float u = CraneU + du, w = CraneHalfSpan;
                m.Beam(BayP(u, -w, CraneChordHi), BayP(u, w, CraneChordHi), 0.9f, ochreLit);
                m.Beam(BayP(u, -w, CraneChordLo), BayP(u, w, CraneChordLo), 0.9f, ochre);
                for (int i = 0; i <= CranePanels; i++)
                {
                    float v = -w + 2f * w * i / CranePanels;
                    m.Beam(BayP(u, v, CraneChordLo), BayP(u, v, CraneChordHi), 0.6f, ochre);
                    if (i < CranePanels) { float v1 = -w + 2f * w * (i + 1) / CranePanels; m.Beam(BayP(u, i % 2 == 0 ? v : v1, CraneChordLo), BayP(u, i % 2 == 0 ? v1 : v, CraneChordHi), 0.5f, ochre); }
                }
            }
            // the end trucks on the runways
            foreach (float s in new[] { -1f, 1f }) OBox(m, CraneU - 4.5f, CraneU + 4.5f, s * (RunwayV - 1.6f), s * (RunwayV + 1.2f), RunwayTop, RunwayTop + 3f, ochre, true);
            // a walkway with a rail along the bridge's front girder
            float wu = CraneU - CraneGap * 0.5f - 1.6f;
            OBox(m, wu - 1f, wu + 0.6f, -CraneHalfSpan, CraneHalfSpan, CraneChordLo - 0.4f, CraneChordLo, slate, true);
            m.Beam(BayP(wu - 1f, -CraneHalfSpan, CraneChordLo + 1.1f), BayP(wu - 1f, CraneHalfSpan, CraneChordLo + 1.1f), 0.2f, ochre);
            // the trolley on the bridge over the hook's line, the hoist ropes, the hook block, the slings and the plate it carries
            OBox(m, CraneU - 3.6f, CraneU + 3.6f, HookV - 3f, HookV + 3f, CraneChordHi + 0.45f, CraneChordHi + 2.6f, slateDark, true);
            foreach (float du in new[] { -1f, 1f }) m.Beam(BayP(CraneU + du, HookV, CraneChordHi + 0.45f), BayP(CraneU + du * 0.6f, HookV, HookY + 2.5f), 0.35f, slateDark);
            OBox(m, CraneU - 1.2f, CraneU + 1.2f, HookV - 1.6f, HookV + 1.6f, HookY, HookY + 2.5f, ochre, true);
            float pu0 = CraneU - PlateT * 0.5f, pu1 = CraneU + PlateT * 0.5f, pv0 = HookV - PlateW * 0.5f, pv1 = HookV + PlateW * 0.5f, ph1 = PlateY0 + PlateH;
            foreach (float v in new[] { pv0 + 1.5f, pv1 - 1.5f }) m.Beam(BayP(CraneU, HookV, HookY), BayP(CraneU, v, ph1 + 0.6f), 0.3f, slateDark);
            OBox(m, pu0, pu1, pv0, pv1, PlateY0, ph1, Gunmetal(2), true);
            foreach (float v in new[] { pv0 + 1.5f, pv1 - 1.5f }) OBox(m, CraneU - 0.5f, CraneU + 0.5f, v - 0.5f, v + 0.5f, ph1, ph1 + 0.6f, ochre);
        }

        // ---------------------------------------------------------------- the war machine (r2: half-built, gunmetal, State red bands)

        static void WarMachine(HeroMesh m)
        {
            float x = BayQuayX1, b = BayQuayTop, u = MachineU, K = MachineK;
            var gun = Gunmetal(1); var gunLit = Gunmetal(2); var gunDark = Gunmetal(0); var red = StateRed(1); var ball = Shade(gun, MidShade);
            var slate = m.Col(RInk.Slate, 1, x); var slateDark = m.Col(RInk.Slate, 0, x);
            // the 56 m design in local metres (du along the axis, v across, h over the plinth), drawn at K
            void B(float du0, float du1, float v0, float v1, float h0, float h1, Color32 c) => OBox(m, u + du0 * K, u + du1 * K, v0 * K, v1 * K, b + h0 * K, b + h1 * K, c);
            Vector3 P(float du, float v, float h) => BayP(u + du * K, v * K, b + h * K);
            void Bm(Vector3 p0, Vector3 p1, float w, Color32 c) => m.Beam(p0, p1, w * K, c);
            void Bl(float du, float v, float h, float r) => Ball(m, u + du * K, v * K, b + h * K, r * K, ball);
            foreach (float s in new[] { -1f, 1f })
            {
                float v = s * LegV;
                // the foot and its toe cap (the front is -U, toward the open door)
                B(-9f, 4f, v - 3.5f, v + 3.5f, 0f, 4f, gunDark);
                B(-11f, -9f, v - 3f, v + 3f, 0f, 2.5f, gunDark);
                // the shin, its front guard and two State red bands
                B(-3.2f, 3.2f, v - 3f, v + 3f, 4f, 21f, gun);
                B(-4f, -3.2f, v - 2.4f, v + 2.4f, 6f, 20f, gunLit);
                foreach (float by in new[] { 9f, 15f }) B(-4.3f, 3.5f, v - 3.3f, v + 3.3f, by, by + 2f, red);
                // three toe claws
                foreach (float dv in new[] { -2.2f, 0f, 2.2f }) B(-12.5f, -11f, v + dv - 0.7f, v + dv + 0.7f, 0f, 1.6f, gunDark);
                // the knee and its cap, the thigh and its front plate, the hip ball
                Bl(0f, v, 22.5f, 3.6f);
                B(-4.4f, -3f, v - 2f, v + 2f, 21f, 24.5f, gunLit);
                B(-3.4f, 3.4f, v - 3.4f, v + 3.4f, 25f, 31.5f, gun);
                B(-4.1f, -3.4f, v - 2.8f, v + 2.8f, 25.5f, 30.5f, gunLit);
                Bl(0f, s * 8f, 33.5f, 4f);
            }
            // the pelvis with its red band, the core
            B(-5f, 5f, -12f, 12f, 31f, 38f, gun);
            B(-5.4f, 5.4f, -12.4f, 12.4f, 31f, 32.5f, red);
            B(-3.5f, 3.5f, -4f, 4f, 38f, 41f, gunDark);
            // the open torso cage: four posts, three rings, a diagonal on each side; the reactor block inside
            float cu = 6.5f, cv = 11f; float[] ring = { 40f, 47f, 54f };
            foreach (float su in new[] { -1f, 1f }) foreach (float sv in new[] { -1f, 1f }) Bm(P(su * cu, sv * cv, ring[0]), P(su * cu, sv * cv, ring[2]), 1.2f, gun);
            foreach (float ry in ring)
            {
                Bm(P(-cu, -cv, ry), P(-cu, cv, ry), 1f, gun);
                Bm(P(cu, -cv, ry), P(cu, cv, ry), 1f, gun);
                Bm(P(-cu, -cv, ry), P(cu, -cv, ry), 1f, gun);
                Bm(P(-cu, cv, ry), P(cu, cv, ry), 1f, gun);
            }
            foreach (float sv in new[] { -1f, 1f }) Bm(P(-cu, sv * cv, ring[0]), P(cu, sv * cv, ring[2]), 0.8f, gun);
            B(-2f, 4f, -6f, 6f, 42f, 51f, gunDark);
            // loose cables hanging from the cage's top ring into the open half (half-built)
            foreach (float cv0 in new[] { -9f, -6f, -3.5f })
                m.Tube(new List<Vector3> { P(-cu, cv0, 54f), P(-cu - 0.6f, cv0 + 0.4f, 50f), P(-cu + 0.8f, cv0 + 0.8f, 46.5f) }, 0.35f * K, 5, slateDark, false, false);
            // the arm's hydraulic ram, shoulder to elbow (outboard)
            Bm(P(1.5f, ArmV + 2.9f, 49f), P(0.8f, ArmV + 3.1f, 37.5f), 0.9f, slateDark);
            // the one chest plate (right of the axis, seen from the door) and the lamp bar across the open half; six State red lamps
            B(-cu - 1.1f, -cu + 0.1f, 0.6f, cv + 0.6f, 41f, 53.5f, gunLit);
            B(-cu - 1.1f, -cu + 0.1f, -cv - 0.5f, 0.6f, 46.8f, 48.8f, slateDark);
            var lamp = MachineLampGlow; float lu = -cu - 1.25f;
            foreach (float lv in new[] { -9f, -5.5f, -2f, 2.5f, 6f, 9.5f })
                m.GlowQuad(P(lu, lv - 0.8f, 47.2f), P(lu, lv + 0.8f, 47.2f), P(lu, lv + 0.8f, 48.4f), P(lu, lv - 0.8f, 48.4f), Dir(-1f, 0f), lamp);
            // the shoulders: the right one carries the arm; the left is an empty mount (the plate on the hook goes there next)
            Bl(0f, ArmV, 50.5f, 4f);
            B(-2.8f, 2.8f, -ArmV - 0.5f, -cv - 0.5f, 48f, 53f, gunDark);
            // the arm: upper arm, elbow, forearm with a red band, fist (hanging, a little forward)
            B(-2.6f, 2.6f, ArmV - 2.6f, ArmV + 2.6f, 38f, 47.5f, gun);
            Bl(-0.6f, ArmV, 36.5f, 2.8f);
            B(-4f, 1.6f, ArmV - 2.8f, ArmV + 2.8f, 25f, 35f, gun);
            B(-4.3f, 1.9f, ArmV - 3.1f, ArmV + 3.1f, 29f, 31f, red);
            B(-4.5f, 2f, ArmV - 3.2f, ArmV + 3.2f, 20f, 25f, gunDark);
            // no head: a collar over the open neck
            B(-3f, 3f, -3.5f, 3.5f, 54f, 56f, slateDark);
            // two scaffold towers (5 x 12, in bay metres): right of the arm, and behind the plate on the left
            Scaffold(m, u - 6f, u + 6f, 21.5f, 26.5f, b, slate);
            Scaffold(m, u + 5f, u + 17f, -26.5f, -21.5f, b, slate);
        }

        /// <summary>A scaffold tower in the bay's frame: four posts, a deck every ScaffoldDeck metres, an X brace per level on its outer face.</summary>
        static void Scaffold(HeroMesh m, float u0, float u1, float v0, float v1, float b, Color32 col)
        {
            foreach (float u in new[] { u0, u1 }) foreach (float v in new[] { v0, v1 }) m.Beam(BayP(u, v, b), BayP(u, v, b + ScaffoldH), 0.5f, col);
            float vo = Mathf.Abs(v1) > Mathf.Abs(v0) ? v1 : v0;
            for (float y = ScaffoldDeck; y <= ScaffoldH + 0.01f; y += ScaffoldDeck)
            {
                OBox(m, u0, u1, v0, v1, b + y - 0.3f, b + y, col, true);
                m.Beam(BayP(u0, vo, b + y - ScaffoldDeck), BayP(u1, vo, b + y), 0.3f, col);
                m.Beam(BayP(u1, vo, b + y - ScaffoldDeck), BayP(u0, vo, b + y), 0.3f, col);
            }
        }
    }
}
