using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FrameMech.EditorTools
{
    // Builds the FRAME showcase: our own test range, the pack's mech, one Animator state per clip.
    public static class FmSceneBuilder
    {
        public const string Root = "Assets/FrameMech";
        public const string Pack = "Assets/Frame_M_BW";
        public const string ScenePath = Root + "/Scenes/FrameMechPrototype.unity";
        public const string ControllerPath = Root + "/FmMech.controller";
        const string AnimFbx = Pack + "/Animations/Frame_Basic_Animations_Pack_1.fbx";
        static readonly string[] VariantNames = { "Frame_M_BW", "Frame_M_Unarmed", "Frame_Basic" };

        [MenuItem("Metr0niks/FrameMech/Build Scene")]
        public static void BuildMenu() { Debug.Log("[FrameMech] scene written: " + Build()); }

        public static string Build()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    throw new System.InvalidOperationException("FrameMech Build Scene: save or close the open scene first.");

            var prefabs = VariantNames.Select(n => AssetDatabase.LoadAssetAtPath<GameObject>($"{Pack}/Prefabs/{n}.prefab")).ToArray();
            var controller = BuildController(prefabs[0]);
            var rig = AssetDatabase.LoadAllAssetsAtPath(AnimFbx).OfType<Avatar>().First();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var floor = Lit("FmFloor", GridTexture());
            var block = Lit("FmBlock", null);
            var glow = Unlit("FmGlow", new Color(1f, 0.31f, 0.6f));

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
            view.Distance = 24f; view.Yaw = 180f; view.Pitch = view.StagePitch;   // in front of the powered-off mech

            var pilotGo = new GameObject("Pilot") { layer = 2 };   // Ignore Raycast: the camera and the shots pass through
            pilotGo.transform.position = Vector3.up * 0.2f;
            var cc = pilotGo.AddComponent<CharacterController>();
            cc.height = 8.5f; cc.radius = 2.2f; cc.center = Vector3.up * (cc.height / 2f + cc.skinWidth);
            cc.stepOffset = 1.2f; cc.slopeLimit = 50f;
            var pilot = pilotGo.AddComponent<FmPilot>();
            pilot.Variants = prefabs; pilot.Controller = controller; pilot.Rig = rig; pilot.View = view;
            view.Target = pilotGo.transform;

            var tracerGo = new GameObject("Tracer");
            var tracer = tracerGo.AddComponent<LineRenderer>();
            tracer.positionCount = 2; tracer.startWidth = tracer.endWidth = 0.12f;
            tracer.sharedMaterial = glow;
            tracer.enabled = false;
            var guns = pilotGo.AddComponent<FmGuns>();
            guns.Pilot = pilot; guns.Cam = view; guns.Tracer = tracer; guns.Glow = glow;
            guns.Rocket = AssetDatabase.LoadAssetAtPath<GameObject>(Pack + "/Prefabs/BW_MRL_Roket.prefab");
            guns.CannonShell = AssetDatabase.LoadAssetAtPath<GameObject>(Pack + "/Prefabs/BW_Arty_Shell.prefab");
            pilot.Guns = guns;

            var targets = new GameObject("Targets");
            for (int i = 0; i < 6; i++)
            {
                float a = 0.5f + i * 1.05f, r = 30f + i * 6f;
                var d = new GameObject("Target " + (i + 1));
                d.transform.SetParent(targets.transform);
                d.transform.SetPositionAndRotation(new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r), Quaternion.Euler(0f, 180f + i * 40f, 0f));
                var cap = d.AddComponent<CapsuleCollider>();
                cap.height = 9f; cap.radius = 2.4f; cap.center = Vector3.up * 4.5f;
                var t = d.AddComponent<FmTarget>();
                t.Glow = glow; t.Controller = controller; t.Rig = rig;
                var body = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[1 + i % 2], d.transform);
                body.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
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
            var looks = looksGo.AddComponent<FmLooks>();
            var inkGo = new GameObject("Ink");
            var ink = inkGo.AddComponent<FmInk>();
            ink.Cam = cam;
            looks.Ink = ink;
            looks.InkLit = Shader.Find("Hardlight/InkLit");
            looks.Looks = FmLookTable.Build(n => AssetDatabase.LoadAssetAtPath<Material>($"{Pack}/Materials/Armor_M_{n}.mat"));
            looks.Sun = sun; looks.Cam = cam; looks.Floor = floor; looks.Block = block;
            looks.Scenery = new[] { range.transform };
            var glowMaps = FmSkinTable.GlowMaps();
            looks.Skins = FmSkinTable.Build();
            looks.FoeSkin = FmSkinTable.StateSecurity;
            looks.PlateTemplate = AssetDatabase.LoadAssetAtPath<Material>(Pack + "/Materials/Armor_M_Khaki_Color.mat");
            looks.GlowPlates = glowMaps[0]; looks.GlowCabine = glowMaps[1]; looks.GlowFrame = glowMaps[2];
            looks.Dressed = new[] { targets.transform };
            pilot.Looks = looks;
            var hud = looksGo.AddComponent<FmHud>();
            hud.Pilot = pilot; hud.Looks = looks; hud.Guns = guns;

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            return ScenePath;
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
            string path = Root + "/FmGrid.png";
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

        // One state per clip, named by FmDrive.State; FmDrive crossfades by name. The clips ship unlooped, so the loops loop on themselves here.
        // Layer 1 plays SAW_Shot on the gun's own bones only.
        static AnimatorController BuildController(GameObject armed)
        {
            AssetDatabase.DeleteAsset(ControllerPath);
            var ac = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            var sm = ac.layers[0].stateMachine;
            var clips = AssetDatabase.LoadAllAssetsAtPath(AnimFbx).OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__preview__")).OrderBy(c => c.name).ToList();
            var names = new HashSet<string>();
            foreach (var c in clips)
            {
                string n = FmDrive.State(c.name);
                if (!names.Add(n)) { Debug.LogWarning("[FrameMech] duplicate clip " + c.name); continue; }
                var s = sm.AddState(n);
                s.motion = c;
                if (n == "Idle_1") sm.defaultState = s;
                if (!FmDrive.Loops(n)) continue;
                var loop = s.AddTransition(s);
                loop.hasExitTime = true; loop.exitTime = 1f; loop.duration = 0f; loop.hasFixedDuration = true;
            }
            Debug.Log($"[FrameMech] {names.Count} clip states");

            var mask = BuildMask(armed);
            ac.AddLayer("Saw");
            var layers = ac.layers;
            layers[1].avatarMask = mask; layers[1].defaultWeight = 0f;
            ac.layers = layers;
            var saw = layers[1].stateMachine;
            saw.defaultState = saw.AddState("Rest");
            saw.AddState("SAW_Shot").motion = clips.First(c => FmDrive.State(c.name) == "SAW_Shot");

            foreach (var n in FmNames.Used().Where(n => !names.Contains(n)))
                Debug.LogError("[FrameMech] the pilot asks for a clip that does not exist: " + n);
            AssetDatabase.SaveAssets();
            return ac;
        }

        static AvatarMask BuildMask(GameObject armed)
        {
            string path = Root + "/FmSaw.mask";
            AssetDatabase.DeleteAsset(path);
            var go = Object.Instantiate(armed);
            var mask = new AvatarMask();
            mask.AddTransformPath(go.transform.Find("Armature"), true);
            for (int i = 0; i < mask.transformCount; i++)
            {
                var p = mask.GetTransformPath(i);
                mask.SetTransformActive(i, p.EndsWith("/Saw") || p.Contains("/Saw/"));
            }
            Object.DestroyImmediate(go);
            AssetDatabase.CreateAsset(mask, path);
            return mask;
        }
    }

    // Every state FmPilot can name; a typo shows as an error at build time.
    static class FmNames
    {
        public static IEnumerable<string> Used()
        {
            foreach (var one in new[] { "Open", "Close", "Idle_1", "Idle_1_to_slide", "Idle_1_to_slide_T", "Slide_Idle_1", "Slide_to_Idle_1", "Melee_1", "Melee_2",
                "Jump_Idle_Fall_Start", "Jump_Idle_Fall_loop", "Jump_Idle_Fall_End", "Fly_F_Start", "Fly_F_End", "Fly_Dodge_L", "Fly_Dodge_R",
                "Arty_Shot_F", "Arty_Shot_U", "Arty_Reload", "Dodge_1_L_T", "Dodge_1_R_T", "Dodge_2_L_T", "Dodge_2_R_T", "SAW_Shot" })
                yield return one;
            var gaits = new List<string> { "Walk_F", "Idle_Run_F", "Fly_F", "Fly_F_up", "Fly_F_down", "Fly_L", "Fly_R",
                "Idle_rot_L_T", "Idle_rot_R_T", "Slide_rot_L", "Slide_rot_R", "Arty_rot_L_T", "Arty_rot_R_T" };
            foreach (var v in new[] { "F", "F_L45", "F_R45", "F_L90", "F_R90", "B", "B_L45", "B_R45" })
                foreach (var a in new[] { "T", "TU", "TD" })
                {
                    gaits.Add($"Walk_{v}_{a}");
                    if (v[0] == 'F') gaits.Add($"Run_{v}_{a}");
                }
            foreach (var v in new[] { "F", "F_L45", "F_R45", "L", "R", "B", "B_L45", "B_R45" }) { gaits.Add("Slide_" + v); gaits.Add($"Slide_{v}_T"); }
            foreach (var g in gaits) yield return g + "_loop";
        }
    }
}
