using Hardlight.Sim;
using Metr0niks.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Hardlight.Runtime.Ui
{
    /// <summary>GDD-D234 (1), (4): the player's words for the State's per-op clock (once Crackdown). It counts in levels: "ALERT LEVEL 3".
    /// The level names are the State's voice, at most 3 words, the last held past the list (no top level, GDD-D158).
    /// Slots (review 2026-11-30 must-fix 1): the code names levels 0 to 7 and holds 7 past the end; the lore drafts
    /// (content/text/_proposed/2026-11-30-alert-level-names.yaml) are slots L1 to L8, and slot L(n+1) names level n: L1 is level 0
    /// (every op starts there), L8 is level 7 and every level past it. kr0's pick for slot Lk goes in Names[k - 1].</summary>
    public static class AlertWords
    {
        public const string Title = "ALERT LEVEL";
        /// <summary>"ALERT LEVEL n".</summary>
        public static string Label(int level) => Title + " " + level;

        // [Draft] placeholders (implementer 2026-11-30): the lore-writer drafts the real names (content/text/_proposed/2026-11-30-alert-level-names.yaml),
        // the critic keeps 3 of 5, kr0 picks. Until then every name here is a draft, not canon.
        public const bool NamesAreDraft = true;
        static readonly string[] Names =
        {
            "ROUTINE WATCH",        // level 0, slot L1  [Draft]
            "NOTICE FILED",         // level 1, slot L2  [Draft]
            "PATROLS ADVISED",      // level 2, slot L3  [Draft]
            "SECTOR SWEEP",         // level 3, slot L4  [Draft]
            "RAPID RESPONSE",       // level 4, slot L5  [Draft]
            "HEAVY UNITS CLEARED",  // level 5, slot L6  [Draft] from level 5 every enemy lands tougher (HlTune.CrackScaleFrom)
            "LOCKDOWN ORDER",       // level 6, slot L7  [Draft]
            "ERASURE ORDER",        // level 7, slot L8  [Draft] held past 7
        };
        public static int NameCount => Names.Length;
        /// <summary>Level n's name; below 0 reads as 0, past the list the last name holds.</summary>
        public static string LevelName(int level) => Names[Index(level)];
        static int Index(int level) => level < 0 ? 0 : level >= Names.Length ? Names.Length - 1 : level;
        /// <summary>The lore draft slot that names this level: "L1" for level 0 ... "L8" for level 7 and past it.</summary>
        public static string SlotOf(int level) => "L" + (Index(level) + 1);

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

    /// <summary>
    /// GDD-D234 (3): the Alert Level panel, top right over the scrap count (the old CrackdownMeter's slot, CrackdownStrip.W wide), a Risk of
    /// Rain 2 style panel in the FLAT look: a gunmetal plate, the State's red. Left: ALERT LEVEL over the big level number, the x2 tag beside it
    /// while the clock counts double (GDD-D229, Liberation's late waves). Right: the mission timer mm:ss with small hundredths on a darker inset
    /// (Raid.Clock from the drop, frozen when the raid ends; the view adds the time since the last sim tick, capped at one tick, so the
    /// hundredths run smooth; never fed back). Under them a striped bar filling to the next level (Raid.CrackdownTierShare), and a strip of
    /// level names behind a fixed pointer: the current level's name under it, the next one waiting on the right in red.
    /// Plain view: reads the raid, writes nothing; text is rebuilt only when it changes (the hundredths' Text from a cached table).
    /// The beat on a level up (number punch, the reel sliding one name, pulse, edge glow) is the juicer's (AlertLevelBeat): it can drive
    /// Root's scale, Reel's anchoredPosition.x and Pointer's colour, and listens for LevelShown changing (or the sim's CrackdownTier event).
    /// </summary>
    public sealed class AlertLevelPanel
    {
        // layout, canvas units at 1920 x 1080; the content's height is CrackdownStrip.H (the strip keeps the HUD's column constants)
        public const float TitleH = 26f, NumberH = 48f, TopH = TitleH + NumberH, LeftW = 150f, TimerW = 152f;
        public const float BarH = 10f, NamesH = 34f, Gap = 6f, SlotW = 190f, PointerW = 18f, PointerH = 12f;
        public const int TitleSize = 22, NumberSize = 48, TimerSize = 46, HundSize = 24, NameSize = 22, LateSize = 28;
        public static readonly Color Gunmetal = Hex("1d2126"), GunmetalDeep = Hex("111316"), Bone = Hex("e8e0cc"), Stripe = Hex("3b4048");
        public static readonly Color Red = CrackdownStrip.Red;
        public static readonly Color NextBlock = new Color(Red.r * 0.75f, Red.g * 0.75f, Red.b * 0.75f, 1f), PrevText = new Color(0.62f, 0.64f, 0.68f, 1f);

        readonly RectTransform root, fillRt, reel, pointer;
        readonly Image plate, fill;
        readonly Text title, number, timer, hundredths, late, prevName, curName, nextName;
        int shownLevel = -1, lastTick = -1; long shownSecond = -1; float sub, shownShare = -1f; bool lateShown; object raidFor;

        public RectTransform Root => root;
        public bool Visible => root.gameObject.activeSelf;
        public int LevelShown => shownLevel;
        public string LabelShown => title.text + " " + number.text;
        public string NameUnderPointer => curName.text;
        public string NextName => nextName.text;
        public string TimerShown => timer.text + hundredths.text;
        public float FillShown => fillRt.anchorMax.x;
        public bool LateTagShown => late.gameObject.activeInHierarchy;
        public Text TitleText => title; public Text NumberText => number; public Text TimerText => timer; public Text HundredthsText => hundredths; public Text LateText => late;
        public Image Backing => plate;
        /// <summary>True while the plate wears the level 5+ State red (CrackdownStrip.HardPlate: every enemy lands tougher).</summary>
        public bool HardShown => plate.color == CrackdownStrip.HardPlate;
        public RectTransform Bar => (RectTransform)fillRt.parent;
        /// <summary>The name reel (prev, current, next slots); the juicer slides it. Its rest x is 0.</summary>
        public RectTransform Reel => reel;
        public RectTransform Pointer => pointer;

        AlertLevelPanel(RectTransform root, Image plate, RectTransform fillRt, Image fill, RectTransform reel, RectTransform pointer, Text title, Text number, Text timer, Text hund, Text late, Text prev, Text cur, Text next)
        {
            this.root = root; this.plate = plate; this.fillRt = fillRt; this.fill = fill; this.reel = reel; this.pointer = pointer;
            this.title = title; this.number = number; this.timer = timer; hundredths = hund; this.late = late; prevName = prev; curName = cur; nextName = next;
        }

        static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }

        static RectTransform TopLeft(RectTransform rt, float x, float y) { rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1); rt.anchoredPosition = new Vector2(x, y); return rt; }

        /// <summary>Builds the panel above the scrap count (scrapRoot: top-right anchored), its top CrackdownStrip.Head above the scrap's top.</summary>
        public static AlertLevelPanel Build(RectTransform scrapRoot, Font shout)
        {
            float w = CrackdownStrip.W, p = CrackdownStrip.Pad, inner = w - 2f * p;
            var bg = HlUi.Img(scrapRoot, "AlertLevel", null, CrackdownStrip.Plate, new Vector2(0, CrackdownStrip.Head), new Vector2(w, CrackdownStrip.PlateH), new Vector2(1, 1));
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
            // the name strip: a masked window, the reel of three slots, the pointer over its middle
            float namesY = barY - BarH - Gap;
            var win = HlUi.Img(rt, "Names", null, GunmetalDeep, new Vector2(p, namesY), new Vector2(inner, NamesH), new Vector2(0, 1));
            win.gameObject.AddComponent<RectMask2D>();
            var reel = HlUi.Node(win.rectTransform, "Reel");
            Text Slot(string name, float x, Color back, Color text)
            {
                var s = HlUi.Img(reel, name, null, back, new Vector2(x, 0f), new Vector2(SlotW - 4f, NamesH), new Vector2(0.5f, 0.5f));
                var t = T(s.rectTransform, "", NameSize, text, new Vector2(SlotW - 12f, NamesH), TextAnchor.MiddleCenter, 1f);
                t.horizontalOverflow = HorizontalWrapMode.Wrap; t.resizeTextForBestFit = true; t.resizeTextMinSize = 16; t.resizeTextMaxSize = NameSize;
                return t;
            }
            var prev = Slot("Prev", -SlotW, GunmetalDeep, PrevText);
            var cur = Slot("Current", 0f, Gunmetal, Color.white);
            var next = Slot("Next", SlotW, NextBlock, Bone);
            var ptr = HlUi.Img(rt, "Pointer", HlUi.Down, Color.white, new Vector2(p + inner * 0.5f - PointerW * 0.5f, namesY + PointerH * 0.5f), new Vector2(PointerW, PointerH), new Vector2(0, 1));
            rt.gameObject.SetActive(false);
            return new AlertLevelPanel(rt, bg, fr, f, reel, ptr.rectTransform, title, number, timer, hund, late, prev, cur, next);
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
            if (root.gameObject.activeSelf != on) root.gameObject.SetActive(on);
            if (!on) return;
            if (!ReferenceEquals(r, raidFor)) { raidFor = r; shownLevel = -1; shownSecond = -1; shownShare = -1f; lastTick = -1; lateShown = !CrackdownStrip.LateShown(r); }
            int level = LevelOf(r);
            if (level != shownLevel)
            {
                shownLevel = level;
                number.text = level.ToString();
                title.color = TitleColour(level);   // level 5+: Bone on the dark-red plate (State red there was under 4.5:1)
                prevName.text = level > 0 ? AlertWords.LevelName(level - 1) : "";
                prevName.transform.parent.gameObject.SetActive(level > 0);
                curName.text = AlertWords.LevelName(level);
                nextName.text = AlertWords.LevelName(level + 1);
            }
            bool lateNow = CrackdownStrip.LateShown(r);
            if (lateNow != lateShown) { lateShown = lateNow; late.gameObject.SetActive(lateNow); }
            // the timer: the sim's mission clock, plus the time since its last tick (at most one tick) so the hundredths run smooth
            if (r.Tick != lastTick) { lastTick = r.Tick; sub = 0f; } else sub = Mathf.Min(sub + Mathf.Max(0f, dt), FixedClock.Dt);
            float t = r.Clock + sub;
            long sec = AlertWords.Hundredths(t) / 100;
            if (sec != shownSecond) { shownSecond = sec; timer.text = AlertWords.Timer(t); }
            string hh = AlertWords.TimerHundredths(t);
            if (!ReferenceEquals(hundredths.text, hh)) hundredths.text = hh;
            float share = Mathf.Clamp01(r.CrackdownTierShare);
            if (share != shownShare) { shownShare = share; fillRt.anchorMax = new Vector2(share, 1f); }
            var pc = CrackdownStrip.Hard(level) ? CrackdownStrip.HardPlate : CrackdownStrip.Plate;
            if (plate.color != pc) plate.color = pc;
        }
    }
}
