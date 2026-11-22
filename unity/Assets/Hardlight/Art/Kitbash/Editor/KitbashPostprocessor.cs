using UnityEditor;
using UnityEngine;

namespace Hardlight.Kitbash
{
    // ASSET-102: the kitbash handoff's UCX collision postprocessor (unity_scripts/CyberpunkKitbashPostprocessor.cs), scoped to our kitbash
    // folder only (the handoff matched any path with "pack_" in it). A model import's UCX_<Mesh> children become convex MeshColliders and lose
    // their renderer. Our collision truth is the voxel grid (TDD-D52), so the game never reads these colliders; and the GLBs we import carry
    // no UCX hulls (resign.py drops them) and glTFast does not call OnPostprocessModel, so today this only acts on an FBX dropped in here.
    public class KitbashPostprocessor : AssetPostprocessor
    {
        public const string Root = "Assets/Hardlight/Art/Kitbash/";

        public static bool Applies(string assetPath) => !string.IsNullOrEmpty(assetPath) && assetPath.Replace('\\', '/').StartsWith(Root, System.StringComparison.Ordinal);

        void OnPostprocessModel(GameObject root)
        {
            if (Applies(assetPath)) ConvertUcx(root);
        }

        /// Turns every UCX_ child into a convex MeshCollider without a renderer; returns how many it turned.
        public static int ConvertUcx(GameObject root)
        {
            int n = 0;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (!t.name.StartsWith("UCX_", System.StringComparison.Ordinal)) continue;
                var mf = t.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null)
                {
                    var mc = t.GetComponent<MeshCollider>();
                    if (mc == null) mc = t.gameObject.AddComponent<MeshCollider>();   // Unity's null: no ??
                    mc.sharedMesh = mf.sharedMesh; mc.convex = true; n++;
                }
                var mr = t.GetComponent<MeshRenderer>();
                if (mr != null) Object.DestroyImmediate(mr);
            }
            return n;
        }
    }
}
