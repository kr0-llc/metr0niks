using System;
using System.Collections.Generic;
using Hardlight.Sim;
using Hardlight.InkKit;
using UnityEngine;
using UnityEngine.UI;
using PInk = Hardlight.InkKit.Ink;
using Metr0niks.Core;
using UnityEngine.InputSystem;

namespace Hardlight.Runtime
{
    // The comic-panel HUD in InkPoc's hand-drawn art: the vitals panel top left (armour, heat, a slim heavy line and the Bandwidth bar with a
    // tick per power; R, Q and TAB key caps on its right edge), the crosshair with the GDD timing ring, the grade, combo, the wave line, scrap,
    // toasts, the Uplink beats, the boss banner and bar, marks for off-screen shooters and the last enemies, the title card and the end panel
    // with Restart. UI build S2 (kr0's ASSET-057 notes): nothing at the bottom of the screen but the tip, the nudges, the pods and the crosshair.
    // Player-facing names are generic ("drone", "walker"), the objective is the Uplink and the boss the Juggernaut (LORE-D7, Ui.PlayerWords).
    public sealed class HlHud : MonoBehaviour
    {
        Font letter, shout;
        Sprite panel, border, ring, ringPlain, cross, fill;
        Image armor, heat, atb, timing, crossRing;
        Text armorLabel, heatLabel, atbLabel, grade, comboX, wave, scrap, toast, endTitle, endBody, bwLabel, pilotTag;
        public Font Letter => letter; public Font Shout => shout;      // the Netsight map layer draws with the HUD's fonts
        // the Bandwidth bar's ticks: one per open hand slot at the power's cost (Mk and Uplink antenna in), its cast key under it; lit when the meter covers it
        readonly RectTransform[] bwTick = new RectTransform[Loadout.HandSize]; readonly Image[] bwTickImg = new Image[Loadout.HandSize]; readonly Text[] bwTickLabel = new Text[Loadout.HandSize];
        readonly int[] shownPower = new int[Loadout.HandSize];   // hand id x 8 + level + 1000 of what each tick marks (0: a closed slot)
        readonly bool?[] shownLit = new bool?[Loadout.HandSize];
        public static readonly Color CardIdle = new Color(0.62f, 0.6f, 0.56f);
        public const float HudBottom = 240f, HudTopLeftW = 540f, HudTopLeftH = 440f;   // px at 1080 p: the tip card's floor, and the top-left stack (vitals, effects, comms)
        // The vitals panel (UI build S2): top left, at most 200 px high at 1080 p. Rows from the panel's top: the header (the pilot tag in co-op and
        // the condition tag, LoopHud's), ARMOUR, HEAT, the slim HEAVY line, BANDWIDTH with its ticks and their keys under it. The key caps sit on the
        // panel's right edge (CapX): R Trace by armour, Q shoulder by heat, TAB by Bandwidth.
        public const float VitalsX = 40f, VitalsTop = 36f, VitalsW = 490f, VitalsH = 200f;
        public const float BarX = 16f, BarW = 330f, BarH = 32f, CapX = 362f;
        public const float RowHeader = -6f, RowArmour = -42f, RowHeat = -80f, RowHeavy = -116f, RowBw = -140f;
        public const float ScrapY = 250f;                         // the scrap panel's foot, px from the bottom: out of the bottom 20% at 16:9 and 16:10
        public const float ExtractTop = 222f, ExtractW = 820f, ExtractH = 104f;   // the Uplink strip (beat and sub line in one card) top centre
        public const float BossTrackW = 540f, BossTrackX = 118f;  // the boss bar's track, right of the JUGGERNAUT label
        public const float TickH = 10f, TickY = BarH * 0.5f + 2f;   // a Bandwidth tick: a short notch over the bar's top rim (its foot 3 px into the ink edge), never through the word
        public const float WordH = 24f;                              // the bar word's glyph height (24 px letter) centred in the bar
        public static readonly Color Hazard = PInk.Hex("ffc229");                   // WEAK POINT! (canon uplink-boss-banner-v1)
        public static readonly Color SubCyan = PInk.Hex("1aa8c8");                  // the strip's sub line: crew cyan, dark enough for cream paper
        Image bw;
        RectTransform bossRoot; Image bossFill, bossTrack, bossResist; Text bossResistLabel; Text bossWeak; readonly Image[] bossPip = new Image[3]; float bossShown = -1; int bossPhaseShown = -1;   // the boss bar (QA UX-2)
        RectTransform abilRoot, pingRoot; Image pingCard, abilCard, tabCard; Image abilFill, pingFill; Text abilName, pingWord, tabKey;
        Vector2 tabAt;
        RectTransform crosshair, comboRoot, titleRoot, endRoot, combatRoot, arrowsRoot;
        RectTransform p1Root, scrapRoot, hintRoot;      // the street HUD pieces the Netsight map hides (QA UX-2); hintRoot is the TAB cap
        public bool StreetShown { get; private set; } = true;
        public bool KeysLive = true;                    // false while paused, held or typing in the dev console: a key press then is not a refused dash
        // the Uplink strip (GDD-D101, D103; canon uplink-one-name-v1): the beat, its sub line and the charge or Extract fill in one card; the edge
        // arrow toward the point, the hold ring round the crosshair; and the combo's drain bar (GDD-D97). While the boss is up the beat moves to
        // the top line (the wave line's place: there is no wave line at wave 5), so the boss bar keeps its home under it.
        RectTransform extractRoot; Image extractFill, extractArrow, holdRing, holdTrack, comboDrain, subArrow; Text extractText, extractSub, comboStill;
        string shownStrip, shownSub; long shownKey = -1; int shownInside = -1; float stripPop, holdFlash; bool beatOnTop;
        public string StripText => extractRoot.gameObject.activeSelf ? extractText.text : beatOnTop ? shownStrip : null;
        public string SubText => extractRoot.gameObject.activeSelf && extractSub.gameObject.activeSelf ? shownSub : beatOnTop ? shownSub : null;
        public bool StripOnTop => beatOnTop;
        public bool SubArrowShown => subArrow.gameObject.activeInHierarchy;
        public bool HoldRingShown => holdRing.gameObject.activeSelf;
        public float HoldRingFill => holdRing.fillAmount;
        public float StripFill => extractFill.transform.parent.gameObject.activeSelf ? extractFill.fillAmount : -1f;
        // the hold's prompt in the ring (kr0 2026-11-13: "it should be hold E"), the let-go drop and the crew comms (Ui.Comms)
        Text holdLabel; readonly Feel.UplinkVoice holdVoice = new Feel.UplinkVoice(); float dropFrom, dropT = -1f, dropShake;
        Ui.CommsCard comms;
        Ui.EffectsRow effects; Image heatGlow;
        public Ui.EffectsRow Effects => effects;
        public string HoldLabelText => holdLabel.gameObject.activeSelf ? holdLabel.text : null;
        public bool HoldDropping => dropT >= 0f;
        public Ui.CommsCard Comms => comms;
        public bool ExtractArrowShown => extractArrow.gameObject.activeSelf;
        public float ComboDrainFill => comboDrain.fillAmount;
        public bool ComboStillShown => comboStill.gameObject.activeSelf;
        public Color ComboDrainColour => comboDrain.color;
        Image lockMark; float lockT; Vector3 lockAt, mechAt;   // the sniper-lock edge mark (workstream B reads it): where the laser locked, for a moment
        public const float LockMarkTime = 0.6f;
        public bool LockMarkShown => lockMark != null && lockMark.gameObject.activeSelf;
        // the boss banner (canon uplink-boss-banner-v1, lettered JUGGERNAUT): a cream band across the screen as the boss lands, BossBanner.Seconds
        RectTransform bannerRoot; Text bannerText; CanvasGroup bannerGroup; float bannerT = -1f; int bannerFor; Raid bannerRaid;
        public bool BannerShown => bannerRoot.gameObject.activeSelf;
        public string BannerText => bannerText.text;
        public float BannerAlpha => bannerGroup.alpha;
        public RectTransform BannerRoot => bannerRoot;
        public int BannerCount { get; private set; }               // how many times the banner started (tests: once per boss)
        /// The street HUD (armour, heat, scrap, caps, boss bar, pods strip) is drawn while the Netsight map is closed; the map carries its own frame.
        public static bool StreetVisible(Mech m) => !m.InMap;
        /// The local map view's own open state, set by the runner each frame (null: follow the sim's InMap). The sim's InMap lands a tick or more
        /// after the key (and an input delay later in co-op), so the street HUD used to vanish and come back a few frames after the map: part of
        /// kr0's 2026-11-11 "jerkiness". The street HUD follows what is on screen.
        public bool? MapView;
        bool Street(Mech m) => MapView.HasValue ? !MapView.Value : StreetVisible(m);
        readonly List<Image> arrows = new List<Image>();
        float gradeT, toastT, comboPop;
        float bwPulse, prevBw = -1, chipShake, refuseFlash;
        int shownCombo = -1, shownScrap = -1, shownBw = -1; long shownWave = long.MinValue; bool? shownCoop; string shownAbil;
        public Action OnRestart, OnStart;
        public Ui.PartnerCard Partner;                    // net play: the partner's card, arrow and brace tag
        /// The local pilot's slot: the vitals header shows its tag ("P2" in the slot's colour) in co-op only; solo shows no tag.
        public void SetLocalSlot(int slot) { localIdx = slot; pilotTag.text = HudText.PilotTag(slot, true); pilotTag.color = Ui.PartnerCard.SlotColour(slot); }
        public bool TitleShown => titleRoot.gameObject.activeSelf;
        public string GradeText => grade.text; public string ToastText => toast.text;   // tests read what the HUD printed
        public string WaveText => wave.gameObject.activeSelf ? wave.text : null;
        public RectTransform Vitals => p1Root;
        public string ArmourLabel => armorLabel.text; public string HeatLabel => heatLabel.text;
        public Color ArmourColour => armor.color; public Color HeatColour => heat.color;
        public string PilotTagShown => pilotTag.gameObject.activeInHierarchy ? pilotTag.text : null;
        /// Tests: the Bandwidth tick of hand slot i, its x along the bar (null when the slot is closed) and whether it is lit.
        public float? TickX(int i) => bwTick[i].gameObject.activeSelf ? bwTick[i].anchoredPosition.x : (float?)null;
        public bool TickLit(int i) => bwTick[i].gameObject.activeSelf && shownLit[i] == true;
        public string TickKey(int i) => bwTickLabel[i].text;
        public bool TabLit => tabCard.color == PInk.Pink;
        public RectTransform AbilityCap => abilRoot;
        public Color BossFillColour => bossFill.color;
        public string BossLabel { get; private set; }
        public string BossWeakText => bossWeak.text;

        public static HlHud Create()
        {
            var go = new GameObject("HlHud");
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 10;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            go.AddComponent<GraphicRaycaster>();
            var hud = go.AddComponent<HlHud>();
            hud.Build();
            return hud;
        }

        void Build()
        {
            letter = Resources.Load<Font>("Fonts/PatrickHandSC-Regular");
            shout = Resources.Load<Font>("Fonts/Bangers-Regular");
            panel = InkUiArt.Panel(); border = InkUiArt.Panel(1f, false); ring = InkUiArt.Ring(); ringPlain = InkUiArt.Ring(7f, 0, 4f);
            cross = InkUiArt.Cross(); fill = InkUiArt.Fill();
            var paper = PInk.Hex("fbf6ea");

            combatRoot = Node(transform, "Combat");
            // the vitals panel (kr0 2026-11-15, ASSET-057: armour and heat as bars, the Bandwidth meter with them, its ticks)
            var p1 = Img(combatRoot, "P1", panel, paper, new Vector2(VitalsX, -VitalsTop), new Vector2(VitalsW, VitalsH), new Vector2(0, 1));
            p1Root = p1.rectTransform;
            pilotTag = Label(p1Root, "P1", shout, 26, Ui.PartnerCard.SlotColour(0), Vector2.zero, 0f);
            SideText(pilotTag, new Vector2(0, 1), new Vector2(60, 30), new Vector2(BarX, RowHeader), TextAnchor.MiddleLeft); pilotTag.gameObject.SetActive(false);
            armor = VBar(p1Root, "ARMOUR", PInk.Pink, RowArmour, out armorLabel);
            heat = VBar(p1Root, "HEAT", HudText.HeatCool, RowHeat, out heatLabel);
            { // the heavy: a slim line, its state beside it
                var tr = Img(p1Root, "HEAVY", null, new Color(0.08f, 0.07f, 0.12f, 0.28f), new Vector2(BarX, RowHeavy - 8f), new Vector2(236f, 10f), new Vector2(0, 1));
                atb = Img(tr.rectTransform, "Fill", fill, PInk.Cyan, Vector2.zero, Vector2.zero, Vector2.zero); Stretch(atb, 0f);
                atbLabel = Label(p1Root, "HEAVY", letter, 22, PInk.Ink0, Vector2.zero, 0f);
                SideText(atbLabel, new Vector2(0, 1), new Vector2(VitalsW - BarX - 256f, 26f), new Vector2(BarX + 248f, RowHeavy), TextAnchor.MiddleLeft);
            }
            bw = VBar(p1Root, "BANDWIDTH", PInk.Cyan, RowBw, out bwLabel);
            var bwTrack = (RectTransform)bw.rectTransform.parent;
            for (int i = 0; i < Loadout.HandSize; i++)
            {
                var tk = Img(bwTrack, "tick" + (i + 1), null, PInk.Ink0, Vector2.zero, new Vector2(5, TickH), new Vector2(0, 0.5f));   // on the top rim, clear of the BANDWIDTH word
                tk.rectTransform.pivot = new Vector2(0.5f, 0.5f); bwTick[i] = tk.rectTransform; bwTickImg[i] = tk;
                var tl = Label(bwTrack, (i + 1).ToString(), shout, 24, PInk.Ink0, Vector2.zero, 0f);
                var tr = tl.rectTransform; tr.anchorMin = tr.anchorMax = Vector2.zero; tr.pivot = new Vector2(0.5f, 1f); tr.sizeDelta = new Vector2(30, 26); bwTickLabel[i] = tl;
                tk.gameObject.SetActive(false); tl.gameObject.SetActive(false);
            }

            arrowsRoot = Node(combatRoot, "Arrows");
            lockMark = Img(arrowsRoot, "SniperLock", ringPlain, Hardlight.Runtime.Feel.HlPalette.GovGlow, Vector2.zero, new Vector2(86, 86), new Vector2(0.5f, 0.5f)); lockMark.gameObject.SetActive(false);
            extractArrow = Img(arrowsRoot, "ExtractArrow", Hardlight.Runtime.Ui.NetsightArt.Beacon(), PInk.Cyan, Vector2.zero, new Vector2(64, 64), new Vector2(0.5f, 0.5f)); extractArrow.gameObject.SetActive(false);
            crosshair = Node(combatRoot, "Crosshair");
            crossRing = Img(crosshair, "Ring", ring, PInk.Pink, Vector2.zero, new Vector2(120, 120), new Vector2(0.5f, 0.5f));
            Img(crosshair, "Cross", cross, Color.white, Vector2.zero, new Vector2(96, 96), new Vector2(0.5f, 0.5f));
            holdTrack = Img(crosshair, "HoldTrack", ringPlain, new Color(0.08f, 0.07f, 0.12f, 0.45f), Vector2.zero, new Vector2(190, 190), new Vector2(0.5f, 0.5f));
            holdRing = Img(crosshair, "Hold", ringPlain, PInk.Cyan, Vector2.zero, new Vector2(190, 190), new Vector2(0.5f, 0.5f));
            holdRing.type = Image.Type.Filled; holdRing.fillMethod = Image.FillMethod.Radial360; holdRing.fillOrigin = (int)Image.Origin360.Top; holdRing.fillClockwise = true;
            holdRing.gameObject.SetActive(false); holdTrack.gameObject.SetActive(false);
            holdLabel = Label(crosshair, ExtractHud.HoldPrompt, shout, 40, PInk.Cyan, new Vector2(0, 128), 3f); holdLabel.rectTransform.sizeDelta = new Vector2(320, 56);
            holdLabel.gameObject.SetActive(false);
            timing = Img(crosshair, "Timing", ringPlain, PInk.Pink, Vector2.zero, new Vector2(120, 120), new Vector2(0.5f, 0.5f));
            grade = Label(crosshair, "PERFECT!", shout, 72, PInk.Pink, new Vector2(0, -120), 4f);
            grade.rectTransform.localRotation = Quaternion.Euler(0, 0, -6);

            { // the tip card (workstream C1): centred like the crosshair, placed under it by TipCard.Place
                var ghostA = Img(combatRoot, "TipGhostA", panel, new Color(PInk.Pink.r, PInk.Pink.g, PInk.Pink.b, 0.55f), Vector2.zero, new Vector2(Ui.TipCard.Width, Ui.TipCard.Height), new Vector2(0.5f, 0.5f));
                var ghostB = Img(combatRoot, "TipGhostB", panel, new Color(PInk.Cyan.r, PInk.Cyan.g, PInk.Cyan.b, 0.55f), Vector2.zero, new Vector2(Ui.TipCard.Width, Ui.TipCard.Height), new Vector2(0.5f, 0.5f));
                ghostA.gameObject.SetActive(false); ghostB.gameObject.SetActive(false);
                var tip = Img(combatRoot, "Tip", panel, paper, Vector2.zero, new Vector2(Ui.TipCard.Width, Ui.TipCard.Height), new Vector2(0.5f, 0.5f));
                var cg = tip.gameObject.AddComponent<CanvasGroup>(); cg.interactable = false; cg.blocksRaycasts = false;
                var t = Label(tip.rectTransform, "", letter, 30, PInk.Ink0, Vector2.zero, 0f); t.rectTransform.sizeDelta = new Vector2(Ui.TipCard.Width - 40f, Ui.TipCard.Height - 10f); t.horizontalOverflow = HorizontalWrapMode.Wrap;
                var cur = Img(tip.rectTransform, "Cursor", null, PInk.Pink, new Vector2(-24, 18), new Vector2(16, 24), new Vector2(1, 0));   // the block cursor, bottom right of the box
                cur.gameObject.SetActive(false);
                tipCard = new Ui.TipCard(tip.rectTransform, t, cg); tipCard.Dress(tip, cur, ghostA, ghostB, paper); tip.gameObject.SetActive(false);
            }
            // the key caps on the vitals panel's right edge (UI build S2: the Trace card, the shoulder card and the TAB NETSIGHT card left the bottom):
            // R Trace by the armour bar, Q shoulder by the heat bar (only when a part is fitted in the Shoulder slot), TAB by the Bandwidth bar
            pingCard = Cap("PingChip", "R", "TRACE", RowArmour, 40f, out pingFill, out _, out pingWord); pingRoot = pingCard.rectTransform;
            abilCard = Cap("Ability", "Q", "", RowHeat, 40f, out abilFill, out _, out abilName); abilRoot = abilCard.rectTransform; abilRoot.gameObject.SetActive(false);
            tabCard = Cap("NetHint", "TAB", "", RowBw, 64f, out var tabFill, out tabKey, out _); hintRoot = tabCard.rectTransform; tabAt = hintRoot.anchoredPosition;
            tabFill.transform.parent.gameObject.SetActive(false); hintImg = tabCard; paperTint = CardIdle;
            effects = Ui.EffectsRow.Create(combatRoot);          // active effects under the vitals (GDD-D107)
            { var ht = (RectTransform)heat.rectTransform.parent; heatGlow = Img(ht, "OverclockGlow", border, PInk.Pink, Vector2.zero, Vector2.zero, new Vector2(0, 0)); var g = heatGlow.rectTransform; g.anchorMin = Vector2.zero; g.anchorMax = Vector2.one; g.offsetMin = new Vector2(-9, -9); g.offsetMax = new Vector2(9, 9); heatGlow.enabled = false; }
            Partner = Ui.PartnerCard.Create(combatRoot);
            { // crew comms (Ui.Comms): top left under the effects, never over the crosshair
                var cc = Img(combatRoot, "Comms", panel, paper, Ui.CommsCard.At, new Vector2(Ui.CommsCard.Width, Ui.CommsCard.Height), new Vector2(0, 1));
                var tag = Img(cc.rectTransform, "Tag", null, PInk.Pink, new Vector2(14, 0), new Vector2(118, 40), new Vector2(0, 0.5f));
                Label(tag.rectTransform, Ui.CommsLines.Tag, shout, 28, Color.white, Vector2.zero, 0f).rectTransform.sizeDelta = new Vector2(118, 40);
                var ct = Label(cc.rectTransform, "", letter, 32, PInk.Ink0, new Vector2(70, 0), 0f);
                ct.rectTransform.sizeDelta = new Vector2(Ui.CommsCard.Width - 170f, Ui.CommsCard.Height - 8f); ct.alignment = TextAnchor.MiddleLeft;
                ct.horizontalOverflow = HorizontalWrapMode.Wrap; ct.supportRichText = true;
                var cur = Img(cc.rectTransform, "Cursor", null, PInk.Pink, new Vector2(-20, 16), new Vector2(14, 22), new Vector2(1, 0));
                cur.gameObject.SetActive(false);
                comms = new Ui.CommsCard(cc.rectTransform, ct, cur);
            }
            comboRoot = Node(combatRoot, "Combo");
            comboRoot.anchorMin = comboRoot.anchorMax = new Vector2(1, 1); comboRoot.anchoredPosition = new Vector2(-150, -90);
            Label(comboRoot, "COMBO", shout, 60, Color.white, new Vector2(0, 30), 4f);
            comboX = Label(comboRoot, "x2", shout, 110, Color.white, new Vector2(0, -50), 5f);
            comboRoot.localRotation = Quaternion.Euler(0, 0, 4);
            { // the combo's drain bar under the number (GDD-D97): empties as the combo timer runs; orange with STILL x2 while the mech stands still
                var tr = Img(comboRoot, "DrainTrack", null, new Color(0.08f, 0.07f, 0.12f, 0.45f), new Vector2(0, -128), new Vector2(240, 14), new Vector2(0.5f, 0.5f));
                comboDrain = Img(tr.rectTransform, "Drain", fill, Color.white, Vector2.zero, Vector2.zero, new Vector2(0, 0));
                var f = comboDrain.rectTransform; f.anchorMin = Vector2.zero; f.anchorMax = Vector2.one; f.offsetMin = f.offsetMax = Vector2.zero; comboDrain.type = Image.Type.Filled; comboDrain.fillMethod = Image.FillMethod.Horizontal;
                comboStill = Label(comboRoot, ExtractHud.StillText, shout, 30, PInk.Orange, new Vector2(0, -162), 3f); comboStill.gameObject.SetActive(false);
            }

            // the top line: WAVE n/4 · k LEFT in waves 1 to 4 (HudText.WaveLine), the boss beat at wave 5 (ExtractHud.OnTop)
            wave = Label(combatRoot, "", shout, 52, paper, Vector2.zero, 3f);
            Anchor(wave.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -60));
            // the boss bar, top centre under the top line: JUGGERNAUT, its health in State red, a notch at each phase change, three phase pips,
            // WEAK POINT! in hazard yellow beside the core while a window is open (QA UX-2; canon uplink-boss-banner-v1 lettered JUGGERNAUT, one bar)
            {
                var bp = Img(combatRoot, "Boss", panel, paper, new Vector2(0, -222), new Vector2(Ui.BossBarPlace.BarW, Ui.BossBarPlace.BarH), new Vector2(0.5f, 1)); bossRoot = bp.rectTransform; bossTrack = bp;
                var lbl = Label(bossRoot, Ui.PlayerWords.Juggernaut, shout, 34, Hardlight.Runtime.Feel.HlPalette.GovRed, Vector2.zero, 0f); BossLabel = lbl.text;
                { var r = lbl.rectTransform; r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 0.5f); r.anchoredPosition = new Vector2(18, 8); r.sizeDelta = new Vector2(220, 46); lbl.alignment = TextAnchor.MiddleLeft; }
                var tr = Img(bossRoot, "Track", null, new Color(0.08f, 0.07f, 0.12f, 0.35f), new Vector2(BossTrackX, 0), new Vector2(BossTrackW, 30), new Vector2(0.5f, 0.5f));
                bossFill = Img(tr.rectTransform, "Fill", fill, Hardlight.Runtime.Feel.HlPalette.GovRed, Vector2.zero, Vector2.zero, new Vector2(0, 0));
                { var f = bossFill.rectTransform; f.anchorMin = Vector2.zero; f.anchorMax = Vector2.one; f.offsetMin = f.offsetMax = Vector2.zero; bossFill.type = Image.Type.Filled; bossFill.fillMethod = Image.FillMethod.Horizontal; }
                foreach (float share in new[] { HlRoster.BossPhase3, HlRoster.BossPhase2 })
                {
                    var n = Img(tr.rectTransform, "Notch", null, PInk.Ink0, new Vector2(BossTrackW * share, 0), new Vector2(5, 44), new Vector2(0, 0.5f));
                    n.rectTransform.anchorMin = n.rectTransform.anchorMax = new Vector2(0, 0.5f); n.rectTransform.anchoredPosition = new Vector2(BossTrackW * share, 0);
                }
                for (int i = 0; i < 3; i++) bossPip[i] = Img(bossRoot, "Phase" + (i + 1), Hardlight.Runtime.Ui.NetsightArt.Disc(), PInk.Hex("a39d93"), new Vector2(-Ui.BossBarPlace.BarW * 0.5f + 30 + i * 26, -24), new Vector2(16, 16), new Vector2(0.5f, 0.5f));
                // WEAK POINT! floats beside the chest core (Ui.BossBarPlace.WeakAt), so it lives on the combat root in canvas pixels from the bottom left
                bossWeak = Label(combatRoot, "WEAK POINT!", shout, 54, Hazard, Vector2.zero, 4f);
                { var w = bossWeak.rectTransform; w.anchorMin = w.anchorMax = Vector2.zero; w.pivot = new Vector2(0.5f, 0.5f); w.sizeDelta = new Vector2(Ui.BossBarPlace.WeakW, Ui.BossBarPlace.WeakH); }
                // the Blackout resist: a cyan strip along the track's foot and a RESISTED label that drains over the boss's 3 s shut-off, so the shrug reads as resistance (GF-2)
                bossResist = Img(bossRoot, "Resist", null, PInk.Cyan, new Vector2(BossTrackX, -11), new Vector2(BossTrackW, 8), new Vector2(0.5f, 0.5f));
                { var rr = bossResist.rectTransform; rr.pivot = new Vector2(0f, 0.5f); rr.anchoredPosition = new Vector2(BossTrackX - BossTrackW * 0.5f, -11); }   // drains from the right, so it is sized, not filled
                bossResistLabel = Label(bossRoot, "RESISTED", shout, 22, PInk.Cyan, new Vector2(BossTrackX, 2), 3f); bossResistLabel.rectTransform.sizeDelta = new Vector2(300, 30);
                bossResist.gameObject.SetActive(false); bossResistLabel.gameObject.SetActive(false);
                bossRoot.gameObject.SetActive(false); bossWeak.gameObject.SetActive(false);
            }
            { // the Uplink strip: where the boss bar sits (the boss bar is never up while it shows: its beat goes to the top line); the beat, the sub
              // line under it in the same card, the charge or Extract fill along its foot; the sub's ahead arrow (the fonts have no triangle)
                var xp = Img(combatRoot, "Extract", panel, paper, new Vector2(0, -ExtractTop), new Vector2(ExtractW, ExtractH), new Vector2(0.5f, 1)); extractRoot = xp.rectTransform;
                extractText = Label(extractRoot, "", shout, 40, PInk.Ink0, new Vector2(0, 20), 0f); extractText.rectTransform.sizeDelta = new Vector2(ExtractW - 40f, 50);
                extractSub = Label(extractRoot, "", shout, 30, SubCyan, new Vector2(0, -22), 0f); extractSub.rectTransform.sizeDelta = new Vector2(ExtractW - 40f, 38);
                subArrow = Img(extractSub.rectTransform, "Ahead", Hardlight.Runtime.Ui.NetsightArt.Beacon(), SubCyan, Vector2.zero, new Vector2(30, 30), new Vector2(0.5f, 0.5f)); subArrow.gameObject.SetActive(false);
                var tr = Img(extractRoot, "Track", null, new Color(0.08f, 0.07f, 0.12f, 0.3f), new Vector2(0, 8), new Vector2(ExtractW - 60f, 10), new Vector2(0.5f, 0));
                tr.rectTransform.anchorMin = tr.rectTransform.anchorMax = new Vector2(0.5f, 0); tr.rectTransform.pivot = new Vector2(0.5f, 0); tr.rectTransform.anchoredPosition = new Vector2(0, 8);
                extractFill = Img(tr.rectTransform, "Fill", fill, PInk.Cyan, Vector2.zero, Vector2.zero, new Vector2(0, 0));
                { var f = extractFill.rectTransform; f.anchorMin = Vector2.zero; f.anchorMax = Vector2.one; f.offsetMin = f.offsetMax = Vector2.zero; extractFill.type = Image.Type.Filled; extractFill.fillMethod = Image.FillMethod.Horizontal; }
                tr.gameObject.SetActive(false);
                extractRoot.gameObject.SetActive(false); extractSub.gameObject.SetActive(false);
            }
            { // the boss banner: a cream band across the screen, JUGGERNAUT in State red, BossBanner.Seconds from the landing (the juicer slams it)
                var bn = Img(combatRoot, "BossBanner", panel, paper, new Vector2(0, 90), new Vector2(2700, 230), new Vector2(0.5f, 0.5f)); bannerRoot = bn.rectTransform;
                bannerRoot.localRotation = Quaternion.Euler(0, 0, 3f);
                bannerGroup = bn.gameObject.AddComponent<CanvasGroup>(); bannerGroup.interactable = false; bannerGroup.blocksRaycasts = false;
                bannerText = Label(bannerRoot, BossBanner.Word, shout, 170, BossBanner.Colour, new Vector2(0, 4), 5f);
                bannerText.rectTransform.localRotation = Quaternion.Euler(0, 0, 4f);
                bannerRoot.gameObject.SetActive(false);
            }
            toast = Label(combatRoot, "", letter, 46, paper, Vector2.zero, 3f);
            Anchor(toast.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -192));   // between the contract strip (to -164) and the boss bar (from -222); the 46 pt line is about 56 px tall (QA UX-3)
            var sp = Img(combatRoot, "Scrap", panel, paper, new Vector2(-40, ScrapY), new Vector2(300, 80), new Vector2(1, 0));   // bottom right, above the bottom 20% (UI build S2)
            scrapRoot = sp.rectTransform;
            scrap = Label(sp.rectTransform, "SCRAP 0", shout, 50, PInk.Ink0, Vector2.zero, 0f); scrap.rectTransform.sizeDelta = new Vector2(280, 72);   // inside its panel

            // title card
            titleRoot = Node(transform, "Title");
            Img(titleRoot, "Shade", null, new Color(0.08f, 0.07f, 0.16f, 0.72f), Vector2.zero, new Vector2(4000, 3000), new Vector2(0.5f, 0.5f));
            var tp = Img(titleRoot, "Card", panel, paper, new Vector2(0, 40), new Vector2(1060, 560), new Vector2(0.5f, 0.5f));
            Label(tp.rectTransform, Brand.Wordmark(), shout, 120, PInk.Ink0, new Vector2(0, 170), 0f);
            Label(tp.rectTransform, "HARDLIGHT RAID", shout, 84, PInk.Pink, new Vector2(0, 60), 3f);
            Label(tp.rectTransform, "Drop into the district. Hold the street, break the deck, survive five waves.\nExtract with the scrap. Die and it is gone.",
                letter, 34, PInk.Ink0, new Vector2(0, -50), 0f);
            Button(tp.rectTransform, "DROP IN", new Vector2(0, -190), () => OnStart?.Invoke());

            // end panel
            endRoot = Node(transform, "End");
            Img(endRoot, "Shade", null, new Color(0.08f, 0.07f, 0.16f, 0.6f), Vector2.zero, new Vector2(4000, 3000), new Vector2(0.5f, 0.5f));
            var ep = Img(endRoot, "Card", panel, paper, new Vector2(0, 20), new Vector2(980, 460), new Vector2(0.5f, 0.5f));
            endTitle = Label(ep.rectTransform, "EXTRACTED", shout, 110, PInk.Pink, new Vector2(0, 120), 4f);
            endBody = Label(ep.rectTransform, "", letter, 38, PInk.Ink0, new Vector2(0, 0), 0f);
            Button(ep.rectTransform, "RESTART", new Vector2(0, -140), () => OnRestart?.Invoke());
            endRoot.gameObject.SetActive(false);
        }

        // A key cap on the vitals panel's right edge: the key in a small ink panel with a cooldown fill behind it and a word to its right.
        // Pivot in the middle so the nudge wiggle turns it about its centre.
        Image Cap(string name, string key, string word, float row, float w, out Image capFill, out Text keyText, out Text wordText)
        {
            var c = Img(combatRoot, name, panel, CardIdle, Vector2.zero, new Vector2(w, BarH), new Vector2(0, 1));
            var rt = c.rectTransform; rt.pivot = new Vector2(0.5f, 0.5f); rt.anchoredPosition = new Vector2(VitalsX + CapX + w * 0.5f, -VitalsTop + row - BarH * 0.5f);
            var tr = Img(rt, "FillTrack", null, new Color(0f, 0f, 0f, 0f), Vector2.zero, Vector2.zero, Vector2.zero);
            { var t = tr.rectTransform; t.anchorMin = Vector2.zero; t.anchorMax = Vector2.one; t.offsetMin = new Vector2(4, 4); t.offsetMax = new Vector2(-4, -4); }
            capFill = Img(tr.rectTransform, "Fill", fill, PInk.Cyan, Vector2.zero, Vector2.zero, Vector2.zero); Stretch(capFill, 0f);
            keyText = Label(rt, key, shout, key.Length > 1 ? 22 : 26, PInk.Ink0, Vector2.zero, 0f); keyText.rectTransform.sizeDelta = new Vector2(w, BarH);
            wordText = Label(rt, word, letter, 22, PInk.Ink0, Vector2.zero, 0f);
            { var t = wordText.rectTransform; t.anchorMin = t.anchorMax = new Vector2(1f, 0.5f); t.pivot = new Vector2(0f, 0.5f); t.anchoredPosition = new Vector2(6, 1); t.sizeDelta = new Vector2(VitalsW - CapX - w - 10f, BarH); wordText.alignment = TextAnchor.MiddleLeft; }
            return c;
        }

        // A vitals bar: a white ink track, the fill inside it, its word (ARMOUR, HEAT, BANDWIDTH n) on the left.
        Image VBar(RectTransform parent, string label, Color c, float y, out Text lbl)
        {
            var track = Img(parent, label, panel, Color.white, new Vector2(BarX, y), new Vector2(BarW, BarH), new Vector2(0, 1));
            var f = Img(track.rectTransform, "Fill", fill, c, Vector2.zero, Vector2.zero, Vector2.zero); Stretch(f, 4f); f.fillAmount = 1f;
            var edge = Img(track.rectTransform, "Edge", border, Color.white, Vector2.zero, Vector2.zero, new Vector2(0, 0));
            edge.rectTransform.anchorMax = Vector2.one; edge.rectTransform.sizeDelta = Vector2.zero;
            lbl = Label(track.rectTransform, label, letter, 24, PInk.Ink0, Vector2.zero, 0f);
            var t = lbl.rectTransform; t.anchorMin = t.anchorMax = t.pivot = new Vector2(0, 0.5f); t.anchoredPosition = new Vector2(10, 1); t.sizeDelta = new Vector2(BarW - 20f, BarH); lbl.alignment = TextAnchor.MiddleLeft;
            return f;
        }

        static void Stretch(Image img, float inset)
        {
            var r = img.rectTransform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = new Vector2(inset, inset); r.offsetMax = new Vector2(-inset, -inset);
            img.type = Image.Type.Filled; img.fillMethod = Image.FillMethod.Horizontal;
        }

        /// A modal (the in-raid Settings drawer) is over the raid: the whole HUD canvas hides, vitals included (U2).
        public void SetModal(bool on) { var c = GetComponent<Canvas>(); if (c.enabled == on) c.enabled = !on; }
        public bool VitalsShown => GetComponent<Canvas>().enabled && p1Root.gameObject.activeInHierarchy;

        public void ShowTitle(bool on) { titleRoot.gameObject.SetActive(on); combatRoot.gameObject.SetActive(!on); }

        public void ShowEnd(Raid r)
        {
            endRoot.gameObject.SetActive(r != null && r.State != RaidState.Playing);
            if (r == null || r.State == RaidState.Playing) return;
            bool won = r.State == RaidState.Extracted;
            endTitle.text = won ? "EXTRACTED!" : "MECH DESTROYED";
            endTitle.color = won ? PInk.Cyan : PInk.Pink;
            int kills = 0; foreach (var m in r.Mechs) kills += m.Kills;
            endBody.text = won
                ? $"Five waves held. You banked {r.Banked} scrap.\n{kills} kills, {r.District.Broken + r.District.Fallen} pieces of the district down, {r.Clock:0} s."
                : $"Down on wave {r.Wave} of {RulesProfile.Default.Waves.Length}. The scrap you carried is lost.\n{kills} kills, {r.Clock:0} s.";
        }

        int localIdx;   // the local pilot's mech, set each Tick: only their refused casts toast

        // noGrade: the Perfect heavy that chained into a Tandem this tick (HlRunner): TANDEM is its grade, so the PERFECT line stays off, but the
        // tips and everything else still see it.
        public void OnEvent(in HlEvent e, bool noGrade = false)
        {
            // a partner's own feedback (their heavy grade, refusals, overheat, combo, casts) never prints on my HUD (kr0, 2026-11-07)
            comms?.Feed(e, Feel.FeelSettings.Reduced);                     // the crew's comms: before the partner filter
            switch (holdVoice.Note(e, localIdx))
            {
                case Feel.UplinkBeat.Drop: dropFrom = Mathf.Max(dropFrom, holdVoice.DropFrom); dropT = 0f; dropShake = 1f; break;   // the let-go: the fill drains, the ring shakes
                case Feel.UplinkBeat.Lock: dropT = -1f; break;
            }
            if (PilotScope.IsOther(e, localIdx) || (e.Type == HlEv.TickBoom && PilotScope.IsOtherB(e, localIdx))) return;
            tips?.Feed(e);
            switch (e.Type)
            {
                case HlEv.Heavy:
                    if (noGrade) break;
                    grade.text = e.G == Grade.Perfect ? "PERFECT!" : e.G == Grade.Good ? "GOOD" : "MISS";
                    grade.color = e.G == Grade.Perfect ? PInk.Pink : e.G == Grade.Good ? PInk.Cyan : PInk.Hex("a39d93");
                    gradeT = 0.8f; break;
                case HlEv.HeavyDenied: Toast("Heavy not charged"); break;
                case HlEv.DashDenied: if (e.B == 4) break; Toast(e.B == 2 ? "Overheated: no dash" : e.B == 1 ? $"Dash cooling: {e.V:0.0} s" : "Air dash used: land first"); refuseFlash = 1f; break;
                case HlEv.JetDenied: if (e.B == 4) break; Toast(e.B == 2 ? "Overheated: no jets" : e.B == 1 ? $"Jets cooling: {e.V:0.0} s" : "Jets spent: land first"); refuseFlash = 1f; break;
                case HlEv.TickBoom: if (!Hardlight.Runtime.Feel.FeelSettings.Reduced) refuseFlash = 1f; break;       // the blast flashes the heat bar
                case HlEv.BeamOff: if (e.B == 1) Toast("Beam dry: recharging"); break;
                case HlEv.Extracted: if (e.B > 0) Toast(HlGame.CubesLostLine(e.B)); break;
                case HlEv.Activated: holdFlash = 1f; break;                       // the ring flashes white as the boss comes
                case HlEv.ChargeStart: tips?.ZoneChargeStarted(); stripPop = 1f; break;
                case HlEv.ExtractOpen: stripPop = 1f; break;
                case HlEv.Combo: comboPop = 1f; break;
                case HlEv.SniperLock:                                    // a lock on a point within the hit radius of my mech: an edge mark toward the sniper's eye
                    { float dx = e.X2 - mechAt.x, dy = e.Y2 - mechAt.y, dz = e.Z2 - mechAt.z; if (dx * dx + dy * dy + dz * dz < 9f * HlRoster.SniperHitR * HlRoster.SniperHitR) { lockAt = new Vector3(e.X, e.Y, e.Z); lockT = LockMarkTime; } }
                    break;
                case HlEv.WaveStart: { var w = HudText.WaveToast(e.A, RulesProfile.Default.Waves.Length); if (w != null) Toast(w); break; }      // wave 5 is the boss's: the banner says it
                case HlEv.WaveCleared: { var w = HudText.ClearedToast(e.A, RulesProfile.Default.Waves.Length); if (w != null) Toast(w); break; }
                case HlEv.Overheat: Toast("Overheated: guns locked"); break;
                case HlEv.EnemySpawn: if (e.V > 0) Toast("Elite walker inbound"); break;
                case HlEv.EnemyOff:
                    if (Hardlight.Runtime.Feel.OffLook.HintDue(PlayerPrefs.GetInt(Hardlight.Runtime.Feel.OffLook.HintKey, 0) == 1, e.B))
                    { PlayerPrefs.SetInt(Hardlight.Runtime.Feel.OffLook.HintKey, 1); PlayerPrefs.Save(); Toast(Hardlight.Runtime.Feel.OffLook.HintText); }
                    break;
                case HlEv.CrateOpened: Toast($"Salvage crate: {ItemInfo.ItemName(e.B)}. Extract to keep it"); break;
                case HlEv.PowerDenied: if (e.A != localIdx) break; Toast(e.V >= 2 ? "Trace cooling down" : "You need more bandwidth"); chipShake = 0.3f; break;
                case HlEv.PowerCast: { var pw = (Power)e.B; var nm = NetsightView.Name(pw); Toast(nm.Substring(0, 1) + nm.Substring(1).ToLowerInvariant()); break; }
            }
        }

        // The boss bar: shown only while a boss is alive. JUGGERNAUT; the fill is its health share in State red (it was crew pink); the notches mark
        // the phase changes; the pips show the phase; a WEAK POINT! flash in hazard yellow (and a hotter red fill) runs while the weak-point window
        // is open, so the player sees when hits count double.
        // Ship check QA-1, round 2: the bar takes a free band (Ui.BossBarPlace.Choose) clear of the boss's head-to-core column and of the
        // HUD pieces that are up (BusyFor), and WEAK POINT sits beside the core.
        float bossY = -1f;
        readonly List<Rect> busy = new List<Rect>(12);
        public Rect BossBarRect => Ui.BossBarPlace.BarAt(bossY, ((RectTransform)transform).rect.size);
        public Vector2 BossWeakAt => bossWeak.rectTransform.anchoredPosition;
        public bool BossWeakShown => bossWeak.gameObject.activeSelf;

        /// Which HUD pieces are up, for BusyFor.
        public struct HudUp { public bool Vitals, Scrap, Tip, Extract, Comms, Partner; public int Effects; public Vector2 TipAt; }

        /// The canvas rects (bottom-left origin) of the HUD pieces that are up, from the same numbers Build lays them out with. The toast and
        /// the contract strip are left out: they come and go in seconds and the bar must not dance round them.
        public static void BusyFor(Vector2 canvas, in HudUp up, List<Rect> into)
        {
            into.Clear();
            float cx = canvas.x * 0.5f, cy = canvas.y * 0.5f;
            if (up.Vitals) into.Add(VitalsRect(canvas));                                   // the panel with its key caps (they sit inside its width)
            if (up.Scrap) into.Add(new Rect(canvas.x - 40f - 300f, ScrapY, 300f, 80f));
            if (up.Tip) into.Add(new Rect(cx + up.TipAt.x - Ui.TipCard.Width * 0.5f, cy + up.TipAt.y - Ui.TipCard.Height * 0.5f, Ui.TipCard.Width, Ui.TipCard.Height));
            if (up.Extract) into.Add(new Rect(cx - ExtractW * 0.5f, canvas.y - ExtractTop - ExtractH, ExtractW, ExtractH));   // the strip, its sub line inside it
            for (int i = 0; i < up.Effects && i < Ui.EffectChips.Capacity; i++) { var e = Ui.EffectChips.RectOf(i); into.Add(new Rect(e.x, canvas.y + e.y, e.width, e.height)); }
            if (up.Comms) into.Add(new Rect(Ui.CommsCard.At.x, canvas.y + Ui.CommsCard.At.y - Ui.CommsCard.Height, Ui.CommsCard.Width, Ui.CommsCard.Height));
            if (up.Partner) into.Add(new Rect(Ui.PartnerCard.At.x, canvas.y + Ui.PartnerCard.At.y - Ui.PartnerCard.Size.y, Ui.PartnerCard.Size.x, Ui.PartnerCard.Size.y));
        }

        /// The vitals panel in canvas pixels (bottom-left origin).
        public static Rect VitalsRect(Vector2 canvas) => new Rect(VitalsX, canvas.y - VitalsTop - VitalsH, VitalsW, VitalsH);

        HudUp LiveUp() => new HudUp
        {
            Vitals = p1Root.gameObject.activeInHierarchy, Scrap = scrapRoot.gameObject.activeInHierarchy,
            Tip = tipCard != null && tipCard.Visible, TipAt = tipCard != null ? tipCard.At : Vector2.zero, Extract = extractRoot.gameObject.activeInHierarchy,
            Comms = comms != null && comms.Visible, Effects = effects != null ? effects.Shown : 0, Partner = Partner != null && Partner.CardShown,
        };

        void PlaceBossBar(Enemy boss, Camera cam)
        {
            var canvas = ((RectTransform)transform).rect.size;
            Ui.BossBarPlace.Points(boss, out var core, out var head);
            var live = BossView.Live;
            if (live != null && live.EnemyId == boss.Id && live.CoreWorld(out var real)) core = real;
            Rect col = new Rect(); Vector2 coreAt = default; float corePx = 0f;
            if (cam != null) col = Ui.BossBarPlace.Column(core, head, boss.R, cam.transform.position, cam.transform.rotation, cam.fieldOfView, canvas, out coreAt, out corePx);
            BusyFor(canvas, LiveUp(), busy);
            float y = Ui.BossBarPlace.Choose(bossY < 0f ? Ui.BossBarPlace.TopY(canvas) : bossY, col, canvas, busy);
            if (!Mathf.Approximately(y, bossY))
            {
                bossY = y;
                bossRoot.anchorMin = bossRoot.anchorMax = new Vector2(0.5f, 0f); bossRoot.pivot = new Vector2(0.5f, 0f);
                bossRoot.anchoredPosition = new Vector2(0f, y);
            }
            var bar = Ui.BossBarPlace.BarAt(bossY, canvas);
            bool onCanvas = col.width > 0f && coreAt.x > 0f && coreAt.x < canvas.x && coreAt.y > 0f && coreAt.y < canvas.y;
            bossWeak.rectTransform.anchoredPosition = onCanvas ? Ui.BossBarPlace.WeakAt(coreAt, corePx, bar, canvas) : Ui.BossBarPlace.WeakBesideBar(bar, canvas);
        }

        void TickBossBar(Raid r, bool show, Camera cam = null)
        {
            Enemy boss = null;
            foreach (var e in r.Enemies) if (e.Alive && e.Kind == EnemyKind.Boss) { boss = e; break; }
            bool on = boss != null && show;
            if (bossRoot.gameObject.activeSelf != on) bossRoot.gameObject.SetActive(on);
            if (!on) { bossShown = -1; bossPhaseShown = -1; bossWeak.gameObject.SetActive(false); return; }
            PlaceBossBar(boss, cam);
            float share = Mathf.Clamp01(boss.Hp / Mathf.Max(1f, boss.MaxHp));
            bossFill.fillAmount = share;
            bool resist = boss.Off > 0f;
            if (bossResist.gameObject.activeSelf != resist) { bossResist.gameObject.SetActive(resist); bossResistLabel.gameObject.SetActive(resist); }
            if (resist) bossResist.rectTransform.sizeDelta = new Vector2(BossTrackW * Hardlight.Runtime.Feel.OffLook.ResistShare(boss.Off), 8f);
            if (boss.Phase != bossPhaseShown) { bossPhaseShown = boss.Phase; for (int i = 0; i < 3; i++) bossPip[i].color = i + 1 < boss.Phase ? PInk.Hex("5b564e") : i + 1 == boss.Phase || (boss.Phase == 0 && i == 0) ? Hardlight.Runtime.Feel.HlPalette.GovRed : PInk.Hex("a39d93"); }
            bool weak = boss.Weak > 0f;
            bool calm = Hardlight.Runtime.Feel.FeelSettings.Reduced;
            float blink = weak ? (calm ? 1f : 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 18f)) : 0f;
            if (bossWeak.gameObject.activeSelf != weak) bossWeak.gameObject.SetActive(weak);
            if (weak) { bossWeak.color = Color.Lerp(Hazard, Color.white, 0.6f * blink); bossWeak.rectTransform.localScale = Vector3.one * (calm ? 1f : 1f + 0.08f * blink); }
            bossFill.color = BossBanner.Fill(weak ? blink : 0f);
        }

        // The combo's drain bar (GDD-D97): what is left of the combo timer, drawn between ticks; orange and STILL x2 while the mech stands still.
        void TickCombo(Raid r, Mech m, float alpha)
        {
            if (!comboRoot.gameObject.activeSelf) return;
            comboDrain.fillAmount = ExtractHud.ComboFill(m, r.Rules, alpha * FixedClock.Dt);
            bool fast = ExtractHud.ComboDrainFast(m);
            comboDrain.color = ExtractHud.DrainColour(fast);
            bool label = ExtractHud.StillLabel(m);       // hidden while holding E: standing still is the job then
            if (comboStill.gameObject.activeSelf != label) comboStill.gameObject.SetActive(label);
            if (label) comboStill.rectTransform.localScale = Vector3.one * (Hardlight.Runtime.Feel.FeelSettings.Reduced ? 1f : 1f + 0.06f * Mathf.Sin(Time.unscaledTime * 2f * Mathf.PI * 1.5f));
        }

        // The Uplink strip (canon uplink-one-name-v1: one name, four beats), its sub line, the edge arrow toward the point and the hold ring. The
        // strings are built only when the int key of what they say changes (ExtractHud.Key), never per frame. While the boss is up the beat goes
        // to the top line (Tick) and the strip card stays down, so the boss bar keeps its home.
        void TickExtract(Raid r, Mech m, Camera cam, float alpha, float dt)
        {
            bool street = Street(m) && r.State == RaidState.Playing;
            long key = street ? ExtractHud.Key(r, m) : -1;
            if (key != shownKey)
            {
                shownKey = key;
                shownStrip = street ? ExtractHud.Strip(r, m) : null; shownSub = street ? ExtractHud.Sub(r, m) : null;
                beatOnTop = shownStrip != null && ExtractHud.OnTop(r);
                if (shownStrip != null) extractText.text = shownStrip;
                if (shownSub != null)
                {
                    extractSub.text = ExtractHud.Printable(shownSub);
                    bool ahead = ExtractHud.HasAhead(shownSub);
                    if (subArrow.gameObject.activeSelf != ahead) subArrow.gameObject.SetActive(ahead);
                    if (ahead) subArrow.rectTransform.anchoredPosition = new Vector2(-extractSub.preferredWidth * 0.5f - 22f, 0f);
                    extractSub.color = r.Choosing ? PInk.Pink : SubCyan;
                }
            }
            bool on = shownStrip != null && !beatOnTop;
            SetShown(extractRoot, on);
            bool subOn = shownSub != null;
            if (extractSub.gameObject.activeSelf != subOn) extractSub.gameObject.SetActive(subOn);
            bool calm = Hardlight.Runtime.Feel.FeelSettings.Reduced;
            if (r.Charging) { int inside = r.InsideCount(); if (shownInside >= 0 && inside != shownInside) stripPop = 1f; shownInside = inside; } else shownInside = -1;
            stripPop = Mathf.MoveTowards(stripPop, 0, 2.5f * dt);
            if (on)
            {
                extractRoot.localScale = Vector3.one * (1f + (calm ? 0.03f : 0.08f) * stripPop);
                bool choose = r.Choosing, charge = !choose && r.Charging;
                SetShown((RectTransform)extractFill.transform.parent, charge || choose);
                bool paused = !choose && ExtractHud.Paused(r);
                if (charge)
                {
                    extractFill.fillAmount = Mathf.Clamp01(r.Charge);
                    // paused: the fill greys and breathes slowly (1 Hz, never a strobe); still in reduced effects
                    extractFill.color = paused ? Color.Lerp(PInk.Hex("a39d93"), PInk.Cyan, calm ? 0f : 0.25f + 0.25f * Mathf.Sin(Time.unscaledTime * 2f * Mathf.PI)) : PInk.Cyan;
                }
                else if (choose)
                {   // UPLINK READY: the Extract prompt's 6 s run-out drains the fill (the timer extracts, GDD-D102); the ZONE CHARGED card is gone
                    extractFill.fillAmount = ExtractHud.ChooseFill(r);
                    extractFill.color = PInk.Pink;
                }
                extractText.color = paused ? PInk.Pink : PInk.Ink0;
            }
            // the hold ring: round the crosshair while the local mech is in the zone before the boss; fills with its own ActivateT; a white flash as the boss comes
            holdFlash = Mathf.MoveTowards(holdFlash, 0, 3f * dt);
            // the let-go: the fill drains from where it was over UplinkFeel.DropTime in pink, the ring shakes a little (still with reduced effects)
            if (dropT >= 0f) { dropT += dt; if (dropT >= Feel.UplinkFeel.DropTime) { dropT = -1f; dropFrom = 0f; } }
            if (m.ActivateT > 0f) { dropT = -1f; dropFrom = 0f; }                  // held again: the live fill takes over
            dropShake = Mathf.MoveTowards(dropShake, 0f, 4f * dt);
            bool hold = street && (ExtractHud.HoldShown(r, m) || holdFlash > 0f || dropT >= 0f);
            if (holdRing.gameObject.activeSelf != hold) { holdRing.gameObject.SetActive(hold); holdTrack.gameObject.SetActive(hold); holdLabel.gameObject.SetActive(hold); }
            if (hold)
            {
                float live = ExtractHud.HoldFill(m, r.Rules, alpha * FixedClock.Dt);
                bool dropping = dropT >= 0f && live <= 0f;
                holdRing.fillAmount = holdFlash > 0f ? 1f : dropping ? Feel.UplinkFeel.DropFill(dropFrom, dropT) : live;
                holdRing.color = Color.Lerp(dropping ? PInk.Pink : m.ActivateT > 0 ? PInk.Cyan : PInk.Hex("a39d93"), Color.white, holdFlash);
                // anticipation: the ring swells a little as the hold fills, then pops on the lock-in
                holdRing.rectTransform.localScale = Vector3.one * (1f + (calm ? 0f : 0.06f * live + 0.15f * holdFlash));
                string lbl = ExtractHud.HoldLabel(holdFlash > 0f);
                if (!ReferenceEquals(holdLabel.text, lbl)) holdLabel.text = lbl;
                holdLabel.color = holdFlash > 0f ? Color.white : dropping ? PInk.Pink : PInk.Cyan;
                float shake = calm ? 0f : 10f * dropShake * Mathf.Sin(Time.unscaledTime * 2f * Mathf.PI * 9f);   // a short side-to-side no, 9 Hz for under 0.25 s
                holdLabel.rectTransform.anchoredPosition = new Vector2(shake, 128f);
            }
            // the edge arrow: toward the point while it waits or charges and I am outside it; pinned to the screen edge off screen, over it on screen
            bool arrow = street && ExtractHud.ArrowShown(r, m);
            if (extractArrow.gameObject.activeSelf != arrow) extractArrow.gameObject.SetActive(arrow);
            if (arrow)
            {
                var size = ((RectTransform)transform).rect.size;
                var vp = cam.WorldToViewportPoint(new Vector3(r.ExtractX, r.ExtractY + 6f, r.ExtractZ));
                bool inView = vp.z > 0 && vp.x > 0.05f && vp.x < 0.95f && vp.y > 0.05f && vp.y < 0.95f;
                var d = new Vector2(vp.x - 0.5f, vp.y - 0.5f); if (vp.z < 0) d = -d;
                if (inView) extractArrow.rectTransform.anchoredPosition = new Vector2(d.x * size.x, d.y * size.y);
                else
                {
                    if (d.sqrMagnitude < 1e-4f) d = Vector2.up;
                    d.Normalize(); float k = Mathf.Min(0.44f * size.x / Mathf.Max(0.01f, Mathf.Abs(d.x)), 0.40f * size.y / Mathf.Max(0.01f, Mathf.Abs(d.y)));
                    extractArrow.rectTransform.anchoredPosition = d * k;
                }
                extractArrow.rectTransform.localScale = Vector3.one * (inView ? 0.8f : calm ? 1f : 1f + 0.1f * Mathf.Sin(Time.unscaledTime * 2f * Mathf.PI * 0.8f));
            }
        }

        void Toast(string s) { toast.text = s; toastT = 2.2f; }

        /// Shift or Space pressed on legs that cannot dash: says why, once per press. The sim also emits DashDenied B 4 for siege treads, which the HUD ignores
        /// because this line already says why. Returns whether it flashed.
        public bool KeyRefused(Loadout l, bool shiftPressed, bool spacePressed)
        {
            var why = ControlsLine.Refusal(l);
            if (why == null || !(shiftPressed || spacePressed)) return false;
            Toast(why); refuseFlash = 1f; return true;
        }

        // The collapse warning's line (CreakFx): shown as the creak starts under or over the local mech, inside the escape window.
        public void CollapseWarning(string s) => Toast(s);

        // Co-op dev console: what the host's dev input just did, on every machine ("Host: god on, 5 walkers"). View only.
        public void HostDev(string s) => Toast(s);

        static readonly (byte bit, string name)[] DevNames = { (DevOps.God, "god"), (DevOps.Freeze, "freeze"), (DevOps.InfHeat, "infinite heat"), (DevOps.InfBandwidth, "infinite bandwidth"), (DevOps.InfAmmo, "infinite ammo") };

        /// The toast for a host dev input that landed this tick: each flag that changed from `before` (DevOps bits) and the op. Null when nothing changed.
        public static string HostDevNote(byte before, PilotInput host)
        {
            if ((host.DevFlags & DevOps.Set) == 0) return null;
            var parts = new List<string>();
            foreach (var (bit, name) in DevNames)
                if ((before & bit) != (host.DevFlags & bit)) parts.Add(name + ((host.DevFlags & bit) != 0 ? " on" : " off"));
            switch (host.DevOp)
            {
                case DevOps.Wave: parts.Add("wave " + host.DevArg); break;
                case DevOps.KillAll: parts.Add("kill all"); break;
                case DevOps.Clear: parts.Add(host.DevArg == 1 ? "clear and empty the wave" : "clear"); break;
                case DevOps.Spawn:
                    {
                        DevOps.UnpackSpawn(host.DevArg, out var kind, out bool elite, out int n);
                        if (!Enum.IsDefined(typeof(EnemyKind), kind)) break;
                        parts.Add(n + " " + (elite && kind == EnemyKind.Walker ? "elite " : "") + kind.ToString().ToLowerInvariant() + (n > 1 ? "s" : ""));
                        break;
                    }
            }
            return parts.Count == 0 ? null : "Host: " + string.Join(", ", parts);
        }

        public void Tick(Raid r, int idx, Camera cam, Vector3 aim, bool autopilot, float alpha = 0)
        {
            localIdx = idx;
            var m = r.Mechs[idx];
            mechAt = new Vector3(m.X, m.Y + HlTune.ChestY, m.Z);
            float dt = Time.deltaTime;
            bool coop = r.Mechs.Count > 1;
            if (coop != shownCoop)
            {   // co-op: the pilot tag in the pilot's colour heads the vitals; the top line steps right of the partner card (Ui.PartnerCard.At)
                shownCoop = coop; pilotTag.gameObject.SetActive(coop);
                wave.rectTransform.anchoredPosition = new Vector2(coop ? HudText.CoopWaveShift : 0f, -60f);
            }
            armor.fillAmount = m.Armor / m.MaxArmor;
            float h01 = m.Heat / 100f;
            heat.fillAmount = h01;
            refuseFlash = Mathf.MoveTowards(refuseFlash, 0, 3f * dt);
            heat.color = Color.Lerp(HudText.HeatColour(h01, m.Over > 0), Color.white, refuseFlash);   // ink that warms toward pink near the lock; a refused dash or jet flashes it
            bool oc = m.Overclock > 0 && !m.Dead;
            float glow = Feel.OverclockFeel.HeatGlow(oc, Time.unscaledTime, Feel.FeelSettings.Reduced);
            heatGlow.enabled = glow > 0f; if (oc) heatGlow.color = new Color(PInk.Pink.r, PInk.Pink.g, PInk.Pink.b, glow);
            if (oc && m.Over <= 0) heat.color = Color.Lerp(heat.color, Color.white, glow * 0.35f);   // the bar burns brighter: heat builds x1.5
            { var hl = HudText.HeatLabel(m.Over, oc); if (!ReferenceEquals(heatLabel.text, hl)) heatLabel.text = hl; }   // cached strings: none built per frame
            effects.Tick(r, m, Time.unscaledTime, Feel.FeelSettings.Reduced);
            bool beam = m.Stats.Heavy == HeavyKind.Plasma;   // the plasma cutter: the heavy line is its energy
            atb.fillAmount = beam ? Raid.BeamFrac(m) : m.Atb / RulesProfile.Default.AtbFill;
            atb.color = beam ? (m.BeamLock ? new Color(1f, 0.25f, 0.2f) : Raid.BeamFrac(m) < 0.25f ? PInk.Orange : PInk.Cyan) : PInk.Cyan;
            atbLabel.text = beam ? (m.BeamLock ? "PLASMA: RECHARGING" : m.Beaming ? "PLASMA: BURNING" : "PLASMA: HOLD RMB")
                : m.Retract > 0 ? "RETRACTING" : m.Atb >= RulesProfile.Default.AtbFill ? "HEAVY READY: RMB" : "HEAVY";
            // the ring: 2.4x the crosshair at the press, meets it (1.0) on the 1.0 s target
            bool charging = m.Ring >= 0;
            timing.enabled = charging;
            if (charging)
            {
                // drawn from the press tick plus the render time since the last tick, so it closes smoothly
                float rt = m.Ring + alpha * FixedClock.Dt;
                float s = (72f + (30f - 72f) * rt / RulesProfile.Default.RingTarget) / 30f;
                timing.rectTransform.localScale = Vector3.one * Mathf.Max(0.2f, s);
                var g = TimingRing.Judge(RulesProfile.Default, rt);
                timing.color = g == Grade.Perfect ? Color.white : g == Grade.Good ? PInk.Cyan : PInk.Pink;
            }
            crossRing.rectTransform.localRotation = Quaternion.Euler(0, 0, Time.time * 20f);
            crossRing.color = (beam ? !m.BeamLock : m.Atb >= RulesProfile.Default.AtbFill) ? PInk.Cyan : PInk.Pink;
            gradeT -= dt; grade.gameObject.SetActive(gradeT > 0);
            grade.rectTransform.localScale = Vector3.one * (1f + Mathf.Max(0, gradeT - 0.5f));
            comboPop = Mathf.MoveTowards(comboPop, 0, 3 * dt);
            comboRoot.gameObject.SetActive(m.Combo >= 2 && Street(m));
            comboRoot.localScale = Vector3.one * (1f + comboPop * 0.35f);
            // strings only when a value changes (reviewer G2): the top line is WAVE n/4 · k LEFT in waves 1 to 4, the boss beat at wave 5
            int left = HudText.Left(r);
            long topKey = HudText.TopKey(r, left);
            if (m.Combo != shownCombo) { shownCombo = m.Combo; comboX.text = "x" + m.Combo; }
            if (topKey != shownWave) { shownWave = topKey; wave.text = HudText.TopLine(r, left) ?? ""; }
            if (m.Scrap != shownScrap) { shownScrap = m.Scrap; scrap.text = "SCRAP " + m.Scrap; }
            toastT -= dt; toast.gameObject.SetActive(toastT > 0);
            float udt = TipDt >= 0 ? TipDt : Time.unscaledDeltaTime;
            TickBossBar(r, Street(m), cam);
            TickBanner(r, Street(m), udt);
            TickCombo(r, m, alpha);
            TickExtract(r, m, cam, alpha, TipDt >= 0 ? TipDt : dt);
            { var kb = Keyboard.current; if (kb != null && KeysLive && r.State == RaidState.Playing && !m.InMap && !autopilot) KeyRefused(m.Loadout, kb.leftShiftKey.wasPressedThisFrame, kb.spaceKey.wasPressedThisFrame); }
            // the crosshair sits where the torso aims
            var sp = cam.WorldToScreenPoint(new Vector3(m.AimX, m.AimY, m.AimZ));
            var canvasRt = (RectTransform)transform;
            if (sp.z > 0 && RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRt, new Vector2(Screen.width * 0.5f, Screen.height * 0.5f), null, out var centre))
                crosshair.anchoredPosition = centre;
            Arrows(r, m, cam);
            DrawLockMark(cam, dt, m.InMap);
            // the Bandwidth bar in the vitals (the local pilot's own meter, GDD-D79): a gain pulses it (a white flash that settles to cyan)
            float bwv = m.Bw.Value;
            bw.fillAmount = bwv / HlTune.BandwidthMax;
            if (prevBw >= 0 && Hardlight.Runtime.Feel.PowerFx.Gained(prevBw, bwv)) bwPulse = 1f;
            prevBw = bwv;
            bwPulse = Mathf.MoveTowards(bwPulse, 0, 4f * dt);
            bw.color = Color.Lerp(PInk.Cyan, Color.white, bwPulse);
            if ((int)bwv != shownBw) { shownBw = (int)bwv; bwLabel.text = "BANDWIDTH " + shownBw; }
            // a tick at each open slot's cost with its cast key under it; it lights when the meter covers it, so a cast can be planned without the map
            var hand = m.Loadout.Hand; if (!Loadout.HandValid(hand)) hand = Loadout.MigrateHand(hand);
            bool any = false;
            for (int i = 0; i < Loadout.HandSize; i++)
            {
                var pw = (Power)hand[i]; bool open = pw != Power.None;
                int mk = open ? m.Loadout.NetMkOf(hand[i]) : 1; float cost = open ? Bandwidth.Cost(pw, mk, m.Stats.Uplink) : 0f;
                bool lit = open && HudText.TickLit(bwv, cost); if (lit) any = true;
                int sig = open ? 1000 + hand[i] * 8 + mk + (m.Stats.Uplink ? 500 : 0) : 0;
                if (shownPower[i] != sig)
                {
                    shownPower[i] = sig; shownLit[i] = null;
                    if (bwTick[i].gameObject.activeSelf != open) { bwTick[i].gameObject.SetActive(open); bwTickLabel[i].gameObject.SetActive(open); }
                    if (open) { float x = HudText.TickX(cost, BarW); bwTick[i].anchoredPosition = new Vector2(x, TickY); bwTickLabel[i].rectTransform.anchoredPosition = new Vector2(x, -2f); }
                }
                if (open && shownLit[i] != lit) { shownLit[i] = lit; var col = lit ? PInk.Pink : PInk.Ink0; bwTickImg[i].color = col; bwTickLabel[i].color = col; }
            }
            tipCanCast = any;
            // TAB: lights pink when a power is affordable (the map is where it is cast); a refused cast shakes it
            chipShake = Mathf.MoveTowards(chipShake, 0, dt);
            float sh = Mathf.Sin(Time.unscaledTime * 70f) * 8f * (chipShake / 0.3f);
            tabCard.color = any ? PInk.Pink : CardIdle; tabKey.color = any ? Color.white : PInk.Ink0;
            hintRoot.anchoredPosition = tabAt + new Vector2(sh, 0f);
            TickTips(r, m, idx, cam, TipDt >= 0 ? TipDt : dt);
            if (comms.Tick(r, m, TipDt >= 0 ? TipDt : dt, Feel.FeelSettings.Reduced)) Feel.UiSfx.Play(Feel.Sfx.CommsClick);
            { // the R cap: Trace, ready when the meter covers it and the cooldown is over; the fill is the cooldown, then the meter toward its cost
                float cost = Bandwidth.Cost(Power.Trace, m.Loadout.NetMkOf((int)Power.Trace), m.Stats.Uplink); bool okBw = HudText.TickLit(bwv, cost), okCd = m.PingCd <= 0, ready = okBw && okCd;
                pingFill.fillAmount = !okCd ? 1f - Mathf.Clamp01(m.PingCd / HlTune.PingCooldown) : Mathf.Clamp01(bwv / cost); pingFill.color = HudText.CapFill(ready);
                pingCard.color = ready ? Color.white : CardIdle; pingWord.color = ready ? PInk.Ink0 : PInk.Hex("5b564e");
            }
            { // the Q cap: shown for a part in the Shoulder slot (mortar, flash-vent), its cooldown as the fill
                var ak = m.Stats.Active; bool has = ak != ActiveKind.None && Street(m);
                if (abilRoot.gameObject.activeSelf != has) abilRoot.gameObject.SetActive(has);
                if (has)
                {
                    float cdMax = ak == ActiveKind.Mortar ? HlTune.MortarCd / Mathf.Max(0.1f, m.Stats.DmgMul) : HlTune.VentCd;
                    bool ready = m.AbilCd <= 0;
                    string word = ak == ActiveKind.Mortar ? "MORTAR" : "VENT";
                    if (!ReferenceEquals(shownAbil, word)) { shownAbil = word; abilName.text = word; }
                    abilFill.fillAmount = ready ? 1f : 1f - Mathf.Clamp01(m.AbilCd / cdMax); abilFill.color = HudText.CapFill(ready);
                    abilCard.color = ready ? Color.white : CardIdle; abilName.color = ready ? PInk.Ink0 : PInk.Hex("5b564e");
                }
            }
            TickWiggle(TipDt >= 0 ? TipDt : dt);
            bool mapOpen = !Street(m);
            StreetShown = !mapOpen;
            SetShown(p1Root, !mapOpen); SetShown(scrapRoot, !mapOpen); SetShown(hintRoot, !mapOpen); SetShown(pingRoot, !mapOpen); SetShown(arrowsRoot, !mapOpen);
            wave.gameObject.SetActive(!mapOpen && wave.text.Length > 0);          // the map's frame carries the wave and the hint strip
            crosshair.gameObject.SetActive(!mapOpen);
            if (Partner != null) Partner.Tick(r, idx, cam);
        }

        // The boss banner: once per boss, as it lands (alive, no longer dropping), for BossBanner.Seconds of unscaled time; under the map it runs on
        // unseen. Reduced effects: it fades in and out (BossBanner.Alpha), never scales; the slam is the juicer's.
        void TickBanner(Raid r, bool street, float udt)
        {
            if (!ReferenceEquals(r, bannerRaid)) { bannerRaid = r; bannerFor = 0; bannerT = -1f; }
            if (BossBanner.Due(r, bannerFor, out int id)) { bannerFor = id; bannerT = 0f; BannerCount++; }
            else if (bannerT >= 0f) { bannerT += udt; if (bannerT >= BossBanner.Seconds) bannerT = -1f; }
            bool on = bannerT >= 0f && street;
            SetShown(bannerRoot, on);
            if (!on) return;
            bool calm = Hardlight.Runtime.Feel.FeelSettings.Reduced;
            bannerGroup.alpha = BossBanner.Alpha(bannerT, calm);
            bannerRoot.localScale = Vector3.one * BossBanner.Scale(bannerT, calm);
        }

        // ---- training nudges and moment tips (GDD-D106): TipNudges decides, TipCard draws under the crosshair, hidden while the map is open
        // (except the Netsight-cast nudge, which is about the map); the Trace chip or the Netsight hint wiggles while its nudge is drawn
        TipNudges tips; Raid tipRaid; Ui.TipCard tipCard; Vector3 tipLast; bool tipLastSet; readonly List<Vector3> tipEnemies = new List<Vector3>(); int tipFrame, tipResets;
        bool tipCanCast, tipEnemyInView; Image hintImg; Color paperTint; float wiggleT; TipId? wiggleWas;
        public string TipNow => tips?.Current;                     // tests: what the nudges say now
        public bool TipDrawn => tipCard != null && tipCard.Visible;
        public string TipShown => tipCard?.Shown;
        public string TipText => tipCard?.TextShown;        // what the card draws right now (a typed prefix while the text types on)
        public TipNudges Tips => tips;
        public float TipDt = -1;                                     // tests: a fixed frame time for the tip clock (EditMode has no deltaTime)
        public void TipsRestart_ForTest() { tipRaid = null; }   // tests: build the nudges again with the settings as they are now
        /// Tests: the HUD element wiggling now (null none) and its current scale and tilt.
        public TipId? Wiggling => wiggleWas;
        public RectTransform TraceChip => pingRoot;
        public RectTransform NetsightHint => hintRoot;

        /// The runner calls this before it hands a Step's events to OnEvent: a new Raid gets its own nudges before its first event.
        public void TipsFor(Raid r, int idx)
        {
            if (ReferenceEquals(r, tipRaid) || r == null || r.Mechs.Count == 0) return;
            tipRaid = r; tips = new TipNudges(r.Mechs[Mathf.Clamp(idx, 0, r.Mechs.Count - 1)].Loadout, idx, TipSettings.Show, TipSettings.SeenSet(), TipSettings.MarkSeen);
            tipLastSet = false; tipResets = TipSettings.ResetCount;
        }

        const int TipEnemyEvery = 4, TipEliteEvery = 10, TipViewEvery = 10;      // frames between the projections
        const float TipViewRange = 140f;                                         // an enemy further than this is not "seen"

        void TickTips(Raid r, Mech m, int idx, Camera cam, float dt)
        {
            TipsFor(r, idx);
            tips.Enabled = TipSettings.Show;
            if (tipResets != TipSettings.ResetCount) { tipResets = TipSettings.ResetCount; tips.ResetSeen(); }
            bool playing = r.State == RaidState.Playing;
            { var kb = Keyboard.current; if (kb != null && kb.hKey.wasPressedThisFrame) tips.Hide(); }   // H hides the tips for the rest of the raid
            tipFrame++;
            var now = new Vector3(m.X, 0, m.Z);
            float moved = tipLastSet && playing ? (now - tipLast).magnitude : 0f;
            tipLast = now; tipLastSet = true;
            if (playing && tipFrame % TipViewEvery == 0) tipEnemyInView = EnemyInView(r, m, cam);
            float traceCost = Bandwidth.Cost(Power.Trace, m.Loadout.NetMkOf((int)Power.Trace), m.Stats.Uplink);
            var view = new NudgeView
            {
                Playing = playing && KeysLive, InMap = m.InMap, Moved = moved, EnemyInView = tipEnemyInView,
                TraceReady = m.PingCd <= 0 && m.Bw.Value + 1e-4f >= traceCost, CanCast = tipCanCast, Beaming = m.Beaming,
            };
            tips.Observe(view, KeysLive ? dt : 0f);
            if (playing && !m.InMap && tips.CurrentId == null && tips.NeedsElite && tipFrame % TipEliteEvery == 0 && EliteInView(r, cam)) tips.EliteSeen();
            bool inMapOk = !m.InMap || tips.ShowsInMap;
            string cur = tips.Enabled && playing && inMapOk ? tips.Current : null;
            if (cur != null && tipFrame % TipEnemyEvery == 0) CollectEnemyPoints(r, cam);
            else if (cur == null && tipEnemies.Count > 0) tipEnemies.Clear();
            var cross = crosshair.anchoredPosition;
            float floorY = -((RectTransform)transform).rect.height * 0.5f + HudBottom * 0.5f + Ui.TipCard.Height * 0.5f;
            if (tipCard.Tick(cur, !tips.Enabled || tips.Hidden || !inMapOk || !playing, dt, cross, tipEnemies, floorY, Feel.FeelSettings.Reduced)) Feel.UiSfx.Play(Feel.Sfx.TipChime);
            // the clock and the once-per-device mark run only while the card is on screen (not behind the map, a pause or an enemy)
            bool drawn = tipCard.Visible;
            if (drawn) tips.ConfirmShown();
            tips.Tick(drawn && KeysLive ? dt : 0f);
        }

        // The R cap or the TAB cap wiggles while its nudge is drawn (UI build S2: the GDD-D106 wiggles moved with the keys into the vitals): a short
        // shake and pulse every Ui.TipWiggle.Period; with reduced
        // effects it holds a steady pink highlight instead. Runs after the chip blocks have set their colours this frame.
        void TickWiggle(float dt)
        {
            TipId? want = TipDrawn && tips != null ? tips.Wiggle : null;
            if (want != wiggleWas)
            {
                if (wiggleWas == TipId.Trace) { pingRoot.localScale = Vector3.one; pingRoot.localRotation = Quaternion.identity; }
                if (wiggleWas == TipId.Netsight) { hintRoot.localScale = Vector3.one; hintRoot.localRotation = Quaternion.identity; hintImg.color = paperTint; }
                wiggleWas = want; wiggleT = 0f;
            }
            if (!want.HasValue) return;
            wiggleT += dt;
            bool reduced = Feel.FeelSettings.Reduced;
            var rt = want == TipId.Trace ? pingRoot : hintRoot;
            rt.localScale = Vector3.one * Ui.TipWiggle.Scale(wiggleT, reduced);
            rt.localRotation = Quaternion.Euler(0f, 0f, Ui.TipWiggle.Angle(wiggleT, reduced));
            if (reduced) { var img = want == TipId.Trace ? pingCard : hintImg; img.color = Ui.TipWiggle.Highlight; }
        }

        // A live enemy on screen and in range of the local mech (the "seen an enemy" of the Trace and fire nudges).
        static bool EnemyInView(Raid r, Mech m, Camera cam)
        {
            foreach (var en in r.Enemies)
            {
                if (!en.Alive || en.Dropping) continue;
                float dx = en.X - m.X, dz = en.Z - m.Z; if (dx * dx + dz * dz > TipViewRange * TipViewRange) continue;
                var v = cam.WorldToViewportPoint(new Vector3(en.X, en.Y + en.H * 0.5f, en.Z));
                if (v.z > 0 && v.x > 0f && v.x < 1f && v.y > 0f && v.y < 1f) return true;
            }
            return false;
        }

        static bool EliteInView(Raid r, Camera cam)
        {
            foreach (var en in r.Enemies)
            {
                if (!en.Alive || !en.Elite || en.Dropping) continue;
                var v = cam.WorldToViewportPoint(new Vector3(en.X, en.Y, en.Z));
                if (v.z > 0 && v.x > 0.05f && v.x < 0.95f && v.y > 0.05f && v.y < 0.95f) return true;
            }
            return false;
        }

        // Each enemy's body as a circle on the canvas (centre and radius from its height and width), for the card to keep clear of.
        void CollectEnemyPoints(Raid r, Camera cam)
        {
            tipEnemies.Clear();
            var rt = (RectTransform)transform; var right = cam.transform.right;
            foreach (var en in r.Enemies)
            {
                if (!en.Alive) continue;
                var c = new Vector3(en.X, en.Y + en.H * 0.5f, en.Z);
                var sp = cam.WorldToScreenPoint(c);
                if (sp.z <= 0) continue;
                var edge = cam.WorldToScreenPoint(c + right * Mathf.Max(en.H * 0.5f, en.R));
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, sp, null, out var lp) || !RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, edge, null, out var le)) continue;
                tipEnemies.Add(new Vector3(lp.x, lp.y, (le - lp).magnitude + Ui.TipCard.EnemyPad));
            }
        }

        // The sniper-lock edge mark: a red ring pinned to the screen edge toward the sniper, pulsing for LockMarkTime after the lock.
        void DrawLockMark(Camera cam, float dt, bool inMap)
        {
            lockT -= dt;
            bool on = lockT > 0f && !inMap;
            if (lockMark.gameObject.activeSelf != on) lockMark.gameObject.SetActive(on);
            if (!on) return;
            var size = ((RectTransform)transform).rect.size;
            var vp = cam.WorldToViewportPoint(lockAt);
            var d = new Vector2(vp.x - 0.5f, vp.y - 0.5f); if (vp.z < 0) d = -d;
            if (d.sqrMagnitude < 1e-4f) d = Vector2.up;
            d.Normalize();
            float k = Mathf.Min(0.44f * size.x / Mathf.Max(0.01f, Mathf.Abs(d.x)), 0.42f * size.y / Mathf.Max(0.01f, Mathf.Abs(d.y)));
            lockMark.rectTransform.anchoredPosition = d * k;
            lockMark.rectTransform.localScale = Vector3.one * (Hardlight.Runtime.Feel.FeelSettings.Reduced ? 1f : 1f + 0.25f * Mathf.Sin(Time.unscaledTime * 24f));
        }

        static void SetShown(RectTransform rt, bool on) { if (rt.gameObject.activeSelf != on) rt.gameObject.SetActive(on); }

        // a text laid out inside a card: anchored to a corner, its top edge `pos.y` from the card's top, aligned to the side it hangs from
        static void SideText(Text t, Vector2 anchor, Vector2 size, Vector2 pos, TextAnchor align)
        {
            var r = t.rectTransform; r.anchorMin = r.anchorMax = anchor; r.pivot = new Vector2(anchor.x, 1f); r.anchoredPosition = pos; r.sizeDelta = size; t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        // the card pictogram's tint on cream paper: a darker take on the power's map colour so it reads on the card
        public static Color CardTint(Power p) =>
            p == Power.Blackout ? new Color(0.1f, 0.7f, 0.85f) : p == Power.Trace ? new Color(0.5f, 0.55f, 0.65f)
            : p == Power.Decoy ? new Color(1f, 0.31f, 0.6f) : new Color(0.25f, 0.75f, 0.35f);

        public static string ChipText(int key, string name, float cost, bool ready) =>
            ready ? $"<b>{key}  {name}</b>  ({cost:0})  <color=#ff4f9a><b>READY</b></color>" : $"{key}  {name}  ({cost:0})";

        // One hand card: "[1] PING  20", the verb, and READY once the shared meter covers it.
        public static string HandText(int key, Power p, bool ready, int mk = 1, bool uplink = false) =>
            $"<b>{key}  {NetsightView.Name(p)}</b>  {Bandwidth.Cost(p, mk, uplink):0}\n{NetsightView.Verb(p)}\n" + (ready ? "<color=#ff4f9a><b>READY</b></color>" : "<color=#5b564e>short on Bandwidth</color>");

        // Off-screen marks: enemies that are shooting, charging or marked, pinned to the screen edge.
        void Arrows(Raid r, Mech m, Camera cam)
        {
            int n = 0;
            var rt = (RectTransform)transform; var size = rt.rect.size;
            foreach (var e in r.Enemies)
            {
                if (!e.Alive || e.Dropping) continue;
                bool threat = e.Marked || (e.Kind == EnemyKind.Drone && e.Cd < 0.5f) || e.State == EState.Tell || e.State == EState.Charge;
                if (!threat) continue;
                var vp = cam.WorldToViewportPoint(new Vector3(e.X, e.CentreY, e.Z));
                bool on = vp.z > 0 && vp.x > 0.03f && vp.x < 0.97f && vp.y > 0.03f && vp.y < 0.97f;
                if (on && !e.Marked) continue;
                var d = new Vector2(vp.x - 0.5f, vp.y - 0.5f); if (vp.z < 0) d = -d;
                if (d.sqrMagnitude < 1e-4f) d = Vector2.up;
                Vector2 pos;
                if (on) pos = new Vector2(d.x * size.x, d.y * size.y + 40);
                else { d.Normalize(); float k = Mathf.Min(0.44f * size.x / Mathf.Max(0.01f, Mathf.Abs(d.x)), 0.42f * size.y / Mathf.Max(0.01f, Mathf.Abs(d.y))); pos = d * k; }
                if (n >= arrows.Count) arrows.Add(Img(arrowsRoot, "Arrow", ringPlain, PInk.Orange, Vector2.zero, new Vector2(46, 46), new Vector2(0.5f, 0.5f)));
                var a = arrows[n++];
                a.gameObject.SetActive(true);
                a.rectTransform.anchoredPosition = pos;
                a.color = e.Marked ? PInk.Orange : PInk.Pink;
                a.rectTransform.localScale = Vector3.one * (on ? 0.6f : 1f + 0.2f * Mathf.Sin(Time.time * 10));
            }
            for (int i = n; i < arrows.Count; i++) arrows[i].gameObject.SetActive(false);
        }

        // ---- builders (after InkPoc's InkHud)

        static RectTransform Node(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        static void Anchor(RectTransform rt, Vector2 anchor, Vector2 pos) { rt.anchorMin = rt.anchorMax = anchor; rt.anchoredPosition = pos; }

        static Image Img(Transform parent, string name, Sprite s, Color c, Vector2 pos, Vector2 size, Vector2 anchor)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor; rt.anchoredPosition = pos; rt.sizeDelta = size;
            var img = go.GetComponent<Image>();
            img.sprite = s; img.color = c;
            img.type = s != null && s.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            img.raycastTarget = false;
            return img;
        }

        Text Label(Transform parent, string text, Font f, int size, Color c, Vector2 pos, float outline)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(1600, size * 2.6f);
            var t = go.GetComponent<Text>();
            t.text = text; t.font = f; t.fontSize = size; t.color = c; t.alignment = TextAnchor.MiddleCenter; t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow; t.raycastTarget = false;
            if (outline > 0f)
            {
                var o = go.AddComponent<Outline>(); o.effectColor = PInk.Ink0; o.effectDistance = new Vector2(outline, -outline);
                var sh = go.AddComponent<Shadow>(); sh.effectColor = PInk.Ink0; sh.effectDistance = new Vector2(outline * 0.6f, -outline * 1.6f);
            }
            return t;
        }

        void Button(RectTransform parent, string text, Vector2 pos, Action click)
        {
            var img = Img(parent, text, panel, PInk.Pink, pos, new Vector2(380, 100), new Vector2(0.5f, 0.5f));
            img.raycastTarget = true;
            var b = img.gameObject.AddComponent<UnityEngine.UI.Button>();
            b.onClick.AddListener(() => click());
            Label(img.rectTransform, text, shout, 60, Color.white, Vector2.zero, 3f);
        }
    }

    // What the HUD says about the Uplink (GDD-D101, D103) and the still combo (GDD-D97). Pure: reads the raid, the tests call it directly.
    // UI build S2 (canon uplink-one-name-v1; one name, kr0 2026-11-16, LORE-D7): GET TO THE UPLINK / ▲ n M; in reach HOLD E · HACK IT / THE ZONE
    // OPENS; the boss up DROP THE JUGGERNAUT / THEN HOLD THE ZONE; the charge HOLD THE ZONE · n% / k/m IN ZONE; at 100% UPLINK READY / EXTRACT ▸ ENTER.
    public static class ExtractHud
    {
        public const string HoldText = "HOLD E · HACK IT", HoldPrompt = "HOLD E", LockedPrompt = "LOCKED IN", PausedText = "PAUSED · NOBODY IN THE ZONE", StillText = "STILL · DRAINS x2";
        public const string GetTo = "GET TO THE " + Ui.PlayerWords.UplinkCaps, ZoneOpens = "THE ZONE OPENS", DropBoss = "DROP THE " + Ui.PlayerWords.Juggernaut,
            DropElite = "DROP THE ELITE", ThenHold = "THEN HOLD THE ZONE", HoldZone = "HOLD THE ZONE", Ready = Ui.PlayerWords.UplinkCaps + " READY",
            ExtractEnter = "EXTRACT ▸ ENTER", Ahead = "▲ ";
        /// GDD-D112 (main): the zone charges alongside the boss and holds at 100% until it dies; the beat then says so.
        public const string ChargedText = "CHARGED · DROP IT", ChargedElite = ChargedText;   // main's "CHARGED · KILL THE BOSS" without BOSS (one boss name, GDD-D115; the JUGGERNAUT bar sits under it) and short enough for the co-op top line

        /// The beat goes to the top line (the wave line's place) while the boss is up, so the boss bar keeps its home under it.
        public static bool OnTop(Raid r) => r.Phase == ExtractPhase.Boss && !r.Choosing;

        /// The boss beat: DROP THE JUGGERNAUT while a boss is up (or still on its way), DROP THE ELITE when wave 5's charge waits on an Elite alone.
        public static string BossStrip(Raid r)
        {
            foreach (var e in r.Enemies) if (e.Alive && e.Kind == EnemyKind.Boss) return DropBoss;
            return r.ChargeBossId != 0 ? DropElite : DropBoss;
        }

        /// The boss beat with the zone's charge (GDD-D112: it charges during the fight): DROP THE JUGGERNAUT, then DROP THE JUGGERNAUT · n% once
        /// the charge shows a whole percent, CHARGED · DROP IT when it is full and the boss still lives. One line: the top line.
        public static string BossBeat(Raid r)
        {
            bool elite = BossStrip(r) == DropElite;
            if (r.ChargedHold) return elite ? ChargedElite : ChargedText;
            int pct = Percent(r.Charge);
            return pct > 0 ? (elite ? DropElite : DropBoss) + " · " + pct + "%" : elite ? DropElite : DropBoss;
        }

        /// Same key, same BossBeat: the Elite, the hold at 100% and the whole percent.
        public static int BossKey(Raid r) => (BossStrip(r) == DropElite ? 1 : 0) + (r.ChargedHold ? 2 : 0) + 4 * Percent(r.Charge);

        /// What the card prints: the strings carry ▲ and ▸ as written in the canon frame, but the HUD's fonts (Bangers, Patrick Hand) have neither,
        /// so the ahead ▲ is drawn as a small arrow (HasAhead) and ▸ prints as ›.
        public static string Printable(string s) => s == null ? null : (s.StartsWith(Ahead) ? s.Substring(Ahead.Length) : s).Replace('▸', '›');
        public static bool HasAhead(string s) => s != null && s.StartsWith(Ahead);

        /// The Extract prompt's run-out, 1 at the prompt to 0 when the timer extracts.
        public static float ChooseFill(Raid r) => Mathf.Clamp01(r.ChooseT / Mathf.Max(0.01f, r.Rules.ChooseTime));

        public static int Living(Raid r) { int n = 0; foreach (var q in r.Mechs) if (!q.Dead) n++; return n; }

        /// Metres on the floor from the mech to the point.
        public static float Metres(Raid r, Mech m) { float dx = r.ExtractX - m.X, dz = r.ExtractZ - m.Z; return Mathf.Sqrt(dx * dx + dz * dz); }

        /// The distance in whole metres, as the strip writes it.
        public static int WholeMetres(Raid r, Mech m) => Mathf.FloorToInt(Metres(r, m) + 0.5f);

        /// Everything the strip and the sub line say, as one number: phase, whole metres (approach), percent (charge), who is in the zone,
        /// how many live, whether this mech is in it or dead. Same key, same strings, so the HUD builds them only when it changes.
        public static long Key(Raid r, Mech m)
        {
            bool approach = r.Phase == ExtractPhase.Approach, charge = r.Charging;
            long k = (long)r.Phase;
            k = k * 2 + (r.Choosing ? 1 : 0);
            k = k * 2 + (r.Phase == ExtractPhase.Boss && BossStrip(r) == DropElite ? 1 : 0);
            k = k * 2 + (r.ChargedHold ? 1 : 0);
            k = k * 2 + (m.Dead ? 1 : 0);
            k = k * 2 + (r.InZone(m) ? 1 : 0);
            k = k * 2 + (r.InReach(m) ? 1 : 0);
            k = k * 16 + (charge ? Mathf.Min(15, r.InsideCount()) : 0);
            k = k * 16 + (charge ? Mathf.Min(15, Living(r)) : 0);
            k = k * 101 + (charge ? Percent(r.Charge) : 0);
            k = k * 100000 + (approach ? Mathf.Clamp(WholeMetres(r, m), 0, 99999) : 0);
            return k;
        }

        /// The charge as a whole percent, rounded down so 100 shows only when it is full.
        public static int Percent(float charge) => Mathf.Clamp(Mathf.FloorToInt(charge * 100f + 1e-3f), 0, 100);

        public static bool Paused(Raid r) => r.Charging && !r.ChargedHold && r.InsideCount() == 0;

        /// The strip's beat: GET TO THE UPLINK while it waits, HOLD E · HACK IT in its reach (GDD-D103), the boss beat while the boss is up, the
        /// charge while it runs, UPLINK READY at 100%; null when it has nothing to say (the waves).
        public static string Strip(Raid r, Mech m)
        {
            if (r.Choosing) return Ready;
            switch (r.Phase)
            {
                case ExtractPhase.Approach: return !m.Dead && r.InReach(m) ? HoldText : GetTo;
                case ExtractPhase.Boss: return BossBeat(r);
                case ExtractPhase.Charge:
                    {
                        if (r.ChargedHold) return ChargedText;   // GDD-D112: full, but the boss lives
                        int inside = r.InsideCount();
                        return inside == 0 ? PausedText : HoldZone + " · " + Percent(r.Charge) + "%";
                    }
                default: return null;
            }
        }

        /// The sub line under the beat: how far (▲ n M), THE ZONE OPENS in reach, THEN HOLD THE ZONE under the boss, who is in the zone during the
        /// charge (when some living mechs are out: who is out and how fast it fills; it is slower, not broken), EXTRACT ▸ ENTER at 100%.
        public static string Sub(Raid r, Mech m)
        {
            if (r.Choosing) return ExtractEnter;
            switch (r.Phase)
            {
                case ExtractPhase.Approach: return !m.Dead && r.InReach(m) ? ZoneOpens : Ahead + WholeMetres(r, m) + " M";
                case ExtractPhase.Boss: return r.ChargedHold ? null : ThenHold;   // full: the beat alone says it (GDD-D112)
                case ExtractPhase.Charge:
                    {
                        int living = Living(r), inside = r.InsideCount();
                        if (inside == 0) return null;
                        if (inside >= living) return inside + "/" + living + " IN ZONE";
                        string speed = inside * 2 == living ? "HALF SPEED" : $"{Mathf.RoundToInt(100f * inside / living)}% SPEED";
                        if (!m.Dead && !r.InZone(m)) return "YOU ARE OUTSIDE · " + speed;
                        return (living - inside == 1 ? "PARTNER OUTSIDE · " : $"{living - inside} OUTSIDE · ") + speed;
                    }
                default: return null;
            }
        }

        /// The hold ring and the prompt: before the activation, while the local mech is in the terminal's reach (GDD-D103).
        public static bool HoldShown(Raid r, Mech m) => r.Phase == ExtractPhase.Approach && !m.Dead && r.InReach(m);

        /// The prompt over the hold ring: HOLD E (never PRESS: the terminal wants a 2 s hold), LOCKED IN for the lock-in flash.
        public static string HoldLabel(bool locked) => locked ? LockedPrompt : HoldPrompt;

        /// The hold ring's fill: the mech's own ActivateT over the hold, carried on by the render time while it is held.
        public static float HoldFill(Mech m, RulesProfile rules, float renderSeconds) =>
            m.ActivateT <= 0 ? 0f : Mathf.Clamp01((m.ActivateT + renderSeconds) / Mathf.Max(0.01f, rules.ActivateHold));

        /// The edge arrow points at the terminal while it waits (until the mech is in its reach), and back to the zone during the charge for a mech outside.
        public static bool ArrowShown(Raid r, Mech m) => !m.Dead && (r.Phase == ExtractPhase.Approach ? !r.InReach(m) : r.Charging && !r.InZone(m));

        /// What is left of the combo timer, 1 full to 0 gone; between ticks the render time runs at the still rate when the mech stands still.
        public static float ComboFill(Mech m, RulesProfile rules, float renderSeconds)
        {
            float rate = m.Still ? rules.StillComboRate : 1f;
            return Mathf.Clamp01(1f - (m.ComboT + renderSeconds * rate) / Mathf.Max(0.01f, rules.ComboDecay));
        }

        public static bool ComboDrainFast(Mech m) => m.Still && m.Combo > 1;
        /// The orange STILL label shows when the drain is fast, except while the mech holds E to activate the boss (ActivateT > 0).
        public static bool StillLabel(Mech m) => ComboDrainFast(m) && m.ActivateT <= 0;
        public static Color DrainColour(bool fast) => fast ? PInk.Orange : Color.white;
    }

    // The raid HUD's other words and colours (UI build S2). Pure: reads the raid, the tests call it directly.
    public static class HudText
    {
        public const float CoopWaveShift = 150f;                         // co-op: the top line steps right of the partner card
        public static readonly Color HeatCool = PInk.Hex("5b564e");       // heat is ink when cool and warms toward orange near the lock (armour is the pink)

        /// Enemies still to beat in this wave: alive plus queued.
        public static int Left(Raid r) { int n = r.Queue.Count; foreach (var e in r.Enemies) if (e.Alive) n++; return n; }

        /// The waves the line counts: 1 to 4 (the fifth is the boss's: the beats and the banner say it).
        public static int Counted(RulesProfile rules) => Mathf.Max(1, rules.Waves.Length - 1);

        /// WAVE n/4 · k LEFT in waves 1 to 4, GET READY before the first; null from the point lighting on (no "Final wave", no "WAVE 5/5").
        public static string WaveLine(Raid r) => WaveLine(r, Left(r));
        public static string WaveLine(Raid r, int left)
        {
            if (r.Done || r.Choosing || r.State != RaidState.Playing || r.Phase != ExtractPhase.Waves) return null;
            int n = Counted(r.Rules);
            if (r.Wave <= 0) return "GET READY";
            if (r.Wave > n) return null;
            return "WAVE " + r.Wave + "/" + n + " · " + left + " LEFT";
        }

        /// The top line: the wave line, or the boss beat alone while the boss is up (DROP THE JUGGERNAUT: with its sub line it ran over the
        /// vitals and the co-op partner card, review S2 M1). Every string it can return clears both (HardlightHudLayoutTests).
        public static string TopLine(Raid r, int left)
        {
            if (r.State != RaidState.Playing) return null;
            if (ExtractHud.OnTop(r)) return ExtractHud.BossBeat(r);
            return WaveLine(r, left);
        }

        /// Same key, same top line: the HUD builds the string only when it changes.
        public static long TopKey(Raid r, int left)
        {
            if (r.State != RaidState.Playing || r.Done) return -2;
            if (ExtractHud.OnTop(r)) return -10 - ExtractHud.BossKey(r);
            if (r.Choosing || r.Phase != ExtractPhase.Waves) return -3;
            return r.Wave * 100000L + left;
        }

        /// The wave toasts: "Wave n", "Last wave" on the fourth; none at the fifth (the boss banner says it).
        public static string WaveToast(int wave, int waves) => wave >= waves ? null : wave == waves - 1 ? "Last wave" : "Wave " + wave;
        public static string ClearedToast(int wave, int waves) => wave >= waves ? null : "Wave " + wave + " cleared";

        /// Heat's colour: ink when cool, warming toward orange from 60% to the lock; orange while locked, so it never reads as the pink armour bar.
        public static Color HeatColour(float heat01, bool locked) => locked ? PInk.Orange : Color.Lerp(HeatCool, PInk.Orange, Mathf.InverseLerp(0.6f, 1f, heat01));

        static readonly string[] locked = new string[1000];
        /// HEAT, HEAT x1.5 under Overclock, LOCKED n.n s while the guns are locked (built once per tenth, then kept).
        public static string HeatLabel(float over, bool overclock)
        {
            if (over > 0f) { int t = Mathf.Clamp(Mathf.CeilToInt(over * 10f), 0, locked.Length - 1); return locked[t] ??= "LOCKED " + (t / 10) + "." + (t % 10) + " s"; }
            return overclock ? "HEAT x1.5" : "HEAT";
        }

        /// The pilot tag over the vitals: none in solo, P1 or P2 in co-op.
        public static string PilotTag(int slot, bool coop) => coop ? "P" + (slot + 1) : null;

        /// A Bandwidth tick lights exactly when the meter covers the power's cost.
        public static bool TickLit(float bandwidth, float cost) => bandwidth + 1e-4f >= cost;
        /// Where a cost sits along a bar of this width (the fill's 4 px inset on each side).
        public static float TickX(float cost, float width) => 4f + Mathf.Clamp01(cost / HlTune.BandwidthMax) * (width - 8f);

        /// A key cap's fill: pink when ready, cyan while it charges; both see-through so the key reads over it.
        public static Color CapFill(bool ready) { var c = ready ? PInk.Pink : PInk.Cyan; c.a = 0.55f; return c; }
    }

    // The boss banner (canon uplink-boss-banner-v1, lettered JUGGERNAUT, kr0 2026-11-16): once per boss as it lands, Seconds long; then the bar.
    public static class BossBanner
    {
        public const string Word = Ui.PlayerWords.Juggernaut;
        public const float Seconds = 1.5f, FadeIn = 0.15f, FadeOut = 0.3f;
        public static Color Colour => Hardlight.Runtime.Feel.HlPalette.GovRed;

        /// A boss is down on the street (alive, no longer dropping) that the banner has not shown yet: id is its enemy id.
        public static bool Due(Raid r, int shownFor, out int id)
        {
            id = 0;
            foreach (var e in r.Enemies)
                if (e.Alive && e.Kind == EnemyKind.Boss && !e.Dropping) { if (e.Id == shownFor) return false; id = e.Id; return true; }
            return false;
        }

        /// The banner's alpha t seconds in: full (the juicer slams it); with reduced effects a fade in and out, never a slam.
        public static float Alpha(float t, bool reduced) => t < 0f || t >= Seconds ? 0f : !reduced ? 1f : Mathf.Clamp01(Mathf.Min(t / FadeIn, (Seconds - t) / FadeOut));
        /// The banner's scale: 1 here; HudFeel adds the slam outside reduced effects.
        public static float Scale(float t, bool reduced) => 1f;

        /// The weak point's hot red: brighter and warmer than the fill, still State red (blue under a third of red), never toward white or pink.
        public static readonly Color Hot = PInk.Hex("ff3b1f");
        /// The boss bar's fill: State red, heating toward Hot while a weak point is open (blink 0..1).
        public static Color Fill(float blink) => Color.Lerp(Colour, Hot, Mathf.Clamp01(blink));
    }
}
