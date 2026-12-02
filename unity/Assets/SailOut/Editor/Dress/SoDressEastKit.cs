// Shared helpers of the east-half dressing files (SoDressGate2, SoDressForecourt, SoDressPodium, SoDressSkyline; plan 2026-12-02 C-4, C-5,
// C-7, C-11). Pieces are placed like SoDressGround.Put does: bounds centred on (x, z), lowest point at y, no scripts or LODs. Colliders go
// unless `solid` is asked for; a solid piece is only ever placed off the walkable lanes (a 4 m mech walks the whole spine).
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SailOut.EditorTools
{
    public static class SoDressEastKit
    {
        public const string NC = "Assets/_DLNK/Neon City/[Prefabs]/City Builder/";
        public const string Deco = NC + "2_Deco/Street Deco/";
        public const string Prem = NC + "1_Premade/";
        public const string Lamp = NC + "2_Deco/Lighting/Lighting_Deco002b_lgt.prefab";          // 5.7 m pole, arm 1.6 m, spot light at 5.4 m
        public const string LampTall = NC + "2_Deco/Lighting/Lighting_Deco002_lgt.prefab";        // 5.7 m pole, arm 2.8 m
        public const string Fence5 = NC + "2_Deco/Building Deco/Fence/Elegant/FenceElegant00_x5.prefab";
        public const string Fence25 = NC + "2_Deco/Building Deco/Fence/Elegant/FenceElegant00_x2.5.prefab";
        public const string Post = NC + "2_Deco/Building Deco/Fence/Elegant/FenceElegant00_Poste.prefab";
        public const string Garden2 = Deco + "Sidewalk/GardenPit/GardenPit_premade02.prefab";
        public const string Garden1 = Deco + "Sidewalk/GardenPit/GardenPit_premade00.prefab";
        public const string Bollard = Deco + "Street Furniture/Streetdeco00.prefab";
        public const string Kerb = Deco + "Sidewalk/Curb/CurbLow00.prefab";
        public const string Walk5 = Deco + "Sidewalk/Sidewalk Base/CityTerrain_Sidewalk_5.prefab";
        public const string HoloA = Deco + "Street Ads/Hologram/Ad_Holo01 Variant.prefab";
        public const string HoloB = Deco + "Street Ads/Hologram/Ad_Holo02 Variant.prefab";
        public const string HoloC = Deco + "Street Ads/Hologram/Ad_Holo03 Variant.prefab";
        public const string Beacon = NC + "2_Deco/Lighting/Lighting_Deco003b Variant.prefab";   // red spot, 0.5 m
        public const string Search = NC + "2_Deco/Lighting/Deco/StreetFocusLarge00 Variant.prefab";   // searchlight with a 92 m beam mesh

        public static Transform Holder(Transform root, string name)
        {
            var old = root.Find(name); if (old) Object.DestroyImmediate(old.gameObject);
            var h = new GameObject(name).transform; h.SetParent(root); return h;
        }

        public static Bounds BoundsOf(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b;
        }

        // Places `path`; returns null when the prefab is missing. `solid` keeps the colliders (never over a lane).
        public static GameObject Put(string path, Transform parent, float x, float z, float y, float yaw, Vector3? scale = null, bool solid = false, float minKeepY = -1000f)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(path); if (!pf) { Debug.LogWarning("[SailOut] dress: missing " + path); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, parent);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            if (!solid) foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (var m in go.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(m);
            foreach (var l in go.GetComponentsInChildren<LODGroup>(true)) Object.DestroyImmediate(l);
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0, yaw, 0));
            if (scale.HasValue) go.transform.localScale = scale.Value;
            var b = BoundsOf(go);
            if (b.size == Vector3.zero) { Object.DestroyImmediate(go); return null; }
            go.transform.position = new Vector3(x - b.center.x, y - b.min.y, z - b.center.z);
            foreach (var t in go.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
            return go;
        }

        // Drops every renderer (and collider) whose top is under `y`: the part of an UnderWall that would sit inside the ground.
        public static int CutBelow(GameObject go, float y)
        {
            int n = 0;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true).ToArray())
                if (r && r.bounds.max.y < y) { var c = r.GetComponent<Collider>(); if (c) Object.DestroyImmediate(c); Object.DestroyImmediate(r.gameObject); n++; }
            return n;
        }

        // A street lamp: the kit pole with its spot light, turned so the arm reaches `towardX, towardZ`; the light is tinted and kept small.
        public static GameObject LampAt(Transform parent, float x, float z, float y, float towardX, float towardZ, Color color, float range = 16f, float intensity = 14f, string path = Lamp)
        {
            float yaw = Mathf.Atan2(towardX - x, towardZ - z) * Mathf.Rad2Deg;
            var go = Put(path, parent, x, z, y, yaw); if (!go) return null;
            foreach (var l in go.GetComponentsInChildren<Light>(true)) { l.color = color; l.range = range; l.intensity = intensity; l.shadows = LightShadows.None; l.spotAngle = Mathf.Max(l.spotAngle, 110f); }
            return go;
        }

        // A free light (a point, no shadows) on a holder, for a set piece's own pool.
        public static Light PointAt(Transform parent, string name, Vector3 at, Color color, float range, float intensity)
        {
            var g = new GameObject(name).transform; g.SetParent(parent); g.position = at;
            var l = g.gameObject.AddComponent<Light>(); l.type = LightType.Point; l.color = color; l.range = range; l.intensity = intensity; l.shadows = LightShadows.None;
            return l;
        }

        // free = nothing taller than 0.4 m over the street top at (x, z) (a wall, a prop, a lane obstacle)
        public static bool Free(PhysicsScene ps, float x, float z, float top) =>
            !ps.Raycast(new Vector3(x, top + 5f, z), Vector3.down, out var h, 6f, ~0, QueryTriggerInteraction.Ignore) || h.point.y < top + 0.4f;
    }
}
