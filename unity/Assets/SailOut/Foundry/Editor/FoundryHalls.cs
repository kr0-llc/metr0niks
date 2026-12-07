// SailOut Foundry v2, enclosures (kr0 2026-12-01: "completely indoors"): the war works assembly hall, the casting and smelting hall and the conveyor gallery.
// The layout file's `enclosures` give each one's rect (turned `ang` like a deck), wall base y0, wall height h, wall thickness t, doors and interior lights.
// The Industrial Zone pack has no modular wall or roof panels: every building in it is one exterior shell (none is hollow, none has a floor), so walls and
// roofs are boxes tiled with the pack's own panel textures (Concrete_panel, Metal_panel_main), each with a collider, door gaps cut with a lintel over them.
// Everything else is the pack: roof canopies (Warehouse_03) standing on the roofs, pipe racks (Mega_pipes_07 and 09) hung under them, floodlights (Lights_B_01,
// Lights_A), wall greebles, vents, vats and furnace blocks, crates and barrels. Interior lights are the layout's points (Lamp), with a lit fixture at each.
// The pack's listing forbids AI use: nothing here sends a pack model, texture or render anywhere.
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
        [Serializable] class LDoor { public string side; public float from, to, y, h; }
        [Serializable] class LLamp { public float x, y, z, range, intensity; public string color; }
        [Serializable] class LEnclosure { public string id, kind, zone, deck; public float[] rect; public float ang, y0, h, t; public LDoor[] doors; public LLamp[] lights; }

        const string IzB = "Assets/_IndustrialZone/Meshes/HERO_Buildings_Parts_2K/";
        const string IzG = "Assets/_IndustrialZone/Meshes/HERO_Ground_Assts_2K/";
        const string IzM = "Assets/_IndustrialZone/Meshes/";

        // a pack prop at a world point (bottom at y), turned yaw degrees; solid adds an axis-aligned box collider as a sibling
        static GameObject Prop(string assetPath, string name, Vector3 at, float yaw, Transform parent, bool solid = false, int[] count = null)
        {
            var h = Put(assetPath, name, at, yaw, 0f, parent);
            if (!h) return null;
            if (count != null) count[0]++;
            if (solid)
            {
                var rs = h.GetComponentsInChildren<Renderer>().Where(r => !(r is ParticleSystemRenderer)).ToArray();
                if (rs.Length > 0)
                {
                    var bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds);
                    var col = new GameObject(name + " collider"); col.transform.SetParent(parent); col.transform.position = bb.center;
                    col.AddComponent<BoxCollider>().size = bb.size;
                }
            }
            return h;
        }

        static string BuildEnclosures(LLayout lay, Transform parent)
        {
            if (lay.enclosures == null || lay.enclosures.Length == 0) return "no enclosures";
            var notes = new List<string>(); int totalBoxes = 0, totalProps = 0, totalLamps = 0;
            var stripMat = EmissiveMat("HallStrip", Hex("ffd9a0"), 3.2f);
            foreach (var e in lay.enclosures)
            {
                var rootGo = new GameObject("enclosure " + e.id); var root = rootGo.transform; root.SetParent(parent);
                var r = R4(e.rect); var c = new Vector3(r.center.x, 0f, r.center.y); var rot = Quaternion.Euler(0f, -e.ang, 0f); float yaw = -e.ang;
                float y0 = e.y0, top = e.y0 + e.h, t = e.t; int boxes = 0; var props = new int[1];
                Vector3 Wp(float lx, float y, float lz) => c + rot * new Vector3(lx - c.x, 0f, lz - c.z) + Vector3.up * y;   // rect-frame point -> world
                // a box from rect-frame ranges; walls and lintels carry colliders
                GameObject WBox(string name, float x0, float x1, float ya, float yb, float z0, float z1, string ink, bool collider)
                {
                    boxes++;
                    return Box(name, Wp((x0 + x1) * 0.5f, (ya + yb) * 0.5f, (z0 + z1) * 0.5f), new Vector3(x1 - x0, yb - ya, z1 - z0), ink, root, collider, yaw);
                }
                // ---- walls, side by side, door gaps cut with a sill below and a lintel above
                foreach (var side in new[] { "n", "s", "w", "e" })
                {
                    var ds = (e.doors ?? new LDoor[0]).Where(d => d.side == side).OrderBy(d => d.from).ToList();
                    bool ns = side == "n" || side == "s";
                    float a0 = ns ? r.xMin : r.yMin + t, a1 = ns ? r.xMax : r.yMax - t;
                    void Seg(float s0, float s1, float ya, float yb, string ink, float grow = 0f)
                    {
                        if (s1 - s0 < 0.01f || yb - ya < 0.01f) return;
                        string nm = "wall " + side;
                        if (side == "n") WBox(nm, s0, s1, ya, yb, r.yMax - t - grow, r.yMax + grow, ink, grow == 0f);
                        else if (side == "s") WBox(nm, s0, s1, ya, yb, r.yMin - grow, r.yMin + t + grow, ink, grow == 0f);
                        else if (side == "w") WBox(nm, r.xMin - grow, r.xMin + t + grow, ya, yb, s0, s1, ink, grow == 0f);
                        else WBox(nm, r.xMax - t - grow, r.xMax + grow, ya, yb, s0, s1, ink, grow == 0f);
                    }
                    float cur = a0;
                    foreach (var d in ds)
                    {
                        Seg(cur, d.from, y0, top, "Slate");
                        if (d.y > 0.01f) Seg(d.from, d.to, y0, y0 + d.y, "Slate");
                        Seg(d.from, d.to, y0 + d.y + d.h, top, "Slate");
                        // door frame: painted jambs and a header, proud of both faces, no collider
                        Seg(d.from - 0.7f, d.from, y0 + d.y, y0 + d.y + d.h + 0.7f, "Ochre", 0.3f);
                        Seg(d.to, d.to + 0.7f, y0 + d.y, y0 + d.y + d.h + 0.7f, "Ochre", 0.3f);
                        Seg(d.from, d.to, y0 + d.y + d.h, y0 + d.y + d.h + 0.7f, "Ochre", 0.3f);
                        cur = d.to;
                    }
                    Seg(cur, a1, y0, top, "Slate");
                }
                // ---- roof (metal panel texture, a collider so nothing falls through and a mech can stand on it) and, in a hall, a floor that shows the pack's slab joints
                WBox("roof", r.xMin, r.xMax, top, top + 1f, r.yMin, r.yMax, "Deck", true);
                if (e.kind == "hall")
                {
                    var inner = new Rect(r.xMin + t, r.yMin + t, r.width - 2f * t, r.height - 2f * t);
                    var fl = Slab("floor", inner, 0.04f, 0.04f, "Floor", root, 0f, false); boxes++;
                }
                // pilasters on the long inner faces every 24 m (no collider), skipping door spans
                bool alongX = r.width >= r.height;
                foreach (var side in alongX ? new[] { "n", "s" } : new[] { "w", "e" })
                {
                    float a0 = alongX ? r.xMin : r.yMin, a1 = alongX ? r.xMax : r.yMax;
                    for (float a = a0 + 12f; a < a1 - 6f; a += e.kind == "gallery" ? 30f : 24f)
                    {
                        if ((e.doors ?? new LDoor[0]).Any(d => d.side == side && a > d.from - 2f && a < d.to + 2f)) continue;
                        float dep = 0.8f;
                        if (side == "n") WBox("pilaster", a - 0.8f, a + 0.8f, y0, top, r.yMax - t - dep, r.yMax - t, "Rail", false);
                        else if (side == "s") WBox("pilaster", a - 0.8f, a + 0.8f, y0, top, r.yMin + t, r.yMin + t + dep, "Rail", false);
                        else if (side == "w") WBox("pilaster", r.xMin + t, r.xMin + t + dep, y0, top, a - 0.8f, a + 0.8f, "Rail", false);
                        else WBox("pilaster", r.xMax - t - dep, r.xMax - t, y0, top, a - 0.8f, a + 0.8f, "Rail", false);
                    }
                }
                // ---- interior lights: a point light, a lit fixture (the pack's floodlight high up, the small pack lamp low) and, for the high rows, a glowing roof strip
                int lamps = 0;
                foreach (var l in e.lights ?? new LLamp[0])
                {
                    var L = Lamp("lamp " + e.id + " " + (lamps + 1), l.x, l.y, l.z, Hex(l.color ?? "ffd9a0"), l.range, l.intensity); if (L) lamps++;
                    bool high = l.y > 25f && e.kind == "hall";
                    if (high)
                    {
                        Prop(IzM + "Lights_B/Lights_B_01.fbx", "floodlight", new Vector3(l.x, l.y - 3.2f, l.z), 0f, root, false, props);
                        var strip = Box("roof strip", new Vector3(l.x, top - 0.35f, l.z), new Vector3(16f, 0.4f, 1.2f), "Rail", root, false, 0f); strip.GetComponent<Renderer>().sharedMaterial = stripMat; boxes++;
                    }
                    else Prop(IzM + "Lights_A/Lights_A_02.fbx", "lamp fixture", new Vector3(l.x, l.y - (e.kind == "gallery" ? 1.0f : 1.7f), l.z), yaw, root, false, props);
                }
                // ---- the pack's dressing, per enclosure
                if (e.id == "war_works_hall") DressWarHall(e, r, root, props, top);
                else if (e.id == "casting_hall") DressCastingHall(e, r, root, props, top);
                else if (e.id == "proving_hall") DressProvingHall(e, r, root, props, top);
                else if (e.kind == "gallery") DressGallery(e, r, root, props, top, Wp, yaw);
                totalBoxes += boxes; totalProps += props[0]; totalLamps += lamps;
                notes.Add($"{e.id}: {boxes} wall/roof/trim boxes, {(e.doors ?? new LDoor[0]).Length} doors, {lamps} lights, {props[0]} pack props");
            }
            return "enclosures: " + string.Join("; ", notes);
        }

        static IEnumerable<float> Spaced(float a, float b, float step) { for (float x = a; x <= b + 0.01f; x += step) yield return x; }

        static void DressWarHall(LEnclosure e, Rect r, Transform root, int[] n, float top)
        {
            // pipe racks hung under the roof along both long sides, canopies standing on the roof, greebles above the 16 m gantries, boilers at the end walls, crates and barrels
            foreach (float z in new[] { 320f, 392f })
                for (int i = 0; i < 4; i++)
                {
                    bool a = i % 2 == 0; float h = a ? 9.5f : 11.7f;
                    Prop(IzB + (a ? "Mega_pipes_07" : "Mega_pipes_09") + ".fbx", "ceiling pipe rack", new Vector3(590f + 78f * i, top - 0.2f - h, z), 0f, root, false, n);
                }
            foreach (float z in new[] { 330f, 380f }) foreach (float x in Spaced(588f, 852f, 44f)) Prop(IzB + "Warehouse_03.fbx", "roof canopy", new Vector3(x, top + 1f, z), 0f, root, false, n);
            foreach (float x in Spaced(580f, 860f, 30f))
            {
                Prop(IzM + "Greeble_A/Greeble_A_01.fbx", "wall greeble", new Vector3(x, 19f, r.yMax - e.t - 0.6f), 0f, root, false, n);
                Prop(IzM + "Greeble_A/Greeble_A_01.fbx", "wall greeble", new Vector3(x + 15f, 19f, r.yMin + e.t + 0.6f), 0f, root, false, n);
            }
            foreach (float z in new[] { 322f, 355f, 390f })
            {
                // never in a doorway: the Uplink route comes in through the west door (335-375)
                if (!e.doors.Any(d => d.side == "w" && z > d.from - 8f && z < d.to + 8f)) Prop(IzM + "Greeble_B/Greeble_B_02.fbx", "boiler", new Vector3(r.xMin + e.t + 4.5f, 0f, z), 90f, root, true, n);
                if (!e.doors.Any(d => d.side == "e" && z > d.from - 8f && z < d.to + 8f)) Prop(IzM + "Greeble_B/Greeble_B_02.fbx", "boiler", new Vector3(r.xMax - e.t - 4.5f, 0f, z), 90f, root, true, n);
            }
            foreach (float x in new[] { 620f, 668f, 770f, 868f })
            {
                Prop(IzM + "Crates/Crates_01.fbx", "crates", new Vector3(x, 0f, 330f), 15f, root, true, n);
                Prop(IzM + "Barrels_B/Barrels_B_01.fbx", "barrels", new Vector3(x + 8f, 0f, 382f), 0f, root, true, n);
            }
            // outer face, north and south: greebles and vents between the doors
            foreach (float x in Spaced(570f, 880f, 50f))
            {
                if (e.doors.Any(d => d.side == "n" && x > d.from - 8f && x < d.to + 8f) == false) Prop(IzM + "Greeble_A/Greeble_A_02.fbx", "outer greeble", new Vector3(x, 22f, r.yMax + 1.3f), 0f, root, false, n);
                if (e.doors.Any(d => d.side == "s" && x > d.from - 8f && x < d.to + 8f) == false) Prop(IzM + "Vents/Vents_04.fbx", "outer vent", new Vector3(x, 8f, r.yMin - 1.3f), 180f, root, false, n);
            }
        }

        // the proving hall (kr0 2026-12-06: epic scale, the pack's parts; look target art/drafts/ASSET-115/r1/wardens-floor-a.png). The layout carries the tiers, the gallery,
        // the colossi, cranes and the wall lining; here: pipe racks under the roof, roof trusses and skylight strips, a hull plate on chains under the bridge cranes,
        // a furnace door in the west wall, painted bays, rails and hazard lines on the floor, sparks and red work lights on the colossi, pack parts on the tiers.
        static void DressProvingHall(LEnclosure e, Rect r, Transform root, int[] n, float top)
        {
            float cx = 860f, cz = 517f; int k = 0;
            foreach (float z in new[] { r.yMin + 30f, cz, r.yMax - 30f })
                foreach (float x in Spaced(r.xMin + 50f, r.xMax - 50f, 80f))
                {
                    bool a = k++ % 2 == 0; float h = a ? 9.5f : 11.7f;
                    Prop(IzB + (a ? "Mega_pipes_07" : "Mega_pipes_09") + ".fbx", "ceiling pipe rack", new Vector3(x, top - 0.2f - h, z), 0f, root, false, n);
                }
            foreach (float x in Spaced(r.xMin + 25f, r.xMax - 25f, 50f))
            {
                if (!e.doors.Any(d => d.side == "n" && x > d.from - 8f && x < d.to + 8f)) Prop(IzM + "Greeble_A/Greeble_A_02.fbx", "outer greeble", new Vector3(x, 30f, r.yMax + 1.3f), 0f, root, false, n);
                Prop(IzM + "Vents/Vents_04.fbx", "outer vent", new Vector3(x, 50f, r.yMax + 1.3f), 0f, root, false, n);
            }
            // roof trusses across the span every 24 m (two chords and posts) and three warm skylight strips along it
            var sky = EmissiveMat("Skylight", Hex("ffcf90"), 1.6f);
            foreach (float x in Spaced(r.xMin + 22f, r.xMax - 22f, 24f))
            {
                Box("truss chord", new Vector3(x, top - 1.6f, r.center.y), new Vector3(1.4f, 1.4f, r.height - 4f), "Rail", root);
                Box("truss chord", new Vector3(x, top - 9f, r.center.y), new Vector3(1.0f, 1.0f, r.height - 4f), "Rail", root);
                foreach (float z in Spaced(r.yMin + 12f, r.yMax - 12f, 22f)) Box("truss post", new Vector3(x, top - 5.3f, z), new Vector3(0.6f, 7.4f, 0.6f), "Rail", root);
            }
            foreach (float z in new[] { cz - 62f, cz, cz + 62f }) { var st = Box("skylight", new Vector3(r.center.x, top - 0.15f, z), new Vector3(r.width - 30f, 0.25f, 3.5f), "Rail", root); st.GetComponent<Renderer>().sharedMaterial = sky; }
            // ---- round 6 (kr0 2026-12-07, the downloaded finish sets): the rusty pipe-rack assemblies (rack plus frames) high along both long walls,
            // and cable runs under the roof: catenaries strung truss to truss and cable drops off the bottom chords. The sets are Z-up: Finishes turn.
            const string Fin = "Assets/_IndustrialZone/Finishes/Meshes/";
            var up = Quaternion.Euler(90f, 0f, 0f); int asm = 0;
            foreach (float zw in new[] { r.yMin + e.t + 13f, r.yMax - e.t - 13f })
                foreach (float x in Spaced(r.xMin + 55f, r.xMax - 55f, 100f))
                    if (Put(Fin + (asm++ % 2 == 0 ? "Mega_pipes_07-08_rusty" : "Mega_pipes_09-10_rusty") + ".fbx", "upper wall pipe assembly", new Vector3(x, top - 25f, zw), zw < r.center.y ? 0f : 180f, 0f, root, up)) n[0]++;
            var trussX = Spaced(r.xMin + 22f, r.xMax - 22f, 24f).ToList(); int w = 0;
            for (int i = 0; i + 1 < trussX.Count; i++)
                foreach (float z in Spaced(r.yMin + 34f, r.yMax - 34f, 46f))
                {
                    float mx = (trussX[i] + trussX[i + 1]) * 0.5f, zz = z + ((i % 3) - 1) * 6f;
                    if ((i + w) % 2 == 0) { if (Put(Fin + "Wires_04.fbx", "roof cable run", new Vector3(mx, top - 9.6f - 6f, zz), 0f, 0f, root)) n[0]++; }
                    else if (Put(Fin + ((w % 2 == 0) ? "Wires_05" : "Wires_07") + ".fbx", "roof cable drop", new Vector3(trussX[i], top - 9.6f - 7.4f, zz), (w * 70f) % 360f, 0f, root, up)) n[0]++;
                    w++;
                }
            Debug.Log($"[Foundry] proving hall round 6: {asm} pipe assemblies, {w} cable runs and drops under the roof");
            // (the hull plates under the bridge cranes are drop hazards now: FoundryHazards.cs)
            // chains and hooks hanging from the pipe racks over the gallery
            foreach (float x in Spaced(r.xMin + 60f, r.xMax - 60f, 40f)) { Box("chain", new Vector3(x, 46f, 443f), new Vector3(0.3f, 30f, 0.3f), "Rail", root); Box("hook", new Vector3(x, 30.5f, 443f), new Vector3(1.6f, 1.2f, 0.5f), "Rust", root); }
            // a furnace door in the west wall, north of the stack: a glowing slab, fire on its threshold, molten light
            float fz = 594f; var glow = EmissiveMat("FurnaceDoor", MoltenColour, 4.5f);
            var fd = Box("furnace door", new Vector3(r.xMin + e.t + 0.25f, 9f, fz), new Vector3(0.3f, 18f, 22f), "Rail", root); fd.GetComponent<Renderer>().sharedMaterial = glow;
            Box("furnace frame", new Vector3(r.xMin + e.t + 0.6f, 18.6f, fz), new Vector3(1.2f, 1.4f, 25f), "Ochre", root);
            if (_flameMat) Fire("furnace door", new Vector3(r.xMin + e.t + 5f, 0.05f, fz), 2.2f, _flameMat, _discMat);
            // the floor: painted bays in front of the colossi, two steel rails along the hall, hazard lines at the tiers' feet and under the gallery edge
            foreach (float x in new[] { 830f, 930f }) Box("painted bay", new Vector3(x, 0.06f, 577f), new Vector3(56f, 0.05f, 3f), "Ochre", root);
            foreach (float z in new[] { 452f, 455.5f }) Box("floor rail", new Vector3(r.center.x, 0.1f, z), new Vector3(r.width - 20f, 0.18f, 0.45f), "Rail", root);
            Box("hazard line", new Vector3(r.center.x, 0.06f, 450.6f), new Vector3(290f, 0.05f, 0.8f), "Ochre", root);
            foreach (float x in new[] { 779.2f, 940.8f }) Box("hazard line", new Vector3(x, 0.06f, 517f), new Vector3(0.8f, 0.05f, 112f), "Ochre", root);
            // the colossi under construction: sparks on their hulls, red work lights, a crane hook down to each
            var sparkMat = ParticleMat("Spark", true); int sparks = 0;
            foreach (var (p, go) in Placed)
            {
                if (!go || p.role == null || !p.role.StartsWith("colossus")) continue;
                var rs = go.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) continue;
                var b = rs[0].bounds; foreach (var rr in rs) b.Encapsulate(rr.bounds);
                foreach (var f in new[] { new Vector3(-0.3f, 0.55f, -0.45f), new Vector3(0.25f, 0.8f, -0.4f), new Vector3(0.05f, 0.35f, -0.5f) })
                { Sparks("colossus sparks", b.center + Vector3.Scale(b.extents * 2f, f), root, sparkMat, 26f); sparks++; }
                Lamp("colossus work light", b.center.x - b.extents.x * 0.6f, 6f, b.min.z - 6f, Hex("ff3020"), 40f, 700f);
                Lamp("colossus work light", b.center.x + b.extents.x * 0.6f, b.max.y + 4f, b.center.z, Hex("ff3020"), 45f, 900f);
                Box("crane hook line", new Vector3(b.center.x, (b.max.y + 44f) * 0.5f, b.center.z), new Vector3(0.35f, 44f - b.max.y, 0.35f), "Rail", root);
                // round 4: under construction, not a toy: dark primer and bare metal on the statue, every fourth part keeps its red plating; the pale head goes grey
                var primer = PrimerMats(); int idx = 0;
                foreach (var rr in rs)
                {
                    var ms = rr.sharedMaterials;
                    for (int q = 0; q < ms.Length; q++) { bool keepRed = (idx++ % 4 == 1) && !rr.name.ToLowerInvariant().Contains("head"); if (!keepRed) ms[q] = primer[(idx + q) % primer.Length]; }
                    rr.sharedMaterials = ms;
                }
                foreach (var f in new[] { new Vector3(-0.45f, 0.95f, -0.2f), new Vector3(0.45f, 0.7f, -0.3f), new Vector3(0f, 1.02f, 0.3f) })
                { Sparks("scaffold welding sparks", b.center + Vector3.Scale(b.extents, f * 2f) + Vector3.up * 0.5f, root, sparkMat, 34f); sparks++; }
                foreach (float sx in new[] { -1f, 1f }) Lamp("scaffold work light", b.center.x + sx * (b.extents.x + 4f), b.max.y * 0.8f, b.center.z - b.extents.z, Hex("ffd9a0"), 50f, 1100f);
            }
            // ---- round 3 (kr0 2026-12-06: "another pass at the look and feel"): the walls above the lining, the end walls, air and light
            // a catwalk at 40 m along both long walls, on brackets, with a railing: the upper walls read as structure, not panels
            foreach (float zw in new[] { r.yMin + e.t + 1.6f, r.yMax - e.t - 1.6f })
            {
                float inward = zw < r.center.y ? 1f : -1f;
                Box("high catwalk", new Vector3(r.center.x, 40f, zw), new Vector3(r.width - 6f, 0.6f, 3.2f), "Deck", root);
                Box("high catwalk rail", new Vector3(r.center.x, 41.1f, zw + inward * 1.5f), new Vector3(r.width - 6f, 0.15f, 0.15f), "Ochre", root);
                foreach (float x in Spaced(r.xMin + 8f, r.xMax - 8f, 16f)) Box("catwalk bracket", new Vector3(x, 38.6f, zw - inward * 0.4f), new Vector3(0.5f, 2.6f, 2.2f), "Rail", root);
            }
            // pack pipe runs and big State screens on the end walls (above the tiers) and over the lining on the long walls
            foreach (float xw in new[] { r.xMin + e.t + 2.5f, r.xMax - e.t - 2.5f })
                foreach (float y in new[] { 46f, 64f }) Prop(IzB + "Mega_pipes_04.fbx", "end wall pipe run", new Vector3(xw, y, r.center.y), 90f, root, false, n);
            var wide = AssetDatabase.FindAssets("t:Prefab", new[] { NeonAdsDir + "/Screen Wide" }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(q => q).ToList();
            int screens = 0;
            if (wide.Count > 0)
            {
                const float off = 2.4f;   // clear of the kit cladding's 1.35 m relief and its 1.5 m piers (round 4)
                var spots = new List<(Vector3, float)> { (new Vector3(r.xMin + e.t + off, 52f, r.center.y), 90f), (new Vector3(r.xMax - e.t - off, 52f, r.center.y), -90f) };
                foreach (float x in new[] { r.xMin + 90f, r.center.x, r.xMax - 90f }) { spots.Add((new Vector3(x, 58f, r.yMin + e.t + off), 0f)); spots.Add((new Vector3(x, 58f, r.yMax - e.t - off), 180f)); }
                foreach (var (at, yaw) in spots)
                {
                    var ad = Put(wide[screens % wide.Count], "State wall screen", at, yaw, 0f, root); if (!ad) continue;
                    var rs = ad.GetComponentsInChildren<Renderer>(); var bb = rs[0].bounds; foreach (var rr in rs) bb.Encapsulate(rr.bounds);
                    ad.transform.localScale = Vector3.one * (34f / Mathf.Max(bb.size.x, bb.size.z, 0.01f)); StateFace(ad, screens + 1); screens++;
                }
            }
            // haze: big slow warm particles through the hall's volume, and slanted light shafts under the three skylight strips
            var hazeMat = ParticleMat("Haze", false); hazeMat.SetColor("_BaseColor", new Color(0.55f, 0.36f, 0.2f, 0.11f));   // round 4: thicker
            var hz = new GameObject("hall haze"); hz.transform.SetParent(root); hz.transform.position = new Vector3(r.center.x, 18f, r.center.y);
            var ps = hz.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var pm = ps.main; pm.loop = true; pm.prewarm = true; pm.startLifetime = 40f; pm.startSpeed = 0.4f; pm.startSize = new ParticleSystem.MinMaxCurve(30f, 56f); pm.maxParticles = 120;
            pm.startColor = new Color(0.55f, 0.36f, 0.2f, 0.11f); pm.simulationSpace = ParticleSystemSimulationSpace.World;
            var pe = ps.emission; pe.rateOverTime = 2.8f;
            var psh = ps.shape; psh.shapeType = ParticleSystemShapeType.Box; psh.scale = new Vector3(r.width - 30f, 30f, r.height - 30f);
            var pr = hz.GetComponent<ParticleSystemRenderer>(); pr.sharedMaterial = hazeMat; pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; pr.receiveShadows = false; ps.Play();
            var shaft = ParticleMat("LightShaft", true); shaft.SetColor("_BaseColor", new Color(1f, 0.72f, 0.42f, 0.05f)); shaft.SetTexture("_BaseMap", null);
            foreach (float z in new[] { cz - 62f, cz, cz + 62f })
                foreach (float x in Spaced(r.xMin + 40f, r.xMax - 40f, 64f))
                {
                    var sh = Box("light shaft", new Vector3(x, top * 0.5f, z), new Vector3(26f, top - 2f, 3f), "Rail", root); sh.transform.rotation = Quaternion.Euler(0f, 0f, 7f);
                    var sr = sh.GetComponent<Renderer>(); sr.sharedMaterial = shaft; sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            // armour plates waiting by the colossi on stands, red light under them
            foreach (float x in new[] { 830f, 930f })   // beside each scaffold, edge on to the floor, so the hull itself stays in view
                foreach (float side in new[] { -1f, 1f }) for (int i = 0; i < 2; i++) Box("armour plate on a stand", new Vector3(x + side * 44f, 7f, 590f + i * 12f), new Vector3(0.8f, 12f, 10f), "Rust", root, true);

            // the Warden's tiers: pack pipe runs along their disc-facing feet, railings round the tops, the pack's boilers, vents and crates at the back of each top
            foreach (var t in Tiers)
            {
                var tr = t.Item1; float y = t.Item2; bool west = tr.center.x < cx;
                float face = west ? tr.xMax : tr.xMin; float sgn = west ? 1f : -1f;
                Prop(IzB + (y < 9f ? "Mega_pipes_07" : "Mega_pipes_09") + ".fbx", "tier pipe run", new Vector3(face + sgn * 2.4f, y - 8f + 0.3f, tr.center.y), 90f, root, false, n);
                Box("tier rail", new Vector3(face - sgn * 0.3f, y + 0.55f, tr.center.y), new Vector3(0.25f, 1.1f, tr.height), "Ochre", root);
                float back = west ? tr.xMin + 5f : tr.xMax - 5f;
                Prop(IzM + "Greeble_B/Greeble_B_02.fbx", "tier boiler", new Vector3(back, y, tr.center.y - tr.height * 0.3f), 90f, root, false, n);
                Prop(IzM + "Vents/Vents_04.fbx", "tier vent", new Vector3(back, y, tr.center.y + tr.height * 0.25f), 0f, root, false, n);
                Prop(IzM + "Crates/Crates_01.fbx", "tier crates", new Vector3(back, y, tr.center.y + tr.height * 0.4f), 0f, root, false, n);
                // pilasters every 12 m round the block and a pack pipe run along each long face, so the block reads as plated machinery, not a box
                for (float zz = tr.yMin + 6f; zz < tr.yMax - 3f; zz += 12f) Box("tier pilaster", new Vector3(face + sgn * 0.5f, y * 0.5f, zz), new Vector3(1.0f, y, 1.4f), "Podium", root);
                for (float xx = tr.xMin + 6f; xx < tr.xMax - 3f; xx += 12f) foreach (float zf in new[] { tr.yMin - 0.5f, tr.yMax + 0.5f }) Box("tier pilaster", new Vector3(xx, y * 0.5f, zf), new Vector3(1.4f, y, 1.0f), "Podium", root);
                // round 3: a yellow and black band round the top edge, a pack pipe run along the long faces at mid height, floodlights at the top corners
                for (float zz = tr.yMin + 1f; zz < tr.yMax - 1f; zz += 4f) { var st = Box("tier edge stripe", new Vector3(face - sgn * 0.05f, y - 0.6f, zz + 1f), new Vector3(0.3f, 1.0f, 2f), "Ochre", root); if (((int)((zz - tr.yMin) / 4f)) % 2 == 1) st.GetComponent<Renderer>().sharedMaterial = BoxMat("Podium"); }
                if (y < 9f) foreach (float zf in new[] { tr.yMin - 1.2f, tr.yMax + 1.2f }) Prop(IzB + "Mega_pipes_04.fbx", "tier face pipe", new Vector3(tr.center.x, Mathf.Max(0.5f, y * 0.5f - 3f), zf), 0f, root, false, n);
                foreach (float zc in new[] { tr.yMin + 2f, tr.yMax - 2f }) Prop(IzM + "Lights_B/Lights_B_01.fbx", "tier floodlight", new Vector3(face - sgn * 2f, y, zc), west ? 90f : -90f, root, false, n);
                if (y < 9f) foreach (float zf in new[] { tr.yMin - 3f, tr.yMax + 3f }) for (float xx = tr.xMin + 22f; xx < tr.xMax - 10f; xx += 44f) Prop(IzB + "Mega_pipes_06.fbx", "tier pipe", new Vector3(xx, 0f, zf), 0f, root, false, n);   // on the floor along the lowest block
                foreach (float z in new[] { tr.yMin + 0.6f, tr.yMax - 0.6f }) Prop(IzM + "Greeble_A/Greeble_A_01.fbx", "tier greeble", new Vector3(tr.center.x, y - 8f + 0.5f, z + (z < tr.center.y ? -0.8f : 0.8f)), z < tr.center.y ? 180f : 0f, root, false, n);
            }
        }

        // dark primer, bare metal and a dull grey: the colossi's statue materials (the enemy prefabs keep their own)
        static Material[] primerMats;
        static Material[] PrimerMats()
        {
            if (primerMats != null && primerMats.All(m => m)) return primerMats;
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            Material M(string n, string hex, float metal, float smooth)
            {
                var path = MatDir + "/Fv2_" + n + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!m) { m = new Material(lit) { name = "Fv2_" + n }; AssetDatabase.CreateAsset(m, path); }
                m.SetColor("_BaseColor", Hex(hex)); m.SetFloat("_Metallic", metal); m.SetFloat("_Smoothness", smooth); EditorUtility.SetDirty(m); return m;
            }
            primerMats = new[] { M("ColossusPrimer", "2a2c2f", 0.2f, 0.25f), M("ColossusBareMetal", "4e5256", 0.5f, 0.32f), M("ColossusOxide", "3a2b24", 0.1f, 0.2f) };
            return primerMats;
        }

        static void DressCastingHall(LEnclosure e, Rect r, Transform root, int[] n, float top)
        {
            // round 3, a first pass on the smelting hall (look target art/drafts/ASSET-115/r1/smelting-hall-a): a molten channel down the lane from the furnace blocks,
            // fire where it runs, a steel grating over it at two crossings
            var chan = EmissiveMat("MoltenChannel", MoltenColour, 3.2f);
            var ch = Box("molten channel", new Vector3(1048f, 0.05f, 296f), new Vector3(120f, 0.1f, 3.2f), "Rail", root); ch.GetComponent<Renderer>().sharedMaterial = chan;
            foreach (float zz in new[] { 293.8f, 298.2f }) Box("channel kerb", new Vector3(1048f, 0.35f, zz), new Vector3(120f, 0.7f, 0.6f), "Ochre", root);
            foreach (float x in new[] { 1015f, 1085f }) Box("channel grating", new Vector3(x, 0.75f, 296f), new Vector3(6f, 0.15f, 5f), "Rail", root);
            if (_flameMat) foreach (float x in new[] { 1000f, 1060f, 1110f }) Fire("smelting channel " + x, new Vector3(x, 0.1f, 296f), 0.7f, _flameMat, _discMat);
            // the vats and furnace blocks are layout pieces; here: the pipe racks, canopies, greebles, vats, fires on the lane, crates
            foreach (float z in new[] { 246f, 322f })
                for (int i = 0; i < 2; i++)
                {
                    bool a = i % 2 == 0; float h = a ? 9.5f : 11.7f;
                    Prop(IzB + (a ? "Mega_pipes_07" : "Mega_pipes_09") + ".fbx", "ceiling pipe rack", new Vector3(1000f + 78f * i, top - 0.2f - h, z), 0f, root, false, n);
                }
            foreach (float z in new[] { 270f, 320f }) foreach (float x in Spaced(995f, 1095f, 50f)) Prop(IzB + "Warehouse_03.fbx", "roof canopy", new Vector3(x, top + 1f, z), 0f, root, false, n);
            foreach (float x in Spaced(1000f, 1120f, 30f)) Prop(IzM + "Greeble_A/Greeble_A_01.fbx", "wall greeble", new Vector3(x, 19f, r.yMax - e.t - 0.6f), 0f, root, false, n);
            foreach (float x in new[] { 990f, 1060f, 1110f }) Prop(IzM + "Greeble_B/Greeble_B_02.fbx", "boiler", new Vector3(x, 0f, r.yMin + e.t + 3.4f), 0f, root, true, n);
            foreach (float z in new[] { 268f, 300f }) Prop(IzG + "Evaporator_01.fbx", "vat", new Vector3(r.xMin + e.t + 7f, 0f, z), 0f, root, true, n);
            foreach (float x in new[] { 1010f, 1062f, 1125f }) Fire("casting lane " + (int)x, new Vector3(x, 0f, x > 1100f ? 296f : 297f), 1f, _flameMat, _discMat);
            foreach (float x in new[] { 970f, 1040f }) Prop(IzM + "Crates/Crates_01.fbx", "crates", new Vector3(x, 0f, 250f), 10f, root, true, n);
            foreach (float x in Spaced(965f, 1125f, 40f)) Prop(IzM + "Vents/Vents_04.fbx", "outer vent", new Vector3(x, 8f, r.yMax + 1.3f), 0f, root, false, n);
        }

        static void DressGallery(LEnclosure e, Rect r, Transform root, int[] n, float top, Func<float, float, float, Vector3> Wp, float yaw)
        {
            // pipe runs along the roof (Mega_pipes_07 and 09, long axis along the gallery), vents on both outer faces every 30 m, greebles between them
            float cx = r.center.x, cz = r.center.y; float len = r.width;
            for (float s = -len * 0.5f + 40f; s < len * 0.5f - 30f; s += 80f)
                Prop(IzB + ((int)(s / 80f) % 2 == 0 ? "Mega_pipes_07" : "Mega_pipes_09") + ".fbx", "roof pipe run", Wp(cx + s, top + 1f, cz), yaw, root, false, n);
            int k = 0;
            for (float s = -len * 0.5f + 20f; s < len * 0.5f - 12f; s += 30f, k++)
            {
                bool north = k % 2 == 0;
                Prop(IzM + "Vents/Vents_0" + (1 + k % 4) + ".fbx", "outer vent", Wp(cx + s, e.y0 + 1.5f, north ? r.yMax + 0.7f : r.yMin - 0.7f), yaw + (north ? 0f : 180f), root, false, n);
                Prop(IzM + "Greeble_A/Greeble_A_02.fbx", "outer greeble", Wp(cx + s + 15f, e.y0 + 0.8f, north ? r.yMin - 1.3f : r.yMax + 1.3f), yaw + (north ? 180f : 0f), root, false, n);
            }
        }
    }
}
