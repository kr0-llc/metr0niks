using System.Collections.Generic;
using UnityEngine;
using RInk = Hardlight.Gen.Ink;

namespace Hardlight.Runtime.Dressing
{
    /// <summary>Slice B, the nuclear plant north of the grid (BOARD.md "Foundry industrial scale slices B-D plan", item 3; design/city-planning.md
    /// s13 O1, K24, K25; look ASSET-088 r2 ink): the cooling tower pair (slice A's generator at (180, 760) 140 m and (64, 716) 128 m), the
    /// containment dome with its faint green slits, the sawtooth turbine hall with its pipe bridge to the drum, the switchyard with six
    /// lattice pylons and their sagging cables, and the fence with its closed, unlit gate and Sodium masts. Merged into slice A's one mesh,
    /// on the kit's F and glow materials (the green and the hall's warm glazing are vertex hues on the glow material): no new material, no
    /// caster, no collider, no voxel, never hashed (TDD-D52). Fixed tunables, no Rng.</summary>
    public static partial class FoundryHeroes
    {
        /// <summary>How many hero parts the mesh carries (HeroPart's count).</summary>
        public const int Parts = (int)HeroPart.Fence + 1;
        /// <summary>The first of slice B's parts in HeroPart order (slice A's are below it).</summary>
        public const HeroPart PlantFirst = HeroPart.PlantTowerA;

        // ---- the cooling tower pair (orchestrator ruling 2026-11-21: "second cooling tower pair" is two new towers, beside slice A's)
        /// <summary>Tower A: slice A's tower at the plan's site moved 12 m north (at z 760 its near lip lamps stood 16.03 degrees over the
        /// horizon from the north street's west end at rest, past K25's 16; at 772 they stand at 15.7); tower B: its partner, west of it and 12 m lower, so the pair reads as two from
        /// the north street's west end (side by side, 2 degrees apart at (140, 305)) and never stands behind slice A's tower there.</summary>
        public const float PlantAX = 180f, PlantAZ = 772f, PlantAH = 140f, PlantBX = 64f, PlantBZ = 716f, PlantBH = 128f;

        // ---- the containment dome (52 across, a 44 m drum and a hemisphere, crown 70) and its airlock block
        public const float DomeX = 384f, DomeZ = 560f, DomeR = 26f, DrumH = 44f, DomeBandY = 40f, DomeBandH = 3f, DomeBandOut = 0.4f;
        public const int DomeSegs = 24;
        public static float DomeCrown => DrumH + DomeR;
        public const float AirlockX0 = 376f, AirlockX1 = 392f, AirlockZ0 = 522f, AirlockH = 14f, DoorW = 1.2f, DoorH = 2.2f;
        /// <summary>The green slits: 12 on the drum (y SlitY0..SlitY1), 8 meridians on the dome (from SlitE0 to SlitE1 degrees of elevation).</summary>
        public const float SlitY0 = 14f, SlitY1 = 37f, SlitW = 1.2f, SlitE0 = 6f, SlitE1 = 60f;
        public const int DrumSlits = 12, DomeSlits = 8, DomeRibs = 8;

        // ---- the turbine hall (96 x 40, walls 30, a sawtooth roof of 8 teeth to 36, glazed east) and the pipe bridge to the drum
        public const float HallX0 = 424f, HallX1 = 520f, HallZ0 = 536f, HallZ1 = 576f, HallWallH = 30f, ToothPitch = 12f, ToothRise = 6f;
        public static float HallTop => HallWallH + ToothRise;
        public const float RibbonY0 = 22f, RibbonY1 = 25f, RailDoorX0 = 499f, RailDoorW = 8f, RailDoorH = 14f;
        public const float BridgeY = 20f, BridgePipeD = 2.4f;
        public static readonly float[] BridgeZs = { 553f, 559f };

        // ---- the switchyard (x 432-528, z 600-648): 3 rows of 4 transformers, two 20 m gantries, six 36 m pylons, cables between them only
        public const float YardX0 = 432f, YardX1 = 528f, YardZ0 = 600f, YardZ1 = 648f, TransW = 7f, TransD = 5f, TransH = 6f, GantryH = 20f;
        public static readonly float[] TransXs = { 444f, 468f, 492f, 516f }, TransZs = { 608f, 624f, 640f };
        public const float PylonH = 36f, PylonArmY = 30f, PylonArmHalf = 6f, PylonBaseHalf = 4f, SagK = 0.03f;
        /// <summary>The north line (three pylons) and the east line (three), each fed from its own gantry.</summary>
        public static readonly Vector2[] Pylons = { new Vector2(480, 700), new Vector2(480, 760), new Vector2(480, 820), new Vector2(580, 640), new Vector2(650, 660), new Vector2(720, 680) };
        /// <summary>Each gantry's two cable heads (xz) at GantryH: the north line's, then the east line's.</summary>
        public static readonly Vector2[] GantryNorth = { new Vector2(474, 646), new Vector2(486, 646) }, GantryEast = { new Vector2(526, 618), new Vector2(526, 630) };

        // ---- the fence (a 6 m wall and a 4 m mesh over it), its closed gate on the east lane axis, the Sodium masts inside
        public const float FenceX0 = 336f, FenceX1 = 560f, FenceZ0 = 520f, FenceZ1 = 664f, FenceWallH = 6f, FenceMeshH = 4f, FenceT = 0.8f, PostPitch = 32f;
        public const float GateX0 = 372f, GateX1 = 396f, GateH = 8f, MastH = 16f;
        public static readonly Vector2[] Masts = { new Vector2(344, 528), new Vector2(552, 528), new Vector2(344, 656), new Vector2(552, 656) };

        // ---- the budget (plan item 7, the pair at 2,400 each: B 9,900, A-D 26,900)
        public const int PlantMaxTris = 9900, PlantTowerTris = 2400, DomeTris = 1800, HallTris = 1200, SwitchyardTris = 1600, FenceTris = 400, AllSlicesMaxTris = 26900;
        /// <summary>Each part's triangle cap, in HeroPart order.</summary>
        public static int CapOf(HeroPart p) => p switch
        {
            HeroPart.Tower => TowerTris, HeroPart.Stack => StackTris, HeroPart.PipeRun => PipeTris,
            HeroPart.PlantTowerA or HeroPart.PlantTowerB => PlantTowerTris, HeroPart.Dome => DomeTris, HeroPart.TurbineHall => HallTris,
            HeroPart.Switchyard => SwitchyardTris, _ => FenceTris,
        };

        // ---- the glow hues (K24 as amended, pending kr0: green only in the dome's slits; the hall's glazing and ribbon in the kit's own amber)
        /// <summary>The reactor green (sRGB): hue 135, value 0.5 (60 percent or less), 40 degrees or more off NeonCyan, WinCyan and Holo.</summary>
        public static Color ReactorGreen => Color.HSVToRGB(135f / 360f, 0.7f, 0.5f);
        /// <summary>Its HDR level on the glow material (faint: a vein, not a sign).</summary>
        public const float ReactorLevel = 2f;
        /// <summary>The slits' glow vertex (always lit, not amber: no day dimming, the shader's neon path).</summary>
        public static Color32 ReactorGlow => KitMeshes.GlowVertex(ReactorGreen.linear * ReactorLevel, Feel.HlLook.KitAlwaysLit);
        /// <summary>The hall's sawtooth glazing: the kit's north-light amber (the look pass's warm line per tooth, never one yellow sheet).</summary>
        public static Color32 HallGlazingGlow => KitMeshes.NorthGlow;
        /// <summary>The south window ribbon: the kit's window amber on the night schedule (dim by day, lit at night).</summary>
        public const int HallRibbonRoll = 20;
        public static Color32 HallRibbonGlow { get { var c = KitMeshes.AmberGlow; c.a = Feel.HlLook.KitRollAlpha(HallRibbonRoll); return c; } }

        static void Plant(HeroMesh m)
        {
            m.Begin(HeroPart.PlantTowerA); CoolingTower(m, PlantAX, PlantAZ, PlantAH / TowerH, 11, false); m.End();
            m.Begin(HeroPart.PlantTowerB); CoolingTower(m, PlantBX, PlantBZ, PlantBH / TowerH, 23, false); m.End();
            m.Begin(HeroPart.Dome); Dome(m); m.End();
            m.Begin(HeroPart.TurbineHall); Hall(m); m.End();
            m.Begin(HeroPart.Switchyard); Switchyard(m); m.End();
            m.Begin(HeroPart.Fence); Fence(m); m.End();
        }

        /// <summary>A plant tower's basin radius (its footprint's half side) at scale s.</summary>
        public static float BasinR(float s) => (TowerBaseD * 0.5f + 1.5f) * s;

        /// <summary>Slice B's key points: a plant tower's lip centre, the dome's crown, the hall's south-west tooth top, the switchyard's north
        /// gantry head, the fence's gate top.</summary>
        static Vector3 PlantTop(HeroPart p) => p switch
        {
            HeroPart.PlantTowerA => new Vector3(PlantAX, Ground + PlantAH, PlantAZ),
            HeroPart.PlantTowerB => new Vector3(PlantBX, Ground + PlantBH, PlantBZ),
            HeroPart.Dome => new Vector3(DomeX, Ground + DomeCrown, DomeZ),
            HeroPart.TurbineHall => new Vector3(HallX0 + ToothPitch, Ground + HallTop, HallZ0),
            HeroPart.Switchyard => new Vector3(480f, Ground + GantryH, GantryNorth[0].y),
            _ => new Vector3((GateX0 + GateX1) * 0.5f, Ground + GateH, FenceZ0),
        };

        /// <summary>Slice B's solid footprints: the two plant towers' basins, the fenced compound (dome, airlock, hall, bridge, switchyard and
        /// masts all stand inside it), and the six pylons.</summary>
        public static Rect[] PlantFootprints()
        {
            float ra = BasinR(PlantAH / TowerH), rb = BasinR(PlantBH / TowerH);
            var l = new List<Rect>
            {
                Rect.MinMaxRect(PlantAX - ra, PlantAZ - ra, PlantAX + ra, PlantAZ + ra),
                Rect.MinMaxRect(PlantBX - rb, PlantBZ - rb, PlantBX + rb, PlantBZ + rb),
                Rect.MinMaxRect(FenceX0, FenceZ0, FenceX1, FenceZ1),
            };
            foreach (var p in Pylons) l.Add(Rect.MinMaxRect(p.x - PylonBaseHalf - 1f, p.y - PylonBaseHalf - 1f, p.x + PylonBaseHalf + 1f, p.y + PylonBaseHalf + 1f));
            return l.ToArray();
        }

        /// <summary>The cable spans' ground corridors (each span's xz box plus the arm's reach): HlOutskirts keeps its cards out of them too, so
        /// no card stands in a line. Not solid footprints (they cross the fence and meet the pylons).</summary>
        public static Rect[] CableCorridors()
        {
            var l = new List<Rect>();
            foreach (var (a, b) in Spans())
            {
                float r = PylonArmHalf + 1f;
                l.Add(Rect.MinMaxRect(Mathf.Min(a.x, b.x) - r, Mathf.Min(a.y, b.y) - r, Mathf.Max(a.x, b.x) + r, Mathf.Max(a.y, b.y) + r));
            }
            return l.ToArray();
        }

        /// <summary>The six spans (xz centres): each gantry to its line's first pylon, then pylon to pylon.</summary>
        static List<(Vector2, Vector2)> Spans()
        {
            var l = new List<(Vector2, Vector2)>();
            var gn = (GantryNorth[0] + GantryNorth[1]) * 0.5f; var ge = (GantryEast[0] + GantryEast[1]) * 0.5f;
            l.Add((gn, Pylons[0])); l.Add((Pylons[0], Pylons[1])); l.Add((Pylons[1], Pylons[2]));
            l.Add((ge, Pylons[3])); l.Add((Pylons[3], Pylons[4])); l.Add((Pylons[4], Pylons[5]));
            return l;
        }

        // ---------------------------------------------------------------- the dome (ASSET-088 r2: ribbed concrete, a band, green veins)

        static void Dome(HeroMesh m)
        {
            float cx = DomeX, cz = DomeZ, g = Ground, x = DomeX, R = DomeR;
            var stone = m.Col(RInk.Stone, 1, x); var stoneLit = m.Col(RInk.Stone, 2, x); var stoneLow = m.Col(RInk.Stone, 0, x);
            // drum and hemisphere as one shaded shell: the shadow side and mid step as the towers, the dome's top paler
            var rings = new List<Vector2> { new Vector2(g - Sink, R), new Vector2(g + 14f, R), new Vector2(g + 30f, R), new Vector2(g + DrumH, R) };
            for (int e = 15; e <= 90; e += 15) { float a = e * Mathf.Deg2Rad; rings.Add(new Vector2(g + DrumH + R * Mathf.Sin(a), e == 90 ? 0f : R * Mathf.Cos(a))); }
            m.LatheShaded(cx, cz, rings, DomeSegs, (band, seg, upper) =>
            {
                float k = SideShade((seg + 0.5f) * Mathf.PI * 2f / DomeSegs);
                var c = band == 0 ? (upper ? stone : stoneLow) : band >= 3 && k >= 1f ? stoneLit : stone;
                return Shade(c, k);
            });
            // the Ochre band at 40 m, proud of the drum
            var ochre = m.Col(RInk.Ochre, 2, x);
            float rb = R + DomeBandOut;
            m.Lathe(cx, cz, new List<Vector2> { new Vector2(g + DomeBandY, rb), new Vector2(g + DomeBandY + DomeBandH, rb) }, DomeSegs, ochre, false);
            m.Annulus(cx, g + DomeBandY + DomeBandH, cz, R, rb, DomeSegs, ochre, true);
            m.Annulus(cx, g + DomeBandY, cz, R, rb, DomeSegs, ochre, false);
            // a Rust pipe round the drum at 10 m
            var ring = new List<Vector3>(); float rp = R + 1.6f;
            for (int j = 0; j <= 16; j++) { float a = j * Mathf.PI * 2f / 16f; ring.Add(new Vector3(cx + rp * Mathf.Cos(a), g + 10f, cz + rp * Mathf.Sin(a))); }
            m.Tube(ring, 1f, 6, m.Col(RInk.Rust, 1, x), false, false);
            // eight Slate ribs up the hemisphere
            var slate = m.Col(RInk.Slate, 1, x);
            for (int k = 0; k < DomeRibs; k++)
            {
                float a = (k + 0.5f) * Mathf.PI * 2f / DomeRibs; var rib = new List<Vector3>();
                for (int e = 0; e <= 75; e += 15) { float el = e * Mathf.Deg2Rad, r = (R + 0.5f) * Mathf.Cos(el); rib.Add(new Vector3(cx + r * Mathf.Cos(a), g + DrumH + (R + 0.5f) * Mathf.Sin(el), cz + r * Mathf.Sin(a))); }
                m.Tube(rib, 0.5f, 4, slate, false, false);
            }
            // the green slits: vertical on the drum, meridian strips on the dome (vertex hue on the glow material)
            var green = ReactorGlow; float hw = SlitW * 0.5f, rs = R + 0.12f;
            for (int k = 0; k < DrumSlits; k++)
            {
                float a = (k + 0.5f) * Mathf.PI * 2f / DrumSlits; var n = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); var t = new Vector3(-n.z, 0f, n.x) * hw;
                var c = new Vector3(cx, 0f, cz) + n * rs;
                m.GlowQuad(c - t + Vector3.up * (g + SlitY0), c + t + Vector3.up * (g + SlitY0), c + t + Vector3.up * (g + SlitY1), c - t + Vector3.up * (g + SlitY1), n, green);
            }
            float[] es = { SlitE0, (SlitE0 * 2f + SlitE1) / 3f, (SlitE0 + SlitE1 * 2f) / 3f, SlitE1 };
            for (int k = 0; k < DomeSlits; k++)
            {
                float a = k * Mathf.PI * 2f / DomeSlits; var t = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)) * hw;
                Vector3 P(float e) { float el = e * Mathf.Deg2Rad; return new Vector3(cx + rs * Mathf.Cos(el) * Mathf.Cos(a), g + DrumH + rs * Mathf.Sin(el), cz + rs * Mathf.Cos(el) * Mathf.Sin(a)); }
                for (int i = 0; i + 1 < es.Length; i++)
                {
                    Vector3 p0 = P(es[i]), p1 = P(es[i + 1]); var n = ((p0 + p1) * 0.5f - new Vector3(cx, g + DrumH, cz)).normalized;
                    m.GlowQuad(p0 - t, p0 + t, p1 + t, p1 - t, n, green);
                }
            }
            // Sodium lamps: four round the crown, eight on the band
            for (int k = 0; k < 4; k++) { float a = k * Mathf.PI * 0.5f; m.Lamp(new Vector3(cx + 3f * Mathf.Cos(a), g + DrumH + Mathf.Sqrt(R * R - 9f) - 0.4f, cz + 3f * Mathf.Sin(a))); }
            for (int k = 0; k < 8; k++) { float a = (k + 0.5f) * Mathf.PI * 0.25f; m.Lamp(new Vector3(cx + (rb - 0.2f) * Mathf.Cos(a), g + DomeBandY + DomeBandH, cz + (rb - 0.2f) * Mathf.Sin(a))); }
            // the Slate airlock block at the south foot (into the drum) and its unlit 2 m door, the scale cue
            m.Box(AirlockX0, g - Sink, AirlockZ0, AirlockX1, g + AirlockH, cz - R + 1f, m.Col(RInk.Slate, 1, x), false);
            float dx = (AirlockX0 + AirlockX1) * 0.5f, dz = AirlockZ0 - 0.06f;
            m.Quad(new Vector3(dx - DoorW * 0.5f, g, dz), new Vector3(dx + DoorW * 0.5f, g, dz), new Vector3(dx + DoorW * 0.5f, g + DoorH, dz), new Vector3(dx - DoorW * 0.5f, g + DoorH, dz), Vector3.back, m.Col(RInk.Slate, 0, x));
        }

        // ---------------------------------------------------------------- the turbine hall (sawtooth roof glazed east, ribbon, rail door, bridge)

        static void Hall(HeroMesh m)
        {
            float g = Ground, x = (HallX0 + HallX1) * 0.5f, top = g + HallWallH, peak = g + HallTop;
            var stone = m.Col(RInk.Stone, 1, x); var roof = m.Col(RInk.Rust, 1, x); var slate = m.Col(RInk.Slate, 1, x); var gable = m.Col(RInk.Stone, 0, x);
            m.Box(HallX0, g - Sink, HallZ0, HallX1, top, HallZ1, stone, false, false);
            int teeth = Mathf.RoundToInt((HallX1 - HallX0) / ToothPitch);
            for (int i = 0; i < teeth; i++)
            {
                float x0 = HallX0 + i * ToothPitch, x1 = x0 + ToothPitch;
                m.Quad(new Vector3(x0, top, HallZ0), new Vector3(x1, peak, HallZ0), new Vector3(x1, peak, HallZ1), new Vector3(x0, top, HallZ1), new Vector3(-ToothRise, ToothPitch, 0f), roof);
                m.GlowQuad(new Vector3(x1, top, HallZ0), new Vector3(x1, top, HallZ1), new Vector3(x1, peak, HallZ1), new Vector3(x1, peak, HallZ0), Vector3.right, HallGlazingGlow);
                m.Triangle(new Vector3(x0, top, HallZ0), new Vector3(x1, top, HallZ0), new Vector3(x1, peak, HallZ0), Vector3.back, gable);
                m.Triangle(new Vector3(x0, top, HallZ1), new Vector3(x1, top, HallZ1), new Vector3(x1, peak, HallZ1), Vector3.forward, gable);
            }
            // Slate pilasters on the south face every tooth (the face play sees)
            for (int i = 0; i <= teeth; i++) { float px = HallX0 + i * ToothPitch; m.Box(px - 0.6f, g - Sink, HallZ0 - 0.8f, px + 0.6f, top, HallZ0, slate, false); }
            // the high warm window ribbon on the south face, and the closed, unlit rail door
            float rz = HallZ0 - 0.05f;
            m.GlowQuad(new Vector3(HallX0 + 2f, g + RibbonY0, rz), new Vector3(HallX1 - 2f, g + RibbonY0, rz), new Vector3(HallX1 - 2f, g + RibbonY1, rz), new Vector3(HallX0 + 2f, g + RibbonY1, rz), Vector3.back, HallRibbonGlow);
            float dz = HallZ0 - 0.07f;
            m.Quad(new Vector3(RailDoorX0, g, dz), new Vector3(RailDoorX0 + RailDoorW, g, dz), new Vector3(RailDoorX0 + RailDoorW, g + RailDoorH, dz), new Vector3(RailDoorX0, g + RailDoorH, dz), Vector3.back, m.Col(RInk.Slate, 0, x));
            // the two-pipe bridge at 20 m from the drum's east face into the hall's west wall, on a deck
            var rust = m.Col(RInk.Rust, 1, x); float r = BridgePipeD * 0.5f;
            foreach (float bz in BridgeZs)
            {
                float dzc = bz - DomeZ, x0 = DomeX + Mathf.Sqrt(DomeR * DomeR - dzc * dzc) - 1f;
                m.Tube(new List<Vector3> { new Vector3(x0, g + BridgeY + r, bz), new Vector3(HallX0 + 0.5f, g + BridgeY + r, bz) }, r, 8, rust, false, false);
            }
            m.Box(DomeX + DomeR - 3f, g + BridgeY - 0.8f, BridgeZs[0] - 2.5f, HallX0, g + BridgeY, BridgeZs[1] + 2.5f, slate, true);
        }

        // ---------------------------------------------------------------- the switchyard (transformers, gantries, pylons, cables)

        static void Switchyard(HeroMesh m)
        {
            float g = Ground, x = (YardX0 + YardX1) * 0.5f;
            var slate = m.Col(RInk.Slate, 1, x); var dark = m.Col(RInk.Slate, 0, x); var porcelain = m.Col(RInk.Stone, 2, x);
            foreach (float tz in TransZs)
                foreach (float tx in TransXs)
                {
                    m.Box(tx - TransW * 0.5f, g - Sink, tz - TransD * 0.5f, tx + TransW * 0.5f, g + TransH, tz + TransD * 0.5f, slate, false);
                    foreach (float bx in new[] { tx - 1.8f, tx + 1.8f }) m.Beam(new Vector3(bx, g + TransH - 0.2f, tz), new Vector3(bx, g + TransH + 2.4f, tz), 0.5f, porcelain);
                }
            // the two gantries (two posts and a beam each) with a Sodium lamp on each
            foreach (var pair in new[] { GantryNorth, GantryEast })
            {
                foreach (var p in pair) m.Beam(new Vector3(p.x, g - Sink, p.y), new Vector3(p.x, g + GantryH + 0.6f, p.y), 0.8f, slate);
                var d = (pair[1] - pair[0]).normalized;
                m.Beam(new Vector3(pair[0].x - d.x, g + GantryH, pair[0].y - d.y), new Vector3(pair[1].x + d.x, g + GantryH, pair[1].y + d.y), 0.8f, slate);
                var mid = (pair[0] + pair[1]) * 0.5f; m.Lamp(new Vector3(mid.x, g + GantryH + 0.4f, mid.y));
            }
            // the pylons: four raking legs, two levels of X braces on the faces across the arm, the cross arm, a peak
            var tips = new Vector3[Pylons.Length][];
            for (int i = 0; i < Pylons.Length; i++)
            {
                var c = Pylons[i]; var arm = ArmDir(i); tips[i] = new[] { new Vector3(c.x + arm.x * PylonArmHalf, g + PylonArmY, c.y + arm.y * PylonArmHalf), new Vector3(c.x - arm.x * PylonArmHalf, g + PylonArmY, c.y - arm.y * PylonArmHalf) };
                float h0 = PylonBaseHalf, h1 = 1f, yTop = PylonH - 2f;
                float Half(float y) => Mathf.Lerp(h0, h1, Mathf.Clamp01(y / yTop));
                foreach (float sx in new[] { -1f, 1f })
                    foreach (float sz in new[] { -1f, 1f })
                        m.Beam(new Vector3(c.x + sx * h0, g - Sink, c.y + sz * h0), new Vector3(c.x + sx * h1, g + yTop, c.y + sz * h1), 0.6f, slate);
                foreach (float sz in new[] { -1f, 1f })
                    foreach (var (ya, yb) in new[] { (0f, 12f), (12f, 24f) })
                    {
                        float ha = Half(ya), hb = Half(yb);
                        m.Beam(new Vector3(c.x - ha, g + ya, c.y + sz * ha), new Vector3(c.x + hb, g + yb, c.y + sz * hb), 0.3f, slate);
                        m.Beam(new Vector3(c.x + ha, g + ya, c.y + sz * ha), new Vector3(c.x - hb, g + yb, c.y + sz * hb), 0.3f, slate);
                    }
                m.Beam(tips[i][0] + new Vector3(arm.x, 0f, arm.y) * 0.5f, tips[i][1] - new Vector3(arm.x, 0f, arm.y) * 0.5f, 0.6f, slate);
                m.Beam(new Vector3(c.x, g + yTop - 0.5f, c.y), new Vector3(c.x, g + PylonH, c.y), 1.2f, slate);
            }
            // the cables: two per span, gantry heads to the first pylon's arm tips, then tip to tip, each a sagging thin tube
            for (int line = 0; line < 2; line++)
            {
                var heads = line == 0 ? GantryNorth : GantryEast; int p0 = line * 3;
                Vector3[] from = { new Vector3(heads[0].x, g + GantryH, heads[0].y), new Vector3(heads[1].x, g + GantryH, heads[1].y) };
                for (int i = p0; i < p0 + 3; i++)
                {
                    var to = Pair(from, tips[i]);
                    for (int w = 0; w < 2; w++) m.Tube(Sag(from[w], to[w]), 0.15f, 3, dark, false, false);
                    from = to;
                }
            }
        }

        /// <summary>A pylon's arm direction (xz, unit): across its line, the mean of the incoming and outgoing directions turned 90 degrees.</summary>
        static Vector2 ArmDir(int i)
        {
            int p0 = i < 3 ? 0 : 3; var head = i < 3 ? (GantryNorth[0] + GantryNorth[1]) * 0.5f : (GantryEast[0] + GantryEast[1]) * 0.5f;
            var prev = i == p0 ? head : Pylons[i - 1]; var din = (Pylons[i] - prev).normalized;
            var dout = i + 1 < p0 + 3 ? (Pylons[i + 1] - Pylons[i]).normalized : din;
            var d = (din + dout).normalized; return new Vector2(-d.y, d.x);
        }

        /// <summary>The arm tips in the order that pairs them with `from` without crossing (the shorter total length).</summary>
        static Vector3[] Pair(Vector3[] from, Vector3[] tips)
        {
            float straight = (from[0] - tips[0]).sqrMagnitude + (from[1] - tips[1]).sqrMagnitude, swap = (from[0] - tips[1]).sqrMagnitude + (from[1] - tips[0]).sqrMagnitude;
            return straight <= swap ? new[] { tips[0], tips[1] } : new[] { tips[1], tips[0] };
        }

        /// <summary>A cable's points: a parabola under the chord, sagging SagK of the span at the middle, five segments.</summary>
        public static List<Vector3> Sag(Vector3 a, Vector3 b)
        {
            var l = new List<Vector3>(); float span = Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
            for (int i = 0; i <= 5; i++) { float t = i / 5f; l.Add(Vector3.Lerp(a, b, t) + Vector3.down * (4f * SagK * span * t * (1f - t))); }
            return l;
        }

        // ---------------------------------------------------------------- the fence (wall, mesh posts and rail, closed gate, masts)

        static void Fence(HeroMesh m)
        {
            float g = Ground, x = (FenceX0 + FenceX1) * 0.5f, wt = g + FenceWallH, mt = wt + FenceMeshH, t = FenceT;
            var wall = m.Col(RInk.Stone, 0, x); var slate = m.Col(RInk.Slate, 0, x); var mast = m.Col(RInk.Slate, 1, x);
            // the wall: the south side either side of the gate, then north, west, east (each with its mesh's top rail)
            var segs = new (float x0, float z0, float x1, float z1)[]
            {
                (FenceX0, FenceZ0, GateX0, FenceZ0 + t), (GateX1, FenceZ0, FenceX1, FenceZ0 + t), (FenceX0, FenceZ1 - t, FenceX1, FenceZ1),
                (FenceX0, FenceZ0 + t, FenceX0 + t, FenceZ1 - t), (FenceX1 - t, FenceZ0 + t, FenceX1, FenceZ1 - t),
            };
            foreach (var s in segs)
            {
                m.Box(s.x0, g - Sink, s.z0, s.x1, wt, s.z1, wall, false);
                bool alongX = s.x1 - s.x0 > s.z1 - s.z0; float cx = (s.x0 + s.x1) * 0.5f, cz = (s.z0 + s.z1) * 0.5f;
                var a = alongX ? new Vector3(s.x0, mt, cz) : new Vector3(cx, mt, s.z0); var b = alongX ? new Vector3(s.x1, mt, cz) : new Vector3(cx, mt, s.z1);
                m.Beam(a, b, 0.25f, slate);
                // the mesh's posts on the wall top, every PostPitch along the segment and at its ends
                float len = alongX ? s.x1 - s.x0 : s.z1 - s.z0; int n = Mathf.Max(1, Mathf.RoundToInt(len / PostPitch));
                for (int i = 0; i <= n; i++)
                {
                    var p = Vector3.Lerp(a, b, i / (float)n); p.y = wt;
                    m.Beam(p, p + Vector3.up * FenceMeshH, 0.3f, slate);
                }
            }
            // the closed, unlit gate on the east lane axis
            m.Box(GateX0, g - Sink, FenceZ0, GateX1, g + GateH, FenceZ0 + 0.6f, slate, false);
            // the Sodium masts inside the fence
            foreach (var p in Masts) { m.Beam(new Vector3(p.x, g - Sink, p.y), new Vector3(p.x, g + MastH, p.y), 0.5f, mast); m.Lamp(new Vector3(p.x, g + MastH, p.y)); }
        }
    }
}
