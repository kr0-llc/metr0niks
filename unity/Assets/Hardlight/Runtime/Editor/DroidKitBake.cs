using System.Collections.Generic;
using System.IO;
using Hardlight.Runtime.Droids;
using Hardlight.Runtime.Feel;
using Metr0niks.Core;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Hardlight.Runtime
{
    // GDD-D278: bakes the licensed Protofactor Maintenance Orb (kr0 2026-12-07: "we can ship it. we bought the license for it") into the git-ignored
    // Resources/Droids/ so the droids ship without the pack: the model (FBX copied), its textures (copied), one material set a kind tinted from the pod
    // colours (HlPodFx: green Field repair, orange Overclock), the clips DroidKit.Clips copied out as .anim on one Animator controller (state names =
    // clip names), and two prefabs (DroidRepair, DroidOverclock) that DroidKit loads. The pack is SailOut's (SoDroidPrefab's path); it is linked only
    // where `npm run packs:link` ran. Menu: Hardlight > Build > Bake Droid Kit; batch: -executeMethod Hardlight.Runtime.DroidKitBake.Bake.
    public static class DroidKitBake
    {
        public const string Pack = "Assets/Protofactor/Sci Fi/Sci Fi Characters Mega Pack Vol 1/Sci Fi Robots Vol 1/Maintenance Orb";
        const string SourcePrefab = Pack + "/Prefabs/MaintenanceOrb_TintBlue.prefab";
        public const string OutDir = "Assets/Hardlight/Resources/" + DroidKit.Dir;
        const string TexDir = OutDir + "/Textures", ClipDir = OutDir + "/Clips";

        [MenuItem("Hardlight/Build/Bake Droid Kit")]
        public static void Bake()
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(SourcePrefab);
            if (src == null) throw new System.InvalidOperationException("Maintenance Orb pack not linked (" + SourcePrefab + "): run npm run packs:link, then Hardlight > Build > Bake Droid Kit");
            if (AssetDatabase.IsValidFolder(OutDir)) AssetDatabase.DeleteAsset(OutDir);
            Directory.CreateDirectory(TexDir); Directory.CreateDirectory(ClipDir);
            AssetDatabase.Refresh();

            // the model: the FBX behind the prefab's skinned mesh, copied whole (bones, mesh, import settings)
            var smr = src.GetComponentInChildren<SkinnedMeshRenderer>(true);
            var anyMesh = smr != null ? smr.sharedMesh : src.GetComponentInChildren<MeshFilter>(true)?.sharedMesh;
            string fbx = anyMesh != null ? AssetDatabase.GetAssetPath(anyMesh) : null;
            if (string.IsNullOrEmpty(fbx)) throw new System.InvalidOperationException("Droid kit: no model found behind " + SourcePrefab);
            string model = OutDir + "/MaintenanceOrb" + Path.GetExtension(fbx);
            if (!AssetDatabase.CopyAsset(fbx, model)) throw new System.InvalidOperationException("Droid kit: could not copy " + fbx);

            // the clips: by the source controller's state names (SailOut plays them by name), else by clip name in the pack
            var ctrlPath = OutDir + "/Droid.controller";
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            var sm = ctrl.layers[0].stateMachine;
            var srcAnim = src.GetComponentInChildren<Animator>(true);
            foreach (var name in DroidKit.Clips)
            {
                var clip = FindClip(srcAnim != null ? srcAnim.runtimeAnimatorController : null, name);
                if (clip == null) throw new System.InvalidOperationException("Droid kit: clip " + name + " not found in the Maintenance Orb pack");
                var copy = Object.Instantiate(clip); copy.name = name;
                AssetDatabase.CreateAsset(copy, ClipDir + "/" + name + ".anim");
                var st = sm.AddState(name); st.motion = copy;
                if (name == DroidKit.Idle) sm.defaultState = st;
            }

            // the materials, a set a kind, and the prefabs
            var copied = new Dictionary<string, Texture>();
            foreach (var t in new[] { PodType.Repair, PodType.Overclock })
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(src);
                PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                var modelGo = AssetDatabase.LoadAssetAtPath<GameObject>(model);
                Retarget(go, modelGo);
                var anim = go.GetComponentInChildren<Animator>(true);
                if (anim == null) anim = go.AddComponent<Animator>();
                anim.runtimeAnimatorController = ctrl; anim.applyRootMotion = false;
                if (modelGo != null) { var ma = modelGo.GetComponentInChildren<Animator>(true); if (ma != null && ma.avatar != null) anim.avatar = ma.avatar; }
                foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                var tint = HlPodFx.Tint(t); string kind = t == PodType.Repair ? "Repair" : "Overclock";
                var made = new Dictionary<Material, Material>();
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                {
                    var mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        if (mats[i] == null) continue;
                        if (!made.TryGetValue(mats[i], out var m)) { m = Tinted(mats[i], tint, kind, copied); made[mats[i]] = m; }
                        mats[i] = m;
                    }
                    r.sharedMaterials = mats;
                }
                string name = t == PodType.Repair ? DroidKit.RepairName : DroidKit.OverclockName;
                go.name = name;
                PrefabUtility.SaveAsPrefabAsset(go, OutDir + "/" + name + ".prefab");
                Object.DestroyImmediate(go);
            }
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            Debug.Log("DROIDKIT baked " + DroidKit.RepairName + " and " + DroidKit.OverclockName + " (" + DroidKit.Clips.Length + " clips, " + copied.Count + " textures) to " + OutDir);
        }

        // A state of the source controller with the name, else any clip in the pack named name (or ending in "_name", "|name" or "@name").
        static AnimationClip FindClip(RuntimeAnimatorController src, string name)
        {
            if (src is AnimatorController ac)
                foreach (var layer in ac.layers)
                    foreach (var cs in layer.stateMachine.states)
                        if (cs.state.name == name && cs.state.motion is AnimationClip c) return c;
            AnimationClip loose = null;
            foreach (var guid in AssetDatabase.FindAssets("t:AnimationClip", new[] { Pack }))
                foreach (var o in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(guid)))
                {
                    if (!(o is AnimationClip c) || c.name.StartsWith("__preview__")) continue;
                    if (c.name == name) return c;
                    if (loose == null && (c.name.EndsWith("_" + name) || c.name.EndsWith("|" + name) || c.name.EndsWith("@" + name))) loose = c;
                }
            return loose;
        }

        // Points the instance's skinned and plain meshes at the copied model's meshes of the same name, so the prefab does not need the pack.
        static void Retarget(GameObject go, GameObject model)
        {
            if (model == null) return;
            var meshes = new Dictionary<string, Mesh>();
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(model))) if (o is Mesh m && !meshes.ContainsKey(m.name)) meshes[m.name] = m;
            foreach (var s in go.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (s.sharedMesh != null && meshes.TryGetValue(s.sharedMesh.name, out var m)) s.sharedMesh = m;
            foreach (var f in go.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh != null && meshes.TryGetValue(f.sharedMesh.name, out var m)) f.sharedMesh = m;
        }

        // A copy of a pack material, its textures copied into Textures/, its base colour tinted toward the pod colour and its emission in it.
        static Material Tinted(Material src, Color tint, string kind, Dictionary<string, Texture> copied)
        {
            var m = new Material(src) { name = src.name + " " + kind };
            foreach (var prop in m.GetTexturePropertyNames())
            {
                var tex = m.GetTexture(prop); if (tex == null) continue;
                string from = AssetDatabase.GetAssetPath(tex); if (string.IsNullOrEmpty(from)) continue;
                if (!copied.TryGetValue(from, out var c))
                {
                    string to = TexDir + "/" + Path.GetFileName(from);
                    if (!File.Exists(to)) AssetDatabase.CopyAsset(from, to);
                    c = AssetDatabase.LoadAssetAtPath<Texture>(to); copied[from] = c;
                }
                if (c != null) m.SetTexture(prop, c);
            }
            var tinted = Color.Lerp(Color.white, tint, 0.65f);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tinted);
            if (m.HasProperty("_Color")) m.SetColor("_Color", tinted);
            if (m.HasProperty("_EmissionColor")) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", tint * 1.2f); }
            AssetDatabase.CreateAsset(m, OutDir + "/" + src.name.Replace('/', '_') + " " + kind + ".mat");
            return m;
        }
    }
}
