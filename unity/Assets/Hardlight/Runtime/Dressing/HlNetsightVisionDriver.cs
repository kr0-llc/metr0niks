using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Hardlight.Runtime.Dressing
{
    enum NsCat { World = 0, Mech = 1, Mob = 2, Vault = 3, Pod = 4, CameraBody = 5, Hazard = 6 }

    /// Runs the vision look (HlNetsightVision is the API): the fade (a glitch wipe over the screen that hides the material swap), the material swap and its
    /// repair scan, the camera clear colour and the screen pass. View only.
    public sealed class HlNetsightVisionDriver : MonoBehaviour
    {
        const float ScanSeconds = 0.5f;
        const int MarkCamera = 5, MarkHazard = 6, MarkHide = 7;   // the _Cat values of Hardlight/NetsightMark
        sealed class Entry { public Material[] Orig; }
        struct Copy { public Material M; public int Cat; public bool Mark; }

        readonly Dictionary<Renderer, Entry> entries = new Dictionary<Renderer, Entry>();
        readonly Dictionary<(Material, int), Copy> copies = new Dictionary<(Material, int), Copy>();
        readonly HashSet<Material> mine = new HashSet<Material>();
        readonly HashSet<Renderer> skipped = new HashSet<Renderer>();
        bool fogWas;
        readonly Dictionary<Camera, (CameraClearFlags, Color)> clears = new Dictionary<Camera, (CameraClearFlags, Color)>();
        readonly List<Material> tmp = new List<Material>(); readonly List<Renderer> dead = new List<Renderer>();
        Material post, fallback; Shader wire, mark; NetsightVisionPass pass;
        bool target, applied, hooked; float fade = 0.25f, cover, next; int paintedVersion = -1;

        public bool Applied => applied;

        public void Want(bool on, float fadeSeconds)
        {
            target = on; fade = Mathf.Max(0f, fadeSeconds);
            if (fade <= 0f) cover = 0f;
            Hook(true); next = 0f;
        }

        void OnEnable() { LookProfile.Changed -= OnLook; LookProfile.Changed += OnLook; }
        void OnDisable() { LookProfile.Changed -= OnLook; Hook(false); }
        void OnDestroy() { Restore(); if (post != null) Destroy(post); if (fallback != null) Destroy(fallback); if (HlNetsightVision.driver == this) HlNetsightVision.driver = null; }
        void OnLook() { skipped.Clear(); next = 0f; }

        void Hook(bool on)
        {
            if (on == hooked) return;
            hooked = on;
            if (on)
            {
                wire = HlShaderRefs.Find("Hardlight/NetsightWire"); mark = HlShaderRefs.Find("Hardlight/NetsightMark");
                var ps = HlShaderRefs.Find("Hidden/Hardlight/NetsightPost");
                if (post == null && ps != null) post = new Material(ps) { name = "netsight vision post" };
                if (pass == null) pass = new NetsightVisionPass { material = post };
                pass.on = true; RenderPipelineManager.beginCameraRendering += Enqueue;
            }
            else { RenderPipelineManager.beginCameraRendering -= Enqueue; if (pass != null) pass.on = false; }
        }

        void Enqueue(ScriptableRenderContext ctx, Camera cam)
        {
            if (pass == null || !pass.on || post == null || cam.cameraType != CameraType.Game) return;
            cam.GetUniversalAdditionalCameraData().scriptableRenderer?.EnqueuePass(pass);
        }

        void Update()
        {
            float now = Time.unscaledTime, dt = Time.unscaledDeltaTime;
            if (pass != null) { pass.time = now; pass.cover = cover; pass.nw0 = Vector4.zero; pass.sky = 1f; pass.sweep = 0f; }
            if (target != applied)
            {
                if (fade <= 0f || cover >= 1f) { Swap(target); cover = fade <= 0f ? 0f : 1f; }
                else cover = Mathf.Min(1f, cover + dt * 2f / fade);
                if (fade <= 0f) return;
            }
            else if (cover > 0f) cover = Mathf.Max(0f, cover - dt * 2f / Mathf.Max(0.01f, fade));
            if (applied && RenderSettings.fog) RenderSettings.fog = false;   // the street fog and lamp glow are warm: off, like the real Netsight view
            if (applied && now >= next) { next = now + ScanSeconds; Scan(); }
            if (!target && !applied && cover <= 0f) { Hook(false); Destroy(gameObject); }
        }

        void Swap(bool on)
        {
            applied = on;
            if (on) { fogWas = RenderSettings.fog; Scan(); SetClears(true); } else { Restore(); SetClears(false); if (fogWas) RenderSettings.fog = true; }
        }

        void SetClears(bool on)
        {
            if (on)
                foreach (var c in Camera.allCameras)
                {
                    if (!clears.ContainsKey(c)) clears[c] = (c.clearFlags, c.backgroundColor);
                    c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(0.01f, 0.025f, 0.07f);
                }
            else
            {
                foreach (var kv in clears) if (kv.Key != null) { kv.Key.clearFlags = kv.Value.Item1; kv.Key.backgroundColor = kv.Value.Item2; }
                clears.Clear();
            }
        }

        // ---- scan: swap what is new, repair what another look swapped back ----
        void Scan()
        {
            if (wire == null) return;
            if (paintedVersion != HlNetsightVision.PaletteVersion) Repaint();
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsInactive.Include))
            {
                if (r == null || skipped.Contains(r)) continue;
                if (r is ParticleSystemRenderer || r is LineRenderer || r is TrailRenderer || r.gameObject.layer == 5) { skipped.Add(r); continue; }
                r.GetSharedMaterials(tmp);
                entries.TryGetValue(r, out var e);
                bool changed = false, any = false;
                for (int i = 0; i < tmp.Count; i++)
                {
                    var src = tmp[i];
                    if (src == null || src.shader == null || mine.Contains(src)) { any |= src != null && mine.Contains(src); continue; }
                    if (!Classify(r, src, out int cat, out bool isMark)) continue;
                    var m = CopyFor(src, cat, isMark);
                    if (e == null) e = new Entry { Orig = new Material[tmp.Count] };
                    if (e.Orig.Length != tmp.Count) System.Array.Resize(ref e.Orig, tmp.Count);
                    e.Orig[i] = src; tmp[i] = m; changed = true; any = true;
                }
                if (changed) { r.SetSharedMaterials(tmp); entries[r] = e; }
                else if (!any) skipped.Add(r);
            }
            dead.Clear(); foreach (var kv in entries) if (kv.Key == null) dead.Add(kv.Key);
            foreach (var d in dead) entries.Remove(d);
        }

        /// Which category a (renderer, material) belongs to, found from the view that made it: the actor render layers (mech 0x100 / layer 8; a mob, 0x200, keeps its look),
        /// the PodBeacon shader (pods), and the names of the view roots up the hierarchy: "vault camera N" and "liberation camera N" (VaultFx; the renderer called "cone"
        /// is the scan beam; the rest of a camera keeps its look), "vault N" doors and crate or cache views (vaults), "slag pool", "chimney", "hazard" (HazardFx, CrewHazardView, ConvoyHazardTells).
        /// Everything opaque else is the world. Transparent materials are left alone except a camera cone and a hazard glow, which get an overlay.
        static bool Classify(Renderer r, Material src, out int cat, out bool isMark)
        {
            cat = 0; isMark = false;
            bool opaque = src.renderQueue < 2450;
            string sh = src.shader.name;
            // kr0 report 9dabf98f: the Netsight marks (NetsightView's dashes, Trace rings and beacons) are opaque NetMark drawn over walls; the scan turned
            // the ones made after vision opened (a Trace's camera marks) into wire, hidden behind buildings until vision was toggled. Never touch them.
            if (sh == "Hardlight/NetMark") return false;
            if (sh == "Hardlight/NeonHalo") { cat = MarkHide; isMark = true; return true; }   // every warm ground-light halo (night pools, neon spill, crew pool) off, whoever owns it
            if (sh == "Hardlight/PodBeacon") { cat = (int)NsCat.Pod; if (!opaque) isMark = true; return true; }
            uint mask = r.renderingLayerMask;
            // kr0 report 3450d579: State mobs and cameras keep their own red State look in vision (the dashed wire was hard to see); the Trace rings and
            // beacons and the camera's scan path still draw over them
            if ((mask & 0x200u) != 0) return false;
            if (r.gameObject.layer == 8 || (mask & 0x100u) != 0) { cat = (int)NsCat.Mech; return opaque; }
            string own = r.name;
            for (var t = r.transform; t != null; t = t.parent)
            {
                string n = t == r.transform ? own : t.name;
                if (n.StartsWith("vault camera") || n.StartsWith("liberation camera"))
                {
                    if (own == "cone") { cat = MarkCamera; isMark = true; return true; }
                    return false;   // the camera's housing, lens and mast: its State look (kr0 report 3450d579)
                }
                if (n.StartsWith("vault ") || n.Contains("crate") || n.Contains("cache")) { cat = (int)NsCat.Vault; return opaque; }
                if (n.Contains("slag") || n.Contains("chimney") || n.Contains("hazard"))
                {
                    if (opaque) { cat = (int)NsCat.Hazard; return true; }
                    cat = MarkHazard; isMark = true; return true;
                }
            }
            if (!opaque) { cat = MarkHide; isMark = true; return true; }   // a see-through world layer (ground light, glow): drawn as nothing while the look is on
            return true;   // world
        }

        Material CopyFor(Material src, int cat, bool isMark)
        {
            var key = (isMark ? null : src, cat);
            if (copies.TryGetValue(key, out var c) && c.M != null) return c.M;
            var m = new Material(isMark ? mark : wire) { name = (isMark ? "netsight mark " : src.name + " (vision) ") + cat };
            if (!isMark && src.IsKeywordEnabled("_EMISSION") && src.HasProperty("_EmissionColor"))
            { var e = src.GetColor("_EmissionColor"); m.SetFloat("_Glow", Mathf.Clamp01(Mathf.Max(e.r, e.g, e.b))); }
            var copy = new Copy { M = m, Cat = cat, Mark = isMark };
            Paint(copy); copies[key] = copy; mine.Add(m);
            return m;
        }

        static void Paint(Copy c)
        {
            var p = HlNetsightVision.Palette; Color line, fill = p.WorldFill;
            switch ((NsCat)c.Cat)
            {
                case NsCat.Mech: line = p.Mech; break;
                case NsCat.Mob: line = p.Mob; break;
                case NsCat.Vault: line = p.Vault; break;
                case NsCat.Pod: line = p.Pod; break;
                case NsCat.CameraBody: line = p.Camera; break;
                case NsCat.Hazard: line = p.Hazard; break;
                default: line = p.WorldLine; break;
            }
            if (c.Mark) line = c.Cat == MarkCamera ? p.CameraPath : c.Cat == MarkHazard ? p.Hazard : p.Pod;
            c.M.SetColor("_Line", line); c.M.SetColor("_Fill", fill); c.M.SetFloat("_Cat", c.Cat);
        }

        void Repaint() { paintedVersion = HlNetsightVision.PaletteVersion; foreach (var c in copies.Values) if (c.M != null) Paint(c); }

        void Restore()
        {
            foreach (var kv in entries)
            {
                var r = kv.Key; if (r == null) continue;
                r.GetSharedMaterials(tmp);
                var orig = kv.Value.Orig; bool changed = false;
                for (int i = 0; i < tmp.Count && i < orig.Length; i++)
                {
                    if (tmp[i] == null || !mine.Contains(tmp[i])) continue;
                    var o = orig[i];
                    if (o == null) o = Fallback();   // the material that was there is gone (another look destroyed its copy): never leave a destroyed one behind
                    tmp[i] = o; changed = true;
                }
                if (changed) r.SetSharedMaterials(tmp);
            }
            entries.Clear(); skipped.Clear(); mine.Clear();
            foreach (var c in copies.Values) if (c.M != null) Destroy(c.M);
            copies.Clear(); paintedVersion = -1;
        }

        Material Fallback()
        {
            if (fallback == null) { var s = HlShaderRefs.Find("Hardlight/InkLit"); fallback = new Material(s != null ? s : Shader.Find("Universal Render Pipeline/Lit")) { name = "vision fallback" }; }
            return fallback;
        }
    }
}
