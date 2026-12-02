// SailOut: builds the prototype scene from the imported packs (all kept out of git; see Assets/SailOut/SOURCES.md).
// Menu Metr0niks/SailOut/Build Scene, or SoSceneBuilder.Build() from the CLI. Safe to re-run.
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SailOut.EditorTools
{
    public static class SoSceneBuilder
    {
        public const string Root = "Assets/SailOut";
        public const string ScenePath = Root + "/Scenes/SailOutLab.unity";   // renamed from SailOut.unity (kr0 2026-12-01)
        public const string AdsDemo = "Assets/_DLNK/Neon props - Ads/Scene/Neon ADS Demo.unity";
        const string FramePack = "Assets/Frame_M_BW";
        const string FrameAnims = FramePack + "/Animations/Frame_Basic_Animations_Pack_1.fbx";
        const string FrameController = "Assets/SailOut/FmMech.controller";
        const string FlatKitUrp = "Assets/FlatKit/Demos/Common/URP Configs/[FlatKit] Example URP Asset.asset";
        const string FlatKitRenderer = "Assets/FlatKit/Demos/Common/URP Configs/[FlatKit] Example Renderer.asset";

        public const string LevelDir = Root + "/Levels";
        const string AdsCatalogue = "Assets/_DLNK/Neon props - Ads/Scene/Neon ADS Assets.unity";

        // The SailOut scene holds only the mech, the cameras, the post and the level list; each level is its own scene.
        [MenuItem("Metr0niks/SailOut/Build Scene")]
        public static string Build()
        {
            int swapped = SoMaterials.ConvertPacks();
            var urp = Pipeline();
            var levels = SoLevelBuilder.BuildAll();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();
            cam.allowHDR = true; cam.farClipPlane = 700f;   // the night fog closes the view by about 500 m cam.nearClipPlane = 0.3f;
            camGo.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;

            var rig = new GameObject("SailOut");
            rig.AddComponent<SoPipeline>().Asset = urp;
            Post(rig);

            var mech = Mech(Vector3.zero);
            mech.View = cam.transform;
            var chase = camGo.AddComponent<SoChaseCam>();
            chase.Target = mech.transform;
            chase.Height = 3.2f; chase.Distance = 9f; chase.MinDistance = 3f;
            var free = camGo.AddComponent<SoFreeCam>();
            free.enabled = false;
            var dir = rig.AddComponent<SoDirector>();
            dir.Mech = mech; dir.Chase = chase; dir.Free = free;
            var lv = rig.AddComponent<SoLevels>();
            lv.Director = dir; lv.Levels = levels;
            WriteLevelsJson(levels);   // the Sandbox reads the SailOut level list from Assets/SailOut/levels.json
            dir.Levels = lv;
            { var look = rig.AddComponent<SoLook>(); look.Toon = true; look.Profile = SoMaterials.Profile(); }
            rig.AddComponent<SoHud>().Director = dir;
            rig.AddComponent<SoMenu>().Director = dir;   // Esc: pause menu (levels, look, settings, controls, feedback, quit)
            rig.AddComponent<SoFeedback>();              // F2: the shared feedback modal (unity/Assets/Feedback) tagged "sailout"
            rig.AddComponent<SoConsole>();               // `: dev console with autocomplete
            SoSpawnCatalogBuilder.Wire(rig);             // F4: the enemy picker, `spawn` in the console

            EditorSceneManager.SaveScene(scene, ScenePath);
            var uplink = SoUplinkScene.Build();
            return $"{uplink}; built {ScenePath}: {levels.Count} levels ({string.Join(", ", levels.Select(l => l.Name))}), {swapped} pack materials converted";
        }

        // A level from one of the packs' scenes: a copy under Levels/, the dead built-in scripts stripped,
        // and a spawn marker where the demo's own camera stood.
        public static SoLevel CopyLevel(string src, string file, string name, string note, bool stage, Vector3? spawn = null, float yaw = 0f)
        {
            if (!AssetDatabase.IsValidFolder(LevelDir)) AssetDatabase.CreateFolder(Root, "Levels");
            string dst = $"{LevelDir}/{file}.unity";
            var scene = EditorSceneManager.OpenScene(src, OpenSceneMode.Single);
            foreach (var go in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).Select(t => t.gameObject))
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(go);
            // Prefabs from packs not imported yet (the Neon Ads street is built of Neon City pieces) would warn on every open.
            // The copy drops them; the next Build Scene copies the demo again and they come back once the pack is in.
            int missing = 0;
            foreach (var go in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).Select(t => t.gameObject).ToList())
                if (go && PrefabUtility.IsPrefabAssetMissing(go) && PrefabUtility.IsOutermostPrefabInstanceRoot(go)) { Object.DestroyImmediate(go); missing++; }
            if (missing > 0) Debug.Log($"[SailOut] {file}: left out {missing} pieces from packs not imported yet");
            // Demo controllers read the old Input class, which this project turned off: they would throw every frame.
            // Ambient scripts (blinking signs, moving screens, metro trains) stay.
            int dropped = 0;
            foreach (var mb in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MonoBehaviour>(true)).ToList())
            {
                var script = mb ? MonoScript.FromMonoBehaviour(mb) : null;
                if (script && script.text.Contains("Input.")) { mb.enabled = false; dropped++; }   // prefab instances keep the component, switched off
            }
            if (dropped > 0) Debug.Log($"[SailOut] {file}: dropped {dropped} demo scripts that read the old Input class");
            var cam = Camera.main ? Camera.main : Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).FirstOrDefault();
            var marker = new GameObject("SailOut Spawn");
            if (spawn.HasValue) marker.transform.SetPositionAndRotation(spawn.Value, Quaternion.Euler(0f, yaw, 0f));
            else if (cam) marker.transform.SetPositionAndRotation(cam.transform.position, Quaternion.Euler(0f, cam.transform.eulerAngles.y, 0f));
            if (stage) Stage();
            EditorSceneManager.SaveScene(scene, dst, true);
            return new SoLevel { Name = name, Scene = dst, Note = note };
        }

        public static void Stage(bool ground = true) => StageImpl(ground);

        // The ads demo's street is made of Neon City prefabs; until that pack is in, they are missing and there is no floor.
        // A wide toon street plane sits just under it, the moon goes violet and a low fog closes the distance.
        static void StageImpl(bool withGround)
        {
            var toon = Shader.Find("FlatKit/Stylized Surface");
            var street = Mat("SoStreet", toon, new Color(0.13f, 0.12f, 0.17f), new Color(0.05f, 0.04f, 0.09f));
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var mats = r.sharedMaterials;
                bool fix = false;
                for (int i = 0; i < mats.Length; i++) if (!mats[i]) { mats[i] = street; fix = true; }
                if (fix) r.sharedMaterials = mats;
            }
            if (withGround) {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "SailOut Ground";
            ground.transform.position = new Vector3(0f, -0.02f, 0f);
            ground.transform.localScale = new Vector3(80f, 1f, 80f);   // 800 m square
            ground.GetComponent<Renderer>().sharedMaterial = street;
            }

            var sun = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).FirstOrDefault(l => l.type == LightType.Directional);
            if (!sun) { sun = new GameObject("Moon").AddComponent<Light>(); sun.type = LightType.Directional; }
            if (sun)
            {
                sun.color = new Color(0.62f, 0.66f, 1f); sun.intensity = 1.3f;
                sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
                sun.shadows = LightShadows.Soft;
            }
            string skyPath = Root + "/Materials/SoSky.mat";
            var sky = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
            if (!sky)
            {
                sky = new Material(Shader.Find("FlatKit/GradientSkybox"));
                sky.SetColor("_Color1", new Color(0.09f, 0.05f, 0.16f));   // horizon = fog colour
                sky.SetColor("_Color2", new Color(0.01f, 0.005f, 0.03f));
                sky.SetFloat("_Exponent", 0.6f);
                AssetDatabase.CreateAsset(sky, skyPath);
            }
            RenderSettings.skybox = sky;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.09f, 0.05f, 0.16f);
            RenderSettings.fogDensity = 0.006f;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.24f, 0.18f, 0.36f);
        }

        public static Material Mat(string name, Shader shader, Color col, Color dim)
        {
            string path = $"{Root}/Materials/{name}.mat";
            if (!AssetDatabase.IsValidFolder(Root + "/Materials")) AssetDatabase.CreateFolder(Root, "Materials");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m) return m;
            m = new Material(shader);
            m.SetColor("_BaseColor", col); m.SetColor("_ColorDim", dim);
            m.SetFloat("_CelPrimaryMode", 1); m.EnableKeyword("_CELPRIMARYMODE_SINGLE");
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        // Our own copy of Flat Kit's example URP asset and renderer (outline and fog features), so tuning it never touches the packs or Hardlight.
        static RenderPipelineAsset Pipeline()
        {
            const string dir = Root + "/Rendering";
            string urpPath = dir + "/SailOut-URP.asset", rendPath = dir + "/SailOut-Renderer.asset";
            if (!AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(urpPath))
            {
                AssetDatabase.CopyAsset(FlatKitRenderer, rendPath);
                AssetDatabase.CopyAsset(FlatKitUrp, urpPath);
                var so = new SerializedObject(AssetDatabase.LoadAssetAtPath<Object>(urpPath));
                var listProp = so.FindProperty("m_RendererDataList");
                listProp.arraySize = 1;
                listProp.GetArrayElementAtIndex(0).objectReferenceValue = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(rendPath);
                so.FindProperty("m_DefaultRendererIndex").intValue = 0;
                so.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssets();
            }
            // Forward+: the Neon Undercity has a few hundred street and sign lights.
            var rd = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendPath);
            if (rd && rd.renderingMode != RenderingMode.ForwardPlus) { rd.renderingMode = RenderingMode.ForwardPlus; EditorUtility.SetDirty(rd); AssetDatabase.SaveAssets(); }
            return AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(urpPath);
        }

        // Night city grade: bloom makes the signs glow, ACES keeps the pinks from clipping.
        static void Post(GameObject rig)
        {
            const string path = Root + "/Rendering/SailOut-Post.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (!profile)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
                var bloom = profile.Add<Bloom>(true);
                bloom.intensity.Override(1.2f); bloom.threshold.Override(0.9f); bloom.scatter.Override(0.7f);
                profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.ACES);
                var ca = profile.Add<ColorAdjustments>(true); ca.postExposure.Override(0.3f); ca.saturation.Override(10f);
                profile.Add<Vignette>(true).intensity.Override(0.25f);
                foreach (var c in profile.components) { c.name = c.GetType().Name; AssetDatabase.AddObjectToAsset(c, profile); }
                AssetDatabase.SaveAssets();
            }
            var vol = rig.AddComponent<Volume>();
            vol.isGlobal = true; vol.sharedProfile = profile;
        }

        // The FRAME pack's Frame_M_BW, wired like FrameMech does it: Animator on the Armature, Root pinned, toon materials.
        static SoMech Mech(Vector3 at)
        {
            var root = new GameObject("Bell-E");
            root.transform.position = at;
            root.transform.rotation = Quaternion.identity;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(FramePack + "/Prefabs/Frame_M_BW.prefab");
            var body = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.transform);
            PrefabUtility.UnpackPrefabInstance(body, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            body.transform.localPosition = Vector3.zero; body.transform.localRotation = Quaternion.identity;
            foreach (var a in body.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(a);
            foreach (var c in body.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            var armature = body.transform.Find("Armature");
            var anim = armature.gameObject.AddComponent<Animator>();
            anim.avatar = AssetDatabase.LoadAllAssetsAtPath(FrameAnims).OfType<Avatar>().First();
            anim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(FrameController);
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            armature.gameObject.AddComponent<SoPin>().Root = armature.Find("Root");
            SoMaterials.ToonMech(body);
            SoMechLookWire.Wire(root);   // lit look wears the pack's own materials, toon look the toon copies
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 2;   // Ignore Raycast: the chase cam looks past it

            var cc = root.AddComponent<CharacterController>();
            cc.height = 8.6f; cc.radius = 1.8f; cc.center = new Vector3(0f, 4.4f, 0f); cc.stepOffset = 1.2f; cc.slopeLimit = 50f; cc.skinWidth = 0.1f;
            var mech = root.AddComponent<SoMech>();
            mech.Anim = anim;
            // kr0 2026-11-30: SailOut's mech is 4 m (the FRAME model is 9.2 m). The controller and speeds scale with it.
            const float height = 4f;
            mech.Scale = height / 9.2f;
            root.transform.localScale = Vector3.one * mech.Scale;
            // Bell-E's weapons: the pack's own saw, rocket and artillery shots (see SoBellE).
            root.AddComponent<SoMoveFx>().Mech = mech;
            var bell = root.AddComponent<SoBellE>();
            bell.Mech = mech;
            bell.BulletPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(FramePack + "/Prefabs/BW_Saw_Bullet.prefab");
            bell.RocketPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(FramePack + "/Prefabs/BW_MRL_Roket.prefab");
            bell.ShellPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(FramePack + "/Prefabs/BW_Arty_Shell.prefab");
            SoFramesWire.Wire(root);   // P-1: Frame Basic and the Breaker, F5
            return mech;
        }

        public const string LevelsJsonPath = "Assets/SailOut/levels.json";

        // The level list as data for the Metr0niks Sandbox: [{name, scene, note}], rewritten with every SailOut scene build.
        public static void WriteLevelsJson(System.Collections.Generic.List<SoLevel> levels)
        {
            var sb = new System.Text.StringBuilder("[\n");
            for (int i = 0; i < levels.Count; i++)
            {
                var l = levels[i];
                sb.Append("  {\"name\": ").Append(Q(l.Name)).Append(", \"scene\": ").Append(Q(l.Scene)).Append(", \"note\": ").Append(Q(l.Note)).Append(i < levels.Count - 1 ? "},\n" : "}\n");
            }
            sb.Append("]\n");
            System.IO.File.WriteAllText(LevelsJsonPath, sb.ToString());
            AssetDatabase.ImportAsset(LevelsJsonPath);
        }

        static string Q(string s) => "\"" + (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
    }
}
