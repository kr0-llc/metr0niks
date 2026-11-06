using UnityEngine;

namespace Voxel2
{
    // Plain IMGUI panels. Reads the app; changes nothing but view state.
    public class Voxel2Ui : MonoBehaviour
    {
        Voxel2App app;
        Vector2 extrasScroll;
        bool showExtras;

        public static bool PartTogglesVisible(MechRig.Build b) { return b == MechRig.Build.Obj; }
        public static string PickerNote(string[] clips) { return clips == null || clips.Length == 0 ? "No clips in this FBX" : null; }

        void Awake() { app = GetComponent<Voxel2App>(); }

        void OnGUI()
        {
            if (app == null || !app.Built || app.Targets.Count == 0) return;
            float s = Mathf.Max(1f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            float w = Screen.width / s, h = Screen.height / s;
            if (app.Mode == Voxel2Mode.Drive) { DriveHud(w, h); return; }

            GUILayout.BeginArea(new Rect(10, 10, 330, h - 20), GUI.skin.box);
            GUILayout.Label("Voxel2 viewer  (Tab: drive, RMB: orbit, wheel: zoom, F: reframe, [ ]: next, M: mecha build)");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("<", GUILayout.Width(40))) app.Focus(app.FocusIndex - 1);
            GUILayout.Label(app.Targets[app.FocusIndex].Name);
            if (GUILayout.Button(">", GUILayout.Width(40))) app.Focus(app.FocusIndex + 1);
            GUILayout.EndHorizontal();
            for (int i = 0; i < app.Targets.Count; i++)
                if (GUILayout.Button((i == app.FocusIndex ? "> " : "") + app.Targets[i].Name)) app.Focus(i);

            GUILayout.Space(8);
            var mech = app.Mech;
            GUILayout.Label("Mecha build: " + mech.Active + (mech.FbxVisual != null ? "" : " (no FBX)"));
            if (GUILayout.Button("Swap Mecha OBJ / FBX (M)")) app.SwapBuild();
            if (PartTogglesVisible(mech.Active))
            {
                GUILayout.Label("Parts (OBJ build)");
                foreach (var n in PackCatalogue.MechPartNames)
                {
                    bool on = mech.PartVisible(n);
                    bool now = GUILayout.Toggle(on, n);
                    if (now != on) mech.SetPartVisible(n, now);
                }
            }
            else
            {
                var clips = app.Catalogue.mechFbxClips;
                GUILayout.Label("Animation (FBX build)");
                var note = PickerNote(clips);
                if (note != null) { GUI.enabled = false; GUILayout.Button(note); GUI.enabled = true; }
                else GUILayout.Label("Clips exist but playback is not built yet: " + string.Join(", ", clips));
                bool em = GUILayout.Toggle(app.EmissionOn, "Emissive map (as shipped)");
                if (em != app.EmissionOn) app.SetEmission(em);
                GUILayout.Label(app.FbxNote + (mech.FbxHasTorsoBone ? "; torso bone found" : "; no torso bone"));
            }

            GUILayout.Space(8);
            showExtras = GUILayout.Toggle(showExtras, "Extra Content catalogue (" + app.Catalogue.extras.parts.Length + " parts, list only)");
            if (showExtras)
            {
                extrasScroll = GUILayout.BeginScrollView(extrasScroll, GUILayout.Height(160));
                foreach (var p in app.Catalogue.extras.parts) GUILayout.Label(p.name + (p.mesh != null ? "  (" + p.mesh.vertexCount + " v)" : ""));
                GUILayout.EndScrollView();
            }
            GUILayout.EndArea();
        }

        void DriveHud(float w, float h)
        {
            var m = app.Mech;
            GUI.Label(new Rect(10, 10, 620, 70),
                "Voxel2 drive  (WASD: legs, mouse X: torso, Tab/Esc: viewer, M: OBJ/FBX build)\n" +
                $"build {m.Active}   speed {m.Speed:F1} m/s   legs {m.Heading:F0} deg   torso twist {m.TorsoRelative:F0} deg" +
                (m.Active == MechRig.Build.Fbx && !m.FbxHasTorsoBone ? "   (FBX has no torso bone)" : ""));
        }
    }
}
