// SailOut: the Undercity rebuilt section by section from the Neon demo scenes (plan: design/plans/2026-11-30-sailout-undercity-rebuild.md).
// A section is a subtree of a demo scene, lifted whole as its artist built it: saved as a prefab under Levels/Sections/ with the demo's
// baked lightmaps (SoBakedLight), its demo cameras and old-Input scripts switched off, and no static batching. The level scene places
// sections and carries the demo's sky, fog and ambient. Kit assets only.
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace SailOut.EditorTools
{
    public static class SoRebuild
    {
        const string Demos = "Assets/_DLNK/Neon City/Scene/";
        const string SectionDir = SoSceneBuilder.LevelDir + "/Sections";
        public const string M1Path = SoSceneBuilder.LevelDir + "/UndercityRebuild.unity";

        public sealed class Look { public bool Fog; public FogMode Mode; public Color FogColor; public float Density, Start, End; public Material Sky; public AmbientMode Amb; public Color AmbSky, AmbEq, AmbGround; public float AmbI; public float ReflI; }

        // One subtree of a demo scene as a prefab with its lightmaps. Returns the prefab and the demo's look.
        public static (GameObject prefab, Look look) Section(string scene, string subtree, string name) => Section(scene, new[] { subtree }, name, default, null, null);

        // Several subtrees of one demo scene as one section. `clip` (in the demo's coordinates) drops the direct children of the
        // `clipped` subtrees whose bounds centre falls outside it: the demos hang ads and props a long way off.
        public static (GameObject prefab, Look look) Section(string scene, string[] subtrees, string name, Rect clip, string[] clipped, System.Action<GameObject> prep = null, string[] extraHolders = null)
        {
            if (!AssetDatabase.IsValidFolder(SectionDir)) AssetDatabase.CreateFolder(SoSceneBuilder.LevelDir, "Sections");
            var sc = EditorSceneManager.OpenScene(Demos + scene + ".unity", OpenSceneMode.Single);
            var look = new Look
            {
                Fog = RenderSettings.fog, Mode = RenderSettings.fogMode, FogColor = RenderSettings.fogColor, Density = RenderSettings.fogDensity,
                Start = RenderSettings.fogStartDistance, End = RenderSettings.fogEndDistance, Sky = RenderSettings.skybox, Amb = RenderSettings.ambientMode,
                AmbSky = RenderSettings.ambientSkyColor, AmbEq = RenderSettings.ambientEquatorColor, AmbGround = RenderSettings.ambientGroundColor,
                AmbI = RenderSettings.ambientIntensity, ReflI = RenderSettings.reflectionIntensity,
            };
            var all = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToList();
            GameObject go;
            if (subtrees.Length == 1) go = all.First(x => x.name == subtrees[0]).gameObject;
            else
            {
                go = new GameObject(name);
                foreach (var st in subtrees)
                {
                    var t = all.FirstOrDefault(x => x && x.name == st);
                    if (!t) { Debug.LogWarning($"[SailOut] {scene}: no {st}"); continue; }
                    if (clipped != null && clipped.Contains(st))
                        foreach (Transform c in t.Cast<Transform>().ToArray())
                        {
                            var rs = c.GetComponentsInChildren<Renderer>(true);
                            if (rs.Length == 0) continue;
                            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                            if (!clip.Contains(new Vector2(b.center.x, b.center.z))) Object.DestroyImmediate(c.gameObject);
                        }
                    t.SetParent(go.transform, true);
                }
            }
            // The demos' 2021 bakes do not load in Unity 6 (no lightmaps come with the scene), so a section is lit in real time and
            // keeps static batching. If a demo ever brings lightmaps, SoBakedLight carries them over (and batching is dropped for it).
            var maps = LightmapSettings.lightmaps;
            if (maps != null && maps.Length > 0)
            {
                var bl = go.AddComponent<SoBakedLight>();
                bl.Color = maps.Select(m => m.lightmapColor).ToArray();
                bl.Dir = maps.Select(m => m.lightmapDir).ToArray();
                bl.Mask = maps.Select(m => m.shadowMask).ToArray();
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                {
                    if (r is ParticleSystemRenderer || r is LineRenderer || r is TrailRenderer) continue;
                    bl.Renderers.Add(r); bl.Index.Add(r.lightmapIndex); bl.ScaleOffset.Add(r.lightmapScaleOffset);
                }
                foreach (var x in go.GetComponentsInChildren<Transform>(true))
                    GameObjectUtility.SetStaticEditorFlags(x.gameObject, GameObjectUtility.GetStaticEditorFlags(x.gameObject) & ~StaticEditorFlags.BatchingStatic);
            }
            foreach (var c in go.GetComponentsInChildren<Camera>(true)) c.gameObject.SetActive(false);
            foreach (var a in go.GetComponentsInChildren<AudioListener>(true)) a.enabled = false;
            foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>(true))
            {
                var s = mb ? MonoScript.FromMonoBehaviour(mb) : null;
                if (s && s.text.Contains("Input.")) mb.enabled = false;
                // the TopDown Wizard's zone triggers hide and show renderers that the merge below replaces
                if (mb && (mb.GetType().Name.StartsWith("TDZone") || mb.GetType().Name == "TDScene")) mb.enabled = false;
            }
            prep?.Invoke(go);
            // Props whose floor was not lifted (they stood on a demo root left behind) float: with the other roots off, any small
            // street prop with nothing solid within 1.2 m under it goes (visual critic 2026-11-30)
            foreach (var r in sc.GetRootGameObjects()) if (r != go && !go.transform.IsChildOf(r.transform)) r.SetActive(false);
            Physics.SyncTransforms();
            int dropped = 0;
            foreach (var holder in go.GetComponentsInChildren<Transform>(true).Where(t => t.name == "DECO_StreetDeco" || t.name == "DECO_Vegetation" || t.name == "DECO_ADS Deco" || (extraHolders != null && extraHolders.Contains(t.name))).ToArray())
                foreach (Transform prop in holder.Cast<Transform>().ToArray())
                {
                    var cs = prop.GetComponentsInChildren<Collider>(true); if (cs.Length == 0) continue;
                    var b = cs[0].bounds; foreach (var c in cs) b.Encapsulate(c.bounds);
                    if (b.size.magnitude > 8f) continue;   // big ad structures hang on purpose
                    var own = new HashSet<Collider>(cs);
                    var hits = Physics.RaycastAll(new Vector3(b.center.x, b.min.y + 0.05f, b.center.z), Vector3.down, 1.2f);
                    if (!hits.Any(h => !own.Contains(h.collider))) { Object.DestroyImmediate(prop.gameObject); dropped++; }
                }
            if (dropped > 0) Debug.Log($"[SailOut] section {name}: {dropped} floating props dropped");
            int cleared = ClearOverhead(go, new[] { "DECO_StreetDeco", "Street Deco", "DECO_ADS Deco" });
            if (cleared > 0) Debug.Log($"[SailOut] section {name}: {cleared} overhead props lifted or trimmed for the mech");
            int merged = Merge(go, name);
            Debug.Log($"[SailOut] section {name}: {merged} renderers merged");
            string path = $"{SectionDir}/{name}.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            return (prefab, look);
        }

        // Bell-E's controller stands 3.84 m with a 0.52 m step-up probe and a 0.1 m skin, so a street prop's board, bar or arm lower than
        // about 4.7 m over the street stops it (kr0 2026-11-30: the slums billboard at (1.2, -15.7), RoadSign04's board bottom at 4.2 m). A
        // pole-like prop (thin where it meets the ground) is lifted until its lowest overhead part clears, its base staying buried; a prop
        // with no base on the street just loses the colliders that hang in the band (bullets pass a hanging board, nothing else changes).
        // A solid body (kiosk, bin, shop front) is left alone: it blocks at ground level anyway. Demo coordinates, street at y 0.
        static int ClearOverhead(GameObject go, string[] holders)
        {
            const float lo = 3.0f, hi = 4.7f;
            int n = 0;
            foreach (var holder in go.GetComponentsInChildren<Transform>(true).Where(t => holders.Contains(t.name)).ToArray())
                foreach (Transform prop in holder.Cast<Transform>().ToArray())
                {
                    var cs = prop.GetComponentsInChildren<Collider>(true).Where(c => c.enabled && !c.isTrigger).ToArray();
                    if (cs.Length == 0) continue;
                    var verts = cs.SelectMany(ColliderVerts).ToList();
                    var band = verts.Where(v => v.y >= lo && v.y < hi).Select(v => v.y).ToList();
                    if (band.Count == 0) continue;
                    var low = verts.Where(v => v.y < 1.2f).ToList();
                    if (low.Count == 0)
                    {
                        foreach (var c in cs) if (c.bounds.min.y >= lo && c.bounds.min.y < hi) { c.enabled = false; n++; }
                        continue;
                    }
                    float ex = low.Max(v => v.x) - low.Min(v => v.x), ez = low.Max(v => v.z) - low.Min(v => v.z);
                    if (Mathf.Max(ex, ez) > 1.2f) continue;   // a solid body
                    float lift = hi - band.Min();
                    if (lift <= 0f || lift > 1.2f || verts.Min(v => v.y) + lift > 0.05f)
                    {
                        foreach (var c in cs) if (c.bounds.min.y >= lo && c.bounds.min.y < hi) { c.enabled = false; n++; }
                        continue;
                    }
                    prop.position += Vector3.up * lift; n++;
                }
            Physics.SyncTransforms();
            return n;
        }

        static IEnumerable<Vector3> ColliderVerts(Collider c)
        {
            if (c is MeshCollider mc && mc.sharedMesh)
            {
                var m = c.transform.localToWorldMatrix;
                foreach (var v in mc.sharedMesh.vertices) yield return m.MultiplyPoint3x4(v);
            }
            else
            {
                var b = c.bounds;
                for (int i = 0; i < 8; i++) yield return new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
            }
        }

        // The street cell nearest `near` with open sky over it (a ray from 400 m lands under 1.5 m).
        public static Vector3 OpenStreet(UnityEngine.SceneManagement.Scene scene, Vector3 near)
        {
            Physics.SyncTransforms();
            var ps = scene.GetPhysicsScene();
            for (int r = 0; r < 80; r += 2)
                for (int a = 0; a < 16; a++)
                {
                    float ang = a * Mathf.PI / 8f;
                    var p = near + new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * r;
                    if (ps.Raycast(new Vector3(p.x, 400f, p.z), Vector3.down, out var h, 800f) && h.point.y < 1.5f && h.point.y > -2f)
                        return h.point + Vector3.up * 0.2f;
                }
            return near;
        }

        // The heading with the most open street ahead at eye height (16 directions, rays 3 m up).
        public static float OpenYaw(UnityEngine.SceneManagement.Scene scene, Vector3 at)
        {
            var ps = scene.GetPhysicsScene(); float best = 0, bestYaw = 0;
            for (int a = 0; a < 16; a++)
            {
                float yaw = a * 22.5f; var dir = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                float d = ps.Raycast(at + Vector3.up * 3f, dir, out var h, 300f) ? h.distance : 300f;
                if (d > best) { best = d; bestYaw = yaw; }
            }
            return bestYaw;
        }

        public static void Apply(Look l)
        {
            RenderSettings.fog = l.Fog; RenderSettings.fogMode = l.Mode; RenderSettings.fogColor = l.FogColor; RenderSettings.fogDensity = l.Density;
            RenderSettings.fogStartDistance = l.Start; RenderSettings.fogEndDistance = l.End; RenderSettings.skybox = l.Sky; RenderSettings.ambientMode = l.Amb;
            RenderSettings.ambientSkyColor = l.AmbSky; RenderSettings.ambientEquatorColor = l.AmbEq; RenderSettings.ambientGroundColor = l.AmbGround;
            RenderSettings.ambientIntensity = l.AmbI; RenderSettings.reflectionIntensity = l.ReflI;
        }

        // M1, the slums: Neon City demo 2's Low Town with its High Town skyline round it.
        [MenuItem("Metr0niks/SailOut/Rebuild M1 Slums")]
        public static SoLevel M1()
        {
            var low = Section("NeonScene01", "Low Town", "M1_LowTown");
            // High Town's far fake towers that stand on the island or its road: the player ends up inside them
            var island = new Rect(-90, -75, 170, 170);
            var high = Section("NeonScene01", new[] { "High Town" }, "M1_HighTown", default, null, go =>
            {
                foreach (var far in go.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("FarFakeBuildings")).ToArray())
                    foreach (Transform c in far.Cast<Transform>().ToArray())
                    {
                        var rs = c.GetComponentsInChildren<Renderer>(true); if (rs.Length == 0) continue;
                        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                        if (island.Overlaps(new Rect(b.min.x, b.min.z, b.size.x, b.size.z))) Object.DestroyImmediate(c.gameObject);
                    }
            });
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Apply(low.look);
            RenderSettings.ambientIntensity = 1f;   // the demo's 2 was tuned for its (lost) bake: at 2 the street reads as dusk, not night
            var root = new GameObject("Undercity (rebuild)");
            var slums = new GameObject("1 Slums").transform; slums.SetParent(root.transform);
            PrefabUtility.InstantiatePrefab(low.prefab, slums);
            PrefabUtility.InstantiatePrefab(high.prefab, slums);
            var spawn = new GameObject("SailOut Spawn");
            var sp = OpenStreet(scene, new Vector3(-10f, 0f, -40f));
            spawn.transform.SetPositionAndRotation(sp, Quaternion.Euler(0, OpenYaw(scene, sp), 0));   // face down the longest open street
            // Low Town is an island (x -66..54, z -50..70, streets at -1 m): a two-lane ring road round it and a kit ground beyond,
            // so the district has an edge to drive and nothing falls into the void.
            var ring = new Rect(-76, -60, 140, 140);
            RingRoad(root.transform, ring, -1f);
            Ground(root.transform, ring, -1.05f, 30f);   // just past the road; M2 joins the next section here
            // the skyline stands on something: a dark city floor far past the districts (one plane, no collider gaps under towers)
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane); floor.name = "City floor"; floor.transform.SetParent(root.transform);
            floor.transform.position = new Vector3(80f, -1.2f, 10f); floor.transform.localScale = new Vector3(80f, 1f, 80f);
            var fm = AssetDatabase.LoadAssetAtPath<Material>(SoSceneBuilder.Root + "/Materials/SoCityFloor.mat");
            if (!fm) { fm = new Material(Shader.Find("Universal Render Pipeline/Lit")); fm.SetColor("_BaseColor", new Color(0.035f, 0.035f, 0.05f)); fm.SetFloat("_Smoothness", 0.55f); AssetDatabase.CreateAsset(fm, SoSceneBuilder.Root + "/Materials/SoCityFloor.mat"); }
            floor.GetComponent<Renderer>().sharedMaterial = fm; floor.isStatic = true;
            int lanes = Traffic(scene, root.transform, new Rect(-75, -95, 140, 170));
            RingTraffic(root.GetComponentInChildren<SoTraffic>(), ring, -1f);
            Debug.Log($"[SailOut] M1 traffic: {lanes} lanes");
            EditorSceneManager.SaveScene(scene, M1Path);
            return new SoLevel { Name = "Undercity rebuild", Scene = M1Path, Note = "M1 slums: Neon City demo Low Town and High Town, lifted whole" };
        }

        public const string M2Note = "M1 slums, M2 avenue (Neon High City's streets) and M3 megablock row (Neon Buildings), west to east";

        // M2, the avenue: Neon High City's street grid (its streets, street-high fronts, bridge, decks, lights, plants and the ads its
        // artist hung over them), lifted whole and set east of the slums with its roads at the slums' street level. The kit ground
        // runs on under it and across the seam, a kit road joins the slums' ring road to it, and its streets get traffic.
        [MenuItem("Metr0niks/SailOut/Rebuild M2 Avenue")]
        public static SoLevel M2()
        {
            M1();
            var av = Section("Neon High City", new[]
            {
                "NEON CITY", "ENV_Streets", "ENV_StreetHigh", "ENV_BridgePlatform", "ENV_PlatformLow",
                "StreetPlatformBridge01", "StreetPlatformBridge02", "StreetPlatformBridge03", "StreetPlatformBridge04",
                "StreetPlatformBridge04 (1)", "StreetPlatformBridge04 (2)", "StreetPlatformBridge03 (1)", "StreetPlatformBridge02 (1)",
                "HighPlatform_LargeBridge01",
                "DECO_StreetDeco", "DECO_StreetLights", "DECO_Grafitti", "DECO_Vegetation", "DECO_StreetDecals", "DECO_ADS Deco",
            }, "M2_Avenue", new Rect(-50, -65, 145, 195), new[] { "DECO_ADS Deco", "DECO_StreetDeco", "DECO_Vegetation" });
            var scene = EditorSceneManager.OpenScene(M1Path, OpenSceneMode.Single);
            var root = scene.GetRootGameObjects().First(g => g.name == "Undercity (rebuild)").transform;
            var avenue = new GameObject("2 Avenue").transform; avenue.SetParent(root);
            avenue.position = AvenueAt;
            PrefabUtility.InstantiatePrefab(av.prefab, avenue);
            // the kit ground under the whole avenue and across the 26 m seam from the slums' ground
            var area = new Rect(AvenueAt.x - 50, AvenueAt.z - 65, 145, 195);
            Fill(root, "Ground (avenue)", new Rect(94, area.yMin, area.xMax - 94, area.height), -1.05f);
            // a two-lane kit road from the slums' ring road (east side, x 64) straight into the avenue's grid
            var link = new GameObject("Link road").transform; link.SetParent(root);
            for (float x = 69; x < AvenueAt.x - 44; x += 5)
            { Fit(Road + "StreetRoad00.prefab", link, x, 10f - 2.5f, -1f, 0); Fit(Road + "StreetRoad01.prefab", link, x, 10f + 2.5f, -1f, 180); }
            foreach (var t in link.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
            int lanes = Traffic(scene, avenue, area);
            var tr = avenue.GetComponentInChildren<SoTraffic>();
            if (tr)
            {
                tr.Lanes.Add(new SoTraffic.Lane { From = new Vector3(64, -0.9f, 7.5f), To = new Vector3(AvenueAt.x - 44, -0.9f, 7.5f), Speed = 10, Cars = 2 });
                tr.Lanes.Add(new SoTraffic.Lane { From = new Vector3(AvenueAt.x - 44, -0.9f, 12.5f), To = new Vector3(64, -0.9f, 12.5f), Speed = 10, Cars = 2 });
            }
            Debug.Log($"[SailOut] M2 traffic: {lanes} lanes");
            // one realtime reflection probe over both districts, rendered once on load: chrome and wet metal reflect the neon
            // instead of reading black (visual critic 2026-11-30)
            var probe = new GameObject("Reflections").AddComponent<ReflectionProbe>(); probe.transform.SetParent(root);
            probe.transform.position = new Vector3(80f, 20f, 10f); probe.size = new Vector3(420f, 160f, 260f);
            probe.mode = ReflectionProbeMode.Realtime; probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces; probe.resolution = 128; probe.boxProjection = false;
            // 120 placed lights: shadows on every one of them is 6 shadow renders each (14,000 draws a frame); only the moon keeps its shadows
            Lean(root);
            EditorSceneManager.SaveScene(scene, M1Path);
            SoUplinkScene.Build();   // the Uplink run always plays the latest map
            return new SoLevel { Name = "Undercity rebuild", Scene = M1Path, Note = M2Note };
        }

        // Neon Buildings' street grid (roads at y 0, x -110..104, z -55..155) placed east of the avenue, roads at -1 like the others.
        static readonly Vector3 M3At = new Vector3(346f, -1f, -24f);
        static readonly Rect M3Demo = new Rect(-112, -57, 220, 214);   // the demo's coordinates: what of its street props to keep
        const float LinkZ = 50f;   // the world z of the kit road between the avenue and the megablock row

        // M3, the megablock row: NeonBuildings00's Buildings Decorative (the fake-front corporate blocks and towers) and Buildings Showroom
        // (the real-interior towers, concert hall and plaza), with the demo's own streets, yards, street deco and lights, set east of the
        // avenue. Underground and basement floors are left out. A kit road and ground join it to the avenue, and its streets get traffic.
        [MenuItem("Metr0niks/SailOut/Rebuild M3 Megablock Row")]
        public static SoLevel M3()
        {
            M2();
            var level = AddM3();
            SoUplinkScene.Build();   // the Uplink run always plays the latest map
            return level;
        }

        // M3 on top of the saved M2 scene (replaces an earlier M3 in it). Public so a build can iterate without redoing M1 and M2.
        // Frame cost (2026-12-01: the slums fell to 10 to 25 fps): the demo sections bring 560 baked reflection probes (each one
        // a probe blend candidate per object) and 99 shadowed spot lights. Only our one realtime probe and the moon's shadows stay.
        static void Lean(Transform root)
        {
            int probes = 0, shadows = 0;
            foreach (var p in root.GetComponentsInChildren<ReflectionProbe>(true))
                if (p.name != "Reflections") { Object.DestroyImmediate(p); probes++; }
            foreach (var l in root.GetComponentsInChildren<Light>(true))
                if (l.type != LightType.Directional && l.shadows != LightShadows.None) { l.shadows = LightShadows.None; shadows++; }
            Debug.Log($"[SailOut] Lean: {probes} demo probes removed, {shadows} light shadows off");
        }

        public static SoLevel AddM3()
        {
            var mb = Section("NeonBuildings00", new[]
            {
                "Buildings Decorative", "Buildings Showroom", "Streets", "Yards", "Street Deco", "[LIGHT] Street Lights", "[LIGHT] Buildings Extra Lights",
            }, "M3_Megablock", M3Demo, new[] { "Street Deco" }, go =>
            {
                // no underground (kr0 2026-11-30): basement floors by name, and any leaf piece that lies wholly below the street
                foreach (var t in go.GetComponentsInChildren<Transform>(true).Where(t => t.name.Contains("Underground") || t.name.Contains("Basement")).ToArray())
                    if (t) Object.DestroyImmediate(t.gameObject);
                int under = 0;
                foreach (var r in go.GetComponentsInChildren<Renderer>(true).ToArray())
                    if (r && r.transform.childCount == 0 && r.bounds.max.y < -2f) { Object.DestroyImmediate(r.gameObject); under++; }
                Debug.Log($"[SailOut] M3: {under} underground pieces dropped");
            }, new[] { "Street Deco" });
            var scene = EditorSceneManager.OpenScene(M1Path, OpenSceneMode.Single);
            var root = scene.GetRootGameObjects().First(g => g.name == "Undercity (rebuild)").transform;
            var old = root.Find("3 Megablock Row"); if (old) Object.DestroyImmediate(old.gameObject);
            var row = new GameObject("3 Megablock Row").transform; row.SetParent(root);
            var sec = new GameObject("Section").transform; sec.SetParent(row); sec.position = M3At;
            PrefabUtility.InstantiatePrefab(mb.prefab, sec);
            // kit ground under the whole row and across the seam from the avenue's ground (which ends at x 229)
            var area = new Rect(M3At.x + M3Demo.xMin, M3At.z + M3Demo.yMin, M3Demo.width, M3Demo.height);
            Fill(row, "Ground (megablock)", new Rect(229, area.yMin - 10, area.xMax + 10 - 229, area.height + 20), -1.05f);
            // a two-lane kit road from the avenue's east edge to the row's west street
            var link = new GameObject("Link road").transform; link.SetParent(row);
            for (float x = 224; x < area.xMin + 4; x += 5)
            { Fit(Road + "StreetRoad00.prefab", link, x, LinkZ - 2.5f, -1f, 0); Fit(Road + "StreetRoad01.prefab", link, x, LinkZ + 2.5f, -1f, 180); }
            foreach (var t in link.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
            int lanes = Traffic(scene, row, area);
            var tr = row.GetComponentInChildren<SoTraffic>();
            if (tr)
            {
                tr.Lanes.Add(new SoTraffic.Lane { From = new Vector3(224, -0.9f, LinkZ - 2.5f), To = new Vector3(area.xMin + 6, -0.9f, LinkZ - 2.5f), Speed = 10, Cars = 1 });
                tr.Lanes.Add(new SoTraffic.Lane { From = new Vector3(area.xMin + 6, -0.9f, LinkZ + 2.5f), To = new Vector3(224, -0.9f, LinkZ + 2.5f), Speed = 10, Cars = 1 });
            }
            Debug.Log($"[SailOut] M3 traffic: {lanes} lanes");
            // the city floor and the reflection probe cover the new row too
            var floor = root.Find("City floor");
            if (floor) { floor.position = new Vector3(150f, -1.2f, 10f); floor.localScale = new Vector3(100f, 1f, 60f); }
            var probe = root.Find("Reflections");
            if (probe) { probe.position = new Vector3(160f, 20f, 10f); probe.GetComponent<ReflectionProbe>().size = new Vector3(640f, 160f, 260f); }
            Lean(root);
            EditorSceneManager.SaveScene(scene, M1Path);
            return new SoLevel { Name = "Undercity rebuild", Scene = M1Path, Note = M2Note };
        }

        // The Uplink run's relays and terminal on the rebuilt map (y is where the beacon search starts; it drops to the floor).
        public static ((string name, Vector3 at)[] relays, Vector3 terminal) UplinkSpots() => (new[]
        {
            ("Relay slums south", new Vector3(-10f, 40f, -40f)),
            ("Relay slums market", new Vector3(10f, 40f, 30f)),
            ("Relay link road", new Vector3(77f, 40f, 10f)),
            ("Relay avenue south", new Vector3(147f, 40f, -40f)),
            ("Relay megablock plaza", new Vector3(426f, 40f, 62f)),   // M3: the 32 m open square under the big ad structure (was avenue north)
        }, new Vector3(157f, -1f, 15f));

        // Maintenance droid spots (plan 2026-12-01, workstream B): kind "repair" (TintBlue) or "overdrive" (Army), broken (slumped, to be
        // fixed first) or idle (floating about its spot). `at` is on the street (checked with ray and sphere tests; the first two of
        // each district have 10 m of open sky). Two repair to one overdrive, five broken and four idle: slums 3, avenue 3, megablock row 3.
        public static (string name, Vector3 at, string kind, bool broken)[] DroidSpots() => new[]
        {
            ("Slums west alley", new Vector3(-40f, -0.67f, 45f), "repair", true),
            ("Slums market", new Vector3(25f, 0.3f, 35f), "overdrive", false),
            ("Slums crossing", new Vector3(-26f, 0.3f, 0f), "repair", true),
            ("Avenue under the bridge", new Vector3(112.2f, -0.8f, -47.8f), "repair", true),
            ("Avenue east street", new Vector3(170f, -0.8f, 25f), "overdrive", true),
            ("Avenue south end", new Vector3(205f, -0.85f, -55f), "repair", false),
            ("Megablock through street", new Vector3(290f, -0.8f, 50f), "repair", true),
            ("Megablock plaza", new Vector3(415f, -0.85f, 62f), "overdrive", false),
            ("Megablock south road", new Vector3(340f, -0.8f, -65f), "repair", false),
        };

        // Orb drone spawn spots (workstream A): in the air over the streets, 14 m up, clear of buildings (sphere check 2.5 m), a street below.
        public static Vector3[] DroneSpots() => new[]
        {
            new Vector3(-8.2f, 14f, -29.2f), new Vector3(15f, 14f, 35f),      // slums
            new Vector3(130f, 14f, -30f), new Vector3(170f, 14f, 40f), new Vector3(215f, 14f, -20f),   // avenue
            new Vector3(290f, 14f, 50f), new Vector3(345f, 14f, -60f), new Vector3(420f, 14f, 40f),    // megablock row
        };

        // Neon High City's streets (roads at y 0, grid x -44..90, z -60..128) placed east of the slums, roads at -1 like Low Town's.
        static readonly Vector3 AvenueAt = new Vector3(134f, -1f, -24f);

        // Kit city ground tiles over a rect, just under street level.
        static void Fill(Transform parent, string label, Rect r, float y)
        {
            var holder = new GameObject(label).transform; holder.SetParent(parent);
            for (float x = r.xMin; x < r.xMax; x += 10)
                for (float z = r.yMin; z < r.yMax; z += 10)
                {
                    var go = Fit(Terrain + "CityTerrain_Base_10x10.prefab", holder, x + 5, z + 5, y, 0);
                    if (go) go.isStatic = true;
                }
        }

        // A demo section is thousands of small renderers (Low Town about 10,000): 95 ms a frame just to cull and submit them.
        // Merge the still ones into one mesh per material per 80 m cell (LOD 0 only, the far LODs dropped), keep every collider,
        // light and moving part as it was.
        // An animator or a script on the renderer or any parent up to the section root: the part may move.
        static bool Live(Transform t, Transform root)
        {
            for (var x = t; x != null; x = x.parent)
            {
                if (x.GetComponent<Animator>() || x.GetComponent<Animation>()) return true;
                // the TopDown Wizard's TD* scripts only group and zone the demo; anything else nearby may move the part
                foreach (var m in x.GetComponents<MonoBehaviour>())
                    if (m && !(m is SoBakedLight) && !m.GetType().Name.StartsWith("TD") && (x == t || x == t.parent)) return true;
                if (x == root) break;
            }
            return false;
        }

        static int Merge(GameObject go, string name)
        {
            const float Cell = 80f;   // 40 m cells left 6,000 draws with the avenue in; 80 m halves that and culling still works per block
            // Keep each group's first LOD that has renderers and drop the rest. A renderer listed in LOD 0 and in LOD 1+ (the kit's
            // walls and windows are: 2,133 in Low Town) is the same wall and stays (visual critic 2026-11-30: dropping them left
            // colliders with no wall, posters hanging in the air).
            var skip = new HashSet<Renderer>(); var keep = new HashSet<Renderer>();
            foreach (var lg in go.GetComponentsInChildren<LODGroup>(true))
            {
                var lods = lg.GetLODs();
                int first = System.Array.FindIndex(lods, l => l.renderers.Any(r => r));
                if (first < 0) continue;
                foreach (var r in lods[first].renderers) if (r) keep.Add(r);
                for (int i = 0; i < lods.Length; i++) if (i != first) foreach (var r in lods[i].renderers) if (r) skip.Add(r);
            }
            skip.ExceptWith(keep);
            var backs = new Dictionary<(Mesh, int, bool), Mesh>(); var open = new Dictionary<(Mesh, int), bool>();
            var groups = new Dictionary<(int, int, int, Material), List<CombineInstance>>();
            var done = new List<MeshRenderer>();
            var flips = new Dictionary<(Mesh, int), Mesh>();
            foreach (var mr in go.GetComponentsInChildren<MeshRenderer>(false))
            {
                if (!mr.enabled || skip.Contains(mr)) continue;
                if (Live(mr.transform, go.transform)) continue;   // moving or scripted parts stay live
                var mf = mr.GetComponent<MeshFilter>();
                if (!mf || !mf.sharedMesh || !mf.sharedMesh.isReadable && false) continue;
                var c = mr.bounds.center;
                var key0 = (Mathf.FloorToInt(c.x / Cell), Mathf.FloorToInt(c.y / Cell), Mathf.FloorToInt(c.z / Cell));
                var mats = mr.sharedMaterials;
                for (int sm = 0; sm < mf.sharedMesh.subMeshCount && sm < mats.Length; sm++)
                {
                    if (!mats[sm]) continue;
                    var key = (key0.Item1, key0.Item2, key0.Item3, mats[sm]);
                    if (!groups.TryGetValue(key, out var list)) groups[key] = list = new List<CombineInstance>();
                    var xf = go.transform.worldToLocalMatrix * mr.transform.localToWorldMatrix;
                    // A mirrored part (negative scale) is drawn with its faces turned back by the renderer; baked into a merged mesh
                    // it would be culled from outside (the see-through walls kr0 saw), so it goes in with its triangles reversed.
                    bool flip = xf.determinant < 0;
                    list.Add(new CombineInstance { mesh = flip ? Flipped(mf.sharedMesh, sm, flips) : mf.sharedMesh, subMeshIndex = flip ? 0 : sm, transform = xf });
                    // A one-sided piece (a facade shell made to be seen from the street) gets a back face, so it is a wall from behind too.
                    if (Open(mf.sharedMesh, sm, open)) list.Add(new CombineInstance { mesh = Back(mf.sharedMesh, sm, !flip, backs), subMeshIndex = 0, transform = xf });
                }
                done.Add(mr);
            }
            if (groups.Count == 0) return 0;
            string bagPath = $"{SectionDir}/{name}_meshes.asset";
            AssetDatabase.DeleteAsset(bagPath);
            var bag = ScriptableObject.CreateInstance<SoMeshBag>();
            AssetDatabase.CreateAsset(bag, bagPath);
            var holder = new GameObject("Merged").transform; holder.SetParent(go.transform, false);
            int n = 0;
            foreach (var kv in groups)
            {
                var m = new Mesh { name = $"{name}_{n}", indexFormat = IndexFormat.UInt32 };
                m.CombineMeshes(kv.Value.ToArray(), true, true);
                m.RecalculateBounds();
                AssetDatabase.AddObjectToAsset(m, bag);
                var part = new GameObject(kv.Key.Item4.name); part.transform.SetParent(holder, false);
                part.AddComponent<MeshFilter>().sharedMesh = m;
                var r = part.AddComponent<MeshRenderer>(); r.sharedMaterial = kv.Key.Item4;
                part.isStatic = true;
                n++;
            }
            foreach (var mr in done) { Object.DestroyImmediate(mr); }
            foreach (var lg in go.GetComponentsInChildren<LODGroup>(true)) Object.DestroyImmediate(lg);
            foreach (var r in skip) if (r) Object.DestroyImmediate(r);
            AssetDatabase.SaveAssets();
            return done.Count;
        }

        // An open mesh: more than 10% of its edges (welded by position) belong to one triangle only.
        static bool Open(Mesh m, int sm, Dictionary<(Mesh, int), bool> cache)
        {
            if (cache.TryGetValue((m, sm), out var have)) return have;
            var t = m.GetTriangles(sm); var v = m.vertices; var w = new Dictionary<Vector3Int, int>();
            int W(int i) { var k = Vector3Int.RoundToInt(v[i] * 1000f); if (!w.TryGetValue(k, out var id)) w[k] = id = w.Count; return id; }
            var e = new Dictionary<(int, int), int>();
            for (int i = 0; i < t.Length; i += 3) for (int k = 0; k < 3; k++)
            { int a = W(t[i + k]), b = W(t[i + (k + 1) % 3]); var key = a < b ? (a, b) : (b, a); e[key] = e.TryGetValue(key, out var n) ? n + 1 : 1; }
            bool o = e.Count > 0 && e.Values.Count(n => n == 1) > 0.1f * e.Count;
            return cache[(m, sm)] = o;
        }

        // The back of one submesh: normals turned round, triangles reversed (or not, for a mirrored part whose front is reversed).
        static Mesh Back(Mesh src, int sm, bool reverse, Dictionary<(Mesh, int, bool), Mesh> cache)
        {
            if (cache.TryGetValue((src, sm, reverse), out var have)) return have;
            var m = new Mesh { indexFormat = IndexFormat.UInt32 };
            m.vertices = src.vertices; m.normals = src.normals.Select(n => -n).ToArray();
            if (src.tangents.Length > 0) m.tangents = src.tangents.Select(t4 => new Vector4(-t4.x, -t4.y, -t4.z, t4.w)).ToArray();
            m.uv = src.uv; if (src.uv2.Length > 0) m.uv2 = src.uv2; if (src.colors.Length > 0) m.colors = src.colors;
            var t = src.GetTriangles(sm);
            if (reverse) for (int i = 0; i < t.Length; i += 3) { int a = t[i + 1]; t[i + 1] = t[i + 2]; t[i + 2] = a; }
            m.SetTriangles(t, 0);
            return cache[(src, sm, reverse)] = m;
        }

        // One submesh of a mesh with every triangle's winding reversed (normals and tangents stay; the mirror flips them back).
        static Mesh Flipped(Mesh src, int sm, Dictionary<(Mesh, int), Mesh> cache)
        {
            if (cache.TryGetValue((src, sm), out var have)) return have;
            var m = new Mesh { indexFormat = IndexFormat.UInt32 };
            m.vertices = src.vertices; m.normals = src.normals; m.tangents = src.tangents;
            m.uv = src.uv; if (src.uv2.Length > 0) m.uv2 = src.uv2; if (src.colors.Length > 0) m.colors = src.colors;
            var t = src.GetTriangles(sm);
            for (int i = 0; i < t.Length; i += 3) { int a = t[i + 1]; t[i + 1] = t[i + 2]; t[i + 2] = a; }
            m.SetTriangles(t, 0);
            return cache[(src, sm)] = m;
        }

        // Traffic for a section: find the streets (open-sky cells at street level, from rays every 2 m), take the longest straight
        // runs along x and z that are at least 8 m wide, and put two ground lanes on each (one each way) and air lanes above them.
        public static int Traffic(UnityEngine.SceneManagement.Scene scene, Transform parent, Rect area)
        {
            Physics.SyncTransforms();
            var ps = scene.GetPhysicsScene();
            const float step = 2f;
            int nx = Mathf.CeilToInt(area.width / step), nz = Mathf.CeilToInt(area.height / step);
            var street = new bool[nx, nz]; var top = new float[nx, nz];
            for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++)
            {
                // street: the floor under the cell is at street level and nothing hangs lower than 6 m over it (signs and cables
                // above that are fine: cars pass under them)
                var p = new Vector3(area.xMin + i * step, 6f, area.yMin + j * step);
                if (ps.Raycast(p, Vector3.down, out var h, 20f)) { top[i, j] = h.point.y; street[i, j] = h.point.y < 1.5f && h.point.y > -2f && !ps.Raycast(h.point + Vector3.up * 0.3f, Vector3.up, out _, 5.5f); }
            }
            var runs = new List<(Vector3 a, Vector3 b, float len)>();
            // along x: for each row, runs of street cells whose cells are also street 4 m to each side (8 m wide)
            for (int j = 2; j < nz - 2; j++)
            {
                int start = -1;
                for (int i = 0; i <= nx; i++)
                {
                    bool ok = i < nx && street[i, j] && street[i, j - 2] && street[i, j + 2];
                    if (ok && start < 0) start = i;
                    if (!ok && start >= 0) { if ((i - start) * step >= 50) runs.Add((new Vector3(area.xMin + start * step, 0, area.yMin + j * step), new Vector3(area.xMin + (i - 1) * step, 0, area.yMin + j * step), (i - start) * step)); start = -1; }
                }
            }
            for (int i = 2; i < nx - 2; i++)
            {
                int start = -1;
                for (int j = 0; j <= nz; j++)
                {
                    bool ok = j < nz && street[i, j] && street[i - 2, j] && street[i + 2, j];
                    if (ok && start < 0) start = j;
                    if (!ok && start >= 0) { if ((j - start) * step >= 50) runs.Add((new Vector3(area.xMin + i * step, 0, area.yMin + start * step), new Vector3(area.xMin + i * step, 0, area.yMin + (j - 1) * step), (j - start) * step)); start = -1; }
                }
            }
            // keep the longest runs that are not near-duplicates of a kept one (parallel within 10 m)
            var kept = new List<(Vector3 a, Vector3 b, float len)>();
            foreach (var r in runs.OrderByDescending(r => r.len))
            {
                bool alongX = Mathf.Abs(r.a.z - r.b.z) < 0.1f;
                if (kept.Any(k => (Mathf.Abs(k.a.z - k.b.z) < 0.1f) == alongX && (alongX ? Mathf.Abs(k.a.z - r.a.z) : Mathf.Abs(k.a.x - r.a.x)) < 10f)) continue;
                kept.Add(r);
                if (kept.Count >= 6) break;
            }
            const string Cars = "Assets/_DLNK/Neon City/[Prefabs]/City Builder/2_Deco/Street Deco/Cars/";
            var holder = new GameObject("Traffic"); holder.transform.SetParent(parent);
            var tr = holder.AddComponent<SoTraffic>();
            tr.GroundScale = 1f; tr.AirScale = 1f;
            tr.GroundCars = new[] { "UrbanCar00", "UrbanCar00b", "UrbanCar00c", "UrbanCar00d", "UrbanCar00e Variant" }.Select(c => AssetDatabase.LoadAssetAtPath<GameObject>(Cars + c + ".prefab")).Where(x => x).ToArray();
            tr.AirCars = new[] { "FloatingCar00", "FloatingCar00b", "FloatingCar00c", "FloatingCar00d", "FloatingCar00e Variant" }.Select(c => AssetDatabase.LoadAssetAtPath<GameObject>(Cars + c + ".prefab")).Where(x => x).ToArray();
            var rng = new System.Random(11);
            foreach (var r in kept)
            {
                var dir = (r.b - r.a).normalized; var side = Vector3.Cross(Vector3.up, dir) * 1.8f;
                tr.Lanes.Add(new SoTraffic.Lane { From = r.a + side + Vector3.up * 0.05f, To = r.b + side + Vector3.up * 0.05f, Speed = 9, Cars = Mathf.Max(2, (int)(r.len / 22f)) });
                tr.Lanes.Add(new SoTraffic.Lane { From = r.b - side + Vector3.up * 0.05f, To = r.a - side + Vector3.up * 0.05f, Speed = 8, Cars = Mathf.Max(2, (int)(r.len / 22f)) });
            }
            // air lanes: through the canyons over the streets and across the whole district, at several heights
            for (int k = 0; k < kept.Count; k++)
            {
                var r = kept[k]; var dir = (r.b - r.a).normalized;
                float y = 18 + 9 * (k % 4);
                tr.Lanes.Add(new SoTraffic.Lane { From = r.a - dir * 200 + Vector3.up * y, To = r.b + dir * 200 + Vector3.up * y, Speed = 22, Cars = 3, Air = true });
            }
            for (int k = 0; k < 4; k++)
            {
                float z = area.yMin + area.height * (0.2f + 0.2f * k), y = 45 + 12 * k;
                tr.Lanes.Add(new SoTraffic.Lane { From = new Vector3(area.xMin - 300, y, z), To = new Vector3(area.xMax + 300, y, z), Speed = 30 + 4 * k, Cars = 5, Air = true });
                tr.Lanes.Add(new SoTraffic.Lane { From = new Vector3(area.xMin + area.width * (0.25f * k + 0.1f), y + 6, area.yMax + 300), To = new Vector3(area.xMin + area.width * (0.25f * k + 0.1f), y + 6, area.yMin - 300), Speed = 26, Cars = 4, Air = true });
            }
            return tr.Lanes.Count;
        }

        const string Road = "Assets/_DLNK/Neon City/[Prefabs]/City Builder/0_Basic/Streets Build/Streets/Road/Optimized/";
        const string Terrain = "Assets/_DLNK/Neon City/[Prefabs]/City Builder/0_Basic/Building Elements/Basic Shapes/Horizontal/";

        // A kit piece with its bounds centred on (x, z), its top at y, turned by yaw.
        static GameObject Fit(string path, Transform parent, float x, float z, float y, float yaw)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!pf) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, parent);
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0, yaw, 0));
            var rs = go.GetComponentsInChildren<Renderer>();
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            go.transform.position = new Vector3(x - b.center.x, y - b.max.y, z - b.center.z);
            return go;
        }

        // Two lanes of 5 m road tiles (StreetRoad00 and 01) round the rect, 10 m wide, centred on its edge.
        static void RingRoad(Transform parent, Rect r, float y)
        {
            var holder = new GameObject("Ring road").transform; holder.SetParent(parent);
            for (float x = r.xMin; x < r.xMax + 5; x += 10)
                foreach (var z in new[] { r.yMin, r.yMax })
                { Fit(Road + "StreetRoad00.prefab", holder, x, z - 2.5f, y, 0); Fit(Road + "StreetRoad01.prefab", holder, x, z + 2.5f, y, 180); }
            for (float z = r.yMin + 5; z < r.yMax - 5; z += 10)
                foreach (var x in new[] { r.xMin, r.xMax })
                { Fit(Road + "StreetRoad00.prefab", holder, x - 2.5f, z, y, 90); Fit(Road + "StreetRoad01.prefab", holder, x + 2.5f, z, y, 270); }
            foreach (var t in holder.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
        }

        // Kit city ground (CityTerrain_Base_10x10) round the ring out to `reach` metres, just under the road.
        static void Ground(Transform parent, Rect ring, float y, float reach)
        {
            var holder = new GameObject("Ground").transform; holder.SetParent(parent);
            var outer = new Rect(ring.xMin - reach, ring.yMin - reach, ring.width + 2 * reach, ring.height + 2 * reach);
            var inner = new Rect(ring.xMin + 6, ring.yMin + 6, ring.width - 12, ring.height - 12);   // the island has its own floor
            for (float x = outer.xMin; x < outer.xMax; x += 10)
                for (float z = outer.yMin; z < outer.yMax; z += 10)
                {
                    if (inner.Contains(new Vector2(x + 5, z + 5))) continue;
                    var go = Fit(Terrain + "CityTerrain_Base_10x10.prefab", holder, x + 5, z + 5, y, 0);
                    if (go) go.isStatic = true;
                }
        }

        // Two loops round the ring road, one each way, so cars turn the corners instead of piling up at them.
        static void RingTraffic(SoTraffic tr, Rect r, float y)
        {
            if (!tr) return;
            Vector3[] Loop(float inset) => new[] { new Vector3(r.xMin + inset, y + 0.1f, r.yMin + inset), new Vector3(r.xMax - inset, y + 0.1f, r.yMin + inset), new Vector3(r.xMax - inset, y + 0.1f, r.yMax - inset), new Vector3(r.xMin + inset, y + 0.1f, r.yMax - inset) };
            var outer = Loop(-2.5f); var inner = Loop(2.5f); System.Array.Reverse(inner);
            tr.Lanes.Add(new SoTraffic.Lane { Loop = outer, Speed = 11, Cars = 9 });
            tr.Lanes.Add(new SoTraffic.Lane { Loop = inner, Speed = 10, Cars = 8 });
        }
    }
}
