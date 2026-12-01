using UnityEditor;
using UnityEngine;

namespace SailOut.EditorTools
{
    // Loads the Maintenance Orb prefabs from the (gitignored) Protofactor pack for the scene builders.
    public static class SoDroidPrefab
    {
        const string Dir = "Assets/Protofactor/Sci Fi/Sci Fi Characters Mega Pack Vol 1/Sci Fi Robots Vol 1/Maintenance Orb/Prefabs/";
        public static GameObject Repair => AssetDatabase.LoadAssetAtPath<GameObject>(Dir + "MaintenanceOrb_TintBlue.prefab");
        public static GameObject Overdrive => AssetDatabase.LoadAssetAtPath<GameObject>(Dir + "MaintenanceOrb_Army.prefab");

        // Wires the droids for a scene: SoMaintDroid.Install at runtime needs the prefabs, so a scene builder keeps them on a holder.
        public static SoMaintDroidSet Holder(GameObject host)
        {
            var h = host.GetComponent<SoMaintDroidSet>(); if (!h) h = host.AddComponent<SoMaintDroidSet>();   // not ??: a missing component is a fake null in the Editor
            h.Repair = Repair; h.Overdrive = Overdrive; return h;
        }
    }
}
