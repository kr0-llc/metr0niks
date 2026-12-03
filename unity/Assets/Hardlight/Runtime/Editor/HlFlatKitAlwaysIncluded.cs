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

        public void OnPreprocessBuild(BuildReport report)
        {
            added = false;
            var sh = Shader.Find("FlatKit/Stylized Surface");
            var arr = Array(out var so);
            if (sh == null || arr == null) return;
            for (int i = 0; i < arr.arraySize; i++) if (arr.GetArrayElementAtIndex(i).objectReferenceValue == sh) return;
            arr.InsertArrayElementAtIndex(arr.arraySize);
            arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = sh;
            so.ApplyModifiedPropertiesWithoutUndo(); AssetDatabase.SaveAssets(); added = true;
        }

        public void OnPostprocessBuild(BuildReport report)
        {
            if (!added) return;
            added = false;
            var sh = Shader.Find("FlatKit/Stylized Surface");
            var arr = Array(out var so);
            if (sh == null || arr == null) return;
            for (int i = arr.arraySize - 1; i >= 0; i--)
                if (arr.GetArrayElementAtIndex(i).objectReferenceValue == sh) { arr.GetArrayElementAtIndex(i).objectReferenceValue = null; arr.DeleteArrayElementAtIndex(i); }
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
