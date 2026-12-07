using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace Hardlight.Runtime.Ui
{
    // GDD-D167 on the Netsight map (views only: reads Raid.Relays, writes nothing). Every Uplink relay from the drop as a cyan mast pictogram with
    // a glyph for its kind (Under: a deck bar over it; Roof: an up chevron; Pocket: a bracket under it; Street: a diamond beside it, GDD-D180) and its word on a paper chip
    // (RELAY · UNDER DECK); a thin cyan link line from each relay to the terminal, dashed while unspliced and solid once spliced, which swells and
    // fades over LinkPulse the first time the map shows a fresh splice; a SPLICED tick on the chip once spliced; a "RELAYS n OF N" card beside
    // VAULTS LEFT; a cyan edge chevron with metres for each relay still needed off the frame (on a paper chip); First Light's 8 s pulse on the
    // nearest relay (a slow ring, no flash; reduced effects keep the ring and drop the throb); and a re-seated relay's old spot as a fading ring.
    // Pools grow on first use and are reused; strings are rebuilt only when what they say changes.
    public sealed class NetsightRelays
    {
        public const string Word = "RELAY", SplicedWord = "SPLICED";
        public const string LegendWords = "RELAY  ·  splice to unlock";
        public const float PulseTime = 8f, IconSize = 42f, LineWidth = 4f, LinkPulse = 1.6f, FreshSplice = 10f, MovedTime = 2f;
        public static readonly Color Cyan = NetsightScreen.PodCyan, Grey = new Color(0.62f, 0.6f, 0.58f);

        /// The count card: relays spliced of the relays the lock asks for (GDD-D167: any 2 of 3 from alert 3).
        public static string CountText(int spliced, int required) => "RELAYS " + Mathf.Min(spliced, required) + " OF " + required;
        /// A relay's kind as the map words it.
        public static string KindWord(RelayKind k) => k == RelayKind.Under ? "UNDER DECK" : k == RelayKind.Roof ? "ROOF" : k == RelayKind.Pocket ? "POCKET" : "STREET";
        /// The chip's words: RELAY · ROOF, or SPLICED once done.
        public static string ChipText(RelayKind k, bool spliced) => spliced ? SplicedWord : Word + " · " + KindWord(k);
        /// GF-3: the guards a relay posts, from the drop (they stand on their posts only from 60 m): RelayTune's drones, plus a walker from alert 3.
        public static string GuardText(int level) => RelayTune.Drones + " DRONES" + (level >= RelayTune.WalkerFrom ? " + WALKER" : "");
        /// GF-4: relay chevrons sit this far inside the vault chevrons' keep-in box, so the two rows never overlap.
        public const float EdgeInset = 110f;
        /// GF-4: a relay this close to the keep-in box's bottom edge puts its chips above the mast (clear of the vault chevrons there).
        public const float FlipAbove = 90f;
        /// A chevron's words: the relay and its distance in whole metres.
        public static string EdgeText(int metres) => Word + " " + metres + " M";
        /// The link line reads solid once the relay is spliced; dashed while it waits.
        public static bool LinkSolid(bool spliced) => spliced;
        /// The link pulse's width factor at age (0..LinkPulse): swells to 2.5x and settles; never blinks.
        public static float LinkSwell(float age) => age < 0f || age >= LinkPulse ? 1f : 1f + 1.5f * Mathf.Sin(Mathf.Clamp01(age / LinkPulse) * Mathf.PI);
        /// GDD-D180: every kind has its own glyph (a placed Street relay stands in the world now); the names are what the tests compare.
        public static string GlyphName(RelayKind k) => k == RelayKind.Under ? "bar" : k == RelayKind.Roof ? "chevron" : k == RelayKind.Pocket ? "bracket" : "diamond";
        /// The RELAY legend row whenever the district has relays (NetsightScreen ORs it in).
        public static NetsightScreen.LegendRow LegendFor(Raid raid) => raid != null && raid.RelaysPlaced > 0 ? NetsightScreen.LegendRow.Relay : NetsightScreen.LegendRow.None;

        sealed class Icon { public RectTransform Rt, Lab; public Image Guard; public Text GuardLabel; public int GuardLevel = -1; public bool Above; public Image Mast, Glyph, Ring, Chip, Tick, Tick2, Moved; public Text Label; public Image Line; public RelayKind Kind = (RelayKind)255; public int State = -1; public float SeenSplice = -99f; public bool WasSpliced; }
        sealed class Edge { public RectTransform Rt; public Image Arrow; public Text Label; public int Metres = -1; }

        readonly NetsightScreen screen;
        readonly RectTransform host, labels;   // labels: the chips, on their own layer over the enemy pictograms (GF-4)
        readonly RectTransform countCard; readonly Text countText;
        readonly List<Icon> icons = new List<Icon>();
        readonly List<Edge> edges = new List<Edge>();
        int shownSpliced = -1, shownReq = -1;
        Raid drawn;

        /// The relay First Light's nudge points at (-1 none) and when (Time.unscaledTime) its pulse started.
        public int PulseRelay { get; private set; } = -1;
        public float PulseStart { get; private set; } = -99f;
        public void Pulse(int relay, float now) { PulseRelay = relay; PulseStart = now; }
        public void ClearPulse() { PulseRelay = -1; PulseStart = -99f; }
        int movedRelay = -1; float movedAt = -99f;
        /// A re-seat (RelayFx): the old spot shows as a fading ring for MovedTime the next time the map is open soon after.
        public void Moved(int relay, float now) { movedRelay = relay; movedAt = now; }

        public string CountShown => countCard.gameObject.activeSelf ? countText.text : null;
        public int IconsShown { get { int n = 0; for (int i = 0; i < icons.Count; i++) if (icons[i].Rt.gameObject.activeSelf) n++; return n; } }
        public int LinksShown { get { int n = 0; for (int i = 0; i < icons.Count; i++) if (icons[i].Line.gameObject.activeSelf) n++; return n; } }
        public int SolidLinks { get { int n = 0; for (int i = 0; i < icons.Count; i++) if (icons[i].Line.gameObject.activeSelf && icons[i].Line.sprite == null) n++; return n; } }
        public int EdgesShown { get { int n = 0; for (int i = 0; i < edges.Count; i++) if (edges[i].Rt.gameObject.activeSelf) n++; return n; } }
        public string GuardShown(int relay) => relay >= 0 && relay < icons.Count && icons[relay].Lab.gameObject.activeSelf && icons[relay].Guard.gameObject.activeSelf ? icons[relay].GuardLabel.text : null;
        /// The relay's chips sit on the layer over the enemy pictograms (GF-4).
        public bool ChipsOverEnemies => labels.GetSiblingIndex() > host.parent.Find("markers").GetSiblingIndex();
        public bool TickShown(int relay) => relay >= 0 && relay < icons.Count && icons[relay].Tick.gameObject.activeInHierarchy;
        public string ChipShown(int relay) => relay >= 0 && relay < icons.Count && icons[relay].Rt.gameObject.activeSelf ? icons[relay].Label.text : null;
        public bool Pulsing(int relay) => relay >= 0 && relay < icons.Count && icons[relay].Ring.gameObject.activeSelf;

        public NetsightRelays(NetsightScreen screen, RectTransform host, RectTransform edge, Font letter, Font shout, Sprite panel)
        {
            this.screen = screen; this.host = host;
            labels = HlUi.Node(host.parent, "relay labels");   // made after the markers layer, so it draws over the drone and walker icons
            // beside VAULTS LEFT (bottom right over the compass, 210 wide; GDD-D272): to its left
            var card = HlUi.Img(edge, "relay count", panel, NetsightScreen.Paper, NetsightScreen.CountAt + new Vector2(-222f, 0f), new Vector2(230, 56), new Vector2(1, 0));
            countCard = card.rectTransform;
            countText = HlUi.Label(countCard, "", 30, NetsightScreen.Ink, Vector2.zero, new Vector2(220, 50), TextAnchor.MiddleCenter, true);
            countText.horizontalOverflow = HorizontalWrapMode.Overflow;
            if (shout != null) countText.font = shout;
            countCard.gameObject.SetActive(false);
        }

        /// Draws every relay, link, chevron and pulse (called by NetsightScreen.DrawMarkers while the map is open).
        public void Draw(Raid raid, int localIdx, float now)
        {
            int n = raid != null ? raid.RelaysPlaced : 0;
            if (n == 0) { Hide(); return; }
            if (!ReferenceEquals(raid, drawn)) { drawn = raid; for (int i = 0; i < icons.Count; i++) { icons[i].WasSpliced = false; icons[i].SeenSplice = -99f; icons[i].State = -1; } }
            int sp = raid.RelaysSpliced, req = raid.RelaysRequired;
            if (sp != shownSpliced || req != shownReq) { shownSpliced = sp; shownReq = req; countText.text = CountText(sp, req); }
            if (!countCard.gameObject.activeSelf) countCard.gameObject.SetActive(true);
            var rs = raid.Relays;
            while (icons.Count < n) icons.Add(MakeIcon());
            while (edges.Count < n) edges.Add(MakeEdge());
            bool calm = Hardlight.Runtime.Feel.FeelSettings.Reduced;
            var size = host.rect.size;
            var me = localIdx >= 0 && localIdx < raid.Mechs.Count ? raid.Mechs[localIdx] : null;
            bool onT = screen.ProjectPoint(new Vector3(raid.ExtractX, raid.ExtractY + 2f, raid.ExtractZ), out var pt);
            bool locked = raid.RelaysLocked;
            for (int i = 0; i < n; i++)
            {
                var r = rs[i]; var ic = icons[i];
                if (r.Spliced && !ic.WasSpliced)
                {   // the first draw that sees a fresh splice swells its link (a splice seen long after is shown done, no swell)
                    ic.WasSpliced = true;
                    ic.SeenSplice = raid.Tick - r.SplicedTick <= FreshSplice * Metr0niks.Core.FixedClock.Hz ? now : -99f;
                }
                bool on = screen.ProjectPoint(Point(r), out var p);
                Set(ic.Rt.gameObject, on);
                float age = now - PulseStart;
                bool pulse = i == PulseRelay && !r.Spliced && age >= 0f && age < PulseTime;
                DrawEdge(edges[i], locked && !r.Spliced && (!on || !NetsightVaults.Inside(p, size)), r, me, pulse, age, calm, size);
                // the link line to the terminal
                bool line = on && onT;
                Set(ic.Line.gameObject, line);
                if (line)
                {
                    var d = pt - p; float len = d.magnitude;
                    float swell = LinkSwell(now - ic.SeenSplice);
                    var rt = ic.Line.rectTransform; rt.anchoredPosition = p; rt.sizeDelta = new Vector2(len, LineWidth * swell);
                    rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                    bool solid = LinkSolid(r.Spliced);
                    if (solid) { if (ic.Line.sprite != null) { ic.Line.sprite = null; ic.Line.type = Image.Type.Simple; } }
                    else if (ic.Line.sprite == null) { ic.Line.sprite = HlUi.Dashes; ic.Line.type = Image.Type.Tiled; }
                    ic.Line.color = new Color(Cyan.r, Cyan.g, Cyan.b, solid ? 1f : 0.75f);
                }
                Set(ic.Lab.gameObject, on);
                if (!on) continue;
                ic.Rt.anchoredPosition = p; ic.Lab.anchoredPosition = p;
                bool above = p.y < NetsightVaults.EdgeBottom + FlipAbove;
                Set(ic.Guard.gameObject, !r.Spliced);
                if (raid.LevelNo != ic.GuardLevel) { ic.GuardLevel = raid.LevelNo; ic.GuardLabel.text = GuardText(raid.LevelNo); ic.Guard.rectTransform.sizeDelta = new Vector2(ic.GuardLabel.preferredWidth + 40f, 26f); }
                if (above != ic.Above || ic.State < 0)
                {
                    ic.Above = above;
                    float y0 = IconSize * 0.5f + 20f;
                    ic.Chip.rectTransform.anchoredPosition = new Vector2(0, above ? y0 + 30f : -y0);
                    ic.Guard.rectTransform.anchoredPosition = new Vector2(0, above ? y0 : -y0 - 30f);
                }
                int state = (r.Spliced ? 1 : 0) + 2 * (int)r.Kind;
                if (state != ic.State)
                {
                    ic.State = state;
                    ic.Label.text = ChipText(r.Kind, r.Spliced);
                    SetGlyph(ic, r.Kind);
                    Set(ic.Tick.gameObject, r.Spliced); Set(ic.Tick2.gameObject, r.Spliced);
                    ic.Chip.rectTransform.sizeDelta = new Vector2(Mathf.Max(120f, ic.Label.preferredWidth + (r.Spliced ? 46f : 20f)), 30f);
                    ic.Label.rectTransform.anchoredPosition = new Vector2(r.Spliced ? 12f : 0f, 0f);
                    ic.Tick.rectTransform.parent.localPosition = new Vector3(-ic.Chip.rectTransform.sizeDelta.x * 0.5f + 16f, ic.Tick.rectTransform.parent.localPosition.y, 0f);
                }
                Set(ic.Ring.gameObject, pulse);
                float s = 1f;
                if (pulse)
                {
                    float rs_ = calm ? 1.4f : NetsightVaults.PulseScale(age), ra = calm ? 0.8f : NetsightVaults.PulseAlpha(age);
                    ic.Ring.rectTransform.sizeDelta = Vector2.one * IconSize * 1.7f * rs_;
                    var rc = Cyan; rc.a = ra; ic.Ring.color = rc;
                    if (!calm) s = 1f + 0.12f * Mathf.Sin(age * Mathf.PI * 2f * 0.8f);
                }
                ic.Rt.localScale = Vector3.one * s;
                // a re-seat's old spot: a fading ring
                float ma = now - movedAt;
                Vector2 po = default;
                bool moved = i == movedRelay && ma >= 0f && ma < MovedTime && screen.ProjectPoint(new Vector3(r.OldX, r.OldFloor + 4f, r.OldZ), out po);
                Set(ic.Moved.gameObject, moved);
                if (moved)
                {
                    ic.Moved.rectTransform.anchoredPosition = po - p;
                    var mc = Cyan; mc.a = 0.7f * (1f - ma / MovedTime); ic.Moved.color = mc;
                }
            }
            for (int i = n; i < icons.Count; i++) { Set(icons[i].Rt.gameObject, false); Set(icons[i].Lab.gameObject, false); Set(icons[i].Line.gameObject, false); }
            for (int i = n; i < edges.Count; i++) Set(edges[i].Rt.gameObject, false);
        }

        // A cyan chevron at the keep-in box's edge toward an off-frame relay still needed, with its distance from the local mech on a paper chip.
        void DrawEdge(Edge e, bool show, Relay r, Mech me, bool pulse, float age, bool calm, Vector2 size)
        {
            Set(e.Rt.gameObject, show);
            if (!show) return;
            var sp = screen.ScreenPointOf(Point(r));
            var p = new Vector2(sp.x, sp.y) / screen.CanvasScale;
            if (sp.z < 0f) p = size - p;
            var at = NetsightVaults.EdgePoint(p, size);
            e.Rt.anchoredPosition = at + (size * 0.5f - at).normalized * EdgeInset;   // GF-4: one row inside the vault chevrons
            var d = p - size * 0.5f;
            e.Arrow.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg + 90f);
            e.Arrow.rectTransform.anchoredPosition = d.normalized * 14f;
            int m = me != null ? Mathf.RoundToInt(Mathf.Sqrt((me.X - r.X) * (me.X - r.X) + (me.Z - r.Z) * (me.Z - r.Z))) : 0;
            if (m != e.Metres) { e.Metres = m; e.Label.text = EdgeText(m); }
            ((RectTransform)e.Label.transform.parent).anchoredPosition = -d.normalized * 34f;
            e.Rt.localScale = Vector3.one * (pulse && !calm ? 1f + 0.15f * Mathf.Sin(age * Mathf.PI * 2f * 0.8f) : 1f);
        }

        public void Hide()
        {
            if (countCard.gameObject.activeSelf) countCard.gameObject.SetActive(false);
            for (int i = 0; i < icons.Count; i++) { Set(icons[i].Rt.gameObject, false); Set(icons[i].Lab.gameObject, false); Set(icons[i].Line.gameObject, false); }
            for (int i = 0; i < edges.Count; i++) Set(edges[i].Rt.gameObject, false);
        }

        static Vector3 Point(Relay r) => new Vector3(r.X, r.BoxY + 3f, r.Z);
        static void Set(GameObject g, bool on) { if (g.activeSelf != on) g.SetActive(on); }

        // The kind's glyph over or under the mast: Under a deck bar over it, Roof an up chevron over it, Pocket a bracket under it, Street a small diamond at its right (street level).
        static void SetGlyph(Icon ic, RelayKind k)
        {
            if (k == ic.Kind) return;
            ic.Kind = k;
            var g = ic.Glyph; var rt = g.rectTransform;
            Set(g.gameObject, true);
            if (k == RelayKind.Street) { g.sprite = null; rt.sizeDelta = new Vector2(13f, 13f); rt.anchoredPosition = new Vector2(IconSize * 0.5f + 9f, 0f); rt.localRotation = Quaternion.Euler(0, 0, 45f); return; }
            if (k == RelayKind.Under) { g.sprite = null; rt.sizeDelta = new Vector2(IconSize * 1.2f, 7f); rt.anchoredPosition = new Vector2(0, IconSize * 0.5f + 6f); rt.localRotation = Quaternion.identity; }
            else if (k == RelayKind.Roof) { g.sprite = HlUi.Down; rt.sizeDelta = new Vector2(24f, 16f); rt.anchoredPosition = new Vector2(0, IconSize * 0.5f + 10f); rt.localRotation = Quaternion.Euler(0, 0, 180f); }
            else { g.sprite = HlUi.Zigzag; rt.sizeDelta = new Vector2(IconSize * 1.1f, 8f); rt.anchoredPosition = new Vector2(0, -IconSize * 0.5f - 4f); rt.localRotation = Quaternion.identity; }
        }

        Icon MakeIcon()
        {
            var line = HlUi.Img(host, "relay link", null, Cyan, Vector2.zero, new Vector2(10, LineWidth), Vector2.zero);
            line.rectTransform.pivot = new Vector2(0f, 0.5f);
            line.gameObject.SetActive(false);
            var go = new GameObject("relay", typeof(RectTransform)); go.transform.SetParent(host, false);
            var rt = (RectTransform)go.transform; rt.anchorMin = rt.anchorMax = Vector2.zero; rt.sizeDelta = Vector2.zero;
            var moved = HlUi.Img(rt, "moved", HlUi.Ring, Cyan, Vector2.zero, Vector2.one * IconSize * 1.4f, new Vector2(0.5f, 0.5f));
            var ring = HlUi.Img(rt, "pulse", HlUi.Ring, Cyan, Vector2.zero, Vector2.one * IconSize * 1.7f, new Vector2(0.5f, 0.5f));
            HlUi.Img(rt, "backing", NetsightArt.Disc(), new Color(NetsightScreen.Ink.r, NetsightScreen.Ink.g, NetsightScreen.Ink.b, 0.85f), Vector2.zero, Vector2.one * IconSize * 1.25f, new Vector2(0.5f, 0.5f));   // cyan on the cyan hologram needs an ink plate
            var mast = HlUi.Img(rt, "mast", NetsightArt.Beacon(), Cyan, Vector2.zero, Vector2.one * IconSize, new Vector2(0.5f, 0.5f));
            mast.gameObject.AddComponent<Outline>().effectColor = NetsightScreen.Ink;
            var glyph = HlUi.Img(rt, "kind", null, Cyan, Vector2.zero, new Vector2(10, 10), new Vector2(0.5f, 0.5f));
            glyph.gameObject.AddComponent<Outline>().effectColor = NetsightScreen.Ink;
            var lab = HlUi.Node(labels, "relay chips"); lab.anchorMin = lab.anchorMax = Vector2.zero; lab.sizeDelta = Vector2.zero;
            var guardChip = HlUi.Img(lab, "guards", HlUi.Panel, NetsightScreen.Paper, new Vector2(0, -IconSize * 0.5f - 50f), new Vector2(150, 26), new Vector2(0.5f, 0.5f));
            HlUi.Img(guardChip.rectTransform, "dot", NetsightArt.Disc(), NetsightScreen.EnemyRed, new Vector2(12, 0), new Vector2(12, 12), new Vector2(0f, 0.5f));   // red on paper, never on the dark map
            var guardLabel = HlUi.Label(guardChip.rectTransform, "", 18, NetsightScreen.Ink, new Vector2(8, 0), new Vector2(200, 24), TextAnchor.MiddleCenter, false, 0f);
            guardLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            lab.gameObject.SetActive(false);
            var chip = HlUi.Img(lab, "chip", HlUi.Panel, NetsightScreen.Paper, new Vector2(0, -IconSize * 0.5f - 20f), new Vector2(150, 30), new Vector2(0.5f, 0.5f));
            var label = HlUi.Label(chip.rectTransform, Word, 21, NetsightScreen.Ink, Vector2.zero, new Vector2(200, 28), TextAnchor.MiddleCenter, false, 0f);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            // the SPLICED tick: two short ink strokes at the chip's left
            var tickRoot = HlUi.Node(chip.rectTransform, "tick"); tickRoot.anchorMin = tickRoot.anchorMax = new Vector2(0.5f, 0.5f); tickRoot.sizeDelta = Vector2.zero;
            var tick = HlUi.Img(tickRoot, "tick short", null, NetsightScreen.HeaderCyan, new Vector2(-4, -2), new Vector2(4, 10), new Vector2(0.5f, 0.5f));
            tick.rectTransform.localRotation = Quaternion.Euler(0, 0, 40f);
            var tick2 = HlUi.Img(tickRoot, "tick long", null, NetsightScreen.HeaderCyan, new Vector2(3, 2), new Vector2(4, 18), new Vector2(0.5f, 0.5f));
            tick2.rectTransform.localRotation = Quaternion.Euler(0, 0, -35f);
            ring.gameObject.SetActive(false); moved.gameObject.SetActive(false); glyph.gameObject.SetActive(false);
            tick.gameObject.SetActive(false); tick2.gameObject.SetActive(false);
            return new Icon { Rt = rt, Lab = lab, Guard = guardChip, GuardLabel = guardLabel, Mast = mast, Glyph = glyph, Ring = ring, Chip = chip, Tick = tick, Tick2 = tick2, Moved = moved, Label = label, Line = line };
        }

        Edge MakeEdge()
        {
            var go = new GameObject("relay chevron", typeof(RectTransform)); go.transform.SetParent(host, false);
            var rt = (RectTransform)go.transform; rt.anchorMin = rt.anchorMax = Vector2.zero; rt.sizeDelta = Vector2.zero;
            var arrow = HlUi.Img(rt, "chevron", HlUi.Down, Cyan, Vector2.zero, new Vector2(34, 26), new Vector2(0.5f, 0.5f));
            arrow.gameObject.AddComponent<Outline>().effectColor = NetsightScreen.Ink;
            var chip = HlUi.Img(rt, "chip", HlUi.Panel, NetsightScreen.Paper, Vector2.zero, new Vector2(150, 30), new Vector2(0.5f, 0.5f));
            var label = HlUi.Label(chip.rectTransform, "", 21, NetsightScreen.Ink, Vector2.zero, new Vector2(146, 28), TextAnchor.MiddleCenter, false, 0f);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            go.SetActive(false);
            return new Edge { Rt = rt, Arrow = arrow, Label = label };
        }
    }
}
