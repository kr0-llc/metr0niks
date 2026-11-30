#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace SailOut
{
    // Pairs each of Bell-E's toon materials (So_<name>) with the FRAME pack's own material (<name>) so the look switch can swap whole sets.
    public static class SoMechLookWire
    {
        public static void Wire(GameObject root)
        {
            var look = root.GetComponent<SoMechLook>() ? root.GetComponent<SoMechLook>() : root.AddComponent<SoMechLook>();
            var list = new List<SoMechLook.Entry>();
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer || r is TrailRenderer) continue;
                var toon = r.sharedMaterials; var pack = new Material[toon.Length]; bool any = false;
                for (int i = 0; i < toon.Length; i++)
                {
                    pack[i] = toon[i];
                    if (!toon[i] || !toon[i].name.StartsWith("So_")) continue;
                    string n = toon[i].name.Substring(3);
                    foreach (var g in AssetDatabase.FindAssets(n + " t:Material", new[] { "Assets/Frame_M_BW/Materials" }))
                    {
                        var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g));
                        if (m && m.name == n) { pack[i] = m; any = true; break; }
                    }
                }
                if (any) list.Add(new SoMechLook.Entry { R = r, Pack = pack, Toon = toon });
            }
            look.Entries = list.ToArray();
            EditorUtility.SetDirty(look);
        }
    }
}
#endif
