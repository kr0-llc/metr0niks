using Hardlight.Sim;
using Metr0niks.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Hardlight.Runtime.Ui
{
    /// <summary>GDD-D234 (1), (4): the player's words for the State's per-op clock (once Crackdown). It counts in levels: "ALERT LEVEL 3".
    /// The level names are the State's voice, at most 3 words, the last held past the list (no top level, GDD-D158).
    /// Slots (review 2026-11-30 must-fix 1): the code names levels 0 to 7 and holds 7 past the end; the lore drafts
    /// (content/text/bark/2026-11-30-alert-level-names.yaml, kr0's picks) are slots L1 to L8, and slot L(n+1) names level n: L1 is level 0
    /// (every op starts there), L8 is level 7 and every level past it. Slot Lk is Names[k - 1]; the Spanish lines are Lang keys alert.level.0 to 7 (es.json).</summary>
    public static class AlertWords
    {
        public const string Title = "ALERT LEVEL";
        /// <summary>"ALERT LEVEL n".</summary>
        public static string Label(int level) => Title + " " + level;

        // kr0's picks (2026-12-01 00:05Z, "sure"; GDD-D234), from the lore-writer's drafts (content/text/bark/2026-11-30-alert-level-names.yaml). Final, not drafts.
        public const bool NamesAreDraft = false;
        static readonly string[] Names =
        {
            "SMILE, YOU'RE SAFE",   // level 0, slot L1
            "STAMP PENDING",        // level 1, slot L2
            "FILE FLAGGED",         // level 2, slot L3
            "UNITS DISPATCHED",     // level 3, slot L4
            "CURFEW IN FORCE",      // level 4, slot L5
            "NO APPEALS",           // level 5, slot L6: from level 5 every enemy lands tougher (HlTune.CrackScaleFrom)
            "NAMES STRUCK",         // level 6, slot L7
            "KEEP SMILING",         // level 7, slot L8: held past 7
        };
        public static int NameCount => Names.Length;
        static readonly string[] keys = { "alert.level.0", "alert.level.1", "alert.level.2", "alert.level.3", "alert.level.4", "alert.level.5", "alert.level.6", "alert.level.7" };
        /// <summary>Level n's Loc key (Resources/Text/lang: en.json holds Names, es.json the Spanish); below 0 reads as 0, past the list the last holds.</summary>
        public static string Key(int level) => keys[Index(level)];
        /// <summary>Level n's name in English (the source, kr0's picks); below 0 reads as 0, past the list the last name holds.</summary>
        public static string EnglishName(int level) => Names[Index(level)];
        /// <summary>Level n's name in the current language (Loc.T; English when a table lacks it); below 0 reads as 0, past the list the last holds.</summary>
        public static string LevelName(int level) => Loc.T(Key(level));
        static int Index(int level) => level < 0 ? 0 : level >= Names.Length ? Names.Length - 1 : level;
        /// <summary>The lore draft slot that names this level: "L1" for level 0 ... "L8" for level 7 and past it.</summary>
        public static string SlotOf(int level) => "L" + (Index(level) + 1);

        /// <summary>GDD-D234 (kr0 2026-12-01, "whole op timer"): the panel's clock in seconds: the op time banked before this mission
        /// (RulesProfile.OpTicksStart: OpProgress.OpTicks solo, RaidSetup.OpTicks in co-op, so host and guest show the same number) plus the
        /// mission's own Raid.Clock. A climb raid banks nothing: the raid's own clock. Mission time only; the ? stop's screen does not count.</summary>
        public static float OpClock(int bankedTicks, int raidTick) => (float)(((long)System.Math.Max(0, bankedTicks) + System.Math.Max(0, raidTick)) / (double)FixedClock.Hz);
        public static float OpClock(Raid r) => r == null ? 0f : OpClock(r.Rules != null ? r.Rules.OpTicksStart : 0, r.Tick);

        /// <summary>Whole hundredths of a second in t (a hair of slack so 754.79 is not read as 754.78 in float).</summary>
        public static long Hundredths(float seconds) => seconds <= 0f ? 0 : (long)System.Math.Floor(seconds * 100.0 + 1e-2);
        /// <summary>The timer's big part: "mm:ss" (minutes grow past 99; never hours).</summary>
        public static string Timer(float seconds)
        {
            long cs = Hundredths(seconds), s = cs / 100;
            return (s / 60).ToString("00") + ":" + (s % 60).ToString("00");
        }
        static readonly string[] hund = MakeHund();
        static string[] MakeHund() { var a = new string[100]; for (int i = 0; i < 100; i++) a[i] = "." + i.ToString("00"); return a; }
        /// <summary>The timer's small part: ".hh" (cached strings, no garbage per frame).</summary>
        public static string TimerHundredths(float seconds) => hund[(int)(Hundredths(seconds) % 100)];
    }

    /// <summary>The Alert Level strip decision (kr0 2026-12-01, "follow risk of rain example. as it scrolls you can read it"): the name strip
    /// under the fixed pointer scrolls with the Alert points, like Risk of Rain 2. Pure numbers, tested without a scene. The strip's place
    /// is f, in levels from the shown level: 0 puts the current name's centre under the pointer, 1 the next one's, -1 the one before (a
    /// level up the scroll has not caught up with yet). Names never cut: each fades by its distance from the window's edges and is gone
    /// before the window's mask could clip a letter.</summary>
    public static class AlertStrip
    {
        /// <summary>The reel's x for strip place f: toward the next name (dNext: centre to centre) for f &gt;= 0, back toward the one before
        /// (dPrev) for f &lt; 0. Continuous over a level up: f = 1 at level n is f = 0 at level n + 1, and f = s - 1 is the same spot as s one level down.</summary>
        public static float Offset(float f, float dPrev, float dNext) => f >= 0f ? -f * dNext : -f * dPrev;

        /// <summary>A name's alpha from its text's left and right edges (window units, 0 at the pointer): 1 while it is FadeW or more inside
        /// both edges, falling to 0 as either edge nears the window's (half wide), 0 once a letter would cross it.</summary>
        public static float Alpha(float left, float right, float half, float fadeW)
        {
            float m = Mathf.Min(left + half, half - right);
            return m <= 0f ? 0f : m >= fadeW ? 1f : m / fadeW;
        }
    }

    /// <summary>
    /// GDD-D234 (3): the Alert Level panel, top right over the scrap count (the old CrackdownMeter's slot, CrackdownStrip.W wide), a Risk of
    /// Rain 2 style panel in the FLAT look: a gunmetal plate, the State's red. Left: ALERT LEVEL over the big level number, the x2 tag beside it
    /// while the clock counts double (GDD-D229, Liberation's late waves). Right: the op timer mm:ss with small hundredths on a darker inset
    /// (GDD-D234 "whole op timer": the op's banked mission time plus Raid.Clock from the drop, frozen when the raid ends; the view adds the time since the last sim tick, capped at one tick, so the
    /// hundredths run smooth; never fed back). Under them a striped bar filling to the next level (Raid.CrackdownTierShare), and a strip of
    /// level names behind a fixed pointer (the Alert Level strip decision, RoR2's scroll): the names sit end to end, each in a block its own
    /// width (every name fits at NameSize, EN and ES), the current one under the pointer at an empty bar, the next one (red block) sliding in
    /// from the right as the bar fills; a name fades whole at the window's edges (AlertStrip.Alpha), never cut.
    /// Plain view: reads the raid, writes nothing; text is rebuilt only when it changes (the hundredths' Text from a cached table).
    /// The beat on a level up (number punch, pulse, edge glow) and the strip's smoothing are the juicer's (AlertLevelBeat): it sets
    /// StripDriven and calls SetStrip with its eased place; without it the panel snaps the strip to the share.
    /// </summary>
    public sealed class AlertLevelPanel
    {
        // layout, canvas units at 1920 x 1080; the content's height is CrackdownStrip.H (the strip keeps the HUD's column constants)
        public const float TitleH = 26f, NumberH = 48f, TopH = TitleH + NumberH, LeftW = 150f, TimerW = 152f;
        public const float BarH = 10f, NamesH = 34f, Gap = 6f, PointerW = 18f, PointerH = 12f;
        /// <summary>The name window's width (the plate's inner width), the fade band at each edge, the block's padding each side of its
        /// name, the gap between blocks, and the widest name that can sit whole and opaque under the pointer.</summary>
        public const float WindowW = CrackdownStrip.W - 2f * CrackdownStrip.Pad, FadeW = 12f, NamePad = 8f, SlotGap = 4f, MaxNameW = WindowW - 2f * FadeW;
        /// <summary>The strip's slots: the name before, the current, the next, the one after it.</summary>
        public const int PrevSlot = 0, CurSlot = 1, NextSlot = 2, AfterSlot = 3, Slots = 4;
        public const int TitleSize = 22, NumberSize = 48, TimerSize = 46, HundSize = 24, NameSize = 22, LateSize = 28;
        public static readonly Color Gunmetal = Hex("1d2126"), GunmetalDeep = Hex("111316"), Bone = Hex("e8e0cc"), Stripe = Hex("3b4048");
        public static readonly Color Red = CrackdownStrip.Red;
        public static readonly Color NextBlock = new Color(Red.r * 0.75f, Red.g * 0.75f, Red.b * 0.75f, 1f), PrevText = new Color(0.62f, 0.64f, 0.68f, 1f);

        readonly RectTransform root, fillRt, reel, pointer;
        readonly Image plate, fill;
        readonly Text title, number, timer, hundredths, late;
        readonly Text[] names; readonly RectTransform[] blocks; readonly float[] textW = new float[Slots], slotX = new float[Slots], alpha = { -1f, -1f, -1f, -1f };
        int shownLevel = -1, lastTick = -1; long shownSecond = -1; float sub, shownShare = -1f, stripF = float.NaN; bool lateShown; object raidFor; Lang langShown;

        public RectTransform Root => root;
        public bool Visible => root.gameObject.activeSelf;
        public int LevelShown => shownLevel;
        public string LabelShown => title.text + " " + number.text;
        public string NameUnderPointer => names[CurSlot].text;
        public string NextName => names[NextSlot].text;
        public string TimerShown => timer.text + hundredths.text;
        public float FillShown => fillRt.anchorMax.x;
        public bool LateTagShown => late.gameObject.activeInHierarchy;
        public Text TitleText => title; public Text NumberText => number; public Text TimerText => timer; public Text HundredthsText => hundredths; public Text LateText => late;
        public Image Backing => plate;
        /// <summary>True while the plate wears the level 5+ State red (CrackdownStrip.HardPlate: every enemy lands tougher).</summary>
        public bool HardShown => plate.color == CrackdownStrip.HardPlate;
        public RectTransform Bar => (RectTransform)fillRt.parent;
        /// <summary>The name reel (prev, current, next, after); SetStrip moves it. x 0 puts the current name under the pointer.</summary>
        public RectTransform Reel => reel;
        /// <summary>Set by the beat (AlertLevelBeat): it eases the strip and calls SetStrip; the plain panel then leaves the reel alone.</summary>
        public bool StripDriven { get; set; }
        /// <summary>The strip place last shown (levels from LevelShown; AlertStrip.Offset).</summary>
        public float StripShown => stripF;
        public Text NameText(int slot) => names[slot];
        /// <summary>A slot's name alpha now (0 when the slot is off: no level before 0).</summary>
        public float NameAlpha(int slot) => names[slot].transform.parent.gameObject.activeSelf ? alpha[slot] : 0f;
        /// <summary>The width of a slot's name at NameSize (canvas units) and its text box's width.</summary>
        public float NameWidth(int slot) => textW[slot];
        public float NameBoxWidth(int slot) => names[slot].rectTransform.sizeDelta.x;
        /// <summary>A slot's name edges now, window units with 0 at the pointer.</summary>
        public float NameLeft(int slot) => reel.anchoredPosition.x + slotX[slot] - textW[slot] * 0.5f;
        public float NameRight(int slot) => reel.anchoredPosition.x + slotX[slot] + textW[slot] * 0.5f;
        /// <summary>Centre to centre: the current name to the next one, and the one before to the current one.</summary>
        public float NextDistance => slotX[NextSlot] - slotX[CurSlot];
        public float PrevDistance => slotX[CurSlot] - slotX[PrevSlot];
        public RectTransform Pointer => pointer;

        AlertLevelPanel(RectTransform root, Image plate, RectTransform fillRt, Image fill, RectTransform reel, RectTransform pointer, Text title, Text number, Text timer, Text hund, Text late, Text[] names)
        {
            this.root = root; this.plate = plate; this.fillRt = fillRt; this.fill = fill; this.reel = reel; this.pointer = pointer;
            this.title = title; this.number = number; this.timer = timer; hundredths = hund; this.late = late; this.names = names;
            blocks = new RectTransform[Slots];
            for (int i = 0; i < Slots; i++) blocks[i] = (RectTransform)names[i].transform.parent;
        }

        static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }

        static RectTransform TopLeft(RectTransform rt, float x, float y) { rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1); rt.anchoredPosition = new Vector2(x, y); return rt; }

        /// <summary>Builds the panel above the scrap count (scrapRoot: top-right anchored), its top CrackdownStrip.Head above the scrap's top.</summary>
        public static AlertLevelPanel Build(RectTransform scrapRoot, Font shout) => Build(scrapRoot, shout, new Vector2(0, CrackdownStrip.Head));

        /// <summary>GDD-D272: the HUD builds the panel on its combat root, top right at (-40, -CrackdownStrip.Top): the head of the right column.</summary>
        public static readonly Vector2 HudAt = new Vector2(-40f, -CrackdownStrip.Top);

        /// <summary>Builds the panel under parent, its top-right corner at `at` (anchored top right).</summary>
        public static AlertLevelPanel Build(RectTransform parent, Font shout, Vector2 at)
        {
            float w = CrackdownStrip.W, p = CrackdownStrip.Pad, inner = w - 2f * p;
            var bg = HlUi.Img(parent, "AlertLevel", null, CrackdownStrip.Plate, at, new Vector2(w, CrackdownStrip.PlateH), new Vector2(1, 1));
            var rt = bg.rectTransform;
            Text T(Transform parent, string s, int size, Color c, Vector2 box, TextAnchor a, float outline)
            {
                var t = HlUi.Label(parent, s, size, c, Vector2.zero, box, a, true, outline);
                if (shout != null) t.font = shout;
                t.horizontalOverflow = HorizontalWrapMode.Overflow;
                return t;
            }
            // left: ALERT LEVEL over the number, x2 beside the number
            var title = T(rt, AlertWords.Title, TitleSize, Red, new Vector2(LeftW, TitleH), TextAnchor.MiddleLeft, 1f);
            TopLeft(title.rectTransform, p, -p);
            var number = T(rt, "0", NumberSize, Bone, new Vector2(70f, NumberH), TextAnchor.MiddleLeft, 2f);
            TopLeft(number.rectTransform, p, -p - TitleH);
            var late = T(rt, CrackdownStrip.LateTag, LateSize, CrackdownStrip.Hot, new Vector2(56f, NumberH), TextAnchor.MiddleLeft, 1.5f);
            TopLeft(late.rectTransform, p + 72f, -p - TitleH);
            late.gameObject.SetActive(false);
            // right: the timer on its inset
            var inset = HlUi.Img(rt, "TimerInset", null, GunmetalDeep, new Vector2(-p, -p), new Vector2(TimerW, TopH), new Vector2(1, 1));
            var timer = T(inset.rectTransform, "00:00", TimerSize, Bone, new Vector2(TimerW - 44f, TopH), TextAnchor.MiddleRight, 1.5f);
            TopLeft(timer.rectTransform, 2f, 0f);
            var hund = T(inset.rectTransform, ".00", HundSize, Bone, new Vector2(40f, TopH * 0.55f), TextAnchor.MiddleLeft, 1f);
            TopLeft(hund.rectTransform, TimerW - 42f, -6f);
            // the striped bar
            float barY = -(p + TopH + Gap);
            var track = HlUi.Img(rt, "Track", StripeSprite(), Stripe, new Vector2(p, barY), new Vector2(inner, BarH), new Vector2(0, 1));
            track.type = Image.Type.Tiled; track.pixelsPerUnitMultiplier = StripeTile / BarH;
            var f = HlUi.Img(track.rectTransform, "Fill", StripeSprite(), Red, Vector2.zero, Vector2.zero, new Vector2(0, 0));
            f.type = Image.Type.Tiled; f.pixelsPerUnitMultiplier = StripeTile / BarH;
            var fr = f.rectTransform; fr.anchorMin = Vector2.zero; fr.anchorMax = new Vector2(0f, 1f); fr.pivot = new Vector2(0f, 0.5f); fr.offsetMin = fr.offsetMax = Vector2.zero;
            // the name strip: a masked window, the reel of four blocks laid end to end (sized per name in Layout), the pointer over its middle
            float namesY = barY - BarH - Gap;
            var win = HlUi.Img(rt, "Names", null, GunmetalDeep, new Vector2(p, namesY), new Vector2(inner, NamesH), new Vector2(0, 1));
            win.gameObject.AddComponent<RectMask2D>();
            var reel = HlUi.Node(win.rectTransform, "Reel");
            Text Slot(string name, Color back, Color text)
            {
                var s = HlUi.Img(reel, name, null, back, Vector2.zero, new Vector2(2f * NamePad, NamesH), new Vector2(0.5f, 0.5f));
                var t = T(s.rectTransform, "", NameSize, text, new Vector2(0f, NamesH), TextAnchor.MiddleCenter, 1f);
                t.resizeTextForBestFit = false;   // every name fits at NameSize: the block grows to the name, the name never shrinks
                return t;
            }
            var slots = new[] { Slot("Prev", GunmetalDeep, PrevText), Slot("Current", Gunmetal, Color.white), Slot("Next", NextBlock, Bone), Slot("After", NextBlock, Bone) };
            var ptr = HlUi.Img(rt, "Pointer", HlUi.Down, Color.white, new Vector2(p + inner * 0.5f - PointerW * 0.5f, namesY + PointerH * 0.5f), new Vector2(PointerW, PointerH), new Vector2(0, 1));
            rt.gameObject.SetActive(false);
            return new AlertLevelPanel(rt, bg, fr, f, reel, ptr.rectTransform, title, number, timer, hund, late, slots);
        }

        // Diagonal stripes (white on clear, tiled; the Image tints them): the bar's hazard look, a code shape (no art asset).
        const float StripeTile = 16f;
        static Sprite stripe;
        static Sprite StripeSprite()
        {
            if (stripe != null) return stripe;
            const int n = 16; var px = new Color32[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) px[y * n + x] = ((x + y) % n) < n / 2 ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 110);
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "alert stripes", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            t.SetPixels32(px); t.Apply(false, false);
            return stripe = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }

        /// <summary>The ALERT LEVEL title's colour: State red on the gunmetal plate, Bone from level 5 (CrackdownStrip.Hard) where the plate is
        /// dark State red (review 2026-11-30 item 3: red on red read under 4.5:1).</summary>
        public static Color TitleColour(int level) => CrackdownStrip.Hard(level) ? Bone : Red;

        /// <summary>WCAG contrast ratio of two opaque colours (sRGB): (L1 + 0.05) / (L2 + 0.05).</summary>
        public static float Contrast(Color a, Color b)
        {
            float L(Color c) { float Ch(float v) => v <= 0.03928f ? v / 12.92f : Mathf.Pow((v + 0.055f) / 1.055f, 2.4f); return 0.2126f * Ch(c.r) + 0.7152f * Ch(c.g) + 0.0722f * Ch(c.b); }
            float x = L(a), y = L(b); return (Mathf.Max(x, y) + 0.05f) / (Mathf.Min(x, y) + 0.05f);
        }

        /// <summary>The level the raid shows: the sim's, or the start level before the first tick sets it (GDD-D158).</summary>
        public static int LevelOf(Raid r) => System.Math.Max(r.CrackdownTier, HlTune.CrackTierOf(r.CrackdownStart));
        /// <summary>Shown while a raid is playing with the Alert Level on; hidden once it ends.</summary>
        public static bool Shown(Raid r) => r != null && HlTune.CrackdownOn && r.State == RaidState.Playing;

        /// <summary>Once a frame.</summary>
        public void Tick(Raid r, float dt)
        {
            bool on = Shown(r);
            if (root.gameObject.activeSelf != on) { root.gameObject.SetActive(on); ForgetStrip(); }
            if (!on) return;
            if (!ReferenceEquals(r, raidFor)) { raidFor = r; shownLevel = -1; shownSecond = -1; shownShare = -1f; lastTick = -1; lateShown = !CrackdownStrip.LateShown(r); }
            int level = LevelOf(r);
            if (level != shownLevel || langShown != Loc.Current)   // a language switch (Settings) re-reads the names
            {
                shownLevel = level; langShown = Loc.Current;
                number.text = level.ToString();
                title.color = TitleColour(level);   // level 5+: Bone on the dark-red plate (State red there was under 4.5:1)
                Layout(level);
            }
            bool lateNow = CrackdownStrip.LateShown(r);
            if (lateNow != lateShown) { lateShown = lateNow; late.gameObject.SetActive(lateNow); }
            // the timer: the whole op's clock (banked missions + this mission's Raid.Clock, GDD-D234), plus the time since the last sim tick
            // (at most one tick) so the hundredths run smooth
            if (r.Tick != lastTick) { lastTick = r.Tick; sub = 0f; } else sub = Mathf.Min(sub + Mathf.Max(0f, dt), FixedClock.Dt);
            float t = AlertWords.OpClock(r) + sub;
            long sec = AlertWords.Hundredths(t) / 100;
            if (sec != shownSecond) { shownSecond = sec; timer.text = AlertWords.Timer(t); }
            string hh = AlertWords.TimerHundredths(t);
            if (!ReferenceEquals(hundredths.text, hh)) hundredths.text = hh;
            float share = Mathf.Clamp01(r.CrackdownTierShare);
            if (share != shownShare) { shownShare = share; fillRt.anchorMax = new Vector2(share, 1f); }
            if (!StripDriven) SetStrip(share);   // plain: the strip snaps to the share (the beat eases it)
            var pc = CrackdownStrip.Hard(level) ? CrackdownStrip.HardPlate : CrackdownStrip.Plate;
            if (plate.color != pc) plate.color = pc;
        }

        /// <summary>The names for this level and the blocks sized to them, laid end to end with the current one centred at x 0. Only on a level
        /// or language change (text generation here, never per frame).</summary>
        void Layout(int level)
        {
            names[PrevSlot].text = level > 0 ? AlertWords.LevelName(level - 1) : "";
            blocks[PrevSlot].gameObject.SetActive(level > 0);
            names[CurSlot].text = AlertWords.LevelName(level);
            names[NextSlot].text = AlertWords.LevelName(level + 1);
            names[AfterSlot].text = AlertWords.LevelName(level + 2);
            for (int i = 0; i < Slots; i++)
            {
                textW[i] = Mathf.Ceil(names[i].preferredWidth);
                names[i].rectTransform.sizeDelta = new Vector2(textW[i] + 2f, NamesH);
                blocks[i].sizeDelta = new Vector2(textW[i] + 2f * NamePad, NamesH);
            }
            float Half(int i) => blocks[i].sizeDelta.x * 0.5f;
            slotX[CurSlot] = 0f;
            slotX[PrevSlot] = -(Half(CurSlot) + SlotGap + Half(PrevSlot));
            slotX[NextSlot] = Half(CurSlot) + SlotGap + Half(NextSlot);
            slotX[AfterSlot] = slotX[NextSlot] + Half(NextSlot) + SlotGap + Half(AfterSlot);
            for (int i = 0; i < Slots; i++) blocks[i].anchoredPosition = new Vector2(slotX[i], 0f);
            ForgetStrip();
        }

        /// <summary>Re-place the reel and re-send every fade on the next SetStrip (after a relayout or the panel showing again).</summary>
        void ForgetStrip() { stripF = float.NaN; for (int i = 0; i < Slots; i++) alpha[i] = -1f; }

        /// <summary>Places the strip at f levels from LevelShown (clamped to -1..1: the scroll is never more than a name behind or ahead) and
        /// fades each name by its distance from the window's edges. Moves the reel's anchoredPosition and sets CanvasRenderer alphas only;
        /// no layout, no text, no garbage. A no-op when f has not changed.</summary>
        public void SetStrip(float f)
        {
            f = Mathf.Clamp(f, -1f, 1f);
            if (f == stripF) return;
            stripF = f;
            float x = AlertStrip.Offset(f, PrevDistance, NextDistance);
            var at = reel.anchoredPosition;
            if (at.x != x) reel.anchoredPosition = new Vector2(x, at.y);
            for (int i = 0; i < Slots; i++)
            {
                float c = x + slotX[i], a = AlertStrip.Alpha(c - textW[i] * 0.5f, c + textW[i] * 0.5f, WindowW * 0.5f, FadeW);
                if (a != alpha[i]) { alpha[i] = a; names[i].canvasRenderer.SetAlpha(a); }
            }
        }
    }
}
