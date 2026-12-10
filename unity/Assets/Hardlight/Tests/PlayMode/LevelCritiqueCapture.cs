#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Hardlight.Gen;
using Hardlight.Gen.Maps;
using Hardlight.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Hardlight.Tests
{
    // Level critique captures (thread "Juice run and level critique", 2026-12-07; run by hand, never in a suite). Env LCC_OUT (folder; or the first
    // line of Temp/lcc-out.txt) and LCC_MAPS (comma list of firstlight, undercity, foundry; default all three). Read-only on the game: per map it builds
    // the mission kr0 plays there (First Light's mission, the Undercity Uplink, the Foundry Uplink), clears the enemies, pauses, frees the camera and shoots
    // an orthographic top-down, four high corners, a walk along the level's route (insertion to the end, every WalkStep m) in the top-down play lens kr0
    // uses and in the shoulder lens, and each landmark the level marks (insertion, uplink, relays, vaults, zone, extract, training spots, sites).
    // Every shot and every mark goes to <out>/run.log with its world position, so a reader can tie a frame to the plan.
    [Explicit("capture harness: needs a GPU and LCC_OUT")]
    public class LevelCritiqueCapture
    {
        const int W = 1280, H = 720;
        const float WalkStep = 45f;
        const int MaxWalk = 14, MaxMarks = 16;

        static string outDirG;
        static void Log(string line)
        {
            Debug.Log(line);
            try { if (outDirG != null) File.AppendAllText(Path.Combine(outDirG, "run.log"), line + "\n"); } catch { }
        }

        static string TempFirstLine(string name)
        {
            try
            {
                var f = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Temp", name);
                if (!File.Exists(f)) return "";
                foreach (var l in File.ReadAllLines(f)) if (l.Trim().Length > 0) return l.Trim();
            }
            catch { }
            return "";
        }

        static Hardlight.Sim.RaidSpec SpecFor(string map, out int level)
        {
            level = 1;
            switch (map)
            {
                case "firstlight": return Hardlight.Sim.RaidSpec.FirstLightMission(1);
                case "foundry": level = 2; return new Hardlight.Sim.RaidSpec { Profile = ProfileId.FoundryBelt, Alert = 2 };
                default: return Hardlight.Sim.RaidSpec.Uplink(1);
            }
        }

        // the floor under (x, z): from a hint height, up out of solid cells or down onto the first solid one
        static float Floor(VoxelGrid g, float x, float z, float hint)
        {
            int ix = Mathf.FloorToInt(x), iz = Mathf.FloorToInt(z), y = Mathf.Clamp(Mathf.FloorToInt(hint), 1, 200);
            if (ix < 0 || iz < 0 || ix >= g.W || iz >= g.D) return hint;
            while (y < 200 && g.Get(ix, y, iz) != 0) y++;
            while (y > 1 && g.Get(ix, y - 1, iz) == 0) y--;
            return y;
        }

        // the top-down play lens (the a13 station of UndercityCritiqueCapture: 41 m up, 28 m behind, pitch 56, FOV 55) and the shoulder lens
        static void TopLens(Vector3 mech, float yaw, Camera cam)
        {
            var q = Quaternion.Euler(0f, yaw, 0f); var fwd = q * Vector3.forward;
            cam.orthographic = false; cam.fieldOfView = 55f;
            cam.transform.SetPositionAndRotation(mech - fwd * 28f + Vector3.up * 41f, Quaternion.Euler(56f, yaw, 0f));
        }

        static void ShoulderLens(Vector3 mech, float yaw, Camera cam)
        {
            var q = Quaternion.Euler(0f, yaw, 0f); var fwd = q * Vector3.forward; var right = q * Vector3.right;
            cam.orthographic = false; cam.fieldOfView = 60f;
            cam.transform.SetPositionAndRotation(mech - fwd * 12.6f + right * 6.6f + Vector3.up * 7.6f, Quaternion.Euler(12f, yaw, 0f));
        }

        static float YawTo(Vector3 a, Vector3 b) => Mathf.Atan2(b.x - a.x, b.z - a.z) * Mathf.Rad2Deg;

        [UnityTest, Timeout(3600000)]
        public IEnumerator Capture()
        {
            var outDir = System.Environment.GetEnvironmentVariable("LCC_OUT");
            if (string.IsNullOrEmpty(outDir)) outDir = TempFirstLine("lcc-out.txt");
            Assert.IsNotEmpty(outDir);
            var mapsEnv = System.Environment.GetEnvironmentVariable("LCC_MAPS");
            if (string.IsNullOrEmpty(mapsEnv)) mapsEnv = TempFirstLine("lcc-maps.txt");
            var maps = string.IsNullOrEmpty(mapsEnv) ? new[] { "firstlight", "undercity", "foundry" } : mapsEnv.Split(',');
            LogAssert.ignoreFailingMessages = true;
            Directory.CreateDirectory(outDir); outDirG = outDir;
            File.WriteAllText(Path.Combine(outDir, "run.log"), "");
            HlGame.SaveDirOverride = Path.Combine(Path.GetTempPath(), "hardlight-lcc-" + System.Guid.NewGuid().ToString("N"));
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Metr0niks - Latest Game.unity", new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            yield return null; yield return null;
            var run = Object.FindFirstObjectByType<HlRunner>(); var game = HlGame.Instance;
            game.NewCampaign(); game.ShowGarage(); game.DropIn(); yield return null;
            var rt = new RenderTexture(W, H, 24) { antiAliasing = 4 };

            foreach (var raw in maps)
            {
                var map = raw.Trim().ToLowerInvariant(); if (map.Length == 0) continue;
                Time.timeScale = 1f; run.Paused = false;
                var spec = SpecFor(map, out int level); run.Spec = spec;
                run.Restart(game.Campaign.ToLoadout(), level, Metr0niks.Core.LevelPlan.For(4242, level), 4242);
                for (int i = 0; i < 10; i++) yield return null;
                run.Raid.WavesOn = false; run.Raid.Enemies.Clear(); run.Raid.Queue.Clear(); run.Paused = true; run.CameraFree = true; Time.timeScale = 0f;
                for (int i = 0; i < 30; i++) yield return null;
                var cam = run.Cam; var d = run.Raid.District; var lv = d.Level; var g = d.Grid; float far0 = cam.farClipPlane;
                Log($"LCC map {map} file {lv.MapName} profile {lv.Profile} grid {g.W}x{g.H}x{g.D} vox/m {lv.VoxPerM} kind {spec.Kind}");

                IEnumerator Render(string file)
                {
                    { float t0 = Time.realtimeSinceStartup; int f = 0; while (f++ < 8 || Time.realtimeSinceStartup - t0 < 0.8f) yield return null; }
                    var prev = cam.targetTexture; cam.targetTexture = rt; cam.Render();
                    var old = RenderTexture.active; RenderTexture.active = rt;
                    var tex = new Texture2D(W, H, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply(); RenderTexture.active = old;
                    cam.targetTexture = prev;
                    File.WriteAllBytes(Path.Combine(outDir, map + "--" + file + ".jpg"), tex.EncodeToJPG(82)); Object.Destroy(tex);
                    var p = cam.transform.position; var e = cam.transform.eulerAngles;
                    Log($"LCC shot {map}--{file} cam {p.x:F0} {p.y:F0} {p.z:F0} rot {e.x:F0} {e.y:F0} fov {cam.fieldOfView:F0} ortho {cam.orthographic}");
                }

                void Stand(Vector3 at) { var m0 = run.Raid.Mechs[0]; m0.X = at.x; m0.Y = at.y; m0.Z = at.z; m0.Grounded = true; run.Actors.Stand(0, at); }

                // LCC_ROOFS=1 (or Temp/lcc-roofs.txt): only the roof routes (kr0 2026-12-09, "rooftops should be easy to navigate and well-dressed"):
                // per roofstep a look down from 22 m over its near edge, the pilot's view standing on it toward the next step, and per route one
                // high three-quarter view of the whole chain.
                var roofsEnv = System.Environment.GetEnvironmentVariable("LCC_ROOFS");
                if (string.IsNullOrEmpty(roofsEnv)) roofsEnv = TempFirstLine("lcc-roofs.txt");
                if (roofsEnv == "1" && AuthoredMap.Has(lv.MapName))
                {
                    var routes = new SortedDictionary<int, List<MapMark>>();
                    foreach (var m in AuthoredMap.LoadCached(lv.MapName).Landmarks)
                        if (m.Kind == "roofstep") { if (!routes.TryGetValue(m.R, out var l)) routes[m.R] = l = new List<MapMark>(); l.Add(m); }
                    foreach (var kv in routes)
                    {
                        var st = kv.Value; Vector3 C(MapMark m) => new Vector3(m.X + m.W * 0.5f, m.Y, m.Z + m.D * 0.5f);
                        var c0 = C(st[0]); var c1 = C(st[st.Count - 1]); var mid = (c0 + c1) * 0.5f; float ry = YawTo(c0, c1);
                        cam.orthographic = false; cam.fieldOfView = 55f; cam.farClipPlane = 900f;
                        var side = Quaternion.Euler(0f, ry - 90f, 0f) * Vector3.forward;
                        cam.transform.position = mid + side * 70f + Vector3.up * 70f; cam.transform.LookAt(mid);
                        yield return Render($"r{kv.Key}-chain");
                        for (int k = 0; k < st.Count; k++)
                        {
                            var m = st[k]; var c = C(m); var nxt = k + 1 < st.Count ? C(st[k + 1]) : c + (c - C(st[Mathf.Max(0, k - 1)]));
                            float yaw = YawTo(c, nxt);
                            var stand = new Vector3(c.x, Floor(g, c.x, c.z, m.Y + 1), c.z);
                            Stand(stand);
                            cam.transform.SetPositionAndRotation(c - Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * 16f + Vector3.up * 22f, Quaternion.Euler(52f, yaw, 0f));
                            yield return Render($"r{kv.Key}-s{k}-{m.X}-{m.Z}-y{m.Y}-down");
                            ShoulderLens(stand, yaw, cam); yield return Render($"r{kv.Key}-s{k}-{m.X}-{m.Z}-y{m.Y}-chase");
                        }
                    }
                    cam.farClipPlane = far0;
                    continue;
                }

                // top-down of the whole map and four high corners
                float cx = g.W * 0.5f, cz = g.D * 0.5f;
                Stand(new Vector3(cx, Floor(g, cx, cz, 1f), cz));
                cam.orthographic = true; cam.orthographicSize = Mathf.Max(g.D * 0.52f, g.W * 0.52f * H / W); cam.farClipPlane = 1500f;
                cam.transform.SetPositionAndRotation(new Vector3(cx, 400f, cz), Quaternion.Euler(90f, 0f, 0f));
                yield return Render("t0-topdown");
                cam.orthographic = false; cam.fieldOfView = 60f;
                var corners = new[] { ("h1-high-sw", new Vector3(-0.1f * g.W, 150f, -0.1f * g.D), 45f), ("h2-high-se", new Vector3(1.1f * g.W, 150f, -0.1f * g.D), -45f),
                                      ("h3-high-ne", new Vector3(1.1f * g.W, 150f, 1.1f * g.D), -135f), ("h4-high-nw", new Vector3(-0.1f * g.W, 150f, 1.1f * g.D), 135f) };
                foreach (var (name, pos, yaw) in corners) { cam.transform.SetPositionAndRotation(pos, Quaternion.Euler(32f, yaw, 0f)); yield return Render(name); }
                cam.farClipPlane = far0;

                // the marks
                Vector3 insert = new Vector3(cx, 1f, cz);
                var wanted = new List<Mark>();
                foreach (var m in lv.Marks)
                {
                    Log($"LCC mark {map} {m.Kind} {m.X} {m.Y} {m.Z}");
                    if (m.Kind == MarkKind.Insert) insert = new Vector3(m.X, Floor(g, m.X, m.Z, m.Y + 1), m.Z);
                    switch (m.Kind)
                    {
                        case MarkKind.Insert: case MarkKind.Uplink: case MarkKind.Relay: case MarkKind.Vault: case MarkKind.Liberation:
                        case MarkKind.Extract: case MarkKind.Tutorial: case MarkKind.Site: case MarkKind.Gate: wanted.Add(m); break;
                    }
                }

                // the walk: along the route (or insertion to the goal), in the top-down play lens and the shoulder lens
                var pts = new List<Vector3>();
                if (lv.Route != null && lv.Route.Length >= 2)
                    foreach (var r in lv.Route) pts.Add(r.Length >= 3 ? new Vector3(r[0], r[1], r[2]) : new Vector3(r[0], 1f, r[1]));
                else
                {
                    pts.Add(insert);
                    foreach (var m in wanted) if (m.Kind == MarkKind.Relay) pts.Add(new Vector3(m.X, m.Y, m.Z));
                    foreach (var m in wanted) if (m.Kind == MarkKind.Uplink || m.Kind == MarkKind.Liberation) { pts.Add(new Vector3(m.X, m.Y, m.Z)); break; }
                }
                Log($"LCC route {map} {(lv.Route != null ? "level" : "marks")} {string.Join(" > ", pts.ConvertAll(p => $"({p.x:F0},{p.z:F0})"))}");
                int walk = 0;
                for (int s = 0; s + 1 < pts.Count && walk < MaxWalk; s++)
                {
                    var a = pts[s]; var b = pts[s + 1]; float len = Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z)); float yaw = YawTo(a, b);
                    for (float t = 0f; t < len && walk < MaxWalk; t += WalkStep)
                    {
                        var p = Vector3.Lerp(a, b, len > 0f ? t / len : 0f); p.y = Floor(g, p.x, p.z, Mathf.Max(a.y, 1f));
                        Stand(p);
                        string tag = $"w{walk:00}-{p.x:F0}-{p.z:F0}";
                        TopLens(p, yaw, cam); yield return Render(tag + "-top");
                        ShoulderLens(p, yaw, cam); yield return Render(tag + "-chase");
                        walk++;
                    }
                }

                // each landmark, approached from the insertion side
                int n = 0;
                foreach (var m in wanted)
                {
                    if (n >= MaxMarks) break;
                    var p = new Vector3(m.X, Floor(g, m.X, m.Z, m.Y + 1), m.Z);
                    var from = (p - insert).sqrMagnitude < 4f ? p - Vector3.forward : insert;
                    float yaw = YawTo(from, p);
                    var stand = p - Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * 14f; stand.y = Floor(g, stand.x, stand.z, p.y);
                    Stand(stand);
                    string tag = $"m{n:00}-{m.Kind.ToString().ToLowerInvariant()}-{m.X}-{m.Z}";
                    TopLens(stand, yaw, cam); yield return Render(tag + "-top");
                    ShoulderLens(stand, yaw, cam); yield return Render(tag + "-chase");
                    n++;
                }
                cam.orthographic = false; cam.farClipPlane = far0; cam.fieldOfView = 60f;
            }

            Log("LCC done"); outDirG = null;
            rt.Release(); Time.timeScale = 1f; HlGame.SaveDirOverride = null;
        }
    }
}
#endif
