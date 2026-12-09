using Hardlight.Runtime.Feel;
using Hardlight.Runtime.Ui;
using System.Collections.Generic;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.UI;
using PInk = Hardlight.InkKit.Ink;

namespace Hardlight.Runtime.Mission
{
    /// <summary>The Liberation zone's look (S1, plain): colours and sizes the EditMode tests and the juicer read.</summary>
    public static class LiberationLook
    {
        public static readonly Color Idle = StatePalette.Bone, Filling = PInk.Cyan, Held = HlPalette.GovGlow, Ours = PInk.Pink;
        public const float Lift = 0.15f, LineWidth = 0.6f, ArcWidth = 1.4f, FillAlpha = 0.16f, StampTime = 4f;
        public const int ArcSegments = 24;
        /// GDD-D214 (5): a standing State camera's world marker: a camera glyph, CAMERA and its ground metres over the lens, an arrow down at it;
        /// off screen the arrow at the screen's edge points the way (PodWatch.EdgeArrow). S7 juice (review minor 10): State red only as the
        /// outline round gunmetal and bone, smaller than the wave call, so it never reads as the solid red incoming arrow.
        public static readonly Color Camera = HlPalette.GovGlow, CamFill = HlPalette.Hex("3b4048"), CamWordColour = StatePalette.Bone;
        public const float CamLift = 2.5f, CamArrowMargin = 120f;
        public const int CamFont = 18;
        public static readonly Vector2 CamArrowSize = new Vector2(22f, 16f), CamGlyphSize = new Vector2(20f, 13f);
        /// GDD-D214 (2): a broken camera's sector on the ring: dim slate, dashed, thinner than the incoming arc and just inside the ring (the
        /// incoming arc sits outside it), steady once faded in: "that side is dark", never "the next wave comes from here".
        public static readonly Color Broken = new Color(0.54f, 0.58f, 0.64f, 0.55f);   // the slate detail wash (#8a93a3) at 55%
        public const float BrokenWidth = 0.8f, BrokenInset = 1.2f, BrokenDash = 0.35f;
        public const string CamWord = "CAMERA";
        public const float CamBoxHalfW = 100f, CamBoxHalfH = 50f;   // the marker's box (its word 200 wide, 38 above the arrow), canvas units, kept out of the HUD plates
        public static string CamText(int metres) => metres + " M";   // kr0 2026-12-03: no CAMERA word over the marker; its glyph and colour say what it is
        /// kr0 2026-12-02 (First Light report b5608543): once the waves start the zone is marked in the world: a cyan arrow and "ZONE · n M" over its centre,
        /// at the screen's edge pointing the way while it is off screen; it goes once the pilot is inside the ring.
        public static readonly Color ZoneMark = PInk.Cyan;
        public const string ZoneWord = "ZONE";
        public const float ZoneLift = 8f, ZoneArrowMargin = 120f;
        public static readonly Vector2 ZoneArrowSize = new Vector2(34f, 26f);
        public static string ZoneText(int metres) => ZoneWord + " · " + metres + " M";
        /// The zone marker shows in First Light's Waves phase until LIBERATED, while the pilot is outside the ring.
        public static bool ZoneMarkShown(Raid r, float distToCentre) => r != null && r.FlOn && !r.Liberated && r.FlPhase == FlPhase.Waves && r.State == RaidState.Playing && distToCentre > r.LibR;

        /// <summary>The ring's colour now: pink once LIBERATED, red while a unit holds the fill, cyan while it fills, bone otherwise.</summary>
        public static Color Ring(Raid r)
        {
            if (r.Liberated) return Ours;
            if (r.LibHeld && !r.LibCamsWait) return Held;   // S7 review minor 4: in the camera wait the fill cannot move, so a patrol inside is no loss
            if (r.LibInside > 0 && r.LibFill < r.LibCap - 1e-5f && r.LibNext == 0 && r.Breather <= 0) return Filling;
            return Idle;
        }
    }

    // GDD-D208 (S1): the Liberation zone in the world. A ring of the zone's radius on its floor with a disc that grows with the fill, a red arc
    // on the ring over the called sector while a wave is incoming. The top line is the HUD's objective strip now (GDD-D211, S4: Ui.ObjectiveStrip;
    // a wave held is its toast); the LIBERATED stamp stays here, under the toast band so it never overlaps the strip or a toast. Views only (TDD-D16):
    // it reads the Raid and its events and writes nothing back. Polish (the juicer's LiberationFx): the arc's edge arrow, the stamp's punch,
    // the ring flipping pink with a Krew line, the bounty counting up.
    public sealed class LiberationZoneView : MonoBehaviour
    {
        HlRunner runner;
        Raid bound;
        Transform world;
        GroundShape ring;
        LineRenderer arc; Material arcMat;
        Canvas canvas; Text stamp;
        float stampT;
        readonly Vector3[] arcPts = new Vector3[LiberationLook.ArcSegments + 1];
        sealed class CamMark { public RectTransform Rt; public Image Arrow, Glyph, Lens; public Text Label; public int Metres = -1; public float Fall = -1f; }
        RectTransform zoneRt; Image zoneArrow; Text zoneLabel; int zoneMetres = -1;
        /// The zone marker is up now (tests).
        public bool ZoneMarkUp => zoneRt != null && zoneRt.gameObject.activeSelf;
        public string ZoneMarkText => zoneLabel != null ? zoneLabel.text : "";
        readonly List<CamMark> camMarks = new List<CamMark>();
        Material brokenMat; Texture2D dashTex;
        readonly List<LineRenderer> brokenArcs = new List<LineRenderer>();   // one per camera, lit while it is broken
        readonly List<float> brokenAge = new List<float>();
        readonly List<int> sectors = new List<int>();

        /// The broken-sector arcs on the ring now (tests: one per broken camera, GDD-D214 (2)).
        public int BrokenArcsShown { get { int n = 0; foreach (var a in brokenArcs) if (a.enabled) n++; return n; } }
        /// The incoming arc's and a broken arc's colours and widths (tests: they never match).
        public Color IncomingColour => arc != null ? arc.startColor : default;
        public Color BrokenColour(int i) => i < brokenArcs.Count ? brokenArcs[i].startColor : default;
        public float BrokenWidth(int i) => i < brokenArcs.Count ? brokenArcs[i].widthMultiplier : 0f;
        public float IncomingWidth => arc != null ? arc.widthMultiplier : 0f;

        /// The camera markers shown now, and those of them on the screen's edge (tests).
        public int CamMarksShown { get { int n = 0; foreach (var c in camMarks) if (c.Rt.gameObject.activeSelf) n++; return n; } }

        /// The stamp now (tests).
        public string StampText => stamp != null && stampT > 0f ? stamp.text : "";
        public bool ArcShown => arc != null && arc.enabled;

        public static bool Active(Raid r) => r != null && r.Spec != null && r.Spec.Kind == RaidKind.Liberation;

        /// QA-4 (2026-11-30): the raid's screen layer shows only with the HUD up. An abandoned raid keeps State Playing, and a co-op HostLeft
        /// leaves its raid behind; both go to the garage, where the camera markers stayed drawn. Null runner (tests): on. Tests can set it.
        public System.Func<bool> HudShown;
        bool HudOn => HudShown != null ? HudShown() : runner == null || (runner.Hud != null && runner.Hud.gameObject.activeInHierarchy);
        /// The zone shows now: a live raid or a LIBERATED block (the ring); its screen layer (the stamp, the camera markers) also needs the HUD.
        public static bool Shown(Raid r) => r != null && (r.State == RaidState.Playing || r.Liberated);
        public static bool ScreenShown(Raid r, bool hudOn) => hudOn && Shown(r);
        /// The zone's screen layer (the stamp and the camera markers) is drawn now (tests).
        public bool CanvasShown => canvas != null && canvas.enabled;

        public void Init(HlRunner r, HlFeel f)
        {
            runner = r;
            if (runner != null) runner.SimEvent += OnRunnerEvent;
        }

        void OnRunnerEvent(HlEvent e) => OnSim(e, runner != null ? runner.Raid : null);

        void OnDestroy()
        {
            if (runner != null) runner.SimEvent -= OnRunnerEvent;
            Clear();
        }

        void Update() { if (runner != null) Tick(Time.unscaledDeltaTime, runner.Raid); }

        public void Bind(Raid raid)
        {
            Clear(); bound = raid;
            if (!Active(raid)) return;
            world = new GameObject("liberation zone").transform; world.SetParent(transform, false);
            ring = GroundShape.Make(world, "liberation ring"); ring.Line.widthMultiplier = LiberationLook.LineWidth;
            arcMat = new Material(HlShaderRefs.Find("Sprites/Default")) { name = "liberation incoming arc" };
            arc = new GameObject("incoming arc").AddComponent<LineRenderer>(); arc.transform.SetParent(world, false);
            arc.sharedMaterial = arcMat; arc.useWorldSpace = true; arc.loop = false; arc.widthMultiplier = LiberationLook.ArcWidth;
            arc.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; arc.receiveShadows = false; arc.positionCount = arcPts.Length;
            arc.startColor = arc.endColor = LiberationLook.Held; arc.enabled = false;
            canvas = HlUi.Canvas("liberation line", 11); canvas.transform.SetParent(transform, false);
            var top = (RectTransform)canvas.transform;
            stamp = HlUi.Label(top, "", 56, LiberationLook.Ours, Vector2.zero, new Vector2(1000f, StampH), TextAnchor.MiddleCenter, true, 3f);
            Anchor(stamp.rectTransform, -StampTop);
            stamp.horizontalOverflow = HorizontalWrapMode.Overflow;
            for (int i = 0; i < raid.LibCameras.Count; i++) camMarks.Add(MakeCamMark(top));
            zoneRt = HlUi.Node(top, "zone marker"); zoneRt.anchorMin = zoneRt.anchorMax = Vector2.zero; zoneRt.sizeDelta = Vector2.zero;
            zoneArrow = HlUi.Img(zoneRt, "arrow", HlUi.Down, LiberationLook.ZoneMark, Vector2.zero, LiberationLook.ZoneArrowSize, new Vector2(0.5f, 0.5f));
            zoneArrow.gameObject.AddComponent<Outline>().effectColor = PInk.Ink0;
            zoneLabel = HlUi.Label(zoneRt, LiberationLook.ZoneWord, 24, LiberationLook.ZoneMark, new Vector2(0, 30), new Vector2(240, 30), TextAnchor.MiddleCenter, true, 3f);
            zoneLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            zoneRt.gameObject.SetActive(false);
            dashTex = new Texture2D(2, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Point, name = "liberation broken dashes" };
            dashTex.SetPixel(0, 0, Color.white); dashTex.SetPixel(1, 0, new Color(1, 1, 1, 0)); dashTex.Apply();
            brokenMat = new Material(HlShaderRefs.Find("Sprites/Default")) { name = "liberation broken arc", mainTexture = dashTex };
            for (int i = 0; i < raid.LibCameras.Count; i++)
            {
                var b = new GameObject("broken sector " + i).AddComponent<LineRenderer>(); b.transform.SetParent(world, false);
                b.sharedMaterial = brokenMat; b.useWorldSpace = true; b.loop = false; b.widthMultiplier = LiberationLook.BrokenWidth;
                b.textureMode = LineTextureMode.Tile; b.textureScale = new Vector2(LiberationLook.BrokenDash, 1f);
                b.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; b.receiveShadows = false; b.positionCount = arcPts.Length;
                b.startColor = b.endColor = LiberationLook.Broken; b.enabled = false;
                brokenArcs.Add(b); brokenAge.Add(0f);
            }
        }

        static CamMark MakeCamMark(RectTransform top)
        {
            var rt = HlUi.Node(top, "camera marker"); rt.anchorMin = rt.anchorMax = Vector2.zero; rt.sizeDelta = Vector2.zero;
            // gunmetal arrow and glyph, each ringed in State red; the word in bone with a red edge (the wave call is solid red)
            var arrow = HlUi.Img(rt, "arrow", HlUi.Down, LiberationLook.CamFill, Vector2.zero, LiberationLook.CamArrowSize, new Vector2(0.5f, 0.5f));
            RedEdge(arrow.gameObject);
            var glyph = HlUi.Img(rt, "camera glyph", null, LiberationLook.CamFill, new Vector2(0, 20), LiberationLook.CamGlyphSize, new Vector2(0.5f, 0.5f));
            RedEdge(glyph.gameObject);
            var lens = HlUi.Img(glyph.rectTransform, "lens", NetsightArt.Disc(), LiberationLook.Camera, new Vector2(3f, 0f), new Vector2(7f, 7f), new Vector2(0.5f, 0.5f));
            var label = HlUi.Label(rt, "", LiberationLook.CamFont, LiberationLook.CamWordColour, new Vector2(0, 38), new Vector2(200, 24), TextAnchor.MiddleCenter, false, 2f);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            var o = label.GetComponent<Outline>(); if (o != null) o.effectColor = LiberationLook.Camera;
            rt.gameObject.SetActive(false);
            return new CamMark { Rt = rt, Arrow = arrow, Glyph = glyph, Lens = lens, Label = label };
        }

        /// The stamp's top edge, px down from the canvas top: under the toast band (HlHud.ToastY, its 56 px line) with a gap, so the strip (to
        /// ObjectiveStrip.Bottom), a toast and the stamp never share a band (GF-5, S1 review minor 8).
        public const float StampH = 70f;
        public static float StampTop => HlHud.ToastY(false) + HlHud.ToastH * 0.5f + 8f;

        static void RedEdge(GameObject go) { var o = go.AddComponent<Outline>(); o.effectColor = LiberationLook.Camera; o.effectDistance = new Vector2(2f, -2f); }

        static void Anchor(RectTransform rt, float y) { rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 1f); rt.anchoredPosition = new Vector2(0f, y); }

        void Clear()
        {
            if (world != null) { Kill(world.gameObject); world = null; }
            if (canvas != null) { Kill(canvas.gameObject); canvas = null; }
            if (ring != null) { Kill(ring.LineMat); Kill(ring.FillMat); Kill(ring.Mesh); ring = null; }
            if (arcMat != null) { Kill(arcMat); arcMat = null; }
            if (brokenMat != null) { Kill(brokenMat); brokenMat = null; }
            if (dashTex != null) { Kill(dashTex); dashTex = null; }
            arc = null; stamp = null; stampT = 0f; zoneRt = null; zoneArrow = null; zoneLabel = null; zoneMetres = -1; camMarks.Clear(); brokenArcs.Clear(); brokenAge.Clear();
        }

        static void Kill(Object o) { if (o == null) return; if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }

        /// The one stamp: LIBERATED (a wave held is the HUD's toast now, GDD-D211 (4)).
        public void OnSim(in HlEvent e, Raid raid)
        {
            if (!ReferenceEquals(raid, bound)) Bind(raid);
            if (stamp == null) return;
            if (e.Type == HlEv.Liberated) Stamp(StampWords(e.A), LiberationLook.Ours);
        }

        void Stamp(string s, Color c) { stamp.text = s; stamp.color = c; stampT = LiberationLook.StampTime; }
        /// LIBERATED with the bounty each pilot got (GF-3: the reward is said; the strip says the next step, LIBERATED · EXTRACT ▸ ENTER).
        public static string StampWords(int bounty) => bounty > 0 ? LiberationWords.Liberated + " · +" + bounty + " SCRAP" : LiberationWords.Liberated;

        public void Tick(float dt, Raid raid)
        {
            if (!ReferenceEquals(raid, bound)) Bind(raid);
            if (ring == null) return;
            bool live = Shown(raid);
            ring.Go.SetActive(live); canvas.enabled = ScreenShown(raid, HudOn);   // QA-4: the markers never over the garage or the report
            if (!live) return;
            var c = new Vector3(raid.LibX, raid.LibY + LiberationLook.Lift, raid.LibZ);
            ring.SetRing(c, raid.LibR, raid.LibR * Mathf.Sqrt(Mathf.Clamp01(raid.LibFill)));   // the disc's area grows with the fill
            var col = LiberationLook.Ring(raid);
            ring.Colour(col, new Color(col.r, col.g, col.b, LiberationLook.FillAlpha));
            bool incoming = raid.LibNext > 0 && raid.LibSector >= 0;
            arc.enabled = incoming;
            if (incoming)
            {
                float span = 2f * Mathf.PI / LibTune.Sectors, a0 = raid.LibSector * span, r = raid.LibR + 1f;
                for (int i = 0; i < arcPts.Length; i++) { float a = a0 + span * i / LiberationLook.ArcSegments; arcPts[i] = c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r; }
                arc.SetPositions(arcPts);
            }
            BrokenArcs(dt, raid, c);
            if (stampT > 0f) stampT -= dt;
            stamp.enabled = stampT > 0f;
            CamMarks(dt, raid);
            ZoneMarker(raid);
        }

        // kr0 2026-12-02: the zone marker (see LiberationLook.ZoneMark).
        void ZoneMarker(Raid raid)
        {
            var cam = runner != null ? runner.Cam : null;
            var me = runner != null && raid.Mechs.Count > 0 ? raid.Mechs[Mathf.Clamp(runner.LocalIdx, 0, raid.Mechs.Count - 1)] : null;
            float d = me != null ? Mathf.Sqrt((me.X - raid.LibX) * (me.X - raid.LibX) + (me.Z - raid.LibZ) * (me.Z - raid.LibZ)) : 0f;
            bool show = cam != null && me != null && LiberationLook.ZoneMarkShown(raid, d);
            if (zoneRt.gameObject.activeSelf != show) zoneRt.gameObject.SetActive(show);
            if (!show) return;
            var size = ((RectTransform)canvas.transform).rect.size;
            float sx = Screen.width > 0 ? size.x / Screen.width : 1f, sy = Screen.height > 0 ? size.y / Screen.height : 1f;
            var sp = cam.WorldToScreenPoint(new Vector3(raid.LibX, raid.LibY + LiberationLook.ZoneLift, raid.LibZ));
            bool edge = PodWatch.EdgeArrow(sp, Screen.width, Screen.height, LiberationLook.ZoneArrowMargin * Screen.height / 1080f, out var pos, out float ang);
            if (!edge) pos = new Vector2(sp.x, sp.y);
            else if (Dressing.LookProfile.HudKeep) pos = PodWatch.KeepOutBox(pos, Screen.width, Screen.height, LiberationLook.CamBoxHalfW, LiberationLook.CamBoxHalfH);
            zoneRt.anchoredPosition = new Vector2(pos.x * sx, pos.y * sy);
            zoneArrow.rectTransform.localRotation = Quaternion.Euler(0f, 0f, edge ? ang + 90f : 0f);
            int m = Mathf.RoundToInt(d); if (m != zoneMetres) { zoneMetres = m; zoneLabel.text = LiberationLook.ZoneText(m); }
        }

        // GDD-D214 (2): each broken camera's sector, dim and dashed just inside the ring, for the rest of the raid (D214 gives it no end).
        void BrokenArcs(float dt, Raid raid, Vector3 c)
        {
            LibCamFeel.BrokenSectors(raid, sectors);
            var cs = raid.LibCameras;
            bool calm = FeelSettings.Reduced;
            float span = 2f * Mathf.PI / LibTune.Sectors, r = Mathf.Max(1f, raid.LibR - LiberationLook.BrokenInset);
            for (int i = 0, k = 0; i < brokenArcs.Count; i++)
            {
                var b = brokenArcs[i];
                bool on = i < cs.Count && cs[i].Broken;
                if (!on) { b.enabled = false; brokenAge[i] = 0f; continue; }
                int s = sectors[k++];
                brokenAge[i] += dt;
                var col = LiberationLook.Broken; col.a *= LibCamFeel.ArcAlpha(brokenAge[i], calm);
                b.startColor = b.endColor = col;
                if (!b.enabled)
                {
                    float a0 = s * span;
                    for (int j = 0; j < arcPts.Length; j++) { float a = a0 + span * j / LiberationLook.ArcSegments; arcPts[j] = c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r; }
                    b.SetPositions(arcPts);
                    b.enabled = true;
                }
            }
        }

        // GDD-D214 (5): a marker over each standing camera, an edge arrow when it is off screen; none once it falls or the block is LIBERATED.
        void CamMarks(float dt, Raid raid)
        {
            bool calm = FeelSettings.Reduced;
            var cam = runner != null ? runner.Cam : null;
            var cs = raid.LibCameras;
            var me = runner != null && raid.Mechs.Count > 0 ? raid.Mechs[Mathf.Clamp(runner.LocalIdx, 0, raid.Mechs.Count - 1)] : null;
            var size = ((RectTransform)canvas.transform).rect.size;
            float sx = Screen.width > 0 ? size.x / Screen.width : 1f, sy = Screen.height > 0 ? size.y / Screen.height : 1f;
            for (int i = 0; i < camMarks.Count; i++)
            {
                var k = camMarks[i];
                bool live = raid.State == RaidState.Playing && i < cs.Count;
                // GDD-D213: First Light's box reveals them. QA 2026-12-09 (finding 1): the scout's Trace lights them before the hunt starts (FlFirstLook),
                // and none was on screen in that frame, so their markers and edge arrows show from the Trace on, as vision already draws them
                bool standing = cam != null && live && !cs[i].Broken && (raid.LibCamsShown || raid.FlFirstLook);
                // S7 juice: a marker on screen when its camera breaks collapses where it stood (LibCamFeel), then hides for good
                if (live && cs[i].Broken && k.Fall == -1f && k.Rt.gameObject.activeSelf) k.Fall = 0f;
                if (k.Fall >= 0f)
                {
                    k.Fall += dt;
                    float u = LibCamFeel.CollapseAlpha(k.Fall, calm);
                    if (u <= 0f || !live) { k.Fall = -2f; k.Rt.gameObject.SetActive(false); continue; }   // -2: done
                    var sc = LibCamFeel.CollapseScale(k.Fall, calm); k.Rt.localScale = new Vector3(sc.x, sc.y, 1f);
                    Fade(k, u);
                    continue;
                }
                float seen = TraceIntel.Alpha(TraceIntel.Kind.LibCamera, i);   // GDD-D267: the marker shows while Trace has the camera revealed, fading out
                bool show = standing && seen > 0f;
                if (k.Rt.gameObject.activeSelf != show) k.Rt.gameObject.SetActive(show);
                if (!show) continue;
                k.Arrow.color = A(k.Arrow.color, seen); k.Glyph.color = A(k.Glyph.color, seen); k.Label.color = A(k.Label.color, seen);
                var c = cs[i];
                var sp = cam.WorldToScreenPoint(new Vector3(c.X, c.Y + LiberationLook.CamLift, c.Z));
                bool edge = PodWatch.EdgeArrow(sp, Screen.width, Screen.height, LiberationLook.CamArrowMargin * Screen.height / 1080f, out var pos, out float ang);
                if (!edge) pos = new Vector2(sp.x, sp.y);
                else if (Dressing.LookProfile.HudKeep) pos = PodWatch.KeepOutBox(pos, Screen.width, Screen.height, LiberationLook.CamBoxHalfW, LiberationLook.CamBoxHalfH);   // QA 2026-11-30: off the Alert Level panel and the scrap plate
                k.Rt.anchoredPosition = new Vector2(pos.x * sx, pos.y * sy);
                k.Arrow.rectTransform.localRotation = Quaternion.Euler(0f, 0f, edge ? ang + 90f : 0f);   // the sprite points down: +90 turns it to 0 = right
                int m = me != null ? Mathf.RoundToInt(Mathf.Sqrt((me.X - c.X) * (me.X - c.X) + (me.Z - c.Z) * (me.Z - c.Z))) : -1;
                if (m != k.Metres) { k.Metres = m; k.Label.text = m >= 0 ? LiberationLook.CamText(m) : ""; }
            }
        }

        static void Fade(CamMark k, float a)
        {
            k.Arrow.color = A(k.Arrow.color, a); k.Glyph.color = A(k.Glyph.color, a); k.Lens.color = A(LiberationLook.CamFill, a); k.Label.color = A(k.Label.color, a);   // the lens goes dark
        }
        static Color A(Color c, float a) { c.a = a; return c; }

        /// The markers mid-collapse now (tests).
        public int CamMarksFalling { get { int n = 0; foreach (var c in camMarks) if (c.Fall >= 0f) n++; return n; } }
    }
}
