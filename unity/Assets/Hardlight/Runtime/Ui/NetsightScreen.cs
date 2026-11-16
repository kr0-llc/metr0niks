using System.Collections.Generic;
using Hardlight.Sim;
using Hardlight.InkKit;
using UnityEngine;
using UnityEngine.UI;
using PInk = Hardlight.InkKit.Ink;
using Metr0niks.Core;

namespace Hardlight.Runtime.Ui
{
    // The Netsight overlay's paper-map layer (Netsight redesign, the juicer's pass): a screen-space canvas under the HUD that turns the
    // hologram into the board's tactical map. Cream paper frame with ink border, corner marks, a title strip, a compass and a legend;
    // a dark wash with a hatch and a vignette in place of the black void; pictogram markers for crew, enemies, pods and marked pillars;
    // the cursor reticle with the hand's cost chips, a denied flash, ink-splat stamps for casts, and a fixed hint strip at the bottom.
    // Views only: it draws what NetsightView hands it and reads nothing it may change.
    public sealed class NetsightScreen : MonoBehaviour
    {
        public static readonly Color Paper = new Color(0.984f, 0.965f, 0.918f), Ink = new Color(0.08f, 0.07f, 0.12f), EnemyRed = new Color(1f, 0.3f, 0.26f), CrewPink = new Color(1f, 0.31f, 0.6f),
            PodCyan = new Color(0.27f, 0.88f, 1f), MarkAmber = new Color(1f, 0.76f, 0.28f), Wash = new Color(0.02f, 0.07f, 0.09f);
        const float DockX = 60f, DockY = 96f, DockStep = 44f;   // the hand and Bandwidth dock: pinned to the screen's bottom-left, above the hint strip, whatever the map does
        // the paper frame keeps pace with the camera blend (NetsightBlend 0.06 / 0.04 s; kr0 2026-11-07: "it should open and close fast";
        // 2026-11-11: "faster and more like an overlay"): it fades and slides in a few frames, no overshoot and no wipe band
        public const float OpenTime = 0.06f, CloseTime = 0.04f, FlapSlide = 40f, PopTime = 0.28f, StampTime = 2.2f, DeniedTime = 0.5f;

        Canvas canvas; Font letter, shout;
        RectTransform root, markers, fx, flapTop, flapBottom, flapLeft, flapRight, compass, compassN; CanvasGroup mapGroup, paperGroup;
        Image reticle, hatch, vignette; Text titleText, hintText, deniedText;
        Sprite panel, ringSprite;
        float t; bool target;                                   // 0 closed .. 1 open
        float deniedT; int deniedPower; string deniedWhy = "";
        string titleShown = "";
        public bool Visible => t > 0f;
        public float Openness => t;

        sealed class Marker
        {
            public RectTransform Rt; public Image Icon, Tick, Ring, Crown; public Text Label; public Image[] Pips; public int Id = int.MinValue; public float Born;
        }
        readonly List<Marker> crew = new List<Marker>(), foes = new List<Marker>(), pods = new List<Marker>(), pillars = new List<Marker>(), holos = new List<Marker>(), flags = new List<Marker>();
        readonly List<Text> labels = new List<Text>(); int labelsUsed;
        sealed class Chip { public RectTransform Rt; public Image Bg, Icon; public Text Text; }
        Image bwBg, bwFill; Text bwText; readonly Image[] previews = new Image[Loadout.HandSize];   // the pinned Bandwidth card and the screen-space radius rings at the cursor
        readonly Chip[] chips = new Chip[Loadout.HandSize];
        sealed class Stamp { public RectTransform Rt; public Image Img, Core; public float T0 = -99, Size; public Color Colour; public Vector3 World; public float Radius; }
        readonly List<Stamp> stamps = new List<Stamp>();
        Camera cam;

        // ---- build

        public static NetsightScreen Create(Transform parent, Font letter, Font shout)
        {
            var go = new GameObject("netsight screen");
            go.transform.SetParent(parent, false);
            var c = go.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 5;
            var sc = go.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1920, 1080); sc.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var s = go.AddComponent<NetsightScreen>(); s.canvas = c; s.letter = letter; s.shout = shout;
            s.Build();
            return s;
        }

        static RectTransform Node(Transform p, string name)
        {
            var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(p, false);
            var rt = (RectTransform)go.transform; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero; return rt;
        }

        // a stretched or anchored rectangle (a paper strip, an ink line)
        static Image Strip(Transform p, string name, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, Color c, Sprite s = null)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image)); go.transform.SetParent(p, false);
            var rt = (RectTransform)go.transform; rt.anchorMin = aMin; rt.anchorMax = aMax; rt.offsetMin = oMin; rt.offsetMax = oMax;
            var img = go.GetComponent<Image>(); img.sprite = s; img.color = c; img.raycastTarget = false;
            return img;
        }

        static Image Box(Transform p, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, Color c, Sprite s = null)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image)); go.transform.SetParent(p, false);
            var rt = (RectTransform)go.transform; rt.anchorMin = rt.anchorMax = anchor; rt.pivot = pivot; rt.anchoredPosition = pos; rt.sizeDelta = size;
            var img = go.GetComponent<Image>(); img.sprite = s; img.color = c; img.raycastTarget = false;
            img.type = s != null && s.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            return img;
        }

        Text Words(Transform p, string text, Font f, int size, Color c, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 box, TextAnchor align, bool outline)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(Text)); go.transform.SetParent(p, false);
            var rt = (RectTransform)go.transform; rt.anchorMin = rt.anchorMax = anchor; rt.pivot = pivot; rt.anchoredPosition = pos; rt.sizeDelta = box;
            var tx = go.GetComponent<Text>(); tx.text = text; tx.font = f; tx.fontSize = size; tx.color = c; tx.alignment = align; tx.supportRichText = true;
            tx.horizontalOverflow = HorizontalWrapMode.Overflow; tx.verticalOverflow = VerticalWrapMode.Overflow; tx.raycastTarget = false;
            if (outline) { var o = go.AddComponent<Outline>(); o.effectColor = Ink; o.effectDistance = new Vector2(2f, -2f); }
            return tx;
        }

        void Build()
        {
            panel = InkUiArt.Panel(); ringSprite = InkUiArt.Ring(6f, 0, 3f);
            root = Node(transform, "root");
            // ground: hatch and vignette over the street, under the markers
            var map = Node(root, "map"); mapGroup = map.gameObject.AddComponent<CanvasGroup>();
            hatch = Strip(map, "hatch", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.27f, 0.88f, 1f, 0.06f), NetsightArt.Hatch()); hatch.type = Image.Type.Tiled;
            vignette = Strip(map, "vignette", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(Wash.r, Wash.g, Wash.b, 0.92f), NetsightArt.Vignette());
            fx = Node(map, "stamps"); markers = Node(map, "markers");
            // the paper frame: four flaps that fold in
            paperGroup = root.gameObject.AddComponent<CanvasGroup>();
            var frame = Node(root, "frame");
            flapTop = Node(frame, "top"); flapBottom = Node(frame, "bottom"); flapLeft = Node(frame, "left"); flapRight = Node(frame, "right");
            var ink = Ink; var paper = Paper;
            Strip(flapTop, "paper", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -22), Vector2.zero, paper);
            Strip(flapTop, "line", new Vector2(0, 1), new Vector2(1, 1), new Vector2(22, -27), new Vector2(-22, -22), ink);
            Strip(flapBottom, "paper", Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, 44), paper);
            Strip(flapBottom, "line", Vector2.zero, new Vector2(1, 0), new Vector2(22, 44), new Vector2(-22, 49), ink);
            Strip(flapLeft, "paper", Vector2.zero, new Vector2(0, 1), new Vector2(0, 44), new Vector2(22, -22), paper);
            Strip(flapLeft, "line", Vector2.zero, new Vector2(0, 1), new Vector2(22, 49), new Vector2(27, -27), ink);
            Strip(flapRight, "paper", new Vector2(1, 0), Vector2.one, new Vector2(-22, 44), new Vector2(0, -22), paper);
            Strip(flapRight, "line", new Vector2(1, 0), Vector2.one, new Vector2(-27, 49), new Vector2(-22, -27), ink);
            // corner marks in pink, just inside the border
            var pk = PInk.Pink;
            foreach (var (ax, ay) in new[] { (0, 0), (1, 0), (0, 1), (1, 1) })
            {
                var host = ay == 1 ? (ax == 0 ? flapTop : flapTop) : (ax == 0 ? flapBottom : flapBottom);
                float sx = ax == 0 ? 1 : -1, sy = ay == 0 ? 1 : -1;
                Vector2 anchor = new Vector2(ax, ay), pivot = new Vector2(ax, ay);
                float inX = 36f * sx, inY = (ay == 0 ? 55f : -34f);
                Box(host, "corner h", anchor, pivot, new Vector2(inX, inY), new Vector2(48, 6), pk);
                Box(host, "corner v", anchor, pivot, new Vector2(inX, inY), new Vector2(6, 48), pk);
            }
            // title strip: a cream tab hanging from the top border
            var tab = Box(flapTop, "title", new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -8), new Vector2(820, 70), paper, panel);
            titleText = Words(tab.transform, "NETSIGHT", shout, 44, Ink, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -2), new Vector2(800, 70), TextAnchor.MiddleCenter, false);
            Box(tab.transform, "dot l", new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(26, 0), new Vector2(14, 14), PInk.Pink, NetsightArt.Disc());
            Box(tab.transform, "dot r", new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-26, 0), new Vector2(14, 14), PInk.Pink, NetsightArt.Disc());
            // the hint strip: fixed, in the bottom border, never over the map
            hintText = Words(flapBottom, PlayerWords.MapHint(2), letter, 26, Ink,
                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 6), new Vector2(1500, 34), TextAnchor.MiddleCenter, false);
            // compass and legend on the right edge, under the combo readout
            Box(flapTop, "compass disc", new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(540, -84), new Vector2(112, 112), Paper, NetsightArt.Disc());
            var cmp = Box(flapTop, "compass", new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(540, -84), new Vector2(92, 92), Ink, NetsightArt.Compass());
            compass = cmp.rectTransform;
            compassN = Words(compass, "N", shout, 30, Ink, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 62), new Vector2(40, 36), TextAnchor.MiddleCenter, true).rectTransform;
            compassN.GetComponent<Text>().color = PInk.Pink;
            BuildLegend(flapRight);
            // the reticle, the cost chips and the denied text
            reticle = Box(markers, "reticle", Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(92, 92), Color.white, NetsightArt.Reticle());
            for (int i = 0; i < chips.Length; i++)
            {
                var bg = Box(markers, "chip " + (i + 1), Vector2.zero, new Vector2(0, 0.5f), Vector2.zero, new Vector2(330, 36), Paper, panel);
                var icon = Box(bg.transform, "icon", new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(8, 0), new Vector2(26, 26), Color.white);
                var tx = Words(bg.transform, "", letter, 23, Ink, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(40, 1), new Vector2(285, 34), TextAnchor.MiddleLeft, false);
                chips[i] = new Chip { Rt = bg.rectTransform, Bg = bg, Icon = icon, Text = tx };
            }
            bwBg = Box(markers, "bandwidth", Vector2.zero, new Vector2(0, 0.5f), new Vector2(DockX, DockY + 3 * DockStep), new Vector2(330, 36), Paper, panel);
            bwFill = Box(bwBg.transform, "fill", Vector2.zero, Vector2.zero, new Vector2(8, 5), new Vector2(314, 6), PInk.Pink);
            bwText = Words(bwBg.transform, "", letter, 23, Ink, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(12, 4), new Vector2(305, 30), TextAnchor.MiddleLeft, false);
            for (int i = 0; i < previews.Length; i++) previews[i] = Box(markers, "preview " + (i + 1), Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(100, 100), Color.white, ringSprite);
            deniedText = Words(markers, "", shout, 34, EnemyRed, Vector2.zero, new Vector2(0.5f, 0), Vector2.zero, new Vector2(500, 40), TextAnchor.MiddleCenter, true);
            canvas.enabled = false;
        }

        // The canvas is switched off and on, never its hierarchy, so an open does not re-dirty every graphic. (A pre-built pool of about 70
        // markers, labels and splats was tried for the 2026-11-11 jerk fix and dropped: in the headless PlayMode run it cut the open map's
        // tick rate to 0.72 of the closed one; the pools still grow on first use.)
        public bool CanvasOn => canvas.enabled;

        // ---- the legend: only what is on the map now (UI build S3, kr0 2026-11-03: no permanent eight rows)

        [System.Flags] public enum LegendRow { None = 0, Crew = 1, Drone = 2, Walker = 4, Elite = 8, Pod = 16, Decoy = 32, Ping = 64, Dashes = 128 }
        public const int LegendRows = 8;
        RectTransform legendCard; readonly RectTransform[] legendLines = new RectTransform[LegendRows];
        public LegendRow LegendShown { get; private set; } = (LegendRow)(-1);

        /// The rows the map legend shows for what is on the map: crew alive, drones (drone and tick pictograms), walkers (walker, sniper,
        /// bulwark, the Juggernaut), an Elite, a pod, a Decoy, a crew Ping (flags live), and the dash key while a Blackout, a Decoy or a Trace
        /// is on the map. Pure: reads the raid.
        public static LegendRow LegendFor(Raid raid, int pingsLive)
        {
            var r = LegendRow.None;
            if (raid == null) return r;
            foreach (var m in raid.Mechs) if (!m.Dead) { r |= LegendRow.Crew; break; }
            bool traced = false;
            foreach (var e in raid.Enemies)
            {
                if (!e.Alive) continue;
                int kind = (int)e.Kind;
                r |= kind == 1 || kind == 2 || kind == 4 || kind == 5 ? LegendRow.Walker : LegendRow.Drone;
                if (e.Elite) r |= LegendRow.Elite;
                if (e.Ping > 0) traced = true;
            }
            if (raid.Pods.Count > 0) r |= LegendRow.Pod;
            if (raid.Decoys.Count > 0) r |= LegendRow.Decoy;
            if (pingsLive > 0) r |= LegendRow.Ping;
            if (traced || raid.Blackouts.Count > 0 || raid.Decoys.Count > 0) r |= LegendRow.Dashes;
            return r;
        }

        void BuildLegend(RectTransform host)
        {
            var rows = new (Sprite s, Color c, string text)[]
            {
                (NetsightArt.Mech(), CrewPink, "CREW"), (NetsightArt.Drone(), EnemyRed, "DRONE"), (NetsightArt.Walker(), EnemyRed, "WALKER"),
                (NetsightArt.Crown(), MarkAmber, "ELITE  (crown)"), (NetsightArt.Crate(), PodCyan, "POD  ·  landing or ready"),
                (NetsightArt.MechHolo(), CrewPink, "DECOY  ·  hologram"),
                (Hardlight.Runtime.Feel.FlagView.DiamondSprite(), Hardlight.Runtime.Feel.FlagView.Colour(0), "PING  ·  middle click"),
            };
            legendCard = Box(host, "legend", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-40, -390), new Vector2(300, 100), Paper, panel).rectTransform;
            Words(legendCard, "LEGEND", shout, 32, Ink, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -10), new Vector2(280, 40), TextAnchor.MiddleCenter, false);
            for (int i = 0; i < rows.Length; i++)
            {
                var line = Node(legendCard, "row " + rows[i].text); line.anchorMin = line.anchorMax = new Vector2(0, 1); line.pivot = new Vector2(0, 0.5f); line.sizeDelta = new Vector2(300, 36);
                Box(line, "icon", new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(34, 0), new Vector2(30, 30), rows[i].c, rows[i].s);
                Words(line, rows[i].text, letter, 22, Ink, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(62, 0), new Vector2(230, 30), TextAnchor.MiddleLeft, false);
                legendLines[i] = line;
            }
            var dash = Node(legendCard, "row dashes"); dash.anchorMin = dash.anchorMax = new Vector2(0, 1); dash.pivot = new Vector2(0, 0.5f); dash.sizeDelta = new Vector2(300, 36);
            Words(dash, "<color=#1aa6c9><b>- - -</b></color>  Blackout, Trace, Decoy", letter, 22, Ink, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(20, 0), new Vector2(270, 30), TextAnchor.MiddleLeft, false);
            legendLines[LegendRows - 1] = dash;
            ShowLegend(LegendRow.None);
        }

        /// Shows the rows in `rows` stacked under LEGEND (the card hides when nothing is on the map). Re-lays out only on a change.
        public void ShowLegend(LegendRow rows)
        {
            if (rows == LegendShown) return;
            LegendShown = rows;
            int n = 0;
            for (int i = 0; i < LegendRows; i++)
            {
                bool on = ((int)rows & (1 << i)) != 0;
                if (legendLines[i].gameObject.activeSelf != on) legendLines[i].gameObject.SetActive(on);
                if (on) legendLines[i].anchoredPosition = new Vector2(0, -72 - n++ * 36);
            }
            legendCard.gameObject.SetActive(n > 0);
            legendCard.sizeDelta = new Vector2(300, 56 + n * 36 + 14);
        }

        /// The legend row's text (tests): null when the row is hidden.
        public string LegendText(LegendRow row)
        {
            for (int i = 0; i < LegendRows; i++) if ((int)row == 1 << i) return legendLines[i].gameObject.activeSelf && legendCard.gameObject.activeSelf ? legendLines[i].GetComponentInChildren<Text>(true).text : null;
            return null;
        }

        int hintSlots = 2;
        /// The hint strip, from the open cast slots (PlayerWords.MapHint).
        public void SetCastSlots(int slots) { if (slots == hintSlots) return; hintSlots = slots; hintText.text = PlayerWords.MapHint(slots); }
        public string HintText => hintText.text;
        public string TitleText => titleText.text;

        // ---- open and close

        public void SetOpen(bool open, bool snap = false)
        {
            target = open;
            if (snap) { t = open ? 1f : 0f; Apply(); }
            else if (open && t <= 0f) { t = 0.001f; }
        }

        static float OutBack(float x) { x = Mathf.Clamp01(x) - 1f; return 1f + 2.4f * x * x * x + 1.4f * x * x; }   // the stamps' pop

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            t = Mathf.MoveTowards(t, target ? 1f : 0f, dt / (target ? OpenTime : CloseTime));
            Apply();
        }

        // The paper frame fades and slides in from its edges, the map layer fades in with it.
        void Apply()
        {
            bool on = t > 0f;
            if (canvas.enabled != on) canvas.enabled = on;
            if (!on) return;
            // an overlay: the frame slides a short way in as it fades, eased out, with no overshoot; the map layer fades with it.
            // (The 2026-11-07 unfold had an OutBack overshoot and an ink band wiping across the screen: in 0.06 s both read as a flicker.)
            float e = 1f - (1f - t) * (1f - t);
            flapTop.anchoredPosition = new Vector2(0, (1f - e) * FlapSlide);
            flapBottom.anchoredPosition = new Vector2(0, -(1f - e) * FlapSlide);
            flapLeft.anchoredPosition = new Vector2(-(1f - e) * FlapSlide, 0);
            flapRight.anchoredPosition = new Vector2((1f - e) * FlapSlide, 0);
            paperGroup.alpha = Mathf.Clamp01(t * 2f);
            mapGroup.alpha = Mathf.SmoothStep(0f, 1f, t);
            if (compass != null && cam != null)
            {
                float yaw = cam.transform.eulerAngles.y;
                compass.localRotation = Quaternion.Euler(0, 0, yaw);
                compassN.localRotation = Quaternion.Euler(0, 0, -yaw);
            }
        }

        // ---- events from the sim, forwarded by NetsightView

        public void Cast(Power p, Vector3 world, float radius)
        {
            var s = NextStamp();
            s.T0 = Time.unscaledTime; s.World = world; s.Radius = radius; s.Colour = NetsightView.ColourOf(p);
        }

        public void Denied(int power, bool noPillar)
        {
            deniedT = DeniedTime; deniedPower = power;
            deniedWhy = noPillar ? "NO PILLAR IN RANGE" : "You need more bandwidth";
        }

        Stamp NextStamp()
        {
            foreach (var s in stamps) if (Time.unscaledTime - s.T0 > StampTime) return s;
            if (stamps.Count >= 8) { var oldest = stamps[0]; foreach (var s in stamps) if (s.T0 < oldest.T0) oldest = s; return oldest; }
            return MakeStamp();
        }

        Stamp MakeStamp()
        {
            var img = Box(fx, "splat", Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(100, 100), Color.white, NetsightArt.Splat());
            var core = Box(img.transform, "core", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(100, 100), Color.white, NetsightArt.Splat());
            { var cr = core.rectTransform; cr.anchorMin = Vector2.zero; cr.anchorMax = Vector2.one; cr.offsetMin = cr.offsetMax = Vector2.zero; cr.localScale = new Vector3(0.74f, 0.74f, 1f); cr.localRotation = Quaternion.Euler(0, 0, 40f); }
            var st = new Stamp { Rt = img.rectTransform, Img = img, Core = core }; stamps.Add(st); return st;
        }

        // ---- per-frame drawing (called by NetsightView.Render)

        Vector2 ToCanvas(Vector3 sp) => new Vector2(sp.x, sp.y) / Mathf.Max(0.01f, canvas.scaleFactor);

        bool Project(Vector3 world, out Vector2 pos)
        {
            var sp = cam.WorldToScreenPoint(world); pos = ToCanvas(sp);
            return sp.z > 0f && sp.x > -80 && sp.y > -80 && sp.x < Screen.width + 80 && sp.y < Screen.height + 80;
        }

        public void Begin(Camera c, string title)
        {
            cam = c; labelsUsed = 0;
            if (title != titleShown) { titleShown = title; titleText.text = title; }
        }

        public void Label(Vector3 world, string text, Color col, float dy = 0f)
        {
            if (!Project(world, out var p)) return;
            while (labels.Count <= labelsUsed)
                labels.Add(Words(markers, "", letter, 22, Color.white, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(400, 30), TextAnchor.MiddleCenter, true));
            var tx = labels[labelsUsed++]; tx.gameObject.SetActive(true); tx.text = text; tx.color = col; tx.rectTransform.anchoredPosition = p + new Vector2(0, dy);
        }

        Marker Get(List<Marker> pool, int i, int id, float t)
        {
            while (pool.Count <= i) pool.Add(MakeMarker());
            var m = pool[i]; if (m.Id != id) { m.Id = id; m.Born = t; }
            if (!m.Rt.gameObject.activeSelf) m.Rt.gameObject.SetActive(true);
            return m;
        }

        Marker MakeMarker()
        {
            var m = new Marker();
            var go = new GameObject("marker", typeof(RectTransform)); go.transform.SetParent(markers, false);
            m.Rt = (RectTransform)go.transform; m.Rt.anchorMin = m.Rt.anchorMax = Vector2.zero; m.Rt.sizeDelta = Vector2.zero;
            m.Ring = Box(m.Rt, "ring", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(70, 70), MarkAmber, ringSprite);
            m.Tick = Box(m.Rt, "tick", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(20, 20), Color.white, NetsightArt.Tick());
            m.Icon = Box(m.Rt, "icon", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(48, 48), Color.white);
            m.Crown = Box(m.Rt, "crown", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 30), new Vector2(26, 26), MarkAmber, NetsightArt.Crown());
            m.Label = Words(m.Rt, "", letter, 21, Color.white, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1), new Vector2(0, -26), new Vector2(240, 28), TextAnchor.UpperCenter, true);
            m.Pips = new Image[4];
            for (int i = 0; i < 4; i++) m.Pips[i] = Box(m.Rt, "pip", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-15 + i * 10, -26), new Vector2(8, 8), Color.white, NetsightArt.Disc());
            return m;
        }

        // place a marker: pop-in scale (overshoot), tint, size, optional heading in radians (world yaw, 0 = +z) as a wedge round the icon
        void Place(Marker m, Vector3 world, float size, Color tint, float now, float heading = float.NaN)
        {
            if (!Project(world, out var p)) { m.Rt.gameObject.SetActive(false); m.Id = int.MinValue; return; }
            m.Rt.anchoredPosition = p;
            float age = (now - m.Born) / PopTime;
            float s = age >= 1f ? 1f : (Hardlight.Runtime.Feel.FeelSettings.Reduced ? Mathf.Clamp01(age) : OutBack(age));
            m.Rt.localScale = Vector3.one * Mathf.Max(0.01f, s);
            m.Icon.rectTransform.sizeDelta = new Vector2(size, size); m.Icon.color = tint;
            m.Ring.gameObject.SetActive(false); m.Crown.gameObject.SetActive(false); m.Label.gameObject.SetActive(false);
            foreach (var pip in m.Pips) pip.gameObject.SetActive(false);
            m.Label.rectTransform.anchoredPosition = new Vector2(0, -size * 0.5f - 2f);
            if (float.IsNaN(heading)) m.Tick.gameObject.SetActive(false);
            else
            {
                var a = cam.WorldToScreenPoint(world); var b = cam.WorldToScreenPoint(world + new Vector3(Mathf.Sin(heading), 0, Mathf.Cos(heading)) * 3f);
                var d = new Vector2(b.x - a.x, b.y - a.y);
                if (d.sqrMagnitude < 1e-3f) { m.Tick.gameObject.SetActive(false); return; }
                d.Normalize();
                m.Tick.gameObject.SetActive(true); m.Tick.color = tint;
                m.Tick.rectTransform.anchoredPosition = d * (size * 0.5f + 9f);
                m.Tick.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90f);
            }
        }

        static void Trim(List<Marker> pool, int used) { for (int i = used; i < pool.Count; i++) if (pool[i].Rt.gameObject.activeSelf) { pool[i].Rt.gameObject.SetActive(false); pool[i].Id = int.MinValue; } }

        /// Crew, enemies, pods, marked pillars and decoys as pictograms (reads the raid, changes nothing).
        public void DrawMarkers(Raid raid, int localIdx)
        {
            float now = Time.unscaledTime;
            int k = 0;
            foreach (var m in raid.Mechs)
            {
                if (m.Dead) continue;
                var mk = Get(crew, k++, 1000 + m.Idx, now);
                Place(mk, new Vector3(m.X, m.Y + 12f, m.Z), 58f, CrewPink, now, m.Aim);
                mk.Icon.sprite = NetsightArt.Mech();
                mk.Label.gameObject.SetActive(true); mk.Label.color = CrewPink;
                mk.Label.text = m.Idx == localIdx ? "P" + (m.Idx + 1) + "  (YOU)" : "P" + (m.Idx + 1);
                float frac = Mathf.Clamp01(m.Armor / Mathf.Max(1f, m.MaxArmor));
                for (int i = 0; i < 4; i++)
                {
                    var pip = mk.Pips[i]; pip.gameObject.SetActive(true);
                    pip.rectTransform.anchoredPosition = new Vector2(-15 + i * 10, -34f);
                    pip.color = frac > i / 4f + 0.001f ? (frac < 0.3f ? EnemyRed : Color.white) : new Color(1, 1, 1, 0.22f);
                }
                mk.Label.rectTransform.anchoredPosition = new Vector2(0, -42f);
            }
            Trim(crew, k);
            k = 0;
            foreach (var e in raid.Enemies)
            {
                if (!e.Alive) continue;
                var mk = Get(foes, k++, e.Id, now);
                int kind = (int)e.Kind;      // 0 drone, 1 walker; the roster packs add 2 sniper, 3 tick, 4 bulwark, 5 boss (read by number so this view does not need them to build)
                bool heavy = kind == 1 || kind == 2 || kind == 4 || kind == 5, roster = kind >= 2;
                float size = kind == 5 ? 66f : heavy ? (e.Elite ? 56f : 46f) : kind == 3 ? 30f : 38f;
                var tint = e.Ping > 0 ? MarkAmber : EnemyRed;
                if (e.Marked) size *= 1f + 0.12f * Mathf.Sin(now * 10f);
                Place(mk, new Vector3(e.X, e.CentreY + 3f, e.Z), size, tint, now, e.Head);
                mk.Icon.sprite = heavy ? NetsightArt.Walker() : NetsightArt.Drone();
                if (e.Ping > 0) { mk.Ring.gameObject.SetActive(true); mk.Ring.color = MarkAmber; mk.Ring.rectTransform.sizeDelta = Vector2.one * (size + 22f); mk.Ring.rectTransform.localRotation = Quaternion.Euler(0, 0, now * 40f); }
                if (e.Elite) { mk.Crown.gameObject.SetActive(true); mk.Crown.rectTransform.anchoredPosition = new Vector2(0, size * 0.5f + 8f); }
                if (e.Elite || e.Ping > 0 || roster)
                {
                    mk.Label.gameObject.SetActive(true); mk.Label.color = tint;
                    mk.Label.text = (roster ? KindName(kind) + "  " : e.Elite ? "ELITE  " : "") + (e.Ping > 0 ? "TRACED " + Mathf.CeilToInt(e.Ping) + "s" : "");
                }
            }
            Trim(foes, k);
            k = 0;
            foreach (var o in raid.Pods)
            {
                var mk = Get(pods, k++, o.Id, now);
                Place(mk, new Vector3(o.X, o.Y + 3f, o.Z), 40f, PodCyan, now);
                mk.Icon.sprite = NetsightArt.Crate();
                mk.Label.gameObject.SetActive(true); mk.Label.color = PodCyan;
                string kind = o.Type == Metr0niks.Core.PodType.Repair ? "REPAIR" : "OVERCLOCK";
                mk.Label.text = o.Landed || o.T <= 0f ? kind + "  ·  READY" : kind + "  ·  LANDS " + Mathf.CeilToInt(o.T) + "s";
                if (!o.Landed && o.T > 0f) { mk.Ring.gameObject.SetActive(true); mk.Ring.color = PodCyan; mk.Ring.rectTransform.sizeDelta = Vector2.one * (62f + 10f * Mathf.Sin(now * 8f)); }
            }
            Trim(pods, k);
            k = 0;
            Trim(pillars, k);   // the Structural mark was removed (GDD-D74): no pillar markers any more
            k = 0;
            foreach (var d in raid.Decoys)
            {
                var mk = Get(holos, k++, 2000 + k, now);
                Place(mk, new Vector3(d.X, d.Y + 12f, d.Z), 52f, CrewPink, now);
                mk.Icon.sprite = NetsightArt.MechHolo();
                mk.Label.gameObject.SetActive(true); mk.Label.color = CrewPink; mk.Label.text = "DECOY  " + Mathf.CeilToInt(d.T) + "s";
            }
            Trim(holos, k);
            int pings = DrawFlags(now);
            ShowLegend(LegendFor(raid, pings));
        }

        // The crew Flags (GDD-D91; FlagView hides its world markers while the map is open): the same inked diamond, in the owner's colour,
        // standing over what it flags with its word under it. No ring, so a flag never reads as a pinged enemy (amber ring).
        int DrawFlags(float now)
        {
            int k = 0;
            var board = HlRunner.Instance != null ? HlRunner.Instance.Flags : null;
            var live = board != null ? board.Live : null;
            if (live != null)
                for (int i = 0; i < live.Count; i++)              // an index loop: no boxed enumerator per frame while the map is open
                {
                    var f = live[i];
                    var mk = Get(flags, k++, f.Serial, now);
                    var col = Hardlight.Runtime.Feel.FlagView.Colour(f.Slot);
                    Place(mk, new Vector3(f.X, f.Y + 3f, f.Z), 34f, col, now);
                    if (!mk.Rt.gameObject.activeSelf) continue;
                    mk.Rt.anchoredPosition += new Vector2(0, f.Kind == Hardlight.Runtime.FlagKind.Here ? 14f : 40f);   // above the enemy or pod pictogram it flags
                    mk.Icon.sprite = Hardlight.Runtime.Feel.FlagView.DiamondSprite();
                    mk.Label.gameObject.SetActive(true); mk.Label.color = col; mk.Label.text = f.Label;
                }
            Trim(flags, k);
            return k;
        }

        static string KindName(int k) => k == 2 ? "SNIPER" : k == 3 ? "TICK" : k == 4 ? "BULWARK" : k == 5 ? PlayerWords.Juggernaut : "";   // the boss is the Juggernaut (S2 review S5, LORE-D7)

        /// The reticle at the cursor and the hand's cost chips beside it; the denied flash (a red shake, the chip and the reason) after a refused cast.
        public void DrawCursor(Vector3 cursorWorld, bool snapped, Power[] hand, int[] inside, Mech local)
        {
            float bandwidth = local.Bw.Value;
            float now = Time.unscaledTime, dt = Time.unscaledDeltaTime;
            deniedT = Mathf.Max(0f, deniedT - dt);
            bool visible = Project(cursorWorld, out var p);
            reticle.gameObject.SetActive(visible);
            deniedText.gameObject.SetActive(visible && deniedT > 0f);
            DrawBandwidth(bandwidth);
            DrawPreviews(cursorWorld, hand, visible, p, now);
            if (!visible) p = new Vector2(DockX, DockY);   // off screen: the reticle and denied text hide, the pinned hand below does not
            float denied = deniedT / DeniedTime;
            bool calm = Hardlight.Runtime.Feel.FeelSettings.Reduced;
            var shake = denied > 0f && !calm ? new Vector2(Mathf.Sin(now * 90f) * 9f * denied, 0f) : Vector2.zero;
            reticle.rectTransform.anchoredPosition = p + shake;
            reticle.rectTransform.localRotation = Quaternion.Euler(0, 0, denied > 0f ? 0f : now * 25f);
            float breathe = 1f + 0.05f * Mathf.Sin(now * 5f);
            reticle.rectTransform.localScale = Vector3.one * (snapped ? 0.85f : breathe) * (1f + 0.25f * denied);
            reticle.color = denied > 0f ? Color.Lerp(Color.white, EnemyRed, Mathf.Clamp01(denied * 2f)) : snapped ? MarkAmber : Color.white;
            deniedText.rectTransform.anchoredPosition = p + new Vector2(0, 62f + (1f - denied) * 14f);
            deniedText.text = deniedWhy; var dc = EnemyRed; dc.a = Mathf.Clamp01(denied * 2.5f); deniedText.color = dc;
            for (int i = 0; i < chips.Length; i++)
            {
                var pw = hand[i]; float cost = Bandwidth.Cost(pw, local.Loadout.NetMkOf((int)pw), local.Stats.Uplink); bool can = bandwidth + 1e-4f >= cost;
                var ch = chips[i];
                ch.Rt.gameObject.SetActive(pw != Power.None);   // a locked or empty slot has no chip
                if (pw == Power.None) continue;
                ch.Rt.anchoredPosition = new Vector2(DockX, DockY + (Loadout.HandSize - 1 - i) * DockStep);
                ch.Icon.sprite = NetsightArt.Of(pw); ch.Icon.color = can ? NetsightView.ColourOf(pw) : new Color(0.5f, 0.5f, 0.5f);
                bool flash = denied > 0f && (int)pw == deniedPower;
                ch.Bg.color = flash ? Color.Lerp(Paper, EnemyRed, Mathf.Clamp01(denied * 1.5f)) : can ? Paper : new Color(0.62f, 0.6f, 0.56f);
                ch.Rt.anchoredPosition += flash && !calm ? new Vector2(Mathf.Sin(now * 80f) * 7f * denied, 0f) : Vector2.zero;
                string n = $"<b>{i + 1}</b>  {NetsightView.Name(pw)}  <b>{cost:0}</b>";
                if (inside[i] > 0) n += $"   <color=#d6246e>{inside[i]} inside</color>";
                else if (!can) n += $"   <color=#5b564e>need {Mathf.CeilToInt(cost - bandwidth)}</color>";
                if (ch.Text.text != n) ch.Text.text = n;
                ch.Text.color = can ? Ink : new Color(0.3f, 0.28f, 0.26f);
            }
        }

        // The Bandwidth card pinned above the hand: the number, and a pink stripe for how full it is.
        void DrawBandwidth(float bandwidth)
        {
            float max = HlTune.BandwidthMax;
            bwFill.rectTransform.sizeDelta = new Vector2(314f * Mathf.Clamp01(bandwidth / max), 6f);
            string s = $"BANDWIDTH   <b>{bandwidth:0}</b> / {max:0}";
            if (bwText.text != s) bwText.text = s;
        }

        // The hand's radius, as a dashed-look ring in screen space at the cursor: it stays readable zoomed far out (at least 44 px wide) and tints with the power.
        void DrawPreviews(Vector3 cursorWorld, Power[] hand, bool visible, Vector2 p, float now)
        {
            bool calm = Hardlight.Runtime.Feel.FeelSettings.Reduced;
            var a = cam.WorldToScreenPoint(cursorWorld);
            for (int i = 0; i < previews.Length; i++)
            {
                float rad = NetsightView.RadiusOf(hand[i]);
                bool on = visible && rad > 0f && a.z > 0f;
                if (previews[i].gameObject.activeSelf != on) previews[i].gameObject.SetActive(on);
                if (!on) continue;
                var b = cam.WorldToScreenPoint(cursorWorld + cam.transform.right * rad);
                float size = Mathf.Max(44f, Vector2.Distance(a, b) * 2f / Mathf.Max(0.01f, canvas.scaleFactor));
                var c = NetsightView.ColourOf(hand[i]); c.a = 0.9f; previews[i].color = c;
                previews[i].rectTransform.anchoredPosition = p; previews[i].rectTransform.sizeDelta = Vector2.one * size;
                previews[i].rectTransform.localRotation = Quaternion.Euler(0, 0, calm ? 0f : now * 12f * (i + 1));
            }
        }

        /// Ink splats where powers were cast: stamp down at 1.25x, settle, fade over StampTime.
        public void DrawStamps()
        {
            float now = Time.unscaledTime;
            foreach (var s in stamps)
            {
                float age = now - s.T0;
                bool on = age >= 0f && age < StampTime && cam != null;
                if (s.Rt.gameObject.activeSelf != on) s.Rt.gameObject.SetActive(on);
                if (!on) continue;
                var a = cam.WorldToScreenPoint(s.World); var b = cam.WorldToScreenPoint(s.World + cam.transform.right * s.Radius);
                if (a.z <= 0) { s.Rt.gameObject.SetActive(false); continue; }
                float size = Mathf.Clamp(Vector2.Distance(a, b) * 2f / Mathf.Max(0.01f, canvas.scaleFactor), 70f, 900f);
                float punch = Hardlight.Runtime.Feel.FeelSettings.Reduced ? 1f : 1f + 0.25f * Mathf.Clamp01(1f - age / 0.14f);
                s.Rt.anchoredPosition = ToCanvas(a); s.Rt.sizeDelta = Vector2.one * size * punch;
                s.Rt.localRotation = Quaternion.Euler(0, 0, s.T0 * 57f);
                float fade = 1f - Mathf.SmoothStep(0.25f, 1f, age / StampTime);
                s.Img.color = new Color(Ink.r, Ink.g, Ink.b, 0.6f * fade);                       // the ink blot
                var col = s.Colour; col.a = 0.7f * fade; s.Core.color = col;                     // the power colour pressed into it
            }
        }

        public void End()
        {
            for (int i = labelsUsed; i < labels.Count; i++) if (labels[i].gameObject.activeSelf) labels[i].gameObject.SetActive(false);
        }
    }
}
