using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Voxel2.EditorTools
{
    public static class Voxel2SceneBuilder
    {
        public const string Root = "Assets/Voxel2";
        public const string PacksRoot = Root + "/Packs";
        public const string ScenePath = Root + "/Scenes/Voxel2.unity";
        public const string CataloguePath = Root + "/Catalogue.asset";
        public const string MaterialPath = Root + "/Materials/Voxel2Lit.mat";
        public const string MechFbx = PacksRoot + "/Mecha01_Deluxe/DeluxePackage/Mecha01_Deluxe.fbx";
        public static readonly string[] PeoplePacks = { "Dictators", "Gestapo", "Neo Slavery", "Phone Addict", "Poor Worker", "Ugly Hoes", "VR Addict" };

        [MenuItem("Metr0niks/Voxel2/Build Scene")]
        public static void BuildMenu() { Debug.Log("[Voxel2] scene written: " + Build()); }

        [MenuItem("Metr0niks/Voxel2/Reimport Packs")]
        public static void ReimportPacks()
        {
            AssetDatabase.ImportAsset(PacksRoot, ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
        }

        // Idempotent: rewrites the catalogue, the base material and the scene.
        public static string Build()
        {
            Directory.CreateDirectory(Root + "/Scenes"); Directory.CreateDirectory(Root + "/Materials");
            var mat = BaseMaterial();
            var cat = BuildCatalogue();

            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    throw new System.InvalidOperationException("Voxel2 Build Scene: save or close the open scene first (it has unsaved changes).");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            {
                var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
                var cam = camGo.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.1f, 0.11f, 0.14f);
                cam.nearClipPlane = 0.1f; cam.farClipPlane = 400f;
                camGo.AddComponent<AudioListener>();
                camGo.AddComponent<ViewerCamera>();
                camGo.AddComponent<ChaseCamera>().enabled = false;
                camGo.transform.position = new Vector3(0f, 8f, -18f);

                var lightGo = new GameObject("Directional Light");
                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Directional; light.intensity = 1.1f; light.shadows = LightShadows.Soft;
                lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(0.5f, 0.5f, 0.54f);

                var appGo = new GameObject("Voxel2App");
                appGo.AddComponent<Voxel2App>().Configure(cat, mat, cam);

                EditorSceneManager.SaveScene(scene, ScenePath);
            }
            return ScenePath;
        }

        static Material BaseMaterial()
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, MaterialPath);
            }
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", 0.15f);   // flat smoothness: the pack's roughness map is not used (see SOURCES.md)
            EditorUtility.SetDirty(m);
            AssetDatabase.SaveAssets();
            return m;
        }

        static Mesh MeshAt(string objPath)
        {
            return AssetDatabase.LoadAllAssetsAtPath(objPath).OfType<Mesh>().FirstOrDefault();
        }

        static PackPart PartFor(string objPath, string displayName)
        {
            return new PackPart
            {
                name = displayName,
                mesh = MeshAt(objPath),
                texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Path.ChangeExtension(objPath, ".png")),
            };
        }

        static IEnumerable<string> ObjsIn(string dir, SearchOption o)
        {
            var list = Directory.GetFiles(dir, "*.obj", o).Select(p => p.Replace('\\', '/')).ToList();
            list.Sort(NaturalCompare);
            return list;
        }

        static int NaturalCompare(string a, string b)
        {
            var ka = Regex.Replace(a, @"\d+", m => m.Value.PadLeft(6, '0'));
            var kb = Regex.Replace(b, @"\d+", m => m.Value.PadLeft(6, '0'));
            return string.CompareOrdinal(ka, kb);
        }

        public const string UnityPackages = PacksRoot + "/UnityPackages";

        static GameObject[] Prefabs(string folder)
        {
            if (!AssetDatabase.IsValidFolder(folder)) return new GameObject[0];
            var paths = AssetDatabase.FindAssets("t:Prefab", new[] { folder }).Select(AssetDatabase.GUIDToAssetPath).ToList();
            paths.Sort(NaturalCompare);
            return paths.Select(AssetDatabase.LoadAssetAtPath<GameObject>).Where(g => g != null).ToArray();
        }

        // Robots and city come from the two monogon .unitypackage imports, referenced as shipped.
        static void BuildUnityPackageRefs(PackCatalogue cat)
        {
            var robotsRoot = UnityPackages + "/VoxelRobots/Game Ready Robots";
            var robots = new List<RobotEntry>();
            if (AssetDatabase.IsValidFolder(robotsRoot))
                foreach (var dir in AssetDatabase.GetSubFolders(robotsRoot))
                {
                    var name = Path.GetFileName(dir);
                    var prefab = Prefabs(dir).FirstOrDefault(g => !g.name.StartsWith("Player_") && !g.name.StartsWith("Demo_"));
                    var ctrl = AssetDatabase.FindAssets("t:AnimatorController", new[] { dir }).Select(AssetDatabase.GUIDToAssetPath)
                        .Where(p => p.EndsWith("_Animator.controller")).Select(AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>).FirstOrDefault();
                    var clips = AssetDatabase.FindAssets("t:Model", new[] { dir }).Select(AssetDatabase.GUIDToAssetPath)
                        .SelectMany(p => AssetDatabase.LoadAllAssetsAtPath(p).OfType<AnimationClip>())
                        .Where(c => !c.name.StartsWith("__preview__")).OrderBy(c => c.name).ToArray();
                    robots.Add(new RobotEntry { name = name, prefab = prefab, controller = ctrl, clips = clips });
                }
            cat.robots = robots.ToArray();
            var modules = new List<ModuleEntry>();
            foreach (var g in Prefabs(UnityPackages + "/VoxelRobots/ExtraContent/Modules Prefab"))
            {
                if (!PartSockets.TryParseCategory(g.name, out var pc)) continue;
                int v = 0;
                foreach (var mf in g.GetComponentsInChildren<MeshFilter>()) if (mf.sharedMesh != null) v += mf.sharedMesh.vertexCount;
                modules.Add(new ModuleEntry { name = g.name, category = pc, prefab = g, vertices = v });
            }
            cat.modules = modules.ToArray();
            var city = UnityPackages + "/VoxelCyberpunkCity";
            var roads = Prefabs(city + "/RoadModules");
            cat.roads = roads.Where(g => g.name.StartsWith("Road_Chunk")).ToArray();
            cat.sidewalks = roads.Where(g => g.name.StartsWith("Sidewalk_Tile")).ToArray();
            var b = Prefabs(city + "/Buildings");
            cat.buildings = b.Where(g => g.name.StartsWith("Building_")).ToArray();
            cat.blocks = b.Where(g => g.name.StartsWith("BuildingBlock")).ToArray();
            cat.fullBuildings = Prefabs(city + "/FullBuildings");
            cat.billboards = Prefabs(city + "/Billboards").Where(g => g.name.StartsWith("Advertising") || g.name.StartsWith("Poster") || g.name.StartsWith("MenuStand")).ToArray();
            var props = Prefabs(city + "/Props").Where(g => g.name.StartsWith("TrashBin") || g.name.StartsWith("StreetSign") || g.name.StartsWith("Barrier") || g.name.StartsWith("Pillar") || g.name.StartsWith("Market_Stands") || g.name.StartsWith("AC")).ToArray();
            cat.props = props;
        }

        public static PackCatalogue BuildCatalogue()
        {
            var cat = AssetDatabase.LoadAssetAtPath<PackCatalogue>(CataloguePath);
            if (cat == null) { cat = ScriptableObject.CreateInstance<PackCatalogue>(); AssetDatabase.CreateAsset(cat, CataloguePath); }

            cat.people = PeoplePacks.Select(n => new PackGroup
            {
                name = n,
                parts = ObjsIn(PacksRoot + "/" + n + "/Package", SearchOption.TopDirectoryOnly)
                    .Select(p => PartFor(p, Path.GetFileNameWithoutExtension(p))).ToArray()
            }).ToArray();

            var extraDir = PacksRoot + "/Extra Content/Package";
            cat.extras = new PackGroup
            {
                name = "Extra Content",
                parts = ObjsIn(extraDir, SearchOption.AllDirectories)
                    .Select(p => PartFor(p, p.Substring(extraDir.Length + 1).Replace(".obj", ""))).ToArray()
            };

            var objDir = PacksRoot + "/Mecha01_Deluxe/DeluxePackage/OBJ";
            var mech = new List<PackPart>();
            foreach (var p in ObjsIn(objDir, SearchOption.TopDirectoryOnly))
            {
                var m = Regex.Match(Path.GetFileNameWithoutExtension(p), @"^-\d+-Mecha01_(.+)$");
                mech.Add(PartFor(p, m.Success ? m.Groups[1].Value : Path.GetFileNameWithoutExtension(p)));
            }
            mech.Sort((a, b) => System.Array.IndexOf(PackCatalogue.MechPartNames, a.name).CompareTo(System.Array.IndexOf(PackCatalogue.MechPartNames, b.name)));
            cat.mechParts = new PackGroup { name = "Mecha01_Deluxe OBJ", parts = mech.ToArray() };

            cat.mechFbx = AssetDatabase.LoadAssetAtPath<GameObject>(MechFbx);
            var tex = PacksRoot + "/Mecha01_Deluxe/DeluxePackage/Textures/";
            cat.mechColor = AssetDatabase.LoadAssetAtPath<Texture2D>(tex + "Mecha01_Color.png");
            cat.mechEmissive = AssetDatabase.LoadAssetAtPath<Texture2D>(tex + "Mecha01_Emissive.png");
            cat.mechFbxClips = AssetDatabase.LoadAllAssetsAtPath(MechFbx).OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__preview__")).Select(c => c.name).ToArray();

            BuildUnityPackageRefs(cat);
            EditorUtility.SetDirty(cat);
            AssetDatabase.SaveAssets();
            return cat;
        }
    }
}
