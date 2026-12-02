using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardlight.Runtime.Garage
{
    // Small builders for the garage set: ink-lit primitives (no colliders, see-through stipple off), cached materials, struts,
    // tubes for cables, and TextMesh tags. View only.
    public static class GarageKit
    {
        static readonly Dictionary<long, Material> cache = new Dictionary<long, Material>();
        static Font font;

        public static void ClearCache()
        {
            foreach (var m in cache.Values) if (m != null) Object.Destroy(m);
            cache.Clear();
        }

        static long Key(Color c, float glow)
        {
            int r = Mathf.RoundToInt(c.r * 255), g = Mathf.RoundToInt(c.g * 255), b = Mathf.RoundToInt(c.b * 255), k = Mathf.RoundToInt(glow * 10);
            return ((long)r << 40) | ((long)g << 32) | ((long)b << 24) | (long)(k & 0xffff);
        }

        // An ink-lit material. glow > 0 makes it a neon (HDR emission of its own colour); grime is the dark band at a wall's foot.
        public static Material Mat(Color c, float glow = 0f, float grime = 0f)
        {
            long key = Key(c, glow) ^ ((long)Mathf.RoundToInt(grime) << 56);
            if (cache.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(Feel.HlPalette.Lit) { name = glow > 0 ? "garage neon" : "garage ink", enableInstancing = true };
            m.SetColor("_BaseColor", c);
            m.SetFloat("_SeeThrough", 0f);
            m.SetFloat("_UseVertexColor", 1f);      // keeps the facade windows off the walls
            m.SetFloat("_Grime", grime);
            m.SetFloat("_WashScale", 0.5f);
            if (glow > 0) m.SetColor("_EmissionColor", c * glow);
            m.SetColor("_NetColor", new Color(0.27f, 0.88f, 1f, 0f));
            cache[key] = m;
            return m;
        }

        public static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }

        static GameObject Prim(PrimitiveType t, Transform parent, string name, Material m, bool shadows)
        {
            var go = GameObject.CreatePrimitive(t);
            go.name = name;
            var col = go.GetComponent<Collider>(); if (col != null) Object.Destroy(col);
            go.transform.SetParent(parent, false);
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = m; mr.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off; mr.receiveShadows = true;
            return go;
        }

        public static GameObject Box(Transform parent, Vector3 pos, Vector3 size, Material m, Vector3? euler = null, bool shadows = true)
        {
            var go = Prim(PrimitiveType.Cube, parent, "box", m, shadows);
            go.transform.localPosition = pos; go.transform.localScale = size;
            if (euler.HasValue) go.transform.localRotation = Quaternion.Euler(euler.Value);
            return go;
        }

        // A box standing on the floor: pos is the centre of its foot.
        public static GameObject Stand(Transform parent, Vector3 foot, Vector3 size, Material m, float yaw = 0f)
            => Box(parent, foot + Vector3.up * size.y * 0.5f, size, m, new Vector3(0, yaw, 0));

        public static GameObject Cyl(Transform parent, Vector3 pos, float radius, float height, Material m, Vector3? euler = null, bool shadows = true)
        {
            var go = Prim(PrimitiveType.Cylinder, parent, "cyl", m, shadows);
            go.transform.localPosition = pos; go.transform.localScale = new Vector3(radius * 2f, height * 0.5f, radius * 2f);
            if (euler.HasValue) go.transform.localRotation = Quaternion.Euler(euler.Value);
            return go;
        }

        public static GameObject Ball(Transform parent, Vector3 pos, Vector3 size, Material m, bool shadows = true)
        {
            var go = Prim(PrimitiveType.Sphere, parent, "ball", m, shadows);
            go.transform.localPosition = pos; go.transform.localScale = size;
            return go;
        }

        // A cylinder between two points (struts, chains, straps, tubes).
        public static GameObject Strut(Transform parent, Vector3 a, Vector3 b, float radius, Material m, bool shadows = true)
        {
            var d = b - a; float len = d.magnitude;
            var go = Prim(PrimitiveType.Cylinder, parent, "strut", m, shadows);
            go.transform.localPosition = (a + b) * 0.5f;
            go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, d.normalized);
            go.transform.localScale = new Vector3(radius * 2f, len * 0.5f, radius * 2f);
            return go;
        }

        // A hanging or lying cable: a catenary-ish sag between a and b, as a chain of struts and joints (fills one mesh each, no allocation per frame).
        public static void Cable(Transform parent, Vector3 a, Vector3 b, float sag, float radius, Material m, int segs = 10)
        {
            Vector3 prev = a;
            for (int i = 1; i <= segs; i++)
            {
                float t = i / (float)segs;
                var p = Vector3.Lerp(a, b, t); p.y -= sag * 4f * t * (1f - t);
                Strut(parent, prev, p, radius, m, false);
                prev = p;
            }
        }

        // A cable that follows a polyline (floor runs).
        public static void Run(Transform parent, Vector3[] pts, float radius, Material m)
        {
            for (int i = 1; i < pts.Length; i++) Strut(parent, pts[i - 1], pts[i], radius, m, false);
        }

        public static Font Font => font != null ? font : font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        static Material textMat;
        // A painted or glowing tag. Rich text allowed. Faces -Z of the parent (turn with yaw). Unlit; drawn over its wall.
        public static TextMesh Tag(Transform parent, string text, Vector3 pos, float yaw, float height, Color c, FontStyle style = FontStyle.Bold, TextAnchor anchor = TextAnchor.MiddleCenter, float roll = 0f)
        {
            var go = new GameObject("tag " + (text.Length > 12 ? text.Substring(0, 12) : text));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var tm = go.AddComponent<TextMesh>();
            tm.font = Font; tm.text = text; tm.fontStyle = style; tm.anchor = anchor; tm.alignment = TextAlignment.Center;
            tm.fontSize = 64; tm.characterSize = 1f; tm.color = c; tm.richText = true; tm.lineSpacing = 0.85f;
            var mr = go.GetComponent<MeshRenderer>();
            // size by measurement: the world height of one line becomes `height` (TextMesh units depend on the font)
            int lines = 1; foreach (char ch in text) if (ch == (char)10) lines++;
            float lineH = Mathf.Max(0.0001f, mr.bounds.size.y / lines);
            go.transform.localScale = Vector3.one * (height * 1.15f / lineH);
            go.transform.localRotation = Quaternion.Euler(0, yaw, roll);
            if (textMat == null) { var sh = Shader.Find("GUI/Text Shader"); if (sh != null) textMat = new Material(sh); }
            if (textMat != null) { var mat = new Material(textMat); mat.mainTexture = Font.material.mainTexture; mr.sharedMaterial = mat; }
            else mr.sharedMaterial = Font.material;
            mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
            if (Brand.IsStyled(text))
            {
                Brand.Style(tm, Mat(Brand.Pink), Mat(Hardlight.InkKit.Ink.Ink0));   // a pink slash with a thin dark outline across the pink ring (kr0 2026-12-02, the website's 0)
                // kr0 2026-11-20 (match ASSET-082 r2 P2): the GUI text shader drops the colour tag on a TextMesh, so the 0 came out cream; a pink
                // 0 drawn over it, on its own glyph box, makes the wordmark read right on the bay's signs
                if (Brand.ZeroBox(tm, mr.localBounds, out var box))
                {
                    var z = new GameObject("pink 0"); z.transform.SetParent(go.transform, false);
                    z.transform.localPosition = new Vector3(box.center.x, box.center.y, -box.width * 0.02f);
                    var zt = z.AddComponent<TextMesh>(); zt.font = Font; zt.text = "0"; zt.fontStyle = style; zt.anchor = TextAnchor.MiddleCenter; zt.alignment = TextAlignment.Center;
                    zt.fontSize = 64; zt.characterSize = 1f; zt.color = Brand.Pink; zt.richText = false;
                    var zr = z.GetComponent<MeshRenderer>(); zr.sharedMaterial = mr.sharedMaterial; zr.shadowCastingMode = ShadowCastingMode.Off; zr.receiveShadows = false;
                    // kr0 2026-12-01: a THICK ring like the website's: eight more pink 0s offset round the first (the hole shrinks, the stroke grows)
                    for (int k = 0; k < Brand.RingDirs.Length; k++)
                    {
                        var ringZ = Object.Instantiate(z, go.transform, false); ringZ.name = "pink 0 ring";
                        ringZ.transform.localPosition = z.transform.localPosition + (Vector3)(Brand.RingDirs[k] * box.height * Brand.RingK) + new Vector3(0, 0, box.width * 0.005f);
                    }
                }
            }
            return tm;
        }

        // Chinglish crew tags (art/style/hardlight-ink.md "Signs and lettering"): the Chinese line needs an OS font with Chinese in it
        // (the same list the street signs use, Dressing.SignAtlas.ZhFonts). None (a bare build machine, the web) gives null, and the tag
        // keeps its English line only.
        static Font zh; static bool zhTried, zhFound;
        public static Font ZhFont
        {
            get
            {
                // round 3: a font made in an earlier Play session is destroyed when it ends (the statics live on without a domain
                // reload), so a found font that is gone is made again; only "no Chinese font on this machine" is remembered
                if (zh != null) return zh;
                if (zhTried && !zhFound) return null;
                zhTried = true;
                try
                {
                    var have = new HashSet<string>(Font.GetOSInstalledFontNames());
                    foreach (var n in Dressing.SignAtlas.ZhFonts)
                    {
                        if (!have.Contains(n)) continue;
                        var f = Font.CreateDynamicFontFromOSFont(n, 64);
                        if (f != null && f.HasCharacter((char)0x81EA) && f.HasCharacter((char)0x7531)) { zh = f; zhFound = true; break; }   // 自, 由
                    }
                }
                catch (System.Exception) { zh = null; }
                return zh;
            }
        }

        /// A Chinese tag line (no rich text) in the OS font, or null with no Chinese font. Faces -Z of the parent like Tag.
        public static TextMesh ZhTag(Transform parent, string text, Vector3 pos, float yaw, float height, Color c, float roll = 0f)
        {
            var f = ZhFont; if (f == null) return null;
            var go = new GameObject("tag zh");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var tm = go.AddComponent<TextMesh>();
            tm.font = f; tm.text = text; tm.fontStyle = FontStyle.Bold; tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center;
            tm.fontSize = 64; tm.characterSize = 1f; tm.color = c; tm.richText = false;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = f.material;                       // the font's own material follows its texture when the atlas grows
            mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
            float lineH = Mathf.Max(0.0001f, mr.bounds.size.y);
            go.transform.localScale = Vector3.one * (height * 1.15f / lineH);
            go.transform.localRotation = Quaternion.Euler(0, yaw, roll);
            return tm;
        }

        public static Light PointLight(Transform parent, Vector3 pos, Color c, float range, float intensity)
        {
            var go = new GameObject("lamp"); go.transform.SetParent(parent, false); go.transform.localPosition = pos;
            var l = go.AddComponent<Light>(); l.type = LightType.Point; l.color = c; l.range = range; l.intensity = intensity; l.shadows = LightShadows.None;
            return l;
        }
    }
}
