using System;
using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardlight.Runtime.Dressing
{
    // The view of UndercityState.Plan (S8, Undercity look swarm): the State kit's pieces merged into a few region meshes (128 m columns of x, one
    // lit and one glow draw each), the annex skin, the State screens' words, and the camera heads with their sight cones. Dressing only: no
    // collider, no sim read after the plan, no rule. The heads sweep slowly and the cones are light drawn in a pale warm white that never
    // changes (the sim's vault cameras have a red lens and a red cone, VaultFx; these are not them). Cameras far from the view are switched off.
    public sealed class UndercityStateView : MonoBehaviour
    {
        public const string RootName = "uc-state";
        public const float Region = 128f, CullDist = 240f, ConeLen = 25f, ConeSlope = 0.12f, Pitch = 24f;
        public static UndercityStateView Instance { get; private set; }

        public StPlan Plan { get; private set; }
        public District Built { get; private set; }
        public int Draws { get; private set; }
        public int Triangles { get; private set; }
        public int HeadCount => heads.Count;

        sealed class Acc
        {
            public readonly List<Vector3> V = new List<Vector3>(), N = new List<Vector3>(); public readonly List<Color> C = new List<Color>(); public readonly List<int> T = new List<int>();
            public int Tris => T.Count / 3;
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, Color col)
            {
                int i = V.Count; V.Add(a); V.Add(b); V.Add(c); V.Add(d);
                for (int k = 0; k < 4; k++) { N.Add(n); C.Add(col); }
                T.Add(i); T.Add(i + 1); T.Add(i + 2); T.Add(i); T.Add(i + 2); T.Add(i + 3);
            }
            public void Box(Vector3 centre, Vector3 s, Color col)
            {
                Vector3 h = s * 0.5f; Vector3 x = new Vector3(h.x, 0, 0), y = new Vector3(0, h.y, 0), z = new Vector3(0, 0, h.z);
                Quad(centre + x - z - y, centre + x + z - y, centre + x + z + y, centre + x - z + y, Vector3.right, col);
                Quad(centre - x + z - y, centre - x - z - y, centre - x - z + y, centre - x + z + y, Vector3.left, col);
                Quad(centre + z - x - y, centre + z + x - y, centre + z + x + y, centre + z - x + y, Vector3.forward, col);
                Quad(centre - z + x - y, centre - z - x - y, centre - z - x + y, centre - z + x + y, Vector3.back, col);
                Quad(centre + y - x - z, centre + y + x - z, centre + y + x + z, centre + y - x + z, Vector3.up, col);
            }
        }

        sealed class Head { public Transform Pivot; public StCam Cam; public Renderer Cone; }
        readonly List<Head> heads = new List<Head>();
        readonly List<Mesh> ownMeshes = new List<Mesh>();
        readonly List<Material> ownMats = new List<Material>();
        Material litMat, glowMat, coneMat;
        Camera cam; float nextCull;

        // ---- entry points -------------------------------------------------------------------------------------------------------------
        /// Builds (or rebuilds) the State dressing for a district; null or a non-Undercity district clears it. Same district, same result.
        public static UndercityStateView Sync(District d, Transform parent = null)
        {
            UndercityWayfinding.Sync(d, parent);   // the wayfinding plates under the deck (ads takeover 7a): the State's, shown whether or not the State kit is (KitShown)
            if (Instance != null) { if (Instance.Built == d && d != null) return Instance; Instance.Dispose(); }
            if (!UndercityState.Enabled || !UndercityState.KitShown || d == null || d.Level == null || d.Level.Profile != ProfileId.Undercity) return null;
            var go = new GameObject(RootName);
            if (parent != null) go.transform.SetParent(parent, false);
            var v = go.AddComponent<UndercityStateView>();
            v.Make(d);
            return v;
        }

        public static void Clear() { UndercityWayfinding.Clear(); if (Instance != null) Instance.Dispose(); }

        void Dispose()
        {
            foreach (var m in ownMeshes) if (m) Kill(m);
            foreach (var m in ownMats) if (m) Kill(m);
            ownMeshes.Clear(); ownMats.Clear(); heads.Clear();
            if (Instance == this) Instance = null;
            Kill(gameObject);
        }

        void OnDestroy() { if (Instance == this) Instance = null; }
        static void Kill(UnityEngine.Object o) { if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }

        // ---- the build -----------------------------------------------------------------------------------------------------------------
        static Color Lin(string hex) => HlPalette.Hex(hex).linear;

        void Make(District d)
        {
            Instance = this; Built = d;
            Plan = UndercityState.Plan(d);
            litMat = new Material(HlPalette.Lit) { name = "uc state lit" };
            litMat.SetColor("_BaseColor", Color.white); litMat.SetFloat("_UseVertexColor", 1f); litMat.SetFloat("_WashScale", 0.6f);
            glowMat = new Material(HlPalette.Lit) { name = "uc state glow" };
            glowMat.SetColor("_BaseColor", Color.white); glowMat.SetFloat("_UseVertexColor", 1f); glowMat.SetFloat("_EmissionFromVertex", 1f);
            glowMat.SetColor("_EmissionColor", new Color(1.7f, 1.7f, 1.7f, 1f));
            ownMats.Add(litMat); ownMats.Add(glowMat);

            var lit = new Dictionary<int, Acc>(); var glow = new Dictionary<int, Acc>();
            Acc A(Dictionary<int, Acc> m, float x) { int k = Mathf.FloorToInt(x / Region); if (!m.TryGetValue(k, out var a)) m[k] = a = new Acc(); return a; }

            // the kit pieces
            foreach (var pc in Plan.Pieces)
            {
                string name = pc.Kind == StKind.Leg ? "st-leg" : pc.Kind == StKind.Fortress ? "st-fortress" : pc.Kind == StKind.Mast ? "st-mast" : pc.Kind == StKind.Dock ? "st-dock" : pc.Kind == StKind.Banner ? "st-banner" : "st-screen";
                var mesh = UcStateRefs.Get(name); if (mesh == null) continue;
                var M = Matrix4x4.TRS(pc.Pos, Quaternion.Euler(0f, pc.Yaw, 0f), new Vector3(pc.Scale, pc.Scale, pc.Scale * pc.ScaleZ));
                Append(A(lit, pc.Pos.x), mesh, 0, M); if (mesh.subMeshCount > 1) Append(A(glow, pc.Pos.x), mesh, 1, M);
                if (pc.Kind == StKind.Screen) Words(A(glow, pc.Pos.x), pc, M);
            }
            // the annex skin
            if (Plan.Clad.Count > 0 || Plan.CladBoxes.Count > 0)
            {
                Color[] tones = { Lin(UndercityState.Gunmetal), Lin(UndercityState.GunmetalLift), Lin(UndercityState.GunmetalDeep) };
                var red = Lin(UndercityState.State);
                foreach (var q in Plan.Clad)
                {
                    if (q.Tone == 3) A(glow, q.A.x).Quad(q.A, q.B, q.C, q.D, q.N, red);
                    else A(lit, q.A.x).Quad(q.A, q.B, q.C, q.D, q.N, tones[q.Tone]);
                }
                foreach (var b in Plan.CladBoxes) A(lit, b.center.x).Box(b.center, b.size, tones[2]);
            }
            foreach (var r in Plan.Rim) A(glow, r.center.x).Box(r.center, r.size, Lin(UndercityState.State));
            var root = transform;
            Draws = 0; Triangles = 0;
            foreach (var kv in lit) Emit(root, "lit " + kv.Key, kv.Value, litMat, true);
            foreach (var kv in glow) Emit(root, "glow " + kv.Key, kv.Value, glowMat, false);

            // the camera heads and their cones
            var headMesh = UcStateRefs.Get("st-camhead");
            coneMat = new Material(HlShaderRefs.Find("Sprites/Default")) { name = "uc state cone" }; ownMats.Add(coneMat);
            var coneMesh = ConeMesh(); ownMeshes.Add(coneMesh);
            var hr = new GameObject("heads"); hr.transform.SetParent(root, false);
            foreach (var c in Plan.Cams)
            {
                var pv = new GameObject("head"); pv.transform.SetParent(hr.transform, false); pv.transform.position = c.Head;
                pv.transform.rotation = Quaternion.Euler(Pitch, c.Yaw, 0f);
                if (headMesh != null)
                {
                    var hm = new GameObject("housing"); hm.transform.SetParent(pv.transform, false);
                    hm.AddComponent<MeshFilter>().sharedMesh = headMesh;
                    var r = hm.AddComponent<MeshRenderer>(); r.sharedMaterials = new[] { litMat, glowMat }; r.shadowCastingMode = ShadowCastingMode.Off;
                    r.renderingLayerMask |= Feel.HlLook.SpillLayer;
                    Triangles += headMesh.triangles.Length / 3;
                }
                var cn = new GameObject("cone"); cn.transform.SetParent(pv.transform, false); cn.transform.localPosition = new Vector3(0f, 0f, 1.0f);
                cn.transform.localScale = new Vector3(ConeLen * ConeSlope, ConeLen * ConeSlope, ConeLen);
                cn.AddComponent<MeshFilter>().sharedMesh = coneMesh;
                var cr = cn.AddComponent<MeshRenderer>(); cr.sharedMaterial = coneMat; cr.shadowCastingMode = ShadowCastingMode.Off; cr.receiveShadows = false;
                heads.Add(new Head { Pivot = pv.transform, Cam = c, Cone = cr });
            }
        }

        void Emit(Transform root, string name, Acc a, Material m, bool shadows)
        {
            if (a.V.Count == 0) return;
            var go = new GameObject(name); go.transform.SetParent(root, false);
            var mesh = new Mesh { name = "uc state " + name, indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(a.V); mesh.SetNormals(a.N); mesh.SetColors(a.C); mesh.SetTriangles(a.T, 0);
            mesh.RecalculateBounds(); ownMeshes.Add(mesh);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            r.renderingLayerMask |= Feel.HlLook.SpillLayer;
            Draws++; Triangles += a.Tris;
        }

        static readonly Dictionary<Mesh, (Vector3[] v, Vector3[] n, Color[] c)> src = new Dictionary<Mesh, (Vector3[], Vector3[], Color[])>();

        static void Append(Acc into, Mesh m, int sub, Matrix4x4 M)
        {
            if (!src.TryGetValue(m, out var s) || s.v.Length != m.vertexCount) src[m] = s = (m.vertices, m.normals, m.colors);   // a reimported mesh keeps its instance: the vertex count tells
            var idx = m.GetIndices(Mathf.Min(sub, m.subMeshCount - 1));
            var nm = M.inverse.transpose; int v0 = into.V.Count;
            // vertices of this submesh only, remapped
            var map = new Dictionary<int, int>();
            foreach (int i in idx)
            {
                if (!map.TryGetValue(i, out int j))
                {
                    j = into.V.Count; map[i] = j;
                    into.V.Add(M.MultiplyPoint3x4(s.v[i])); into.N.Add(nm.MultiplyVector(s.n[i]).normalized);
                    into.C.Add(s.c != null && s.c.Length > i ? s.c[i] : Color.white);
                }
                into.T.Add(j);
            }
            // a mirrored transform (negative determinant) would flip the winding; ours never mirror
        }

        // ---- State screens: the words as glyph triangles on the panel (the font of the shop signs; English only until the lore-writer's text) ----
        void Words(Acc glow, StPiece pc, Matrix4x4 M)
        {
            var font = UndercityPlan.Font; if (font == null || font.Count == 0) return;
            string text = UndercityState.StateWords[pc.Word % UndercityState.StateWords.Length];
            if (!font.Covers(text)) return;
            var lines = SplitLines(text, 9);
            float zf = 1.08f, y = 7.6f; var white = Lin(UndercityState.Lens);
            Vector3 right = -M.MultiplyVector(Vector3.right), up = M.MultiplyVector(Vector3.up), n = M.MultiplyVector(Vector3.forward).normalized;
            for (int i = 0; i < lines.Count; i++)
            {
                var centre = M.MultiplyPoint3x4(new Vector3(0f, y - i * 1.9f, zf));
                Glyphs(glow, font, lines[i], centre, right.normalized, up.normalized, n, 8.4f * pc.Scale, 1.45f * pc.Scale, white);
            }
        }

        public static List<string> SplitLines(string s, int max)
        {
            var res = new List<string>(); string cur = "";
            foreach (var w in s.Split(' '))
            {
                if (cur.Length > 0 && cur.Length + 1 + w.Length > max) { res.Add(cur); cur = w; }
                else cur = cur.Length == 0 ? w : cur + " " + w;
            }
            if (cur.Length > 0) res.Add(cur);
            return res;
        }

        static void Glyphs(Acc b, UcSignFont f, string s, Vector3 centre, Vector3 right, Vector3 up, Vector3 n, float w, float h, Color col)
        {
            float pen = 0f, x0 = float.MaxValue, x1 = float.MinValue, y0 = float.MaxValue, y1 = float.MinValue;
            foreach (char ch in s)
            {
                if (!f.TryGlyph(ch, out var g)) continue;
                if (g.Ink) { x0 = Mathf.Min(x0, pen + g.Box.xMin); x1 = Mathf.Max(x1, pen + g.Box.xMax); y0 = Mathf.Min(y0, g.Box.yMin); y1 = Mathf.Max(y1, g.Box.yMax); }
                pen += g.Adv;
            }
            if (x1 <= x0 || y1 <= y0) return;
            float sc = Mathf.Min(w / (x1 - x0), h / (y1 - y0));
            var start = centre - right * ((x0 + x1) * 0.5f * sc) - up * ((y0 + y1) * 0.5f * sc);
            pen = 0f;
            foreach (char ch in s)
            {
                if (!f.TryGlyph(ch, out var g)) continue;
                if (g.Ink)
                {
                    int i0 = b.V.Count; var o = start + right * (pen * sc);
                    foreach (var v in g.V) { b.V.Add(o + right * (v.x * sc) + up * (v.y * sc)); b.N.Add(n); b.C.Add(col); }
                    for (int k = 0; k + 2 < g.T.Length; k += 3) { b.T.Add(i0 + g.T[k]); b.T.Add(i0 + g.T[k + 2]); b.T.Add(i0 + g.T[k + 1]); }   // the viewer's right is -x of the kit frame: winding flips
                }
                pen += g.Adv;
            }
        }

        // ---- the sight cone: apex at the lens (z 0), a 12-sided fan to z 1 at radius 1; vertex alpha fades from the lens out; no lens flare ----
        public static Mesh ConeMesh()
        {
            const int N = 12;
            var v = new List<Vector3> { Vector3.zero }; var c = new List<Color> { new Color(1f, 0.96f, 0.84f, 0.025f) }; var t = new List<int>();
            for (int i = 0; i < N; i++)
            {
                float a = 2f * Mathf.PI * i / N;
                v.Add(new Vector3(Mathf.Cos(a), Mathf.Sin(a), 1f)); c.Add(new Color(1f, 0.96f, 0.84f, 0.0f));
            }
            for (int i = 0; i < N; i++) { t.Add(0); t.Add(1 + (i + 1) % N); t.Add(1 + i); }
            var m = new Mesh { name = "uc state cone" };
            m.SetVertices(v); m.SetColors(c); m.SetTriangles(t, 0); m.RecalculateBounds();
            return m;
        }

        // ---- the sweep ----------------------------------------------------------------------------------------------------------------------
        public static float SweepYaw(in StCam c, float t) => c.Yaw + c.Sweep * Mathf.Sin(2f * Mathf.PI * (t / c.Period + c.Phase));

        void Update()
        {
            if (heads.Count == 0) return;
            if (Time.unscaledTime >= nextCull)
            {
                nextCull = Time.unscaledTime + 0.5f;
                if (cam == null) cam = Camera.main;
                if (cam != null)
                {
                    var p = cam.transform.position;
                    foreach (var h in heads) { bool on = (h.Pivot.position - p).sqrMagnitude < CullDist * CullDist; if (h.Pivot.gameObject.activeSelf != on) h.Pivot.gameObject.SetActive(on); }
                }
            }
            float nb = Mathf.Clamp01(Shader.GetGlobalFloat("_HlNightBlend"));   // 0 when unset
            if (coneMat != null) coneMat.color = new Color(1f, 1f, 1f, Mathf.Lerp(1f, 6f, nb));   // 0.05 at the lens by day (double sided: about 0.1 seen), at most 0.25 at night
            float t = Time.time;
            foreach (var h in heads) if (h.Pivot.gameObject.activeSelf) h.Pivot.rotation = Quaternion.Euler(Pitch, SweepYaw(h.Cam, t), 0f);
        }
    }

    // Attaches the State dressing to the running raid's district without a hook in the dressing files: every half second it looks at the runner's
    // district and builds, replaces or clears the layer. (A direct call, UndercityStateView.Sync(district), does the same.)
    public sealed class UndercityStateBoot : MonoBehaviour
    {
        float next; District last;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            if (FindFirstObjectByType<UndercityStateBoot>() != null) return;
            var go = new GameObject("uc state boot") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go); go.AddComponent<UndercityStateBoot>();
        }

        void Update()
        {
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + 0.5f;
            var run = FindFirstObjectByType<HlRunner>();
            var d = run != null && run.Raid != null && (run.Game == null || run.Game.WorldShown) ? run.Raid.District : null;
            if (d == last && (UndercityStateView.Instance != null) == (d != null && UndercityState.Enabled && UndercityState.KitShown && d.Level != null && d.Level.Profile == ProfileId.Undercity)) return;
            last = d;
            if (d == null) UndercityStateView.Clear(); else UndercityStateView.Sync(d);
        }
    }
}
