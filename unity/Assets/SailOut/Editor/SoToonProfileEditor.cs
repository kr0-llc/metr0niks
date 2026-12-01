using UnityEditor;
using UnityEngine;

namespace SailOut.EditorTools
{
    // The toon profile in the Inspector: sliders preview live, nothing is kept until Save look (kr0 2026-12-01).
    [CustomEditor(typeof(SailOut.SoToonProfile))]
    public class SoToonProfileEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            var p = (SailOut.SoToonProfile)target;
            EditorGUILayout.HelpBox(p.Unsaved ? "Unsaved changes: they are a preview until you press Save look, and Play mode starts from the saved look."
                                              : "This is the saved look.", p.Unsaved ? MessageType.Warning : MessageType.Info);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Save look")) p.Save();
                if (GUILayout.Button("Revert to saved")) p.Revert();
                if (GUILayout.Button("Reset to default")) p.ResetToDefault();
            }
            EditorGUILayout.Space();
            DrawDefaultInspector();
        }
    }
}
