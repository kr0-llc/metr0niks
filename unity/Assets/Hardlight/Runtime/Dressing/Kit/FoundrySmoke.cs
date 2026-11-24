using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardlight.Runtime.Dressing
{
    /// <summary>What a smoke source puts out: the cooling towers' vapour (pale, wide, slow), the stacks' smoke (charcoal billows, the
    /// furnace chimney's lit orange from its mouth at night) and the blast furnace's top fumes (small, brown, low).</summary>
    public enum SmokeKind : byte { Vapour, Smoke, Fume, Flue }

    /// <summary>One emitter: its kind, the hero it stands on, its mouth (world point, the hero's lip or mouth centre) and mouth radius, and
    /// the share of ember glow its low puffs take at night (0 none).</summary>
    public readonly struct SmokeSource
    {
        public readonly SmokeKind Kind; public readonly HeroPart Hero; public readonly Vector3 Mouth; public readonly float MouthR, Ember;
        /// <summary>`look smog` (F4): the bigger plumes' numbers (FoundrySmoke.Look); false is today's.</summary>
        public readonly bool Smog;
        public SmokeSource(SmokeKind kind, HeroPart hero, Vector3 mouth, float mouthR, float ember, bool smog = false) { Kind = kind; Hero = hero; Mouth = mouth; MouthR = mouthR; Ember = ember; Smog = smog; }
    }

    /// <summary>The Foundry's smoke and plumes (smoke slice, tech-artist 2026-11-23; BOARD "Foundry industrial scale", open item 2; the one new
    /// material the Foundry plans kept for it). View only: puffs rise from the heroes past the grid's edge (FoundryHeroes.Top), never from
    /// a grid cell, never hashed; GDD-D163's dropped steam vents stay dropped (no puff stands at a vent place). Pure: the sources, the puff
    /// layout (a hash of the puff index, no Rng, no clock) and the path each puff follows over its life, which Hardlight/Smoke's vertex
    /// shader computes the same way on the GPU (the mesh is static: every vertex of a puff sits on its source's mouth, the shader lifts,
    /// drifts, grows and billboards it by the sim clock _HlSkyT, so both co-op machines show the same plume at the same tick and photo mode
    /// freezes it). One mesh, one renderer, one material: 2 draw calls (forward and the depth-normals prepass the ink line reads), no
    /// shadow, no collider; quality low halves the puffs and drops the furnace fumes; reduced effects (F8) slow the clock to ReducedRate
    /// and stop the edge boil.</summary>
    public static class FoundrySmoke
    {
        /// <summary>The A/B switch in code (tests); `look smoke on|off` is LookProfile.Smoke.</summary>
        public static bool On = true;

        // ---- the budget
        /// <summary>Draw calls over all passes on the raid camera: ForwardLit and DepthNormals (no caster, no DepthOnly when the
        /// depth-normals prepass runs, which the ink line needs).</summary>
        public const int Draws = 2, Materials = 1;
        /// <summary>At most this many puffs (quads) in the mesh, any quality: 4 vertices and 2 triangles each.</summary>
        public const int MaxPuffs = 160;   // F4: was 96 (today's mesh holds 70 puffs); smog adds roof flues and longer plumes, 139 puffs, still one mesh, 2 draws

        // ---- puffs a source (quality high, quality low)
        public const int VapourPuffs = 12, SmokePuffs = 14, FumePuffs = 6;
        public const int VapourPuffsLow = 6, SmokePuffsLow = 7, FumePuffsLow = 0;
        /// <summary>`look smog` (F4): longer lives need more puffs for the same plume; the roof flues are small (FluePuffs a source).</summary>
        public const int VapourPuffsSmog = 16, SmokePuffsSmog = 20, FluePuffs = 9, VapourPuffsSmogLow = 8, SmokePuffsSmogLow = 10, FluePuffsLow = 5;
        /// <summary>The roof flues' mouths stand at least this far over the street (no puff crosses a sight line at unit height), and
        /// the lowest edge of any flue puff stays this high over it.</summary>
        public const float FlueMouthMin = 20f, FlueBottomMin = 12f;
        /// <summary>At most this many roof flues (spec: 4 to 6).</summary>
        public const int MaxFlues = 5;

        // ---- the clock
        /// <summary>The clock's rate under reduced effects (F8): the plumes keep moving, slower, and the edge boil stops.</summary>
        public const float ReducedRate = 0.35f;
        /// <summary>The one wind every plume leans on (xz, unit): east-north-east, away from the grid on the north and west sides where the
        /// sources stand.</summary>
        public static readonly Vector2 Wind = new Vector2(0.8f, 0.6f);

        // ---- each kind's puff: start and end radius as a share of the mouth radius (vapour) or in metres (smoke, fume), life in seconds
        // of the sim clock, rise and drift over the life (m), lateral spread (m), albedo
        public struct KindLook { public float Size0, Size1, Life, Rise, Drift, Spread; public Color Albedo; }

        /// <summary>The cooling towers' vapour: pale cream grey (the Lane ink, a touch warmer), half the lip's radius growing to 1.15 of it.</summary>
        public static readonly Color VapourAlbedo = new Color(0.80f, 0.79f, 0.84f);
        /// <summary>The stacks' smoke: charcoal with a violet cast (canon ASSET-090 and ASSET-093 billows), never black (the ink line is).</summary>
        public static readonly Color SmokeAlbedo = new Color(0.25f, 0.24f, 0.29f);
        /// <summary>The roof flues' smoke (F4): a soft grey close to the vapour's, so a flue puff reads as thin smoke, never a dark star or a hole.</summary>
        public static readonly Color FlueAlbedo = new Color(0.60f, 0.59f, 0.64f);
        /// <summary>The furnace's top fumes: a warm brown grey.</summary>
        public static readonly Color FumeAlbedo = new Color(0.40f, 0.35f, 0.36f);
        /// <summary>The ember under the furnace chimney's low puffs at night: Sodium (#ff9a2e, the street fog's lamp, HlFogRules.WarmHex).</summary>
        public static Color Ember => Feel.HlFogRules.WarmHex;
        /// <summary>The ink rim drawn inside each puff's edge, in pixels (the ink pass's own line fades past about 670 m, the plant towers' range).</summary>
        public const float RimPx = 1.6f;
        /// <summary>The ink rim's colour: the world line's deep indigo.</summary>
        public static readonly Color RimColour = new Color(0.10f, 0.09f, 0.15f);

        public static KindLook Look(SmokeKind k, float mouthR) => Look(k, mouthR, false);

        public static KindLook Look(SmokeSource s) => Look(s.Kind, s.MouthR, s.Smog);

        /// <summary>The puff's look. smog (F4, `look smog`): stack smoke 12 to 45 m wide rising 140 m over 22 s, vapour to match, the roof flues
        /// a smaller billow; off is today's numbers exactly.</summary>
        public static KindLook Look(SmokeKind k, float mouthR, bool smog) => k switch
        {
            SmokeKind.Vapour => smog ? new KindLook { Size0 = mouthR * 0.9f, Size1 = mouthR * 2.3f, Life = 26f, Rise = 140f, Drift = 280f, Spread = mouthR * 0.7f, Albedo = VapourAlbedo }
                                     : new KindLook { Size0 = mouthR * 0.5f, Size1 = mouthR * 1.15f, Life = 16f, Rise = 70f, Drift = 150f, Spread = mouthR * 0.5f, Albedo = VapourAlbedo },
            SmokeKind.Smoke => smog ? new KindLook { Size0 = 12f, Size1 = 45f, Life = 22f, Rise = 140f, Drift = 260f, Spread = 20f, Albedo = SmokeAlbedo }
                                    : new KindLook { Size0 = 6f, Size1 = 21f, Life = 11f, Rise = 55f, Drift = 120f, Spread = 14f, Albedo = SmokeAlbedo },
            SmokeKind.Flue => new KindLook { Size0 = 2.5f, Size1 = 9f, Life = 14f, Rise = 60f, Drift = 150f, Spread = 8f, Albedo = FlueAlbedo },
            _ => new KindLook { Size0 = 4f, Size1 = 11f, Life = 7f, Rise = 24f, Drift = 40f, Spread = 8f, Albedo = FumeAlbedo },
        };

        public static int PuffsOf(SmokeKind k, bool low) => PuffsOf(k, low, false);

        public static int PuffsOf(SmokeSource s, bool low) => PuffsOf(s.Kind, low, s.Smog);

        public static int PuffsOf(SmokeKind k, bool low, bool smog) => k switch
        {
            SmokeKind.Vapour => smog ? (low ? VapourPuffsSmogLow : VapourPuffsSmog) : low ? VapourPuffsLow : VapourPuffs,
            SmokeKind.Smoke => smog ? (low ? SmokePuffsSmogLow : SmokePuffsSmog) : low ? SmokePuffsLow : SmokePuffs,
            SmokeKind.Flue => low ? FluePuffsLow : FluePuffs,
            _ => low ? FumePuffsLow : FumePuffs,
        };

        /// <summary>The sources, at the heroes they stand on: vapour from the three cooling towers' lips (slice A's and the plant pair),
        /// smoke from the hero stack and the furnace works' chimney (that one with the ember), fumes from the blast furnace's head frame.
        /// Quality low keeps every source but the fumes.</summary>
        public static List<SmokeSource> Sources(bool low) => Sources(low, false, null);

        /// <summary>F4: under smog (`look smog`) the plumes are bigger (Look) and up to MaxFlues roof flues add to the heroes' sources: hall
        /// roofs and the scale house from the kit plan (buildings; null leaves none). Smog off is today's list.</summary>
        public static List<SmokeSource> Sources(bool low, bool smog, IList<KitBuildingInfo> buildings)
        {
            var l = new List<SmokeSource>
            {
                new SmokeSource(SmokeKind.Vapour, HeroPart.Tower, FoundryHeroes.Top(HeroPart.Tower), FoundryHeroes.TowerLipD * 0.5f, 0f),
                new SmokeSource(SmokeKind.Vapour, HeroPart.PlantTowerA, FoundryHeroes.Top(HeroPart.PlantTowerA), FoundryHeroes.TowerLipD * 0.5f * FoundryHeroes.PlantAH / FoundryHeroes.TowerH, 0f),
                new SmokeSource(SmokeKind.Vapour, HeroPart.PlantTowerB, FoundryHeroes.Top(HeroPart.PlantTowerB), FoundryHeroes.TowerLipD * 0.5f * FoundryHeroes.PlantBH / FoundryHeroes.TowerH, 0f),
                new SmokeSource(SmokeKind.Smoke, HeroPart.Stack, FoundryHeroes.Top(HeroPart.Stack), FoundryHeroes.StackTopD * 0.5f, 0f),
                new SmokeSource(SmokeKind.Smoke, HeroPart.Chimney, FoundryHeroes.Top(HeroPart.Chimney), FoundryHeroes.ChimTopD * 0.5f * FoundryHeroes.WorksS, 1f),
            };
            if (!low) l.Add(new SmokeSource(SmokeKind.Fume, HeroPart.Furnace, FoundryHeroes.Top(HeroPart.Furnace), 6f, 0.5f));
            if (!smog) return l;
            for (int i = 0; i < l.Count; i++) { var o = l[i]; l[i] = new SmokeSource(o.Kind, o.Hero, o.Mouth, o.MouthR, o.Ember, true); }
            if (buildings != null) l.AddRange(Flues(buildings));
            return l;
        }

        /// <summary>F4's roof flues: up to MaxFlues, one on the scale house and the rest on hall roofs spread along x (every k-th hall by
        /// X0 then Z0, so the choice is stable and spread over the district). The mouth stands on the roof's middle at the roof height plus
        /// 5 m (a flue stack), never under FlueMouthMin over the street. View only.</summary>
        public static List<SmokeSource> Flues(IList<KitBuildingInfo> buildings)
        {
            var res = new List<SmokeSource>();
            var halls = new List<KitBuildingInfo>();
            bool house = false; KitBuildingInfo sh = default;
            foreach (var b in buildings)
            {
                if (b.Rect.W <= 0 || b.Rect.D <= 0) continue;
                if (b.Kind == KitBuilding.Hall) halls.Add(b);
                else if (b.Kind == KitBuilding.ScaleHouse && !house) { house = true; sh = b; }
            }
            halls.Sort((u, w) => u.Rect.X0 != w.Rect.X0 ? u.Rect.X0.CompareTo(w.Rect.X0) : u.Rect.Z0.CompareTo(w.Rect.Z0));
            int want = MaxFlues - (house ? 1 : 0), n = Mathf.Min(want, halls.Count);
            for (int i = 0; i < n; i++) res.Add(Flue(halls[Mathf.Min(halls.Count - 1, (int)((i + 0.5f) * halls.Count / n))], 2.4f));
            if (house) res.Add(Flue(sh, 1.6f));
            return res;
        }

        static SmokeSource Flue(KitBuildingInfo b, float mouthR)
        {
            float y = Mathf.Max(FlueMouthMin + 12f, FoundryHeroes.Ground + b.Height + 12f);
            return new SmokeSource(SmokeKind.Flue, HeroPart.Tower, new Vector3(b.Rect.X0 + b.Rect.W * 0.5f, y, b.Rect.Z0 + b.Rect.D * 0.5f), mouthR, 0f, true);
        }

        /// <summary>A puff's fixed numbers: its phase along the life (evenly spaced, a little jitter) and its seed (0..1), a hash of the
        /// source index and the puff index.</summary>
        public static void PuffOf(int source, int puff, int count, out float phase, out float seed)
        {
            uint h = (uint)(source * 73856093) ^ (uint)(puff * 19349663) ^ 0x9E3779B9u;
            h ^= h >> 16; h *= 0x7feb352du; h ^= h >> 15; h *= 0x846ca68bu; h ^= h >> 16;
            seed = (h & 0xffffff) / 16777216f;
            phase = (puff + 0.35f * (((h >> 8) & 0xff) / 255f - 0.5f)) / count;
            phase -= Mathf.Floor(phase);
        }

        /// <summary>A puff's centre at age a (0..1 over its life), as Hardlight/Smoke's vertex shader computes it: an eased rise, a drift
        /// downwind that bends the plume over (age^1.6), a lateral spread by its seed, and a start inside the mouth.</summary>
        public static Vector3 CentreAt(SmokeSource s, float seed, float a)
        {
            var k = Look(s);
            float e = 1f - (1f - a) * (1f - a);
            float ang = seed * 6.2831853f, rr = Frac(seed * 7.31f) * 2f - 1f;
            var lat = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * rr;
            return s.Mouth + new Vector3(0f, k.Rise * e, 0f) + new Vector3(Wind.x, 0f, Wind.y) * (k.Drift * Mathf.Pow(a, 1.6f))
                + lat * (k.Spread * a + s.MouthR * 0.4f);
        }

        /// <summary>A puff's radius at age a: grows from Size0 (with a quick swell from 40% over the first 12% of its life) toward
        /// Size1 and shrinks away over the last quarter (the plume thins out, no pop).</summary>
        public static float RadiusAt(SmokeSource s, float a)
        {
            var k = Look(s);
            float r = Mathf.Lerp(k.Size0, k.Size1, Mathf.Sqrt(a));
            return r * (0.4f + 0.6f * Mathf.SmoothStep(0f, 1f, a / 0.12f)) * (1f - Mathf.SmoothStep(0f, 1f, (a - 0.75f) / 0.25f));
        }

        static float Frac(float v) => v - Mathf.Floor(v);

        /// <summary>The farthest a puff of s reaches from its mouth (centre travel plus radius), for the mesh bounds and the tests.</summary>
        public static float Reach(SmokeSource s)
        {
            var k = Look(s);
            return Mathf.Sqrt(k.Rise * k.Rise + k.Drift * k.Drift) + k.Spread + s.MouthR * 0.4f + k.Size1;
        }

        static readonly List<Vector3> V = new List<Vector3>(MaxPuffs * 4);
        static readonly List<Vector4> U0 = new List<Vector4>(MaxPuffs * 4), U1 = new List<Vector4>(MaxPuffs * 4), U2 = new List<Vector4>(MaxPuffs * 4);
        static readonly List<Color32> C = new List<Color32>(MaxPuffs * 4);
        static readonly List<int> T = new List<int>(MaxPuffs * 6);
        static readonly Vector2[] Corners = { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(1, 1), new Vector2(-1, 1) };

        /// <summary>Fills m with every puff of the sources (quality low: fewer); returns the puff count. Each puff is one quad whose four
        /// vertices sit on the source's mouth (POSITION), uv0 = corner xy, phase, seed; uv1 = size0, size1, life, ember; uv2 = rise, drift,
        /// spread, mouth radius; colour = the albedo (linear). The bounds cover every puff's whole path (the shader moves them; Unity culls by these).</summary>
        public static int Fill(Mesh m, bool low) => Fill(m, low, false, null);

        /// <summary>Fill with F4's smog sizes and roof flues (smog true; buildings the kit plan's, or null).</summary>
        public static int Fill(Mesh m, bool low, bool smog, IList<KitBuildingInfo> buildings)
        {
            V.Clear(); U0.Clear(); U1.Clear(); U2.Clear(); C.Clear(); T.Clear();
            var src = Sources(low, smog, buildings);
            var b = new Bounds(); bool any = false;
            int puffs = 0;
            for (int si = 0; si < src.Count; si++)
            {
                var s = src[si]; var k = Look(s);
                int n = PuffsOf(s, low);
                Color32 col = k.Albedo.linear;   // linear, as the kit's vertex colours (the project is linear)
                for (int p = 0; p < n && puffs < MaxPuffs; p++, puffs++)
                {
                    PuffOf(si, p, n, out float phase, out float seed);
                    int v0 = V.Count;
                    foreach (var c in Corners)
                    {
                        V.Add(s.Mouth); C.Add(col);
                        U0.Add(new Vector4(c.x, c.y, phase, seed));
                        U1.Add(new Vector4(k.Size0, k.Size1, k.Life, s.Ember));
                        U2.Add(new Vector4(k.Rise, k.Drift, k.Spread, s.MouthR));
                    }
                    T.Add(v0); T.Add(v0 + 2); T.Add(v0 + 1); T.Add(v0); T.Add(v0 + 3); T.Add(v0 + 2);
                }
                float r = Reach(s);
                var sb = new Bounds(s.Mouth + new Vector3(Wind.x, 0f, Wind.y) * (k.Drift * 0.5f) + Vector3.up * (k.Rise * 0.5f), Vector3.one * (2f * (r + 0.5f * k.Size1)));   // + the quad's corners past the round (up to r * sqrt 2 on screen)
                if (!any) { b = sb; any = true; } else b.Encapsulate(sb);
            }
            m.Clear();
            m.indexFormat = IndexFormat.UInt16;
            m.SetVertices(V); m.SetColors(C);
            m.SetUVs(0, U0); m.SetUVs(1, U1); m.SetUVs(2, U2);
            m.SetTriangles(T, 0, false);
            m.bounds = b;
            return puffs;
        }
    }
}
