using Hardlight.Runtime.Ui;
using UnityEngine;
using UnityEngine.UI;

namespace Hardlight.Runtime.Feel
{
    // GDD-D272 juice for the OBJECTIVES box: a step done (tick, mini stamp, the row greys and lifts, the next row writes in), the Alert Level
    // going up (the red edge runs down the box), the Juggernaut landing (the done rows fold), the Extract row's pulse. Pure numbers here.
    public static partial class HudMotion
    {
        // a step done, seconds from the row turning Done (DoneSerial)
        public const float CheckDraw = 0.1f;                                             // the tick draws into the checkbox
        public const float StampLand = 0.18f, StampFrom = 2.2f;                          // the mini stamp lands, scale 2.2 to 1
        public const float StampShake = 2f, StampShakeTime = 0.1f, StampShakeStep = 0.025f;   // then a 2 px shake, decaying
        public const float DoneLiftY = 6f, DoneLift = 0.35f, DoneSettle = 0.25f;         // the done row lifts 6 px and greys, then settles back
        public const float NextAt = StampLand, NextLiftY = 4f;                           // the next row rises 4 px and writes in (RowWrite)
        public const float StepBeat = DoneLift + DoneSettle;                             // 0.6 s
        // the Juggernaut lands (FoldCount rising): the stack squashes into "n DONE", which pops; the State row slams in from the right
        public const float FoldSquash = 0.2f, FoldFrom = 1.8f, FoldPop = 0.12f, FoldPopFrom = 1.15f, SlamX = 40f, SlamTime = 0.15f;
        public const float FoldTotal = FoldSquash + (FoldPop > SlamTime ? FoldPop : SlamTime);
        // the Alert Level up: the red edge runs top to bottom, holds, fades
        public const float EdgeRun = 0.3f, EdgeHold = 0.2f, EdgeFade = 0.3f, EdgePeak = 0.9f;
        public const float EdgeTotal = EdgeRun + EdgeHold + EdgeFade;
        // the Extract row: a slow breath until taken (never a strobe); none under reduced effects
        public const float PulseAmp = 0.04f, PulsePeriod = 0.8f;

        /// When the step-done beat's last piece settles (tests: at most 0.6 s).
        public static float StepBeatEnd => Mathf.Max(StepBeat, Mathf.Max(NextAt + RowWrite, StampLand + StampShakeTime));

        public static float CheckScale(float t, bool reduced) => reduced ? 1f : EaseOut(Fade(t, 0f, CheckDraw));
        public static float CheckAlpha(float t) => Fade(t, 0f, CheckDraw);
        /// The mini stamp's scale: 2.2 at 0, accelerating down to 1 at StampLand (it lands). Reduced: 1.
        public static float StampScale(float t, bool reduced)
        {
            if (reduced) return 1f;
            float k = Fade(t, 0f, StampLand);
            return StampFrom + (1f - StampFrom) * k * k;
        }
        public static float StampAlpha(float t) => Fade(t, 0f, StampLand);
        /// The stamp's shake after it lands: +-2 px, flipping every 25 ms, decaying to 0 over StampShakeTime. Reduced: 0.
        public static float StampShakeX(float t, bool reduced)
        {
            float s = t - StampLand;
            if (reduced || s < 0f || s >= StampShakeTime) return 0f;
            float sign = (((int)(s / StampShakeStep)) & 1) == 0 ? 1f : -1f;
            return sign * StampShake * (1f - s / StampShakeTime);
        }
        /// The done row's lift (px up): up to DoneLiftY by DoneLift, then back to 0 by StepBeat. Reduced: 0.
        public static float DoneLiftAt(float t, bool reduced)
        {
            if (reduced || t < 0f || t >= StepBeat) return 0f;
            if (t < DoneLift) return DoneLiftY * EaseOut(t / DoneLift);
            float k = (t - DoneLift) / DoneSettle;
            return DoneLiftY * (1f - k * k * (3f - 2f * k));
        }
        /// The done row's alpha: from 1 down to its own grey (baseAlpha, the box's DoneAlpha) over DoneLift; a fade, so reduced too.
        public static float DoneAlpha(float t, float baseAlpha) => 1f + (baseAlpha - 1f) * Fade(t, 0f, DoneLift);
        public static float NextInX(float t, bool reduced) => reduced ? 0f : RowWriteX * (1f - Deal(t, NextAt, RowWrite));
        public static float NextInY(float t, bool reduced) => reduced ? 0f : -NextLiftY * (1f - Deal(t, NextAt, RowWrite));
        public static float NextInAlpha(float t) => Fade(t, NextAt, RowWrite);

        /// The fold row's scale at t: y squashes from FoldFrom to 1 over FoldSquash, then the whole row pops FoldPopFrom to 1. Reduced: 1.
        public static Vector2 FoldScale(float t, bool reduced)
        {
            if (reduced || t < 0f || t >= FoldTotal) return Vector2.one;
            if (t < FoldSquash) { float k = t / FoldSquash; return new Vector2(1f, FoldFrom + (1f - FoldFrom) * k * k); }
            float p = FoldPopFrom + (1f - FoldPopFrom) * EaseOut((t - FoldSquash) / FoldPop);
            return new Vector2(p, p);
        }
        public static float FoldAlpha(float t, bool reduced) => reduced ? Fade(t, 0f, FoldSquash) : 1f;
        public static float SlamInX(float t, bool reduced) => reduced ? 0f : SlamX * (1f - Deal(t, FoldSquash, SlamTime));
        public static float SlamInAlpha(float t) => Fade(t, FoldSquash, SlamTime);

        /// The red edge's height share (scale y from the box top) at t. Reduced: full at once (it only fades).
        public static float EdgeFill(float t, bool reduced) => reduced ? 1f : EaseOut(Fade(t, 0f, EdgeRun));
        /// The red edge's alpha: EdgePeak through the run and the hold, then a fade; reduced effects fade it in over the run instead.
        public static float EdgeAlpha(float t, bool reduced)
        {
            if (t < 0f || t >= EdgeTotal) return 0f;
            float up = reduced ? Fade(t, 0f, EdgeRun) : 1f;
            return EdgePeak * up * (1f - Fade(t, EdgeRun + EdgeHold, EdgeFade));
        }

        public static float ExtractPulse(float t, bool reduced) => reduced ? 1f : 1f + PulseAmp * (0.5f - 0.5f * Mathf.Cos(t * 2f * Mathf.PI / PulsePeriod));
    }

    /// <summary>GDD-D272: the OBJECTIVES box's feel layer. Reads Ui.ObjectivesBox's hooks (RowBody, RowGroup, MiniStamp, Check, EdgeRed, Kind,
    /// RowText, StampWord, DoneSerial, FoldCount) and the Alert Level panel's level; moves rows by offsets, scales and group alphas over the
    /// box's own layout (UiNudge), shows the row's own StampWord in its mini stamp, and runs the red edge's alpha and height. Never a row's
    /// words, colour or place. Also the box's part of the deal-in and deal-out (HudDealFeel calls StartDeal, StartDealOut). Ticked by HudFeel.</summary>
    public sealed class ObjectivesBoxFeel
    {
        const int N = ObjectivesBox.Slots;
        ObjectivesBox box; AlertLevelPanel panel;
        readonly UiNudge root = new UiNudge(addGroup: true);
        readonly UiNudge[] row = new UiNudge[N];
        readonly RectTransform[] stampRoot = new RectTransform[N], checkFill = new RectTransform[N];
        readonly Image[] stampImg = new Image[N]; readonly Graphic[] checkImg = new Graphic[N]; readonly Text[] stampText = new Text[N];
        readonly Vector2[] stampHome = new Vector2[N];
        readonly string[] stampFor = new string[N], wasDone = new string[N];
        readonly float[] doneAt = new float[N], nextAt = new float[N], foldAt = new float[N], slamAt = new float[N], stampAt = new float[N];
        readonly bool[] stampSettled = new bool[N];
        float clock, dealAt = float.NaN, outAt = float.NaN, edgeAt = float.NaN; bool edgeLit, known;
        int serialSeen, foldSeen, levelSeen;

        public ObjectivesBoxFeel() { for (int i = 0; i < N; i++) row[i] = new UiNudge(); ClearTimers(); }

        /// Tests and the verifier: seconds since the last step-done beat started on slot i (negative: none).
        public float DoneT(int i) => float.IsNaN(doneAt[i]) ? -1f : clock - doneAt[i];
        public float EdgeT => float.IsNaN(edgeAt) ? -1f : clock - edgeAt;

        public void Bind(ObjectivesBox b, AlertLevelPanel p)
        {
            Release();
            box = b; panel = p; known = false;
            if (box == null || box.Root == null) { box = null; return; }
            root.Track(box.Root);
            for (int i = 0; i < N; i++)
            {
                row[i].Track(box.RowBody(i));
                var st = box.MiniStamp(i);
                stampText[i] = st;
                stampRoot[i] = st != null ? st.rectTransform.parent as RectTransform : null;
                stampImg[i] = stampRoot[i] != null ? stampRoot[i].GetComponent<Image>() : null;
                if (stampRoot[i] != null) stampHome[i] = stampRoot[i].anchoredPosition;
                var ck = box.Check(i);
                checkFill[i] = ck != null ? ck.rectTransform.Find("Fill") as RectTransform : null;
                checkImg[i] = checkFill[i] != null ? checkFill[i].GetComponent<Graphic>() : null;
            }
        }

        /// A new raid or the HUD gone: every row, stamp and the edge back to the box's own state.
        public void Release()
        {
            root.Release();
            for (int i = 0; i < N; i++) { row[i].Release(); HideStamp(i); ResetCheck(i); wasDone[i] = null; }
            ClearTimers(); dealAt = float.NaN; outAt = float.NaN; edgeAt = float.NaN; known = false;
            SetEdge(0f, 1f);
        }

        void ClearTimers() { for (int i = 0; i < N; i++) { doneAt[i] = nextAt[i] = foldAt[i] = slamAt[i] = stampAt[i] = float.NaN; } }

        public void StartDeal() { dealAt = clock; outAt = float.NaN; }
        public void StartDealOut() { outAt = clock; dealAt = float.NaN; }

        public void Tick(float dt, bool reduced)
        {
            if (box == null) return;
            clock += dt;
            Watch();
            int n = box.Visible ? box.RowCount : 0;
            // the step-done beat: the rows that just turned Done (Done now, not Done with these words last frame)
            for (int i = 0; i < N; i++) wasDone[i] = i < n && box.Kind(i) == RowKind.Done ? box.RowText(i) : null;
            for (int i = 0; i < N; i++) TickRow(i, i < n && box.RowBody(i).gameObject.activeSelf, reduced);
            TickRoot(reduced);
            TickEdge(reduced);
        }

        // the events: DoneSerial (a step done), FoldCount rising (the Juggernaut's fold), the Alert Level panel's level rising
        void Watch()
        {
            int serial = box.DoneSerial, fold = box.FoldCount, level = panel != null ? panel.LevelShown : 0;
            if (!known) { known = true; serialSeen = serial; foldSeen = fold; levelSeen = level; return; }
            int n = box.Visible ? box.RowCount : 0;
            if (fold > foldSeen) StartFold(n);
            else if (serial > serialSeen) StartStep(n);
            if (level > levelSeen && box.Visible) edgeAt = clock;
            serialSeen = serial; foldSeen = fold; levelSeen = level;
        }

        void StartStep(int n)
        {
            int last = -1;
            for (int i = 0; i < n; i++)
            {
                if (box.Kind(i) != RowKind.Done || ReferenceEquals(wasDone[i], box.RowText(i))) continue;   // already done last frame
                doneAt[i] = clock; last = i;
                string word = box.StampWord(i);
                if (word != null && stampRoot[i] != null) ShowStamp(i, word);
            }
            if (last < 0) return;
            for (int i = last + 1; i < n; i++)
            {
                var k = box.Kind(i);
                if (k == RowKind.Current || k == RowKind.Extract) { nextAt[i] = clock; break; }
            }
        }

        void StartFold(int n)
        {
            for (int i = 0; i < n; i++)
            {
                var k = box.Kind(i);
                if (k == RowKind.Fold) foldAt[i] = clock;
                else if (k == RowKind.State) slamAt[i] = clock;
            }
        }

        void ShowStamp(int i, string word)
        {
            stampFor[i] = box.RowText(i); stampAt[i] = clock; stampSettled[i] = false;
            if (!ReferenceEquals(stampText[i].text, word)) stampText[i].text = word;   // the row's own StampWord (the hook's contract)
            if (!stampRoot[i].gameObject.activeSelf) stampRoot[i].gameObject.SetActive(true);
        }

        void HideStamp(int i)
        {
            stampFor[i] = null; stampAt[i] = float.NaN;
            var s = stampRoot[i]; if (s == null) return;
            s.localScale = Vector3.one; s.anchoredPosition = stampHome[i];
            if (stampImg[i] != null) stampImg[i].canvasRenderer.SetAlpha(1f);
            if (stampText[i] != null) stampText[i].canvasRenderer.SetAlpha(1f);
            if (s.gameObject.activeSelf) s.gameObject.SetActive(false);
        }

        void ResetCheck(int i)
        {
            if (checkFill[i] != null) checkFill[i].localScale = Vector3.one;
            if (checkImg[i] != null) checkImg[i].canvasRenderer.SetAlpha(1f);
        }

        void TickRow(int i, bool on, bool reduced)
        {
            if (!on)
            {
                row[i].Release();
                if (stampFor[i] != null) HideStamp(i);
                if (!float.IsNaN(doneAt[i])) ResetCheck(i);
                doneAt[i] = nextAt[i] = foldAt[i] = slamAt[i] = float.NaN;
                return;
            }
            // a stamp stays on its row while that row is Done with the same words; a relayout that moves it away hides it
            if (stampFor[i] != null && (box.Kind(i) != RowKind.Done || !ReferenceEquals(box.RowText(i), stampFor[i]))) HideStamp(i);
            TickStamp(i, reduced);

            Vector2 off = Vector2.zero, scale = Vector2.one; float alpha = 1f; bool any = false;
            if (!float.IsNaN(dealAt))
            {
                float t = clock - dealAt;
                if (t < HudMotion.RowAt(i) + HudMotion.RowWrite) { off.x += HudMotion.RowInX(i, t, reduced); alpha *= HudMotion.RowInAlpha(i, t); any = true; }
            }
            if (!float.IsNaN(doneAt[i]))
            {
                float t = clock - doneAt[i];
                if (t < HudMotion.StepBeat)
                {
                    off.y += HudMotion.DoneLiftAt(t, reduced);
                    float b = row[i].BaseAlpha;
                    alpha *= HudMotion.DoneAlpha(t, b) / Mathf.Max(0.01f, b);
                    any = true;
                }
                if (checkFill[i] != null && t <= HudMotion.CheckDraw + 0.05f)
                {
                    float cs = HudMotion.CheckScale(t, reduced); checkFill[i].localScale = new Vector3(cs, cs, 1f);
                    if (checkImg[i] != null) checkImg[i].canvasRenderer.SetAlpha(reduced ? HudMotion.CheckAlpha(t) : 1f);
                }
                if (t >= HudMotion.StepBeat) { doneAt[i] = float.NaN; ResetCheck(i); }
            }
            if (!float.IsNaN(nextAt[i]))
            {
                float t = clock - nextAt[i];
                if (t < HudMotion.NextAt + HudMotion.RowWrite)
                {
                    off.x += HudMotion.NextInX(t, reduced); off.y += HudMotion.NextInY(t, reduced); alpha *= HudMotion.NextInAlpha(t); any = true;
                }
                else nextAt[i] = float.NaN;
            }
            if (!float.IsNaN(foldAt[i]))
            {
                float t = clock - foldAt[i];
                if (t < HudMotion.FoldTotal) { var fs = HudMotion.FoldScale(t, reduced); scale.x *= fs.x; scale.y *= fs.y; alpha *= HudMotion.FoldAlpha(t, reduced); any = true; }
                else foldAt[i] = float.NaN;
            }
            if (!float.IsNaN(slamAt[i]))
            {
                float t = clock - slamAt[i];
                if (t < HudMotion.FoldTotal) { off.x += HudMotion.SlamInX(t, reduced); alpha *= HudMotion.SlamInAlpha(t); any = true; }
                else slamAt[i] = float.NaN;
            }
            if (!reduced && box.Kind(i) == RowKind.Extract)
            {
                float p = HudMotion.ExtractPulse(clock, false); scale.x *= p; scale.y *= p; any = true;
            }
            if (any) row[i].Apply(off, scale, alpha); else row[i].Release();
        }

        void TickStamp(int i, bool reduced)
        {
            if (stampFor[i] == null || stampSettled[i]) return;
            float t = clock - stampAt[i];
            var s = stampRoot[i];
            float sc = HudMotion.StampScale(t, reduced);
            s.localScale = new Vector3(sc, sc, 1f);
            s.anchoredPosition = stampHome[i] + new Vector2(HudMotion.StampShakeX(t, reduced), 0f);
            float a = HudMotion.StampAlpha(t);
            if (stampImg[i] != null) stampImg[i].canvasRenderer.SetAlpha(a);
            stampText[i].canvasRenderer.SetAlpha(a);
            if (t >= HudMotion.StampLand + HudMotion.StampShakeTime) { stampSettled[i] = true; s.localScale = Vector3.one; s.anchoredPosition = stampHome[i]; }
        }

        // the box's own deal: the head unrolls down from its top (pivot top right) and, at the end, rolls back up
        void TickRoot(bool reduced)
        {
            if (!float.IsNaN(dealAt))
            {
                float t = clock - dealAt;
                root.Apply(Vector2.zero, new Vector2(1f, HudMotion.BoxUnrollY(t, reduced)), HudMotion.BoxInAlpha(t, reduced));
                if (t >= HudMotion.DealInTotal) { dealAt = float.NaN; root.Release(); }
                return;
            }
            if (!float.IsNaN(outAt))
            {
                float t = clock - outAt;   // held rolled up until the raid changes (Release)
                root.Apply(Vector2.zero, new Vector2(1f, HudMotion.BoxOutY(t, reduced)), HudMotion.BoxOutAlpha(t));
            }
        }

        // the red edge down the box's left side on an Alert Level up: its height runs down from the top (pivot top left), then it fades
        void TickEdge(bool reduced)
        {
            if (float.IsNaN(edgeAt)) { if (edgeLit) SetEdge(0f, 1f); return; }
            float t = clock - edgeAt;
            if (t >= HudMotion.EdgeTotal || !box.Visible) { edgeAt = float.NaN; SetEdge(0f, 1f); return; }
            SetEdge(HudMotion.EdgeAlpha(t, reduced), HudMotion.EdgeFill(t, reduced));
        }

        void SetEdge(float a, float fill)
        {
            var e = box != null ? box.EdgeRed : null; if (e == null) { edgeLit = false; return; }
            var c = e.color;   // the box's own State red; only its alpha runs
            if (c.a != a) { c.a = a; e.color = c; }
            var rt = e.rectTransform; var s = rt.localScale;
            if (s.y != fill) rt.localScale = new Vector3(s.x, fill, s.z);
            edgeLit = a > 0f;
        }
    }
}
