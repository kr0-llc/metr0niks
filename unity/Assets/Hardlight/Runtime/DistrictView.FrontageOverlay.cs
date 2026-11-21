using UnityEngine;
using Hardlight.Runtime.Dressing;

namespace Hardlight.Runtime
{
    // Dev overlay, view only, off by default (KitPlan.FrontageOverlay): the K11 rays and the mark rings the H1 frontage crosses
    // (red lines from a Perch, SniperSpot or Turret to the lane or disc; yellow squares for the rings), parented under the kit root.
    public sealed partial class DistrictView
    {
        Material fkOverlayMat;

        void MountFrontageOverlay()
        {
            if (!KitPlan.FrontageOverlay || fkPlan == null || fkRoot == null) return;
            var root = new GameObject("frontage overlay").transform; root.SetParent(fkRoot, false);
            var sh = HlShaderRefs.Find("Sprites/Default");
            if (sh == null) return;
            var mat = new Material(sh) { name = "frontage overlay" }; fkOverlayMat = mat;
            void Line(Vector3[] pts, Color c, float w)
            {
                var go = new GameObject("l"); go.transform.SetParent(root, false);
                var lr = go.AddComponent<LineRenderer>(); lr.useWorldSpace = false; lr.material = mat; lr.startColor = lr.endColor = c;
                lr.startWidth = lr.endWidth = w; lr.positionCount = pts.Length; lr.SetPositions(pts);
            }
            foreach (var s in fkPlan.FrontageSights)
                Line(new[] { new Vector3(s.Ax, 1 + s.Ay, s.Az), new Vector3(s.Bx, 1 + s.By, s.Bz) }, new Color(1f, 0.1f, 0.1f, 0.9f), 0.25f);
            float r = fkPlan.FrontageRing;
            foreach (var m in fkPlan.FrontageMarks)
            {
                float x = m.X + 0.5f, z = m.Z + 0.5f, y = 1f + m.Y + 2f;
                Line(new[] { new Vector3(x - r, y, z - r), new Vector3(x + r, y, z - r), new Vector3(x + r, y, z + r), new Vector3(x - r, y, z + r), new Vector3(x - r, y, z - r) }, new Color(1f, 0.9f, 0.1f, 0.95f), 0.3f);
                Line(new[] { new Vector3(x, 1f, z), new Vector3(x, y + 6f, z) }, new Color(1f, 0.9f, 0.1f, 0.95f), 0.5f);
            }
        }
    }
}
