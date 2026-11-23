using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.Rendering;
using PInk = Hardlight.InkKit.Ink;

namespace Hardlight.Runtime.Mission
{
    /// Pure look numbers of the Convoy's views (Foundry op 2, hand-off A): colours by meaning, sizes, the lamp. The plan's Look item: cyan = ours, moving, progress;
    /// State red = contested, blocked; sodium = waiting on a pilot, fuse, hazard; bone = neutral, route, text; gunmetal = bodies; grey = done or off.
    public static class ConvoyLook
    {
        public static readonly Color Cyan = PInk.Cyan, Red = HlPalette.GovGlow, Sodium = StatePalette.SodiumAmber, Bone = StatePalette.Bone, Grey = StatePalette.Grey, Metal = StatePalette.Gunmetal;
        public const float DashLen = 2f, DashW = 1f, DashEvery = 4f, DashAlpha = 0.5f;     // the route
        public const float GhostAhead = 60f, GhostPeriod = 12f, GhostHz = 1f, GhostAlpha = 0.95f, GhostLow = 0.4f, GhostStill = 0.45f, BoneAhead = 0.65f;   // the ghost path: the next 60 m, a pulse running forward
        public const float RingW = 0.5f, Lift = 0.15f, BeamH = 60f, BeamW = 1.2f;           // a ground ring's line, its lift over the floor, the beacon over a control
        public const float TruckW = 4f, TruckH = 3f, TruckL = 9f, TruckScale = 1.35f;       // the truck's unscaled box; the view scales the whole truck by TruckScale (the sim's TruckR is untouched)
        public const float GateBarAhead = 13f, GateBarW = 10f, GateBarH = 3.5f;             // the red bar across the lane, metres ahead of the truck spot
        public const float SlabW = 8f;                                                      // the spill's width across the lane
        public const float HookDrop = 1.4f, TrainSlide = 90f, TrainSeconds = 3f;            // the crane hook's fall, the train's shunt
        public const float GlyphSize = 3f;

        /// The lamp on the cab and the stay-near ring: cyan rolling; sodium waiting on a pilot (why 0) or a spill (why 4); red blocked, contested or a gate shut (2, 3, 5); bone for stop work (1).
        public static Color Lamp(bool rolling, int why)
        {
            if (rolling) return Cyan;
            switch (why) { case 0: case 4: return Sodium; case 2: case 3: case 5: return Red; default: return Bone; }
        }

        /// The truck's ring steps back (faint line, no fill) while the stop's work is at its own ring, console, signal box or lanes: two bone rings
        /// read as one, and pilots held the truck's instead (playtest 2026-11-21).
        public static bool RingQuiet(bool rolling, int why, bool atStop, StopKind kind)
            => !rolling && why == 1 && atStop && (kind == StopKind.Capture || kind == StopKind.CraneGate || kind == StopKind.QuayGate || kind == StopKind.RailCrossing || kind == StopKind.Fork);

        /// The polylines of the fork's letters on the ground (x, z in a unit box 0 to 2 high), A and B.
        public static Vector2[][] Glyph(char c)
        {
            if (c == 'A') return new[] { new[] { new Vector2(-1f, 0f), new Vector2(0f, 2f), new Vector2(1f, 0f) }, new[] { new Vector2(-0.5f, 0.8f), new Vector2(0.5f, 0.8f) } };
            return new[]
            {
                new[] { new Vector2(-0.8f, 0f), new Vector2(-0.8f, 2f), new Vector2(0.3f, 2f), new Vector2(0.8f, 1.6f), new Vector2(0.8f, 1.35f), new Vector2(0.3f, 1f), new Vector2(-0.8f, 1f) },
                new[] { new Vector2(0.3f, 1f), new Vector2(0.9f, 0.7f), new Vector2(0.9f, 0.3f), new Vector2(0.4f, 0f), new Vector2(-0.8f, 0f) },
            };
        }
    }

    /// The Convoy's world views (Foundry op 2, hand-off A), stand-in meshes: the truck with its lamp and stay-near ring, the route, every stop's fixtures, the barricade and the
    /// exit ring. Views only: it reads `Raid.Truck`, `Level.Mission` and the stop state, and writes nothing back. Inert unless the raid is a Convoy with a truck.
    /// Testable with no runner: `Init(null, null)`, then `Bind`, `OnSim` and `Tick` by hand.
    public sealed class ConvoyView : MonoBehaviour
    {
        sealed class Rig
        {
            public GameObject Root, Guides; public StopKind Kind; public int Index;
            public GroundShape[] Rings = new GroundShape[0]; public int[][] Ctl = new int[0][]; public float[] R = new float[0];
            public LineRenderer[] Beams = new LineRenderer[0];
            public Transform Bar, Hook, Train, Slab, Crust, Pump; public Transform[] Valves = new Transform[0];
            public float HookY0, HookY1, HookT = -1f, TrainT = -1f, TrainZ0;
            public Vector3 SlabA, SlabDir; public bool Done;
        }

        HlRunner runner; HlFeel feel;
        Raid bound; Transform world, guides; MissionHud hud;   // guides: the route, rings, beams and pips that photo mode hides (HlPhoto)
        readonly Dictionary<long, Material> mats = new Dictionary<long, Material>();
        readonly List<Rig> rigs = new List<Rig>();
        readonly List<Material> owned = new List<Material>();
        readonly List<Mesh> ownedMeshes = new List<Mesh>();

        // the truck
        Transform truck, lampT, stacks; Renderer lampR; GroundShape nearRing; LineRenderer truckBeam; Transform[] pips; Renderer[] pipR; bool truckPlaced;
        // the route
        Mesh routeMesh; Color[] routeCols; int dashCount, dashDone = -1, dashHi, routeBranch; float routeEnd; float[] dashMid;
        // the barricade, the exit
        Transform wall, wallBar; GameObject wallRoot; Vector3 wallSide; GroundShape exitRing; LineRenderer exitBeam;
        // what events say
        float progress; int progStop = -1; bool liftActive; int lastLifts;

        public bool Built { get; private set; }
        public Transform World => world;
        public MissionHud Hud => hud;
        public int RouteDashes => dashCount;
        public float RouteEnd => routeEnd;
        public int RouteBranch => routeBranch;
        public Color DashColour(int i) => routeCols != null && i >= 0 && i < dashCount ? routeCols[i * 4] : default;
        public int DashesDone => Mathf.Max(0, dashDone);
        public static int GhostDashes => Mathf.CeilToInt(ConvoyLook.GhostAhead / ConvoyLook.DashEvery);
        public Vector3 TruckScale => truck != null ? truck.localScale : Vector3.one;
        public float RingRadius => nearRing != null ? nearRing.Radius : 0f;
        public bool TruckBuilt => truck != null;
        public bool StacksShown => stacks != null && stacks.gameObject.activeSelf;
        public bool BarricadeShown => wallRoot != null && wallRoot.activeSelf;
        public int RigCount => rigs.Count;
        /// False while photo mode hides the Convoy's guides (the route, the truck's ring, beam and pips, the stop rings, beams and glyphs, the exit ring and beam).
        public bool GuidesShown { get { if (guides == null || !guides.gameObject.activeSelf) return false; foreach (var g in rigs) if (g.Guides != null && !g.Guides.activeSelf) return false; return true; } }
        public int WorldObjects => world != null ? world.GetComponentsInChildren<Transform>(true).Length - 1 : 0;
        public bool StopShown(int stop) { foreach (var g in rigs) if (g.Index == stop) return g.Root.activeSelf; return false; }
        public GroundShape[] StopRings(int stop) { foreach (var g in rigs) if (g.Index == stop) return g.Rings; return null; }
        public bool ValveShown(int i) { foreach (var g in rigs) if (g.Kind == StopKind.SlagSpill && i < g.Valves.Length) return g.Valves[i].gameObject.activeSelf; return false; }
        public bool GateBarShown(int stop) { foreach (var g in rigs) if (g.Index == stop && g.Bar != null) return g.Bar.gameObject.activeSelf; return false; }
        public bool TrainShown(int stop) { foreach (var g in rigs) if (g.Index == stop && g.Train != null) return g.Train.gameObject.activeSelf; return false; }
        public float HookHeight(int stop) { foreach (var g in rigs) if (g.Index == stop && g.Hook != null) return g.Hook.position.y; return float.NaN; }
        public Color LampColour { get; private set; }
        public Color NearRingColour => nearRing != null ? nearRing.Line.startColor : default;
        public Vector3 TruckAt => truck != null ? truck.position : default;
        public bool PipShown(int i) => pips != null && i < pips.Length && pips[i].gameObject.activeSelf;

        public void Init(HlRunner r, HlFeel f)
        {
            runner = r; feel = f;
            hud = MissionHud.Create(transform);
            if (runner != null) runner.SimEvent += OnRunnerEvent;
        }

        void OnRunnerEvent(HlEvent e) => OnSim(e, runner != null ? runner.Raid : null);

        void OnDestroy()
        {
            if (runner != null) runner.SimEvent -= OnRunnerEvent;
            Clear();
        }

        static bool Active(Raid r) => r != null && r.Spec.Kind == RaidKind.Convoy && r.Truck != null && r.Level != null && r.Level.Mission != null && r.Level.Mission.Stops != null;

        void Update()
        {
            var raid = runner != null ? runner.Raid : null;
            Tick(Time.unscaledDeltaTime, raid, runner != null ? runner.LocalIdx : 0);
        }

        // ---- build

        /// Builds the whole view for `raid` (drops the old one first). Nothing is built unless the raid is a Convoy with a truck.
        public void Bind(Raid raid)
        {
            Clear(); bound = raid; progress = 0f; progStop = -1; liftActive = false; lastLifts = 0;
            if (hud != null) hud.Reset();
            if (!Active(raid)) return;
            world = new GameObject("convoy world").transform; world.SetParent(transform, false);
            guides = new GameObject("convoy guides").transform; guides.SetParent(world, false);
            BuildTruck(raid); BuildRoute(raid); BuildStops(raid); BuildBarricade(raid); BuildExit(raid);
            Built = true;
        }

        void Clear()
        {
            Built = false; truckPlaced = false;
            if (world != null) { Kill(world.gameObject); world = null; }
            foreach (var m in owned) Kill(m); owned.Clear();
            foreach (var m in ownedMeshes) Kill(m); ownedMeshes.Clear();
            foreach (var m in mats.Values) Kill(m); mats.Clear();
            foreach (var g in rigs) { foreach (var s in g.Rings) if (s != null) s.Destroy(); }
            rigs.Clear(); guides = null; truck = lampT = stacks = wall = wallBar = null; lampR = null; nearRing = null; truckBeam = null; pips = null; pipR = null; routeMesh = null; routeCols = null; dashMid = null;
            dashCount = 0; dashDone = -1; dashHi = 0; wallRoot = null; exitRing = null; exitBeam = null; routeEnd = 0f;
        }

        static void Kill(Object o) { if (o == null) return; if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }

        Material Mat(Color c, bool glow = false)
        {
            long key = ((long)Mathf.RoundToInt(c.r * 255) << 24) | ((long)Mathf.RoundToInt(c.g * 255) << 16) | ((long)Mathf.RoundToInt(c.b * 255) << 8) | (long)Mathf.RoundToInt(c.a * 255);
            if (glow) key |= 1L << 40;
            if (mats.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(glow ? PInk.Glow(c, 1.6f) : PInk.Mat(c)); m.name = "convoy " + (glow ? "glow " : "") + ColorUtility.ToHtmlStringRGB(c);
            mats[key] = m; return m;
        }

        // A stand-in box: centre `pos`, size, turned to `rot`.
        Transform Box(Transform parent, string name, Vector3 pos, Vector3 size, Material m, Quaternion? rot = null, PrimitiveType type = PrimitiveType.Cube)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)); go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localScale = size; if (rot.HasValue) go.transform.localRotation = rot.Value;
            go.GetComponent<MeshFilter>().sharedMesh = PrimitiveMeshes.Get(type);
            var mr = go.GetComponent<MeshRenderer>(); mr.sharedMaterial = m; mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
            return go.transform;
        }

        GroundShape Ring(Transform parent, string name, float w = ConvoyLook.RingW)
        {
            var s = GroundShape.Make(parent, name); s.Line.widthMultiplier = w; s.Line.numCapVertices = 0; return s;
        }

        LineRenderer Beam(Transform parent, string name)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            var l = go.AddComponent<LineRenderer>(); var m = new Material(HlShaderRefs.Find("Sprites/Default")) { name = name }; owned.Add(m);
            l.sharedMaterial = m; l.useWorldSpace = true; l.positionCount = 2; l.widthMultiplier = ConvoyLook.BeamW; l.shadowCastingMode = ShadowCastingMode.Off; l.receiveShadows = false;
            return l;
        }

        void SetBeam(LineRenderer l, Vector3 foot, Color c, float a = 0.55f)
        {
            if (l == null) return;
            l.SetPosition(0, foot); l.SetPosition(1, foot + Vector3.up * ConvoyLook.BeamH);
            l.startColor = new Color(c.r, c.g, c.b, a); l.endColor = new Color(c.r, c.g, c.b, 0f);
        }

        Vector3 Ground(Raid r, float x, float z, float y) => new Vector3(x, r.FloorAt(x, z, 2f, y + 4f), z);
        Vector3 Ground(Raid r, int[] c) => Ground(r, c[0], c[2], c[1]);

        static float StopArc(Raid r, int i) { var s = r.Level.Mission.Stops[i]; return (r.Branch == 2 && i > 4) ? s.ArcB : s.Arc; }

        static Vector3 RouteDir(Raid r, float arc)
        {
            r.RoutePoint(arc, out float x0, out float z0); r.RoutePoint(arc + 2f, out float x1, out float z1);
            var d = new Vector3(x1 - x0, 0f, z1 - z0); if (d.sqrMagnitude < 1e-6f) { r.RoutePoint(arc - 2f, out x0, out z0); r.RoutePoint(arc, out x1, out z1); d = new Vector3(x1 - x0, 0f, z1 - z0); }
            return d.sqrMagnitude < 1e-6f ? Vector3.forward : d.normalized;
        }

        void BuildTruck(Raid r)
        {
            var body = Mat(ConvoyLook.Metal); var light = Mat(StatePalette.GunmetalLight); var bone = Mat(ConvoyLook.Bone); var dark = Mat(StatePalette.GunmetalDark);
            truck = new GameObject("truck").transform; truck.SetParent(world, false); truck.localScale = Vector3.one * ConvoyLook.TruckScale;   // lamp, stacks and the rest are children, so they scale too
            Box(truck, "bed", new Vector3(0f, 1.5f, -1.7f), new Vector3(4f, 1.6f, 5.8f), body);
            Box(truck, "bed rail l", new Vector3(-1.95f, 2.5f, -1.7f), new Vector3(0.2f, 0.6f, 5.8f), light);
            Box(truck, "bed rail r", new Vector3(1.95f, 2.5f, -1.7f), new Vector3(0.2f, 0.6f, 5.8f), light);
            Box(truck, "cab", new Vector3(0f, 1.9f, 3f), new Vector3(4f, 2.4f, 3f), body);
            Box(truck, "cab glass", new Vector3(0f, 2.5f, 4.52f), new Vector3(3f, 0.9f, 0.1f), dark);
            Box(truck, "stripe l", new Vector3(-2.02f, 1.5f, -1.7f), new Vector3(0.06f, 0.35f, 5.4f), bone);
            Box(truck, "stripe r", new Vector3(2.02f, 1.5f, -1.7f), new Vector3(0.06f, 0.35f, 5.4f), bone);
            foreach (float z in new[] { 3f, -0.5f, -3.5f })
                foreach (float x in new[] { -2.1f, 2.1f })
                    Box(truck, "wheel", new Vector3(x, 0.7f, z), new Vector3(0.5f, 0.7f, 1.4f), dark, Quaternion.Euler(0f, 0f, 90f), PrimitiveType.Cylinder);
            var lamp = Box(truck, "lamp", new Vector3(0f, 3.4f, 3f), new Vector3(1.4f, 0.5f, 1.4f), Mat(ConvoyLook.Bone, true)); lampT = lamp; lampR = lamp.GetComponent<Renderer>();
            stacks = new GameObject("plate stacks").transform; stacks.SetParent(truck, false);
            for (int i = 0; i < 3; i++) for (int h = 0; h < 3; h++)
                Box(stacks, "plate", new Vector3(0f, 2.55f + h * 0.38f, -3.6f + i * 1.9f), new Vector3(3.2f, 0.3f, 1.6f), h == 2 ? bone : light);
            stacks.gameObject.SetActive(false);
            pips = new Transform[3]; pipR = new Renderer[3];
            for (int i = 0; i < 3; i++) { pips[i] = Box(guides, "lift pip " + i, Vector3.zero, new Vector3(0.9f, 0.9f, 0.9f), Mat(ConvoyLook.Bone, true)); pipR[i] = pips[i].GetComponent<Renderer>(); pips[i].gameObject.SetActive(false); }
            nearRing = Ring(guides, "stay near ring", 0.6f); nearRing.Radius = r.Tune.ConvoyNearR;
            truckBeam = Beam(guides, "truck beam");
        }

        void BuildRoute(Raid r)
        {
            routeBranch = r.Branch;
            float end = r.DockArc; routeEnd = 0f;
            var vs = new List<Vector3>(); var ts = new List<int>(); var cs = new List<Color>(); var mids = new List<float>();
            for (float arc = 0f; arc + ConvoyLook.DashLen <= end + 0.01f; arc += ConvoyLook.DashEvery)
            {
                r.RoutePoint(arc, out float x0, out float z0); r.RoutePoint(arc + ConvoyLook.DashLen, out float x1, out float z1);
                var a = Ground(r, x0, z0, r.Truck.Y); var b = Ground(r, x1, z1, r.Truck.Y);
                var d = b - a; d.y = 0f; if (d.sqrMagnitude < 1e-6f) continue; d.Normalize();
                var side = new Vector3(d.z, 0f, -d.x) * (ConvoyLook.DashW * 0.5f); var up = Vector3.up * ConvoyLook.Lift;
                int k = vs.Count; vs.Add(a - side + up); vs.Add(a + side + up); vs.Add(b + side + up); vs.Add(b - side + up);
                ts.Add(k); ts.Add(k + 1); ts.Add(k + 2); ts.Add(k); ts.Add(k + 2); ts.Add(k + 3);
                for (int q = 0; q < 4; q++) cs.Add(Color.white);
                routeEnd = arc + ConvoyLook.DashLen; dashCount++; mids.Add(arc + ConvoyLook.DashLen * 0.5f);
            }
            routeMesh = new Mesh { name = "convoy route" }; ownedMeshes.Add(routeMesh);
            routeMesh.SetVertices(vs); routeMesh.SetTriangles(ts, 0); routeCols = cs.ToArray(); dashMid = mids.ToArray(); routeMesh.colors = routeCols; routeMesh.RecalculateBounds();
            var go = new GameObject("route", typeof(MeshFilter), typeof(MeshRenderer)); go.transform.SetParent(guides, false);
            go.GetComponent<MeshFilter>().sharedMesh = routeMesh;
            var mat = new Material(HlShaderRefs.Find("Sprites/Default")) { name = "convoy route" }; owned.Add(mat);
            var mr = go.GetComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
            dashDone = -1; dashHi = 0; PaintRoute(r.Truck.Arc, r.Truck.Rolling, Time.time, FeelSettings.Reduced);
        }

        // Dashes behind the truck go grey; the next GhostAhead metres are the cyan ghost path with a pulse running forward (steady and faint while the truck is stopped, or reduced
        // motion); the rest stay bone. A frame touches only the ghost window plus the dashes whose band changed, and allocates nothing.
        void PaintRoute(float arc, bool rolling, float clock, bool reduced)
        {
            if (routeCols == null) return;
            int done = Mathf.Clamp(Mathf.FloorToInt(arc / ConvoyLook.DashEvery), 0, dashCount);
            int hi = Mathf.Min(dashCount, done + GhostDashes);
            int lo, top;
            if (dashDone < 0) { lo = 0; top = dashCount; }
            else { lo = Mathf.Min(done, dashDone); top = Mathf.Max(hi, dashHi); }
            for (int i = lo; i < top; i++)
            {
                Color c;
                if (i < done) { c = ConvoyLook.Grey; c.a = ConvoyLook.DashAlpha; }
                else if (i < hi)
                {
                    c = ConvoyLook.Cyan;
                    if (!rolling) c.a = ConvoyLook.GhostStill;
                    else if (reduced) c.a = ConvoyLook.GhostAlpha * 0.85f;
                    else
                    {
                        float ph = clock * ConvoyLook.GhostHz - dashMid[i] / ConvoyLook.GhostPeriod;   // the crest moves toward larger arc: forward
                        float w = 0.5f + 0.5f * Mathf.Sin(ph * Mathf.PI * 2f);
                        c.a = Mathf.Lerp(ConvoyLook.GhostLow, ConvoyLook.GhostAlpha, w);
                    }
                }
                else { c = ConvoyLook.Bone; c.a = ConvoyLook.BoneAhead; }
                for (int q = 0; q < 4; q++) routeCols[i * 4 + q] = c;
            }
            dashDone = done; dashHi = hi;
            routeMesh.colors = routeCols;
        }

        void BuildStops(Raid r)
        {
            var M = r.Level.Mission; var T = r.Tune;
            var metal = Mat(ConvoyLook.Metal); var sodium = Mat(ConvoyLook.Sodium, true); var red = Mat(ConvoyLook.Red, true);
            for (int i = 0; i < M.Stops.Length; i++)
            {
                var st = M.Stops[i];
                var g = new Rig { Kind = st.Kind, Index = i, Root = new GameObject("stop " + i + " " + st.Kind) };
                g.Root.transform.SetParent(world, false);
                g.Guides = new GameObject("guides"); g.Guides.transform.SetParent(g.Root.transform, false);
                var gt = g.Guides.transform;
                var rings = new List<GroundShape>(); var radii = new List<float>(); var ctl = new List<int[]>(); var beams = new List<LineRenderer>();
                void AddRing(int[] c, float rad) { var s = Ring(gt, "ring " + rings.Count); s.Radius = rad; var at = Ground(r, c); at.y += ConvoyLook.Lift; s.C = at; s.SetRing(at, rad, 0f); rings.Add(s); radii.Add(rad); ctl.Add(c); beams.Add(Beam(gt, "beam " + beams.Count)); }
                switch (st.Kind)
                {
                    case StopKind.Capture: AddRing(st.Controls[0], T.CaptureR); break;
                    case StopKind.CraneGate: case StopKind.QuayGate:
                        {
                            var c = st.Controls[0]; AddRing(c, T.ConsoleR);
                            var at = Ground(r, c);
                            Box(g.Root.transform, "console", at + Vector3.up * 1.2f, new Vector3(0.8f, 2.4f, 0.8f), metal); Box(g.Root.transform, "console cap", at + Vector3.up * 2.6f, new Vector3(1.1f, 0.4f, 1.1f), sodium);
                            float arc = StopArc(r, i) + ConvoyLook.GateBarAhead; r.RoutePoint(arc, out float bx, out float bz); var dir = RouteDir(r, arc);
                            var bp = Ground(r, bx, bz, r.Truck.Y);
                            g.Bar = Box(g.Root.transform, "gate bar", bp + Vector3.up * ConvoyLook.GateBarH * 0.5f, new Vector3(ConvoyLook.GateBarW, ConvoyLook.GateBarH, 0.8f), red, Quaternion.LookRotation(dir));
                            if (st.Kind == StopKind.CraneGate)
                            {
                                var h = M.CraneHook; var gy = r.FloorAt(h[0], h[2], 2f, h[1]);
                                g.HookY0 = h[1]; g.HookY1 = gy + 1.4f;
                                g.Hook = Box(g.Root.transform, "crane hook", new Vector3(h[0], h[1], h[2]), new Vector3(2f, 1.2f, 2f), sodium);
                            }
                            break;
                        }
                    case StopKind.RailCrossing:
                        {
                            AddRing(st.Controls[0], T.ControlR); var at = Ground(r, st.Controls[0]);
                            Box(g.Root.transform, "signal box", at + Vector3.up * 1.3f, new Vector3(1.2f, 2.6f, 1.2f), metal); Box(g.Root.transform, "signal lamp", at + Vector3.up * 2.9f, new Vector3(0.8f, 0.5f, 0.8f), sodium);
                            var t = M.Train; float len = DistrictProfile.Foundry.TrainLen;
                            g.Train = Box(g.Root.transform, "train", new Vector3(t[0], r.FloorAt(t[0], t[2], 2f, t[1]) + 2.4f, t[2]), new Vector3(6f, 4.4f, len), metal);
                            Box(g.Train, "train stripe", new Vector3(0f, 0.2f, 0f), new Vector3(1.02f, 0.08f, 1.01f), Mat(StatePalette.HazardLight));
                            g.TrainZ0 = g.Train.position.z;
                            break;
                        }
                    case StopKind.Checkpoint:   // GDD-D180: checkpoint 2, one held ring (plain view; the juicer dresses it)
                        AddRing(st.Controls[0], st.ControlR != null && st.ControlR.Length > 0 && st.ControlR[0] > 0 ? st.ControlR[0] : T.ControlR);
                        break;
                    case StopKind.Fork:
                        for (int k = 0; k < 2 && k < st.Controls.Length; k++)
                        {
                            AddRing(st.Controls[k], (float)st.ControlR[k] > 0 ? st.ControlR[k] : T.ControlR);
                            var at = Ground(r, st.Controls[k]); at.y += ConvoyLook.Lift + 0.05f;
                            foreach (var line in ConvoyLook.Glyph(k == 0 ? 'A' : 'B'))
                            {
                                var lr = Beam(gt, "glyph " + (k == 0 ? 'A' : 'B')); lr.widthMultiplier = 0.4f; lr.positionCount = line.Length;
                                for (int p = 0; p < line.Length; p++) lr.SetPosition(p, at + new Vector3(line[p].x, 0f, line[p].y - 1f) * ConvoyLook.GlyphSize * 0.5f);
                                lr.startColor = lr.endColor = ConvoyLook.Bone;
                            }
                        }
                        break;
                    case StopKind.Refuel:
                        {
                            var pp = DistrictProfile.Foundry.PodPad; var at = Ground(r, pp.CX, pp.CZ, r.Truck.Y);
                            g.Pump = Box(g.Root.transform, "pump", at + Vector3.up * 1.2f, new Vector3(1.6f, 2.4f, 1.6f), sodium);
                            Box(g.Pump, "pump base", new Vector3(0f, -0.55f, 0f), new Vector3(1.4f, 0.2f, 1.4f), metal);
                            break;
                        }
                    case StopKind.SlagSpill:
                        {
                            var v = M.Valves; g.Valves = new Transform[v.Length];
                            for (int k = 0; k < v.Length; k++) { var at = Ground(r, v[k][0], v[k][2], r.Truck.Y); g.Valves[k] = Box(g.Root.transform, "valve " + k, at + Vector3.up * 1.4f, new Vector3(0.8f, 2.8f, 0.8f), red); }
                            float a0 = StopArc(r, i); r.RoutePoint(a0, out float x0, out float z0); r.RoutePoint(a0 + T.SpillLen, out float x1, out float z1);
                            var pa = Ground(r, x0, z0, r.Truck.Y); var pb = Ground(r, x1, z1, r.Truck.Y);
                            var d = pb - pa; d.y = 0f; float L = Mathf.Max(1f, d.magnitude); d = d.sqrMagnitude > 1e-6f ? d / L : Vector3.forward;
                            g.SlabA = pa; g.SlabDir = d;
                            var q = Quaternion.LookRotation(d);
                            g.Slab = Box(g.Root.transform, "slag", (pa + pb) * 0.5f + Vector3.up * 0.12f, new Vector3(ConvoyLook.SlabW, 0.2f, T.SpillLen), Mat(ConvoyLook.Sodium), q);
                            g.Crust = Box(g.Root.transform, "crust", pa + Vector3.up * 0.3f, new Vector3(ConvoyLook.SlabW, 0.25f, 0.1f), Mat(ConvoyLook.Grey), q);
                            break;
                        }
                }
                g.Rings = rings.ToArray(); g.R = radii.ToArray(); g.Ctl = ctl.ToArray(); g.Beams = beams.ToArray();
                g.Root.SetActive(false);
                rigs.Add(g);
            }
        }

        void BuildBarricade(Raid r)
        {
            var b = r.Level.Mission.Barricade; if (b == null) return;
            wallRoot = new GameObject("barricade"); wallRoot.transform.SetParent(world, false); wall = wallRoot.transform;
            var dir = RouteDir(r, r.Level.Mission.BarricadeArc); var side = new Vector3(dir.z, 0f, -dir.x); wallSide = side;
            var q = Quaternion.LookRotation(dir); var at = Ground(r, b[0], b[2], b[1]);
            var haz = Mat(StatePalette.HazardLight); var ink = Mat(StatePalette.Ink);
            for (int i = 0; i < 7; i++) Box(wall, "wall " + i, at + side * ((i - 3) * 2f) + Vector3.up * 1.5f, new Vector3(2f, 3f, 1.2f), i % 2 == 0 ? haz : ink, q);
            var track = Box(wall, "hp track", at + Vector3.up * 3.6f, new Vector3(8f, 0.5f, 0.3f), Mat(ConvoyLook.Metal), q);
            wallBar = Box(wall, "hp bar", at + Vector3.up * 3.6f, new Vector3(8f, 0.4f, 0.4f), Mat(ConvoyLook.Red, true), q);
            wallBar.position = at + Vector3.up * 3.6f;
            wallRoot.SetActive(r.BarOn);
        }

        void BuildExit(Raid r)
        {
            exitRing = Ring(guides, "exit ring", 0.8f); exitRing.Radius = r.Tune.ExitR; exitBeam = Beam(guides, "exit beam");
            exitRing.Go.SetActive(false); exitBeam.gameObject.SetActive(false);
        }

        // ---- events

        /// A sim event. The view reads state every frame; the events say what state cannot (a share, a hook falling, a train shunted, a rebuild after the fork).
        public void OnSim(in HlEvent e, Raid raid)
        {
            if (raid != bound) Bind(raid);
            if (hud != null) hud.OnSim(e, raid);
            if (!Built) return;
            switch (e.Type)
            {
                case HlEv.StopStart: progress = 0f; progStop = e.A; liftActive = false; break;
                case HlEv.StopDone: progress = 0f; progStop = -1; liftActive = false; foreach (var g in rigs) if (g.Index == e.A) { g.Done = true; if (g.Bar != null) g.Bar.gameObject.SetActive(false); } break;
                case HlEv.StopProgress: progress = e.V; progStop = e.A; break;
                case HlEv.DockProgress: progress = e.V; break;
                case HlEv.BranchLocked: Bind(raid); break;
                case HlEv.BarricadeDown: if (wallRoot != null) wallRoot.SetActive(false); break;
                case HlEv.CraneHookDown: foreach (var g in rigs) if (g.Hook != null) g.HookT = 0f; break;
                case HlEv.TrainShunt: foreach (var g in rigs) if (g.Train != null) g.TrainT = 0f; break;
                case HlEv.LiftStart: liftActive = true; break;
                case HlEv.ValveBroken: foreach (var g in rigs) if (g.Kind == StopKind.SlagSpill && e.A >= 0 && e.A < g.Valves.Length) g.Valves[e.A].gameObject.SetActive(false); break;
            }
        }

        // ---- per frame

        /// One frame: the truck, the lamp and its ring, the route's ghost path, the stop being worked, the barricade's bar, the exit. No allocation but the ring lines.
        public void Tick(float dt, Raid raid, int local)
        {
            if (raid != bound) Bind(raid);
            bool show = !HlPhoto.On && raid != null && raid.State == RaidState.Playing && (runner == null || (!runner.CameraFree && (runner.Hud == null || runner.Hud.StreetShown)));
            if (hud != null) hud.Tick(dt, raid, local, show && Built, runner != null ? runner.Cam : null);
            if (!Built || !Active(raid)) return;
            bool guide = !HlPhoto.On;   // photo mode: the guides go, the truck, the stop props and the barricade stay
            if (guides.gameObject.activeSelf != guide) guides.gameObject.SetActive(guide);
            foreach (var g in rigs) if (g.Guides.activeSelf != guide) g.Guides.SetActive(guide);
            var r = raid; var T = r.Tune; var t = r.Truck; bool reduced = FeelSettings.Reduced;
            Mech lm = local >= 0 && local < r.Mechs.Count && !r.Mechs[local].Dead ? r.Mechs[local] : null;
            float clock = Time.time;

            // the truck
            var target = new Vector3(t.X, t.Y, t.Z);
            if (!truckPlaced) { truck.position = target; truckPlaced = true; } else truck.position = Vector3.Lerp(truck.position, target, 1f - Mathf.Exp(-24f * Mathf.Max(0f, dt)));
            var face = new Vector3(t.Dx, 0f, t.Dz); if (face.sqrMagnitude > 1e-6f) truck.rotation = Quaternion.LookRotation(face.normalized);
            stacks.gameObject.SetActive(t.Loaded);
            var lamp = t.Alive ? ConvoyLook.Lamp(t.Rolling, t.Why) : ConvoyLook.Grey;
            lampR.sharedMaterial = Mat(lamp, true); LampColour = lamp;
            // progress of the stop the truck ring shows: lifts, refuel, unloading
            int cur = r.CurStop; var curKind = cur >= 0 ? r.Level.Mission.Stops[cur].Kind : StopKind.Depot;
            float prog = cur >= 0 && progStop == cur ? progress : 0f; if (cur >= 0 && curKind == StopKind.Dock) prog = r.DockFill;
            bool truckProg = cur >= 0 && (curKind == StopKind.PlateStore || curKind == StopKind.Refuel || curKind == StopKind.Dock);
            bool inside = lm != null && Dist2(lm.X, lm.Z, t.X, t.Z) <= T.ConvoyNearR * T.ConvoyNearR;
            var rc = new Vector3(t.X, t.Y + ConvoyLook.Lift + 0.05f, t.Z); nearRing.C = rc;
            float fillR = truckProg ? T.ConvoyNearR * Mathf.Clamp01(prog) : inside ? T.ConvoyNearR : 0f;
            nearRing.SetRing(rc, T.ConvoyNearR, fillR);
            var lineC = lamp; lineC.a = 0.9f; var fillC = lamp; fillC.a = truckProg ? 0.3f : 0.12f;
            if (ConvoyLook.RingQuiet(t.Rolling, t.Why, cur >= 0, curKind)) { lineC.a = 0.3f; fillC.a = 0f; }
            nearRing.Colour(lineC, fillC);
            SetBeam(truckBeam, new Vector3(t.X, t.Y, t.Z), lamp, 0.35f);

            PaintRoute(t.Arc, t.Rolling, clock, reduced);
            UpdateStops(r, lm, clock, dt, reduced, prog, cur);
            UpdatePips(r, t);
            UpdateBarricade(r);

            // the exit ring
            bool exitOn = r.ExitLit;
            if (exitRing.Go.activeSelf != exitOn) { exitRing.Go.SetActive(exitOn); exitBeam.gameObject.SetActive(exitOn); }
            if (exitOn)
            {
                var at = Ground(r, r.ExitX, r.ExitZ, t.Y); var c = ConvoyLook.Cyan;
                bool inEx = lm != null && Dist2(lm.X, lm.Z, r.ExitX, r.ExitZ) <= T.ExitR * T.ExitR;
                exitRing.SetRing(at + Vector3.up * ConvoyLook.Lift, T.ExitR, inEx ? T.ExitR : 0f); exitRing.Colour(c, new Color(c.r, c.g, c.b, 0.18f)); SetBeam(exitBeam, at, c, 0.7f);
            }
        }

        static float Dist2(float x0, float z0, float x1, float z1) { float dx = x0 - x1, dz = z0 - z1; return dx * dx + dz * dz; }

        void UpdateStops(Raid r, Mech lm, float clock, float dt, bool reduced, float prog, int cur)
        {
            var T = r.Tune;
            foreach (var g in rigs)
            {
                bool live = g.Index == cur;
                bool preview = !live && cur < 0 && g.Index == r.NextStop && g.Index != 0;
                bool slide = g.Train != null && g.TrainT >= 0f && g.TrainT < ConvoyLook.TrainSeconds;
                bool want = live || preview || slide;
                if (g.Root.activeSelf != want) g.Root.SetActive(want);
                if (!want) continue;

                // the train slides off along the spur once the signal box has been held
                if (g.Train != null && g.TrainT >= 0f)
                {
                    g.TrainT += dt; float k = Mathf.Clamp01(g.TrainT / ConvoyLook.TrainSeconds);
                    var p = g.Train.position; p.z = g.TrainZ0 + ConvoyLook.TrainSlide * k * k * (3f - 2f * k); g.Train.position = p;
                    if (g.TrainT >= ConvoyLook.TrainSeconds) g.Train.gameObject.SetActive(false);
                }
                if (g.Hook != null && g.HookT >= 0f && g.HookT < 1.2f)
                {
                    g.HookT += dt; var p = g.Hook.position; p.y = Mathf.Lerp(g.HookY0, g.HookY1, Mathf.Clamp01(g.HookT / 1.2f)); g.Hook.position = p;
                }
                if (g.Kind == StopKind.SlagSpill)
                {
                    for (int v = 0; v < g.Valves.Length && r.ValveHp != null && v < r.ValveHp.Length; v++) { bool up = r.ValveHp[v] > 0f && live; if (g.Valves[v].gameObject.activeSelf != up) g.Valves[v].gameObject.SetActive(up); }
                    float cm = Mathf.Clamp(r.CrustMoved, 0.1f, T.SpillLen);
                    g.Crust.localScale = new Vector3(ConvoyLook.SlabW, 0.25f, cm); g.Crust.position = g.SlabA + g.SlabDir * (cm * 0.5f) + Vector3.up * 0.3f;
                    g.Crust.gameObject.SetActive(live && r.CrustMoved > 0.05f);
                }
                if (g.Bar != null) g.Bar.gameObject.SetActive(!g.Done && r.NextStop <= g.Index);

                // rings and beacons
                bool contested = live && r.StopWhy == 3, shut = live && r.StopWhy == 5;
                for (int i = 0; i < g.Rings.Length; i++)
                {
                    var s = g.Rings[i]; var c = g.Ctl[i];
                    bool in_ = lm != null && Dist2(lm.X, lm.Z, c[0], c[2]) <= g.R[i] * g.R[i];
                    float share = live && !(g.Kind == StopKind.PlateStore || g.Kind == StopKind.Refuel || g.Kind == StopKind.Dock) ? prog : 0f;
                    if (live && g.Kind == StopKind.Fork) share = in_ ? Mathf.Clamp01(r.StopT / T.BranchHold) : 0f;
                    Color col;
                    if (!live) col = ConvoyLook.Bone;
                    else if (g.Kind == StopKind.CraneGate || g.Kind == StopKind.QuayGate) col = shut ? ConvoyLook.Red : (in_ || share > 0f) ? ConvoyLook.Cyan : ConvoyLook.Sodium;
                    else col = contested ? ConvoyLook.Red : (in_ || share > 0f) ? ConvoyLook.Cyan : ConvoyLook.Bone;
                    var at = s.C; float fr = g.R[i] * Mathf.Clamp01(share);
                    s.SetRing(at, g.R[i], fr);
                    float a = live ? (reduced ? 0.95f : 0.7f + 0.3f * Mathf.Sin(clock * Mathf.PI * 2f * 1.5f)) : 0.6f;
                    s.Colour(new Color(col.r, col.g, col.b, in_ ? 1f : a), new Color(col.r, col.g, col.b, 0.3f));
                    SetBeam(g.Beams[i], new Vector3(at.x, at.y - ConvoyLook.Lift, at.z), col, live ? 0.55f : 0.3f);
                }
            }
        }

        void UpdatePips(Raid r, ConvoyTruck t)
        {
            bool on = r.CurStop >= 0 && r.Level.Mission.Stops[r.CurStop].Kind == StopKind.PlateStore;
            if (liftActive && r.Lifts > lastLifts) liftActive = false;   // a finished lift ends its cyan until the next LiftStart
            lastLifts = r.Lifts;
            for (int i = 0; i < pips.Length; i++)
            {
                if (pips[i].gameObject.activeSelf != on) pips[i].gameObject.SetActive(on);
                if (!on) continue;
                pips[i].position = new Vector3(t.X + (i - 1) * 1.8f, t.Y + 6.5f, t.Z);
                var col = i < r.Lifts ? ConvoyLook.Grey : (i == r.Lifts && liftActive) ? ConvoyLook.Cyan : ConvoyLook.Bone;
                pipR[i].sharedMaterial = Mat(col, i >= r.Lifts);
            }
        }

        void UpdateBarricade(Raid r)
        {
            if (wallRoot == null) return;
            if (wallRoot.activeSelf != r.BarOn) wallRoot.SetActive(r.BarOn);
            if (!r.BarOn || wallBar == null) return;
            float share = Mathf.Clamp01(r.BarHp / Mathf.Max(1f, r.BarricadeMax));   // the solo wall is smaller (RaidConvoy.SoloBarricadeScale): its bar starts full
            var s = wallBar.localScale; s.x = Mathf.Max(0.05f, 8f * share); wallBar.localScale = s;
        }
    }
}
