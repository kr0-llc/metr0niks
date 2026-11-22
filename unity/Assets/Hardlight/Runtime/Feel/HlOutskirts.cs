using System.Collections.Generic;
using Hardlight.Runtime.Dressing;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardlight.Runtime.Feel
{
    // The map edge (fix round W, item f; walkthrough 2026-11-21: from height the Foundry stopped at a flat plane with the sky's skyline
    // floating over the void). One mesh past the grid's rect: submesh 0 a street-level ground skirt (four trapezoids out to SkirtOut
    // metres), submesh 1 two rings of blocky skyline cards (boxes with no floor, some with a stepped top), 40 to 140 m tall, ring 1 from
    // Ring1In to Ring1Out and ring 2 from Ring2In to Ring2Out metres past the edge, in the far facade kind (FacadeKind) so they read as
    // more city in the ink look; HlStreetFog's edge term (HlFogRules.EdgeCover) sinks them into haze with distance. View only: no
    // collider, no shadow, two draw calls and at most MaxTris triangles on every platform (the web too); quality low drops ring 2 and the
    // stepped tops. The layout is a hash of the raid seed (no Random, no clock), so both co-op machines draw the same skyline.
    // Mounted by HlLookFog; built for op 2 (the Foundry Belt) only, rebuilt when the raid, the street height or the quality changes.
    // Look pass 2026-11-21 (tech-artist, fix round W item f): the near slabs were blank, and their only windows were the facade shader's
    // day cells (lit pink and cyan by day, none at night: HlWindow fades out by 160 m and skips _SeeThrough 0). Submesh 2 is now window
    // ribbons on every card's face toward the city: one quad a run of 1 to 4 bays (the facade's 4.2 m x 3.6 m cell; ring 2 every second
    // floor), 0.15 m proud of the wall, drawn with a kit-glow material (HlInkLit _KitWin 1, the Foundry kit's night schedule: a run's lit
    // roll in vertex alpha, 40% of runs never lit, the rest 16% lit at 0.3 by day and 60% at 1.2 by night, at half the kit glow; an unlit run is dark glass), so the edge follows the same clock as the
    // halls. HlInkLit skips the facade day cells on _SeeThrough 0 walls, so no coloured day windows remain on the slabs. `Windows` is the A/B.
    // Foundry industrial scale slice A (tech-artist, fix pass 2026-11-21): with the heroes drawn (HeroesShown) no card stands within a hero's
    // footprint plus KeepOutMargin (FoundryHeroes.Footprints), and ring 1's north cards stop at NorthCap so the heroes lead the skyline. The
    // skirt takes the district's own street colour (StreetGround), so the play ground and the skirt meet without a seam from the high orbit.
    public sealed class HlOutskirts : MonoBehaviour
    {
        public const float Ring1In = 60f, Ring1Out = 180f, Ring2In = 200f, Ring2Out = 400f, SkirtOut = 900f;
        public const float Ring1Lo = 40f, Ring1Hi = 90f, Ring2Lo = 60f, Ring2Hi = 140f, MaxHeight = 140f;
        public const int MaxTris = 12000, Draws = 3, FacadeKind = 1;
        /// The window ribbons' cell (the facade's 4.2 m x 3.6 m), first floor line over the street, the ribbon's sill and head in the floor,
        /// how far proud of the wall, and the share of runs that light by day and by night (HlInkLit _KitWin: 0.16 and 0.60 of the roll).
        public const float WinBay = 4.2f, WinFloor = 3.6f, WinFirst = 4f, WinSill = 1.1f, WinHead = 2.7f, WinProud = 0.15f;
        /// The A/B switch (off: no outskirts, the edge as before; the fog's edge term stays with the fog).
        public static bool On = true;
        /// The window ribbons' A/B (off: the slabs as before the look pass, no submesh 2 triangles).
        public static bool Windows = true;
        /// The ribbons' glow over the kit amber's (the far city stays under the Foundry's own windows), and the share of runs never lit (offices
        /// dark all night): with the kit schedule about 10% of runs lit by day and 36% at night.
        public const float WinGlow = 0.5f, WinDark = 0.4f;
        /// The ribbons' vertex hue: the kit amber at WinGlow (HlInkLit _EmissionFromVertex: the albedo keeps the hue, the emission scales).
        public static Color32 WinHue { get { var a = KitMeshes.AmberGlow; return new Color32((byte)(a.r * WinGlow), (byte)(a.g * WinGlow), (byte)(a.b * WinGlow), 255); } }
        public static readonly Color GroundColour = HlPalette.Hex("2e2c3a"), CardColour = HlPalette.Hex("6a5f66");
        /// Industrial scale slice A: the keep-out round each hero footprint (plan item 1: footprint plus 20 m) and ring 1's north card cap.
        public const float KeepOutMargin = 20f, NorthCap = 60f;
        /// Grow pass (tech-artist, 2026-11-21): with the heroes drawn, ring 2's north cards stop at NorthCap2, so none behind the plant out-tops
        /// the grown turbine hall or dome from the north street (a 125 m card 560 m out stood over the hall's sawtooth from (260, 305)).
        public const float NorthCap2 = 80f;
        /// Slice B fix pass (tech-artist, 2026-11-21; playtest orbit and r2match: cards as tall as the dome stood just behind and east of the
        /// fence and flattened its scale): with the heroes drawn, a card within PlantHalo of the plant's fence (past its 20 m keep-out) stops at
        /// PlantHaloCap, under the dome's 40 m band, so the dome and the hall stand over their neighbours. PlantHaloOn is the A/B.
        public const float PlantHalo = 100f, PlantHaloCap = 30f;
        public static bool PlantHaloOn = true;
        /// Slice C fix pass (tech-artist, 2026-11-21; capture set: from the west streets the outskirts cards north-west of the works stood
        /// bigger than the furnace, and the old clear sight corridor left a flat empty field in front of it): with the heroes drawn, a card in
        /// the works' halo (FoundryHeroes.FurnaceHalo) stops at WorksHaloCap, under the stove tops and the gas plant, so the works lead the
        /// west skyline; a card in the sight corridor (FoundryHeroes.FurnaceSightCorridors, no longer a keep-out) stops at CorridorCap, under
        /// every line from the K25 street points to the head frame, the stoves and the chimney, so the yard in front of the works keeps its
        /// low sheds. No card moves. WorksHaloOn is the A/B.
        public const float WorksHaloCap = 24f, CorridorCap = 18f;
        public static bool WorksHaloOn = true;
        /// The sky behind the works (HlInkOutline _HlSkyDip): with the heroes drawn on the Foundry, the painted skyline in the works' sector
        /// (centred on SkyDipAz, west, SkyDipHalf wide) keeps SkyDipKeep of its height, so no painted tower stands over the furnace; zero
        /// (no dip) anywhere else. WorksHaloOn is its A/B too.
        public const float SkyDipAz = -Mathf.PI * 0.5f, SkyDipHalf = 60f * Mathf.Deg2Rad, SkyDipKeep = 0.35f;
        static readonly int SkyDipId = Shader.PropertyToID("_HlSkyDip"), SkyDipNId = Shader.PropertyToID("_HlSkyDipN"), SkyDipEId = Shader.PropertyToID("_HlSkyDipE");
        /// Grow pass (tech-artist, 2026-11-21; slice D owed): with the heroes drawn, a card in the bay's halo (FoundryHeroes.BayHalo: the harbour
        /// east of the water, behind and beside the assembly bay as Stop 8 sees it) stops at BayHaloCap, the works' low-shed height, a third of
        /// the bay's 73 m eaves (at 40 m the cards 200 m out still crowded the Stop 8 frame), so across the water only the bay stands tall; no
        /// card moves. BayHaloOn is the A/B.
        public const float BayHaloCap = 24f;
        public static bool BayHaloOn = true;
        public static Vector4 SkyDip(bool foundry, bool heroes) => foundry && heroes && WorksHaloOn ? new Vector4(SkyDipAz, SkyDipHalf, SkyDipKeep, 0f) : Vector4.zero;
        /// Grow pass (tech-artist, 2026-11-21; gameplay captures: painted skyscrapers stood over the grown dome from the north street and
        /// dwarfed the bay from Stop 8): two more sectors of the same form, the plant's (centred SkyDipNAz, north, SkyDipNHalf wide: tower B
        /// to the hall's east end from every north-street point sits in its full-dip core) and the bay's (SkyDipEAz, east-south-east, from
        /// Stop 8 and the dock, wide enough that the whole frame east from Stop 8 drops to low roofs). PlantHaloOn and BayHaloOn are their A/Bs.
        public const float SkyDipNAz = 5f * Mathf.Deg2Rad, SkyDipNHalf = 70f * Mathf.Deg2Rad, SkyDipEAz = 110f * Mathf.Deg2Rad, SkyDipEHalf = 60f * Mathf.Deg2Rad;
        public static Vector4 SkyDipPlant(bool foundry, bool heroes) => foundry && heroes && PlantHaloOn ? new Vector4(SkyDipNAz, SkyDipNHalf, SkyDipKeep, 0f) : Vector4.zero;
        public static Vector4 SkyDipBay(bool foundry, bool heroes) => foundry && heroes && BayHaloOn ? new Vector4(SkyDipEAz, SkyDipEHalf, SkyDipKeep, 0f) : Vector4.zero;
        /// How far each card is grown for the keep-out test (WinProud: a card flush with a keep-out edge must not push its window ribbons
        /// into it). Signed off in the slice B fix pass: it only drops cards whose ribbons would cross a keep-out; tests log the count at 0.
        public static float KeepOutGrow = WinProud;
        /// Whether the Foundry heroes draw this frame (the same switches DistrictView.MountHeroes reads), so the cards make room for them.
        public static bool HeroesShown => FoundryHeroes.On && LookProfile.Kit && LookProfile.Heroes;

        HlRunner runner; HlWeather weather;
        Hardlight.Sim.Raid built; float builtY = float.NaN; bool builtLow, builtOn, builtHeroes, builtDip, builtDipN, builtDipE;
        GameObject go; Mesh mesh; Material ground, cards, wins; bool builtWin;
        /// The mesh now drawn (null when none): tests read it.
        public Mesh Mesh => go != null && go.activeSelf ? mesh : null;
        public GameObject Root => go;

        public void Init(HlRunner r, HlWeather w) { runner = r; weather = w; }

        void LateUpdate()
        {
            var raid = runner != null ? runner.Raid : null;
            bool want = On && HlFogRules.IsFoundry(raid) && raid.District != null;
            float y = weather != null ? weather.StreetY : 0f;
            bool low = LookProfile.LowQuality;
            bool heroes = HeroesShown;
            if (want == builtOn && raid == built && y == builtY && low == builtLow && Windows == builtWin && heroes == builtHeroes && WorksHaloOn == builtDip && PlantHaloOn == builtDipN && BayHaloOn == builtDipE) return;
            builtOn = want; built = raid; builtY = y; builtLow = low; builtWin = Windows; builtHeroes = heroes; builtDip = WorksHaloOn; builtDipN = PlantHaloOn; builtDipE = BayHaloOn;
            Shader.SetGlobalVector(SkyDipId, SkyDip(want, heroes));
            Shader.SetGlobalVector(SkyDipNId, SkyDipPlant(want, heroes)); Shader.SetGlobalVector(SkyDipEId, SkyDipBay(want, heroes));
            if (!want) { if (go != null) go.SetActive(false); return; }
            var lv = raid.District.Level;
            BuildFor(raid.District.Grid.W, raid.District.Grid.D, y, raid.Seed, low, heroes,
                lv != null ? StreetGround(BuildingKinds.BandOf(lv, raid.District.Grid.W / 2)) : GroundColour);
        }

        /// The skirt's colour: the district's own street (the ink materials' Street colour in that band), so the play ground runs on
        /// into the skirt with no seam (the s7 high orbit showed a hard line at the grid edge against the old darker #2e2c3a).
        public static Color StreetGround(Band band) => DistrictView.StreetColour(band);

        /// Builds (or rebuilds) the outskirts for a grid of w x d metres with its street at y; tests call it directly.
        public void BuildFor(int w, int d, float y, int seed, bool low) => BuildFor(w, d, y, seed, low, false, GroundColour);

        /// As BuildFor, with the heroes' keep-out (heroes true) and the skirt's colour.
        public void BuildFor(int w, int d, float y, int seed, bool low, bool heroes, Color groundCol)
        {
            if (mesh == null) mesh = new Mesh { name = "hl outskirts" };
            Fill(mesh, w, d, y, seed, low, heroes);
            if (go == null)
            {
                go = new GameObject("outskirts");
                go.transform.SetParent(transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
                mr.lightProbeUsage = LightProbeUsage.Off; mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
                ground = Make("hl outskirts ground", GroundColour, 0);
                cards = Make("hl outskirts cards", CardColour, FacadeKind);
                wins = MakeWindows();
                mr.sharedMaterials = new[] { ground, cards, wins };
            }
            if (ground != null) ground.SetColor("_BaseColor", groundCol);
            go.SetActive(true);
        }

        static readonly int FacadeKindId = Shader.PropertyToID("_FacadeKind"), FacadeParamsId = Shader.PropertyToID("_FacadeParams");
        static readonly int KitWinId = Shader.PropertyToID("_KitWin"), EmissionFromVertexId = Shader.PropertyToID("_EmissionFromVertex");

        // The ribbons' material: DistrictView.Kit's glow recipe (vertex hue, the grey gain raw, the night schedule) with no atlas and no stipple.
        static Material MakeWindows()
        {
            var sh = HlPalette.Lit;
            if (sh == null) return null;
            var m = new Material(sh) { name = "hl outskirts windows", enableInstancing = true };
            m.SetColor("_BaseColor", Color.white); m.SetFloat("_UseVertexColor", 1f);
            m.SetFloat(EmissionFromVertexId, 1f);
            m.SetVector("_EmissionColor", new Vector4(KitMeshes.GlowGain, KitMeshes.GlowGain, KitMeshes.GlowGain, 1f));
            m.SetFloat(KitWinId, 1f);
            m.SetFloat("_SeeThrough", 0f); m.SetFloat("_Grime", 0f);
            return m;
        }
        static Material Make(string name, Color c, int kind)
        {
            var sh = HlPalette.Lit;
            if (sh == null) return null;
            var m = new Material(sh) { name = name, enableInstancing = true };
            m.SetColor("_BaseColor", c);
            m.SetFloat("_SeeThrough", 0f);   // never a blocker between the lens and a mech: no stipple test
            m.SetFloat("_Grime", kind > 0 ? 7f : 0f);
            m.SetFloat(FacadeKindId, kind);
            m.SetVector(FacadeParamsId, new Vector4(LookProfile.FacadeFade, 0f, LookProfile.Grime, kind));
            return m;
        }

        // ---- the mesh (pure: tests build it without a scene)

        static readonly List<Vector3> V = new List<Vector3>(16384), N = new List<Vector3>(16384);
        static readonly List<Color32> Col = new List<Color32>(16384);
        static readonly List<int> G = new List<int>(64), C = new List<int>(8192), Wn = new List<int>(16384);
        static Color32 winHue;
        static Rect[] keepOut;   // the heroes' footprints grown by KeepOutMargin (xz), null with no heroes
        static bool capNorth;
        static Rect worksHalo, bayHalo; static Rect[] corridor;   // slice C's halo and sight corridor (FoundryHeroes), read once a fill

        /// Fills m with the skirt (submesh 0), the cards (submesh 1) and the window ribbons (submesh 2); returns the triangle count.
        public static int Fill(Mesh m, int w, int d, float y, int seed, bool low) => Fill(m, w, d, y, seed, low, false);

        /// As Fill; heroes true keeps every card out of each hero footprint plus KeepOutMargin and caps ring 1's north cards at NorthCap.
        public static int Fill(Mesh m, int w, int d, float y, int seed, bool low, bool heroes)
        {
            keepOut = heroes ? KeepOutRects() : null; capNorth = heroes;
            worksHalo = FoundryHeroes.FurnaceHalo(); corridor = FoundryHeroes.FurnaceSightCorridors(); bayHalo = FoundryHeroes.BayHalo();
            V.Clear(); N.Clear(); G.Clear(); C.Clear(); Wn.Clear(); Col.Clear();
            winHue = WinHue;
            float gy = y - 0.05f;   // a hair under the street: no fight with the district's own floor at the edge
            float o = SkirtOut;
            // the skirt: four trapezoids from the grid's rect out to the outer rect, normals up
            Quad(G, new Vector3(-o, gy, -o), new Vector3(0, gy, 0), new Vector3(w, gy, 0), new Vector3(w + o, gy, -o), Vector3.up);          // south
            Quad(G, new Vector3(w, gy, 0), new Vector3(w, gy, d), new Vector3(w + o, gy, d + o), new Vector3(w + o, gy, -o), Vector3.up);    // east
            Quad(G, new Vector3(0, gy, d), new Vector3(-o, gy, d + o), new Vector3(w + o, gy, d + o), new Vector3(w, gy, d), Vector3.up);    // north
            Quad(G, new Vector3(-o, gy, -o), new Vector3(-o, gy, d + o), new Vector3(0, gy, d), new Vector3(0, gy, 0), Vector3.up);          // west
            uint h = (uint)seed * 2654435761u ^ 0x5bd1e995u;
            // the windows hash on their own stream, so the cards' layout (and its tests) stays what it was
            uint hw = (uint)seed * 0x9E3779B1u ^ 0x2f6b3c1du; if (hw == 0) hw = 1;
            Ring(ref h, ref hw, w, d, gy, Ring1In, Ring1Out, Ring1Lo, Ring1Hi, 24f, 48f, 3f, 12f, !low, 1);
            if (!low) Ring(ref h, ref hw, w, d, gy, Ring2In, Ring2Out, Ring2Lo, Ring2Hi, 30f, 70f, 6f, 20f, true, 2);
            while (Col.Count < V.Count) Col.Add(new Color32(255, 255, 255, 255));   // the skirt and cards: white (their materials ignore it)
            m.Clear();
            m.indexFormat = V.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            m.SetVertices(V); m.SetNormals(N); m.SetColors(Col);
            m.subMeshCount = Draws;
            m.SetTriangles(G, 0, false); m.SetTriangles(C, 1, false); m.SetTriangles(Wn, 2, false);
            m.RecalculateBounds();
            return (G.Count + C.Count + Wn.Count) / 3;
        }

        static float Next(ref uint h) { h ^= h << 13; h ^= h >> 17; h ^= h << 5; return (h & 0xffffff) / 16777216f; }

        // Cards along the four sides of the rect grown by [inner, outer]: north and south run the full grown width (they close the corners),
        // east and west the grid's depth.
        static void Ring(ref uint h, ref uint hw, int w, int d, float y, float inner, float outer, float lo, float hi, float wLo, float wHi, float gLo, float gHi, bool steps, int floorStep)
        {
            for (int side = 0; side < 4; side++)
            {
                bool ns = side < 2;
                float a0 = ns ? -outer : 0f, a1 = ns ? w + outer : d;
                for (float a = a0 + Next(ref h) * gHi; a < a1;)
                {
                    float cw = Mathf.Lerp(wLo, wHi, Next(ref h)), cd = Mathf.Lerp(16f, 40f, Next(ref h));
                    float off = Mathf.Lerp(inner, Mathf.Max(inner, outer - cd), Next(ref h));
                    float ch = Mathf.Lerp(lo, hi, Next(ref h) * Next(ref h) * 0.5f + Next(ref h) * 0.5f);
                    bool north1 = capNorth && side == 1 && floorStep == 1, north2 = capNorth && side == 1 && floorStep == 2;
                    if (north1) ch = Mathf.Min(ch, NorthCap);
                    float b = Mathf.Min(a + cw, a1);
                    // the card's footprint in world x, z (out from the edge by off, cd deep)
                    float x0, x1, z0, z1;
                    switch (side)
                    {
                        case 0: x0 = a; x1 = b; z0 = -off - cd; z1 = -off; break;          // south
                        case 1: x0 = a; x1 = b; z0 = d + off; z1 = d + off + cd; break;    // north
                        case 2: x0 = -off - cd; x1 = -off; z0 = a; z1 = b; break;          // west
                        default: x0 = w + off; x1 = w + off + cd; z0 = a; z1 = b; break;   // east
                    }
                    // the plant's halo: a card near the fence stops under the dome's band (no hash drawn, so the layout stays the same)
                    bool nearPlant = capNorth && PlantHaloOn && NearPlant(x0, x1, z0, z1);
                    float chStep = ch;   // the stepped top's draw below reads the height before the halo, so the hash stream never moves
                    if (north2) ch = Mathf.Min(ch, NorthCap2);   // after chStep: the cap draws no hash
                    if (nearPlant) ch = Mathf.Min(ch, PlantHaloCap);
                    float worksCap = capNorth && WorksHaloOn ? WorksCap(x0, x1, z0, z1) : float.MaxValue;   // slice C's halo and corridor (no hash drawn)
                    ch = Mathf.Min(ch, worksCap);
                    bool nearBay = capNorth && BayHaloOn && NearBay(x0, x1, z0, z1);   // the bay's halo (no hash drawn)
                    if (nearBay) ch = Mathf.Min(ch, BayHaloCap);
                    // the heroes' keep-out: the card is left out, its hashes still drawn, so the rest of the ring keeps its place
                    // (grown by KeepOutGrow: a card flush with a keep-out edge must not push its window ribbons into it; slice B's keep-outs met one)
                    bool kept = !Blocked(x0 - KeepOutGrow, x1 + KeepOutGrow, z0 - KeepOutGrow, z1 + KeepOutGrow);
                    if (kept)
                    {
                        Box(x0, x1, y, y + ch, z0, z1);
                        if (Windows) Ribbons(ref hw, side, x0, x1, z0, z1, y, y + ch, floorStep);
                    }
                    if (steps && Next(ref h) < 0.3f && chStep + 12f <= MaxHeight)
                    {
                        float ix = (x1 - x0) * 0.22f, iz = (z1 - z0) * 0.22f;
                        float top = Mathf.Min(MaxHeight, ch + Mathf.Lerp(8f, 24f, Next(ref h)));
                        if (north1) top = Mathf.Min(top, NorthCap);
                        if (north2) top = Mathf.Min(top, NorthCap2);
                        if (nearPlant) top = Mathf.Min(top, PlantHaloCap);
                        top = Mathf.Min(top, worksCap);
                        if (nearBay) top = Mathf.Min(top, BayHaloCap);
                        if (kept && top > ch + 0.5f) Box(x0 + ix, x1 - ix, y + ch, y + top, z0 + iz, z1 - iz);
                    }
                    a = b + Mathf.Lerp(gLo, gHi, Next(ref h));
                }
            }
        }

        /// The heroes' footprints (xz, FoundryHeroes.Footprints) grown by KeepOutMargin.
        public static Rect[] KeepOutRects()
        {
            var f = FoundryHeroes.Footprints(); var r = new Rect[f.Length];
            for (int i = 0; i < f.Length; i++) r[i] = Rect.MinMaxRect(f[i].xMin - KeepOutMargin, f[i].yMin - KeepOutMargin, f[i].xMax + KeepOutMargin, f[i].yMax + KeepOutMargin);
            return r;
        }

        /// The plant's halo (xz): its fence rect where it stands (FoundryHeroes.FenceRect, through the compound's site) grown by PlantHalo.
        public static Rect PlantHaloRect() { var f = FoundryHeroes.FenceRect(); return Rect.MinMaxRect(f.xMin - PlantHalo, f.yMin - PlantHalo, f.xMax + PlantHalo, f.yMax + PlantHalo); }
        static bool NearBay(float x0, float x1, float z0, float z1)
        {
            var r = bayHalo;
            return x1 > r.xMin && x0 < r.xMax && z1 > r.yMin && z0 < r.yMax;
        }
        static bool NearPlant(float x0, float x1, float z0, float z1)
        {
            var r = PlantHaloRect();
            return x1 > r.xMin && x0 < r.xMax && z1 > r.yMin && z0 < r.yMax;
        }

        /// The cap slice C puts on a card with this footprint: CorridorCap in the sight corridor, WorksHaloCap in the halo, none elsewhere.
        static float WorksCap(float x0, float x1, float z0, float z1)
        {
            float cap = float.MaxValue;
            if (x1 > worksHalo.xMin && x0 < worksHalo.xMax && z1 > worksHalo.yMin && z0 < worksHalo.yMax) cap = WorksHaloCap;
            foreach (var r in corridor) if (x1 > r.xMin && x0 < r.xMax && z1 > r.yMin && z0 < r.yMax) cap = Mathf.Min(cap, CorridorCap);
            return cap;
        }

        static bool Blocked(float x0, float x1, float z0, float z1)
        {
            if (keepOut == null) return false;
            foreach (var k in keepOut) if (x1 > k.xMin && x0 < k.xMax && z1 > k.yMin && z0 < k.yMax) return true;
            return false;
        }

        // The window ribbons on a card's face toward the city (south side: its +z face; north: -z; west: +x; east: -x): per floor (every
        // floorStep-th), runs of 1 to 4 bays with gaps of 0 to 2, each run one quad with its own lit roll. Bays on the world 4.2 m grid.
        static void Ribbons(ref uint hw, int side, float x0, float x1, float z0, float z1, float y0, float y1, int floorStep)
        {
            bool alongX = side < 2;
            float a0 = alongX ? x0 : z0, a1 = alongX ? x1 : z1;
            float face = side == 0 ? z1 + WinProud : side == 1 ? z0 - WinProud : side == 2 ? x1 + WinProud : x0 - WinProud;
            Vector3 n = side == 0 ? Vector3.forward : side == 1 ? Vector3.back : side == 2 ? Vector3.right : Vector3.left;
            int b0 = Mathf.CeilToInt((a0 + 1.5f) / WinBay), b1 = Mathf.FloorToInt((a1 - 1.5f) / WinBay);   // whole bays 1.5 m in from the corners
            if (b1 - b0 < 1) return;
            int f0 = Mathf.CeilToInt((y0 + WinFirst) / WinFloor), f1 = Mathf.FloorToInt((y1 - 3f) / WinFloor);
            for (int f = f0; f < f1; f += floorStep)
            {
                float ys = f * WinFloor + WinSill, yh = f * WinFloor + WinHead;
                for (int b = b0 + (int)(Next(ref hw) * 3f); b < b1;)
                {
                    int len = Mathf.Min(1 + (int)(Next(ref hw) * 4f), b1 - b);
                    float rr = Next(ref hw);
                    byte roll = HlLook.KitRollAlpha(Next(ref hw) < WinDark ? 61 + (int)(rr * 38f) : (int)(rr * 100f));   // a dark office: over the night's 60
                    var c = winHue; c.a = roll;
                    float s = b * WinBay + 0.5f, e = (b + len) * WinBay - 0.5f;
                    Vector3 p0, p1, p2, p3;
                    if (alongX) { p0 = new Vector3(s, ys, face); p1 = new Vector3(s, yh, face); p2 = new Vector3(e, yh, face); p3 = new Vector3(e, ys, face); }
                    else { p0 = new Vector3(face, ys, s); p1 = new Vector3(face, yh, s); p2 = new Vector3(face, yh, e); p3 = new Vector3(face, ys, e); }
                    // wind toward n: Quad wants a, b, c, d clockwise seen from n's side
                    if (Vector3.Dot(Vector3.Cross(p1 - p0, p2 - p0), n) < 0f) { var t = p1; p1 = p3; p3 = t; }
                    while (Col.Count < V.Count) Col.Add(new Color32(255, 255, 255, 255));
                    Quad(Wn, p0, p1, p2, p3, n);
                    Col.Add(c); Col.Add(c); Col.Add(c); Col.Add(c);
                    b += len + (int)(Next(ref hw) * 3f);
                }
            }
        }

        // A box with no floor: a top and four sides, each its own four vertices (flat normals for the ink edges), 10 triangles.
        static void Box(float x0, float x1, float y0, float y1, float z0, float z1)
        {
            Quad(C, new Vector3(x0, y1, z0), new Vector3(x0, y1, z1), new Vector3(x1, y1, z1), new Vector3(x1, y1, z0), Vector3.up);
            Quad(C, new Vector3(x0, y0, z0), new Vector3(x0, y1, z0), new Vector3(x1, y1, z0), new Vector3(x1, y0, z0), Vector3.back);
            Quad(C, new Vector3(x1, y0, z1), new Vector3(x1, y1, z1), new Vector3(x0, y1, z1), new Vector3(x0, y0, z1), Vector3.forward);
            Quad(C, new Vector3(x0, y0, z1), new Vector3(x0, y1, z1), new Vector3(x0, y1, z0), new Vector3(x0, y0, z0), Vector3.left);
            Quad(C, new Vector3(x1, y0, z0), new Vector3(x1, y1, z0), new Vector3(x1, y1, z1), new Vector3(x1, y0, z1), Vector3.right);
        }

        // a, b, c, d clockwise seen from the side n points to (Unity's front face)
        static void Quad(List<int> into, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n)
        {
            int i = V.Count;
            V.Add(a); V.Add(b); V.Add(c); V.Add(d);
            N.Add(n); N.Add(n); N.Add(n); N.Add(n);
            into.Add(i); into.Add(i + 1); into.Add(i + 2); into.Add(i); into.Add(i + 2); into.Add(i + 3);
        }

        void OnDestroy()
        {
            Shader.SetGlobalVector(SkyDipId, Vector4.zero); Shader.SetGlobalVector(SkyDipNId, Vector4.zero); Shader.SetGlobalVector(SkyDipEId, Vector4.zero);
            if (mesh != null) Destroy(mesh);
            if (ground != null) Destroy(ground);
            if (cards != null) Destroy(cards);
            if (wins != null) Destroy(wins);
        }
    }
}
