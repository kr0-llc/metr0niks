// SailOut Foundry v2, the Uplink cut (kr0 2026-12-06: finish the Foundry with the pack's pieces and play the Uplink on it; plan
// https://claude.ai/artifact/RZsDtbvvgo8R3NeYmeucGa). The layout's `uplink` block (tools/maps/foundry_v2_compose.py) carries the route, the relays and the
// terminal, lamp masts along the route, and the State screen pylons round the terminal. This file dresses those, and puts a distance cull on the
// fill parts and street props so the denser band stays inside the frame budget. Called from FoundryBuilder.Build() after the night lights.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SailOut.Foundry
{
    public static partial class FoundryBuilder
    {
        [Serializable] class LXYZ { public float x, y, z; }
        [Serializable] class LScreen { public float x, z, ang, h; }
        [Serializable] class LUplink { public LXZ insert; public LXYZ terminal; public LXYZ[] relays; public LScreen[] screens; public LXZ[] lamps; }

        // tuning, in one place
        const float MastLightHeight = 26f, MastLightRange = 45f, MastLightIntensity = 160f; const int MastMax = 24;
        const float ScreenWidth = 12f, PylonPost = 0.7f;
        const float CullFill = 0.025f, CullProp = 0.05f, CullOther = 0.015f;
        static readonly HashSet<string> NoCull = new HashSet<string> { "Mega_factory_assembly_02", "Steel_refinery_assembly" };   // the line hall's frame and the refinery hero stay   // a fill part or prop stops drawing below this share of the screen's height

        // the Neon bundle's screens carry commercial adverts; State screens show the project's own State faces (ASSET-107 state-* pictures, on the same
        // SailOut/NeonScreen shader, so the Uplink's Krew takeover still swaps them). The pack's frame stays.
        static readonly string[] StateMats = { "ASSET-107-l-state-eye", "ASSET-107-u-state-faces", "ASSET-107-u-state-safety" };
        static int StateFace(GameObject ad, int i)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/SailOut/Ads/Materials/" + StateMats[((i % StateMats.Length) + StateMats.Length) % StateMats.Length] + ".mat");
            if (!mat) return 0; int n = 0;
            foreach (var r in ad.GetComponentsInChildren<Renderer>())
            {
                var ms = r.sharedMaterials; bool dirty = false;
                for (int k = 0; k < ms.Length; k++) if (ms[k] && ms[k].shader && ms[k].shader.name == "SailOut/NeonScreen" && !ms[k].name.EndsWith("_holo")) { ms[k] = mat; dirty = true; n++; }
                if (dirty) r.sharedMaterials = ms;
            }
            return n;
        }

        static string BuildUplink(LLayout lay, Transform parent)
        {
            var notes = new List<string>();
            var up = lay.uplink;
            if (up == null) return "no uplink block in the layout";

            // (1) lamp masts along the route: the pack's 30 m floodlight mast (Lights_C_02) and a sodium light at its head
            int masts = 0, lit = 0;
            if (up.lamps != null)
                foreach (var l in up.lamps.Take(MastMax))
                {
                    var m = Prop(IzM + "Lights_C/Lights_C_02.fbx", "uplink mast " + masts, new Vector3(l.x, 0f, l.z), 0f, parent, true);
                    if (!m) continue;
                    masts++;
                    if (Lamp("uplink mast light " + masts, l.x, MastLightHeight, l.z, SodiumColour, MastLightRange, MastLightIntensity)) lit++;
                }
            notes.Add($"{masts} lamp masts ({lit} lit)");

            // (2) State screen pylons round the terminal: two posts and a warm Neon Ads wide screen pair, back to back, so both faces show and both go Krew
            int pylons = 0, faces = 0;
            var adPaths = AssetDatabase.FindAssets("t:Prefab", new[] { NeonAdsDir + "/Screen Wide" }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p).ToList();
            var warm = adPaths.Where(IsWarmAd).ToList();
            if (warm.Count == 0) warm = adPaths;
            if (up.screens != null)
                foreach (var s in up.screens)
                {
                    float yaw = -s.ang;                                   // the screen's wide side along the tangent of the ring
                    var tan = new Vector3(-Mathf.Sin(s.ang * Mathf.Deg2Rad), 0f, Mathf.Cos(s.ang * Mathf.Deg2Rad));
                    var c = new Vector3(s.x, 0f, s.z);
                    foreach (var side in new[] { -1f, 1f })
                        Box("pylon post", c + tan * side * (ScreenWidth * 0.5f - 0.5f) + Vector3.up * (s.h * 0.5f), new Vector3(PylonPost, s.h, PylonPost), "Rail", parent, true, yaw);
                    Box("pylon beam", c + Vector3.up * (s.h + ScreenWidth * 0.3f + 0.4f), new Vector3(ScreenWidth, 0.5f, 0.8f), "Rail", parent, false, yaw);
                    pylons++;
                    if (warm.Count == 0) continue;
                    for (int k = 0; k < 2; k++)
                    {
                        var ad = Put(warm[(pylons + k) % warm.Count], "state screen " + pylons + (k == 0 ? "a" : "b"), c + Vector3.up * s.h, yaw + 180f * k, 0f, parent);
                        if (!ad) continue;
                        var rs = ad.GetComponentsInChildren<Renderer>(); var bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds);
                        ad.transform.localScale = Vector3.one * (ScreenWidth / Mathf.Max(bb.size.x, bb.size.z, 0.01f));
                        StateFace(ad, pylons + k); faces++;
                    }
                }
            notes.Add($"{pylons} screen pylons ({faces} faces)");

            // (3) distance cull on the fill and the props (one LOD: the full mesh, culled when small on screen)
            int culled = 0;
            foreach (var (p, go) in Placed)
            {
                if (!go || p.zone == "skyline" || NoCull.Contains(p.piece)) continue;   // round 2: every piece culls when small on screen, not just the fill
                var rs = go.GetComponentsInChildren<Renderer>().Where(r => !(r is ParticleSystemRenderer)).ToArray();
                if (rs.Length == 0) continue;
                if (!go.TryGetComponent<LODGroup>(out var g)) g = go.AddComponent<LODGroup>();   // not ??: Unity objects fake null
                g.SetLODs(new[] { new LOD(p.zone == "uplink_props" ? CullProp : p.zone == "uplink_fill" ? CullFill : CullOther, rs) });
                g.RecalculateBounds();
                culled++;
            }
            notes.Add($"{culled} parts distance-culled");
            return "uplink: " + string.Join(", ", notes);
        }
    }
}
