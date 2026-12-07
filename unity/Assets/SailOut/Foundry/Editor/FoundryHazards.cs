// SailOut Foundry v2: the hazards (kr0 2026-12-06: "include hazards"). The layout's `hazards` block (tools/maps/foundry_v2_compose.py) places them; this builds each
// one's look from the pack and our own boxes and wires SailOut.SoHazard, which holds the rules. Every hazard has a tell: hazard stripes round it and a glow that
// flashes while it warns or burns. Not static (loads fall, barrels go). Called from FoundryBuilder.Build() after the night lights.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SailOut.Foundry
{
    public static partial class FoundryBuilder
    {
        [Serializable] class LHazard { public string id, type, note; public float x, y, z, r, h, w, l, rot; }
        [Serializable] class LHazards { public LHazard[] hazards; }

        static string BuildHazards(string json, Transform parent)
        {
            var hz = JsonUtility.FromJson<LHazards>(json).hazards;
            if (hz == null || hz.Length == 0) return "no hazards";
            var molten = EmissiveMat("HazardMolten", MoltenColour, 2.5f); var red = EmissiveMat("HazardRed", Hex("ff2a1a"), 2f);
            var count = new Dictionary<string, int>(); int props = 0; var n = new int[1];
            foreach (var h in hz)
            {
                var root = new GameObject("hazard " + h.id).transform; root.SetParent(parent); root.position = new Vector3(h.x, h.y, h.z); root.rotation = Quaternion.Euler(0f, -h.rot, 0f);
                var hzd = root.gameObject.AddComponent<SoHazard>(); var glow = new List<Renderer>();
                var lamp = new GameObject("hazard light").AddComponent<Light>(); lamp.transform.SetParent(root, false); lamp.transform.localPosition = Vector3.up * 3f;
                lamp.type = LightType.Point; lamp.color = h.type == "burst" ? Hex("ff3020") : MoltenColour; lamp.range = Mathf.Max(14f, h.r * 3f); lamp.intensity = 120f; lamp.shadows = LightShadows.None; hzd.Lamp = lamp;
                switch (h.type)
                {
                    case "slag":
                        hzd.Type = SoHazard.Kind.Slag; hzd.Radius = h.r;
                        var pool = Disc("slag pool", root, h.r, 0.08f, molten); glow.Add(pool);
                        Stripes(root, h.r + 1.2f, 0.06f);
                        if (_flameMat) Fire("hazard " + h.id, root.position + Vector3.up * 0.05f, 0.8f, _flameMat, _discMat);
                        break;
                    case "burst":
                        hzd.Type = SoHazard.Kind.Burst; hzd.Radius = h.r;
                        for (int i = 0; i < 3; i++)
                        {
                            float a = i * 120f; var at = root.position + Quaternion.Euler(0f, a, 0f) * Vector3.forward * 2.6f;
                            var b = Prop(IzM + "Barrels_B/Barrels_B_01.fbx", "fuel barrels", at, a + 90f, root, false, n); if (b) props++;
                        }
                        var band = Disc("fuel warning ring", root, 4.6f, 0.07f, red); glow.Add(band);
                        Stripes(root, 6.2f, 0.05f);
                        var col = root.gameObject.AddComponent<BoxCollider>(); col.center = Vector3.up * 2f; col.size = new Vector3(8f, 4f, 8f);
                        break;
                    case "drop":
                        hzd.Type = SoHazard.Kind.Drop; hzd.Radius = h.r;
                        var load = new GameObject("hung load").transform; load.SetParent(root, false); load.localPosition = Vector3.up * h.h;
                        var plate = Box("hull plate", load.position, new Vector3(15f, 1.2f, 10f), "Rust", load); glow.Add(plate.GetComponent<Renderer>());
                        foreach (var o in new[] { new Vector2(-4.2f, -2.8f), new Vector2(4.2f, -2.8f), new Vector2(-4.2f, 2.8f), new Vector2(4.2f, 2.8f) })
                            Box("chain", load.position + new Vector3(o.x, 2.6f, o.y), new Vector3(0.25f, 4.2f, 0.25f), "Rail", load);
                        var lc = load.gameObject.AddComponent<BoxCollider>(); lc.size = new Vector3(15f, 5f, 10f); lc.center = Vector3.up * 1.6f;
                        hzd.Load = load;
                        Stripes(root, h.r + 1f, 0.05f, square: true);
                        break;
                    case "pour":
                        hzd.Type = SoHazard.Kind.Pour; hzd.PourSize = new Vector3(h.w, 0f, h.l); hzd.PourOffset = 6f;
                        var strip = Box("pour strip", root.position + Vector3.up * 0.07f, new Vector3(h.w, 0.06f, h.l), "Rail", root, false, -h.rot); strip.GetComponent<Renderer>().sharedMaterial = molten; glow.Add(strip.GetComponent<Renderer>());
                        foreach (float side in new[] { -1f, 1f })
                        {
                            var edge = Box("pour hazard edge", root.position + root.right * side * (h.w * 0.5f + 0.6f) + Vector3.up * 0.06f, new Vector3(1.0f, 0.05f, h.l), "Ochre", root, false, -h.rot);
                            foreach (float zz in new[] { -h.l * 0.5f, h.l * 0.5f }) { var wl = Lamp("pour warning " + h.id, (root.position + root.right * side * (h.w * 0.5f + 1.5f) + root.forward * zz).x, 6f, (root.position + root.right * side * (h.w * 0.5f + 1.5f) + root.forward * zz).z, Hex("ff2a1a"), 25f, 200f); }
                        }
                        var spout = Prop(IzB + "Mega_pipes_06.fbx", "pour spout pipe", root.position + Vector3.up * h.h, h.rot + 90f, root, false, n); if (spout) props++;
                        for (int i = -1; i <= 1; i++) { var st = Box("pour stream", root.position + root.forward * i * h.l * 0.3f + Vector3.up * h.h * 0.5f, new Vector3(2.2f, h.h, 2.2f), "Rail", root, false, -h.rot); st.GetComponent<Renderer>().sharedMaterial = molten; glow.Add(st.GetComponent<Renderer>()); }
                        break;
                }
                hzd.Glow = glow.ToArray();
                count[h.type] = (count.TryGetValue(h.type, out var c) ? c : 0) + 1;
            }
            return "hazards: " + string.Join(", ", count.Select(kv => kv.Value + " " + kv.Key)) + $" ({props} pack props)";
        }

        static Renderer Disc(string name, Transform root, float r, float lift, Material m)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder); g.name = name; UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());
            g.transform.SetParent(root, false); g.transform.localPosition = Vector3.up * lift; g.transform.localScale = new Vector3(r * 2f, 0.03f, r * 2f);
            var rr = g.GetComponent<Renderer>(); rr.sharedMaterial = m; rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return rr;
        }

        // yellow and black hazard stripes round a hazard: 16 dashes on a circle, or a square frame for a drop zone
        static void Stripes(Transform root, float r, float lift, bool square = false)
        {
            var y = BoxMat("Ochre"); var k = BoxMat("Podium");
            if (square)
            {
                for (int i = 0; i < 4; i++)
                    for (int s = 0; s < 6; s++)
                    {
                        var dir = Quaternion.Euler(0f, i * 90f, 0f); float t = -r + (s + 0.5f) * (2f * r / 6f);
                        var b = Box("drop zone stripe", root.position + dir * new Vector3(t, lift, r), new Vector3(2f * r / 6f, 0.04f, 0.9f), "Ochre", root, false, i * 90f);
                        b.GetComponent<Renderer>().sharedMaterial = s % 2 == 0 ? y : k;
                    }
                return;
            }
            for (int i = 0; i < 16; i++)
            {
                float a = i * 22.5f; var p = root.position + Quaternion.Euler(0f, a, 0f) * Vector3.forward * r + Vector3.up * lift;
                var b = Box("hazard stripe", p, new Vector3(r * 0.39f, 0.04f, 0.8f), "Ochre", root, false, a); b.GetComponent<Renderer>().sharedMaterial = i % 2 == 0 ? y : k;
            }
        }
    }
}
