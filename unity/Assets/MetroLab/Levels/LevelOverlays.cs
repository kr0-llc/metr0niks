using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Metr0niks.MetroLab.Levels
{
    // Overlays for the levels that have no overlay code of their own (Hardlight's and the sandbox): the level's bounds as an
    // outline box and its labelled marks (insertion, uplink, pillars, extraction; the sandbox's crates). The city keeps
    // MetroOverlays. Both are off until the F3 panel turns them on, so a capture shows the level as it is.
    public sealed class LevelOverlays : MonoBehaviour
    {
        public bool ShowBounds, ShowLabels;
        IMetroLevel level; Transform lines; Material mat;

        public void Show(IMetroLevel lv)
        {
            level = lv;
            if (lines != null) Destroy(lines.gameObject);
            lines = null;
            if (lv == null || lv.OwnsOverlays) return;
            lines = new GameObject("overlay bounds").transform; lines.SetParent(transform, false);
            lines.gameObject.SetActive(ShowBounds);
            var b = lv.Bounds; var lo = b.min; var hi = b.max; lo.y = Mathf.Max(lo.y, .3f);
            float w = Mathf.Max(.3f, Mathf.Max(b.size.x, b.size.z) / 700f);
            var c = new[] { new Vector3(lo.x, lo.y, lo.z), new Vector3(hi.x, lo.y, lo.z), new Vector3(hi.x, lo.y, hi.z), new Vector3(lo.x, lo.y, hi.z) };
            var t = new Vector3[4]; for (int i = 0; i < 4; i++) t[i] = new Vector3(c[i].x, hi.y, c[i].z);
            Line(w, c[0], c[1], c[2], c[3], c[0]);
            Line(w, t[0], t[1], t[2], t[3], t[0]);
            for (int i = 0; i < 4; i++) Line(w, c[i], t[i]);
        }

        void Line(float width, params Vector3[] pts)
        {
            var go = new GameObject("edge"); go.transform.SetParent(lines, false);
            var lr = go.AddComponent<LineRenderer>();
            if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Unlit")); mat.SetColor("_BaseColor", new Color(1f, .31f, .60f)); }
            lr.sharedMaterial = mat; lr.positionCount = pts.Length; lr.SetPositions(pts);
            lr.startWidth = lr.endWidth = width; lr.useWorldSpace = true; lr.shadowCastingMode = ShadowCastingMode.Off;
        }

        void Update() { if (lines != null && lines.gameObject.activeSelf != ShowBounds) lines.gameObject.SetActive(ShowBounds); }

        public void Panel()
        {
            GUILayout.BeginHorizontal();
            ShowBounds = GUILayout.Toggle(ShowBounds, "bounds");
            ShowLabels = GUILayout.Toggle(ShowLabels, "labels");
            GUILayout.EndHorizontal();
        }

        void OnGUI()
        {
            if (!ShowLabels || level == null || level.OwnsOverlays || !level.Ready || level.Cam == null) return;
            var cam = level.Cam; var cp = cam.transform.position;
            var marks = level.Marks;
            for (int i = 0; i < marks.Count; i++)
            {
                var m = marks[i];
                if ((m.At - cp).sqrMagnitude > 900 * 900) continue;
                var s = cam.WorldToScreenPoint(m.At);
                if (s.z <= 0) continue;
                GUI.Label(new Rect(s.x - 60, Screen.height - s.y - 10, 120, 20), m.Label);
            }
        }
    }
}
