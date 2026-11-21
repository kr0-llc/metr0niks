using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using PInk = Hardlight.InkKit.Ink;

namespace Hardlight.Runtime.Mission
{
    // The Strike's world (GDD-D129, Foundry op 2 hand-off B): a beacon over each of the three sites, the compound's outline, a plant zone under every
    // standing support, the planted charge and its shrinking fuse ring, and the pickup's column and ring. Views only (TDD-D16): it reads the Raid's
    // Strikes, the mission layout and the events, and writes nothing back. Look (plan item 3): bone = open and quiet, State red = alert, crew pink =
    // the charge (pink only for the charge), cyan = ours and the way out, grey = done. Inert unless the raid is a Strike.

    /// <summary>The state a site's beacon shows.</summary>
    public enum SiteLook { Open, Alert, Planted, Blown }

    /// <summary>Pure numbers and colours behind the Strike's look; the EditMode tests read them.</summary>
    public static class StrikeLook
    {
        public const float ColumnHeight = 120f, PickupHeight = 260f, BlownHeight = 18f;
        public const float ColumnWidth = 2.4f, ColumnWiden = 0.012f;                 // metres; widened with distance so a site reads across the district (DistrictView.WidthAt)
        public const float BlownNarrow = 0.6f, PulseHz = 1.6f;                       // a planted beacon breathes at 1.6 Hz: under 2 Hz, never a strobe
        public const float LineWidth = 0.5f, Lift = 0.2f, ChargeMin = 0.6f, ChargeMax = 5f, FlashHz = 3f;
        public const float FillOpen = 0.07f, FillReach = 0.2f;
        public static readonly Color Bone = StatePalette.Bone, Alert = Feel.HlPalette.GovGlow, Plant = PInk.Pink, Ours = PInk.Cyan, Done = StatePalette.Grey;

        public static SiteLook StateOf(StrikeSite s)
        {
            if (s.State == StrikeSite.Blown) return SiteLook.Blown;
            if (s.State == StrikeSite.Planted) return SiteLook.Planted;
            return s.G != null && s.G.Alerted ? SiteLook.Alert : SiteLook.Open;
        }

        public static Color BeaconColour(SiteLook st)
        {
            switch (st)
            {
                case SiteLook.Alert: return Alert;
                case SiteLook.Planted: return Plant;
                case SiteLook.Blown: return Done;
                default: return Bone;
            }
        }

        /// <summary>The beacon's colour, height and pulse (0 to 1) for a state at time t; reduced effects hold the pulse still.</summary>
        public static Color Beacon(SiteLook st, float t, bool reduced, out float height, out float pulse)
        {
            height = st == SiteLook.Blown ? BlownHeight : ColumnHeight;
            pulse = st == SiteLook.Planted && !reduced ? 0.65f + 0.35f * Mathf.Sin(t * 2f * Mathf.PI * PulseHz) : st == SiteLook.Blown ? 0.4f : 0.8f;
            return BeaconColour(st);
        }

        /// <summary>Where a site's beacon starts (fix round W): on the top solid voxel over its anchor, so a beacon over the smelter's roof rises
        /// from that roof and never draws through it from the street; the street top (world y 1) where nothing stands over the anchor.</summary>
        public static float BeaconBase(VoxelGrid g, float x, float z)
        {
            if (g == null) return 0f;
            int cx = Mathf.FloorToInt(x), cz = Mathf.FloorToInt(z);
            if (cx < 0 || cz < 0 || cx >= g.W || cz >= g.D) return 0f;
            for (int y = g.H - 1; y >= 0; y--) if (g.Get(cx, y, cz) != 0) return y + 1;
            return 0f;
        }

        public static float WidthAt(float metres, SiteLook st) => (ColumnWidth + Mathf.Max(0f, metres) * ColumnWiden) * (st == SiteLook.Blown ? BlownNarrow : 1f);

        /// <summary>The fuse ring's radius: full at the plant, down to a small ring at the blast.</summary>
        public static float ChargeRadius(float fuse, float fuseTime) => Mathf.Lerp(ChargeMin, ChargeMax, fuseTime <= 0f ? 0f : Mathf.Clamp01(fuse / fuseTime));

        /// <summary>The charge's colour: crew pink, flashing State red while an enemy stands on it (a steady red with reduced effects).</summary>
        public static Color ChargeColour(float disarm, float t, bool reduced)
        {
            if (disarm <= 0f) return Plant;
            bool on = reduced || Mathf.Sin(t * 2f * Mathf.PI * FlashHz) >= 0f;
            return on ? Alert : Color.Lerp(Alert, StatePalette.Gunmetal, 0.6f);
        }

        /// <summary>The outline's colour for a state (the compound's rectangle, line only).</summary>
        public static Color OutlineColour(SiteLook st) => BeaconColour(st);

        /// <summary>A leg's plant zone: the support chunk's footprint grown by plantR (the sim's own reach), corners round the rectangle.</summary>
        public static void ZoneCorners(Chunk c, float plantR, float y, Vector3[] k)
        {
            float x0 = c.MinX - plantR, x1 = c.MaxX + 1 + plantR, z0 = c.MinZ - plantR, z1 = c.MaxZ + 1 + plantR;
            k[0] = new Vector3(x0, y, z0); k[1] = new Vector3(x0, y, z1); k[2] = new Vector3(x1, y, z1); k[3] = new Vector3(x1, y, z0);
        }

        /// <summary>True while the mech could plant on this leg now (the sim's plantTarget test for one leg).</summary>
        public static bool InReach(Raid r, StrikeSite s, int leg, Mech m)
        {
            if (m == null || m.Dead || leg < 0 || leg >= s.Chunks.Count || s.Chunks[leg] < 0) return false;
            return Raid.ReachSq(r.District.Chunks[s.Chunks[leg]], m.X, m.Z) <= r.Tune.PlantR * r.Tune.PlantR && Mathf.Abs(m.Y - s.Legs[leg][1]) <= 8f;
        }

        public static bool Standing(Raid r, StrikeSite s, int leg)
        {
            if (leg < 0 || leg >= s.Chunks.Count || s.Chunks[leg] < 0) return false;
            var st = r.District.Chunks[s.Chunks[leg]].State;
            return st == ChunkState.Standing || st == ChunkState.Creaking;
        }
    }

    /// <summary>Draws the Strike's world. Created by HlFeel. runner and feel may be null (EditMode tests): then Bind, OnSim and Tick take the raid.</summary>
    public sealed class StrikeView : MonoBehaviour
    {
        sealed class SiteViz
        {
            public StrikeSite S; public Site Area; public Transform Column; public Material Near, Ghost;
            public GroundShape Outline, ChargeRing; public readonly List<GroundShape> Zones = new List<GroundShape>();
            public Transform Charge; public Material ChargeMat; public SiteLook Look; public Color Col; public float Base;
        }

        HlRunner runner; HlFeel feel; Raid bound; bool built;
        readonly List<SiteViz> sites = new List<SiteViz>();
        readonly List<Object> owned = new List<Object>();
        readonly Vector3[] quad = new Vector3[4];
        BeaconLatePass latePass; bool lateHooked;
        /// <summary>The late pass that draws the near shafts after the ink and fog passes (null until the first build).</summary>
        public BeaconLatePass LatePass => latePass;
        Transform root, pickupColumn; Material pickNear, pickGhost; GroundShape pickupRing;
        float t;
        StrikeHud hud;

        public bool Active { get; private set; }
        public int SiteCount => sites.Count;
        public int ObjectCount => root != null ? root.childCount : 0;
        public int Toasts { get; private set; }
        public string LastToast { get; private set; } = "";
        public int Blasts { get; private set; }
        public StrikeHud Hud => hud;
        /// <summary>False while photo mode hides the Strike's world guides (HlPhoto); each part keeps its own state under it.</summary>
        public bool GuidesShown => root != null && root.gameObject.activeSelf;
        public float BeaconBaseOf(int i) => sites[i].Base;
        /// <summary>True when site i's near shaft draws blended (no halftone cutout).</summary>
        public bool BeaconBlended(int i) => sites[i].Near.GetFloat("_Cutout") < 0.5f && sites[i].Near.GetFloat("_Dst") == 10f;
        public bool PickupShown => pickupColumn != null && pickupColumn.gameObject.activeSelf;
        public float PickupRingRadius => pickupRing != null && pickupRing.Go.activeSelf ? pickupRing.Radius : 0f;
        public bool BeaconShown(int i) => i < sites.Count && sites[i].Column.gameObject.activeSelf;
        public float BeaconHeightOf(int i) => sites[i].Column.localScale.y * 2f;
        public Color BeaconColourOf(int i) => sites[i].Col;
        public SiteLook LookOf(int i) => sites[i].Look;
        public bool OutlineShown(int i) => i < sites.Count && sites[i].Outline.Go.activeSelf;
        public int ZonesShown(int i) { int n = 0; if (i < sites.Count) foreach (var z in sites[i].Zones) if (z.Go.activeSelf) n++; return n; }
        public Color ZoneLine(int i, int k) => sites[i].Zones[k].Line.startColor;
        public bool ChargeShown(int i) => i < sites.Count && sites[i].Charge.gameObject.activeSelf;
        public float ChargeRingRadius(int i) => sites[i].ChargeRing.Radius;
        public Color ChargeColourOf(int i) => sites[i].ChargeRing.Line.startColor;

        public void Init(HlRunner r, HlFeel f)
        {
            runner = r; feel = f;
            hud = StrikeHud.Create(transform);
        }

        void OnEnable() { if (runner != null) runner.SimEvent += OnSimEvent; }
        void Start() { if (runner != null) { runner.SimEvent -= OnSimEvent; runner.SimEvent += OnSimEvent; } }
        void OnDisable() { if (runner != null) runner.SimEvent -= OnSimEvent; }
        void OnDestroy() { Release(); }

        void OnSimEvent(HlEvent e) => OnSim(e, runner != null ? runner.Raid : null);

        void Update()
        {
            if (runner == null) return;
            Tick(Time.unscaledDeltaTime, runner.Raid, runner.LocalIdx);
        }

        /// <summary>Forget everything drawn (the raid ended or changed).</summary>
        public void Clear()
        {
            Release(); bound = null; built = false; Active = false; Toasts = 0; LastToast = ""; Blasts = 0;
            if (hud != null) hud.Clear();
        }

        void Release()
        {
            foreach (var s in sites)
            {
                if (s.Outline != null) s.Outline.Destroy();
                if (s.ChargeRing != null) s.ChargeRing.Destroy();
                foreach (var z in s.Zones) z.Destroy();
            }
            if (pickupRing != null) pickupRing.Destroy();
            if (lateHooked) RenderPipelineManager.beginCameraRendering -= EnqueueLate;
            lateHooked = false;
            if (latePass != null) latePass.Items.Clear();
            foreach (var o in owned) Kill(o);
            owned.Clear(); sites.Clear();
            if (root != null) Kill(root.gameObject);
            root = null; pickupColumn = null; pickupRing = null; pickNear = pickGhost = null;
        }

        static void Kill(Object o) { if (o == null) return; if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }

        /// <summary>Rebuild for this raid. Inert (builds nothing) unless it is a Strike; the sites come on the first tick that has them.</summary>
        public void Bind(Raid raid)
        {
            Release(); built = false; bound = raid; t = 0f;
            Active = raid != null && raid.Spec != null && raid.Spec.Kind == RaidKind.Strike;
            if (hud != null) hud.Clear();
            if (!Active) return;
            root = new GameObject("strike world").transform; root.SetParent(transform, false);
            if (raid.Strikes.Count > 0) BuildSites(raid);
        }

        void BuildSites(Raid raid)
        {
            built = true;
            var M = raid.Level != null ? raid.Level.Mission : null;
            for (int i = 0; i < raid.Strikes.Count; i++)
            {
                var s = raid.Strikes[i];
                var v = new SiteViz { S = s };
                if (M != null && M.Strike != null && i < M.Strike.Length) v.Area = M.Strike[i];
                else v.Area = new Site { X = (int)(s.G.X - 8), Z = (int)(s.G.Z - 8), W = 16, D = 16 };
                float baseY = s.Legs.Count > 0 ? s.Legs[0][1] : 0f;
                // the beacon: an opaque cutout column and its ghost seen through buildings (the extract column's recipe)
                v.Near = BeaconMat("strike beacon " + i, false); v.Ghost = BeaconMat("strike beacon ghost " + i, true);
                v.Column = Part("site beacon " + i, v.Near, v.Ghost);
                LateAdd(v.Column, v.Near);
                // the compound outline: line only
                v.Outline = Shape("site outline " + i); v.Outline.Line.widthMultiplier = StrikeLook.LineWidth;
                var r = v.Area;
                quad[0] = new Vector3(r.X, baseY + StrikeLook.Lift, r.Z); quad[1] = new Vector3(r.X, baseY + StrikeLook.Lift, r.Z + r.D);
                quad[2] = new Vector3(r.X + r.W, baseY + StrikeLook.Lift, r.Z + r.D); quad[3] = new Vector3(r.X + r.W, baseY + StrikeLook.Lift, r.Z);
                v.Outline.SetQuad(quad); v.Outline.Fill.enabled = false;
                // a plant zone per leg
                for (int k = 0; k < s.Legs.Count; k++)
                {
                    var z = Shape("plant zone " + i + "." + k); z.Line.widthMultiplier = StrikeLook.LineWidth;
                    if (s.Chunks[k] >= 0) { StrikeLook.ZoneCorners(raid.District.Chunks[s.Chunks[k]], raid.Tune.PlantR, s.Legs[k][1] + StrikeLook.Lift * 0.75f, quad); z.SetQuad(quad); }
                    v.Zones.Add(z);
                }
                // the charge: a pink box and the fuse ring
                v.ChargeMat = LitMat("strike charge " + i, StrikeLook.Plant, 2.2f);
                var box = GameObject.CreatePrimitive(PrimitiveType.Cube); var mesh = box.GetComponent<MeshFilter>().sharedMesh; Kill(box);
                v.Charge = new GameObject("charge " + i, typeof(MeshFilter), typeof(MeshRenderer)).transform; v.Charge.SetParent(root, false);
                v.Charge.GetComponent<MeshFilter>().sharedMesh = mesh;
                var mr = v.Charge.GetComponent<MeshRenderer>(); mr.sharedMaterial = v.ChargeMat; mr.shadowCastingMode = ShadowCastingMode.Off;
                v.Charge.localScale = new Vector3(1.1f, 0.9f, 1.1f);
                v.ChargeRing = Shape("charge ring " + i); v.ChargeRing.Line.widthMultiplier = StrikeLook.LineWidth;
                v.Charge.gameObject.SetActive(false); v.ChargeRing.Go.SetActive(false);
                v.Look = SiteLook.Open;
                sites.Add(v);
            }
            // the pickup: a cyan column 260 m tall and a ring, off until it lights
            pickNear = BeaconMat("pickup column", false); pickGhost = BeaconMat("pickup column ghost", true);
            pickupColumn = Part("pickup column", pickNear, pickGhost);
            LateAdd(pickupColumn, pickNear);
            pickupRing = Shape("pickup ring"); pickupRing.Line.widthMultiplier = StrikeLook.LineWidth * 1.4f;
            pickupColumn.gameObject.SetActive(false); pickupRing.Go.SetActive(false);
        }

        // ---- parts

        // The near shaft is drawn after the fog by BeaconLatePass; only the occluded ghost stays a normal renderer (queue 3051).
        void LateAdd(Transform col, Material near)
        {
            if (latePass == null) latePass = new BeaconLatePass();
            latePass.Items.Add(new BeaconLatePass.Item { T = col, Mat = near, Mesh = PrimitiveMeshes.Get(PrimitiveType.Cylinder) });
            if (!lateHooked && Application.isPlaying) { RenderPipelineManager.beginCameraRendering += EnqueueLate; lateHooked = true; }
        }

        void EnqueueLate(ScriptableRenderContext ctx, Camera cam)
        {
            if (latePass == null || cam.cameraType != CameraType.Game) return;
            cam.GetUniversalAdditionalCameraData().scriptableRenderer?.EnqueuePass(latePass);
        }

        Transform Part(string name, Material near, Material ghost)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)); go.transform.SetParent(root, false);
            go.GetComponent<MeshFilter>().sharedMesh = PrimitiveMeshes.Get(PrimitiveType.Cylinder);
            var mr = go.GetComponent<MeshRenderer>(); mr.sharedMaterials = new[] { ghost };   // the near shaft is drawn by BeaconLatePass (after the ink pass and the fog), see LateAdd
            mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
            go.SetActive(false);
            return go.transform;
        }

        GroundShape Shape(string name)
        {
            var s = GroundShape.Make(root, name);
            s.Go.SetActive(false);
            return s;
        }

        Material BeaconMat(string name, bool ghost)
        {
            var sh = Feel.HlPalette.PodBeacon;
            if (sh == null) sh = HlShaderRefs.Find("Sprites/Default");
            var m = new Material(sh) { name = name };
            // fix round W (final captures): the near shaft is alpha blended, not the extract column's halftone cutout, so its fading ladder
            // reads as a light at street height and not as columns of dithered white squares; the ghost behind buildings is unchanged
            m.SetFloat("_Ring", 0f); m.SetFloat("_Ghost", ghost ? 1f : 0f);
            m.SetFloat("_Cutout", 0f); m.SetFloat("_ZTest", ghost ? 5f : 4f); m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Src", 5f); m.SetFloat("_Dst", 10f);
            m.renderQueue = ghost ? 3051 : 3050;
            owned.Add(m);
            return m;
        }

        Material LitMat(string name, Color c, float glow)
        {
            var sh = Feel.HlPalette.Lit != null ? Feel.HlPalette.Lit : HlShaderRefs.Find("Sprites/Default");
            var m = new Material(sh) { name = name };
            m.SetFloat("_Grime", 0f); m.SetFloat("_SeeThrough", 0f); m.EnableKeyword("_EMISSION");
            m.SetColor("_BaseColor", c); m.SetColor("_EmissionColor", c * glow);
            owned.Add(m);
            return m;
        }

        // ---- events

        public void OnSim(in HlEvent e, Raid raid)
        {
            if (raid == null || raid.Spec == null || raid.Spec.Kind != RaidKind.Strike) return;
            if (!ReferenceEquals(raid, bound)) Bind(raid);
            if (!built && raid.Strikes.Count > 0) BuildSites(raid);
            switch (e.Type)
            {
                case HlEv.SiteAlert: case HlEv.QuietBonus: case HlEv.ChargeDisarmed: case HlEv.FinalResponse:
                    {
                        var s = StrikeHudText.ToastFor(e, raid, out var col);
                        if (s != null) { Toasts++; LastToast = s; if (hud != null) hud.Toast(s, col); }
                        break;
                    }
                case HlEv.ChargeBlown:
                    {
                        Blasts++;
                        if (feel != null && feel.Bursts != null)
                        {
                            var at = new Vector3(e.X, e.Y, e.Z);
                            bool reduced = FeelSettings.Reduced;
                            feel.Bursts.Floor(at.y - 0.5f);
                            feel.Bursts.Emit(Burst.Dust, at + Vector3.up * 0.5f, ThrowFeel.Count(18, reduced), Vector3.zero, 3f);
                        }
                        break;
                    }
            }
        }

        // ---- per frame

        public void Tick(float dt, Raid raid, int local)
        {
            if (raid == null || raid.Spec == null || raid.Spec.Kind != RaidKind.Strike) { if (Active) { Release(); Active = false; bound = null; if (hud != null) hud.Clear(); } return; }
            if (!ReferenceEquals(raid, bound)) Bind(raid);
            if (!built && raid.Strikes.Count > 0) BuildSites(raid);
            t += dt;
            bool reduced = FeelSettings.Reduced;
            var cam = runner != null ? runner.Cam : null;
            var m = local >= 0 && local < raid.Mechs.Count ? raid.Mechs[local] : null;
            foreach (var v in sites) UpdateSite(v, raid, m, cam, reduced);
            UpdatePickup(raid, cam);
            if (root != null && root.gameObject.activeSelf == HlPhoto.On) root.gameObject.SetActive(!HlPhoto.On);   // photo mode: every guide off, each part's state kept
            if (hud != null)
            {
                bool hidden = HlPhoto.On || (runner != null && (runner.CameraFree || runner.Hud == null || !runner.Hud.StreetShown));
                hud.Tick(raid, local, dt, cam, !hidden);
            }
        }

        void UpdateSite(SiteViz v, Raid raid, Mech m, Camera cam, bool reduced)
        {
            var s = v.S; var st = StrikeLook.StateOf(s); v.Look = st;
            v.Base = StrikeLook.BeaconBase(raid.District != null ? raid.District.Grid : null, s.G.X, s.G.Z);   // the roof over the anchor as it stands now
            var centre = new Vector3(s.G.X, v.Base, s.G.Z);
            var col = StrikeLook.Beacon(st, t, reduced, out float h, out float pulse);
            float dist = cam != null ? Vector3.Distance(cam.transform.position, centre) : 0f;
            float w = StrikeLook.WidthAt(dist, st); v.Col = col;
            SetBeacon(v.Near, col, pulse, h, v.Base, reduced); SetBeacon(v.Ghost, col, pulse, h, v.Base, reduced);
            v.Column.gameObject.SetActive(true);
            v.Column.position = centre + Vector3.up * (h * 0.5f); v.Column.localScale = new Vector3(w, h * 0.5f, w);
            // the outline follows the state; a blown site's outline stays, grey
            v.Outline.Go.SetActive(true);
            var oc = StrikeLook.OutlineColour(st); oc.a = st == SiteLook.Blown ? 0.5f : 0.9f;
            v.Outline.Colour(oc, Color.clear);
            // plant zones: a standing leg of an open site; cyan while the local mech is in reach
            for (int k = 0; k < v.Zones.Count; k++)
            {
                var z = v.Zones[k];
                bool on = s.State == StrikeSite.Open && StrikeLook.Standing(raid, s, k);
                if (z.Go.activeSelf != on) z.Go.SetActive(on);
                if (!on) continue;
                bool reach = StrikeLook.InReach(raid, s, k, m);
                var zc = reach ? StrikeLook.Ours : StrikeLook.Bone;
                var fill = zc; fill.a = reach ? StrikeLook.FillReach : StrikeLook.FillOpen; zc.a = 0.85f;
                z.Colour(zc, fill);
            }
            // the charge: pink box and a ring that shrinks with the fuse, red and flashing while an enemy stands on it
            bool planted = st == SiteLook.Planted && s.Leg >= 0 && s.Leg < s.Legs.Count;
            if (v.Charge.gameObject.activeSelf != planted) { v.Charge.gameObject.SetActive(planted); v.ChargeRing.Go.SetActive(planted); }
            if (planted)
            {
                var c = new Vector3(s.LegX(s.Leg), s.Legs[s.Leg][1] + 0.5f, s.LegZ(s.Leg));
                v.Charge.position = c;
                var cc = StrikeLook.ChargeColour(s.Disarm, t, reduced);
                v.ChargeMat.SetColor("_BaseColor", cc); v.ChargeMat.SetColor("_EmissionColor", cc * 2.2f);
                float r = StrikeLook.ChargeRadius(s.Fuse, raid.Tune.FuseTime);
                v.ChargeRing.Radius = r;
                v.ChargeRing.SetRing(new Vector3(c.x, c.y - 0.5f + StrikeLook.Lift, c.z), r, r);
                var fill = cc; fill.a = 0.12f;
                v.ChargeRing.Colour(cc, fill);
            }
        }

        static void SetBeacon(Material mat, Color col, float pulse, float height, float baseY, bool reduced)
        {
            mat.SetColor("_Colour", col); mat.SetFloat("_Pulse", pulse); mat.SetFloat("_Height", height); mat.SetFloat("_Base", baseY);
            mat.SetFloat("_Drift", reduced ? 0f : 1f); mat.SetFloat("_Fade", 1f);
        }

        void UpdatePickup(Raid raid, Camera cam)
        {
            if (pickupColumn == null) return;
            bool on = raid.PickupOn;
            if (pickupColumn.gameObject.activeSelf != on) { pickupColumn.gameObject.SetActive(on); pickupRing.Go.SetActive(on); }
            if (!on) return;
            var p = new Vector3(raid.PickupX, raid.PickupY, raid.PickupZ);
            float dist = cam != null ? Vector3.Distance(cam.transform.position, p) : 0f;
            float w = StrikeLook.WidthAt(dist, SiteLook.Open), h = StrikeLook.PickupHeight;
            bool reduced = FeelSettings.Reduced;
            float pulse = reduced ? 0.8f : 0.7f + 0.3f * Mathf.Sin(t * 2f * Mathf.PI * 0.8f);
            SetBeacon(pickNear, StrikeLook.Ours, pulse, h, p.y, reduced); SetBeacon(pickGhost, StrikeLook.Ours, pulse, h, p.y, reduced);
            pickupColumn.position = p + Vector3.up * (h * 0.5f); pickupColumn.localScale = new Vector3(w, h * 0.5f, w);
            float R = raid.Tune.PickupR;
            pickupRing.Radius = R;
            pickupRing.SetRing(p + Vector3.up * StrikeLook.Lift, R, R);
            var ring = StrikeLook.Ours; var fill = ring; fill.a = 0.14f;
            pickupRing.Colour(ring, fill);
        }
    }
}
