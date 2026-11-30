using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using UnityEngine;

namespace Hardlight.Runtime.Dressing
{
    // Change 1 of the holograms and ads pass (`look ucholos`; feedback/synthetic/tech-artist/2026-11-30-undercity-holograms-ads.md): street-scale State
    // holograms the default camera sees. The TopDown camera (pitch 40 degrees, FOV 52, the lens about 23 m over the mech) shows nothing higher than
    // about 24 - 0.25 d metres at d metres from the lens, so the 160 m skyline figure is never in its frame and a figure must stay near 12 m tall to be
    // seen whole 30 to 50 m ahead. Each projector is a dark puck on the floor, a red light cone and the State figure (the landmark's own shapes, no
    // plinth) at HoloStreetScale, all in ONE mesh and one draw: the Holo shader turns each figure to the lens about its pivot (uv2) and leans it back
    // toward a high camera. Pure placement from authored spots, checked on the grid: a flat floor, air for the figure, clear of the Liberation ring and
    // the terminal's zone. View only: no collider, nothing the sim reads; the dim (camera and lens-to-mech line) keeps it off every fight.
    public static partial class UndercityLandmark
    {
        public struct Holo { public Vector3 Foot; public string Name; }

        /// The authored spots, in order (x, z): the Liberation road east of the ring, the Uplink drop street, the avenue toward the plaza, the podium's west edge.
        public static readonly (string Name, float X, float Z)[] HoloSpots =
        {
            ("liberation road", 205f, 205f), ("uplink street", 300f, 420f), ("avenue", 470f, 262f), ("podium edge", 532f, 240f),
        };
        public const int MaxHolos = 4;
        /// The figure: HoloStreetScale of the landmark's local metres, its body's foot (HoloFigY0 in the figure's own units) HoloLift over the puck.
        public const float HoloStreetScale = 0.15f, HoloLift = 1.4f, HoloFigY0 = 15f, HoloFigTop = 88f, HoloFigW = 66f;   // HoloFigTop: the sunburst's tips (head 57 + rays 30 + edge 1)
        /// Clear of the Liberation ring by RingMargin and of the terminal's full zone by ZoneMargin (metres past their radii).
        public const float RingMargin = 12f, ZoneMargin = 15f;
        /// The street material: the camera dim (fully dim inside 18 m, full past 32 m), the lean, fine lines per metre, the base fade and the glitch jump (m).
        public const float StreetDimNear = 18f, StreetDimFar = 32f, StreetDimMin = 0.15f, LeanMax = 30f, StreetLeanH = 6f, StreetFine = 2.4f, StreetBaseFade = 0.15f, StreetGlitch = 0.6f;
        /// P3 (TA-1, `look holostreet`, off by default until kr0 decides: the TopDown frame cuts a taller figure's top): the street figures at street scale, HoloStreetBig of the landmark's metres
        /// (about 20 m, inside TA-1's 18 to 30), leaned back up to StreetLeanBig toward the high lens so more of the taller figure stays in the frame.
        public const float HoloStreetBig = 0.25f, StreetLeanBig = 40f;
        /// The street figures' scale and lean now (`look holostreet`).
        public static float StreetScale => LookProfile.HoloStreet ? HoloStreetBig : HoloStreetScale;
        public static float StreetLean => LookProfile.HoloStreet ? StreetLeanBig : LeanMax;
        /// The figure's height over its floor (puck to the star's tip), metres, at the scale now.
        public static float StreetHoloHeight => HoloLift + (HoloFigTop - HoloFigY0) * StreetScale;

        // The floor a thing stands on in column (x, z): the y over its highest solid cell, ground (y 0) included; 0 when the column is empty.
        internal static int ColTop(VoxelGrid g, int x, int z) { for (int y = g.H - 1; y >= 0; y--) if (g.Get(x, y, z) != 0) return y + 1; return 0; }

        /// The Liberation ring (centre x, z and radius) of the district's map mark, or false when it has none.
        public static bool LiberationRing(RaidLevel lv, out Vector2 c, out float r)
        {
            c = default; r = 0f;
            if (lv?.Marks == null) return false;
            foreach (var m in lv.Marks)
                if (m.Kind == MarkKind.Liberation) { c = new Vector2(m.X + 0.5f, m.Z + 0.5f); r = m.Holds != null && m.Holds.Length > 0 && m.Holds[0] > 0 ? m.Holds[0] : 25f; return true; }
            return false;
        }

        /// The terminal (the extraction point) and its full zone radius, or false when the level has none.
        public static bool TerminalZone(RaidLevel lv, out Vector2 c, out float r)
        {
            c = default; r = HlTune.ZoneRadius;
            if (lv?.Extract == null || lv.Extract.Length < 3) return false;
            c = new Vector2(lv.Extract[0], lv.Extract[2]); return true;
        }

        /// The street projectors of a district, in HoloSpots order (pure). Empty off the Undercity.
        public static List<Holo> PlanHolos(District d)
        {
            var list = new List<Holo>();
            if (d == null || d.Level == null || d.Level.Profile != ProfileId.Undercity || d.Grid == null) return list;
            var g = d.Grid; bool lib = LiberationRing(d.Level, out var lc, out float lr), term = TerminalZone(d.Level, out var tc, out float tr);
            int air = Mathf.CeilToInt(StreetHoloHeight) + 1;
            foreach (var sp in HoloSpots)
            {
                if (list.Count >= MaxHolos) break;
                int x = Mathf.FloorToInt(sp.X), z = Mathf.FloorToInt(sp.Z);
                if (!g.InBounds(x - 2, 0, z - 2) || !g.InBounds(x + 2, 0, z + 2)) continue;
                var at = new Vector2(x + 0.5f, z + 0.5f);
                if (lib && Vector2.Distance(at, lc) < lr + RingMargin) continue;
                if (term && Vector2.Distance(at, tc) < tr + ZoneMargin) continue;
                int top = ColTop(g, x, z); if (top <= 0 || top + air >= g.H) continue;
                bool ok = true;
                for (int dx = -2; dx <= 2 && ok; dx++) for (int dz = -2; dz <= 2 && ok; dz++) ok = Mathf.Abs(ColTop(g, x + dx, z + dz) - top) <= 1;
                for (int dx = -1; dx <= 1 && ok; dx++) for (int dz = -1; dz <= 1 && ok; dz++) for (int y = top; y < top + air && ok; y++) ok = g.Get(x + dx, y, z + dz) == 0;
                if (!ok) continue;
                list.Add(new Holo { Foot = new Vector3(at.x, top, at.y), Name = sp.Name });
            }
            return list;
        }

        /// The street projectors' mesh: per projector, the light cone, the puck and the figure, in local metres round its pivot (uv2 = foot, 1).
        public static Mesh StreetHolosMesh(List<Holo> holos, bool ring)
        {
            var b = new Mb { Nrm = Vector3.back };
            float sc = StreetScale, figH = (HoloFigTop - HoloFigY0) * sc, figW = HoloFigW * sc;
            var bounds = new Bounds(); bool first = true;
            foreach (var h in holos)
            {
                b.Piv = new Vector4(h.Foot.x, h.Foot.y, h.Foot.z, 1f);
                // the projector's light: a wide faint red cone and a narrow white core, from the puck's lens up into the figure (no core or base fade)
                b.S = 1f; b.Y0 = 0f; b.Lift = 0f; b.Fig = false; b.Rim = 2f; b.Op = 1f; b.Scan = 0.25f;
                float y0 = 0.75f, y1 = HoloLift + figH * 0.6f;
                Cone(b, y0, y1, 0.75f, figW * 0.42f, StateRed, 0.38f);
                Cone(b, y0, HoloLift + figH * 0.35f, 0.22f, figW * 0.12f, StateWhite, 0.3f);
                // the puck: a dark drum with a red lens strip along its top
                b.Scan = 0f;
                b.Quad(P(-1.5f, 0f), P(1.5f, 0f), P(1.5f, 0.6f), P(-1.5f, 0.6f), new Color(0.14f, 0.12f, 0.12f), 0.95f);
                b.Quad(P(-1.15f, 0.6f), P(1.15f, 0.6f), P(1.15f, 0.82f), P(-1.15f, 0.82f), StateRed, 1f);
                // the figure (no plinth), in the landmark's own shapes
                b.S = sc; b.Y0 = HoloFigY0; b.Lift = HoloLift; b.Fig = true; b.H0 = HoloFigY0; b.H1 = HoloFigTop; b.Op = 1f; b.Scan = 0.35f;
                if (!ring) Figure(b, Edge, true, false);
                Figure(b, 0f, false, false);
                if (ring) Figure(b, Edge, true, true);
                // the vertices are local: the bounds are the world box the turned and leaned figure can reach
                var box = new Bounds(h.Foot + Vector3.up * (StreetHoloHeight * 0.5f), new Vector3(figW + StreetHoloHeight, StreetHoloHeight + 2f, figW + StreetHoloHeight));
                if (first) { bounds = box; first = false; } else bounds.Encapsulate(box);
            }
            var m = b.ToMesh("uc landmark street holograms");
            m.bounds = bounds;
            return m;
        }

        // A flat trapezoid of light from (y0, half-width w0) to (y1, w1), alpha a at the foot fading to 0 at the top.
        static void Cone(Mb b, float y0, float y1, float w0, float w1, Color c, float a)
        {
            int i = b.Add(P(-w0, y0), c, a); b.Add(P(w0, y0), c, a); b.Add(P(w1, y1), c, 0f); b.Add(P(-w1, y1), c, 0f);
            b.Tri(i, i + 1, i + 2); b.Tri(i, i + 2, i + 3);
        }

        /// Change 7: the State red a projector throws on the wet street: #e0283c at 70 percent of its saturation (light from a sign, not crew pink, not fog).
        public static Color WashRed
        {
            get { Color.RGBToHSV(HlPalette.Hex("e0283c"), out float h, out float s, out float v); var c = Color.HSVToRGB(h, s * 0.7f, v); c.a = 1f; return c; }
        }
        public const float WashH = 4f, WashW = 0.7f, WashWt = 40f;
    }
}
