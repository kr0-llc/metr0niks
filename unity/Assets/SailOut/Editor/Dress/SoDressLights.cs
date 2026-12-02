// SailOut Uplink light pass (plan 2026-12-02-sailout-level-cohesion section 5, task C-9). Runs inside M5 after the other Dress calls and
// before Slim(), so the poles merge. Kept out of SoRebuild.cs; the one call line there is SoDressLights.Run(root).
// 1. Prune: the demo sections bring about 290 spot lights of intensity 1 to 5 (the level builder cut them from 50 so the slums would
//    not drown). They add nothing the toon look can see (mean luma moved 0 to 1 at 15 of 17 route poses when they were switched
//    off) but filled the camera: 329 visible additional lights at the north street, over Forward+'s 256. They go; the placed lamps
//    below carry the street. Lights under a "... dress" holder and lights on a piece with a script are kept.
// 2. Street lamps along the walked spine (SPINE below: the SoRoute.WalkSpine line thinned to 8 m, the last one the Check Cohesion walked),
//    every 20 m a side staggered by 10 m (15 m in the corporate row and at the plaza), by district: slums warm and mixed (kit pole, lantern,
//    bollard light), the avenue and the north street sodium orange, the row cool white with teal accents, the plaza white. No shadows, kit
//    poles keep no collider (a 4 m mech walks the whole spine).
// 3. Set pieces: uplights on the row's tower bases, four plaza floods, six podium deck floods, strips under the overpass deck.
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static SailOut.EditorTools.SoDressEastKit;

namespace SailOut.EditorTools
{
    public static class SoDressLights
    {
        const string LD = NC + "2_Deco/Lighting/";
        const string Pole002 = LD + "Lighting_Deco002_lgt.prefab";         // 5.7 m pole, arm 2.8 m, spot at 5.2 m
        const string Pole002b = LD + "Lighting_Deco002b_lgt.prefab";       // 5.7 m pole, arm 1.6 m
        const string Pole002c = LD + "Lighting_Deco002c_lgt.prefab";       // 6.8 m, 2.5 m square head
        const string Bollard001 = LD + "Lighting_Deco001_lgt.prefab";      // low kerb light, spot at 0.3 m
        const string Lantern = LD + "Deco/ChineseLamp00 Variant.prefab";     // 1.4 m lantern, no light of its own
        const string Lantern2 = LD + "Deco/ChineseLamp00b Variant.prefab";   // 1.0 m lantern, no light of its own
        const string Focus = LD + "StreetFocus00b Variant.prefab";           // 0.5 m floor spot
        const string Lumin = "Assets/_DLNK/SciFi Prop Elements/[Prefabs]/Luminary/Lighting/Element_Luminary003 Variant.prefab";   // hangs its light 3.4 m below

        static readonly Color Sodium = new Color(1f, 0.6f, 0.25f), Cool = new Color(0.85f, 0.92f, 1f), Teal = new Color(0.45f, 0.95f, 0.9f),
            White = new Color(0.92f, 0.95f, 1f), Warm = new Color(1f, 0.72f, 0.4f);
        static readonly Color[] SlumColors = { new Color(1f, 0.7f, 0.35f), new Color(1f, 0.55f, 0.3f), new Color(0.95f, 0.85f, 0.55f), new Color(0.95f, 0.5f, 0.7f), new Color(0.55f, 0.8f, 1f) };

        // the walked spine, x,y,z every 8 m
        const string Spine =
            "-5.4,0.3,-28.9;-13.4,0.16,-28.6;-17.4,0.06,-24.6;-23.4,0.16,-22.6;-28.9,0.06,-19.3;-31.8,0.16,-10.5;-35.8,-0.27,-6.5;-38.1,-0.81,1.3;-38.1,-0.81,9.3;-" +
            "40.5,-0.81,18.2;-40.5,-0.81,26.2;-40.5,-0.81,34.2;-40.5,-0.81,42.2;-44,-0.81,47.6;-49.1,-0.81,53;-48.6,-0.81,58.7;-42.6,-0.81,60.7;-36.6,-0.81,62.7;-" +
            "28.6,-0.81,62.7;-20.6,-0.81,62.7;-12.6,-0.81,62.7;-4.6,-0.81,62.7;1.2,-0.81,66.6;11.2,-0.81,66.6;19.1,-0.98,68.6;21.1,-0.81,62.6;23.1,-" +
            "0.81,56.6;27.1,-0.81,52.6;33.1,-0.81,48.6;41.1,-0.81,46.7;43.3,-0.81,38.8;47.3,-0.81,34.8;51.3,-0.81,30.8;55.3,-0.99,26.8;59.3,-0.99,22.8;63.3,-" +
            "0.99,18.8;67.3,-0.99,14.8;71.3,-0.99,10.8;75.3,-0.99,6.8;83.3,-0.99,6.8;91.3,-0.99,6.8;99.3,-0.99,6.8;108.7,-0.99,7.9;113.5,-0.99,12.7;113.5,-" +
            "0.99,20.7;117.5,-0.99,24.7;120,-0.99,33.6;127.2,-0.99,37;137.2,-0.99,37;146,-0.99,34.2;152.9,-0.94,31.4;154.8,-" +
            "0.99,22.4;156.3,0.15,15;160.5,3.27,21.2;160.5,7.14,29.2;160.5,7.06,37.2;160.5,7.06,45.2;160.5,7.03,53.2;160.5,3.03,61.2;163.3,-0.38,68.1;171.3,-" +
            "0.99,68.1;178.7,-0.99,66.7;186.7,-0.63,66.7;192.7,-0.99,64.7;202.5,-0.99,65;210.5,-0.99,65;216.5,-0.99,63;220.5,-0.99,59;224.5,-0.99,55;228.5,-" +
            "0.99,51;236.5,-0.95,51;244.5,-0.99,51;252.5,-0.94,51;259.9,-0.79,49.6;267.3,-0.94,48.1;275.3,-0.94,48.1;283.3,-0.94,48.1;291.3,-0.94,48.1;299.3,-" +
            "0.94,48.1;307.3,-0.99,48.1;315.3,-0.99,48.1;323.3,-0.99,48.1;331.3,-0.99,48.1;340.4,-0.99,49.6;348.4,-0.99,49.6;356.4,-0.99,49.6;364.4,-" +
            "0.99,49.6;372.4,-0.99,49.6;379.8,-0.94,48.2;387.8,-0.94,48.2;395.2,-0.99,49.6;403.7,-0.99,52.5;411.1,-0.88,53.9;419.1,-0.99,53.9;423.1,-" +
            "0.99,57.9;429.1,-0.99,59.9;437.1,-0.99,59.9;445.1,-0.99,59.9;452.6,-0.99,58.5;458.6,-" +
            "0.99,56.5;466.6,0.55,60.9;472,1.16,57.4;476.9,3.21,52.7;481.8,5.24,55;483.2,5.24,60.4";

        static List<Vector3> SpinePts()
        {
            var r = new List<Vector3>();
            foreach (var s in Spine.Split(';')) { var f = s.Split(','); r.Add(new Vector3(float.Parse(f[0], System.Globalization.CultureInfo.InvariantCulture), float.Parse(f[1], System.Globalization.CultureInfo.InvariantCulture), float.Parse(f[2], System.Globalization.CultureInfo.InvariantCulture))); }
            return r;
        }

        // district of a spine point
        enum Zone { Slums, Avenue, Row, Plaza }
        static Zone ZoneOf(Vector3 p) => p.x < 70f ? Zone.Slums : p.x < 228f ? Zone.Avenue : p.x < 410f ? Zone.Row : Zone.Plaza;

        public static string Run(Transform root)
        {
            var h = Holder(root, "Lights dress");
            int pruned = Prune(root);
            Physics.SyncTransforms();
            var ps = root.gameObject.scene.GetPhysicsScene();
            var rng = new System.Random(2026_12_02);
            int[] n = new int[4]; int fallback = 0, poles = 0;
            var pts = SpinePts();
            // march the polyline: a lamp every half spacing, sides alternating
            float acc = 0, nextAt = 4f; int idx = 0;
            for (int i = 1; i < pts.Count; i++)
            {
                var a = pts[i - 1]; var b = pts[i]; float len = Vector3.Distance(a, b); if (len < 0.01f) continue;
                var fwd = new Vector3(b.x - a.x, 0, b.z - a.z).normalized; if (fwd.sqrMagnitude < 0.01f) { acc += len; continue; }
                while (nextAt <= acc + len)
                {
                    var p = Vector3.Lerp(a, b, (nextAt - acc) / len); var zone = ZoneOf(p);
                    float spacing = zone == Zone.Row || zone == Zone.Plaza ? 15f : 20f;
                    int side = (idx % 2 == 0) ? 1 : -1; idx++;
                    var right = Vector3.Cross(Vector3.up, fwd);
                    bool onDeck = p.y > 3f;
                    var offs = onDeck ? new[] { 3.3f } : new[] { 5f, 6.5f, 4f, 8f, 3f };
                    GameObject lamp = null; var sides = new[] { side, -side };
                    foreach (int sd in sides)
                    {
                        foreach (float o in offs)
                        {
                            var q = p + right * (sd * o);
                            if (lamp = Lamp(h, ps, q, p, zone, onDeck, idx, rng)) break;
                        }
                        if (lamp) break;
                    }
                    if (lamp) poles++;
                    else { fallback++; PointAt(h, "Spine light", p + Vector3.up * 6.5f, ColorFor(zone, idx, rng), 18f, IntensityFor(zone)); }
                    n[(int)zone]++;
                    nextAt += spacing / 2f;
                }
                acc += len;
            }
            int up = UpLights(h, ps, pts), floods = PlazaFloods(h, ps), deck = DeckFloods(h, ps), under = UnderDeck(h, ps);
            var msg = $"[SailOut] SoDressLights: {pruned} weak demo lights pruned; {n.Sum()} street lamps (slums {n[0]}, avenue {n[1]}, row {n[2]}, plaza {n[3]}; {poles} on a pole, {fallback} bare lights); {up} tower uplights, {floods} plaza floods, {deck} podium floods, {under} under-deck lights";
            Debug.Log(msg); try { System.IO.File.WriteAllText("/tmp/claude-1000/light-pass/last_run.txt", msg); } catch { }
            return msg;
        }

        // The weak demo lights go (intensity under 10, no script on the piece, not under a dress holder, not a directional).
        static int Prune(Transform root)
        {
            int n = 0;
            foreach (var l in root.GetComponentsInChildren<Light>(true).ToArray())
            {
                if (!l || l.type == LightType.Directional || l.intensity >= 10f) continue;
                bool dress = false; for (var t = l.transform; t != null; t = t.parent) if (t.name.EndsWith(" dress") || t.name == "Reflections") { dress = true; break; }
                if (dress) continue;
                var comps = l.GetComponents<Component>();
                if (comps.Any(c => c && !(c is Transform) && !(c is Light) && c.GetType().Name != "UniversalAdditionalLightData")) continue;
                var go = l.gameObject;
                foreach (var c in comps.Where(c => c is Light == false && c.GetType().Name == "UniversalAdditionalLightData").ToArray()) Object.DestroyImmediate(c);
                Object.DestroyImmediate(l); n++;
                if (go.transform.childCount == 0 && go.GetComponents<Component>().Length == 1) Object.DestroyImmediate(go);
            }
            return n;
        }

        static float IntensityFor(Zone z) => z == Zone.Slums ? 20f : z == Zone.Avenue ? 45f : z == Zone.Row ? 40f : 40f;
        static Color ColorFor(Zone z, int idx, System.Random rng) =>
            z == Zone.Slums ? SlumColors[rng.Next(SlumColors.Length)] : z == Zone.Avenue ? Sodium : z == Zone.Row ? (idx % 4 == 0 ? Teal : Cool) : White;

        // One street lamp at q (the pole foot), its arm turned toward the spine point p. Null when q is not a clear spot of floor.
        static GameObject Lamp(Transform h, PhysicsScene ps, Vector3 q, Vector3 p, Zone zone, bool onDeck, int idx, System.Random rng)
        {
            if (!ps.Raycast(new Vector3(q.x, p.y + 4f, q.z), Vector3.down, out var hit, 8f, ~0, QueryTriggerInteraction.Ignore)) return null;
            if (hit.point.y > p.y + 0.9f || hit.point.y < p.y - 0.8f) return null;   // not the street floor (a kerb block, a roof, a pit)
            float gy = hit.point.y;
            if (Physics.CheckCapsule(new Vector3(q.x, gy + 0.9f, q.z), new Vector3(q.x, gy + 5.6f, q.z), 0.7f, ~0, QueryTriggerInteraction.Ignore)) return null;   // a wall, a prop, a sign
            if (!onDeck && ps.Raycast(new Vector3(q.x, gy + 5.8f, q.z), Vector3.up, 4f, ~0, QueryTriggerInteraction.Ignore)) return null;   // under a deck or a gantry
            var color = ColorFor(zone, idx, rng); float inten = IntensityFor(zone) * (0.85f + 0.3f * (float)rng.NextDouble());
            GameObject go;
            switch (zone)
            {
                case Zone.Slums:
                    if (idx % 4 == 1) { go = Put(idx % 8 == 1 ? Lantern : Lantern2, h, q.x, q.z, gy, rng.Next(360)); if (go) PointAt(go.transform, "Lantern light", new Vector3(q.x, gy + 1.5f, q.z), color, 12f, inten * 0.5f); }
                    else if (idx % 4 == 3) { go = Put(Bollard001, h, q.x, q.z, gy, Mathf.Atan2(p.x - q.x, p.z - q.z) * Mathf.Rad2Deg); Tune(go, color, 14f, inten * 0.8f); }
                    else go = LampAt(h, q.x, q.z, gy, p.x, p.z, color, 17f, inten, Pole002b);
                    break;
                case Zone.Avenue:
                    go = LampAt(h, q.x, q.z, gy, p.x, p.z, color, 18f, inten, idx % 3 == 0 ? Pole002 : Pole002b);
                    break;
                case Zone.Row:
                    go = LampAt(h, q.x, q.z, gy, p.x, p.z, color, 20f, inten, idx % 3 == 0 ? Pole002c : Pole002b);
                    break;
                default:
                    go = LampAt(h, q.x, q.z, gy, p.x, p.z, color, 20f, inten, idx % 2 == 0 ? Pole002 : Pole002c);
                    break;
            }
            return go;
        }

        static void Tune(GameObject go, Color c, float range, float inten)
        {
            if (!go) return;
            foreach (var l in go.GetComponentsInChildren<Light>(true)) { l.color = c; l.range = range; l.intensity = inten; l.shadows = LightShadows.None; l.spotAngle = Mathf.Max(l.spotAngle, 110f); }
        }

        // cool uplights on the tower bases of the row: a floor spot at the foot of the facade, aimed up it, every 24 m
        static int UpLights(Transform h, PhysicsScene ps, List<Vector3> pts)
        {
            int n = 0; float acc = 0, next = 12f; int k = 0;
            for (int i = 1; i < pts.Count; i++)
            {
                var a = pts[i - 1]; var b = pts[i]; float len = Vector3.Distance(a, b); var fwd = new Vector3(b.x - a.x, 0, b.z - a.z).normalized; if (len < 0.01f || fwd.sqrMagnitude < 0.01f) { acc += len; continue; }
                while (next <= acc + len)
                {
                    var p = Vector3.Lerp(a, b, (next - acc) / len); next += 24f;
                    if (p.x < 228f || p.x > 410f || p.y > 3f) continue;
                    var dir = Vector3.Cross(Vector3.up, fwd) * ((k++ % 2 == 0) ? 1 : -1);
                    if (!ps.Raycast(p + Vector3.up * 3.5f, dir, out var hit, 24f, ~0, QueryTriggerInteraction.Ignore) || hit.collider.bounds.max.y < p.y + 6f || Mathf.Abs(hit.normal.y) > 0.5f) continue;
                    var at = hit.point + hit.normal * 0.7f;
                    var go = Put(Focus, h, at.x, at.z, p.y, 0); if (!go) continue;
                    var col = k % 3 == 0 ? Teal : Cool;
                    foreach (var l in go.GetComponentsInChildren<Light>(true)) { l.type = LightType.Spot; l.color = col; l.range = 16f; l.intensity = 60f; l.spotAngle = 85f; l.shadows = LightShadows.None; l.transform.position = new Vector3(at.x, p.y + 0.6f, at.z); l.transform.rotation = Quaternion.LookRotation(Vector3.up + (-hit.normal) * 0.25f); }
                    n++;
                }
                acc += len;
            }
            return n;
        }

        // a pole at the first clear spot round (x, z), floor within 1 m of y
        static GameObject ClearLamp(Transform h, PhysicsScene ps, float x, float z, float y, float tx, float tz, Color c, float range, float inten, string path)
        {
            foreach (float r in new[] { 0f, 1.5f, 3f, 4.5f })
                for (int a = 0; a < (r == 0 ? 1 : 8); a++)
                {
                    float px = x + r * Mathf.Cos(a * Mathf.PI / 4f), pz = z + r * Mathf.Sin(a * Mathf.PI / 4f);
                    if (!ps.Raycast(new Vector3(px, y + 4f, pz), Vector3.down, out var hit, 8f, ~0, QueryTriggerInteraction.Ignore) || Mathf.Abs(hit.point.y - y) > 0.9f) continue;
                    if (Physics.CheckCapsule(new Vector3(px, hit.point.y + 0.9f, pz), new Vector3(px, hit.point.y + 5.6f, pz), 0.7f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    return LampAt(h, px, pz, hit.point.y, tx, tz, c, range, inten, path);
                }
            return null;
        }

        // four floods round the plaza square (the megablock's east end, x 410..442)
        static int PlazaFloods(Transform h, PhysicsScene ps)
        {
            int n = 0;
            foreach (var (x, z) in new[] { (414f, 44f), (438f, 44f), (414f, 72f), (438f, 72f) })
            { if (ClearLamp(h, ps, x, z, -1f, 426f, 58f, White, 24f, 45f, Pole002c)) n++; else { PointAt(h, "Plaza flood", new Vector3(x, 7f, z), White, 24f, 45f); n++; } }
            return n;
        }

        // six floods on the podium deck (y 5.2), the summit glows from the plaza
        static int DeckFloods(Transform h, PhysicsScene ps)
        {
            int n = 0;
            if (!ps.Raycast(new Vector3(488f, 30f, 54f), Vector3.down, out var deck, 40f, ~0, QueryTriggerInteraction.Ignore) || deck.point.y < 3f) return 0;   // no deck since the Uplink plaza (SoDressUplinkPlaza lights it)
            foreach (var (x, z) in new[] { (480f, 36f), (496f, 36f), (480f, 58f), (496f, 58f), (480f, 72f), (496f, 72f) })
            { if (ClearLamp(h, ps, x, z, 5.2f, 488f, 54f, White, 22f, 40f, Pole002)) n++; else { PointAt(h, "Deck flood", new Vector3(x, 11f, z), White, 22f, 40f); n++; } }
            return n;
        }

        // strips hung under the overpass deck, 4 m apart (the street under it was the dark gap): kit hanging lights where the deck underside is found
        static int UnderDeck(Transform h, PhysicsScene ps)
        {
            int n = 0;
            for (float z = 33f; z <= 41f; z += 4f)
                foreach (float x in new[] { 156f, 164f })
                {
                    if (!ps.Raycast(new Vector3(x, -0.5f, z), Vector3.up, out var hit, 12f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    var go = Put(Lumin, h, x, z, hit.point.y - 0.35f, 0); if (!go) continue;
                    Tune(go, White, 18f, 40f); n++;
                }
            return n;
        }

        [MenuItem("Metr0niks/SailOut/Dress Lights (C-9)")]
        static void Menu()
        {
            var sc = EditorSceneManager.OpenScene(SoRebuild.M1Path, OpenSceneMode.Additive);
            try { var root = sc.GetRootGameObjects().First(g => g.name == "Undercity (rebuild)").transform; Debug.Log(Run(root)); EditorSceneManager.SaveScene(sc); }
            finally { EditorSceneManager.CloseScene(sc, true); }
        }
    }
}
