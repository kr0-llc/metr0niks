using System.Collections.Generic;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardlight.Runtime
{
    // ---- the extraction point (GDD-D101): a beacon column seen from anywhere once ExtractOpen fires, and the zone itself: a dashed stencil
    // ring and a solid edge line on the floor, a fill arc that runs round the ring with Raid.Charge, and a low translucent wall at the edge
    // (kr0 2026-11-11: "make the extraction bubble be more obvious"). The wall is the pods' shader (Hardlight/PodBeacon) in its wall mode:
    // a soft rim, low alpha so it never hides an enemy, brighter while the local pilot is outside it, a slow breath while the charge is paused,
    // and the charge filling it from the floor up. No strobes; reduced effects hold it still. GDD-D103: no zone before the activation (the
    // terminal and the beacon only); then the ring, edge, fill arc and wall grow out of the terminal with the sim's Raid.ZoneR. HlFeel calls
    // TickExtract each frame; it reads the raid only.
    public sealed partial class DistrictView
    {
        public const float BeaconHeight = 260f, BeaconWidth = 3.2f, BeaconWiden = 0.014f;   // metres; widened with distance so it reads across the district
        public const float FillInner = HlTune.ZoneRadius - 1.6f, FillOuter = HlTune.ZoneRadius - 0.5f; public const int FillSegments = 192;
        public const float EdgeInner = HlTune.ZoneRadius - 0.3f, EdgeOuter = HlTune.ZoneRadius + 0.15f;   // the solid edge line, just inside the sim's radius
        public const float WallHeight = 5f;                               // metres: a bit under the mech's 6.5, so it reads as a bubble, not a building
        public const float WallOutside = 1f, WallInside = 0.45f;          // the wall's strength while the local pilot is outside or inside the zone
        public const float PausedHz = 0.35f, BreathHz = 0.6f;             // the paused wall's slow pulse and the beacon's breath; both far under 3 Hz
        const int WallSegments = 96;

        Transform beacon, zoneRing, wall; MeshRenderer fillArc, edgeLine; Mesh fillMesh, edgeMesh, wallMesh;
        Material beaconMat, beaconGhost, ringMat, ringGhost, fillMat, edgeMat, wallMat; Material[] beaconMats;
        int fillShown = -1; Raid extractRaid; HlRunner runner; bool runnerLooked;
        readonly List<Vector3> fv = new List<Vector3>(), fn = new List<Vector3>(); readonly List<Color32> fc = new List<Color32>(); readonly List<int> ft = new List<int>();
        readonly List<Vector2> fu = new List<Vector2>();
        public bool BeaconShown => beacon != null && beacon.gameObject.activeSelf;
        public bool WallShown => wall != null && wall.gameObject.activeSelf;
        public float FillShown => fillShown < 0 ? 0f : fillShown / (float)FillSegments;
        public float WallStrengthShown { get; private set; }
        public float WallRadiusShown => wall == null || !wall.gameObject.activeSelf ? 0f : wall.localScale.x;
        public bool ZoneShown => zoneRing != null && zoneRing.gameObject.activeSelf;
        /// The edge line's radius as drawn now (EdgeOuter scaled with the growing zone).
        public float EdgeRadiusShown => edgeLine == null || !edgeLine.gameObject.activeSelf ? 0f : EdgeOuter * edgeLine.transform.localScale.x;
        /// Tests set the local pilot; in a raid it is the runner's LocalIdx (-1: ask the runner).
        public int LocalIdx = -1;

        /// The beacon stands from the point lighting (ExtractOpen, phase Approach) to the end of the raid.
        public static bool BeaconOn(Raid r) => r != null && r.State == RaidState.Playing && r.Phase != ExtractPhase.Waves;

        /// The floor ring's fill: the charge while it runs, full at the prompt, empty before.
        public static float RingFill(Raid r) => r == null ? 0f : r.Phase == ExtractPhase.Charge ? Mathf.Clamp01(r.Charge) : r.Phase >= ExtractPhase.Choose ? 1f : 0f;

        /// The beacon's width at a distance from the camera: thicker far away so it stays a few pixels wide.
        public static float WidthAt(float metres) => BeaconWidth + Mathf.Max(0f, metres) * BeaconWiden;

        /// Crew colours only (never State red): cyan while it waits and charges, white-hot cyan once it is ready.
        public static readonly Color ReadyColour = Color.Lerp(Hardlight.InkKit.Ink.Cyan, Color.white, 0.55f);
        public static Color BeaconColour(Raid r) => r != null && r.Phase >= ExtractPhase.Choose ? ReadyColour : Hardlight.InkKit.Ink.Cyan;

        /// The charge is paused: it runs and nobody living stands in the zone.
        public static bool ChargePaused(Raid r) => r != null && r.Phase == ExtractPhase.Charge && r.InsideCount() == 0;

        /// The wall is brighter while the local pilot is outside it and the zone wants them in (the approach and the charge).
        public static float WallStrength(Raid r, Mech local)
        {
            bool wants = r != null && (r.Phase == ExtractPhase.Approach || r.Phase == ExtractPhase.Charge);
            return wants && local != null && !local.Dead && !r.InZone(local) ? WallOutside : WallInside;
        }

        /// The wall's pulse, 0..1: a slow, deep breath while the charge is paused, almost steady otherwise; held still with reduced effects.
        public static float WallPulse(Raid r, float t, bool calm)
        {
            bool paused = ChargePaused(r);
            if (calm) return paused ? 0.55f : 0.8f;
            return paused ? 0.5f + 0.4f * Mathf.Sin(t * 2f * Mathf.PI * PausedHz) : 0.8f + 0.05f * Mathf.Sin(t * 2f * Mathf.PI * BreathHz);
        }

        public void TickExtract(Raid r, Camera cam, float t)
        {
            TickTerminal(r);
            bool on = BeaconOn(r);
            if (!on)
            {
                if (beacon != null && beacon.gameObject.activeSelf) ShowExtract(false);
                if (zoneRing != null && zoneRing.gameObject.activeSelf) ShowZone(false);
                fillShown = -1; extractRaid = r; return;
            }
            if (beacon == null) BuildExtract();
            if (!ReferenceEquals(r, extractRaid)) { extractRaid = r; fillShown = -1; }
            if (!beacon.gameObject.activeSelf) ShowExtract(true);
            // the zone: none before the activation, then grown out of the terminal to the sim's radius now (GDD-D103)
            float zr = r.ZoneR, k = zr / HlTune.ZoneRadius;
            bool zoneOn = zr > 0.01f;
            if (zoneRing.gameObject.activeSelf != zoneOn) ShowZone(zoneOn);
            var p = new Vector3(r.ExtractX, r.ExtractY, r.ExtractZ);
            float dist = cam != null ? Vector3.Distance(cam.transform.position, p) : 0f;
            float w = WidthAt(dist);
            beaconMat.SetFloat("_Base", p.y); beaconGhost.SetFloat("_Base", p.y);
            beacon.position = p + Vector3.up * (BeaconHeight * 0.5f); beacon.localScale = new Vector3(w, BeaconHeight * 0.5f, w);
            zoneRing.position = p + Vector3.up * 0.12f; zoneRing.localScale = Vector3.one * (2f * Mathf.Max(0.01f, zr) / 0.99f);
            fillArc.transform.position = p + Vector3.up * 0.08f; fillArc.transform.localScale = Vector3.one * Mathf.Max(0.001f, k);
            edgeLine.transform.position = p + Vector3.up * 0.1f; edgeLine.transform.localScale = Vector3.one * Mathf.Max(0.001f, k);
            wall.position = p; wall.localScale = new Vector3(Mathf.Max(0.01f, zr), WallHeight, Mathf.Max(0.01f, zr));
            bool calm = Feel.FeelSettings.Reduced;
            bool paused = ChargePaused(r);
            // the beacon: a slow breath (0.6 Hz, never a strobe); still in reduced effects; dim while the charge is paused
            float pulse = calm ? 0.8f : 0.65f + 0.35f * Mathf.Sin(t * 2f * Mathf.PI * BreathHz);
            if (paused) pulse *= 0.5f;
            var col = BeaconColour(r);
            foreach (var m in beaconMats) { m.SetColor("_Colour", col); m.SetFloat("_Pulse", pulse); }
            fillMat.SetColor("_BaseColor", paused ? Color.Lerp(col, Color.grey, 0.6f) : col);
            fillMat.SetColor("_EmissionColor", (paused ? Color.grey : col) * (paused ? 0.6f : 2.2f));
            // the edge and the wall: brighter while I am outside, the charge filling the wall from the floor up
            float strength = WallStrength(r, LocalMech(r));
            WallStrengthShown = strength;
            edgeMat.SetColor("_BaseColor", col);
            edgeMat.SetColor("_EmissionColor", col * Mathf.Lerp(1.2f, 3f, (strength - WallInside) / (WallOutside - WallInside)));
            wallMat.SetColor("_Colour", col);
            wallMat.SetFloat("_Pulse", WallPulse(r, t, calm));
            wallMat.SetFloat("_Fade", strength);
            wallMat.SetFloat("_Fill", RingFill(r));
            wallMat.SetFloat("_Drift", calm ? 0f : 1f);
            int want = Mathf.RoundToInt(RingFill(r) * FillSegments);
            if (want != fillShown) { fillShown = want; BuildArc(fillMesh, want, FillInner, FillOuter); }
        }

        Mech LocalMech(Raid r)
        {
            int i = LocalIdx;
            if (i < 0)
            {
                if (!runnerLooked) { runner = GetComponentInParent<HlRunner>(); runnerLooked = true; }
                i = runner != null ? runner.LocalIdx : 0;
            }
            return i >= 0 && i < r.Mechs.Count ? r.Mechs[i] : null;
        }

        void ShowExtract(bool on) => beacon.gameObject.SetActive(on);

        void ShowZone(bool on)
        {
            zoneRing.gameObject.SetActive(on); fillArc.gameObject.SetActive(on); edgeLine.gameObject.SetActive(on); wall.gameObject.SetActive(on);
        }

        void BuildExtract()
        {
            var sh = Feel.HlPalette.PodBeacon;
            beaconMat = BeaconMat(sh, "extract column", false, false); beaconGhost = BeaconMat(sh, "extract column ghost", false, true);
            ringMat = BeaconMat(sh, "extract ring", true, false); ringGhost = BeaconMat(sh, "extract ring ghost", true, true);
            beaconMats = new[] { beaconMat, beaconGhost, ringMat, ringGhost };
            beaconMat.SetFloat("_Height", BeaconHeight); beaconGhost.SetFloat("_Height", BeaconHeight);
            var c = GameObject.CreatePrimitive(PrimitiveType.Cylinder); var cyl = c.GetComponent<MeshFilter>().sharedMesh; Gone(c);
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad); var quad = q.GetComponent<MeshFilter>().sharedMesh; Gone(q);
            beacon = Part("extract beacon", cyl, beaconMat, beaconGhost); zoneRing = Part("extract ring", quad, ringMat, ringGhost);
            zoneRing.rotation = Quaternion.Euler(90, 0, 0);
            fillMat = ArcMat("extract fill"); fillMesh = new Mesh { name = "extract fill" }; fillArc = Arc("extract fill", fillMesh, fillMat);
            edgeMat = ArcMat("extract edge"); edgeMesh = new Mesh { name = "extract edge" }; edgeLine = Arc("extract edge", edgeMesh, edgeMat);
            BuildArc(edgeMesh, FillSegments, EdgeInner, EdgeOuter);
            // the wall: blended, no depth write (it never hides what is behind it), drawn after the floor ring
            wallMat = new Material(sh) { name = "extract wall" };
            wallMat.SetFloat("_Wall", 1f); wallMat.SetFloat("_Ring", 0f); wallMat.SetFloat("_Ghost", 0f); wallMat.SetFloat("_Cutout", 0f);
            wallMat.SetFloat("_ZTest", 4f); wallMat.SetFloat("_ZWrite", 0f); wallMat.SetFloat("_Src", 5f); wallMat.SetFloat("_Dst", 10f);
            wallMat.renderQueue = 3052;
            wallMesh = WallMesh();
            var wgo = new GameObject("extract wall", typeof(MeshFilter), typeof(MeshRenderer)); wgo.transform.SetParent(transform, false);
            wgo.GetComponent<MeshFilter>().sharedMesh = wallMesh;
            var wr = wgo.GetComponent<MeshRenderer>(); wr.sharedMaterial = wallMat; wr.shadowCastingMode = ShadowCastingMode.Off; wr.receiveShadows = false;
            wall = wgo.transform;
        }

        static Material ArcMat(string name)
        {
            var m = new Material(Feel.HlPalette.Lit) { name = name }; m.SetFloat("_Grime", 0f); m.EnableKeyword("_EMISSION");
            return m;
        }

        MeshRenderer Arc(string name, Mesh mesh, Material mat)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)); go.transform.SetParent(transform, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.GetComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
            return mr;
        }

        static void Gone(Object o) { if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }   // EditMode tests build the beacon too

        // the pods' recipe (HlPodFx): an opaque cutout column that writes depth, a blended floor ring, and a ghost of each (ZTest Greater) seen through buildings
        static Material BeaconMat(Shader sh, string name, bool ring, bool ghost)
        {
            var m = new Material(sh) { name = name };
            m.SetFloat("_Ring", ring ? 1f : 0f); m.SetFloat("_Ghost", ghost ? 1f : 0f);
            bool opaque = !ring && !ghost;
            m.SetFloat("_Cutout", opaque ? 1f : 0f); m.SetFloat("_ZTest", ghost ? 5f : 4f); m.SetFloat("_ZWrite", opaque ? 1f : 0f);
            m.SetFloat("_Src", opaque ? 1f : 5f); m.SetFloat("_Dst", opaque ? 0f : 10f);
            m.renderQueue = opaque ? 2460 : ghost ? 3051 : 3050;
            return m;
        }

        Transform Part(string name, Mesh mesh, Material near, Material ghost)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(transform, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.GetComponent<MeshRenderer>(); mr.sharedMaterials = new[] { near, ghost };
            mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
            return go.transform;
        }

        // An arc from north, clockwise, over `segs` of FillSegments, between two radii; rebuilt only when the shown step changes (reused lists, no garbage).
        void BuildArc(Mesh mesh, int segs, float inner, float outer)
        {
            mesh.Clear(); fv.Clear(); fn.Clear(); fc.Clear(); ft.Clear();
            if (segs <= 0) return;
            for (int i = 0; i <= segs; i++)
            {
                float a = i / (float)FillSegments * 2f * Mathf.PI, sx = Mathf.Sin(a), cz = Mathf.Cos(a);
                fv.Add(new Vector3(sx * inner, 0, cz * inner)); fv.Add(new Vector3(sx * outer, 0, cz * outer));
                fn.Add(Vector3.up); fn.Add(Vector3.up); fc.Add(new Color32(255, 255, 255, 255)); fc.Add(new Color32(255, 255, 255, 255));
                if (i == 0) continue;
                int b = (i - 1) * 2;
                ft.Add(b); ft.Add(b + 1); ft.Add(b + 2); ft.Add(b + 1); ft.Add(b + 3); ft.Add(b + 2);
            }
            mesh.SetVertices(fv); mesh.SetNormals(fn); mesh.SetColors(fc); mesh.SetTriangles(ft, 0); mesh.RecalculateBounds();
        }

        // An open unit cylinder (radius 1, height 1, no caps), normals outward, uv.y 0 at the floor and 1 at the top; scaled to the zone.
        Mesh WallMesh()
        {
            var mesh = new Mesh { name = "extract wall" };
            fv.Clear(); fn.Clear(); fu.Clear(); ft.Clear();
            for (int i = 0; i <= WallSegments; i++)
            {
                float a = i / (float)WallSegments * 2f * Mathf.PI, sx = Mathf.Sin(a), cz = Mathf.Cos(a), u = i / (float)WallSegments;
                fv.Add(new Vector3(sx, 0, cz)); fv.Add(new Vector3(sx, 1, cz));
                fn.Add(new Vector3(sx, 0, cz)); fn.Add(new Vector3(sx, 0, cz));
                fu.Add(new Vector2(u, 0)); fu.Add(new Vector2(u, 1));
                if (i == 0) continue;
                int b = (i - 1) * 2;
                ft.Add(b); ft.Add(b + 1); ft.Add(b + 2); ft.Add(b + 1); ft.Add(b + 3); ft.Add(b + 2);
            }
            mesh.SetVertices(fv); mesh.SetNormals(fn); mesh.SetUVs(0, fu); mesh.SetTriangles(ft, 0); mesh.RecalculateBounds();
            return mesh;
        }
    }
}
