using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
using Hardlight.Runtime;
#endif

namespace SailOut
{
    // U-1: the Juggernaut's body for SailOut. The Editor bakes Hardlight's own ASSET-048 r12 body (JuggernautBody.Build: the hunched torso, the
    // super arm and its five shield plates, the small arm, the legs and the head, read only) into Assets/SailOut/Enemies/so_juggernaut.prefab
    // with URP Lit materials on the GLBs' own textures, so the run loads it by asset reference (SoUplinkMission.JuggernautPrefab), never Resources.
    // The pivots keep Hardlight's names (body, torso, SuperUpperArm, SuperForearm, SmallArm, ThighR, ShinR, ThighL, ShinL, Head; shield plate 0..4),
    // which SoJuggernaut poses. Built 10 m tall with its soles at the root; SoJuggernaut scales it to the boss's height.
    // Without the prefab SoJuggernaut builds a primitive stand-in (Stand).
    public static class SoJuggernautModel
    {
        public const string PrefabPath = "Assets/SailOut/Enemies/so_juggernaut.prefab";
        public const float BuiltHeight = 10f;

        // The stand-in: a hunched gunmetal block body, a big shield arm and legs (only when the prefab is missing).
        public static GameObject Stand(Transform parent)
        {
            var root = new GameObject("juggernaut stand-in"); root.transform.SetParent(parent, false);
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.32f, 0.3f, 0.34f) };
            void Box(string n, Vector3 at, Vector3 size, Transform p = null)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.Destroy(g.GetComponent<Collider>());
                g.name = n; g.transform.SetParent(p ? p : root.transform, false); g.transform.localPosition = at; g.transform.localScale = size;
                g.GetComponent<Renderer>().sharedMaterial = mat;
            }
            var body = new GameObject("body").transform; body.SetParent(root.transform, false); body.localPosition = new Vector3(0f, 4.5f, 0f);
            var torso = new GameObject("torso").transform; torso.SetParent(body, false);
            Box("hump", new Vector3(0f, 1.5f, 0f), new Vector3(6f, 4f, 5f), torso);
            foreach (var (n, x) in new[] { ("SuperUpperArm", 3.6f), ("SmallArm", -3.4f) })
            {
                var a = new GameObject(n).transform; a.SetParent(torso, false); a.localPosition = new Vector3(x, 2.5f, 0.5f);
                Box("arm", new Vector3(0f, -2.4f, 0.6f), n == "SmallArm" ? new Vector3(1.4f, 4.5f, 1.4f) : new Vector3(2.6f, 5.5f, 2.6f), a);
            }
            foreach (var (n, x) in new[] { ("ThighR", 1.6f), ("ThighL", -1.6f) })
            {
                var l = new GameObject(n).transform; l.SetParent(root.transform, false); l.localPosition = new Vector3(x, 4f, -0.5f);
                Box("leg", new Vector3(0f, -2f, 0f), new Vector3(1.8f, 4f, 1.8f), l);
            }
            return root;
        }

#if UNITY_EDITOR
        // Menu: Metr0niks/SailOut/Build Juggernaut Prefab (and SoUplinkScene.WireBoss). Returns a one-line report.
        [MenuItem("Metr0niks/SailOut/Build Juggernaut Prefab")]
        public static void BuildMenu() => Debug.Log(Build());

        public static string Build()
        {
            const string dir = "Assets/SailOut/Enemies/Juggernaut";
            if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets/SailOut/Enemies", "Juggernaut");
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var holder = new GameObject("so_juggernaut");
            var body = JuggernautBody.Build(holder.transform, BuiltHeight, a => Mat(dir, a, lit));
            if (body == null) { Object.DestroyImmediate(holder); return "Juggernaut: a part is missing from HlMeshRefs (Hardlight > Build > Rebuild Mesh Refs)"; }
            int plates = 0;
            if (JuggernautBody.ShieldReady)
            {
                var seat = body[JuggernautBody.Part.SuperForearm].Find("seat");
                for (int i = 0; i < 5; i++)
                {
                    var sp = JuggernautBody.ShieldPlates[i]; var a = JuggernautBody.ExtraAsset(sp.Glb);
                    var pv = new GameObject("shield plate " + i).transform; pv.SetParent(seat, false);
                    pv.localPosition = JuggernautBody.ShieldPlatePos(i, 0f); pv.localRotation = JuggernautBody.ShieldPlateRot(i, 0f);
                    pv.localScale = Vector3.one * (JuggernautBody.ShieldScaleInForearm * sp.Scale * 0.6f / JuggernautBody.Stretch);   // BossView.ShieldSize 0.6
                    var go = new GameObject("tripo " + a.Name); go.transform.SetParent(pv, false);
                    go.AddComponent<MeshFilter>().sharedMesh = a.Mesh; go.AddComponent<MeshRenderer>().sharedMaterial = Mat(dir, a, lit);
                    plates++;
                }
            }
            var p = PrefabUtility.SaveAsPrefabAsset(holder, PrefabPath);
            Object.DestroyImmediate(holder);
            AssetDatabase.SaveAssets();
            return $"Juggernaut prefab {PrefabPath}: {body.BuiltParts} parts ({body.Count}), {plates} shield plates, {(p ? "saved" : "NOT saved")}";
        }

        // One URP Lit material per GLB, on the GLB's own texture from HlMeshRefs (TripoKit's shrunk copy is not an asset).
        static Material Mat(string dir, TripoAsset a, Shader lit)
        {
            string path = dir + "/" + a.Name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(lit); AssetDatabase.CreateAsset(m, path); }
            m.shader = lit;
            Texture tex = HlMeshRefs.TryGet(a.Name, out _, out var t) ? t : null;
            if (tex == null && a.Tex != null && AssetDatabase.Contains(a.Tex)) tex = a.Tex;
            if (tex) m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", Color.white); m.SetFloat("_Smoothness", 0.2f); m.SetFloat("_Metallic", 0.1f);
            EditorUtility.SetDirty(m);
            return m;
        }
#endif
    }
}
