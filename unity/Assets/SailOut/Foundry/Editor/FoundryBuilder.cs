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
            ground.GetComponent<Renderer>().sharedMaterial = InkMat("Ground", Hex("2b2e33"));

            var lotsRoot = new GameObject("Lots").transform; lotsRoot.SetParent(root.transform);
            int placed = 0; var missing = new List<string>();
            foreach (var lot in map.Lots)
            {
                var go = PlaceLot(lot, pieces, lotsRoot, out string why);
                if (go) placed++; else missing.Add(lot.Shape + " (" + why + ")");
            }

            var primRoot = new GameObject("Prims").transform; primRoot.SetParent(root.transform);
            int boxes = 0, paint = 0;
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
                var b = GameObject.CreatePrimitive(PrimitiveType.Cube); b.name = "box " + p.Ink; b.transform.SetParent(primRoot);
                b.transform.position = new Vector3(p.X + p.W * 0.5f, p.Y + p.H * 0.5f, p.Z + p.D * 0.5f);
                b.transform.localScale = new Vector3(p.W, p.H, p.D);
                b.GetComponent<Renderer>().sharedMaterial = InkMat(p.Ink, col);
                boxes++;
            }

            var spawn = new GameObject("SailOut Spawn");   // Bell-E drops here and heads east along the Convoy road
            spawn.transform.SetPositionAndRotation(new Vector3(map.Insert.X, 1f, map.Insert.Z), Quaternion.Euler(0f, 90f, 0f));
            var lit = Lighting(root.transform, map);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();

            var level = new SoLevel { Name = LevelName, Scene = ScenePath, Note = $"The Works from the Industrial Zone pack: {placed} pack pieces, {boxes} grey boxes, {paint} floor paints; {lit}" };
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
            float next = 0f; int poles = 0;
            for (int i = 0; i + 1 < Route.Length; i++)
            {
                var a = Route[i]; var b = Route[i + 1]; float len = Vector2.Distance(a, b); var dir = (b - a) / len; var perp = new Vector2(-dir.y, dir.x);
                float along = next;
                for (; along < len; along += PoleSpacing)
                {
                    var pt = a + dir * along + perp * PoleSide;
                    var pole = GameObject.CreatePrimitive(PrimitiveType.Cube); pole.name = "pole " + (++poles); pole.transform.SetParent(lightsRoot);
                    pole.transform.position = new Vector3(pt.x, PoleHeight * 0.5f, pt.y); pole.transform.localScale = new Vector3(0.5f, PoleHeight, 0.5f);
                    Object.DestroyImmediate(pole.GetComponent<Collider>()); pole.GetComponent<Renderer>().sharedMaterial = poleMat;
                    var head = GameObject.CreatePrimitive(PrimitiveType.Cube); head.name = "lamp head"; head.transform.SetParent(lightsRoot); 
                    head.transform.position = new Vector3(pt.x - perp.x * 0.9f, PoleHeight + 0.1f, pt.y - perp.y * 0.9f); head.transform.localScale = new Vector3(2.4f, 0.5f, 1.2f);
                    head.transform.rotation = Quaternion.LookRotation(new Vector3(perp.x, 0f, perp.y));
                    Object.DestroyImmediate(head.GetComponent<Collider>()); head.GetComponent<Renderer>().sharedMaterial = lampMat;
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
                m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", m.GetColor("_BaseColor") * InkGlow);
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
            return $"night: {lights} lights ({poles} lane poles), {plumes} smoke plumes, {glowing} glowing boxes, {fires} fire groups, {canyon} canyon lights, {fixedMats} non-URP pack materials swapped";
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
