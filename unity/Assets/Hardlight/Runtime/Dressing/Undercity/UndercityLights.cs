using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using UnityEngine;

namespace Hardlight.Runtime.Dressing
{
    /// What UndercityLights added to a ground plan (counts for the tests and the log).
    public sealed class LightsReport { public int Masts, MastPools, DeckStrips, DeckPools, Floods, Sources; }

    // Map look wave 3 (kr0 2026-12-05): the night key of each zone, drawn through the ground plan's own merged meshes (no new object, no real-time Light, no new
    // material). View only; UndercityGround.Plan calls Add, UndercityGroundView mounts the result as it does the rest of the plan.
    //   L1  a sodium pool under each mast's lamp head (UndercityLightPlan) and a wet-street source for it, and a sodium lamp lens under the arm tip.
    //   L2  zone keys: cold white strips under the transit deck slab (a pool under every other one), and hard red and white floods on the podium rim and round
    //       the extraction plaza (a gunmetal post and head, an emissive lens, a hard-edged pool; the State's red and white, never pink or cyan).
    // Screen spill on the megablock streets is slice 1's `WetSources` (not touched here).
    public static class UndercityLights
    {
        public static readonly Color Sodium = new Color(1f, 0.55f, 0.16f), Cold = new Color(0.78f, 0.86f, 1f), FloodRed = new Color(1f, 0.10f, 0.05f), FloodWhite = new Color(0.9f, 0.93f, 1f);
        public const float MastPool = 9.5f, MastK = 0.40f, StripLen = 5f, StripStep = 8f, StripClear = 8f, StripPool = 8f, StripK = 0.30f;
        public const int MaxStrips = 200, RimStep = 36, PlazaFloods = 6;
        public const float FloodHeight = 7f, FloodThrow = 11f, FloodAlong = 9f, FloodAcross = 7f, FloodK = 0.5f, StreetMouthPad = 2f;

        public static void Add(GdPlan p, District d, int slab)
        {
            var r = new LightsReport(); p.Lights = r;
            if (d == null || d.Level == null) return;
            Masts(p, d, r);
            DeckStrips(p, d, r);
            Floods(p, d, slab, r);
        }

        // ---------------------------------------------------------------- L1
        /// VC3: the mast's pool centre: under the lamp head and PoolIn further into the street, so the bright core falls on the road and never on the footing plate.
        public const float PoolIn = 3f;
        static readonly int[] Ndx = { 1, -1, 0, 0 }, Ndz = { 0, 0, 1, -1 };
        public static Vector3 PoolCentre(LightMast m) => new Vector3(m.Lamp.x + Ndx[m.Dir] * PoolIn, m.Pos.y + 0.07f, m.Lamp.z + Ndz[m.Dir] * PoolIn);
        static void Masts(GdPlan p, District d, LightsReport r)
        {
            foreach (var m in UndercityLightPlan.Masts(d))
            {
                float y = m.Pos.y;
                var c = PoolCentre(m);
                Soft(GdPlan.Of(p.Pool, c.x, c.z), c, MastPool, MastPool * 0.9f, Sodium, MastK); r.MastPools++;
                p.Sources.Add(new HlNightPools.Src { Foot = new Vector3(c.x, y + 0.05f, c.z), H = 7f, W = 0.5f, C = Sodium * 0.6f, Wt = 12f }); r.Sources++;
                // the lamp lens: a flat sodium face under the arm tip (the head is dark by day, the glow material dims with it)
                var rot = Quaternion.Euler(0f, m.Yaw, 0f); var h = m.Pos + rot * new Vector3(0f, UndercityLightPlan.HeadY - 0.35f, -UndercityLightPlan.HeadStreet);
                var acc = GdPlan.Of(p.FixGlow, h.x, h.z); var col = UndercityGround.Hex(UndercityGround.Sodium).linear;
                acc.Quad(h + rot * new Vector3(-0.45f, 0f, -0.8f), h + rot * new Vector3(0.45f, 0f, -0.8f), h + rot * new Vector3(0.45f, 0f, 0.8f), h + rot * new Vector3(-0.45f, 0f, 0.8f), Vector3.down, col);
                r.Masts++;
            }
        }

        // ---------------------------------------------------------------- L2 under the deck
        /// The underside of the deck slab over (x, z): the lowest solid cell with air from the floor up to it, or -1 (a pillar, a ramp, no deck).
        public static int Underside(VoxelGrid g, int x, int z)
        {
            if (!g.InBounds(x, 0, z) || g.Get(x, 0, z) == 0) return -1;
            for (int y = 1; y <= RaidGen.DeckY; y++) if (g.Get(x, y, z) != 0) return y >= StripClear ? y : -1;
            return -1;
        }

        static void DeckStrips(GdPlan p, District d, LightsReport r)
        {
            var g = d.Grid; var lv = d.Level; if (lv.DeckW < 8) return;
            var cold = UndercityGround.Hex(UndercityGround.ColdWhite).linear;
            int[] xs = { lv.DeckX + lv.DeckW / 4, lv.DeckX + (3 * lv.DeckW) / 4 }; int k = 0;
            foreach (int x in xs)
                for (float z0 = 4f; z0 + StripLen < g.D - 4 && r.DeckStrips < MaxStrips; z0 += StripStep)
                {
                    int u = Underside(g, x, (int)z0); bool ok = u > 0;
                    for (int dz = 0; dz <= (int)StripLen && ok; dz++) ok = Underside(g, x, (int)z0 + dz) == u && Underside(g, x - 1, (int)z0 + dz) == u && Underside(g, x + 1, (int)z0 + dz) == u;
                    if (!ok) continue;
                    int ch = d.ChunkOf[g.Index(x, u, (int)z0)];
                    for (int dz = 1; dz <= (int)StripLen && ok; dz++) ok = d.ChunkOf[g.Index(x, u, (int)z0 + dz)] == ch;   // one strip, one span: it goes with that chunk
                    if (!ok || ch <= 0) continue;
                    float yy = u - 0.05f; if (!p.DeckGlow.TryGetValue(ch, out var acc)) p.DeckGlow[ch] = acc = new GdAcc();
                    acc.Quad(new Vector3(x - 0.25f, yy, z0), new Vector3(x + 0.75f, yy, z0), new Vector3(x + 0.75f, yy, z0 + StripLen), new Vector3(x - 0.25f, yy, z0 + StripLen), Vector3.down, cold); r.DeckStrips++;
                    if ((k++ & 1) == 0)
                    {
                        var c = new Vector3(x + 0.25f, 1.07f, z0 + StripLen * 0.5f);
                        Soft(GdPlan.Of(p.Pool, c.x, c.z), c, StripPool, StripPool * 0.8f, Cold, StripK); r.DeckPools++;
                        if (r.DeckPools % 2 == 0) { p.Sources.Add(new HlNightPools.Src { Foot = new Vector3(c.x, 1.05f, c.z), H = 4f, W = 0.5f, C = Cold * 0.45f, Wt = 8f }); r.Sources++; }
                    }
                }
        }

        // ---------------------------------------------------------------- L2 podium floods
        /// A podium cell a fixture can stand on: the slab's top with 9 m of air over it.
        public static bool PodiumCell(VoxelGrid g, RaidLevel lv, int slab, int x, int z)
        {
            if (x < lv.PodX + 2 || x >= g.W - 2 || z < 2 || z >= g.D - 2 || g.Get(x, slab, z) == 0) return false;
            for (int y = 1; y <= 9; y++) if (g.Get(x, slab + y, z) != 0) return false;
            return true;
        }

        /// True when z is in an east-west street's range (or the stair street's) grown by StreetMouthPad: the rim stays dark posts-free where a street meets the podium.
        public static bool InStreetMouth(RaidLevel lv, int z)
        {
            int St = RaidGen.St;
            if (lv.StairSt > 0 && z >= lv.StairSt - StreetMouthPad && z <= lv.StairSt + St + StreetMouthPad) return true;
            if (lv.Streets != null) foreach (int sz in lv.Streets) if (z >= sz - StreetMouthPad && z <= sz + St + StreetMouthPad) return true;
            return false;
        }

        static void Floods(GdPlan p, District d, int slab, LightsReport r)
        {
            var g = d.Grid; var lv = d.Level; if (lv.PodX <= 0 || lv.PodX >= g.W - 8 || slab <= 0) return;
            float surf = slab + 1f; int n = 0;
            for (int z = 24; z < g.D - 20; z += RimStep, n++)
            {
                int x = lv.PodX + 4;
                if (InStreetMouth(lv, z)) continue;
                if (!PodiumCell(g, lv, slab, x, z) || !PodiumCell(g, lv, slab, x + 2, z)) continue;
                Flood(p, new Vector3(x + 0.5f, surf, z + 0.5f), Vector3.right, (n & 1) == 0, r);
            }
            if (lv.Extract != null)
            {
                var c = new Vector3(lv.Extract[0] + 0.5f, surf, lv.Extract[2] + 0.5f); float rad = lv.ExtractR + 3f;
                for (int i = 0; i < PlazaFloods; i++)
                {
                    float a = (i + 0.5f) * Mathf.PI * 2f / PlazaFloods; var at = c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * rad;
                    if (!PodiumCell(g, lv, slab, (int)at.x, (int)at.z) || !PodiumCell(g, lv, slab, (int)(c.x + Mathf.Cos(a) * (rad - 4f)), (int)(c.z + Mathf.Sin(a) * (rad - 4f)))) continue;
                    Flood(p, at, -new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), (i & 1) == 0, r);
                }
            }
        }

        // One flood: a gunmetal post and head, an emissive lens on the face toward the aim, and a hard-edged pool thrown FloodThrow metres along it.
        static void Flood(GdPlan p, Vector3 foot, Vector3 aim, bool red, LightsReport r)
        {
            var gun = UndercityGround.Hex(UndercityState.Gunmetal).linear; var deep = UndercityGround.Hex(UndercityState.GunmetalDeep).linear;
            var lens = red ? UndercityGround.Hex(UndercityGround.StateRed).linear * 1.4f : UndercityGround.Hex(UndercityGround.ColdWhite).linear * 1.3f;
            lens.a = 1f;
            var rot = Quaternion.LookRotation(aim, Vector3.up); var lit = GdPlan.Of(p.Fix, foot.x, foot.z);
            Box(lit, foot + Vector3.up * (FloodHeight * 0.5f), Vector3.one, new Vector3(0.35f, FloodHeight, 0.35f), deep);
            var head = foot + Vector3.up * FloodHeight; Box(lit, head, aim, new Vector3(1.6f, 0.7f, 0.9f), gun);
            var f = head + aim * 0.47f; var up = Vector3.up * 0.25f; var side = rot * Vector3.right * 0.7f;
            GdPlan.Of(p.FixGlow, foot.x, foot.z).Quad(f - side - up, f + side - up, f + side + up, f - side + up, aim, lens);
            var col = red ? FloodRed : FloodWhite; var c = foot + aim * FloodThrow; c.y = foot.y + 0.07f;
            var u = rot * Vector3.right; var v = aim;
            Hard(GdPlan.Of(p.Pool, c.x, c.z), c, u, v, FloodAcross, FloodAlong, col, FloodK);   // u across the beam, v along it
            p.Sources.Add(new HlNightPools.Src { Foot = new Vector3(c.x, foot.y + 0.05f, c.z), H = 5f, W = 0.5f, C = col * 0.5f, Wt = 10f });
            r.Floods++; r.Sources++;
        }

        // ---------------------------------------------------------------- primitives
        static void Box(GdAcc a, Vector3 c, Vector3 facing, Vector3 s, Color col)
        {
            var rot = facing == Vector3.one ? Quaternion.identity : Quaternion.LookRotation(facing, Vector3.up); var h = s * 0.5f;
            Vector3 P(float x, float y, float z) => c + rot * new Vector3(x * h.x, y * h.y, z * h.z);
            a.Quad(P(-1, 1, -1), P(1, 1, -1), P(1, 1, 1), P(-1, 1, 1), Vector3.up, col);
            a.Quad(P(-1, -1, 1), P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), rot * Vector3.forward, col);
            a.Quad(P(-1, -1, -1), P(1, -1, -1), P(1, 1, -1), P(-1, 1, -1), rot * Vector3.back, col);
            a.Quad(P(1, -1, -1), P(1, -1, 1), P(1, 1, 1), P(1, 1, -1), rot * Vector3.right, col);
            a.Quad(P(-1, -1, -1), P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), rot * Vector3.left, col);
        }

        const int K = 14;
        /// A soft pool disc on the ground (the NeonHalo mesh: vertex colour is the strength, centre full, half radius 0.4, rim 0), the ground plan's own shape.
        public static void Soft(GdAcc acc, Vector3 c, float ru, float rv, Color col, float k)
        {
            int i0 = acc.V.Count; var full = col * k; full.a = 1f; var mid = col * (k * 0.4f); mid.a = 1f; var rim = new Color(0f, 0f, 0f, 1f);
            acc.Vert(c, full);
            for (int i = 0; i < K; i++) { float a = i * Mathf.PI * 2f / K; acc.Vert(c + new Vector3(Mathf.Cos(a) * ru, 0f, Mathf.Sin(a) * rv) * 0.5f, mid); }
            for (int i = 0; i < K; i++) { float a = i * Mathf.PI * 2f / K; acc.Vert(c + new Vector3(Mathf.Cos(a) * ru, 0f, Mathf.Sin(a) * rv), rim); }
            Fan(acc, i0);
        }

        /// A hard-edged pool: full strength out to 85% of the radius, then a short fall to 0 (a flood's cut, against the slum's soft sodium).
        /// u, v: the ellipse's axes with radii ru, rv.
        public static void Hard(GdAcc acc, Vector3 c, Vector3 u, Vector3 v, float ru, float rv, Color col, float k)
        {
            int i0 = acc.V.Count; var full = col * k; full.a = 1f; var edge = col * (k * 0.85f); edge.a = 1f; var rim = new Color(0f, 0f, 0f, 1f);
            acc.Vert(c, full);
            for (int i = 0; i < K; i++) { float a = i * Mathf.PI * 2f / K; acc.Vert(c + (u * Mathf.Cos(a) * ru + v * Mathf.Sin(a) * rv) * 0.85f, edge); }
            for (int i = 0; i < K; i++) { float a = i * Mathf.PI * 2f / K; acc.Vert(c + (u * Mathf.Cos(a) * ru + v * Mathf.Sin(a) * rv), rim); }
            Fan(acc, i0);
        }

        static void Fan(GdAcc acc, int i0)
        {
            for (int i = 0; i < K; i++)
            {
                int n = (i + 1) % K; acc.T.Add(i0); acc.T.Add(i0 + 1 + i); acc.T.Add(i0 + 1 + n);
                acc.T.Add(i0 + 1 + i); acc.T.Add(i0 + 1 + K + i); acc.T.Add(i0 + 1 + K + n);
                acc.T.Add(i0 + 1 + i); acc.T.Add(i0 + 1 + K + n); acc.T.Add(i0 + 1 + n);
            }
        }
    }
}
