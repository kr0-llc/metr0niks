using System.Collections.Generic;
using Metr0niks.Core;
using UnityEngine;
using UnityEngine.UI;
using Hardlight.Runtime.Ui;

namespace Hardlight.Runtime.CityMap
{
    // The step card's hologram (GDD-D230 (4)). Juicer-owned file: the implementer's slice-A version is the minimal working one, a generic
    // loop for every mission type (the Netsight grid, the kind's caption, a scan bar crossing the rect) and a ? card that turns for an
    // Unknown stop. The juicer ports the lab's Convoy and ? loops and adds the rest (plan slices A and C: Uplink with no waves, Liberation,
    // Sabotage). View only; every part stays inside the holo rect.
    public sealed class StepHolo : MonoBehaviour
    {
        public static readonly Vector2 Size = new Vector2(410, 240);
        RectTransform rt; Text caption; Image scan, qCard; Text qMark;
        readonly List<Image> grid = new List<Image>();
        public StepKind Kind { get; private set; } = (StepKind)255;
        public string Caption => caption.text;
        public RectTransform Rect => rt;

        public static StepHolo Build(Transform parent, Vector2 pos)
        {
            var back = HlUi.Img(parent, "Holo", HlUi.Panel, NetsightMesh.HoloBack, pos, Size, new Vector2(0.5f, 0.5f));
            back.gameObject.AddComponent<RectMask2D>();
            var h = back.gameObject.AddComponent<StepHolo>(); h.rt = back.rectTransform; h.Make();
            return h;
        }

        void Make()
        {
            var line = new Color(NetsightMesh.Cyan.r, NetsightMesh.Cyan.g, NetsightMesh.Cyan.b, 0.18f);
            for (int x = -4; x <= 4; x++) grid.Add(HlUi.Img(rt, "Grid", null, line, new Vector2(x * 46, 0), new Vector2(2, Size.y), new Vector2(0.5f, 0.5f)));
            for (int y = -2; y <= 2; y++) grid.Add(HlUi.Img(rt, "Grid", null, line, new Vector2(0, y * 46), new Vector2(Size.x, 2), new Vector2(0.5f, 0.5f)));
            scan = HlUi.Img(rt, "Scan", null, new Color(NetsightMesh.Cyan.r, NetsightMesh.Cyan.g, NetsightMesh.Cyan.b, 0.55f), Vector2.zero, new Vector2(4, Size.y - 20), new Vector2(0.5f, 0.5f));
            qCard = HlUi.Img(rt, "Stop", null, NetsightMesh.Amber, new Vector2(0, -6), new Vector2(110, 140), new Vector2(0.5f, 0.5f));
            qMark = HlUi.Label(qCard.rectTransform, "?", 90, NetsightMesh.Ink, Vector2.zero, new Vector2(110, 140), TextAnchor.MiddleCenter, true);
            caption = HlUi.Label(rt, "", 17, NetsightMesh.Cream, new Vector2(0, 100), new Vector2(390, 30), TextAnchor.MiddleLeft, true, 1.5f);
            foreach (var g in rt.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
        }

        /// The caption over a kind's loop. The Uplink line never says "wave" (GDD-D228: the Uplink has a steady stream, not waves).
        public static string CaptionFor(StepKind k) =>
            k == StepKind.Convoy ? "ESCORT THE TRUCK · BEAT THE IMPOUND CLOCK" : k == StepKind.Strike ? "PLANT A CHARGE AT EVERY GUARDED SITE"
            : k == StepKind.Uplink ? "SPLICE THE RELAYS · HACK IT · BEAT WHAT COMES" : k == StepKind.Liberation ? "HOLD THE ZONE · FILL THE RING"
            : k == StepKind.Unknown ? "A STOP YOU ONLY SEE ON ARRIVAL" : "HOLD THE GROUND";

        public void Show(StepKind k)
        {
            if (k == Kind) return;
            Kind = k;
            caption.text = CaptionFor(k);
            bool stop = Ops.IsRestStop(k);
            qCard.gameObject.SetActive(stop); scan.gameObject.SetActive(!stop);
        }

        void Update() => Animate(Time.unscaledTime);

        /// One frame of the loop at time t (3 s a loop).
        public void Animate(float t)
        {
            float u = (t % 3f) / 3f;
            if (scan.gameObject.activeSelf) scan.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(-Size.x * 0.5f + 10f, Size.x * 0.5f - 10f, u), -6f);
            if (qCard.gameObject.activeSelf)
            {
                float flip = Mathf.Abs(Mathf.Cos(Mathf.Clamp01((u - 0.3f) / 0.4f) * Mathf.PI));
                qCard.rectTransform.localScale = new Vector3(flip, 1f, 1f);
            }
        }
    }
}
