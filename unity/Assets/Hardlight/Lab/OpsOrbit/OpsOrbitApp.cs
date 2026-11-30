using System;
using System.Collections.Generic;
using Hardlight.Runtime;
using Hardlight.Runtime.Ui;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.UI;
using PInk = Hardlight.InkKit.Ink;

namespace Hardlight.Lab
{
    // The Orbital Dive ops prototype (kr0 2026-11-23; HTML prototype https://claude.ai/artifact/MnvFUZuTpdUXAk6kUFk7c1). A look-only lab scene,
    // nothing in the campaign reads it: the city-planet in the Netsight hologram look, DIVE IN zooms the camera onto the Foundry Belt, the
    // district stands up at an angle with the op's route on its streets, each step shows what it is and a generic hologram loop of how its
    // mission type plays, DEPLOY rushes the camera to the insertion and fades to black, then the existing drop splash art. Keys: Enter dive or
    // deploy, 1 to 5 pick a step, Esc back, R restart. Hardlight > Play Ops Orbit opens it.
    public sealed class OpsOrbitApp : MonoBehaviour
    {
        public enum Phase { Orbit, Diving, District, Deploying, Black, Splash }
        public Phase Now { get; private set; } = Phase.Orbit;
        public int Selected { get; private set; }
        public int Done { get; private set; }

        // ---- the data (prototype copy; the lore writer owns the words)
        sealed class Step { public string Kind, Title, Desc, Waits, Job; public Vector3 Pos; public bool Unknown => Kind == "?"; public bool Uplink => Kind == "UPLINK"; }
        static readonly Step[] Steps =
        {
            new Step { Kind = "CONVOY", Title = "CONVOY", Desc = "Start the truck's shield, then get the mech cores to the dock before the State's IMPOUND clock runs out.", Waits = "On the way: clampers, roadblocks, State turrets you can hack.", Job = "Get the truck of mech cores to the dock before the State impounds it." },
            new Step { Kind = "?", Title = "UNKNOWN STOP", Desc = "A Chapel, the Night Bazaar or the Defector. You only find out when you get there.", Waits = "Repair, a vow, a deal or exotic goods, depending on what it turns out to be.", Job = "An Unknown stop." },
            new Step { Kind = "SABOTAGE", Title = "SABOTAGE", Desc = "Plant charges at the guarded sites round the furnaces and blow the power plant.", Waits = "Garrisons at every site. The furnace draft makes your mech run hot.", Job = "Plant charges at the guarded sites and blow the power plant." },
            new Step { Kind = "?", Title = "UNKNOWN STOP", Desc = "Another stop, revealed on arrival. A run never shows the same type twice.", Waits = "The last chance to repair before the Uplink.", Job = "An Unknown stop." },
            new Step { Kind = "UPLINK", Title = "TAKE THE UPLINK", Desc = "Hack the Foundry's Uplink and hold the ground round it until it flips to the Krew.", Waits = "A sniper team waits at the Uplink.", Job = "Hack the Uplink and hold it until it flips to the Krew." },
        };
        const string DistrictName = "FOUNDRY BELT", Slug = "STRIKE AT THE HEART OF THE STATE'S WAR MACHINE.";
        const string Lore = "[Draft lore line] The furnace belt that feeds the Ministry: smelters, slag channels and the mega-factory that builds every State machine, under rain that never stops.";

        // ---- palette (Netsight: cyan lines on dark teal, cream ink cards, pink Krew, amber next, red State)
        static readonly Color Cyan = PInk.Hex("7fe6f5"), Teal = PInk.Hex("072630"), Cream = PInk.Hex("fbf6ea"), Ink = PInk.Hex("1b1b24"),
            Amber = PInk.Hex("f5b83d"), StateRed = PInk.Hex("e5332a"), Pink = PInk.Pink, InkSoft = PInk.Hex("3a3a46"), Blue = PInk.Hex("0e6f82");

        // ---- world layout
        const float R = 50f;                                           // planet radius
        static readonly Vector3 DistrictOrigin = new Vector3(2000f, 0f, 0f);
        const float Cell = 24f;
        static readonly Vector2[] RouteM = { new Vector2(223, 223), new Vector2(206, 168), new Vector2(154, 154), new Vector2(144, 101), new Vector2(91, 86), new Vector2(43, 36) };
        struct Marker { public string Name, Word; public Vector3 Dir; public Color C; public bool Next; }
        Marker[] markers;

        Camera cam; Material net, netPlanet;
        Transform foundryMarker;
        readonly List<Transform> nodes = new List<Transform>();
        readonly List<Renderer> nodeRings = new List<Renderer>();
        Vector3 insertion;

        // camera tween
        Vector3 fromPos, toPos; Quaternion fromRot, toRot; float fromFov, toFov, tweenT, tweenLen; Action tweenDone;
        Vector3 orbitPos = new Vector3(0f, 30f, -128f); Quaternion orbitRot; const float OrbitFov = 42f;
        Vector3 districtPos; Quaternion districtRot; const float DistrictFov = 36f;

        // UI
        RectTransform orbitUi, districtUi, splashUi; Image flash, black;
        Text stepHead, stepTitle, stepDesc, stepWaits, splashStep, splashTitle, splashJob; Button deployButton;
        readonly List<Text> labels = new List<Text>(); readonly List<Transform> labelAnchors = new List<Transform>();
        RectTransform holo; readonly List<Image> holoParts = new List<Image>(); string holoKind;
        RectTransform canvasRt;

        void Start()
        {
            Application.targetFrameRate = 60;
            var sh = HlShaderRefs.Find("Hardlight/Netsight");
            net = new Material(sh); net.SetFloat("_Scan", 0.25f);
            netPlanet = new Material(sh); netPlanet.SetFloat("_GridTop", -1e6f); netPlanet.SetFloat("_LinePx", 1.0f);
            BuildCamera(); BuildPlanet(); BuildDistrict(); BuildUi();
            GoOrbit(true);
        }

        // ---------------------------------------------------------------- world

        void BuildCamera()
        {
            var go = new GameObject("Camera"); cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Teal; cam.nearClipPlane = 0.3f; cam.farClipPlane = 4000f;
            orbitRot = Quaternion.LookRotation(new Vector3(0f, 12f, 0f) - orbitPos);
            if (FindFirstObjectByType<EventSystem>() == null) { var es = new GameObject("EventSystem"); es.AddComponent<EventSystem>(); es.AddComponent<InputSystemUIInputModule>(); }
        }

        static Vector3 Dir(float latDeg, float lonDeg)
        {
            float la = latDeg * Mathf.Deg2Rad, lo = lonDeg * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(la) * Mathf.Sin(lo), Mathf.Sin(la), -Mathf.Cos(la) * Mathf.Cos(lo));
        }

        void BuildPlanet()
        {
            var root = new GameObject("Planet").transform;
            var m = new MeshBuilder();
            const int nLat = 40, nLon = 80;
            for (int i = 0; i < nLat; i++)
                for (int j = 0; j < nLon; j++)
                {
                    float a0 = -90f + 180f * i / nLat, a1 = -90f + 180f * (i + 1) / nLat, b0 = 360f * j / nLon, b1 = 360f * (j + 1) / nLon;
                    Vector3 p00 = Dir(a0, b0) * R, p01 = Dir(a0, b1) * R, p11 = Dir(a1, b1) * R, p10 = Dir(a1, b0) * R;
                    m.Quad(p00, p01, p11, p10, ((p00 + p11) * 0.5f).normalized);
                }
            var rnd = new System.Random(7);
            for (int k = 0; k < 2600; k++)
            {
                var d = new Vector3((float)Gauss(rnd), (float)Gauss(rnd), (float)Gauss(rnd)).normalized;
                if (d.z > 0.35f) continue;   // the far side stays bare; nobody sees it
                float w = 0.5f + (float)rnd.NextDouble() * 1.1f, h = 0.3f + (float)Math.Pow(rnd.NextDouble(), 2) * 2.6f;
                var up = d; var right = Vector3.Cross(up, Vector3.up).normalized; if (right.sqrMagnitude < 0.1f) right = Vector3.right;
                var fwd = Vector3.Cross(right, up);
                m.Box(d * R + up * (h * 0.5f), right, up, fwd, new Vector3(w, h, w * (0.7f + 0.6f * (float)rnd.NextDouble())));
            }
            Mesh(root, "City", m, netPlanet);

            markers = new[]
            {
                new Marker { Name = "UNDERCITY", Word = "KREW-HELD", Dir = Dir(14f, -26f), C = Pink },
                new Marker { Name = "FOUNDRY BELT", Word = "NEXT", Dir = Dir(24f, -8f), C = Amber, Next = true },
                new Marker { Name = "MINISTRY CORE", Word = "LOCKED", Dir = Dir(30f, 9f), C = StateRed },
                new Marker { Name = "GLASS QUARTER", Word = "LOCKED", Dir = Dir(26f, 24f), C = StateRed },
            };
            foreach (var mk in markers)
            {
                var beacon = Prim(PrimitiveType.Cylinder, root, mk.Name, mk.Dir * (R + 2.4f), Quaternion.FromToRotation(Vector3.up, mk.Dir), new Vector3(0.5f, 2.4f, 0.5f), mk.C);
                var disc = Prim(PrimitiveType.Cylinder, root, mk.Name + " ring", mk.Dir * (R + 0.15f), Quaternion.FromToRotation(Vector3.up, mk.Dir), new Vector3(mk.Next ? 7f : 4.5f, 0.05f, mk.Next ? 7f : 4.5f), new Color(mk.C.r, mk.C.g, mk.C.b, 1f));
                if (mk.Next) { foundryMarker = beacon.transform; var col = beacon.GetComponent<Collider>(); if (col != null) ((CapsuleCollider)col).radius = 2.5f; }
                AddLabel(beacon.transform, mk.Name + "\n<size=18>" + mk.Word + "</size>", mk.Next ? Amber : Cream);
                _ = disc;
            }
        }

        static double Gauss(System.Random r) { double u = 1 - r.NextDouble(), v = r.NextDouble(); return Math.Sqrt(-2 * Math.Log(u)) * Math.Cos(2 * Math.PI * v); }

        void BuildDistrict()
        {
            var root = new GameObject("District").transform; root.position = DistrictOrigin;
            var m = new MeshBuilder();
            // the ground: a 10 x 10 lattice of street-block quads (the shader draws each quad's edge and its own ground grid)
            for (int x = 0; x < 10; x++) for (int z = 0; z < 10; z++)
                {
                    float x0 = x * Cell, z0 = z * Cell;
                    m.Quad(new Vector3(x0, 0, z0), new Vector3(x0, 0, z0 + Cell), new Vector3(x0 + Cell, 0, z0 + Cell), new Vector3(x0 + Cell, 0, z0), Vector3.up);
                }
            var rnd = new System.Random(11);
            for (int cx = 0; cx < 10; cx++) for (int cz = 0; cz < 10; cz++)
                {
                    var c = new Vector2(cx * Cell + Cell * 0.5f, cz * Cell + Cell * 0.5f);
                    if (RouteDistance(c) < 20f) continue;
                    double v = rnd.NextDouble(); if (v < 0.12) continue;
                    float w = 12f + (float)rnd.NextDouble() * 6f, d = 12f + (float)rnd.NextDouble() * 6f;
                    float h = 5f + (float)(v * v) * 36f + (cx + cz < 6 ? 10f : 0f);
                    m.Box(new Vector3(c.x, h * 0.5f, c.y), Vector3.right, Vector3.up, Vector3.forward, new Vector3(w, h, d));
                }
            Mesh(root, "Blocks", m, net);

            // the Uplink tower (red, the State's) and the route
            var up = RouteM[RouteM.Length - 1];
            Prim(PrimitiveType.Cube, root, "Uplink", root.position + new Vector3(up.x, 30f, up.y), Quaternion.identity, new Vector3(8f, 60f, 8f), StateRed);
            var lineGo = new GameObject("Route"); lineGo.transform.SetParent(root, false);
            var lr = lineGo.AddComponent<LineRenderer>(); lr.useWorldSpace = true; lr.positionCount = RouteM.Length;
            lr.widthMultiplier = 1.4f; lr.material = Unlit(Amber); lr.numCornerVertices = 2;
            for (int i = 0; i < RouteM.Length; i++) lr.SetPosition(i, root.position + new Vector3(RouteM[i].x, 0.6f, RouteM[i].y));

            insertion = root.position + new Vector3(RouteM[0].x, 0f, RouteM[0].y);
            var ins = Prim(PrimitiveType.Cylinder, root, "Insertion", insertion + Vector3.up * 0.8f, Quaternion.identity, new Vector3(6f, 0.6f, 6f), Pink);
            AddLabel(ins.transform, "INSERTION", Cream);
            for (int i = 0; i < Steps.Length; i++)
            {
                var s = Steps[i]; var p = RouteM[i + 1];
                s.Pos = root.position + new Vector3(p.x, s.Uplink ? 62f : 5f, p.y);
                var col = s.Uplink ? StateRed : s.Unknown ? Amber : Cream;
                var n = Prim(s.Uplink ? PrimitiveType.Cube : PrimitiveType.Sphere, root, "Step " + (i + 1), s.Pos, Quaternion.identity, Vector3.one * (s.Uplink ? 9f : 7f), col);
                n.AddComponent<StepTag>().Index = i;
                nodes.Add(n.transform);
                var ring = Prim(PrimitiveType.Cylinder, n.transform, "Ring", s.Pos - Vector3.up * (s.Uplink ? 4.6f : 4.4f), Quaternion.identity, new Vector3(1.9f, 0.02f, 1.9f), Pink);
                Destroy(ring.GetComponent<Collider>()); nodeRings.Add(ring.GetComponent<Renderer>());
                AddLabel(n.transform, (i + 1) + " · " + (s.Unknown ? "?" : s.Kind), Cream);
            }
            var centre = root.position + new Vector3(118f, 24f, 112f);
            districtPos = centre + new Vector3(262f, 270f, 262f);
            districtRot = Quaternion.LookRotation(centre - districtPos);
        }

        static float RouteDistance(Vector2 p)
        {
            float best = 1e9f;
            for (int i = 0; i < RouteM.Length - 1; i++)
            {
                Vector2 a = RouteM[i], b = RouteM[i + 1], ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                best = Mathf.Min(best, Vector2.Distance(p, a + ab * t));
            }
            return best;
        }

        sealed class StepTag : MonoBehaviour { public int Index; }

        static Material Unlit(Color c)
        {
            var m = new Material(HlShaderRefs.Find("Universal Render Pipeline/Unlit")); m.SetColor("_BaseColor", c); m.color = c; return m;
        }

        static GameObject Prim(PrimitiveType t, Transform parent, string name, Vector3 pos, Quaternion rot, Vector3 scale, Color c)
        {
            var go = GameObject.CreatePrimitive(t); go.name = name; go.transform.SetParent(parent, true);
            go.transform.SetPositionAndRotation(pos, rot); go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>(); r.sharedMaterial = Unlit(c); r.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        static void Mesh(Transform parent, string name, MeshBuilder b, Material mat)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = b.Build();
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off;
        }

        // Quads with their own 0..1 UVs, so the Netsight shader draws every quad's edge; winding is fixed from the outward normal.
        sealed class MeshBuilder
        {
            readonly List<Vector3> v = new List<Vector3>(); readonly List<Vector3> n = new List<Vector3>(); readonly List<Vector2> uv = new List<Vector2>(); readonly List<int> t = new List<int>();
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal)
            {
                int i = v.Count; v.Add(a); v.Add(b); v.Add(c); v.Add(d);
                for (int k = 0; k < 4; k++) n.Add(normal);
                uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(1, 0)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(0, 1));
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), normal) >= 0) { t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3); }
                else { t.Add(i); t.Add(i + 2); t.Add(i + 1); t.Add(i); t.Add(i + 3); t.Add(i + 2); }
            }
            public void Box(Vector3 c, Vector3 r, Vector3 u, Vector3 f, Vector3 size)
            {
                Vector3 hx = r * size.x * 0.5f, hy = u * size.y * 0.5f, hz = f * size.z * 0.5f;
                Quad(c + hy - hx - hz, c + hy + hx - hz, c + hy + hx + hz, c + hy - hx + hz, u);           // top
                Quad(c - hy + hx - hz, c - hy + hx + hz, c + hy + hx + hz, c + hy + hx - hz, r);           // +x
                Quad(c - hy - hx - hz, c + hy - hx - hz, c + hy - hx + hz, c - hy - hx + hz, -r);          // -x
                Quad(c - hy - hx + hz, c + hy - hx + hz, c + hy + hx + hz, c - hy + hx + hz, f);           // +z
                Quad(c - hy - hx - hz, c - hy + hx - hz, c + hy + hx - hz, c + hy - hx - hz, -f);          // -z
            }
            public Mesh Build()
            {
                var m = new Mesh { indexFormat = IndexFormat.UInt32 };
                m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateBounds();
                return m;
            }
        }

        // ---------------------------------------------------------------- UI

        void BuildUi()
        {
            var c = HlUi.Canvas("OpsOrbitUI", 40); canvasRt = (RectTransform)c.transform;
            var root = HlUi.Node(c.transform, "Root");
            var labelLayer = HlUi.Node(root, "Labels");
            foreach (var l in labels) l.transform.parent.SetParent(labelLayer, false);

            // orbit: the Netsight bar and the next-op card
            orbitUi = HlUi.Node(root, "Orbit");
            Card(orbitUi, new Vector2(0, 478), new Vector2(820, 64));
            HlUi.Label(orbitUi, "NETSIGHT", 34, Ink, new Vector2(-300, 478), new Vector2(200, 50), TextAnchor.MiddleLeft, true);
            Brand.Style(HlUi.Label(orbitUi, "", 22, Blue, new Vector2(-20, 478), new Vector2(380, 40), TextAnchor.MiddleLeft, true), Brand.WordmarkCaps + " · ONE CITY, ONE PLANET");
            HlUi.Label(orbitUi, "KREW SIGNAL 1/4", 20, Ink, new Vector2(300, 478), new Vector2(200, 40), TextAnchor.MiddleRight);
            Card(orbitUi, new Vector2(0, -430), new Vector2(760, 110));
            HlUi.Label(orbitUi, "NEXT · FOUNDRY BELT", 20, Blue, new Vector2(-130, -404), new Vector2(460, 30), TextAnchor.MiddleLeft);
            HlUi.Label(orbitUi, "STRIKE AT THE HEART OF THE STATE'S WAR MACHINE", 26, Ink, new Vector2(-130, -440), new Vector2(460, 60), TextAnchor.MiddleLeft, true);
            HlUi.Button(orbitUi, "DIVE IN", new Vector2(250, -430), new Vector2(200, 72), Pink, Dive, 34);

            // district: header and the step panel
            districtUi = HlUi.Node(root, "District");
            Card(districtUi, new Vector2(-280, 470), new Vector2(1300, 104));
            HlUi.Button(districtUi, "ORBIT", new Vector2(-860, 470), new Vector2(130, 52), HlUi.Paper, () => GoOrbit(false), 18, true);
            HlUi.Label(districtUi, DistrictName, 40, Ink, new Vector2(-620, 488), new Vector2(300, 50), TextAnchor.MiddleLeft, true);
            HlUi.Label(districtUi, Slug, 24, PInk.Hex("b0256a"), new Vector2(-50, 488), new Vector2(800, 40), TextAnchor.MiddleLeft, true);
            HlUi.Label(districtUi, Lore, 17, InkSoft, new Vector2(-230, 446), new Vector2(960, 36), TextAnchor.MiddleLeft);
            Card(districtUi, new Vector2(700, -30), new Vector2(460, 900));
            stepHead = HlUi.Label(districtUi, "", 19, Blue, new Vector2(700, 390), new Vector2(410, 30), TextAnchor.MiddleLeft);
            stepTitle = HlUi.Label(districtUi, "", 44, Ink, new Vector2(700, 345), new Vector2(410, 56), TextAnchor.MiddleLeft, true);
            stepDesc = HlUi.Label(districtUi, "", 19, Ink, new Vector2(700, 268), new Vector2(410, 100), TextAnchor.UpperLeft);
            holo = HlUi.Img(districtUi, "Holo", HlUi.Panel, PInk.Hex("0e3a46"), new Vector2(700, 90), new Vector2(410, 240), new Vector2(0.5f, 0.5f)).rectTransform;
            holo.gameObject.AddComponent<RectMask2D>();
            stepWaits = HlUi.Label(districtUi, "", 18, InkSoft, new Vector2(700, -80), new Vector2(410, 60), TextAnchor.UpperLeft);
            HlUi.Label(districtUi, "Lose a mission and the op starts again. Win step 5: UPLINK TAKEN.", 16, InkSoft, new Vector2(700, -300), new Vector2(410, 44), TextAnchor.UpperLeft);
            deployButton = HlUi.Button(districtUi, "DEPLOY", new Vector2(700, -390), new Vector2(410, 96), Pink, Deploy, 40);
            HlUi.Label(districtUi, "CLICK A STEP · 1-5 · ENTER DEPLOY", 18, Cream, new Vector2(-280, -500), new Vector2(700, 30), TextAnchor.MiddleCenter, false, 1.5f);

            // splash: the existing drop splash art, with the drop panel over it
            splashUi = HlUi.Node(root, "Splash");
            var art = new GameObject("Art", typeof(RectTransform), typeof(RawImage)); art.transform.SetParent(splashUi, false);
            var at = (RectTransform)art.transform; at.anchorMin = Vector2.zero; at.anchorMax = Vector2.one; at.offsetMin = at.offsetMax = Vector2.zero;
            art.GetComponent<RawImage>().texture = Resources.Load<Texture2D>("Ui/Splash/smelter-row");
            Card(splashUi, new Vector2(-640, -360), new Vector2(560, 250));
            splashStep = HlUi.Label(splashUi, "", 20, Blue, new Vector2(-640, -262), new Vector2(500, 30), TextAnchor.MiddleLeft);
            HlUi.Label(splashUi, DistrictName, 52, Ink, new Vector2(-640, -305), new Vector2(500, 60), TextAnchor.MiddleLeft, true);
            splashTitle = HlUi.Label(splashUi, "", 28, PInk.Hex("b0256a"), new Vector2(-640, -350), new Vector2(500, 36), TextAnchor.MiddleLeft, true);
            splashJob = HlUi.Label(splashUi, "", 18, Ink, new Vector2(-640, -392), new Vector2(500, 50), TextAnchor.UpperLeft);
            HlUi.Button(splashUi, "DEMO: BACK TO THE DISTRICT", new Vector2(-760, -455), new Vector2(290, 44), HlUi.Paper, NextStep, 16, true);
            HlUi.Button(splashUi, "RESTART", new Vector2(-520, -455), new Vector2(160, 44), HlUi.Paper, Restart, 16, true);

            flash = HlUi.Img(root, "Flash", null, new Color(Cyan.r, Cyan.g, Cyan.b, 0f), Vector2.zero, new Vector2(4000, 3000), new Vector2(0.5f, 0.5f));
            black = HlUi.Img(root, "Black", null, new Color(0, 0, 0, 0), Vector2.zero, new Vector2(4000, 3000), new Vector2(0.5f, 0.5f));
            // the pink corner brackets of every Netsight screen
            foreach (var s in new[] { new Vector2(-1, 1), new Vector2(1, 1), new Vector2(-1, -1), new Vector2(1, -1) })
            {
                var p = new Vector2(s.x * 920, s.y * 500);
                HlUi.Img(root, "Bracket", null, Pink, p + new Vector2(-s.x * 16, 0), new Vector2(36, 6), new Vector2(0.5f, 0.5f));
                HlUi.Img(root, "Bracket", null, Pink, p + new Vector2(0, -s.y * 16), new Vector2(6, 36), new Vector2(0.5f, 0.5f));
            }
        }

        static void Card(Transform parent, Vector2 pos, Vector2 size)
        {
            HlUi.Img(parent, "Edge", HlUi.Panel, PInk.Hex("1b1b24"), pos, size + new Vector2(8, 8), new Vector2(0.5f, 0.5f));
            HlUi.Img(parent, "Card", HlUi.Panel, PInk.Hex("fbf6ea"), pos, size, new Vector2(0.5f, 0.5f));
        }

        void AddLabel(Transform anchor, string text, Color c)
        {
            var go = new GameObject("Label", typeof(RectTransform), typeof(Image));
            var bg = go.GetComponent<Image>(); bg.sprite = HlUi.Panel; bg.type = Image.Type.Sliced; bg.color = new Color(0.106f, 0.106f, 0.141f, 0.85f); bg.raycastTarget = false;
            var rt = (RectTransform)go.transform; rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f); rt.sizeDelta = new Vector2(220, 56);
            var t = HlUi.Label(rt, text, 22, c, Vector2.zero, new Vector2(210, 54), TextAnchor.MiddleCenter, true);
            labels.Add(t); labelAnchors.Add(anchor);
            if (canvasRt != null) go.transform.SetParent(canvasRt.Find("Root/Labels"), false);
            else go.transform.SetParent(transform, false);
        }

        // ---------------------------------------------------------------- flow

        void GoOrbit(bool instant)
        {
            Now = Phase.Orbit;
            if (instant) { cam.transform.SetPositionAndRotation(orbitPos, orbitRot); cam.fieldOfView = OrbitFov; }
            else Tween(orbitPos, orbitRot, OrbitFov, 0.8f, null);
            RefreshUi();
        }

        public void Dive()
        {
            if (Now != Phase.Orbit) return;
            Now = Phase.Diving; RefreshUi();
            var d = foundryMarker.position.normalized;
            var close = d * (R + 9f) + Vector3.Cross(d, Vector3.right).normalized * 1.5f;
            Tween(close, Quaternion.LookRotation(foundryMarker.position - close, Vector3.up), 24f, 1.0f, () =>
            {
                flashT = 0f;
                cam.transform.SetPositionAndRotation(districtPos + Vector3.up * 260f, Quaternion.Euler(89f, 225f, 0f));
                cam.fieldOfView = 50f;
                Tween(districtPos, districtRot, DistrictFov, 1.1f, () => { Now = Phase.District; Selected = Done; RefreshUi(); });
            });
        }

        public void Deploy()
        {
            if (Now != Phase.District) return;
            Now = Phase.Deploying; RefreshUi();
            var p = insertion + new Vector3(34f, 24f, 34f);
            Tween(p, Quaternion.LookRotation(insertion - p), 30f, 1.2f, () => { Now = Phase.Black; blackT = 0f; });
        }

        void NextStep()
        {
            Done = Done == 0 ? 2 : 4; Selected = Done;   // a won mission, then its stop: the next mission is lit
            black.color = new Color(0, 0, 0, 0);
            cam.transform.SetPositionAndRotation(districtPos, districtRot); cam.fieldOfView = DistrictFov;
            Now = Phase.District; RefreshUi();
        }

        void Restart() { Done = 0; Selected = 0; black.color = new Color(0, 0, 0, 0); GoOrbit(true); }

        public void Select(int i) { if (Now != Phase.District || i < 0 || i >= Steps.Length) return; Selected = i; RefreshUi(); }

        void Tween(Vector3 pos, Quaternion rot, float fov, float len, Action done)
        {
            fromPos = cam.transform.position; fromRot = cam.transform.rotation; fromFov = cam.fieldOfView;
            toPos = pos; toRot = rot; toFov = fov; tweenT = 0f; tweenLen = len; tweenDone = done;
        }

        void RefreshUi()
        {
            orbitUi.gameObject.SetActive(Now == Phase.Orbit);
            districtUi.gameObject.SetActive(Now == Phase.District);
            splashUi.gameObject.SetActive(Now == Phase.Splash);
            var s = Steps[Selected];
            stepHead.text = $"STEP {Selected + 1} OF 5 · CLICK A STEP ON THE MAP";
            stepTitle.text = s.Title; stepDesc.text = s.Desc; stepWaits.text = s.Waits;
            HlUi.SetText(deployButton, $"DEPLOY · STEP {Done + 1}");
            var d = Steps[Done];
            splashStep.text = $"ALERT 2 · STEP {Done + 1} OF 5"; splashTitle.text = d.Title; splashJob.text = d.Job;
            for (int i = 0; i < nodes.Count; i++)
            {
                nodes[i].localScale = Vector3.one * ((Steps[i].Uplink ? 9f : 7f) * (i == Selected ? 1.35f : 1f));
                nodeRings[i].enabled = i == Selected;
            }
            BuildHolo(s.Unknown ? "?" : s.Kind);
        }

        float flashT = 9f, blackT = 9f;

        void Update()
        {
            if (tweenLen > 0f)
            {
                tweenT += Time.deltaTime / tweenLen;
                float e = tweenT < 1f ? tweenT * tweenT * (3f - 2f * tweenT) : 1f;
                cam.transform.SetPositionAndRotation(Vector3.LerpUnclamped(fromPos, toPos, e), Quaternion.Slerp(fromRot, toRot, e));
                cam.fieldOfView = Mathf.Lerp(fromFov, toFov, e);
                if (tweenT >= 1f) { tweenLen = 0f; var d = tweenDone; tweenDone = null; d?.Invoke(); }
            }
            flashT += Time.deltaTime;
            flash.color = new Color(Cyan.r, Cyan.g, Cyan.b, flashT < 0.35f ? 0.9f * (1f - flashT / 0.35f) : 0f);
            if (Now == Phase.Black)
            {
                blackT += Time.deltaTime;
                black.color = new Color(0, 0, 0, Mathf.Clamp01(blackT / 0.6f));
                if (blackT > 1.0f) { Now = Phase.Splash; RefreshUi(); blackT = 0f; }
            }
            else if (Now == Phase.Splash && black.color.a > 0f)
                black.color = new Color(0, 0, 0, Mathf.Max(0f, black.color.a - Time.deltaTime / 0.6f));

            Keys(); Click(); PlaceLabels(); AnimateHolo(Time.time);
            if (foundryMarker != null) foundryMarker.localScale = new Vector3(0.5f, 2.4f, 0.5f) * (1f + 0.15f * Mathf.Sin(Time.time * 4f));
        }

        void Keys()
        {
            var k = Keyboard.current; if (k == null) return;
            if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame) { if (Now == Phase.Orbit) Dive(); else if (Now == Phase.District) Deploy(); }
            if (k.escapeKey.wasPressedThisFrame && Now == Phase.District) GoOrbit(false);
            if (k.rKey.wasPressedThisFrame) Restart();
            if (Now == Phase.Splash && k.spaceKey.wasPressedThisFrame) NextStep();
            for (int i = 0; i < Steps.Length; i++) if (k[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame) Select(i);
        }

        void Click()
        {
            var m = Mouse.current; if (m == null || !m.leftButton.wasPressedThisFrame) return;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
            if (!Physics.Raycast(cam.ScreenPointToRay(m.position.ReadValue()), out var hit, 5000f)) return;
            if (Now == Phase.Orbit && hit.transform == foundryMarker) Dive();
            var tag = hit.transform.GetComponent<StepTag>(); if (tag != null) Select(tag.Index);
        }

        void PlaceLabels()
        {
            bool orbit = Now == Phase.Orbit || Now == Phase.Diving, district = Now == Phase.District;
            for (int i = 0; i < labels.Count; i++)
            {
                var a = labelAnchors[i]; var rt = (RectTransform)labels[i].transform.parent;
                bool onPlanet = a.position.x < 1000f;
                bool show = (onPlanet ? Now == Phase.Orbit : district);
                var sp = cam.WorldToScreenPoint(a.position + (onPlanet ? a.up * 3.5f : Vector3.up * 8f));
                show &= sp.z > 0f;
                rt.gameObject.SetActive(show);
                if (!show) continue;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRt, sp, null, out var local);
                rt.anchoredPosition = local + new Vector2(0, 30);
                _ = orbit;
            }
        }

        // ---------------------------------------------------------------- the hologram loops (generic: how each mission type plays, any district)

        Image Part(Color c, Vector2 pos, Vector2 size, Sprite s = null)
        {
            var img = HlUi.Img(holo, "Part", s, c, pos, size, new Vector2(0.5f, 0.5f)); holoParts.Add(img); return img;
        }

        void BuildHolo(string kind)
        {
            if (kind == holoKind) return;
            holoKind = kind;
            foreach (Transform ch in holo) Destroy(ch.gameObject);
            holoParts.Clear(); qText = null;
            for (int x = -4; x <= 4; x++) Part(new Color(Cyan.r, Cyan.g, Cyan.b, 0.18f), new Vector2(x * 46, 0), new Vector2(2, 240));
            for (int y = -2; y <= 2; y++) Part(new Color(Cyan.r, Cyan.g, Cyan.b, 0.18f), new Vector2(0, y * 46), new Vector2(410, 2));
            string caption = kind == "CONVOY" ? "ESCORT THE TRUCK · BEAT THE IMPOUND CLOCK" : kind == "SABOTAGE" ? "PLANT A CHARGE AT EVERY GUARDED SITE"
                : kind == "UPLINK" ? "HACK IT, HOLD THE ZONE, BEAT WHAT COMES" : "A STOP YOU ONLY SEE ON ARRIVAL";
            HlUi.Label(holo, caption, 17, Cream, new Vector2(0, 100), new Vector2(390, 30), TextAnchor.MiddleLeft, true, 1.5f);
            if (kind == "CONVOY")
            {
                for (int i = 0; i < 12; i++) Part(Amber, new Vector2(-180 + i * 32, -30), new Vector2(18, 4));
                Part(new Color(Cyan.r, Cyan.g, Cyan.b, 0.3f), new Vector2(170, -30), new Vector2(44, 50));
                Part(Cyan, new Vector2(-160, -30), new Vector2(64, 34));                       // the truck
                Part(Pink, new Vector2(-150, -70), new Vector2(16, 16), HlUi.Fill);            // the mech beside it
                Part(StateRed, new Vector2(-40, 50), new Vector2(14, 14)); Part(StateRed, new Vector2(80, -90), new Vector2(14, 14));
            }
            else if (kind == "SABOTAGE")
            {
                foreach (var p in new[] { new Vector2(-130, 20), new Vector2(0, -50), new Vector2(130, 30) })
                { Part(new Color(Cyan.r, Cyan.g, Cyan.b, 0.3f), p, new Vector2(60, 60)); Part(Amber, p, new Vector2(16, 16), HlUi.Fill); }
                Part(Pink, new Vector2(-130, -40), new Vector2(16, 16), HlUi.Fill);
            }
            else if (kind == "UPLINK")
            {
                Part(new Color(Cyan.r, Cyan.g, Cyan.b, 0.8f), Vector2.zero, new Vector2(140, 140), HlUi.Ring);
                Part(StateRed, Vector2.zero, new Vector2(22, 80));
                Part(Pink, new Vector2(0, -10), new Vector2(14, 14), HlUi.Fill);
                Part(StateRed, new Vector2(-180, 60), new Vector2(14, 14)); Part(StateRed, new Vector2(180, -60), new Vector2(14, 14));
                Part(new Color(Cyan.r, Cyan.g, Cyan.b, 0.25f), new Vector2(0, -95), new Vector2(330, 10));
                Part(Cyan, new Vector2(-165, -95), new Vector2(0, 10));
            }
            else
            {
                Part(Amber, new Vector2(0, 0), new Vector2(110, 140));
                qText = HlUi.Label(holo, "?", 90, Ink, Vector2.zero, new Vector2(110, 140), TextAnchor.MiddleCenter, true);
                HlUi.Label(holo, "CHAPEL · NIGHT BAZAAR · THE DEFECTOR", 15, Cream, new Vector2(0, -95), new Vector2(390, 30), TextAnchor.MiddleCenter);
            }
        }

        Text qText;

        void AnimateHolo(float t)
        {
            if (Now != Phase.District || holoParts.Count == 0) return;
            float u = (t % 3f) / 3f;
            int gridParts = 9 + 5;
            if (holoKind == "CONVOY" && holoParts.Count >= gridParts + 12 + 5)
            {
                ((RectTransform)holoParts[gridParts + 13].transform).anchoredPosition = new Vector2(Mathf.Lerp(-160, 140, u), -30);
                ((RectTransform)holoParts[gridParts + 14].transform).anchoredPosition = new Vector2(Mathf.Lerp(-150, 150, u), -70);
                bool on = (t % 0.8f) < 0.4f;
                holoParts[gridParts + 15].enabled = on; holoParts[gridParts + 16].enabled = !on;
            }
            else if (holoKind == "SABOTAGE" && holoParts.Count >= gridParts + 7)
            {
                int site = Mathf.FloorToInt(u * 3f) % 3; float f = (u * 3f) % 1f;
                for (int i = 0; i < 3; i++)
                {
                    var ch = holoParts[gridParts + i * 2 + 1];
                    float s = i < site ? 0.6f : i == site ? (f < 0.7f ? Mathf.Lerp(0.4f, 1f, f / 0.7f) : Mathf.Lerp(1f, 2.6f, (f - 0.7f) / 0.3f)) : 0.4f;
                    ch.rectTransform.localScale = Vector3.one * s; ch.color = i == site && f > 0.7f ? Pink : Amber;
                }
                var sites = new[] { new Vector2(-130, -40), new Vector2(0, -110), new Vector2(130, -30) };
                ((RectTransform)holoParts[gridParts + 6].transform).anchoredPosition = sites[site];
            }
            else if (holoKind == "UPLINK" && holoParts.Count >= gridParts + 7)
            {
                holoParts[gridParts].rectTransform.localScale = Vector3.one * (0.92f + 0.12f * Mathf.Sin(t * 5f));
                holoParts[gridParts + 1].color = u > 0.75f ? Pink : StateRed;
                ((RectTransform)holoParts[gridParts + 3].transform).anchoredPosition = Vector2.Lerp(new Vector2(-180, 60), new Vector2(-60, 20), u);
                ((RectTransform)holoParts[gridParts + 4].transform).anchoredPosition = Vector2.Lerp(new Vector2(180, -60), new Vector2(60, -20), u);
                var bar = holoParts[gridParts + 6].rectTransform; bar.sizeDelta = new Vector2(330 * u, 10); bar.anchoredPosition = new Vector2(-165 + 165 * u, -95);
            }
            else if (holoKind == "?" && holoParts.Count >= gridParts + 1)
            {
                float flip = Mathf.Abs(Mathf.Cos(Mathf.Clamp01((u - 0.3f) / 0.4f) * Mathf.PI));
                holoParts[gridParts].rectTransform.localScale = new Vector3(flip, 1f, 1f);
                if (qText != null) qText.rectTransform.localScale = new Vector3(flip, 1f, 1f);
            }
        }
    }
}
