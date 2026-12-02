// SailOut Uplink plaza: the boss-fight area round the terminal (485, -1, 62), laid out fresh as a civic square (kr0 2026-12-02: "it should
// still read like a city, not haphazardly placed walls and props"; "feel free to make new layouts"; rely on the Neon bundle). Replaces the
// podium island and its deck, the old forecourt walls, the vault compound and the random east-lot blocks (SoDressForecourt, SoDressPodium,
// SoDressDeck, all retired).
//
// The square (plan view, x east, z north), sized for the Juggernaut (9.3 m tall, lands 18 m from the terminal, charges 9 m wide): a flat
// street-level fight floor of radius 63 round the terminal with open sky over it, nothing 2 to 8 m tall within 30 m of the terminal but
// the four pylon pairs, which are deliberate cover and the pillar-slam targets.
//
//        z 134..   north frontage: shop blocks and the station hall, fronts to the south
//        z 122..132 the metroliner viaduct on steel trestles over the promenade (kiosks, totems, station lifts), a stopped train
//   x 444 +---------------------------------------------+ x 546   east: the State frontage (annexes and the vault building), fronts
//  link   |   fight floor, street level; the terminal   |  vault  to the west at x 548; the vault gate in the middle building;
//  road ->|   at its centre in a ring of 4 pylon pairs  |  bldg   red barricade lines with gaps; the State monument at the
//         |   (r 26, the diagonals) with holo screens   |         south-east corner; the State tower (SoDressSkyline) behind
//         +---------------------------------------------+
//        z 6..9   plaza-side kerb: planters, benches, bus stop; z -4..6 South Street (parked cars at the kerbs)
//        z ..-9   south frontage: shop blocks, fronts to the north
//
// The pylons' colliders are named "SlamPillar" (the boss's pillar slam looks them up); the viaduct trestles are solid too ("Viaduct pillar").
// Buildings are kit buildings (Neon Building, NeonBuilding_Decorative, StreetBuilding) with one box collider each; props are visuals.
// Runs inside M5 before Slim(). Menu: Metr0niks/SailOut/Dress Uplink Plaza (on the saved level; a clean result needs M5).
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static SailOut.EditorTools.SoDressEastKit;

namespace SailOut.EditorTools
{
    public static class SoDressUplinkPlaza
    {
        public const float TX = 485f, TZ = 62f, FloorR = 63f, PylonR = 26f;
        public const float StateFace = 548f;                  // east frontage: building fronts at x 548, facing -x (the vault gate's wall)
        const float NorthFace = 134f, SouthFace = -9f;        // north fronts face -z; south fronts face +z
        const float ViaZ = 127f, ViaBottom = 8.6f;            // viaduct centre line and deck underside (trestles 9.6 m from the street at -1)
        const float RoadZ0 = -4f, RoadZ1 = 6f;                // South Street
        const float Top = -1f;
        static readonly Color Cool = new Color(0.85f, 0.92f, 1f), Sodium = new Color(1f, 0.62f, 0.3f), Teal = new Color(0.35f, 0.9f, 1f),
            Pink = new Color(1f, 0.31f, 0.6f), StateRed = new Color(1f, 0.1f, 0.08f);

        const string RB = Prem + "Neon Buildings/Realistic/Buildings/";
        const string DB = Prem + "Neon Buildings/Decorative/Buildings/";
        const string EB = Prem + "Essential/Decorative/Building/";
        const string Beams = Deco + "Beams/";
        const string Way = Prem + "High City/Platform Street/PlatformWay Premade/";
        const string Road = NC + "0_Basic/Streets Build/Streets/Road/Optimized/";
        const string Ground = NC + "0_Basic/Building Elements/Basic Shapes/Horizontal/CityTerrain_Base_10x10.prefab";
        const string Furn = Deco + "Street Furniture/";
        const string Elem = Deco + "Street Elements/";
        const string Cars = Deco + "Cars/";
        const string Barrier = NC + "2_Deco/Building Deco/Fence/Street/";
        const string Cable = Deco + "Cable/CableWiresPacked00.prefab";

        public static string Run(Transform root)
        {
            var h = Holder(root, "Uplink plaza dress");
            int cleared = ClearSkyline(root);
            Physics.SyncTransforms();
            var ps = root.gameObject.scene.GetPhysicsScene();
            int ground = Paving(Sub(h, "Ground"), ps);
            int pyl = Pylons(Sub(h, "Terminal pylons"));
            int via = Viaduct(Sub(h, "Viaduct"));
            int north = NorthFrontage(Sub(h, "North frontage"));
            int south = SouthStreet(Sub(h, "South street"));
            int east = StateFrontage(Sub(h, "State frontage"));
            int band = Band(Sub(h, "Edge band")) + Ring(Sub(h, "Plaza ring"));
            int lamps = Lights(Sub(h, "Plaza lights"));
            var msg = $"[SailOut] SoDressUplinkPlaza: {cleared} far-skyline parts cleared off the square, {ground} ground tiles, {pyl} pylon pieces, {via} viaduct pieces, {north} north, {south} south, {east} State, {band} band props, {lamps} lights";
            Debug.Log(msg); return msg;
        }

        // The row's far skyline (SoRebuild.AddM4, "4 Podium/Skyline*") was laid out for the old podium: one of its towers stands a
        // 37 m glass pyramid in the middle of the square. Every skyline part whose bounds reach into the plaza's lots goes.
        static int ClearSkyline(Transform root)
        {
            var pd = root.Find("4 Podium"); if (!pd) return 0;
            var lot = new Rect(436f, -44f, 150f, 210f); int n = 0;
            foreach (Transform sky in pd) if (sky.name.StartsWith("Skyline"))
                foreach (var r in sky.GetComponentsInChildren<Renderer>(true).ToArray())
                {
                    if (!r) continue; var b = r.bounds;
                    if (!lot.Overlaps(new Rect(b.min.x, b.min.z, b.size.x, b.size.z))) continue;
                    var go = r.gameObject; if (go.transform.childCount > 0) { Object.DestroyImmediate(r); n++; continue; }
                    Object.DestroyImmediate(go); n++;
                }
            foreach (Transform sky in pd) if (sky.name.StartsWith("Skyline"))
                foreach (var c in sky.GetComponentsInChildren<Collider>(true).ToArray())
                {
                    if (!c) continue; var b = c.bounds;
                    if (lot.Overlaps(new Rect(b.min.x, b.min.z, b.size.x, b.size.z))) { Object.DestroyImmediate(c); n++; }
                }
            return n;
        }

        static Transform Sub(Transform h, string name) { var t = new GameObject(name).transform; t.SetParent(h, false); return t; }
        static float R(float x, float z) => new Vector2(x - TX, z - TZ).magnitude;

        // Bounds of the solid meshes only: some kit buildings carry particle systems (smoke, sparks) whose renderer bounds reach far past the
        // building, and a collider or a frontage line taken from those would swallow the square.
        static Bounds MeshBounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>().Where(r => r is MeshRenderer || r is SkinnedMeshRenderer).ToArray();
            if (rs.Length == 0) return BoundsOf(go);
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b;
        }

        static void Solid(GameObject go, string name = "Block collider")
        {
            var b = MeshBounds(go);
            var box = new GameObject(name); box.transform.SetParent(go.transform, true); box.transform.position = b.center;
            box.AddComponent<BoxCollider>().size = b.size; box.isStatic = true;
        }

        // A kit building whose front sits on a frontage line. `facing` is the direction its front looks (the kit's -z face is its front:
        // yaw 0 faces -z, 180 faces +z, 90 faces -x, 270 faces +x). Returns the bounds, or null.
        static Bounds? Building(Transform parent, string path, Vector3 facing, float faceLine, float along, Vector3? scale = null)
        {
            float yaw = facing.z < -0.5f ? 0f : facing.z > 0.5f ? 180f : facing.x < -0.5f ? 90f : 270f;
            var go = Put(path, parent, 0f, 0f, Top, yaw, scale); if (!go) return null;
            var b = MeshBounds(go);
            Vector3 d = new Vector3(0f, Top - b.min.y, 0f);
            if (Mathf.Abs(facing.x) > 0.5f) { d.x = facing.x < 0 ? faceLine - b.min.x : faceLine - b.max.x; d.z = along - b.center.z; }
            else { d.z = facing.z < 0 ? faceLine - b.min.z : faceLine - b.max.z; d.x = along - b.center.x; }   // the front on the line, the body behind it
            go.transform.position += d;
            Solid(go);
            Physics.SyncTransforms();
            return MeshBounds(go);
        }

        // Buildings side by side along a frontage from `from` to `to`, `gap` between them.
        static int Row(Transform parent, (string path, float scale)[] list, Vector3 facing, float faceLine, float from, float to, float gap)
        {
            int n = 0, k = 0; float at = from;
            bool alongX = Mathf.Abs(facing.z) > 0.5f;
            while (at < to - 6f && k < 40)
            {
                var (path, sc) = list[k++ % list.Length];
                var probe = Put(path, parent, 0, 0, Top, alongX ? 0f : 90f, Vector3.one * sc); if (!probe) continue;
                var pb = MeshBounds(probe); float w = alongX ? pb.size.x : pb.size.z; Object.DestroyImmediate(probe);
                if (at + w > to + 2f) continue;
                if (Building(parent, path, facing, faceLine, at + w / 2f, Vector3.one * sc) != null) n++;
                at += w + gap;
            }
            return n;
        }

        // --- the ground: kit tiles wherever the street level has no floor yet (where the podium stood, the plaza's west strip, the frontage lots) ---
        static int Paving(Transform parent, PhysicsScene ps)
        {
            int n = 0;
            for (float x = 440f; x < 600f; x += 10f)
                for (float z = -40f; z < 160f; z += 10f)
                {
                    var c = new Vector3(x + 5f, 3f, z + 5f);
                    if (ps.Raycast(c, Vector3.down, out var hit, 6f, ~0, QueryTriggerInteraction.Ignore) && hit.point.y > -1.15f) continue;
                    var t = Put(Ground, parent, x + 5f, z + 5f, -1.1f, 0, null, true); if (!t) continue;
                    t.transform.position += new Vector3(0f, -1.05f - MeshBounds(t).max.y, 0f); n++;   // top just under the street, as SoRebuild.Fill lays it
                }
            return n;
        }

        // --- the terminal's landmark: four pylon pairs at r 26 on the diagonals, each pair carrying a holo screen that faces the terminal, cables
        // on the floor from the terminal to each pair, floor lights round the terminal. The pylons are the deliberate cover inside 30 m. ---
        static int Pylons(Transform parent)
        {
            int n = 0;
            foreach (float deg in new[] { 45f, 135f, 225f, 315f })
            {
                var dir = new Vector3(Mathf.Cos(deg * Mathf.Deg2Rad), 0f, Mathf.Sin(deg * Mathf.Deg2Rad));
                var tan = new Vector3(-dir.z, 0f, dir.x);
                var c = new Vector3(TX, Top, TZ) + dir * PylonR;
                float faceYaw = Mathf.Atan2(-dir.x, -dir.z) * Mathf.Rad2Deg;   // +z of the piece toward the terminal
                foreach (float s in new[] { -3f, 3f })
                {
                    var p = c + tan * s;
                    var col = Put(Beams + "BeamColumn02.prefab", parent, p.x, p.z, Top, faceYaw, new Vector3(1.8f, 6f, 1.8f)); if (!col) continue;
                    col.name = "Pylon";
                    var b = MeshBounds(col);
                    var box = new GameObject("SlamPillar"); box.transform.SetParent(col.transform, true); box.transform.position = b.center;
                    box.AddComponent<BoxCollider>().size = b.size; box.isStatic = true;
                    n++;
                }
                // the screen between the pair, 11 to 17 m up, its face toward the terminal (the kit's holo faces -z: turn it 180 from faceYaw)
                var holo = Put(deg < 180f ? HoloA : HoloC, parent, c.x, c.z, Top + 11f, faceYaw + 180f);
                if (holo)
                {
                    var hb = MeshBounds(holo); float w = Mathf.Max(hb.size.x, hb.size.z);
                    if (w > 0.1f) holo.transform.localScale = Vector3.one * (7f / w);
                    hb = MeshBounds(holo); holo.transform.position += new Vector3(c.x - hb.center.x, Top + 11f - hb.min.y, c.z - hb.center.z);
                    n++;
                }
                PointAt(parent, "Pylon light", c + Vector3.up * 16f - dir * 2f, deg < 180f ? Teal : Pink, 26f, 18f);
                // cables: packed runs from 3 m off the terminal to the pair's foot
                var cab = Put(Cable, parent, 0f, 0f, Top, faceYaw + 90f);
                if (cab)
                {
                    var cb = MeshBounds(cab); float len = Mathf.Max(cb.size.x, cb.size.z); Object.DestroyImmediate(cab);
                    for (float r = 3f + len / 2f; r < PylonR - 1f; r += len)
                    {
                        var q = new Vector3(TX, 0f, TZ) + dir * r;
                        if (Put(Cable, parent, q.x, q.z, Top, faceYaw + 90f) != null) n++;
                    }
                }
            }
            // floor lights in a ring at 8 m, every 30 degrees
            for (int i = 0; i < 12; i++)
            {
                float a = i * 30f * Mathf.Deg2Rad;
                if (Put(NC + "2_Deco/Lighting/Lighting_Deco005.prefab", parent, TX + Mathf.Cos(a) * 8f, TZ + Mathf.Sin(a) * 8f, Top, 0) != null) n++;
            }
            return n;
        }

        // --- the metroliner viaduct over the north promenade ---
        // Steel trestles (BeamStructure00 stretched to 9.6 m) every 10 m under a deck of PlatformWay04 slabs (10 x 10, glass rails, edge
        // lights), rail bed on top, a stopped METRO train at the station (x 470..503) under a row of shelters. The line runs past both ends
        // of the square into the frontage blocks (it goes on through the city).
        static int Viaduct(Transform parent)
        {
            int n = 0;
            for (float x = 436f; x < 584f; x += 10f)
            {
                var deck = Put(Way + "PlatformWay04.prefab", parent, x + 5f, ViaZ, ViaBottom, 0); if (deck) { n++; Solid(deck, "Deck collider"); }
                if (Put(Deco + "Railway/CityTerrain_Rail_10x10.prefab", parent, x + 5f, ViaZ, ViaBottom + 2.9f + 0.02f, 90) != null) n++;
            }
            for (float x = 441f; x <= 581f; x += 10f)
            {
                var t = Put(Beams + "BeamStructure00.prefab", parent, x, ViaZ, Top, 0); if (!t) continue;
                var b = MeshBounds(t); t.transform.localScale = new Vector3(1f, (ViaBottom - Top) / b.size.y, 1f);
                b = MeshBounds(t); t.transform.position += new Vector3(x - b.center.x, Top - b.min.y, ViaZ - b.center.z);
                t.name = "Viaduct pillar"; Solid(t, "Pillar collider"); n++;
            }
            var train = Put(NC + "2_Deco/Underground/Metro Vehicles/METRO_Train.prefab", parent, 487f, ViaZ, ViaBottom + 2.9f, 0); if (train) { n++; Solid(train, "Train collider"); }
            for (float x = 472f; x <= 502f; x += 7.5f)
                if (Put(Elem + "BusStop00.prefab", parent, x, ViaZ + 3.4f, ViaBottom + 2.9f, 180, new Vector3(1.6f, 1.7f, 1.6f)) != null) n++;
            return n;
        }

        // --- the north frontage: the station hall in the middle, shop blocks either side, fronts to the south ---
        static int NorthFrontage(Transform parent)
        {
            int n = 0; var f = Vector3.back;
            if (Building(parent, RB + "Neon Building 04.prefab", f, NorthFace, 487f, Vector3.one * 1.3f) != null) n++;   // the station hall
            n += Row(parent, new[] { (RB + "Neon Building 05.prefab", 1.2f), (DB + "NeonBuilding_Decorative12.prefab", 1.2f), (RB + "Neon Building 09.prefab", 1f), (DB + "NeonBuilding_Decorative11.prefab", 1.2f) },
                f, NorthFace, 440f, 472f, 1f);
            n += Row(parent, new[] { (DB + "NeonBuilding_Decorative15.prefab", 1.2f), (RB + "Neon Building 07.prefab", 1f), (DB + "NeonBuilding_Decorative05.prefab", 1.2f), (RB + "Neon Building 06.prefab", 1.2f) },
                f, NorthFace, 503f, 584f, 1f);
            return n;
        }

        // --- South Street: a two-lane kit road with kerbs, parked cars and a row of shop blocks facing north ---
        static int SouthStreet(Transform parent)
        {
            int n = 0;
            for (float x = 440f; x < 584f; x += 5f)
            {
                if (Put(Road + "StreetRoad00.prefab", parent, x + 2.5f, RoadZ0 + 2.5f, Top, 0) != null) n++;
                if (Put(Road + "StreetRoad01.prefab", parent, x + 2.5f, RoadZ1 - 2.5f, Top, 180) != null) n++;
            }
            for (float x = 441f; x < 584f; x += 2f)
            {
                if (Put(Kerb, parent, x, RoadZ1 + 0.1f, Top, 90) != null) n++;
                if (Put(Kerb, parent, x, RoadZ0 - 0.1f, Top, 90) != null) n++;
            }
            string[] car = { "UrbanCar00.prefab", "UrbanCar00b.prefab", "UrbanCar00c.prefab", "UrbanCar00d.prefab", "UrbanCar00e Variant.prefab" };
            int k = 0;
            for (float x = 448f; x < 576f; x += 27f)
                for (int i = 0; i < 3; i++)
                {
                    float cx = x + i * 5.2f;
                    if (Put(Cars + car[k++ % car.Length], parent, cx, RoadZ1 - 1.4f, Top + 0.05f, 90) != null) n++;
                    if (i < 2 && Put(Cars + car[k++ % car.Length], parent, cx + 13f, RoadZ0 + 1.4f, Top + 0.05f, 270) != null) n++;
                }
            n += Row(parent, new[] { (RB + "Neon Building 05.prefab", 1.2f), (EB + "StreetBuilding04_20x10.prefab", 1.2f), (DB + "NeonBuilding_Decorative13.prefab", 1f),
                (RB + "Neon Building 04.prefab", 1.1f), (EB + "StreetBuilding05_15x10.prefab", 1.3f), (DB + "NeonBuilding_Decorative14.prefab", 1.2f), (RB + "Neon Building 06.prefab", 1.2f) },
                Vector3.forward, SouthFace, 440f, 584f, 1.5f);
            return n;
        }

        // --- the State frontage: the vault building in the middle (the gate goes on its face at VaultSpots "Vault podium"), annexes either
        // side, red barricade lines in front with gaps, the State monument at the south-east corner of the floor ---
        static int StateFrontage(Transform parent)
        {
            int n = 0; var f = Vector3.left;
            if (Building(parent, RB + "Neon Building 02.prefab", f, StateFace, TZ, Vector3.one * 1.1f) != null) n++;
            if (Building(parent, RB + "Neon Building 07.prefab", f, StateFace, 36f, Vector3.one * 1.2f) != null) n++;
            if (Building(parent, RB + "Neon Building 09.prefab", f, StateFace, 92f, Vector3.one * 1.3f) != null) n++;
            if (Building(parent, DB + "NeonBuilding_Decorative03.prefab", f, StateFace, 16f, Vector3.one) != null) n++;
            if (Building(parent, DB + "NeonBuilding_Decorative16.prefab", f, StateFace, 114f, Vector3.one) != null) n++;
            float bx = StateFace - 1.4f;
            foreach (var (z0, z1) in new[] { (14f, 24f), (30f, 40f), (44f, 52f), (72f, 80f), (84f, 94f), (100f, 110f) })
            {
                for (float z = z0; z < z1 - 0.1f; z += 5f)
                    if (Put(Barrier + "Fence_Block_5x1.prefab", parent, bx, z + 2.5f, Top, 0) != null) n++;
                foreach (float z in new[] { z0, z1 })
                    if (Put(Beacon, parent, bx, z, Top + 1.2f, 0) != null) { n++; PointAt(parent, "Barricade beacon", new Vector3(bx, Top + 2f, z), StateRed, 6f, 6f); }
            }
            var plinth = Put(Garden2, parent, 539f, 12f, Top, 0, new Vector3(2.5f, 2f, 2.5f)); if (plinth) { n++; Solid(plinth); }
            var statue = Put(Deco + "Sculptures/StreetSculpture00.prefab", parent, 539f, 12f, Top + 1f, 225, Vector3.one * 3f); if (statue) { n++; Solid(statue, "Statue collider"); }
            PointAt(parent, "Monument light", new Vector3(535f, 2f, 8f), StateRed, 18f, 10f);
            return n;
        }

        // --- the edge band: props in groups round the floor's edge, wide gaps between groups ---
        static int Band(Transform parent)
        {
            int n = 0;
            for (float x = 452f; x < 540f; x += 19f)
            {
                if (x > 478f && x < 494f) { if (Put(Elem + "BusStop00.prefab", parent, x + 4f, 7.2f, Top, 90, Vector3.one * 1.3f) != null) n++; continue; }
                for (int i = 0; i < 3; i++) if (Put(Garden2, parent, x + i * 2.6f, 7.4f, Top, 0) != null) n++;
                if (Put(Furn + "StreetFurniture004.prefab", parent, x + 9.5f, 7.4f, Top, 90) != null) n++;
                if (Put(Furn + "Streetdeco00.prefab", parent, x - 2f, 7.4f, Top, 0) != null) n++;
            }
            int bay = 0;
            for (float x = 446f; x < 578f; x += 10f, bay++)
            {
                if (x > 470f && x < 505f) continue;   // the station front
                if (bay % 2 == 0)
                {
                    if (Put(Elem + "Fastfood_street00.prefab", parent, x - 1.6f, ViaZ - 3.2f, Top, 180) != null) n++;
                    if (Put(Elem + "Fastfood_street01 Variant.prefab", parent, x + 1.6f, ViaZ - 3.2f, Top, 180) != null) n++;
                }
                else if (Put(Deco + "Street Ads/Misc/Neon017.prefab", parent, x, ViaZ - 4f, Top, 180, Vector3.one * 1.5f) != null) n++;
            }
            foreach (float x in new[] { 476f, 498f })
                if (Put(Elem + "ElevatorCap00b.prefab", parent, x, ViaZ + 2f, Top, 0) != null) n++;
            return n;
        }

        // --- the plaza ring: lamp posts on a 44 m circle round the terminal (every 30 degrees, between the pylon diagonals), a low planter
        // island with a bench in every second gap at 40 m; nothing over 1.5 m but the lamp poles, all beyond the boss's 30 m ---
        static int Ring(Transform parent)
        {
            int n = 0;
            for (int i = 0; i < 12; i++)
            {
                float a = (i * 30f + 15f) * Mathf.Deg2Rad;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var l = new Vector3(TX, 0f, TZ) + d * 44f;
                if (l.z > 10f && l.z < 118f && l.x > 446f && l.x < 544f && LampAt(parent, l.x, l.z, Top, TX, TZ, i % 2 == 0 ? Teal : Cool, 18f, 12f, LampTall) != null) n++;
                if (i % 2 == 1) continue;
                float b = (i * 30f + 30f) * Mathf.Deg2Rad;
                var e = new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b)); var t = new Vector3(-e.z, 0f, e.x);
                var c = new Vector3(TX, 0f, TZ) + e * 40f;
                if (c.z < 12f || c.z > 116f || c.x < 448f || c.x > 542f) continue;
                float yaw = Mathf.Atan2(t.x, t.z) * Mathf.Rad2Deg;
                foreach (float s in new[] { -2.2f, 0f, 2.2f })
                { var q = c + t * s; if (Put(Garden2, parent, q.x, q.z, Top, yaw) != null) n++; }
                var bq = c - e * 1.8f;
                if (Put(Furn + "StreetFurniture004.prefab", parent, bq.x, bq.z, Top, yaw + 90f) != null) n++;
            }
            return n;
        }

        // --- lights: masts at the floor's corners aimed at the terminal, street lamps on South Street, the viaduct's underside and station ---
        static int Lights(Transform parent)
        {
            int n = 0;
            foreach (var (x, z) in new[] { (446f, 10f), (544f, 10f), (446f, 118f), (544f, 118f), (466f, 8f), (508f, 8f) })
            {
                var m = LampAt(parent, x, z, Top, TX, TZ, Cool, 34f, 30f, LampTall);
                if (m) { m.transform.localScale = Vector3.one * 1.8f; var b = MeshBounds(m); m.transform.position += new Vector3(0, Top - b.min.y, 0); n++; }
            }
            for (float x = 445f; x < 582f; x += 15f)
            {
                if (LampAt(parent, x, RoadZ0 - 1.2f, Top, x, 1f, Sodium, 16f, 10f) != null) n++;
                if (x + 7.5f < 582f && LampAt(parent, x + 7.5f, RoadZ1 + 1.2f, Top, x + 7.5f, 1f, Sodium, 16f, 10f) != null) n++;
            }
            for (float x = 441f; x < 584f; x += 10f) { PointAt(parent, "Under viaduct", new Vector3(x, ViaBottom - 0.6f, ViaZ), Cool, 12f, 8f); n++; }
            foreach (var (x, c) in new[] { (474f, Teal), (487f, Pink), (500f, Teal) }) { PointAt(parent, "Station", new Vector3(x, ViaBottom + 7f, ViaZ), c, 18f, 14f); n++; }
            return n;
        }

        [MenuItem("Metr0niks/SailOut/Dress Uplink Plaza")]
        static void Menu()
        {
            var sc = EditorSceneManager.OpenScene(SoRebuild.M1Path, OpenSceneMode.Additive);
            try
            {
                var root = sc.GetRootGameObjects().First(g => g.name == "Undercity (rebuild)").transform;
                System.IO.File.WriteAllText("/tmp/claude-1000/plaza/last_plaza.txt", Run(root));
                SoRebuild.AddVaults(root);
                EditorSceneManager.SaveScene(sc);
            }
            finally { EditorSceneManager.CloseScene(sc, true); }
        }
    }
}
