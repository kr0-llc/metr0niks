using UnityEngine;

namespace Voxel2
{
    // Plain IMGUI panels. Reads the app; changes nothing but view state.
    public class Voxel2Ui : MonoBehaviour
    {
        Voxel2App app;
        Vector2 extrasScroll;
        bool showExtras;
        Vector2 targetScroll;

        public static bool DeluxePanelVisible(bool deluxeShown, int focusIndex) { return deluxeShown && focusIndex == 0; }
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
            GUILayout.Label("Voxel2 viewer  (H: help)");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("<", GUILayout.Width(40))) app.Focus(app.FocusIndex - 1);
            GUILayout.Label(app.Targets[app.FocusIndex].Name);
            if (GUILayout.Button(">", GUILayout.Width(40))) app.Focus(app.FocusIndex + 1);
            GUILayout.EndHorizontal();
            targetScroll = GUILayout.BeginScrollView(targetScroll, GUILayout.Height(170));
            for (int i = 0; i < app.Targets.Count; i++)
                if ((i != 0 || app.DeluxeShown) && GUILayout.Button((i == app.FocusIndex ? "> " : "") + app.Targets[i].Name)) app.Focus(i);
            GUILayout.EndScrollView();
            if (GUILayout.Button((app.CityOn ? "Hide" : "Show") + " city street (C)")) app.ToggleCity();
            if (GUILayout.Button((app.DeluxeShown ? "Hide" : "Show") + " Deluxe mech, no animations (D)")) app.SetDeluxe(!app.DeluxeShown);

            GUILayout.Space(8);
            var focus = app.Targets[app.FocusIndex];
            var mech = app.Mech;
            if (app.ShowHelp && focus.Actor == null && focus.RobotIndex < 0 && app.FocusIndex != 0)
                GUILayout.Label("Characters have no rig: they stay static (no animations, not driveable).");
            if (focus.Actor != null) RobotPanel(focus.Actor);
            else if (!DeluxePanelVisible(app.DeluxeShown, app.FocusIndex)) { }
            else {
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
            if (app.ShowHelp)
            {
                GUILayout.BeginArea(new Rect(w - 330f, 10, 320, 190), GUI.skin.box);
                GUILayout.Label("Controls");
                foreach (var l in ControlsHelp.ViewerLines(app.DeluxeShown)) GUILayout.Label(l);
                GUILayout.EndArea();
            }
        }

        void RobotPanel(RobotActor a)
        {
            GUILayout.Label("Robot animation (R: next robot)");
            if (GUILayout.Toggle(!a.ClipMode, "Controller (" + (a.Entry.controller != null ? a.Entry.controller.name : "none") + ")") && a.ClipMode) a.PlayController();
            for (int i = 0; i < a.Entry.clips.Length; i++)
            {
                var c = a.Entry.clips[i];
                if (GUILayout.Toggle(a.ClipMode && a.ClipIndex == i, c.name + "  (" + c.length.ToString("F2") + " s)") && !(a.ClipMode && a.ClipIndex == i)) a.PlayClip(i);
            }
            if (!a.ClipMode && GUILayout.Button("Attack trigger")) a.Attack();
        }

        void DriveHud(float w, float h)
        {
            var m = app.Driven;
            var actor = m.Actor;
            if (!string.IsNullOrEmpty(app.Note)) GUI.Label(new Rect(10, 60, 700, 24), app.Note);
            GUI.Label(new Rect(10, 10, 760, 70),
                "Voxel2 drive: " + app.DrivenName + "  [" + (app.Scheme == DriveScheme.ThirdPerson ? "third person" : "twin stick") + "]  (H help)\n" +
                $"{(actor != null ? "Animator" : "build " + m.Active)}   speed {m.Speed:F1} m/s   legs {m.Heading:F0} deg   torso twist {m.TorsoRelative:F0} deg   height {m.Body.Y:F1} m" +
                ((actor != null || m.Active == MechRig.Build.Fbx) && !m.FbxHasTorsoBone ? "   (no Spine bone: torso does not twist)" : ""));
            if (!app.ShowHelp) return;
            float x = w - 330f;
            GUILayout.BeginArea(new Rect(x, 10, 320, h - 20), GUI.skin.box);
            GUILayout.Label("Controls");
            foreach (var l in ControlsHelp.Lines(app.Scheme, actor != null, actor != null && actor.JumpClip >= 0)) GUILayout.Label(l);
            GUILayout.Label(app.CursorLocked ? "Cursor locked (Esc to click the list below)" : "Cursor free: click a clip below (Esc to lock)");
            if (actor != null)
            {
                GUILayout.Label("Clips (state: " + actor.State + ")");
                var order = actor.ClipOrder;
                for (int k = 0; k < order.Length; k++)
                    if (GUILayout.Button((k + 1) + "  " + actor.ClipNames[order[k]])) actor.PlayOneShot(order[k], false);
                if (GUILayout.Button("R  respawn / reset")) actor.ResetActor();
            }
            GUILayout.EndArea();
        }
    }
}
