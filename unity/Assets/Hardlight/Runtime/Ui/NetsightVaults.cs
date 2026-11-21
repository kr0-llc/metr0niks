using System.Collections.Generic;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace Hardlight.Runtime.Ui
{
    // GDD-D166 on the Netsight map (views only: reads Raid.Vaults and Raid.Cameras, writes nothing). Every State vault at every alert as an
    // amber box with VAULT under it (grey and CRACKED once opened), each of its cameras as a red lens dot with a thin red watch line to the door
    // (grey and dashed once shot), a "VAULTS n OF 4" card on the right edge over the legend cap, and the VAULT legend row (NetsightScreen).
    // After the First Light nudge (VaultFx) the nearest vault pulses for PulseTime: a slow amber ring and a gentle throb, no flash; reduced
    // effects keep the ring and drop the throb. Pools grow on first use and are reused; nothing is allocated per frame after that.
    public sealed class NetsightVaults
    {
        public const string Word = "VAULT", CrackedWord = "CRACKED", SealedWord = "SEALED";
        /// A vault's word on the map: VAULT, CRACKED once opened, SEALED once the doors seal (from the Uplink's activation).
        public static string WordFor(bool cracked, bool shut) => cracked ? CrackedWord : shut ? SealedWord : Word;
        /// The legend row's words (NetsightScreen.LegendRow.Vault).
        public const string LegendWords = "VAULT  ·  red line: camera";
        public const float PulseTime = 8f, BoxSize = 40f, CamSize = 16f, LineWidth = 3f;
        public static readonly Color Amber = NetsightScreen.MarkAmber, Grey = new Color(0.62f, 0.6f, 0.58f), CamRed = NetsightScreen.EnemyRed;

        /// The count card's words: vaults cracked of the vaults on the map.
        public static string CountText(int cracked, int total) => "VAULTS " + cracked + " OF " + total;

        /// Cracked vaults (pure: a test or the card).
        public static int Cracked(Raid raid)
        {
            int n = 0; if (raid == null) return 0;
            var vs = raid.Vaults; for (int i = 0; i < vs.Count; i++) if (vs[i].Cracked) n++;
            return n;
        }

        /// The VAULT legend row whenever the district has a vault (NetsightScreen ORs it into LegendFor's rows).
        public static NetsightScreen.LegendRow LegendFor(Raid raid) => raid != null && raid.Vaults.Count > 0 ? NetsightScreen.LegendRow.Vault : NetsightScreen.LegendRow.None;

        /// The pulse's ring scale and alpha at age (0..PulseTime): a slow outward ring, three a second at most, never a flash.
        public static float PulseScale(float age) => 1f + 0.9f * Frac(age * 0.8f);
        public static float PulseAlpha(float age) => age < 0f || age >= PulseTime ? 0f : (1f - Frac(age * 0.8f)) * Mathf.Clamp01((PulseTime - age) / 1.2f);
        static float Frac(float x) => x - Mathf.Floor(x);

        sealed class Box { public RectTransform Rt; public Image Icon, Slot, Ring; public Text Label; }
        sealed class Cam { public Image Dot, Line; }

        readonly NetsightScreen screen;
        readonly RectTransform host;
        readonly RectTransform countCard; readonly Text countText;
        readonly List<Box> boxes = new List<Box>();
        readonly List<Cam> cams = new List<Cam>();
        int shownCracked = -1, shownTotal = -1;
        static Sprite ringSprite;

        /// The vault the nudge points at (-1 none) and when (Time.unscaledTime) its pulse started.
        public int PulseVault { get; private set; } = -1;
        public float PulseStart { get; private set; } = -99f;
        public void Pulse(int vault, float now) { PulseVault = vault; PulseStart = now; }
        public void ClearPulse() { PulseVault = -1; PulseStart = -99f; }

        public string CountShown => countCard.gameObject.activeSelf ? countText.text : null;
        public int BoxesShown { get { int n = 0; foreach (var b in boxes) if (b.Rt.gameObject.activeSelf) n++; return n; } }
        public int LinesShown { get { int n = 0; foreach (var c in cams) if (c.Line.gameObject.activeSelf) n++; return n; } }
        public bool Pulsing(int vault) => vault >= 0 && vault < boxes.Count && boxes[vault].Ring.gameObject.activeSelf;

        public NetsightVaults(NetsightScreen screen, RectTransform host, RectTransform edge, Font letter, Font shout, Sprite panel)
        {
            this.screen = screen; this.host = host;
            var card = HlUi.Img(edge, "vault count", panel, NetsightScreen.Paper, new Vector2(-40, -322), new Vector2(210, 56), new Vector2(1, 1));
            countCard = card.rectTransform;
            countText = HlUi.Label(countCard, "", 30, NetsightScreen.Ink, Vector2.zero, new Vector2(200, 50), TextAnchor.MiddleCenter, true);
            countText.horizontalOverflow = HorizontalWrapMode.Overflow;
            if (shout != null) countText.font = shout;
            countCard.gameObject.SetActive(false);
        }

        /// Draws every vault and camera (called by NetsightScreen.DrawMarkers while the map is open).
        public void Draw(Raid raid, float now)
        {
            var vs = raid != null ? raid.Vaults : null;
            int nv = vs != null ? vs.Count : 0;
            if (nv == 0) { Hide(); return; }
            int cracked = Cracked(raid);
            if (cracked != shownCracked || nv != shownTotal) { shownCracked = cracked; shownTotal = nv; countText.text = CountText(cracked, nv); }
            if (!countCard.gameObject.activeSelf) countCard.gameObject.SetActive(true);
            var cs = raid.Cameras;
            while (cams.Count < cs.Count) cams.Add(MakeCam());
            for (int i = 0; i < cs.Count; i++)
            {
                var c = cs[i]; var k = cams[i];
                var v = c.Vault >= 0 && c.Vault < nv ? vs[c.Vault] : null;
                bool onCam = screen.ProjectPoint(new Vector3(c.X, c.Y, c.Z), out var pc);
                Vector2 pd = default;
                bool onDoor = v != null && screen.ProjectPoint(DoorPoint(v), out pd);
                Set(k.Dot.gameObject, onCam);
                if (onCam)
                {
                    k.Dot.rectTransform.anchoredPosition = pc;
                    k.Dot.color = c.Broken ? Grey : CamRed;
                    k.Dot.rectTransform.sizeDelta = Vector2.one * (c.Broken ? CamSize * 0.75f : CamSize);
                }
                bool line = onCam && onDoor;
                Set(k.Line.gameObject, line);
                if (line)
                {
                    var d = pd - pc; float len = d.magnitude;
                    var rt = k.Line.rectTransform; rt.anchoredPosition = pc; rt.sizeDelta = new Vector2(len, c.Broken ? LineWidth * 0.8f : LineWidth);
                    rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                    k.Line.sprite = c.Broken ? HlUi.Dashes : null; k.Line.type = c.Broken ? Image.Type.Tiled : Image.Type.Simple;
                    k.Line.color = c.Broken ? new Color(Grey.r, Grey.g, Grey.b, 0.55f) : new Color(CamRed.r, CamRed.g, CamRed.b, 0.8f);
                }
            }
            for (int i = cs.Count; i < cams.Count; i++) { Set(cams[i].Dot.gameObject, false); Set(cams[i].Line.gameObject, false); }
            while (boxes.Count < nv) boxes.Add(MakeBox());
            bool calm = Hardlight.Runtime.Feel.FeelSettings.Reduced, sealedAll = raid.VaultsSealed;
            for (int i = 0; i < nv; i++)
            {
                var v = vs[i]; var b = boxes[i];
                bool on = screen.ProjectPoint(DoorPoint(v), out var p);
                Set(b.Rt.gameObject, on);
                if (!on) continue;
                b.Rt.anchoredPosition = p;
                var col = v.Cracked || sealedAll ? Grey : Amber;
                b.Icon.color = col; b.Slot.color = v.Cracked ? new Color(0.25f, 0.24f, 0.28f) : NetsightScreen.Ink;
                b.Slot.rectTransform.localRotation = Quaternion.Euler(0, 0, v.Cracked ? 28f : 0f);   // the door hangs open
                b.Label.text = WordFor(v.Cracked, sealedAll); b.Label.color = col;
                float age = now - PulseStart;
                bool pulse = i == PulseVault && !v.Cracked && !sealedAll && age >= 0f && age < PulseTime;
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
        }

        public void Hide()
        {
            if (countCard.gameObject.activeSelf) countCard.gameObject.SetActive(false);
            foreach (var b in boxes) Set(b.Rt.gameObject, false);
            foreach (var c in cams) { Set(c.Dot.gameObject, false); Set(c.Line.gameObject, false); }
        }

        static Vector3 DoorPoint(Vault v) => new Vector3(v.X, v.DoorY + 2f, v.Z);
        static void Set(GameObject g, bool on) { if (g.activeSelf != on) g.SetActive(on); }

        Box MakeBox()
        {
            var go = new GameObject("vault", typeof(RectTransform)); go.transform.SetParent(host, false);
            var rt = (RectTransform)go.transform; rt.anchorMin = rt.anchorMax = Vector2.zero; rt.sizeDelta = Vector2.zero;
            if (ringSprite == null) ringSprite = Hardlight.InkKit.InkUiArt.Ring(6f, 0, 3f);   // Unity's null: a destroyed sprite is rebuilt
            var ring = HlUi.Img(rt, "pulse", ringSprite, Amber, Vector2.zero, Vector2.one * BoxSize * 1.6f, new Vector2(0.5f, 0.5f));
            var icon = HlUi.Img(rt, "box", NetsightArt.Crate(), Amber, Vector2.zero, Vector2.one * BoxSize, new Vector2(0.5f, 0.5f));
            icon.gameObject.AddComponent<Outline>().effectColor = NetsightScreen.Ink;
            var slot = HlUi.Img(rt, "door", null, NetsightScreen.Ink, new Vector2(0, -2), new Vector2(BoxSize * 0.28f, BoxSize * 0.42f), new Vector2(0.5f, 0.5f));
            var label = HlUi.Label(rt, Word, 21, Amber, new Vector2(0, -BoxSize * 0.5f - 14f), new Vector2(160, 28), TextAnchor.MiddleCenter, false, 2f);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            ring.gameObject.SetActive(false);
            return new Box { Rt = rt, Icon = icon, Slot = slot, Ring = ring, Label = label };
        }

        Cam MakeCam()
        {
            var line = HlUi.Img(host, "watch line", null, CamRed, Vector2.zero, new Vector2(10, LineWidth), Vector2.zero);
            line.rectTransform.pivot = new Vector2(0f, 0.5f);
            var dot = HlUi.Img(host, "camera", NetsightArt.Disc(), CamRed, Vector2.zero, Vector2.one * CamSize, Vector2.zero);
            dot.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            dot.gameObject.AddComponent<Outline>().effectColor = NetsightScreen.Ink;
            line.gameObject.SetActive(false); dot.gameObject.SetActive(false);
            return new Cam { Dot = dot, Line = line };
        }
    }
}
