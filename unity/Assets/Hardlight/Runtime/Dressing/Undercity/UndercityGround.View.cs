using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardlight.Runtime.Dressing
{
    // The view of UndercityGround.Plan (S10): the lit marks, the glow strips and windows and the night pools, merged into one mesh each per 256 m cell.
    // Dressing only: no collider, no sim read after the plan. The pools are the NeonHalo material (additive, flat, uv at the middle so the stipple
    // never clears them), on at night with the sign schedule, off by day (the renderers are disabled, so they cost no draw). The glow material
    // dims by day. Attaches itself to the running raid's district (UndercityGroundBoot), as the State layer does.
    public sealed class UndercityGroundView : MonoBehaviour
    {
        public const string RootName = "uc ground";
        public static UndercityGroundView Instance { get; private set; }
        public GdPlan Plan { get; private set; }
        public District Built { get; private set; }
        public int Draws { get; private set; }

        readonly List<Mesh> ownMeshes = new List<Mesh>();
        readonly List<Material> ownMats = new List<Material>();
        readonly List<Renderer> poolRenderers = new List<Renderer>();
        Mesh deckMesh; Renderer deckRenderer; bool[] deckUp;   // the strips under the deck: one mesh, rebuilt without the strips of a deck chunk that is no longer standing
        public int DeckStripVerts => deckMesh != null ? deckMesh.vertexCount : 0;
        Material litMat, toneMat, glowMat, poolMat, whiteMat;

        public static UndercityGroundView Sync(District d, Transform parent = null)
        {
            if (Instance != null) { if (Instance.Built == d && d != null) return Instance; Instance.Dispose(); }
            if (!UndercityGround.Enabled || d == null || d.Level == null || d.Level.Profile != ProfileId.Undercity) return null;
            var go = new GameObject(RootName);
            if (parent != null) go.transform.SetParent(parent, false);
            var v = go.AddComponent<UndercityGroundView>(); v.Make(d); return v;
        }

        public static void Clear() { if (Instance != null) Instance.Dispose(); }

        void Dispose()
        {
            foreach (var m in ownMeshes) if (m) Kill(m);
            foreach (var m in ownMats) if (m) Kill(m);
            ownMeshes.Clear(); ownMats.Clear(); poolRenderers.Clear(); deckMesh = null; deckRenderer = null; deckUp = null;
            if (Instance == this) { Instance = null; HlNightPools.Extra.Clear(); HlNightPools.ExtraVersion++; }
            Kill(gameObject);
        }

        void OnDestroy() { if (Instance == this) Instance = null; }
        static void Kill(Object o) { if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }

        void Make(District d)
        {
            Instance = this; Built = d; Plan = UndercityGround.Plan(d);
            litMat = new Material(HlPalette.Lit) { name = "uc ground lit" };
            litMat.SetColor("_BaseColor", Color.white); litMat.SetFloat("_UseVertexColor", 1f); litMat.SetFloat("_WashScale", 0.6f);
            toneMat = new Material(litMat) { name = "uc ground tone" };   // the ground's own tones (stains, joints, drains): not scaled with the night
            glowMat = new Material(HlPalette.Lit) { name = "uc ground glow" };
            glowMat.SetColor("_BaseColor", Color.white); glowMat.SetFloat("_UseVertexColor", 1f); glowMat.SetFloat("_EmissionFromVertex", 1f);
            glowMat.SetColor("_EmissionColor", new Color(0.6f, 0.6f, 0.6f, 1f));
            poolMat = new Material(HlShaderRefs.Find("Hardlight/NeonHalo")) { name = "uc ground pools" }; poolMat.SetFloat("_Intensity", 0f);
            ownMats.Add(litMat); ownMats.Add(toneMat); ownMats.Add(glowMat); ownMats.Add(poolMat);
            Draws = 0;
            foreach (var kv in Plan.Tone) Emit("tone " + kv.Key, kv.Value, toneMat, false, false);
            // District 1 item 4: the white paint (edge lines, chevrons, rings) on its own material, so the night keeps it readable (`look ucpodium`)
            whiteMat = new Material(litMat) { name = "uc ground white" }; ownMats.Add(whiteMat);
            foreach (var kv in Plan.Lit) { SplitWhite(kv.Value, out var wa, out var ra); Emit("lit " + kv.Key, ra, litMat, false, false); Emit("lit white " + kv.Key, wa, whiteMat, false, false); }
            foreach (var kv in Plan.Glow) Emit("glow " + kv.Key, kv.Value, glowMat, false, false);
            foreach (var kv in Plan.Fix) Emit("light fixtures " + kv.Key, kv.Value, toneMat, false, false);   // map look wave 3: mast and flood posts
            foreach (var kv in Plan.FixGlow) Emit("light glow " + kv.Key, kv.Value, glowMat, false, false);   // lamp lenses, flood lenses, the strips under the deck
            deckUp = new bool[Built.Chunks.Count]; RefreshDeckStrips(true);
            foreach (var kv in Plan.Pool) Emit("pool " + kv.Key, kv.Value, poolMat, true, true);
            HlNightPools.Extra.Clear(); HlNightPools.Extra.AddRange(Plan.Sources); HlNightPools.ExtraVersion++;
            Update();
        }

        Renderer Emit(string name, GdAcc a, Material m, bool pool, bool halo)
        {
            if (a.V.Count == 0) return null;
            var go = new GameObject(name); go.transform.SetParent(transform, false);
            var mesh = new Mesh { name = "uc ground " + name, indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(a.V); mesh.SetNormals(a.N); mesh.SetColors(a.C);
            if (halo) { var uv = new Vector2[a.V.Count]; for (int i = 0; i < uv.Length; i++) uv[i] = new Vector2(0.5f, 0.5f); mesh.SetUVs(0, uv); }
            mesh.SetTriangles(a.T, 0); mesh.RecalculateBounds(); ownMeshes.Add(mesh);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = !pool;
            if (!pool) r.renderingLayerMask |= HlLook.SpillLayer;
            if (pool) { r.enabled = false; poolRenderers.Add(r); }
            Draws++;
            return r;
        }

        /// The strips of every deck chunk that is no longer standing go with it (a collapsed span takes its lights with it): the one strip mesh is rebuilt without them.
        /// A view built after the collapse is built from the same states, so a peer sees what the host sees.
        public void RefreshDeckStrips(bool force = false)
        {
            if (Built == null || Plan == null || deckUp == null) return;
            bool changed = force;
            for (int i = 0; i < deckUp.Length && i < Built.Chunks.Count; i++) { bool up = Built.Chunks[i].State == ChunkState.Standing; if (deckUp[i] != up) { deckUp[i] = up; changed = true; } }
            if (!changed) return;
            var acc = new GdAcc(); var keys = new List<int>(Plan.DeckGlow.Keys); keys.Sort();
            foreach (int k in keys) { if (k <= 0 || k >= deckUp.Length || !deckUp[k]) continue; var a = Plan.DeckGlow[k]; int i0 = acc.V.Count; acc.V.AddRange(a.V); acc.N.AddRange(a.N); acc.C.AddRange(a.C); foreach (int t in a.T) acc.T.Add(t + i0); }
            if (deckMesh == null)
            {
                var go = new GameObject("deck strips"); go.transform.SetParent(transform, false);
                deckMesh = new Mesh { name = "uc ground deck strips", indexFormat = IndexFormat.UInt32 }; ownMeshes.Add(deckMesh);
                go.AddComponent<MeshFilter>().sharedMesh = deckMesh;
                deckRenderer = go.AddComponent<MeshRenderer>(); deckRenderer.sharedMaterial = glowMat; deckRenderer.shadowCastingMode = ShadowCastingMode.Off; deckRenderer.renderingLayerMask |= HlLook.SpillLayer; Draws++;
            }
            deckMesh.Clear(); deckMesh.SetVertices(acc.V); deckMesh.SetNormals(acc.N); deckMesh.SetColors(acc.C); deckMesh.SetTriangles(acc.T, 0); deckMesh.RecalculateBounds();
            deckRenderer.enabled = acc.V.Count > 0;
        }

        float lastLevel = -1f;
        void Update()
        {
            if (poolMat == null) return;
            RefreshDeckStrips();
            float nb = Mathf.Clamp01(Shader.GetGlobalFloat("_HlNightBlend"));
            float level = HlDayNight.Signs(nb);
            if (Mathf.Abs(level - lastLevel) < 0.002f && lastPodium == LookProfile.UcPodium) return;
            lastLevel = level;
            poolMat.SetFloat("_Intensity", level);
            bool on = level > 0.01f; foreach (var r in poolRenderers) if (r != null && r.enabled != on) r.enabled = on;
            float e = Mathf.Lerp(0.4f, 0.8f, nb); glowMat.SetColor("_EmissionColor", new Color(e, e, e, 1f));
            bool pod = LookProfile.UcPodium; lastPodium = pod;
            float pk = NightPaint(level, pod, false); litMat.SetColor("_BaseColor", new Color(pk, pk, pk, 1f));   // paint is not a light: it darkens with the night
            float pw = NightPaint(level, pod, true); if (whiteMat != null) whiteMat.SetColor("_BaseColor", new Color(pw, pw, pw, 1f));
        }
        bool lastPodium;

        /// District 1 item 4: the podium paint's value at night level (0 day, 1 night). Old: 0.5 for all paint. `look ucpodium`: red bands and the
        /// rest keep PodiumNight, the white lines and chevrons WhiteNight (under the bloom threshold: vertex white is about 0.8 linear).
        public const float OldNight = 0.5f, PodiumNight = 0.72f, WhiteNight = 0.8f;
        public static float NightPaint(float level, bool podium, bool white) => Mathf.Lerp(1f, !podium ? OldNight : white ? WhiteNight : PodiumNight, Mathf.Clamp01(level));

        /// White paint: a light, unsaturated vertex colour (linear: the lowest channel over 0.4, the spread under 0.2). The stains, joints and red stay.
        public static bool IsWhitePaint(Color c) { float lo = Mathf.Min(c.r, Mathf.Min(c.g, c.b)), hi = Mathf.Max(c.r, Mathf.Max(c.g, c.b)); return lo > 0.4f && hi - lo < 0.2f; }

        static void SplitWhite(GdAcc a, out GdAcc white, out GdAcc rest)
        {
            white = new GdAcc(); rest = new GdAcc();
            var mapW = new int[a.V.Count]; var mapR = new int[a.V.Count];
            for (int i = 0; i < mapW.Length; i++) mapW[i] = mapR[i] = -1;
            for (int t = 0; t + 2 < a.T.Count; t += 3)
            {
                bool w = IsWhitePaint(a.C[a.T[t]]); var o = w ? white : rest; var map = w ? mapW : mapR;
                for (int k = 0; k < 3; k++)
                {
                    int vi = a.T[t + k];
                    if (map[vi] < 0) { map[vi] = o.V.Count; o.V.Add(a.V[vi]); o.N.Add(a.N[vi]); o.C.Add(a.C[vi]); }
                    o.T.Add(map[vi]);
                }
            }
        }
    }

    public sealed class UndercityGroundBoot : MonoBehaviour
    {
        float next; District last;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            if (FindFirstObjectByType<UndercityGroundBoot>() != null) return;
            var go = new GameObject("uc ground boot") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go); go.AddComponent<UndercityGroundBoot>();
        }

        void Update()
        {
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + 0.5f;
            var run = FindFirstObjectByType<HlRunner>();
            var d = run != null && run.Raid != null && (run.Game == null || run.Game.WorldShown) ? run.Raid.District : null;
            if (d == last && (UndercityGroundView.Instance != null) == (d != null && UndercityGround.Enabled && d.Level != null && d.Level.Profile == ProfileId.Undercity)) return;
            last = d;
            if (d == null) UndercityGroundView.Clear(); else UndercityGroundView.Sync(d);
        }
    }
}
