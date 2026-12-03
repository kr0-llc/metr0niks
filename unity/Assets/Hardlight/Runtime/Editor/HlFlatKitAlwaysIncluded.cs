#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Hardlight.Runtime.Editor
{
    /// Around a player build: puts "FlatKit/Stylized Surface" in Always Included Shaders when the (gitignored) Flat Kit pack is in the
    /// project, so HlFlatKitSwap finds it by name; takes it out again after, so the tracked GraphicsSettings.asset never carries a guid
    /// of a gitignored asset. No pack, nothing happens, and the build falls back to soft cel.
    sealed class HlFlatKitAlwaysIncluded : IPreprocessBuildWithReport, IPostprocessBuildWithReport
    {
        public int callbackOrder => 0;
        static bool added;
        static readonly string[] Names = { "FlatKit/Stylized Surface", "Hidden/FlatKit/OutlineWrap" };

        public void OnPreprocessBuild(BuildReport report)
        {
            added = false;
            var arr = Array(out var so);
            if (arr == null) return;
            foreach (var name in Names)
            {
                var sh = Shader.Find(name);
                if (sh == null) continue;
                bool has = false;
                for (int i = 0; i < arr.arraySize; i++) if (arr.GetArrayElementAtIndex(i).objectReferenceValue == sh) has = true;
                if (has) continue;
                arr.InsertArrayElementAtIndex(arr.arraySize);
                arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = sh; added = true;
            }
            if (added) { so.ApplyModifiedPropertiesWithoutUndo(); AssetDatabase.SaveAssets(); }
        }

        public void OnPostprocessBuild(BuildReport report)
        {
            if (!added) return;
            added = false;
            var arr = Array(out var so);
            if (arr == null) return;
            foreach (var name in Names)
            {
                var sh = Shader.Find(name);
                if (sh == null) continue;
                for (int i = arr.arraySize - 1; i >= 0; i--)
                    if (arr.GetArrayElementAtIndex(i).objectReferenceValue == sh) { arr.GetArrayElementAtIndex(i).objectReferenceValue = null; arr.DeleteArrayElementAtIndex(i); }
            }
            so.ApplyModifiedPropertiesWithoutUndo(); AssetDatabase.SaveAssets();
        }

        static SerializedProperty Array(out SerializedObject so)
        {
            so = null;
            var gs = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
            if (gs == null || gs.Length == 0) return null;
            so = new SerializedObject(gs[0]);
            return so.FindProperty("m_AlwaysIncludedShaders");
        }
    }
}
#endif
