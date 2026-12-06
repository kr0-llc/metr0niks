using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Sim;
using UnityEngine;

namespace Hardlight.Runtime.Dressing
{
    /// One street mast of the light rhythm: its base centre, the yaw that points its arm over the street, the line and kerb it serves.
    public struct LightMast { public Vector3 Pos, Lamp; public float Yaw; public int Dir, Line, Kerb, Chunk, Cx, Cy, Cz; }

    // Map look wave 3, L1 (kr0 2026-12-05: "make sure to improve the look of the map"): the street-light rhythm. The existing 14 m sodium `street-mast` (ASSET-069)
    // every Spacing (30) metres on both kerbs of the three arterials: the avenue, the x440 street and the podium approach, instead of the old random masts
    // capped at 6. Pure: a function of the district's grid and level, no view type read.
    // The mesh (read from the GLB, glTFast mirrors x only): its pole and footing stand at local +z (0.6 to 2.95 m), its arm and lamp head reach to -z (head at
    // -2.67 m, 13.4 m up). The mast is turned so the arm points into the street, so the footing sits behind the base point and the lamp a StreetSide of it.
    // Lane rule (orchestrator, review 2026-12-06): the footing's street-side edge is at KerbFront, never inside the 16 m walk lane (HlDressing.LaneWidth) of a
    // 20 m street, so the footing goes in the 2 m wall-foot strip and may reach 0.35 m past the street edge when the lot beside it is open; where the strip has
    // no room the station is skipped. The avenue's kerb is 3 m inside its edge, far from the middle lane. A foot also needs 14 m of clear air over the footprint
    // and arm, the insertion, the extraction ring, every relay (splice reach + 5 m), vault and the Liberation ring clear. Each kerb picks the phase of its
    // stations that wastes the fewest of them and a station takes the nearest good foot within Window metres. Placement only: UndercityLights draws the pools.
    public static class UndercityLightPlan
    {
        public const float Spacing = 30f, Window = 3f, Height = 14f, ArmLow = 11f, KerbIn = 3f;
        /// The mesh's own frame (turned so local -z points into the street): the footing's street-side and far edges behind the base point, the lamp head's height and
        /// how far in front of the base point it hangs, the arm tip's reach and the footing's half width along the street.
        /// VC1, VC2 (visual-critic 2026-12-06): the footing keeps this far beyond the painted carriageway edge (the street view's Lane cells, the avenue band's edge) and CrossingPad from any zebra crossing.
        public const float PaintClear = 1.5f, CrossingPad = 2f;
        public const float FootFront = 0.6f, FootBack = 2.95f, HeadY = 13.4f, HeadStreet = 2.67f, ArmReach = 2.95f, FootHalf = 1.4f;
        public static readonly string[] LineNames = { "avenue", "x440", "approach" };

        struct Line { public bool AlongZ; public int S0, S1, DirA, DirB; public float KerbA, KerbB; public List<int> Avoid; }   // Avoid: lo, hi pairs along the street (a crossing's carriageway: no pole in it)
        struct Spot { public bool Ok; public int X, Y, Z, Chunk; public Vector3 At; }   // At: the mast's base centre (its pole is PoleOut behind it)

        static System.WeakReference<District> cacheFor; static List<LightMast> cache;   // weak: the finished raid's grid is not kept alive

        public static List<LightMast> Masts(District d)
        {
            if (d == null || d.Level == null || d.Level.Profile != ProfileId.Undercity) return new List<LightMast>();
            if (cacheFor != null && cacheFor.TryGetTarget(out var cd) && cd == d && cache != null) return cache;
            var list = new List<LightMast>(); var g = d.Grid; var lv = d.Level;
            var lines = Lines(lv, g);
            var ins = Billboards.InsertPoint(lv);
            Vector3 ext = lv.Extract != null ? new Vector3(lv.Extract[0] + 0.5f, lv.Extract[1], lv.Extract[2] + 0.5f) : new Vector3(-999, 0, -999);
            float extR = lv.ExtractR + 3f; var rings = Rings(lv);
            var floor = UndercityFloor.Lay(d); var zones = CrossingZones(floor, lv);
            for (int li = 0; li < lines.Count; li++)
            {
                var L = lines[li];
                for (int k = 0; k < 2; k++)
                {
                    int dir = k == 0 ? L.DirA : L.DirB; float kerb = k == 0 ? L.KerbA : L.KerbB;
                    var spots = new Dictionary<int, Spot>();
                    for (int a = L.S0 - (int)Window; a <= L.S1 + (int)Window; a++) spots[a] = Find(d, g, ins, ext, extR, rings, floor, zones, L, a, dir, kerb);
                    int bestPh = 0, bestN = -1;
                    for (int ph = 0; ph < (int)Spacing; ph++)
                    {
                        int n = 0; for (int s = L.S0 + ph + (k == 1 ? (int)(Spacing / 2f) : 0); s <= L.S1; s += (int)Spacing) if (Pick(spots, s, out _)) n++;
                        if (n > bestN) { bestN = n; bestPh = ph; }
                    }
                    for (int s = L.S0 + bestPh + (k == 1 ? (int)(Spacing / 2f) : 0); s <= L.S1; s += (int)Spacing)
                    {
                        if (!Pick(spots, s, out var sp)) continue;
                        var n = new Vector3(Dx[dir], 0, Dz[dir]); float yaw = Quaternion.LookRotation(-n, Vector3.up).eulerAngles.y;   // local -z (the arm) points into the street
                        var pos = new Vector3(sp.At.x, 1f, sp.At.z);
                        list.Add(new LightMast { Pos = pos, Yaw = yaw, Dir = dir, Line = li, Kerb = k, Chunk = sp.Chunk, Cx = sp.X, Cy = sp.Y, Cz = sp.Z, Lamp = pos + Quaternion.Euler(0, yaw, 0) * new Vector3(0f, HeadY, -HeadStreet) });
                    }
                }
            }
            cacheFor = new System.WeakReference<District>(d); cache = list;
            return list;
        }

        static readonly int[] Dx = { 1, -1, 0, 0 }, Dz = { 0, 0, 1, -1 };

        // The streets that carry the rhythm. The avenue is the whole AvA..AvB band; x440 is the band-4 north-south street the skybridge hump crosses (RaidGen's
        // own formula); the podium approach is the east-west stair street between the avenue and the podium wall.
        static List<Line> Lines(RaidLevel lv, VoxelGrid g)
        {
            var l = new List<Line>(); int St = RaidGen.St;
            var cross = new List<int>(); if (lv.Streets != null) foreach (int sz in lv.Streets) { cross.Add(sz); cross.Add(sz + St); }   // the east-west streets' z ranges
            if (lv.AvB - lv.AvA >= 20) l.Add(new Line { AlongZ = true, S0 = 8, S1 = g.D - 8, KerbA = lv.AvA - PaintClear, KerbB = lv.AvB + PaintClear,   // the avenue band is all lane (the ramp lanes and the deck's): the footing stands in the lot beside it, PaintClear beyond the band's edge
                DirA = 0, DirB = 1, Avoid = cross });
            if (lv.MapName != null && lv.PodX - lv.AvB >= 60)
            {
                int hc = ((lv.AvB + lv.PodX) / 2 - St / 2) & ~3;
                l.Add(new Line { AlongZ = true, S0 = 8, S1 = g.D - 8, KerbA = hc + 2 - PaintClear, KerbB = hc + St - 2 + PaintClear,   // the painted lane starts 2 m in from each edge of a 20 m street
                     DirA = 0, DirB = 1, Avoid = cross });
                if (lv.StairSt > 0) l.Add(new Line { AlongZ = false, S0 = lv.AvB + 4, S1 = lv.PodX - 6, KerbA = lv.StairSt + 2 - PaintClear, KerbB = lv.StairSt + St - 2 + PaintClear, DirA = 2, DirB = 3, Avoid = new List<int> { hc, hc + St } });
            }
            return l;
        }

        // The wall foot nearest the station (offsets 0, -1, 1, -2, ...) within Window.
        static bool Pick(Dictionary<int, Spot> spots, int s, out Spot sp)
        {
            for (int o = 0; o <= (int)Window; o++)
                for (int sg = -1; sg <= 1; sg += 2)
                {
                    if (o == 0 && sg == 1) continue;
                    if (spots.TryGetValue(s + sg * o, out sp) && sp.Ok) return true;
                }
            sp = default; return false;
        }

        /// True when (x, z) is over a painted carriageway cell of the street view (UndercityFloor Lane).
        public static bool InLane(UndercityFloor.Plan f, float x, float z)
        {
            int ix = Mathf.FloorToInt(x), iz = Mathf.FloorToInt(z);
            return ix >= 0 && iz >= 0 && ix < f.W && iz < f.D && f.Kind[iz * f.W + ix] == UndercityFloor.Cell.Lane;
        }

        /// Every zebra crossing's footprint grown by CrossingPad (x, z, width, depth as a Rect with y = z).
        public static List<Rect> CrossingZones(UndercityFloor.Plan floor, RaidLevel lv)
        {
            var l = new List<Rect>();
            foreach (var r in UndercityFloor.Mark(floor, lv).Zones) l.Add(new Rect(r.x - CrossingPad, r.y - CrossingPad, r.width + 2f * CrossingPad, r.height + 2f * CrossingPad));
            return l;
        }

        // Rings a mast keeps out of: x, z, radius. Relays (splice reach + 5 m), vaults (8 m) and the Liberation zone (its radius + 2 m).
        static List<Vector3> Rings(RaidLevel lv)
        {
            var r = new List<Vector3>();
            foreach (var m in lv.Marks)
            {
                if (m.Kind == MarkKind.Relay) r.Add(new Vector3(m.X + 0.5f, m.Z + 0.5f, RelayTune.Reach + 5f));
                else if (m.Kind == MarkKind.Vault) r.Add(new Vector3(m.X + 0.5f, m.Z + 0.5f, 8f));
                else if (m.Kind == MarkKind.Liberation && m.Holds != null && m.Holds.Length > 0) r.Add(new Vector3(m.X + 0.5f, m.Z + 0.5f, m.Holds[0] + 2f));
            }
            return r;
        }

        /// The ring list, for the tests: (x, z, radius).
        public static List<Vector3> KeepOut(RaidLevel lv) => Rings(lv);

        // A foot on the kerb at this coordinate along the street: `kerb` is the footing's street-side edge. Floor under the footing, 14 m of open air over the footprint
        // (the footing's width and the whole arm, sampled every metre), the insertion, the extraction ring and the keep-out rings clear, no street crossing.
        static Spot Find(District d, VoxelGrid g, Vector3 ins, Vector3 ext, float extR, List<Vector3> rings, UndercityFloor.Plan floor, List<Rect> zones, Line L, int a, int dir, float kerb)
        {
            if (L.Avoid != null) for (int i = 0; i + 1 < L.Avoid.Count; i += 2) if (a >= L.Avoid[i] - 1 && a <= L.Avoid[i + 1] + 1) return default;
            var n = new Vector3(Dx[dir], 0, Dz[dir]); var t = new Vector3(-n.z, 0, n.x);
            var pos = (L.AlongZ ? new Vector3(kerb, 1f, a + 0.5f) : new Vector3(a + 0.5f, 1f, kerb)) + n * FootFront;   // kerb: the footing's street-side edge
            var foot = pos - n * ((FootFront + FootBack) * 0.5f);
            if ((pos - ins).sqrMagnitude < 12f * 12f) return default;
            var e = pos - ext; e.y = 0; if (e.magnitude < extR) return default;
            foreach (var r in rings) { var q = pos - new Vector3(r.x, pos.y, r.y); q.y = 0; if (q.magnitude < r.z) return default; }
            for (float s = -FootHalf; s <= FootHalf + 0.01f; s += 0.7f)
                for (float o = -FootBack - 0.1f; o <= ArmReach + 0.01f; o += 0.5f)
                {
                    var q = pos + t * s + n * o; int qx = Mathf.FloorToInt(q.x), qz = Mathf.FloorToInt(q.z);
                    if (!g.InBounds(qx, 0, qz)) return default;
                    foreach (var zr in zones) if (zr.Contains(new Vector2(q.x, q.z))) return default;   // VC1: no footing on or within CrossingPad of a zebra crossing
                    if (o <= -FootFront)
                    {   // VC2: the footing's street side stays PaintClear off the painted lane (the street view's Lane cells)
                        var pq = q + n * PaintClear * 0.97f; if (InLane(floor, pq.x, pq.z)) return default;
                        if (InLane(floor, q.x, q.z)) return default;
                    }
                    if (o <= -FootFront && g.Get(qx, 0, qz) == 0) return default;   // the footing stands on floor
                    for (int y = 1; y <= (int)Height; y++) if (g.Get(qx, y, qz) != 0) return default;
                }
            int fx = Mathf.FloorToInt(foot.x), fz = Mathf.FloorToInt(foot.z);
            return new Spot { Ok = true, X = fx, Y = 1, Z = fz, Chunk = StreetProps.FloorChunk(d, fx, 0, fz), At = pos };
        }
    }
}
