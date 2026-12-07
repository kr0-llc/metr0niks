using System.Collections.Generic;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardlight.Runtime
{
    // ---- the extraction point (GDD-D101): a beacon column seen from anywhere once ExtractOpen fires (stepped down to 40 m once the zone is up,
    // quiet beacons 2026-11-17), and the zone itself: a solid edge line on the floor, a fill arc that runs round the ring with Raid.Charge, and the field over it: a translucent dome
    // (DistrictView.Field, kr0 2026-11-13: "3 dimensional ... a translucent field. like in risk of rain 2"; it was a 5 m wall): a soft rim,
    // low alpha so it never hides an enemy, brighter while the local pilot is outside it, a slow breath while the charge is paused, and the
    // charge filling it from the floor up. No strobes; reduced effects hold it still. GDD-D103: no zone before the activation (the
    // terminal and the beacon only); then the ring, edge, fill arc and field grow out of the terminal with the sim's Raid.ZoneR. HlFeel calls
    // TickExtract each frame; it reads the raid only.
    public sealed partial class DistrictView
    {
        public const float BeaconHeight = 260f, BeaconWidth = 3.2f, BeaconWiden = 0.014f;   // metres; widened with distance so it reads across the district
        public const float FillInner = HlTune.ZoneRadius - 1.6f, FillOuter = HlTune.ZoneRadius - 0.5f; public const int FillSegments = 192;
        public const float EdgeInner = HlTune.ZoneRadius - 0.3f, EdgeOuter = HlTune.ZoneRadius + 0.15f;   // the solid edge line, just inside the sim's radius
        public const float WallOutside = 1f, WallInside = 0.45f;          // the wall's strength while the local pilot is outside or inside the zone
        public const float PausedHz = 0.35f, BreathHz = 0.6f;             // the paused wall's slow pulse and the beacon's breath; both far under 3 Hz
        // Quiet beacons (game-feel 2026-11-17, rec 1): once the zone is up the column steps down to ZoneHeight (the dome, edge and beat carry the
        // place); at UPLINK READY it flares back to full height for a beat, then settles at ZoneHeight in ReadyColour.
        public const float ZoneHeight = 40f, StepDown = 1f, FlareRise = 0.15f, FlareHold = 1f, FlareFall = 0.5f, FlareWidth = 4f;
        public const float ZonePulse = 0.8f, ZonePulsePaused = 0.4f;

        Transform beacon; MeshRenderer fillArc, edgeLine; Mesh fillMesh, edgeMesh;
        Material beaconMat, beaconGhost, fillMat, edgeMat; Material[] beaconMats;
        int fillShown = -1; Raid extractRaid; HlRunner runner; bool runnerLooked;
        float zoneAt = float.NaN, readyAt = float.NaN; bool zoneSeenOff, readySeenOff;   // when this view saw the zone come up and the Uplink go ready
        readonly List<Vector3> fv = new List<Vector3>(), fn = new List<Vector3>(); readonly List<Color32> fc = new List<Color32>(); readonly List<int> ft = new List<int>();
        public bool BeaconShown => beacon != null && beacon.gameObject.activeSelf;
        /// <summary>The column draws now (standing and not hidden by photo mode).</summary>
        public bool BeaconDrawn => BeaconShown && (beaconR == null || beaconR.enabled);
        MeshRenderer beaconR;
        public bool WallShown => wall != null && wall.gameObject.activeSelf;
        public float FillShown => fillShown < 0 ? 0f : fillShown / (float)FillSegments;
        public float WallStrengthShown { get; private set; }
        public float WallRadiusShown => wall == null || !wall.gameObject.activeSelf ? 0f : wall.localScale.x;
        public bool ZoneShown => edgeLine != null && edgeLine.gameObject.activeSelf;   // the zone is the edge line, the fill arc and the dome (no floor ring quad)
        public float ColumnHeightShown { get; private set; }
        public float ColumnWidthShown { get; private set; }
        public float ColumnPulseShown { get; private set; }
        public float ColumnDriftShown { get; private set; }
        public float GhostFadeShown { get; private set; }
        public Color ColumnColourShown { get; private set; }
        /// The edge line's radius as drawn now (EdgeOuter scaled with the growing zone).
        public float EdgeRadiusShown => edgeLine == null || !edgeLine.gameObject.activeSelf ? 0f : EdgeOuter * edgeLine.transform.localScale.x;
        /// Tests set the local pilot; in a raid it is the runner's LocalIdx (-1: ask the runner).
        public int LocalIdx = -1;

        /// The beacon stands from the point lighting (ExtractOpen, phase Approach) to the end of the raid.
        public static bool BeaconOn(Raid r) => r != null && r.State == RaidState.Playing && r.Phase != ExtractPhase.Waves;

        /// The floor ring's fill: the charge while it runs, full at the prompt, empty before.
        public static float RingFill(Raid r) => r == null || r.Phase == ExtractPhase.Secure ? 0f : r.Charging ? Mathf.Clamp01(r.Charge) : r.Phase >= ExtractPhase.Choose ? 1f : 0f;   // GDD-D265: the Secure zone is a marker, nothing charges

        /// The beacon's width at a distance from the camera: thicker far away so it stays a few pixels wide.
        public static float WidthAt(float metres) => BeaconWidth + Mathf.Max(0f, metres) * BeaconWiden;

        /// Crew colours only (never State red): cyan while it waits and charges, white-hot cyan once it is ready.
        public static readonly Color ReadyColour = Color.Lerp(Hardlight.InkKit.Ink.Cyan, Color.white, 0.55f);
        public static Color BeaconColour(Raid r) => r != null && r.Phase >= ExtractPhase.Choose ? ReadyColour : Hardlight.InkKit.Ink.Cyan;

        static float EaseOut(float t) { t = Mathf.Clamp01(t); float u = 1f - t; return 1f - u * u * u; }

        /// The column's height: 260 m in the approach (sinceZone &lt; 0, GDD-D101); from the zone coming up it steps down to 40 m in 1 s
        /// (ease-out cubic); from UPLINK READY (sinceReady &gt;= 0) it flares to 260 m in 0.15 s, holds 1 s, falls to 40 m in 0.5 s. Reduced
        /// effects: no flare (the colour change only).
        public static float ColumnHeight(float sinceZone, float sinceReady, bool calm)
        {
            if (sinceZone < 0f) return BeaconHeight;
            if (sinceReady >= 0f && !calm)
            {
                if (sinceReady < FlareRise) return Mathf.Lerp(ZoneHeight, BeaconHeight, EaseOut(sinceReady / FlareRise));
                if (sinceReady < FlareRise + FlareHold) return BeaconHeight;
                if (sinceReady < FlareRise + FlareHold + FlareFall) return Mathf.Lerp(BeaconHeight, ZoneHeight, EaseOut((sinceReady - FlareRise - FlareHold) / FlareFall));
                return ZoneHeight;
            }
            if (sinceReady >= 0f) return ZoneHeight;
            return Mathf.Lerp(BeaconHeight, ZoneHeight, EaseOut(sinceZone / StepDown));
        }

        /// The UPLINK READY flare is up (rise and hold); never with reduced effects.
        public static bool Flaring(float sinceReady, bool calm) => !calm && sinceReady >= 0f && sinceReady < FlareRise + FlareHold;

        /// The column's width: widened with distance in the approach; a fixed 3.2 m once the zone is up; 4 m in the flare.
        public static float ColumnWidth(float dist, bool zoneUp, bool flaring) => flaring ? FlareWidth : zoneUp ? BeaconWidth : WidthAt(dist);

        /// QA 2026-11-30 (shots 51, 52, 56): a pilot standing at the point lost the mech inside the cyan column through the hack and the boss's
        /// first seconds. The column thins to ThinMin of its width within ThinNear metres of the point and is whole again from ThinFar out. View only.
        public const float ThinMin = 0.18f, ThinNear = 3f, ThinFar = 9f;
        public static float ColumnThin(float metresFromPoint)
        {
            float u = Mathf.Clamp01((metresFromPoint - ThinNear) / (ThinFar - ThinNear)); u = u * u * (3f - 2f * u);
            return Mathf.Lerp(ThinMin, 1f, u);
        }

        /// The charge is paused: it runs and nobody living stands in the zone.
        public static bool ChargePaused(Raid r) => r != null && r.Charging && !r.ChargedHold && r.InsideCount() == 0;

        /// The wall is brighter while the local pilot is outside it and the zone wants them in (the approach and the charge).
        public static float WallStrength(Raid r, Mech local)
        {
            bool wants = r != null && (r.Phase == ExtractPhase.Approach || r.Charging);
            return wants && local != null && !local.Dead && !r.InZone(local) ? WallOutside : WallInside;
        }

        /// The wall's pulse, 0..1: a slow, deep breath while the charge is paused, almost steady otherwise; held still with reduced effects.
        public static float WallPulse(Raid r, float t, bool calm)
        {
            bool paused = ChargePaused(r);
            if (calm) return paused ? 0.55f : 0.8f;
            return paused ? 0.5f + 0.4f * Mathf.Sin(t * 2f * Mathf.PI * PausedHz) : 0.8f + 0.05f * Mathf.Sin(t * 2f * Mathf.PI * BreathHz);
        }

        // The field preview (kr0 2026-12-07 on GDD-D265: "improve the uplink area and visualization so it's closer to ror2. when user is close to
        // it can we see the field"). Before the activation the zone has no radius (GDD-D103), so a pilot walking up to the lit Uplink could not
        // see where the fight will be. Now the field's dome and edge line stand at the full zone radius as a faint
        // ghost (from PreviewMargin metres outside the zone's edge, PreviewStrength of the outside wall at its fullest from the edge in), so the area reads like Risk of Rain 2's teleporter
        // radius before the hold. The fill arc stays off (nothing charges). View only; the activation's grow-out plays as before.
        public const float PreviewMargin = 30f, PreviewStrength = 0.4f, PreviewEdge = 0.6f;
        /// kr0 report fc0d8f42 (2026-12-07, "uplink bubble was visible before i activated the uplink"): the preview is off, so no bubble shows
        /// before the activation (GDD-D103). Set true to bring the ghost back.
        public const bool PreviewOn = false;

        /// 0..1: how much of the field preview shows for a local pilot this many metres (on the floor plan) from the Uplink; 0 once the zone is
        /// up, before the point lights, or with no living local pilot (pass a negative distance).
        public static float FieldPreview(Raid r, float metres)
        {
            if (!PreviewOn || r == null || r.Phase != ExtractPhase.Approach || r.ZoneR > 0f || metres < 0f) return 0f;
            float far = r.ZoneFull + PreviewMargin, near = r.ZoneFull;   // the level's own radius (a shrunk pad is smaller than ZoneRadius)
            float u = Mathf.Clamp01((far - metres) / Mathf.Max(1f, far - near));
            return u * u * (3f - 2f * u);
        }
        public float PreviewShown { get; private set; }

        public void TickExtract(Raid r, Camera cam, float t)
        {
            ApplyPhotoPad();
            TickTerminal(r);
            bool on = BeaconOn(r);
            if (!on)
            {
                if (beacon != null && beacon.gameObject.activeSelf) ShowExtract(false);
                if (edgeLine != null && edgeLine.gameObject.activeSelf) ShowZone(false);
                fillShown = -1; extractRaid = r; return;
            }
            if (beacon == null) BuildExtract();
            if (!ReferenceEquals(r, extractRaid)) { extractRaid = r; fillShown = -1; zoneAt = readyAt = float.NaN; zoneSeenOff = readySeenOff = false; }
            if (!beacon.gameObject.activeSelf) ShowExtract(true);
            if (beaconR == null) beaconR = beacon.GetComponent<MeshRenderer>();
            if (beaconR != null && beaconR.enabled == HlPhoto.On) beaconR.enabled = !HlPhoto.On;   // photo mode hides the column (fix round W); the zone stays
            // the zone: none before the activation, then grown out of the terminal to the sim's radius now (GDD-D103)
            float zr = r.ZoneR, k = zr / HlTune.ZoneRadius;
            bool zoneOn = r.ZoneR > 0f;
            var lm = LocalMech(r);
            float preview = FieldPreview(r, lm != null && !lm.Dead ? Mathf.Sqrt((lm.X - r.ExtractX) * (lm.X - r.ExtractX) + (lm.Z - r.ExtractZ) * (lm.Z - r.ExtractZ)) : -1f);
            PreviewShown = preview;
            if (preview > 0.001f) { zr = r.ZoneFull; k = zr / HlTune.ZoneRadius; }   // the ghost stands at the full radius
            if (edgeLine.gameObject.activeSelf != (zr > 0.01f)) ShowZone(zr > 0.01f);
            bool fillOn = zr > 0.01f && preview <= 0.001f;   // the preview shows no fill arc: nothing charges
            if (fillArc.gameObject.activeSelf != fillOn) fillArc.gameObject.SetActive(fillOn);
            bool ready = r.Phase >= ExtractPhase.Choose;
            bool calm = Feel.FeelSettings.Reduced;
            // when the zone came up and the Uplink went ready, as this view saw it; a late co-op join (first seen with the zone up) starts at 40 m, no flare
            if (!zoneOn) { zoneSeenOff = true; zoneAt = float.NaN; }
            else if (float.IsNaN(zoneAt)) zoneAt = zoneSeenOff ? t : t - StepDown;
            if (!ready) { readySeenOff = true; readyAt = float.NaN; }
            else if (float.IsNaN(readyAt)) readyAt = readySeenOff ? t : t - (FlareRise + FlareHold + FlareFall);
            float sinceZone = zoneOn ? t - zoneAt : -1f, sinceReady = ready ? t - readyAt : -1f;
            bool flaring = Flaring(sinceReady, calm);
            var p = new Vector3(r.ExtractX, r.ExtractY, r.ExtractZ);
            float dist = cam != null ? Vector3.Distance(cam.transform.position, p) : 0f;
            var local = LocalMech(r);
            float thin = local != null && !local.Dead ? ColumnThin(Mathf.Sqrt((local.X - p.x) * (local.X - p.x) + (local.Z - p.z) * (local.Z - p.z))) : 1f;
            float w = ColumnWidth(dist, zoneOn, flaring) * thin, hgt = ColumnHeight(sinceZone, sinceReady, calm);
            ColumnHeightShown = hgt; ColumnWidthShown = w;
            beaconMat.SetFloat("_Base", p.y); beaconGhost.SetFloat("_Base", p.y);
            beaconMat.SetFloat("_Height", hgt); beaconGhost.SetFloat("_Height", hgt);
            beacon.position = p + Vector3.up * (hgt * 0.5f); beacon.localScale = new Vector3(w, hgt * 0.5f, w);
            fillArc.transform.position = p + Vector3.up * 0.08f; fillArc.transform.localScale = Vector3.one * Mathf.Max(0.001f, k);
            edgeLine.transform.position = p + Vector3.up * 0.1f; edgeLine.transform.localScale = Vector3.one * Mathf.Max(0.001f, k);
            wall.position = p; wall.localScale = FieldScale(zr);
            bool paused = ChargePaused(r);
            // the beacon: in the approach a slow breath (0.6 Hz, never a strobe), still in reduced effects; once the zone is up it holds 0.8
            // (0.4 while the charge is paused) and its ladder stops; the flare burns at full pulse
            float pulse;
            if (flaring) pulse = 1f;
            else if (zoneOn) pulse = paused ? ZonePulsePaused : ZonePulse;
            else { pulse = calm ? 0.8f : 0.65f + 0.35f * Mathf.Sin(t * 2f * Mathf.PI * BreathHz); if (paused) pulse *= 0.5f; }
            float drift = zoneOn || calm ? 0f : 1f;
            var col = BeaconColour(r);
            float ghostFade = zoneOn && local != null && r.InZone(local) ? 0f : 1f;   // standing in it: no ghost through the walls
            ColumnPulseShown = pulse; ColumnDriftShown = drift; GhostFadeShown = ghostFade; ColumnColourShown = col;
            foreach (var m in beaconMats) { m.SetColor("_Colour", col); m.SetFloat("_Pulse", pulse); m.SetFloat("_Drift", drift); }
            beaconMat.SetFloat("_Fade", 1f); beaconGhost.SetFloat("_Fade", ghostFade);
            fillMat.SetColor("_BaseColor", paused ? Color.Lerp(col, Color.grey, 0.6f) : col);
            fillMat.SetColor("_EmissionColor", (paused ? Color.grey : col) * (paused ? 0.6f : 2.2f));
            // the edge and the wall: brighter while I am outside, the charge filling the wall from the floor up
            float strength = WallStrength(r, local);
            float edgeGlow = Mathf.Lerp(1.2f, 3f, (strength - WallInside) / (WallOutside - WallInside));
            if (preview > 0.001f) { strength = WallOutside * PreviewStrength * preview; edgeGlow = 3f * PreviewEdge * preview; }
            WallStrengthShown = strength;
            edgeMat.SetColor("_BaseColor", col);
            edgeMat.SetColor("_EmissionColor", col * edgeGlow);
            TickField(r, col, strength, WallPulse(r, t, calm), calm);
            if (preview > 0.001f) fieldMat.SetFloat(RadiusId, zr);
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
            fillArc.gameObject.SetActive(on); edgeLine.gameObject.SetActive(on); wall.gameObject.SetActive(on);
        }

        void BuildExtract()
        {
            var sh = Feel.HlPalette.PodBeacon;
            beaconMat = BeaconMat(sh, "extract column", false, false); beaconGhost = BeaconMat(sh, "extract column ghost", false, true);
            beaconMats = new[] { beaconMat, beaconGhost };   // the zone has no floor ring quad (rec 3): edge line, fill arc and dome only
            beaconMat.SetFloat("_Height", BeaconHeight); beaconGhost.SetFloat("_Height", BeaconHeight);
            var c = GameObject.CreatePrimitive(PrimitiveType.Cylinder); var cyl = c.GetComponent<MeshFilter>().sharedMesh; Gone(c);
            beacon = Part("extract beacon", cyl, beaconMat, beaconGhost);
            fillMat = ArcMat("extract fill"); fillMesh = new Mesh { name = "extract fill" }; fillArc = Arc("extract fill", fillMesh, fillMat);
            edgeMat = ArcMat("extract edge"); edgeMesh = new Mesh { name = "extract edge" }; edgeLine = Arc("extract edge", edgeMesh, edgeMat);
            BuildArc(edgeMesh, FillSegments, EdgeInner, EdgeOuter);
            BuildField();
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
    }
}
