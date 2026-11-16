using UnityEngine;
using PInk = Hardlight.InkKit.Ink;

namespace Hardlight.Runtime
{
    /// The Elite walker's skin (kr0 playtest 2026-11-12: "the elite walkers need to have a different skin"). Look only, no rule.
    /// A darker State-red hull (the plain walker is State red on slate legs since the District ambience slice; it was a pale grey-white
    /// shell), gold edge lines, a white-gold visor and core (the plain
    /// walker's lamps are red), and a heavier silhouette: a crest fin and two shoulder slabs on top of its 1.3 size.
    /// The crate on its back (EnemyView.Carrier) is untouched, gold bands on dark, so it still reads against the red hull.
    public static class EliteSkin
    {
        public static readonly Color Plate = PInk.Hex("620a12");       // armour plates: deeper than the walker's hull red (b8283c); the plan's 5a0e1e sits 2/255 under HlPalette.IsGovernmentRed
        public static readonly Color PlateEdge = PInk.Hex("ffb02e");   // gold edge lines (the Elite trim)
        public static readonly Color Core = PInk.Hex("fff0b0");        // visor and core: white-gold, neither government red nor crew pink/cyan
        public static readonly Color[] Grade =                         // the Tripo hull's gradient map: dark, mid, light (red, the light end gilt)
            { new Color(0.12f, 0.03f, 0.06f), new Color(0.44f, 0.06f, 0.11f), new Color(0.92f, 0.55f, 0.30f) };

        /// The State family's Elite (StateFleet 2): the same deep reds, the gilt light end turned white-gold (never a plain gold or a second red).
        public static readonly Color[] GradeFamily = { new Color(0.12f, 0.03f, 0.06f), new Color(0.44f, 0.06f, 0.11f), StatePalette.EliteWhiteGold };
        /// The Elite's trim: the old gold edge, or white-gold under the family.
        public static Color Trim => Dressing.LookProfile.Fleet >= 2 ? StatePalette.EliteWhiteGold : PlateEdge;

        /// The Elite hull on a Tripo material that GradeGov already set up.
        public static void ApplyGrade(Material m)
        {
            var ramp = Dressing.LookProfile.Fleet >= 2 ? GradeFamily : Grade;
            m.SetColor("_GradeDark", ramp[0]); m.SetColor("_GradeMid", ramp[1]); m.SetColor("_GradeLight", ramp[2]);
            m.SetVector("_GradeSplitAt", new Vector4(0.04f, 0.14f, 0f, 0f));   // one block: the Elite is plates and gilt all over, no slate legs
            m.SetFloat("_GradeKeep", 0.1f); m.SetFloat("_GradeGain", 1.05f);
            TripoKit.MarkElite(m);
        }
    }

    public sealed partial class EnemyView
    {
        public bool HasEliteSkin => eliteParts != null;
        Transform eliteParts;
        /// Every material this view owns (a test reads the Elite set from it).
        public System.Collections.Generic.IReadOnlyList<Material> OwnedMaterials => mats;

        // The Tripo hull's extent in the body's space, from its mesh. A missing mesh gives a stock box.
        static Bounds EliteHullBounds(Transform tBody)
        {
            bool any = false; var b = new Bounds();
            foreach (var mf in tBody.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null || !mf.name.StartsWith("tripo walker") || mf.name == "tripo walker leg") continue;
                var mb = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var p = tBody.InverseTransformPoint(mf.transform.TransformPoint(corner));
                    if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p);
                }
            }
            return any ? b : new Bounds(Vector3.zero, Vector3.one * 2f);
        }

        // Crest, shoulder slabs, gold edge lines, visor and core, as boxes and a ball around the hull box b (in parent's space).
        // All sizes are shares of b, so it fits the primitive body (unit space) and the Tripo hull alike. Built once.
        void BuildEliteParts(Transform parent, Bounds b)
        {
            if (parent.Find("elite skin") != null) return;   // one set per body (the primitive build and the Tripo build each get one)
            eliteParts = PInk.Pivot(parent, "elite skin", Vector3.zero);
            var plate = M(EliteSkin.Plate); var gold = M(EliteSkin.Trim); var core = M(EliteSkin.Core, true);
            Vector3 c = b.center, e = b.extents, s = b.size;
            var t = eliteParts;
            // crest: a fin along the spine, tipped with a gold line
            PInk.Box(t, new Vector3(c.x, c.y + e.y + 0.12f * s.y, c.z - 0.12f * e.z), new Vector3(0.08f * s.x, 0.30f * s.y, 0.62f * s.z), plate, new Vector3(-10, 0, 0));
            PInk.Box(t, new Vector3(c.x, c.y + e.y + 0.28f * s.y, c.z - 0.12f * e.z), new Vector3(0.12f * s.x, 0.045f * s.y, 0.70f * s.z), gold, new Vector3(-10, 0, 0));
            foreach (var sx in new[] { -1f, 1f })
            {
                // shoulder slab, edged in gold on its top, and a gold edge line down the hull's flank
                var at = new Vector3(c.x + sx * e.x * 0.96f, c.y + 0.28f * e.y, c.z);
                PInk.Box(t, at, new Vector3(0.14f * s.x, 0.40f * s.y, 0.58f * s.z), plate, new Vector3(0, 0, -sx * 12f));
                PInk.Box(t, at + new Vector3(sx * 0.075f * s.x, 0.2f * s.y, 0), new Vector3(0.045f * s.x, 0.05f * s.y, 0.62f * s.z), gold, new Vector3(0, 0, -sx * 12f));
                PInk.Box(t, new Vector3(c.x + sx * e.x * 0.99f, c.y - 0.12f * e.y, c.z), new Vector3(0.035f * s.x, 0.06f * s.y, 0.82f * s.z), gold);
            }
            // visor: a white-gold slit across the front; core: a lit ball under it; a gold brow line above
            PInk.Box(t, new Vector3(c.x, c.y + 0.30f * e.y, c.z + e.z * 0.98f), new Vector3(0.46f * s.x, 0.06f * s.y, 0.05f * s.z), core);
            PInk.Ball(t, new Vector3(c.x, c.y - 0.05f * e.y, c.z + e.z * 0.98f), Vector3.one * 0.13f * s.y, core);
            PInk.Box(t, new Vector3(c.x, c.y + 0.42f * e.y, c.z + e.z * 0.98f), new Vector3(0.74f * s.x, 0.05f * s.y, 0.05f * s.z), gold);
        }
    }
}
