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
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();

            var level = new SoLevel { Name = LevelName, Scene = ScenePath, Note = $"The Works from the Industrial Zone pack: {placed} pack pieces, {boxes} grey boxes, {paint} floor paints" };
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
