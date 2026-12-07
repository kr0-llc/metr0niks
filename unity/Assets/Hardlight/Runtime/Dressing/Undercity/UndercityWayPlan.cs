using System;
using System.Collections.Generic;
using Hardlight.Gen.Maps;

namespace Hardlight.Runtime.Dressing
{
    /// <summary>One real place a wayfinding plate can name (Undercity ads, slice 3a): a mark the map already has (src: a landmark, a relay or the podium band), in metres.</summary>
    public struct WayPlace { public string Id, Word, Src; public int X, Z; }

    /// <summary>A view-only route cue: a lit strip of chevrons on the floor at (X, Y, Z) running Len metres along Dir (0 +x, 1 -x, 2 +z, 3 -z), toward a place.</summary>
    public struct WayCue { public string Id, Kind, Place; public int X, Y, Z, Dir, Len; }

    /// <summary>The wayfinding plan of a map (kr0 2026-12-07: "name only real places on the map, with arrows"), engine-free: the places (`ext.places`), the route cues (`ext.cues`) and
    /// the bearing maths the plates and the tests share. A plate's arrow is read as its viewer reads it: U ahead through the plate, R to his right, L to his left. The plate
    /// faces its outward normal n; the viewer looks along -n and his right is (-nz, nx) (SignGlyphs.RightOf). No rule reads any of it.</summary>
    public static class UndercityWayPlan
    {
        public const float Range = 250f;   // a plate names a place 250 m or less away
        public const float CueArc = 45f;   // a floor cue runs one way and cannot turn into a diagonal
        public const float Arc = 30f;      // and its arrow points within 30 degrees of it (kr0 2026-12-07 QA: two plates were 42 degrees off)

        public static List<WayPlace> Places(MapSpec spec)
        {
            var list = new List<WayPlace>();
            if (spec == null || !spec.Ext.TryGetValue("places", out var items)) return list;
            foreach (var it in items) list.Add(new WayPlace { Id = it.Str("id"), Word = it.Str("word"), Src = it.Str("src"), X = it.Int("x"), Z = it.Int("z") });
            return list;
        }

        public static List<WayCue> Cues(MapSpec spec)
        {
            var list = new List<WayCue>();
            if (spec == null || !spec.Ext.TryGetValue("cues", out var items)) return list;
            foreach (var it in items) list.Add(new WayCue { Id = it.Str("id"), Kind = it.Str("kind"), Place = it.Str("place"), X = it.Int("x"), Y = it.Int("y"), Z = it.Int("z"), Dir = it.Int("dir"), Len = it.Int("len") });
            return list;
        }

        public static bool TryPlace(List<WayPlace> all, string id, out WayPlace p) { foreach (var a in all) if (a.Id == id) { p = a; return true; } p = default; return false; }

        /// The world direction (x, z) an arrow of a plate with this outward dir (0 +x, 1 -x, 2 +z, 3 -z) points: U through the plate, R the viewer's right, L his left, UR, UL, DR and DL half way between two of them (D is back toward the viewer).
        public static void ArrowDir(int dir, string arrow, out float ax, out float az)
        {
            float nx = UndercityAdSites.DX[dir], nz = UndercityAdSites.DZ[dir];
            const float h = 0.70710678f;
            switch (arrow)
            {
                case "U": ax = -nx; az = -nz; break; case "R": ax = -nz; az = nx; break;
                case "UR": ax = (-nx - nz) * h; az = (-nz + nx) * h; break; case "UL": ax = (-nx + nz) * h; az = (-nz - nx) * h; break;
                case "DR": ax = (nx - nz) * h; az = (nz + nx) * h; break; case "DL": ax = (nx + nz) * h; az = (nz - nx) * h; break;
                default: ax = nz; az = -nx; break;
            }
        }

        /// The angle (degrees) between a direction (ax, az) and the way from (x, z) to (px, pz).
        public static float AngleTo(float ax, float az, float x, float z, float px, float pz)
        {
            float vx = px - x, vz = pz - z, d = (float)Math.Sqrt(vx * vx + vz * vz), a = (float)Math.Sqrt(ax * ax + az * az);
            if (d < 1e-3f || a < 1e-3f) return 0f;
            return (float)(Math.Acos(Math.Max(-1.0, Math.Min(1.0, (ax * vx + az * vz) / (d * a)))) * 180.0 / Math.PI);
        }

        /// The metres from a plate (its pillar's or wall's point) to a place.
        public static float Distance(in AdSite s, in WayPlace p) { float dx = p.X - s.X, dz = p.Z - s.Z; return (float)Math.Sqrt(dx * dx + dz * dz); }

        /// The angle (degrees) between a plate's arrow and the way to its place.
        public static float ArrowError(in AdSite s, in WayPlace p) { ArrowDir(s.Dir, s.Arrow, out float ax, out float az); return AngleTo(ax, az, s.X, s.Z, p.X, p.Z); }

        /// The angle between a cue's running direction and the way from its start to its place.
        public static float CueError(in WayCue c, in WayPlace p)
        {
            float ax = UndercityAdSites.DX[c.Dir], az = UndercityAdSites.DZ[c.Dir]; return AngleTo(ax, az, c.X, c.Z, p.X, p.Z);
        }
    }
}
