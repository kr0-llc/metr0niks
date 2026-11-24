using System;
using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Runtime.Dressing;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Hardlight.Runtime.Feel
{
    /// <summary>A hot metal face: a flat quad centred on a vat mouth, tap hole, slag crust or ladle lip. Normal up lays it flat (half.x along x, half.y along z),
    /// Normal zero stands it up facing the lens (a ladle mouth glow, kind 4), else it stands on a wall facing Normal (half.x across, half.y up). Exponent 2 is a disc, 4 a rounded box.</summary>
    public struct HotFace { public Vector3 Centre, Normal; public Vector2 Half; public float Exponent; }
    /// <summary>A scenery pool on the street under a real slag hazard: an ellipse of half sizes on the hazard's own rect (Hazard indexes Raid.Hazards).</summary>
    public struct MoltenPool { public Vector3 Centre; public Vector2 Half; public int Hazard; }
    /// <summary>A light-shaft card: a trapezoid from Top (narrow, TopW) down to Bottom (wide, BottomW), its width along Side (a horizontal unit vector).</summary>
    public struct MoltenShaft { public Vector3 Top, Bottom, Side; public float TopW, BottomW; }
    /// <summary>A pour: a stream of Width from Top down to Bottom, drawn face on to the lens.</summary>
    public struct MoltenPour { public Vector3 Top, Bottom; public float Width; }

    // F3 molten glow (tech-artist 2026-11-24, feedback/synthetic/tech-artist/2026-11-24-foundry-megafactory-look.md P3). Under `look smog` only the Foundry
    // shows its metal as molten: two-band hot faces on the vats, tap holes and slag carts that stand on the map, a pour at the furnace gate's ladle crane, a
    // few light-shaft cards, and a soft pool on the street under each slag hazard that is still armed. Everything is flat quads in ONE mesh and ONE
    // transparent draw (Hardlight/Molten); with smog off nothing is built and nothing draws, so the game is exactly what it was. View only: nothing here is
    // read by the sim, nothing is hashed, no light, no shadow, no collider.
    // Hazard honesty (GDD-D131, D165): a pool is built ONLY on a Pour hazard's own rect, is soft, flat and unrimmed (the shader gives it no edge line), and
    // vanishes the moment its hazard tells, burns or is spent, so the scenery never shows a pool the hazard is not about to make and never sits under the
    // hazard's own outline (HazardFx draws that, unchanged). A pour and a shaft stand in the air and never lie on the floor.
    public static class MoltenRules
    {
        /// <summary>Counts: desktop and web (halved, as the lamp halos). Faces: vat mouths, tap holes, slag crusts together.</summary>
        public const int MaxPools = 8, MaxPoolsWeb = 4, MaxShafts = 6, MaxShaftsWeb = 3, MaxFaces = 24, MaxFacesWeb = 12;
        public static int PoolCap(bool web) => web ? MaxPoolsWeb : MaxPools;
        public static int ShaftCap(bool web) => web ? MaxShaftsWeb : MaxShafts;
        public static int FaceCap(bool web) => web ? MaxFacesWeb : MaxFaces;

        /// <summary>The molten look shows: the Foundry with `look smog` on (HlDayNight.SmogFor), never on quality low.</summary>
        public static bool Wanted(bool foundry, bool smog, bool low) => foundry && smog && !low;

        /// <summary>The two bands (art hexes): a white-yellow core in an orange band.</summary>
        public static readonly Color CoreHex = HlPalette.Hex("ffd08a"), BandHex = HlPalette.Hex("ff7a1e"), ShaftHex = HlPalette.Hex("ffc266");

        /// <summary>The pool is the hazard's rect scaled by this (the glow ends inside the rect, so it never spills past where the slag would lie).</summary>
        public const float PoolFill = 0.8f;
        /// <summary>Metres a pool lies over the street (z-fight only; the pass does not write depth).</summary>
        public const float PoolLift = 0.12f;
        /// <summary>The pool's colour share (premultiplied cover) and a shaft's: well under a hazard's own pool, about 10 to 15 % for a shaft.</summary>
        public const float PoolCover = 0.5f, ShaftCover = 0.3f;
        /// <summary>A shaft's height over its floor, its width at the source and at the floor, and its slant (m along x and z from source to floor).</summary>
        public const float ShaftH = 26f, ShaftTopW = 6f, ShaftBottomW = 20f, ShaftSlantX = -7f, ShaftSlantZ = -4f;
        /// <summary>The pour: from the last gantry ladle, its lip this far out from the rim and this far under it, its width.</summary>
        public const float PourOut = 0.6f, PourLipDrop = 0.9f, PourWidth = 1.8f;
        /// <summary>A vat's mouth: the sim marks sit at the deck, the vat is VatH tall; the glow is a disc of this radius on the rim.</summary>
        public const float VatMouthR = 1.7f, VatGlowH = 2.2f, VatGlowLift = 1.3f;
        /// <summary>The material's gains: core, band, pool cover, shaft cover.</summary>
        public static readonly Vector4 Gain = new Vector4(2.2f, 1.3f, PoolCover, ShaftCover);

        /// <summary>The state a pool shows under: only an armed hazard's pool glows (its tell, its burn and its spent state are HazardFx's own).</summary>
        public static bool PoolShows(HazardState s) => s == HazardState.Armed;
    }

    /// <summary>The sites the molten look draws, found from the map as it stands (pure: nothing here is built, Unity-free but for the vectors).</summary>
    public sealed class MoltenSites
    {
        public readonly List<HotFace> Faces = new List<HotFace>();
        public readonly List<MoltenPool> Pools = new List<MoltenPool>();
        public readonly List<MoltenShaft> Shafts = new List<MoltenShaft>();
        public readonly List<MoltenPour> Pours = new List<MoltenPour>();

        /// <summary>Finds the sites: vat mouths from the marks, a pour and a shaft at the crane hook (hook: x, deck y, z; null for none), shafts over each pair of
        /// vats and over the molten stops, pools on the Pour hazards' rects, then the extra faces (tap holes, slag crusts). floorAt(x, z, fromY) is the street
        /// under a point. Counts are capped for the platform.</summary>
        public static MoltenSites Collect(IList<Mark> marks, int vatH, int[] craneHook, IList<Vector2> moltenStops, IList<ConvoyHazard> hazards,
            Func<float, float, float, float> floorAt, IList<HotFace> extraFaces, bool web)
        {
            var s = new MoltenSites();
            var vats = new List<Vector3>();
            if (marks != null)
                foreach (var m in marks)
                    if (m.Kind == MarkKind.Vat) { var c = FoundryLandmarks.VatMouth(m, vatH); vats.Add(c); s.Faces.Add(new HotFace { Centre = c + Vector3.up * MoltenRules.VatGlowLift, Normal = Vector3.zero, Half = new Vector2(MoltenRules.VatMouthR * 1.6f, MoltenRules.VatGlowH), Exponent = 2f }); }
            if (extraFaces != null) foreach (var f in extraFaces) s.Faces.Add(f);
            if (s.Faces.Count > MoltenRules.FaceCap(web)) s.Faces.RemoveRange(MoltenRules.FaceCap(web), s.Faces.Count - MoltenRules.FaceCap(web));

            int shaftCap = MoltenRules.ShaftCap(web); var shaftAt = new List<Vector2>();
            if (vats.Count > 0)
            {
                // the pour: from the lip of the last ladle on the gantry (its street-facing side), falling to whatever is under it
                var v = vats[vats.Count - 1]; float lx = v.x, lz = v.z - (MoltenRules.VatMouthR + MoltenRules.PourOut), ly = v.y - MoltenRules.PourLipDrop, fl = floorAt(lx, lz, ly) + 0.3f;
                if (fl < ly - 1f) s.Pours.Add(new MoltenPour { Top = new Vector3(lx, ly, lz), Bottom = new Vector3(lx, fl, lz), Width = MoltenRules.PourWidth });
            }
            if (craneHook != null && craneHook.Length >= 3) shaftAt.Add(new Vector2(craneHook[0], craneHook[2]));
            for (int i = 0; i + 1 < vats.Count; i += 2) shaftAt.Add(new Vector2((vats[i].x + vats[i + 1].x) * 0.5f, (vats[i].z + vats[i + 1].z) * 0.5f));   // a pair of vats shares a shaft
            if (moltenStops != null) foreach (var p in moltenStops) shaftAt.Add(p);
            for (int i = 0; i < shaftAt.Count && s.Shafts.Count < shaftCap; i++)
            {
                var p = shaftAt[i]; float top = (i == 0 && craneHook != null ? craneHook[1] : (vats.Count > 0 ? vats[0].y : 14f)) + MoltenRules.ShaftH;
                float bx = p.x + MoltenRules.ShaftSlantX, bz = p.y + MoltenRules.ShaftSlantZ;
                float floor = floorAt(bx, bz, top);
                s.Shafts.Add(new MoltenShaft { Top = new Vector3(p.x, top, p.y), Bottom = new Vector3(bx, floor, bz), Side = (i & 1) == 0 ? Vector3.right : Vector3.forward, TopW = MoltenRules.ShaftTopW, BottomW = MoltenRules.ShaftBottomW });
            }

            if (hazards != null)
                for (int hi = 0; hi < hazards.Count && s.Pools.Count < MoltenRules.PoolCap(web); hi++)
                {
                    var hz = hazards[hi]; if (hz?.Rec == null || hz.Rec.Kind != HazardKind.Pour || hz.Rec.Rects == null) continue;
                    foreach (var r in hz.Rec.Rects)
                    {
                        if (r == null || s.Pools.Count >= MoltenRules.PoolCap(web)) continue;
                        s.Pools.Add(new MoltenPool { Centre = new Vector3((r.X0 + r.X1) * 0.5f, r.Y + MoltenRules.PoolLift, (r.Z0 + r.Z1) * 0.5f), Half = new Vector2((r.X1 - r.X0) * 0.5f * MoltenRules.PoolFill, (r.Z1 - r.Z0) * 0.5f * MoltenRules.PoolFill), Hazard = hi });
                    }
                }
            return s;
        }
    }

    /// <summary>The molten glow's one mesh and one draw (see MoltenRules). Mounted by HlLook; draws only while MoltenRules.Wanted.</summary>
    public sealed class HlMoltenGlow : MonoBehaviour
    {
        HlRunner runner;
        Mesh mesh; Material mat; bool shaderMissing, shown; HlMoltenPass pass; bool hooked;
        Raid builtRaid; bool builtWant, builtLow, builtWeb; GameObject builtHeroes;
        Color[] colours; readonly List<int> poolFirst = new List<int>(); readonly List<int> poolHazard = new List<int>(); int hazardSig = -1; int faceCount, quadCount;
        static readonly int CoreId = Shader.PropertyToID("_MoltenCore"), BandId = Shader.PropertyToID("_MoltenBand"), ShaftId = Shader.PropertyToID("_MoltenShaft"), GainId = Shader.PropertyToID("_MoltenGain");

        public bool Shown => shown && mesh != null && pass != null;
        /// <summary>The mesh now drawn (null when none): tests read it.</summary>
        public Mesh Mesh => Shown ? mesh : null;
        public Material Material => mat;
        /// <summary>The render pass that draws the mesh: one DrawMesh, one material.</summary>
        public HlMoltenPass Pass => pass;
        public int Quads => Shown ? quadCount : 0;
        public int Faces => Shown ? faceCount : 0;
        public int PoolQuads => Shown ? poolFirst.Count : 0;
        public MoltenSites Sites { get; private set; }

        public void Init(HlRunner r)
        {
            runner = r;
            if (Application.isPlaying) { RenderPipelineManager.beginCameraRendering += Enqueue; hooked = true; }
        }

        void Enqueue(ScriptableRenderContext ctx, Camera cam)
        {
            if (!Shown || mat == null || cam == null || cam.cameraType != CameraType.Game) return;
            if (runner != null && runner.Cam != null && cam != runner.Cam) return;
            pass.Mesh = mesh; pass.Material = mat;
            cam.GetUniversalAdditionalCameraData().scriptableRenderer?.EnqueuePass(pass);
        }

        void LateUpdate()
        {
            var raid = runner != null ? runner.Raid : null;
            var dv = runner != null ? runner.DistrictView : null;
            Sync(raid, HlFogRules.IsFoundry(raid), HlDayNight.SmogFor(HlFogRules.IsFoundry(raid), HlFogRules.UndercityLook(raid)), LookProfile.LowQuality, HlFogRules.Web, dv != null ? dv.FoundryHeroesRoot : null);
        }

        /// <summary>Builds, rebuilds or hides the glow for this state (tests call it with a raid of their own).</summary>
        public void Sync(Raid raid, bool foundry, bool smog, bool low, bool web, GameObject heroesRoot)
        {
            bool want = MoltenRules.Wanted(foundry, smog, low) && raid != null && raid.Level != null;
            if (want != builtWant || raid != builtRaid || low != builtLow || web != builtWeb || heroesRoot != builtHeroes)
            {
                builtWant = want; builtRaid = raid; builtLow = low; builtWeb = web; builtHeroes = heroesRoot;
                if (!want) shown = false;
                else Build(raid, web, heroesRoot != null);
            }
            if (Shown && raid != null) UpdatePools(raid);
        }

        static int Signature(IList<ConvoyHazard> hz)
        {
            int h = 17; if (hz != null) for (int i = 0; i < hz.Count; i++) h = h * 31 + (int)hz[i].State + 1; return h;
        }

        void Build(Raid raid, bool web, bool heroes)
        {
            if (mat == null && !shaderMissing) { mat = MakeMaterial(); shaderMissing = mat == null; }
            if (mat == null) { shown = false; return; }
            var lv = raid.Level; var mission = lv != null ? lv.Mission : null;
            var extra = new List<HotFace>();
            if (heroes) FoundryHeroes.TapFaces(extra);
            if (lv != null && lv.Foundry != null) ConvoyLevelDressing.SlagCrustFaces(lv.Foundry, raid.Truck != null ? raid.Truck.Y : 1f, extra);
            var stops = new List<Vector2>();
            if (mission != null && mission.Stops != null)
                foreach (var st in mission.Stops) if (st.Kind == StopKind.SlagSpill) stops.Add(new Vector2(st.X, st.Z));
            Sites = MoltenSites.Collect(lv != null ? lv.Marks : null, DistrictProfile.Foundry.VatH, mission != null ? mission.CraneHook : null, stops, raid.Hazards,
                (x, z, y) => raid.FloorAt(x, z, 1f, y), extra, web);
            if (mesh == null) mesh = new Mesh { name = "hl molten glow", indexFormat = IndexFormat.UInt16 };
            Fill(mesh, Sites);
            if (pass == null) pass = new HlMoltenPass();
            hazardSig = -1; shown = true;
            UpdatePools(raid);
            Debug.Log($"[kit] molten glow: {quadCount} quads ({faceCount} hot faces, {Sites.Pours.Count} pours, {Sites.Shafts.Count} shafts, {Sites.Pools.Count} pools), {mesh.vertexCount} vertices, 1 draw");
        }

        // Each quad: 4 vertices; colour g the phase (0..1), a the cover; uv0 the corner (face and pool -1..1, shaft x -1..1 and y 0..1 from the source, pour likewise),
        // uv1 (kind, exponent or half width, 0, 0).
        void Fill(Mesh m, MoltenSites s)
        {
            var pos = new List<Vector3>(); var nrm = new List<Vector3>(); var col = new List<Color>(); var uv = new List<Vector2>(); var uv1 = new List<Vector4>(); var tri = new List<int>();
            poolFirst.Clear(); poolHazard.Clear();
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud, Vector4 k, float phase)
            {
                int o = pos.Count;
                pos.Add(a); pos.Add(b); pos.Add(c); pos.Add(d);
                for (int i = 0; i < 4; i++) { nrm.Add(n); col.Add(new Color(0f, phase, 0f, 1f)); uv1.Add(k); }
                uv.Add(ua); uv.Add(ub); uv.Add(uc); uv.Add(ud);
                tri.Add(o); tri.Add(o + 1); tri.Add(o + 2); tri.Add(o); tri.Add(o + 2); tri.Add(o + 3);
            }
            var ll = new Vector2(-1, -1); var lr = new Vector2(1, -1); var ur = new Vector2(1, 1); var ul = new Vector2(-1, 1);
            int q = 0;
            foreach (var f in s.Faces)
            {
                if (f.Normal == Vector3.zero)
                {
                    Quad(f.Centre, f.Centre, f.Centre, f.Centre, Vector3.forward, ll, lr, ur, ul, new Vector4(4f, f.Exponent, f.Half.x, f.Half.y), (q * 0.37f) % 1f); q++; continue;
                }
                Vector3 right, up;
                if (Mathf.Abs(f.Normal.y) > 0.5f) { right = Vector3.right; up = Vector3.forward; }
                else { right = Vector3.Cross(Vector3.up, f.Normal).normalized; up = Vector3.up; }
                var rx = right * f.Half.x; var ry = up * f.Half.y;
                Quad(f.Centre - rx - ry, f.Centre + rx - ry, f.Centre + rx + ry, f.Centre - rx + ry, f.Normal, ll, lr, ur, ul, new Vector4(2f, f.Exponent, 0f, 0f), (q * 0.37f) % 1f); q++;
            }
            faceCount = s.Faces.Count;
            foreach (var p in s.Pours)
            {
                var k = new Vector4(3f, p.Width * 0.5f, 0f, 0f); var n = Vector3.forward;
                Quad(p.Top, p.Top, p.Bottom, p.Bottom, n, new Vector2(-1, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(-1, 1), k, (q * 0.37f) % 1f); q++;
            }
            foreach (var sh in s.Shafts)
            {
                var n = Vector3.Cross(sh.Side, (sh.Top - sh.Bottom).normalized).normalized;
                var ta = sh.Side * (sh.TopW * 0.5f); var ba = sh.Side * (sh.BottomW * 0.5f);
                Quad(sh.Top - ta, sh.Top + ta, sh.Bottom + ba, sh.Bottom - ba, n, new Vector2(-1, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(-1, 1), new Vector4(1f, 0f, 0f, 0f), (q * 0.37f) % 1f); q++;
            }
            foreach (var p in s.Pools)
            {
                var rx = Vector3.right * p.Half.x; var rz = Vector3.forward * p.Half.y;
                poolFirst.Add(pos.Count); poolHazard.Add(p.Hazard);
                Quad(p.Centre - rx - rz, p.Centre + rx - rz, p.Centre + rx + rz, p.Centre - rx + rz, Vector3.up, ll, lr, ur, ul, new Vector4(0f, 0f, 0f, 0f), (q * 0.37f) % 1f); q++;
            }
            quadCount = q;
            m.Clear(); m.indexFormat = IndexFormat.UInt16;
            m.SetVertices(pos); m.SetNormals(nrm); m.SetColors(col); m.SetUVs(0, uv); m.SetUVs(1, uv1); m.SetTriangles(tri, 0);
            m.RecalculateBounds(); var b = m.bounds; b.Expand(new Vector3(8f, 8f, 8f)); m.bounds = b;
            colours = col.ToArray();
        }

        // A pool's cover is 1 while its hazard is armed and 0 once it tells, burns or is spent; written only when a state moves.
        void UpdatePools(Raid raid)
        {
            if (poolFirst.Count == 0) return;
            int sig = Signature(raid.Hazards); if (sig == hazardSig) return; hazardSig = sig;
            for (int i = 0; i < poolFirst.Count; i++)
            {
                int hi = poolHazard[i]; float on = hi >= 0 && hi < raid.Hazards.Count && MoltenRules.PoolShows(raid.Hazards[hi].State) ? 1f : 0f;
                for (int c = 0; c < 4; c++) { var v = colours[poolFirst[i] + c]; v.a = on; colours[poolFirst[i] + c] = v; }
            }
            mesh.colors = colours;
        }

        /// <summary>The cover of pool i now (1 shows, 0 hidden); tests read it.</summary>
        public float PoolCoverNow(int i) => colours != null && i >= 0 && i < poolFirst.Count ? colours[poolFirst[i]].a : 0f;

        /// <summary>The one material (Hardlight/Molten), or null when the shader is missing.</summary>
        public static Material MakeMaterial()
        {
            var m = HlShaderRefs.NewMaterial("Hardlight/Molten", "hl molten glow");
            if (m == null) return null;
            m.SetColor(CoreId, MoltenRules.CoreHex.linear); m.SetColor(BandId, MoltenRules.BandHex.linear); m.SetColor(ShaftId, MoltenRules.ShaftHex.linear);
            m.SetVector(GainId, MoltenRules.Gain);
            return m;
        }

        static void Gone(UnityEngine.Object o) { if (o == null) return; if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }

        void OnDestroy()
        {
            if (hooked) RenderPipelineManager.beginCameraRendering -= Enqueue;
            hooked = false; Gone(mesh); Gone(mat); mesh = null; mat = null; shown = false;
        }
    }
}
