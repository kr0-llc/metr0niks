using Hardlight.Sim;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Hardlight.Runtime
{
    // The Juggernaut V5's block as an energy dome (kr0 2026-12-07 "the shield is like an energy field now", the modeler's sumo block; kr0
    // 2026-12-09: "for the dome, a government slogan or ad surface", "a forcefield colour and not just straight up red"). View only: it reads
    // the sim's Enemy (State, T, Guard, Ricochet) and never writes a rule; GDD "Shield block" (0.5 s tell, 3 s hold, the front 120 degrees,
    // every second block a ricochet block).
    //
    // A spherical band in front of the boss: centred over its pelvis, the block's 120 degrees wide (HlRoster.BlockHalfAngle either side of its
    // heading), from below the floor to over its head. It grows up from the floor over the tell (Show, a pure function of the sim's tell timer,
    // JuggernautV5Shield.DeployTarget), holds through the guard, and folds back down in FoldTime when the block drops or breaks. The colour is
    // State violet (off the crew's cyan, Krew pink and the boss's own red); a ricochet block runs hotter and turns sodium amber, the warning.
    // A State slogan from SignWords (the propaganda table, kr0 swaps lines there) scrolls round it in white-hot block letters: the State's
    // shield is also its billboard. Drawn by its own Feel.ZoneFieldPass after the ink pass (Hardlight/JugDome does its own depth test).
    public sealed class JuggernautV5Dome : System.IDisposable
    {
        // Tuning (statics, live by eval). Metres for the 16.25 m boss.
        public static float Radius = 13f, CentreUp = 6.5f, CentreFwd = 2f;
        public static float ElLo = -40f, ElHi = 72f;                // degrees: the band's bottom (under the floor; the seam shows where it cuts it) and top
        public static float FoldTime = 0.2f;
        public static float FlashDecay = 4f;                         // per second
        public static readonly string[] SloganIds = { "smile-safe", "unity-mandatory" };
        public static readonly Color Violet = new Color(0.55f, 0.36f, 1.7f, 1f);     // HDR: about #8c5cff at 1, bloom catches the rest
        public static readonly Color RicochetAmber = new Color(1.9f, 0.95f, 0.25f, 1f); // StatePalette.SodiumAmber, hot

        public Transform Root { get; private set; }   // the dome's frame (feet of the boss, its facing); scale 1, metres
        public Material Material { get; private set; }
        public Mesh Mesh { get; private set; }
        public Texture2D Words { get; private set; }
        public string Slogan { get; private set; }
        public float Show { get; private set; }        // 0 folded, 1 up (what is drawn)
        public float Heat { get; private set; }        // 0 plain, 1 the ricochet block
        public bool Drawn => Show > 0.01f && Material != null;
        public float HalfAngle => HlRoster.BlockHalfAngle;

        readonly Feel.ZoneFieldPass pass;
        readonly Transform holder;
        bool hooked; float flash;

        public static JuggernautV5Dome Build(JuggernautV5View v)
        {
            if (v == null || v.Root == null) return null;
            var mat = HlShaderRefs.NewMaterial("Hardlight/JugDome", "v5 dome");
            if (mat == null) return null;
            return new JuggernautV5Dome(v.Root, mat);
        }

        JuggernautV5Dome(Transform holder, Material mat)
        {
            this.holder = holder;
            Root = new GameObject("v5 dome").transform; Root.SetParent(holder.parent, false);
            Mesh = BandMesh(HalfAngle, ElLo, ElHi, 48, 24);
            Slogan = SloganText();
            Words = WordStrip(Slogan, 128);
            Material = mat; Material.name = "v5 dome";
            Material.SetColor("_Colour", Violet); Material.SetColor("_Hot", RicochetAmber);
            Material.SetTexture("_Words", Words);
            Material.SetFloat("_WordsAspect", Words.width / (float)Words.height);
            float arc = Radius * Mathf.Deg2Rad * 2f * HalfAngle;
            Material.SetFloat("_ArcM", arc);
            Material.SetFloat("_BandM", 2.6f);
            Material.SetFloat("_VM", Radius * (ElHi - ElLo) * Mathf.Deg2Rad);
            // the band of words at about the boss's chest: v = (elevation - ElLo) / (ElHi - ElLo); the shader measures height in v * ArcM * 0.55
            float vChest = (8f - CentreUp) / Radius; float el = Mathf.Asin(Mathf.Clamp(vChest, -1f, 1f)) * Mathf.Rad2Deg;
            Material.SetFloat("_BandLo", Mathf.Clamp01((el - ElLo) / (ElHi - ElLo)));
            pass = new Feel.ZoneFieldPass { Mesh = Mesh, Material = Material };
            if (Application.isPlaying) { RenderPipelineManager.beginCameraRendering += Enqueue; hooked = true; }
        }

        /// The State slogan the dome carries: the SignWords lines named by SloganIds, joined with a dot, upper case.
        public static string SloganText()
        {
            var sb = new System.Text.StringBuilder();
            foreach (var id in SloganIds)
                foreach (var w in Dressing.SignWords.All)
                    if (w.Id == id && w.Faction == Dressing.SignFaction.State) { sb.Append(w.En.ToUpperInvariant()).Append("  ·  "); break; }
            return sb.Length > 0 ? sb.ToString() : "UNITY IS MANDATORY  ·  ";
        }

        /// Per frame from BossView: follow the boss's feet and facing, grow or fold with the sim's block, run the ricochet heat and a hit flash.
        public void Animate(Enemy e, float dt, float ricochetPulse)
        {
            float target = JuggernautV5Shield.DeployTarget(e);
            Show = target >= Show ? target : Mathf.MoveTowards(Show, target, dt / Mathf.Max(1e-3f, FoldTime));
            bool ricochet = e != null && e.State == EState.Block && e.Ricochet;
            Heat = Mathf.MoveTowards(Heat, ricochet ? 1f : 0f, dt * 6f);
            flash = Mathf.Max(flash - dt * FlashDecay, ricochetPulse);
            if (holder != null)
            {
                var fwd = holder.forward; fwd.y = 0f; if (fwd.sqrMagnitude < 1e-6f) fwd = Vector3.forward;
                Root.SetPositionAndRotation(holder.position, Quaternion.LookRotation(fwd.normalized, Vector3.up));
            }
            Material.SetFloat("_Show", Show); Material.SetFloat("_Heat", Heat); Material.SetFloat("_Flash", flash);
            Material.SetFloat("_Drift", Feel.FeelSettings.Reduced ? 0f : 1f);
            pass.Matrix = Root.localToWorldMatrix * Matrix4x4.TRS(new Vector3(0f, CentreUp, CentreFwd), Quaternion.identity, Vector3.one * Radius);
        }

        /// The world point at the dome's surface along the boss's heading turned by yaw degrees, at the given height (for tests and the capture).
        public Vector3 SurfaceAt(float yawDeg, float up)
        {
            float el = Mathf.Asin(Mathf.Clamp((up - CentreUp) / Radius, -1f, 1f));
            var local = new Vector3(Mathf.Sin(yawDeg * Mathf.Deg2Rad) * Mathf.Cos(el), Mathf.Sin(el), Mathf.Cos(yawDeg * Mathf.Deg2Rad) * Mathf.Cos(el)) * Radius + new Vector3(0f, CentreUp, CentreFwd);
            return Root.TransformPoint(local);
        }

        void Enqueue(ScriptableRenderContext ctx, Camera cam)
        {
            if (!Drawn || cam == null || cam.cameraType != CameraType.Game) return;
            cam.GetUniversalAdditionalCameraData().scriptableRenderer?.EnqueuePass(pass);
        }

        public void Dispose()
        {
            if (hooked) RenderPipelineManager.beginCameraRendering -= Enqueue; hooked = false;
            Free(Root != null ? Root.gameObject : null); Free(Mesh); Free(Words); Free(Material);
        }

        static void Free(Object o) { if (o == null) return; if (Application.isPlaying) Object.Destroy(o); else Object.DestroyImmediate(o); }

        // ---- the band: a unit sphere from -half to +half degrees about +Z (azimuth) and elLo to elHi (elevation); u runs from the boss's +X
        // (the viewer's left when it faces the camera) to -X so the words read left to right from in front; v runs up.
        public static Mesh BandMesh(float half, float elLo, float elHi, int nu, int nv)
        {
            var verts = new Vector3[(nu + 1) * (nv + 1)]; var norms = new Vector3[verts.Length]; var uvs = new Vector2[verts.Length];
            for (int j = 0; j <= nv; j++)
                for (int i = 0; i <= nu; i++)
                {
                    float u = i / (float)nu, w = j / (float)nv;
                    float az = Mathf.Lerp(half, -half, u) * Mathf.Deg2Rad, el = Mathf.Lerp(elLo, elHi, w) * Mathf.Deg2Rad;
                    var p = new Vector3(Mathf.Sin(az) * Mathf.Cos(el), Mathf.Sin(el), Mathf.Cos(az) * Mathf.Cos(el));
                    int k = j * (nu + 1) + i; verts[k] = p; norms[k] = p; uvs[k] = new Vector2(u, w);
                }
            var tris = new int[nu * nv * 6]; int t = 0;
            for (int j = 0; j < nv; j++)
                for (int i = 0; i < nu; i++)
                {
                    int a = j * (nu + 1) + i, b = a + 1, c = a + nu + 1, d = c + 1;
                    tris[t++] = a; tris[t++] = c; tris[t++] = b; tris[t++] = b; tris[t++] = c; tris[t++] = d;
                }
            var m = new Mesh { name = "v5 dome band" };
            m.vertices = verts; m.normals = norms; m.uv = uvs; m.triangles = tris;
            m.bounds = new Bounds(Vector3.zero, Vector3.one * 2.2f);
            return m;
        }

        // ---- the slogan strip: block capitals drawn with a small stroke font into an R8 strip h pixels high (repeats in u)
        // Each glyph is polylines on a 4 x 6 grid (y up); unknown characters draw nothing and take a cell.
        static readonly System.Collections.Generic.Dictionary<char, string> Font = new System.Collections.Generic.Dictionary<char, string>
        {
            ['A'] = "0,0 0,4 2,6 4,4 4,0|0,3 4,3", ['B'] = "0,0 0,6 3,6 4,5 4,4 3,3 0,3|3,3 4,2 4,1 3,0 0,0", ['C'] = "4,6 1,6 0,5 0,1 1,0 4,0",
            ['D'] = "0,0 0,6 3,6 4,5 4,1 3,0 0,0", ['E'] = "4,6 0,6 0,0 4,0|0,3 3,3", ['F'] = "4,6 0,6 0,0|0,3 3,3",
            ['G'] = "4,5 3,6 1,6 0,5 0,1 1,0 3,0 4,1 4,3 2,3", ['H'] = "0,0 0,6|4,0 4,6|0,3 4,3", ['I'] = "1,6 3,6|2,6 2,0|1,0 3,0",
            ['J'] = "4,6 4,1 3,0 1,0 0,1", ['K'] = "0,0 0,6|4,6 0,2|1,3 4,0", ['L'] = "0,6 0,0 4,0", ['M'] = "0,0 0,6 2,3 4,6 4,0",
            ['N'] = "0,0 0,6 4,0 4,6", ['O'] = "1,0 0,1 0,5 1,6 3,6 4,5 4,1 3,0 1,0", ['P'] = "0,0 0,6 3,6 4,5 4,4 3,3 0,3",
            ['Q'] = "1,0 0,1 0,5 1,6 3,6 4,5 4,1 3,0 1,0|2,2 4,0", ['R'] = "0,0 0,6 3,6 4,5 4,4 3,3 0,3|2,3 4,0",
            ['S'] = "4,5 3,6 1,6 0,5 0,4 1,3 3,3 4,2 4,1 3,0 1,0 0,1", ['T'] = "0,6 4,6|2,6 2,0", ['U'] = "0,6 0,1 1,0 3,0 4,1 4,6",
            ['V'] = "0,6 2,0 4,6", ['W'] = "0,6 1,0 2,3 3,0 4,6", ['X'] = "0,6 4,0|4,6 0,0", ['Y'] = "0,6 2,3 4,6|2,3 2,0", ['Z'] = "0,6 4,6 0,0 4,0",
            ['0'] = "1,0 0,1 0,5 1,6 3,6 4,5 4,1 3,0 1,0|0,1 4,5", ['1'] = "1,5 2,6 2,0|1,0 3,0", ['2'] = "0,5 1,6 3,6 4,5 4,4 0,0 4,0",
            ['3'] = "0,5 1,6 3,6 4,5 4,4 3,3 1,3|3,3 4,2 4,1 3,0 1,0 0,1", ['4'] = "3,0 3,6 0,2 4,2", ['5'] = "4,6 0,6 0,3 3,3 4,2 4,1 3,0 0,0",
            ['6'] = "4,6 1,6 0,5 0,1 1,0 3,0 4,1 4,2 3,3 0,3", ['7'] = "0,6 4,6 1,0", ['8'] = "1,3 0,4 0,5 1,6 3,6 4,5 4,4 3,3 1,3 0,2 0,1 1,0 3,0 4,1 4,2 3,3",
            ['9'] = "4,3 1,3 0,4 0,5 1,6 3,6 4,5 4,1 3,0 0,0",
            [','] = "2,1 2,0 1,-1", ['.'] = "2,0 2,0.4", ['\''] = "2,6 2,4.5", ['-'] = "1,3 3,3", ['!'] = "2,6 2,2|2,0 2,0.4", ['·'] = "1.7,3 2.3,3",
        };

        public static Texture2D WordStrip(string text, int h)
        {
            var px = WordPixels(text, h, out int w);
            var tex = new Texture2D(w, h, TextureFormat.R8, true) { name = "v5 dome words", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            tex.wrapModeV = TextureWrapMode.Clamp;
            tex.SetPixelData(px, 0); tex.Apply(true, true);
            return tex;
        }

        /// The strip's pixels (R8, w x h, row 0 at the bottom): pure, so tests read it without a readable texture.
        public static byte[] WordPixels(string text, int h, out int w)
        {
            float unit = h * 0.62f / 6f, pad = h * 0.19f, cellW = 6f * unit, stroke = unit * 0.55f;
            w = Mathf.NextPowerOfTwo(Mathf.CeilToInt(text.Length * cellW));
            w = Mathf.Clamp(w, 64, 8192);
            float squeeze = Mathf.Min(1f, w / (text.Length * cellW));
            var px = new byte[w * h];
            for (int c = 0; c < text.Length; c++)
            {
                if (!Font.TryGetValue(char.ToUpperInvariant(text[c]), out var strokes)) continue;
                float ox = (c * cellW + unit) * squeeze;
                foreach (var line in strokes.Split('|'))
                {
                    var pts = line.Split(' ');
                    Vector2 prev = default;
                    for (int k = 0; k < pts.Length; k++)
                    {
                        var xy = pts[k].Split(',');
                        var p = new Vector2(ox + float.Parse(xy[0], System.Globalization.CultureInfo.InvariantCulture) * unit * squeeze,
                                            pad + float.Parse(xy[1], System.Globalization.CultureInfo.InvariantCulture) * unit);
                        if (k > 0 || pts.Length == 1) Stroke(px, w, h, k > 0 ? prev : p, p, stroke);
                        prev = p;
                    }
                }
            }
            return px;
        }

        static void Stroke(byte[] px, int w, int h, Vector2 a, Vector2 b, float r)
        {
            int x0 = Mathf.FloorToInt(Mathf.Min(a.x, b.x) - r - 1), x1 = Mathf.CeilToInt(Mathf.Max(a.x, b.x) + r + 1);
            int y0 = Mathf.FloorToInt(Mathf.Min(a.y, b.y) - r - 1), y1 = Mathf.CeilToInt(Mathf.Max(a.y, b.y) + r + 1);
            var ab = b - a; float l2 = Mathf.Max(1e-4f, ab.sqrMagnitude);
            for (int y = Mathf.Max(0, y0); y <= Mathf.Min(h - 1, y1); y++)
                for (int x = Mathf.Max(0, x0); x <= Mathf.Min(w - 1, x1); x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / l2);
                    float d = Vector2.Distance(p, a + ab * t);
                    byte v = (byte)(255 * Mathf.Clamp01(r - d + 0.5f));
                    int i = y * w + x;
                    if (v > px[i]) px[i] = v;
                }
        }
    }
}
