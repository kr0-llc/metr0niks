using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace InkPoc.Render
{
    /// Saves the ink Volume profile and the shared InkLit palette materials as assets, so other scenes can
    /// use them without any PoC code.
    public static class InkRenderAssets
    {
        const string Root = "Assets/Legacy/InkPoc/InkRender/";

        // the ink board palette: slate night streets, cream paper, the crew's pink and cyan, enemy white-and-blue
        static readonly (string name, Color baseColor, Color emission)[] Palette =
        {
            ("InkLit_Slate", new Color(0.46f, 0.48f, 0.6f), Color.black),
            ("InkLit_SlateDark", new Color(0.3f, 0.31f, 0.42f), Color.black),
            ("InkLit_Cream", new Color(0.93f, 0.89f, 0.8f), Color.black),
            ("InkLit_Pink", new Color(0.93f, 0.45f, 0.62f), Color.black),
            ("InkLit_Cyan", new Color(0.45f, 0.82f, 0.86f), Color.black),
            ("InkLit_EnemyWhite", new Color(0.9f, 0.92f, 0.95f), Color.black),
            ("InkLit_EnemyBlue", new Color(0.3f, 0.45f, 0.78f), Color.black),
            ("InkLit_NeonPink", new Color(1f, 0.31f, 0.6f), new Color(1f, 0.31f, 0.6f) * 2.2f),
            ("InkLit_NeonCyan", new Color(0.2f, 1f, 0.95f), new Color(0.2f, 1f, 0.95f) * 2.0f),
            ("InkLit_Sodium", new Color(1f, 0.62f, 0.25f), new Color(1f, 0.55f, 0.2f) * 1.8f),
        };

        [MenuItem("InkPoc/Rebuild Ink Render Assets")]
        public static void Rebuild()
        {
            var profile = InkVolumeFactory.CreateProfile();
            var path = Root + "InkVolume.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(profile, path);
            foreach (var comp in profile.components)
            {
                comp.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(comp, profile);
            }

            foreach (var (name, baseColor, emission) in Palette)
            {
                var m = new Material(Shader.Find("InkPoc/InkLit"));
                m.SetColor("_BaseColor", baseColor);
                m.SetColor("_EmissionColor", emission);
                m.enableInstancing = true;
                var mp = Root + "Materials/" + name + ".mat";
                AssetDatabase.DeleteAsset(mp);
                AssetDatabase.CreateAsset(m, mp);
            }
            var blob = InkVolumeFactory.Blob(Color.white);
            AssetDatabase.DeleteAsset(Root + "Materials/InkBlob.mat");
            AssetDatabase.CreateAsset(blob, Root + "Materials/InkBlob.mat");
            AssetDatabase.SaveAssets();
            Debug.Log("InkPoc: rebuilt InkVolume.asset and " + Palette.Length + " InkLit materials");
        }
    }
}
