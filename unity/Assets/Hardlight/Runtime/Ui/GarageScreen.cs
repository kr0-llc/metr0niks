using System;
using System.Collections.Generic;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using PInk = Hardlight.InkKit.Ink;
using Metr0niks.Core;

namespace Hardlight.Runtime.Ui
{
    /// The garage's backdrop (UI S4, open question 6): the live 3D bay seen from the front (the default: the picked part shows on the mech,
    /// kr0 2026-11-07), or the canon painted plate for kr0 to compare (the picks do not show on it).
    public enum GarageBackdrop { Live, Plate }

    // The garage after kr0's 11-16 canon (ASSET-056 garage-shelf-v1, garage-powers-v1; UI S4). The bay fills the screen, seen from the front
    // like the title's diorama. Top row: the scrap chip, two crew tabs (PARTS · SPOOKY J, POWERS · DZ33; the open one
    // pink, PARTS by default) and SAVE CODE; the BACK key cap top right (Esc does the same, after it takes an open tab back to PARTS).
    // PARTS is the bottom shelf: the six slot tabs, part cards (card art, or a hatched card), a detail column (one line, ARMOUR, SPEED and
    // HEAT bars with the change chip, the Power/Weight chips of GDD-D87) and one action button (FIT, FITTED, or BUY · n that buys and fits in
    // one press, GDD-D222 (4)) with UPGRADE and REPAIR under it. Spooky J's PARTS: the mech's slots on the left (each with its fitted part, Mk
    // and wear), the stats and the parts that fit the picked slot on the right: the owned ones and every one for sale, unowned with its price
    // (GDD-D222 (4); no sell). TO METR0NIKS (the city map) under the column. POWERS is a cyan holo over the bay: Blackout, Decoy, Supply and
    // Trace with their slot keys and costs. Dao no longer trades in the garage (GDD-D222 (2)): his tab, his shop and the counter are gone; his
    // feed is on the city map (DaoFeed).
    // Garage finish (BOARD.md "Garage finish: plan" (a) and (c), kr0 2026-11-20): the FRAME strip on PARTS (GarageFrames: the Breaker, the
    // Longshot COMING SOON); crew portraits on the tabs; COLLECTION top right; Q and E (or 1 to 3) cycle the tabs; slot icons and a
    // NEW chip on the slot tabs; cards with a 150 px art box, a rarity mark, Mk on owned weapons and WORN n%, updated in place (focus kept);
    // scroll arrows when a slot's cards overflow; BOUGHT, FITTED, UPGRADED and REPAIRED say what happened.
    public sealed class GarageScreen : MonoBehaviour
    {
        // The stat bars, in order (GDD-D87, kr0 2026-11-08: three, not five). Power and Weight stay rules; to show them, add them here.
        public enum StatBar { Power, Armour, Speed, Weight, Heat }
        public static readonly StatBar[] Bars = { StatBar.Armour, StatBar.Speed, StatBar.Heat };
        public enum Tab { Parts, Powers }   // GDD-D222: Dao's tab (NextRaid) is gone
        public const int TabCount = 2;

        HlGame game;
        Slot slot = Slot.ArmR; string selected;
        readonly List<Button> tabs = new List<Button>(); readonly List<Button> rows = new List<Button>();
        HlUi.Bar[] bars; Text[] signs; Text bank, hint, dropNote, msg, line, codeText, handHint, costLine;
        Button action, upgrade, repair, drop, back, saveCode; Text netMsg, opStatus; Image opStatusBack;
        readonly Button[] crewTabs = new Button[TabCount];
        static readonly int[] NetCards = { NetsightRules.Blackout, NetsightRules.Decoy, NetsightRules.Supply };   // Trace is every pilot's default, not a choice: it lives on the left R tile
        readonly Button[] powerCards = new Button[NetCards.Length]; int handSlot, netSel = NetsightRules.Blackout; Button netUpgrade;
        readonly Text[] cardKey = new Text[NetCards.Length], cardName = new Text[NetCards.Length], cardSub = new Text[NetCards.Length], cardDesc = new Text[NetCards.Length];
        readonly Image[] cardRim = new Image[NetCards.Length], cardCap = new Image[NetCards.Length], cardEq = new Image[NetCards.Length];   // cardEq: the EQUIPPED pill
        Image hintBack; RectTransform handPanel, listContent; ScrollRect list; RawImage plate;
        public RectTransform Panel { get; private set; }            // the PARTS shelf (the juicer slides it up on a tab change)
        public RectTransform PowersHolo => handPanel;              // the POWERS holo (the juicer flickers it in)
        public GameObject Default => drop.gameObject;
        public Button DropButton => drop;
        public Button BackButton => back;                          // top right, the same as Esc
        public Button SaveCodeButton => saveCode;                  // copies HlGame.ResumeCode() in one click
        public Button PowersLink => crewTabs[(int)Tab.Powers];     // POWERS · DZ33
        public Button TabButton(Tab t) => crewTabs[(int)t];
        public Tab Current { get; private set; } = Tab.Parts;
        public event Action<Tab> OnTab;                            // the juicer's hook: a crew tab opened
        public Text Scrap => bank;
        public Text PowersHint => handHint;
        public bool PowersOpen => Current == Tab.Powers;
        public Text Message => msg;                                // the error line in the detail column
        public Text PowersMessage => netMsg;                       // the holo's error line (review S1)
        public Button NetUpgradeButton => netUpgrade;
        public Button ActionButton => action;
        public Button UpgradeButton => upgrade;
        public Button RepairButton => repair;
        public Button PowerCard(int power) { int i = Array.IndexOf(NetCards, power); return i < 0 ? null : powerCards[i]; }   // null for Trace: it is not in the list
        public string PowerKey(int power) => power == NetsightRules.Ping ? "R" : cardKey[Array.IndexOf(NetCards, power)].text;
        public string PowerSub(int power) => power == NetsightRules.Ping ? slotSub[PowerSlotCount - 1].text : cardSub[Array.IndexOf(NetCards, power)].text;
        /// Whether the power's card carries the EQUIPPED pill (Trace is always on R and has no card).
        public bool PowerEquippedShown(int power) { int i = Array.IndexOf(NetCards, power); return i >= 0 && cardEq[i].gameObject.activeSelf; }
        public RawImage PlateImage => plate;
        bool copied;                                               // SAVE CODE says COPIED until the code changes (S3 review S2)
        Text devChip;
        GarageFrames frames; Button collection; Scrollbar scrollSlider;
        readonly RawImage[] tabFaces = new RawImage[TabCount];
        readonly Image[] slotNew = new Image[6];
        readonly List<CardView> views = new List<CardView>();
        int rowsSlot = -1; string rowsKey; GameObject lastFocus; bool keepSaid;
        /// The FRAME strip (the Breaker, the Longshot teased).
        public GarageFrames Frames => frames;
        /// COLLECTION, top right (GDD-D140: a button on the garage).
        public Button CollectionButton => collection;
        /// The thin scroll slider on the part list's right edge (no buttons); shown only when the tiles overflow.
        public Scrollbar ScrollSlider => scrollSlider;
        /// The crew portrait on a tab (null when the portrait file is missing).
        public RawImage TabFace(Tab t) => tabFaces[(int)t];
        /// The first-visit tip and the status strip (the overlap tests read them).
        public RectTransform HintPanel => hintBack.rectTransform;
        public RectTransform StatusPanel => opStatusBack.rectTransform;
        /// True when the slot's tab shows the NEW chip.
        public bool SlotNewShown(Slot s) => slotNew[(int)s].gameObject.activeSelf;
        /// How many times the cards were built (a click on a card updates them in place; a new slot rebuilds them).
        public int CardBuilds { get; private set; }
        public Slot CurrentSlot => slot;
        public string Selected => selected;
        /// The crew member behind each tab: Spooky J fits and sells parts (GDD-D222 (4)), Dz33 installs powers.
        public static readonly KrewSpeaker[] TabCrew = { KrewSpeaker.SpookyJ, KrewSpeaker.Dz33 };
        /// TDD-D50: the small DEV tag beside SAVE CODE, shown while the campaign carries the dev mark (HlGame.IsDevCampaign).
        public Text DevChip => devChip;
        /// The smallest font size the garage uses (1080p reference): every Text is at least this.
        public const int MinText = 22, DoneText = 26;
        public IReadOnlyList<Button> Rows => rows;
        // the juicer's read-only handles on the part tiles and the stat bars (GarageFx tile feel, r7); nothing here changes a rule
        public int CardCount => views.Count;
        public string CardId(int i) => views[i].Id;
        public RectTransform CardFace(int i) => views[i].Face.rectTransform;
        public Image CardRim(int i) => views[i].Back;
        public Image CardPill(int i) => views[i].StatePill;
        public Text CardStateText(int i) => views[i].State;
        public HlUi.Bar StatBarView(int i) => bars[i];
        public Text StatSign(int i) => signs[i];
        public Text Chips { get; private set; }                    // Power and Weight: the real values with the selected part fitted, and the change (GDD-D87, D184 (5))

        // the juicer's hooks (GarageFx): a part was picked (the mech previews it), a part was fitted or bought onto the mech
        public event Action<Slot, string> OnSelect, OnFit;

        public static readonly string[] SlotNames = { "CORE", "ARM R", "ARM L", "SHOULDER", "LEGS", "REACTOR" };
        static readonly string[] SlotWords = { "core", "light arm", "heavy arm", "shoulder", "legs", "reactor" };

        /// The backdrop, kept in hl.garageBackdrop (kr0 compares the two; the default is the live bay).
        public const string BackdropKey = "hl.garageBackdrop", PlatePath = "Ui/Garage/plate";
        public static GarageBackdrop Backdrop
        {
            get => PlayerPrefs.GetInt(BackdropKey, 0) == 1 ? GarageBackdrop.Plate : GarageBackdrop.Live;
            set { PlayerPrefs.SetInt(BackdropKey, value == GarageBackdrop.Plate ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static GarageScreen Create(HlGame g)
        {
            var c = HlUi.Canvas("HlGarage", 30); if (g != null) c.transform.SetParent(g.transform, false);
            var s = c.gameObject.AddComponent<GarageScreen>(); s.game = g; s.Build(); return s;
        }

        static readonly Color ShelfBack = PInk.Hex("f4ecdc"), NoteBack = PInk.Hex("e9f6f7"), TabDark = PInk.Hex("24223a");
        // ---- the layout (garage rework, kr0 2026-11-20: "C with elements of A. Slot tiles with leader lines of A. For sure the webcam feeds")
        // C, the Krew's hacked State terminal: a gunmetal bezel round the screen, scanlines, the crew tabs as three webcam feeds top right,
        // a data column on the right (the part cards, the bars and the action; POWERS and NEXT RAID open in the same column), DROP IN
        // under it. A: six slot tiles down the left with leader lines to their spot on the frame, the FRAME portraits above them. The frame
        // stands centre-stage in the gap and is never covered; drag the bay to turn it.
        public const float HoloH = 712f, HoloX = ColX;
        /// The key line's centre above the screen's foot (canvas px): 40 is y -500 at 16:9; at 16:10 the canvas is 1200 tall and the line drops with the foot.
        public const float KeyLineFoot = 40f;
        /// The key line's centre x on a canvas `w` wide: -290 at 16:9 and 16:10; on a wider screen it moves left by the extra half width,
        /// under the slot tiles, so at 21:9 it clears the kr0 tag on the pad's lip (the plate grows to the width and the lip drops).
        public static float KeyLineX(float w) => -290f - Mathf.Max(0f, (w - 1920f) / 2f);
        /// The data column: centre x, width, centre y and height (PARTS shelf, POWERS holo and NEXT RAID card all live in it).
        public const float ColX = 660f, ColW = 540f, ColY = -24f, ColH = 712f;   // r4 (kr0: "the right panel should be a bit bigger, the netsight powers look squished"): 540 wide, right edge kept at 930
        /// The feeds row (top right) and DROP IN (bottom right) frame the column.
        public const float FeedY = 415f, FeedW = 220f, FeedH = 150f, FeedVideoH = 118f, FeedGap = 10f, DropY = -428f, DropH = 84f;   // P2: C1-style feeds, 220 wide with REC
        /// The slot rail: x centre, width, the first tile's y, the step, the tile height.
        public const float RailX = -760f, RailW = 300f, RailTop = 107f, RailStep = 182f, TileH = 172f, TileW = 156f, TileGap = 10f;   // kr0 2026-11-21: slots slightly bigger, the item art whole   // kr0 2026-11-20: match ASSET-082 r2 P2 (a 3 x 2 grid of dark tiles)
        public const float TopY = 476f;
        /// The announcement line's centre and width (feedback U1, 2026-11-22): top centre, clear of the scrap chip and the crew feeds.
        public const float HintX = -30f, HintY = TopY, HintW = 520f;
        static readonly Vector2 Mid = new Vector2(0.5f, 0.5f);
        public static readonly Color HoloFill = new Color(0.03f, 0.16f, 0.2f, 0.55f), HoloRim = PInk.Hex("44e0ff");
        public const float CardPad = 12f; public const int CardName = 24, CardStateSize = 26;   // the card's inner margin and its two text sizes (verifier F2)
        /// A part card in the column: a wide data card, art left, words right; three show, the rest scroll.
        // r3 (kr0 2026-11-21: "the right hand menu cards don't match ... we want to see the item art well"): taller cards, the item's art
        // big across each one; two show whole and the third peeks under them like P2's, the rest scroll
        const float SW = ColW, SH = ColH, ListTop = 154f, DX = 0f;   // kr0 2026-11-21 picked layout A (tile grid): the grid starts under the stats
        /// Layout A: the slot's parts as picture tiles, two across; two rows show, the rest scroll.
        public const int GridCols = 2; public const float GridGap = 10f, CardW = (ColW - 32f - GridGap) / 2f, CardH = 148f, CardStep = CardH + GridGap, ListH = 2 * CardStep + 4f, CardArtW = 400f, DetailArtW = 250f, DetailArtH = 100f;
        /// The dark fade under a card's words (top and foot), so cream words read on the art.
        public const float CardShade = 66f;
        /// How far the item art overfills a card's height (its own cream margin is cut; the item itself stays big, like P2's).
        public const float CardArtZoom = 1.12f;
        /// The dark name strip at a tile's foot.
        public const float TileStrip = 44f;
        /// The stat rows at the top of the detail block (kr0: mostly the major stats): the first row's y, the step, the bar's x and width.
        public const float StatTop = 262f, StatStep = 30f, StatBarX = 40f, StatBarW = 240f;
        /// The item's window on the right of a part card (the words take the left).
        public const float CardArtWin = 230f;
        /// Room kept clear right of the item art for the state and rarity pills.
        public const float CardArtRight = 96f;
        public static Vector2 ColumnSize => new Vector2(ColW, ColH);
        /// The part's one line (N8, U2): under the tile grid, three lines tall, the column's width.
        /// The DAO SELLS MORE key's centre y on the PARTS panel: under the part's line, over the action button (review M1: the tiles are
        /// 20 px shorter and the line 40 px higher to make the room).
        /// The action button and the UPGRADE / REPAIR row under it (GDD-D184 (5)); DAO SELLS MORE lives in the list's free cell.
        public const float ActionY = -281f, ActionH = 44f, SubY = -332f, SubH = 38f;
        public const float LineTop = -174f, LineH = 74f, LineW = ColW - 30f, LineX = 0f;   // U2 (web triage 2026-11-22): the part's one plain line sits under the tile grid, three lines at most; the tiles are 28 px shorter to make room
        public Text Line => line;
        /// The selected part's one plain line: its verb, or its description when it has no verb (the name is already the panel's heading); the empty slot says so.
        public static string PartLine(PartDef sel, Slot slot) => sel == null ? $"Nothing on the {SlotWords[(int)slot]} yet." : string.IsNullOrEmpty(sel.Verb) ? sel.Desc : sel.Verb;

        void Build()
        {
            var root = HlUi.Node(transform, "Garage");
            // the canon plate (behind everything, off unless picked)
            plate = new GameObject("Plate", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            plate.transform.SetParent(root, false); var pr = plate.rectTransform; pr.anchorMin = Vector2.zero; pr.anchorMax = Vector2.one; pr.offsetMin = pr.offsetMax = Vector2.zero;
            plate.raycastTarget = false; plate.gameObject.SetActive(false);
            plate.gameObject.AddComponent<AspectRatioFitter>().aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;   // fills 16:10 and 21:9 without stretching

            // the bay behind the UI takes a drag: it turns the frame on its turntable (kr0: "turnstile hero by dragging")
            var catcher = HlUi.Img(root, "TurnDrag", null, new Color(0, 0, 0, 0), Vector2.zero, Vector2.zero, Mid);
            var crt = catcher.rectTransform; crt.anchorMin = Vector2.zero; crt.anchorMax = Vector2.one; crt.offsetMin = crt.offsetMax = Vector2.zero;
            catcher.raycastTarget = true; catcher.gameObject.AddComponent<GarageTurnDrag>().Init(this);
            TurnCatcher = crt;

            BuildTerminal(root);   // C: the stolen State terminal's bezel, scanlines and the taped-over State mark

            // top left: the scrap ledger
            var chip = HlUi.Img(root, "Bank", HlUi.Panel, TermPanel, new Vector2(-770, 470), new Vector2(300, 70), Mid);
            HlUi.Img(chip.rectTransform, "Rim", HlUi.Border, TermCyan, Vector2.zero, new Vector2(300, 70), Mid);
            HlUi.Img(chip.rectTransform, "Gear", HlUi.Gear, TermCyan, new Vector2(-112, 0), new Vector2(40, 40), Mid);
            bank = HlUi.Label(chip.rectTransform, "", 42, HlUi.Paper, new Vector2(24, 0), new Vector2(230, 64), TextAnchor.MiddleCenter, true);
            bank.horizontalOverflow = HorizontalWrapMode.Wrap; bank.resizeTextForBestFit = true; bank.resizeTextMinSize = 26; bank.resizeTextMaxSize = 42;   // r4: a six-digit bank shrinks to fit, never spills
            devChip = HlUi.Label(root, "DEV", 34, PInk.Pink, new Vector2(-560, 470), new Vector2(100, 60), TextAnchor.MiddleCenter, true, 2f);   // TDD-D50: a dev campaign
            devChip.name = "DevChip"; devChip.gameObject.SetActive(false);

            // bottom left: the campaign's one line (hidden), then SAVE CODE and COLLECTION; Dao's counter went with GDD-D222 (TO METR0NIKS is the way out)
            opStatusBack = HlUi.Img(root, "StatusBack", HlUi.Panel, TermPanel, new Vector2(RailX, -432), new Vector2(RailW + 30, 40), Mid);   // r4: clear of the bezel
            opStatus = HlUi.Label(root, "", MinText, TermCyanSoft, new Vector2(RailX, -432), new Vector2(RailW + 20, 36), TextAnchor.MiddleCenter, false, 1.5f);
            saveCode = HlUi.Button(root, PlayerWords.SaveCodeCaps, new Vector2(495, -500), new Vector2(190, 44), TermMetal, CopyCode, 24);   // r4: 44 px keys   // P2: the small keys under DROP IN
            saveCode.name = "SaveCode";
            codeText = HlUi.Label(root, "", MinText, HlUi.Paper, new Vector2(230, -500), new Vector2(300, 26), TextAnchor.MiddleRight, false, 1.5f);
            collection = HlUi.Button(root, PlayerWords.CollectionCaps, new Vector2(700, -500), new Vector2(200, 44), TermMetal, () => CollectionScreen.Open(game), 24);
            collection.name = "Collection";
            // top right: BACK, a key cap
            back = HlUi.Button(root, "BACK", new Vector2(866, -500), new Vector2(120, 44), TermMetal, () => game.GarageBack(), 24);
            back.name = "Back";

            BuildFeeds(root);      // the crew tabs: three webcam feeds over the column
            BuildRail(root);       // A: the slot tiles and their leader lines
            BuildShelf(root);      // the data column on PARTS
            // TO METR0NIKS (GDD-D222 (1)), big and pink, under the column
            drop = HlUi.Button(root, "DROP IN", new Vector2(ColX, DropY), new Vector2(ColW - 20f, DropH), PInk.Pink, DropPressed, 64);
            drop.name = CtaName;   // tests find it by name: its label changes (TO METR0NIKS, BACK TO LOBBY, UNKNOWN STOP)
            Brand.Style(drop.GetComponentInChildren<Text>());   // the slash on TO METR0NIKS's pink 0 (it draws nothing on a label without one)
            { dropVeil = HlUi.Img(drop.GetComponent<RectTransform>(), "HeldVeil", null, new Color(0.04f, 0.05f, 0.09f, 0.5f), Vector2.zero, new Vector2(ColW - 20f, DropH), Mid); dropVeil.raycastTarget = false; dropVeil.enabled = false; }   // 4b79be81
            drop.gameObject.AddComponent<CtaHover>();   // game-feel GF-5: a bright pink shows no tint change, so hover scales and rims it
            dropNote = HlUi.Label(root, "", MinText, PInk.Pink, new Vector2(ColX, DropY + DropH / 2 + 18f), new Vector2(ColW - 20f, 30), TextAnchor.MiddleCenter, false, 0f);   // cfc7b895: why DROP IN did not go
            dropNote.name = "DropNote"; dropNote.horizontalOverflow = HorizontalWrapMode.Overflow;   // co-op: back to the lobby, where Ready sends the loadout
            BuildHolo(root);
            frames = GarageFrames.Build(root);   // the FRAME tile above the slot rail and its list in the column (3979c72b)
            frames.OnPick += PickFrame;
            frames.OnShowFrame += id => { if (game != null && game.GarageMech != null) game.GarageMech.ShowFrame(id == GarageFrames.Breaker ? null : id); };   // kr0 2026-12-07: Bell-E's model in the bay

            // r4: the loadout keys, under the rail on PARTS
            keyLine = HlUi.Label(root, PlayerWords.GarageKeys, MinText, TermCyanSoft, new Vector2(-290, -500), new Vector2(700, 30), TextAnchor.MiddleCenter, false, 1.5f);   // r4 pass 2: on every tab, under the bay
            keyLine.name = "KeyLine"; keyLine.horizontalOverflow = HorizontalWrapMode.Overflow;
            { var kr = keyLine.rectTransform; kr.anchorMin = kr.anchorMax = new Vector2(0.5f, 0f); kr.anchoredPosition = new Vector2(KeyLineX(1920f), KeyLineFoot); }   // sign-off pass: on the screen's foot, so at 16:10 it clears the kr0 tag on the pad (same place at 16:9)
            // the announcement line, top centre where the State mark was (U1): the first-visit tip today, other notices later
            hintBack = HlUi.Img(root, "HintBack", HlUi.Panel, HlUi.Paper, new Vector2(HintX, HintY), new Vector2(HintW, 48), Mid);
            hint = HlUi.Label(hintBack.rectTransform, "", MinText, HlUi.Ink0, Vector2.zero, new Vector2(HintW - 16f, 44), TextAnchor.MiddleCenter, false, 0f);
            // kr0 2026-12-01 (4696b607): why TO METR0NIKS is held was drawn under the column and the POWERS holo (both built after it), so at some
            // aspect ratios it never showed. The line gets its own dark plate over the button's top edge, drawn last, and shows while the drop is held.
            dropNoteBack = HlUi.Img(root, "DropNoteBack", HlUi.Panel, TermPanel, new Vector2(ColX, DropY + DropH / 2 + 22f), new Vector2(ColW - 20f, 38), Mid);
            dropNoteBack.raycastTarget = false; dropNoteBack.enabled = false;
            dropNote.rectTransform.anchoredPosition = new Vector2(ColX, DropY + DropH / 2 + 22f); dropNote.raycastTarget = false;
            dropNoteBack.transform.SetAsLastSibling(); dropNote.transform.SetAsLastSibling();
            ApplyTab();
        }

        // ---- C: the terminal

        public static readonly Color TermMetal = PInk.Hex("3b4048"), TermPanel = new Color(0.05f, 0.07f, 0.11f, 0.94f), TermCyan = PInk.Hex("38e1ff"), TermCyanSoft = PInk.Hex("9fefff"), StateRed = PInk.Hex("e0283c");
        public const float Bezel = 16f;
        public RectTransform Terminal { get; private set; }

        void BuildTerminal(RectTransform root)
        {
            Terminal = HlUi.Node(root, "Terminal");
            Terminal.anchorMin = Vector2.zero; Terminal.anchorMax = Vector2.one; Terminal.offsetMin = Terminal.offsetMax = Vector2.zero;
            // a dark wash at both edges, so the UI sits on calm ground and the frame in the middle stays the brightest thing (ASSET-082 "Calm behind the UI")
            foreach (int side in new[] { -1, 1 })
            {
                var v = new GameObject(side < 0 ? "WashLeft" : "WashRight", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
                v.transform.SetParent(Terminal, false); var vr = v.rectTransform;
                vr.anchorMin = new Vector2(side < 0 ? 0f : 1f, 0f); vr.anchorMax = new Vector2(side < 0 ? 0f : 1f, 1f); vr.pivot = new Vector2(side < 0 ? 0f : 1f, 0.5f);
                vr.anchoredPosition = Vector2.zero; vr.sizeDelta = new Vector2(WashW, 0f);
                v.texture = Wash(); v.uvRect = side < 0 ? new Rect(0, 0, 1, 1) : new Rect(1, 0, -1, 1); v.raycastTarget = false;
            }
            // scanlines over the whole screen (an ink-dark line every 4 px, faint), never catching a click
            var scan = new GameObject("Scanlines", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            scan.transform.SetParent(Terminal, false); var sr = scan.rectTransform; sr.anchorMin = Vector2.zero; sr.anchorMax = Vector2.one; sr.offsetMin = sr.offsetMax = Vector2.zero;
            scan.texture = Scanlines(); scan.uvRect = new Rect(0, 0, 1, 1080f / 4f); scan.raycastTarget = false; scan.color = new Color(1, 1, 1, 0.5f);
            // the bezel: four gunmetal bars on the screen's edges and a cyan inner line
            void Bar(string n, Vector2 aMin, Vector2 aMax, Vector2 size, Color c)
            {
                var im = HlUi.Img(Terminal, n, null, c, Vector2.zero, size, Mid); var r = im.rectTransform;
                r.anchorMin = aMin; r.anchorMax = aMax; r.pivot = new Vector2((aMin.x + aMax.x) / 2f, (aMin.y + aMax.y) / 2f); r.anchoredPosition = Vector2.zero; r.sizeDelta = size; im.raycastTarget = false;
            }
            Bar("BezelTop", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, Bezel), TermMetal);
            Bar("BezelBottom", new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, Bezel), TermMetal);
            Bar("BezelLeft", new Vector2(0, 0), new Vector2(0, 1), new Vector2(Bezel, 0), TermMetal);
            Bar("BezelRight", new Vector2(1, 0), new Vector2(1, 1), new Vector2(Bezel, 0), TermMetal);
            var glowCol = new Color(TermCyan.r, TermCyan.g, TermCyan.b, 0.35f);
            Bar("LineTop", new Vector2(0, 1), new Vector2(1, 1), new Vector2(-2 * Bezel, 2), glowCol); ((RectTransform)Terminal.Find("LineTop")).anchoredPosition = new Vector2(0, -Bezel);
            Bar("LineBottom", new Vector2(0, 0), new Vector2(1, 0), new Vector2(-2 * Bezel, 2), glowCol); ((RectTransform)Terminal.Find("LineBottom")).anchoredPosition = new Vector2(0, Bezel);
            // feedback U1 (kr0 2026-11-22, "this looks bad. just remove it. preserve that top space for announcements or hints"): the
            // taped-over State mark that sat on the top edge is gone; the top centre is the garage's announcement line (HintPanel)
        }

        static readonly int CelGlobalId = Shader.PropertyToID("_HlCel");
        public const float WashW = 820f;
        static Texture2D washTex;
        static Texture2D Wash()
        {
            if (washTex != null) return washTex;
            const int n = 64; washTex = new Texture2D(n, 1, TextureFormat.RGBA32, false) { name = "garage wash", wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n];
            for (int i = 0; i < n; i++) { float u = i / (n - 1f); px[i] = new Color32(10, 10, 22, (byte)(225 * (1f - Mathf.SmoothStep(0.3f, 1f, u)))); }
            washTex.SetPixels32(px); washTex.Apply(false, false);
            return washTex;
        }

        static Texture2D scanTex;
        static Texture2D Scanlines()
        {
            if (scanTex != null) return scanTex;
            scanTex = new Texture2D(1, 4, TextureFormat.RGBA32, false) { name = "garage scanlines", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Point };
            scanTex.SetPixels32(new[] { new Color32(10, 12, 24, 40), new Color32(0, 0, 0, 0), new Color32(0, 0, 0, 0), new Color32(0, 0, 0, 0) });
            scanTex.Apply(false, false);
            return scanTex;
        }

        // ---- C: the crew tabs are two webcam feeds (Spooky J, Dz33; Dao's moved to the city map, GDD-D222); the open one has a pink frame

        readonly RawImage[] feedPics = new RawImage[TabCount];
        void BuildFeeds(RectTransform root)
        {
            // C1 / P2: the webcam feeds over the column, right-aligned, each with a REC mark; the caption under it names the tab and the crew member
            string[] tabWords = { PlayerWords.TabParts, PlayerWords.TabPowers };
            float x0 = ColX + ColW / 2 - FeedW / 2 - (TabCount - 1) * (FeedW + FeedGap);
            for (int i = 0; i < TabCount; i++)
            {
                int ti = i; int dot = tabWords[i].IndexOf(" · ", StringComparison.Ordinal);
                string head = dot > 0 ? tabWords[i].Substring(0, dot) : tabWords[i], crew = dot > 0 ? tabWords[i].Substring(dot + 3) : "";
                var b = HlUi.Button(root, "", new Vector2(x0 + i * (FeedW + FeedGap), FeedY), new Vector2(FeedW, FeedH), new Color(0, 0, 0, 0.001f), () => OpenTab((Tab)ti), MinText, false);
                b.name = "Tab " + tabWords[i];
                var tw = b.GetComponentInChildren<Text>(); tw.supportRichText = true; tw.fontSize = 22; tw.alignment = TextAnchor.MiddleCenter; tw.horizontalOverflow = HorizontalWrapMode.Overflow;
                tw.text = feedCaps[i] = head + " · <color=#38e1ff>" + crew + "</color>"; tw.color = HlUi.Paper;
                tw.verticalOverflow = VerticalWrapMode.Overflow;   // r3: the PARTS caption was clipped at its foot
                tw.rectTransform.anchoredPosition = new Vector2(0, -FeedH / 2 + 17); tw.rectTransform.sizeDelta = new Vector2(FeedW, 30);
                var frame = HlUi.Img(b.transform, "Frame", HlUi.Panel, TermPanel, new Vector2(0, FeedH / 2 - FeedVideoH / 2), new Vector2(FeedW, FeedVideoH), Mid);
                var pic = new GameObject("Feed", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
                pic.transform.SetParent(frame.rectTransform, false);
                var fr = pic.rectTransform; fr.anchorMin = fr.anchorMax = fr.pivot = Mid; fr.anchoredPosition = Vector2.zero; fr.sizeDelta = new Vector2(FeedW - 10, FeedVideoH - 10);
                pic.raycastTarget = false; feedPics[i] = pic;
                // r3 (kr0 2026-11-21: "the webcam portraits aren't matching the concept art"): the painted 4:3 portraits, cropped to the
                // feed's box (never stretched), with a slow breathe and pan, a rolling scanline and a faint flicker (LateUpdateFeeds)
                var tex = Resources.Load<Texture2D>(FeedPath + FeedFiles[i]); if (tex == null) tex = Krew.Portrait(TabCrew[i]);
                if (tex != null) { pic.texture = tex; tabFaces[i] = pic; pic.uvRect = FeedUv(tex.width / (float)tex.height, (FeedW - 10) / (FeedVideoH - 10), 0f, i); }
                feedRoll[i] = HlUi.Img(fr, "Scanline", null, new Color(1f, 1f, 1f, 0.07f), Vector2.zero, new Vector2(FeedW - 10, 9), Mid); feedRoll[i].raycastTarget = false;
                var fRect = feedRoll[i].rectTransform; fRect.anchorMin = new Vector2(0f, 0f); fRect.anchorMax = new Vector2(1f, 0f); fRect.sizeDelta = new Vector2(0f, 9f);
                feedRims[i] = HlUi.Img(frame.rectTransform, "Rim", HlUi.Border, TermCyan, Vector2.zero, new Vector2(FeedW, FeedVideoH), Mid); feedRims[i].raycastTarget = false;
                var rec = HlUi.Img(frame.rectTransform, "RecDot", HlUi.Ring, StateRed, new Vector2(-FeedW / 2 + 18, FeedVideoH / 2 - 16), new Vector2(12, 12), Mid); rec.raycastTarget = false; recDots[i] = rec;
                var rl = HlUi.Label(frame.rectTransform, "REC", MinText, Color.white, new Vector2(-FeedW / 2 + 52, FeedVideoH / 2 - 16), new Vector2(56, 26), TextAnchor.MiddleLeft, true, 1.5f);
                rl.name = "Rec";
                feedLines[i] = HlUi.Img(b.transform, "Underline", null, PInk.Pink, new Vector2(0, -FeedH / 2 + 1), new Vector2(FeedW - 20, 3), Mid); feedLines[i].raycastTarget = false;
                crewTabs[i] = b;
            }
        }

        readonly Image[] feedRims = new Image[TabCount], feedLines = new Image[TabCount], recDots = new Image[TabCount], feedRoll = new Image[TabCount];
        readonly string[] feedCaps = new string[TabCount];
        public const string FeedPath = "Ui/Garage/Feeds/";
        public static readonly string[] FeedFiles = { "spooky-j", "dz33" };
        /// Dao's painted feed (ASSET-082 canon garage-feed-dao-v1): the city map's DaoFeed shows it now.
        public const string DaoFeedFile = "dao-mandela";
        /// The feed's idle life: how much the portrait breathes (scale), how far it pans, and the face's height on the portrait (from its foot).
        public const float FeedBreathe = 0.02f, FeedPan = 0.008f, FeedFaceV = 0.6f, FeedRollTime = 4.5f;

        /// The part of a portrait (width over height `texAspect`) a feed box (`boxAspect`) shows at time t: the whole width or height that
        /// fits, never stretched, centred on the face, zoomed in by up to FeedBreathe and panned a little (each feed on its own phase).
        public static Rect FeedUv(float texAspect, float boxAspect, float t, int phase)
        {
            float zoom = 1f + FeedBreathe * (0.5f + 0.5f * Mathf.Sin(t * 0.45f + phase * 2.1f));
            float w = 1f, h = texAspect / boxAspect;
            if (h > 1f) { w = 1f / h; h = 1f; }
            w /= zoom; h /= zoom;
            float cx = 0.5f + FeedPan * Mathf.Sin(t * 0.21f + phase * 1.3f), cy = FeedFaceV + FeedPan * Mathf.Cos(t * 0.17f + phase);
            cx = Mathf.Clamp(cx, w / 2f, 1f - w / 2f); cy = Mathf.Clamp(cy, h / 2f, 1f - h / 2f);
            return new Rect(cx - w / 2f, cy - h / 2f, w, h);
        }

        void LateUpdateFeeds()
        {
            float t = Time.unscaledTime;
            bool blink = Mathf.Repeat(t, 1.2f) < 0.8f;
            foreach (var d in recDots) if (d != null && d.enabled != blink) d.enabled = blink;
            for (int i = 0; i < TabCount; i++)
            {
                var pic = feedPics[i]; if (pic == null || pic.texture == null) continue;
                pic.uvRect = FeedUv(pic.texture.width / (float)pic.texture.height, (FeedW - 10) / (FeedVideoH - 10), t, i);
                float fl = 0.94f + 0.06f * Mathf.PerlinNoise(t * 7f, i * 3.3f); pic.color = new Color(fl, fl, fl, 1f);   // a faint flicker
                if (feedRoll[i] != null) feedRoll[i].rectTransform.anchoredPosition = new Vector2(0f, Mathf.Repeat(t / FeedRollTime + i * 0.37f, 1f) * (FeedVideoH - 10));
            }
        }

        // ---- A: the slot tiles down the left, each with a leader line to its spot on the frame

        public RectTransform Rail { get; private set; }
        void BuildRail(RectTransform root)
        {
            Rail = HlUi.Node(root, "SlotRail");
            Rail.anchorMin = Rail.anchorMax = Rail.pivot = Mid; Rail.sizeDelta = Vector2.zero;
            for (int i = 0; i < 6; i++)
            {
                int s = i; var at = TilePos(i);
                var tb = HlUi.Button(Rail, SlotNames[i], at, new Vector2(TileW, TileH), TermPanel, () => PickSlot((Slot)s), 28);
                tb.name = "Tab " + SlotNames[i];
                var tl = tb.GetComponentInChildren<Text>(); tl.alignment = TextAnchor.MiddleCenter; tl.color = TermCyanSoft;
                tl.alignment = TextAnchor.MiddleLeft; tl.fontSize = 24;
                tl.rectTransform.anchoredPosition = new Vector2(0, TileH / 2 - 18); tl.rectTransform.sizeDelta = new Vector2(TileW - 20, 28); tl.horizontalOverflow = HorizontalWrapMode.Overflow;   // r4: the slot's name on top
                tileName[i] = HlUi.Label(tb.transform, "", MinText, HlUi.Paper, new Vector2(0, -TileH / 2 + 18), new Vector2(TileW - 12, 28), TextAnchor.MiddleCenter, true);   // r4 (expert critic): what is fitted, readable without a click
                tileName[i].name = "Fitted"; tileName[i].horizontalOverflow = HorizontalWrapMode.Overflow;   // one line, shrunk to fit in Refresh (FitOneLine)
                tileRims[i] = HlUi.Img(tb.transform, "Rim", HlUi.Border, TermCyan, Vector2.zero, new Vector2(TileW, TileH), Mid); tileRims[i].raycastTarget = false;
                // the art of the part fitted in this slot (the slot's pictogram when it is empty)
                var art = HlUi.Img(tb.transform, "Art", SlotIcons.For((Slot)i), Color.white, new Vector2(0, -1), new Vector2(TileW - 16, TileH - 62), Mid);   // the whole item, fitted (not a cropped band)
                art.preserveAspect = true; tileArt[i] = art;
                tileMkBack[i] = HlUi.Img(tb.transform, "MkChip", HlUi.Panel, TermPanel, new Vector2(-TileW / 2 + 38, 34), new Vector2(64, 26), Mid); tileMkBack[i].raycastTarget = false;
                tileMk[i] = HlUi.Label(tileMkBack[i].rectTransform, "", MinText, HlUi.Paper, Vector2.zero, new Vector2(62, 26), TextAnchor.MiddleCenter, true); tileMk[i].name = "Mk"; tileMk[i].horizontalOverflow = HorizontalWrapMode.Overflow;
                tileWornBack[i] = HlUi.Img(tb.transform, "WornChip", HlUi.Panel, PInk.Pink, new Vector2(-TileW / 2 + 62, -40), new Vector2(112, 26), Mid); tileWornBack[i].raycastTarget = false;
                tileWorn[i] = HlUi.Label(tileWornBack[i].rectTransform, "", MinText, Color.white, Vector2.zero, new Vector2(110, 26), TextAnchor.MiddleCenter, true); tileWorn[i].name = "Worn"; tileWorn[i].horizontalOverflow = HorizontalWrapMode.Overflow;
                slotNew[i] = HlUi.Img(tb.transform, "New", HlUi.Panel, PInk.Pink, new Vector2(TileW / 2 - 30, TileH / 2 - 16), new Vector2(54, 26), Mid);   // a crate part not looked at yet
                HlUi.Label(slotNew[i].rectTransform, "NEW", MinText, Color.white, Vector2.zero, new Vector2(52, 28), TextAnchor.MiddleCenter, true).horizontalOverflow = HorizontalWrapMode.Overflow;
                slotNew[i].gameObject.SetActive(false);
                tabs.Add(tb);
            }
        }

        readonly Image[] tileArt = new Image[6], tileRims = new Image[6]; readonly Text[] tileName = new Text[6], tileMk = new Text[6], tileWorn = new Text[6]; readonly Image[] tileMkBack = new Image[6], tileWornBack = new Image[6];
        /// The slot tile's chips: Mk on an upgraded weapon and the fitted part's wear (empty when none), GDD-D184 (5).
        public string TileMk(Slot s) => tileMk[(int)s].text;
        public string TileWorn(Slot s) => tileWorn[(int)s].text;
        public Button SlotTile(Slot s) => tabs[(int)s];
        /// The name on a slot tile's foot: the fitted part (with its Mk on an upgraded weapon), or EMPTY.
        /// The smallest size a slot tile's part name may shrink to (sign-off pass: CRYO-VENT HEATSINK and STRIDER SERVO-LEGS wrapped to two
        /// lines and spilled out of the tile's foot at every aspect).
        public const int TileNameMin = 18;   // game-feel GF-1: 12 read as 8 px at 1280x720

        /// Shrinks a one-line label until its text fits its box (largest size from max down to min); a name that still does not fit at min
        /// stays at min.
        /// The result pill: one line shrunk to fit (down to 14 pt); a line that still does not fit (the mid-op refusal) wraps at WrapSize inside the pill, which grows to hold it.
        public const float MsgW = 240f, MsgH = 24f, MsgPad = 6f; public const int WrapSize = 18;
        public static float MsgPillHeight(float textHeight) => Mathf.Max(MsgH + MsgPad, textHeight + 2f * MsgPad);
        /// Where the result pill sits: on the name's row, right (a buy or fit result), or, mid-op, wide in the button block, which the
        /// read-only garage hides (QA 2026-12-07 Q5: the wrapped refusal on the name's row covered the rarity tag and the ARMOUR value).
        public static readonly Vector2 MsgPos = new Vector2(135, 296), MsgLockedPos = new Vector2(0, (ActionY + SubY) / 2f);
        public const float MsgLockedW = ColW - 48f;
        bool msgLocked;
        void FitMsg()
        {
            float w = msgLocked ? MsgLockedW : MsgW; var at = msgLocked ? MsgLockedPos : MsgPos;
            msg.rectTransform.anchoredPosition = at; if (msgBack != null) msgBack.rectTransform.anchoredPosition = at;
            msg.rectTransform.sizeDelta = new Vector2(w, MsgH);
            float h = MsgH;
            if (!FitOneLine(msg, msg.fontSize, 14))
            {
                msg.fontSize = WrapSize; msg.horizontalOverflow = HorizontalWrapMode.Wrap;
                var gs = msg.GetGenerationSettings(new Vector2(w - 16f, 0f));
                h = msg.cachedTextGeneratorForLayout.GetPreferredHeight(msg.text, gs) / msg.pixelsPerUnit;
                msg.rectTransform.sizeDelta = new Vector2(w, h);
            }
            if (msgBack != null) msgBack.rectTransform.sizeDelta = new Vector2(w + 10f, MsgPillHeight(h));
        }
        /// For tests: the result pill's centre in the shelf.
        public Vector2 MsgPillAt => msgBack != null ? msgBack.rectTransform.anchoredPosition : Vector2.zero;
        /// For tests: the result pill's height and whether the line wraps.
        public float MsgPillH => msgBack != null ? msgBack.rectTransform.sizeDelta.y : 0f;
        public bool MsgWraps => msg.horizontalOverflow == HorizontalWrapMode.Wrap;

        public static bool FitOneLine(Text t, int max, int min)
        {
            t.resizeTextForBestFit = false; t.horizontalOverflow = HorizontalWrapMode.Overflow;
            float room = t.rectTransform.sizeDelta.x - 16f;   // the shout font's outline and slant draw about 8 px past the measured width on each side
            for (int size = max; size >= min; size--)
            {
                t.fontSize = size;
                if (t.font == null || string.IsNullOrEmpty(t.text)) return true;
                var gs = t.GetGenerationSettings(new Vector2(10000f, 200f));
                if (t.cachedTextGeneratorForLayout.GetPreferredWidth(t.text, gs) / t.pixelsPerUnit <= room) return true;
            }
            return false;
        }

        /// A slot tile's word: the full name if it fits at TileNameMin or larger, else its leading words (CRYO-VENT HEATSINK reads
        /// CRYO-VENT; the detail column above the cards shows the full name).
        public static void FitTileWord(Text t, string word)
        {
            t.text = word;
            while (!FitOneLine(t, MinText, TileNameMin) && word.LastIndexOf(' ') > 0) { word = word.Substring(0, word.LastIndexOf(' ')); t.text = word; }
        }

        public static string TileWord(Campaign c, Slot s) { var p = Parts.Get(c.FittedIn(s)); return p == null ? "EMPTY" : p.Name.ToUpperInvariant(); }
        /// The Mk chip on a slot tile: "Mk II" on an upgraded fitted weapon, else "" (Mk I is the base, as on the cards).
        public static string TileMkText(Campaign c, Slot s) { var o = c.Owned(c.FittedIn(s) ?? ""); return o != null && o.Mk > 1 && Parts.Get(o.Id).IsWeapon ? PlayerWords.MkTag(o.Mk) : ""; }
        static readonly Color TilePicked = PInk.Hex("3b1631");
        /// Where slot tile i sits (ASSET-082 r2 P2): a 3 x 2 grid, CORE | ARM R, ARM L | SHOULDER, LEGS | REACTOR.
        public static Vector2 TilePos(int i)
        {
            float xl = RailX - (TileW + TileGap) / 2f, xr = RailX + (TileW + TileGap) / 2f;
            return new Vector2(i % 2 == 1 ? xr : xl, RailTop - (i / 2) * RailStep);
        }

        // the tiles show what is fitted: the part's card art, or the slot's pictogram for an empty slot; the picked one is solid pink
        void RefreshTiles(Campaign c)
        {
            if (frames != null) frames.SetPicked(frameMode);
            for (int i = 0; i < tabs.Count; i++)
            {
                bool on = i == (int)slot && !frameMode;
                tabs[i].GetComponent<Image>().color = on ? TilePicked : TermPanel;   // P2: the picked tile glows pink, the rest are dark with a cyan rim
                if (tileRims[i] != null) tileRims[i].color = on ? PInk.Pink : TermCyan;
                var t = tabs[i].GetComponentInChildren<Text>(); if (t != null) t.color = on ? PInk.Pink : TermCyanSoft;
                var fit = c.FittedIn((Slot)i); var sp = CardArtItem(fit);   // kr0 2026-11-21: "make item art bigger and fit instead of cropped"
                if (tileName[i] != null) { FitTileWord(tileName[i], TileWord(c, (Slot)i)); tileName[i].color = fit == null ? TermCyanSoft : on ? PInk.Pink : HlUi.Paper; }
                string mk = TileMkText(c, (Slot)i); tileMk[i].text = mk; tileMkBack[i].gameObject.SetActive(mk.Length > 0);
                int wp = WearPct(c, fit); tileWorn[i].text = wp > 0 ? PlayerWords.WornTag(wp) : ""; tileWornBack[i].gameObject.SetActive(wp > 0);
                if (tileArt[i] != null) { tileArt[i].sprite = sp != null ? sp : SlotIcons.For((Slot)i); tileArt[i].color = sp != null ? Color.white : (on ? PInk.Pink : TermCyanSoft); }
            }
        }

        public RectTransform TurnCatcher { get; private set; }
        public static float TileY(int i) => TilePos(i).y;
        // r4 (kr0 2026-11-21: "the lead lines look a bit dumb when it's possible to rotate. let's get rid of them"): no leader lines;
        // the picked tile and the frame's preview say which slot is open

        // ---- the frame's rect on screen (the cyan corner brackets that drew it are gone: kr0 2026-11-23, f112ddaa)

        Hardlight.InkKit.Breaker cachedMechRoot; int cachedMechChildren = -1; Renderer[] cachedMechRenderers;
        void LateUpdateBrackets()
        {
            var gm = game != null ? game.GarageMech : null; var cam = Camera.main;
            if (gm == null || gm.Mech == null || cam == null) return;
            int cc = gm.Mech.transform.childCount;
            if (cachedMechRoot != gm.Mech || cachedMechRenderers == null || cachedMechChildren != cc)
            {
                cachedMechRoot = gm.Mech; cachedMechChildren = cc;
                cachedMechRenderers = gm.Mech.GetComponentsInChildren<Renderer>();
            }
            Bounds b = default; bool any = false;
            foreach (var r in cachedMechRenderers) { if (r == null || !r.enabled) continue; if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
            if (!any) return;
            var canvas = (RectTransform)transform; Vector2 min = new Vector2(1e6f, 1e6f), max = new Vector2(-1e6f, -1e6f);
            for (int k = 0; k < 8; k++)
            {
                var w = new Vector3((k & 1) == 0 ? b.min.x : b.max.x, (k & 2) == 0 ? b.min.y : b.max.y, (k & 4) == 0 ? b.min.z : b.max.z);
                var sp = cam.WorldToScreenPoint(w); if (sp.z <= 0f) return;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas, sp, null, out var lp);
                min = Vector2.Min(min, lp); max = Vector2.Max(max, lp);
            }
            min -= new Vector2(24, 16); max += new Vector2(24, 16);
            min.y = Mathf.Max(min.y, -canvas.rect.height / 2f + KeyLineFoot + 26f);
            MechScreenRect = new Rect(min, max - min);
        }

        /// The frame's rect on the canvas (with a small margin), updated every frame in the garage: tests and tools check nothing covers it.
        public Rect MechScreenRect { get; private set; }

        void LateUpdate()
        {
            if (game == null || game.Phase != Phase.Garage) return;
            if (keyFocus) { keyFocus = false; FocusPick(EventSystem.current); }
            if (keyLine != null) { float kx = KeyLineX(((RectTransform)transform).rect.width); var kp = keyLine.rectTransform.anchoredPosition; if (!Mathf.Approximately(kp.x, kx)) keyLine.rectTransform.anchoredPosition = new Vector2(kx, kp.y); }
            if (Feel.HlLook.InkV2) Shader.SetGlobalVector(CelGlobalId, Feel.HlLook.CelGlobal(true, Dressing.LookProfile.CelBand, true));   // P2: a cartoon cel look on the whole bay (HlLook sets its own again next frame outside the garage)
            if (!Garage.GarageBayPlate.Up && Backdrop != GarageBackdrop.Plate) BayPlate(true);   // the lens is off on the title, so Show can come before it is up
                        LateUpdateFeeds(); LateUpdateBrackets();
            if (msgBack != null) { bool on = msg.text.Length > 0; if (msgBack.enabled != on) msgBack.enabled = on; }
            DropNoteTick();
        }

        Image dropNoteBack, dropVeil; string heldShown; float pressedUntil; CtaHover dropHover;
        /// kr0 2026-12-02 (4b79be81): while the drop is held the button looks disabled (a dark veil) and its reason is a tooltip: it shows on hover or
        /// keyboard focus, or for a few seconds after a press, over the button's top edge (4696b607's plate), never under the column.
        public const float NoteHold = 3f;
        void DropNoteTick()
        {
            if (dropNote == null) return;
            string held = game.InCoop ? null : DropBlocker?.Invoke();
            bool isHeld = !string.IsNullOrEmpty(held);
            if (dropHover == null && drop != null) dropHover = drop.GetComponent<CtaHover>();
            if (dropVeil != null && dropVeil.enabled != isHeld) dropVeil.enabled = isHeld;
            bool show = isHeld && ((dropHover != null && dropHover.On) || Time.unscaledTime < pressedUntil);
            if (isHeld) { heldShown = held; string want = show ? held : ""; if (dropNote.text != want) dropNote.text = want; }
            else if (heldShown != null) { if (dropNote.text == heldShown) dropNote.text = ""; heldShown = null; }
            if (dropNoteBack != null) { bool on = dropNote.text.Length > 0 && drop != null && drop.gameObject.activeInHierarchy; if (dropNoteBack.enabled != on) dropNoteBack.enabled = on; }
        }
        /// The held-drop veil is on (tests).
        public bool DropVeilOn => dropVeil != null && dropVeil.enabled;
        /// The held-drop line's plate is up (tests).
        public bool DropNoteShown => dropNoteBack != null && dropNoteBack.enabled;

        void BuildShelf(RectTransform root)
        {
            // the data column on PARTS (ASSET-082 r2 P2): the picked part on top (name, rarity, art, the three bars, its line, BUY or FIT with
            // UPGRADE and REPAIR), the slot's parts under it as art-first cards (three show, the rest scroll)
            Panel = HlUi.Img(root, "Shelf", HlUi.Panel, TermPanel, new Vector2(ColX, ColY), new Vector2(SW, SH), Mid).rectTransform;
            HlUi.Img(Panel, "Rim", HlUi.Border, TermCyan, Vector2.zero, new Vector2(SW, SH), Mid).raycastTarget = false;
            detailName = HlUi.Label(Panel, "", 34, HlUi.Paper, new Vector2(-75, 330), new Vector2(360, 40), TextAnchor.MiddleLeft, true, 1.5f);
            detailName.name = "DetailName"; detailName.horizontalOverflow = HorizontalWrapMode.Overflow;
            detailRarity = HlUi.Label(Panel, "", 26, TermCyan, new Vector2(195, 330), new Vector2(130, 34), TextAnchor.MiddleRight, true, 1.5f);
            detailRarity.name = "DetailRarity";
            detailRange = HlUi.Label(Panel, "", MinText, TermCyanSoft, new Vector2(-75, 296), new Vector2(360, 26), TextAnchor.MiddleLeft);
            detailRange.name = "DetailRange";
            // kr0 2026-11-21 (desk, 23-r4): "this top of the panel should be mostly the major stats". The part rows show the item's
            // picture, so the top is the stats: three wide bars with their numbers and the change, then power and weight
            var artBack = HlUi.Img(Panel, "DetailArtBack", HlUi.Panel, FacePlain, new Vector2(-130, 234), new Vector2(DetailArtW + 8, DetailArtH + 8), Mid);
            detailArt = HlUi.Img(artBack.rectTransform, "DetailArt", null, Color.white, Vector2.zero, new Vector2(DetailArtW, DetailArtH), Mid); detailArt.preserveAspect = true;
            artBack.gameObject.SetActive(false);
            bars = new HlUi.Bar[Bars.Length]; signs = new Text[Bars.Length];
            for (int i = 0; i < Bars.Length; i++)
            {
                float y = StatTop - i * StatStep;
                HlUi.Label(Panel, Bars[i].ToString().ToUpperInvariant(), 26, HlUi.Paper, new Vector2(-172, y), new Vector2(150, 26), TextAnchor.MiddleLeft, true).name = "Bar " + Bars[i];
                bars[i] = HlUi.MakeBar(Panel, "", new Vector2(StatBarX, y), StatBarW);
                var track = (RectTransform)bars[i].Now.transform.parent; track.sizeDelta = new Vector2(StatBarW, 24);
                track.GetComponent<Image>().color = PInk.Hex("2a2d3c"); bars[i].Now.color = Bars[i] == StatBar.Heat ? PInk.Hex("ff8f6b") : TermCyan;   // dark track, a bright fill that reads as a value
                bars[i].Label.gameObject.SetActive(false);
                var val = bars[i].Value; val.transform.SetParent(Panel, false); val.rectTransform.anchorMin = val.rectTransform.anchorMax = val.rectTransform.pivot = Mid;
                val.rectTransform.anchoredPosition = new Vector2(196, y); val.rectTransform.sizeDelta = new Vector2(52, 28); val.alignment = TextAnchor.MiddleRight; val.fontSize = 28; val.color = HlUi.Paper; val.name = "Value " + Bars[i];
                signs[i] = HlUi.Label(Panel, "", MinText, HlUi.Paper, new Vector2(246, y), new Vector2(38, 26), TextAnchor.MiddleCenter, true);
                signs[i].horizontalOverflow = HorizontalWrapMode.Overflow;
            }
            Chips = HlUi.Label(Panel, "", 24, TermCyanSoft, new Vector2(0, 170), new Vector2(490, 26), TextAnchor.MiddleLeft, true);
            Chips.horizontalOverflow = HorizontalWrapMode.Overflow;
            line = HlUi.Label(Panel, "", MinText, HlUi.Paper, new Vector2(LineX, LineTop - LineH / 2), new Vector2(LineW, LineH), TextAnchor.UpperLeft, false, 0f);
            line.name = "Line"; line.lineSpacing = 0.86f;
            line.color = TermCyanSoft;
            action = HlUi.Button(Panel, PlayerWords.Fit, new Vector2(DX, ActionY), new Vector2(320, ActionH), PInk.Pink, Act, 28);   // GDD-D184 (5): the one button, UPGRADE and REPAIR under it
            upgrade = HlUi.Button(Panel, "UPGRADE", new Vector2(DX - 101, SubY), new Vector2(196, SubH), HlUi.Paper, Upgrade, MinText, false);
            repair = HlUi.Button(Panel, "REPAIR", new Vector2(DX + 101, SubY), new Vector2(196, SubH), HlUi.Paper, Repair, MinText, false);
            upgrade.GetComponentInChildren<Text>().horizontalOverflow = HorizontalWrapMode.Overflow; repair.GetComponentInChildren<Text>().horizontalOverflow = HorizontalWrapMode.Overflow;
            // r4 pass 2 (critic: the BOUGHT/FITTED line sat faint under the buttons): the result is a pill over the foot of the part's art
            msgBack = HlUi.Img(Panel, "MsgBack", HlUi.Panel, new Color(TermPanel.r, TermPanel.g, TermPanel.b, 0.94f), MsgPos, new Vector2(250, 30), Mid); msgBack.raycastTarget = false;   // r4: on the name's row, right
            msg = HlUi.Label(Panel, "", MinText, PInk.Pink, MsgPos, new Vector2(240, 24), TextAnchor.MiddleCenter, false, 0f);
            msg.horizontalOverflow = HorizontalWrapMode.Overflow;   // one line (QA B4)
            HlUi.Img(Panel, "Split", null, new Color(TermCyan.r, TermCyan.g, TermCyan.b, 0.5f), new Vector2(0, ListTop + 3), new Vector2(ColW - 24, 2), Mid).raycastTarget = false;
            // the part list
            var vp = HlUi.Img(Panel, "List", null, new Color(1, 1, 1, 0), new Vector2(0, ListTop - ListH / 2), new Vector2(2 * CardW + GridGap + 4, ListH), Mid).rectTransform;
            vp.gameObject.AddComponent<RectMask2D>(); vp.GetComponent<Image>().raycastTarget = true;
            listContent = new GameObject("Rows", typeof(RectTransform)).GetComponent<RectTransform>();
            listContent.SetParent(vp, false);
            listContent.anchorMin = new Vector2(0, 1); listContent.anchorMax = new Vector2(1, 1); listContent.pivot = new Vector2(0.5f, 1f);
            listContent.anchoredPosition = Vector2.zero; listContent.sizeDelta = new Vector2(0, CardStep);
            list = vp.gameObject.AddComponent<ScrollRect>(); list.content = listContent; list.viewport = vp; list.vertical = true; list.horizontal = false; list.movementType = ScrollRect.MovementType.Clamped; list.scrollSensitivity = 30f;
            // kr0 2026-11-23 (dc82955c): a thin scroll slider on the list's right edge, no buttons (it shows only when the tiles overflow)
            var trackImg = HlUi.Img(Panel, "ScrollSlider", null, new Color(TermCyan.r, TermCyan.g, TermCyan.b, 0.25f), new Vector2(ColW / 2 - 9, ListTop - ListH / 2), new Vector2(6, ListH), Mid);
            var handleImg = HlUi.Img(trackImg.rectTransform, "Handle", null, TermCyan, Vector2.zero, Vector2.zero, Mid);
            var hr = handleImg.rectTransform; hr.anchorMin = Vector2.zero; hr.anchorMax = Vector2.one; hr.offsetMin = hr.offsetMax = Vector2.zero;
            scrollSlider = trackImg.gameObject.AddComponent<Scrollbar>(); scrollSlider.direction = Scrollbar.Direction.BottomToTop; scrollSlider.handleRect = hr; scrollSlider.targetGraphic = handleImg;
            scrollSlider.navigation = new Navigation { mode = Navigation.Mode.None };   // mouse only
            list.verticalScrollbar = scrollSlider; list.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
            list.onValueChanged.AddListener(_ => ShowArrows());
        }

        Text detailName, detailRarity, detailRange, keyLine; Image detailArt, msgBack;
        /// The picked part's block (P2): its name and rarity, its range on a gun, and its art (the slot's pictogram when empty).
        void RefreshDetail(PartDef sel)
        {
            detailName.text = sel == null ? "EMPTY" : sel.Name.ToUpperInvariant();
            detailRarity.text = sel == null ? "" : PlayerWords.RarityWord(sel.Rarity);
            detailRarity.color = sel == null ? TermCyan : sel.Rarity == Rarity.Common ? TermCyanSoft : RarityColour(sel.Rarity);
            var chip = RangeChip(sel); detailRange.text = chip.HasValue ? chip.Value.text.ToUpperInvariant() : ""; detailRange.color = chip.HasValue && chip.Value.weak ? PInk.Pink : TermCyanSoft;
            var sp = CardArt(sel?.Id); detailArt.sprite = sp != null ? sp : SlotIcons.For(slot); detailArt.color = sp != null ? Color.white : PInk.Hex("6a5a8a");
        }

        /// A Netsight power row's size: one to a line across the column (kr0 2026-11-23, 3fcfcd51: the right panel lists the powers with what each does).
        public const float PowW = ColW - 40f, PowH = 116f, PowStep = 122f, PowTop = 276f;
        /// The left panel's slot tiles: the panel (x centre is the rail's, width of two slot tiles, y centre and height), each tile's height and step.
        public const float SlotsW = 322f, SlotsY = 0f, SlotsH = 660f, SlotTileH = 132f, SlotTileStep = 144f, SlotTileTop = 205f;
        public const int PowerSlotCount = 4;   // 1, 2, 3 and R

        /// What a power does, in the words a pilot reads on its row (numbers from the tune, so they stay true).
        public static string PowerDesc(int power)
        {
            if (power == NetsightRules.Blackout) return $"Cuts the network in a {HlTune.BlackoutRadius:0} m circle for {HlTune.BlackoutTime:0} s: enemies inside shut off but still take damage.";
            if (power == NetsightRules.Decoy) return $"A hologram mech. Drones, walkers, Bulwarks and ticks within {HlTune.DecoyRange:0} m walk to it for {HlTune.DecoyTime:0} s. Snipers ignore it.";
            if (power == NetsightRules.Supply) return "Calls a pod down where you point, 4 m or more from any mech. Enemies race for it too.";
            return $"Outlines every enemy through walls for {HlTune.PingTime:0} s; they take {(HlTune.PingDmg - 1f) * 100f:0}% more damage. Always on R, {HlTune.PingCooldown:0} s cooldown.";
        }

        // ---- POWERS: the left panel holds the four slots (1, 2, 3, R), the right panel the powers to fit in the picked slot
        RectTransform slotPanel; int slotSel;
        readonly Button[] slotTiles = new Button[PowerSlotCount];
        readonly Text[] slotKey = new Text[PowerSlotCount], slotName = new Text[PowerSlotCount], slotSub = new Text[PowerSlotCount];
        readonly Image[] slotCap = new Image[PowerSlotCount], slotRim = new Image[PowerSlotCount];
        /// The POWERS left panel (the four slot tiles) and its tiles.
        public RectTransform PowerSlotsPanel => slotPanel;
        public Button PowerSlotTile(int i) => slotTiles[i];
        public string PowerSlotName(int i) => slotName[i].text;
        public string PowerSlotSub(int i) => slotSub[i].text;
        /// The picked slot tile: 0 to 2 for 1 to 3, 3 for R.
        public int PowerSlotSelected => slotSel;
        public string PowerDescText(int power) => power == NetsightRules.Ping ? PowerDesc(power) : cardDesc[Array.IndexOf(NetCards, power)].text;

        void BuildHolo(RectTransform root)
        {
            // POWERS: Dz33's Netsight takes the column (her feed stays up top); Trace (R) is not a power and sits last, always on R
            var holo = HlUi.Img(root, "PowersHolo", HlUi.Panel, HoloFill, new Vector2(HoloX, ColY), new Vector2(ColW, HoloH), Mid);
            handPanel = holo.rectTransform;
            var rim = HlUi.Img(handPanel, "Rim", HlUi.Border, HoloRim, Vector2.zero, Vector2.zero, Mid); rim.rectTransform.anchorMin = Vector2.zero; rim.rectTransform.anchorMax = Vector2.one; rim.rectTransform.sizeDelta = Vector2.zero;
            HlUi.Label(handPanel, PlayerWords.PowersCaps, 44, HoloRim, new Vector2(0, HoloH / 2 - 40), new Vector2(ColW - 30, 56), TextAnchor.MiddleCenter, true, 2f);
            for (int i = 0; i < NetCards.Length; i++)
            {
                int pw = NetCards[i];
                var b = HlUi.Button(handPanel, "", new Vector2(0, PowTop - PowH / 2 - i * PowStep), new Vector2(PowW, PowH), new Color(0.05f, 0.22f, 0.27f, 0.72f), () => PickPower(pw), MinText, false);
                b.name = "Power card " + i;
                b.GetComponentInChildren<Text>().text = "";
                cardRim[i] = HlUi.Img(b.transform, "Rim", HlUi.Border, HoloRim, Vector2.zero, new Vector2(PowW, PowH), Mid);
                cardCap[i] = HlUi.Img(b.transform, "Key", HlUi.Panel, Color.white, new Vector2(-PowW / 2 + 32, 28), new Vector2(40, 40), Mid);
                cardCap[i].gameObject.SetActive(false);   // F2 feedback: key badges belong on the left slots, not the power cards on the right
                cardKey[i] = HlUi.Label(cardCap[i].rectTransform, "", 28, HlUi.Ink0, Vector2.zero, new Vector2(38, 38), TextAnchor.MiddleCenter, true);
                cardName[i] = HlUi.Label(b.transform, "", 34, Color.white, new Vector2(-PowW / 2 + 18 + 100, 28), new Vector2(200, 44), TextAnchor.MiddleLeft, true, 1.5f);
                cardName[i].horizontalOverflow = HorizontalWrapMode.Overflow;
                cardSub[i] = HlUi.Label(b.transform, "", MinText, PInk.Hex("cfeff4"), new Vector2(PowW / 2 - 12 - 116, 28), new Vector2(232, 30), TextAnchor.MiddleRight);
                cardSub[i].horizontalOverflow = HorizontalWrapMode.Overflow;
                cardDesc[i] = HlUi.Label(b.transform, PowerDesc(pw), MinText, PInk.Hex("e6fbff"), new Vector2(0, -22), new Vector2(PowW - 28, 60), TextAnchor.UpperLeft);
                cardDesc[i].lineSpacing = 0.86f;
                cardEq[i] = HlUi.Img(b.transform, "Equipped", HlUi.Panel, PInk.Pink, new Vector2(40, 28), new Vector2(124, 30), Mid); cardEq[i].raycastTarget = false;
                HlUi.Label(cardEq[i].rectTransform, "EQUIPPED", MinText, HlUi.Ink0, Vector2.zero, new Vector2(122, 28), TextAnchor.MiddleCenter, true).raycastTarget = false;
                cardEq[i].gameObject.SetActive(false);
                powerCards[i] = b;
            }
            float by = PowTop - NetCards.Length * PowStep;   // the foot: what is picked, its upgrade, the hint, a refusal
            costLine = HlUi.Label(handPanel, "", MinText, PInk.Hex("9fe9f6"), new Vector2(0, by - 14 - 15), new Vector2(ColW - 30, 30), TextAnchor.MiddleLeft);
            netUpgrade = HlUi.Button(handPanel, "", new Vector2(0, by - 14 - 30 - 28), new Vector2(240, 44), PInk.Pink, UpgradeNet, 26);
            handHint = HlUi.Label(handPanel, "", MinText, PInk.Hex("e6fbff"), new Vector2(0, by - 14 - 30 - 56 - 14), new Vector2(ColW - 30, 28), TextAnchor.MiddleLeft);
            netMsg = HlUi.Label(handPanel, "", MinText, PInk.Pink, new Vector2(0, by - 14 - 30 - 56 - 14 - 26), new Vector2(ColW - 30, 26), TextAnchor.MiddleLeft, false, 0f);   // review S1: the holo's own error line (the shelf's is hidden on POWERS)

            // the left panel: the four slots as tiles (the garage's slot pattern); the picked one is pink and the right panel fits into it
            var sp = HlUi.Img(root, "PowerSlots", HlUi.Panel, HoloFill, new Vector2(RailX, SlotsY), new Vector2(SlotsW, SlotsH), Mid);
            slotPanel = sp.rectTransform;
            var srim = HlUi.Img(slotPanel, "Rim", HlUi.Border, HoloRim, Vector2.zero, Vector2.zero, Mid); srim.rectTransform.anchorMin = Vector2.zero; srim.rectTransform.anchorMax = Vector2.one; srim.rectTransform.sizeDelta = Vector2.zero;
            HlUi.Label(slotPanel, "SLOTS", 40, HoloRim, new Vector2(0, SlotsH / 2 - 36), new Vector2(SlotsW - 30, 48), TextAnchor.MiddleCenter, true, 2f);
            for (int k = 0; k < PowerSlotCount; k++)
            {
                int ki = k; float w = SlotsW - 24f;
                var t = HlUi.Button(slotPanel, "", new Vector2(0, SlotTileTop - k * SlotTileStep), new Vector2(w, SlotTileH), TermPanel, () => PickPowerSlot(ki), MinText, false);
                t.name = k == 3 ? "Slot R" : "Slot " + (k + 1);
                t.GetComponentInChildren<Text>().text = "";
                slotRim[k] = HlUi.Img(t.transform, "Rim", HlUi.Border, HoloRim, Vector2.zero, new Vector2(w, SlotTileH), Mid); slotRim[k].raycastTarget = false;
                slotCap[k] = HlUi.Img(t.transform, "Key", HlUi.Panel, Color.white, new Vector2(-w / 2 + 34, SlotTileH / 2 - 32), new Vector2(44, 44), Mid); slotCap[k].raycastTarget = false;
                slotKey[k] = HlUi.Label(slotCap[k].rectTransform, k == 3 ? "R" : (k + 1).ToString(), 30, HlUi.Ink0, Vector2.zero, new Vector2(42, 42), TextAnchor.MiddleCenter, true);
                slotName[k] = HlUi.Label(t.transform, "", 34, Color.white, new Vector2(0, -6), new Vector2(w - 20, 44), TextAnchor.MiddleLeft, true, 1.5f); slotName[k].horizontalOverflow = HorizontalWrapMode.Overflow;
                slotSub[k] = HlUi.Label(t.transform, "", MinText, PInk.Hex("cfeff4"), new Vector2(0, -44), new Vector2(w - 20, 30), TextAnchor.MiddleLeft); slotSub[k].horizontalOverflow = HorizontalWrapMode.Overflow;
                slotTiles[k] = t;
            }
            slotPanel.gameObject.SetActive(false);
        }

        /// GDD-D222 (1): TO METR0NIKS (the city map) in solo, with or without an op in progress: the op's missions start from the map. In the
        /// co-op garage too: the room's shared map (GDD-D232, slice D). At a rest stop the button keeps its route: DROP IN when a raid is next, else the rest stop.
        public static string DropLabel(bool coop, bool raidNext, bool restStop) => coop ? PlayerWords.ToMetr0niks : restStop ? (raidNext ? "DROP IN" : PlayerWords.UnknownStopCaps) : PlayerWords.ToMetr0niks;

        /// GDD-D222 (1): a solo press goes to the city map, with or without an op in progress; only a rest stop keeps its own route.
        public static bool OpensMap(Campaign c) => c != null && !c.AtRestStop;
        /// The big button's object name.
        public const string CtaName = "Cta";

        /// Set by the garage opening: the words for what must be done before DROP IN (null or empty = free to go).
        public Func<string> DropBlocker;
        public Text DropNote => dropNote;

        void DropPressed()
        {
            if (game.InCoop) { game.OpenCoopMap(); return; }   // GDD-D232: the room's shared map
            string held = DropBlocker?.Invoke();   // cfc7b895: DROP IN always answers; a held drop says what is missing
            if (!string.IsNullOrEmpty(held)) { dropNote.text = held; pressedUntil = Time.unscaledTime + NoteHold; return; }
            if (OpensMap(game.Campaign)) { game.ShowCityMap(); return; }   // GDD-D222 (1): TO METR0NIKS always opens the city map; START or RESUME there
            if (game.NextRaidPreview().HasValue) game.ShowSplash();
            else game.DropIn();   // no raid is next: DropIn's PrepareSoloDrop opens the city map or the rest stop, with no splash first
        }

        // ---- the campaign's one line (hidden since kr0 2026-11-21; StatusText still reads it). Dao's counter went with GDD-D222.

        public string StatusText => opStatus.text;
        /// The first-visit tip is up.
        public bool HintUp => hint != null && hint.text.Length > 0;

        public void RefreshStatus()
        {
            bool coop = game != null && game.InCoop; var c = game != null ? game.Campaign : null;
            opStatus.gameObject.SetActive(false);   // the status strip is gone (kr0 2026-11-21, desk: "can remove this button")
            opStatus.text = coop ? "" : StatusLine(c);
            opStatusBack.gameObject.SetActive(false);   // StatusText still says what is next (Dao's card and DROP IN show it on screen)
        }

        /// One line on the campaign: the op in progress with its step and alert, else what is next, else the nodes taken.
        public static string StatusLine(Campaign c)
        {
            var p = c != null ? c.Progress : null; if (p == null) return "";
            if (p.InOp)
            {
                var op = Ops.Get(p.Op);
                return $"OP {p.Op} {OpFlow.OpName(p.Op).ToUpperInvariant()} · STEP {p.Step + 1}/{op.Route.Length}{(p.Sweep ? " · SWEEP" : "")}";
            }
            if (!p.IsDone(Ops.FirstLight)) return $"NEXT: FIRST LIGHT";
            int n = 0; for (int id = 1; id <= Ops.Count; id++) if (p.IsDone(id)) n++;
            return $"{n} OF {Ops.Count} NODES TAKEN";
        }

        public void Show(bool on)
        {
            if (on && !gameObject.activeSelf && saveCode != null) { ResetCode(); frameMode = false; CloseFolds(); }   // a fresh visit opens on PARTS (S3 review S3)
            gameObject.SetActive(on);
            Garage.GarageFeeds.SetLive(false);   // r3: the feeds are painted portraits now; the 3D feed cameras stay off
            if (on) ApplyBackdrop(); else BayPlate(false);
            if (!on && frames != null) frames.ShowFrame(GarageFrames.Breaker);   // leaving the garage puts the Breaker back in the bay
        }

        /// Shows the canon plate behind the screen when it is the picked backdrop (the 3D bay keeps rendering under it; the plate covers it).
        public void ApplyBackdrop()
        {
            bool p = Backdrop == GarageBackdrop.Plate;
            if (p && plate.texture == null)
            {
                var tex = Resources.Load<Texture2D>(PlatePath);   // canon garage-bay-v1 (ASSET-056), a 1920 x 1080 crop
                plate.texture = tex;
                if (tex != null) plate.GetComponent<AspectRatioFitter>().aspectRatio = tex.width / (float)Mathf.Max(1, tex.height);
            }
            plate.gameObject.SetActive(p && plate.texture != null);
            BayPlate(!p);
        }

        /// r3: the painted bay plate behind the 3D frame (GarageBayPlate), the built room hidden under it; off for the canon compare plate.
        void BayPlate(bool on)
        {
            if (game == null) return;
            var stage = game.GetComponentInChildren<Garage.GarageStage>(true);
            Garage.GarageBayPlate.Set(on, Camera.main, game.GarageMech, stage);
        }

        void ResetCode() { copied = false; codeText.text = ""; HlUi.SetText(saveCode, PlayerWords.SaveCodeCaps); }

        /// Opens one crew tab (one at a time; the open one is pink). PARTS shows the shelf, POWERS the holo.
        public void OpenTab(Tab t)
        {
            bool changed = t != Current;
            Current = t; msg.text = ""; netMsg.text = ""; if (dropNote != null) dropNote.text = "";
            ApplyTab();
            if (t == Tab.Powers) ShowHand();
            if (changed) OnTab?.Invoke(t);
        }

        void ApplyTab()
        {
            for (int i = 0; i < TabCount; i++)
            {
                bool on = i == (int)Current;
                crewTabs[i].GetComponent<Image>().color = new Color(0, 0, 0, 0.001f);   // P2: the open feed has a pink rim, a pink head word and a pink underline
                if (feedRims[i] != null) feedRims[i].color = on ? PInk.Pink : TermCyan;
                if (feedLines[i] != null) feedLines[i].gameObject.SetActive(on);
                var cap = crewTabs[i].GetComponentInChildren<Text>();
                if (cap != null && feedCaps[i] != null) { cap.text = feedCaps[i]; cap.color = on ? PInk.Pink : HlUi.Paper; }   // the head word pink on the open tab, cream on the others; the crew name cyan
            }
            Panel.gameObject.SetActive(Current == Tab.Parts && !frameMode);
            if (Rail != null) Rail.gameObject.SetActive(Current == Tab.Parts);
            if (keyLine != null) keyLine.text = Current == Tab.Parts ? PlayerWords.GarageKeys : PlayerWords.GarageKeysPowers;   // the slot tiles and their leader lines belong to PARTS
            if (frames != null) { frames.gameObject.SetActive(Current == Tab.Parts); frames.List.gameObject.SetActive(Current == Tab.Parts && frameMode); if (!(Current == Tab.Parts && frameMode)) frames.ShowFrame(GarageFrames.Breaker); }   // a coming-soon model shows only while the frame list is open   // the FRAME tile belongs to PARTS; its list takes the column while it is the picked slot
            handPanel.gameObject.SetActive(Current == Tab.Powers);
            if (slotPanel != null) slotPanel.gameObject.SetActive(Current == Tab.Powers);   // 3fcfcd51: the four slots, left
        }

        /// Takes an open POWERS tab back to PARTS; true when one was open. Esc does this before it leaves the garage.
        public bool CloseFolds()
        {
            bool was = Current != Tab.Parts;
            if (was) { Current = Tab.Parts; ApplyTab(); AfterRefresh?.Invoke(); }   // QA U1: the opening restyles EQUIP and TO METR0NIKS for the parts tab
            return was;
        }

        // SAVE CODE: one click copies the code (HlGame.ResumeCode) and says so under the button.
        void CopyCode()
        {
            if (game == null || game.Campaign == null) return;
            game.CopyResumeCode();
            copied = true; HlUi.SetText(saveCode, "COPIED"); codeText.text = HlGame.ShortCode(game.ResumeCode());
        }

        /// kr0 2026-11-23 (3979c72b): the FRAME tile is a slot like the others; while it is the picked one the data column lists the frames.
        bool frameMode;
        public bool FrameOpen => frameMode;
        public void PickFrame() { if (frameMode) return; frameMode = true; msg.text = ""; ApplyTab(); RefreshTiles(game.Campaign); }

        void PickSlot(Slot s) { bool was = frameMode; frameMode = false; if (was) ApplyTab(); slot = s; selected = game.Campaign.FittedIn(slot); msg.text = ""; Refresh(); ListPos = 0f; ShowArrows(); }

        void PickRow(string id) { selected = id; msg.text = ""; if (id != null && SalvageRules.IsNew(game.Campaign.Save, id)) { SalvageRules.MarkSeen(game.Campaign.Save, id); game.Save(game.Campaign.Save); } Refresh(); OnSelect?.Invoke(slot, id); }   // a crate item is New until the player looks at it

        public void Refresh()
        {
            RefreshStatus();
            devChip.gameObject.SetActive(game.IsDevCampaign);   // TDD-D50
            HlUi.SetText(drop, DropLabel(game.InCoop, game.NextRaidPreview().HasValue, game.Campaign.AtRestStop));
            var c = game.Campaign; var s = c.Save;
            if (selected == null && Parts.Starter[(int)slot] != null) selected = c.FittedIn(slot);
            RefreshTiles(c);
            for (int i = 0; i < slotNew.Length; i++) slotNew[i].gameObject.SetActive(SlotNew(c, (Slot)i));
            collection.gameObject.SetActive(!game.InCoop);
            if (!keepSaid) msg.text = "";   // QA B6: a line from an earlier press never outlives a change of state

            // the cards: the slot's parts (Empty first for a slot with no starter part). Built when the slot changes; a click updates them in
            // place, so the focused card keeps its focus (audit G8)
            var parts = ListParts(c, slot);
            if (selected != null && !parts.Exists(x => x != null && x.Id == selected)) selected = c.FittedIn(slot);   // a part no longer listed (an old save's sold part)
            string key = string.Join(",", parts.ConvertAll(x => x?.Id ?? "-"));
            if (rowsSlot != (int)slot || views.Count != parts.Count || rowsKey != key)
            {
                foreach (var t in rows) { if (Application.isPlaying) Destroy(t.gameObject); else DestroyImmediate(t.gameObject); }   // edit mode tests refresh too
                rows.Clear(); views.Clear();
                for (int i = 0; i < parts.Count; i++) rows.Add(Row(parts[i], i));
                rowsSlot = (int)slot; rowsKey = key; CardBuilds++;
            }
            for (int i = 0; i < views.Count; i++) UpdateCard(views[i], parts[i]);
            listContent.sizeDelta = new Vector2(0, GridRows(Mathf.Max(1, parts.Count)) * CardStep + 4);
            ShowArrows();

            // the preview: the loadout as it is against the loadout with the selected part fitted
            var now = c.ToLoadout(); var after = c.ToLoadout();
            after.Fitted[(int)slot] = selected;
            if (selected != null && !c.Owns(selected)) after.Wear[selected] = 0;
            var a = now.Derive(c.VowedRules); var b = after.Derive(c.VowedRules);
            // the mech in the bay wears the selected part before it is bought (kr0 2026-11-07)
            if (game.GarageMech != null) game.GarageMech.Show(after, slot, c.FittedIn(slot) != selected);
            for (int i = 0; i < Bars.Length; i++)
            {
                float va = Value(a, Bars[i]), vb = Value(b, Bars[i]);
                bars[i].Set(va, vb, MechStats.StatMax, HigherIsBetter(Bars[i]), vb.ToString("0"));   // r4: the number beside the bar
                int sign = Change(va, vb, HigherIsBetter(Bars[i]));
                float d = vb - va;
                signs[i].text = sign == 0 ? "" : (d > 0 ? "+" : "") + d.ToString("0");   // the change chip (canon "+18")
                signs[i].color = sign > 0 ? PInk.Hex("1aa89c") : PInk.Pink;
            }

            // the selected part: one plain line, then the one button
            var sel = Parts.Get(selected);
            Chips.text = StatLine(a, b);
            RefreshDetail(sel);
            line.text = PartLine(sel, slot);
            bool owned = selected == null || c.Owns(selected), fitted = c.FittedIn(slot) == selected;
            bool refit = c.CanRefit();   // mid-op the garage is read only (Foundry rule, kr0 2026-11-18): grey the refit controls and say why
            action.interactable = refit && !fitted && (owned || c.CanBuy(selected));   // GDD-D222 (4): FIT, or BUY · n when the bank covers it
            HlUi.SetText(action, ActionLabel(c, slot, selected));
            action.GetComponent<Image>().color = ActionColour(fitted, action.interactable);   // r4: only what you can press is pink
            StyleAction(action, StateOnly(fitted));   // game-feel GF-7: FITTED and EMPTY SLOT are a state, drawn outline-only
            if (keyLine != null && Current == Tab.Parts) keyLine.text = PartsKeys(PlayerWords.GarageKeys, ActionLabel(c, slot, selected), action.interactable);
            int up = selected != null ? c.UpgradePrice(selected) : 0; var o = c.Owned(selected ?? "");
            bool canUp = sel != null && sel.IsWeapon && owned && o != null;
            upgrade.gameObject.SetActive(canUp);
            if (canUp)
            {
                upgrade.interactable = refit && o.Mk < 3 && s.Bank >= up;
                HlUi.SetText(upgrade, UpgradeLabel(o.Mk, up, s.Bank));   // QA U4: a verb, the same words as the POWERS holo
                upgrade.GetComponent<Image>().color = upgrade.interactable ? PInk.Pink : ActionGrey;   // r4 pass 2: pink when it can be pressed
                upgrade.GetComponentInChildren<Text>().color = upgrade.interactable ? Color.white : HlUi.Paper;
            }
            int rep = c.RepairAllPrice();
            repair.gameObject.SetActive(rep > 0);
            repair.interactable = refit && rep > 0 && s.Bank > 0;
            msgLocked = !refit;   // QA 2026-12-07 Q5: mid-op the dead FIT, UPGRADE and REPAIR give way to the reason, in their place
            if (!refit) { action.gameObject.SetActive(false); upgrade.gameObject.SetActive(false); repair.gameObject.SetActive(false); }
            else action.gameObject.SetActive(true);
            if (!refit) { msg.text = Campaign.RefitRefused; msg.color = PInk.Pink; msg.fontSize = MinText; FitMsg(); }   // QA U4: the long refusal wraps inside its pill
            else if (msgBack != null && msgBack.rectTransform.anchoredPosition != MsgPos) FitMsg();   // the op ended: back on the name's row
            HlUi.SetText(repair, $"Repair · {rep}");
            ShowHand();
            bank.text = PlayerWords.ScrapChip(s.Bank);
            if (copied && game.ResumeCode() != HlGame.LastCopied) ResetCode();   // a buy, fit or upgrade changed the code: copy it again (S3 review S2)
            bool first = s.Bank == 0 && s.Records.Extracts == 0;
            hint.text = "";   // feedback e7c09bdd (kr0 asked twice, U1 2026-11-22): no first-visit tip bar; the top centre stays free for real announcements
            hintBack.gameObject.SetActive(hint.text.Length > 0);
            if (first && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(drop.gameObject);
            AfterRefresh?.Invoke();   // GDD-D181: the opening's garage beats restyle DROP IN, the mech and the tabs after every refresh
        }

        /// GDD-D181: runs at the end of every Refresh (OpeningFlow's garage beats hang on it).
        public event Action AfterRefresh;

        public const string BandwidthLine = "Bandwidth fills as you hit enemies and a cast spends it. A higher Mk costs less.";

        /// The range chip on an arm-R card: "30 m", and weak = true (shown red, "weak vs drones") when the gun reaches less than a drone's firing range. Null for other slots.
        public static (string text, bool weak)? RangeChip(PartDef p)
        {
            if (p == null || p.Slot != Slot.ArmR) return null;
            float m = p.Gun == GunKind.Shotgun ? HlTune.ShotgunRange : p.Gun == GunKind.Rail ? HlTune.RailRange : HlTune.GunRange;
            bool weak = m < HlTune.DroneRange;
            return ($"{m:0} m" + (weak ? " · weak vs drones" : ""), weak);
        }

        /// GDD-D222 (4): what Spooky J's list shows for a slot: Empty first for a slot with no starter part, then the parts the pilot owns and
        /// every part for sale (a price above 0; starter and crate-only parts are never sold), in table order.
        public static List<PartDef> ListParts(Campaign c, Slot s)
        {
            var l = new List<PartDef>();
            foreach (var p in SlotParts(s)) if (p == null || c.Owns(p.Id) || ForSale(p)) l.Add(p);
            return l;
        }
        /// A part Spooky J sells (it has a garage price).
        public static bool ForSale(PartDef p) => p != null && p.Cost > 0;

        // The slot's parts in list order: Empty first for a slot with no starter, then the parts.
        public static List<PartDef> SlotParts(Slot s)
        {
            var l = new List<PartDef>();
            if (Parts.Starter[(int)s] == null) l.Add(null);
            foreach (var p in Parts.All) if (p.Slot == s) l.Add(p);
            return l;
        }

        public static float Value(MechStats s, StatBar b) => b == StatBar.Power ? s.Power : b == StatBar.Armour ? s.Armor : b == StatBar.Speed ? s.Speed : b == StatBar.Weight ? s.Weight : s.Heat;
        public static bool HigherIsBetter(StatBar b) => b != StatBar.Weight && b != StatBar.Heat;
        // +1 the selected part makes this bar better, -1 worse, 0 no change.
        public static int Change(float now, float after, bool higherIsBetter) => Mathf.Abs(after - now) < 0.5f ? 0 : (after > now) == higherIsBetter ? 1 : -1;

        // "+10 POWER  +18 WEIGHT": the two stats without a bar, shown only when the selected part changes them.
        public static string ChipText(MechStats now, MechStats after)
        {
            float dp = after.Power - now.Power, dw = after.Weight - now.Weight;
            string s = "";
            if (Mathf.Abs(dp) >= 0.5f) s += $"{(dp > 0 ? "+" : "")}{dp:0} POWER";
            if (Mathf.Abs(dw) >= 0.5f) s += (s.Length > 0 ? "   " : "") + $"{(dw > 0 ? "+" : "")}{dw:0} WEIGHT";
            return s;
        }

        /// GDD-D184 (5): the two stats without a bar, always shown with the mech's real value with the selected part fitted, and the change
        /// versus the fitted part when there is one: "POWER 115 +15   WEIGHT 60 -14". (Deep playtest 2026-11-23: the bars read 100 for every
        /// starter part, since only weight changes there, and the change line was blank.)
        public static string StatLine(MechStats now, MechStats after)
        {
            string One(string name, float a, float b)
            {
                float d = b - a; string t = $"{name} {b:0}";
                return Mathf.Abs(d) >= 0.5f ? t + $" {(d > 0 ? "+" : "")}{d:0}" : t;
            }
            return One("POWER", now.Power, after.Power) + "   " + One("WEIGHT", now.Weight, after.Weight);
        }

        // The one button says what it does: FITTED, FIT, or BUY · n (NEED n MORE when the bank is short) for a part not owned (GDD-D222 (4)).
        /// The action button's colour (r4, new-player critic: FITTED, NEED MORE and BUY all read as the same pink): pink when it can be
        /// pressed, the crew's teal when the part is already on, grey when it cannot be bought yet.
        public static Color ActionColour(bool fitted, bool canPress) => canPress ? PInk.Pink : fitted ? HlUi.Done : ActionGrey;
        public static readonly Color ActionGrey = PInk.Hex("5b5f6e");

        /// Game-feel GF-7 (2026-11-21 sign-off build): FITTED and EMPTY SLOT say a state, not a press: the button is drawn outline-only.
        public static bool StateOnly(bool fitted) => fitted;
        static void StyleAction(Button b, bool stateOnly)
        {
            var img = b.GetComponent<Image>(); img.sprite = stateOnly ? HlUi.Border : HlUi.Panel;
            var t = b.GetComponentInChildren<Text>(); if (t != null) t.color = stateOnly ? HlUi.Done : Color.white;
        }

        /// GF-7: the PARTS key line follows the action button: ENTER FIT, ENTER BUY, or no Enter segment when the button cannot be pressed.
        public static string PartsKeys(string keys, string action, bool pressable)
        {
            const string sep = "   ·   ";
            var parts = new List<string>(keys.Split(new[] { sep }, StringSplitOptions.None));
            int at = parts.FindIndex(p => p.StartsWith("ENTER", StringComparison.Ordinal));
            if (at < 0) return keys;
            if (!pressable) parts.RemoveAt(at);
            else if (action != null && action.StartsWith("BUY", StringComparison.Ordinal)) parts[at] = "ENTER  BUY";
            return string.Join(sep, parts);
        }

        public static string ActionLabel(Campaign c, Slot slot, string id)
        {
            if (c.FittedIn(slot) == id) return id == null ? PlayerWords.EmptySlot : PlayerWords.Fitted;   // r4 pass 2: an empty slot is not "FITTED"
            if (id == null || c.Owns(id)) return PlayerWords.Fit;
            var p = Parts.Get(id); if (!ForSale(p)) return PlayerWords.Locked;
            int price = Parts.Price(p, c.Rules);
            return c.Save.Bank >= price ? PlayerWords.BuyFor(price) : PlayerWords.NeedMore(price - c.Save.Bank);
        }

        // ---- the Netsight powers (the holo)

        /// A click on a power row (kr0 2026-11-23, 3fcfcd51: pick a slot on the left, then a power on the right, like the garage's slots and
        /// parts): the power goes into the picked slot (Campaign.SetHand swaps it if it sits in another, so the hand never repeats) and the
        /// slot stays picked. Trace is only selected (it is always on R). Then UPGRADE works on the selected one.
        void PickPower(int power)
        {
            var c = game.Campaign; var save = c.Save; netSel = power; netMsg.text = "";
            if (power == NetsightRules.Supply) SeenNew(CampaignSave.NewSupply);
            {
                if (!Loadout.HandValid(save.Hand)) save.Hand = Loadout.MigrateHand(save.Hand);
                int to = Mathf.Clamp(handSlot, 0, Mathf.Max(0, save.HandOpen - 1));
                int at = Array.IndexOf(save.Hand, (byte)power);
                if (!c.NetUnlocked(power)) netMsg.text = $"Locked: {ItemInfo.CrateGives}";
                else if (at >= 0 && at != to && at < save.HandOpen) netMsg.text = $"Already in slot {at + 1}";   // kr0 2026-12-01 (b811d079): a slotted power is not offered to another slot
                else
                {
                    if (to == 2) SeenNew(CampaignSave.NewSlot3);
                    string err = c.SetHand(to, power);
                    if (err == null) { handSlot = slotSel = NextEmptySlot(save.Hand, save.HandOpen, to); game.Save(save); } else netMsg.text = err;   // kr0 2026-12-03: on to the next empty slot
                }
            }
            ShowHand();
        }

        /// kr0 2026-12-03: after a power goes into slot <paramref name="filled"/>, the pick moves on to the next empty open slot (after it, wrapping);
        /// with none empty it stays on the slot just filled.
        public static int NextEmptySlot(byte[] hand, int open, int filled)
        {
            for (int d = 1; d < open; d++) { int k = (filled + d) % open; if (hand[k] == 0) return k; }
            return filled;
        }

        /// A click on a slot tile on the left: slots 1 to 3 become the one the next power goes into (and select the power in it); R selects Trace.
        /// A third slot not yet open says where it comes from.
        void PickPowerSlot(int k)
        {
            var c = game.Campaign; var save = c.Save; netMsg.text = "";
            if (k == PowerSlotCount - 1) { slotSel = k; netSel = NetsightRules.Ping; }
            else if (k >= save.HandOpen) netMsg.text = $"Locked: {ItemInfo.CrateGives}";
            else
            {
                if (!Loadout.HandValid(save.Hand)) save.Hand = Loadout.MigrateHand(save.Hand);
                slotSel = k; handSlot = k; int p = save.Hand[k]; if (p != 0) netSel = p;
                if (k == 2) SeenNew(CampaignSave.NewSlot3);
            }
            ShowHand();
        }

        public void RefreshHand() => ShowHand();   // tests read the holo's text

        void SeenNew(string id) { if (SalvageRules.IsNew(game.Campaign.Save, id)) { SalvageRules.MarkSeen(game.Campaign.Save, id); game.Save(game.Campaign.Save); } }

        void UpgradeNet() { Done(game.Campaign.UpgradeNet(netSel), false); }

        static string CostText(Power p, int mk, bool uplink) => mk >= 3 ? $"{Bandwidth.Cost(p, mk, uplink):0} Bandwidth" : $"Mk {Roman(mk + 1)}: {Bandwidth.Cost(p, mk, uplink):0} > {Bandwidth.Cost(p, mk + 1, uplink):0} Bandwidth";   // the fitted Uplink antenna cuts every cost

        /// A power card's key cap: the slot it sits in (1, 2, 3), R for Trace, none when unslotted or locked.
        public static string KeyFor(int power, byte[] hand, int handOpen)
        {
            if (power == NetsightRules.Ping) return "R";
            int at = hand != null ? Array.IndexOf(hand, (byte)power) : -1;
            return at >= 0 && at < handOpen ? (at + 1).ToString() : "";
        }

        /// A power card's line: "Mk II · 34" (Bandwidth.Cost at its Mk, the Uplink antenna counted), "ALWAYS ON · 20" for Trace, and
        /// FROM A SALVAGE CRATE for a locked Supply (NC-7).
        public static string SubFor(int power, bool unlocked, int mk, bool uplink)
        {
            if (power == NetsightRules.Ping) return PlayerWords.TraceSub(Mathf.RoundToInt(Bandwidth.Cost((Power)power, mk, uplink)));
            if (!unlocked) return PlayerWords.SupplyLocked;
            return PlayerWords.PowerSub(mk, Mathf.RoundToInt(Bandwidth.Cost((Power)power, mk, uplink)));
        }

        void ShowHand()
        {
            var c = game.Campaign; var save = c.Save;
            var hand = save.Hand; if (!Loadout.HandValid(hand)) { save.Hand = Loadout.MigrateHand(hand); hand = save.Hand; }
            bool uplink = c.FittedIn(Slot.Shoulder) == "uplink";
            for (int i = 0; i < powerCards.Length; i++)
            {
                int id = NetCards[i]; int mk = c.NetMkOf(id); bool unlocked = c.NetUnlocked(id);
                string key = KeyFor(id, hand, save.HandOpen); bool slotted = key.Length > 0;
                cardEq[i].gameObject.SetActive(slotted);   // kr0 2026-12-03: a power already in a slot says EQUIPPED
                bool isNew = id == NetsightRules.Supply && SalvageRules.IsNew(save, CampaignSave.NewSupply);
                cardKey[i].text = key; cardCap[i].gameObject.SetActive(false);
                cardName[i].text = NetsightView.Name((Power)id).ToUpperInvariant() + (isNew ? $" {Brand.PinkTag}NEW</color>" : "");
                int at = Array.IndexOf(hand, (byte)id); bool elsewhere = at >= 0 && at < save.HandOpen && at != slotSel;   // b811d079: in another slot, greyed
                cardName[i].color = unlocked && !elsewhere ? Color.white : PInk.Hex("8aa6ad");
                cardSub[i].text = SubFor(id, unlocked, mk, uplink);   // the key cap already says which slot holds it
                cardRim[i].color = id == netSel ? Color.white : slotted ? PInk.Pink : unlocked ? HoloRim : PInk.Hex("4f7d86");
            }
            for (int k = 0; k < PowerSlotCount; k++)   // the left panel's slot tiles
            {
                bool r = k == PowerSlotCount - 1, open = r || k < save.HandOpen; int p = r ? NetsightRules.Ping : open ? hand[k] : 0;
                slotName[k].text = r ? "TRACE" : !open ? "LOCKED" : p == 0 ? "EMPTY" : NetsightView.Name((Power)p);
                bool isNewSlot = k == 2 && open && SalvageRules.IsNew(save, CampaignSave.NewSlot3);
                if (isNewSlot) slotName[k].text += $" {Brand.PinkTag}NEW</color>";
                slotSub[k].text = r ? SubFor(p, true, c.NetMkOf(p), uplink) : !open ? PlayerWords.SupplyLocked : p == 0 ? "PICK A POWER" : SubFor(p, c.NetUnlocked(p), c.NetMkOf(p), uplink);
                slotName[k].color = open ? Color.white : PInk.Hex("8aa6ad");
                slotCap[k].color = open ? Color.white : PInk.Hex("8aa6ad");
                bool on = k == slotSel;
                slotRim[k].color = on ? PInk.Pink : open ? HoloRim : PInk.Hex("4f7d86");
                slotTiles[k].GetComponent<Image>().color = on ? TilePicked : TermPanel;
            }
            int price = c.NetUpgradePrice(netSel); int nmk = c.NetMkOf(netSel);
            handHint.text = PlayerWords.PowersHoloHint(save.HandOpen) + (SalvageRules.IsNew(save, CampaignSave.NewSlot3) ? $"  {Brand.PinkTag}<b>NEW</b></color> third slot" : "");
            string selName = netSel == NetsightRules.Ping ? PlayerWords.TraceCaps : NetsightView.Name((Power)netSel);
            bool selUnlocked = netSel == NetsightRules.Ping || c.NetUnlocked(netSel);
            costLine.text = selUnlocked ? $"<b>{selName}</b>  {CostText((Power)netSel, nmk, uplink)}" : $"<b>{selName}</b>  LOCKED: {ItemInfo.CrateGives}";
            netUpgrade.gameObject.SetActive(selUnlocked && NetsightRules.Upgradable(netSel));
            netUpgrade.interactable = c.CanRefit() && selUnlocked && nmk < 3 && save.Bank >= price;
            if (!c.CanRefit()) netMsg.text = Campaign.RefitRefused;
            HlUi.SetText(netUpgrade, UpgradeLabel(nmk, price, save.Bank));
            netUpgrade.image.color = nmk < 3 && save.Bank >= price ? PInk.Pink : HlUi.Dark;   // pink only when it can be bought
        }

        /// The powers holo's upgrade button: MK III (MAX), UPGRADE · 35, or NEED n MORE when the bank is short (release pass: it read as a live
        /// pink button at 0 scrap).
        public static string UpgradeLabel(int mk, int price, int bank) => mk >= 3 ? "MK III (MAX)" : bank < price ? PlayerWords.NeedMore(price - bank) : $"UPGRADE · {price}";

        // ---- the part cards

        static readonly Dictionary<string, Sprite> art = new Dictionary<string, Sprite>();

        /// The art box on a card, width over height: the card art is cropped to it so the part fills the box (garage round 3: the whole
        /// 3:4 card shrank the part to a thumbnail). Full width, a band round the part (55% up the card), the corner frame cut off.
        public static float CardBoxAspect => DetailArtW / DetailArtH;   // the detail block's art box (the tiles share the crop)
        public const float CardCropCentre = 0.53f, CardCropShare = 0.5f;
        public static Rect CardCrop(int w, int h)
        {
            float ch = Mathf.Min(h, Mathf.Max(w / CardBoxAspect, h * CardCropShare));   // a band, not the box's exact shape: the parts run corner to corner
            float y = Mathf.Clamp(h * CardCropCentre - ch / 2f, 0f, h - ch);
            return new Rect(0f, y, w, ch);
        }

        static readonly Dictionary<string, Sprite> itemArt = new Dictionary<string, Sprite>();
        /// The share of the card art (from its foot) the item sits over: the top of the card, above the small frame silhouette in its corner.
        public const float ItemFoot = 0.25f, ItemTop = 0.98f;
        /// The card art cut to the item (its corner silhouette and margin left out), square-ish, for the big art on the r3 part cards; null for a part with no art.
        public static Sprite CardArtItem(string id)
        {
            if (id == null) return null;
            if (itemArt.TryGetValue(id, out var s) && s != null) return s;
            var tex = Resources.Load<Texture2D>("HlItemCards/" + id);
            if (tex != null) s = Sprite.Create(tex, new Rect(0f, tex.height * ItemFoot, tex.width, tex.height * (ItemTop - ItemFoot)), new Vector2(0.5f, 0.5f), 100f);
            itemArt[id] = s;
            return s;
        }

        static Sprite shade;
        /// A vertical fade, opaque at its top and clear at its foot (turn it over for the foot of a card).
        public static Sprite Shade
        {
            get
            {
                if (shade != null) return shade;
                const int w = 4, h = 32; var px = new Color32[w * h];
                for (int y = 0; y < h; y++)   // solid over its outer 55%
                {
                    byte a = (byte)(255f * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(y / (h - 1f) / 0.45f)));
                    for (int x = 0; x < w; x++) px[y * w + x] = new Color32(255, 255, 255, a);
                }
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false, true) { name = "card shade", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                tex.SetPixels32(px); tex.Apply(false, false);
                return shade = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            }
        }

        // The part's card art (ASSET-034, Resources/HlItemCards/<id>), or null for a part with no card yet (ASSET-043 is a spec).
        public static Sprite CardArt(string id)
        {
            if (id == null) return null;
            if (art.TryGetValue(id, out var s) && s != null) return s;   // a sprite whose texture Unity unloaded (a scene change) is loaded again
            var tex = Resources.Load<Texture2D>("HlItemCards/" + id);
            s = tex != null ? Sprite.Create(tex, CardCrop(tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f) : null;
            art[id] = s;
            return s;
        }

        /// A card's corner word: FITTED, NEW (a crate item not looked at yet), OWNED, or the price (pink when the bank covers it).
        public static string CardState(Campaign c, Slot slot, PartDef p)
        {
            string id = p?.Id; bool owned = p == null || c.Owns(id);
            if (p == null) return "";   // the empty tile: no FITTED, price or OWNED pill (kr0 2026-11-21)
            if (c.FittedIn(slot) == id) return PlayerWords.Fitted;
            if (owned && p != null && SalvageRules.IsNew(c.Save, p.Id)) return $"{Brand.PinkTag}<b>NEW</b></color>";
            if (owned) return PlayerWords.Owned;
            int price = Parts.Price(p, c.Rules);
            return c.Save.Bank >= price ? $"{Brand.PinkTag}{price}</color>" : price.ToString();
        }

        // One card's parts that change on a click (the rest is built once per slot).
        sealed class CardView { public string Id; public Image Back, Face, WornChip, Art, Edge, StatePill; public Text State, Mk, Worn; public Outline PickRim; }

        /// The rarity mark's colour: grey, blue, purple.
        public static Color RarityColour(Rarity r) => r == Rarity.Epic ? HlUi.Epic : r == Rarity.Rare ? HlUi.Rare : PInk.Hex("8a8698");
        /// "Mk II" on an owned weapon's card, else "".
        public static string MkText(Campaign c, PartDef p) { var o = p != null && p.IsWeapon ? c.Owned(p.Id) : null; return o != null ? PlayerWords.MkTag(o.Mk) : ""; }
        /// How worn an owned part is, in whole percent (0 for a part the repair would not charge: unowned, a starter, or unworn).
        public static int WearPct(Campaign c, string id)
        {
            if (id == null || c.RepairPrice(id) <= 0) return 0;
            var o = c.Owned(id); return o == null ? 0 : Mathf.Clamp(Mathf.CeilToInt(o.Wear * 100f - 0.001f), 1, 100);
        }
        /// True when the slot holds an owned crate part the player has not looked at yet (the slot tab's NEW chip).
        public static bool SlotNew(Campaign c, Slot s)
        {
            foreach (var p in Parts.All) if (p.Slot == s && c.Owns(p.Id) && SalvageRules.IsNew(c.Save, p.Id)) return true;
            return false;
        }
        /// The selected card's face (QA U3: the selection must not read like the FITTED card): a pink wash inside the pink rim.
        public static readonly Color FacePlain = PInk.Hex("fbf6ea"), FacePicked = PInk.Hex("ffd9e8");
        /// r3: the picked card's wash over its art: the cream of the art times this is the picked face's pink, so card and art match.
        public static readonly Color ArtPicked = new Color(1f, 0.882f, 0.99f, 1f);
        /// Game-feel GF-3: the extra pink rim round the picked tile (px, on top of its 6 px face inset), its resting scale, and the dim on the other tiles' art.
        public const float PickedRim = 4f, PickedScale = 1.03f;
        public static readonly Color ArtDimmed = new Color(0.68f, 0.68f, 0.72f, 1f);

        Button Row(PartDef p, int i)
        {
            string id = p?.Id;
            var b = HlUi.Button(listContent, "", Vector2.zero, new Vector2(CardW, CardH), Color.white, () => PickRow(id), 26, false);
            b.name = "Row " + (id ?? "empty");
            var rt = (RectTransform)b.transform; rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f); rt.pivot = new Vector2(0.5f, 1f); rt.anchoredPosition = GridPos(i);
            b.GetComponentInChildren<Text>().text = "";
            // kr0 2026-11-21 picked layout A (desk q-garage-panel-layout): a picture tile. The item's whole picture fills the tile above a dark
            // name strip (the name, the rarity chip); the state (price, OWNED, NEW, FITTED) on a dark pill in the top right corner, Mk and
            // WORN top left. CardPad clear of the ink edge.
            float fw = CardW - 12, fh = CardH - 12, top = fh / 2 - CardPad, left = -fw / 2 + CardPad, right = fw / 2 - CardPad;
            var face = HlUi.Img(b.transform, "Face", HlUi.Panel, FacePlain, Vector2.zero, new Vector2(fw, fh), Mid);
            face.gameObject.AddComponent<RectMask2D>();
            var cardArt = CardArtItem(id);
            Image pic;
            if (cardArt != null)
            {
                float ah = fh - TileStrip - 6f, aw = Mathf.Min(fw - 8f, ah * cardArt.rect.width / Mathf.Max(1f, cardArt.rect.height));
                pic = HlUi.Img(face.rectTransform, "Art", cardArt, Color.white, new Vector2(0f, TileStrip / 2f + 2f), new Vector2(aw, ah), Mid);
                pic.preserveAspect = true;
            }
            else { pic = HlUi.Img(face.rectTransform, "Hatch", HlUi.Hatch, Color.white, Vector2.zero, new Vector2(fw, fh), Mid); pic.type = Image.Type.Tiled; }   // a part with no card art yet
            pic.raycastTarget = false;
            var strip = HlUi.Img(face.rectTransform, "Strip", null, new Color(TermPanel.r, TermPanel.g, TermPanel.b, 1f), new Vector2(0f, -fh / 2 + TileStrip / 2f), new Vector2(fw, TileStrip), Mid); strip.raycastTarget = false;
            float stripY = -fh / 2 + TileStrip / 2f + 4f;
            var statePill = HlUi.Img(face.rectTransform, "StatePill", HlUi.Panel, new Color(TermPanel.r, TermPanel.g, TermPanel.b, 1f), new Vector2(right - 52, top - 15), new Vector2(108, 30), Mid);
            statePill.raycastTarget = false;
            var v = new CardView { Id = id, Back = b.GetComponent<Image>(), Face = face, Art = cardArt != null ? pic : null, StatePill = statePill };
            float nameW = fw - 2 * CardPad;   // the whole strip: the rarity chip sits top left
            var t = HlUi.Label(face.rectTransform, p == null ? "EMPTY" : p.Name.ToUpperInvariant(), CardName, HlUi.Paper, new Vector2(0f, stripY), new Vector2(nameW, 28), TextAnchor.MiddleLeft, true);
            t.name = "Name"; t.horizontalOverflow = HorizontalWrapMode.Overflow;
            float pw = t.preferredWidth; if (pw > nameW) t.fontSize = Mathf.Max(16, Mathf.FloorToInt(CardName * nameW / pw));   // a long name steps down to fit one line
            v.State = HlUi.Label(face.rectTransform, "", CardStateSize, HlUi.Paper, new Vector2(right - 52, top - 15), new Vector2(100, 30), TextAnchor.MiddleCenter, true);
            v.State.name = "State";
            if (p != null)
            {
                HlUi.Img(face.rectTransform, "RarityChip", HlUi.Panel, RarityColour(p.Rarity), new Vector2(left + 41, top - 15), new Vector2(82, 26), Mid);
                var rw = HlUi.Label(face.rectTransform, PlayerWords.RarityWord(p.Rarity), MinText, Color.white, new Vector2(left + 41, top - 15), new Vector2(80, 26), TextAnchor.MiddleCenter, true, 1.5f);
                rw.name = "Rarity"; rw.horizontalOverflow = HorizontalWrapMode.Overflow;
            }
            v.Mk = HlUi.Label(face.rectTransform, "", MinText, HlUi.Ink0, new Vector2(left + 26, top - 46), new Vector2(52, 28), TextAnchor.MiddleCenter, true);
            v.Mk.name = "Mk";
            v.WornChip = HlUi.Img(face.rectTransform, "WornChip", HlUi.Panel, PInk.Pink, new Vector2(right - 58, top - 46), new Vector2(116, 26), Mid);
            v.Worn = HlUi.Label(face.rectTransform, "", MinText, Color.white, new Vector2(right - 58, top - 46), new Vector2(112, 28), TextAnchor.MiddleCenter, true, 1.5f);
            v.Worn.name = "Worn"; v.Worn.horizontalOverflow = HorizontalWrapMode.Overflow;
            views.Add(v);
            return b;
        }

        // The words and colours a click can change: the selection, the state, Mk and wear.
        void UpdateCard(CardView v, PartDef p)
        {
            var c = game.Campaign; bool picked = selected == v.Id;
            v.Back.color = picked ? PInk.Pink : Color.white;
            v.Face.color = picked ? FacePicked : FacePlain;
            if (v.Art != null) v.Art.color = picked ? ArtPicked : ArtDimmed;   // r3: the wash runs over the art too; GF-3: the others' art dims
            // game-feel GF-3: the picked card outshouts the CTA: a thicker pink rim (an outline PickedRim px round the tile) and the tile at 1.03, on top
            if (v.PickRim == null) { v.PickRim = v.Back.gameObject.AddComponent<Outline>(); v.PickRim.useGraphicAlpha = false; }
            v.PickRim.effectColor = PInk.Pink; v.PickRim.effectDistance = new Vector2(PickedRim, -PickedRim); v.PickRim.enabled = picked;
            v.Back.transform.localScale = Vector3.one * (picked ? PickedScale : 1f);
            if (picked) v.Back.transform.SetAsLastSibling();
            if (v.Edge != null) v.Edge.color = picked ? FacePicked : FacePlain;
            v.State.text = CardState(c, slot, p);
            v.State.color = c.FittedIn(slot) == v.Id ? HlUi.Done : HlUi.Paper;   // FITTED in the crew's teal: what is on the mech, not what is picked
            v.StatePill.gameObject.SetActive(v.State.text.Length > 0);
            v.Mk.text = MkText(c, p);
            int w = WearPct(c, v.Id);
            v.Worn.text = w > 0 ? PlayerWords.WornTag(w) : "";
            v.Worn.gameObject.SetActive(w > 0); v.WornChip.gameObject.SetActive(w > 0);
        }

        // ---- the scroll arrows and keys

        /// Which arrows show: only when the cards overflow the list, and not at the end the list already sits at (pos 0 is the top).
        /// How many grid rows `cards` tiles take.
        public static int GridRows(int cards) => (cards + GridCols - 1) / GridCols;
        /// Where tile i sits in the grid (its top centre in the list, from the list's top).
        public static Vector2 GridPos(int i) => new Vector2((i % GridCols == 0 ? -1f : 1f) * (CardW + GridGap) / 2f, -4f - (i / GridCols) * CardStep);

        public static (bool left, bool right) Arrows(int cards, float pos)
        {
            bool over = GridRows(cards) * CardStep + 4 > ListH + 1f;
            return (over && pos > 0.01f, over && pos < 0.99f);
        }

        // the list's place from its top, 0..1 (ScrollRect's vertical position runs the other way)
        float ListPos { get => 1f - list.verticalNormalizedPosition; set => list.verticalNormalizedPosition = 1f - Mathf.Clamp01(value); }

        void ShowArrows()
        {
            var a = Arrows(views.Count, ListPos);
            scrollSlider.gameObject.SetActive(a.left || a.right);
        }

        void ScrollBy(int dir)
        {
            float over = GridRows(views.Count) * CardStep + 4 - ListH; if (over <= 1f) return;
            ListPos = ListPos + dir * CardStep / over;
            ShowArrows();
        }

        // Keeps a card that took the keyboard focus inside the list's window.
        void ScrollTo(int i)
        {
            float over = GridRows(views.Count) * CardStep + 4 - ListH; if (over <= 1f) return;
            float y0 = 4 + (i / GridCols) * CardStep, y1 = y0 + CardH, at = ListPos * over;
            if (y0 < at) ListPos = y0 / over;
            else if (y1 > at + ListH) ListPos = (y1 - ListH) / over;
            ShowArrows();
        }

        /// The crew tab a key opens: 1 and 2 pick one, Q and E step left and right (wrapping); null when no tab key was pressed.
        public static Tab? KeyTab(Tab current, bool q, bool e, int digit)
        {
            if (digit >= 1 && digit <= TabCount) return (Tab)(digit - 1);
            if (q) return (Tab)(((int)current + TabCount - 1) % TabCount);
            if (e) return (Tab)(((int)current + 1) % TabCount);
            return null;
        }

        /// The garage reads its keys only on its own screen, with no Settings or feedback card over it (a note's Q/E/WASD/Enter never
        /// switches tabs or buys) and no dev console open (letters typed there never switch tabs).
        public static bool ReadsKeys(bool inGarage, bool keysTaken, bool consoleOpen) => inGarage && !keysTaken && !consoleOpen;

        void Update()
        {
            if (game == null || !ReadsKeys(game.Phase == Phase.Garage, game.KeysTaken, HlGame.DevConsoleOpen != null && HlGame.DevConsoleOpen())) return;
            var k = Keyboard.current;
            if (k != null)
            {
                int digit = k.digit1Key.wasPressedThisFrame ? 1 : k.digit2Key.wasPressedThisFrame ? 2 : k.digit3Key.wasPressedThisFrame ? 3 : 0;
                var t = KeyTab(Current, k.qKey.wasPressedThisFrame, k.eKey.wasPressedThisFrame, digit);
                if (t.HasValue && t.Value != Current) OpenTab(t.Value);   // UiFeel.OnTab plays the tab's own cue
                if (Current == Tab.Parts) KeyLoadout(k);
            }
            var es = EventSystem.current; var cur = es != null ? es.currentSelectedGameObject : null;
            if (cur != lastFocus)
            {
                lastFocus = cur;
                for (int i = 0; i < rows.Count; i++) if (rows[i] != null && rows[i].gameObject == cur) { ScrollTo(i); break; }
            }
        }

        /// r4 (expert critic: quick loadouts without menu digging): A and D step the slot, W and S step the part (the frame previews it),
        /// Enter buys or fits it. The keys sit in the key line under the rail.
        void KeyLoadout(Keyboard k)
        {
            int ds = (k.dKey.wasPressedThisFrame ? 1 : 0) - (k.aKey.wasPressedThisFrame ? 1 : 0);
            if (ds != 0) { tabs[((int)slot + ds + 6) % 6].onClick.Invoke(); keyFocus = true; return; }
            if (frameMode) return;   // the frame list has no part cards to step or buy
            int dp = (k.sKey.wasPressedThisFrame ? 1 : 0) - (k.wKey.wasPressedThisFrame ? 1 : 0);
            if (dp != 0 && rows.Count > 0)
            {
                int at = StepPart(ListParts(game.Campaign, slot).ConvertAll(x => x?.Id), selected, dp);
                rows[at].onClick.Invoke(); ScrollTo(at); keyFocus = true;
                return;
            }
            var es = EventSystem.current;
            if ((k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame) && action.interactable && EnterActs(es != null ? es.currentSelectedGameObject : null, rows)) action.onClick.Invoke();
        }

        /// Sign-off pass (2026-11-21): uGUI navigation reads W, A, S and D too, so a loadout key also walked the menu focus (S from DROP IN
        /// to COLLECTION) and Enter then pressed that button instead of buying. A loadout key now parks the focus on the action button
        /// (in LateUpdate, after the EventSystem's own move), where Enter's submit buys or fits once; on a FITTED part it parks on the card.
        bool keyFocus;

        /// Enter buys or fits from the loadout keys only when the focus is on a part card or nowhere; any other focused button (the action
        /// itself, DROP IN, COLLECTION) is pressed by the EventSystem's submit, never twice.
        public static bool EnterActs(GameObject focus, IReadOnlyList<Button> rows)
        {
            if (focus == null) return true;
            for (int i = 0; i < rows.Count; i++) if (rows[i] != null && rows[i].gameObject == focus) return true;
            return false;
        }

        /// The card index W/S lands on from the picked part: one step, wrapping.
        public static int StepPart(List<string> ids, string selected, int dir)
        {
            int n = ids.Count; if (n == 0) return 0;
            int i = ids.IndexOf(selected); if (i < 0) i = dir > 0 ? -1 : 0;
            return ((i + dir) % n + n) % n;
        }

        void Act()
        {
            var c = game.Campaign; var p = Parts.Get(selected);
            if (selected != null && !c.Owns(selected)) { Done(BuyAndFit(c, slot, selected), true, PlayerWords.Bought(p != null ? p.Name : selected)); return; }   // GDD-D222 (4): one press buys and fits
            string err = c.Fit(slot, selected), ok = p == null ? PlayerWords.Emptied(SlotNames[(int)slot]) : PlayerWords.FittedLine(p.Name);
            Done(err, true, ok);
        }

        /// GDD-D222 (4): BUY · n buys the part (Campaign.Buy, full garage price) and fits it in the same press, under the refit rule (between ops
        /// and before an op's first mission; mid-op nothing is spent). It is looked at, so it carries no NEW chip. Null, or why not.
        public static string BuyAndFit(Campaign c, Slot slot, string id)
        {
            if (!c.CanRefit()) return Campaign.RefitRefused;
            var p = Parts.Get(id);
            if (p == null || p.Slot != slot) return "wrong slot";
            string err = c.Buy(id); if (err != null) return err;
            SalvageRules.MarkSeen(c.Save, id);
            return c.Fit(slot, id);
        }

        void Upgrade()
        {
            var c = game.Campaign; string err = c.Upgrade(selected); var o = c.Owned(selected ?? "");
            Done(err, false, o != null ? PlayerWords.Upgraded(o.Mk) : null);
        }

        void Repair()
        {
            var c = game.Campaign; var worn = new List<(OwnedPart o, float w)>();
            foreach (var o in c.Save.Owned) if (c.RepairPrice(o.Id) > 0) worn.Add((o, o.Wear));
            int spent = c.RepairAll();
            var fixedNames = new List<string>(); foreach (var x in worn) if (x.o.Wear < x.w) { var p = Parts.Get(x.o.Id); fixedNames.Add(p != null ? p.Name : x.o.Id); }
            Done(spent > 0 ? null : "not enough scrap to repair", false, PlayerWords.Repaired(fixedNames));
        }

        void Done(string err, bool fit, string ok = null)
        {
            var said = Current == Tab.Powers ? netMsg : msg;   // the line the player can see
            if (said == msg) { msg.color = err == null ? HlUi.Done : PInk.Pink; msg.fontSize = err == null ? DoneText : MinText; }   // BOUGHT and FITTED in the crew's teal and larger (round 4 GF-2), a refusal in pink
            if (err == null) game.Save(game.Campaign.Save);   // a purchase is written at once
            said.text = err ?? ok ?? "";
            if (said == msg) FitMsg();   // game-feel GF-4: a long name (BOUGHT · CRYO-VENT HEATSINK) stays inside its pill; QA U4: a long refusal wraps
            var es = EventSystem.current; bool held = es != null && es.currentSelectedGameObject == action.gameObject;
            keepSaid = true;
            try { Refresh(); } finally { keepSaid = false; }
            if (held && !action.interactable) FocusPick(es);   // FITTED greys the button and uGUI drops its focus: keep it on the card, so a second Enter never falls to DROP IN
            if (err == null && fit) OnFit?.Invoke(slot, selected);
        }

        /// The focus for the loadout keys: the action button while it can be pressed, else the picked card.
        void FocusPick(EventSystem es)
        {
            if (es == null) return;
            if (action.interactable) { es.SetSelectedGameObject(action.gameObject); return; }
            int at = ListParts(game.Campaign, slot).ConvertAll(x => x?.Id).IndexOf(selected);
            if (at >= 0 && at < rows.Count && rows[at] != null) es.SetSelectedGameObject(rows[at].gameObject);
        }

        static string Roman(int n) => PlayerWords.Roman(n);
    }

    /// The bay behind the garage UI: a drag turns the frame on its turntable (GarageMech.Drag), letting go hands it back to the sway.
    public sealed class GarageTurnDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        GarageScreen owner;
        public void Init(GarageScreen s) { owner = s; }
        Garage.GarageMech Mech => HlGame.Instance != null ? HlGame.Instance.GarageMech : null;
        public void OnBeginDrag(PointerEventData e) { }
        public void OnDrag(PointerEventData e)
        {
            var m = Mech; if (m == null) return;
            float scale = owner != null && owner.transform.lossyScale.x > 0f ? owner.transform.lossyScale.x : 1f;   // screen pixels to canvas pixels
            m.Drag(-e.delta.x / scale * Garage.GarageMech.DragDegPerPx);
        }
        public void OnEndDrag(PointerEventData e) { var m = Mech; if (m != null) m.EndDrag(); }
    }

    /// Game-feel GF-5 (2026-11-21 sign-off build): the big pink button's hover. A 1.15 tint times 1.3 clamps to the same pink, so a pointer
    /// over it (or the keyboard focus on it) scales it to 1.03 and draws an ink rim. Views only.
    public sealed class CtaHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        public const float Scale = 1.03f;
        Outline rim; bool over, focus;
        public bool On => over || focus;
        void Awake() => Make();
        void Make()
        {
            if (rim != null) return;
            rim = gameObject.AddComponent<Outline>(); rim.effectColor = HlUi.Ink0; rim.effectDistance = new Vector2(4, -4); rim.enabled = false;
        }
        public void OnPointerEnter(PointerEventData e) { over = true; Apply(); }
        public void OnPointerExit(PointerEventData e) { over = false; Apply(); }
        public void OnSelect(BaseEventData e) { focus = true; Apply(); }
        public void OnDeselect(BaseEventData e) { focus = false; Apply(); }
        void OnDisable() { over = focus = false; Apply(); }
        /// Sets the hover look (tests and captures call it directly).
        public void Set(bool on) { over = on; Apply(); }
        void Apply() { Make(); transform.localScale = Vector3.one * (On ? Scale : 1f); rim.enabled = On; }
    }

    // The six slot icons, drawn once in code as ink pictograms (no texture files): white fill (takes the tint), dark outline.
    public static class SlotIcons
    {
        static readonly Dictionary<Slot, Sprite> cache = new Dictionary<Slot, Sprite>();
        static float Circle(float x, float y, float cx, float cy, float r) => Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r;
        static float Box(float x, float y, float cx, float cy, float hx, float hy)
        {
            float dx = Mathf.Abs(x - cx) - hx, dy = Mathf.Abs(y - cy) - hy;
            return new Vector2(Mathf.Max(dx, 0), Mathf.Max(dy, 0)).magnitude + Mathf.Min(Mathf.Max(dx, dy), 0);
        }
        static float U(float a, float b) => Mathf.Min(a, b);

        public static float Shape(Slot s, float x, float y)
        {
            switch (s)
            {
                case Slot.Core: return U(Mathf.Abs(Circle(x, y, 0, 0, 0.62f)) - 0.14f, Circle(x, y, 0, 0, 0.24f));                       // a ring round a core
                case Slot.ArmR: return U(Box(x, y, 0.1f, 0.12f, 0.78f, 0.13f), U(Box(x, y, -0.42f, -0.1f, 0.2f, 0.3f), Box(x, y, 0.1f, -0.12f, 0.6f, 0.08f)));   // a gun: barrel, grip
                case Slot.ArmL: return U(Box(x, y, -0.25f, 0, 0.45f, 0.32f), Box(x, y, 0.45f, 0, 0.42f, 0.09f));                          // a heavy: housing, spike
                case Slot.Shoulder: return U(Circle(x, y, 0, 0.05f, 0.5f), Box(x, y, 0, -0.45f, 0.62f, 0.16f));                          // a turret on its plate
                case Slot.Legs: return U(Box(x, y, -0.3f, 0.05f, 0.16f, 0.58f), U(Box(x, y, 0.3f, 0.05f, 0.16f, 0.58f), Box(x, y, 0, -0.66f, 0.62f, 0.12f)));   // two legs on feet
                default: return U(Mathf.Abs(Circle(x, y, 0, 0, 0.66f)) - 0.08f, U(Circle(x, y, 0, 0, 0.3f), Box(x, y, 0, 0, 0.7f, 0.06f)));   // a reactor
            }
        }

        public static Sprite For(Slot s)
        {
            if (cache.TryGetValue(s, out var sp) && sp != null) return sp;
            const int size = 64; float aa = 2.2f / size, outline = 0.1f;
            var px = new Color32[size * size];
            for (int j = 0; j < size; j++)
                for (int i = 0; i < size; i++)
                {
                    float x = (i + 0.5f) / size * 2f - 1f, y = (j + 0.5f) / size * 2f - 1f, d = Shape(s, x, y);
                    float inside = Mathf.Clamp01(0.5f - d / aa), edge = Mathf.Clamp01(0.5f - (d - outline) / aa), ink = edge - inside;
                    byte v = (byte)(255 * (1f - ink));
                    px[j * size + i] = new Color32((byte)(v + 20 * ink), (byte)(v + 18 * ink), (byte)(v + 30 * ink), (byte)(255 * Mathf.Max(inside, edge)));
                }
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "slot " + s, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels32(px); tex.Apply(false, false);
            return cache[s] = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }
    }
}
