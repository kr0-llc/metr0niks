using System.Linq;
using FrameMech;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ProtofactorMech.EditorTools
{
    // Builds the quadruped showcase: a test range, the pack's armed mech at 8 m, one Animator state per clip.
    public static class PfSceneBuilder
    {
        public const string Root = "Assets/ProtofactorMech";
        public const string Pack = "Assets/Protofactor/Sci Fi/Sci Fi Characters Mega Pack Vol 2/SciFi Robots Pack Vol 2/Quadraped Mech";
        public const string ScenePath = Root + "/Scenes/ProtofactorPrototype.unity";
        public const string ControllerPath = Root + "/PfMech.controller";
        const float MechHeight = 8f, ShippedHeight = 5.98f;
        static readonly string[] Skins = { "Army", "DesertDamo", "ForestCamo", "WinterCamo" };

        [MenuItem("Metr0niks/ProtofactorMech/Build Scene")]
        public static void BuildMenu() { Debug.Log("[ProtofactorMech] scene written: " + Build()); }

        public static string Build()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    throw new System.InvalidOperationException("ProtofactorMech Build Scene: save or close the open scene first.");

            var controller = BuildController();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var floor = Lit("PfFloor", GridTexture());
            var block = Lit("PfBlock", null);
            var glow = Unlit("PfGlow", new Color(1f, 0.31f, 0.6f));

            var range = new GameObject("Range");
            Box(range, floor, new Vector3(0f, -1f, 0f), new Vector3(800f, 1f, 800f), 0f);
            for (int i = 0; i < 14; i++)
            {
                float a = i * 2.4f, r = 45f + i * 9f;
                Box(range, block, new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r), new Vector3(10f + i % 3 * 8f, 8f + i % 4 * 9f, 10f + i % 2 * 12f), i * 17f);
            }
            var ramp = Box(range, block, new Vector3(-30f, 3f, 30f), new Vector3(16f, 1f, 40f), 0f);
            ramp.transform.rotation = Quaternion.Euler(-14f, 0f, 0f);

            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional; sun.shadows = LightShadows.Soft;

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.3f; cam.farClipPlane = 900f;
            camGo.AddComponent<AudioListener>();
            var view = camGo.AddComponent<FmCamera>();

            var pilotGo = new GameObject("Pilot") { layer = 2 };   // Ignore Raycast: the camera and the shots pass through
            pilotGo.transform.position = Vector3.up * 0.2f;
            var cc = pilotGo.AddComponent<CharacterController>();
            cc.height = 7.5f; cc.radius = 3.4f; cc.center = Vector3.up * (cc.height / 2f + cc.skinWidth);
            cc.stepOffset = 1f; cc.slopeLimit = 50f;
            var body = Mech("QuadrapedMechAllWeapons_Army", pilotGo.transform, controller);
            foreach (var t in body.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 2;
            var pilot = pilotGo.AddComponent<PfPilot>();
            pilot.Anim = body.GetComponent<Animator>(); pilot.View = view; pilot.Scale = MechHeight / ShippedHeight;
            view.Target = pilotGo.transform;

            var tracerGo = new GameObject("Tracer");
            var tracer = tracerGo.AddComponent<LineRenderer>();
            tracer.positionCount = 2; tracer.startWidth = tracer.endWidth = 0.12f;
            tracer.sharedMaterial = glow;
            tracer.enabled = false;
            var guns = pilotGo.AddComponent<PfGuns>();
            guns.Pilot = pilot; guns.Cam = view; guns.Tracer = tracer; guns.Glow = glow; guns.Body = body.transform;
            pilot.Guns = guns;

            var targets = new GameObject("Targets");
            for (int i = 0; i < 6; i++)
            {
                float a = 0.5f + i * 1.05f, r = 30f + i * 6f;
                var d = new GameObject("Target " + (i + 1));
                d.transform.SetParent(targets.transform);
                d.transform.SetPositionAndRotation(new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r), Quaternion.Euler(0f, 180f + i * 40f, 0f));
                var cap = d.AddComponent<CapsuleCollider>();
                cap.height = 8f; cap.radius = 4f; cap.center = Vector3.up * 4f;
                d.AddComponent<FmTarget>().Glow = glow;
                Mech("QuadrapedMech_" + Skins[i % Skins.Length], d.transform, controller);
            }
            for (int i = 0; i < 8; i++)
            {
                float a = i * 0.8f + 0.2f, r = 22f + i * 8f;
                var c = Box(targets, block, new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r), new Vector3(4f, 4f, 4f), i * 30f);
                c.name = "Crate " + (i + 1);
                var t = c.AddComponent<FmTarget>();
                t.Health = 10; t.Glow = glow;
            }

            var looksGo = new GameObject("Looks");
            var looks = looksGo.AddComponent<PfLooks>();
            looks.Looks = PfLookTable.Looks();
            looks.Skins = PfLookTable.Skins(n => AssetDatabase.LoadAssetAtPath<Material>($"{Pack}/Materials/{n}.mat"));
            looks.Sun = sun; looks.Cam = cam; looks.Floor = floor; looks.Block = block;
            looks.Pilot = pilotGo.transform;
            looks.Dressed = new[] { targets.transform };
            looks.Scenery = new[] { range.transform };
            var ink = new GameObject("Ink").AddComponent<FmInk>();
            ink.Cam = cam;
            looks.Ink = ink;
            looks.InkLit = Shader.Find("Hardlight/InkLit");
            var hud = looksGo.AddComponent<PfHud>();
            hud.Pilot = pilot; hud.Looks = looks; hud.Guns = guns;

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            return ScenePath;
        }

        // Unpacked, so its colliders can go: the mover and the target capsule stand in for them, and the camera's cast must not catch them.
        static GameObject Mech(string prefab, Transform parent, RuntimeAnimatorController controller)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"{Pack}/Prefabs/{prefab}.prefab");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            go.transform.localScale = Vector3.one * (MechHeight / ShippedHeight);
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            var root = go.GetComponent<Animator>();
            foreach (var a in go.GetComponentsInChildren<Animator>(true)) if (a != root) Object.DestroyImmediate(a);
            root.runtimeAnimatorController = controller;
            root.applyRootMotion = false;
            root.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            return go;
        }

        static GameObject Box(GameObject parent, Material m, Vector3 foot, Vector3 size, float yaw)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.transform.SetParent(parent.transform);
            go.transform.SetPositionAndRotation(foot + Vector3.up * (size.y / 2f), Quaternion.Euler(0f, yaw, 0f));
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = m;
            return go;
        }

        static Material Lit(string name, Texture2D tex)
        {
            string path = $"{Root}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.SetFloat("_Smoothness", 0.15f);
            if (tex != null) { m.SetTexture("_BaseMap", tex); m.SetTextureScale("_BaseMap", Vector2.one * 20f); }
            return m;
        }

        static Material Unlit(string name, Color c)
        {
            string path = $"{Root}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            m.SetColor("_BaseColor", c);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        // A floor grid, 10 m cells in 40 m tiles, so speed reads at a glance.
        static Texture2D GridTexture()
        {
            string path = Root + "/PfGrid.png";
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (t != null) return t;
            const int n = 128;
            var tex = new Texture2D(n, n, TextureFormat.RGB24, false);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float v = x < 2 || y < 2 ? 0.55f : (x % 32 == 0 || y % 32 == 0) ? 0.85f : 1f;
                    tex.SetPixel(x, y, new Color(v, v, v));
                }
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // One state per clip, named as shipped. The clips ship unlooped, so the loops loop on themselves here.
        static AnimatorController BuildController()
        {
            AssetDatabase.DeleteAsset(ControllerPath);
            var ac = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            var sm = ac.layers[0].stateMachine;
            var shipped = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(Pack + "/QuadrapedMech_Controller.controller");
            foreach (var c in shipped.animationClips.Distinct().OrderBy(c => c.name))
            {
                var s = sm.AddState(c.name);
                s.motion = c;
                if (c.name == "IdleActivated") sm.defaultState = s;
                bool loops = c.name.StartsWith("Walk") || c.name == "IdleActivated" || c.name == "IdleInactive" || c.name == "InAirFalling";
                if (!loops) continue;
                var loop = s.AddTransition(s);
                loop.hasExitTime = true; loop.exitTime = 1f; loop.duration = 0f; loop.hasFixedDuration = true;
            }
            AssetDatabase.SaveAssets();
            return ac;
        }
    }
}
