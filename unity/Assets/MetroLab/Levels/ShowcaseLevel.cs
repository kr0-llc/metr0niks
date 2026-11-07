using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Metr0niks.MetroLab.Levels
{
    // Showcase Street (metrolab-tdd.md section 7, city-planning.md section 8): Stage 1, a hand-laid street of every building type,
    // landmark and point of interest at true scale. A MetroLabRunner given MetroShowcase.Build as its plan source, with its own
    // F2 panel and status box off. No seed: the level reads its own keys in Frame(): [ ] previous and next stop, J the jump list,
    // L the labels, V the walk (a mech's eye, 5.8 m, 8 m/s on the macro nav). Shots: 1 eye shot of the stop (48 m out, 16 m up),
    // 2 hero shot (pulled back until the top fits), 3 overview, 4 and 5 the street's ends.
    public sealed class ShowcaseLevel : IMetroLevel
    {
        readonly MetroLevelHost host;
        MetroLabRunner runner; ShowcaseGui gui; MetroCamera fly;
        int stop, layer; bool started, walking;
        readonly List<LevelMark> marks = new List<LevelMark>();
        public bool ShowList, ShowLabels;

        public ShowcaseLevel(MetroLevelHost host) { this.host = host; }

        public string Name => MetroLevelHost.Names[MetroLevelHost.Showcase];
        public bool HasSeed => false;
        public int Seed => 0;
        public bool OwnsPanelKey => false;
        public bool OwnsOverlays => false;
        public bool Ready => runner != null && runner.Plan != null;
        public Camera Cam => host.SceneCamera;
        public Bounds Bounds => Ready ? new Bounds(new Vector3(runner.Plan.SizeX / 2f, 325, runner.Plan.SizeZ / 2f), new Vector3(runner.Plan.SizeX, 650, runner.Plan.SizeZ)) : default;
        public IReadOnlyList<LevelMark> Marks => marks;
        public string Keys => "1 eye shot, 2 hero shot, 3 overview, 4 street start, 5 street end   |   [ ] stop, J list, L labels, V walk";
        public MetroLabRunner Runner => runner;
        public MetroPlan Plan => Ready ? runner.Plan : null;
        public IReadOnlyList<ShowcaseInfo.Stop> Stops => Ready ? runner.Plan.Gallery.Stops : null;
        public int Stop => stop;
        public bool Walking => walking;
        public string Info => Ready ? (walking ? "on foot   " : "") + Stops[stop].Label : "";

        public void Build(Transform root)
        {
            host.UseSceneRig(true, true);
            var go = new GameObject("showcase street");
            go.transform.SetParent(root, false);
            go.SetActive(false);                       // Start must see the fields below
            runner = go.AddComponent<MetroLabRunner>();
            runner.PlanSource = MetroShowcase.Build; runner.NoPanel = true;
            runner.InkVolume = host.InkVolume; runner.Cam = host.SceneCamera; runner.Sun = host.SceneMoon;
            gui = go.AddComponent<ShowcaseGui>(); gui.Level = this;
            started = false; walking = false; stop = 0; ShowList = false; marks.Clear();
            go.SetActive(true);                        // Start plans the street on the next frame; Ready says when
        }

        public void Teardown()
        {
            if (fly != null) fly.WalkStep = null;
            runner = null; gui = null; fly = null; walking = false; marks.Clear();
        }

        public void SetSeed(int seed) { }
        public void Panel() { GUILayout.Label("Stops: [ ] step, J list. Labels: L. Walk: V (WASD, mouse look on the right button)."); }

        // The street under the screen centre: the ground plane, kept inside the plot (as the city does).
        public bool Ground(Ray ray, out Vector3 at)
        {
            at = default;
            if (!Ready) return false;
            var p = runner.Plan;
            if (ray.direction.y < -.02f) { float t = -ray.origin.y / ray.direction.y; at = ray.origin + ray.direction * Mathf.Min(t, 900); at.y = 0; }
            else { at = ray.origin + new Vector3(ray.direction.x, 0, ray.direction.z).normalized * 40; at.y = 0; }
            at.x = Mathf.Clamp(at.x, 4, p.SizeX - 4); at.z = Mathf.Clamp(at.z, 4, p.SizeZ - 4);
            return true;
        }

        public void Frame()
        {
            if (!Ready) return;
            if (!started) { started = true; Begin(); }
            var kb = Keyboard.current;
            if (kb == null || GUIUtility.keyboardControl != 0 || host.PickerOpen) return;   // the picker owns the keys while it is open
            if (kb.leftBracketKey.wasPressedThisFrame) GoStop(stop - 1);
            if (kb.rightBracketKey.wasPressedThisFrame) GoStop(stop + 1);
            if (kb.jKey.wasPressedThisFrame) ShowList = !ShowList;
            if (kb.lKey.wasPressedThisFrame) ShowLabels = !ShowLabels;
            if (kb.vKey.wasPressedThisFrame) SetWalking(!walking);
        }

        void Begin()
        {
            fly = host.SceneCamera.GetComponent<MetroCamera>();
            foreach (var s in Stops) marks.Add(new LevelMark($"{s.Row}  {s.Name}", new Vector3(s.FaceX, Mathf.Clamp(s.Height * .5f, 8, 60), s.FaceZ)));
            GoStop(0);
        }

        // Selects a stop (wrapping) and shows its eye shot.
        public void GoStop(int i)
        {
            if (!Ready) return;
            int n = Stops.Count; bool onFoot = walking;
            stop = ((i % n) + n) % n;
            Shot(0);
            if (onFoot) SetWalking(true);   // on foot stays on foot: the next stop's standing spot
        }

        public void SetWalking(bool on)
        {
            if (!Ready || fly == null) return;
            walking = on;
            if (!on) { fly.WalkStep = null; return; }
            var p = runner.Plan;
            // on foot from the stop's standing spot (a lane), looking where the eye shot looked
            var s = Stops[stop];
            layer = Mathf.Max(0, ShowcaseWalk.Layer(p, s.StandX, s.StandZ, 0));
            fly.LookFrom(new Vector3(s.StandX, layer + ShowcaseWalk.Eye, s.StandZ), new Vector3(s.FaceX, layer + ShowcaseWalk.Eye, s.FaceZ));
            fly.WalkSpeed = ShowcaseWalk.Speed;
            fly.WalkStep = WalkStep;
        }

        Vector3 WalkStep(Vector3 pos, Vector3 wish)
        {
            var r = ShowcaseWalk.Step(runner.Plan, pos.x, pos.z, layer, wish.x, wish.z);
            layer = r.y;
            return new Vector3(r.x, r.y + ShowcaseWalk.Eye, r.z);
        }

        public void Shot(int i)
        {
            if (!Ready || fly == null) return;
            if (walking) { walking = false; fly.WalkStep = null; }   // a shot is a flying view
            var p = runner.Plan; var s = Stops[stop];
            switch (i)
            {
                case 0: fly.LookFrom(EyeAt(p, s), EyeLook(s)); break;
                case 1: fly.LookFrom(HeroAt(p, s), HeroLook(p, s)); break;
                case 2: fly.LookFrom(new Vector3(1150, 760, p.SizeZ * .5f - 960), new Vector3(1150, 20, p.SizeZ * .5f + 40)); break;   // the whole of Stage 1 from the south
                case 3: fly.LookFrom(new Vector3(ShowcaseManifest.Stage1X0 + 14, 12, ShowcaseManifest.Axis - 8), new Vector3(ShowcaseManifest.Stage1X0 + 260, 14, ShowcaseManifest.Axis)); break;
                default: fly.LookFrom(new Vector3(ShowcaseManifest.Stage1X1 - 14, 12, ShowcaseManifest.Axis + 8), new Vector3(ShowcaseManifest.Stage1X1 - 260, 14, ShowcaseManifest.Axis)); break;
            }
        }

        // 48 m out from the row's front, 16 m up, looking at the row (a street row: down the street from its start).
        // A point inside a solid (a tall block across the street) is lifted in 8 m steps until it is clear.
        public static Vector3 EyeAt(MetroPlan p, ShowcaseInfo.Stop s) => Clear(p, s.Out == 0 ? new Vector3(s.StandX, 16, s.StandZ) : new Vector3(s.FaceX, 16, s.FaceZ - s.Out * 48));
        public static Vector3 EyeLook(ShowcaseInfo.Stop s) => s.Out == 0 ? new Vector3(s.FaceX, 24, s.FaceZ) : new Vector3(s.FaceX, Mathf.Clamp(s.Height * .35f, 6, 60), s.FaceZ + s.Out * s.Depth * .5f);

        // Pulled back along the same line until the top fits a 50 degree lens, with a margin; lifted clear of whatever stands across the street.
        public static Vector3 HeroAt(MetroPlan p, ShowcaseInfo.Stop s)
        {
            if (s.Out == 0) return Clear(p, new Vector3(s.StandX - 20, 60, s.StandZ - 90));
            return Clear(p, new Vector3(s.FaceX, Mathf.Max(16f, s.Height * .45f), s.FaceZ - s.Out * HeroDist(p, s)));
        }

        // How far the hero shot pulls back: until the top fits, but never out of the plot (the camera is lifted instead, see HeroLook).
        public static float HeroDist(MetroPlan p, ShowcaseInfo.Stop s)
        {
            float want = Mathf.Max(80f, 1.25f * s.Height, .7f * s.Width);
            float room = s.Out > 0 ? s.FaceZ - 8 : p.SizeZ - 8 - s.FaceZ;   // metres between the face and the plot's far edge on the camera's side
            return Mathf.Max(48f, Mathf.Min(want, room));
        }

        // Looks at the middle of the row, or, when the camera could not pull all the way back, tilts up so the top stays in a 50 degree lens.
        public static Vector3 HeroLook(MetroPlan p, ShowcaseInfo.Stop s)
        {
            if (s.Out == 0) return new Vector3(s.FaceX, 20, s.FaceZ);
            float d = HeroDist(p, s) + s.Depth * .5f, y = s.Height * .45f;
            float fit = s.Height - d * Mathf.Tan(22f * Mathf.Deg2Rad);   // the aim that puts the top 22 degrees above the axis
            return new Vector3(s.FaceX, Mathf.Max(y, fit), s.FaceZ + s.Out * s.Depth * .5f);
        }

        static Vector3 Clear(MetroPlan p, Vector3 at)
        {
            for (int n = 0; n < 80 && ShowcaseInfo.Solid(p, at.x, at.y, at.z); n++) at.y += 8;
            return at;
        }
    }

    // The jump list (J) and the labels (L) of Showcase Street, drawn in IMGUI over the level.
    public sealed class ShowcaseGui : MonoBehaviour
    {
        [System.NonSerialized] public ShowcaseLevel Level;
        Vector2 scroll; static GUIStyle label, small;
        string[] rows; int rowsFor = -1;   // the list's strings, rebuilt only when the stop changes (not per OnGUI event)

        void OnGUI()
        {
            var lv = Level;
            if (lv == null || !lv.Ready || lv.Cam == null) return;
            float k = Mathf.Max(1, Screen.height / 900f);
            GUI.matrix = Matrix4x4.Scale(Vector3.one * k);
            if (label == null)
            {
                label = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleLeft, fontSize = 12, wordWrap = false };
                small = new GUIStyle(GUI.skin.label) { fontSize = 11 };
            }
            var stops = lv.Stops;
            if (lv.ShowLabels)
            {
                var cam = lv.Cam; var cp = cam.transform.position;
                for (int i = 0; i < stops.Count; i++)
                {
                    var s = stops[i];
                    var at = new Vector3(s.FaceX, Mathf.Clamp(s.Height * .5f, 8, 70), s.FaceZ);
                    if ((at - cp).sqrMagnitude > 700 * 700) continue;
                    var sp = cam.WorldToScreenPoint(at);
                    if (sp.z <= 0) continue;
                    GUI.Box(new Rect(sp.x / k - 6, (Screen.height - sp.y) / k - 11, s.Label.Length * 6.4f + 12, 22), s.Label, label);
                }
            }
            if (lv.ShowList)
            {
                float H = Screen.height / k;
                GUILayout.BeginArea(new Rect(10, 10, 340, H - 80), GUI.skin.box);
                GUILayout.Label("Stops  (J close)");
                scroll = GUILayout.BeginScrollView(scroll);
                if (rows == null || rowsFor != lv.Stop || rows.Length != stops.Count)
                {
                    rows = new string[stops.Count]; rowsFor = lv.Stop;
                    for (int i = 0; i < rows.Length; i++) rows[i] = (i == lv.Stop ? "> " : "  ") + stops[i].Label;
                }
                for (int i = 0; i < rows.Length; i++)
                    if (GUILayout.Button(rows[i], GUILayout.Height(24))) lv.GoStop(i);
                GUILayout.EndScrollView();
                GUILayout.EndArea();
            }
        }
    }
}
