#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SailOut.EditorTools
{
    // P-1: gives the Bell-E rig its second FRAME body (Frame_Basic, unarmed) and the SoFrames switcher. The scene builder calls Wire(root);
    // the menu entry does the same on the open scene's mech so a scene built before P-1 does not need a rebuild.
    public static class SoFramesWire
    {
        const string FramePack = "Assets/Frame_M_BW";
        const string FrameAnims = FramePack + "/Animations/Frame_Basic_Animations_Pack_1.fbx";
        const string FrameController = "Assets/FrameMech/FmMech.controller";

        [MenuItem("Metr0niks/SailOut/Wire Frames (open scene)")]
        public static string WireOpenScene()
        {
            var mech = Object.FindAnyObjectByType<SoMech>();
            if (!mech) return "no SoMech in the open scene";
            Wire(mech.gameObject);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(mech.gameObject.scene);
            return "wired " + mech.name;
        }

        public static void Wire(GameObject root)
        {
            var mech = root.GetComponent<SoMech>();
            var frames = root.GetComponent<SoFrames>() ? root.GetComponent<SoFrames>() : root.AddComponent<SoFrames>();
            frames.Mech = mech;
            // Bell-E's body is the child that holds the mech's Animator
            var bell = mech.Anim ? mech.Anim.transform.parent.gameObject : null;
            frames.BellBody = bell; frames.BellAnim = mech.Anim;
            var old = root.transform.Find("Frame Basic body");
            if (old) Object.DestroyImmediate(old.gameObject);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(FramePack + "/Prefabs/Frame_Basic.prefab");
            if (!prefab) { Debug.LogWarning("SoFramesWire: Frame_Basic.prefab missing"); return; }
            var body = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.transform);
            PrefabUtility.UnpackPrefabInstance(body, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            body.name = "Frame Basic body";
            body.transform.localPosition = Vector3.zero; body.transform.localRotation = Quaternion.identity;
            foreach (var a in body.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(a);
            foreach (var c in body.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            var armature = body.transform.Find("Armature");
            if (armature)
            {
                var anim = armature.gameObject.AddComponent<Animator>();
                anim.avatar = AssetDatabase.LoadAllAssetsAtPath(FrameAnims).OfType<Avatar>().First();
                anim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(FrameController);
                anim.applyRootMotion = false; anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                var root2 = armature.Find("Root");
                if (root2) armature.gameObject.AddComponent<SoPin>().Root = root2;
                frames.BasicAnim = anim;
            }
            SoMaterials.ToonMech(body);
            SoMechLookWire.Wire(root);
            foreach (var t in body.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 2;
            frames.BasicBody = body;
            body.SetActive(false);
            EditorUtility.SetDirty(frames);
        }
    }
}
#endif
