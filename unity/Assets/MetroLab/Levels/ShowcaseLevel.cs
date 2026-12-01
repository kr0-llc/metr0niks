using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Metr0niks.MetroLab.Levels
{
    // Showcase Street (metrolab-tdd.md section 7, city-planning.md section 8): Stage 1, a hand-laid street of every building type,
    // landmark and point of interest at true scale. A MetroLabRunner given MetroShowcase.Build as its plan source, with its own
    // F3 panel and status box off. No seed: the level reads its own keys in Frame(): [ ] previous and next stop, J the jump list,
    // L the labels, V the walk (a mech's eye, 5.8 m, 8 m/s on the macro nav). Shots: 1 eye shot of the stop (48 m out, 16 m up),
    // 2 hero shot (pulled back until the top fits), 3 overview, 4 and 5 the street's ends.
    public sealed class ShowcaseLevel : IMetroLevel
    {
        readonly MetroLevelHost host;
        MetroLabRunner runner; ShowcaseGui gui; MetroCamera fly;
        int stop, layer; bool started, walking;
        readonly List<LevelMark> marks = new List<LevelMark>();
        public bool ShowList, ShowLabels;
        public const float VeryTall = 400f, VeryTallDist = .45f;
        public const float LabelRange = 200f, LabelFull = 100f, LabelFloor = .25f;   // labels: full strength inside 100 m, fading to a quarter at 200 m, none beyond (the current stop always)

        // How strongly a stop's label is drawn from a camera: 1 for the current stop; else 0 beyond 200 m or behind a solid, fading from 100 m.
        public static float LabelFade(MetroPlan p, Vector3 cam, ShowcaseInfo.Stop s, bool current)
        {
            if (current) return 1f;
            var at = LabelAt(s);
            float d = Vector3.Distance(cam, at);
            if (d > LabelRange) return 0f;
            if (ShowcaseInfo.Occluded(p, cam.x, cam.y, cam.z, at.x, at.y, at.z)) return 0f;
            return d <= LabelFull ? 1f : Mathf.Lerp(1f, LabelFloor, (d - LabelFull) / (LabelRange - LabelFull));
        }

        public static Vector3 LabelAt(ShowcaseInfo.Stop s) => new Vector3(s.FaceX, Mathf.Clamp(s.Height * .5f, 8, 70), s.FaceZ);

        // The jump list's width: wide enough for the longest row, the status word included (GF-4).
        public static float ListWidth(IReadOnlyList<ShowcaseInfo.Stop> stops)
        {
            int n = 0; foreach (var s in stops) n = Mathf.Max(n, s.Label.Length);
            return Mathf.Clamp(n * 7.4f + 56f, 340f, 780f);
        }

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
            runner = null; gui = null; fly = null; walking = false; marks.Clear(); outlines.Clear();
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
            foreach (var s in Stops)   // a standing 6.5 m mech outline at every stop, for scale (game-feel GF-6, city-planner M4), turned toward the eye shot
            {
                var o = LevelMarker.BuildOutline(); var at = OutlineAt(runner.Plan, s); var e = EyeAt(runner.Plan, s);
                o.transform.SetParent(runner.transform, false);
                o.transform.SetPositionAndRotation(at, Quaternion.Euler(0, Mathf.Atan2(e.x - at.x, e.z - at.z) * Mathf.Rad2Deg, 0));
                outlines.Add(o);
            }
            GoStop(0);
        }

        public IReadOnlyList<GameObject> Outlines => outlines;
        readonly List<GameObject> outlines = new List<GameObject>();

        // The mech outline stands on the eye shot's line of sight, near the eye, a little to the right of the axis, so its feet and its head both sit inside the lens
        // (within 22 degrees of the axis, inside the 25 degree half lens; review R2). It is the nearest such spot on open ground; if none fits, the one nearest the axis.
        public static Vector3 OutlineAt(MetroPlan p, ShowcaseInfo.Stop s)
        {
            var e = EyeAt(p, s); var l = EyeLook(s);
            var dir = new Vector2(l.x - e.x, l.z - e.z); float hd = dir.magnitude; dir /= hd;
            var right = new Vector2(dir.y, -dir.x); var axis = l - e;
            Vector3 best = new Vector3(e.x + dir.x * 30, 0, e.z + dir.y * 30); float bestA = 999f;
            foreach (float lat in new[] { 6f, -6f, 0f })
                for (float d = 24; d < hd - 8; d += 2)
                {
                    var at = new Vector3(e.x + dir.x * d + right.x * lat, 0, e.z + dir.y * d + right.y * lat);
                    if (ShowcaseInfo.Solid(p, at.x, 1, at.z) || ShowcaseInfo.Solid(p, at.x, 6, at.z)) continue;
                    float a = Mathf.Max(Vector3.Angle(axis, at - e), Vector3.Angle(axis, at + Vector3.up * LevelMarker.Height - e));
                    if (a <= OutlineAngle) return at;
                    if (a < bestA) { bestA = a; best = at; }
                }
            return best;
        }
        public const float OutlineAngle = 22f;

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
            // on foot from the stop's standing spot (a lane), facing down the street (+x, GF-1): the first W walks through society, not into the kerb
            var s = Stops[stop];
            layer = Mathf.Max(0, ShowcaseWalk.Layer(p, s.StandX, s.StandZ, 0));
            fly.LookFrom(new Vector3(s.StandX, layer + ShowcaseWalk.Eye, s.StandZ), new Vector3(s.StandX + 100, layer + ShowcaseWalk.Eye, s.StandZ));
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

        // The eye shot (ShowcaseShots): a low row 48 m out from its front, 16 m up, looking at it; a street row (and the Junction hall) down the street from where its stand is;
        // a row over 96 m tall from the near lane 1.2 x its height back down the street (at most 400 m), aimed at mid-height (GF-2).
        // A point inside a solid (a tall block across the street) is lifted in 8 m steps until it is clear.
        public static Vector3 EyeAt(MetroPlan p, ShowcaseInfo.Stop s) { var e = ShowcaseShots.Eye(s); return Clear(p, new Vector3(e.x, e.y, e.z)); }
        public static Vector3 EyeLook(ShowcaseInfo.Stop s) { var l = ShowcaseShots.Look(s); return new Vector3(l.x, l.y, l.z); }

        // Pulled back along the same line until the top fits a 50 degree lens, with a margin; lifted clear of whatever stands across the street.
        public static Vector3 HeroAt(MetroPlan p, ShowcaseInfo.Stop s)
        {
            if (s.Out == 0) return Clear(p, new Vector3(s.StandX - 20, 60, s.StandZ - 90));
            return Clear(p, new Vector3(s.FaceX, Mathf.Max(16f, s.Height * .45f), s.FaceZ - s.Out * HeroDist(p, s)));
        }

        // How far the hero shot pulls back: until the top fits, but never out of the plot (the camera is lifted instead, see HeroLook).
        public static float HeroDist(MetroPlan p, ShowcaseInfo.Stop s)
        {
            // Past 400 m (the Crown) the full pull-back of 1.25 x the height would put its rings and beacons in the indigo haze (GF-7): come in to .45 x and aim up.
            float want = s.Height > VeryTall ? VeryTallDist * s.Height : Mathf.Max(80f, 1.25f * s.Height, .7f * s.Width);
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
        string[] rows; int rowsFor = -1;
        float[] fade; float fadeAt; int fadeFor = -1;   // the list's strings, rebuilt only when the stop changes (not per OnGUI event)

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
                // who is drawn and how strongly is worked out four times a second (an occlusion march per label), not per OnGUI event (GF-3)
                if (fade == null || fade.Length != stops.Count || Time.unscaledTime - fadeAt > .25f || fadeFor != lv.Stop)
                {
                    fade = fade != null && fade.Length == stops.Count ? fade : new float[stops.Count];
                    fadeAt = Time.unscaledTime; fadeFor = lv.Stop;
                    for (int i = 0; i < stops.Count; i++) fade[i] = ShowcaseLevel.LabelFade(lv.Plan, cp, stops[i], i == lv.Stop);
                }
                var keep = GUI.color;
                for (int i = 0; i < stops.Count; i++)
                {
                    if (fade[i] <= 0f) continue;
                    var s = stops[i];
                    var sp = cam.WorldToScreenPoint(ShowcaseLevel.LabelAt(s));
                    if (sp.z <= 0) continue;
                    GUI.color = new Color(1, 1, 1, fade[i]);
                    GUI.Box(new Rect(sp.x / k - 6, (Screen.height - sp.y) / k - 11, s.Label.Length * 6.4f + 12, 22), s.Label, label);
                }
                GUI.color = keep;
            }
            if (lv.ShowList)
            {
                float H = Screen.height / k;
                GUILayout.BeginArea(new Rect(10, 10, ShowcaseLevel.ListWidth(stops), H - 80), GUI.skin.box);
                GUILayout.Label("Stops  (J close)");
                scroll = GUILayout.BeginScrollView(scroll, false, false, GUIStyle.none, GUI.skin.verticalScrollbar);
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
