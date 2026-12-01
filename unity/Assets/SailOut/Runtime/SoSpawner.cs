using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace SailOut
{
    // The enemy placer (D-1). Console: `spawn <name> [count]` puts them on a ring where the camera looks, `spawn list`, `spawn clear`.
    // F4 opens a picker: click a name to arm it, left click in the world to place it (the mouse is free while the panel is open, like the Look Lab).
    // The riot drone is SailOut's real SoDrone (SoDrones.SpawnAt: hovers, strafes, fires); everything else is a target, a SoTarget (disabled, as on
    // the vault cameras) takes Bell-E's hit and SoSpawnTarget plays the reaction: flash, topple, stand again.
    public class SoSpawner : MonoBehaviour
    {
        public static SoSpawner Instance;
        public SoSpawnCatalog Catalog;
        public bool Open;

        readonly List<GameObject> placed = new List<GameObject>();
        SoSpawnCatalog.Entry armed;
        int count = 1;
        Vector2 scroll;
        Rect panel;          // screen pixels, bottom-left origin
        GUIStyle body, head;
        string note = "";

        // ---- boot: any SailOut scene with a console gets a spawner (a scene builder may also add one to its rig: SoSpawnCatalogBuilder.Wire)

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            SoCmd.Completers["enemies"] = () => { var c = Load(); return c == null ? new[] { "list", "clear" } : new[] { "list", "clear" }.Concat(c.Entries.Select(e => e.Id)); };
            if (Object.FindFirstObjectByType<SoConsole>() != null) Ensure();
        }

        public static SoSpawner Ensure()
        {
            if (Instance) return Instance;
            var found = Object.FindFirstObjectByType<SoSpawner>();
            if (found) return found;
            var go = new GameObject("SoSpawner");
            return go.AddComponent<SoSpawner>();
        }

        static SoSpawnCatalog Load() => Instance ? Instance.Catalog : null;   // wired by the scene builder; never in Resources (Hardlight builds would pull the packs in)

        void Awake()
        {
            if (Instance && Instance != this) { Destroy(this); return; }
            Instance = this;
            
            SceneManager.sceneLoaded += OnScene;
        }

        void OnDestroy() { SceneManager.sceneLoaded -= OnScene; if (Instance == this) Instance = null; }
        void OnScene(Scene s, LoadSceneMode m) { if (m == LoadSceneMode.Single) { Clear(); SetOpen(false); } }

        // ---- placing

        static Camera Cam => Camera.main ? Camera.main : Object.FindFirstObjectByType<Camera>();
        static readonly int Mask = ~(1 << 2);

        // Where the camera looks (or the mouse points): the ground hit, else 40 m ahead and down to the ground.
        static bool Aim(Ray ray, out Vector3 at)
        {
            if (Physics.Raycast(ray, out var h, 600f, Mask, QueryTriggerInteraction.Ignore)) { at = h.point; return true; }
            var p = ray.origin + ray.direction * 40f;
            if (Physics.Raycast(p + Vector3.up * 200f, Vector3.down, out h, 600f, Mask, QueryTriggerInteraction.Ignore)) { at = h.point; return true; }
            at = p; return false;
        }

        static float Ground(Vector3 p, float fallback)
            => Physics.Raycast(p + Vector3.up * 120f, Vector3.down, out var h, 400f, Mask, QueryTriggerInteraction.Ignore) ? h.point.y : fallback;

        // n positions on a ring (one at the centre), spaced by `spacing`.
        static List<Vector3> Ring(Vector3 centre, int n, float spacing)
        {
            var list = new List<Vector3>();
            if (n <= 1) { list.Add(centre); return list; }
            float r = Mathf.Max(spacing, spacing * n / (2f * Mathf.PI));
            float a0 = Random.value * 360f;
            for (int i = 0; i < n; i++)
            {
                var p = centre + Quaternion.Euler(0f, a0 + 360f * i / n, 0f) * Vector3.forward * r;
                p.y = Ground(p, centre.y);
                list.Add(p);
            }
            return list;
        }

        public string Place(SoSpawnCatalog.Entry e, Vector3 centre, int n)
        {
            n = Mathf.Clamp(n, 1, 12);
            float spacing = e.Drone ? 5f : Mathf.Max(3f, WidthOf(e) + 2f);
            int made = 0;
            foreach (var p in Ring(centre, n, spacing))
            {
                var go = e.Drone ? MakeDrone(p) : MakeTarget(e, p);
                if (!go) break;
                placed.Add(go); made++;
            }
            if (made == 0 && e.Drone) return "no drone model in this scene (the Uplink level carries the Orb template)";
            return "placed " + made + " " + e.Name + (e.Drone ? " (AI)" : " (target)");
        }

        static GameObject MakeDrone(Vector3 ground)
        {
            var d = SoDrones.Instance;
            if (!d || !d.Template) return null;
            var drone = d.SpawnAt(ground + Vector3.up * 8f, true);
            return drone ? drone.gameObject : null;
        }

        readonly Dictionary<SoSpawnCatalog.Entry, float> widths = new Dictionary<SoSpawnCatalog.Entry, float>();
        float WidthOf(SoSpawnCatalog.Entry e)
        {
            if (widths.TryGetValue(e, out var w)) return w;
            w = 3f;
            if (e.Prefab)
            {
                var rs = e.Prefab.GetComponentsInChildren<Renderer>(true);
                if (rs.Length > 0) { var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); w = Mathf.Max(b.size.x, b.size.z); }
            }
            return widths[e] = w;
        }

        GameObject MakeTarget(SoSpawnCatalog.Entry e, Vector3 at)
        {
            if (!e.Prefab) return null;
            var root = new GameObject("Target " + e.Name);
            root.transform.position = at;
            var mech = Object.FindFirstObjectByType<SoMech>();
            if (mech) { var to = mech.transform.position - at; to.y = 0f; if (to.sqrMagnitude > 0.1f) root.transform.rotation = Quaternion.LookRotation(to); }
            var model = Instantiate(e.Prefab, root.transform);
            model.name = "model";
            model.transform.localPosition = Vector3.zero; model.transform.localRotation = Quaternion.Euler(0f, e.Yaw, 0f);
            Strip(model);
            var anim = model.GetComponentInChildren<Animator>(true);
            if (anim) { anim.applyRootMotion = false; anim.cullingMode = AnimatorCullingMode.AlwaysAnimate; }
            // stand on the ground: the model's lowest point at `at`
            var rs = model.GetComponentsInChildren<Renderer>(true);
            if (rs.Length > 0)
            {
                var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                model.transform.position += new Vector3(root.transform.position.x - b.center.x, root.transform.position.y - b.min.y, root.transform.position.z - b.center.z);
                b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                var box = root.AddComponent<BoxCollider>();
                box.center = root.transform.InverseTransformPoint(b.center); box.size = b.size;   // root is only turned about Y, so a world box is a local box
            }
            var t = root.AddComponent<SoTarget>(); t.Health = t.Max = e.Hp; t.enabled = false;
            var st = root.AddComponent<SoSpawnTarget>(); st.Setup(e, anim, rs, this, at);
            return root;
        }

        // Keep what shows and moves; drop scripts, physics, audio, particles.
        static void Strip(GameObject go)
        {
            var all = go.GetComponentsInChildren<Component>(true);
            bool Keep(Component c) => !c || c is Transform || c is MeshFilter || c is MeshRenderer || c is SkinnedMeshRenderer || c is Animator || c is LODGroup;
            foreach (var c in all) if (!Keep(c) && c is Joint) Safe(c);
            foreach (var c in all) if (!Keep(c) && c is Collider) Safe(c);
            foreach (var c in all) if (!Keep(c) && !(c is Rigidbody)) Safe(c);
            foreach (var c in all) if (!Keep(c) && c is Rigidbody) Safe(c);
        }
        static void Safe(Component c) { if (!c) return; try { DestroyImmediate(c); } catch { if (c is Behaviour b) b.enabled = false; } }

        public void Respawn(SoSpawnCatalog.Entry e, Vector3 at, GameObject old)
        {
            placed.Remove(old); Destroy(old);
            var go = MakeTarget(e, at);
            if (go) placed.Add(go);
        }

        public int Clear()
        {
            int n = 0;
            foreach (var g in placed)
            {
                if (!g) continue;
                n++;
                var d = g.GetComponent<SoDrone>();
                if (d) d.Die(); else Destroy(g);
            }
            placed.Clear();
            return n;
        }

        // ---- console

        [SoCommand("spawn", "place enemies where the camera looks: spawn <name> [count] | list | clear (F4 opens the picker)", Args = "@enemies;1|3|5|8")]
        static string Spawn(string[] a)
        {
            var sp = Ensure();
            var cat = sp.Catalog ? sp.Catalog : Load();
            if (cat == null || cat.Entries.Count == 0) return "no enemy catalogue yet: Metr0niks > SailOut > Build Enemy Catalogue";
            if (a.Length == 0 || a[0] == "list")
            {
                var sb = new System.Text.StringBuilder("<color=#5cf2ff>enemies</color> (spawn <name> [count]):");
                foreach (var g in cat.Entries.GroupBy(e => e.Group))
                {
                    sb.Append("\n  <color=#9aa3b8>" + g.Key + "</color>");
                    foreach (var e in g) sb.Append("\n    <color=#ff4f9a>").Append(e.Id.PadRight(16)).Append("</color> ").Append(e.Drone ? "AI" : "target").Append(string.IsNullOrEmpty(e.Note) ? "" : "  " + e.Note);
                }
                return sb.ToString();
            }
            if (a[0] == "clear") return "cleared " + sp.Clear();
            int n = 1; var words = a.ToList();
            if (words.Count > 1 && int.TryParse(words[words.Count - 1], out var k)) { n = k; words.RemoveAt(words.Count - 1); }
            var entry = cat.Find(string.Join(" ", words));
            if (entry == null) return "no enemy '" + string.Join(" ", words) + "' (spawn list)";
            var cam = Cam;
            if (!cam) return "no camera";
            Aim(new Ray(cam.transform.position, cam.transform.forward), out var at);
            return sp.Place(entry, at, n);
        }

        // ---- the picker

        void SetOpen(bool on)
        {
            if (Open == on) return;
            Open = on; armed = on ? armed : null;
            var ll = FindFirstObjectByType<SoLookLab>();
            SoInput.Lab = on || (ll && ll.Open);
            SoInput.Apply();
        }

        [Unity.Pipeline.MethodReload.MethodReload] void Update()
        {
            var k = Keyboard.current; var m = Mouse.current;
            if (k != null && !SoInput.Blocked && k.f4Key.wasPressedThisFrame) SetOpen(!Open);
            if (!Open) return;
            if (!SoInput.Lab) { SoInput.Lab = true; SoInput.Apply(); }   // the Look Lab's K clears the flag; the panel keeps the mouse
            if (k != null && SoInput.EscPressed() && !SoInput.Blocked) { SoInput.UseEsc(); SetOpen(false); return; }
            if (armed != null && m != null && m.leftButton.wasPressedThisFrame && !SoInput.Blocked && !panel.Contains(m.position.ReadValue()))
            {
                var cam = Cam;
                if (cam) { Aim(cam.ScreenPointToRay(m.position.ReadValue()), out var at); note = Place(armed, at, count); }
            }
        }

        void OnGUI()
        {
            if (!Open) return;
            if (body == null)
            {
                body = new GUIStyle(GUI.skin.label) { richText = true, fontSize = 13 };
                head = new GUIStyle(body) { fontSize = 15, fontStyle = FontStyle.Bold };
            }
            var cat = Catalog;
            float s = Mathf.Max(1f, Screen.height / 1080f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            var r = new Rect(20, 200, 330, Screen.height / s - 240);
            panel = new Rect(r.x * s, Screen.height - (r.y + r.height) * s, r.width * s, r.height * s);
            GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, new Color(0.04f, 0.03f, 0.08f, 0.88f), 0, 0);
            GUILayout.BeginArea(new Rect(r.x + 14, r.y + 10, r.width - 28, r.height - 20));
            GUILayout.Label("<color=#5cf2ff>ENEMIES</color>  <color=#9aa3b8>F4 closes · mouse is free</color>", head);
            GUILayout.Label("<color=#9aa3b8>Click a name to arm it, then left click the world. The riot drone has its AI; the rest are targets.</color>", body);
            GUILayout.BeginHorizontal();
            GUILayout.Label("<color=#ff4f9a>How many</color>", body, GUILayout.Width(90));
            foreach (int c in new[] { 1, 3, 5, 8 }) if (GUILayout.Toggle(count == c, c.ToString(), "Button", GUILayout.Width(40))) count = c;
            GUILayout.EndHorizontal();
            if (cat == null || cat.Entries.Count == 0) GUILayout.Label("<color=#ffd84f>No catalogue: Metr0niks > SailOut > Build Enemy Catalogue</color>", body);
            else
            {
                scroll = GUILayout.BeginScrollView(scroll);
                foreach (var g in cat.Entries.GroupBy(e => e.Group))
                {
                    GUILayout.Label("<color=#ff4f9a>" + g.Key + "</color>", body);
                    foreach (var e in g)
                    {
                        bool on = armed == e;
                        if (GUILayout.Toggle(on, (e.Drone ? "  AI  " : "  ") + e.Name, "Button")) { if (!on) { armed = e; note = ""; } }
                        else if (on) armed = null;
                    }
                }
                GUILayout.EndScrollView();
            }
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Clear all")) note = "cleared " + Clear();
            if (GUILayout.Button("Disarm")) armed = null;
            GUILayout.EndHorizontal();
            GUILayout.Label(armed != null ? "<color=#5cf2ff>armed: " + armed.Name + " x" + count + "</color>" : "<color=#9aa3b8>nothing armed</color>", body);
            if (note.Length > 0) GUILayout.Label("<color=#9aa3b8>" + note + "</color>", body);
            GUILayout.EndArea();
            if (armed != null && !panel.Contains(Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero))
            {
                var mp = Event.current.mousePosition;
                GUI.Label(new Rect(mp.x + 14, mp.y + 4, 260, 24), "<color=#5cf2ff>+ " + armed.Name + "</color>", body);
            }
        }
    }

    // A placed target: a SoTarget (disabled) takes Bell-E's hits; this reads its health to flash on a hit, topple when it is down, and stand a
    // fresh copy up again after 4 s. It turns slowly to face Bell-E while it stands. The model's Animator keeps playing its default (idle) state.
    public class SoSpawnTarget : MonoBehaviour
    {
        public static readonly List<SoSpawnTarget> All = new List<SoSpawnTarget>();
        SoSpawnCatalog.Entry entry;
        SoSpawner owner;
        Animator anim; Renderer[] rends; MaterialPropertyBlock mpb;
        SoTarget hit; SoMech mech;
        Vector3 home; float last, flash, downT = -1f; bool tinted;
        Quaternion topple0; Vector3 axis;

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        public void Setup(SoSpawnCatalog.Entry e, Animator a, Renderer[] r, SoSpawner o, Vector3 at)
        {
            entry = e; anim = a; rends = r; owner = o; home = at; hit = GetComponent<SoTarget>(); last = hit.Health;
            mpb = new MaterialPropertyBlock(); mech = FindFirstObjectByType<SoMech>();
        }

        [Unity.Pipeline.MethodReload.MethodReload] void Update()
        {
            float dt = Time.deltaTime;
            if (!hit) return;
            if (hit.Health < last) { flash = 0.14f; last = hit.Health; }
            if (downT < 0f)
            {
                if (hit.Down)
                {
                    downT = 0f; topple0 = transform.rotation;
                    var away = mech ? transform.position - mech.transform.position : -transform.forward; away.y = 0f;
                    axis = Vector3.Cross(Vector3.up, away.sqrMagnitude > 0.01f ? away.normalized : transform.forward);
                    if (anim) anim.speed = 0f;
                    var col = GetComponent<Collider>(); if (col) col.enabled = false;
                }
                else if (mech)
                {
                    var to = mech.transform.position - transform.position; to.y = 0f;
                    if (to.sqrMagnitude > 1f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), 1f - Mathf.Exp(-1.5f * dt));
                }
            }
            else
            {
                downT += dt;
                float f = Mathf.Clamp01(downT / 0.55f); f = 1f - (1f - f) * (1f - f);
                transform.rotation = Quaternion.AngleAxis(85f * f, axis) * topple0;
                if (downT > 4f) { owner.Respawn(entry, home, gameObject); return; }
            }
            // hit flash: an over-bright base colour for 0.14 s, by property block (no material copies)
            if (rends != null && (flash > 0f || tinted))
            {
                flash -= dt;
                float f = Mathf.Clamp01(flash / 0.14f); f *= f;
                bool on = f > 0.01f || downT >= 0f;
                if (on)
                {
                    mpb.SetColor("_BaseColor", downT >= 0f ? new Color(0.35f, 0.35f, 0.4f) : Color.Lerp(Color.white, new Color(3.2f, 2.6f, 3f), f));
                    foreach (var r in rends) if (r) r.SetPropertyBlock(mpb);
                }
                else foreach (var r in rends) if (r) r.SetPropertyBlock(null);
                tinted = on;
            }
        }
    }
}
