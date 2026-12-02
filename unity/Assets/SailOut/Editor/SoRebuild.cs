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
                // every TopDown Wizard script (ActiveColGo and the other ActiveElements threw a NullReferenceException from
                // OnTriggerEnter 42 times a minute in kr0's playtest 2026-12-01): the sections need none of them
                if (mb && s && AssetDatabase.GetAssetPath(s).Contains("TopDown Wizard")) mb.enabled = false;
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

        // The slum gate's link road: centre z 5, so both lanes (z 2.5 and 7.5) stay clear of the avenue's BuildingPlatform00 slab (2.0 m,
        // z 9 and north, x 98..110): at z 12.5 the 4 m mech had 3.05 m of headroom (visual critic B5, plan C-0 A-7).
        public const float SlumLinkZ = 5f;
        public static SoSpine.Beat[] SpinePoints() => SoSpine.Beats();   // C-0: the 11 beats of the run (SoSpine.cs)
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
            { Fit(Road + "StreetRoad00.prefab", link, x, SlumLinkZ - 2.5f, -1f, 0); Fit(Road + "StreetRoad01.prefab", link, x, SlumLinkZ + 2.5f, -1f, 180); }
            foreach (var t in link.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
            int lanes = Traffic(scene, avenue, area);
            var tr = avenue.GetComponentInChildren<SoTraffic>();
            if (tr)
            {
                tr.Lanes.Add(new SoTraffic.Lane { From = new Vector3(64, -0.9f, SlumLinkZ - 2.5f), To = new Vector3(AvenueAt.x - 44, -0.9f, SlumLinkZ - 2.5f), Speed = 10, Cars = 2 });
                tr.Lanes.Add(new SoTraffic.Lane { From = new Vector3(AvenueAt.x - 44, -0.9f, SlumLinkZ + 2.5f), To = new Vector3(64, -0.9f, SlumLinkZ + 2.5f), Speed = 10, Cars = 2 });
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
            AddOverpass(root);
            NoCableColliders(root);
            // the city floor and the reflection probe cover the new row too
            var floor = root.Find("City floor");
            if (floor) { floor.position = new Vector3(150f, -1.2f, 10f); floor.localScale = new Vector3(100f, 1f, 60f); }
            var probe = root.Find("Reflections");
            if (probe) { probe.position = new Vector3(160f, 20f, 10f); probe.GetComponent<ReflectionProbe>().size = new Vector3(640f, 160f, 260f); }
            AddSeams(root);
            AddEdges(root);
            StripTopDown(root);
            Lean(root);
            LightAds();
            TrimStuckLanes(root);
            EditorSceneManager.SaveScene(scene, M1Path);
            return new SoLevel { Name = "Undercity rebuild", Scene = M1Path, Note = M2Note };
        }

        // The podium: Neon High City's PlatformIsland08, a stepped sky-platform terrace (deck 6 m over the street, an office tower on it,
        // stairs between its tiers, the lowest tier at street level). Turned 270 degrees so its street-level terrace faces west, the
        // megablock plaza. Demo (0,0,0) is placed at M4At; demo +z points to world -x.
        static readonly Vector3 M4At = new Vector3(384f, -1f, 9f);
        static readonly Quaternion M4Rot = Quaternion.Euler(0f, 270f, 0f);
        const float PodiumLinkZ = 55f;   // the kit road from the megablock plaza (x 442) to the podium's terrace (x 468)

        // M4, the podium and the Uplink: M3 plus the podium, the megablock row's skyline (east and south edges) and the Uplink terminal
        // on the podium's top deck. Always ends with the Uplink scene, so the run plays the latest map.
        [MenuItem("Metr0niks/SailOut/Rebuild M4 Podium")]
        public static SoLevel M4()
        {
            M2();
            AddM3();
            var level = AddM4();
            SoUplinkScene.Build();
            return level;
        }

        // M5 (task M-5), the whole map from scratch: M1 (inside M2), M2, the megablock row, the podium, then every add-on that has its own
        // menu item (overpass, seams, cable colliders, TopDown strip, edges with the ad tone and the water, glow pin) once more in the
        // order that leaves the final level, then the Uplink scene. AddM4 sets a smaller city floor than AddEdges, so the edges go last.
        [MenuItem("Metr0niks/SailOut/Rebuild M5 Whole Map")]
        public static SoLevel M5()
        {
            M2();
            AddM3();
            var level = AddM4();
            var scene = EditorSceneManager.OpenScene(M1Path, OpenSceneMode.Single);
            var root = scene.GetRootGameObjects().First(g => g.name == "Undercity (rebuild)").transform;
            AddOverpass(root);
            AddSeams(root);
            NoCableColliders(root);
            StripTopDown(root);
            AddEdges(root);   // far ring, ToneHoloAds, TameWater (PinGlow), the wide city floor
            LightAds();       // PinGlow for every Advert* poster
            SoDressNorth.Run(root);    // C-2 north band, slum detour and avenue north street frontage (Dress/SoDressNorth.cs), before the ground dress so its graffiti finds the new walls
            SoDressGate1.Run(root);    // C-3 slum gate frame, State screens, transit hub kiosk and seam blocks (Dress/SoDressGate1.cs), before the ground dress
            SoDressGround.Run(root);   // A-5 floors, A-6 sign, C-8 ground detail (new Dress/SoDressGround.cs), before Slim so it merges
            SoDressOverpass.Run(root);   // C-6 overpass dress (Dress/SoDressOverpass.cs), before Slim so it merges
            SoDressGate2.Run(root);   // C-4 corporate gate and row-start frontage (Dress/SoDressGate2.cs), before Slim so it merges
            SoDressForecourt.Run(root);   // C-5 State forecourt at the podium link road's end (Dress/SoDressForecourt.cs), before Slim so it merges
            SoDressPodium.Run(root);   // C-7 podium underwall, east lot blocks (the vault compound is built by AddVaults) (Dress/SoDressPodium.cs), before Slim so it merges
            SoDressSkyline.Run(root);   // C-11 State tower behind the podium and a crown tower on the row (Dress/SoDressSkyline.cs), before Slim so it merges
            SoDressTraffic.Run(root);   // C-10 lane ends (garage mouths, loops), air lanes to the far ring, flying train, freight line (Dress/SoDressTraffic.cs)
            SoDressLights.Run(root);   // C-9 light pass: weak demo lights pruned, street lamps, uplights, floods (Dress/SoDressLights.cs), after the other dress calls, before Slim so the poles merge
            SoDressDeck.Run(root);   // D-2 Uplink deck: server wall, masts, holos, cables, rails (Dress/SoDressDeck.cs), before Slim so it merges
            Slim(root);       // fewer draws (the merge would swallow the vault gates and cameras, so they come after it)
            AddVaults(root);  // V-1: four State vaults with their cameras
            AddStartShop(root);   // V-1: CYBERBR0 shop front and the small pink hologram at the insertion
            EditorSceneManager.SaveScene(scene, M1Path);
            Debug.Log("[SailOut] M5: whole map rebuilt; " + SoUplinkScene.Build());
            return level;
        }

        // Slim (task M-5, performance): the level cost is draws, not triangles. Measured at the route poses (1600 x 900, Editor): switching off
        // the 3,000 renderers of 40 triangles or fewer in view took the slums pose from 26 ms to 15; switching off every renderer over
        // 3,000 triangles (6 of the 8.7 million) took 2 ms. The sections' 80 m cells left 7,000 merged parts, most of them a few quads of
        // one material, and about 1,500 kit ground, road and seam tiles were separate renderers. Slim merges every still renderer of the
        // built level again, per material per `cell` metres (one mesh per cell, no flips or back faces: the inputs are already right),
        // keeps what moves (an Animator or a script on the part or its parent), what is mirrored, and the far ring (its own 450 m cells,
        // shadows off). Colliders are untouched. A LODGroup keeps its first LOD only, as Merge does.
        [MenuItem("Metr0niks/SailOut/Slim Level Draws (needs M4 scene)")]
        static void SlimMenu()
        {
            var scene = EditorSceneManager.OpenScene(M1Path, OpenSceneMode.Single);
            Slim(scene.GetRootGameObjects().First(g => g.name == "Undercity (rebuild)").transform);
            EditorSceneManager.SaveScene(scene, M1Path);
        }

        public static int Slim(Transform root, float cell = 220f, bool again = false)
        {
            string bagPath = $"{SectionDir}/M5_Slim_meshes{(again ? "_b" : "")}.asset";
            var oldSlim = root.Find("Slim");
            if (oldSlim && !again) { Debug.Log("[SailOut] Slim: the level is already slim (rebuild it with M5 to change the cell)"); return 0; }
            var ring = root.Find("Far ring");
            bool Skip(Transform t) => ring && t.IsChildOf(ring) || oldSlim && t.IsChildOf(oldSlim) || (again && t.name == "Slim b");
            var dropLod = new HashSet<Renderer>(); var keepLod = new HashSet<Renderer>();
            foreach (var lg in root.GetComponentsInChildren<LODGroup>(true))
            {
                if (Skip(lg.transform) || Live(lg.transform, root)) continue;
                var lods = lg.GetLODs();
                int first = System.Array.FindIndex(lods, l => l.renderers.Any(r => r));
                if (first < 0) continue;
                foreach (var r in lods[first].renderers) if (r) keepLod.Add(r);
                for (int i = 0; i < lods.Length; i++) if (i != first) foreach (var r in lods[i].renderers) if (r) dropLod.Add(r);
            }
            dropLod.ExceptWith(keepLod);
            MakeReadable(root, ring);
            var groups = new Dictionary<(int, int, int, Material, ShadowCastingMode, bool, int), List<CombineInstance>>();
            var done = new List<MeshRenderer>(); int unreadable = 0, mirrored = 0, live = 0;
            var flipped = new Dictionary<(Mesh, int), Mesh>();   // winding-reversed copies for mirrored (negative scale) parts, merged like the rest
            var rootInv = root.worldToLocalMatrix;
            foreach (var mr in root.GetComponentsInChildren<MeshRenderer>(false))
            {
                if (!mr.enabled || Skip(mr.transform) || dropLod.Contains(mr)) continue;
                var mf = mr.GetComponent<MeshFilter>();
                if (!mf || !mf.sharedMesh) continue;
                if (Live(mr.transform, root)) { live++; continue; }
                if (!mf.sharedMesh.isReadable) { unreadable++; continue; }
                var xf = rootInv * mr.transform.localToWorldMatrix;
                bool mirror = xf.determinant < 0;
                if (mirror) mirrored++;
                var c = mr.bounds.center;
                var mats = mr.sharedMaterials;
                for (int sm = 0; sm < mf.sharedMesh.subMeshCount && sm < mats.Length; sm++)
                {
                    if (!mats[sm]) continue;
                    var key = (Mathf.FloorToInt(c.x / cell), Mathf.FloorToInt(c.y / cell), Mathf.FloorToInt(c.z / cell), mats[sm], mr.shadowCastingMode, mr.receiveShadows, mr.gameObject.layer);
                    if (!groups.TryGetValue(key, out var list)) groups[key] = list = new List<CombineInstance>();
                    var src = mf.sharedMesh; int ssm = sm;
                    if (mirror)
                    {
                        if (!flipped.TryGetValue((src, sm), out var fm)) flipped[(src, sm)] = fm = FlippedSubMesh(src, sm);
                        src = fm; ssm = 0;
                    }
                    list.Add(new CombineInstance { mesh = src, subMeshIndex = ssm, transform = xf });
                }
                done.Add(mr);
            }
            if (groups.Count == 0) return 0;
            AssetDatabase.DeleteAsset(bagPath);
            var bag = ScriptableObject.CreateInstance<SoMeshBag>();
            AssetDatabase.CreateAsset(bag, bagPath);
            var holder = new GameObject(again ? "Slim b" : "Slim").transform; holder.SetParent(root, false);
            int n = 0;
            foreach (var kv in groups)
            {
                var m = new Mesh { name = $"M5_Slim_{n}", indexFormat = IndexFormat.UInt32 };
                m.CombineMeshes(kv.Value.ToArray(), true, true);
                m.RecalculateBounds();
                AssetDatabase.AddObjectToAsset(m, bag);
                var part = new GameObject(kv.Key.Item4.name); part.transform.SetParent(holder, false);
                part.layer = kv.Key.Item7;
                part.AddComponent<MeshFilter>().sharedMesh = m;
                var r = part.AddComponent<MeshRenderer>(); r.sharedMaterial = kv.Key.Item4;
                r.shadowCastingMode = kv.Key.Item5; r.receiveShadows = kv.Key.Item6;
                part.isStatic = true;
                n++;
            }
            // the renderer goes, and its MeshFilter with it (a filter left behind would still load the old mesh with the scene)
            foreach (var mr in done)
            {
                if (!mr) continue;
                var mf = mr.GetComponent<MeshFilter>();
                try { Object.DestroyImmediate(mr); } catch { mr.enabled = false; continue; }
                if (mf) { try { Object.DestroyImmediate(mf); } catch { } }
            }
            foreach (var fm in flipped.Values) Object.DestroyImmediate(fm);
            foreach (var r in dropLod) if (r) { try { Object.DestroyImmediate(r); } catch { r.enabled = false; } }
            foreach (var lg in root.GetComponentsInChildren<LODGroup>(true)) if (!Skip(lg.transform) && !Live(lg.transform, root)) { try { Object.DestroyImmediate(lg); } catch { lg.enabled = false; } }
            AssetDatabase.SaveAssets();
            Debug.Log($"[SailOut] Slim: {done.Count} renderers into {n} meshes (cell {cell} m); left alone: {live} live, {mirrored} mirrored, {unreadable} unreadable");
            return n;
        }

        // Perf (D-1): about 3,650 level renderers used meshes imported with Read/Write off, and Slim could not merge them. Every such model
        // the level uses (outside the far ring) gets Read/Write on, once; the importer meta lives in the git-ignored pack, so a rebuild on
        // another machine repeats it. Returns the models changed.
        static int MakeReadable(Transform root, Transform ring)
        {
            var paths = new HashSet<string>();
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(false))
            {
                if (!mf.sharedMesh || mf.sharedMesh.isReadable || (ring && mf.transform.IsChildOf(ring))) continue;
                var mr = mf.GetComponent<MeshRenderer>(); if (!mr || !mr.enabled) continue;
                var p = AssetDatabase.GetAssetPath(mf.sharedMesh);
                if (p.StartsWith("Assets/")) paths.Add(p);
            }
            int n = 0;
            AssetDatabase.StartAssetEditing();
            try { foreach (var p in paths) if (AssetImporter.GetAtPath(p) is ModelImporter mi && !mi.isReadable) { mi.isReadable = true; mi.SaveAndReimport(); n++; } }
            finally { AssetDatabase.StopAssetEditing(); }
            AssetDatabase.Refresh();
            Debug.Log($"[SailOut] Slim: Read/Write turned on for {n} models");
            return n;
        }

        // One submesh of `m` with the triangle winding reversed and the tangent sign flipped: what a negative-scale part draws as, so it can be merged.
        static Mesh FlippedSubMesh(Mesh m, int sm)
        {
            var o = new Mesh { name = m.name + "_flip", indexFormat = IndexFormat.UInt32 };
            var v = new List<Vector3>(); m.GetVertices(v); o.SetVertices(v);
            var nrm = new List<Vector3>(); m.GetNormals(nrm); if (nrm.Count == v.Count) o.SetNormals(nrm);
            var tan = new List<Vector4>(); m.GetTangents(tan); if (tan.Count == v.Count) { for (int i = 0; i < tan.Count; i++) { var t = tan[i]; tan[i] = new Vector4(t.x, t.y, t.z, -t.w); } o.SetTangents(tan); }
            var uv = new List<Vector2>(); m.GetUVs(0, uv); if (uv.Count == v.Count) o.SetUVs(0, uv);
            var uv2 = new List<Vector2>(); m.GetUVs(1, uv2); if (uv2.Count == v.Count) o.SetUVs(1, uv2);
            var col = new List<Color>(); m.GetColors(col); if (col.Count == v.Count) o.SetColors(col);
            var idx = new List<int>(); m.GetIndices(idx, sm);
            for (int i = 0; i + 2 < idx.Count; i += 3) (idx[i + 1], idx[i + 2]) = (idx[i + 2], idx[i + 1]);
            o.SetIndices(idx, m.GetTopology(sm), 0);
            o.RecalculateBounds();
            return o;
        }

        // M4 on top of the saved M3 scene (replaces an earlier M4 in it).
        public static SoLevel AddM4()
        {
            var pod = Section("Neon High City", new[] { "PlatformIsland08" }, "M4_Podium", default, null, go =>
            {
                // no underground: the pylon and anything wholly under the street goes (the deck hangs 6 m over it)
                int under = 0;
                foreach (var r in go.GetComponentsInChildren<Renderer>(true).ToArray())
                    if (r && r.transform.childCount == 0 && !(r is ParticleSystemRenderer) && r.bounds.max.y < -2f) { Object.DestroyImmediate(r.gameObject); under++; }
                Debug.Log($"[SailOut] M4: {under} underground pieces dropped");
            });
            // the far towers round the row (NeonBuildings00's FarDeco), the ones that stand on the street level and clear of the map:
            // they close the east and south edges (demo coordinates; they are placed like the row, at M3At)
            var keepFar = new (string name, Vector2 at)[]
            {
                ("BuildingDeco00b (1)", new Vector2(-166, -172)), ("BuildingDeco00 (2)", new Vector2(-22, -159)), ("NeonBuilding_Decorative18 (1)", new Vector2(131, -172)),
                ("BuildingDeco00", new Vector2(208, 100)), ("NeonBuilding_Decorative18 (2)", new Vector2(208, 170)),
                ("BuildingDeco00 (5)", new Vector2(388, 424)), ("NeonBuilding_Decorative17", new Vector2(78, 213)),
            };
            var sky = Section("NeonBuildings00", new[] { "FarDeco" }, "M4_Skyline", default, null, go =>
            {
                var far = go.GetComponentsInChildren<Transform>(true).First(t => t.name == "FarDeco");
                foreach (Transform c in far.Cast<Transform>().ToArray())
                {
                    var rs = c.GetComponentsInChildren<Renderer>(true);
                    bool keep = false;
                    if (rs.Length > 0)
                    {
                        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                        keep = keepFar.Any(k => k.name == c.name && Vector2.Distance(k.at, new Vector2(b.center.x, b.center.z)) < 6f);
                    }
                    if (!keep) Object.DestroyImmediate(c.gameObject);
                }
            });
            var scene = EditorSceneManager.OpenScene(M1Path, OpenSceneMode.Single);
            var root = scene.GetRootGameObjects().First(g => g.name == "Undercity (rebuild)").transform;
            var old = root.Find("4 Podium"); if (old) Object.DestroyImmediate(old.gameObject);
            var pd = new GameObject("4 Podium").transform; pd.SetParent(root);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(pod.prefab, pd);
            inst.transform.SetPositionAndRotation(M4At + M4Rot * pod.prefab.transform.position, M4Rot * pod.prefab.transform.rotation);
            var skyHolder = new GameObject("Skyline").transform; skyHolder.SetParent(pd); skyHolder.position = M3At;
            PrefabUtility.InstantiatePrefab(sky.prefab, skyHolder);
            // a second set, turned half round and set 640 m east: the towers stand beyond x 600, so the east edge has a skyline too
            var sky2 = new GameObject("Skyline east").transform; sky2.SetParent(pd);
            sky2.SetPositionAndRotation(new Vector3(986f, -1f, -24f), Quaternion.Euler(0f, 180f, 0f));
            PrefabUtility.InstantiatePrefab(sky.prefab, sky2);
            // kit ground east of the row and under the podium, and a two-lane kit road from the plaza to the podium's terrace
            Fill(pd, "Ground (podium)", new Rect(454, -20, 110, 160), -1.05f);
            var link = new GameObject("Link road").transform; link.SetParent(pd);
            for (float x = 444; x < 466; x += 5)
            { Fit(Road + "StreetRoad00.prefab", link, x, PodiumLinkZ - 2.5f, -1f, 0); Fit(Road + "StreetRoad01.prefab", link, x, PodiumLinkZ + 2.5f, -1f, 180); }
            foreach (var t in link.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
            var tr = root.Find("3 Megablock Row")?.GetComponentInChildren<SoTraffic>();
            if (tr)
            {
                tr.Lanes.Add(new SoTraffic.Lane { From = new Vector3(444, -0.9f, PodiumLinkZ - 2.5f), To = new Vector3(466, -0.9f, PodiumLinkZ - 2.5f), Speed = 8, Cars = 1 });
                tr.Lanes.Add(new SoTraffic.Lane { From = new Vector3(466, -0.9f, PodiumLinkZ + 2.5f), To = new Vector3(444, -0.9f, PodiumLinkZ + 2.5f), Speed = 8, Cars = 1 });
            }
            // the city floor and the reflection probe reach the new edges
            var floor = root.Find("City floor");
            if (floor) { floor.position = new Vector3(500f, -1.2f, 0f); floor.localScale = new Vector3(170f, 1f, 90f); }
            var probe = root.Find("Reflections");
            if (probe) { probe.position = new Vector3(270f, 20f, 40f); probe.GetComponent<ReflectionProbe>().size = new Vector3(880f, 160f, 300f); }
            AddSeams(root);
            StripTopDown(root);
            Lean(root);
            LightAds();
            TrimStuckLanes(root);
            EditorSceneManager.SaveScene(scene, M1Path);
            return new SoLevel { Name = "Undercity rebuild", Scene = M1Path, Note = M2Note + "; M4 podium (Neon High City's sky platform) with the Uplink terminal" };
        }

        // Black ad screens (2026-12-01): the ADS folder's Advert* materials are plain posters with no emission (the demos lit them with a
        // bake). At night, in real time, they read as black panels. Each gets its own texture as the emission map; the mask overlays stay.
        public static int LightAds()
        {
            int n = 0;
            foreach (var g in AssetDatabase.FindAssets("t:Material Advert", new[] { "Assets/_DLNK/Neon City/Source/Materials/Manmade/Decals/ADS" }))
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g));
                if (!m || !m.HasProperty("_BaseMap") || !m.HasProperty("_EmissionMap")) continue;
                var tex = m.GetTexture("_BaseMap");
                if (!tex || tex.name.StartsWith("AdMask") || tex.name.StartsWith("Noise")) continue;
                // the toon profile scales each glowing material against the colour it first saw (see PinGlow)
                // Advert07 (VerticalAd15) is 48% mean luminance with 45% of its pixels bright, the others 10 to 27% (a measure of each
                // texture): at 0.8 it is the one that burns out into a white and mint slab (M-4), so it glows at a quarter
                var glow = Color.white * (m.name == "Advert07" ? 0.2f : 0.8f);
                m.SetTexture("_EmissionMap", tex); m.SetColor("_EmissionColor", glow);
                PinGlow(m, glow);   // an entry with this value (forgetting it let each Play multiply the colour again)
                m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                EditorUtility.SetDirty(m); n++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[SailOut] LightAds: {n} poster materials lit");
            return n;
        }

        // Lanes that end in a wall (2026-12-01: three on the avenue and the row: a building at the avenue's south edge, the bridge's
        // underside wall, an ad pillar). Each ground lane is walked with Bell-E's controller from its start; where the controller stops
        // short, the lane ends 3 m before that point (cars do not drive into walls either), and a lane under 30 m long is dropped.
        static void TrimStuckLanes(Transform root)
        {
            Physics.SyncTransforms();
            int cut = 0, dropped = 0;
            foreach (var tr in root.GetComponentsInChildren<SoTraffic>(true))
            {
                var keep = new List<SoTraffic.Lane>();
                foreach (var ln in tr.Lanes)
                {
                    if (ln.Air || (ln.Loop != null && ln.Loop.Length > 0)) { keep.Add(ln); continue; }
                    var d = ln.To - ln.From; d.y = 0; float len = d.magnitude;
                    if (len < 1f) { keep.Add(ln); continue; }
                    d /= len;
                    float reached = WalkReach(ln.From + Vector3.up * 0.2f, d, len);
                    if (reached >= len - 4f) { keep.Add(ln); continue; }
                    if (reached < 30f) { dropped++; continue; }
                    float use = reached - 3f;
                    ln.To = new Vector3(ln.From.x + d.x * use, ln.To.y, ln.From.z + d.z * use);
                    ln.Cars = Mathf.Max(1, Mathf.RoundToInt(ln.Cars * use / len));
                    keep.Add(ln); cut++;
                }
                tr.Lanes = keep;
            }
            Debug.Log($"[SailOut] TrimStuckLanes: {cut} lanes shortened, {dropped} dropped");
        }

        // How far Bell-E's controller (the real one: 8.6 x 1.8 at scale 0.4348, step 1.2, slope 50, skin 0.1) walks along `d` from `from`.
        public static float WalkReach(Vector3 from, Vector3 d, float len)
        {
            var go = new GameObject("walk"); go.transform.localScale = Vector3.one * 0.4348f; go.transform.position = from;
            var cc = go.AddComponent<CharacterController>(); cc.height = 8.6f; cc.radius = 1.8f; cc.center = new Vector3(0, 4.4f, 0); cc.stepOffset = 1.2f; cc.slopeLimit = 50f; cc.skinWidth = 0.1f;
            Physics.SyncTransforms();
            var last = go.transform.position; int still = 0;
            for (int i = 0; i < (int)(len / 0.2f) + 5; i++)
            {
                cc.Move(d * 0.2f + Vector3.down * 0.05f);
                var p = go.transform.position;
                float dm = Vector3.Distance(new Vector3(p.x, 0, p.z), new Vector3(last.x, 0, last.z)); last = p;
                if (dm < 0.05f) { if (++still > 3) break; } else still = 0;
            }
            float reached = Vector3.Dot(new Vector3(go.transform.position.x - from.x, 0, go.transform.position.z - from.z), d);
            Object.DestroyImmediate(go);
            return reached;
        }

        // The Uplink run's relays and terminal on the rebuilt map (y is where the beacon search starts; it drops to the floor). Exactly 3
        // relays as the GDD places them (plan 2026-12-01 task M-1), west to east along the route, spread so they pull the Krew across the map:
        //  1. a slum roof: the 7.4 to 8.7 m roof of the building at (-34..-28, -8..6), one jet-jump (3.75 m jump + 4.8 m burst = 8.5 m)
        //     up from the street cell (-26, 0.1, 0) beside it; the roof is also walkable (the controller climbs it from the street);
        //  2. the overpass: the elevated deck over the avenue's east-west artery at (160, 7.0, 41), reached by a kit-concrete ramp
        //     from the south (z 13 to 29) or the north (z 53 to 69) and clear of the street under it (6.2 m under the deck);
        //  3. the megablock row's plaza: the 32 m open square at (426, -1, 62) on the road to the podium.
        // Splice reach is 7 m across, 4 m up or down, so each is spliced from its own deck or roof and not from the street under it.
        public static ((string name, Vector3 at)[] relays, Vector3 terminal) UplinkSpots() => (new[]
        {
            ("Relay slum roof", new Vector3(-31f, 40f, -1f)),
            ("Relay overpass", new Vector3(OverpassX, 40f, OverpassZ)),
            ("Relay megablock plaza", new Vector3(426f, 40f, 62f)),
        }, new Vector3(485f, 40f, 62f));   // M4: the podium's top deck (floor 5.2 m; 9 m of open deck round it)

        // The overpass (task M-1): a kit-concrete deck 7 m over the avenue's artery (z 36 to 46) with a ramp at each end. Where the demo
        // has no walkable elevated street at jump height (its High Street is at 18.9 m), this is the one built piece of the route:
        // slabs and piers with the avenue's own ground material, 6.2 m of headroom under the deck so the mech still walks the artery.
        public const float OverpassX = 160f, OverpassZ = 41f;
        const float DeckTop = 7f, DeckHalf = 12f, DeckWidth = 8f, StreetY = -1f, RampRun = 16f;

        // Cables and wires (task M-2): the demos' cable bundles carry mesh colliders, and Bell-E's controller walks up them and along them
        // in the air 5 m over the avenue (the walk test found a route over one). They are thin props: no collision at all.
        public static int NoCableColliders(Transform root)
        {
            int n = 0;
            foreach (var c in root.GetComponentsInChildren<Collider>(true).ToArray())
            {
                bool cable = false;
                for (var t = c.transform; t != null && t != root; t = t.parent)
                    if (t.name.StartsWith("Cable") || t.name.StartsWith("Wire") || t.name.StartsWith("Line0")) { cable = true; break; }
                if (cable) { Object.DestroyImmediate(c); n++; }
            }
            Physics.SyncTransforms();
            Debug.Log($"[SailOut] NoCableColliders: {n} cable colliders removed");
            return n;
        }

        [MenuItem("Metr0niks/SailOut/Remove Cable Colliders (needs M2 scene)")]
        static void NoCableMenu()
        {
            var scene = EditorSceneManager.OpenScene(M1Path, OpenSceneMode.Single);
            NoCableColliders(scene.GetRootGameObjects().First(g => g.name == "Undercity (rebuild)").transform);
            EditorSceneManager.SaveScene(scene, M1Path);
        }

        [MenuItem("Metr0niks/SailOut/Add Overpass (needs M2 scene)")]
        static void AddOverpassMenu()
        {
            var scene = EditorSceneManager.OpenScene(M1Path, OpenSceneMode.Single);
            AddOverpass(scene.GetRootGameObjects().First(g => g.name == "Undercity (rebuild)").transform);
            EditorSceneManager.SaveScene(scene, M1Path);
        }

        public static void AddOverpass(Transform root)
        {
            var old = root.Find("Overpass"); if (old) Object.DestroyImmediate(old.gameObject);
            var op = new GameObject("Overpass").transform; op.SetParent(root);
            var tile = AssetDatabase.LoadAssetAtPath<GameObject>(Terrain + "CityTerrain_Base_10x10.prefab");
            var mat = tile ? tile.GetComponentInChildren<Renderer>().sharedMaterial : null;
            GameObject Box(string name, Vector3 centre, Vector3 size, Quaternion rot)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = name; g.transform.SetParent(op);
                g.transform.SetPositionAndRotation(centre, rot); g.transform.localScale = size; g.isStatic = true;
                if (mat) g.GetComponent<Renderer>().sharedMaterial = mat;
                return g;
            }
            float z0 = OverpassZ - DeckHalf, z1 = OverpassZ + DeckHalf, t = 0.8f, rise = DeckTop - StreetY;
            var deck = Box("Deck", new Vector3(OverpassX, DeckTop - t / 2, OverpassZ), new Vector3(DeckWidth, t, 2 * DeckHalf), Quaternion.identity);
            if (KitDeck(op)) deck.GetComponent<Renderer>().enabled = false;   // M-3: the kit slab is the surface; the box stays as the collider
            float ang = Mathf.Atan2(rise, RampRun) * Mathf.Rad2Deg, len = Mathf.Sqrt(rise * rise + RampRun * RampRun), s = Mathf.Sin(ang * Mathf.Deg2Rad), c = Mathf.Cos(ang * Mathf.Deg2Rad);
            // south ramp rises toward +z, north ramp toward -z; each slab's top surface runs from the street to the deck's edge
            Box("Ramp south", new Vector3(OverpassX, (StreetY + DeckTop) / 2, z0 - RampRun / 2) + new Vector3(0, -c, s) * (t / 2), new Vector3(DeckWidth, t, len + 0.4f), Quaternion.Euler(-ang, 0, 0));
            Box("Ramp north", new Vector3(OverpassX, (StreetY + DeckTop) / 2, z1 + RampRun / 2) + new Vector3(0, -c, -s) * (t / 2), new Vector3(DeckWidth, t, len + 0.4f), Quaternion.Euler(ang, 0, 0));
            // piers under the deck's corners, clear of the street, and a low kerb along both deck edges
            foreach (var px in new[] { -1f, 1f }) foreach (var pz in new[] { z0 + 2.5f, z1 - 2.5f })
                Box("Pier", new Vector3(OverpassX + px * (DeckWidth / 2 - 0.7f), (DeckTop - t + StreetY - 0.5f) / 2, pz), new Vector3(1.2f, DeckTop - t - StreetY + 0.5f, 1.2f), Quaternion.identity);
            foreach (var px in new[] { -1f, 1f })
                Box("Kerb", new Vector3(OverpassX + px * (DeckWidth / 2 - 0.15f), DeckTop + 0.4f, OverpassZ), new Vector3(0.3f, 0.8f, 2 * DeckHalf), Quaternion.identity);
            Physics.SyncTransforms();
            Debug.Log($"[SailOut] Overpass: deck {DeckTop} m at ({OverpassX}, {OverpassZ}), ramps {RampRun} m, {ang:0.0} degrees");
        }

        // M-3: the overpass deck's visible surface from Neon High City's PlatformBridge00_5x5 (the floating platform bridge: concrete tile
        // top, white trim, panelled sides). Only its two slab layers are used (its crystal fence and colliders are left out): 5 tiles along
        // the deck, three 2.5 m slab columns across it stretched to the 8 m width, top at the deck's height. The box under it keeps the
        // collider (and the deck's height) as built.
        const string BridgePiece = "Assets/_DLNK/Neon City/[Prefabs]/City Builder/1_Premade/High City/Platform Floating/PlatformBridge00_5x5.prefab";
        static bool KitDeck(Transform op)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(BridgePiece);
            if (!pf) return false;
            var holder = new GameObject("Kit deck").transform; holder.SetParent(op);
            float lenScale = 2 * DeckHalf / 25f, widScale = DeckWidth / 7.5f;
            var rot = Quaternion.Euler(0, 90, 0);   // the piece's length runs along x; the deck's along z
            int n = 0;
            for (int tile = 0; tile < 5; tile++)
                for (int col = 0; col < 3; col++)
                    foreach (var top in new[] { true, false })
                    {
                        var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, holder);
                        go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); go.transform.localScale = Vector3.one;
                        PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                        // keep one slab child: top layer ("...b_5") or bottom layer, the +z or -z column of the piece (col 1 reuses -z)
                        Transform keep = null;
                        foreach (var r in go.GetComponentsInChildren<Renderer>())
                            if (r.name.StartsWith(top ? "PlatformBorder00b_5" : "PlatformBorder00_5") && (keep == null || (col == 0 ? r.bounds.center.z > keep.GetComponent<Renderer>().bounds.center.z : r.bounds.center.z < keep.GetComponent<Renderer>().bounds.center.z)))
                                keep = r.transform;
                        if (!keep) { Object.DestroyImmediate(go); continue; }
                        var c0 = keep.GetComponent<Renderer>().bounds.center;   // piece root at identity: centre of the slab in root space
                        foreach (var ch in go.GetComponentsInChildren<Transform>(true).Where(x => x != go.transform && x != keep && !keep.IsChildOf(x) && !x.IsChildOf(keep)).ToArray())
                            if (ch) Object.DestroyImmediate(ch.gameObject);
                        foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                        go.transform.localScale = new Vector3(lenScale, 1f, widScale);
                        go.transform.rotation = rot;
                        // slab centre -> target: tile along the deck (z), column across it (x), top layer top at DeckTop (centre -0.5 below), bottom under it
                        float z = OverpassZ - DeckHalf + (tile + 0.5f) * 2 * DeckHalf / 5f, x = OverpassX + (col - 1) * DeckWidth / 3f, y = DeckTop - (top ? 0.5f : 1.5f);
                        go.transform.position = new Vector3(x, y, z) - rot * Vector3.Scale(c0, go.transform.localScale);
                        foreach (var t in go.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
                        n++;
                    }
            Debug.Log($"[SailOut] Overpass kit deck: {n} slab pieces");
            return n > 0;
        }

        // M-3 seams (visual critic along the route, 2026-12-01). (1) The slums island's floor is the demo's pool: "Water 1", 116 m of
        // near-black stylized water at -0.87 that the mech walks on (collider) and that read as a hole in the street; it gets a lit
        // dark-teal colour. (2) A one-tile band of kit ground just inside the island's ring (under the island's own floor) closes the
        // 1 to 2 m crack between the island's edge and the ring ground where the city floor (-1.2) showed through along the north and
        // west edges. Idempotent.
        const string WaterMat = "Assets/_DLNK/Neon City/Source/Materials/Special/Misc/Water 1.mat";
        public static void AddSeams(Transform root)
        {
            var w = AssetDatabase.LoadAssetAtPath<Material>(WaterMat);
            if (w)
            {
                var c = new Color(0.025f, 0.06f, 0.09f);
                foreach (var prop in new[] { "_BaseColor", "_Color" }) if (w.HasProperty(prop)) w.SetColor(prop, c);
                if (w.HasProperty("_ColorDim")) w.SetColor("_ColorDim", new Color(0.03975f, 0.03625f, 0.09125f, 0.725f));
                if (w.HasProperty("_EmissionColor")) { w.SetColor("_EmissionColor", new Color(0.004f, 0.012f, 0.02f)); w.EnableKeyword("_EMISSION"); w.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; }
                EditorUtility.SetDirty(w); AssetDatabase.SaveAssets();
            }
            var old = root.Find("Seam ground"); if (old) Object.DestroyImmediate(old.gameObject);
            var holder = new GameObject("Seam ground").transform; holder.SetParent(root);
            var ring = new Rect(-76, -60, 140, 140); float reach = 30f;   // as M1(): Ground(root, ring, -1.05, 30)
            var outer = new Rect(ring.xMin - reach, ring.yMin - reach, ring.width + 2 * reach, ring.height + 2 * reach);
            var inner = new Rect(ring.xMin + 6, ring.yMin + 6, ring.width - 12, ring.height - 12);
            var deep = new Rect(ring.xMin + 16, ring.yMin + 16, ring.width - 32, ring.height - 32);
            int tiles = 0;
            for (float x = outer.xMin; x < outer.xMax; x += 10)
                for (float z = outer.yMin; z < outer.yMax; z += 10)
                {
                    var ctr = new Vector2(x + 5, z + 5);
                    if (!inner.Contains(ctr) || deep.Contains(ctr)) continue;
                    var go = Fit(Terrain + "CityTerrain_Base_10x10.prefab", holder, ctr.x, ctr.y, -1.05f, 0);
                    if (go) { go.isStatic = true; tiles++; }
                }
            Physics.SyncTransforms();
            Debug.Log($"[SailOut] AddSeams: water lit, {tiles} band tiles");
        }

        // Every TopDown Wizard script left in the built level is removed (Play logged a NullReferenceException from
        // TDZoneTrigger.OnTriggerEnter: the demos' zone logic needs its scene manager, and Section() only disabled the scripts on lifted
        // sections, not on kit pieces placed by Fit or the skyline). Components, not just enabled flags.
        public static int StripTopDown(Transform root)
        {
            int n = 0;
            foreach (var mb in root.GetComponentsInChildren<MonoBehaviour>(true).ToArray())
            {
                if (!mb) continue;
                var s = MonoScript.FromMonoBehaviour(mb);
                bool td = (s && AssetDatabase.GetAssetPath(s).Contains("TopDown Wizard")) || mb.GetType().Name.StartsWith("TDZone") || mb.GetType().Name == "TDScene";
                if (!td) continue;
                mb.enabled = false;
                try { Object.DestroyImmediate(mb); n++; } catch { }
            }
            // a script that went missing leaves an empty slot that also logs
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) { try { GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject); } catch { } }
            Debug.Log($"[SailOut] StripTopDown: {n} TopDown Wizard scripts removed");
            return n;
        }

        // M-4 edges (2026-12-01). From any route pose the city must read endless: the demos' own far buildings (the simple "BuildingDeco"
        // modules FarFakeBuildings and FarDeco use, and NeonBuilding_Decorative17/18) stand round the playable map, each
        // a little taller and further out than the one before (scaled 1.6 to 9, as the demos scale theirs, up to about 1,000 m); three rings, the third 430 m out, on the
        // city floor, which now reaches past the farthest ring. A candidate is dropped where a raycast finds an existing tower, so the
        // ring never doubles a tower of the skyline or of the slums. All towers merge into a few meshes per 450 m cell (no colliders, no
        // shadows) and the level gets a linear fog that closes the far edge into the sky's haze. Idempotent.
        const string DecoSimple = "Assets/_DLNK/Neon City/[Prefabs]/City Builder/1_Premade/Essential/Decorative/Modules/Simple/";
        const string DecoBig = "Assets/_DLNK/Neon City/[Prefabs]/City Builder/1_Premade/Neon Buildings/Decorative/Buildings/";
        [MenuItem("Metr0niks/SailOut/Add Edges and Ad Tone (needs M4 scene)")]
        static void AddEdgesMenu()
        {
            var scene = EditorSceneManager.OpenScene(M1Path, OpenSceneMode.Single);
            var root = scene.GetRootGameObjects().First(g => g.name == "Undercity (rebuild)").transform;
            AddEdges(root); LightAds();
            EditorSceneManager.SaveScene(scene, M1Path);
        }

        public static void AddEdges(Transform root)
        {
            var old = root.Find("Far ring"); if (old) Object.DestroyImmediate(old.gameObject);
            Physics.SyncTransforms();
            var holder = new GameObject("Far ring").transform; holder.SetParent(root);
            var ps = root.gameObject.scene.GetPhysicsScene();
            // (distance beyond the map's rect, step along the ring, scale range, prefabs)
            var mid = new[] { "BuildingDeco003c", "BuildingDeco003b", "BuildingDeco003e", "BuildingDeco002b", "BuildingDeco004b", "BuildingDeco003f", "BuildingDeco01b", "BuildingDeco003g" };
            var tall = new[] { "BuildingDeco00", "BuildingDeco00b", "BuildingDeco003c", "BuildingDeco01b", "BuildingDeco003f" };
            var rings = new (float d, float step, float s0, float s1, string[] pf, bool big)[]
            {
                (110f, 52f, 1.6f, 3.2f, mid, false),
                (250f, 80f, 3.0f, 5.5f, tall.Concat(mid.Take(3)).ToArray(), true),
                (430f, 125f, 5.0f, 9.0f, new[] { "BuildingDeco00", "BuildingDeco00b", "BuildingDeco003c" }, false),
            };
            var map = new Rect(-80, -65, 650, 210);   // x -80..570, z -65..145: the ground the mech can reach
            var rnd = new System.Random(2026);
            int placed = 0, skipped = 0;
            foreach (var ring in rings)
            {
                var r = new Rect(map.xMin - ring.d, map.yMin - ring.d, map.width + 2 * ring.d, map.height + 2 * ring.d);
                float perim = 2 * (r.width + r.height);
                for (float s = 0; s < perim; s += ring.step * (0.8f + 0.4f * (float)rnd.NextDouble()))
                {
                    Vector2 p;   // a point at arc length s along the rect's edge, then pushed out or in by a quarter step
                    if (s < r.width) p = new Vector2(r.xMin + s, r.yMin);
                    else if (s < r.width + r.height) p = new Vector2(r.xMax, r.yMin + s - r.width);
                    else if (s < 2 * r.width + r.height) p = new Vector2(r.xMax - (s - r.width - r.height), r.yMax);
                    else p = new Vector2(r.xMin, r.yMax - (s - 2 * r.width - r.height));
                    var toC = (map.center - p).normalized;
                    p -= toC * ring.step * 0.5f * ((float)rnd.NextDouble() - 0.5f);
                    string name = ring.big && rnd.NextDouble() < 0.25 ? (rnd.NextDouble() < 0.5 ? "NeonBuilding_Decorative17" : "NeonBuilding_Decorative18") : ring.pf[rnd.Next(ring.pf.Length)];
                    float sc = name.StartsWith("NeonBuilding") ? 0.9f + 0.8f * (float)rnd.NextDouble() : ring.s0 + (ring.s1 - ring.s0) * (float)rnd.NextDouble();
                    var pf = AssetDatabase.LoadAssetAtPath<GameObject>((name.StartsWith("NeonBuilding") ? DecoBig : DecoSimple) + name + ".prefab");
                    if (!pf) continue;
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, holder);
                    PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                    foreach (var lg in go.GetComponentsInChildren<LODGroup>(true)) Object.DestroyImmediate(lg);
                    foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                    go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0, 90 * rnd.Next(4), 0));
                    go.transform.localScale = Vector3.one * sc;
                    var rs = go.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) { Object.DestroyImmediate(go); continue; }
                    var b = rs[0].bounds; foreach (var q in rs) b.Encapsulate(q.bounds);
                    go.transform.position = new Vector3(p.x - b.center.x, -1.6f - b.min.y, p.y - b.center.z);
                    b.center += go.transform.position;
                    // taken? nine rays down over the footprint: a hit on anything but the floor and the kit ground is a tower already there
                    bool taken = false;
                    for (int ix = -1; ix <= 1 && !taken; ix++) for (int iz = -1; iz <= 1 && !taken; iz++)
                    {
                        var o = new Vector3(b.center.x + ix * b.extents.x * 0.9f, 3000f, b.center.z + iz * b.extents.z * 0.9f);
                        foreach (var h in ps.Raycast(o, Vector3.down, out var hit, 4000f, ~0, QueryTriggerInteraction.Ignore) ? new[] { hit } : new RaycastHit[0])
                            if (h.point.y > 4f) taken = true;
                    }
                    if (taken) { Object.DestroyImmediate(go); skipped++; continue; }
                    // a stand-in box so the next candidate sees this one
                    var bc = go.AddComponent<BoxCollider>(); bc.center = go.transform.InverseTransformPoint(b.center); bc.size = new Vector3(b.size.x / sc, b.size.y / sc, b.size.z / sc);
                    Physics.SyncTransforms();
                    placed++;
                }
            }
            foreach (var c in holder.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            StripTopDown(holder);
            int merged = Merge(holder.gameObject, "M4_FarRing", 450f);
            foreach (var r in holder.GetComponentsInChildren<Renderer>(true)) { r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; }
            // the floor reaches past the farthest ring; the level's fog closes what is left of the far edge
            var floor = root.Find("City floor");
            if (floor) { floor.position = new Vector3(250f, -1.2f, 40f); floor.localScale = new Vector3(250f, 1f, 180f); }
            ToneHoloAds(root);
            TameWater();
            Debug.Log($"[SailOut] AddEdges: {placed} far towers placed ({skipped} dropped, a tower stood there), {merged} renderers merged");
        }

        // The far edge's blend into the haze is the toon look's own distance pass (Flat Kit: starts 25 m, full at 420 m) and the sky's
        // gradient: the pack's FlatKit/Stylized Surface has no scene-fog support, so a RenderSettings fog would change nothing on the towers.

        // The overexposed hologram ad on the megablock plaza (kr0's "NUEVA CIUDAD NEON" slab, Ad_Holo02 Variant beside the path to the
        // podium, 22 m up): its HoloAds02/03 materials glow at 10 and the quads are 7.5 by 12 m, so close up the white stripes burn out.
        // Only the holograms on the plaza (x 380 to 470) get their own copies at 25% (the avenue's two Ad_Holo02 keep the pack's value).
        static void ToneHoloAds(Transform root)
        {
            var copies = new Dictionary<string, Material>(); int n = 0;
            foreach (var t in root.GetComponentsInChildren<Transform>(true).Where(x => x.name == "Ad_Holo02 Variant" && x.position.x > 380f && x.position.x < 470f))
                foreach (var r in t.GetComponentsInChildren<Renderer>(true))
                {
                    var ms = r.sharedMaterials; bool ch = false;
                    for (int i = 0; i < ms.Length; i++)
                    {
                        var m = ms[i];
                        // (a slot whose copy was replaced earlier in this pass reads null: the hologram's first two quads are HoloAds02, the last two HoloAds03)
                        string src = m ? (m.name.StartsWith("M4_Holo_") ? m.name.Substring(8) : m.name) : (r.name == "Quad" || r.name == "Quad (1)" ? "HoloAds02" : "HoloAds03");
                        var orig = AssetDatabase.FindAssets("t:Material " + src, new[] { "Assets/_DLNK/Neon City/Source/Materials" })
                            .Select(g => AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g))).FirstOrDefault(x => x && x.name == src);
                        if (!orig || !orig.HasProperty("_EmissionColor")) continue;
                        if (!copies.TryGetValue(src, out var c))
                        {
                            string path = $"{SectionDir}/M4_Holo_{src}.mat";
                            c = AssetDatabase.LoadAssetAtPath<Material>(path);
                            bool fresh = !c;
                            if (fresh) c = new Material(orig) { name = "M4_Holo_" + src };
                            var e = orig.GetColor("_EmissionColor");
                            c.SetColor("_EmissionColor", new Color(Mathf.Min(e.r, 10f), Mathf.Min(e.g, 10f), Mathf.Min(e.b, 10f), 1f) * 0.25f);
                            if (fresh) AssetDatabase.CreateAsset(c, path); else EditorUtility.SetDirty(c);
                            copies[src] = c;
                        }
                        ms[i] = c; ch = true; n++;
                    }
                    if (ch) r.sharedMaterials = ms;
                }
            AssetDatabase.SaveAssets();
            Debug.Log($"[SailOut] ToneHoloAds: {n} plaza hologram slots on {copies.Count} material copies at 25%");
        }

        // The toon profile scales every glowing material by GlowBoost against the value it first saw, and that value is whatever the
        // material holds then. A material whose entry is missing is read again at its already boosted value in the next Play, so each Play
        // ratcheted it by 2.5 (2026-12-01: 25 Plays left the Advert* posters at 7e9 and the seam water, M-3's "dark teal", pale cyan).
        // Entries are therefore written with the intended value, which a Play only multiplies once.
        static void PinGlow(Material m, Color baseGlow)
        {
            var prof = SoMaterials.Profile(); if (!prof) return;
            int gi = prof.GlowMats.IndexOf(m);
            if (gi >= 0) prof.GlowBase[gi] = baseGlow; else { prof.GlowMats.Add(m); prof.GlowBase.Add(baseGlow); }
            EditorUtility.SetDirty(prof);
        }

        static void TameWater()
        {
            var w = AssetDatabase.LoadAssetAtPath<Material>(WaterMat); if (!w) return;
            var e = new Color(0.004f, 0.012f, 0.02f);
            if (w.HasProperty("_EmissionColor")) { w.SetColor("_EmissionColor", e); w.EnableKeyword("_EMISSION"); }
            PinGlow(w, e);
            EditorUtility.SetDirty(w); AssetDatabase.SaveAssets();
        }

        [MenuItem("Metr0niks/SailOut/Add Overpass and Seams (needs M4 scene)")]
        static void AddSeamsMenu()
        {
            var scene = EditorSceneManager.OpenScene(M1Path, OpenSceneMode.Single);
            var root = scene.GetRootGameObjects().First(g => g.name == "Undercity (rebuild)").transform;
            AddOverpass(root); AddSeams(root); StripTopDown(root);
            EditorSceneManager.SaveScene(scene, M1Path);
        }

        // ---- V-1 (plan 2026-12-01 round 2): the four State vaults and the start shop ----
        // Each vault is a kit gate (Neon City GateLarge00: two metal leaves, 6.5 x 3.8 m at scale 1.3, its own scripts and trigger stripped)
        // set flush in a real wall with a concrete frame, an empty "Vault" marker at the door's floor (forward pointing out) and two camera
        // spots 12 to 24 m from the door and 8 to 12 m up with a clear line to the door (a wall bracket where a wall is at hand, else a pole).
        // The packs have no camera prop, so a camera is a small dark box with a red lens. The spots below were found with a physics scan
        // (flat 6 m wall, 10 m clear approach on flat ground, 20 to 60 m off the route) and the cameras by a line-of-sight search; the podium
        // has no wall at street level (its deck floats), so its vault is a free-standing concrete block on the open ground east of it.
        const string GatePath = "Assets/_DLNK/Neon City/[Prefabs]/City Builder/3_Active/Doors/GateLarge00/GateLarge00 Variant.prefab";
        const string DoorPath = "Assets/_DLNK/Neon City/[Prefabs]/City Builder/3_Active/Doors/Door 01/Door01 Variant 0.prefab";
        const string HoloPath = "Assets/_DLNK/Neon City/[Prefabs]/City Builder/2_Deco/Street Deco/Street Ads/Hologram/Ad_Holo00.prefab";
        const float GateScale = 1.3f;

        public static (string name, Vector3 door, Vector3 forward, Vector3 camera1, Vector3 camera2)[] VaultSpots() => new[]
        {
            ("Vault slums", new Vector3(10f, 0.1f, 30.9f), Vector3.forward, new Vector3(-2.7f, 10.1f, 44.7f), new Vector3(20f, 10.1f, 45f)),
            ("Vault avenue", new Vector3(189f, -1f, 13.9f), Vector3.forward, new Vector3(184.7f, 9f, 29.8f), new Vector3(195.3f, 9f, 29.1f)),
            ("Vault megablock row", new Vector3(383.7f, -1f, 11f), Vector3.right, new Vector3(388f, 9f, 28.2f), new Vector3(399f, 9f, 2.9f)),
            ("Vault podium", new Vector3(519.8f, -1.1f, 62f), Vector3.left, new Vector3(503.7f, 8.9f, 57.7f), new Vector3(503.7f, 8.9f, 66.3f)),
        };

        static Material VMat(string name, Color c, bool unlit = false)
        {
            string path = $"{SectionDir}/V1_{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit")) { name = "V1_" + name }; AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", c); if (!unlit && m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.25f);
            EditorUtility.SetDirty(m); return m;
        }

        static GameObject VProp(Transform parent, PrimitiveType t, string name, Vector3 localPos, Vector3 scale, Material mat, bool collider = true)
        {
            var g = GameObject.CreatePrimitive(t); g.name = name; g.transform.SetParent(parent, false);
            g.transform.localPosition = localPos; g.transform.localScale = scale; g.isStatic = true;
            if (mat) g.GetComponent<Renderer>().sharedMaterial = mat;
            if (!collider) Object.DestroyImmediate(g.GetComponent<Collider>());
            return g;
        }

        // A camera: a dark box with a red lens looking at `target`, on a wall bracket when a wall is within 1.6 m, else on a pole from the ground.
        static void VCam(Transform parent, string name, Vector3 at, Vector3 target, PhysicsScene ps, Material steel, Material led)
        {
            var cam = new GameObject(name).transform; cam.SetParent(parent, true); cam.position = at;
            cam.rotation = Quaternion.LookRotation((target - at).normalized, Vector3.up);
            VProp(cam, PrimitiveType.Cube, "Body", Vector3.zero, new Vector3(0.5f, 0.45f, 1.0f), steel);
            VProp(cam, PrimitiveType.Sphere, "Lens", new Vector3(0, 0, 0.5f), Vector3.one * 0.3f, led, false);
            bool wall = false;
            foreach (var d in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back })
                if (ps.Raycast(at, d, out var h, 1.6f, ~0, QueryTriggerInteraction.Ignore) && Mathf.Abs(h.normal.y) < 0.2f)
                {
                    var arm = VProp(parent, PrimitiveType.Cube, name + " bracket", Vector3.zero, new Vector3(0.25f, 0.25f, h.distance + 0.3f), steel);
                    arm.transform.SetPositionAndRotation((at + h.point) / 2f, Quaternion.LookRotation(d, Vector3.up)); wall = true; break;
                }
            if (!wall && ps.Raycast(at + Vector3.down * 0.3f, Vector3.down, out var gh, 40f, ~0, QueryTriggerInteraction.Ignore))
            {
                float len = at.y - 0.3f - gh.point.y;
                var pole = VProp(parent, PrimitiveType.Cylinder, name + " pole", Vector3.zero, new Vector3(0.35f, len / 2f, 0.35f), steel);
                pole.transform.position = new Vector3(at.x, gh.point.y + len / 2f, at.z);
            }
        }

        public static void AddVaults(Transform root)
        {
            var old = root.Find("Vaults"); if (old) Object.DestroyImmediate(old.gameObject);
            Physics.SyncTransforms();
            var ps = root.gameObject.scene.GetPhysicsScene();
            var group = new GameObject("Vaults").transform; group.SetParent(root);
            var gate = AssetDatabase.LoadAssetAtPath<GameObject>(GatePath);
            var tile = AssetDatabase.LoadAssetAtPath<GameObject>(Terrain + "CityTerrain_Base_10x10.prefab");
            var concrete = tile ? tile.GetComponentInChildren<Renderer>().sharedMaterial : null;
            var steel = VMat("Steel", new Color(0.12f, 0.13f, 0.16f)); var led = VMat("Lens", new Color(1f, 0.1f, 0.1f), true);
            foreach (var v in VaultSpots())
            {
                var fwd = v.forward; var door = v.door;
                // the floor in front of the wall
                if (ps.Raycast(door + Vector3.up * 3f + fwd * 3f, Vector3.down, out var fh, 8f, ~0, QueryTriggerInteraction.Ignore)) door.y = fh.point.y;
                var vt = new GameObject(v.name).transform; vt.SetParent(group); vt.SetPositionAndRotation(door, Quaternion.LookRotation(fwd, Vector3.up));
                if (v.name.EndsWith("podium"))   // the free-standing block: 16 m wide, 10 deep, 7 tall, its face on the door plane
                {
                    SoDressPodium.VaultCompound(vt, steel);   // C-7: a kit compound (CityWalls back wall and wings, lamps) in place of the concrete box
                }
                if (gate)
                {
                    var g = (GameObject)PrefabUtility.InstantiatePrefab(gate, vt);
                    PrefabUtility.UnpackPrefabInstance(g, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                    foreach (var mb in g.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(mb);
                    foreach (var t in g.GetComponentsInChildren<Transform>(true).Where(t => t && t.name.StartsWith("[ColliderActive]")).ToArray()) Object.DestroyImmediate(t.gameObject);
                    g.name = "Gate"; g.transform.localPosition = new Vector3(0, 0, 0.2f); g.transform.localRotation = Quaternion.identity; g.transform.localScale = Vector3.one * GateScale;
                    foreach (var t in g.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
                }
                float hw = 2.5f * GateScale, hh = 2.91f * GateScale;   // half width and height of the leaves
                VProp(vt, PrimitiveType.Cube, "Jamb L", new Vector3(-hw - 0.3f, (hh + 0.5f) / 2f, 0.35f), new Vector3(0.6f, hh + 0.5f, 0.7f), concrete);
                VProp(vt, PrimitiveType.Cube, "Jamb R", new Vector3(hw + 0.3f, (hh + 0.5f) / 2f, 0.35f), new Vector3(0.6f, hh + 0.5f, 0.7f), concrete);
                VProp(vt, PrimitiveType.Cube, "Header", new Vector3(0, hh + 0.25f, 0.35f), new Vector3(2 * hw + 1.2f, 0.5f, 0.7f), concrete);
                var marker = new GameObject("Vault").transform; marker.SetParent(vt, false);   // the marker the run reads: at the door's floor, forward out
                var c = door + Vector3.up * 1.8f;
                VCam(vt, "Camera 1", v.camera1, c, ps, steel, led);
                VCam(vt, "Camera 2", v.camera2, c, ps, steel, led);
            }
            AssetDatabase.SaveAssets();
            Physics.SyncTransforms();
            Debug.Log("[SailOut] AddVaults: " + VaultSpots().Length + " vaults");
        }

        // The start shop (kr0, 2026-12-01: "one of these holograms in the starting area but much smaller, outside a cyberbr0 xxx shop"):
        // the west face of the slum block beside the insertion street (a flat wall at (-25, -17), 21 m from the insertion, on the route
        // to the first relay) gets a kit door, a lit "CYBERBR0" sign (the 0 in brand pink) and, beside it, one copy of the demo's pink
        // girl hologram (Ad_Holo00, 42 m tall in the High City demo) at a fifth of its size: 9 m, about 2.25 mechs.
        static readonly Vector3 ShopWall = new Vector3(-25f, 0f, -17f);   // on the wall face, at the floor
        static readonly Vector3 ShopNormal = Vector3.left;
        public static readonly Vector3 HoloAt = new Vector3(-30.5f, 0f, -12f);

        public static void AddStartShop(Transform root)
        {
            var old = root.Find("Start shop"); if (old) Object.DestroyImmediate(old.gameObject);
            Physics.SyncTransforms();
            var ps = root.gameObject.scene.GetPhysicsScene();
            var g0 = new GameObject("Start shop").transform; g0.SetParent(root);
            var wall = ShopWall;
            if (ps.Raycast(wall + Vector3.up * 1.5f + ShopNormal * 3f, -ShopNormal, out var wh, 6f, ~0, QueryTriggerInteraction.Ignore)) { wall.x = wh.point.x; }
            if (ps.Raycast(wall + ShopNormal * 3f + Vector3.up * 3f, Vector3.down, out var fh, 8f, ~0, QueryTriggerInteraction.Ignore)) wall.y = fh.point.y;
            g0.SetPositionAndRotation(wall, Quaternion.LookRotation(ShopNormal, Vector3.up));
            var steel = VMat("Steel", new Color(0.12f, 0.13f, 0.16f));
            var pink = VMat("NeonPink", new Color(1f, 0.31f, 0.6f), true); var cyan = VMat("NeonCyan", new Color(0.25f, 0.95f, 1f), true);
            var tile = AssetDatabase.LoadAssetAtPath<GameObject>(Terrain + "CityTerrain_Base_10x10.prefab");
            var concrete = tile ? tile.GetComponentInChildren<Renderer>().sharedMaterial : null;
            // shop door, a metre proud of nothing: flush on the wall with a frame
            var door = AssetDatabase.LoadAssetAtPath<GameObject>(DoorPath);
            if (door)
            {
                var d = (GameObject)PrefabUtility.InstantiatePrefab(door, g0);
                PrefabUtility.UnpackPrefabInstance(d, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                foreach (var mb in d.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(mb);
                d.name = "Shop door"; d.transform.localPosition = new Vector3(0, 0, 0.1f); d.transform.localScale = Vector3.one * 1.3f;
                foreach (var t in d.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
            }
            // sign: backing board, neon border, the text
            float sy = 5.3f;
            VProp(g0, PrimitiveType.Cube, "Sign board", new Vector3(0, sy, 0.2f), new Vector3(6.6f, 1.7f, 0.3f), steel);
            foreach (var s in new[] { -1f, 1f })
            {
                VProp(g0, PrimitiveType.Cube, "Sign edge h", new Vector3(0, sy + s * 0.78f, 0.4f), new Vector3(6.4f, 0.07f, 0.06f), pink, false);
                VProp(g0, PrimitiveType.Cube, "Sign edge v", new Vector3(s * 3.1f, sy, 0.4f), new Vector3(0.07f, 1.5f, 0.06f), pink, false);
            }
            var tgo = new GameObject("Sign text"); tgo.transform.SetParent(g0, false);
            tgo.transform.localPosition = new Vector3(0, sy, 0.45f); tgo.transform.localRotation = Quaternion.Euler(0, 180, 0);   // text faces -z, out along the normal
            var tm = tgo.AddComponent<TextMesh>(); var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tm.font = font; tm.text = "CYBERBR<color=#ff4f9a>0</color>"; tm.richText = true; tm.fontStyle = FontStyle.Bold; tm.fontSize = 64; tm.characterSize = SignChar;
            tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.color = new Color(0.25f, 0.95f, 1f);
            tgo.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            SoDressGround.DepthTestSign(tgo);   // A-6: depth-tested, back-culled text instead of the GUI shader
            var lt = new GameObject("Sign light").AddComponent<Light>(); lt.transform.SetParent(g0, false); lt.transform.localPosition = new Vector3(0, sy, 3f);
            lt.type = LightType.Point; lt.color = new Color(1f, 0.31f, 0.6f); lt.range = 16f; lt.intensity = 6f; lt.shadows = LightShadows.None;
            // the hologram
            var holo = AssetDatabase.LoadAssetAtPath<GameObject>(HoloPath);
            if (holo)
            {
                var h = (GameObject)PrefabUtility.InstantiatePrefab(holo, g0);
                h.name = "Start hologram"; h.transform.SetParent(g0, true);
                float hy = HoloAt.y; if (ps.Raycast(HoloAt + Vector3.up * 3f, Vector3.down, out var hh, 8f, ~0, QueryTriggerInteraction.Ignore)) hy = hh.point.y;
                h.transform.position = new Vector3(HoloAt.x, hy + 4.5f, HoloAt.z);
                h.transform.rotation = Quaternion.Euler(0, HoloYaw, 0); h.transform.localScale = new Vector3(1.41f, 1.41f, 0.4f);
            }
            Physics.SyncTransforms();
            Debug.Log("[SailOut] AddStartShop: shop at " + wall + ", hologram at " + HoloAt);
        }
        const float SignChar = 0.12f, HoloYaw = 280f;

        [MenuItem("Metr0niks/SailOut/Add Vaults and Start Shop (needs M5 scene)")]
        static void AddVaultsMenu()
        {
            var scene = EditorSceneManager.OpenScene(M1Path, OpenSceneMode.Single);
            var root = scene.GetRootGameObjects().First(g => g.name == "Undercity (rebuild)").transform;
            AddVaults(root); AddStartShop(root);
            EditorSceneManager.SaveScene(scene, M1Path);
            Debug.Log("[SailOut] vaults and shop added; " + SoUplinkScene.Build());
        }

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
            ("Podium terrace", new Vector3(467f, 1.9f, 61f), "repair", false),   // M4: the street-level terrace at the foot of the stairs
            ("Podium deck north", new Vector3(484f, 5.3f, 32f), "overdrive", true),
            ("Podium deck south", new Vector3(486f, 5.3f, 74f), "repair", true),
        };

        // Orb drone spawn spots (workstream A): in the air over the streets, 14 m up, clear of buildings (sphere check 2.5 m), a street below.
        public static Vector3[] DroneSpots() => new[]
        {
            new Vector3(-8.2f, 14f, -29.2f), new Vector3(15f, 14f, 35f),      // slums
            new Vector3(130f, 14f, -30f), new Vector3(170f, 14f, 40f), new Vector3(215f, 14f, -20f),   // avenue
            new Vector3(290f, 14f, 50f), new Vector3(345f, 14f, -60f), new Vector3(420f, 14f, 40f),    // megablock row
            new Vector3(484f, 14f, 32f), new Vector3(486f, 14f, 66f),    // podium deck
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

        static int Merge(GameObject go, string name, float cell = 80f)
        {
            float Cell = cell;   // 40 m cells left 6,000 draws with the avenue in; 80 m halves that and culling still works per block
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
