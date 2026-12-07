// SailOut Foundry v2 (design/plans/2026-12-01-foundry-overhaul.md sections 3.9 and 3.10, tasks F2 to F4).
// Builds Assets/SailOut/Levels/FoundryV2.unity from FoundryV2Layout.json (written only by tools/maps/foundry_v2_compose.py): the ground and the sunken slag pit,
// every deck at its height (with columns), every ramp and stair (steps for the eye, one sloped collider for Bell-E), and every piece by its asset `path`
// (Industrial Zone pack FBX, turned PieceYaw; ProtoFactor prefabs, scaled to the footprint). FoundryWarWorks.cs (F3) dresses the war works. Menu: SailOut/Build Foundry v2;
// batch entry: Build(). Writes only Levels/FoundryV2.unity and Levels/FoundryV2Mats/ (both gitignored) and the "Foundry v2" entry in SailOutLab's level list.
// The pack's listing forbids AI use: nothing here sends a pack model, texture or render anywhere.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SailOut.EditorTools;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SailOut.Foundry
{
    public static partial class FoundryBuilder
    {
        public const string LevelName = "Foundry v2";
        public const string ScenePath = SoSceneBuilder.LevelDir + "/FoundryV2.unity";
        const string MatDir = SoSceneBuilder.LevelDir + "/FoundryV2Mats";
        const string PackRoot = "Assets/_IndustrialZone/Meshes";

        // Axis fix, in one place. The voxelizer reads Blender x as map x and Blender y as map z; the FBX is Y-up, forward -Z. Measured on
        // Crane, Greeble_A_02, Greeble_B_02 and Grain_terminal_02 (imported mesh vertices against their shape json, 2026-12-01): the mesh comes in
        // turned 180 degrees about Y (its z is minus the map's z, its x too), not mirrored. The mesh is mirrored in x first, then turned PieceYaw degrees.
        public const bool PieceMirrorX = false;
        public const float PieceYaw = 180f;

        // flat colour per ink (kr0's palette); Rail and PadPaint are not in kr0's list: dark steel and the bay's pink pad paint
        static readonly Dictionary<string, Color> Inks = new Dictionary<string, Color>
        {
            ["Slate"] = Hex("3a3f45"), ["Stone"] = Hex("7b7e82"), ["Rust"] = Hex("d2691e"), ["Ochre"] = Hex("f2a94a"), ["AwnRed"] = Hex("b3231f"),
            ["Podium"] = Hex("1e2024"), ["Deck"] = Hex("34363a"), ["Lane"] = Hex("5a5c5f"), ["Pave"] = Hex("5a5c5f"),
            ["Rail"] = Hex("4a4d52"), ["Floor"] = Hex("8a8c90"), ["PadPaint"] = Hex("ff4f9a"), ["Indigo"] = Hex("3b3f7a"),
        };
        static Color Hex(string h) => new Color(Convert.ToInt32(h.Substring(0, 2), 16) / 255f, Convert.ToInt32(h.Substring(2, 2), 16) / 255f, Convert.ToInt32(h.Substring(4, 2), 16) / 255f);

        // ---- V4 night look (plan 3.0 / 3.9): all tuning is here. Intensities are URP's inverse-square units: a pole light 11 m up reaches the lane at about I / 120.
        const int MaxLights = 150;                        // realtime point lights, the moon not counted; all of them shadowless (about 45 are made)
        static readonly Color SodiumColour = Hex("ffa23a"), MoltenColour = Hex("ff6a14"), MoonColour = Hex("a0b0c8");   // moon: bluer grey, so shadows read cool against the orange
        const float PoleSpacing = 40f, PoleHeight = 11f, PoleSide = 11f, PoleRange = 55f, PoleIntensity = 120f;   // Convoy-route lamps, one side of the lane: each pole lights ~40 m along the lane
        const float PoleFillRange = 30f, PoleFillIntensity = 40f; const int PoleFillEvery = 3;                  // smaller warm fill at the head of every third pole (light budget)
        const float CanyonRange = 40f, CanyonIntensity = 45f, CanyonSpacing = 60f; const int CanyonMax = 6;    // faint orange point on the top of the canyon's raised blocks
        static readonly Color CanyonColour = Hex("ff8a30");
        const float HallRange = 50f, HallIntensity = 110f, HallHeight = 12f;                                    // casting hall, apron, terminal, dock
        const float MoltenRange = 60f, MoltenIntensity = 300f, MoltenHeight = 5f;                               // stove columns, furnace base, cooling tower base (each a fire group)
        const float MoltenFlickerAmount = 0.3f, MoltenFlickerSpeed = 7f;
        const float MoonIntensity = 1.35f, MoonShadowStrength = 0.7f;
        static readonly Color AmbientSky = Hex("3a3f4a"), AmbientEquator = Hex("2a2c32"), AmbientGround = Hex("1a1a1c");
        static readonly Color FogColour = Hex("4a3524"), SkyHorizon = Hex("5a3820"), SkyZenith = Hex("050608");   // horizon glows warm, zenith near black
        const float FogDensity = 0.0035f;                 // far stacks silhouette against a hazy glow instead of vanishing
        const float InkGlow = 0.35f;                      // Rust and Ochre boxes glow this fraction of their colour (HDR emission)
        const int Plumes = 8; const float PlumeMinHeight = 40f, PlumeSpacing = 45f;   // smoke from the tallest box prims, at least this far apart
        const float PlumeSizeMin = 8f, PlumeSizeMax = 14f, PlumeLifetime = 12f, PlumeSpeedMin = 3f, PlumeSpeedMax = 5f;
        const float FlameHeightMin = 4f, FlameHeightMax = 8f;
        [Serializable] class Piece { public string piece; public string file; }
        [Serializable] class Pieces { public Piece[] items; }


        // ---- the layout file (written only by tools/maps/foundry_v2_compose.py); the route is its convoy.route (nested arrays, which JsonUtility cannot read)
        public const string LayoutFile = "Assets/SailOut/Foundry/FoundryV2Layout.json";
        static readonly Vector2[] Route = { new Vector2(90, 145), new Vector2(660, 145) };   // the canyon lane (kr0 2026-12-06: Uplink only, the Convoy road is gone); the Uplink route has its own masts (FoundryUplink.cs)
        const float DeckThick = 1.2f, StepRise = 0.4f, GroundThick = 2f;

        [Serializable] class LBounds { public float W, D; }
        [Serializable] class LDeck { public string id, zone; public float[] rect; public float y, ang; public bool solid; }
        [Serializable] class LRamp { public string id, kind, zone; public float[] from, to; public float w; }
        [Serializable] class LPiece { public string piece, path, zone, role, tint; public float x, z, y, rot; public float[] fp; }
        [Serializable] class LXZ { public float x, z; }
        [Serializable] class LStation { public string station, prefab, note; public float x, z, w; }
        [Serializable] class LHall { public float[] rect; }
        [Serializable] class LWarWorks { public LHall hall; public LStation[] stations; }
        [Serializable] class LLayout { public LBounds bounds; public LDeck[] decks; public LRamp[] ramps; public LPiece[] pieces; public LXZ insert; public LWarWorks warWorks; public LEnclosure[] enclosures; public LUplink uplink; }

        static string Repo => Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));
        static Dictionary<string, string> _pieces;
        static Transform _polesRoot;
        static readonly List<(string piece, Vector3 top)> Tops = new List<(string, Vector3)>();
        static readonly List<(LPiece p, GameObject go)> Placed = new List<(LPiece, GameObject)>();   // every placed piece, for the war works dressing
        static readonly Dictionary<string, float> PfScale = new Dictionary<string, float>();       // the scale each ProtoFactor prefab was given   // the roof centre of every placed pack piece, for smoke

        // ---- F2: decks, ramps and stairs, pieces, ground and pit from the layout; F3 (FoundryWarWorks.cs) dresses the war works; V4 night look below
        [MenuItem("SailOut/Build Foundry v2")]
        public static string Build()
        {
            var lay = JsonUtility.FromJson<LLayout>(File.ReadAllText(Path.Combine(Application.dataPath, "..", LayoutFile)));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SoSceneBuilder.Stage(false);
            Directory.CreateDirectory(Path.Combine(Application.dataPath, "..", MatDir));
            _pieces = LoadPieces(); PartCache.Clear(); _lampBaseDone = false; Tops.Clear(); Placed.Clear(); PfScale.Clear();
            var root = new GameObject("Foundry v2");
            Transform Sub(string n) { var g = new GameObject(n); g.transform.SetParent(root.transform); return g.transform; }
            var groundRoot = Sub("Ground"); var deckRoot = Sub("Decks"); var rampRoot = Sub("Ramps and stairs"); var pieceRoot = Sub("Pieces"); var warRoot = Sub("War works");

            var holeNote = BuildGround(lay, groundRoot);
            int decks = BuildDecks(lay, deckRoot, out int columns);
            int ramps = 0, stairs = 0;
            foreach (var r in lay.ramps) { BuildRamp(r, rampRoot); if (r.kind == "stairs") stairs++; else ramps++; }
            var blockers = DeckRects(lay);
            int placed = 0, solid = 0; var missing = new List<string>();
            foreach (var p in lay.pieces)
            {
                var go = PlacePiece(p, pieceRoot, blockers, out bool hasCol, out string why);
                if (go) { placed++; if (hasCol) solid++; } else missing.Add(p.piece + " (" + why + ")");
            }
            var warNote = BuildWarWorks(lay, warRoot);

            var spawn = new GameObject("SailOut Spawn");   // Bell-E drops at the insertion and heads east along the Convoy road
            spawn.transform.SetPositionAndRotation(new Vector3(lay.insert.x, 1f, lay.insert.z), Quaternion.Euler(0f, 90f, 0f));
            var lit = Lighting(root.transform, lay);
            var enclRoot = Sub("Enclosures"); var enclNote = BuildEnclosures(lay, enclRoot);
            var upRoot = Sub("Uplink"); var upNote = BuildUplink(lay, upRoot);
            var floorRoot = Sub("Floors"); var floorNote = BuildFloors(File.ReadAllText(Path.Combine(Application.dataPath, "..", LayoutFile)), floorRoot, out float paved);   // round 5: the pack's floors
            if (paved > 0f)
            {   // the pack floors replace the generated ground: the halls' floor slabs and the ground slabs stop drawing; their colliders stay the walk surface
                foreach (var t in enclRoot.GetComponentsInChildren<Transform>(true)) if (t.name == "floor" && t.TryGetComponent<MeshRenderer>(out var fr)) fr.enabled = false;
                foreach (var t in groundRoot.GetComponentsInChildren<Transform>(true)) if (t.name.StartsWith("ground ") && t.TryGetComponent<MeshRenderer>(out var gr)) gr.enabled = false;
            }
            var kitRoot = Sub("Kit cladding"); var kitNote = BuildKitCladding(File.ReadAllText(Path.Combine(Application.dataPath, "..", LayoutFile)), lay, kitRoot);   // round 4 look trial (look.kitCladding)
            var hzRoot = Sub("Hazards"); var hzNote = BuildHazards(File.ReadAllText(Path.Combine(Application.dataPath, "..", LayoutFile)), hzRoot);   // not static: loads fall, barrels go
            var reliefRoot = Sub("Relief"); var reliefNote = BuildRelief(File.ReadAllText(Path.Combine(Application.dataPath, "..", LayoutFile)), reliefRoot);   // round 7
            int fixedMats = FixPackMaterials(root.transform);
            int staticCount = 0;
            foreach (var t in new[] { groundRoot, deckRoot, rampRoot, pieceRoot, enclRoot, upRoot, floorRoot, reliefRoot }.Concat(_polesRoot ? new[] { _polesRoot } : new Transform[0]))
                foreach (var tr in t.GetComponentsInChildren<Transform>(true))
                {
                    if (tr.GetComponentInChildren<Animator>(true) || tr.GetComponentInChildren<SkinnedMeshRenderer>(true)) continue;
                    GameObjectUtility.SetStaticEditorFlags(tr.gameObject, StaticFlags); staticCount++;
                }
            EditorSceneManager.SaveScene(scene, ScenePath);
            var occ = BakeOcclusion();   // round 2 (performance): the halls and the canyon walls hide most of the map from street level
            AssetDatabase.SaveAssets();

            var level = new SoLevel { Name = LevelName, Scene = ScenePath, Note = $"The Works (layout file): {decks} decks ({columns} columns), {ramps} ramps, {stairs} stairs, {placed} pieces ({solid} solid), {holeNote}; {warNote}; {enclNote}; {floorNote}; {kitNote}; {upNote}; {hzNote}; {reliefNote}; {lit}; {fixedMats} non-URP materials swapped; {staticCount} static objects" };
            Register(level);
            var bad = SailOut.EditorTools.SoUplinkCheck.MaterialAudit(scene.IsValid() && scene.isLoaded ? scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Renderer>(true)) : new Renderer[0]);
            var note = $"{level.Note}; {occ}; materials: {(bad.Count == 0 ? "none null or broken" : bad.Count + " BROKEN: " + string.Join(", ", bad.Take(8)))}; missing {missing.Count}" + (missing.Count > 0 ? ": " + string.Join(", ", missing) : "");
            Debug.Log("[FoundryBuilder] " + note);
            return note;
        }

        // ---- small geometry helpers
        static Rect R4(float[] r) => new Rect(r[0], r[1], r[2] - r[0], r[3] - r[1]);

        static List<Rect> Subtract(List<Rect> src, Rect cut)
        {
            var o = new List<Rect>();
            foreach (var r in src)
            {
                if (!r.Overlaps(cut)) { o.Add(r); continue; }
                float x0 = Mathf.Max(r.xMin, cut.xMin), x1 = Mathf.Min(r.xMax, cut.xMax), z0 = Mathf.Max(r.yMin, cut.yMin), z1 = Mathf.Min(r.yMax, cut.yMax);
                if (cut.xMin > r.xMin) o.Add(Rect.MinMaxRect(r.xMin, r.yMin, x0, r.yMax));
                if (cut.xMax < r.xMax) o.Add(Rect.MinMaxRect(x1, r.yMin, r.xMax, r.yMax));
                if (cut.yMin > r.yMin) o.Add(Rect.MinMaxRect(x0, r.yMin, x1, z0));
                if (cut.yMax < r.yMax) o.Add(Rect.MinMaxRect(x0, z1, x1, r.yMax));
            }
            return o.Where(q => q.width > 0.01f && q.height > 0.01f).ToList();
        }

        // a solid slab: map rect, top at y, thick below it, a collider and a tiled ink
        static GameObject Slab(string name, Rect r, float top, float thick, string ink, Transform parent, float yawDeg = 0f, bool collider = true, bool visible = true)
        {
            var size = new Vector3(r.width, thick, r.height); var centre = new Vector3(r.center.x, top - thick * 0.5f, r.center.y);
            var go = new GameObject(name); go.transform.SetParent(parent);
            go.transform.SetPositionAndRotation(centre, Quaternion.Euler(0f, yawDeg, 0f));
            if (visible)
            {
                go.AddComponent<MeshFilter>().sharedMesh = BoxMesh(centre, size, InkTextures.TryGetValue(ink, out var it) ? it.Tile : 10f);
                go.AddComponent<MeshRenderer>().sharedMaterial = BoxMat(ink);
            }
            if (collider) go.AddComponent<BoxCollider>().size = size;
            return go;
        }

        // the ground (1200 x 900 slabs) with the slag pit cut out, its floor at the lowest deck, walls round it and the ramp mouths left open
        static string BuildGround(LLayout lay, Transform parent)
        {
            float W = lay.bounds.W, D = lay.bounds.D;
            var hole = Rect.zero; var gp = lay.pieces.FirstOrDefault(p => p.piece == "Ground_04_a");
            if (gp != null) hole = new Rect(gp.x - gp.fp[0] * 0.5f, gp.z - gp.fp[1] * 0.5f, gp.fp[0], gp.fp[1]);
            var pitRamps = lay.ramps.Where(r => r.to[2] < -1f || r.from[2] < -1f).ToList();
            var cuts = new List<Rect>();
            foreach (var r in pitRamps)
            {   // the ramp lane, from its start to the pit, kept free of ground and wall
                float x0 = Mathf.Min(r.from[0], r.to[0]), x1 = Mathf.Max(r.from[0], r.to[0]);
                float xa = Mathf.Min(x0, hole.xMin), xb = Mathf.Max(x1, hole.xMax);
                cuts.Add(Rect.MinMaxRect(x0 - 0.3f, r.from[1] - r.w * 0.5f - 0.5f, x1 + 0.3f, r.from[1] + r.w * 0.5f + 0.5f));
            }
            var rects = new List<Rect> { new Rect(0f, 0f, W, D) };
            if (hole.width > 0f) rects = Subtract(rects, hole);
            foreach (var c in cuts) rects = Subtract(rects, c);
            int n = 0;
            foreach (var r in rects) Slab("ground " + (++n), r, 0f, GroundThick, "Lane", parent);
            if (hole.width <= 0f) return "no slag pit";
            // pit: floor (visible under the pack's relief mesh) and four walls, ramp lanes left open
            float floorY = pitRamps.Count > 0 ? Mathf.Min(pitRamps.Min(r => r.to[2]), pitRamps.Min(r => r.from[2])) : -15f;
            Slab("pit floor", hole, floorY, GroundThick, "Stone", parent, 0f, true, false);   // collider only: the pack relief mesh is the floor you see
            var walls = new List<Rect>
            {
                Rect.MinMaxRect(hole.xMin - 1f, hole.yMin - 1f, hole.xMax + 1f, hole.yMin), Rect.MinMaxRect(hole.xMin - 1f, hole.yMax, hole.xMax + 1f, hole.yMax + 1f),
                Rect.MinMaxRect(hole.xMin - 1f, hole.yMin, hole.xMin, hole.yMax), Rect.MinMaxRect(hole.xMax, hole.yMin, hole.xMax + 1f, hole.yMax),
            };
            foreach (var c in cuts) walls = Subtract(walls, c);
            foreach (var w in walls) Slab("pit wall", w, 0f, -floorY, "Stone", parent);
            return $"ground {rects.Count} slabs, slag pit {hole.width:0} x {hole.height:0} m at {floorY:0} m with {pitRamps.Count} ramps ({walls.Count} wall slabs)";
        }

        static bool In(Rect r, float[] p) => p[0] >= r.xMin - 0.01f && p[0] <= r.xMax + 0.01f && p[1] >= r.yMin - 0.01f && p[1] <= r.yMax + 0.01f;   // inclusive of the far edges, unlike Rect.Contains

        // where a flight's top end lies inside a (not turned) deck at the deck's own height, the flight climbs up through the deck: the slab gets a hole there
        // (the flight's oriented footprint, as its AABB, clipped to the deck) so a mech coming up the steps is not under the slab
        static List<Rect> DeckHoles(LLayout lay, LDeck d)
        {
            var holes = new List<Rect>(); if (Mathf.Abs(d.ang) > 0.01f) return holes; var dr = R4(d.rect);
            foreach (var q in lay.ramps)
            {
                if (q.kind != "stairs") continue;
                var hi = q.to[2] >= q.from[2] ? q.to : q.from; var lo = q.to[2] >= q.from[2] ? q.from : q.to;
                if (Mathf.Abs(hi[2] - d.y) > 0.1f || !In(dr, hi) || In(dr, lo)) continue;
                var dir = new Vector2(hi[0] - lo[0], hi[1] - lo[1]).normalized; var perp = new Vector2(-dir.y, dir.x) * (q.w * 0.5f);
                var pts = new[] { new Vector2(lo[0], lo[1]) + perp, new Vector2(lo[0], lo[1]) - perp, new Vector2(hi[0], hi[1]) + perp, new Vector2(hi[0], hi[1]) - perp };
                var box = Rect.MinMaxRect(pts.Min(p => p.x), pts.Min(p => p.y), pts.Max(p => p.x), pts.Max(p => p.y));
                float x0 = Mathf.Max(box.xMin, dr.xMin), x1 = Mathf.Min(box.xMax, dr.xMax), z0 = Mathf.Max(box.yMin, dr.yMin), z1 = Mathf.Min(box.yMax, dr.yMax);
                if (x1 - x0 > 0.01f && z1 - z0 > 0.01f) holes.Add(Rect.MinMaxRect(x0, z0, x1, z1));
            }
            return holes;
        }

        // every deck: a slab at its height (turned about its centre by ang; holes where a flight climbs through it), columns under it down to the ground every 30 m along both long edges
        // a ground door of an unturned hall, with 2 m either side and 10 m in front of the wall either way (a gantry column stood in the war works' door to the proving hall)
        static bool InDoorway(LLayout lay, float x, float z)
        {
            foreach (var e in lay.enclosures ?? new LEnclosure[0])
            {
                if (Mathf.Abs(e.ang) > 0.01f || e.doors == null) continue;
                var r = R4(e.rect);
                foreach (var d in e.doors)
                {
                    if (d.y > 0.01f) continue;
                    bool ns = d.side == "n" || d.side == "s"; float wall = d.side == "n" ? r.yMax : d.side == "s" ? r.yMin : d.side == "e" ? r.xMax : r.xMin;
                    float along = ns ? x : z, across = ns ? z : x;
                    if (along > d.from - 2f && along < d.to + 2f && Mathf.Abs(across - wall) < 10f) return true;
                }
            }
            return false;
        }

        // baked occlusion culling for the level scene (occluders and occludees are the static flags set in Build); about 3.5 minutes
        public static string BakeOcclusion()
        {
            StaticOcclusionCulling.smallestOccluder = 8f; StaticOcclusionCulling.smallestHole = 0.5f; StaticOcclusionCulling.backfaceThreshold = 100f;
            var t = System.Diagnostics.Stopwatch.StartNew(); bool ok = StaticOcclusionCulling.Compute();
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            return ok ? $"occlusion baked in {t.Elapsed.TotalSeconds:0} s" : "occlusion bake FAILED";
        }

        // a State unit placed as a machine under construction or parked: no scripts, no animator, no colliders of its own (the holder's box is its collider)
        public static void StripToStatue(GameObject go)
        {
            if (PrefabUtility.IsPartOfPrefabInstance(go)) PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(mb);
            foreach (var an in go.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(an);
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
        }

        static readonly List<(Rect, float)> Tiers = new List<(Rect, float)>();   // the solid Warden tiers, for FoundryHalls to dress
        static int BuildDecks(LLayout lay, Transform parent, out int columns)
        {
            Tiers.Clear();
            columns = 0; int n = 0;
            foreach (var d in lay.decks)
            {
                if (d.y < -1f) continue;   // the pit floor is built with the ground
                var r = R4(d.rect); float yaw = -d.ang; n++;
                if (d.solid)
                {   // a Warden tier: a steel-clad block from the floor to its top (the top is the deck's walking face), no columns (FoundryHalls dresses its faces)
                    var blk = Box("tier " + d.id, new Vector3(r.center.x, d.y * 0.5f, r.center.y), new Vector3(r.width, d.y, r.height), "Rust", parent, true, yaw);
                    var cap = Box("tier top " + d.id, new Vector3(r.center.x, d.y - 0.05f, r.center.y), new Vector3(r.width + 0.2f, 0.2f, r.height + 0.2f), "Deck", parent, false, yaw);
                    Tiers.Add((r, d.y)); continue;
                }
                var holes = DeckHoles(lay, d);
                GameObject go;
                if (holes.Count == 0) go = Slab("deck " + d.id, r, d.y, DeckThick, "Deck", parent, yaw);
                else
                {
                    var parts = new List<Rect> { r }; foreach (var h in holes) parts = Subtract(parts, h);
                    go = new GameObject("deck " + d.id + " (holed)"); go.transform.SetParent(parent); int k = 0;
                    foreach (var pr in parts) Slab("part " + (++k), pr, d.y, DeckThick, "Deck", go.transform);
                }
                bool alongX = r.width >= r.height; float len = alongX ? r.width : r.height, wid = alongX ? r.height : r.width;
                int cols = Mathf.Max(2, Mathf.CeilToInt((len - 8f) / 30f) + 1);
                var centre = new Vector3(r.center.x, 0f, r.center.y); var rot = Quaternion.Euler(0f, yaw, 0f);
                for (int i = 0; i < cols; i++)
                {
                    float t = -len * 0.5f + 4f + (len - 8f) * i / (cols - 1);
                    foreach (int side in new[] { -1, 1 })
                    {
                        float s = side * (wid * 0.5f - 0.7f); var local = alongX ? new Vector3(t, 0f, s) : new Vector3(s, 0f, t);
                        var c = centre + rot * local; float h = d.y - DeckThick;
                        if (h < 1f || holes.Any(ho => ho.Contains(new Vector2(c.x, c.z))) || InDoorway(lay, c.x, c.z)) continue;
                        var cg = new GameObject("column"); cg.transform.SetParent(parent); cg.transform.position = new Vector3(c.x, h * 0.5f, c.z);
                        var size = new Vector3(1.2f, h, 1.2f);
                        cg.AddComponent<MeshFilter>().sharedMesh = BoxMesh(cg.transform.position, size, 6f); cg.AddComponent<MeshRenderer>().sharedMaterial = BoxMat("Rail");
                        cg.AddComponent<BoxCollider>().size = size; columns++;
                    }
                }
            }
            return n;
        }

        // the map-plane AABB of every deck (inflated 1 m) and ramp: a piece standing in one is not given a solid box
        static List<Rect> DeckRects(LLayout lay)
        {
            var o = new List<Rect>();
            foreach (var d in lay.decks)
            {
                var r = R4(d.rect); float a = d.ang * Mathf.Deg2Rad; float hw = (Mathf.Abs(Mathf.Cos(a)) * r.width + Mathf.Abs(Mathf.Sin(a)) * r.height) * 0.5f, hh = (Mathf.Abs(Mathf.Sin(a)) * r.width + Mathf.Abs(Mathf.Cos(a)) * r.height) * 0.5f;
                o.Add(new Rect(r.center.x - hw - 1f, r.center.y - hh - 1f, hw * 2f + 2f, hh * 2f + 2f));
            }
            foreach (var q in lay.ramps)
            {
                float hw = q.w * 0.5f + 1f;
                o.Add(Rect.MinMaxRect(Mathf.Min(q.from[0], q.to[0]) - hw, Mathf.Min(q.from[1], q.to[1]) - hw, Mathf.Max(q.from[0], q.to[0]) + hw, Mathf.Max(q.from[1], q.to[1]) + hw));
            }
            return o;
        }

        // stairs: solid steps (StepRise m each) for the eye and ONE sloped box through the step noses for the mech; ramps: a sloped slab. Both end flush with the decks.
        static void BuildRamp(LRamp q, Transform parent)
        {
            var a = new Vector3(q.from[0], q.from[2], q.from[1]); var b = new Vector3(q.to[0], q.to[2], q.to[1]);
            var hd = new Vector3(b.x - a.x, 0f, b.z - a.z); float run = hd.magnitude; var dir = hd / run; float dy = b.y - a.y;
            float yaw = Mathf.Atan2(-dir.z, dir.x) * Mathf.Rad2Deg; float pitch = Mathf.Atan2(dy, run) * Mathf.Rad2Deg; float len = Mathf.Sqrt(run * run + dy * dy);
            var mid = (a + b) * 0.5f;
            var go = new GameObject(q.kind + " " + q.id); go.transform.SetParent(parent);
            go.transform.SetPositionAndRotation(new Vector3(mid.x, 0f, mid.z), Quaternion.Euler(0f, yaw, 0f));
            float baseY = Mathf.Min(a.y, b.y);
            if (q.kind == "stairs")
            {
                int steps = Mathf.Max(2, Mathf.CeilToInt(Mathf.Abs(dy) / StepRise));
                var v = new List<Vector3>(); var nrm = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
                for (int i = 0; i < steps; i++)
                {
                    float x0 = -run * 0.5f + run * i / steps, x1 = -run * 0.5f + run * (i + 1) / steps;
                    float top = a.y + dy * (i + 1) / steps; float bot = baseY - 0.3f;
                    AppendBox(v, nrm, uv, tri, new Vector3((x0 + x1) * 0.5f, (top + bot) * 0.5f, 0f), new Vector3(x1 - x0, top - bot, q.w), new Vector3(mid.x, 0f, mid.z), 4f);
                }
                var m = new Mesh { name = "steps" }; m.SetVertices(v); m.SetNormals(nrm); m.SetUVs(0, uv); m.SetTriangles(tri, 0); m.RecalculateBounds();
                go.AddComponent<MeshFilter>().sharedMesh = m; go.AddComponent<MeshRenderer>().sharedMaterial = BoxMat("Rail");
                var ramp = new GameObject("slope"); ramp.transform.SetParent(go.transform, false);
                ramp.transform.localPosition = new Vector3(0f, mid.y, 0f); ramp.transform.localRotation = Quaternion.Euler(0f, 0f, pitch);
                var bc = ramp.AddComponent<BoxCollider>(); bc.size = new Vector3(len + 0.4f, 0.6f, q.w); bc.center = new Vector3(0f, -0.3f, 0f);
            }
            else
            {
                var size = new Vector3(len + 0.4f, DeckThick, q.w);
                var slab = new GameObject("slab"); slab.transform.SetParent(go.transform, false);
                slab.transform.localPosition = new Vector3(0f, mid.y - DeckThick * 0.5f, 0f); slab.transform.localRotation = Quaternion.Euler(0f, 0f, pitch);
                slab.AddComponent<MeshFilter>().sharedMesh = BoxMesh(mid, size, 6f); slab.AddComponent<MeshRenderer>().sharedMaterial = BoxMat("Deck");
                slab.AddComponent<BoxCollider>().size = size;
            }
        }

        // appends one box (local centre and size) to a mesh under construction; UVs run in world metres from `origin`, Tile m per repeat
        static void AppendBox(List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> t, Vector3 centre, Vector3 size, Vector3 origin, float tile)
        {
            Vector3[] ax = { Vector3.right, Vector3.up, Vector3.forward }; var h = size * 0.5f;
            for (int i = 0; i < 6; i++)
            {
                int k = i / 2; var nrm = ax[k] * (i % 2 == 0 ? 1f : -1f); var a = ax[(k + 1) % 3]; var b = ax[(k + 2) % 3];
                Vector3 C(float sa, float sb) => centre + Vector3.Scale(nrm + a * sa + b * sb, h);
                Vector3[] q = { C(-1, -1), C(1, -1), C(1, 1), C(-1, 1) };
                int o = v.Count;
                foreach (var pt in q) { v.Add(pt); n.Add(nrm); var w = pt + origin; uv.Add(new Vector2(Vector3.Dot(w, a), Vector3.Dot(w, b)) / tile); }
                if (Vector3.Dot(Vector3.Cross(q[1] - q[0], q[2] - q[0]), nrm) >= 0f) t.AddRange(new[] { o, o + 1, o + 2, o, o + 2, o + 3 });
                else t.AddRange(new[] { o, o + 2, o + 1, o, o + 3, o + 2 });
            }
        }

        // one layout piece: a pack FBX (turned PieceYaw) or a ProtoFactor prefab (scaled so its longer side is the footprint's), centred on x,z with its bottom at y,
        // turned `rot` degrees counter-clockwise on the map. A solid box only when it stands on the ground and no deck or ramp runs through it.
        const float PitReliefY = 0.3f;   // Ground_04_a is 31 m tall relief: squashed to 9 m so it stays inside the 15 m pit
        static readonly HashSet<string> NoSolid = new HashSet<string> { "Mega_factory_assembly_02", "Grain_terminal_assembly", "Ground_04_a", "Grain_terminal_01" };   // open frames (the colossus jig scaffold too)
        // the downloaded finish sets come Z-up next to the Blender exports: turn each finish so its box matches the base piece's (size and pivot)
        static readonly Dictionary<string, Quaternion> FinishTurns = new Dictionary<string, Quaternion>();
        static void FinishTurn(GameObject inst, string baseName)
        {
            if (!FinishTurns.TryGetValue(baseName, out var fix))
            {
                fix = Quaternion.identity;
                var guid = AssetDatabase.FindAssets(baseName + " t:Model").Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(a => !a.Contains("/Finishes/") && System.IO.Path.GetFileNameWithoutExtension(a) == baseName);
                if (guid != null)
                {
                    Bounds LB(GameObject g) { var rs = g.GetComponentsInChildren<Renderer>(); var bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds); return bb; }
                    var orig = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(guid)); orig.transform.position = Vector3.zero; orig.transform.rotation = Quaternion.identity;
                    var ob = LB(orig); Object.DestroyImmediate(orig);
                    var tmp = Object.Instantiate(inst); tmp.transform.position = Vector3.zero; float best = float.MaxValue;
                    foreach (var ex in new[] { 0, 90, 180, 270 }) foreach (var ey in new[] { 0, 90, 180, 270 }) foreach (var ez in new[] { 0, 90, 180, 270 })
                    {
                        var q = Quaternion.Euler(ex, ey, ez); tmp.transform.rotation = q; var b = LB(tmp);
                        float d = (b.size - ob.size).sqrMagnitude * 4f + (b.min - ob.min).sqrMagnitude + (b.max - ob.max).sqrMagnitude;
                        if (d < best) { best = d; fix = q; }
                    }
                    Object.DestroyImmediate(tmp);
                    Debug.Log($"FinishTurn {baseName}: {fix.eulerAngles} err {best:0.0}");
                }
                FinishTurns[baseName] = fix;
            }
            inst.transform.localRotation = Quaternion.Euler(0f, PieceYaw, 0f) * fix;
        }

        static GameObject PlacePiece(LPiece p, Transform parent, List<Rect> blockers, out bool solid, out string why)
        {
            solid = false; why = null;
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/" + p.path);
            if (!fbx) { why = "not found: " + p.path; return null; }
            bool pf = p.path.StartsWith("Protofactor/") || p.path.StartsWith("Protofactor ") || p.path.StartsWith("SailOut/Enemies/");   // scaled to the footprint
            var holder = new GameObject("piece " + p.piece + (string.IsNullOrEmpty(p.role) ? "" : " - " + p.role)); holder.transform.SetParent(parent);
            holder.transform.SetPositionAndRotation(new Vector3(p.x, p.y, p.z), Quaternion.identity);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(fbx, holder.transform);
            inst.transform.localPosition = Vector3.zero; inst.transform.localRotation = Quaternion.Euler(0f, pf ? 0f : PieceYaw, 0f); inst.transform.localScale = p.piece == "Ground_04_a" ? new Vector3(1f, PitReliefY, 1f) : p.path.Contains("/Finishes/") ? fbx.transform.localScale : Vector3.one;
            if (p.path.StartsWith("SailOut/Enemies/")) StripToStatue(inst);
            if (p.path.Contains("/Finishes/") && p.piece.EndsWith("_chrome")) FinishTurn(inst, p.piece.Substring(0, p.piece.Length - 7));
            var rs = inst.GetComponentsInChildren<Renderer>().Where(r => !(r is ParticleSystemRenderer)).ToArray();
            if (rs.Length == 0) { why = "no renderers"; Object.DestroyImmediate(holder); return null; }
            Bounds B() { var bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds); return bb; }
            var b0 = B();
            if (pf && p.fp != null && p.fp.Length >= 2)
            {
                float s = Mathf.Max(p.fp[0], p.fp[1]) / Mathf.Max(b0.size.x, b0.size.z, 0.01f); inst.transform.localScale = Vector3.one * s; b0 = B(); PfScale[p.piece] = s;
            }
            inst.transform.position += new Vector3(p.x - b0.center.x, p.y - b0.min.y, p.z - b0.center.z);
            var bb2 = B(); var pos = holder.transform.position;
            Tops.Add((p.piece, new Vector3(bb2.center.x, bb2.max.y, bb2.center.z)));
            if (p.zone == "floors")
            {   // the pack's paving: its own mesh is the walk surface (bays, kerbs and the buried rough end), it casts no shadow, and no bounds box
                // in the proving hall the paving is look only: its 1 m posts and drain covers would snag a mech or the boss on the Warden's floor (the hall's own floor is the walk surface)
                if (p.role == null || !p.role.Contains("proving hall")) foreach (var mf in inst.GetComponentsInChildren<MeshFilter>()) { var mc = mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; }
                foreach (var r in rs) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                Placed.Add((p, holder)); holder.transform.rotation = Quaternion.Euler(0f, -p.rot, 0f); solid = true; return holder;
            }
            bool free = p.y <= 0.5f && !NoSolid.Contains(p.piece);
            if (free)
            {   // the box as turned on the map (rect from the axis-aligned bounds turned by rot): test against every deck and ramp
                float a = p.rot * Mathf.Deg2Rad; float hw = (Mathf.Abs(Mathf.Cos(a)) * bb2.size.x + Mathf.Abs(Mathf.Sin(a)) * bb2.size.z) * 0.45f, hh = (Mathf.Abs(Mathf.Sin(a)) * bb2.size.x + Mathf.Abs(Mathf.Cos(a)) * bb2.size.z) * 0.45f;
                var foot = new Rect(p.x - hw, p.z - hh, hw * 2f, hh * 2f);
                if (blockers.Any(r => r.Overlaps(foot))) free = false;
            }
            if (free)
            {
                var bc = holder.AddComponent<BoxCollider>(); bc.center = bb2.center - pos; bc.size = bb2.size; solid = true;
            }
            Placed.Add((p, holder));
            holder.transform.rotation = Quaternion.Euler(0f, -p.rot, 0f);   // turn the whole holder about its (x, z) after the box was taken, so the box turns with it
            return holder;
        }

        // pack materials must show their textures: anything not URP Lit (error, Standard, Unlit, Legacy) gets a URP Lit twin carrying its maps
        static int FixPackMaterials(Transform root)
        {
            int fixedMats = 0; var twins = new Dictionary<Material, Material>();
            var urpLit = Shader.Find("Universal Render Pipeline/Lit");
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer) continue;
                var mats = r.sharedMaterials; bool dirty = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (!m || !m.shader || m.shader == urpLit) continue;
                    string sn = m.shader.name;
                    if (!(sn.StartsWith("Standard") || sn.StartsWith("Legacy") || sn.Contains("InternalError") || sn.StartsWith("Autodesk"))) continue;   // URP and custom (neon, toon) shaders stay
                    if (!twins.TryGetValue(m, out var t))
                    {
                        t = new Material(urpLit) { name = "Fv2_pack_" + m.name };
                        Texture tex = m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") : null;
                        if (!tex && m.HasProperty("_MainTex")) tex = m.GetTexture("_MainTex");
                        if (tex) t.SetTexture("_BaseMap", tex);
                        Color bc = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white;
                        t.SetColor("_BaseColor", tex ? Color.white : bc);
                        if (m.HasProperty("_BumpMap") && m.GetTexture("_BumpMap")) { t.SetTexture("_BumpMap", m.GetTexture("_BumpMap")); t.EnableKeyword("_NORMALMAP"); }
                        if (m.HasProperty("_EmissionMap") && m.GetTexture("_EmissionMap")) { t.SetTexture("_EmissionMap", m.GetTexture("_EmissionMap")); t.EnableKeyword("_EMISSION"); t.SetColor("_EmissionColor", m.HasProperty("_EmissionColor") ? m.GetColor("_EmissionColor") : Color.white); }
                        t.SetFloat("_Smoothness", 0.3f);
                        t = SaveMat(t, MatDir + "/Fv2_pack_" + twins.Count + ".mat");
                        twins[m] = t;
                    }
                    mats[i] = t; dirty = true; fixedMats++;
                }
                if (dirty) r.sharedMaterials = mats;
            }
            return fixedMats;
        }

        // ---- V4 night look (plan 3.0): warm dark ambient, haze, a dim moon, sodium lamps along the Convoy route, red work lights, molten fires, smoke
        static Transform _lightsRoot; static int _lights; static Material _flameMat, _discMat;
        static Light Lamp(string name, float x, float y, float z, Color c, float range, float intensity)
        {
            if (_lights >= MaxLights) return null;
            var go = new GameObject(name); go.transform.SetParent(_lightsRoot); go.transform.position = new Vector3(x, y, z);
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = c; l.range = range; l.intensity = intensity; l.shadows = LightShadows.None;
            _lights++; return l;
        }

        static void Fire(string name, Vector3 at, float boost, Material flameMat, Material discMat)
        {
            var g = new GameObject("molten " + name); g.transform.SetParent(_lightsRoot); g.transform.position = at;
            var l = Lamp("molten light " + name, at.x, at.y + MoltenHeight, at.z, MoltenColour, MoltenRange, MoltenIntensity * boost);
            if (l) { l.transform.SetParent(g.transform, true); var f = l.gameObject.AddComponent<FoundryFlicker>(); f.Amount = MoltenFlickerAmount; f.Speed = MoltenFlickerSpeed; }
            float[] dia = { 6.5f, 4.6f, 3f }; Vector2[] off = { Vector2.zero, new Vector2(0.9f, -0.6f), new Vector2(-0.7f, 0.8f) };
            for (int i = 0; i < 3; i++)
            {
                var d = GameObject.CreatePrimitive(PrimitiveType.Cylinder); d.name = "pool disc " + (i + 1); d.transform.SetParent(g.transform);
                d.transform.localPosition = new Vector3(off[i].x, 0.08f + 0.06f * i, off[i].y); d.transform.localScale = new Vector3(dia[i], 0.03f, dia[i]);
                Object.DestroyImmediate(d.GetComponent<Collider>()); d.GetComponent<Renderer>().sharedMaterial = discMat;
                d.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            var fl = new GameObject("flame"); fl.transform.SetParent(g.transform, false); fl.transform.localPosition = new Vector3(0f, 0.3f, 0f); fl.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var ps = fl.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.loop = true; m.prewarm = true; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = 80;
            m.startLifetime = new ParticleSystem.MinMaxCurve(1f, 1.6f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(FlameHeightMin / 1.3f, FlameHeightMax / 1.3f);
            m.startSize = new ParticleSystem.MinMaxCurve(1.8f, 3.2f); m.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            m.startColor = new Color(1f, 0.55f, 0.15f, 0.9f);
            var e = ps.emission; e.rateOverTime = 30f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 6f; sh.radius = 1.6f;
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.7f), new Keyframe(0.35f, 1f), new Keyframe(1f, 0.15f)));
            var cl = ps.colorOverLifetime; cl.enabled = true; var gr = new Gradient();
            gr.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.75f, 0.3f), 0f), new GradientColorKey(new Color(1f, 0.4f, 0.08f), 0.4f), new GradientColorKey(new Color(0.7f, 0.1f, 0.03f), 1f) },
                       new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(0f, 1f) });
            cl.color = gr;
            var pr = fl.GetComponent<ParticleSystemRenderer>(); pr.sharedMaterial = flameMat; pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; pr.receiveShadows = false;
            ps.Play();
        }

        static string Lighting(Transform root, LLayout lay)
        {
            _lightsRoot = new GameObject("Night lights").transform; _lightsRoot.SetParent(root); _lights = 0;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = AmbientSky; RenderSettings.ambientEquatorColor = AmbientEquator; RenderSettings.ambientGroundColor = AmbientGround;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Exponential; RenderSettings.fogColor = FogColour; RenderSettings.fogDensity = FogDensity * 0.6f;   // the map is twice the old one
            RenderSettings.reflectionIntensity = 0.3f;
            var skyShader = Shader.Find("FlatKit/GradientSkybox");
            if (skyShader)
            {
                var sky = new Material(skyShader);
                sky.SetColor("_Color1", SkyHorizon); sky.SetColor("_Color2", SkyZenith); sky.SetFloat("_Exponent", 0.6f);
                sky = SaveMat(sky, MatDir + "/Fv2_Sky.mat");
                RenderSettings.skybox = sky;
            }
            else RenderSettings.skybox = null;
            // the level keeps this night in play: the toon profile's time of day and purple fog pass stand aside while it is loaded (SoLevelLook)
            var look = new GameObject("Level look").AddComponent<SoLevelLook>(); look.transform.SetParent(_lightsRoot);
            look.FogNear = new Color(FogColour.r * 0.5f, FogColour.g * 0.5f, FogColour.b * 0.5f, 0f); look.FogMid = new Color(FogColour.r, FogColour.g, FogColour.b, 0.42f);
            look.FogFar = new Color(SkyHorizon.r, SkyHorizon.g, SkyHorizon.b, 0.62f); look.FogStart = 25f; look.FogEnd = 480f; look.GroundMist = new Color(0.35f, 0.24f, 0.14f, 0.3f);
            var moon = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).FirstOrDefault(l => l.type == LightType.Directional);
            if (!moon) { moon = new GameObject("Moon").AddComponent<Light>(); moon.type = LightType.Directional; }
            moon.transform.SetParent(_lightsRoot, true);
            moon.color = MoonColour; moon.intensity = MoonIntensity; moon.shadows = LightShadows.Soft; moon.shadowStrength = MoonShadowStrength;
            moon.transform.rotation = Quaternion.Euler(48f, -35f, 0f);

            // Convoy-route lamps every 60 m, a pole 11 m beside the lane
            var poleMat = InkMat("Pole", Hex("1e2024")); var lampMat = EmissiveMat("Lamp", SodiumColour, 4f);
            _polesRoot = new GameObject("Lamp poles").transform; _polesRoot.SetParent(root);
            float next = 0f; int poles = 0, packPoles = 0; const float spacing = 60f;
            for (int i = 0; i + 1 < Route.Length; i++)
            {
                var a = Route[i]; var b = Route[i + 1]; float len = Vector2.Distance(a, b); var dir = (b - a) / len; var perp = new Vector2(-dir.y, dir.x);
                float along = next;
                for (; along < len; along += spacing)
                {
                    var pt = a + dir * along + perp * PoleSide; ++poles;
                    if (PackLamp("pole " + poles, new Vector3(pt.x, 0f, pt.y), new Vector2(-perp.x, -perp.y), PoleHeight, _polesRoot)) packPoles++;
                    else
                    {
                        var pole = GameObject.CreatePrimitive(PrimitiveType.Cube); pole.name = "pole " + poles; pole.transform.SetParent(_polesRoot);
                        pole.transform.position = new Vector3(pt.x, PoleHeight * 0.5f, pt.y); pole.transform.localScale = new Vector3(0.5f, PoleHeight, 0.5f);
                        Object.DestroyImmediate(pole.GetComponent<Collider>()); pole.GetComponent<Renderer>().sharedMaterial = poleMat;
                    }
                    Lamp("lane light " + poles, pt.x - perp.x * 3f, PoleHeight - 0.5f, pt.y - perp.y * 3f, SodiumColour, PoleRange, PoleIntensity);
                }
                next = along - len;
            }
            // the war works (hall interior, sodium above the line, red at paint and the test bay), the Warden's floor, the high decks
            var red = Hex("ff2a1a");
            for (int i = 0; i < 6; i++) Lamp("hall sodium " + (i + 1), 595f + 50f * i, 26f, 355f, SodiumColour, 90f, 700f);
            foreach (var x in new[] { 745f, 795f }) Lamp("hall red " + x, x, 14f, 372f, red, 50f, 450f);
            foreach (var d in new[] { new Vector2(800, 467), new Vector2(920, 467), new Vector2(800, 567), new Vector2(920, 567) }) Lamp("warden rim " + d, d.x, 16f, d.y, SodiumColour, 80f, 600f);
            foreach (var d in new[] { new Vector2(120, 643), new Vector2(570, 565), new Vector2(1040, 780) }) Lamp("deck lamp " + d, d.x, 14f, d.y, SodiumColour, 60f, 350f);
            // round 3 (outdoor night contrast): warm pools of sodium at the route's corners and the canyon, so the streets read in pools of light between dark walls
            foreach (var d in new[] { new Vector2(140, 160), new Vector2(250, 170), new Vector2(250, 260), new Vector2(330, 150), new Vector2(470, 300), new Vector2(490, 360), new Vector2(430, 410), new Vector2(740, 650), new Vector2(750, 700), new Vector2(560, 150) })
                Lamp("street pool " + d, d.x, 16f, d.y, SodiumColour, 42f, 520f);
            // molten fire groups: stove platform, furnace, both cooling towers, the slag pit
            var flameMat = ParticleMat("Flame", true); var discMat = EmissiveMat("MoltenPool", MoltenColour, 3.5f); _flameMat = flameMat; _discMat = discMat;
            Fire("stove", new Vector3(320f, 8f, 280f), 1f, flameMat, discMat); Fire("furnace", new Vector3(360f, 16f, 354f), 1.3f, flameMat, discMat);
            Fire("cooling tower a", new Vector3(960f, 0f, 660f), 1f, flameMat, discMat); Fire("cooling tower b", new Vector3(1120f, 0f, 660f), 1f, flameMat, discMat);
            Fire("slag pit", new Vector3(807f, -15f, 115f), 1.6f, flameMat, discMat);

            // smoke from the tallest pack pieces (stacks, cooling towers), at least 45 m apart
            var smokeMat = ParticleMat("Smoke", false); int plumes = 0; var used = new List<Vector3>();
            foreach (var t in Tops.Where(t => t.top.y >= PlumeMinHeight).OrderByDescending(t => t.top.y))
            {
                if (plumes >= Plumes) break;
                if (used.Any(u => Vector2.Distance(new Vector2(u.x, u.z), new Vector2(t.top.x, t.top.z)) < PlumeSpacing)) continue;
                used.Add(t.top); plumes++;
                var go = new GameObject("smoke " + plumes); go.transform.SetParent(_lightsRoot); go.transform.position = t.top; go.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
                var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = ps.main; main.loop = true; main.prewarm = true; main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.startLifetime = PlumeLifetime; main.startSpeed = new ParticleSystem.MinMaxCurve(PlumeSpeedMin, PlumeSpeedMax);
                main.startSize = new ParticleSystem.MinMaxCurve(PlumeSizeMin * 1.5f, PlumeSizeMax * 1.5f); main.startColor = new Color(0.55f, 0.47f, 0.40f, 0.6f); main.maxParticles = 160;
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
                var em = ps.emission; em.rateOverTime = 10f;
                var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 8f; sh.radius = 4f;
                var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.4f), new Keyframe(1f, 2.6f)));
                var col = ps.colorOverLifetime; col.enabled = true; var grad = new Gradient();
                grad.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.55f, 0.25f), 0f), new GradientColorKey(new Color(0.62f, 0.50f, 0.42f), 0.25f), new GradientColorKey(new Color(0.42f, 0.38f, 0.36f), 1f) },
                             new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.85f, 0.15f), new GradientAlphaKey(0f, 1f) });
                col.color = grad;
                var pr = go.GetComponent<ParticleSystemRenderer>(); pr.sharedMaterial = smokeMat; pr.sortingFudge = 10f; pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; pr.receiveShadows = false;
                ps.Play();
            }
            return $"night: {_lights} lights ({poles} lane poles, {packPoles} pack Lights_C_03), {plumes} smoke plumes, 5 fire groups";
        }

        const string TexDir = "Assets/_IndustrialZone/Textures/";
        const StaticEditorFlags StaticFlags = StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic;
        class Part { public string Name; public GameObject Fbx; public Vector3 Size, Centre; public float MinY; public int Used; }
        struct InkTex { public string Tex; public float Tile; public Color Tint; }
        static InkTex T(string tex, float tile, string tint) => new InkTex { Tex = tex, Tile = tile, Tint = Hex(tint) };
        // two colour textures for the walls and stacks (Concrete_panel_color for Slate, Rust_panel_color for Rust), the rest per ink; world-space tiling, Tile = metres per repeat
        static readonly Dictionary<string, InkTex> InkTextures = new Dictionary<string, InkTex>
        {
            ["Slate"] = T("Concrete_panel_color", 10f, "d0d4da"), ["Stone"] = T("Concrete_basic_color", 10f, "ffffff"), ["Rust"] = T("Rust_panel_color", 6f, "ffffff"),
            ["Ochre"] = T("Yellow_panel_color", 6f, "e8d8b8"), ["Deck"] = T("Metal_panel_main_color", 6f, "c0c0c0"), ["Podium"] = T("dark_grey_color", 6f, "ffffff"),
            ["Rail"] = T("Metal_panel_main_color", 6f, "c0c0c0"), ["Lane"] = T("dark_concrete_color", 8f, "b8b8b8"), ["Pave"] = T("dark_concrete_color", 8f, "b8b8b8"), ["Floor"] = T("Concrete_floor_color", 14f, "d8d8d8"),   // the lane is asphalt (no joint grid); only indoors, where it reads as slabs, does the pack's slab-jointed floor show
            ["AwnRed"] = T("Rust_panel_color", 6f, "ffffff"), ["Indigo"] = T("Metal_panel_large_color", 6f, "b0b0d8"),
        };

        static Texture2D PackTex(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + name + ".jpg");

        // the ink's material with its tiled pack texture (flat colour only when the pack is not imported)
        static Material BoxMat(string ink)
        {
            var col = Inks.TryGetValue(ink, out var c) ? c : Hex("808080");
            var m = InkMat(ink, col);
            Texture2D tex = null;
            if (InkTextures.TryGetValue(ink, out var it)) tex = PackTex(it.Tex);
            m.SetTexture("_BaseMap", tex); m.SetTextureScale("_BaseMap", Vector2.one); m.SetTextureOffset("_BaseMap", Vector2.zero);
            if (tex) { m.SetColor("_BaseColor", it.Tint); m.SetFloat("_Smoothness", 0.15f); }
            EditorUtility.SetDirty(m); return m;
        }


        static Mesh BoxMesh(Vector3 centre, Vector3 size, float tile)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            Vector3[] ax = { Vector3.right, Vector3.up, Vector3.forward }; var h = size * 0.5f;
            for (int i = 0; i < 6; i++)
            {
                int k = i / 2; var nrm = ax[k] * (i % 2 == 0 ? 1f : -1f); var a = ax[(k + 1) % 3]; var b = ax[(k + 2) % 3];
                Vector3 C(float sa, float sb) => Vector3.Scale(nrm + a * sa + b * sb, h);
                Vector3[] q = { C(-1, -1), C(1, -1), C(1, 1), C(-1, 1) };
                int o = v.Count;
                foreach (var pt in q) { v.Add(pt); n.Add(nrm); var w = pt + centre; uv.Add(new Vector2(Vector3.Dot(w, a), Vector3.Dot(w, b)) / tile); }
                if (Vector3.Dot(Vector3.Cross(q[1] - q[0], q[2] - q[0]), nrm) >= 0f) t.AddRange(new[] { o, o + 1, o + 2, o, o + 2, o + 3 });
                else t.AddRange(new[] { o, o + 2, o + 1, o, o + 3, o + 2 });
            }
            var m = new Mesh { name = "box mesh" }; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateBounds();
            return m;
        }

        // a pack part: its FBX and its size and centre at scale 1 (renderer bounds of an instance at the origin, no turn)
        static Part GetPart(string piece)
        {
            if (PartCache.TryGetValue(piece, out var have)) return have;
            Part part = null;
            string path = _pieces != null ? FindFbx(piece, _pieces) : null;
            var fbx = path != null ? AssetDatabase.LoadAssetAtPath<GameObject>(path) : null;
            if (fbx)
            {
                var tmp = new GameObject("measure");
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(fbx, tmp.transform);
                inst.transform.localPosition = Vector3.zero; inst.transform.localRotation = Quaternion.identity; inst.transform.localScale = Vector3.one;
                var rs = inst.GetComponentsInChildren<Renderer>();
                if (rs.Length > 0)
                {
                    var bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds);
                    part = new Part { Name = piece, Fbx = fbx, Size = bb.size, Centre = bb.center, MinY = bb.min.y };
                }
                Object.DestroyImmediate(tmp);
            }
            PartCache[piece] = part; return part;
        }
        static readonly Dictionary<string, Part> PartCache = new Dictionary<string, Part>();

        // the part standing on the ground at (x, groundY, z), turned yaw degrees and scaled uniformly, centred on its footprint
        static GameObject PlacePart(Part part, Vector3 groundCentre, float yaw, float scale, Transform parent, string name)
        {
            var holder = new GameObject(name); holder.transform.SetParent(parent);
            holder.transform.position = groundCentre; holder.transform.rotation = Quaternion.Euler(0f, yaw, 0f); holder.transform.localScale = Vector3.one * scale;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(part.Fbx, holder.transform);
            inst.transform.localRotation = Quaternion.identity; inst.transform.localScale = Vector3.one;
            inst.transform.localPosition = new Vector3(-part.Centre.x, -part.MinY, -part.Centre.z);
            return holder;
        }

        // Adds or refreshes the level in SailOutLab's list at index 2 (after the Uplink and the garage), then leaves the Lab scene saved.
        static void Register(SoLevel level)
        {
            var scene = EditorSceneManager.OpenScene(SoSceneBuilder.ScenePath, OpenSceneMode.Single);
            var lv = Object.FindAnyObjectByType<SoLevels>();
            lv.Levels.RemoveAll(l => l.Name == LevelName);
            int garage = lv.Levels.FindIndex(l => l.Name == "Mech garage");   // right after the garage (key 3) once it exists, else index 1 (key 2)
            lv.Levels.Insert(Mathf.Min(garage >= 0 ? garage + 1 : 1, lv.Levels.Count), level);
            EditorUtility.SetDirty(lv);
            EditorSceneManager.SaveScene(scene);
        }

        static Dictionary<string, string> LoadPieces()
        {
            var d = new Dictionary<string, string>();
            try
            {
                var json = File.ReadAllText(Path.Combine(Repo, "art/hardlight/kit/iz/iz_pieces.json"));
                foreach (var p in JsonUtility.FromJson<Pieces>("{\"items\":" + json + "}").items) if (!d.ContainsKey(p.piece)) d[p.piece] = p.file;
            }
            catch (Exception) { }   // the list only breaks ties between two objects of one name   // first entry wins ("Crane" is listed twice: the building one)
            return d;
        }

        static string FindFbx(string piece, Dictionary<string, string> pieces)
        {
            var hits = AssetDatabase.FindAssets(piece + " t:Model", new[] { PackRoot }).Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => Path.GetFileNameWithoutExtension(p) == piece).ToList();
            if (hits.Count == 0) return null;
            if (hits.Count == 1) return hits[0];
            // two objects of one name: buildings come from the HERO folders, props from their set folders
            bool building = pieces.TryGetValue(piece, out var f) && f == "buildings";
            return hits.OrderBy(h => h.Contains("/HERO_") == building ? 0 : 1).First();
        }


        // a pack lamp pole (Lights_C_03: a post with an arm) standing at basePt, its arm turned toward the lane; false when the part is missing
        static bool PackLamp(string name, Vector3 basePt, Vector2 towardLane, float height, Transform parent)
        {
            var part = GetPart("Lights_C_03"); if (part == null) return false;
            var baseXZ = LampBase(part, out _);
            var arm = new Vector2(part.Centre.x, part.Centre.z) - baseXZ; if (arm.sqrMagnitude < 1e-4f) arm = Vector2.right;
            float yaw = Mathf.Atan2(towardLane.x, towardLane.y) * Mathf.Rad2Deg - Mathf.Atan2(arm.x, arm.y) * Mathf.Rad2Deg; float s = height / part.Size.y;
            var holder = new GameObject(name); holder.transform.SetParent(parent);
            holder.transform.position = basePt; holder.transform.rotation = Quaternion.Euler(0f, yaw, 0f); holder.transform.localScale = Vector3.one * s;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(part.Fbx, holder.transform);
            inst.transform.localRotation = Quaternion.identity; inst.transform.localScale = Vector3.one;
            inst.transform.localPosition = new Vector3(-baseXZ.x, -part.MinY, -baseXZ.y);
            return true;
        }

        static Vector2 _lampBase; static bool _lampBaseDone;
        // where the post stands in the part's own frame: the mean xz of the vertices within 0.4 m of the lowest point (readable meshes only); else the -z end of the long axis
        static Vector2 LampBase(Part part, out bool measured)
        {
            measured = true;
            if (_lampBaseDone) return _lampBase;
            var sum = Vector2.zero; int cnt = 0;
            var tmp = new GameObject("measure"); var inst = (GameObject)PrefabUtility.InstantiatePrefab(part.Fbx, tmp.transform);
            inst.transform.localPosition = Vector3.zero; inst.transform.localRotation = Quaternion.identity; inst.transform.localScale = Vector3.one;
            foreach (var mf in inst.GetComponentsInChildren<MeshFilter>())
            {
                var m = mf.sharedMesh; if (!m || !m.isReadable) continue;
                foreach (var v in m.vertices) { var w = mf.transform.TransformPoint(v); if (w.y < part.MinY + 0.4f) { sum += new Vector2(w.x, w.z); cnt++; } }
            }
            Object.DestroyImmediate(tmp);
            if (cnt > 0) _lampBase = sum / cnt;
            else { measured = false; _lampBase = new Vector2(part.Centre.x, part.Centre.z - part.Size.z * 0.5f + 0.15f); }
            _lampBaseDone = true; return _lampBase;
        }

        static Material EmissiveMat(string name, Color col, float hdr)
        {
            var m = InkMat(name, col * 0.4f);
            m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", col * hdr); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            EditorUtility.SetDirty(m); return m;
        }

        // a soft radial blob saved as a png asset (Default-Particle.psd is not reliably available in batch); alpha falls off smoothly
        static Texture2D SoftBlob()
        {
            string path = MatDir + "/Fv2_Blob.png";
            var have = AssetDatabase.LoadAssetAtPath<Texture2D>(path); if (have) return have;
            const int n = 64; var t = new Texture2D(n, n, TextureFormat.RGBA32, false); var px = new Color[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n * 0.5f, n * 0.5f)) / (n * 0.5f); float a = Mathf.Clamp01(1f - d); a = a * a * (3f - 2f * a);
                px[y * n + x] = new Color(1f, 1f, 1f, a);
            }
            t.SetPixels(px); File.WriteAllBytes(Path.Combine(Application.dataPath, "..", path), t.EncodeToPNG()); Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(path);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path); imp.alphaIsTransparency = true; imp.mipmapEnabled = false; imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // URP/Particles/Unlit, transparent surface; additive for flames, alpha blend for smoke. Settings rewritten each build (in place: SaveMat) so stale ones cannot hide the plumes.
        static Material ParticleMat(string name, bool additive)
        {
            string path = MatDir + "/Fv2_" + name + ".mat";
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (!shader) return AssetDatabase.GetBuiltinExtraResource<Material>("Default-Particle.mat");
            var m = new Material(shader) { name = "Fv2_" + name };
            m.SetTexture("_BaseMap", SoftBlob());
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", additive ? 2f : 0f); m.SetFloat("_ZWrite", 0f); m.SetFloat("_Cull", 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetColor("_BaseColor", Color.white);
            return SaveMat(m, path);
        }

        // Q1 2026-12-07 (pink sparks): CreateAsset over an existing path replaces the asset and breaks every reference already made to it (earlier
        // renderers in this build, the saved scene). Every builder material goes through here: an existing asset is updated in place, a missing one created.
        static Material SaveMat(Material fresh, string path)
        {
            var have = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!have) { AssetDatabase.CreateAsset(fresh, path); return fresh; }
            if (have == fresh) { EditorUtility.SetDirty(have); return have; }
            have.shader = fresh.shader; have.CopyPropertiesFromMaterial(fresh); have.shaderKeywords = fresh.shaderKeywords; have.renderQueue = fresh.renderQueue;
            have.SetOverrideTag("RenderType", fresh.GetTag("RenderType", false, "")); have.globalIlluminationFlags = fresh.globalIlluminationFlags;
            Object.DestroyImmediate(fresh); EditorUtility.SetDirty(have); return have;
        }

        static Material InkMat(string name, Color col)
        {
            string path = MatDir + "/Fv2_" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", col); m.SetFloat("_Smoothness", 0.1f); m.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
