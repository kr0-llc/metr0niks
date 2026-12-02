using System.Collections.Generic;
using Hardlight.Gen;
using HlMark = Hardlight.Gen.Mark;
using HlMarkKind = Hardlight.Gen.MarkKind;
using Hardlight.Runtime;
using Hardlight.Sim;
using UnityEngine;

namespace Metr0niks.MetroLab.Levels
{
    // Hardlight's own district, not a copy (TDD-D33): a real HlRunner, which builds the generator, DistrictView, dressing, the
    // ink look and the volume exactly as the raid does, and then held still. Nothing in Hardlight changes: this class uses only
    // public members and does what LabSceneSetup and DistrictBigPlayTests do (a runner built inactive with LoopMode off and
    // SkipTitle on; waves off, enemies and queue cleared, Paused and CameraFree, the HUD hidden, the cursor free).
    public sealed class HardlightLevel : IMetroLevel
    {
        readonly MetroLevelHost host;
        HlRunner runner; MetroCamera fly; GameObject go;
        readonly List<LevelMark> marks = new List<LevelMark>();
        Bounds bounds; Hardlight.Sim.Raid held;   // the raid Hold last made still

        public HardlightLevel(MetroLevelHost host) { this.host = host; }

        public string Name => MetroLevelHost.Names[MetroLevelHost.Hardlight];
        // Hardlight's district is one fixed layout: HlRunner.Restart always builds Raid with districtSeed HlTune.Seed, and the runner's
        // Seed only feeds the raid's RNG (waves), which this level never runs. A different district would need a change in Hardlight.
        public bool HasSeed => false;
        public int Seed => HlTune.Seed;
        public string Keys => "1 overview, 2 avenue, 3 plaza, 4 insertion, 5 extraction";
        public bool OwnsPanelKey => false;
        public bool OwnsOverlays => false;
        public bool Ready => runner != null && runner.Raid != null;
        public Camera Cam => runner != null ? runner.Cam : null;
        public Bounds Bounds => bounds;
        public IReadOnlyList<LevelMark> Marks => marks;
        public string Info => Ready ? $"district seed {Seed} (fixed), {RaidGen.L} x {RaidGen.D} m, tick {runner.Raid.Tick}" : "";
        public HlRunner Runner => runner;

        public void Build(Transform root)
        {
            host.UseSceneRig(false, false);   // Hardlight brings its own camera, listener and moon
            go = new GameObject("Hardlight");
            go.transform.SetParent(root, false);
            go.SetActive(false);              // Awake must not run before the flags are set
            runner = go.AddComponent<HlRunner>();
            runner.LoopMode = false; runner.SkipTitle = true;
            go.SetActive(true);               // Awake builds the look, the district, the views and the raid, synchronously
            Hold();
            fly = runner.Cam.gameObject.AddComponent<MetroCamera>();
            AudioListener.volume = 0;         // the raid's music and ambience are not part of showing a level
            Collect();
            Shot(0);
        }

        // The still state, reapplied after every Restart because Restart unpauses. Held also stops the sim and the devices and
        // Restart leaves it alone, so even a restart from Hardlight's dev console (backquote: restart, level N) cannot step a tick.
        void Hold()
        {
            var raid = runner.Raid; held = raid;
            raid.WavesOn = false; raid.Enemies.Clear(); raid.Queue.Clear();
            runner.Paused = true; runner.CameraFree = true; runner.Held = true;
            runner.Hud.gameObject.SetActive(false);
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;   // StartRaid locked it
        }

        void Collect()
        {
            marks.Clear();
            var lv = runner.Raid.Level;
            float v = Mathf.Max(1, lv.VoxPerM);
            var g = lv.Grid;
            bounds = new Bounds(new Vector3(g.W / v / 2f, g.H / v / 2f, g.D / v / 2f), new Vector3(g.W / v, g.H / v, g.D / v));
            foreach (var m in lv.Marks)
            {
                string label = m.Kind switch
                {
                    HlMarkKind.Insert => "Insertion", HlMarkKind.Uplink => "Uplink", HlMarkKind.Extract => "Extraction", HlMarkKind.Pillar => "Pillar", _ => null
                };
                if (label != null) marks.Add(new LevelMark(label, new Vector3(m.X + .5f, m.Y, m.Z + .5f)));
            }
        }

        // Every frame: if anything outside this class (the dev console's restart or level commands call HlRunner.Restart, which
        // unpauses and builds a new raid with waves on) undid the hold, make it still again and read the new raid's marks.
        public void Frame()
        {
            if (runner == null || runner.Raid == null) return;
            bool newRaid = runner.Raid != held;
            if (newRaid || !runner.Paused || !runner.CameraFree || !runner.Held || runner.Raid.WavesOn || runner.Hud.gameObject.activeSelf) { Hold(); if (newRaid) Collect(); }
        }

        public void Teardown()
        {
            held = null;
            runner = null; fly = null; go = null; marks.Clear();   // the host destroys the root
        }

        public void SetSeed(int s) { }   // the district is fixed (see HasSeed)

        // Starts the raid over on the same district and holds it still again (Restart unpauses). Not on a key: the district does not change.
        public void Restart()
        {
            if (runner == null) return;
            runner.Restart();
            Hold(); Collect();
            Shot(0);
        }

        HlMark FirstMark(HlMarkKind k)
        {
            foreach (var m in runner.Raid.Level.Marks) if (m.Kind == k) return m;
            return new HlMark(k, RaidGen.L / 2, 2, RaidGen.D / 2);
        }

        public void Shot(int i)
        {
            if (fly == null) return;
            var lv = runner.Raid.Level; float L = RaidGen.L;
            int pc = lv.PlazaSt + RaidGen.St / 2;
            switch (i)
            {
                case 1:   // under the transit deck, looking down the avenue
                    fly.LookFrom(new Vector3(lv.DeckX + lv.DeckW * .5f, 7f, 8f), new Vector3(lv.DeckX + lv.DeckW * .5f, 6f, 200f)); break;
                case 2:   // on the podium, looking east across the plaza
                    fly.LookFrom(new Vector3(lv.PodX + 4f, RaidGen.PodY + 9f, pc - 20f), new Vector3(lv.PodX + 60f, RaidGen.PodY + 4f, pc + 12f)); break;
                case 3:   // the insertion, the street the raid starts on
                {
                    var m = FirstMark(HlMarkKind.Insert);
                    fly.LookFrom(new Vector3(m.X - 14f, m.Y + 12f, m.Z), new Vector3(m.X + 60f, m.Y + 8f, m.Z)); break;
                }
                case 4:   // the extraction, from the plaza side
                {
                    var m = FirstMark(HlMarkKind.Extract);
                    fly.LookFrom(new Vector3(m.X - 50f, m.Y + 26f, m.Z - 36f), new Vector3(m.X, m.Y + 3f, m.Z)); break;
                }
                default: fly.LookFrom(new Vector3(L * .5f, 170f, 0f), new Vector3(L * .5f, 0f, RaidGen.D * .5f)); break;   // overview: lower and closer, so the east half is not a pale slab in Hardlight's fog (only the camera moves)
            }
        }

        // A ray against the district's voxels: the first solid cell, then the top of the column under the last empty point.
        public bool Ground(Ray ray, out Vector3 at)
        {
            at = default;
            if (runner == null || runner.Raid == null) return false;
            var raid = runner.Raid; var g = raid.District.Grid; float v = Mathf.Max(1, raid.Level.VoxPerM);
            var p = ray.origin; var d = ray.direction.normalized;
            Vector3 last = p;
            for (float t = 0; t < 900f; t += 1f)
            {
                p = ray.origin + d * t;
                int cx = Mathf.FloorToInt(p.x * v), cy = Mathf.FloorToInt(p.y * v), cz = Mathf.FloorToInt(p.z * v);
                if (cx < 0 || cz < 0 || cx >= g.W || cz >= g.D) { last = p; continue; }
                if (cy < 0 || (cy < g.H && g.Cells[g.Index(cx, cy, cz)] != 0))
                {
                    float x = Mathf.Clamp(last.x, 2, g.W / v - 2), z = Mathf.Clamp(last.z, 2, g.D / v - 2);
                    at = new Vector3(x, v == 1 ? raid.FloorAt(x, z, 1, Mathf.Max(0, last.y)) : Mathf.Max(0, last.y), z);   // FloorAt counts 1 m cells
                    return true;
                }
                last = p;
            }
            return false;
        }

        public void Panel()
        {
            GUILayout.Label($"Hardlight's district, seed {Seed}: the one layout the raid plays on, so there is no seed key.");
            GUILayout.Label("1 overview, 2 avenue, 3 plaza, 4 insertion, 5 extraction");
        }
    }
}
