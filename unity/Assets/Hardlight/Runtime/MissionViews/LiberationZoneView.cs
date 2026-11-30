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
        /// GDD-D214 (5): a standing State camera's world marker: CAMERA and its ground metres over the lens, an arrow down at it; off screen the
        /// arrow at the screen's edge points the way (PodWatch.EdgeArrow). Red: the State's.
        public static readonly Color Camera = HlPalette.GovGlow;
        public const float CamLift = 2.5f, CamArrowMargin = 120f;
        public const string CamWord = "CAMERA";
        public static string CamText(int metres) => CamWord + " · " + metres + " M";

        /// <summary>The ring's colour now: pink once LIBERATED, red while a unit holds the fill, cyan while it fills, bone otherwise.</summary>
        public static Color Ring(Raid r)
        {
            if (r.Liberated) return Ours;
            if (r.LibHeld) return Held;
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
        sealed class CamMark { public RectTransform Rt; public Image Arrow; public Text Label; public int Metres = -1; }
        readonly List<CamMark> camMarks = new List<CamMark>();

        /// The camera markers shown now, and those of them on the screen's edge (tests).
        public int CamMarksShown { get { int n = 0; foreach (var c in camMarks) if (c.Rt.gameObject.activeSelf) n++; return n; } }

        /// The stamp now (tests).
        public string StampText => stamp != null && stampT > 0f ? stamp.text : "";
        public bool ArcShown => arc != null && arc.enabled;

        public static bool Active(Raid r) => r != null && r.Spec != null && r.Spec.Kind == RaidKind.Liberation;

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
        }

        static CamMark MakeCamMark(RectTransform top)
        {
            var rt = HlUi.Node(top, "camera marker"); rt.anchorMin = rt.anchorMax = Vector2.zero; rt.sizeDelta = Vector2.zero;
            var arrow = HlUi.Img(rt, "arrow", HlUi.Down, LiberationLook.Camera, Vector2.zero, new Vector2(30, 22), new Vector2(0.5f, 0.5f));
            arrow.gameObject.AddComponent<Outline>().effectColor = Color.black;
            var label = HlUi.Label(rt, LiberationLook.CamWord, 22, LiberationLook.Camera, new Vector2(0, 26), new Vector2(200, 28), TextAnchor.MiddleCenter, false, 2f);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            rt.gameObject.SetActive(false);
            return new CamMark { Rt = rt, Arrow = arrow, Label = label };
        }

        /// The stamp's top edge, px down from the canvas top: under the toast band (HlHud.ToastY, its 56 px line) with a gap, so the strip (to
        /// ObjectiveStrip.Bottom), a toast and the stamp never share a band (GF-5, S1 review minor 8).
        public const float StampH = 70f;
        public static float StampTop => HlHud.ToastY(false) + HlHud.ToastH * 0.5f + 8f;

        static void Anchor(RectTransform rt, float y) { rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 1f); rt.anchoredPosition = new Vector2(0f, y); }

        void Clear()
        {
            if (world != null) { Kill(world.gameObject); world = null; }
            if (canvas != null) { Kill(canvas.gameObject); canvas = null; }
            if (ring != null) { Kill(ring.LineMat); Kill(ring.FillMat); Kill(ring.Mesh); ring = null; }
            if (arcMat != null) { Kill(arcMat); arcMat = null; }
            arc = null; stamp = null; stampT = 0f; camMarks.Clear();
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
            bool live = raid.State == RaidState.Playing || raid.Liberated;
            ring.Go.SetActive(live); canvas.enabled = live;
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
            if (stampT > 0f) stampT -= dt;
            stamp.enabled = stampT > 0f;
            CamMarks(raid);
        }

        // GDD-D214 (5): a marker over each standing camera, an edge arrow when it is off screen; none once it falls or the block is LIBERATED.
        void CamMarks(Raid raid)
        {
            var cam = runner != null ? runner.Cam : null;
            var cs = raid.LibCameras;
            var me = runner != null && raid.Mechs.Count > 0 ? raid.Mechs[Mathf.Clamp(runner.LocalIdx, 0, raid.Mechs.Count - 1)] : null;
            var size = ((RectTransform)canvas.transform).rect.size;
            float sx = Screen.width > 0 ? size.x / Screen.width : 1f, sy = Screen.height > 0 ? size.y / Screen.height : 1f;
            for (int i = 0; i < camMarks.Count; i++)
            {
                var k = camMarks[i];
                bool show = cam != null && i < cs.Count && !cs[i].Broken && raid.State == RaidState.Playing && raid.LibCamsShown;   // GDD-D213: First Light's box reveals them
                if (k.Rt.gameObject.activeSelf != show) k.Rt.gameObject.SetActive(show);
                if (!show) continue;
                var c = cs[i];
                var sp = cam.WorldToScreenPoint(new Vector3(c.X, c.Y + LiberationLook.CamLift, c.Z));
                bool edge = PodWatch.EdgeArrow(sp, Screen.width, Screen.height, LiberationLook.CamArrowMargin * Screen.height / 1080f, out var pos, out float ang);
                if (!edge) pos = new Vector2(sp.x, sp.y);
                k.Rt.anchoredPosition = new Vector2(pos.x * sx, pos.y * sy);
                k.Arrow.rectTransform.localRotation = Quaternion.Euler(0f, 0f, edge ? ang + 90f : 0f);   // the sprite points down: +90 turns it to 0 = right
                int m = me != null ? Mathf.RoundToInt(Mathf.Sqrt((me.X - c.X) * (me.X - c.X) + (me.Z - c.Z) * (me.Z - c.Z))) : -1;
                if (m != k.Metres) { k.Metres = m; k.Label.text = m >= 0 ? LiberationLook.CamText(m) : LiberationLook.CamWord; }
            }
        }
    }
}
