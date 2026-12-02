using System;
using System.Collections.Generic;
using Metr0niks.Core;
using UnityEngine;

namespace Hardlight.Runtime.CityMap
{
    // The city map's world and camera (GDD-D230, from the Ops Orbit lab 2026-11-23): the city-planet in the Netsight hologram look with the
    // four districts in story order and the Krew's garage as markers, and one district stood up at an angle (DistrictLayout, the same block
    // layout for every district) with the op's route as numbered step nodes. Its own camera, far from the raid and the garage, renders over
    // the game's while the map shows. Camera moves: the dive (marker close-up, then down onto the district, about 2.1 s), back to orbit
    // (0.8 s) and the deploy rush to the insertion (1.2 s); Snap finishes a move at once (Esc or Enter). It draws what CityMapScreen gives it
    // and never reads or changes a rule.
    public sealed class OrbitWorld : MonoBehaviour
    {
        public static readonly Vector3 Origin = new Vector3(0f, 0f, -40000f);
        static readonly Vector3 DistrictAt = new Vector3(2000f, 0f, 0f);
        public const float R = 50f, OrbitFov = 42f, DistrictFov = 36f;
        public const float DiveIn = 1.0f, DiveDown = 1.1f, BackToOrbit = 0.8f, RushTime = 1.2f;
        public static float DiveTime => DiveIn + DiveDown;

        public Camera Cam { get; private set; }
        Transform planet, district, nodesRoot;
        readonly GameObject[] beacons = new GameObject[Ops.Count + 1], discs = new GameObject[Ops.Count + 1];
        readonly List<GameObject> nodes = new List<GameObject>(); readonly List<GameObject> rings = new List<GameObject>();
        GameObject uplinkTower; LineRenderer route;
        Vector3[] stepWorld = new Vector3[0];
        Vector3 orbitPos, districtPos; Quaternion orbitRot, districtRot;

        public static OrbitWorld Create(Transform parent)
        {
            var go = new GameObject("CityMapWorld"); if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = Origin;
            var w = go.AddComponent<OrbitWorld>(); w.Build();
            return w;
        }

        // ---- the markers' places on the planet: (latitude, longitude) in degrees, story order west to east, the garage by the Undercity
        static readonly Vector2[] MarkerLatLon = { new Vector2(19f, -38f), new Vector2(14f, -26f), new Vector2(24f, -8f), new Vector2(30f, 9f), new Vector2(26f, 24f) };
        public static Vector3 Dir(float latDeg, float lonDeg)
        {
            float la = latDeg * Mathf.Deg2Rad, lo = lonDeg * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(la) * Mathf.Sin(lo), Mathf.Sin(la), -Mathf.Cos(la) * Mathf.Cos(lo));
        }
        public static Vector3 MarkerDir(int id) => Dir(MarkerLatLon[id].x, MarkerLatLon[id].y);
        /// The top of a district's (or the garage's, id 0) beacon, in world space.
        public Vector3 MarkerWorld(int id) => planet.position + MarkerDir(id) * (R + 4.8f);
        /// Step i's node, in world space (after SetRoute).
        public Vector3 NodeWorld(int i) => stepWorld[i];
        public int NodeCount => stepWorld.Length;
        /// Co-op cursors (slice D, TDD-D56): the planet's centre and the district's origin, the frames a partner's pointer is sent in.
        public Vector3 PlanetCentre => planet.position;
        public Vector3 DistrictOrigin => district.position;
        /// The pointer's ray (screen pixels) hits the planet: the near hit, in world space.
        public bool RayPlanet(Vector2 screen, out Vector3 hit)
        {
            var ray = Cam.ScreenPointToRay(screen); var oc = ray.origin - planet.position;
            float b = Vector3.Dot(oc, ray.direction), c = oc.sqrMagnitude - R * R, disc = b * b - c;
            hit = default; if (disc < 0f) return false;
            float t = -b - Mathf.Sqrt(disc); if (t < 0f) return false;
            hit = ray.origin + ray.direction * t; return true;
        }
        /// The pointer's ray hits the district's ground (its street plane), in world space.
        public bool RayGround(Vector2 screen, out Vector3 hit)
        {
            var ray = Cam.ScreenPointToRay(screen); hit = default;
            if (Mathf.Abs(ray.direction.y) < 1e-4f) return false;
            float t = (district.position.y - ray.origin.y) / ray.direction.y; if (t < 0f) return false;
            hit = ray.origin + ray.direction * t; return true;
        }
        /// A point on the planet's surface faces the camera (a partner's cursor on the far side hides).
        public bool FacesCamera(Vector3 onPlanet) => Vector3.Dot(onPlanet - planet.position, Cam.transform.position - onPlanet) > 0f;
        public Vector3 InsertionWorld => district.position + new Vector3(DistrictLayout.Insertion.x, 0f, DistrictLayout.Insertion.y);

        void Build()
        {
            var camGo = new GameObject("MapCamera"); camGo.transform.SetParent(transform, false);
            Cam = camGo.AddComponent<Camera>();
            Cam.clearFlags = CameraClearFlags.SolidColor; Cam.backgroundColor = NetsightMesh.Teal; Cam.nearClipPlane = 0.3f; Cam.farClipPlane = 4000f;
            Cam.depth = 50f; Cam.allowHDR = false; Cam.allowMSAA = false;   // over the game's camera while the map shows
            { // a teal backdrop that fills the view and writes depth, so the game's ink sky (drawn where nothing is) never shows behind the hologram
                var b = new NetsightMesh.Builder(); const float h = 6000f, z = 3800f;
                b.Quad(new Vector3(-h, -h, z), new Vector3(h, -h, z), new Vector3(h, h, z), new Vector3(-h, h, z), Vector3.back);
                var m = NetsightMesh.Net(true); if (m != null) { m.SetColor("_Base", NetsightMesh.Teal); m.SetColor("_NetCyan", Color.black); m.SetFloat("_Scan", 0f); m.name = "MapBackdrop"; }
                NetsightMesh.Mesh(camGo.transform, "Backdrop", b, m);
            }

            planet = new GameObject("Planet").transform; planet.SetParent(transform, false);
            BuildPlanet();
            district = new GameObject("District").transform; district.SetParent(transform, false); district.localPosition = DistrictAt;
            BuildDistrict();

            orbitPos = planet.position + new Vector3(0f, 30f, -128f);
            orbitRot = Quaternion.LookRotation(planet.position + new Vector3(0f, 12f, 0f) - orbitPos);
            var centre = district.position + DistrictLayout.Centre;
            districtPos = centre + new Vector3(280f, 285f, 280f);
            districtRot = Quaternion.LookRotation(centre - districtPos);
            Place(orbitPos, orbitRot, OrbitFov);
        }

        void BuildPlanet()
        {
            var m = new NetsightMesh.Builder();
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
                if (d.z > 0.35f) continue;   // the far side stays bare
                float w = 0.5f + (float)rnd.NextDouble() * 1.1f, h = 0.3f + (float)Math.Pow(rnd.NextDouble(), 2) * 2.6f;
                var up = d; var right = Vector3.Cross(up, Vector3.up).normalized; if (right.sqrMagnitude < 0.1f) right = Vector3.right;
                var fwd = Vector3.Cross(right, up);
                m.Box(d * R + up * (h * 0.5f), right, up, fwd, new Vector3(w, h, w * (0.7f + 0.6f * (float)rnd.NextDouble())));
            }
            NetsightMesh.Mesh(planet, "City", m, NetsightMesh.Net(true));
            for (int id = 0; id <= Ops.Count; id++)
            {
                var d = MarkerDir(id); var rot = Quaternion.FromToRotation(Vector3.up, d);
                beacons[id] = NetsightMesh.Prim(id == 0 ? PrimitiveType.Cube : PrimitiveType.Cylinder, planet, "Marker " + id, planet.position + d * (R + 2.4f), rot,
                    id == 0 ? new Vector3(1.6f, 1.6f, 1.6f) : new Vector3(0.5f, 2.4f, 0.5f), NetsightMesh.Cream);
                discs[id] = NetsightMesh.Prim(PrimitiveType.Cylinder, planet, "Marker ring " + id, planet.position + d * (R + 0.15f), rot, new Vector3(4.5f, 0.05f, 4.5f), NetsightMesh.Cream);
            }
        }

        static double Gauss(System.Random r) { double u = 1 - r.NextDouble(), v = r.NextDouble(); return Math.Sqrt(-2 * Math.Log(u)) * Math.Cos(2 * Math.PI * v); }

        void BuildDistrict()
        {
            var m = new NetsightMesh.Builder();
            for (int x = 0; x < DistrictLayout.Cells; x++) for (int z = 0; z < DistrictLayout.Cells; z++)
                {
                    float x0 = x * DistrictLayout.Cell, z0 = z * DistrictLayout.Cell, c = DistrictLayout.Cell;
                    m.Quad(new Vector3(x0, 0, z0), new Vector3(x0, 0, z0 + c), new Vector3(x0 + c, 0, z0 + c), new Vector3(x0 + c, 0, z0), Vector3.up);
                }
            foreach (var b in DistrictLayout.Blocks()) m.Box(b.Centre, Vector3.right, Vector3.up, Vector3.forward, b.Size);
            NetsightMesh.Mesh(district, "Blocks", m, NetsightMesh.Net(false));

            var lineGo = new GameObject("Route"); lineGo.transform.SetParent(district, false);
            route = lineGo.AddComponent<LineRenderer>(); route.useWorldSpace = true; route.positionCount = DistrictLayout.Route.Length;
            route.widthMultiplier = 1.4f; route.numCornerVertices = 2; route.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var lm = NetsightMesh.Flat(NetsightMesh.Amber); if (HlShaderRefs.Drawable(lm)) route.sharedMaterial = lm; else route.enabled = false;
            for (int i = 0; i < DistrictLayout.Route.Length; i++) route.SetPosition(i, district.position + new Vector3(DistrictLayout.Route[i].x, 0.6f, DistrictLayout.Route[i].y));
            NetsightMesh.Prim(PrimitiveType.Cylinder, district, "Insertion", InsertionWorld + Vector3.up * 0.8f, Quaternion.identity, new Vector3(6f, 0.6f, 6f), NetsightMesh.Pink);
            nodesRoot = new GameObject("Steps").transform; nodesRoot.SetParent(district, false);
        }

        // ---- what the screen sets

        /// A district or garage marker's colour, and whether it is the selected one (a bigger ring).
        public void SetMarker(int id, Color c, bool selected)
        {
            NetsightMesh.Recolour(beacons[id], c); NetsightMesh.Recolour(discs[id], c);
            float s = selected ? 7f : 4.5f; discs[id].transform.localScale = new Vector3(s, 0.05f, s);
        }

        /// The route's step nodes for n steps (the last is the Uplink tower), in their colours; viewed is the step whose card shows.
        public void SetRoute(StepRow[] rows, int viewed, Func<StepRow, Color> colour)
        {
            if (stepWorld.Length != rows.Length) BuildNodes(rows.Length);
            for (int i = 0; i < rows.Length; i++)
            {
                bool up = rows[i].Uplink && i == rows.Length - 1;
                NetsightMesh.Recolour(nodes[i], colour(rows[i]));
                float s = (up ? 9f : 7f) * (i == viewed ? 1.35f : 1f);
                nodes[i].transform.localScale = up ? new Vector3(s, DistrictLayout.UplinkHeight, s) : Vector3.one * s;
                rings[i].SetActive(i == viewed);
            }
        }

        void BuildNodes(int n)
        {
            foreach (var o in nodes) NetsightMesh.Kill(o);
            foreach (var o in rings) NetsightMesh.Kill(o);
            nodes.Clear(); rings.Clear();
            var at = DistrictLayout.Steps(n); stepWorld = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                bool last = i == n - 1;
                var ground = district.position + new Vector3(at[i].x, 0f, at[i].y);
                // the last step is the Uplink: a tall tower (its pick point near the top); the others float over the street
                var pos = last ? ground + Vector3.up * (DistrictLayout.UplinkHeight * 0.5f) : ground + Vector3.up * 5f;
                stepWorld[i] = last ? ground + Vector3.up * (DistrictLayout.UplinkHeight + 2f) : pos;
                nodes.Add(NetsightMesh.Prim(last ? PrimitiveType.Cube : PrimitiveType.Sphere, nodesRoot, "Step " + (i + 1), pos, Quaternion.identity, Vector3.one * 7f, NetsightMesh.Cream));
                rings.Add(NetsightMesh.Prim(PrimitiveType.Cylinder, nodesRoot, "Ring " + (i + 1), ground + Vector3.up * 0.7f, Quaternion.identity, new Vector3(13f, 0.05f, 13f), NetsightMesh.Pink));
            }
        }

        // ---- the camera

        Vector3 fromPos, toPos; Quaternion fromRot, toRot; float fromFov, toFov, tweenT, tweenLen; Action tweenDone;
        /// A camera move is running.
        public bool Busy => tweenLen > 0f;

        Vector3 curPos; Quaternion curRot = Quaternion.identity;   // the pose the world last set (the feel layer drifts the camera on top of it; the glide starts from this one, not the drifted one)
        void Place(Vector3 p, Quaternion r, float fov) { Cam.transform.SetPositionAndRotation(p, r); Cam.fieldOfView = fov; curPos = p; curRot = r; }
        void Tween(Vector3 pos, Quaternion rot, float fov, float len, Action done)
        {
            fromPos = Cam.transform.position; fromRot = Cam.transform.rotation; fromFov = Cam.fieldOfView;
            toPos = pos; toRot = rot; toFov = fov; tweenT = 0f; tweenLen = len; tweenDone = done;
        }

        // kr0 desk 18adab84: selecting a marker turns the view to put it more in view. The camera glides (never a Busy move: the cards stay
        // up) to a pose swung part of the way round the planet toward the marker; the planet itself never turns, so picks and co-op cursors hold.
        int focus = -1; bool glide, inOrbit = true;
        public const float FocusLon = 0.8f, FocusLat = 0.55f, GlideRate = 5f;
        /// The orbit camera pose with marker id (or -1) centred more.
        public void FocusPose(int id, out Vector3 pos, out Quaternion rot)
        {
            if (id < 0 || id > Ops.Count) { pos = orbitPos; rot = orbitRot; return; }
            var ll = MarkerLatLon[id];
            var dir = Dir(13f + (ll.x - 22f) * FocusLat, ll.y * FocusLon);   // the default pose sits at about 13 degrees up, straight south
            pos = planet.position + dir * (orbitPos - planet.position).magnitude;
            var look = planet.position + Vector3.up * 12f + (MarkerDir(id) * R - Vector3.up * 12f) * 0.35f;
            rot = Quaternion.LookRotation(look - pos);
        }
        /// Marker id is the selected one: the camera glides round to it while the planet shows and no move runs. Idempotent.
        public void Focus(int id) { if (focus == id) return; focus = id; glide = true; }
        public int FocusId => focus;
        /// The glide has not reached its pose yet.
        public bool Gliding => glide && inOrbit;

        public void ShowOrbit(bool instant)
        {
            inOrbit = true; FocusPose(focus, out var p, out var r);
            if (instant) { tweenLen = 0f; tweenDone = null; glide = false; Place(p, r, OrbitFov); } else { glide = false; Tween(p, r, OrbitFov, BackToOrbit, null); }
        }
        public void ShowDistrict() { inOrbit = false; glide = false; tweenLen = 0f; tweenDone = null; Place(districtPos, districtRot, DistrictFov); }

        /// The camera pose close over marker id (the dive's first leg, and the opening's zoom into the garage).
        void Close(int id, out Vector3 close, out Quaternion rot)
        {
            var mk = MarkerWorld(id); var d = (mk - planet.position).normalized;
            close = planet.position + d * (R + 9f) + Vector3.Cross(d, Vector3.right).normalized * 1.5f;
            rot = Quaternion.LookRotation(mk - close, Vector3.up);
        }

        /// The dive: in to the marker, then a cut to high over the district and down to its view. done runs at the end.
        public void Dive(int id, Action done)
        {
            Close(id, out var close, out var rot);
            inOrbit = false; glide = false;
            Tween(close, rot, 24f, DiveIn, () =>
            {
                Place(districtPos + Vector3.up * 260f, Quaternion.Euler(89f, 225f, 0f), 50f);
                Tween(districtPos, districtRot, DistrictFov, DiveDown, done);
            });
        }

        /// The opening's cinematic (kr0 2026-12-01): from far out in to the orbit view of the planet.
        public const float EaseInTime = 2.4f, ZoomTime = 1.4f;
        public void EaseIn(Action done)
        {
            inOrbit = false; glide = false;
            var far = planet.position + (orbitPos - planet.position) * 2.2f + Vector3.up * 30f;
            Place(far, Quaternion.LookRotation(planet.position - far), OrbitFov);
            Tween(orbitPos, orbitRot, OrbitFov, EaseInTime, done);
        }

        /// The opening's zoom into marker id (the garage), then done; no district view after it.
        public void ZoomTo(int id, Action done)
        {
            Close(id, out var close, out var rot);
            inOrbit = false; glide = false;
            Tween(close, rot, 24f, ZoomTime, done);
        }

        /// The deploy rush to the insertion; done runs when it lands.
        public void Rush(Action done)
        {
            inOrbit = false; glide = false;
            var ins = InsertionWorld; var p = ins + new Vector3(34f, 24f, 34f);
            Tween(p, Quaternion.LookRotation(ins - p), 30f, RushTime, done);
        }

        /// Finishes any camera move now, running what waits on it (both legs of a dive).
        public void Snap()
        {
            for (int guard = 0; guard < 4 && tweenLen > 0f; guard++) Tick(tweenLen * 2f);
        }

        /// One step of the camera move (real time: the map is a menu).
        public void Tick(float dt)
        {
            if (tweenLen <= 0f)
            {
                if (glide && inOrbit)   // the focus glide: an ease that settles, never overshoots
                {
                    FocusPose(focus, out var gp, out var gr); float k = 1f - Mathf.Exp(-GlideRate * dt);
                    curPos = Vector3.Lerp(curPos, gp, k); curRot = Quaternion.Slerp(curRot, gr, k);
                    if ((curPos - gp).sqrMagnitude < 0.01f) { curPos = gp; curRot = gr; glide = false; }
                    Cam.transform.SetPositionAndRotation(curPos, curRot);
                }
                return;
            }
            tweenT += dt / tweenLen;
            float e = tweenT < 1f ? tweenT * tweenT * (3f - 2f * tweenT) : 1f;
            curPos = Vector3.LerpUnclamped(fromPos, toPos, e); curRot = Quaternion.Slerp(fromRot, toRot, e);
            Cam.transform.SetPositionAndRotation(curPos, curRot);
            Cam.fieldOfView = Mathf.Lerp(fromFov, toFov, e);
            if (tweenT >= 1f)
            {
                float over = (tweenT - 1f) * tweenLen;   // the time past this leg runs on into the next one (the dive's second leg)
                tweenLen = 0f; var d = tweenDone; tweenDone = null; d?.Invoke();
                if (tweenLen > 0f && over > 0f) Tick(over);
            }
        }

        /// Shows the planet or the district (the other is hidden, so neither costs draw calls in the other's view).
        public void ShowPart(bool planetOn, bool districtOn)
        {
            if (planet.gameObject.activeSelf != planetOn) planet.gameObject.SetActive(planetOn);
            if (district.gameObject.activeSelf != districtOn) district.gameObject.SetActive(districtOn);
        }

        /// A world point on screen at the camera's aspect: x, y in pixels of a w x h screen, z the depth (behind the camera below 0).
        public Vector3 ToScreen(Vector3 world, float w, float h)
        {
            var v = Cam.WorldToViewportPoint(world);
            return new Vector3(v.x * w, v.y * h, v.z);
        }
    }
}
