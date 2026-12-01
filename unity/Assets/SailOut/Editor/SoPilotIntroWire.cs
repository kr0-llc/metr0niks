#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace SailOut.EditorTools
{
    // P-2: adds the pilot walk-out to the Uplink scene's mission object. The Uplink scene builder calls Wire(mission).
    public static class SoPilotIntroWire
    {
        [MenuItem("Metr0niks/SailOut/Wire Pilot Intro (open scene)")]
        public static string WireOpenScene()
        {
            var m = Object.FindAnyObjectByType<SoUplinkMission>();
            if (!m) return "no SoUplinkMission in the open scene";
            Wire(m);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(m.gameObject.scene);
            return "wired the pilot intro on " + m.name;
        }

        public static void Wire(SoUplinkMission m)
        {
            var i = m.GetComponent<SoPilotIntro>() ? m.GetComponent<SoPilotIntro>() : m.gameObject.AddComponent<SoPilotIntro>();
            i.Mission = m; i.Mech = m.Mech;
            i.Chase = Object.FindAnyObjectByType<SoChaseCam>();
            EditorUtility.SetDirty(i);
        }
    }
}
#endif
