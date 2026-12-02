// SailOut Uplink overpass dressing (visual critic 2026-12-02; plan 2026-12-02-sailout-level-cohesion section 4 "Grey-box overpass", task C-6).
// The overpass (SoRebuild.AddOverpass) is box colliders with the kit deck on top: ramps, piers and kerbs are grey cubes and the underside is
// black. This dresses it with kit pieces, all visual only: every collider and script on a dress piece is stripped, so the boxes the mech
// walks (and the route proof climbs) stay exactly as built. Runs in M5 before Slim() so it merges; the one call line there is
// SoDressOverpass.Run(root). Idempotent: it deletes its own holder first.
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SailOut.EditorTools
{
    public static class SoDressOverpass
    {
        const string NC = "Assets/_DLNK/Neon City/[Prefabs]/City Builder/";
        const string UnderWall = NC + "1_Premade/High City/Platform Street/UnderWall/";
        const string Deco = NC + "2_Deco/";
        const string Fence = Deco + "Building Deco/Fence/Elegant/FenceElegant00_x5.prefab";
        const string Pillar = Deco + "Street Deco/Beams/BeamPillar00.prefab";
        const string Focus = Deco + "Lighting/StreetFocus00.prefab";
        const string Sign = Deco + "Street Deco/Road Signs/RoadSign00.prefab";

        // the overpass numbers are SoRebuild's (private there): deck 7 m at (160, 41), 24 m long, 8 m wide, ramps 16 m long from -1
        const float X = SoRebuild.OverpassX, Z = SoRebuild.OverpassZ, DeckTop = 7f, DeckHalf = 12f, HalfW = 4f, StreetY = -1f, RampRun = 16f, Slab = 0.8f;

        [MenuItem("Metr0niks/SailOut/Dress Overpass (needs M5 scene, not saved)")]
        static void Menu()
        {
            var scene = EditorSceneManager.GetActiveScene();
            var root = scene.GetRootGameObjects().First(g => g.name == "Undercity (rebuild)").transform;
            Debug.Log("[SailOut] SoDressOverpass (test, scene not saved): " + Dress(root));
        }

        public static void Run(Transform root) => Debug.Log("[SailOut] SoDressOverpass: " + Dress(root));

        static string Dress(Transform root)
        {
            var old = root.Find("Overpass dress"); if (old) Object.DestroyImmediate(old.gameObject);
            var h = new GameObject("Overpass dress").transform; h.SetParent(root);
            int walls = 0, rails = 0, piers = 0, lights = 0, signs = 0;
            float ang = Mathf.Atan2(DeckTop - StreetY, RampRun) * Mathf.Rad2Deg, c = Mathf.Cos(ang * Mathf.Deg2Rad), s = Mathf.Sin(ang * Mathf.Deg2Rad);
            float z0 = Z - DeckHalf, z1 = Z + DeckHalf;

            // 1. ramp side walls under each slab edge: UnderWall panels in 1.25 m steps from the ground up to the slab's underside, so the
            //    black wedge under each ramp is closed. South ramp rises toward +z, north toward -z.
            foreach (var sx in new[] { -1f, 1f })
                foreach (var north in new[] { false, true })
                    for (float d = 0; d < RampRun - 0.01f; d += 1.25f)
                    {
                        // d = distance along the ramp from the street; the piece spans [d, d + 1.25], its high end at d + 1.25
                        float top = StreetY + (d + 1.25f) * (DeckTop - StreetY) / RampRun - Slab / c + 0.2f, zc = north ? z1 + RampRun - d - 0.625f : z0 - RampRun + d + 0.625f;
                        if (Piece(UnderWall + "UnderWall00.prefab", h, new Vector3(X + sx * (HalfW - 0.55f), 0, zc), top, StreetY - top, new Vector3(1.1f, 0, 1.25f), 0f)) walls++;
                    }
            // 2. under the deck, beside the avenue's artery (z 36..46 stays open): a wall each side at both ends, ground to the soffit
            foreach (var sx in new[] { -1f, 1f })
                foreach (var (za, zb) in new[] { (z0, 36f), (46f, z1) })
                    if (Piece(UnderWall + "UnderWall00.prefab", h, new Vector3(X + sx * (HalfW - 0.55f), 0, (za + zb) / 2), DeckTop - Slab + 0.2f, StreetY - (DeckTop - Slab + 0.2f), new Vector3(1.1f, 0, zb - za), 0f)) walls++;

            // 3. beam piers over the four box piers (their cubes are hidden; their colliders stay)
            foreach (var pier in root.Find("Overpass").GetComponentsInChildren<Transform>().Where(t => t.name == "Pier").ToArray())
            {
                var r = pier.GetComponent<Renderer>(); if (r) r.enabled = false;
                var b = r ? r.bounds : new Bounds(pier.position, pier.lossyScale);
                if (Piece(Pillar, h, new Vector3(b.center.x, 0, b.center.z), b.max.y, b.size.y, new Vector3(1.4f, 0, 1.4f), 0f, true)) piers++;
            }

            // 4. railings on the deck's kerbs (top 7.8 m) and along both ramp edges, tilted with the slope; kerb cubes stay as they are
            foreach (var sx in new[] { -1f, 1f })
            {
                for (float z = z0; z < z1 - 0.01f; z += 4.8f)
                    if (Piece(Fence, h, new Vector3(X + sx * (HalfW - 0.15f), 0, z + 2.4f), DeckTop + 0.8f + 1.2f, 1.2f, new Vector3(0.12f, 0, 4.8f), 90f)) rails++;
                foreach (var north in new[] { false, true })
                    for (float d = 0; d < RampRun - 0.01f; d += 4f)
                    {
                        float len = 4f / c, dm = d + 2f, ym = StreetY + dm * (DeckTop - StreetY) / RampRun;
                        float zm = north ? z1 + RampRun - dm : z0 - RampRun + dm;
                        var n = north ? new Vector3(0, c, s) : new Vector3(0, c, -s);   // slab normal
                        var centre = new Vector3(X + sx * (HalfW - 0.15f), ym, zm) + n * 0.6f;
                        if (PieceTilted(Fence, h, centre, new Vector3(0.12f, 1f, len / 5f), north ? ang : -ang)) rails++;
                    }
            }

            // 5. under-deck lights: fixtures with a real, small, shadowless light on the soffit, alternating sides, 4 m apart
            int k = 0;
            for (float z = z0 + 2f; z < z1; z += 4f, k++)
            {
                var go = Place(Focus, h, new Vector3(X + (k % 2 == 0 ? -2.2f : 2.2f), DeckTop - Slab - 0.15f, z), 0f, Vector3.one * 2f);
                if (!go) continue;
                foreach (var l in go.GetComponentsInChildren<Light>(true))
                { l.type = LightType.Point; l.color = new Color(0.85f, 0.92f, 1f); l.intensity = 4f; l.range = 11f; l.shadows = LightShadows.None; lights++; }
            }

            // 6. signage: a road sign on each ramp foot's kerb side, facing the approach
            foreach (var north in new[] { false, true })
            {
                float zz = north ? z1 + RampRun + 0.5f : z0 - RampRun - 0.5f;
                if (Place(Sign, h, new Vector3(X + HalfW + 1.2f, StreetY + 0.05f, zz), north ? 0f : 180f, Vector3.one * 1.5f)) signs++;
            }
            foreach (var t in h.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
            return $"{walls} UnderWall panels, {piers} beam piers, {rails} railing pieces, {lights} under-deck lights, {signs} signs";
        }

        // A kit piece with every collider, script and LOD stripped (lights stay), at the origin; null if the prefab is missing.
        static GameObject Make(string path, Transform parent)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(path); if (!pf) { Debug.LogWarning("[SailOut] SoDressOverpass: missing " + path); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, parent);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (var m in go.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(m);
            foreach (var l in go.GetComponentsInChildren<LODGroup>(true)) Object.DestroyImmediate(l);
            return go;
        }

        static Bounds BoundsOf(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b;
        }

        // Stretched to a box: its bounds' footprint centred on (pos.x, pos.z), top at `top`, `height` tall, footprint size.x by size.z
        // (measured with yaw 0; a 90 yaw swaps them as the caller wrote them), optionally uniform in x/z (`uniform`: pillars).
        static bool Piece(string path, Transform parent, Vector3 pos, float top, float height, Vector3 size, float yaw, bool uniform = false)
        {
            var go = Make(path, parent); if (!go) return false;
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0, yaw, 0)); go.transform.localScale = Vector3.one;
            var b = BoundsOf(go);
            // size.x / size.z are the wanted extents along world x / z after the yaw
            float sx = size.x / Mathf.Max(0.01f, b.size.x), sz = size.z / Mathf.Max(0.01f, b.size.z), sy = Mathf.Abs(height) / Mathf.Max(0.01f, b.size.y);
            if (uniform) sx = sz = Mathf.Min(sx, sz);
            go.transform.localScale = new Vector3(sx, sy, sz);
            b = BoundsOf(go);
            go.transform.position += new Vector3(pos.x - b.center.x, top - b.max.y, pos.z - b.center.z);
            return true;
        }

        // Centred at `centre`, uniform-ish scale, tilted about x by `pitch`.
        static bool PieceTilted(string path, Transform parent, Vector3 centre, Vector3 scale, float pitch)
        {
            var go = Make(path, parent); if (!go) return false;
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(pitch, 0, 0) * Quaternion.Euler(0, 90f, 0)); go.transform.localScale = scale;
            var b = BoundsOf(go);
            go.transform.position += centre - b.center;
            return true;
        }

        // Centred in x/z on `at`, its lowest point at at.y.
        static GameObject Place(string path, Transform parent, Vector3 at, float yaw, Vector3 scale)
        {
            var go = Make(path, parent); if (!go) return null;
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0, yaw, 0)); go.transform.localScale = scale;
            var b = BoundsOf(go);
            go.transform.position += new Vector3(at.x - b.center.x, at.y - b.min.y, at.z - b.center.z);
            return go;
        }
    }
}
