using Hardlight.Runtime.Dressing;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardlight.Runtime.Feel
{
    // The Foundry's smoke and plumes (smoke slice, tech-artist 2026-11-23): stack smoke, cooling-tower vapour and furnace fumes over the
    // heroes past the grid's edge (FoundrySmoke: sources, layout, the puff path; Hardlight/Smoke: the ink-and-cel puff). Mounted by
    // HlLookFog beside HlOutskirts; draws only on the Foundry Belt while the heroes draw (their root is its parent, so it goes with them),
    // under `look smoke on` (LookProfile.Smoke, on by default, off under `look old`) and FoundrySmoke.On. One mesh, one renderer, the one
    // material (the one new material the Foundry plans kept for smoke): 2 draw calls (forward and depth-normals), no shadow, no collider.
    // Rebuilt when the raid, the heroes' root or the quality changes (quality low: half the puffs, no furnace fumes); reduced effects (F8,
    // FeelSettings.Reduced) set the clock to FoundrySmoke.ReducedRate and stop the edge boil, no rebuild. Photo mode keeps it (city, not a
    // guide). Nothing here is read by the sim; nothing is hashed.
    public sealed class HlSmoke : MonoBehaviour
    {
        HlRunner runner;
        GameObject go; Mesh mesh; Material mat;
        GameObject builtRoot; KitPlanResult builtPlan; bool builtLow, builtSmog, builtWant, shaderMissing; int builtPuffs; float builtRate = -1f;
        static readonly int WindId = Shader.PropertyToID("_SmokeWind"), ClockId = Shader.PropertyToID("_SmokeClock"),
            RimId = Shader.PropertyToID("_SmokeRim"), EmberId = Shader.PropertyToID("_SmokeEmber");

        /// <summary>The smoke draws now.</summary>
        public bool Shown => go != null && go.activeSelf;
        /// <summary>The mesh now drawn (null when none): tests read it.</summary>
        public Mesh Mesh => Shown ? mesh : null;
        public Material Material => mat;
        public MeshRenderer Renderer => go != null ? go.GetComponent<MeshRenderer>() : null;
        /// <summary>Puffs in the mesh now (0 when none).</summary>
        public int Puffs => Shown ? builtPuffs : 0;

        public void Init(HlRunner r) { runner = r; }

        /// <summary>Whether the smoke should draw: on the Foundry, the heroes mounted, both switches on.</summary>
        public static bool Wanted(bool foundry, bool heroesMounted) => foundry && heroesMounted && FoundrySmoke.On && LookProfile.Smoke;

        /// <summary>The clock vector for the material: x the rate, y the boil (reduced effects: slower, no boil).</summary>
        public static Vector4 Clock(bool reduced) => reduced ? new Vector4(FoundrySmoke.ReducedRate, 0f, 0f, 0f) : new Vector4(1f, 1f, 0f, 0f);

        void LateUpdate()
        {
            var raid = runner != null ? runner.Raid : null;
            var dv = runner != null ? runner.DistrictView : null;
            var root = dv != null ? dv.FoundryHeroesRoot : null;
            Sync(HlFogRules.IsFoundry(raid), root, LookProfile.LowQuality, FeelSettings.Reduced, LookProfile.SmogOn, dv != null ? dv.FoundryKitPlan : null);
        }

        /// <summary>Mounts, rebuilds or hides the smoke for this state; tests call it directly with a heroes root of their own.</summary>
        public void Sync(bool foundry, GameObject heroesRoot, bool low, bool reduced, bool smog = false, KitPlanResult plan = null)
        {
            if (!smog) plan = null;   // the flues only exist under smog: the plan never rebuilds today's smoke
            bool want = Wanted(foundry, heroesRoot != null);
            if (go == null) builtRoot = null;   // went with the heroes' root (UnmountHeroes destroys it)
            if (want != builtWant || heroesRoot != builtRoot || low != builtLow || smog != builtSmog || plan != builtPlan)
            {
                builtWant = want; builtLow = low; builtSmog = smog; builtPlan = plan;
                if (!want) { if (go != null) go.SetActive(false); }
                else Build(heroesRoot, low, smog, plan);
            }
            if (Shown) SetClock(reduced);
        }

        void SetClock(bool reduced)
        {
            float rate = reduced ? FoundrySmoke.ReducedRate : 1f;
            if (mat == null || rate == builtRate) return;
            builtRate = rate; mat.SetVector(ClockId, Clock(reduced));
        }

        void Build(GameObject heroesRoot, bool low, bool smog, KitPlanResult plan)
        {
            if (mat == null && !shaderMissing) { mat = MakeMaterial(); shaderMissing = mat == null; }
            if (mat == null) { if (go != null) go.SetActive(false); return; }   // the shader is not in this build: draw nothing (one warning), never a broken material
            if (mesh == null) mesh = new Mesh { name = "foundry smoke" };
            builtPuffs = FoundrySmoke.Fill(mesh, low, smog, plan != null ? plan.Buildings : null);
            if (go == null || go.transform.parent != heroesRoot.transform)
            {
                if (go != null) Gone(go);
                go = new GameObject("foundry smoke");
                go.transform.SetParent(heroesRoot.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
                mr.lightProbeUsage = LightProbeUsage.Off; mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
                mr.allowOcclusionWhenDynamic = false;
            }
            builtRoot = heroesRoot; builtRate = -1f;
            go.SetActive(true);
            Debug.Log($"[kit] foundry smoke: {builtPuffs} puffs, {mesh.vertexCount} vertices, quality {(low ? "low" : "high")}{(smog ? ", smog" : "")}");
        }

        /// <summary>The one smoke material (Hardlight/Smoke), or null when the shader is missing.</summary>
        public static Material MakeMaterial()
        {
            var m = HlShaderRefs.NewMaterial("Hardlight/Smoke", "hl foundry smoke");
            if (m == null) return null;
            m.SetVector(WindId, new Vector4(FoundrySmoke.Wind.x, FoundrySmoke.Wind.y, 0f, 0f));
            m.SetVector(ClockId, Clock(false));
            var rim = FoundrySmoke.RimColour.linear; m.SetVector(RimId, new Vector4(rim.r, rim.g, rim.b, FoundrySmoke.RimPx));
            var e = FoundrySmoke.Ember.linear; m.SetVector(EmberId, new Vector4(e.r, e.g, e.b, 1f));
            return m;
        }

        static void Gone(Object o) { if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }

        void OnDestroy()
        {
            if (go != null) Gone(go);
            if (mesh != null) Gone(mesh);
            if (mat != null) Gone(mat);
            go = null; mesh = null; mat = null;
        }
    }
}
