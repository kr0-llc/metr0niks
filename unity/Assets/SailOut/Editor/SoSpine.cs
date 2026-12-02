// SailOut: the spine of the Uplink map (cohesion plan 2026-12-02, task C-0): the 11 beats of the run, west to east, as real points on the
// built level. SoRoute.WalkSpine walks them leg by leg; SoCohesionCheck samples frontage, lights and clearance along the same line.
using UnityEngine;

namespace SailOut.EditorTools
{
    public static class SoSpine
    {
        public struct Beat
        {
            public string Name; public Vector3 At; public float Tol; public string Note;
            public Beat(string name, Vector3 at, float tol, string note = "") { Name = name; At = at; Tol = tol; Note = note; }
        }

        // x, z are from the built layout (SoRebuild: slum ring road x 64, link road z SlumLinkZ, avenue to x 224, overpass at OverpassX/Z, row
        // through street z 50 (LinkZ), plaza (426, 62), podium link z 55, terrace and deck at x 485). y is the surface the point stands on.
        public static Beat[] Beats() => new[]
        {
            new Beat("1 Insertion",           new Vector3(-5.4f, 0.3f, -28.9f), 3f, "the level's SailOut Spawn marker (plan said (-10, -40); the built marker is here)"),
            new Beat("2 Slum roof relay base", new Vector3(-37f, -0.5f, -6f), 1.5f, "street cell under the roof relay; the jump is proved by SoRoute.JumpTest"),
            new Beat("3 Slum gate",           new Vector3(76f, -1f, SoRebuild.SlumLinkZ), 3f, "link road, x 64..92"),
            new Beat("4 Avenue",              new Vector3(126f, -1f, 35f), 3f, "avenue street z 27..37 (the controller's route runs north of the link road at x 87..100 and east along it; (130, 6.5) of the plan is inside BuildingDeco003c)"),
            new Beat("5 Overpass relay",      new Vector3(SoRebuild.OverpassX, 7f, SoRebuild.OverpassZ), 3f, "deck 7 m; up the south ramp"),
            new Beat("6 Avenue north street", new Vector3(190f, -1f, 62f), 3f, "after the north ramp foot (160, 69)"),
            new Beat("7 Corporate gate",      new Vector3(230f, -1f, 50f), 3f, "link road z 50, x 224..236"),
            new Beat("8 Megablock row",       new Vector3(330f, -1f, 50f), 3f, "row through street"),
            new Beat("9 Plaza relay",         new Vector3(426f, -1f, 62f), 3f, "32 m square"),
            new Beat("10 State forecourt",    new Vector3(455f, -1f, 55f), 3f, "podium link road end"),
            new Beat("11 Uplink plaza",       new Vector3(485f, -1f, 62f), 3f, "terminal on the plaza floor"),
        };
    }
}
