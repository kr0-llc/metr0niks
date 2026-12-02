// SailOut Gateway 1, the slum gate and transit hub (plan 2026-12-02-sailout-level-cohesion, task C-3). Runs inside M5 before Slim().
// The link road (centre z 5, x 69..) is where the run leaves Krew turf: a State checkpoint frame over the road, two floods, a red
// beacon, two State screens (ASSET-107 materials, the set the level already wires), a sign naming both sides; and the seam lots
// round it take a closed metro kiosk (stairs shut, nothing underground), a bus stop, food stalls and plain blocks.
// The mech is 8.6 m tall: nothing hangs lower than 9.5 m over the road, and no collider stands within 2.5 m of a lane.
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SailOut.EditorTools
{
    public static class SoDressGate1
    {
        const string NC = "Assets/_DLNK/Neon City/[Prefabs]/City Builder/";
        const string Deco = NC + "2_Deco/Street Deco/";
        const string AdMats = SoSceneBuilder.Root + "/Ads/Materials/";
        public const float GateX = 76f, RoadZ0 = 0f, RoadZ1 = 10f, StreetY = -1f;

        public static void Run(Transform root)
        {
            var old = root.Find("Gate 1 dress"); if (old) Object.DestroyImmediate(old.gameObject);
            var g = new GameObject("Gate 1 dress").transform; g.SetParent(root);
            Physics.SyncTransforms();
            var ps = root.gameObject.scene.GetPhysicsScene();
            Frame(g);
            Hub(g, ps);
            // plain blocks on the seam lots left over (the north file's lot filler: same rules, a lower skyline here)
            var roads = SoDressNorth.LaneLines(root);
            int n = SoDressNorth.FillZone(g, ps, roads, new HashSet<(int, int)>(), new System.Random(2031), new Rect(64, -64, 40, 136), 1f, 0f, true);
            n += SoDressNorth.EnsureFrontage(g, ps, roads, new[] { new Vector2(69f, 5f), new Vector2(100f, 5f) }, v => true, new System.Random(2032));
            Debug.Log($"[SailOut] SoDressGate1: gate frame, hub props and {n} seam blocks");
        }

        static Material Mat(string name, Color c, bool unlit)
        {
            string path = $"{SoSceneBuilder.Root}/Materials/G1_{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit")) { name = "G1_" + name }; AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", c); if (!unlit && m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.25f);
            EditorUtility.SetDirty(m); return m;
        }

        // A kit prefab placed with its bounds centred on (x, z) and its lowest point at y; scripts, LODs and lights stripped, colliders stripped
        // unless `solid` (then one world box collider replaces them, so a kiosk or a post is not walked through).
        static GameObject Put(string path, Transform parent, float x, float z, float y, float yaw, Vector3? scale = null, bool solid = false)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(path); if (!pf) { Debug.LogWarning("[SailOut] SoDressGate1: missing " + path); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, parent);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (var m in go.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(m);
            foreach (var l in go.GetComponentsInChildren<LODGroup>(true)) Object.DestroyImmediate(l);
            foreach (var l in go.GetComponentsInChildren<Light>(true)) Object.DestroyImmediate(l);
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0, yaw, 0));
            if (scale.HasValue) go.transform.localScale = scale.Value;
            var rs = go.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) { Object.DestroyImmediate(go); return null; }
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            go.transform.position = new Vector3(x - b.center.x, y - b.min.y, z - b.center.z);
            foreach (var t in go.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
            if (solid)
            {
                rs = go.GetComponentsInChildren<Renderer>(); b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                var col = new GameObject("Solid collider"); col.transform.SetParent(parent); col.transform.position = b.center; col.isStatic = true;
                col.AddComponent<BoxCollider>().size = b.size;
            }
            return go;
        }

        static GameObject Prim(Transform parent, PrimitiveType t, string name, Vector3 pos, Vector3 scale, Material mat, bool collider = false)
        {
            var o = GameObject.CreatePrimitive(t); o.name = name; o.transform.SetParent(parent, false);
            o.transform.position = pos; o.transform.localScale = scale; o.isStatic = true;
            if (mat) o.GetComponent<Renderer>().sharedMaterial = mat;
            if (!collider) Object.DestroyImmediate(o.GetComponent<Collider>());
            return o;
        }

        static Light Lamp(Transform parent, string name, Vector3 pos, LightType type, Color c, float range, float intensity, Vector3? aimAt = null, float angle = 80f)
        {
            var l = new GameObject(name).AddComponent<Light>(); l.transform.SetParent(parent, false); l.transform.position = pos;
            l.type = type; l.color = c; l.range = range; l.intensity = intensity; l.shadows = LightShadows.None;
            if (type == LightType.Spot) { l.spotAngle = angle; l.transform.rotation = Quaternion.LookRotation((aimAt.Value - pos).normalized); }
            return l;
        }

        // The checkpoint frame over the link road: two truss posts outside the road's edges, a top rail and a low rail, two State screens
        // between them facing the slums, a sign on top naming both sides, two floods aimed at the road and a red beacon.
        static void Frame(Transform g)
        {
            float x = GateX, zc = (RoadZ0 + RoadZ1) / 2f, y0 = StreetY;
            var steel = Mat("Steel", new Color(0.12f, 0.13f, 0.16f), false);
            var red = Mat("GovRed", new Color(0.85f, 0.08f, 0.1f), true);
            var white = Mat("FloodWhite", new Color(0.9f, 0.95f, 1f), true);
            string post = Deco + "Beams/BeamStructure00.prefab", rail = Deco + "Beams/BeamStructure02.prefab";
            float postZ = 2.8f;                                    // post centre this far outside the road edge: its 3 m footprint stays 1 m clear of it
            foreach (float s in new[] { -1f, 1f })
                Put(post, g, x, zc + s * (5f + postZ), y0, 0, new Vector3(0.75f, 1.45f, 0.75f), true);   // 14 m posts
            float span = 2 * (5f + postZ) + 1f;
            // rails, scaled long (the prefab's long axis is x; turned to run along z)
            Put(rail, g, x, zc, y0 + 9.6f, 90, new Vector3(span / 4.7f, 0.6f, 4f));     // low rail: bottom 9.6 m over the road
            Put(rail, g, x, zc, y0 + 13.0f, 90, new Vector3(span / 4.7f, 1.2f, 6f));    // top rail
            // two State screens (ASSET-107 Wide set), facing west, hung between the rails
            var smile = AssetDatabase.LoadAssetAtPath<Material>(AdMats + "ASSET-107-w-state-smile.mat");
            var hands = AssetDatabase.LoadAssetAtPath<Material>(AdMats + "ASSET-107-w-state-hands.mat");
            Prim(g, PrimitiveType.Cube, "Screen backing", new Vector3(x + 0.35f, y0 + 11.4f, zc), new Vector3(0.3f, 3.3f, 11.2f), steel);
            for (int k = 0; k < 2; k++)
            {
                var q = Prim(g, PrimitiveType.Quad, "State screen " + (k + 1), new Vector3(x - 0.05f, y0 + 11.4f, zc + (k == 0 ? -2.65f : 2.65f)), new Vector3(5.2f, 2.6f, 1f), k == 0 ? smile : hands);
                q.transform.rotation = Quaternion.Euler(0, 90, 0);   // the quad's face looks along -z; yaw 90 turns it to face west, toward the approach
                // the east face of the backing was a blank black slab: the same picture on a second quad facing east (visual critic r2, N4)
                var qe = Prim(g, PrimitiveType.Quad, "State screen " + (k + 1) + " east", new Vector3(x + 0.75f, y0 + 11.4f, zc + (k == 0 ? -2.65f : 2.65f)), new Vector3(5.2f, 2.6f, 1f), k == 0 ? smile : hands);
                qe.transform.rotation = Quaternion.Euler(0, 270, 0);
            }
            // sign board above the top rail, text on both faces
            Prim(g, PrimitiveType.Cube, "Sign board", new Vector3(x, y0 + 15.2f, zc), new Vector3(0.5f, 2.5f, 12.5f), steel);
            foreach (float side in new[] { -1f, 1f })
            {
                var tgo = new GameObject(side < 0 ? "Sign text west" : "Sign text east"); tgo.transform.SetParent(g, false);
                tgo.transform.position = new Vector3(x + side * 0.32f, y0 + 15.2f, zc);
                tgo.transform.rotation = Quaternion.Euler(0, side < 0 ? 90 : 270, 0);   // a TextMesh reads from the -forward side: forward +x puts the west face's text toward a viewer coming from the slums
                var tm = tgo.AddComponent<TextMesh>(); var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                tm.font = font; tm.richText = true; tm.fontStyle = FontStyle.Bold; tm.fontSize = 64; tm.characterSize = 0.115f;
                tm.text = side < 0 ? "STATE CHECKPOINT 1\n<color=#ffd24a>LOW TOWN</color>  <  |  >  THE AVENUE" : "STATE CHECKPOINT 1\n<color=#ffd24a>THE AVENUE</color>  <  |  >  LOW TOWN";
                tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.color = new Color(0.92f, 0.95f, 1f);
                tgo.GetComponent<MeshRenderer>().sharedMaterial = font.material;
                SoDressGround.DepthTestSign(tgo);
            }
            // beacon on top, floods on the posts aimed down at the road (cold white), a red state edge along the top rail
            Prim(g, PrimitiveType.Sphere, "Beacon", new Vector3(x, y0 + 16.9f, zc), Vector3.one * 1.1f, red);
            Lamp(g, "Beacon light", new Vector3(x, y0 + 17.4f, zc), LightType.Point, new Color(1f, 0.12f, 0.1f), 22f, 14f);
            Prim(g, PrimitiveType.Cube, "Red edge", new Vector3(x - 0.5f, y0 + 12.45f, zc), new Vector3(0.12f, 0.16f, span - 0.5f), red);
            foreach (float s in new[] { -1f, 1f })
            {
                var at = new Vector3(x - 0.9f, y0 + 11.2f, zc + s * (5f + postZ - 1.6f));
                Prim(g, PrimitiveType.Cube, "Flood fixture", at, new Vector3(0.5f, 0.5f, 1.0f), white);
                Lamp(g, "Gate flood", at, LightType.Spot, new Color(0.85f, 0.9f, 1f), 30f, 90f, new Vector3(x - 4f, y0, zc), 95f);
            }
            // a white flood pool under the screens' faces so the approach from the west reads lit
            Lamp(g, "Gate west pool", new Vector3(x - 8f, y0 + 9f, zc), LightType.Point, new Color(0.85f, 0.9f, 1f), 24f, 10f);
        }

        // The hub round the gate: a closed metro kiosk, a bus stop and food stalls on the sidewalk strips outside the road's edge lines.
        // z >= 12.5 (north) or <= -2.5 (south): the lane centres are 2.5 and 7.5, the mech is 3.6 m wide.
        static void Hub(Transform g, PhysicsScene ps)
        {
            var steel = Mat("Steel", new Color(0.12f, 0.13f, 0.16f), false);
            var red = Mat("GovRed", new Color(0.85f, 0.08f, 0.1f), true);
            var warn = Mat("Hazard", new Color(1f, 0.8f, 0.1f), true);
            float gy = StreetY;
            // closed metro kiosk: the elevator cap housing as the stair shell, a roll shutter across its front, a CLOSED sign
            float kx = 86f, kz = 15.5f;
            var kiosk = Put(Deco + "Street Elements/ElevatorCap00b.prefab", g, kx, kz, gy, 0, null, true);
            if (kiosk != null)
            {
                kiosk.name = "Closed metro kiosk";
                Prim(g, PrimitiveType.Cube, "Kiosk shutter", new Vector3(kx, gy + 1.5f, kz - 2.45f), new Vector3(3.6f, 3.0f, 0.2f), steel);
                for (int i = 0; i < 5; i++) Prim(g, PrimitiveType.Cube, "Shutter slat", new Vector3(kx, gy + 0.5f + i * 0.55f, kz - 2.57f), new Vector3(3.4f, 0.05f, 0.05f), warn);
                var tgo = new GameObject("Kiosk text"); tgo.transform.SetParent(g, false);
                tgo.transform.position = new Vector3(kx, gy + 4.4f, kz - 2.6f); tgo.transform.rotation = Quaternion.Euler(0, 0, 0);
                var tm = tgo.AddComponent<TextMesh>(); var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                tm.font = font; tm.richText = true; tm.fontStyle = FontStyle.Bold; tm.fontSize = 64; tm.characterSize = 0.07f; tm.text = "METRO  <color=#ff3030>CLOSED</color>";
                tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.color = new Color(0.92f, 0.95f, 1f);
                tgo.GetComponent<MeshRenderer>().sharedMaterial = font.material;
                SoDressGround.DepthTestSign(tgo);
                Lamp(g, "Kiosk lamp", new Vector3(kx, gy + 6f, kz - 4f), LightType.Point, new Color(1f, 0.6f, 0.25f), 14f, 5f);
            }
            // bus stop (south side, facing the road), food stalls either side of the road further east
            Put(Deco + "Street Elements/BusStop00.prefab", g, 70f, -4.4f, gy, 0, null, true);
            Put(Deco + "Street Elements/Fastfood_street00.prefab", g, 94f, 13.5f, gy, 0, null, true);
            Put(Deco + "Street Elements/Fastfood_street01 Variant.prefab", g, 98f, 13.5f, gy, 0, null, true);
            Put(Deco + "Street Elements/Fastfood_street00.prefab", g, 84f, -3.8f, gy, 180, null, true);
            Put(Deco + "Street Elements/ElevatorCap00c.prefab", g, 80f, -4.2f, gy, 0, null, true);
            Lamp(g, "Stall lamp", new Vector3(96f, gy + 5.5f, 11f), LightType.Point, new Color(1f, 0.6f, 0.25f), 14f, 5f);
            Lamp(g, "Bus stop lamp", new Vector3(70f, gy + 5.5f, -1f), LightType.Point, new Color(1f, 0.6f, 0.25f), 14f, 5f);
        }

        [MenuItem("Metr0niks/SailOut/Dress Gate 1 (C-3)")]
        static void RunMenu()
        {
            var sc = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(SoRebuild.M1Path, UnityEditor.SceneManagement.OpenSceneMode.Single);
            Run(sc.GetRootGameObjects().First(g => g.name == "Undercity (rebuild)").transform);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(sc);
        }
    }
}
