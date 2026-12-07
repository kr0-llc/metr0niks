// SailOut Foundry v2, round 4 (look trial for kr0): the halls clad with Hardlight's own Foundry kit (ASSET-081 bays, piers and sawtooth roof; ASSET-097 cranes and
// conveyors; unity/Assets/Hardlight/Art/Meshes/FoundryKit, read only, referenced in place). The kit is drawn on a 4 m grid for 8 m mechs; at this map's scale
// (4 m mech, 80 m walls) it is laid at 3x: 12 m bays, 24 m base bays, 48 m piers. Each wall face is one combined mesh with the kit's trim atlas on URP Lit, so
// a hall costs a few draw calls. Switch: the layout's look.kitCladding (tools/maps/foundry_v2_compose.py). Called from FoundryBuilder.Build() after the enclosures.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SailOut.Foundry
{
    public static partial class FoundryBuilder
    {
        [Serializable] class LLook { public bool kitCladding; }
        [Serializable] class LLookHost { public LLook look; }

        const string Kit = "Assets/Hardlight/Art/Meshes/FoundryKit/";
        const string KitAtlas = "Assets/Hardlight/Art/Meshes/Tex/foundry-kit-f-trim.jpg";
        static readonly Dictionary<string, Mesh> kitMeshes = new Dictionary<string, Mesh>();
        static Material kitMat;
        public static bool KitCladdingOn { get; private set; }

        static Mesh KitMesh(string name)
        {
            if (kitMeshes.TryGetValue(name, out var m)) return m;
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(Kit + name + ".glb");
            m = go ? go.GetComponentsInChildren<MeshFilter>(true).Select(f => f.sharedMesh).FirstOrDefault() : null;
            kitMeshes[name] = m; return m;
        }

        static Material KitMat()
        {
            if (kitMat) return kitMat;
            kitMat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Fv2_kit_trim" };
            kitMat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(KitAtlas)); kitMat.SetColor("_BaseColor", new Color(0.5f, 0.47f, 0.44f)); kitMat.SetFloat("_Smoothness", 0.22f); kitMat.SetFloat("_Metallic", 0.35f);   // gunmetal: the atlas was painted for the ink shader and reads pale and clean under URP Lit
            AssetDatabase.CreateAsset(kitMat, MatDir + "/Fv2_kit_trim.mat"); return kitMat;
        }

        // One wall face of kit bays. `start` is the face's left end on the wall plane at the floor, `out` the way the face looks (into the room for an inner face);
        // the bays run along cross(up, out). `skips` are (from, to, top) spans along the run with no bay below `top` (doors, the furnace door).
        static int KitFace(List<CombineInstance> ci, Vector3 start, Vector3 outN, float length, float height, float s, List<(float a, float b, float top)> skips, bool piers = true)
        {
            var along = Vector3.Cross(Vector3.up, outN).normalized; var rot = Quaternion.LookRotation(outN, Vector3.up);
            var rows = new List<(string piece, float nominal)> { ("kit-f-bay-blank-base-lod0", 8f), ("kit-f-bay-furnace-band-lod0", 4f), ("kit-f-bay-plated-lod0", 4f), ("kit-f-bay-window-lod0", 4f), ("kit-f-bay-plated-lod0", 4f), ("kit-f-bay-blank-lod0", 4f) };
            float bw = 4f * s; int n = Mathf.FloorToInt(length / bw), placed = 0; float pad = (length - n * bw) * 0.5f;
            for (int i = 0; i < n; i++)
            {
                float a = pad + i * bw, y = 0f;
                for (int r = 0; r < rows.Count && y < height - 0.01f; r++)
                {
                    float h = rows[r].nominal * s; string piece = rows[r].piece;
                    if (y + h > height - 0.01f || r == rows.Count - 1) { h = height - y; piece = "kit-f-bay-blank-lod0"; }   // the top course is stretched to the roof
                    if (skips.Any(k => a + bw > k.a && a < k.b && y < k.top)) { y += h; continue; }
                    var mesh = KitMesh(piece); if (!mesh) { y += h; continue; }
                    float nomH = mesh.bounds.size.y;
                    var pos = start + along * (a + bw) + Vector3.up * y;   // the kit's x runs -w..0: its origin is the bay's right end
                    ci.Add(new CombineInstance { mesh = mesh, transform = Matrix4x4.TRS(pos, rot, new Vector3(s, h / nomH, s)) }); placed++;
                    y += h;
                }
            }
            if (piers)
                for (float a = pad; a <= length - pad + 0.01f; a += bw * 4f)
                {
                    if (skips.Any(k => a + 1.5f > k.a && a - 1.5f < k.b)) continue;
                    var mesh = KitMesh("kit-f-pier-buttress-lod0"); if (!mesh) break;
                    ci.Add(new CombineInstance { mesh = mesh, transform = Matrix4x4.TRS(start + along * (a + 1.5f) + outN * 0.02f, rot, new Vector3(3f, height / mesh.bounds.size.y, s)) }); placed++;
                }
            return placed;
        }

        static GameObject KitCombine(string name, List<CombineInstance> ci, Transform parent)
        {
            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 }; mesh.CombineMeshes(ci.ToArray(), true, true); mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, MatDir + "/" + name.Replace(' ', '_') + ".asset");
            var go = new GameObject(name); go.transform.SetParent(parent);
            go.AddComponent<MeshFilter>().sharedMesh = mesh; var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = KitMat();
            mr.allowOcclusionWhenDynamic = false;   // a dynamic mesh 1 m in front of the baked wall occluders was culled whole in play
            return go;
        }

        // the hall faces: inner faces of every wall, the outer faces the street sees, the proving hall's sawtooth roof, the tiers' faces and their machinery
        static string BuildKitCladding(string json, LLayout lay, Transform parent)
        {
            var look = JsonUtility.FromJson<LLookHost>(json).look; KitCladdingOn = look != null && look.kitCladding;
            if (!KitCladdingOn) return "kit cladding off";
            if (!KitMesh("kit-f-bay-plated-lod0")) return "kit cladding: the Foundry kit is missing";
            foreach (var m in AssetDatabase.FindAssets("t:Mesh", new[] { MatDir }).Select(AssetDatabase.GUIDToAssetPath).Where(p => p.Contains("Kit_")).ToList()) AssetDatabase.DeleteAsset(m);
            int pieces = 0, faces = 0;
            foreach (var e in lay.enclosures.Where(e => e.kind == "hall" && (e.id == "proving_hall" || e.id == "war_works_hall")))
            {
                var r = R4(e.rect); float t = e.t, H = e.h;
                List<(float, float, float)> Skips(string side, bool inner)
                {
                    var l = (e.doors ?? new LDoor[0]).Where(d => d.side == side).Select(d => (d.from, d.to, d.y + d.h)).ToList();
                    if (inner && e.id == "proving_hall" && side == "w") l.Add((583f, 606f, 20f));   // the furnace door (FoundryHalls)
                    return l;
                }
                // inner faces (start = the left end seen from inside), the run measured along cross(up, out)
                var ci = new List<CombineInstance>();
                pieces += KitFace(ci, new Vector3(r.xMin + t, 0f, r.yMin + t), Vector3.forward, r.width - 2f * t, H, 3f, Skips("s", true).Select(k => (k.Item1 - (r.xMin + t), k.Item2 - (r.xMin + t), k.Item3)).ToList());
                pieces += KitFace(ci, new Vector3(r.xMax - t, 0f, r.yMax - t), Vector3.back, r.width - 2f * t, H, 3f, Skips("n", true).Select(k => ((r.xMax - t) - k.Item2, (r.xMax - t) - k.Item1, k.Item3)).ToList());
                pieces += KitFace(ci, new Vector3(r.xMin + t, 0f, r.yMax - t), Vector3.right, r.height - 2f * t, H, 3f, Skips("w", true).Select(k => ((r.yMax - t) - k.Item2, (r.yMax - t) - k.Item1, k.Item3)).ToList());
                pieces += KitFace(ci, new Vector3(r.xMax - t, 0f, r.yMin + t), Vector3.left, r.height - 2f * t, H, 3f, Skips("e", true).Select(k => (k.Item1 - (r.yMin + t), k.Item2 - (r.yMin + t), k.Item3)).ToList());
                KitCombine("Kit_" + e.id + "_inner", ci, parent); faces += 4;
                // outer faces the street sees (the two halls share a wall where the line hall's north face meets the proving hall's south face: neither is clad there)
                var co = new List<CombineInstance>();
                // outer faces: start is the left end seen from outside (north +x, south -x, west +z, east -z)
                List<(float, float, float)> RunX(string side, bool rev) => Skips(side, false).Select(k => rev ? (r.xMax - k.Item2, r.xMax - k.Item1, k.Item3) : (k.Item1 - r.xMin, k.Item2 - r.xMin, k.Item3)).ToList();
                List<(float, float, float)> RunZ(string side, bool rev) => Skips(side, false).Select(k => rev ? (r.yMax - k.Item2, r.yMax - k.Item1, k.Item3) : (k.Item1 - r.yMin, k.Item2 - r.yMin, k.Item3)).ToList();
                if (e.id == "proving_hall")
                {
                    pieces += KitFace(co, new Vector3(r.xMin, 0f, r.yMax), Vector3.forward, r.width, H, 3f, RunX("n", false));
                    pieces += KitFace(co, new Vector3(r.xMin, 0f, r.yMin), Vector3.left, r.height, H, 3f, RunZ("w", false));
                    pieces += KitFace(co, new Vector3(r.xMax, 0f, r.yMax), Vector3.right, r.height, H, 3f, RunZ("e", true));
                }
                else
                {
                    pieces += KitFace(co, new Vector3(r.xMax, 0f, r.yMin), Vector3.back, r.width, H, 3f, RunX("s", true));
                    pieces += KitFace(co, new Vector3(r.xMin, 0f, r.yMin), Vector3.left, r.height, H, 3f, RunZ("w", false));
                    pieces += KitFace(co, new Vector3(r.xMax, 0f, r.yMax), Vector3.right, r.height, H, 3f, RunZ("e", true));
                }
                faces += 3;
                KitCombine("Kit_" + e.id + "_outer", co, parent);
                // the proving hall's roof: sawtooth teeth at 3x (22.5 m runs, 9.6 m high) on the roof slab, glazed faces north
                if (e.id == "proving_hall")
                {
                    var rf = new List<CombineInstance>(); var seg = KitMesh("kit-f-sawtooth-roof-segment-lod0");
                    if (seg)
                        for (float x = r.xMin; x + 12f <= r.xMax + 0.01f; x += 12f)
                            for (float z = r.yMin; z + 24f <= r.yMax + 0.01f; z += 24f)
                            { rf.Add(new CombineInstance { mesh = seg, transform = Matrix4x4.TRS(new Vector3(x + 12f, H + 1f, z), Quaternion.identity, new Vector3(3f, 3f, 3f)) }); pieces++; }
                    KitCombine("Kit_proving_hall_roof", rf, parent);
                }
            }
            // the Warden's tiers: kit bays on every face (2x: 8 m bays), each block from the top of the one it stands on
            var tc = new List<CombineInstance>();
            foreach (var (tr, y) in Tiers)
            {
                float y0 = y <= 8.01f ? 0f : y - 8f;
                foreach (var (st, outN, len) in new[] { (new Vector3(tr.xMin, y0, tr.yMin), Vector3.back, tr.width), (new Vector3(tr.xMax, y0, tr.yMax), Vector3.forward, tr.width), (new Vector3(tr.xMin, y0, tr.yMax), Vector3.left, tr.height), (new Vector3(tr.xMax, y0, tr.yMin), Vector3.right, tr.height) })
                {
                    // the start is the face's left end seen from outside
                    var startPt = outN == Vector3.back ? new Vector3(tr.xMax, y0, tr.yMin) : outN == Vector3.forward ? new Vector3(tr.xMin, y0, tr.yMax) : outN == Vector3.left ? new Vector3(tr.xMin, y0, tr.yMin) : new Vector3(tr.xMax, y0, tr.yMax);
                    pieces += KitFace(tc, startPt + outN * 0.05f, outN, len, y - y0, 2f, new List<(float, float, float)>(), piers: false);
                }
            }
            KitCombine("Kit_tiers", tc, parent);
            // machinery on the tiers: a transfer tower and a conveyor gallery along the back of each 8 m top, a slewing crane on each 24 m top (look only)
            var mc = new List<CombineInstance>(); int mach = 0;
            foreach (var (tr, y) in Tiers.Where(q => q.Item2 > 7.9f && q.Item2 < 8.1f))
            {
                bool west = tr.center.x < 860f; float xb = west ? tr.xMax - 4f : tr.xMin + 4f;   // the strip of the 8 m top the 16 m block leaves, at its disc edge
                var tower = KitMesh("Conveyor/kit-f-transfer-tower-lod0"); var gal = KitMesh("Conveyor/kit-f-conveyor-gallery-lod0"); var tres = KitMesh("Conveyor/kit-f-conveyor-trestle-lod0");
                foreach (float z in new[] { tr.yMin + 2f, tr.yMax - 12f }) if (tower) { mc.Add(new CombineInstance { mesh = tower, transform = Matrix4x4.TRS(new Vector3(west ? tr.xMax - 1f : tr.xMin + 11f, y, z), Quaternion.identity, Vector3.one) }); mach++; }
                if (gal) for (float z = tr.yMin + 12f; z < tr.yMax - 12f; z += 4f) { mc.Add(new CombineInstance { mesh = gal, transform = Matrix4x4.TRS(new Vector3(xb + 2f, y + 20f, z + 4f), Quaternion.Euler(0f, 90f, 0f), Vector3.one) }); mach++; }
                if (tres) foreach (float z in new[] { tr.yMin + 40f, tr.yMax - 40f }) { mc.Add(new CombineInstance { mesh = tres, transform = Matrix4x4.TRS(new Vector3(xb + 1f, y, z), Quaternion.Euler(0f, 90f, 0f), new Vector3(1f, 1.25f, 1f)) }); mach++; }
            }
            foreach (var (tr, y) in Tiers.Where(q => q.Item2 > 23.9f))
            {
                bool west = tr.center.x < 860f; var crane = KitMesh("Cranes/kit-f-slewing-crane-lod0"); var jib = KitMesh("Cranes/kit-f-slewing-crane-jib-lod0");
                var basePt = new Vector3(west ? tr.xMin + 6f : tr.xMax - 6f, y, tr.yMax - 6f);
                if (crane) { mc.Add(new CombineInstance { mesh = crane, transform = Matrix4x4.TRS(basePt, Quaternion.identity, Vector3.one) }); mach++; }
                if (jib) { mc.Add(new CombineInstance { mesh = jib, transform = Matrix4x4.TRS(basePt + Vector3.up * 12f, Quaternion.Euler(0f, 180f, 0f), Vector3.one) }); mach++; }   // the jib points south along the stack, over its own top
            }
            KitCombine("Kit_tier_machinery", mc, parent);
            return $"kit cladding: {faces} hall faces, the proving hall's sawtooth roof, the tiers' faces and {mach} machines; {pieces} kit pieces in 6 combined meshes";
        }
    }
}
