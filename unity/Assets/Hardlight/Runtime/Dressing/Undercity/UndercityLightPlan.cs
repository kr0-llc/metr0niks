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
    // capped at 6. Pure: a function of the district's grid and level, no view type read. The pole stands on the kerb line KerbIn metres inside the street's edge
    // (so out of the walk lane's middle where the street is wide, and 1.8 m off the edge of a 20 m street), the arm reaches over the street above the 11 m
    // headroom. A foot needs open ground (floor under the pole, 14 m of clear air over the whole footprint), the insertion and the extraction ring clear and
    // the ground floor (y 0, never a deck). Each kerb picks the phase of its stations that wastes the fewest of them (a mouth or a crossing is no
    // place for a pole) and a station takes the nearest good foot within Window metres. Placement only: UndercityLights draws the pools, StreetProps adds the props.
    public static class UndercityLightPlan
    {
        public const float Spacing = 30f, Window = 3f, Height = 14f, ArmLow = 11f, Depth = 5.9f, Wide = 2.8f, KerbIn = 3f, PoleOut = 1.8f;
        /// The lamp head in the mast's own frame: over the arm tip, 0.7 m under the top.
        public const float HeadY = 13.3f, HeadOut = 2.3f;
        public static readonly string[] LineNames = { "avenue", "x440", "approach" };

        struct Line { public bool AlongZ; public int S0, S1, KerbA, KerbB, DirA, DirB; public List<int> Avoid; }   // Avoid: lo, hi pairs along the street (a crossing's carriageway: no pole in it)
        struct Spot { public bool Ok; public int X, Y, Z, Chunk; public Vector3 At; }   // At: the mast's base centre (its pole is PoleOut behind it)

        static District cacheFor; static List<LightMast> cache;

        public static List<LightMast> Masts(District d)
        {
            if (d == null || d.Level == null || d.Level.Profile != ProfileId.Undercity) return new List<LightMast>();
            if (cacheFor == d && cache != null) return cache;
            var list = new List<LightMast>(); var g = d.Grid; var lv = d.Level;
            var lines = Lines(lv, g);
            var ins = Billboards.InsertPoint(lv);
            Vector3 ext = lv.Extract != null ? new Vector3(lv.Extract[0] + 0.5f, lv.Extract[1], lv.Extract[2] + 0.5f) : new Vector3(-999, 0, -999);
            float extR = lv.ExtractR + 3f; 
            for (int li = 0; li < lines.Count; li++)
            {
                var L = lines[li];
                for (int k = 0; k < 2; k++)
                {
                    int dir = k == 0 ? L.DirA : L.DirB, kerb = k == 0 ? L.KerbA : L.KerbB;
                    var spots = new Dictionary<int, Spot>();
                    for (int a = L.S0 - (int)Window; a <= L.S1 + (int)Window; a++) spots[a] = Find(d, g, ins, ext, extR, L, a, dir, kerb);
                    int bestPh = 0, bestN = -1;
                    for (int ph = 0; ph < (int)Spacing; ph++)
                    {
                        int n = 0; for (int s = L.S0 + ph + (k == 1 ? (int)(Spacing / 2f) : 0); s <= L.S1; s += (int)Spacing) if (Pick(spots, s, out _)) n++;
                        if (n > bestN) { bestN = n; bestPh = ph; }
                    }
                    for (int s = L.S0 + bestPh + (k == 1 ? (int)(Spacing / 2f) : 0); s <= L.S1; s += (int)Spacing)
                    {
                        if (!Pick(spots, s, out var sp)) continue;
                        var n = new Vector3(Dx[dir], 0, Dz[dir]); float yaw = Quaternion.LookRotation(n, Vector3.up).eulerAngles.y;
                        var pos = new Vector3(sp.At.x, 1f, sp.At.z);
                        list.Add(new LightMast { Pos = pos, Yaw = yaw, Dir = dir, Line = li, Kerb = k, Chunk = sp.Chunk, Cx = sp.X, Cy = sp.Y, Cz = sp.Z, Lamp = pos + Quaternion.Euler(0, yaw, 0) * new Vector3(0f, HeadY, HeadOut) });
                    }
                }
            }
            cacheFor = d; cache = list;
            return list;
        }

        static readonly int[] Dx = { 1, -1, 0, 0 }, Dz = { 0, 0, 1, -1 };

        // The streets that carry the rhythm. The avenue is the whole AvA..AvB band; x440 is the band-4 north-south street the skybridge hump crosses (RaidGen's
        // own formula); the podium approach is the east-west stair street between the avenue and the podium wall.
        static List<Line> Lines(RaidLevel lv, VoxelGrid g)
        {
            var l = new List<Line>(); int St = RaidGen.St;
            var cross = new List<int>(); if (lv.Streets != null) foreach (int sz in lv.Streets) { cross.Add(sz); cross.Add(sz + St); }   // the east-west streets' z ranges
            if (lv.AvB - lv.AvA >= 20) l.Add(new Line { AlongZ = true, S0 = 8, S1 = g.D - 8, KerbA = lv.AvA + (int)KerbIn, KerbB = lv.AvB - (int)KerbIn, DirA = 0, DirB = 1, Avoid = cross });
            if (lv.MapName != null && lv.PodX - lv.AvB >= 60)
            {
                int hc = ((lv.AvB + lv.PodX) / 2 - St / 2) & ~3;
                l.Add(new Line { AlongZ = true, S0 = 8, S1 = g.D - 8, KerbA = hc + 2, KerbB = hc + St - 2, DirA = 0, DirB = 1, Avoid = cross });
                if (lv.StairSt > 0) l.Add(new Line { AlongZ = false, S0 = lv.AvB + 4, S1 = lv.PodX - 6, KerbA = lv.StairSt + 2, KerbB = lv.StairSt + St - 2, DirA = 2, DirB = 3, Avoid = new List<int> { hc, hc + St } });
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

        // A foot on the kerb at this coordinate along the street: floor under the pole and the footprint's width, 14 m of open air over the pole, the arm and
        // the lamp (the footprint sampled every metre), the insertion and the extraction ring clear.
        static Spot Find(District d, VoxelGrid g, Vector3 ins, Vector3 ext, float extR, Line L, int a, int dir, int kerb)
        {
            if (L.Avoid != null) for (int i = 0; i + 1 < L.Avoid.Count; i += 2) if (a >= L.Avoid[i] - 1 && a <= L.Avoid[i + 1] + 1) return default;
            var n = new Vector3(Dx[dir], 0, Dz[dir]); var t = new Vector3(-n.z, 0, n.x);
            var pole = L.AlongZ ? new Vector3(kerb + 0.5f, 1f, a + 0.5f) : new Vector3(a + 0.5f, 1f, kerb + 0.5f);
            var at = pole + n * PoleOut;
            if (!g.InBounds((int)pole.x, 0, (int)pole.z) || g.Get((int)pole.x, 0, (int)pole.z) == 0) return default;
            if ((at - ins).sqrMagnitude < 12f * 12f) return default;
            var e = at - ext; e.y = 0; if (e.magnitude < extR) return default;
            for (float s = -(Wide * 0.5f + 0.5f); s <= Wide * 0.5f + 0.5f; s += 1f)
                for (float o = -PoleOut - 0.5f; o <= Depth - PoleOut + 0.01f; o += 1f)
                {
                    var q = at + t * s + n * o; int qx = Mathf.FloorToInt(q.x), qz = Mathf.FloorToInt(q.z);
                    if (!g.InBounds(qx, 0, qz)) return default;
                    if (o < 1f && g.Get(qx, 0, qz) == 0) return default;   // the pole's own ground is floor
                    for (int y = 1; y <= (int)Height; y++) if (g.Get(qx, y, qz) != 0) return default;
                }
            int chunk = StreetProps.FloorChunk(d, (int)pole.x, 0, (int)pole.z);
            return new Spot { Ok = true, X = (int)pole.x, Y = 1, Z = (int)pole.z, Chunk = chunk, At = at };
        }
    }
}
