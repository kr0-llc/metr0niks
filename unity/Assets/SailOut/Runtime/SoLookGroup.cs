using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SailOut
{
    public enum SoLookShader { FollowWorld, OwnToon, Lit }

    // A group of actors with their own shader (kr0 2026-12-01: control the shader on mobs and the player model).
    // FollowWorld leaves them on the world's look; OwnToon makes them Flat Kit toon with these sliders even in the lit look;
    // Lit puts them on the pack's own URP Lit. Rim 0 and Outline 0 switch those off.
    [System.Serializable]
    public class SoLookGroup
    {
        public SoLookShader Mode = SoLookShader.FollowWorld;
        [Range(0, 1)] public float Shade = 0.5f;
        [Range(0, 1)] public float ShadeTint = 0.45f;
        [Range(0, 1)] public float Rim = 0.25f;
        [ColorUsage(false, true)] public Color RimColor = new Color(0.18f, 0.77f, 0.9f);
        [Range(0, 4)] public float Outline = 0f;
        public Color OutlineColor = new Color(0.02f, 0.01f, 0.05f, 1f);
        [Range(0, 4)] public float Glow = 2.5f;
        public SoLookGroup Clone() => (SoLookGroup)MemberwiseClone();
    }

    // Applies the Mobs and Player groups. Their materials are per-group clones (the world's shared materials never change);
    // a clone has SoLook's tag cleared, so the L swap leaves it alone and this class owns its shader. Every 0.5 s it picks up
    // new drones and droids; a slider move or a look switch re-tunes at once; a level change re-applies the time of day.
    public class SoLookActors : MonoBehaviour
    {
        public static bool Dirty;
        public SoToonProfile Profile;

        class Info { public Material Orig; public string Lit; public bool Glow; public Color GlowBase; }
        class Grp
        {
            public readonly Dictionary<Material, Material> Clone = new Dictionary<Material, Material>();   // original -> clone
            public readonly Dictionary<Material, Info> Of = new Dictionary<Material, Info>();              // clone -> info
            public readonly HashSet<Renderer> Touched = new HashSet<Renderer>();
        }
        readonly Grp mobs = new Grp(), player = new Grp();
        readonly List<Renderer> buf = new List<Renderer>(), list = new List<Renderer>();
        readonly Dictionary<Renderer, SoMechLook.Entry> entries = new Dictionary<Renderer, SoMechLook.Entry>();
        float next; string scene;

        void Update()
        {
            if (!Profile) return;
            string h = SceneManager.GetActiveScene().path;
            if (h != scene) { if (scene != null) { SoLookWorld.Forget(); Profile.Retime(); } scene = h; }
            if (!Dirty && Time.unscaledTime < next) return;
            Dirty = false; next = Time.unscaledTime + 0.5f;
            Mobs(); Actor();
        }

        void OnDestroy() { foreach (var g in new[] { mobs, player }) foreach (var c in g.Of.Keys) if (c) Destroy(c); }

        void Mobs()
        {
            list.Clear();
            foreach (var d in SoDrone.All) if (d) { d.GetComponentsInChildren(true, buf); list.AddRange(buf); }
            foreach (var d in FindObjectsByType<SoMaintDroid>(FindObjectsSortMode.None)) { d.GetComponentsInChildren(true, buf); list.AddRange(buf); }
            foreach (var t in SoSpawnTarget.All) if (t) { t.GetComponentsInChildren(true, buf); list.AddRange(buf); }   // D-1: placed enemies are mobs too
            entries.Clear();
            Do(mobs, Profile.Mobs, list, false);
        }

        void Actor()
        {
            list.Clear(); entries.Clear();
            var b = FindAnyObjectByType<SoBellE>();
            if (b) { b.GetComponentsInChildren(true, buf); list.AddRange(buf); }
            var ml = FindAnyObjectByType<SoMechLook>();
            if (ml && ml.Entries != null) foreach (var e in ml.Entries) if (e != null && e.R) entries[e.R] = e;
            Do(player, Profile.Player, list, true);
            if (Profile.Player.Mode == SoLookShader.FollowWorld && ml && restoreMech) { ml.Apply(SoLook.IsToon); restoreMech = false; }
        }
        bool restoreMech;

        static bool Eligible(Material m)
        {
            if (!m || !m.shader) return false;
            if (!string.IsNullOrEmpty(m.GetTag(SoLook.Tag, false))) return true;
            string n = m.shader.name;
            return n == "FlatKit/Stylized Surface" || n == "Universal Render Pipeline/Lit";
        }

        void Do(Grp g, SoLookGroup cfg, List<Renderer> rs, bool isPlayer)
        {
            foreach (var r in rs)
            {
                if (!r || r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer || r is SpriteRenderer) continue;
                entries.TryGetValue(r, out var e);
                if (cfg.Mode == SoLookShader.FollowWorld)
                {
                    if (!g.Touched.Remove(r)) continue;
                    var cur = r.sharedMaterials;
                    for (int i = 0; i < cur.Length; i++) if (cur[i] && g.Of.TryGetValue(cur[i], out var inf)) cur[i] = inf.Orig;
                    r.sharedMaterials = cur;
                    if (isPlayer) restoreMech = true;
                    continue;
                }
                Material[] src = r.sharedMaterials;
                if (e != null)
                {
                    var set = cfg.Mode == SoLookShader.Lit ? e.Pack : e.Toon;
                    if (set != null && set.Length > 0 && set[0]) src = set;
                }
                var outp = new Material[src.Length];
                bool any = false;
                for (int i = 0; i < src.Length; i++)
                {
                    var m = src[i]; outp[i] = m;
                    if (!m) continue;
                    if (!g.Of.ContainsKey(m))
                    {
                        if (!Eligible(m)) continue;
                        if (!g.Clone.TryGetValue(m, out var c)) c = Make(g, m);
                        m = c;
                    }
                    Tune(m, g.Of[m], cfg);
                    outp[i] = m; any = true;
                }
                if (any) { r.sharedMaterials = outp; g.Touched.Add(r); }
            }
        }

        Material Make(Grp g, Material m)
        {
            var c = new Material(m) { name = m.name + " (look)" };
            string lit = m.GetTag(SoLook.Tag, false);
            if (string.IsNullOrEmpty(lit)) lit = m.shader.name.StartsWith("FlatKit") ? "Universal Render Pipeline/Lit" : m.shader.name;
            c.SetOverrideTag(SoLook.Tag, "");
            var info = new Info { Orig = m, Lit = lit };
            if (m.IsKeywordEnabled("_EMISSION"))
            {
                info.Glow = true;
                int gi = Profile.GlowMats != null ? Profile.GlowMats.IndexOf(m) : -1;
                info.GlowBase = gi >= 0 ? Profile.GlowBase[gi] : m.GetColor("_EmissionColor");
            }
            g.Clone[m] = c; g.Of[c] = info;
            return c;
        }

        void Tune(Material c, Info info, SoLookGroup cfg)
        {
            if (cfg.Mode == SoLookShader.Lit)
            {
                var ls = Shader.Find(info.Lit);
                if (ls && c.shader != ls) c.shader = ls;
                if (info.Glow) c.SetColor("_EmissionColor", info.GlowBase);
                return;
            }
            var ts = Shader.Find("FlatKit/Stylized Surface");
            if (ts && c.shader != ts) c.shader = ts;
            Profile.Tone(c, cfg);
            if (info.Glow) { c.EnableKeyword("_EMISSION"); c.SetColor("_EmissionColor", info.GlowBase * cfg.Glow); }
        }
    }
}
