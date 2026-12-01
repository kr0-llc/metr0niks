// SailOut Foundry v2 (design/plans/2026-12-01-foundry-overhaul.md section 3.9, tasks V2 to V3).
// Builds Assets/SailOut/Levels/FoundryV2.unity from Hardlight's grey-box map foundry2.json: every "iz/<piece>" lot becomes an instance of the
// Industrial Zone pack's FBX of that piece (Assets/_IndustrialZone, gitignored; art/hardlight/kit/iz/iz_pieces.json maps piece names to objects),
// every box prim a flat-colour cube, plus a 600 x 480 ground and Bell-E's start at the insertion. Menu: SailOut/Build Foundry v2; batch entry: Build().
// Read only: the map, the shape jsons (for each lot's footprint) and the pieces list. Writes only Levels/FoundryV2.unity and Levels/FoundryV2Mats/ (both gitignored)
// and the "Foundry v2" entry in SailOutLab's level list.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Hardlight.Gen.Maps;
using SailOut.EditorTools;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SailOut.Foundry
{
    public static class FoundryBuilder
    {
        public const string LevelName = "Foundry v2";
        public const string ScenePath = SoSceneBuilder.LevelDir + "/FoundryV2.unity";
        const string MatDir = SoSceneBuilder.LevelDir + "/FoundryV2Mats";
        const string MapFile = "Assets/Hardlight/Resources/Maps/foundry2.json";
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
            ["Rail"] = Hex("4a4d52"), ["PadPaint"] = Hex("ff4f9a"), ["Indigo"] = Hex("3b3f7a"),
        };
        static Color Hex(string h) => new Color(Convert.ToInt32(h.Substring(0, 2), 16) / 255f, Convert.ToInt32(h.Substring(2, 2), 16) / 255f, Convert.ToInt32(h.Substring(4, 2), 16) / 255f);

        // ---- V4 night look (plan 3.0 / 3.9): all tuning is here. Intensities are URP's inverse-square units: a pole light 11 m up reaches the lane at about I / 120.
        const int MaxLights = 48;                         // realtime point lights, the moon not counted; all of them shadowless (about 45 are made)
        static readonly Color SodiumColour = Hex("ffa23a"), MoltenColour = Hex("ff6a14"), MoonColour = Hex("a0b0c8");   // moon: bluer grey, so shadows read cool against the orange
        const float PoleSpacing = 40f, PoleHeight = 11f, PoleSide = 11f, PoleRange = 55f, PoleIntensity = 120f;   // Convoy-route lamps, one side of the lane: each pole lights ~40 m along the lane
        const float PoleFillRange = 30f, PoleFillIntensity = 40f; const int PoleFillEvery = 3;                  // smaller warm fill at the head of every third pole (light budget)
        const float CanyonRange = 40f, CanyonIntensity = 45f, CanyonSpacing = 60f; const int CanyonMax = 6;    // faint orange point on the top of the canyon's raised blocks
        static readonly Color CanyonColour = Hex("ff8a30");
        const float HallRange = 50f, HallIntensity = 110f, HallHeight = 12f;                                    // casting hall, apron, terminal, dock
        const float MoltenRange = 60f, MoltenIntensity = 300f, MoltenHeight = 5f;                               // stove columns, furnace base, cooling tower base (each a fire group)
        const float MoltenFlickerAmount = 0.3f, MoltenFlickerSpeed = 7f;
        const float MoonIntensity = 1.1f, MoonShadowStrength = 0.7f;
        static readonly Color AmbientSky = Hex("3a3f4a"), AmbientEquator = Hex("2a2c32"), AmbientGround = Hex("1a1a1c");
        static readonly Color FogColour = Hex("4a3524"), SkyHorizon = Hex("5a3820"), SkyZenith = Hex("050608");   // horizon glows warm, zenith near black
        const float FogDensity = 0.0035f;                 // far stacks silhouette against a hazy glow instead of vanishing
        const float InkGlow = 0.35f;                      // Rust and Ochre boxes glow this fraction of their colour (HDR emission)
        const int Plumes = 8; const float PlumeMinHeight = 40f, PlumeSpacing = 45f;   // smoke from the tallest box prims, at least this far apart
        const float PlumeSizeMin = 8f, PlumeSizeMax = 14f, PlumeLifetime = 12f, PlumeSpeedMin = 3f, PlumeSpeedMax = 5f;
        const float FlameHeightMin = 4f, FlameHeightMax = 8f;
        // Convoy route (plan section 2): depot, canyon, casting hall, north lane, dock
        static readonly Vector2[] Route = { new Vector2(60, 80), new Vector2(400, 80), new Vector2(400, 340), new Vector2(578, 340), new Vector2(578, 305) };
        static readonly Vector2[] HallLights = { new Vector2(400, 140), new Vector2(400, 200), new Vector2(400, 260) };
        static readonly Vector2[] StoveColumns = { new Vector2(250, 150), new Vector2(250, 185), new Vector2(250, 220) };
        static readonly Vector2 FurnaceBase = new Vector2(300, 200), CoolingTowerBase = new Vector2(540, 395), Terminal = new Vector2(475, 255), Dock = new Vector2(578, 305);
        static readonly Vector2[] ApronCorners = { new Vector2(556, 150), new Vector2(596, 150), new Vector2(556, 330), new Vector2(596, 330) };   // the Warden's apron

        [Serializable] class Piece { public string piece; public string file; }
        [Serializable] class Pieces { public Piece[] items; }
        [Serializable] class Dims { public int w; public int d; public int h; }

        static string Repo => Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));

        [MenuItem("SailOut/Build Foundry v2")]
        public static string Build()
        {
            var map = AuthoredMap.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "..", MapFile)));
            var pieces = LoadPieces();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SoSceneBuilder.Stage(false);
            Directory.CreateDirectory(Path.Combine(Application.dataPath, "..", MatDir));
            var root = new GameObject("Foundry v2");

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground 600 x 480"; ground.transform.SetParent(root.transform);
            ground.transform.position = new Vector3(map.L * 0.5f, 0f, map.D * 0.5f);
            ground.transform.localScale = new Vector3(map.L / 10f, 1f, map.D / 10f);
            ground.GetComponent<Renderer>().sharedMaterial = GroundMat(map);

            _pieces = pieces; PartCache.Clear(); _lampBaseDone = false;
            var lotsRoot = new GameObject("Lots").transform; lotsRoot.SetParent(root.transform);
            int placed = 0; var missing = new List<string>();
            foreach (var lot in map.Lots)
            {
                var go = PlaceLot(lot, pieces, lotsRoot, out string why);
                if (go) placed++; else missing.Add(lot.Shape + " (" + why + ")");
            }

            var primRoot = new GameObject("Prims").transform; primRoot.SetParent(root.transform);
            int boxes = 0, paint = 0; var recs = new List<BoxRec>();
            foreach (var p in map.Prims)
            {
                if (p.Kind != "box") continue;
                var col = Inks.TryGetValue(p.Ink, out var c) ? c : Hex("808080");
                if (p.Y < 0)
                {   // floor paint (y = -1): a flat quad just over the ground, no collider
                    var q = GameObject.CreatePrimitive(PrimitiveType.Quad); q.name = "paint " + p.Ink; q.transform.SetParent(primRoot);
                    q.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                    q.transform.position = new Vector3(p.X + p.W * 0.5f, 0.02f, p.Z + p.D * 0.5f);
                    q.transform.localScale = new Vector3(p.W, p.D, 1f);
                    Object.DestroyImmediate(q.GetComponent<Collider>());
                    q.GetComponent<Renderer>().sharedMaterial = InkMat(p.Ink, col);
                    paint++; continue;
                }
                recs.Add(new BoxRec { P = p, Go = BuildBox(p, primRoot) });
                boxes++;
            }

            // V5: visual swap of the building boxes for pack parts, the canyon pipes for Mega_pipes, props along the lane (colliders and layout stay as the map says)
            var visRoot = new GameObject("Visuals").transform; visRoot.SetParent(root.transform);
            var propsRoot = new GameObject("Props").transform; propsRoot.SetParent(root.transform);
            var swapNote = BoxSwap(recs, map, visRoot, out int swapped, out int pipes, out int keptTargets);
            int props = PlaceProps(recs, map, propsRoot, out string propNote);

            var spawn = new GameObject("SailOut Spawn");   // Bell-E drops here and heads east along the Convoy road
            spawn.transform.SetPositionAndRotation(new Vector3(map.Insert.X, 1f, map.Insert.Z), Quaternion.Euler(0f, 90f, 0f));
            var lit = Lighting(root.transform, map);
            var statics = new List<Transform> { primRoot, visRoot, propsRoot, lotsRoot, ground.transform };
            if (_polesRoot) statics.Add(_polesRoot);
            int staticCount = 0;
            foreach (var t in statics) foreach (var tr in t.GetComponentsInChildren<Transform>(true)) { GameObjectUtility.SetStaticEditorFlags(tr.gameObject, StaticFlags); staticCount++; }
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();

            var level = new SoLevel { Name = LevelName, Scene = ScenePath, Note = $"The Works from the Industrial Zone pack: {placed} pack pieces, {boxes} textured boxes ({swapped} swapped to pack parts, {pipes} pipe runs to Mega_pipes, {keptTargets} swap targets kept as boxes), {props} props, {paint} floor paints, {staticCount} static objects; {lit}; {propNote}; {swapNote}" };
            Register(level);
            var note = $"{level.Note}; missing {missing.Count}" + (missing.Count > 0 ? ": " + string.Join(", ", missing) : "");
            Debug.Log("[FoundryBuilder] " + note);
            return note;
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
            var json = File.ReadAllText(Path.Combine(Repo, "art/hardlight/kit/iz/iz_pieces.json"));
            var list = JsonUtility.FromJson<Pieces>("{\"items\":" + json + "}").items;
            var d = new Dictionary<string, string>();
            foreach (var p in list) if (!d.ContainsKey(p.piece)) d[p.piece] = p.file;   // first entry wins ("Crane" is listed twice: the building one)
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

        static Dims LoadDims(string piece) =>
            JsonUtility.FromJson<Dims>(File.ReadAllText(Path.Combine(Repo, "art/hardlight/kit/iz/shapes", piece + ".json")));

        static GameObject PlaceLot(MapLot lot, Dictionary<string, string> pieces, Transform parent, out string why)
        {
            why = null;
            string piece = lot.Shape.StartsWith("iz/") ? lot.Shape.Substring(3) : lot.Shape;
            string path = FindFbx(piece, pieces);
            if (path == null) { why = "no FBX"; return null; }
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!fbx) { why = "not imported"; return null; }
            Dims dims;
            try { dims = LoadDims(piece); } catch (Exception e) { why = "no shape json: " + e.Message; return null; }
            float pct = (lot.ScalePct == 0 ? 100 : lot.ScalePct) / 100f;
            bool odd = (lot.Rot & 1) == 1;
            float fw = (odd ? dims.d : dims.w) * pct, fd = (odd ? dims.w : dims.d) * pct;   // the footprint as it lies on the map, after the lot's turn
            var holder = new GameObject("lot " + piece);
            holder.transform.SetParent(parent);
            holder.transform.position = new Vector3(lot.X + fw * 0.5f, lot.Y, lot.Z + fd * 0.5f);
            holder.transform.rotation = Quaternion.Euler(0f, 90f * lot.Rot, 0f);
            holder.transform.localScale = Vector3.one * pct;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(fbx, holder.transform);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.Euler(0f, PieceYaw, 0f);
            inst.transform.localScale = new Vector3(PieceMirrorX ? -1f : 1f, 1f, 1f);
            // the voxel footprint is the mesh's bounding box, so centre the box on the lot's centre whatever the FBX origin (some props sit off-centre)
            var all = inst.GetComponentsInChildren<Renderer>();
            if (all.Length > 0)
            {
                var bb = all[0].bounds; foreach (var r in all) bb.Encapsulate(r.bounds);
                inst.transform.position += new Vector3(holder.transform.position.x - bb.center.x, 0f, holder.transform.position.z - bb.center.z);
            }
            // a solid box around the piece so Bell-E does not walk through it (the real mesh is a 3M triangle sight, not a collider)
            var rs = inst.GetComponentsInChildren<Renderer>();
            if (rs.Length > 0)
            {
                var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                var bc = holder.AddComponent<BoxCollider>();
                bc.center = holder.transform.InverseTransformPoint(b.center); bc.size = b.size / pct;
            }
            return holder;
        }

        // V4: night, haze, sodium light, smoke. Everything it makes is a child of root (or a RenderSettings value the saved scene carries), so a rebuild replaces it.
        static string Lighting(Transform root, MapSpec map)
        {
            var lightsRoot = new GameObject("Night lights").transform; lightsRoot.SetParent(root);
            // (1) night: warm dark ambient, exponential haze, a dark gradient sky
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = AmbientSky; RenderSettings.ambientEquatorColor = AmbientEquator; RenderSettings.ambientGroundColor = AmbientGround;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Exponential; RenderSettings.fogColor = FogColour; RenderSettings.fogDensity = FogDensity;
            RenderSettings.reflectionIntensity = 0.3f;
            var skyShader = Shader.Find("FlatKit/GradientSkybox");
            if (skyShader)
            {
                var sky = new Material(skyShader);
                sky.SetColor("_Color1", SkyHorizon); sky.SetColor("_Color2", SkyZenith); sky.SetFloat("_Exponent", 0.6f);
                AssetDatabase.CreateAsset(sky, MatDir + "/Fv2_Sky.mat");   // recreated each build (CreateAsset replaces)
                RenderSettings.skybox = sky;
            }
            else RenderSettings.skybox = null;

            // (2) a dim cool moon with soft shadows: SoSceneBuilder.Stage made one, so retune it (or make one)
            var moon = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).FirstOrDefault(l => l.type == LightType.Directional);
            if (!moon) { moon = new GameObject("Moon").AddComponent<Light>(); moon.type = LightType.Directional; }
            moon.transform.SetParent(lightsRoot, true);
            moon.color = MoonColour; moon.intensity = MoonIntensity; moon.shadows = LightShadows.Soft; moon.shadowStrength = MoonShadowStrength;
            moon.transform.rotation = Quaternion.Euler(48f, -35f, 0f);

            // (3) sodium lights
            int lights = 0;
            Light Lamp(string name, float x, float y, float z, Color c, float range, float intensity)
            {
                if (lights >= MaxLights) return null;
                var go = new GameObject(name); go.transform.SetParent(lightsRoot); go.transform.position = new Vector3(x, y, z);
                var l = go.AddComponent<Light>();
                l.type = LightType.Point; l.color = c; l.range = range; l.intensity = intensity; l.shadows = LightShadows.None;
                lights++; return l;
            }
            var poleMat = InkMat("Pole", Hex("1e2024"));
            var lampMat = EmissiveMat("Lamp", SodiumColour, 4f);
            // Convoy lamps every PoleSpacing along the route, on a pole beside the lane
            float next = 0f; int poles = 0, packPoles = 0;
            _polesRoot = new GameObject("Lamp poles").transform; _polesRoot.SetParent(root);
            for (int i = 0; i + 1 < Route.Length; i++)
            {
                var a = Route[i]; var b = Route[i + 1]; float len = Vector2.Distance(a, b); var dir = (b - a) / len; var perp = new Vector2(-dir.y, dir.x);
                float along = next;
                for (; along < len; along += PoleSpacing)
                {
                    var pt = a + dir * along + perp * PoleSide;
                    ++poles;
                    if (PackLamp("pole " + poles, new Vector3(pt.x, 0f, pt.y), new Vector2(-perp.x, -perp.y), PoleHeight, _polesRoot)) packPoles++;
                    else
                    {   // no pack lamp: the plain pole and lamp head
                        var pole = GameObject.CreatePrimitive(PrimitiveType.Cube); pole.name = "pole " + poles; pole.transform.SetParent(_polesRoot);
                        pole.transform.position = new Vector3(pt.x, PoleHeight * 0.5f, pt.y); pole.transform.localScale = new Vector3(0.5f, PoleHeight, 0.5f);
                        Object.DestroyImmediate(pole.GetComponent<Collider>()); pole.GetComponent<Renderer>().sharedMaterial = poleMat;
                        var head = GameObject.CreatePrimitive(PrimitiveType.Cube); head.name = "lamp head"; head.transform.SetParent(_polesRoot);
                        head.transform.position = new Vector3(pt.x - perp.x * 0.9f, PoleHeight + 0.1f, pt.y - perp.y * 0.9f); head.transform.localScale = new Vector3(2.4f, 0.5f, 1.2f);
                        head.transform.rotation = Quaternion.LookRotation(new Vector3(perp.x, 0f, perp.y));
                        Object.DestroyImmediate(head.GetComponent<Collider>()); head.GetComponent<Renderer>().sharedMaterial = lampMat;
                    }
                    Lamp("lane light " + poles, pt.x - perp.x * 3f, PoleHeight - 0.5f, pt.y - perp.y * 3f, SodiumColour, PoleRange, PoleIntensity);
                    if (poles % PoleFillEvery == 1) Lamp("lane fill " + poles, pt.x - perp.x * 0.9f, PoleHeight + 1.2f, pt.y - perp.y * 0.9f, SodiumColour, PoleFillRange, PoleFillIntensity);
                }
                next = along - len;   // how far into the next leg its first pole sits
            }
            foreach (var h in HallLights) Lamp("casting hall", h.x, HallHeight, h.y, SodiumColour, HallRange, HallIntensity);
            foreach (var c in ApronCorners.Where((_, i) => i == 0 || i == 3)) Lamp("warden apron", c.x, HallHeight, c.y, SodiumColour, HallRange, HallIntensity);
            Lamp("terminal", Terminal.x, HallHeight, Terminal.y, SodiumColour, HallRange, HallIntensity);
            Lamp("dock", Dock.x, HallHeight, Dock.y, SodiumColour, HallRange, HallIntensity);
            // molten fire groups: flame column, a pool of three flattened emissive discs, a flickering shadowless point light
            var flameMat = ParticleMat("Flame", true); var discMat = EmissiveMat("MoltenPool", MoltenColour, 3.5f);
            int fires = 0;
            void Fire(string name, Vector2 at, float boost)
            {
                var g = new GameObject("molten " + name); g.transform.SetParent(lightsRoot); g.transform.position = new Vector3(at.x, 0f, at.y);
                var l = Lamp("molten light " + name, at.x, MoltenHeight, at.y, MoltenColour, MoltenRange, MoltenIntensity * boost);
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
                m.startSpeed = new ParticleSystem.MinMaxCurve(FlameHeightMin / 1.3f, FlameHeightMax / 1.3f);   // speed x lifetime reaches 4 to 8 m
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
                ps.Play(); fires++;
            }
            foreach (var d in StoveColumns) Fire("stove", d, 1f);
            Fire("furnace", FurnaceBase, 1.3f);
            Fire("cooling tower", CoolingTowerBase, 1f);

            // faint orange point on top of the canyon's raised blocks (the first Route leg), every CanyonSpacing m
            var canyonUsed = new List<Vector2>(); int canyon = 0;
            foreach (var p in map.Prims.Where(p => p.Kind == "box" && p.Y >= 0 && p.H >= 6f && p.X + p.W * 0.5f >= Route[0].x && p.X + p.W * 0.5f <= Route[1].x
                                                   && Mathf.Abs(p.Z + p.D * 0.5f - Route[0].y) < 70f).OrderBy(p => p.X))
            {
                if (canyon >= CanyonMax) break;
                var c = new Vector2(p.X + p.W * 0.5f, p.Z + p.D * 0.5f);
                if (canyonUsed.Any(u => Vector2.Distance(u, c) < CanyonSpacing)) continue;
                if (Lamp("canyon top " + (canyon + 1), c.x, p.Y + p.H + 3f, c.y, CanyonColour, CanyonRange, CanyonIntensity)) { canyonUsed.Add(c); canyon++; }
            }

            // (4) Rust and Ochre boxes give off a faint sodium glow
            int glowing = 0;
            foreach (var r in root.GetComponentsInChildren<Renderer>())
            {
                var m = r.sharedMaterial; if (!m) continue;
                if (m.name != "Fv2_Rust" && m.name != "Fv2_Ochre") continue;
                m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Inks[m.name.Substring(4)] * InkGlow);   // the flat ink colour, so the texture tint does not wash it out
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; EditorUtility.SetDirty(m); glowing++;
            }

            // (5) smoke from the tallest stacks along the map edge
            var smokeMat = ParticleMat("Smoke", false);
            var stacks = map.Prims.Where(p => p.Kind == "box" && p.Y >= 0 && p.H >= PlumeMinHeight).OrderByDescending(p => p.Y + p.H).ToList();
            int plumes = 0; var used = new List<Vector2>();
            foreach (var p in stacks)
            {
                if (plumes >= Plumes) break;
                var c = new Vector2(p.X + p.W * 0.5f, p.Z + p.D * 0.5f);
                if (used.Any(u => Vector2.Distance(u, c) < PlumeSpacing)) continue;
                used.Add(c); plumes++;
                var go = new GameObject("smoke " + plumes); go.transform.SetParent(lightsRoot);
                go.transform.position = new Vector3(c.x, p.Y + p.H, c.y); go.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
                var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = ps.main; main.loop = true; main.prewarm = true; main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.startLifetime = PlumeLifetime; main.startSpeed = new ParticleSystem.MinMaxCurve(PlumeSpeedMin, PlumeSpeedMax);
                main.startSize = new ParticleSystem.MinMaxCurve(PlumeSizeMin, PlumeSizeMax); main.startColor = new Color(0.55f, 0.47f, 0.40f, 0.6f); main.maxParticles = 160;
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
                var em = ps.emission; em.rateOverTime = 10f;
                var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 8f; sh.radius = Mathf.Max(p.W, p.D) * 0.4f;
                var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.4f), new Keyframe(1f, 2.6f)));
                var col = ps.colorOverLifetime; col.enabled = true;
                var grad = new Gradient();
                grad.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.55f, 0.25f), 0f), new GradientColorKey(new Color(0.62f, 0.50f, 0.42f), 0.25f), new GradientColorKey(new Color(0.42f, 0.38f, 0.36f), 1f) },
                             new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.85f, 0.15f), new GradientAlphaKey(0f, 1f) });
                col.color = grad;
                var pr = go.GetComponent<ParticleSystemRenderer>(); pr.sharedMaterial = smokeMat; pr.sortingFudge = 10f; pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; pr.receiveShadows = false;
                ps.Play();
            }

            // (6) pack materials must show their textures: anything not URP Lit (error, Standard, Unlit, Legacy) gets a URP Lit twin carrying its maps
            int fixedMats = 0; var twins = new Dictionary<Material, Material>();
            var urpLit = Shader.Find("Universal Render Pipeline/Lit");
            foreach (var r in root.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials; bool dirty = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (!m || !m.shader || m.shader == urpLit) continue;
                    if (!twins.TryGetValue(m, out var t))
                    {
                        t = new Material(urpLit) { name = "Fv2_pack_" + m.name };
                        Texture tex = m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") : null;
                        if (!tex && m.HasProperty("_MainTex")) tex = m.GetTexture("_MainTex");
                        if (tex) t.SetTexture("_BaseMap", tex);
                        Color bc = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white;
                        t.SetColor("_BaseColor", tex ? Color.white : bc);
                        if (m.HasProperty("_BumpMap") && m.GetTexture("_BumpMap")) { t.SetTexture("_BumpMap", m.GetTexture("_BumpMap")); t.EnableKeyword("_NORMALMAP"); }
                        t.SetFloat("_Smoothness", 0.3f);
                        AssetDatabase.CreateAsset(t, MatDir + "/Fv2_pack_" + (twins.Count) + ".mat");
                        twins[m] = t;
                    }
                    mats[i] = t; dirty = true; fixedMats++;
                }
                if (dirty) r.sharedMaterials = mats;
            }
            return $"night: {lights} lights ({poles} lane poles, {packPoles} of them pack Lights_C_03), {plumes} smoke plumes, {glowing} glowing boxes, {fires} fire groups, {canyon} canyon lights, {fixedMats} non-URP pack materials swapped";
        }

        // ---- V5 box swap (plan 3.9): every box keeps its collider; the building boxes lose their renderer to a pack part, the rest get a tiled pack texture.
        // The pack's listing forbids AI use: nothing here sends a pack model, texture or render anywhere.
        const string TexDir = "Assets/_IndustrialZone/Textures/";
        const float SwapMinArea = 400f, SwapMinH = 12f, SwapMaxH = 50f, SwapScaleMin = 0.8f, SwapScaleMax = 1.25f;   // swap targets: Slate or Stone, more than 400 m2, 12 to 50 m tall
        const float SwapOverhang = 1.1f, SwapCoverage = 0.55f, SwapHeightMin = 0.55f, SwapHeightMax = 1.4f;        // a part may overhang its box 10 %, must cover 55 % of it, and be 0.55 to 1.4 of its height
        const int PartUseMax = 2;
        const float PipeMinLen = 30f, PipeScaleMin = 0.4f, PipeScaleMax = 1.3f;                                    // pipe runs: Rust, 9 to 32 m up, at least 30 m long, tiled along the run
        const float PropSpacing = 25f, PropOffset = 14f, PropRouteClear = 12.5f; const int PropMax = 60;           // props: every 25 m along the Convoy route, 14 m off its centre line (the lane band is 20 m)
        const StaticEditorFlags StaticFlags = StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic;
        // whole sub-buildings of HERO_Buildings_Parts_2K (the Ground slabs and the *_assembly pieces are never used)
        static readonly string[] SwapParts =
        {
            "Warehouse_03", "Warehouse_04", "Warehouse_05", "Warehouse_06", "Generator_A_01", "Generator_A_02", "Generator_A_03", "Generator_A_04",
            "Generator_B_01", "Generator_B_03", "Generator_B_04", "Generator_B_05", "Steel_refinery_03", "Steel_refinery_04", "Steel_refinery_06", "Steel_refinery_07",
            "Steel_refinery_08", "Steel_refinery_09", "Clarifier_01", "Clarifier_02", "Clarifier_03", "Mega_factory_01", "Mega_factory_02", "Mega_factory_03",
            "Mega_factory_04", "Mega_factory_05", "Mega_factory_06", "Mega_factory_07", "Grain_terminal_01", "Grain_terminal_02", "Evaporator_01", "Evaporator_02",
            "Pipe_warehouse", "Greeble_large", "Cooling_tower_01", "Cooling_tower_02",
        };
        static readonly string[] PipeParts = { "Mega_pipes_07", "Mega_pipes_09" };
        // props: (piece, most instances); the heavy ones (130k triangles each) are capped. Main props alternate sides along the lane, the small ones fill the other side.
        static readonly (string piece, int max)[] MainProps = { ("Barrier_03", 5), ("Crates_01", 5), ("Barrels_B_01", 6), ("Pipe_support_02", 6), ("Barrier_05", 5), ("Barrels_B_02", 6), ("Barrier_01", 3), ("Pipe_support_01", 6), ("Barrels_A_02", 3), ("Barrier_04", 5), ("Pipe_support_03", 6), ("Barrier_02", 3) };
        static readonly (string piece, int max)[] SmallProps = { ("Barrier_04", 8), ("Pipe_support_01", 8), ("Barrels_B_02", 8), ("Barrier_05", 8), ("Pipe_support_03", 8), ("Barrier_03", 8) };
        static Dictionary<string, string> _pieces;
        static Transform _polesRoot;

        class BoxRec { public MapPrim P; public GameObject Go; public bool Swapped; }
        class Part { public string Name; public GameObject Fbx; public Vector3 Size, Centre; public float MinY; public int Used; }
        struct InkTex { public string Tex; public float Tile; public Color Tint; }
        static InkTex T(string tex, float tile, string tint) => new InkTex { Tex = tex, Tile = tile, Tint = Hex(tint) };
        // two colour textures for the walls and stacks (Concrete_panel_color for Slate, Rust_panel_color for Rust), the rest per ink; world-space tiling, Tile = metres per repeat
        static readonly Dictionary<string, InkTex> InkTextures = new Dictionary<string, InkTex>
        {
            ["Slate"] = T("Concrete_panel_color", 10f, "d0d4da"), ["Stone"] = T("Concrete_basic_color", 10f, "ffffff"), ["Rust"] = T("Rust_panel_color", 6f, "ffffff"),
            ["Ochre"] = T("Yellow_panel_color", 6f, "e8d8b8"), ["Deck"] = T("Metal_panel_main_color", 6f, "c0c0c0"), ["Podium"] = T("dark_grey_color", 6f, "ffffff"),
            ["Rail"] = T("Metal_panel_main_color", 6f, "c0c0c0"), ["Lane"] = T("Concrete_floor_color", 10f, "b0b0b0"), ["Pave"] = T("Concrete_floor_color", 10f, "b0b0b0"),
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

        static Material GroundMat(MapSpec map)
        {
            var m = InkMat("Ground", Hex("2b2e33"));
            var tex = PackTex("Concrete_ground_color");
            m.SetTexture("_BaseMap", tex);
            if (tex) { m.SetColor("_BaseColor", Hex("a8aab0")); m.SetTextureScale("_BaseMap", new Vector2(map.L / 12f, map.D / 12f)); }
            EditorUtility.SetDirty(m); return m;
        }

        // a box with its collider and a mesh of its true size whose UVs run in world metres (Tile m per repeat), so the texture tiles evenly on every face
        static GameObject BuildBox(MapPrim p, Transform parent)
        {
            var b = new GameObject("box " + p.Ink); b.transform.SetParent(parent);
            var centre = new Vector3(p.X + p.W * 0.5f, p.Y + p.H * 0.5f, p.Z + p.D * 0.5f); var size = new Vector3(p.W, p.H, p.D);
            b.transform.position = centre;
            b.AddComponent<MeshFilter>().sharedMesh = BoxMesh(centre, size, InkTextures.TryGetValue(p.Ink, out var it) ? it.Tile : 10f);
            b.AddComponent<MeshRenderer>().sharedMaterial = BoxMat(p.Ink);
            b.AddComponent<BoxCollider>().size = size;
            return b;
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

        static List<Rect> LotRects(MapSpec map)
        {
            var rects = new List<Rect>();
            foreach (var lot in map.Lots)
            {
                try
                {
                    var dims = LoadDims(lot.Shape.StartsWith("iz/") ? lot.Shape.Substring(3) : lot.Shape);
                    float pct = (lot.ScalePct == 0 ? 100 : lot.ScalePct) / 100f; bool odd = (lot.Rot & 1) == 1;
                    rects.Add(new Rect(lot.X, lot.Z, (odd ? dims.d : dims.w) * pct, (odd ? dims.w : dims.d) * pct));
                }
                catch (Exception) { }
            }
            return rects;
        }

        // (1) building boxes -> pack parts, (2) pipe runs -> Mega_pipes. Part choice rule: for every target box (largest first), every part not yet used twice, in both
        // quarter-turn orientations (longer side along the box's longer side) and uniform scales 0.8 to 1.25: the footprint may overhang 10 %, must cover 55 % of the box
        // and the part's height must be 0.55 to 1.4 of the box's; best score = coverage minus a height-mismatch penalty plus a small bonus for big parts. No fit keeps the box.
        static string BoxSwap(List<BoxRec> recs, MapSpec map, Transform visRoot, out int swapped, out int pipes, out int keptTargets)
        {
            swapped = 0; pipes = 0; keptTargets = 0;
            var lots = LotRects(map); var keptList = new List<string>(); var used = new List<string>(); int missing = 0, idx = 0;
            foreach (var r in recs.Where(r => (r.P.Ink == "Slate" || r.P.Ink == "Stone") && r.P.Y >= 0 && r.P.W * r.P.D > SwapMinArea && r.P.H >= SwapMinH && r.P.H <= SwapMaxH).OrderByDescending(r => r.P.W * r.P.D))
            {
                var p = r.P;
                bool perimeter = p.Y == 0 && (p.W >= map.L * 0.9f || p.D >= map.D * 0.9f);
                bool stack = p.H >= 20 && Mathf.Max(p.W, p.D) <= 12;
                var centre = new Vector2(p.X + p.W * 0.5f, p.Z + p.D * 0.5f);
                if (perimeter || stack || lots.Any(l => l.Contains(centre))) continue;
                float W = p.W, D = p.D; float bestScore = float.MinValue; Part bestPart = null; int bestO = 0; float bestS = 1f;
                foreach (var name in SwapParts)
                {
                    var part = GetPart(name); if (part == null) { missing++; continue; }
                    if (part.Used >= PartUseMax) continue;
                    for (int o = 0; o < 2; o++)
                    {
                        float pa = o == 0 ? part.Size.x : part.Size.z, pb = o == 0 ? part.Size.z : part.Size.x;   // footprint along map x and map z
                        if ((pa > pb) != (W > D) && Mathf.Abs(pa - pb) > 0.15f * Mathf.Max(pa, pb) && Mathf.Abs(W - D) > 0.15f * Mathf.Max(W, D)) continue;   // longer side along longer side
                        for (int k = 0; k <= 9; k++)
                        {
                            float s = SwapScaleMin + 0.05f * k;
                            if (s > SwapScaleMax + 1e-4f || pa * s > W * SwapOverhang || pb * s > D * SwapOverhang) continue;
                            float cov = pa * pb * s * s / (W * D); if (cov < SwapCoverage) continue;
                            float hr = part.Size.y * s / p.H; if (hr < SwapHeightMin || hr > SwapHeightMax) continue;
                            float score = cov - 0.6f * Mathf.Abs(Mathf.Log(hr)) + 0.02f * Mathf.Log(pa * pb * s * s);
                            if (score > bestScore) { bestScore = score; bestPart = part; bestO = o; bestS = s; }
                        }
                    }
                }
                if (bestPart == null) { keptTargets++; keptList.Add($"{p.Ink} {p.X},{p.Z} {p.W}x{p.D}x{p.H}"); continue; }
                bestPart.Used++; idx++;
                float yaw = (bestO == 0 ? 0f : 90f) + (idx % 2) * 180f;
                PlacePart(bestPart, new Vector3(centre.x, p.Y, centre.y), yaw, bestS, visRoot, "vis " + bestPart.Name + " (box " + p.X + "," + p.Z + ")");
                r.Go.GetComponent<MeshRenderer>().enabled = false; r.Swapped = true; swapped++;
                used.Add(bestPart.Name + "@" + bestS.ToString("0.00"));
            }
            // pipe runs: tile the 78 m Mega_pipes along the box (uniform scale = run length / (tiles x part length), 0.4 to 1.3), centred on the box's height
            int pipeKept = 0; int pi = 0;
            foreach (var r in recs.Where(r => r.P.Ink == "Rust" && r.P.Y >= 9 && r.P.Y <= 32 && Mathf.Max(r.P.W, r.P.D) >= PipeMinLen && Mathf.Min(r.P.W, r.P.D) <= 8 && r.P.H <= 6))
            {
                var p = r.P; var part = GetPart(PipeParts[pi % PipeParts.Length]); pi++;
                if (part == null) { pipeKept++; continue; }
                bool boxLongX = p.W >= p.D, partLongX = part.Size.x >= part.Size.z; float L = Mathf.Max(p.W, p.D), len = Mathf.Max(part.Size.x, part.Size.z);
                int n = Mathf.Max(1, Mathf.RoundToInt(L / len)); float s = L / (n * len);
                if (s < PipeScaleMin || s > PipeScaleMax) { pipeKept++; continue; }
                float yaw = partLongX == boxLongX ? 0f : 90f; float y0 = p.Y + p.H * 0.5f - part.Size.y * s * 0.5f;
                for (int i = 0; i < n; i++)
                {
                    float along = (boxLongX ? p.X : p.Z) + (i + 0.5f) * L / n;
                    var at = boxLongX ? new Vector3(along, y0, p.Z + p.D * 0.5f) : new Vector3(p.X + p.W * 0.5f, y0, along);
                    PlacePart(part, at, yaw, s, visRoot, "vis " + part.Name + " pipe " + p.X + "," + p.Y + "," + p.Z + " #" + (i + 1));
                }
                r.Go.GetComponent<MeshRenderer>().enabled = false; r.Swapped = true; pipes++;
            }
            int shortPipes = recs.Count(r => r.P.Ink == "Rust" && r.P.Y >= 9 && r.P.Y <= 32 && Mathf.Max(r.P.W, r.P.D) < PipeMinLen && Mathf.Min(r.P.W, r.P.D) <= 8 && r.P.H <= 6);
            return $"parts {string.Join(" ", used)}; {missing} part lookups missing; kept targets: {(keptList.Count == 0 ? "none" : string.Join("; ", keptList))}; {pipeKept} pipe runs kept, {shortPipes} short pipes (under {PipeMinLen} m) textured only";
        }

        static float DistToRoute(Vector2 pt)
        {
            float best = float.MaxValue;
            for (int i = 0; i + 1 < Route.Length; i++)
            {
                var a = Route[i]; var ab = Route[i + 1] - a; float t = Mathf.Clamp01(Vector2.Dot(pt - a, ab) / ab.sqrMagnitude);
                best = Mathf.Min(best, Vector2.Distance(pt, a + ab * t));
            }
            return best;
        }

        // (4) props as cover along the Convoy route: a main prop every PropSpacing m on alternating sides, a small one opposite, all PropOffset m off the centre line; no colliders (layout stays)
        static int PlaceProps(List<BoxRec> recs, MapSpec map, Transform propsRoot, out string note)
        {
            var lots = LotRects(map); var counts = new Dictionary<string, int>(); int placed = 0, rejected = 0, mi = 0, si = 0, stop = 0;
            var blockers = recs.Where(r => r.P.Y < 6 && r.P.H >= 1.5f && r.P.Ink != "Lane" && r.P.Ink != "Pave" && r.P.Ink != "Rail")
                .Select(r => new Rect(r.P.X - 2f, r.P.Z - 2f, r.P.W + 4f, r.P.D + 4f)).ToList();
            bool Free(Vector2 pt) => pt.x > 8f && pt.y > 8f && pt.x < map.L - 8f && pt.y < map.D - 8f && DistToRoute(pt) >= PropRouteClear
                                     && !blockers.Any(b => b.Contains(pt)) && !lots.Any(l => new Rect(l.x - 2f, l.y - 2f, l.width + 4f, l.height + 4f).Contains(pt));
            bool Put((string piece, int max)[] set, ref int cursor, Vector2 pt, float yaw)
            {
                for (int tries = 0; tries < set.Length; tries++)
                {
                    var (piece, max) = set[(cursor + tries) % set.Length];
                    counts.TryGetValue(piece, out int have); if (have >= max) continue;
                    var part = GetPart(piece); if (part == null) continue;
                    cursor = (cursor + tries + 1) % set.Length; counts[piece] = have + 1;
                    PlacePart(part, new Vector3(pt.x, 0f, pt.y), yaw, 1f, propsRoot, "prop " + piece + " " + (placed + 1));
                    return true;
                }
                return false;
            }
            float carried = 0f; int side = 1;
            for (int i = 0; i + 1 < Route.Length && placed < PropMax; i++)
            {
                var a = Route[i]; var b = Route[i + 1]; float len = Vector2.Distance(a, b); var dir = (b - a) / len; var perp = new Vector2(-dir.y, dir.x);
                float yaw = Mathf.Atan2(-dir.y, dir.x) * Mathf.Rad2Deg;   // the prop's long x axis along the lane
                float along = carried;
                for (; along < len && placed < PropMax; along += PropSpacing)
                {
                    stop++; side = -side;
                    var main = a + dir * along + perp * (PropOffset * side);
                    if (Free(main) && Put(MainProps, ref mi, main, yaw)) placed++; else rejected++;
                    var small = a + dir * (along + PropSpacing * 0.5f) - perp * (PropOffset * side); if (along + PropSpacing * 0.5f > len) continue;
                    if (placed < PropMax && Free(small) && Put(SmallProps, ref si, small, yaw)) placed++; else rejected++;
                }
                carried = along - len;
            }
            note = $"{placed} props ({string.Join(", ", counts.Select(kv => kv.Key + " x" + kv.Value))}), {rejected} spots rejected (blocked, or no part)";
            return placed;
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

        // URP/Particles/Unlit, transparent surface; additive for flames, alpha blend for smoke. Recreated each build so stale settings cannot hide the plumes.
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
            AssetDatabase.CreateAsset(m, path);   // replaces any old file
            return m;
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
