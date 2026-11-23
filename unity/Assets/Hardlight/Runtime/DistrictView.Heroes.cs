using Hardlight.Runtime.Dressing;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardlight.Runtime
{
    // Foundry industrial scale, slice A (BOARD.md "Foundry industrial scale plan", items 1, 2, 5 and 6): the hero stack, the hero cooling tower and
    // the hero pipe run past the grid's north edge, view only; slice B (slices B-D plan, item 3) adds the nuclear plant to the same mesh
    // (FoundryHeroes.Plant.cs: the cooling tower pair, dome, turbine hall, switchyard, fence) and slice C the blast furnace works past the west
    // edge (FoundryHeroes.Furnace.cs: furnace, stoves, chimney, gas plant) and slice D the assembly bay across the water east (FoundryHeroes.Bay.cs:
    // bay, gantry crane, war machine), still one renderer and two submeshes. One merged mesh (FoundryHeroes.Build), one renderer, two submeshes on the kit's
    // own set F material and its one glow material (the Sodium service lamps by vertex hue): no new material, texture or shadow caster, no
    // collider, no voxel, no LOD (seen from 40 m or more, the low mesh is its own far form; the far clip is 1300 m). Mounted with the kit
    // (MountFoundryKit), so only on the Foundry Belt and only under `look kit`; `look heroes off` (LookProfile.Heroes) and FoundryHeroes.On
    // are the A/B. Its root is the district view's, not the kit's: the Netsight hologram hides the kit's skins, but it leaves the heroes as
    // it leaves HlOutskirts (drawn, in their own materials), and photo mode keeps them (they are city, not a guide).
    public sealed partial class DistrictView
    {
        GameObject fhGo; Mesh fhMesh; int[] fhTris; Bounds[] fhBox;

        public bool FoundryHeroesMounted => fhGo != null;
        public GameObject FoundryHeroesRoot => fhGo;
        public MeshRenderer FoundryHeroRenderer => fhGo != null ? fhGo.GetComponent<MeshRenderer>() : null;
        public Mesh FoundryHeroMesh => fhMesh;
        /// <summary>Triangles of the merged hero mesh, and of one hero (HeroPart order).</summary>
        public int FoundryHeroTriangles { get { int n = 0; if (fhTris != null) foreach (int t in fhTris) n += t; return n; } }
        public int FoundryHeroTrianglesOf(HeroPart p) => fhTris != null ? fhTris[(int)p] : 0;
        public Bounds FoundryHeroBounds(HeroPart p) => fhBox != null ? fhBox[(int)p] : default;

        bool HeroesWanted => FoundryHeroes.On && LookProfile.Heroes && fkRoot != null && fkMats != null;

        void MountHeroes()
        {
            UnmountHeroes();
            if (!HeroesWanted) return;
            bool glowSub = !KitWeb || FoundryHeroes.GlowOnWeb;
            var panel = KitMeshes.StripRange(KitMeshes.StripPanel);
            var uv = new Vector2(0.5f, (panel.x + panel.y) * 0.5f);
            var glowUv = new Vector2(0.5f, (KitMeshes.FGlowV0 + KitMeshes.FGlowV1) * 0.5f);
            var data = FoundryHeroes.Build((ink, tone, x) => KitColour(ink, Mathf.Clamp((int)x, 0, district.Grid.W - 1), tone), HeroLamp, glowSub, uv, glowUv, worksPalette: true);   // kr0 2026-11-23: the works in soot rust and gunmetal
            fhMesh = new Mesh { name = "foundry heroes", indexFormat = data.V.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            fhMesh.SetVertices(data.V); fhMesh.SetNormals(data.N); fhMesh.SetColors(data.C); fhMesh.SetUVs(0, data.Uv);
            bool glows = data.Glow.Count > 0;
            fhMesh.subMeshCount = glows ? 2 : 1;
            fhMesh.SetTriangles(data.Set, 0, false);
            if (glows) fhMesh.SetTriangles(data.Glow, 1, false);
            fhMesh.RecalculateBounds();
            fhMesh.UploadMeshData(Application.isPlaying);   // EditMode tests read it back
            fhTris = (int[])data.Tris.Clone(); fhBox = (Bounds[])data.PartBounds.Clone();
            fhGo = new GameObject("foundry heroes");
            fhGo.transform.SetParent(transform, false);
            fhGo.AddComponent<MeshFilter>().sharedMesh = fhMesh;
            var mr = fhGo.AddComponent<MeshRenderer>();
            mr.sharedMaterials = glows ? new[] { fkMats[KitBuffer.SetF], fkMats[KitBuffer.GlowF] } : new[] { fkMats[KitBuffer.SetF] };
            mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = true;
            mr.lightProbeUsage = LightProbeUsage.Off; mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            var parts = new System.Text.StringBuilder();
            for (int i = 0; i < fhTris.Length; i++) parts.Append(i == 0 ? "" : ", ").Append((HeroPart)i).Append(' ').Append(fhTris[i]);
            Debug.Log($"[kit] foundry heroes: {FoundryHeroTriangles} triangles ({parts}), {data.V.Count} vertices, {fhMesh.subMeshCount} submeshes");
        }

        void UnmountHeroes()
        {
            if (fhGo != null) Gone(fhGo);
            if (fhMesh != null) Gone(fhMesh);
            fhGo = null; fhMesh = null; fhTris = null; fhBox = null;
        }

        /// <summary>The service lamps' glow vertex: Sodium (#ff9a2e, the street fog's lamp, never the kit amber) at LampLevel, always lit.</summary>
        public static Color32 HeroLamp => KitMeshes.GlowVertex(Feel.HlFogRules.WarmHex.linear * FoundryHeroes.LampLevel, Feel.HlLook.KitAlwaysLit);
    }
}
