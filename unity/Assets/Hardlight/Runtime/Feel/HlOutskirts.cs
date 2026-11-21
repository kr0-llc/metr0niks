using System.Collections.Generic;
using Hardlight.Runtime.Dressing;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardlight.Runtime.Feel
{
    // The map edge (fix round W, item f; walkthrough 2026-11-21: from height the Foundry stopped at a flat plane with the sky's skyline
    // floating over the void). One mesh past the grid's rect: submesh 0 a street-level ground skirt (four trapezoids out to SkirtOut
    // metres), submesh 1 two rings of blocky skyline cards (boxes with no floor, some with a stepped top), 40 to 140 m tall, ring 1 from
    // Ring1In to Ring1Out and ring 2 from Ring2In to Ring2Out metres past the edge, in the far facade kind (FacadeKind) so they read as
    // more city in the ink look; HlStreetFog's edge term (HlFogRules.EdgeCover) sinks them into haze with distance. View only: no
    // collider, no shadow, two draw calls and at most MaxTris triangles on every platform (the web too); quality low drops ring 2 and the
    // stepped tops. The layout is a hash of the raid seed (no Random, no clock), so both co-op machines draw the same skyline.
    // Mounted by HlLookFog; built for op 2 (the Foundry Belt) only, rebuilt when the raid, the street height or the quality changes.
    public sealed class HlOutskirts : MonoBehaviour
    {
        public const float Ring1In = 60f, Ring1Out = 180f, Ring2In = 200f, Ring2Out = 400f, SkirtOut = 900f;
        public const float Ring1Lo = 40f, Ring1Hi = 90f, Ring2Lo = 60f, Ring2Hi = 140f, MaxHeight = 140f;
        public const int MaxTris = 6000, Draws = 2, FacadeKind = 1;
        /// The A/B switch (off: no outskirts, the edge as before; the fog's edge term stays with the fog).
        public static bool On = true;
        public static readonly Color GroundColour = HlPalette.Hex("2e2c3a"), CardColour = HlPalette.Hex("6a5f66");

        HlRunner runner; HlWeather weather;
        Hardlight.Sim.Raid built; float builtY = float.NaN; bool builtLow, builtOn;
        GameObject go; Mesh mesh; Material ground, cards;
        /// The mesh now drawn (null when none): tests read it.
        public Mesh Mesh => go != null && go.activeSelf ? mesh : null;
        public GameObject Root => go;

        public void Init(HlRunner r, HlWeather w) { runner = r; weather = w; }

        void LateUpdate()
        {
            var raid = runner != null ? runner.Raid : null;
            bool want = On && HlFogRules.IsFoundry(raid) && raid.District != null;
            float y = weather != null ? weather.StreetY : 0f;
            bool low = LookProfile.LowQuality;
            if (want == builtOn && raid == built && y == builtY && low == builtLow) return;
            builtOn = want; built = raid; builtY = y; builtLow = low;
            if (!want) { if (go != null) go.SetActive(false); return; }
            BuildFor(raid.District.Grid.W, raid.District.Grid.D, y, raid.Seed, low);
        }

        /// Builds (or rebuilds) the outskirts for a grid of w x d metres with its street at y; tests call it directly.
        public void BuildFor(int w, int d, float y, int seed, bool low)
        {
            if (mesh == null) mesh = new Mesh { name = "hl outskirts" };
            Fill(mesh, w, d, y, seed, low);
            if (go == null)
            {
                go = new GameObject("outskirts");
                go.transform.SetParent(transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
                mr.lightProbeUsage = LightProbeUsage.Off; mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
                ground = Make("hl outskirts ground", GroundColour, 0);
                cards = Make("hl outskirts cards", CardColour, FacadeKind);
                mr.sharedMaterials = new[] { ground, cards };
            }
            go.SetActive(true);
        }

        static readonly int FacadeKindId = Shader.PropertyToID("_FacadeKind"), FacadeParamsId = Shader.PropertyToID("_FacadeParams");
        static Material Make(string name, Color c, int kind)
        {
            var sh = HlPalette.Lit;
            if (sh == null) return null;
            var m = new Material(sh) { name = name, enableInstancing = true };
            m.SetColor("_BaseColor", c);
            m.SetFloat("_SeeThrough", 0f);   // never a blocker between the lens and a mech: no stipple test
            m.SetFloat("_Grime", kind > 0 ? 7f : 0f);
            m.SetFloat(FacadeKindId, kind);
            m.SetVector(FacadeParamsId, new Vector4(LookProfile.FacadeFade, 0f, LookProfile.Grime, kind));
            return m;
        }

        // ---- the mesh (pure: tests build it without a scene)

        static readonly List<Vector3> V = new List<Vector3>(4096), N = new List<Vector3>(4096);
        static readonly List<int> G = new List<int>(64), C = new List<int>(8192);

        /// Fills m with the skirt (submesh 0) and the cards (submesh 1); returns the triangle count.
        public static int Fill(Mesh m, int w, int d, float y, int seed, bool low)
        {
            V.Clear(); N.Clear(); G.Clear(); C.Clear();
            float gy = y - 0.05f;   // a hair under the street: no fight with the district's own floor at the edge
            float o = SkirtOut;
            // the skirt: four trapezoids from the grid's rect out to the outer rect, normals up
            Quad(G, new Vector3(-o, gy, -o), new Vector3(0, gy, 0), new Vector3(w, gy, 0), new Vector3(w + o, gy, -o), Vector3.up);          // south
            Quad(G, new Vector3(w, gy, 0), new Vector3(w, gy, d), new Vector3(w + o, gy, d + o), new Vector3(w + o, gy, -o), Vector3.up);    // east
            Quad(G, new Vector3(0, gy, d), new Vector3(-o, gy, d + o), new Vector3(w + o, gy, d + o), new Vector3(w, gy, d), Vector3.up);    // north
            Quad(G, new Vector3(-o, gy, -o), new Vector3(-o, gy, d + o), new Vector3(0, gy, d), new Vector3(0, gy, 0), Vector3.up);          // west
            uint h = (uint)seed * 2654435761u ^ 0x5bd1e995u;
            Ring(ref h, w, d, gy, Ring1In, Ring1Out, Ring1Lo, Ring1Hi, 24f, 48f, 3f, 12f, !low);
            if (!low) Ring(ref h, w, d, gy, Ring2In, Ring2Out, Ring2Lo, Ring2Hi, 30f, 70f, 6f, 20f, true);
            m.Clear();
            m.indexFormat = V.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            m.SetVertices(V); m.SetNormals(N);
            m.subMeshCount = 2;
            m.SetTriangles(G, 0, false); m.SetTriangles(C, 1, false);
            m.RecalculateBounds();
            return (G.Count + C.Count) / 3;
        }

        static float Next(ref uint h) { h ^= h << 13; h ^= h >> 17; h ^= h << 5; return (h & 0xffffff) / 16777216f; }

        // Cards along the four sides of the rect grown by [inner, outer]: north and south run the full grown width (they close the corners),
        // east and west the grid's depth.
        static void Ring(ref uint h, int w, int d, float y, float inner, float outer, float lo, float hi, float wLo, float wHi, float gLo, float gHi, bool steps)
        {
            for (int side = 0; side < 4; side++)
            {
                bool ns = side < 2;
                float a0 = ns ? -outer : 0f, a1 = ns ? w + outer : d;
                for (float a = a0 + Next(ref h) * gHi; a < a1;)
                {
                    float cw = Mathf.Lerp(wLo, wHi, Next(ref h)), cd = Mathf.Lerp(16f, 40f, Next(ref h));
                    float off = Mathf.Lerp(inner, Mathf.Max(inner, outer - cd), Next(ref h));
                    float ch = Mathf.Lerp(lo, hi, Next(ref h) * Next(ref h) * 0.5f + Next(ref h) * 0.5f);
                    float b = Mathf.Min(a + cw, a1);
                    // the card's footprint in world x, z (out from the edge by off, cd deep)
                    float x0, x1, z0, z1;
                    switch (side)
                    {
                        case 0: x0 = a; x1 = b; z0 = -off - cd; z1 = -off; break;          // south
                        case 1: x0 = a; x1 = b; z0 = d + off; z1 = d + off + cd; break;    // north
                        case 2: x0 = -off - cd; x1 = -off; z0 = a; z1 = b; break;          // west
                        default: x0 = w + off; x1 = w + off + cd; z0 = a; z1 = b; break;   // east
                    }
                    Box(x0, x1, y, y + ch, z0, z1);
                    if (steps && Next(ref h) < 0.3f && ch + 12f <= MaxHeight)
                    {
                        float ix = (x1 - x0) * 0.22f, iz = (z1 - z0) * 0.22f;
                        Box(x0 + ix, x1 - ix, y + ch, y + Mathf.Min(MaxHeight, ch + Mathf.Lerp(8f, 24f, Next(ref h))), z0 + iz, z1 - iz);
                    }
                    a = b + Mathf.Lerp(gLo, gHi, Next(ref h));
                }
            }
        }

        // A box with no floor: a top and four sides, each its own four vertices (flat normals for the ink edges), 10 triangles.
        static void Box(float x0, float x1, float y0, float y1, float z0, float z1)
        {
            Quad(C, new Vector3(x0, y1, z0), new Vector3(x0, y1, z1), new Vector3(x1, y1, z1), new Vector3(x1, y1, z0), Vector3.up);
            Quad(C, new Vector3(x0, y0, z0), new Vector3(x0, y1, z0), new Vector3(x1, y1, z0), new Vector3(x1, y0, z0), Vector3.back);
            Quad(C, new Vector3(x1, y0, z1), new Vector3(x1, y1, z1), new Vector3(x0, y1, z1), new Vector3(x0, y0, z1), Vector3.forward);
            Quad(C, new Vector3(x0, y0, z1), new Vector3(x0, y1, z1), new Vector3(x0, y1, z0), new Vector3(x0, y0, z0), Vector3.left);
            Quad(C, new Vector3(x1, y0, z0), new Vector3(x1, y1, z0), new Vector3(x1, y1, z1), new Vector3(x1, y0, z1), Vector3.right);
        }

        // a, b, c, d clockwise seen from the side n points to (Unity's front face)
        static void Quad(List<int> into, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n)
        {
            int i = V.Count;
            V.Add(a); V.Add(b); V.Add(c); V.Add(d);
            N.Add(n); N.Add(n); N.Add(n); N.Add(n);
            into.Add(i); into.Add(i + 1); into.Add(i + 2); into.Add(i); into.Add(i + 2); into.Add(i + 3);
        }

        void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
            if (ground != null) Destroy(ground);
            if (cards != null) Destroy(cards);
        }
    }
}
