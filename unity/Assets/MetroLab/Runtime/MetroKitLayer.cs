using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Metr0niks.MetroLab
{
    // Showcase Street's kit layer (TDD section 7, "Prop and decal layer"): the canon ASSET-042 cut cards (shop signs, posters, ads, tags, trim)
    // on the street walls, as one mesh of quads drawn by MetroLab/InkCard (alpha-cut, writes depth and normals). Placement is Gen's KitPlan;
    // this class reads the atlas rectangles, builds the quads and sizes each card in metres from the rect JSON. A code with no rect draws nothing.
    // Showcase only: MetroLabRunner adds it when the plan has a Gallery, so the generated city is unchanged. Not hashed.
    public sealed class MetroKitLayer : MonoBehaviour
    {
        [Serializable] public class RectJson { public string id, code; public int x, y, w, h; public float u0, v0, u1, v1; public float[] size_m; public bool words; }
        [Serializable] public class AtlasJson { public int width, height; public RectJson[] rects; }

        public const string AtlasPath = "Assets/MetroLab/Art/Kit/kit-atlas.png";

        public Texture2D Atlas;      // empty = the Editor loads Art/Kit/kit-atlas.png (the lab is Editor-only, TDD section 7)
        public TextAsset Rects;      // likewise kit-atlas.json
        public KitCatalog Catalog { get; private set; }
        public List<KitPlacement> Placements { get; private set; } = new List<KitPlacement>();
        public int Cards => Placements.Count;
        public int Triangles => Placements.Count * 2;

        Material mat; Mesh mesh; GameObject go;

        // The rectangle table from the JSON text: ids, codes, UVs (v up), size in metres and the words flag.
        public static AtlasJson Parse(string json) => JsonUtility.FromJson<AtlasJson>(json);

        public static string ReadRects()
        {
#if UNITY_EDITOR
            return System.IO.File.ReadAllText(System.IO.Path.Combine(Application.dataPath, "MetroLab/Art/Kit/kit-atlas.json"));
#else
            return null;
#endif
        }

        public static KitCatalog CatalogOf(AtlasJson a)
        {
            var cat = new KitCatalog();
            foreach (var r in a.rects) cat.Add(new KitCut { Id = r.id, Code = r.code, W = r.size_m[0], H = r.size_m[1], Words = r.words });
            return cat;
        }

        public void Build(MetroPlan plan)
        {
            Clear();
            if (plan == null || plan.Gallery == null) return;
            string json = Rects != null ? Rects.text : ReadRects();
            var tex = Atlas;
#if UNITY_EDITOR
            if (tex == null) tex = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(AtlasPath);
#endif
            var shader = Shader.Find("MetroLab/InkCard");
            if (string.IsNullOrEmpty(json) || tex == null || shader == null) { Debug.LogWarning("Metro Lab kit layer: atlas, rects or MetroLab/InkCard missing, no cards"); return; }
            var atlas = Parse(json);
            Catalog = CatalogOf(atlas);
            var uv = new Dictionary<string, RectJson>();
            foreach (var r in atlas.rects) uv[r.id] = r;
            Placements = KitPlan.Build(plan, Catalog);

            int n = Placements.Count;
            var pos = new Vector3[n * 4]; var nor = new Vector3[n * 4]; var uvs = new Vector2[n * 4]; var tri = new int[n * 6];
            float tx = .5f / atlas.width, ty = .5f / atlas.height;   // half a texel in, so a neighbour's pixels never bleed across the cut
            for (int i = 0; i < n; i++)
            {
                var k = Placements[i]; var r = uv[k.Id];
                float hw = k.W * .5f, sx = k.NZ < 0 ? 1 : -1;       // the viewer's right is +x when the card faces -z, -x when it faces +z
                var nm = new Vector3(0, 0, k.NZ);
                int b = i * 4;
                pos[b] = new Vector3(k.X - sx * hw, k.Y, k.Z); pos[b + 1] = new Vector3(k.X - sx * hw, k.Y + k.H, k.Z);
                pos[b + 2] = new Vector3(k.X + sx * hw, k.Y + k.H, k.Z); pos[b + 3] = new Vector3(k.X + sx * hw, k.Y, k.Z);
                uvs[b] = new Vector2(r.u0 + tx, r.v0 + ty); uvs[b + 1] = new Vector2(r.u0 + tx, r.v1 - ty);
                uvs[b + 2] = new Vector2(r.u1 - tx, r.v1 - ty); uvs[b + 3] = new Vector2(r.u1 - tx, r.v0 + ty);
                for (int j = 0; j < 4; j++) nor[b + j] = nm;
                tri[i * 6] = b; tri[i * 6 + 1] = b + 1; tri[i * 6 + 2] = b + 2; tri[i * 6 + 3] = b; tri[i * 6 + 4] = b + 2; tri[i * 6 + 5] = b + 3;
            }
            mesh = new Mesh { name = "kit cards", indexFormat = n * 4 > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.vertices = pos; mesh.normals = nor; mesh.uv = uvs; mesh.triangles = tri; mesh.RecalculateBounds();
            mat = new Material(shader) { name = "kit cards", mainTexture = tex };
            go = new GameObject("kit cards");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat; mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
        }

        public void Clear()
        {
            Placements = new List<KitPlacement>(); Catalog = null;
            if (go != null) Kill(go);
            if (mesh != null) Kill(mesh);
            if (mat != null) Kill(mat);
            go = null; mesh = null; mat = null;
        }

        static void Kill(UnityEngine.Object o) { if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }

        void OnDestroy() { Clear(); }
    }
}
