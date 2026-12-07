// Round 7 relief (kr0 2026-12-07 via the coordinator: the Ground pieces' relief as features): cover kerbs beside the canyon leg of the route, a slag
// channel between low lips north of the stove slag pool, and steel thresholds at the hall doors. Laid from the layout's "relief" list, which only
// tools/maps/foundry_v2_compose.py writes and checks (clear of pieces, decks and the Uplink route). The relay 3 apron is a solid deck in the layout.
using System;
using UnityEngine;

namespace SailOut.Foundry
{
    public static partial class FoundryBuilder
    {
        [Serializable] class LRelief { public string kind; public float[] rect; public float h; public string note; }
        [Serializable] class LReliefHost { public LRelief[] relief; }

        static string BuildRelief(string json, Transform parent)
        {
            var rl = JsonUtility.FromJson<LReliefHost>(json).relief;
            if (rl == null || rl.Length == 0) return "no relief";
            var molten = EmissiveMat("ReliefMolten", MoltenColour, 3f); int kerbs = 0, channels = 0, sills = 0;
            foreach (var f in rl)
            {
                if (f.rect == null || f.rect.Length < 4) continue;
                float x0 = f.rect[0], z0 = f.rect[1], x1 = f.rect[2], z1 = f.rect[3], w = x1 - x0, d = z1 - z0; var c = new Vector3((x0 + x1) * 0.5f, 0f, (z0 + z1) * 0.5f);
                bool alongZ = d > w;
                switch (f.kind)
                {
                    case "kerb":
                        Box("relief kerb", c + Vector3.up * (f.h * 0.5f), new Vector3(w, f.h, d), "Slate", parent, true);
                        Box("relief kerb paint", c + Vector3.up * (f.h + 0.03f), new Vector3(alongZ ? w : w - 0.4f, 0.06f, alongZ ? d - 0.4f : d), "Ochre", parent);
                        kerbs++; break;
                    case "slag_channel":
                        var s = Box("relief slag channel", c + Vector3.up * 0.06f, new Vector3(w, 0.08f, d), "Rail", parent); s.GetComponent<Renderer>().sharedMaterial = molten;
                        float len = Mathf.Max(w, d);
                        for (float t = -0.35f; t <= 0.36f; t += 0.35f) Lamp("slag channel glow", c.x + (alongZ ? 0f : t * len), 1.5f, c.z + (alongZ ? t * len : 0f), MoltenColour, 14f, 260f);
                        channels++; break;
                    case "threshold":
                        Box("relief threshold", c + Vector3.up * (f.h * 0.5f), new Vector3(w, f.h, d), "Rail", parent, true);
                        foreach (float e in new[] { -0.5f, 0.5f })
                            Box("relief threshold stripe", c + new Vector3(alongZ ? e * (w - 0.6f) : 0f, f.h + 0.01f, alongZ ? 0f : e * (d - 0.6f)), new Vector3(alongZ ? 0.5f : w, 0.03f, alongZ ? d : 0.5f), "Ochre", parent);
                        sills++; break;
                }
            }
            return $"relief: {kerbs} cover kerbs, {channels} slag channel, {sills} door thresholds";
        }
    }
}
