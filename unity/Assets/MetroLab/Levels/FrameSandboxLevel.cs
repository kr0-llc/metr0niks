using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Metr0niks.MetroLab.Levels
{
    // The FrameMech test range (FrameMechPrototype): floor, blocks, a ramp, eight crates and the sun, as plain Unity cubes with
    // the project's own FmFloor and FmBlock materials. No mech, no guns and no FrameMech assembly, so it loads without the
    // gitignored FRAME pack. The prefab is baked from the scene by Metr0niks > MetroLab > Bake Frame Sandbox (Levels/Editor).
    public sealed class FrameSandboxLevel : IMetroLevel
    {
        public static readonly Color Floor = new Color(.5411765f, .5294118f, .4705882f), Block = new Color(.4352941f, .4235294f, .3764706f);   // the scene's Khaki Range look
        public static readonly Color Sky = new Color(.68235296f, .7372549f, .78039217f);

        readonly MetroLevelHost host;
        GameObject instance; MetroCamera fly; Camera cam;
        Bounds bounds, focus;   // the whole floor, and the blocks and crates standing on it (what the shots frame)
        readonly List<LevelMark> marks = new List<LevelMark>();
        readonly List<Material> copies = new List<Material>();   // this level's material copies, destroyed with it

        public FrameSandboxLevel(MetroLevelHost host) { this.host = host; }

        public string Name => MetroLevelHost.Names[MetroLevelHost.Sandbox];
        public bool HasSeed => false;
        public int Seed => 0;
        public string Keys => "1 overview, 2 south eye level, 3 west, 4 east, 5 top down";
        public bool OwnsPanelKey => false;
        public bool OwnsOverlays => false;
        public bool Ready => instance != null;
        public Camera Cam => cam;
        public Bounds Bounds => bounds;
        public IReadOnlyList<LevelMark> Marks => marks;
        public string Info => Ready ? $"{bounds.size.x:0} x {bounds.size.z:0} m range" : "";
        public GameObject Instance => instance;

        public void Build(Transform root)
        {
            host.UseSceneRig(true, false);   // the prefab brings its own sun
            cam = host.SceneCamera;
            if (host.SandboxPrefab == null) throw new System.InvalidOperationException("MetroLevelHost.SandboxPrefab is not set (Levels/FrameSandbox.prefab)");
            instance = Object.Instantiate(host.SandboxPrefab, root);
            instance.name = "FrameMech sandbox";
            // Copies of the two materials, so Play leaves the project's assets as shipped (FmLooks does the same).
            var floor = new Dictionary<Material, Material>(); copies.Clear();
            var b = new Bounds(); bool any = false; var f = new Bounds(); bool anyF = false;
            foreach (var r in instance.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i]; if (m == null) continue;
                    bool isFloor = m.name.StartsWith("FmFloor"), isBlock = m.name.StartsWith("FmBlock");
                    if (!isFloor && !isBlock) continue;
                    if (!floor.TryGetValue(m, out var copy)) { copy = new Material(m); copy.SetColor("_BaseColor", isFloor ? Floor : Block); floor[m] = copy; copies.Add(copy); }
                    mats[i] = copy;
                }
                r.sharedMaterials = mats;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
                if (r.bounds.size.x < 500f) { if (!anyF) { f = r.bounds; anyF = true; } else f.Encapsulate(r.bounds); }   // not the 800 m floor
            }
            bounds = b; focus = anyF ? f : b;
            marks.Clear();
            foreach (Transform t in instance.transform)
                if (t.name.StartsWith("Crate")) marks.Add(new LevelMark(t.name, t.position + Vector3.up * (t.localScale.y * .5f + 1f)));

            // The look: the range's Khaki set. URP Lit, no ink, flat ambient, a little exponential fog.
            var sun = instance.GetComponentInChildren<Light>();
            if (sun != null) { sun.color = new Color(1f, .949f, .863f); sun.intensity = 1.6f; sun.transform.rotation = Quaternion.Euler(48, -35, 0); sun.shadows = LightShadows.Soft; }
            RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(.545f, .561f, .588f);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogColor = Sky; RenderSettings.fogDensity = .0012f;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Sky;
            cam.nearClipPlane = .3f; cam.farClipPlane = 900; cam.fieldOfView = 60;
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            fly = cam.GetComponent<MetroCamera>();
            Shot(0);
        }

        public void Teardown()
        {
            foreach (var m in copies) if (m != null) Object.Destroy(m);
            copies.Clear(); instance = null; fly = null; cam = null; marks.Clear();
        }
        public void Frame() { }

        public void SetSeed(int seed) { }

        public void Shot(int i)
        {
            if (fly == null) return;
            var c = focus.center; c.y = 0; var s = focus.size; float r = Mathf.Max(s.x, s.z);
            switch (i)
            {
                case 1: fly.LookFrom(new Vector3(c.x, 3f, c.z - r * .55f), new Vector3(c.x, 3f, c.z)); break;                   // eye level from the south edge
                case 2: fly.LookFrom(new Vector3(c.x - r * .6f, 14f, c.z - r * .3f), new Vector3(c.x, 2f, c.z)); break;         // from the west, a little up
                case 3: fly.LookFrom(new Vector3(c.x + r * .6f, 14f, c.z + r * .3f), new Vector3(c.x, 2f, c.z)); break;         // from the east
                case 4: fly.LookFrom(new Vector3(c.x, r * 1.1f, c.z - r * .06f), new Vector3(c.x, 0f, c.z)); break;             // straight down
                default: fly.LookFrom(new Vector3(c.x, r * .38f, c.z - r * .75f), new Vector3(c.x, 0f, c.z + r * .05f)); break; // overview
            }
        }

        public bool Ground(Ray ray, out Vector3 at)
        {
            if (Physics.Raycast(ray, out var hit, 3000f)) { at = hit.point; return true; }
            if (ray.direction.y < -.001f)
            {
                float t = -ray.origin.y / ray.direction.y; at = ray.origin + ray.direction * t; at.y = 0;
                if (bounds.Contains(new Vector3(at.x, bounds.center.y, at.z))) return true;
            }
            at = default; return false;
        }

        public void Panel() { GUILayout.Label("1 overview, 2 south eye level, 3 west, 4 east, 5 top down. No seed."); }
    }
}
