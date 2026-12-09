using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using UnityEngine;

namespace Hardlight.Runtime
{
    // GDD-D206 GF-4 on the Netsight map (views only: reads Raid.Hazards, writes nothing). Every crew hazard's area as ink dashes on the ground
    // (a burst's disc as a ring, the other kinds' rects), amber while armed with a thin line from its trigger to the area and its kind on a label
    // (HAZARD · BURST), red through the tell, cyan while a live floor or a pour burns, grey once spent (HAZARD · SPENT). Under a Decoy or a
    // Blackout preview that overlaps an armed hazard's area the cursor says OVER A HAZARD (or OVER n HAZARDS): the lure combo, shown not told.
    public sealed partial class NetsightView
    {
        public const float HazardLift = 0.9f, HazardLabelUp = 3f, OverlapDy = -72f;
        readonly string[] hazardWords = new string[64];
        Lang hazardLang = (Lang)255;
        /// What the map drew last frame: hazard areas, those drawn grey, and the overlap count under the cursor (tests and the dev readout).
        public int HazardsDrawn { get; private set; }
        public int HazardsGrey { get; private set; }
        public int HazardOverlap { get; private set; }

        /// The most armed hazards any Decoy or Blackout in the hand would overlap at the cursor (0: none, or neither power in the hand). Pure.
        public static int OverlapAt(Raid raid, Power[] hand, Vector3 cursor)
        {
            if (raid == null || hand == null) return 0;
            int best = 0;
            foreach (var p in hand)
            {
                if (p != Power.Decoy && p != Power.Blackout) continue;
                best = Mathf.Max(best, CrewHazardFeel.ArmedOverlaps(raid, cursor.x, cursor.z, RadiusOf(p, raid.Move)));
            }
            return best;
        }

        string HazardWord(HazardKind k, HazardState s)
        {
            if (hazardLang != Loc.Current) { hazardLang = Loc.Current; System.Array.Clear(hazardWords, 0, hazardWords.Length); System.Array.Clear(overlapWords, 0, overlapWords.Length); }
            int key = ((int)k & 7) * 8 + ((int)s & 7);
            return hazardWords[key] ?? (hazardWords[key] = CrewHazardFeel.MapWord(k, s));
        }

        readonly string[] overlapWords = new string[8];
        string OverlapWord(int n)
        {
            if (n <= 0) return null;
            int k = Mathf.Min(n, overlapWords.Length - 1);
            return overlapWords[k] ?? (overlapWords[k] = CrewHazardFeel.OverlapText(k));
        }

        void DrawHazards(float phase)
        {
            HazardsDrawn = HazardsGrey = 0; HazardOverlap = 0;
            HazardWord(HazardKind.Pour, HazardState.Armed);   // the language check (drops the cached words after a switch)
            if (raid == null || raid.Hazards.Count == 0) return;
            for (int i = 0; i < raid.Hazards.Count; i++)   // an index loop: no boxed enumerator per frame while the map is open
            {
                var hz = raid.Hazards[i]; var rec = hz.Rec; var s = hz.State;
                var col = CrewHazardFeel.MapColour(s);
                bool grey = s == HazardState.Spent;
                float w = DashWidth * (grey ? 0.7f : 1.1f), ph = grey ? 0f : phase;
                if (CrewHazardFeel.IsDisc(rec))
                    Dash(col).Ring(new Vector3(rec.DX, CrewHazardFeel.Floor(rec) + HazardLift, rec.DZ), CrewHazardFeel.DiscR(raid, rec), w, DashLen, DashGap, ph);
                else
                    foreach (var a in rec.Rects) Dash(col).Rect(a.X0, a.Z0, a.X1, a.Z1, a.Y + HazardLift, w, DashLen, DashGap, ph);
                var c = CrewHazardFeel.Centre(rec) + Vector3.up * HazardLift;
                if (s == HazardState.Armed || s == HazardState.Tell)
                    Dash(col).Line(new Vector3(rec.CX, rec.CY, rec.CZ), c, DashWidth * 0.6f, 1.2f, 1f, -phase);   // what to shoot, to where it lands
                Map.Label(c + Vector3.up * HazardLabelUp, HazardWord(rec.Kind, s), col);
                HazardsDrawn++; if (grey) HazardsGrey++;
            }
            HazardOverlap = OverlapAt(raid, handNow, Cursor);
            if (HazardOverlap > 0) Map.Label(Cursor + Vector3.up * HazardLift, OverlapWord(HazardOverlap), CrewHazardFeel.MapArmed, OverlapDy);
        }
    }
}
