using System.Collections.Generic;
using Hardlight.Sim;

namespace Hardlight.Web
{
    // The raid telemetry recorder (TDD-D44, view side, never writes a rule). It reads a Raid once a second (mech positions as a 1 Hz
    // track, enemies folded into a cumulative 4 m HeatGrid) and takes every HlEvent the runner raises, keeping the ones a heat map or a
    // balance question wants. Build() makes the JSON /api/raid takes. Engine-free: tests step a headless Raid.
    public sealed class RaidRecorder
    {
        public const int MaxEvents = 4000, BulkCap = 3800;
        public const int MaxBytes = 900 * 1024;      // past this the grid is dropped (the server takes 1 MB)
        public const int SampleTicks = 60;           // 1 Hz at the sim's 60 Hz tick

        public struct Rec { public float T, X, Z; public string E; public int A, B; }

        readonly Raid raid;
        readonly string build, uid;
        readonly int districtSeed;
        readonly float widthM, depthM;
        readonly HeatGrid heat;
        readonly List<List<int>> tracks = new List<List<int>>();   // per mech: t, x, z in decimetres, flattened
        readonly List<Rec> events = new List<Rec>();
        readonly Dictionary<int, float[]> lastEnemy = new Dictionary<int, float[]>();
        int lastSample = -1;
        public int MaxJsonBytes = MaxBytes;          // settable for tests
        public int Dropped { get; private set; }
        public bool GridDropped { get; private set; }

        public IReadOnlyList<Rec> Events => events;
        public HeatGrid Heat => heat;
        public int TrackPoints(int mech) => tracks[mech].Count / 3;

        public RaidRecorder(Raid raid, int districtSeed, string build, string uid)
        {
            this.raid = raid; this.districtSeed = districtSeed; this.build = build ?? ""; this.uid = uid ?? "";
            var g = raid.District.Grid;
            float vpm = g.VoxPerM > 0 ? g.VoxPerM : 1f;
            widthM = g.W / vpm; depthM = g.D / vpm;
            heat = new HeatGrid(widthM, depthM);
            for (int i = 0; i < raid.Mechs.Count; i++) tracks.Add(new List<int>());
        }

        /// Call after every sim step (or every frame): takes a sample each time the tick passes a whole second.
        public void Step()
        {
            int sec = raid.Tick / SampleTicks;
            if (sec == lastSample) return;
            lastSample = sec;
            for (int i = 0; i < raid.Mechs.Count && i < tracks.Count; i++)
            {
                var m = raid.Mechs[i];
                if (m.Dead) continue;
                var t = tracks[i]; t.Add(sec); t.Add(Dm(m.X)); t.Add(Dm(m.Z));
            }
            foreach (var e in raid.Enemies)
            {
                if (!e.Alive || e.Kind == EnemyKind.Part) continue;
                heat.Add(e.X, e.Z, 1f);
                lastEnemy[e.Id] = new[] { e.X, e.Z };
            }
        }
        static int Dm(float m) => (int)System.Math.Round(m * 10f);

        /// Feed every sim event (HlRunner.SimEvent). Events the map has no use for are ignored.
        public void OnEvent(HlEvent e)
        {
            string name = NameOf(e.Type);
            if (name == null) return;
            // the outcome events keep the last slots: the bulk ones (kills, scrap, crates) stop at BulkCap
            bool bulk = e.Type == HlEv.EnemyKilled || e.Type == HlEv.ScrapCollected || e.Type == HlEv.CratePicked;
            if (events.Count >= (bulk ? BulkCap : MaxEvents)) { Dropped++; return; }
            float x = e.X, z = e.Z; int a = e.A, b = e.B;
            switch (e.Type)
            {
                case HlEv.ScrapCollected: case HlEv.MechDead: MechPos(e.A, out x, out z); break;
                case HlEv.EnemyKilled: EnemyPos(e.A, out x, out z); break;
                case HlEv.RaidLost: case HlEv.Extracted: if (raid.Mechs.Count > 0) { x = raid.Mechs[0].X; z = raid.Mechs[0].Z; } break;
            }
            events.Add(new Rec { T = raid.Tick / 60f, X = x, Z = z, E = name, A = a, B = b });
        }

        void MechPos(int i, out float x, out float z)
        {
            x = z = 0;
            if (i >= 0 && i < raid.Mechs.Count) { x = raid.Mechs[i].X; z = raid.Mechs[i].Z; }
        }
        void EnemyPos(int id, out float x, out float z)
        {
            x = z = 0;
            foreach (var en in raid.Enemies) if (en.Id == id) { x = en.X; z = en.Z; return; }
            if (lastEnemy.TryGetValue(id, out var p)) { x = p[0]; z = p[1]; }
        }

        /// The recorded name of an event, or null when it is not kept. MechDead is a mech down; RaidLost is the raid's death.
        public static string NameOf(HlEv t)
        {
            switch (t)
            {
                case HlEv.CratePicked: return "crate";
                case HlEv.PodTaken: return "pod";
                case HlEv.ScrapCollected: return "scrap";
                case HlEv.EnemyKilled: return "kill";
                case HlEv.MechDead: return "down";
                case HlEv.Revived: return "revive";
                case HlEv.Extracted: return "extracted";
                case HlEv.RaidLost: return "lost";
                case HlEv.ExtractOpen: return "extract_open";
                case HlEv.Activated: return "activated";
                case HlEv.ChargeStart: return "charge_start";
                case HlEv.ChargeDone: return "charge_done";
                case HlEv.ZoneGrown: return "zone_grown";
                case HlEv.BossDown: return "boss_down";
                case HlEv.PropagandaDown: return "propaganda";
                default: return null;
            }
        }

        /// outcome: "extracted", "lost" or "quit". The grid is dropped (and "gridDropped" says so) when the JSON would pass MaxBytes.
        public string Build(string outcome)
        {
            string s = Write(outcome, true);
            if (s.Length > MaxJsonBytes) { GridDropped = true; s = Write(outcome, false); }
            return s;
        }

        string Write(string outcome, bool withGrid)
        {
            var j = new HlJson().Obj();
            j.Prop("build", build).Prop("uid", uid).Prop("surface", HlWeb.Surface).Prop("outcome", outcome);
            j.Prop("level", raid.LevelNo).Prop("kind", raid.Spec.Kind.ToString().ToLowerInvariant());
            j.Prop("districtSeed", districtSeed).Prop("raidSeed", raid.Seed);
            j.Prop("seconds", raid.Tick / 60.0, 1).Prop("state", raid.State.ToString().ToLowerInvariant());
            j.Key("district").Obj().Prop("w", widthM, 1).Prop("d", depthM, 1).Prop("cell", HeatGrid.CellM, 1).EndObj();
            j.Key("tracks").Arr();
            foreach (var t in tracks) { j.Arr(); foreach (int v in t) j.Int(v); j.EndArr(); }
            j.EndArr();   // each mech: [t,x,z, t,x,z, ...], x and z in decimetres
            if (withGrid) { j.Key("grid"); heat.Write(j); } else j.Prop("gridDropped", true);
            j.Key("events").Arr();
            foreach (var r in events)
                j.Obj().Prop("t", r.T, 1).Prop("e", r.E).Prop("x", r.X, 1).Prop("z", r.Z, 1).Prop("a", r.A).Prop("b", r.B).EndObj();
            j.EndArr();
            j.Prop("eventsDropped", Dropped);
            return j.EndObj().ToString();
        }
    }
}
