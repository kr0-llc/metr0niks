using System.Collections.Generic;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace Hardlight.Runtime.Ui
{
    // GDD-D166 on the Netsight map (views only: reads Raid.Vaults and Raid.Cameras, writes nothing). Every State vault at every alert as an
    // amber box with VAULT under it (grey CRACKED or SEALED on a paper tag once opened or sealed), each of its cameras as a red lens dot with a
    // thin red watch line to the door (grey and dashed once the camera is shot or its vault cracked or sealed), a "VAULTS LEFT n" card on the
    // right edge over the legend cap, the VAULT and CAMERA legend rows (NetsightScreen), an amber edge chevron with metres for each shut vault
    // off the frame (kept above the power cards), and a red ping where each response-squad unit dropped (VaultFx.Ping, 2 s).
    // After First Light's nudge (VaultFx) the nearest vault pulses for PulseTime: a slow amber ring and a gentle throb, no flash; reduced
    // effects keep the ring and drop the throb. Pools grow on first use and are reused; nothing is allocated per frame after that (the chevrons'
    // metre labels are rebuilt only when the whole metre changes).
    public sealed class NetsightVaults
    {
        public const string Word = "VAULT", CrackedWord = "CRACKED", SealedWord = "SEALED";
        /// A vault's word on the map: VAULT, CRACKED once opened, SEALED once the doors seal (from the Uplink's activation).
        public static string WordFor(bool cracked, bool shut) => cracked ? CrackedWord : shut ? SealedWord : Word;
        /// The legend rows' words (NetsightScreen.LegendRow.Vault and .Camera).
        public const string LegendWords = "VAULT  ·  red line: camera", CameraLegendWords = "CAMERA: +1 WALKER",
            FirstLightCameraWords = "STATE CAMERA";   // kr0 2026-12-02: First Light's six cameras (a mission to break, no walker price)
        public const float PulseTime = 8f, BoxSize = 40f, CamSize = 16f, LineWidth = 3f, PingTime = 2f;
        /// The chevrons' keep-in box on the 1920 x 1080 map canvas: clear of the flaps, the header and the power cards (bottom, to about 170 px).
        public const float EdgeX = 80f, EdgeBottom = 230f, EdgeTop = 150f;
        public const int MaxPings = 6;
        public static readonly Color Amber = NetsightScreen.MarkAmber, Grey = new Color(0.62f, 0.6f, 0.58f), CamRed = NetsightScreen.EnemyRed;

        /// The count card's words: the vaults still shut (GDD-D166: Netsight shows the vaults left).
        public static string CountText(int left) => "VAULTS LEFT " + left;
        /// The card as printed (game-feel r2 GF-4): Ink words, the number in a deep amber that holds on paper.
        public static string CountRich(int left) => "VAULTS LEFT <color=#d98200>" + left + "</color>";
        /// A chevron's words: the vault and its distance in whole metres.
        public static string EdgeText(int metres) => "VAULT " + metres + " M";

        /// Cracked vaults (pure: a test or the card).
        public static int Cracked(Raid raid)
        {
            int n = 0; if (raid == null) return 0;
            var vs = raid.Vaults; for (int i = 0; i < vs.Count; i++) if (vs[i].Cracked) n++;
            return n;
        }
        public static int Left(Raid raid) => raid == null ? 0 : raid.Vaults.Count - Cracked(raid);

        /// A watch line reads live (red, solid) only while its camera stands and its vault is shut and unsealed.
        public static bool LineLive(bool cameraBroken, bool vaultCracked, bool sealedAll) => !cameraBroken && !vaultCracked && !sealedAll;

        /// The VAULT and CAMERA legend rows whenever the district has a vault (NetsightScreen ORs them into LegendFor's rows).
        public static NetsightScreen.LegendRow LegendFor(Raid raid)
        {
            if (raid != null && FirstLightCams(raid)) return NetsightScreen.LegendRow.Camera | (raid.Vaults.Count > 0 ? NetsightScreen.LegendRow.Vault : NetsightScreen.LegendRow.None);
            if (raid == null || raid.Vaults.Count == 0) return NetsightScreen.LegendRow.None;
            return raid.Cameras.Count > 0 ? NetsightScreen.LegendRow.Vault | NetsightScreen.LegendRow.Camera : NetsightScreen.LegendRow.Vault;
        }

        /// kr0 2026-12-02: First Light's hunt shows its six State cameras on the map (from the first Netsight look on, Raid.LibCamsOnMap), until the waves are called.
        public static bool FirstLightCams(Raid raid) => raid != null && raid.FlOn && raid.FlPhase >= FlPhase.Scout && raid.FlPhase <= FlPhase.Hunt && raid.LibCamsOnMap && raid.LibCameras.Count > 0;
        /// The camera legend row's words for this raid.
        public static string CameraWords(Raid raid) => raid != null && raid.FlOn ? FirstLightCameraWords : CameraLegendWords;

        /// The pulse's ring scale and alpha at age (0..PulseTime): a slow outward ring, never a flash.
        public static float PulseScale(float age) => 1f + 0.9f * Frac(age * 0.8f);
        public static float PulseAlpha(float age) => age < 0f || age >= PulseTime ? 0f : (1f - Frac(age * 0.8f)) * Mathf.Clamp01((PulseTime - age) / 1.2f);
        static float Frac(float x) => x - Mathf.Floor(x);

        /// Where an off-frame point's chevron sits: from the canvas centre toward p, clamped to the keep-in box (size the canvas).
        public static Vector2 EdgePoint(Vector2 p, Vector2 size)
        {
            var c = size * 0.5f; var d = p - c;
            if (d.sqrMagnitude < 1e-4f) d = Vector2.up;
            float hx = c.x - EdgeX, yLo = EdgeBottom - c.y, yHi = c.y - EdgeTop;
            float s = float.MaxValue;
            if (d.x > 0) s = Mathf.Min(s, hx / d.x); else if (d.x < 0) s = Mathf.Min(s, -hx / d.x);
            if (d.y > 0) s = Mathf.Min(s, yHi / d.y); else if (d.y < 0) s = Mathf.Min(s, yLo / d.y);
            return c + d * Mathf.Min(1f, s);
        }

        /// The point is inside the keep-in box (no chevron needed).
        public static bool Inside(Vector2 p, Vector2 size) => p.x >= EdgeX && p.x <= size.x - EdgeX && p.y >= EdgeBottom && p.y <= size.y - EdgeTop;

        sealed class Box { public RectTransform Rt; public Image Icon, Slot, Ring, Tag; public Text Label; }
        sealed class Cam { public Image Dot, Line; }
        sealed class Edge { public RectTransform Rt; public Image Arrow; public Text Label; public int Metres = -1; }
        sealed class Ping { public Image Ring; public Vector3 At; public float T0 = -99f; }

        readonly NetsightScreen screen;
        readonly RectTransform host;
        readonly RectTransform countCard; readonly Text countText;
        readonly List<Box> boxes = new List<Box>();
        readonly List<Cam> cams = new List<Cam>();
        readonly List<Image> libDots = new List<Image>();   // GDD-D214 (5): the Liberation's State cameras, a red dot each while it stands (no watch line)
        readonly List<Edge> edges = new List<Edge>();
        readonly Ping[] pings = new Ping[MaxPings]; int nextPing;
        int shownLeft = -1;
        static Sprite ringSprite;

        /// The vault the nudge points at (-1 none) and when (Time.unscaledTime) its pulse started.
        public int PulseVault { get; private set; } = -1;
        public float PulseStart { get; private set; } = -99f;
        public void Pulse(int vault, float now) { PulseVault = vault; PulseStart = now; }
        public void ClearPulse() { PulseVault = -1; PulseStart = -99f; }

        /// A squad unit's drop point: a red ring for PingTime (the oldest of MaxPings is reused).
        public void AddPing(Vector3 at, float now) { var p = pings[nextPing] ?? (pings[nextPing] = new Ping()); p.At = at; p.T0 = now; nextPing = (nextPing + 1) % MaxPings; }

        public string CountShown => countCard.gameObject.activeSelf ? countText.text : null;
        public Color CountColour => countText.color;
        public int BoxesShown { get { int n = 0; for (int i = 0; i < boxes.Count; i++) if (boxes[i].Rt.gameObject.activeSelf) n++; return n; } }
        public int LibCamsShown { get { int n = 0; for (int i = 0; i < libDots.Count; i++) if (libDots[i].gameObject.activeSelf) n++; return n; } }
        public int LinesShown { get { int n = 0; for (int i = 0; i < cams.Count; i++) if (cams[i].Line.gameObject.activeSelf) n++; return n; } }
        public int EdgesShown { get { int n = 0; for (int i = 0; i < edges.Count; i++) if (edges[i].Rt.gameObject.activeSelf) n++; return n; } }
        public bool Pulsing(int vault) => vault >= 0 && vault < boxes.Count && boxes[vault].Ring.gameObject.activeSelf;

        public NetsightVaults(NetsightScreen screen, RectTransform host, RectTransform edge, Font letter, Font shout, Sprite panel)
        {
            this.screen = screen; this.host = host;
            var card = HlUi.Img(edge, "vault count", panel, NetsightScreen.Paper, NetsightScreen.CountAt, new Vector2(210, 56), new Vector2(1, 0));   // GDD-D272: bottom right over the compass, clear of the HUD column
            countCard = card.rectTransform;
            countText = HlUi.Label(countCard, "", 36, NetsightScreen.Ink, Vector2.zero, new Vector2(200, 50), TextAnchor.MiddleCenter, true);
            countText.horizontalOverflow = HorizontalWrapMode.Overflow;
            if (shout != null) countText.font = shout;
            countCard.gameObject.SetActive(false);
        }

        /// Draws every vault, camera, chevron and ping (called by NetsightScreen.DrawMarkers while the map is open).
        /// kr0 2026-12-02: First Light's first Netsight look draws the six cameras and nothing else of the vaults.
        public void DrawCamsOnly(Raid raid) { Hide(); DrawLibCams(raid); }

        public void Draw(Raid raid, int localIdx, float now)
        {
            var vs = raid != null ? raid.Vaults : null;
            int nv = vs != null ? vs.Count : 0;
            if (nv == 0) { Hide(); if (raid != null) DrawLibCams(raid); return; }   // a Liberation map with no vault still shows its cameras
            int left = Left(raid);
            if (left != shownLeft) { shownLeft = left; countText.text = CountRich(left); }
            if (!countCard.gameObject.activeSelf) countCard.gameObject.SetActive(true);
            bool sealedAll = raid.VaultsSealed;
            var cs = raid.Cameras;
            while (cams.Count < cs.Count) cams.Add(MakeCam());
            for (int i = 0; i < cs.Count; i++)
            {
                var c = cs[i]; var k = cams[i];
                var v = c.Vault >= 0 && c.Vault < nv ? vs[c.Vault] : null;
                float camSeen = TraceIntel.Alpha(TraceIntel.Kind.Camera, i);   // GDD-D267: only once traced, fading
                Vector2 pc = default;
                bool onCam = camSeen > 0f && screen.ProjectPoint(new Vector3(c.X, c.Y, c.Z), out pc);
                Vector2 pd = default;
                bool onDoor = v != null && screen.ProjectPoint(DoorPoint(v), out pd);
                bool live = LineLive(c.Broken, v != null && v.Cracked, sealedAll);
                Set(k.Dot.gameObject, onCam);
                if (onCam)
                {
                    k.Dot.rectTransform.anchoredPosition = pc;
                    var dc = c.Broken ? Grey : CamRed; dc.a *= camSeen; k.Dot.color = dc;
                    k.Dot.rectTransform.sizeDelta = Vector2.one * (c.Broken ? CamSize * 0.75f : CamSize);
                }
                bool line = onCam && onDoor && TraceIntel.Shown(TraceIntel.Kind.Vault, c.Vault);
                Set(k.Line.gameObject, line);
                if (line)
                {
                    var d = pd - pc; float len = d.magnitude;
                    var rt = k.Line.rectTransform; rt.anchoredPosition = pc; rt.sizeDelta = new Vector2(len, live ? LineWidth : LineWidth * 0.8f);
                    rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                    if (live) { if (k.Line.sprite != null) { k.Line.sprite = null; k.Line.type = Image.Type.Simple; } }
                    else if (k.Line.sprite == null) { k.Line.sprite = HlUi.Dashes; k.Line.type = Image.Type.Tiled; }
                    k.Line.color = live ? new Color(CamRed.r, CamRed.g, CamRed.b, 0.8f) : new Color(Grey.r, Grey.g, Grey.b, 0.55f);
                }
            }
            for (int i = cs.Count; i < cams.Count; i++) { Set(cams[i].Dot.gameObject, false); Set(cams[i].Line.gameObject, false); }
            DrawLibCams(raid);
            while (boxes.Count < nv) boxes.Add(MakeBox());
            while (edges.Count < nv) edges.Add(MakeEdge());
            bool calm = Hardlight.Runtime.Feel.FeelSettings.Reduced;
            var size = host.rect.size;
            var me = raid.Mechs.Count > localIdx && localIdx >= 0 ? raid.Mechs[localIdx] : null;
            for (int i = 0; i < nv; i++)
            {
                var v = vs[i]; var b = boxes[i];
                bool shut = !v.Cracked && !sealedAll;
                float seen = TraceIntel.Alpha(TraceIntel.Kind.Vault, i);   // GDD-D267: a vault shows once traced, fading
                Vector2 p = default;
                bool on = seen > 0f && screen.ProjectPoint(DoorPoint(v), out p);
                Set(b.Rt.gameObject, on);
                float age = now - PulseStart;
                bool pulse = i == PulseVault && shut && age >= 0f && age < PulseTime;
                DrawEdge(edges[i], seen > 0f && shut && (!on || !Inside(p, size)), v, me, pulse, age, calm, size);
                if (!on) continue;
                b.Rt.anchoredPosition = p;
                var col = shut ? Amber : Grey; col.a *= seen;
                b.Icon.color = col; b.Slot.color = v.Cracked ? new Color(0.25f, 0.24f, 0.28f) : NetsightScreen.Ink;
                b.Slot.rectTransform.localRotation = Quaternion.Euler(0, 0, v.Cracked ? 28f : 0f);   // the door hangs open
                var word = WordFor(v.Cracked, sealedAll);
                if (!ReferenceEquals(b.Label.text, word)) b.Label.text = word;
                b.Label.color = shut ? Amber : NetsightScreen.Ink;
                Set(b.Tag.gameObject, !shut);                                                          // a paper tag under a grey word (GF-10)
                Set(b.Ring.gameObject, pulse);
                float s = 1f;
                if (pulse)
                {
                    float rs = calm ? 1.4f : PulseScale(age), ra = calm ? 0.8f : PulseAlpha(age);
                    b.Ring.rectTransform.sizeDelta = Vector2.one * BoxSize * 1.6f * rs;
                    var rc = Amber; rc.a = ra; b.Ring.color = rc;
                    if (!calm) s = 1f + 0.12f * Mathf.Sin(age * Mathf.PI * 2f * 0.8f);
                }
                b.Rt.localScale = Vector3.one * s;
            }
            for (int i = nv; i < boxes.Count; i++) Set(boxes[i].Rt.gameObject, false);
            for (int i = nv; i < edges.Count; i++) Set(edges[i].Rt.gameObject, false);
            DrawPings(now);
        }

        void DrawLibCams(Raid raid)
        {
            var ls = raid.LibCameras;
            while (libDots.Count < ls.Count) libDots.Add(MakeDot());   // S7 review minor 8: a dot alone, no unused watch line
            for (int i = 0; i < libDots.Count; i++)
            {
                Vector2 q = default;
                // kr0 2026-12-02: in First Light a broken camera stays on the map, dimmed and small, so the pilot counts what is left (the strip says 3/6)
                bool broken = i < ls.Count && ls[i].Broken;
                float seen = TraceIntel.Alpha(TraceIntel.Kind.LibCamera, i);   // GDD-D267: only once traced, fading
                bool on = i < ls.Count && seen > 0f && (!broken || FirstLightCams(raid)) && !raid.Liberated && raid.LibCamsOnMap && screen.ProjectPoint(new Vector3(ls[i].X, ls[i].Y, ls[i].Z), out q);
                Set(libDots[i].gameObject, on);
                if (!on) continue;
                var lc = broken ? Grey : CamRed; lc.a *= seen;
                libDots[i].rectTransform.anchoredPosition = q; libDots[i].color = lc; libDots[i].rectTransform.sizeDelta = Vector2.one * CamSize * (broken ? 0.9f : 1.25f);
            }
        }

        // An amber chevron at the keep-in box's edge toward an off-frame shut vault, with its distance from the local mech.
        void DrawEdge(Edge e, bool show, Vault v, Mech me, bool pulse, float age, bool calm, Vector2 size)
        {
            Set(e.Rt.gameObject, show);
            if (!show) return;
            var sp = screen.ScreenPointOf(DoorPoint(v));
            var p = new Vector2(sp.x, sp.y) / screen.CanvasScale;
            if (sp.z < 0f) p = size - p;                                       // behind the lens: mirror through the centre
            var at = EdgePoint(p, size);
            e.Rt.anchoredPosition = at;
            var d = p - size * 0.5f;
            e.Arrow.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg + 90f);   // the Down sprite points along -y
            e.Arrow.rectTransform.anchoredPosition = d.normalized * 14f;
            int m = me != null ? Mathf.RoundToInt(Mathf.Sqrt((me.X - v.X) * (me.X - v.X) + (me.Z - v.Z) * (me.Z - v.Z))) : 0;
            if (m != e.Metres) { e.Metres = m; e.Label.text = EdgeText(m); }
            e.Label.rectTransform.anchoredPosition = -d.normalized * 30f;
            e.Rt.localScale = Vector3.one * (pulse && !calm ? 1f + 0.15f * Mathf.Sin(age * Mathf.PI * 2f * 0.8f) : 1f);
        }

        void DrawPings(float now)
        {
            for (int i = 0; i < pings.Length; i++)
            {
                var p = pings[i]; if (p == null) continue;
                float age = now - p.T0;
                bool on = age >= 0f && age < PingTime;
                Vector2 at = default;
                if (on) on = screen.ProjectPoint(p.At, out at);
                if (p.Ring == null) { if (!on) continue; p.Ring = MakePing(); }
                Set(p.Ring.gameObject, on);
                if (!on) continue;
                float u = age / PingTime;
                p.Ring.rectTransform.anchoredPosition = at;
                p.Ring.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(30f, 90f, u);
                var c = CamRed; c.a = 1f - u; p.Ring.color = c;
            }
        }

        public void Hide()
        {
            if (countCard.gameObject.activeSelf) countCard.gameObject.SetActive(false);
            for (int i = 0; i < boxes.Count; i++) Set(boxes[i].Rt.gameObject, false);
            for (int i = 0; i < edges.Count; i++) Set(edges[i].Rt.gameObject, false);
            for (int i = 0; i < cams.Count; i++) { Set(cams[i].Dot.gameObject, false); Set(cams[i].Line.gameObject, false); }
            for (int i = 0; i < libDots.Count; i++) Set(libDots[i].gameObject, false);
            for (int i = 0; i < pings.Length; i++) if (pings[i] != null && pings[i].Ring != null) Set(pings[i].Ring.gameObject, false);
        }

        static Vector3 DoorPoint(Vault v) => new Vector3(v.X, v.DoorY + 2f, v.Z);
        static void Set(GameObject g, bool on) { if (g.activeSelf != on) g.SetActive(on); }
        static Sprite RingSprite() { if (ringSprite == null) ringSprite = Hardlight.InkKit.InkUiArt.Ring(6f, 0, 3f); return ringSprite; }   // Unity's null: a destroyed sprite is rebuilt

        Box MakeBox()
        {
            var go = new GameObject("vault", typeof(RectTransform)); go.transform.SetParent(host, false);
            var rt = (RectTransform)go.transform; rt.anchorMin = rt.anchorMax = Vector2.zero; rt.sizeDelta = Vector2.zero;
            var ring = HlUi.Img(rt, "pulse", RingSprite(), Amber, Vector2.zero, Vector2.one * BoxSize * 1.6f, new Vector2(0.5f, 0.5f));
            var icon = HlUi.Img(rt, "box", NetsightArt.Crate(), Amber, Vector2.zero, Vector2.one * BoxSize, new Vector2(0.5f, 0.5f));
            icon.gameObject.AddComponent<Outline>().effectColor = NetsightScreen.Ink;
            var slot = HlUi.Img(rt, "door", null, NetsightScreen.Ink, new Vector2(0, -2), new Vector2(BoxSize * 0.28f, BoxSize * 0.42f), new Vector2(0.5f, 0.5f));
            var tag = HlUi.Img(rt, "tag", HlUi.Panel, NetsightScreen.Paper, new Vector2(0, -BoxSize * 0.5f - 14f), new Vector2(110, 28), new Vector2(0.5f, 0.5f));
            var label = HlUi.Label(rt, Word, 21, Amber, new Vector2(0, -BoxSize * 0.5f - 14f), new Vector2(160, 28), TextAnchor.MiddleCenter, false, 2f);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            ring.gameObject.SetActive(false); tag.gameObject.SetActive(false);
            return new Box { Rt = rt, Icon = icon, Slot = slot, Ring = ring, Tag = tag, Label = label };
        }

        Cam MakeCam()
        {
            var line = HlUi.Img(host, "watch line", null, CamRed, Vector2.zero, new Vector2(10, LineWidth), Vector2.zero);
            line.rectTransform.pivot = new Vector2(0f, 0.5f);
            line.gameObject.SetActive(false);
            return new Cam { Dot = MakeDot(), Line = line };
        }

        // A camera's dot (a vault camera's with its watch line above; a Liberation camera's alone, GDD-D214).
        Image MakeDot()
        {
            var dot = HlUi.Img(host, "camera", NetsightArt.Disc(), CamRed, Vector2.zero, Vector2.one * CamSize, Vector2.zero);
            dot.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            dot.gameObject.AddComponent<Outline>().effectColor = NetsightScreen.Ink;
            dot.gameObject.SetActive(false);
            return dot;
        }

        /// The objects drawn for Liberation cameras (tests: a dot each, no watch line).
        public int LibCamObjects => libDots.Count;

        Edge MakeEdge()
        {
            var go = new GameObject("vault chevron", typeof(RectTransform)); go.transform.SetParent(host, false);
            var rt = (RectTransform)go.transform; rt.anchorMin = rt.anchorMax = Vector2.zero; rt.sizeDelta = Vector2.zero;
            var arrow = HlUi.Img(rt, "chevron", HlUi.Down, Amber, Vector2.zero, new Vector2(34, 26), new Vector2(0.5f, 0.5f));
            arrow.gameObject.AddComponent<Outline>().effectColor = NetsightScreen.Ink;
            var label = HlUi.Label(rt, "", 22, Amber, Vector2.zero, new Vector2(160, 28), TextAnchor.MiddleCenter, false, 2f);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            go.SetActive(false);
            return new Edge { Rt = rt, Arrow = arrow, Label = label };
        }

        Image MakePing()
        {
            var img = HlUi.Img(host, "squad drop mark", RingSprite(), CamRed, Vector2.zero, Vector2.one * 30f, Vector2.zero);
            img.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            return img;
        }
    }
}
