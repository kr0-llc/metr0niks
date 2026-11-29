using System.Collections.Generic;
using System.IO;
using Hardlight.Runtime.Dressing;
using UnityEditor;
using UnityEngine;

namespace Hardlight.Runtime
{
    // Retired with ASSET-104 (kr0 2026-11-29): the GLBs now live in art/drafts/ASSET-104/_retired/unity/state, so this writes an empty asset.
    // Writes Resources/Undercity/UcStateRefs.asset from the GLBs in Hardlight/Art/Kitbash/state (ASSET-104, made by
    // art/hardlight/kit/kitbash/blender/state/build_state.py). Run after replacing a GLB: Hardlight > Build > Rebuild State Refs.
    public static class UcStateRefsBuilder
    {
        const string Dir = "Assets/Hardlight/Art/Kitbash/state", Path_ = "Assets/Hardlight/Resources/Undercity/UcStateRefs.asset";

        [MenuItem("Hardlight/Build/Rebuild State Refs")]
        public static void Rebuild()
        {
            var entries = new List<UcStateRefs.Entry>();
            foreach (var guid in AssetDatabase.FindAssets("t:GameObject", new[] { Dir }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".glb")) continue;
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var mf = prefab != null ? prefab.GetComponentInChildren<MeshFilter>(true) : null;
                if (mf == null || mf.sharedMesh == null) { Debug.LogWarning("UCSTATE no mesh in " + path); continue; }
                entries.Add(new UcStateRefs.Entry { name = System.IO.Path.GetFileNameWithoutExtension(path), mesh = mf.sharedMesh });
            }
            entries.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path_));
            var refs = AssetDatabase.LoadAssetAtPath<UcStateRefs>(Path_);
            if (refs == null) { refs = ScriptableObject.CreateInstance<UcStateRefs>(); AssetDatabase.CreateAsset(refs, Path_); }
            refs.entries = entries.ToArray();
            EditorUtility.SetDirty(refs); AssetDatabase.SaveAssets();
            Debug.Log("UCSTATE refs: " + entries.Count + " meshes");
        }
    }
}
