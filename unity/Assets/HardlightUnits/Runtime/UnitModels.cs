using System.Collections.Generic;
using System.Text;
using InkPoc.Render;
using UnityEngine;

namespace Hardlight.Units
{
    /// Builds the Hardlight unit models (ASSET-017) from their JSON part trees in Resources/HardlightUnits:
    /// primitives under named pivots, shaded with InkLit. Materials are cached and shared between units.
    /// tools/unit-models/render.mjs renders the same JSON for the review page, so keep the two in step:
    /// Unity primitive meshes, Quaternion.Euler, size = full extents, cyl/capsule/cone along local Y.
    public static class UnitModels
    {
        public const string ResourceFolder = "HardlightUnits";
        const float GlowHdr = 2.4f;

        /// Hit flash colours (InkLit _FlashColor): government units flash red-white, crew pink. Never pink on gov.
        public static readonly Color GovFlash = new Color(1f, 0.82f, 0.78f);
        public static readonly Color CrewFlash = new Color(1f, 0.31f, 0.6f);

        /// TimO -> "tim-o", PoliceWalker -> "police-walker" (the JSON file name).
        public static string FileId(UnitId id)
        {
            var s = id.ToString();
            var b = new StringBuilder();
            for (int i = 0; i < s.Length; i++)
            {
                if (i > 0 && char.IsUpper(s[i])) b.Append('-');
                b.Append(char.ToLowerInvariant(s[i]));
            }
            return b.ToString();
        }

        static readonly Dictionary<UnitId, UnitSpec> specs = new Dictionary<UnitId, UnitSpec>();
        static Dictionary<string, Color> palette;

        /// Drops every cached spec, palette and material. Runs on play-mode entry, so JSON edits show up even
        /// with domain reload turned off; call it by hand after editing a part tree in the Editor.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ClearCaches()
        {
            specs.Clear();
            palette = null;
            mats.Clear();
            hazard.Clear();
            stripes = null;
            meshes.Clear();
            cone = null;
        }

        public static UnitSpec Spec(UnitId id)
        {
            if (specs.TryGetValue(id, out var s)) return s;
            var text = Resources.Load<TextAsset>(ResourceFolder + "/" + FileId(id));
            Debug.Assert(text != null, "missing part tree " + FileId(id));
            s = JsonUtility.FromJson<UnitSpec>(text.text);
            specs[id] = s;
            return s;
        }

        public static Color Paint(string key)
        {
            if (palette == null)
            {
                var text = Resources.Load<TextAsset>(ResourceFolder + "/palette");
                Debug.Assert(text != null, "missing palette.json");
                palette = new Dictionary<string, Color>();
                foreach (var c in JsonUtility.FromJson<PaletteSpec>(text.text).colors)
                {
                    ColorUtility.TryParseHtmlString("#" + c.hex, out var col);
                    palette[c.key] = col;
                }
            }
            Debug.Assert(palette.ContainsKey(key), "unknown paint " + key);
            return palette[key];
        }

        /// Build a unit under parent. Returns its rig; the GameObject is named after the unit's file id.
        public static UnitRig Build(UnitId id, Transform parent, UnitVariant variant = UnitVariant.Normal)
        {
            var spec = Spec(id);
            bool gov = spec.side == "gov";
            var go = new GameObject(FileId(id));
            go.transform.SetParent(parent, false);
            var rig = go.AddComponent<UnitRig>();
            rig.Id = id;
            rig.Variant = variant;
            rig.Provisional = spec.provisional;
            rig.Root = go.transform;

            var pivots = new Dictionary<string, Transform> { { "Root", go.transform } };
            var renderers = new List<Renderer>();
            var trim = new List<Renderer>();
            foreach (var p in spec.pivots)
            {
                var parentT = string.IsNullOrEmpty(p.parent) ? go.transform : pivots[p.parent];
                var t = new GameObject(p.name).transform;
                t.SetParent(parentT, false);
                t.localPosition = V3(p.pos);
                t.localEulerAngles = V3(p.euler);
                pivots[p.name] = t;
                if (p.parts == null) continue;
                for (int i = 0; i < p.parts.Length; i++)
                {
                    var part = p.parts[i];
                    bool isTrim = part.slot == "trim";
                    var r = Part(t, part, i, isTrim && variant == UnitVariant.Elite ? "GovAmber" : part.paint, gov);
                    renderers.Add(r);
                    if (isTrim) trim.Add(r);
                }
            }

            var g = spec.rig ?? new RigSpec();
            rig.Hips = Find(pivots, g.hips);
            rig.Body = Find(pivots, g.body);
            rig.TorsoYaw = Find(pivots, g.torsoYaw);
            rig.TorsoPitch = Find(pivots, g.torsoPitch);
            rig.Eye = Find(pivots, g.eye);
            rig.Mark = Find(pivots, g.mark);
            rig.Tell = Find(pivots, g.tell);
            rig.Turret = Find(pivots, g.turret);
            rig.Legs = FindAll(pivots, g.legs);
            rig.GaitA = FindAll(pivots, g.gaitA);
            rig.GaitB = FindAll(pivots, g.gaitB);
            rig.Muzzles = FindAll(pivots, g.muzzles);
            rig.Rotors = FindAll(pivots, g.rotors);
            rig.Props = FindAll(pivots, g.props);
            rig.Renderers = renderers.ToArray();
            rig.TrimRenderers = trim.ToArray();
            rig.LocalBounds = LocalBounds(go.transform);
            rig.HeightMetres = rig.LocalBounds.size.y;
            return rig;
        }

        static Vector3 V3(float[] a) => a != null && a.Length >= 3 ? new Vector3(a[0], a[1], a[2]) : Vector3.zero;

        static Transform Find(Dictionary<string, Transform> pivots, string name)
            => !string.IsNullOrEmpty(name) && pivots.TryGetValue(name, out var t) ? t : null;

        static Transform[] FindAll(Dictionary<string, Transform> pivots, string[] names)
        {
            if (names == null) return new Transform[0];
            var list = new List<Transform>();
            foreach (var n in names) { var t = Find(pivots, n); if (t != null) list.Add(t); }
            return list.ToArray();
        }

        static Renderer Part(Transform pivot, PartSpec part, int index, string paint, bool gov)
        {
            var go = new GameObject(part.shape + index);
            var t = go.transform;
            t.SetParent(pivot, false);
            t.localPosition = V3(part.pos);
            t.localEulerAngles = V3(part.euler);
            var size = V3(part.size);
            bool tall = part.shape == "cyl" || part.shape == "capsule";
            t.localScale = tall ? new Vector3(size.x, size.y * 0.5f, size.z) : size;
            go.AddComponent<MeshFilter>().sharedMesh = MeshFor(part.shape);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = paint == "Hazard" ? Hazard(part.shape, size, gov) : MaterialFor(paint, part.glow, gov);
            return r;
        }

        static readonly Dictionary<(string, bool, bool), Material> mats = new Dictionary<(string, bool, bool), Material>();

        /// One shared InkLit material per paint, glow and side. Glowing paints get an HDR emission so they bloom;
        /// the side sets the hit-flash colour. A copy of the cached Lit material, so the flash colour never leaks
        /// into other users of InkVolumeFactory.Lit.
        public static Material MaterialFor(string paint, bool glow, bool gov)
        {
            if (mats.TryGetValue((paint, glow, gov), out var m) && m != null) return m;
            var c = Paint(paint);
            m = new Material(InkVolumeFactory.Lit(c, glow ? c * GlowHdr : Color.black)) { name = "Unit " + paint + (glow ? " glow" : "") + (gov ? " gov" : " crew") };
            m.SetColor("_FlashColor", gov ? GovFlash : CrewFlash);
            mats[(paint, glow, gov)] = m;
            return m;
        }

        // ---------- hazard stripes: a small yellow and black texture, one shared material per stripe count ----------
        static Texture2D stripes;
        static readonly Dictionary<(int, bool), Material> hazard = new Dictionary<(int, bool), Material>();

        static Material Hazard(string shape, Vector3 size, bool gov)
        {
            // about one stripe pair every 0.45 m along the part's long side (round parts: around the rim)
            float run = shape == "box" ? Mathf.Max(size.x, size.z, size.y) : Mathf.PI * Mathf.Max(size.x, size.z);
            int n = Mathf.Clamp(Mathf.RoundToInt(run / 0.45f), 1, 32);
            if (hazard.TryGetValue((n, gov), out var m) && m != null) return m;
            if (stripes == null)
            {
                Color y = Paint("Hazard"), k = Paint("InkBlack");
                stripes = new Texture2D(32, 32, TextureFormat.RGBA32, false) { name = "HazardStripes", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
                var px = new Color[32 * 32];
                for (int j = 0; j < 32; j++) for (int i = 0; i < 32; i++) px[j * 32 + i] = ((i + j) % 32) < 16 ? y : k;
                stripes.SetPixels(px);
                stripes.Apply();
            }
            m = new Material(InkVolumeFactory.Lit(Color.white)) { name = "Unit Hazard x" + n + (gov ? " gov" : " crew") };
            m.SetTexture("_BaseMap", stripes);
            m.SetTextureScale("_BaseMap", new Vector2(n, 1));
            m.SetColor("_FlashColor", gov ? GovFlash : CrewFlash);
            hazard[(n, gov)] = m;
            return m;
        }

        // ---------- meshes: Unity's built-in primitive meshes (no CreatePrimitive, so no colliders and no
        // dependence on collider classes surviving code stripping in WebGL/IL2CPP), plus a centred cone ----------
        static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        static Mesh cone;

        static Mesh MeshFor(string shape)
        {
            switch (shape)
            {
                case "box": return Builtin("Cube.fbx");
                case "ball": return Builtin("New-Sphere.fbx");
                case "cyl": return Builtin("New-Cylinder.fbx");
                case "capsule": return Builtin("New-Capsule.fbx");
                case "cone": return Cone();
                default: Debug.LogError("unknown shape " + shape); return Builtin("Cube.fbx");
            }
        }

        static Mesh Builtin(string file)
        {
            if (meshes.TryGetValue(file, out var m) && m != null) return m;
            m = Resources.GetBuiltinResource<Mesh>(file);
            Debug.Assert(m != null, "missing built-in mesh " + file);
            meshes[file] = m;
            return m;
        }

        /// A cone along +Y centred on the origin: base radius 0.5 at y = -0.5, tip at y = 0.5, flat-shaded sides.
        public static Mesh Cone()
        {
            if (cone != null) return cone;
            const int sides = 20;
            var v = new List<Vector3>();
            var tri = new List<int>();
            var top = new Vector3(0, 0.5f, 0);
            var bottom = new Vector3(0, -0.5f, 0);
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2 / sides, a1 = (i + 1) * Mathf.PI * 2 / sides;
                var p0 = new Vector3(Mathf.Cos(a0) * 0.5f, -0.5f, Mathf.Sin(a0) * 0.5f);
                var p1 = new Vector3(Mathf.Cos(a1) * 0.5f, -0.5f, Mathf.Sin(a1) * 0.5f);
                int b = v.Count;
                v.Add(p0); v.Add(top); v.Add(p1);
                tri.Add(b); tri.Add(b + 1); tri.Add(b + 2);
                b = v.Count;
                v.Add(p0); v.Add(p1); v.Add(bottom);
                tri.Add(b); tri.Add(b + 1); tri.Add(b + 2);
            }
            cone = new Mesh { name = "UnitCone" };
            cone.SetVertices(v);
            cone.SetTriangles(tri, 0);
            cone.RecalculateNormals();
            cone.RecalculateBounds();
            return cone;
        }

        /// Bounds of every mesh in root space: the AABB of each mesh's local bounds corners, as Renderer.bounds does.
        public static Bounds LocalBounds(Transform root)
        {
            var toRoot = root.worldToLocalMatrix;
            bool any = false;
            var b = new Bounds();
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>())
            {
                var mb = mf.sharedMesh.bounds;
                var m = toRoot * mf.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var c = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var p = m.MultiplyPoint3x4(c);
                    if (!any) { b = new Bounds(p, Vector3.zero); any = true; }
                    else b.Encapsulate(p);
                }
            }
            return b;
        }
    }
}
