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
            if (app.Mode == Voxel2Mode.Catalogue) { CatalogueScreen(w, h); return; }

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
            showExtras = GUILayout.Toggle(showExtras, "Zip Extra Content list (" + app.Catalogue.extras.parts.Length + " OBJ parts, preview only)");
            if (showExtras)
            {
                extrasScroll = GUILayout.BeginScrollView(extrasScroll, GUILayout.Height(200));
                var parts = app.Catalogue.extras.parts;
                int first = Mathf.Max(0, (int)(extrasScroll.y / 60f) - 1), last = first + 6;
                for (int k = 0; k < parts.Length; k++)
                {
                    var p = parts[k];
                    GUILayout.BeginHorizontal(GUILayout.Height(56f));
                    Texture t = null;
                    if (k >= first && k <= last && p.mesh != null) t = app.Thumbs.Get("zip:" + p.name, PartThumbnails.ForPart(app, p));
                    GUILayout.Box(t ?? Texture2D.grayTexture, GUILayout.Width(56f), GUILayout.Height(56f));
                    GUILayout.Label(p.name + (p.mesh != null ? "  (" + p.mesh.vertexCount + " v)" : ""));
                    GUILayout.EndHorizontal();
                }
                GUILayout.EndScrollView();
            }
            GUILayout.EndArea();
            if (app.ShowHelp)
            {
                GUILayout.BeginArea(new Rect(w - 330f, 10, 320, 270), GUI.skin.box);
                GUILayout.Label("Controls");
                foreach (var l in ControlsHelp.ViewerLines(app.DeluxeShown)) GUILayout.Label(l);
                GUILayout.EndArea();
            }
            PartsArea(w, h);
        }

        // ---- part catalogue ---------------------------------------------------------------------------------
        Vector2 listScroll, partsScroll;
        RobotBuilder.Live nudgeTarget;
        const float Step = 0.02f;

        const float Thumb = 64f, BigThumb = 128f, RowH = Thumb + 6f;
        ModuleEntry hoverSeen, hoverShown;

        Texture ModuleThumb(ModuleEntry m)
        {
            return app.Thumbs.Get(m.name, PartThumbnails.ForModule(app, m)) ?? Texture2D.grayTexture;
        }

        // The hovered module (else the selected one) large, above the list, so similar parts can be told apart.
        void BigPreview()
        {
            var m = hoverShown ?? app.CatSelected;
            GUILayout.BeginHorizontal();
            GUILayout.Box(m != null ? ModuleThumb(m) : Texture2D.grayTexture, GUILayout.Width(BigThumb), GUILayout.Height(BigThumb));
            GUILayout.Label(m == null ? "Hover or pick a module." : m.name + "\n" + m.category + "\n" + m.vertices + " vertices" + (hoverShown != null && hoverShown != app.CatSelected ? "\n(hovered)" : "\n(selected)"));
            GUILayout.EndHorizontal();
        }

        void CategoryTabsAndList(float listHeight)
        {
            if (Event.current.type == EventType.Repaint) { hoverShown = hoverSeen; hoverSeen = null; }
            BigPreview();
            int col = 0;
            GUILayout.BeginHorizontal();
            foreach (var c in PartSockets.Categories)
            {
                if (col == 3) { GUILayout.EndHorizontal(); GUILayout.BeginHorizontal(); }
                col++;
                int n = 0; foreach (var m in app.ModulesIn(c)) n++;
                if (GUILayout.Toggle(app.CatCategory == c, c + " " + n, "Button") && app.CatCategory != c) { app.CatCategory = c; listScroll = Vector2.zero; }
            }
            GUILayout.EndHorizontal();
            listScroll = GUILayout.BeginScrollView(listScroll, GUILayout.Height(listHeight));
            int first = Mathf.Max(0, (int)(listScroll.y / RowH) - 1), last = first + (int)(listHeight / RowH) + 3, row = 0;
            foreach (var m in app.ModulesIn(app.CatCategory))
            {
                bool visible = row >= first && row <= last; row++;
                GUILayout.BeginHorizontal();
                GUILayout.Box(visible ? ModuleThumb(m) : Texture2D.grayTexture, GUILayout.Width(Thumb), GUILayout.Height(Thumb));
                bool sel = app.CatSelected == m;
                if (GUILayout.Toggle(sel, m.name + "   " + m.vertices + " v", "Button", GUILayout.Height(Thumb)) && !sel) app.SelectModule(m);
                GUILayout.EndHorizontal();
                if (Event.current.type == EventType.Repaint && GUILayoutUtility.GetLastRect().Contains(Event.current.mousePosition)) hoverSeen = m;
            }
            GUILayout.EndScrollView();
        }

        void CatalogueScreen(float w, float h)
        {
            GUILayout.BeginArea(new Rect(10, 10, 330, h - 20), GUI.skin.box);
            GUILayout.Label("Part catalogue  (X or Esc: back to the viewer)");
            CategoryTabsAndList(h - 360f);
            if (GUILayout.Button("Back to the viewer (X)")) app.SetCatalogue(false);
            GUILayout.Label("Focused robot: " + app.Targets[app.FocusIndex].Name + (app.FocusedBuilder != null ? "  (close the catalogue to place parts on it)" : ""));
            GUILayout.EndArea();
            GUI.Label(new Rect(w * 0.5f - 320f, 14, 640, 24), app.CatInfo);
        }

        void PartsArea(float w, float h)
        {
            GUILayout.BeginArea(new Rect(w - 330f, app.ShowHelp ? 290f : 10f, 320, h - (app.ShowHelp ? 300f : 20f)), GUI.skin.box);
            GUILayout.Label("Parts (Dev Pack ExtraContent)");
            if (GUILayout.Button("Open catalogue by itself (X)")) app.SetCatalogue(true);
            var b = app.FocusedBuilder;
            if (b == null) { GUILayout.Label("Focus a robot to place parts on it."); GUILayout.EndArea(); return; }
            partsScroll = GUILayout.BeginScrollView(partsScroll);
            GUILayout.Label("Placed on " + app.Targets[app.FocusIndex].Name + ": " + b.Parts.Count + "  (changing robot resets)");
            for (int i = 0; i < b.Parts.Count; i++)
            {
                var p = b.Parts[i];
                GUILayout.BeginHorizontal();
                GUILayout.Box(ModuleThumb(p.Module), GUILayout.Width(56f), GUILayout.Height(56f));
                if (GUILayout.Toggle(nudgeTarget == p, p.Entry.Module + (p.Entry.Side != PartSide.None ? " " + p.Entry.Side : "") + (p.Entry.Swapped ? " (swap)" : ""), "Button", GUILayout.Height(56f))) nudgeTarget = p;
                if (GUILayout.Button("x", GUILayout.Width(24), GUILayout.Height(56f))) { b.Remove(p); if (nudgeTarget == p) nudgeTarget = null; GUILayout.EndHorizontal(); break; }
                GUILayout.EndHorizontal();
            }
            if (b.Parts.Count > 0 && GUILayout.Button("Clear all")) { b.Clear(); nudgeTarget = null; }
            if (nudgeTarget != null && b.Parts.Contains(nudgeTarget))
            {
                GUILayout.Label("Nudge " + nudgeTarget.Entry.Module);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("X-")) b.Nudge(nudgeTarget, new Vector3(-Step, 0, 0), 0f, 1f);
                if (GUILayout.Button("X+")) b.Nudge(nudgeTarget, new Vector3(Step, 0, 0), 0f, 1f);
                if (GUILayout.Button("Up")) b.Nudge(nudgeTarget, new Vector3(0, Step, 0), 0f, 1f);
                if (GUILayout.Button("Down")) b.Nudge(nudgeTarget, new Vector3(0, -Step, 0), 0f, 1f);
                if (GUILayout.Button("Fwd")) b.Nudge(nudgeTarget, new Vector3(0, 0, Step), 0f, 1f);
                if (GUILayout.Button("Back")) b.Nudge(nudgeTarget, new Vector3(0, 0, -Step), 0f, 1f);
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Turn -")) b.Nudge(nudgeTarget, Vector3.zero, -15f, 1f);
                if (GUILayout.Button("Turn +")) b.Nudge(nudgeTarget, Vector3.zero, 15f, 1f);
                if (GUILayout.Button("Smaller")) b.Nudge(nudgeTarget, Vector3.zero, 0f, 0.9f);
                if (GUILayout.Button("Bigger")) b.Nudge(nudgeTarget, Vector3.zero, 0f, 1.1f);
                GUILayout.EndHorizontal();
            }
            GUILayout.Label("Add a part");
            CategoryTabsAndList(190f);
            var m = app.CatSelected;
            GUILayout.Label(m == null ? "Pick a module." : "Selected: " + m.name);
            if (m != null && PartSockets.UsesSide(m.category))
            {
                GUILayout.BeginHorizontal();
                if (GUILayout.Toggle(app.CatSide == PartSide.Left, "Left", "Button")) app.CatSide = PartSide.Left;
                if (GUILayout.Toggle(app.CatSide == PartSide.Right, "Right", "Button")) app.CatSide = PartSide.Right;
                GUILayout.EndHorizontal();
            }
            GUILayout.BeginHorizontal();
            GUI.enabled = m != null;
            if (GUILayout.Button("Place")) nudgeTarget = app.PlaceSelected(false) ?? nudgeTarget;
            GUI.enabled = m != null && b.CanSwap(m.category);
            if (GUILayout.Button("Swap")) nudgeTarget = app.PlaceSelected(true) ?? nudgeTarget;
            GUI.enabled = m != null && b.CanSwap(m.category);
            if (GUILayout.Button("Restore")) b.Restore(m.category, PartSockets.UsesSide(m.category) ? app.CatSide : PartSide.None);
            GUI.enabled = true;
            GUILayout.EndHorizontal();
            if (m != null && !b.CanSwap(m.category)) GUILayout.Label("Swap needs a counterpart: Other is Place only.");
            GUILayout.EndScrollView();
            GUILayout.EndArea();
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
