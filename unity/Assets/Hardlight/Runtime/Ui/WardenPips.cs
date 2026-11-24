using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.UI;
using PInk = Hardlight.InkKit.Ink;

namespace Hardlight.Runtime.Ui
{
    // GF-3 (game-feel re-audit 2026-11-23): the Warden's boss bar shows its parts. Four leg pips and two platform pips under the bar drain with each
    // part's health and show a crack when the part is down; the bar's edge flashes when any part is hit (a steady, brief glow with reduced effects).
    // View only: reads WardenState.Legs / Plats (an Enemy part; null once broken) and writes nothing back.
    public static class WardenPipLook
    {
        public const int Legs = 4, Plats = 2, Count = Legs + Plats;
        public const float FlashSeconds = 0.35f, ReducedFlashAlpha = 0.35f;

        /// The pip's fill 0..1: a part's health share; 0 for a part that is down.
        public static float Fill(Enemy part) => part == null || !part.Alive ? 0f : Mathf.Clamp01(part.Hp / Mathf.Max(1f, part.MaxHp));

        /// The part at pip i (0 to 3 the legs by slot, 4 and 5 the platforms); null once broken.
        public static Enemy Part(WardenState s, int i) => s == null ? null : i < Legs ? s.Legs[i] : s.Plats[i - Legs];

        /// A part that is down: its slot is empty (legs also set a Broken bit; a platform's slot is nulled when it breaks).
        public static bool Broken(WardenState s, int i) => s != null && (i < Legs ? s.LegBroken(i) || s.Legs[i] == null : s.Plats[i - Legs] == null);

        /// The pip's fill for the Warden's state: 0 when broken.
        public static float FillOf(WardenState s, int i) => Broken(s, i) ? 0f : Fill(Part(s, i));

        /// The edge flash's alpha for a flash with `left` seconds to run.
        public static float FlashAlpha(float left, bool reduced)
        {
            float k = Mathf.Clamp01(left / FlashSeconds);
            return reduced ? (left > 0f ? ReducedFlashAlpha : 0f) : k;
        }
    }

    /// The pips and the flash, built under the boss bar's root (HlHud) and fed the boss each frame. Hidden for any boss that is not a Warden.
    public sealed class WardenPips
    {
        const float W = 38f, H = 12f, Gap = 6f, Y = -34f, Edge = 3f;
        readonly RectTransform root; readonly RectTransform[] fill = new RectTransform[WardenPipLook.Count];
        readonly Image[] back = new Image[WardenPipLook.Count], crack = new Image[WardenPipLook.Count];
        readonly float[] last = new float[WardenPipLook.Count];
        readonly CanvasGroup flash; float flashLeft; int trackedId = -1;
        static readonly Color Cyan = PInk.Hex("38e1ff"), Ink = PInk.Hex("17140f"), Dead = PInk.Hex("5b564e"), Red = Hardlight.Runtime.Feel.HlPalette.GovRed;

        public bool Shown => root.gameObject.activeSelf;
        public float FlashLeft => flashLeft;
        public float FillShown(int i) => fill[i].anchorMax.x;
        public bool CrackShown(int i) => crack[i].gameObject.activeSelf;
        public float FlashAlphaShown => flash.alpha;

        /// Builds the pips under the track at (trackX, trackY) of `bossRoot`: the legs at the track's left end, the platforms at its right end.
        public WardenPips(RectTransform bossRoot, float trackX, float trackY, float trackW)
        {
            root = Rect(bossRoot, "WardenPips", new Vector2(0.5f, 0.5f)); root.anchoredPosition = Vector2.zero; root.sizeDelta = Vector2.zero;
            for (int i = 0; i < WardenPipLook.Count; i++)
            {
                bool leg = i < WardenPipLook.Legs;
                float left = trackX - trackW * 0.5f, right = trackX + trackW * 0.5f;
                float x = leg ? left + W * 0.5f + i * (W + Gap) : right - W * 0.5f - (WardenPipLook.Count - 1 - i) * (W + Gap);
                var cell = Rect(root, leg ? "Leg" + i : "Plat" + (i - WardenPipLook.Legs), new Vector2(0.5f, 0.5f));
                cell.anchoredPosition = new Vector2(x, trackY + Y); cell.sizeDelta = new Vector2(W, H);
                back[i] = cell.gameObject.AddComponent<Image>(); back[i].color = Ink;
                var f = Rect(cell, "Fill", Vector2.zero); f.anchorMin = new Vector2(0f, 0f); f.anchorMax = new Vector2(1f, 1f);
                f.offsetMin = new Vector2(2, 2); f.offsetMax = new Vector2(-2, -2); f.pivot = new Vector2(0f, 0.5f);
                var fi = f.gameObject.AddComponent<Image>(); fi.color = leg ? Cyan : PInk.Hex("ffb000");
                fill[i] = f;
                var c = Rect(cell, "Crack", new Vector2(0.5f, 0.5f)); c.sizeDelta = new Vector2(W + 4f, 3f); c.localRotation = Quaternion.Euler(0, 0, 20f);
                crack[i] = c.gameObject.AddComponent<Image>(); crack[i].color = Red; crack[i].gameObject.SetActive(false);
                last[i] = 1f;
            }
            // the bar's edge: four thin strips round the track, one group alpha (no hollow sprite needed)
            var fr = Rect(bossRoot, "WardenFlash", new Vector2(0.5f, 0.5f)); fr.anchoredPosition = new Vector2(trackX, trackY); fr.sizeDelta = new Vector2(trackW + 10f, 44f);
            flash = fr.gameObject.AddComponent<CanvasGroup>(); flash.alpha = 0f; flash.blocksRaycasts = false; flash.interactable = false;
            Strip(fr, "Top", 0f, 1f, 0f, Edge); Strip(fr, "Bottom", 0f, 0f, 0f, Edge); Strip(fr, "L", 0f, 0.5f, Edge, 0f); Strip(fr, "R", 1f, 0.5f, Edge, 0f);
            root.gameObject.SetActive(false); fr.gameObject.SetActive(false);
        }

        static RectTransform Rect(Transform parent, string name, Vector2 anchor)
        {
            var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform; rt.anchorMin = rt.anchorMax = rt.pivot = anchor; return rt;
        }

        static void Strip(RectTransform parent, string name, float ax, float ay, float w, float h)
        {
            var s = Rect(parent, name, new Vector2(ax, ay));
            if (w > 0f) { s.anchorMin = new Vector2(ax, 0f); s.anchorMax = new Vector2(ax, 1f); s.sizeDelta = new Vector2(w, 0f); }
            else { s.anchorMin = new Vector2(0f, ay); s.anchorMax = new Vector2(1f, ay); s.sizeDelta = new Vector2(0f, h); }
            s.anchoredPosition = Vector2.zero;
            s.gameObject.AddComponent<Image>().color = Cyan;
        }

        /// One frame: show for a Warden (null or another boss hides), set each pip, start the flash when any part lost health.
        public void Tick(Enemy boss, float dt, bool reduced)
        {
            var s = boss != null ? boss.W : null;
            bool on = s != null;
            if (root.gameObject.activeSelf != on) root.gameObject.SetActive(on);
            if (flash.gameObject.activeSelf != on) flash.gameObject.SetActive(on);
            if (!on) { trackedId = -1; flashLeft = 0f; return; }
            bool fresh = boss.Id != trackedId; trackedId = boss.Id;
            bool hit = false;
            for (int i = 0; i < WardenPipLook.Count; i++)
            {
                bool broken = WardenPipLook.Broken(s, i);
                float f = WardenPipLook.FillOf(s, i);
                if (!fresh && f < last[i] - 1e-4f) hit = true;
                last[i] = f;
                fill[i].anchorMax = new Vector2(f, 1f);
                if (fill[i].gameObject.activeSelf != f > 0.001f) fill[i].gameObject.SetActive(f > 0.001f);
                if (crack[i].gameObject.activeSelf != broken) crack[i].gameObject.SetActive(broken);
                back[i].color = broken ? Dead : Ink;
            }
            if (hit) flashLeft = WardenPipLook.FlashSeconds;
            else if (flashLeft > 0f) flashLeft = Mathf.Max(0f, flashLeft - dt);
            flash.alpha = WardenPipLook.FlashAlpha(flashLeft, reduced);
        }
    }
}
