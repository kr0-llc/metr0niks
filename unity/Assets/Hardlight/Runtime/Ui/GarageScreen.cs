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
    // like the title's diorama. Top row: the scrap chip, three crew tabs (PARTS · SPOOKY J, POWERS · DZ33, NEXT RAID · DAO; the open one
    // pink, PARTS by default) and SAVE CODE; the BACK key cap top right (Esc does the same, after it takes an open tab back to PARTS).
    // PARTS is the bottom shelf: the six slot tabs, part cards (card art, or a hatched card), a detail column (one line, ARMOUR, SPEED and
    // HEAT bars with the change chip, the Power/Weight chips of GDD-D87) and one action button (BUY FROM DAO · 79, FIT, NEED n MORE) with
    // upgrade and repair as small words beside it; DROP IN above the shelf on the right. POWERS is a cyan holo over the bay: Blackout, Decoy,
    // Supply and Trace with their slot keys and costs. NEXT RAID is Dao's contract card with the level, condition, twist and Replay a seed.
    // Garage finish (BOARD.md "Garage finish: plan" (a) and (c), kr0 2026-11-20): the FRAME strip on PARTS (GarageFrames: the Breaker, the
    // Longshot NOT YET AVAILABLE); crew portraits on the tabs; COLLECTION top right; Q and E (or 1 to 3) cycle the tabs; slot icons and a
    // NEW chip on the slot tabs; cards with a 150 px art box, a rarity mark, Mk on owned weapons and WORN n%, updated in place (focus kept);
    // scroll arrows when a slot's cards overflow; BOUGHT, FITTED, UPGRADED and REPAIRED say what happened.
    public sealed class GarageScreen : MonoBehaviour
    {
        // The stat bars, in order (GDD-D87, kr0 2026-11-08: three, not five). Power and Weight stay rules; to show them, add them here.
        public enum StatBar { Power, Armour, Speed, Weight, Heat }
        public static readonly StatBar[] Bars = { StatBar.Armour, StatBar.Speed, StatBar.Heat };
        public enum Tab { Parts, Powers, NextRaid }

        HlGame game;
        Slot slot = Slot.ArmR; string selected;
        readonly List<Button> tabs = new List<Button>(); readonly List<Button> rows = new List<Button>();
        HlUi.Bar[] bars; Text[] signs; Text bank, hint, msg, line, noteName, noteLine, bwLine, noteGoal, notePay, noteLevel, noteCond, seedLabel, codeText, handHint, costLine;
        Button action, upgrade, repair, drop, back, saveCode, counter; Text netMsg, opStatus; Image opStatusBack;
        readonly Button[] crewTabs = new Button[3];
        static readonly int[] NetCards = { NetsightRules.Blackout, NetsightRules.Decoy, NetsightRules.Supply, NetsightRules.Ping };
        readonly Button[] powerCards = new Button[NetCards.Length]; int handSlot, netSel = NetsightRules.Blackout; Button netUpgrade;
        readonly Text[] cardKey = new Text[NetCards.Length], cardName = new Text[NetCards.Length], cardSub = new Text[NetCards.Length];
        readonly Image[] cardRim = new Image[NetCards.Length], cardCap = new Image[NetCards.Length];
        InputField seedField; Image hintBack; RectTransform handPanel, seedPanel, listContent; ScrollRect list; RawImage plate;
        public RectTransform Panel { get; private set; }            // the PARTS shelf (the juicer slides it up on a tab change)
        public RectTransform PowersHolo => handPanel;              // the POWERS holo (the juicer flickers it in)
        public RectTransform Note { get; private set; }             // NEXT RAID: Dao's contract card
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
        public bool SeedOpen => Current == Tab.NextRaid;
        public Text Message => msg;                                // the error line in the detail column
        public Text PowersMessage => netMsg;                       // the holo's error line (review S1)
        public Button NetUpgradeButton => netUpgrade;
        public Button ActionButton => action;
        public Button UpgradeButton => upgrade;
        public Button RepairButton => repair;
        public Button PowerCard(int power) => powerCards[Array.IndexOf(NetCards, power)];
        public string PowerKey(int power) => cardKey[Array.IndexOf(NetCards, power)].text;
        public string PowerSub(int power) => cardSub[Array.IndexOf(NetCards, power)].text;
        public RawImage PlateImage => plate;
        bool copied;                                               // SAVE CODE says COPIED until the code changes (S3 review S2)
        Text devChip;
        GarageFrames frames; Button collection, scrollLeft, scrollRight;
        readonly RawImage[] tabFaces = new RawImage[3];
        readonly Image[] slotNew = new Image[6];
        readonly List<CardView> views = new List<CardView>();
        int rowsSlot = -1; GameObject lastFocus; bool keepSaid;
        /// The FRAME strip (the Breaker, the Longshot teased).
        public GarageFrames Frames => frames;
        /// COLLECTION, top right (GDD-D140: a button on the garage).
        public Button CollectionButton => collection;
        public Button ScrollLeft => scrollLeft;
        public Button ScrollRight => scrollRight;
        /// The crew portrait on a tab (null when the portrait file is missing).
        public RawImage TabFace(Tab t) => tabFaces[(int)t];
        /// The first-visit tip and the status strip (the overlap tests read them).
        public RectTransform HintPanel => hintBack.rectTransform;
        public RectTransform StatusPanel => opStatusBack.rectTransform;
        public RectTransform CounterPanel => (RectTransform)counter.transform;
        /// True when the slot's tab shows the NEW chip.
        public bool SlotNewShown(Slot s) => slotNew[(int)s].gameObject.activeSelf;
        /// How many times the cards were built (a click on a card updates them in place; a new slot rebuilds them).
        public int CardBuilds { get; private set; }
        public Slot CurrentSlot => slot;
        public string Selected => selected;
        /// The crew member behind each tab: Spooky J fits parts, Dz33 installs powers, Dao hands out the contract.
        public static readonly KrewSpeaker[] TabCrew = { KrewSpeaker.SpookyJ, KrewSpeaker.Dz33, KrewSpeaker.Dao };
        /// TDD-D50: the small DEV tag beside SAVE CODE, shown while the campaign carries the dev mark (HlGame.IsDevCampaign).
        public Text DevChip => devChip;
        /// The smallest font size the garage uses (1080p reference): every Text is at least this.
        public const int MinText = 22, DoneText = 26;
        public IReadOnlyList<Button> Rows => rows;
        public Text NoteHead { get; private set; }
        public Text NoteLevel => noteLevel;
        public Text Chips { get; private set; }                    // Power and Weight, only when the selected part changes them (GDD-D87)
        public string NoteName => noteName.text;
        public string NotePay => notePay.text;
        // In co-op the room plays the host's seed at the lobby's level (NetHost.EffectiveLevel), so the shared note reads those; tests set it.
        public Func<(int seed, int level)?> LobbySource;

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
        public const float HoloH = 400f, HoloX = 450f;
        public static readonly Color HoloFill = new Color(0.03f, 0.16f, 0.2f, 0.55f), HoloRim = PInk.Hex("44e0ff");
        static readonly Vector2 Mid = new Vector2(0.5f, 0.5f);
        public const float TopY = 476f;
        public const float CardPad = 12f; public const int CardName = 24, CardStateSize = 26;   // the card's inner margin and its two text sizes (verifier F2)
        const float SW = 1880f, SH = 290f, SY = -390f, CardW = 250f, CardStep = 266f, ListX = -150f, ListW = 1100f, DX = 690f;
        /// A card is 270 tall (the shelf is 290) so its art box is 150 tall: a 3:4 card picture reads at 112 x 150 (garage audit G4).
        public const float CardH = 270f, CardArtH = 150f;
        /// The part's one line (N8): its top 9 px under the shelf's top edge, three lines tall, 500 wide from the list's right edge.
        public const float LineTop = 136f, LineH = 82f, LineW = 500f, LineX = 670f;
        public Text Line => line;
        /// The selected part's one line: its name and verb (or description), or the empty slot.
        public static string PartLine(PartDef sel, Slot slot) => sel == null ? $"<b>Empty</b>: nothing on the {SlotWords[(int)slot]}." : $"<b>{sel.Name}</b>: {(string.IsNullOrEmpty(sel.Verb) ? sel.Desc : sel.Verb)}";

        void Build()
        {
            var root = HlUi.Node(transform, "Garage");
            // the canon plate (behind everything, off unless picked)
            plate = new GameObject("Plate", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            plate.transform.SetParent(root, false); var pr = plate.rectTransform; pr.anchorMin = Vector2.zero; pr.anchorMax = Vector2.one; pr.offsetMin = pr.offsetMax = Vector2.zero;
            plate.raycastTarget = false; plate.gameObject.SetActive(false);
            plate.gameObject.AddComponent<AspectRatioFitter>().aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;   // fills 16:10 and 21:9 without stretching

            // the top row: scrap chip, the crew tabs, SAVE CODE; BACK top right
            var chip = HlUi.Img(root, "Bank", HlUi.Panel, HlUi.Paper, new Vector2(-800, TopY), new Vector2(280, 80), Mid);
            HlUi.Img(chip.rectTransform, "Gear", HlUi.Gear, HlUi.Ink0, new Vector2(-100, 0), new Vector2(44, 44), Mid);
            bank = HlUi.Label(chip.rectTransform, "", 44, HlUi.Ink0, new Vector2(30, 0), new Vector2(200, 72), TextAnchor.MiddleCenter, true);
            bank.horizontalOverflow = HorizontalWrapMode.Overflow;   // a six-digit bank never wraps
            // Dao's counter opens the city map once First Light is taken (slice 6b); a one-line status says where the campaign stands
            counter = HlUi.Button(root, "Opens after First Light", new Vector2(-740, 405), new Vector2(330, 48), HlUi.Paper, () => { if (game != null && CounterOpen(game.Campaign)) game.ShowCityMap(); }, MinText, false);
            counter.name = "Counter";   // QA B8: not the label it was built with (the label changes)
            // the one-line status on an ink strip, so it reads over the painted wall (release pass: it lay over the HACK THE PLANET tag)
            opStatusBack = HlUi.Img(root, "StatusBack", HlUi.Panel, new Color(0.08f, 0.07f, 0.12f, 0.78f), new Vector2(-700, 358), new Vector2(520, 40), Mid);
            opStatus = HlUi.Label(root, "", MinText, HlUi.Paper, new Vector2(-700, 358), new Vector2(520, 36), TextAnchor.MiddleCenter, false, 1.5f);
            string[] tabWords = { PlayerWords.TabParts, PlayerWords.TabPowers, PlayerWords.TabNextRaid };
            for (int i = 0; i < 3; i++)
            {
                int ti = i;
                crewTabs[i] = HlUi.Button(root, tabWords[i], new Vector2(-480 + i * 320, TopY), new Vector2(300, 76), TabDark, () => OpenTab((Tab)ti), 34);
                crewTabs[i].name = "Tab " + tabWords[i];
                var tex = Krew.Portrait(TabCrew[i]);   // the comms portrait of the crew member behind the tab (audit G3)
                if (tex != null)
                {
                    var face = new GameObject("Face", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
                    face.transform.SetParent(crewTabs[i].transform, false);
                    var fr = face.rectTransform; fr.anchorMin = fr.anchorMax = fr.pivot = Mid; fr.anchoredPosition = new Vector2(-112, 0); fr.sizeDelta = new Vector2(60, 60);
                    face.texture = tex; face.raycastTarget = false; tabFaces[i] = face;
                    var tw = crewTabs[i].GetComponentInChildren<Text>();
                    tw.fontSize = 28; tw.horizontalOverflow = HorizontalWrapMode.Overflow;
                    tw.rectTransform.anchoredPosition = new Vector2(32, 0); tw.rectTransform.sizeDelta = new Vector2(212, 68);
                }
            }
            saveCode = HlUi.Button(root, PlayerWords.SaveCodeCaps, new Vector2(470, TopY), new Vector2(260, 76), TabDark, CopyCode, 34);
            saveCode.name = "SaveCode";
            codeText = HlUi.Label(root, "", MinText, HlUi.Paper, new Vector2(470, TopY - 58), new Vector2(360, 30), TextAnchor.MiddleCenter, false, 1.5f);
            devChip = HlUi.Label(root, "DEV", 34, PInk.Pink, new Vector2(700, TopY), new Vector2(120, 60), TextAnchor.MiddleCenter, true, 2f);   // TDD-D50: a dev campaign
            devChip.name = "DevChip"; devChip.gameObject.SetActive(false);
            back = HlUi.Button(root, "BACK", new Vector2(870, TopY), new Vector2(124, 64), Color.white, () => game.GarageBack(), 32);
            back.name = "Back"; var bt = back.GetComponentInChildren<Text>(); bt.color = HlUi.Ink0; var bo = bt.GetComponent<Outline>(); if (bo != null) bo.enabled = false;   // ink on white, a key cap
            // COLLECTION under BACK (GDD-D140's built default: "a button on the garage"); hidden in the co-op garage
            collection = HlUi.Button(root, PlayerWords.CollectionCaps, new Vector2(800, 395), new Vector2(260, 52), HlUi.Paper, () => CollectionScreen.Open(game), 28, false);
            collection.name = "Collection";

            BuildShelf(root);
            // DROP IN, big and pink, above the shelf on the right
            drop = HlUi.Button(root, "DROP IN", new Vector2(770, -180), new Vector2(330, 110), PInk.Pink, DropPressed, 64);   // co-op: back to the lobby, where Ready sends the loadout
            BuildHolo(root);
            BuildNote(root);
            frames = GarageFrames.Build(root);   // the FRAME strip at the left edge (plan (a))

            // the first-visit tip: clear of the POWERS holo's top (370), the status strip (378) and the tabs (438) (audit G9)
            hintBack = HlUi.Img(root, "HintBack", HlUi.Panel, HlUi.Paper, new Vector2(-480, 410), new Vector2(620, 48), Mid);
            hint = HlUi.Label(hintBack.rectTransform, "", MinText, HlUi.Ink0, Vector2.zero, new Vector2(600, 44), TextAnchor.MiddleCenter, false, 0f);
            ApplyTab();
        }

        void BuildShelf(RectTransform root)
        {
            Panel = HlUi.Img(root, "Shelf", HlUi.Panel, ShelfBack, new Vector2(0, SY), new Vector2(SW, SH), Mid).rectTransform;
            // the six slot tabs, a column on the left
            for (int i = 0; i < 6; i++)
            {
                int s = i;
                var tb = HlUi.Button(Panel, SlotNames[i], new Vector2(-SW / 2 + 130, 105 - i * 42), new Vector2(210, 38), Color.white, () => PickSlot((Slot)s), 26);
                tb.name = "Tab " + SlotNames[i];
                var tl = tb.GetComponentInChildren<Text>(); tl.alignment = TextAnchor.MiddleLeft; tl.color = HlUi.Ink0; var o = tl.GetComponent<Outline>(); if (o != null) o.enabled = false;
                tl.rectTransform.anchoredPosition = new Vector2(18, 0); tl.rectTransform.sizeDelta = new Vector2(150, 30);   // room for the icon
                HlUi.Img(tb.transform, "Icon", SlotIcons.For((Slot)i), PInk.Hex("6a5a8a"), new Vector2(-82, 0), new Vector2(28, 28), Mid);
                slotNew[i] = HlUi.Img(tb.transform, "New", HlUi.Panel, HlUi.Dark, new Vector2(76, 0), new Vector2(48, 28), Mid);   // a crate part not looked at yet
                HlUi.Label(slotNew[i].rectTransform, "NEW", MinText, PInk.Pink, Vector2.zero, new Vector2(46, 28), TextAnchor.MiddleCenter, true).horizontalOverflow = HorizontalWrapMode.Overflow;
                slotNew[i].gameObject.SetActive(false);
                tabs.Add(tb);
            }
            // the part cards: four show, the rest scroll sideways
            var vp = HlUi.Img(Panel, "List", null, new Color(1, 1, 1, 0), new Vector2(ListX, 0), new Vector2(ListW, CardH + 4), Mid).rectTransform;
            vp.gameObject.AddComponent<RectMask2D>(); vp.GetComponent<Image>().raycastTarget = true;
            listContent = new GameObject("Rows", typeof(RectTransform)).GetComponent<RectTransform>();
            listContent.SetParent(vp, false);
            listContent.anchorMin = new Vector2(0, 0); listContent.anchorMax = new Vector2(0, 1); listContent.pivot = new Vector2(0, 0.5f);
            listContent.anchoredPosition = Vector2.zero; listContent.sizeDelta = new Vector2(CardStep, 0);
            list = vp.gameObject.AddComponent<ScrollRect>(); list.content = listContent; list.viewport = vp; list.vertical = false; list.horizontal = true; list.movementType = ScrollRect.MovementType.Clamped; list.scrollSensitivity = 30f;
            // the scroll arrows, over the list's ends, only when the slot has more cards than fit (audit G8, QA B3: the shoulder's fifth card)
            scrollLeft = HlUi.Button(Panel, "<", new Vector2(ListX - ListW / 2 + 24, 0), new Vector2(44, 96), HlUi.Dark, () => ScrollBy(-1), 40);
            scrollRight = HlUi.Button(Panel, ">", new Vector2(ListX + ListW / 2 - 24, 0), new Vector2(44, 96), HlUi.Dark, () => ScrollBy(1), 40);
            scrollLeft.name = "ScrollLeft"; scrollRight.name = "ScrollRight";
            scrollLeft.navigation = scrollRight.navigation = new Navigation { mode = Navigation.Mode.None };   // mouse only: the keyboard scrolls to the focused card, and a focused arrow could hide itself
            scrollLeft.GetComponentInChildren<Text>().horizontalOverflow = HorizontalWrapMode.Overflow; scrollRight.GetComponentInChildren<Text>().horizontalOverflow = HorizontalWrapMode.Overflow;
            list.onValueChanged.AddListener(_ => ShowArrows());
            // the detail column
            // N8 (verifier pass 2: a two-line description was clipped by the shelf's top edge): the line hangs from the top (UpperLeft) in a
            // box with room for three lines (the Bunker-buster's), from the list's right edge to the shelf's, so it can only grow down; the
            // chips, the three bars (28 px apart), the action button and the error line are packed under it, 4 px apart and 3 px inside the shelf
            line = HlUi.Label(Panel, "", MinText, HlUi.Ink0, new Vector2(LineX, LineTop - LineH / 2), new Vector2(LineW, LineH), TextAnchor.UpperLeft, false, 0f);
            line.name = "Line"; line.lineSpacing = 0.86f;
            Chips = HlUi.Label(Panel, "", MinText, PInk.Hex("6a5a8a"), new Vector2(DX, 39), new Vector2(460, 24), TextAnchor.MiddleLeft, true);
            bars = new HlUi.Bar[Bars.Length]; signs = new Text[Bars.Length];
            for (int i = 0; i < Bars.Length; i++)
            {
                float y = 11 - i * 27;   // garage after pass: 27 apart and a 44-high button so BOUGHT clears the shelf's ink edge
                HlUi.Label(Panel, Bars[i].ToString().ToUpperInvariant(), 28, HlUi.Ink0, new Vector2(DX - 160, y), new Vector2(140, 24), TextAnchor.MiddleLeft, true).name = "Bar " + Bars[i];
                bars[i] = HlUi.MakeBar(Panel, "", new Vector2(DX + 20, y), 220);
                var track = (RectTransform)bars[i].Now.transform.parent; track.sizeDelta = new Vector2(220, 22);
                bars[i].Value.text = ""; bars[i].Value.gameObject.SetActive(false); bars[i].Label.gameObject.SetActive(false);
                signs[i] = HlUi.Label(Panel, "", MinText, HlUi.Ink0, new Vector2(DX + 180, y), new Vector2(90, 24), TextAnchor.MiddleCenter, true);
            }
            // QA B4/B5: the one button is 280 wide so UPGRADE and REPAIR get 180 each beside it (NEED 57 MORE fits on one line); the success and
            // error lines are kept short (PlayerWords) so they stay on one line
            action = HlUi.Button(Panel, PlayerWords.Fit, new Vector2(DX - 90, -81), new Vector2(280, 44), PInk.Pink, Act, 32);
            upgrade = HlUi.Button(Panel, "UPGRADE", new Vector2(DX + 150, -77), new Vector2(180, 34), HlUi.Paper, Upgrade, MinText, false);
            repair = HlUi.Button(Panel, "REPAIR", new Vector2(DX + 150, -115), new Vector2(180, 34), HlUi.Paper, Repair, MinText, false);
            upgrade.GetComponentInChildren<Text>().horizontalOverflow = HorizontalWrapMode.Overflow; repair.GetComponentInChildren<Text>().horizontalOverflow = HorizontalWrapMode.Overflow;
            msg = HlUi.Label(Panel, "", MinText, PInk.Pink, new Vector2(DX - 90, -120), new Vector2(280, 26), TextAnchor.MiddleCenter, false, 0f);
            msg.horizontalOverflow = HorizontalWrapMode.Overflow;   // one line, never down out of the shelf (QA B4)
        }

        void BuildHolo(RectTransform root)
        {
            // POWERS: a cyan holo over the bay (canon garage-powers-v1); Trace (R) is not a power and sits last, always on R
            var holo = HlUi.Img(root, "PowersHolo", HlUi.Panel, HoloFill, new Vector2(HoloX, 170), new Vector2(1000, HoloH), Mid);   // round 3: right of the mech, so the frame stays in view
            handPanel = holo.rectTransform;
            var rim = HlUi.Img(handPanel, "Rim", HlUi.Border, HoloRim, Vector2.zero, Vector2.zero, Mid); rim.rectTransform.anchorMin = Vector2.zero; rim.rectTransform.anchorMax = Vector2.one; rim.rectTransform.sizeDelta = Vector2.zero;
            HlUi.Label(handPanel, PlayerWords.PowersCaps, 56, HoloRim, new Vector2(-220, 158), new Vector2(520, 70), TextAnchor.MiddleLeft, true, 2f);
            for (int i = 0; i < NetCards.Length; i++)
            {
                int pw = NetCards[i];
                var b = HlUi.Button(handPanel, "", new Vector2(-366 + i * 244, 48), new Vector2(224, 150), new Color(0.05f, 0.22f, 0.27f, 0.72f), () => PickPower(pw), MinText, false);
                b.name = pw == NetsightRules.Ping ? "Trace card" : "Power card " + i;
                b.GetComponentInChildren<Text>().text = "";
                cardRim[i] = HlUi.Img(b.transform, "Rim", HlUi.Border, HoloRim, Vector2.zero, new Vector2(224, 150), Mid);
                cardCap[i] = HlUi.Img(b.transform, "Key", HlUi.Panel, Color.white, new Vector2(-78, 42), new Vector2(42, 42), Mid);
                cardKey[i] = HlUi.Label(cardCap[i].rectTransform, "", 28, HlUi.Ink0, Vector2.zero, new Vector2(40, 40), TextAnchor.MiddleCenter, true);
                cardName[i] = HlUi.Label(b.transform, "", 40, Color.white, new Vector2(0, -10), new Vector2(200, 50), TextAnchor.MiddleLeft, true, 1.5f);
                cardSub[i] = HlUi.Label(b.transform, "", MinText, PInk.Hex("cfeff4"), new Vector2(0, -50), new Vector2(204, 30), TextAnchor.MiddleLeft);
                cardSub[i].horizontalOverflow = HorizontalWrapMode.Overflow;
                powerCards[i] = b;
            }
            handHint = HlUi.Label(handPanel, "", 26, PInk.Hex("e6fbff"), new Vector2(-30, -62), new Vector2(900, 34), TextAnchor.MiddleLeft);
            costLine = HlUi.Label(handPanel, "", MinText, PInk.Hex("9fe9f6"), new Vector2(-110, -98), new Vector2(740, 30), TextAnchor.MiddleLeft);
            bwLine = HlUi.Label(handPanel, BandwidthLine, MinText, PInk.Hex("9fe9f6"), new Vector2(-110, -130), new Vector2(740, 30), TextAnchor.MiddleLeft);
            netMsg = HlUi.Label(handPanel, "", MinText, PInk.Pink, new Vector2(-110, -164), new Vector2(740, 30), TextAnchor.MiddleLeft, false, 0f);   // review S1: the holo's own error line (the shelf's is hidden on POWERS)
            netUpgrade = HlUi.Button(handPanel, "", new Vector2(380, -118), new Vector2(200, 50), PInk.Pink, UpgradeNet, 26);
        }

        // round 4 GF-4: with no op picked Dao's card is short (it only says where the next raid comes from); its top edge stays put
        public const float NoteH = 520f, NoteCompactH = 300f, NoteX = 265f, NoteScale = 0.78f;
        bool noteCompact;
        void SetNoteCompact(bool c)
        {
            if (c == noteCompact || Note == null) return;
            noteCompact = c;
            float dy = (NoteH - NoteCompactH) / 2f * (c ? 1f : -1f);
            Note.sizeDelta = new Vector2(Note.sizeDelta.x, c ? NoteCompactH : NoteH);
            Note.anchoredPosition += new Vector2(0f, dy * Note.localScale.y);
            foreach (RectTransform ch in Note) ch.anchoredPosition -= new Vector2(0f, dy);
        }

        void BuildNote(RectTransform root)
        {
            // NEXT RAID: Dao's card by the counter (no canon frame: the old note restyled). The level first (NC-11), then the shared contract,
            // the condition, and Replay a seed with its twist.
            Note = HlUi.Img(root, "ContractNote", HlUi.Panel, NoteBack, new Vector2(280, -40), new Vector2(560, 520), Mid).rectTransform;   // left of DROP IN
            Note.localRotation = Quaternion.Euler(0, 0, 1.5f);
            Note.anchoredPosition = new Vector2(NoteX, -40); Note.localScale = Vector3.one * NoteScale;   // round 4 GF-4: smaller and left of Dao, so they and the counter stay in view
            HlUi.Img(Note, "Pin", HlUi.Ring, PInk.Pink, new Vector2(0, 244), new Vector2(26, 26), Mid);
            noteLevel = HlUi.Label(Note, "", 40, HlUi.Ink0, new Vector2(0, 205), new Vector2(520, 50), TextAnchor.MiddleCenter, true);
            NoteHead = HlUi.Label(Note, "CONTRACT · SHARED", MinText, PInk.Hex("1a7f86"), new Vector2(0, 168), new Vector2(520, 28), TextAnchor.MiddleCenter, true);
            noteName = HlUi.Label(Note, "", 36, HlUi.Ink0, new Vector2(0, 132), new Vector2(520, 44), TextAnchor.MiddleCenter, true);
            noteLine = HlUi.Label(Note, "", 24, HlUi.Ink0, new Vector2(0, 76), new Vector2(500, 70), TextAnchor.MiddleCenter);
            noteGoal = HlUi.Label(Note, "", 26, HlUi.Ink0, new Vector2(0, 28), new Vector2(500, 32), TextAnchor.MiddleCenter, true);
            notePay = HlUi.Label(Note, "", 24, HlUi.Ink0, new Vector2(0, -4), new Vector2(500, 30), TextAnchor.MiddleCenter);
            noteCond = HlUi.Label(Note, "", 24, HlUi.Dark, new Vector2(0, -38), new Vector2(500, 30), TextAnchor.MiddleCenter, true);
            // Replay a seed (and its twist)
            seedPanel = HlUi.Node(Note, "SeedFold"); seedPanel.anchorMin = seedPanel.anchorMax = seedPanel.pivot = Mid; seedPanel.sizeDelta = new Vector2(520, 170); seedPanel.anchoredPosition = new Vector2(0, -160);
            HlUi.Label(seedPanel, "Replay a seed", 26, HlUi.Ink0, new Vector2(0, 66), new Vector2(500, 32), TextAnchor.MiddleCenter, true);
            seedLabel = HlUi.Label(seedPanel, "", MinText, HlUi.Ink0, new Vector2(0, 24), new Vector2(500, 52), TextAnchor.MiddleCenter, false, 0f);
            var sbg = HlUi.Img(seedPanel, "SeedField", HlUi.Panel, Color.white, new Vector2(0, -40), new Vector2(420, 48), Mid);
            sbg.raycastTarget = true;
            var stext = HlUi.Label(sbg.rectTransform, "", 28, HlUi.Ink0, Vector2.zero, new Vector2(400, 46), TextAnchor.MiddleCenter);
            var sph = HlUi.Label(sbg.rectTransform, "blank = random", 24, new Color(0.35f, 0.33f, 0.45f), Vector2.zero, new Vector2(400, 46), TextAnchor.MiddleCenter);
            stext.horizontalOverflow = sph.horizontalOverflow = HorizontalWrapMode.Overflow;
            seedField = sbg.gameObject.AddComponent<InputField>();
            seedField.textComponent = stext; seedField.placeholder = sph; seedField.characterLimit = 24; seedField.lineType = InputField.LineType.SingleLine;
            seedField.onValueChanged.AddListener(t => game.SetSeedText(t));
        }

        /// DROP IN when a raid is next; with no op picked the press opens the city map (or the rest stop) and says so (QA B1: the climb
        /// splash promised a level 1 raid that never started); BACK TO LOBBY in the co-op garage.
        public static string DropLabel(bool coop, bool raidNext, bool restStop) => coop ? "BACK TO LOBBY" : raidNext ? "DROP IN" : restStop ? PlayerWords.RestStopCaps : PlayerWords.CityMapCaps;

        void DropPressed()
        {
            if (game.InCoop) { game.ReturnToLobby(); return; }
            if (game.NextRaidPreview().HasValue) game.ShowSplash();
            else game.DropIn();   // no raid is next: DropIn's PrepareSoloDrop opens the city map or the rest stop, with no splash first
        }

        // ---- Dao's counter (slice 6b): the way to the city map. Hidden in the co-op garage (the room plays the host's op).

        public Button Counter => counter;
        public string StatusText => opStatus.text;
        /// True once First Light is taken: the counter opens the map.
        /// The first-visit tip is up (it sits where the counter pill would).
        public bool HintUp => hint != null && hint.text.Length > 0;
        public bool CounterShown => counter.gameObject.activeSelf;

        public static bool CounterOpen(Campaign c) => c != null && c.Progress != null && c.Progress.IsDone(Ops.FirstLight);

        public void RefreshCounter()
        {
            bool coop = game != null && game.InCoop; var c = game != null ? game.Campaign : null;
            counter.gameObject.SetActive(!coop && !HintUp); opStatus.gameObject.SetActive(!coop);   // the first-visit tip takes the pill's place (release pass)
            bool open = CounterOpen(c);
            counter.interactable = open;
            HlUi.SetText(counter, open ? "DAO'S COUNTER: CITY MAP" : "Opens after First Light");
            opStatus.text = coop ? "" : StatusLine(c);
            opStatusBack.gameObject.SetActive(opStatus.text.Length > 0);
        }

        /// One line on the campaign: the op in progress with its step and alert, else what is next, else the nodes taken.
        public static string StatusLine(Campaign c)
        {
            var p = c != null ? c.Progress : null; if (p == null) return "";
            if (p.InOp)
            {
                var op = Ops.Get(p.Op);
                return $"OP {p.Op} {OpFlow.OpName(p.Op).ToUpperInvariant()} · STEP {p.Step + 1}/{op.Route.Length} · ALERT {op.Alert}{(p.Sweep ? " · SWEEP" : "")}";
            }
            if (!p.IsDone(Ops.FirstLight)) return $"NEXT: FIRST LIGHT · ALERT {Ops.Get(Ops.FirstLight).Alert}";
            int n = 0; for (int id = 1; id <= Ops.Count; id++) if (p.IsDone(id)) n++;
            return $"{n} OF {Ops.Count} NODES TAKEN";
        }

        public void Show(bool on)
        {
            if (on && !gameObject.activeSelf && saveCode != null) { ResetCode(); CloseFolds(); }   // a fresh visit opens on PARTS (S3 review S3)
            gameObject.SetActive(on);
            if (on) ApplyBackdrop();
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
        }

        void ResetCode() { copied = false; codeText.text = ""; HlUi.SetText(saveCode, PlayerWords.SaveCodeCaps); }

        /// Opens one crew tab (one at a time; the open one is pink). PARTS shows the shelf and DROP IN, POWERS the holo, NEXT RAID Dao's card.
        public void OpenTab(Tab t)
        {
            bool changed = t != Current;
            Current = t; msg.text = ""; netMsg.text = "";
            ApplyTab();
            if (t == Tab.Powers) ShowHand();
            if (t == Tab.NextRaid) ShowPlan();
            if (changed) OnTab?.Invoke(t);
        }

        void ApplyTab()
        {
            for (int i = 0; i < 3; i++) crewTabs[i].GetComponent<Image>().color = i == (int)Current ? PInk.Pink : TabDark;
            Panel.gameObject.SetActive(Current == Tab.Parts);
            if (frames != null) frames.gameObject.SetActive(Current == Tab.Parts);   // the FRAME strip belongs to PARTS
            handPanel.gameObject.SetActive(Current == Tab.Powers);
            Note.gameObject.SetActive(Current == Tab.NextRaid);
        }

        /// Takes an open POWERS or NEXT RAID tab back to PARTS; true when one was open. Esc does this before it leaves the garage.
        public bool CloseFolds()
        {
            bool was = Current != Tab.Parts;
            if (was) { Current = Tab.Parts; ApplyTab(); }
            return was;
        }

        // SAVE CODE: one click copies the code (HlGame.ResumeCode) and says so under the button.
        void CopyCode()
        {
            if (game == null || game.Campaign == null) return;
            game.CopyResumeCode();
            copied = true; HlUi.SetText(saveCode, "COPIED"); codeText.text = HlGame.ShortCode(game.ResumeCode());
        }

        void PickSlot(Slot s) { slot = s; selected = game.Campaign.FittedIn(slot); msg.text = ""; Refresh(); list.horizontalNormalizedPosition = 0f; ShowArrows(); }

        void PickRow(string id) { selected = id; msg.text = ""; if (id != null && SalvageRules.IsNew(game.Campaign.Save, id)) { SalvageRules.MarkSeen(game.Campaign.Save, id); game.Save(game.Campaign.Save); } Refresh(); OnSelect?.Invoke(slot, id); }   // a crate item is New until the player looks at it

        public void Refresh()
        {
            RefreshCounter();
            devChip.gameObject.SetActive(game.IsDevCampaign);   // TDD-D50
            HlUi.SetText(drop, DropLabel(game.InCoop, game.NextRaidPreview().HasValue, game.Campaign.AtRestStop));
            var c = game.Campaign; var s = c.Save;
            if (selected == null && Parts.Starter[(int)slot] != null) selected = c.FittedIn(slot);
            for (int i = 0; i < tabs.Count; i++) tabs[i].GetComponent<Image>().color = i == (int)slot ? PInk.Pink : Color.white;
            for (int i = 0; i < slotNew.Length; i++) slotNew[i].gameObject.SetActive(SlotNew(c, (Slot)i));
            collection.gameObject.SetActive(!game.InCoop);
            if (!keepSaid) msg.text = "";   // QA B6: a line from an earlier press never outlives a change of state

            // the cards: the slot's parts (Empty first for a slot with no starter part). Built when the slot changes; a click updates them in
            // place, so the focused card keeps its focus (audit G8)
            var parts = SlotParts(slot);
            if (rowsSlot != (int)slot || views.Count != parts.Count)
            {
                foreach (var t in rows) { if (Application.isPlaying) Destroy(t.gameObject); else DestroyImmediate(t.gameObject); }   // edit mode tests refresh too
                rows.Clear(); views.Clear();
                for (int i = 0; i < parts.Count; i++) rows.Add(Row(parts[i], i));
                listContent.sizeDelta = new Vector2(Mathf.Max(1, parts.Count) * CardStep + 8, 0);
                rowsSlot = (int)slot; CardBuilds++;
            }
            for (int i = 0; i < views.Count; i++) UpdateCard(views[i], parts[i]);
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
                bars[i].Set(va, vb, MechStats.StatMax, HigherIsBetter(Bars[i]), "");
                int sign = Change(va, vb, HigherIsBetter(Bars[i]));
                float d = vb - va;
                signs[i].text = sign == 0 ? "" : (d > 0 ? "+" : "") + d.ToString("0");   // the change chip (canon "+18")
                signs[i].color = sign > 0 ? PInk.Hex("1aa89c") : PInk.Pink;
            }

            // the selected part: one plain line, then the one button
            var sel = Parts.Get(selected);
            Chips.text = ChipText(a, b);
            line.text = PartLine(sel, slot);
            bool owned = selected == null || c.Owns(selected), fitted = c.FittedIn(slot) == selected;
            bool refit = c.CanRefit();   // mid-op the garage is read only (Foundry rule, kr0 2026-11-18): grey the refit controls and say why
            action.interactable = refit && !fitted && (owned || c.CanBuy(selected));
            HlUi.SetText(action, ActionLabel(c, slot, selected));
            int up = selected != null ? c.UpgradePrice(selected) : 0; var o = c.Owned(selected ?? "");
            bool canUp = sel != null && sel.IsWeapon && owned && o != null;
            upgrade.gameObject.SetActive(canUp);
            if (canUp)
            {
                upgrade.interactable = refit && o.Mk < 3 && s.Bank >= up;
                HlUi.SetText(upgrade, UpgradeLabel(o.Mk, up, s.Bank));   // QA U4: a verb, the same words as the POWERS holo
            }
            int rep = c.RepairAllPrice();
            repair.gameObject.SetActive(rep > 0);
            repair.interactable = refit && rep > 0 && s.Bank > 0;
            if (!refit) { msg.text = Campaign.RefitRefused; msg.color = PInk.Pink; }
            HlUi.SetText(repair, $"Repair · {rep}");
            ShowPlan(); ShowHand();
            bank.text = PlayerWords.ScrapChip(s.Bank);
            if (copied && game.ResumeCode() != HlGame.LastCopied) ResetCode();   // a buy, fit or upgrade changed the code: copy it again (S3 review S2)
            if (seedField.text != game.SeedText) seedField.SetTextWithoutNotify(game.SeedText);
            bool first = s.Bank == 0 && s.Records.Extracts == 0;
            hint.text = first ? "Nothing to buy yet: drop in, extract, spend the scrap here." : "";
            hintBack.gameObject.SetActive(hint.text.Length > 0);
            counter.gameObject.SetActive(!(game != null && game.InCoop) && !HintUp);   // the tip replaces the "Opens after First Light" pill: one card, no overlap
            if (first && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(drop.gameObject);
        }

        public const string BandwidthLine = "Bandwidth fills as you hit enemies and a cast spends it. A higher Mk costs less.";

        /// The range chip on an arm-R card: "30 m", and weak = true (shown red, "weak vs drones") when the gun reaches less than a drone's firing range. Null for other slots.
        public static (string text, bool weak)? RangeChip(PartDef p)
        {
            if (p == null || p.Slot != Slot.ArmR) return null;
            float m = p.Gun == GunKind.Shotgun ? HlTune.ShotgunRange : p.Gun == GunKind.Rail ? HlTune.RailRange : HlTune.GunRange;
            bool weak = m < HlTune.DroneRange;
            return ($"{m:0} m" + (weak ? " · weak vs drones" : ""), weak);
        }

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

        (int seed, int level)? Lobby()
        {
            if (LobbySource != null) return LobbySource();
            if (game == null || !game.InCoop || game.Link == null) return null;
            var h = game.Link.Host; if (h != null) return (h.Seed, h.EffectiveLevel);
            var cl = game.Link.Client; if (cl != null && cl.SeedShown != 0) return (cl.SeedShown, cl.EffectiveLevelShown);
            return null;
        }

        // The one button says what it does: FITTED, FIT, BUY FROM DAO · 79 (NC-2) or NEED 30 MORE.
        public static string ActionLabel(Campaign c, Slot slot, string id)
        {
            if (c.FittedIn(slot) == id) return PlayerWords.Fitted;
            if (id == null || c.Owns(id)) return PlayerWords.Fit;
            int price = Parts.Price(Parts.Get(id), c.Rules);
            return c.Save.Bank >= price ? PlayerWords.BuyFromDao(price) : PlayerWords.NeedMore(price - c.Save.Bank);
        }

        // The note and the seed label for the seed the next drop-in will use (the field calls this on every keystroke, so it never steals focus).
        public void RefreshSeed() { ShowPlan(); }

        // The contract is the room's: both pilots' work counts and each living mech gets the pay (GDD Contracts).
        void ShowPlan()
        {
            var c = game.Campaign; var rules = c.Rules;
            int level = c.Save.Level; var pl = c.PlanFor(game.ChosenSeed);
            var next = game.NextRaidPreview();   // Foundry 6a review M6: an op step plays its own seed at the op's alert
            int seedShown = game.ChosenSeed; string opLine = null;
            if (next.HasValue) { seedShown = next.Value.seed; level = next.Value.level; pl = LevelPlan.For(seedShown, level); opLine = next.Value.what; }
            var lobby = Lobby();
            if (lobby.HasValue) { level = Math.Max(1, lobby.Value.level); pl = LevelPlan.For(lobby.Value.seed, level); }   // the room's raid, not this pilot's save
            // QA B2: with no op picked DROP IN plays nothing, so Dao's card says where the next raid comes from, not a climb contract
            bool noRaid = !next.HasValue && !lobby.HasValue && !game.InCoop && c.Progress != null;
            seedPanel.gameObject.SetActive(!noRaid);
            SetNoteCompact(noRaid);
            if (noRaid)
            {
                noteLevel.text = c.AtRestStop ? PlayerWords.RestStopCaps : PlayerWords.CityMapCaps; NoteHead.text = "";   // no contract yet: no CONTRACT header (review nit 16)
                noteName.text = c.AtRestStop ? PlayerWords.RestStopNext : PlayerWords.PickAnOp; noteLine.text = c.AtRestStop ? "" : PlayerWords.PickAnOpLine;
                noteGoal.text = notePay.text = noteCond.text = seedLabel.text = "";
                return;
            }
            noteLevel.text = PlayerWords.NextRaidLevel(level);
            noteName.text = LevelPlan.Name(pl.Contract);
            bool shared = game.InCoop || lobby.HasValue;
            noteLine.text = LevelPlan.Desc(rules, pl.Contract) + (shared ? " Both pilots' work counts." : "");
            NoteHead.text = ContractHead(shared);
            noteGoal.text = $"0/{LevelPlan.Goal(rules, pl.Contract)}";
            notePay.text = $"+{LevelPlan.Pay(rules, level)} scrap each";
            noteCond.text = LevelPlan.Name(pl.Condition).ToUpperInvariant();
            seedLabel.text = (opLine != null && !lobby.HasValue ? $"{opLine} · SEED {seedShown}" : game.SeedIsTyped ? $"SEED {game.ChosenSeed} (typed)" : $"SEED {game.ChosenSeed} (random)") + $" · twist: {LevelPlan.Desc(pl.Twist)}";
        }

        // ---- the Netsight powers (the holo)

        /// A click on a power card (canon "Click a power to swap it"): a slotted power is selected and its slot becomes the one to swap into;
        /// an unslotted power goes into the first empty open slot, else into the selected slot (Campaign.SetHand swaps, so the hand never
        /// repeats). Trace is selected only (it is always on R). Then UPGRADE works on the selected one.
        void PickPower(int power)
        {
            var c = game.Campaign; var save = c.Save; netSel = power; netMsg.text = "";
            if (power == NetsightRules.Supply) SeenNew(CampaignSave.NewSupply);
            if (power != NetsightRules.Ping)
            {
                if (!Loadout.HandValid(save.Hand)) save.Hand = Loadout.MigrateHand(save.Hand);
                int at = Array.IndexOf(save.Hand, (byte)power);
                if (at >= 0 && at < save.HandOpen) handSlot = at;
                else
                {
                    int empty = -1;
                    for (int i = 0; i < save.HandOpen && i < save.Hand.Length; i++) if (save.Hand[i] == 0) { empty = i; break; }
                    int to = empty >= 0 ? empty : Mathf.Clamp(handSlot, 0, save.HandOpen - 1);
                    if (to == 2) SeenNew(CampaignSave.NewSlot3);
                    string err = c.SetHand(to, power);
                    if (err == null) { handSlot = to; game.Save(save); } else netMsg.text = err;
                }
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
                int id = NetCards[i]; int mk = c.NetMkOf(id); bool unlocked = id == NetsightRules.Ping || c.NetUnlocked(id);
                string key = KeyFor(id, hand, save.HandOpen); bool slotted = key.Length > 0 && id != NetsightRules.Ping;
                bool isNew = id == NetsightRules.Supply && SalvageRules.IsNew(save, CampaignSave.NewSupply);
                cardKey[i].text = key; cardCap[i].gameObject.SetActive(key.Length > 0);
                cardName[i].text = (id == NetsightRules.Ping ? "TRACE" : NetsightView.Name((Power)id).ToUpperInvariant()) + (isNew ? $" {Brand.PinkTag}NEW</color>" : "");
                cardName[i].color = unlocked ? Color.white : PInk.Hex("8aa6ad");
                cardSub[i].text = SubFor(id, unlocked, mk, uplink);
                cardRim[i].color = id == netSel ? Color.white : slotted ? PInk.Pink : unlocked ? HoloRim : PInk.Hex("4f7d86");
            }
            int price = c.NetUpgradePrice(netSel); int nmk = c.NetMkOf(netSel);
            handHint.text = PlayerWords.PowersHoloHint(save.HandOpen, price) + (SalvageRules.IsNew(save, CampaignSave.NewSlot3) ? $"  {Brand.PinkTag}<b>NEW</b></color> third slot" : "");
            string selName = netSel == NetsightRules.Ping ? PlayerWords.TraceCaps : NetsightView.Name((Power)netSel);
            bool selUnlocked = netSel == NetsightRules.Ping || c.NetUnlocked(netSel);
            costLine.text = selUnlocked ? $"<b>{selName}</b>  {CostText((Power)netSel, nmk, uplink)}" : $"<b>{selName}</b>  LOCKED: {ItemInfo.CrateGives}";
            netUpgrade.gameObject.SetActive(selUnlocked && NetsightRules.Upgradable(netSel));
            netUpgrade.interactable = c.CanRefit() && selUnlocked && nmk < 3 && save.Bank >= price;
            if (!c.CanRefit()) netMsg.text = Campaign.RefitRefused;
            HlUi.SetText(netUpgrade, UpgradeLabel(nmk, price, save.Bank));
            netUpgrade.image.color = nmk < 3 && save.Bank >= price ? PInk.Pink : HlUi.Dark;   // pink only when it can be bought
        }

        /// Dao's card head: CONTRACT in solo, CONTRACT · SHARED in co-op (release pass: SHARED read wrong with one pilot).
        public static string ContractHead(bool shared) => shared ? "CONTRACT · SHARED" : "CONTRACT";

        /// The powers holo's upgrade button: MK III (MAX), UPGRADE · 35, or NEED n MORE when the bank is short (release pass: it read as a live
        /// pink button at 0 scrap).
        public static string UpgradeLabel(int mk, int price, int bank) => mk >= 3 ? "MK III (MAX)" : bank < price ? PlayerWords.NeedMore(price - bank) : $"UPGRADE · {price}";

        // ---- the part cards

        static readonly Dictionary<string, Sprite> art = new Dictionary<string, Sprite>();

        /// The art box on a card, width over height: the card art is cropped to it so the part fills the box (garage round 3: the whole
        /// 3:4 card shrank the part to a thumbnail). Full width, a band round the part (55% up the card), the corner frame cut off.
        public static float CardBoxAspect => (CardW - 12 - 2 * CardPad) / CardArtH;
        public const float CardCropCentre = 0.53f, CardCropShare = 0.7f;
        public static Rect CardCrop(int w, int h)
        {
            float ch = Mathf.Min(h, Mathf.Max(w / CardBoxAspect, h * CardCropShare));   // a band, not the box's exact shape: the parts run corner to corner
            float y = Mathf.Clamp(h * CardCropCentre - ch / 2f, 0f, h - ch);
            return new Rect(0f, y, w, ch);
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
            if (c.FittedIn(slot) == id) return PlayerWords.Fitted;
            if (owned && p != null && SalvageRules.IsNew(c.Save, p.Id)) return $"{Brand.PinkTag}<b>NEW</b></color>";
            if (owned) return PlayerWords.Owned;
            int price = Parts.Price(p, c.Rules);
            return c.Save.Bank >= price ? $"{Brand.PinkTag}{price}</color>" : price.ToString();
        }

        // One card's parts that change on a click (the rest is built once per slot).
        sealed class CardView { public string Id; public Image Back, Face, WornChip; public Text State, Mk, Worn; }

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

        Button Row(PartDef p, int i)
        {
            string id = p?.Id;
            var b = HlUi.Button(listContent, "", Vector2.zero, new Vector2(CardW, CardH), Color.white, () => PickRow(id), 26, false);
            b.name = "Row " + (id ?? "empty");
            var rt = (RectTransform)b.transform; rt.anchorMin = rt.anchorMax = new Vector2(0, 0.5f); rt.pivot = new Vector2(0, 0.5f); rt.anchoredPosition = new Vector2(8 + i * CardStep, 0);
            b.GetComponentInChildren<Text>().text = "";
            var face = HlUi.Img(b.transform, "Face", HlUi.Panel, FacePlain, Vector2.zero, new Vector2(CardW - 12, CardH - 12), Mid);
            // verifier F2: the words keep CardPad clear of the face's ink edge. From the top: the art box (150 tall) with the rarity mark and
            // WORN on its top corners and the range chip on its foot; the name (two lines for the long ones); Mk on the left and the state
            // (price, OWNED, NEW, FITTED) on the right
            float fw = CardW - 12, inner = fw - 2 * CardPad, top = (CardH - 12) / 2 - CardPad, artY = top - CardArtH / 2, artFoot = top - CardArtH;
            var cardArt = CardArt(id);
            var pic = HlUi.Img(face.rectTransform, "Art", cardArt != null ? cardArt : HlUi.Hatch, Color.white, new Vector2(0, artY), new Vector2(inner, CardArtH), Mid);
            pic.preserveAspect = cardArt != null;
            if (cardArt == null) { pic.type = Image.Type.Tiled; pic.name = "Hatch"; }   // a part with no card art yet (ASSET-043 is a spec)
            var v = new CardView { Id = id, Back = b.GetComponent<Image>(), Face = face };
            if (p != null)
            {
                HlUi.Img(face.rectTransform, "RarityChip", HlUi.Panel, RarityColour(p.Rarity), new Vector2(-inner / 2 + 45, top - 15), new Vector2(90, 30), Mid);
                var rw = HlUi.Label(face.rectTransform, PlayerWords.RarityWord(p.Rarity), MinText, Color.white, new Vector2(-inner / 2 + 45, top - 15), new Vector2(86, 30), TextAnchor.MiddleCenter, true, 1.5f);
                rw.name = "Rarity";
            }
            v.WornChip = HlUi.Img(face.rectTransform, "WornChip", HlUi.Panel, PInk.Pink, new Vector2(inner / 2 - 58, top - 15), new Vector2(116, 30), Mid);
            v.Worn = HlUi.Label(face.rectTransform, "", MinText, Color.white, new Vector2(inner / 2 - 58, top - 15), new Vector2(112, 30), TextAnchor.MiddleCenter, true, 1.5f);
            v.Worn.name = "Worn";
            var chip = RangeChip(p);
            if (chip.HasValue)
            {
                HlUi.Img(face.rectTransform, "RangeBack", HlUi.Panel, new Color(0.98f, 0.96f, 0.92f, 0.88f), new Vector2(0, artFoot + 16), new Vector2(inner, 32), Mid);
                var cl = HlUi.Label(face.rectTransform, chip.Value.text, MinText, chip.Value.weak ? PInk.Pink : HlUi.Dark, new Vector2(0, artFoot + 16), new Vector2(inner - 16, 32), TextAnchor.MiddleCenter, chip.Value.weak);   // centred inside the pill's ink ends   // 32 high: a 22 px line is 30 px at canvas scale 1
                cl.name = "Range";
            }
            var t = HlUi.Label(face.rectTransform, p == null ? "Empty" : p.Name, CardName, HlUi.Ink0, new Vector2(0, artFoot - 2 - 26), new Vector2(inner, 52), TextAnchor.MiddleLeft);
            t.name = "Name";
            v.Mk = HlUi.Label(face.rectTransform, "", MinText, HlUi.Dark, new Vector2(-inner / 2 + 50, -top + 15), new Vector2(100, 30), TextAnchor.MiddleLeft);
            v.Mk.name = "Mk";
            v.State = HlUi.Label(face.rectTransform, "", CardStateSize, HlUi.Ink0, new Vector2(inner / 2 - 55, -top + 15), new Vector2(110, 30), TextAnchor.MiddleRight, true);
            v.State.name = "State";
            views.Add(v);
            return b;
        }

        // The words and colours a click can change: the selection, the state, Mk and wear.
        void UpdateCard(CardView v, PartDef p)
        {
            var c = game.Campaign; bool picked = selected == v.Id;
            v.Back.color = picked ? PInk.Pink : Color.white;
            v.Face.color = picked ? FacePicked : FacePlain;
            v.State.text = CardState(c, slot, p);
            v.State.color = c.FittedIn(slot) == v.Id ? HlUi.Done : HlUi.Ink0;   // FITTED in the crew's teal: what is on the mech, not what is picked
            v.Mk.text = MkText(c, p);
            int w = WearPct(c, v.Id);
            v.Worn.text = w > 0 ? PlayerWords.WornTag(w) : "";
            v.Worn.gameObject.SetActive(w > 0); v.WornChip.gameObject.SetActive(w > 0);
        }

        // ---- the scroll arrows and keys

        /// Which arrows show: only when the cards overflow the list, and not at the end the list already sits at.
        public static (bool left, bool right) Arrows(int cards, float pos)
        {
            bool over = cards * CardStep + 8 > ListW + 1f;
            return (over && pos > 0.01f, over && pos < 0.99f);
        }

        void ShowArrows()
        {
            var a = Arrows(views.Count, list.horizontalNormalizedPosition);
            scrollLeft.gameObject.SetActive(a.left); scrollRight.gameObject.SetActive(a.right);
        }

        void ScrollBy(int dir)
        {
            float over = views.Count * CardStep + 8 - ListW; if (over <= 1f) return;
            list.horizontalNormalizedPosition = Mathf.Clamp01(list.horizontalNormalizedPosition + dir * CardStep / over);
            ShowArrows();
        }

        // Keeps a card that took the keyboard focus inside the list's window.
        void ScrollTo(int i)
        {
            float over = views.Count * CardStep + 8 - ListW; if (over <= 1f) return;
            float x0 = 8 + i * CardStep, x1 = x0 + CardW, at = list.horizontalNormalizedPosition * over;
            if (x0 < at) list.horizontalNormalizedPosition = Mathf.Clamp01(x0 / over);
            else if (x1 > at + ListW) list.horizontalNormalizedPosition = Mathf.Clamp01((x1 - ListW) / over);
            ShowArrows();
        }

        /// The crew tab a key opens: 1 to 3 pick one, Q and E step left and right (wrapping); null when no tab key was pressed.
        public static Tab? KeyTab(Tab current, bool q, bool e, int digit)
        {
            if (digit >= 1 && digit <= 3) return (Tab)(digit - 1);
            if (q) return (Tab)(((int)current + 2) % 3);
            if (e) return (Tab)(((int)current + 1) % 3);
            return null;
        }

        void Update()
        {
            if (game == null || game.Phase != Phase.Garage || game.SettingsOpen) return;
            if (HlGame.DevConsoleOpen != null && HlGame.DevConsoleOpen()) return;   // letters typed into the dev console never switch tabs
            var k = Keyboard.current;
            if (k != null && !(seedField != null && seedField.isFocused))      // digits typed into Replay a seed stay in the field
            {
                int digit = k.digit1Key.wasPressedThisFrame ? 1 : k.digit2Key.wasPressedThisFrame ? 2 : k.digit3Key.wasPressedThisFrame ? 3 : 0;
                var t = KeyTab(Current, k.qKey.wasPressedThisFrame, k.eKey.wasPressedThisFrame, digit);
                if (t.HasValue && t.Value != Current) OpenTab(t.Value);   // UiFeel.OnTab plays the tab's own cue
            }
            var es = EventSystem.current; var cur = es != null ? es.currentSelectedGameObject : null;
            if (cur != lastFocus)
            {
                lastFocus = cur;
                for (int i = 0; i < rows.Count; i++) if (rows[i] != null && rows[i].gameObject == cur) { ScrollTo(i); break; }
            }
        }

        void Act()
        {
            var c = game.Campaign; string err, ok; var p = Parts.Get(selected);
            if (selected == null || c.Owns(selected)) { err = c.Fit(slot, selected); ok = p == null ? PlayerWords.Emptied(SlotNames[(int)slot]) : PlayerWords.FittedLine(p.Name); }
            else { err = c.Buy(selected); ok = PlayerWords.Bought(p != null ? p.Name : selected); }
            Done(err, true, ok);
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
            keepSaid = true;
            try { Refresh(); } finally { keepSaid = false; }
            if (err == null && fit) OnFit?.Invoke(slot, selected);
        }

        static string Roman(int n) => PlayerWords.Roman(n);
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
