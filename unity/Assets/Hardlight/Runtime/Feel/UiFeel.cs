using System.Collections.Generic;
using Hardlight.Runtime.Ui;
using UnityEngine;
using UnityEngine.UI;
using PInk = Hardlight.InkKit.Ink;

namespace Hardlight.Runtime.Feel
{
    // The pure motion numbers behind the menus' feel (UI build S1 juice, 2026-11-16), so the EditMode tests read them. Times are seconds of
    // unscaled time from the moment a screen opens. Reduced effects (FeelSettings.Reduced): fades only, never a slam, a scale, a slide or a shake.
    public static class UiMotion
    {
        // the drop splash: the panel slams in, the district name stamps on, the two stickers slap on after it
        public const float SplashIn = 0.12f, SplashFrom = 1.06f;
        public const float NameAt = 0.15f, NameSlam = 0.09f, NameFrom = 1.35f;
        public const float StickerAt0 = 0.38f, StickerAt1 = 0.48f, StickerPop = 0.08f, StickerFrom = 1.2f;
        public const float FadeTime = 0.15f;                       // every reduced-effects fade, and the alpha of a slam's first frames
        // the ink wipe from the splash into the street
        public const float WipeTime = 0.35f, WipeFadeTime = 0.3f;
        // the report: the contract stamp slams at StampAt, its second sound StampAfter later; the bank pops when the count lands
        public const float StampAt = 0.6f, StampSlam = 0.1f, StampFrom = 1.8f, StampAfter = 0.08f;
        public const float ShakePx = 6f, ShakeTime = 0.15f;
        public const float CountPopFrom = 1.12f, CountPop = 0.15f;
        // the pause page slides up into place
        public const float PauseIn = 0.14f, PauseSlide = 36f;
        // buttons: hover or keyboard focus grows a little, a press dips; eased with this time constant
        public const float Hover = 1.04f, Press = 0.95f, ButtonEase = 0.06f;
        // the title's live garage: a slow camera breath (metres), 14 to 25 s a cycle
        public const float BreathX = 0.3f, BreathY = 0.15f, BreathZ = 0.2f;
        /// No menu motion ever scales past this.
        public const float MaxScale = 1.8f;

        static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;

        /// A slam: from `from` down to 1 over dur, accelerating into the paper (ease-in); `from` before it starts. Reduced: 1.
        public static float Slam(float t, float from, float dur, bool reduced)
        {
            if (reduced) return 1f;
            float k = Clamp01(t / dur);
            return Mathf.Min(MaxScale, from + (1f - from) * k * k);
        }

        /// A pop: from `from` back to 1 over dur, fast then settling (ease-out). Reduced: 1.
        public static float Pop(float t, float from, float dur, bool reduced)
        {
            if (reduced || t < 0f) return 1f;
            float k = Clamp01(t / dur), e = 1f - (1f - k) * (1f - k);
            return Mathf.Min(MaxScale, from + (1f - from) * e);
        }

        /// How visible an element is t seconds after it is due: 0 before; reduced fades over FadeTime; otherwise up in 40 ms (the slam carries it).
        public static float Appear(float t, bool reduced) => t < 0f ? 0f : Clamp01(t / (reduced ? FadeTime : 0.04f));

        /// The ink wipe's cover, 1 to 0: the band retreats over WipeTime (ease-in-out); reduced fades it over WipeFadeTime.
        public static float WipeCover(float t, bool reduced)
        {
            float k = Clamp01(t / (reduced ? WipeFadeTime : WipeTime));
            return reduced ? 1f - k : 1f - k * k * (3f - 2f * k);
        }

        /// The stamp panel's sideways shake t seconds after the stamp lands: a decaying swing never past ShakePx. Reduced: 0.
        public static float Shake(float t, bool reduced) => Shake(t, ShakePx, ShakeTime, reduced);

        /// The pause page's offset in y (px): PauseSlide below, easing up to 0 over PauseIn. Reduced: 0.
        public static float PauseOffset(float t, bool reduced)
        {
            if (reduced) return 0f;
            float k = Clamp01(t / PauseIn);
            return -PauseSlide * (1f - k) * (1f - k);
        }

        public static float PauseAlpha(float t) => Clamp01(t / PauseIn);

        /// A button's target scale. Reduced: 1 (the colour tint still shows the hover).
        public static float ButtonScale(bool hover, bool pressed, bool reduced) => reduced ? 1f : pressed ? Press : hover ? Hover : 1f;

        /// The title camera's breath at a time. Reduced: none.
        public static Vector3 Breath(float time, bool reduced) => reduced ? Vector3.zero :
            new Vector3(Mathf.Sin(time * 2f * Mathf.PI * 0.07f) * BreathX, Mathf.Sin(time * 2f * Mathf.PI * 0.05f + 1f) * BreathY, Mathf.Sin(time * 2f * Mathf.PI * 0.04f + 2f) * BreathZ);

        // the receipt (UI S4): the paper feeds down from above over FeedTime (ease-out), each line prints at LineAt(i) with a printer tick,
        // BANKED prints after the last line, PAID slams at StampAt (after every line). Reduced: no feed, the lines fade in on the same beats.
        public const float FeedTime = 0.4f, FeedFrom = 220f, LineAt0 = 0.08f, LineGap = 0.055f;
        // the destroyed card: the State-red MECH DESTROYED stamp slams heavier (bigger start, longer fall, a wider and longer shake of the card)
        public const float DestroyedAt = 0.18f, DestroyedSlam = 0.12f, DestroyedFrom = 1.6f, DestroyedAfter = 0.09f;
        public const float DestroyedShakePx = 10f, DestroyedShakeTime = 0.22f;
        // the garage crew tabs: the shelf (or Dao's card) slides up into place; the powers holo flickers in with a cyan scan line
        public const float TabSlide = 0.15f, TabSlideFrom = 48f, HoloFlicker = 0.15f;
        // the title: the poster crossfades to the loop's first frame
        public const float PosterFade = 0.3f;
        /// No menu motion holds a button back longer than this (seconds) (kr0, S4: UI feel, never in the way).
        public const float MaxInputDelay = 0.15f;
        /// The most flicker dips (alpha falls) a holo shows: one burst, never a strobe.
        public const int MaxFlickerDips = 2;

        /// The receipt's offset in y (px): FeedFrom above, easing down to 0 over FeedTime. Reduced: 0.
        public static float FeedOffset(float t, bool reduced)
        {
            if (reduced) return 0f;
            float k = Clamp01(t / FeedTime);
            return FeedFrom * (1f - k) * (1f - k);
        }

        /// When receipt line i prints (seconds from the report opening). Line `count` is the BANKED row.
        public static float LineAt(int i) => LineAt0 + i * LineGap;

        /// A decaying sideways swing never past px, over time seconds. Reduced: 0.
        public static float Shake(float t, float px, float time, bool reduced)
        {
            if (reduced || t < 0f || t >= time) return 0f;
            float d = 1f - t / time;
            return px * d * Mathf.Sin(t * 2f * Mathf.PI * 30f);
        }

        /// A garage panel's offset in y (px) after its tab opens: TabSlideFrom below, easing up to 0 over TabSlide. Reduced: 0.
        public static float TabOffset(float t, bool reduced)
        {
            if (reduced || t < 0f) return 0f;
            float k = Clamp01(t / TabSlide);
            return -TabSlideFrom * (1f - k) * (1f - k);
        }

        /// The powers holo's alpha as it flickers in: two short dips, then steady at 1 by HoloFlicker. Reduced: a plain fade over FadeTime.
        public static float HoloAlpha(float t, bool reduced)
        {
            if (reduced) return Appear(t, true);
            if (t < 0f) return 0f;
            float k = t / HoloFlicker;
            return k < 0.25f ? 0.7f : k < 0.4f ? 0.15f : k < 0.6f ? 0.85f : k < 0.7f ? 0.4f : 1f;
        }

        /// The holo's scan line, 0 (top) to 1 (bottom) over HoloFlicker; -1 when it is gone (or reduced: never drawn).
        public static float HoloScan(float t, bool reduced) => reduced || t < 0f || t >= HoloFlicker ? -1f : t / HoloFlicker;

        /// The poster's alpha over the first video frame: 1 to 0 over PosterFade.
        public static float PosterAlpha(float t) => 1f - Clamp01(t / PosterFade);

        /// True on the frame a clock passes a mark (a cue fires once).
        public static bool Crossed(float prev, float now, float at) => prev < at && now >= at;

        /// How far the bank count is, 0..1.
        public static float CountProgress(int shown, int from, int to) => to == from ? 1f : Clamp01((shown - from) / (float)(to - from));
    }

    // The menus' feel layer: the splash slam and stamp, the ink wipe into the raid, the title's camera breath, button hover and press,
    // the pause page sliding in, the report's receipt feed, printer ticks, count ticks and PAID stamp, the destroyed card's stamp,
    // the garage tab slide and holo flicker, the title poster's crossfade to the loop, the Effects slider preview. A watcher that reads the
    // screens through their public hooks (HlGame.Splash, Report, Pause, Title, the GarageScreen's OnTab) and moves only their transforms,
    // alphas and sounds; it never writes game state. Booted once per play session; idle with no HlGame.
    public sealed class UiFeel : MonoBehaviour
    {
        public static UiFeel Instance { get; private set; }
        /// The ink wipe's canvas: over the splash (35), pause (40) and settings (45), under the co-op NetOverlay (90) (review S5).
        public const int WipeOrder = 89;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance != null) return;
            var go = new GameObject("ui feel") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(go);
            go.AddComponent<UiFeel>(); go.AddComponent<HudFeel>();
        }

        HlGame game; Phase was = (Phase)(-1);
        // splash
        CanvasGroup splashGroup, nameGroup, sticker0Group, sticker1Group; RectTransform sticker0, sticker1; float splashT = -1f;
        // wipe
        Canvas wipeCanvas; RectTransform wipeBand; Image wipeImg; float wipeT = -1f;
        // report: the receipt (feed, lines, BANKED row, PAID stamp) and the destroyed card (its stamp)
        CanvasGroup stampGroup, receiptGroup, bankGroup, destroyedGroup, dStampGroup; RectTransform receipt, bankRow, destroyed, dStamp; Vector2 receiptAt, destroyedAt;
        readonly RectTransform[] lineRows = new RectTransform[ReportScreen.MaxLines]; readonly CanvasGroup[] lineGroups = new CanvasGroup[ReportScreen.MaxLines];
        Text bankText; float reportT = -1f, countPopT = -1f, lastCount = -9f;
        int lastShown; bool counted, countDone;
        // garage
        GarageScreen garage; RectTransform slider; Vector2 sliderAt; float tabT = -1f, holoT = -1f; CanvasGroup holoGroup; RectTransform holoScan;
        // title
        TitleBackdrop backdrop; RawImage posterFade; Texture2D posterSeen; float fadeT = -1f;
        // pause
        CanvasGroup pauseGroup; Vector2 pauseAt; bool pauseWas; float pauseT = -1f;
        // buttons and the effects slider
        readonly List<UiHoverTick> ticks = new List<UiHoverTick>(); float scanT; float lastEffects = -1f, lastPreview = -9f;
        Vector3 breathLeft = new Vector3(float.NaN, 0f, 0f), breathOff;

        void Awake() { Instance = this; }
        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (garage != null) garage.OnTab -= OnTab;
            if (backdrop != null) backdrop.FirstFrame -= OnFirstFrame;
        }

        static CanvasGroup Group(Component c) { if (c == null) return null; var g = c.GetComponent<CanvasGroup>(); if (g == null) g = c.gameObject.AddComponent<CanvasGroup>(); g.interactable = true; return g; }

        void Bind(HlGame g)
        {
            game = g; was = (Phase)(-1); splashT = wipeT = reportT = pauseT = -1f; pauseWas = false; lastEffects = -1f;
            var s = g.Splash;
            if (s != null && s.Root != null)
            {
                splashGroup = Group(s.Root); nameGroup = Group(s.District);
                sticker0 = s.Contract != null ? (RectTransform)s.Contract.transform.parent : null; sticker1 = s.Condition != null ? (RectTransform)s.Condition.transform.parent : null;
                sticker0Group = Group(sticker0); sticker1Group = Group(sticker1);
            }
            var r = g.Report;
            if (r != null) BindReport(r);
            BindGarage(g.GetComponentInChildren<GarageScreen>(true));
            BindTitle(g.Title != null ? g.Title.Backdrop : null);
            var p = g.Pause;
            if (p != null && p.Root != null) { pauseGroup = Group(p.Root); pauseAt = p.Root.anchoredPosition; }
            BuildWipe();
        }

        /// The receipt's line row i and its BANKED row (ReportScreen names them Line0..5 and Bank); the tests pin the names.
        public static RectTransform ReceiptLine(RectTransform receipt, int i) => receipt.Find("Line" + i) as RectTransform;
        public static RectTransform BankRow(RectTransform receipt) => receipt.Find("Bank") as RectTransform;

        void BindReport(ReportScreen r)
        {
            receipt = r.ReceiptCard; destroyed = r.DestroyedCard; dStamp = r.DestroyedStamp; bankText = r.BankText;   // UI S4: the 72 pt count
            if (r.StampBox != null) stampGroup = Group(r.StampBox);
            if (receipt != null)
            {
                receiptAt = receipt.anchoredPosition; receiptGroup = Group(receipt);
                for (int i = 0; i < lineRows.Length; i++) { lineRows[i] = ReceiptLine(receipt, i); lineGroups[i] = Group(lineRows[i]); }
                bankRow = BankRow(receipt); bankGroup = Group(bankRow);
            }
            if (destroyed != null) { destroyedAt = destroyed.anchoredPosition; destroyedGroup = Group(destroyed); }
            dStampGroup = Group(dStamp);
        }

        void BindGarage(GarageScreen s)
        {
            if (garage != null) garage.OnTab -= OnTab;
            garage = s; tabT = holoT = -1f; slider = null; holoGroup = null; holoScan = null;
            if (s == null) return;
            s.OnTab += OnTab;
            if (s.PowersHolo != null)
            {
                holoGroup = Group(s.PowersHolo);
                var go = new GameObject("Scan", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(s.PowersHolo, false);
                holoScan = (RectTransform)go.transform; holoScan.anchorMin = new Vector2(0f, 1f); holoScan.anchorMax = new Vector2(1f, 1f); holoScan.pivot = new Vector2(0.5f, 0.5f);
                holoScan.sizeDelta = new Vector2(0f, 6f);
                var img = go.GetComponent<Image>(); img.color = new Color(PInk.Cyan.r, PInk.Cyan.g, PInk.Cyan.b, 0.85f); img.raycastTarget = false;
                go.SetActive(false);
            }
        }

        void BindTitle(TitleBackdrop b)
        {
            if (backdrop != null) backdrop.FirstFrame -= OnFirstFrame;
            backdrop = b; fadeT = -1f;
            if (b == null || b.Image == null) return;
            b.FirstFrame += OnFirstFrame;
            if (posterFade == null)
            {
                var go = new GameObject("PosterFade", typeof(RectTransform), typeof(RawImage));
                go.transform.SetParent(b.Image.transform.parent, false);
                var rt = (RectTransform)go.transform; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
                go.AddComponent<AspectRatioFitter>().aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                posterFade = go.GetComponent<RawImage>(); posterFade.raycastTarget = false;
                go.SetActive(false);
            }
        }

        // a crew tab opened: PARTS slides the shelf up, NEXT RAID Dao's card, POWERS flickers the holo in; each has its own soft sound
        void OnTab(GarageScreen.Tab t)
        {
            UiSfx.Play(UiCues.Tab(t));
            if (slider != null && tabT >= 0f) slider.anchoredPosition = sliderAt;   // a quick second click: the last slide lands first
            slider = t == GarageScreen.Tab.Parts ? garage.Panel : t == GarageScreen.Tab.NextRaid ? garage.Note : null;
            tabT = slider != null ? 0f : -1f;
            if (slider != null) sliderAt = slider.anchoredPosition;
            holoT = t == GarageScreen.Tab.Powers ? 0f : -1f;
            if (t != GarageScreen.Tab.Powers) EndHolo();
        }

        void OnFirstFrame()
        {
            if (posterFade == null || posterSeen == null) return;
            posterFade.texture = posterSeen;
            var fit = posterFade.GetComponent<AspectRatioFitter>(); fit.aspectRatio = posterSeen.width / (float)Mathf.Max(1, posterSeen.height);
            posterFade.transform.SetSiblingIndex(backdrop.Image.transform.GetSiblingIndex() + 1);   // just over the loop, under the logo and buttons
            posterFade.color = Color.white; posterFade.gameObject.SetActive(true); fadeT = 0f;
        }

        void BuildWipe()
        {
            if (wipeCanvas != null) return;
            wipeCanvas = HlUi.Canvas("HlInkWipe", WipeOrder); wipeCanvas.transform.SetParent(transform, false);
            Destroy(wipeCanvas.GetComponent<GraphicRaycaster>());
            var go = new GameObject("Ink", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(wipeCanvas.transform, false);
            wipeBand = (RectTransform)go.transform; wipeBand.anchorMin = Vector2.zero; wipeBand.anchorMax = Vector2.one; wipeBand.offsetMin = wipeBand.offsetMax = Vector2.zero;
            wipeImg = go.GetComponent<Image>(); wipeImg.color = HlUi.Ink0; wipeImg.raycastTarget = false;
            wipeCanvas.gameObject.SetActive(false);
        }

        void LateUpdate()
        {
            var g = HlGame.Instance;
            if (g == null) { game = null; if (wipeCanvas != null && wipeCanvas.gameObject.activeSelf) wipeCanvas.gameObject.SetActive(false); return; }
            if (!ReferenceEquals(g, game)) Bind(g);
            float dt = Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);   // a load hitch never skips a whole motion
            bool reduced = FeelSettings.Reduced;
            var ph = g.Phase;
            if (ph != was)
            {
                if (ph == Phase.Splash) { splashT = 0f; UiSfx.Play(UiCues.SplashIn); }
                if (was == Phase.Splash && ph == Phase.Raid) { wipeT = 0f; UiSfx.Play(UiCues.InkWipe); }
                if (ph == Phase.Report) { reportT = 0f; counted = countDone = false; countPopT = -1f; lastShown = g.Report != null ? g.Report.ShownBank : 0; }
                if (was == Phase.Report) EndReport();
                if (was == Phase.Garage) EndGarage();
                was = ph;
            }
            if (ph == Phase.Splash) TickSplash(dt, reduced);
            TickWipe(dt, reduced);
            if (ph == Phase.Report) TickReport(g, dt, reduced);
            TickPause(g, dt, reduced);
            if (ph == Phase.Title) TickTitle(g, reduced);
            TickPoster(g, dt);
            if (ph == Phase.Garage) TickGarage(dt, reduced);
            TickButtons(g, dt);
            TickEffects(g);
        }

        void TickSplash(float dt, bool reduced)
        {
            float prev = splashT; splashT += dt; float t = splashT;
            var s = game.Splash; if (s == null || s.Root == null) return;
            s.Root.localScale = Vector3.one * UiMotion.Pop(t, UiMotion.SplashFrom, UiMotion.SplashIn, reduced);
            if (splashGroup != null) splashGroup.alpha = UiMotion.Appear(t, reduced);
            float nt = t - UiMotion.NameAt;
            if (s.District != null) s.District.rectTransform.localScale = Vector3.one * (nt < 0f ? 1f : UiMotion.Slam(nt, UiMotion.NameFrom, UiMotion.NameSlam, reduced));
            if (nameGroup != null) nameGroup.alpha = UiMotion.Appear(nt, reduced);
            if (UiMotion.Crossed(prev, t, UiMotion.NameAt + (reduced ? 0f : UiMotion.NameSlam))) UiSfx.Play(UiCues.NameStamp);
            Sticker(sticker0, sticker0Group, prev, t, UiMotion.StickerAt0, reduced);
            Sticker(sticker1, sticker1Group, prev, t, UiMotion.StickerAt1, reduced);
        }

        static void Sticker(RectTransform card, CanvasGroup grp, float prev, float t, float at, bool reduced)
        {
            if (card == null) return;
            float st = t - at;
            card.localScale = Vector3.one * UiMotion.Pop(st, UiMotion.StickerFrom, UiMotion.StickerPop, reduced);
            if (grp != null) grp.alpha = UiMotion.Appear(st, reduced);
            if (UiMotion.Crossed(prev, t, at)) UiSfx.Play(UiCues.Sticker);
        }

        void TickWipe(float dt, bool reduced)
        {
            if (wipeCanvas == null) return;
            bool on = wipeT >= 0f;
            if (wipeCanvas.gameObject.activeSelf != on) wipeCanvas.gameObject.SetActive(on);
            if (!on) return;
            wipeT += dt;
            float cover = UiMotion.WipeCover(wipeT, reduced);
            // the band retreats to the right edge (the street is revealed left to right); reduced: the whole screen fades
            wipeBand.anchorMin = new Vector2(reduced ? 0f : 1f - cover, 0f);
            var c = wipeImg.color; c.a = reduced ? cover : 1f; wipeImg.color = c;
            if (cover <= 0f) wipeT = -1f;
        }

        void TickReport(HlGame g, float dt, bool reduced)
        {
            var r = g.Report; if (r == null) return;
            float prev = reportT; reportT += dt; float t = reportT;
            if (r.ShowsReceipt) TickReceipt(g, r, prev, t, dt, reduced);
            else if (destroyed != null && destroyed.gameObject.activeInHierarchy) TickDestroyed(prev, t, reduced);
        }

        // the receipt feeds down from above while its lines print one by one (a tick each), BANKED prints last and counts, PAID slams
        void TickReceipt(HlGame g, ReportScreen r, float prev, float t, float dt, bool reduced)
        {
            int lines = 0;
            for (int i = 0; i < lineRows.Length; i++)
            {
                if (lineRows[i] == null || !lineRows[i].gameObject.activeSelf) continue;
                float at = UiMotion.LineAt(lines);
                if (lineGroups[i] != null) lineGroups[i].alpha = UiMotion.Appear(t - at, reduced);
                if (UiMotion.Crossed(prev, t, at)) UiSfx.Play(UiCues.PrinterTick(lines));
                lines++;
            }
            float bankAt = UiMotion.LineAt(lines);
            if (bankGroup != null) bankGroup.alpha = UiMotion.Appear(t - bankAt, reduced);
            if (UiMotion.Crossed(prev, t, bankAt)) UiSfx.Play(UiCues.PrinterTick(lines));
            if (receiptGroup != null) receiptGroup.alpha = UiMotion.Appear(t, reduced);
            // the PAID stamp: hidden, then slammed onto the receipt at StampAt with a thud, a confirm and a short shake of the paper
            float shake = 0f;
            if (r.StampBox != null && r.StampBox.gameObject.activeInHierarchy)
            {
                float st = t - UiMotion.StampAt;
                r.StampBox.localScale = Vector3.one * (st < 0f ? 1f : UiMotion.Slam(st, UiMotion.StampFrom, UiMotion.StampSlam, reduced));
                if (stampGroup != null) stampGroup.alpha = UiMotion.Appear(st, reduced);
                float land = UiMotion.StampAt + (reduced ? 0f : UiMotion.StampSlam);
                if (UiMotion.Crossed(prev, t, land)) UiSfx.Play(UiCues.Stamp(true));          // the stamp always says PAID (S4); FAILED is a line
                if (UiMotion.Crossed(prev, t, land + UiMotion.StampAfter)) UiSfx.Play(UiCues.StampAfter(true));
                shake = UiMotion.Shake(t - land, reduced);
            }
            if (receipt != null) receipt.anchoredPosition = receiptAt + new Vector2(shake, UiMotion.FeedOffset(t, reduced));
            // the bank count: a rising scrap tick as the number moves (once BANKED is printed), a chord and a pop as it lands on the bank
            int shown = r.ShownBank, to = g.Campaign != null ? g.Campaign.Save.Bank : shown;
            if (shown != lastShown)
            {
                lastShown = shown; counted = true;
                var c = UiCues.CountTick(UiMotion.CountProgress(shown, g.BankBefore, to));
                if (t >= bankAt && Time.unscaledTime - lastCount >= c.Gap) { lastCount = Time.unscaledTime; UiSfx.Play(c); }
            }
            if (counted && !countDone && shown == to) { countDone = true; countPopT = 0f; UiSfx.Play(UiCues.CountDone); }
            if (countPopT >= 0f && bankText != null)
            {
                countPopT += dt;
                bankText.rectTransform.localScale = Vector3.one * UiMotion.Pop(countPopT, UiMotion.CountPopFrom, UiMotion.CountPop, reduced);
                if (countPopT >= UiMotion.CountPop) { countPopT = -1f; bankText.rectTransform.localScale = Vector3.one; }
            }
        }

        // the destroyed card: up at once (a fade), then the State-red stamp slams down heavier than PAID with a low thud, a refusal and a wider shake
        void TickDestroyed(float prev, float t, bool reduced)
        {
            if (destroyedGroup != null) destroyedGroup.alpha = UiMotion.Appear(t, reduced);
            float shake = 0f;
            if (dStamp != null)
            {
                float st = t - UiMotion.DestroyedAt;
                dStamp.localScale = Vector3.one * (st < 0f ? 1f : UiMotion.Slam(st, UiMotion.DestroyedFrom, UiMotion.DestroyedSlam, reduced));
                if (dStampGroup != null) dStampGroup.alpha = UiMotion.Appear(st, reduced);
                float land = UiMotion.DestroyedAt + (reduced ? 0f : UiMotion.DestroyedSlam);
                if (UiMotion.Crossed(prev, t, land)) UiSfx.Play(UiCues.DestroyedStamp);
                if (UiMotion.Crossed(prev, t, land + UiMotion.DestroyedAfter)) UiSfx.Play(UiCues.DestroyedAfter);
                shake = UiMotion.Shake(t - land, UiMotion.DestroyedShakePx, UiMotion.DestroyedShakeTime, reduced);
            }
            destroyed.anchoredPosition = destroyedAt + new Vector2(shake, 0f);
        }

        // leaving the report mid-motion never leaves the paper offset, a line hidden or the count enlarged
        void EndReport()
        {
            reportT = -1f;
            if (receipt != null) receipt.anchoredPosition = receiptAt;
            if (destroyed != null) destroyed.anchoredPosition = destroyedAt;
            if (receiptGroup != null) receiptGroup.alpha = 1f;
            if (bankGroup != null) bankGroup.alpha = 1f;
            if (destroyedGroup != null) destroyedGroup.alpha = 1f;
            for (int i = 0; i < lineGroups.Length; i++) if (lineGroups[i] != null) lineGroups[i].alpha = 1f;
            if (bankText != null) bankText.rectTransform.localScale = Vector3.one;
            if (dStamp != null) dStamp.localScale = Vector3.one;
            countPopT = -1f;
        }

        // the garage tab motion: the shelf or Dao's card slides up, the holo flickers in under a cyan scan line
        void TickGarage(float dt, bool reduced)
        {
            if (tabT >= 0f && slider != null)
            {
                tabT += dt;
                slider.anchoredPosition = sliderAt + new Vector2(0f, UiMotion.TabOffset(tabT, reduced));
                if (tabT >= UiMotion.TabSlide) { slider.anchoredPosition = sliderAt; tabT = -1f; }
            }
            if (holoT >= 0f && holoGroup != null)
            {
                holoT += dt;
                holoGroup.alpha = UiMotion.HoloAlpha(holoT, reduced);
                float scan = UiMotion.HoloScan(holoT, reduced);
                if (holoScan != null)
                {
                    if (holoScan.gameObject.activeSelf != scan >= 0f) holoScan.gameObject.SetActive(scan >= 0f);
                    if (scan >= 0f) holoScan.anchoredPosition = new Vector2(0f, -scan * garage.PowersHolo.rect.height);
                }
                if (holoT >= Mathf.Max(UiMotion.HoloFlicker, reduced ? UiMotion.FadeTime : 0f)) EndHolo();
            }
        }

        void EndHolo()
        {
            holoT = -1f;
            if (holoGroup != null) holoGroup.alpha = 1f;
            if (holoScan != null && holoScan.gameObject.activeSelf) holoScan.gameObject.SetActive(false);
        }

        void EndGarage()
        {
            if (slider != null && tabT >= 0f) slider.anchoredPosition = sliderAt;
            tabT = -1f; EndHolo();
        }

        // the title: remember the poster while it shows; on the loop's first frame (OnFirstFrame) it fades off the video over PosterFade
        void TickPoster(HlGame g, float dt)
        {
            if (backdrop == null || backdrop.Image == null) return;
            if (g.Phase == Phase.Title && backdrop.Image.texture is Texture2D poster) posterSeen = poster;
            if (fadeT < 0f || posterFade == null) return;
            fadeT += dt;
            float a = g.Phase == Phase.Title ? UiMotion.PosterAlpha(fadeT) : 0f;
            posterFade.color = new Color(1f, 1f, 1f, a);
            if (a <= 0f) { fadeT = -1f; posterFade.gameObject.SetActive(false); posterFade.texture = null; }
        }

        void TickPause(HlGame g, float dt, bool reduced)
        {
            var p = g.Pause; if (p == null || p.Root == null) return;
            bool on = p.gameObject.activeInHierarchy;
            if (on && !pauseWas) { pauseT = 0f; UiSfx.Play(UiCues.PauseIn); }
            pauseWas = on;
            if (!on || pauseT < 0f) return;
            pauseT += dt;
            p.Root.anchoredPosition = pauseAt + new Vector2(0f, UiMotion.PauseOffset(pauseT, reduced));
            if (pauseGroup != null) pauseGroup.alpha = UiMotion.PauseAlpha(pauseT);
            if (pauseT >= UiMotion.PauseIn) { p.Root.anchoredPosition = pauseAt; if (pauseGroup != null) pauseGroup.alpha = 1f; pauseT = -1f; }
        }

        // the title's live garage breathes: HlGame placed the camera this frame (Update); the breath rides on top, never accumulating
        void TickTitle(HlGame g, bool reduced)
        {
            if (g.Title == null || g.Title.Backdrop.Current != TitleBackdrop.Mode.LiveGarage) return;
            var run = HlRunner.Instance; if (run == null || run.Cam == null) return;
            var tr = run.Cam.transform; var at = tr.position;
            if (at == breathLeft) at -= breathOff;                       // nobody placed the camera since our last breath: take it off first
            breathOff = UiMotion.Breath(Time.unscaledTime, reduced);
            tr.position = breathLeft = at + breathOff;
        }

        // every HlUi button carries a UiHoverTick: give each one a UiPress (hover and press motion) once
        void TickButtons(HlGame g, float dt)
        {
            if ((scanT -= dt) > 0f) return;
            scanT = 0.5f;
            g.GetComponentsInChildren(true, ticks);
            foreach (var t in ticks) if (!t.TryGetComponent<UiPress>(out _)) t.gameObject.AddComponent<UiPress>();
        }

        // the Effects slider: a click at the new level as it moves, so the player hears what they set
        void TickEffects(HlGame g)
        {
            float e = g.Effects;
            if (lastEffects >= 0f && Mathf.Abs(e - lastEffects) > 0.001f && g.SettingsOpen)
            {
                var c = UiCues.EffectsPreview;
                if (Time.unscaledTime - lastPreview >= c.Gap) { lastPreview = Time.unscaledTime; UiSfx.Play(c); }
            }
            lastEffects = e;
        }
    }

    // A button's hover and press motion: grows a little under the pointer or the keyboard focus, dips on a press or a submit.
    // Unscaled time (menus run while the game is paused); reduced effects: no motion (the colour tint stays).
    public sealed class UiPress : MonoBehaviour, UnityEngine.EventSystems.IPointerEnterHandler, UnityEngine.EventSystems.IPointerExitHandler,
        UnityEngine.EventSystems.IPointerDownHandler, UnityEngine.EventSystems.IPointerUpHandler, UnityEngine.EventSystems.ISelectHandler,
        UnityEngine.EventSystems.IDeselectHandler, UnityEngine.EventSystems.ISubmitHandler
    {
        bool hover, focus, down; float submitT = -1f, scale = 1f;
        public void OnPointerEnter(UnityEngine.EventSystems.PointerEventData e) => hover = true;
        public void OnPointerExit(UnityEngine.EventSystems.PointerEventData e) { hover = false; down = false; }
        public void OnPointerDown(UnityEngine.EventSystems.PointerEventData e) => down = true;
        public void OnPointerUp(UnityEngine.EventSystems.PointerEventData e) => down = false;
        public void OnSelect(UnityEngine.EventSystems.BaseEventData e) => focus = true;
        public void OnDeselect(UnityEngine.EventSystems.BaseEventData e) => focus = false;
        public void OnSubmit(UnityEngine.EventSystems.BaseEventData e) => submitT = 0.08f;
        void OnDisable() { hover = down = false; submitT = -1f; scale = 1f; transform.localScale = Vector3.one; }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (submitT >= 0f) submitT -= dt;
            float target = UiMotion.ButtonScale(hover || focus, down || submitT >= 0f, FeelSettings.Reduced);
            scale = Mathf.Lerp(scale, target, 1f - Mathf.Exp(-dt / UiMotion.ButtonEase));
            if (Mathf.Abs(scale - transform.localScale.x) > 0.0005f) transform.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
