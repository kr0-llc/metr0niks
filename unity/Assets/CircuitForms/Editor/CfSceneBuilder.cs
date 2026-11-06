using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CircuitForms.EditorTools
{
    // Copies the pack's Env example layout into our own scene and drops the toy mech in it.
    public static class CfSceneBuilder
    {
        public const string Root = "Assets/CircuitForms";
        public const string Pack = Root + "/Packs/Jimmys7777";
        public const string ScenePath = Root + "/Scenes/CircuitFormsPrototype.unity";
        public const string ControllerPath = Root + "/CfMech.controller";
        const string EnvExample = Pack + "/Env_00/Scenes/ExampleScene.unity";
        const string MechFbx = Pack + "/Mech_00/Mech_Char/Models/Fbx/Mech_00_Anim.fbx";
        const string EnvAnimFbx = Pack + "/Env_00/Mech_00 Anim/Mech_00_Anim.fbx";
        const string MeshFbx = Pack + "/Mech_00/Mech_Char/Models/Fbx/Mech_Char_Mesh.fbx";
        const string Prefabs = Pack + "/Mech_00/Mech_Char/Prefabs/";
        const string Palettes = Pack + "/Env_00/TexturePallets/SimplePalette/SimplePalette";
        const string GrayValue = Pack + "/Env_00/TexturePallets/Gray_Value.png";
        static readonly string[] Chassis = { "Mech_Char", "Mech_Char Melee", "Mech_Char Artillery", "Mech_Char Hybrid" };
        static readonly Vector3 Spawn = new Vector3(-15.5f, 0f, 41f);   // the big hall of the example layout
        static readonly string[] EnvRoots = { "Walls", "FloorTiles", "Extras", "Lights" };

        [MenuItem("Metr0niks/CircuitForms/Build Scene")]
        public static void BuildMenu() { Debug.Log("[CircuitForms] scene written: " + Build()); }

        public static string Build()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    throw new System.InvalidOperationException("CircuitForms Build Scene: save or close the open scene first.");

            var controller = BuildController();
            AssetDatabase.DeleteAsset(ScenePath);
            if (!AssetDatabase.CopyAsset(EnvExample, ScenePath)) throw new System.InvalidOperationException("copy failed: " + EnvExample);
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var roots = scene.GetRootGameObjects();

            var spots = new List<Vector3>();
            foreach (var go in roots.Where(r => r.name.StartsWith("Chracters")))
            {
                foreach (Transform t in go.transform) spots.Add(t.position);
                Object.DestroyImmediate(go);
            }
            foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include)) Object.DestroyImmediate(c.gameObject);

            var env = roots.Where(r => r != null && EnvRoots.Contains(r.name)).Select(r => r.transform).ToList();
            foreach (var t in env)
                foreach (var mf in t.GetComponentsInChildren<MeshFilter>(true))
                    if (mf.sharedMesh != null && mf.GetComponent<Collider>() == null) mf.gameObject.AddComponent<MeshCollider>();

            var prefabs = Chassis.Select(n => AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + n + ".prefab")).ToArray();
            float height = MeasureHeight(prefabs[0]);
            Debug.Log($"[CircuitForms] mech height {height:F2}, spots {string.Join(" ", spots)}");

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 400f;
            camGo.AddComponent<AudioListener>();
            var view = camGo.AddComponent<CfCamera>();
            view.Height = height * 0.75f; view.Distance = height * 1.7f;

            var sun = Object.FindObjectsByType<Light>(FindObjectsInactive.Include).First(l => l.type == LightType.Directional);

            var pilotGo = new GameObject("Pilot") { layer = 2 };   // Ignore Raycast: the camera and the shots pass through
            pilotGo.transform.position = Spawn + Vector3.up * 0.2f;
            var cc = pilotGo.AddComponent<CharacterController>();
            cc.height = height * 0.9f; cc.radius = height * 0.18f; cc.center = Vector3.up * (cc.height / 2f + cc.skinWidth);
            cc.stepOffset = height * 0.15f;
            var pilot = pilotGo.AddComponent<CfPilot>();
            var rig = AssetDatabase.LoadAllAssetsAtPath(MeshFbx).OfType<Avatar>().First();
            pilot.Chassis = prefabs; pilot.Controller = controller; pilot.Rig = rig; pilot.View = camGo.transform;
            view.Target = pilotGo.transform;

            var interact = pilotGo.AddComponent<CfInteract>();
            interact.Ladders = Ladders(); interact.Buttons = Buttons();

            var tracerGo = new GameObject("Tracer");
            var tracer = tracerGo.AddComponent<LineRenderer>();
            tracer.positionCount = 2; tracer.startWidth = tracer.endWidth = height * 0.02f;
            tracer.sharedMaterial = Tracer();
            tracer.enabled = false;
            var weapons = pilotGo.AddComponent<CfWeapons>();
            weapons.Cam = view; weapons.Tracer = tracer;
            weapons.ChestHeight = height * 0.6f; weapons.MeleeReach = height * 0.55f;

            var dummyRoot = new GameObject("Targets");
            int shown = 0;
            foreach (var s in TargetSpots(height))
            {
                var d = new GameObject("Target " + (++shown));
                d.transform.SetParent(dummyRoot.transform);
                d.transform.position = s;
                var cap = d.AddComponent<CapsuleCollider>();
                cap.height = height; cap.radius = height * 0.2f; cap.center = Vector3.up * height / 2f;
                var dummy = d.AddComponent<CfDummy>();
                dummy.Controller = controller; dummy.Rig = rig;
                var body = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[shown % prefabs.Length], d.transform);
                body.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            }

            var looksGo = new GameObject("Looks");
            var looks = looksGo.AddComponent<CfLooks>();
            looks.Looks = CfLookTable.Build(n => AssetDatabase.LoadAssetAtPath<Texture2D>(n == CfLookTable.Gray ? GrayValue : Palettes + n.ToString("0000") + ".png"));
            looks.Sun = sun; looks.Cam = cam;
            env.Add(dummyRoot.transform);
            looks.Dressed = env.ToArray();
            pilot.Looks = looks;
            var hud = looksGo.AddComponent<CfHud>();
            hud.Pilot = pilot; hud.Looks = looks; hud.Interact = interact;

            EditorSceneManager.SaveScene(scene, ScenePath);
            return ScenePath;
        }

        static List<Transform> Named(System.Func<Transform, bool> pick) =>
            Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).Where(pick).OrderBy(t => t.position.y).ToList();

        // One CfLadder per stack of ladder pieces sharing a pivot; the pieces count gives the climb steps.
        // Pack geometry: the mech starts 4.1 m to the ladder's left and 2.12 m along it (Mech_Char Climbing in the example).
        static CfLadder[] Ladders()
        {
            var pieces = Named(t => t.name.StartsWith("Wall_2_") && t.name.Contains("Ladder"));
            var made = new List<CfLadder>();
            foreach (var g in pieces.GroupBy(t => (Mathf.RoundToInt(t.position.x), Mathf.RoundToInt(t.position.z), Mathf.RoundToInt(t.eulerAngles.y))))
            {
                var stack = g.OrderBy(t => t.position.y).ToList();
                var b = stack[0];
                var l = b.gameObject.AddComponent<CfLadder>();
                l.Right = b.right;
                l.Start = b.position - b.right * 4.1f + b.forward * 2.12f;
                l.Levels = stack.Count - 1;
                made.Add(l);
            }
            return made.ToArray();
        }

        static CfButton[] Buttons()
        {
            var doors = Named(t => t.name.StartsWith("Door_Rig") && t.parent != null && t.parent.name == "Extras");
            var made = new List<CfButton>();
            foreach (var t in Named(t => t.name.StartsWith("Rig_Button") && t.parent != null && t.parent.name == "Extras"))
            {
                var b = t.gameObject.AddComponent<CfButton>();
                b.Button = t.GetComponentInChildren<Animator>();
                var door = doors.OrderBy(d => (d.position - t.position).sqrMagnitude).FirstOrDefault();
                b.Door = door != null ? door.GetComponentInChildren<Animator>() : null;
                made.Add(b);
            }
            return made.ToArray();
        }

        // Open floor around the spawn: ground under the spot, nothing in the mech's way.
        static List<Vector3> TargetSpots(float height)
        {
            Physics.SyncTransforms();
            var found = new List<Vector3>();
            for (int i = 0; i < 48 && found.Count < 5; i++)
            {
                float a = i * 2.4f, r = 7f + i * 0.35f;
                var p = Spawn + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                if (!Physics.Raycast(p + Vector3.up * 1f, Vector3.down, out var g, 3f)) continue;
                var top = g.point + Vector3.up * (height * 0.8f);
                if (Physics.CheckCapsule(g.point + Vector3.up * (height * 0.3f), top, height * 0.25f)) continue;
                if (found.Any(f => Vector3.Distance(f, g.point) < 5f)) continue;
                found.Add(g.point);
            }
            return found;
        }

        static float MeasureHeight(GameObject prefab)
        {
            var go = Object.Instantiate(prefab);
            var b = new Bounds(go.transform.position, Vector3.zero);
            foreach (var r in go.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
            Object.DestroyImmediate(go);
            return b.size.y;
        }

        static Material Tracer()
        {
            const string path = Root + "/CfTracer.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            m.SetColor("_BaseColor", new Color(1f, 0.31f, 0.6f));
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        // One state per clip, named after the clip; CfPilot crossfades by name.
        static AnimatorController BuildController()
        {
            AssetDatabase.DeleteAsset(ControllerPath);
            var ac = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            var sm = ac.layers[0].stateMachine;
            var clips = AssetDatabase.LoadAllAssetsAtPath(MechFbx).Concat(AssetDatabase.LoadAllAssetsAtPath(EnvAnimFbx)).OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__preview__") && !c.name.EndsWith("_Root")).OrderBy(c => c.name).ToList();
            foreach (var c in clips)
            {
                var s = sm.AddState(CfPilot.StateName(c.name));
                s.motion = c;
                if (c.name == "Mech_Idle") sm.defaultState = s;
            }
            Debug.Log("[CircuitForms] clips: " + string.Join(", ", clips.Select(c => $"{c.name}({c.length:F2}{(c.isLooping ? " loop" : "")})")));
            AssetDatabase.SaveAssets();
            return ac;
        }
    }
}
