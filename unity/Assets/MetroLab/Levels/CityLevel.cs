using System.Collections.Generic;
using Metr0niks.MetroLab.GenBase;
using UnityEngine;

namespace Metr0niks.MetroLab.Levels
{
    // The procedural city, kept and maintained (kr0, 2026-11-07: "just one of the different levels"). It wraps MetroLabRunner,
    // which keeps everything it did: streaming, the F2 knobs and presets, its overlays, its ink look. The runner's objects sit
    // under the level root, so a swap is one destroy. Settings and seed live on this object, so they survive a swap away and back.
    public sealed class CityLevel : IMetroLevel
    {
        readonly MetroLevelHost host;
        MetroLabRunner runner;
        static readonly LevelMark[] None = new LevelMark[0];

        public MetroSettings Settings = MetroSettings.Default();
        public int SeedValue = 4;

        public CityLevel(MetroLevelHost host) { this.host = host; }

        public string Name => MetroLevelHost.Names[MetroLevelHost.City];
        public bool HasSeed => true;
        public int Seed => runner != null ? runner.Seed : SeedValue;
        public string Keys => "1 overview, 2 avenue, 3 plaza, 4 interchange, 5 street";
        public bool OwnsPanelKey => true;     // MetroControlsPanel answers F2
        public bool OwnsOverlays => true;     // MetroOverlays
        public bool Ready => runner != null && runner.Plan != null;
        public Camera Cam => host.SceneCamera;
        public Bounds Bounds => Ready ? new Bounds(new Vector3(runner.Plan.SizeX / 2f, 200, runner.Plan.SizeZ / 2f), new Vector3(runner.Plan.SizeX, 400, runner.Plan.SizeZ)) : default;
        public IReadOnlyList<LevelMark> Marks => None;
        public string Info => Ready ? $"seed {runner.Seed}, {runner.Plan.SizeX} x {runner.Plan.SizeZ} m, {runner.LiveChunks} chunks" : "";
        public MetroLabRunner Runner => runner;

        public void Build(Transform root)
        {
            host.UseSceneRig(true, true);
            var go = new GameObject("city");
            go.transform.SetParent(root, false);
            go.SetActive(false);                       // Start must see the fields below
            runner = go.AddComponent<MetroLabRunner>();
            runner.Seed = SeedValue; runner.Settings = Settings;
            runner.InkVolume = host.InkVolume; runner.Cam = host.SceneCamera; runner.Sun = host.SceneMoon;
            go.SetActive(true);                        // Start plans the city on the next frame; Ready says when
        }

        // Reads back what the player changed (F2, the seed keys) so the next Build starts from it.
        public void Teardown()
        {
            Remember(runner);
            runner = null;
        }

        // The carry rule, apart from the scene so a test can run it: the runner's settings and seed become the level's.
        public void Remember(MetroLabRunner r)
        {
            if (r == null) return;
            Settings = r.Settings; SeedValue = r.Seed;
        }

        public void SetSeed(int seed)
        {
            if (runner == null) return;
            if (seed == runner.Seed + 1) runner.StepSeed(1);
            else if (seed == runner.Seed - 1) runner.StepSeed(-1);
            else if (!runner.SeedLocked) { runner.Seed = seed; runner.Regenerate(); }
        }

        public void Shot(int i) { if (runner != null) runner.Shot(i); }

        // The street under the screen centre: the ground plane, kept inside the city (as the old marker did).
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

        public void Frame() { }
        public void Panel() { }   // the runner's own MetroControlsPanel is the panel (F2)
    }
}
