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
        Text armorLabel, heatLabel, atbLabel, grade, comboX, wave, scrap, toast, endTitle, endBody, bwLabel, pilotTag, armorNum, heatNum, bwNum;
        public Font Letter => letter; public Font Shout => shout;      // the Netsight map layer draws with the HUD's fonts
        // the Bandwidth bar's ticks: one per open hand slot at the power's cost (Mk and Uplink antenna in), its cast key under it; lit when the meter covers it
        readonly RectTransform[] bwTick = new RectTransform[Loadout.HandSize]; readonly Image[] bwTickImg = new Image[Loadout.HandSize]; readonly Text[] bwTickLabel = new Text[Loadout.HandSize];
        readonly int[] shownPower = new int[Loadout.HandSize];   // hand id x 8 + level + 1000 of what each tick marks (0: a closed slot)
        readonly bool?[] shownLit = new bool?[Loadout.HandSize];
        readonly float[] tickXs = new float[Loadout.HandSize]; readonly bool[] tickOpen = new bool[Loadout.HandSize]; bool tickKeysDirty;
        public static readonly Color CardIdle = new Color(0.62f, 0.6f, 0.56f);
        public const float HudBottom = 240f, HudTopLeftW = 680f, HudTopLeftH = 500f;   // px at 1080 p: the tip card's floor, and the top-left column (partner card, effects, comms; GDD-D253 moved the bars bottom left)
        // The vitals (UI S4, kr0's 11-16 canon hud-v1): no panel. Three outlined bars top left, each with its word on the left and its number on the
        // right: ARMOUR (pink), HEAT (orange, LOCKED n s), the slim unlabelled heavy line under heat, BANDWIDTH (cyan, ten segments) with a ▼
        // marker over it at each open slot's cost, labelled with the slot's key; the TAB cap at the end of the Bandwidth number. Rows are top edges
        // from the block's top. Under it the cast strip (CastBottom): [1] [2] [3] powers with their cost, [R] TRACE, [Q] the shoulder, in one row.
        // GDD-D253 (kr0's layout sketch, 2026-12-02): the block sits bottom left (VitalsBottom up from the canvas foot) to make room for the radar
        // bottom right; VitalsTop is the same block's top edge down from the top of a 1080-tall canvas (16:9), kept for readers that count from the top.
        public const float VitalsX = 40f, VitalsBottom = 138f, VitalsW = 490f, VitalsH = 150f;
        public const float VitalsTop = 1080f - VitalsBottom - VitalsH;
        public const float WordW = 146f, BarX = 150f, BarW = 210f, BarH = 30f, NumX = 368f, NumW = 54f, CapX = 424f;
        public const float RowArmour = -4f, RowHeat = -42f, RowHeavy = -78f, RowBw = -112f, RowHeader = RowArmour;
        public const int Segments = 10;
        public const float CastBottom = 72f, CastH = 32f, CastW = 300f, CastGap = 22f, CastStripW = 860f;   // GDD-D253: the cast strip under the bars, one row from VitalsX (a row's word box CastW; CastStripW the band it may fill)
        /// The cast strip's band in canvas units (bottom-left origin), clear above the bottom-centre pod chip (HlPodHud.ChipRect).
        public static Rect CastRect() => new Rect(VitalsX, CastBottom, CastStripW, CastH);
        public const float ScrapTop = Ui.CrackdownStrip.Top + Ui.CrackdownStrip.Head, ScrapW = Ui.CrackdownStrip.W, ScrapH = 70f;   // feedback 6ae4c2f1: one column, the scrap plate as wide as the Crackdown plate;   // the Crackdown strip at the top right and the scrap count (a gear and the number) under it (kr0 2026-11-23)
        public const float ComboGap = 20f, ComboHead = 65f;   // the COMBO word's top above the combo root (its label sits at y +30, 60 pt tall)
        public static float ComboY => -(ScrapTop + ScrapH + ComboGap + ComboHead);   // the combo sits under the Crackdown and scrap column (play pass 2026-11-30)
        public const float ScrapY = 1080f - ScrapTop - ScrapH;   // its foot from the bottom at 1080 p
        public const float ExtractTop = 222f, ExtractW = 640f, ExtractH = 88f;   // the Uplink strip (beat and sub line in one card) top centre; slimmed from 820 x 104 (kr0 2026-11-23, ee8d4dcf: it took too much of the centre)
        public const float BossTrackW = 700f, BossTrackX = 0f, BossTrackY = 4f;  // the boss bar's track under JUGGERNAUT, centred in the bar (y from its middle)
        public const float BossZoneH = 14f;                          // the zone bar under the boss beat (S4 review M3)
        Image bossZone, bossZoneFill;
        public float BossZoneFill => bossZone.gameObject.activeInHierarchy ? bossZoneFill.fillAmount : -1f;                          // the boss beat under the bar (UI S4), the shout font
        public const float TickH = 12f, TickY = BarH * 0.5f + 10f;   // a Bandwidth marker: a ▼ over the bar's top rim, its point 4 px above the rim
        public const float WordH = 24f;                              // the bar word's glyph height (24 px letter) centred in the bar
        public static readonly Color Hazard = PInk.Hex("ffc229");                   // WEAK POINT! (canon uplink-boss-banner-v1)
        public const float WeakPopTime = 0.18f;
        /// WEAK POINT!'s pop-in: from 0.4 up past 1 (about 1.25 at two thirds) and back to 1 as t runs 0 to 1.
        public static float WeakPopScale(float t) { t = Mathf.Clamp01(t); return t < 0.66f ? Mathf.Lerp(0.4f, 1.25f, t / 0.66f) : Mathf.Lerp(1.25f, 1f, (t - 0.66f) / 0.34f); }
        public static readonly Color SubCyan = PInk.Hex("1aa8c8");                  // the strip's sub line: crew cyan, dark enough for cream paper
        Image bw;
        Hardlight.Runtime.Ui.WardenPips wardenPips;
        RectTransform bossRoot; Image bossFill, bossTrack, bossResist; Text bossWeak; float weakPop; readonly Image[] bossPip = new Image[3]; float bossShown = -1; int bossPhaseShown = -1;   // the boss bar (QA UX-2)
        RectTransform abilRoot, pingRoot; Image pingCard, abilCard, tabCard; Image abilFill, pingFill; Text abilName, pingWord, tabKey;
        // the cast list (UI S4): rows 0..2 the hand slots, 3 Trace (R), 4 the shoulder (Q); a hidden row leaves no gap
        public const int CastRows = 5;
        readonly RectTransform[] castRow = new RectTransform[CastRows]; readonly Text[] castKey = new Text[CastRows], castWord = new Text[CastRows];
        readonly Image[] castCap = new Image[CastRows], castFill = new Image[CastRows]; readonly CanvasGroup[] castGroup = new CanvasGroup[CastRows];
        readonly int[] castShown = new int[CastRows]; readonly bool[] castOn = new bool[CastRows]; int castLayout = -1;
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
        RectTransform holdRoot;   // QA U2: the hold ring and its HOLD E on the terminal's screen point (ExtractHud.PromptAt), not the reticle
        Text holdLabel; readonly Feel.UplinkVoice holdVoice = new Feel.UplinkVoice(); float dropFrom, dropT = -1f, dropShake;
        Ui.CommsCard comms;
        Ui.EffectsRow effects; Image heatGlow;
        Ui.MinimapRadar radar;                            // GDD-D253: Krew Ears, bottom right
        public Ui.MinimapRadar Radar => radar;
        Ui.AlertLevelPanel alertLevel;                    // GDD-D234: the Alert Level panel over the scrap count (was the Crackdown strip)
        public Ui.AlertLevelPanel AlertLevel => alertLevel;
        Ui.AlertLevelBeat alertBeat;                      // GDD-D234 juice: the level-up beat, the eased fill, the x2 tick
        public Ui.EffectsRow Effects => effects;
        public string HoldLabelText => holdLabel.gameObject.activeSelf ? holdLabel.text : null;
        public bool HoldDropping => dropT >= 0f;
        public Ui.CommsCard Comms => comms;
        Text extractDist; int extractDistShown = -1;
        public string ExtractArrowText => extractDist != null ? extractDist.text : "";
        public bool ExtractArrowShown => extractArrow.gameObject.activeSelf;
        public float ComboDrainFill => comboDrain.fillAmount;
        public bool ComboStillShown => comboStill.gameObject.activeSelf;
        public Color ComboDrainColour => comboDrain.color;
        // the latched mag-winch (GDD-D168, game-feel GF-5): a fixed cyan arc over the crosshair that drains over the 3 s latch, pink pips for the
        // pulses (one after a Miss), a clutch brighten on the press, and "CLICK RMB · REEL" on the pilot's first latch this session. Nothing like the
        // timing ring: it never shrinks, sits over the crosshair as an open arc, and the ring never runs while latched.
        Image heatRingArc, heatRingTrack;   // U3: heat on the reticle, a left arc inside the winch's ring
        public float HeatRingFill => heatRingArc.fillAmount * 360f / ReticleHeat.Span;
        public Color HeatRingColour => heatRingArc.color;
        public bool HeatRingShown => heatRingArc.gameObject.activeSelf;
        Image winchArc, winchTrack; readonly Image[] winchPip = new Image[HlTune.WinchPulses]; readonly float[] pipPop = new float[HlTune.WinchPulses];
        Text winchHint; int pipsLeftShown = -1; float clutchGlow; static bool winchHintSeen;
        Image winchStun;   // GF-3 (build): a hazard ring clamped to the frame edge while a winch Perfect's stun runs on a latched enemy near or off it
        public bool WinchStunMarkShown => winchStun.gameObject.activeSelf;
        public Vector2 WinchStunMarkAt => winchStun.rectTransform.anchoredPosition;
        public string HeavyWord => atbLabel.text;
        public bool WinchArcShown => winchArc.gameObject.activeSelf;
        public float WinchArcFill => winchArc.fillAmount;
        public int WinchPipsShown { get { int n = 0; foreach (var p in winchPip) if (p.gameObject.activeSelf) n++; return n; } }
        public string WinchHintText => winchHint.gameObject.activeSelf ? winchHint.text : null;
        public static void WinchHintReset_ForTest() => winchHintSeen = false;
        Image lockMark; float lockT; Vector3 lockAt, mechAt;
        // P2: the low-armour edge and heartbeat (DP-2), the strip's plate (DP-13), the sniper's paint off screen (DP-4), the combo's fade (DP-17)
        Image lowEdge, stripPlate; CanvasGroup stripPlateGroup, comboGroup; AudioSource heartVoice; AudioClip heartClip;
        readonly Image[] paintBeam = new Image[2], paintArrow = new Image[2];
        readonly Image[] shooterArrow = new Image[3]; readonly int[] shooterIds = new int[3];   // QA F9 (2026-12-06): drones shooting me from off screen or under the bottom HUD
        float lowT, heartT, comboAge; int comboSeen = -1; bool tabTaught; Raid tabRaid; Vector4 stripBoxSet = new Vector4(-1, -1, -1, -1);
        /// Tests: the low-armour edge's alpha now (0 hidden), the armour bar in its low colour, the heartbeats played this raid.
        public float LowEdgeAlpha => lowEdge != null && lowEdge.gameObject.activeSelf ? lowEdge.color.a : 0f;
        public int Heartbeats { get; private set; }
        /// Tests: the strip's plate is up, its rect on the canvas (bottom-left origin), and the sniper paint marks shown.
        public bool StripPlateShown => stripPlate != null && stripPlate.gameObject.activeSelf;
        public Rect StripPlateRect { get; private set; }
        public int PaintMarksShown { get { int n = 0; foreach (var a in paintArrow) if (a != null && a.gameObject.activeInHierarchy) n++; return n; } }
        public Vector2 PaintArrowAt(int i) => paintArrow[i].rectTransform.anchoredPosition;
        public float ComboAlpha => comboGroup != null ? comboGroup.alpha : 1f;
        public bool TimingCueShown => timing.enabled && cueRing;
        bool cueRing;   // the sniper-lock edge mark (workstream B reads it): where the laser locked, for a moment
        public const float LockMarkTime = 0.6f;
        public bool LockMarkShown => lockMark != null && lockMark.gameObject.activeSelf;
        // the boss banner (canon uplink-boss-banner-v1, lettered JUGGERNAUT): a cream band across the screen as the boss lands, BossBanner.Seconds
        RectTransform bannerRoot; Text bannerText; CanvasGroup bannerGroup; float bannerT = -1f, bannerHush; int bannerFor; Raid bannerRaid;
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
        float bwPulse, bwDrain, prevBw = -1, chipShake, refuseFlash;
        /// Bandwidth under this throbs pink and faster while a Netsight view drains it (kr0 report 9dabf98f).
        public const float BwDrainLow = 20f;
        /// Tests: how far the draining throb is in, 0 to 1.
        public float BwDraining => bwDrain;
        RectTransform commsRt; int shownEffects = -1, shownArmour = -1, shownHeat = -1;
        int shownCombo = -1, shownScrap = -1, shownBw = -1; bool? shownCoop; string shownAbil;
        public Action OnRestart, OnStart;
        public Ui.PartnerCard Partner;                    // net play: the partner's card, arrow and brace tag
        /// The local pilot's slot: the vitals header shows its tag ("P2" in the slot's colour) in co-op only; solo shows no tag.
        public void SetLocalSlot(int slot) { localIdx = slot; pilotTag.text = HudText.PilotTag(slot, true); pilotTag.color = Ui.PartnerCard.SlotColour(slot); }
        public bool TitleShown => titleRoot.gameObject.activeSelf;
        public string GradeText => grade.text; public string ToastText => toast.text;
        public bool ToastUp => toastT > 0f;
        /// The WAVE n CLEARED toast is the one up: LoopHud's breather strip waits for it alone (N7; review S1: a dash or cast toast in the
        /// breather no longer hides the countdown).
        public bool ClearedToastUp => toastT > 0f && toastCleared;
        bool toastCleared;   // tests read what the HUD printed
        public string WaveText => wave.gameObject.activeSelf ? wave.text : null;
        public RectTransform Vitals => p1Root;
        public string ArmourLabel => armorLabel.text; public string HeatLabel => heatLabel.text;
        public Color ArmourColour => armor.color; public Color HeatColour => heat.color;
        public string PilotTagShown => pilotTag.gameObject.activeInHierarchy ? pilotTag.text : null;
        /// Tests: the Bandwidth tick of hand slot i, its x along the bar (null when the slot is closed) and whether it is lit.
        public float? TickX(int i) => bwTick[i].gameObject.activeSelf ? bwTick[i].anchoredPosition.x : (float?)null;
        public bool TickLit(int i) => bwTick[i].gameObject.activeSelf && shownLit[i] == true;
        public string TickKey(int i) => bwTickLabel[i].text;
        /// Tests: the cast list as drawn, top to bottom (the key, the words, dim under its cost).
        public List<(string key, string words, bool dim)> CastList()
        {
            var l = new List<(string, string, bool)>(); var order = new List<int>();
            for (int i = 0; i < CastRows; i++) if (castRow[i].gameObject.activeSelf) order.Add(i);
            order.Sort((a, b) => castRow[a].anchoredPosition.x.CompareTo(castRow[b].anchoredPosition.x));   // GDD-D253: left to right
            foreach (int i in order) l.Add((castKey[i].text, castWord[i].text, castGroup[i].alpha < 0.99f));
            return l;
        }
        public RectTransform CastRow(int i) => castRow[i];
        public string ScrapText => scrap.text;
        public RectTransform ScrapRoot => scrapRoot; public RectTransform ComboRoot => comboRoot;
        public string ArmourNumber => armorNum.text; public string HeatNumber => heatNum.text; public string BandwidthNumber => bwNum.text;
        public bool TabLit => tabCard.color == PInk.Pink;
        public RectTransform AbilityCap => abilRoot;
        public Color BossFillColour => bossFill.color;
        public string BossWeakText => bossWeak.gameObject.activeSelf ? bossWeak.text : null;
        public Vector2 BossWeakAt => bossWeak.rectTransform.anchoredPosition;
        public bool BossWeakShown => bossWeak.gameObject.activeSelf;
        public string BossLabel { get; private set; }
        Text bossLabelText; int bossKindShown = -1;   // the bar's name follows the boss's kind (WARDEN or JUGGERNAUT)

        // P2 review: the strip box goes with the HUD (all zero means "no strip" for P3's shaders)
        void OnDisable() { if (stripBoxSet != Vector4.zero) { stripBoxSet = Vector4.zero; Shader.SetGlobalVector(Ui.ObjectiveStrip.StripBoxId, Vector4.zero); } }
        void OnDestroy() => OnDisable();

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
            { // P2 (DP-2): the low-armour edge, a dark red vignette under every HUD piece (LowArmour), hidden until the armour runs low
                lowEdge = Img(combatRoot, "LowArmourEdge", LowArmour.EdgeSprite(), new Color(LowArmour.EdgeColour.r, LowArmour.EdgeColour.g, LowArmour.EdgeColour.b, 0f), Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
                var le = lowEdge.rectTransform; le.anchorMin = Vector2.zero; le.anchorMax = Vector2.one; le.offsetMin = le.offsetMax = Vector2.zero;
                lowEdge.gameObject.SetActive(false);
            }
            // the vitals (UI S4, canon hud-v1): no panel; three outlined bars with their words and numbers, the ▼ markers over Bandwidth
            var p1 = Img(combatRoot, "P1", null, new Color(0, 0, 0, 0), new Vector2(VitalsX, VitalsBottom), new Vector2(VitalsW, VitalsH), new Vector2(0, 0));   // GDD-D253: bottom left
            p1Root = p1.rectTransform;
            pilotTag = Label(p1Root, "P1", shout, 30, Ui.PartnerCard.SlotColour(0), Vector2.zero, 2f);
            SideText(pilotTag, new Vector2(0, 1), new Vector2(56, BarH), new Vector2(CapX, RowArmour), TextAnchor.MiddleLeft); pilotTag.gameObject.SetActive(false);
            armor = VBar(p1Root, "ARMOUR", PInk.Pink, RowArmour, Color.white, out armorLabel, out armorNum);
            heat = VBar(p1Root, "HEAT", HudText.HeatCool, RowHeat, Color.white, out heatLabel, out heatNum);
            { // the heavy: a slim line under heat, unlabelled (its state word stays for the tests, hidden)
                var tr = Img(p1Root, "HEAVY", null, new Color(0.08f, 0.07f, 0.12f, 0.45f), new Vector2(BarX + 6f, RowHeavy), new Vector2(BarW - 12f, 8f), new Vector2(0, 1));
                atb = Img(tr.rectTransform, "Fill", fill, PInk.Cyan, Vector2.zero, Vector2.zero, Vector2.zero); Stretch(atb, 0f);
                atbLabel = Label(p1Root, "HEAVY", letter, 22, PInk.Ink0, Vector2.zero, 0f); atbLabel.gameObject.SetActive(false);
            }
            bw = VBar(p1Root, "BANDWIDTH", PInk.Cyan, RowBw, PInk.Cyan, out bwLabel, out bwNum);
            var bwTrack = (RectTransform)bw.rectTransform.parent;
            for (int i = 1; i < Segments; i++)
            {   // ten segments: thin ink dividers across the fill
                var d = Img(bwTrack, "Seg", null, new Color(PInk.Ink0.r, PInk.Ink0.g, PInk.Ink0.b, 0.55f), new Vector2(HudText.TickX(HlTune.BandwidthMax * i / Segments, BarW), 0f), new Vector2(2f, BarH - 10f), new Vector2(0, 0.5f));
                d.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            }
            for (int i = 0; i < Loadout.HandSize; i++)
            {
                var tk = Img(bwTrack, "tick" + (i + 1), Ui.HlUi.Down, Color.white, Vector2.zero, new Vector2(14, TickH), new Vector2(0, 0.5f));   // a ▼ over the top rim at the cost
                tk.rectTransform.pivot = new Vector2(0.5f, 0.5f); bwTick[i] = tk.rectTransform; bwTickImg[i] = tk;
                var tl = Label(bwTrack, (i + 1).ToString(), shout, 24, Color.white, Vector2.zero, 2f);
                var tr = tl.rectTransform; tr.anchorMin = tr.anchorMax = new Vector2(0, 0.5f); tr.pivot = new Vector2(0f, 0.5f); tr.sizeDelta = new Vector2(24, 26); bwTickLabel[i] = tl; tl.alignment = TextAnchor.MiddleLeft;
                tk.gameObject.SetActive(false); tl.gameObject.SetActive(false);
            }

            arrowsRoot = Node(combatRoot, "Arrows");
            winchStun = Img(arrowsRoot, "WinchStun", ringPlain, Feel.StunFx.Hazard, Vector2.zero, new Vector2(70, 70), new Vector2(0.5f, 0.5f)); winchStun.gameObject.SetActive(false);
            for (int i = 0; i < paintBeam.Length; i++)
            {   // P2 (DP-4): a sniper painting me from off screen: its laser from the edge to me and an arrow at the edge toward it
                paintBeam[i] = Img(arrowsRoot, "SniperPaintBeam", null, Hardlight.Runtime.Feel.HlPalette.GovGlow, Vector2.zero, new Vector2(10, Hardlight.Runtime.Feel.SniperLaser.EdgeTrackW), new Vector2(0.5f, 0.5f));
                paintBeam[i].rectTransform.pivot = new Vector2(0f, 0.5f);
                paintArrow[i] = Img(arrowsRoot, "SniperPaintArrow", Ui.HlUi.Down, Hardlight.Runtime.Feel.HlPalette.GovGlow, Vector2.zero, new Vector2(46, 34), new Vector2(0.5f, 0.5f));
                paintArrow[i].gameObject.AddComponent<Outline>().effectColor = PInk.Ink0;
                paintBeam[i].gameObject.SetActive(false); paintArrow[i].gameObject.SetActive(false);
            }
            for (int i = 0; i < shooterArrow.Length; i++)
            {   // QA F9: a drone winding up on me, or whose orb flies at me, that I cannot see: a small red arrow at the edge toward it
                shooterArrow[i] = Img(arrowsRoot, "ShooterArrow", Ui.HlUi.Down, Feel.HlPalette.GovRed, Vector2.zero, new Vector2(34, 26), new Vector2(0.5f, 0.5f));
                shooterArrow[i].gameObject.AddComponent<Outline>().effectColor = PInk.Ink0;
                shooterArrow[i].gameObject.SetActive(false);
            }
            lockMark = Img(arrowsRoot, "SniperLock", ringPlain, Hardlight.Runtime.Feel.HlPalette.GovGlow, Vector2.zero, new Vector2(86, 86), new Vector2(0.5f, 0.5f)); lockMark.gameObject.SetActive(false);
            extractArrow = Img(arrowsRoot, "ExtractArrow", Hardlight.Runtime.Ui.NetsightArt.Beacon(), PInk.Cyan, Vector2.zero, new Vector2(64, 64), new Vector2(0.5f, 0.5f)); extractArrow.gameObject.SetActive(false);
            extractDist = Ui.HlUi.Label(extractArrow.rectTransform, "", 24, PInk.Cyan, new Vector2(0, -50f), new Vector2(160, 30), TextAnchor.MiddleCenter, true, 3f);   // QA 2026-12-02: the Uplink pointer says how far
            crosshair = Node(combatRoot, "Crosshair");
            crossRing = Img(crosshair, "Ring", ring, PInk.Pink, Vector2.zero, new Vector2(120, 120), new Vector2(0.5f, 0.5f));
            Img(crosshair, "Cross", cross, Color.white, Vector2.zero, new Vector2(96, 96), new Vector2(0.5f, 0.5f));
            visCursor = Img(combatRoot, "VisionCursor", ringPlain, PInk.Cyan, Vector2.zero, new Vector2(54, 54), new Vector2(0.5f, 0.5f));   // GDD-D267: the vision cursor
            visDot = Img(visCursor.rectTransform, "Dot", null, PInk.Cyan, Vector2.zero, new Vector2(8, 8), new Vector2(0.5f, 0.5f));
            visCursor.gameObject.SetActive(false);
            holdRoot = Node(combatRoot, "HoldPrompt"); holdRoot.anchorMin = holdRoot.anchorMax = new Vector2(0.5f, 0.5f); holdRoot.sizeDelta = Vector2.zero;
            holdTrack = Img(holdRoot, "HoldTrack", ringPlain, new Color(0.08f, 0.07f, 0.12f, 0.45f), Vector2.zero, new Vector2(190, 190), new Vector2(0.5f, 0.5f));
            holdRing = Img(holdRoot, "Hold", ringPlain, PInk.Cyan, Vector2.zero, new Vector2(190, 190), new Vector2(0.5f, 0.5f));
            holdRing.type = Image.Type.Filled; holdRing.fillMethod = Image.FillMethod.Radial360; holdRing.fillOrigin = (int)Image.Origin360.Top; holdRing.fillClockwise = true;
            holdRing.gameObject.SetActive(false); holdTrack.gameObject.SetActive(false);
            holdLabel = Label(holdRoot, ExtractHud.HoldPrompt, shout, 40, PInk.Cyan, new Vector2(0, 128), 3f); holdLabel.rectTransform.sizeDelta = new Vector2(320, 56);
            holdLabel.gameObject.SetActive(false);
            timing = Img(crosshair, "Timing", ringPlain, PInk.Pink, Vector2.zero, new Vector2(120, 120), new Vector2(0.5f, 0.5f));
            {   // the latched winch: track and arc share a thick ring sprite, filled radially from the top so only an arc over the crosshair shows
                var band = InkUiArt.Ring(16f, 0, 6f);
                winchTrack = Img(crosshair, "WinchTrack", band, new Color(0.08f, 0.07f, 0.12f, 0.5f), Vector2.zero, new Vector2(230, 230), new Vector2(0.5f, 0.5f));
                winchArc = Img(crosshair, "WinchArc", band, PInk.Cyan, Vector2.zero, new Vector2(230, 230), new Vector2(0.5f, 0.5f));
                foreach (var im in new[] { winchTrack, winchArc }) { im.type = Image.Type.Filled; im.fillMethod = Image.FillMethod.Radial360; im.fillOrigin = (int)Image.Origin360.Top; im.fillClockwise = true; }
                winchTrack.fillAmount = Feel.WinchCues.ArcSpan / 360f; winchTrack.rectTransform.localRotation = Quaternion.Euler(0, 0, Feel.WinchCues.ArcSpan * 0.5f);
                for (int i = 0; i < winchPip.Length; i++)
                {
                    var pip = Img(crosshair, "WinchPip" + i, null, PInk.Pink, new Vector2((i - 1) * 30f, 82f), new Vector2(16, 16), new Vector2(0.5f, 0.5f));
                    pip.rectTransform.localRotation = Quaternion.Euler(0, 0, 45f); winchPip[i] = pip; pip.gameObject.SetActive(false);
                }
                winchHint = Label(crosshair, Feel.WinchCues.Hint, shout, 34, PInk.Cyan, new Vector2(0, 150), 3f); winchHint.rectTransform.sizeDelta = new Vector2(420, 50);
                winchArc.gameObject.SetActive(false); winchTrack.gameObject.SetActive(false); winchHint.gameObject.SetActive(false);
            }
            {   // heat on the reticle (U3): a thin arc on the left, inside the winch's ring (230) and outside the cross and the timing ring; the bar stays
                var band = InkUiArt.Ring(16f, 0, 6f);
                heatRingTrack = Img(crosshair, "HeatTrack", band, new Color(0.08f, 0.07f, 0.12f, 0.45f), Vector2.zero, new Vector2(160, 160), new Vector2(0.5f, 0.5f));
                heatRingArc = Img(crosshair, "HeatArc", band, PInk.Cyan, Vector2.zero, new Vector2(160, 160), new Vector2(0.5f, 0.5f));
                foreach (var im in new[] { heatRingTrack, heatRingArc })
                {   // filled radially from the bottom, clockwise: up the left side; turned so the span is centred on nine o'clock
                    im.type = Image.Type.Filled; im.fillMethod = Image.FillMethod.Radial360; im.fillOrigin = (int)Image.Origin360.Bottom; im.fillClockwise = true;
                    im.rectTransform.localRotation = Quaternion.Euler(0, 0, -(ReticleHeat.Span * 0.25f));
                }
                heatRingTrack.fillAmount = ReticleHeat.Span / 360f; heatRingArc.fillAmount = 0f;
            }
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
            // the cast list (UI S4): [1] BLACKOUT 40, [2] DECOY 25, [3] when open, [R] TRACE 20, [Q] the shoulder with its cooldown; a row is dim
            // under its cost. The R and Q caps keep their wiggle and tip hooks (pingRoot, abilRoot).
            castWrap = Node(combatRoot, "CastList"); castWrap.anchorMin = Vector2.zero; castWrap.anchorMax = Vector2.one; castWrap.offsetMin = castWrap.offsetMax = Vector2.zero;   // GDD-D250: one group over the cast rows
            for (int i = 0; i < CastRows; i++) BuildCastRow(i);
            pingCard = castCap[3]; pingRoot = pingCard.rectTransform; pingFill = castFill[3]; pingWord = castWord[3];
            abilCard = castCap[4]; abilRoot = abilCard.rectTransform; abilFill = castFill[4]; abilName = castWord[4]; castRow[4].gameObject.SetActive(false);
            // TAB at the end of the Bandwidth number: lights pink when a power is affordable, takes the GDD-D106 wiggle
            tabCard = Cap("NetHint", KeyMap.KeyLabel(KeyMap.Current.Get(Act.Vision)).ToUpperInvariant(), RowBw, 64f, out var tabFill, out tabKey);   // GDD-D267: the vision key (Tab), where powers cast
            hintRoot = tabCard.rectTransform; tabAt = hintRoot.anchoredPosition;
            tabFill.transform.parent.gameObject.SetActive(false); hintImg = tabCard; paperTint = CardIdle;
            visChip = Label(hintRoot, Ui.PlayerWords.VisionOnChip, shout, 26, PInk.Cyan, Vector2.zero, 2f);   // QA U8 (2026-12-06): Netsight vision left on drains Bandwidth, so it says so beside the key
            { var t = visChip.rectTransform; t.anchorMin = t.anchorMax = new Vector2(1f, 0.5f); t.pivot = new Vector2(0f, 0.5f); t.anchoredPosition = new Vector2(10f, 0f); t.sizeDelta = new Vector2(220f, BarH + 6f); visChip.alignment = TextAnchor.MiddleLeft; visChip.gameObject.SetActive(false); }
            Gate(0, heat.rectTransform.parent); Gate(0, heatLabel); Gate(0, heatNum);                     // GDD-D250: HEAT from JET AND DASH
            Gate(2, atb.rectTransform.parent);                                                              // the heavy's line from HEAVY
            Gate(3, bw.rectTransform.parent); Gate(3, bwLabel); Gate(3, bwNum); Gate(3, hintRoot); Gate(3, castWrap);   // Bandwidth, the cast list and TAB when the beats end
            BuildHintIcons(); BuildUsePrompt();
            effects = Ui.EffectsRow.Create(combatRoot);          // active effects under the vitals (GDD-D107)
            { var ht = (RectTransform)heat.rectTransform.parent; heatGlow = Img(ht, "OverclockGlow", border, PInk.Pink, Vector2.zero, Vector2.zero, new Vector2(0, 0)); var g = heatGlow.rectTransform; g.anchorMin = Vector2.zero; g.anchorMax = Vector2.one; g.offsetMin = new Vector2(-9, -9); g.offsetMax = new Vector2(9, 9); heatGlow.enabled = false; }
            Partner = Ui.PartnerCard.Create(combatRoot);
            { // Krew comms (Ui.Comms): top left under the effects, never over the crosshair; the speaker's portrait on the left
                comms = Ui.CommsCard.Build(combatRoot, letter, shout);
                commsRt = comms.Root;
            }
            comboRoot = Node(combatRoot, "Combo");
            comboRoot.anchorMin = comboRoot.anchorMax = new Vector2(1, 1); comboRoot.anchoredPosition = new Vector2(-150, ComboY);
            Label(comboRoot, "COMBO", shout, 60, Color.white, new Vector2(0, 30), 4f);
            comboX = Label(comboRoot, "x2", shout, 110, Color.white, new Vector2(0, -50), 5f);
            comboRoot.localRotation = Quaternion.Euler(0, 0, 4);
            comboGroup = comboRoot.gameObject.AddComponent<CanvasGroup>(); comboGroup.interactable = false; comboGroup.blocksRaycasts = false;
            { // the combo's drain bar under the number (GDD-D97): empties as the combo timer runs; orange with STILL x2 while the mech stands still
                var tr = Img(comboRoot, "DrainTrack", null, new Color(0.08f, 0.07f, 0.12f, 0.45f), new Vector2(0, -128), new Vector2(240, 14), new Vector2(0.5f, 0.5f));
                comboDrain = Img(tr.rectTransform, "Drain", fill, Color.white, Vector2.zero, Vector2.zero, new Vector2(0, 0));
                var f = comboDrain.rectTransform; f.anchorMin = Vector2.zero; f.anchorMax = Vector2.one; f.offsetMin = f.offsetMax = Vector2.zero; comboDrain.type = Image.Type.Filled; comboDrain.fillMethod = Image.FillMethod.Horizontal;
                comboStill = Label(comboRoot, ExtractHud.StillText, shout, 30, PInk.Orange, new Vector2(0, -162), 3f); comboStill.gameObject.SetActive(false);
            }

            // P2 (DP-13): the strip's cream plate (the comms cards' paper), behind the line and the readout; sized to them each time the line changes
            stripPlate = Img(combatRoot, "StripPlate", panel, paper, new Vector2(0, -Ui.ObjectiveStrip.PlateTop), new Vector2(Ui.ObjectiveStrip.PlateW(0f, 0f), Ui.ObjectiveStrip.PlateH(true)), new Vector2(0.5f, 1));
            stripPlateGroup = stripPlate.gameObject.AddComponent<CanvasGroup>(); stripPlateGroup.interactable = false; stripPlateGroup.blocksRaycasts = false;
            stripPlate.gameObject.SetActive(false);
            // the objective strip (GDD-D211, S4): one line (Ui.ObjectiveStrip.Line) at the top centre, MaxW wide at most, and one readout under it;
            // P2: ink words on the plate (no outline)
            wave = Label(combatRoot, "", shout, Ui.ObjectiveStrip.LineSize, PInk.Ink0, Vector2.zero, 0f);
            Anchor(wave.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -Ui.ObjectiveStrip.LineY));
            wave.rectTransform.sizeDelta = new Vector2(Ui.ObjectiveStrip.MaxW, Ui.ObjectiveStrip.LineH);
            wave.horizontalOverflow = HorizontalWrapMode.Wrap; wave.verticalOverflow = VerticalWrapMode.Truncate;
            wave.resizeTextForBestFit = true; wave.resizeTextMinSize = Ui.ObjectiveStrip.LineMinSize; wave.resizeTextMaxSize = Ui.ObjectiveStrip.LineSize;
            BuildReadout();
            // the boss bar, top centre under the top line: JUGGERNAUT, its health in State red, a notch at each phase change, three phase pips,
            // WEAK POINT! in hazard yellow beside the core while a window is open (QA UX-2; canon uplink-boss-banner-v1 lettered JUGGERNAUT, one bar)
            {
                // UI S4 (canon hud-v1): JUGGERNAUT over the red bar, no paper; the boss beat in cyan under it (BossBeatLine)
                var bp = Img(combatRoot, "Boss", null, new Color(0, 0, 0, 0), new Vector2(0, -222), new Vector2(Ui.BossBarPlace.BarW, Ui.BossBarPlace.BarH), new Vector2(0.5f, 1)); bossRoot = bp.rectTransform; bossTrack = bp;
                var lbl = Label(bossRoot, Ui.PlayerWords.Juggernaut, shout, 46, Color.white, Vector2.zero, 2.5f); BossLabel = lbl.text; bossLabelText = lbl;
                { var r = lbl.rectTransform; r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 1f); r.anchoredPosition = new Vector2(0, 6); r.sizeDelta = new Vector2(600, 50); lbl.alignment = TextAnchor.MiddleCenter; }
                var tr = Img(bossRoot, "Track", panel, Color.white, new Vector2(BossTrackX, BossTrackY), new Vector2(BossTrackW, 34), new Vector2(0.5f, 0.5f));
                bossFill = Img(tr.rectTransform, "Fill", fill, Hardlight.Runtime.Feel.HlPalette.GovRed, Vector2.zero, Vector2.zero, new Vector2(0, 0));
                { var f = bossFill.rectTransform; f.anchorMin = Vector2.zero; f.anchorMax = Vector2.one; f.offsetMin = new Vector2(4, 4); f.offsetMax = new Vector2(-4, -4); bossFill.type = Image.Type.Filled; bossFill.fillMethod = Image.FillMethod.Horizontal; }
                // S4 review M3: the zone bar under the beat (the strip's readout, docked under the boss bar)
                bossZone = Img(bossRoot, "Zone", null, ReadoutDim, new Vector2(0, 2), new Vector2(Ui.ObjectiveStrip.BarW, BossZoneH), new Vector2(0.5f, 0f));
                bossZone.gameObject.AddComponent<Outline>().effectColor = PInk.Ink0;
                bossZoneFill = Img(bossZone.rectTransform, "Fill", fill, PInk.Cyan, Vector2.zero, Vector2.zero, new Vector2(0, 0));
                { var f = bossZoneFill.rectTransform; f.anchorMin = Vector2.zero; f.anchorMax = Vector2.one; f.offsetMin = new Vector2(2, 2); f.offsetMax = new Vector2(-2, -2); bossZoneFill.type = Image.Type.Filled; bossZoneFill.fillMethod = Image.FillMethod.Horizontal; }
                bossZone.gameObject.SetActive(false);
                foreach (float share in new[] { HlRoster.BossPhase3, HlRoster.BossPhase2 })
                {
                    var n = Img(tr.rectTransform, "Notch", null, PInk.Ink0, new Vector2(BossTrackW * share, 0), new Vector2(5, 44), new Vector2(0, 0.5f));
                    n.rectTransform.anchorMin = n.rectTransform.anchorMax = new Vector2(0, 0.5f); n.rectTransform.anchoredPosition = new Vector2(BossTrackW * share, 0);
                }
                for (int i = 0; i < 3; i++) bossPip[i] = Img(bossRoot, "Phase" + (i + 1), Hardlight.Runtime.Ui.NetsightArt.Disc(), PInk.Hex("a39d93"), new Vector2(-BossTrackW * 0.5f - 60 + i * 20, BossTrackY), new Vector2(16, 16), new Vector2(0.5f, 0.5f));
                // the Blackout resist: a cyan strip along the track's foot and a RESISTED label that drains over the boss's 3 s shut-off, so the shrug reads as resistance (GF-2)
                bossResist = Img(bossRoot, "Resist", null, PInk.Cyan, new Vector2(BossTrackX, BossTrackY - 19), new Vector2(BossTrackW, 8), new Vector2(0.5f, 0.5f));
                { var rr = bossResist.rectTransform; rr.pivot = new Vector2(0f, 0.5f); rr.anchoredPosition = new Vector2(BossTrackX - BossTrackW * 0.5f, BossTrackY - 19); }   // drains from the right, so it is sized, not filled
                bossResist.gameObject.SetActive(false);
                // kr0 report d748db60 (2026-12-07, "it doesn't say weak point anymore"): WEAK POINT! is back beside the open weak point (Ui.BossBarPlace.WeakAt),
                // on the combat root in canvas pixels from the bottom left; the rest of GDD-D261's cut stands
                bossWeak = Label(combatRoot, "WEAK POINT!", shout, 54, Hazard, Vector2.zero, 4f);
                { var w = bossWeak.rectTransform; w.anchorMin = w.anchorMax = Vector2.zero; w.pivot = new Vector2(0.5f, 0.5f); w.sizeDelta = new Vector2(Ui.BossBarPlace.WeakW, Ui.BossBarPlace.WeakH); }
                bossWeak.gameObject.SetActive(false);
                wardenPips = new Hardlight.Runtime.Ui.WardenPips(bossRoot, BossTrackX, BossTrackY, BossTrackW);   // GF-3: the Warden's four legs and two platforms
                bossRoot.gameObject.SetActive(false);
            }
            { // the Uplink strip: where the boss bar sits (the boss bar is never up while it shows: its beat goes to the top line); the beat, the sub
              // line under it in the same card, the charge or Extract fill along its foot; the sub's ahead arrow (the fonts have no triangle)
                var xp = Img(combatRoot, "Extract", panel, paper, new Vector2(0, -ExtractTop), new Vector2(ExtractW, ExtractH), new Vector2(0.5f, 1)); extractRoot = xp.rectTransform;
                extractText = Label(extractRoot, "", shout, 34, PInk.Ink0, new Vector2(0, 17), 0f); extractText.rectTransform.sizeDelta = new Vector2(ExtractW - 32f, 42);
                extractText.resizeTextForBestFit = true; extractText.resizeTextMinSize = 22; extractText.resizeTextMaxSize = 34;   // the long beats ("UPLINK CHARGED · KILL THE JUGGERNAUT") shrink to fit the slimmer card
                extractSub = Label(extractRoot, "", shout, 24, SubCyan, new Vector2(0, -19), 0f); extractSub.rectTransform.sizeDelta = new Vector2(ExtractW - 32f, 32);
                extractSub.resizeTextForBestFit = true; extractSub.resizeTextMinSize = 16; extractSub.resizeTextMaxSize = 24;
                subArrow = Img(extractSub.rectTransform, "Ahead", Hardlight.Runtime.Ui.NetsightArt.Beacon(), SubCyan, Vector2.zero, new Vector2(24, 24), new Vector2(0.5f, 0.5f)); subArrow.gameObject.SetActive(false);
                var tr = Img(extractRoot, "Track", null, new Color(0.08f, 0.07f, 0.12f, 0.3f), new Vector2(0, 8), new Vector2(ExtractW - 60f, 8), new Vector2(0.5f, 0));
                tr.rectTransform.anchorMin = tr.rectTransform.anchorMax = new Vector2(0.5f, 0); tr.rectTransform.pivot = new Vector2(0.5f, 0); tr.rectTransform.anchoredPosition = new Vector2(0, 8);
                extractFill = Img(tr.rectTransform, "Fill", fill, PInk.Cyan, Vector2.zero, Vector2.zero, new Vector2(0, 0));
                { var f = extractFill.rectTransform; f.anchorMin = Vector2.zero; f.anchorMax = Vector2.one; f.offsetMin = f.offsetMax = Vector2.zero; extractFill.type = Image.Type.Filled; extractFill.fillMethod = Image.FillMethod.Horizontal; }
                tr.gameObject.SetActive(false);
                extractRoot.gameObject.SetActive(false); extractSub.gameObject.SetActive(false);
                extractGroup = xp.gameObject.AddComponent<CanvasGroup>(); extractGroup.interactable = false; extractGroup.blocksRaycasts = false;
            }
            waveGroup = wave.gameObject.AddComponent<CanvasGroup>(); waveGroup.interactable = false; waveGroup.blocksRaycasts = false;
            { // the boss banner: a cream band across the screen, JUGGERNAUT in State red, BossBanner.Seconds from the landing (the juicer slams it)
                var bn = Img(combatRoot, "BossBanner", panel, paper, new Vector2(0, 90), new Vector2(2700, 230), new Vector2(0.5f, 0.5f)); bannerRoot = bn.rectTransform;
                bannerRoot.localRotation = Quaternion.Euler(0, 0, 3f);
                bannerGroup = bn.gameObject.AddComponent<CanvasGroup>(); bannerGroup.interactable = false; bannerGroup.blocksRaycasts = false;
                bannerText = Label(bannerRoot, BossBanner.Word, shout, 170, BossBanner.Colour, new Vector2(0, 4), 5f);
                bannerText.rectTransform.localRotation = Quaternion.Euler(0, 0, 4f);
                bannerRoot.gameObject.SetActive(false);
            }
            toast = Label(combatRoot, "", letter, 46, paper, Vector2.zero, 3f);
            Anchor(toast.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -ToastY(false)));   // above the boss bar (from -222); the 46 pt line is about 56 px tall (QA UX-3)
            // the scrap count top right (UI S4, canon hud-v1): a gear (the shout font has no ⚙) and the number, outlined, no panel
            var sp = Img(combatRoot, "Scrap", null, Ui.CrackdownStrip.Plate, new Vector2(-40, -ScrapTop), new Vector2(ScrapW, ScrapH), new Vector2(1, 1));
            scrapRoot = sp.rectTransform; Gate(1, scrapRoot);   // GDD-D250: SCRAP from SHOOT
            var gear = Img(scrapRoot, "Gear", Ui.HlUi.Gear, Color.white, new Vector2(-ScrapW * 0.5f + Ui.CrackdownStrip.Pad + 30, 0), new Vector2(50, 50), new Vector2(0.5f, 0.5f));
            gear.gameObject.AddComponent<Outline>().effectColor = PInk.Ink0;
            scrap = Label(sp.rectTransform, "0", shout, 36, Color.white, new Vector2(35, 0), 2.5f); scrap.rectTransform.sizeDelta = new Vector2(ScrapW - 90, ScrapH); scrap.alignment = TextAnchor.MiddleRight;
            alertLevel = Ui.AlertLevelPanel.Build(scrapRoot, shout);   // GDD-D234: a child of the scrap count (above it), so the map hides both
            alertBeat = new Ui.AlertLevelBeat(alertLevel);
            radar = Ui.MinimapRadar.Build(combatRoot, letter); Gate(1, radar.Root);   // GDD-D253: the minimap radar bottom right; it rides the scrap reveal (First Light's SHOOT)

            // title card
            titleRoot = Node(transform, "Title");
            Img(titleRoot, "Shade", null, new Color(0.08f, 0.07f, 0.16f, 0.72f), Vector2.zero, new Vector2(4000, 3000), new Vector2(0.5f, 0.5f));
            var tp = Img(titleRoot, "Card", panel, paper, new Vector2(0, 40), new Vector2(1060, 560), new Vector2(0.5f, 0.5f));
            Brand.Style(Label(tp.rectTransform, Brand.Wordmark(), shout, 120, PInk.Ink0, new Vector2(0, 170), 0f));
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

        // The readout under the strip's line (GDD-D211 (3), D214 (5)): five wave segments with Elite marks and a lock tick, three relay pips, or a
        // zone or Extract bar; three camera pips right of the segments while S7's cameras stand (hidden until then). Built once; Tick tints.
        RectTransform readoutRoot, barRoot; Image barFill;
        readonly Image[] segTrack = new Image[5], segFill = new Image[5], segElite = new Image[5], segLock = new Image[5];
        readonly Image[] relayPip = new Image[6], camPip = new Image[3];   // kr0 2026-12-02: six pips for First Light's State cameras
        string shownLine; float lockPulse;
        // GDD-D250: the pieces First Light's beats reveal one by one (Ui.TrainingReveal); a CanvasGroup per piece, alpha 0 until its beat
        readonly System.Collections.Generic.List<CanvasGroup>[] revealGroups = { new System.Collections.Generic.List<CanvasGroup>(), new System.Collections.Generic.List<CanvasGroup>(), new System.Collections.Generic.List<CanvasGroup>(), new System.Collections.Generic.List<CanvasGroup>() };
        RectTransform castWrap; int shownReveal = -1;
        // GDD-D245: the control-hint icons: key caps and a word in the middle of the screen, only while a hint is called for
        const int HintCaps = 4; const float HintCapW = 54f, HintGap = 8f, HintY = 120f;
        RectTransform hintIcons; readonly Image[] hintCap = new Image[HintCaps]; readonly Text[] hintKey = new Text[HintCaps]; Text hintWords; int hintSig = -1; float hintClock, scoutT;
        /// <summary>Tests: the control-hint icons' caps on screen now, as their labels joined by a space (null: none up), and the words under them.</summary>
        public string HintCapsShown => hintIcons != null && hintIcons.gameObject.activeSelf ? CapLabels() : null;
        public string HintWordsShown => hintIcons != null && hintIcons.gameObject.activeSelf ? hintWords.text : null;
        string CapLabels() { var sb = new System.Text.StringBuilder(); for (int i = 0; i < HintCaps; i++) if (hintCap[i].gameObject.activeSelf) { if (sb.Length > 0) sb.Append(' '); sb.Append(hintKey[i].text); } return sb.ToString(); }
        void BuildHintIcons()
        {
            hintIcons = Node(combatRoot, "HintIcons"); hintIcons.anchorMin = hintIcons.anchorMax = new Vector2(0.5f, 0.5f); hintIcons.sizeDelta = Vector2.zero; hintIcons.anchoredPosition = new Vector2(0f, HintY);
            for (int i = 0; i < HintCaps; i++)
            {
                hintCap[i] = Img(hintIcons, "Cap" + i, panel, Color.white, Vector2.zero, new Vector2(HintCapW, HintCapW), new Vector2(0.5f, 0.5f));
                hintKey[i] = Label(hintCap[i].rectTransform, "", shout, 20, PInk.Ink0, Vector2.zero, 0f);
                hintKey[i].rectTransform.sizeDelta = new Vector2(HintCapW, HintCapW);
            }
            hintWords = Label(hintIcons, "", shout, 20, Color.white, new Vector2(0f, -HintCapW * 0.5f - 18f), 2f);
            hintIcons.gameObject.SetActive(false);
        }
        // kr0 2026-12-02 (desk 70732977): standing next to First Light's junction box showed no HOLD E (only relays, vaults and the terminal drew one).
        // The box gets a big world-anchored prompt: cream HOLD E with an ink outline over a pink fill ring that follows the hold, in reach only.
        RectTransform usePrompt; Image useTrack, useRing; Text useWords; public const float UsePromptRise = 2.2f;
        /// The box prompt's footprint round its anchor (the 150 px ring under the 420 x 90 HOLD E), canvas units, for the keep-out.
        public static readonly Rect UsePromptFoot = new Rect(-210f, -75f, 420f, 150f);
        /// <summary>Tests: the world-anchored use prompt is up now (its words, null when down) and its ring fill.</summary>
        public string UsePromptShown => usePrompt != null && usePrompt.gameObject.activeSelf ? useWords.text : null;
        public float UsePromptFill => useRing != null ? useRing.fillAmount : 0f;
        public Vector2 UsePromptAt => usePrompt != null ? usePrompt.anchoredPosition : Vector2.zero;
        /// <summary>The prompt shows while the local mech's hold would take the box (the sim's own pick, E held or not).</summary>
        public static bool UsePromptOn(Raid r, Mech m) => r != null && m != null && r.TutActive && r.State == RaidState.Playing && !m.Dead && !m.InMap && r.HoldPick(m.Idx, out _) == Raid.HoldBox;
        void BuildUsePrompt()
        {
            usePrompt = Node(combatRoot, "UsePrompt"); usePrompt.anchorMin = usePrompt.anchorMax = new Vector2(0.5f, 0.5f); usePrompt.sizeDelta = Vector2.zero;
            useTrack = Img(usePrompt, "Track", ringPlain, new Color(0.08f, 0.07f, 0.12f, 0.6f), Vector2.zero, new Vector2(150, 150), new Vector2(0.5f, 0.5f));
            useRing = Img(usePrompt, "Fill", ringPlain, PInk.Pink, Vector2.zero, new Vector2(150, 150), new Vector2(0.5f, 0.5f));
            useRing.type = Image.Type.Filled; useRing.fillMethod = Image.FillMethod.Radial360; useRing.fillOrigin = (int)Image.Origin360.Top; useRing.fillClockwise = true;
            useWords = Label(usePrompt, "HOLD E", shout, 54, new Color(0.98f, 0.96f, 0.92f), new Vector2(0f, 0f), 4f);
            useWords.rectTransform.sizeDelta = new Vector2(420, 90);
            usePrompt.gameObject.SetActive(false);
        }
        void TickUsePrompt(Raid r, Mech m, Camera cam)
        {
            bool on = cam != null && UsePromptOn(r, m);
            if (!on) { if (usePrompt.gameObject.activeSelf) usePrompt.gameObject.SetActive(false); return; }
            var size = ((RectTransform)transform).rect.size;
            var vp = cam.WorldToViewportPoint(new Vector3(r.TutBoxX, r.TutBoxPointY + UsePromptRise, r.TutBoxZ));
            Vector2 at = vp.z > 0 ? new Vector2((vp.x - 0.5f) * size.x, (vp.y - 0.5f) * size.y) : new Vector2(0f, size.y * 0.12f);
            at.x = Mathf.Clamp(at.x, -size.x * 0.42f, size.x * 0.42f); at.y = Mathf.Clamp(at.y, -size.y * 0.30f, size.y * 0.40f);   // always on screen, clear of the bars and the radar
            if (Dressing.LookProfile.HudKeep) at = Ui.HudKeepOut.KeepCentred(at, size, UsePromptFoot);   // kr0 2026-12-07: never under Dz33's card
            usePrompt.anchoredPosition = at;
            if (!usePrompt.gameObject.activeSelf) usePrompt.gameObject.SetActive(true);
            string key = KeyMap.KeyLabel(KeyMap.Current.Get(Act.Use)).ToUpperInvariant();
            string words = "HOLD " + key; if (useWords.text != words) useWords.text = words;
            useRing.fillAmount = r.TutBoxHold;
            useRing.rectTransform.localScale = Vector3.one * (Feel.FeelSettings.Reduced ? 1f : 1f + 0.05f * Mathf.Sin(Time.unscaledTime * 6f));
        }
        void TickHintIcons(Raid r, Mech m, float dt)
        {
            var scout = Ui.ControlHint.ScoutTip(r);
            scoutT = scout.HasValue ? scoutT + dt : 0f;   // kr0 report d33b4700: the TAB pill waits until the pilot seems stuck (Dz33 and the strip say it first)
            TipId? id = scout.HasValue ? Ui.ControlHint.ScoutPill(scout, scoutT) : (r.TutActive ? Ui.ControlHint.TrainingTip(r) : TipNudges.ControlNudges && tips != null && tipCard != null && tipCard.Visible ? tips.CurrentId : null);  // outside First Light no key pills (desk 3fd17365)
            if (id == TipId.Netsight && scout == null) id = null;   // the Netsight key is the SCOUT hint only; the nudge tip draws no pills
            bool camHint = !id.HasValue && tips != null && !m.InMap && Ui.ControlHint.CameraHint(r);   // kr0 2026-12-03: T, the camera view, first
            var caps = camHint ? Ui.ControlHint.Camera : id.HasValue && r.State == RaidState.Playing && !m.InMap && tips != null ? Ui.ControlHint.CapsFor(id.Value, tips.Jetted, tips.Dashed, tips.CanDash) : null;
            if (caps == null) { if (hintIcons.gameObject.activeSelf) hintIcons.gameObject.SetActive(false); hintSig = -1; return; }
            if (!Lane.Free) { if (hintIcons.gameObject.activeSelf) hintIcons.gameObject.SetActive(false); return; }   // QA F7 (2026-12-06): the key pill waits while the centre lane holds a toast or a card (no stack over the reticle)
            int sig = camHint ? 99999 : (int)id.Value * 100 + (tips.Jetted ? 1 : 0) + (tips.Dashed ? 2 : 0);
            if (sig != hintSig)
            {
                hintSig = sig; hintClock = 0f;
                float w = caps.Length * HintCapW + (caps.Length - 1) * HintGap, x0 = -w * 0.5f + HintCapW * 0.5f;
                for (int i = 0; i < HintCaps; i++)
                {
                    bool on = i < caps.Length; hintCap[i].gameObject.SetActive(on);
                    if (!on) continue;
                    hintCap[i].rectTransform.anchoredPosition = new Vector2(x0 + i * (HintCapW + HintGap), 0f);
                    hintKey[i].text = caps[i] == Ui.ControlHint.Cap.Netsight ? KeyMap.KeyLabel(KeyMap.Current.Get(Act.Vision)).ToUpperInvariant() : Ui.ControlHint.Label(caps[i]);
                    bool mouse = caps[i] == Ui.ControlHint.Cap.Lmb || caps[i] == Ui.ControlHint.Cap.Rmb;
                    hintCap[i].color = mouse ? PInk.Pink : Color.white; hintKey[i].color = mouse ? Color.white : PInk.Ink0;
                    hintKey[i].fontSize = caps[i] == Ui.ControlHint.Cap.Space || caps[i] == Ui.ControlHint.Cap.Shift ? 15 : 20;
                }
                hintWords.text = camHint ? Ui.ControlHint.CameraWords : Ui.ControlHint.Words(id.Value, tips.Jetted, tips.Dashed, tips.CanDash);
            }
            if (!hintIcons.gameObject.activeSelf) hintIcons.gameObject.SetActive(true);
            hintClock += dt;
            float k = Feel.FeelSettings.Reduced ? 1f : 1f + 0.05f * Mathf.Sin(hintClock * 5f);   // a gentle breath; steady with reduced effects
            hintIcons.localScale = Vector3.one * k * (id == TipId.Netsight ? 1.6f : 1f);   // the Netsight hint is the big one
        }
        static readonly int[] revealBits = { Ui.TrainingReveal.Heat, Ui.TrainingReveal.Scrap, Ui.TrainingReveal.Heavy, Ui.TrainingReveal.Power };
        void Gate(int piece, Component c)
        {
            if (c == null) return;
            var g = c.GetComponent<CanvasGroup>(); if (g == null) { g = c.gameObject.AddComponent<CanvasGroup>(); g.interactable = false; g.blocksRaycasts = false; }
            revealGroups[piece].Add(g);
        }
        /// <summary>Tests: whether a piece (a Ui.TrainingReveal bit) is on screen.</summary>
        public bool RevealShown(int pieceBit) => shownReveal < 0 || Ui.TrainingReveal.Has(shownReveal, pieceBit);
        void TickReveal(Raid r)
        {
            int mask = Ui.TrainingReveal.Mask(r);
            if (mask == shownReveal) return;
            shownReveal = mask;
            for (int i = 0; i < revealGroups.Length; i++)
            {
                float a = Ui.TrainingReveal.Has(mask, revealBits[i]) ? 1f : 0f;
                foreach (var g in revealGroups[i]) if (g != null) g.alpha = a;
            }
        }
        /// GDD-D213: the skip hint shown now (tests), null when hidden.
        public static readonly Color PipUnlit = new Color(0.24f, 0.24f, 0.32f, 1f), PipRing = new Color(0.93f, 0.9f, 0.84f, 0.9f);   // an opaque slate disc with a pale ring: readable over a dark street and a bright one
        static readonly Color ReadoutDim = new Color(0.08f, 0.07f, 0.12f, 0.6f);
        void BuildReadout()
        {
            // a child of the line: it moves with the co-op shift, fades with the line over a threat (HudCover) and hides with it
            readoutRoot = Node(wave.rectTransform, "Readout");
            readoutRoot.anchorMin = readoutRoot.anchorMax = readoutRoot.pivot = new Vector2(0.5f, 0.5f);
            readoutRoot.sizeDelta = new Vector2(Ui.ObjectiveStrip.MaxW, Ui.ObjectiveStrip.ReadoutH);
            readoutRoot.anchoredPosition = new Vector2(0f, -(Ui.ObjectiveStrip.ReadoutY - Ui.ObjectiveStrip.LineY));
            for (int i = 0; i < 5; i++)
            {
                float x = Ui.ObjectiveStrip.SegX(i) + Ui.ObjectiveStrip.SegW * 0.5f;
                segTrack[i] = Img(readoutRoot, "Seg" + (i + 1), null, ReadoutDim, new Vector2(x, 0f), new Vector2(Ui.ObjectiveStrip.SegW, Ui.ObjectiveStrip.ReadoutH), new Vector2(0.5f, 0.5f));
                segTrack[i].gameObject.AddComponent<Outline>().effectColor = PInk.Ink0;
                segFill[i] = Img(segTrack[i].rectTransform, "Fill", fill, PInk.Cyan, Vector2.zero, Vector2.zero, new Vector2(0, 0));
                { var f = segFill[i].rectTransform; f.anchorMin = Vector2.zero; f.anchorMax = Vector2.one; f.offsetMin = new Vector2(2, 2); f.offsetMax = new Vector2(-2, -2); segFill[i].type = Image.Type.Filled; segFill[i].fillMethod = Image.FillMethod.Horizontal; }
                segElite[i] = Img(segTrack[i].rectTransform, "Elite", null, Hazard, new Vector2(0f, Ui.ObjectiveStrip.ReadoutH * 0.5f + 4f), new Vector2(Ui.ObjectiveStrip.SegW - 12f, 5f), new Vector2(0.5f, 0.5f));
                segLock[i] = Img(segTrack[i].rectTransform, "Lock", null, Color.white, new Vector2(Ui.ObjectiveStrip.SegW * 0.5f - 5f, 0f), new Vector2(6f, Ui.ObjectiveStrip.ReadoutH + 8f), new Vector2(0.5f, 0.5f));
                segLock[i].gameObject.AddComponent<Outline>().effectColor = PInk.Ink0;
            }
            for (int i = 0; i < 6; i++)
            {
                relayPip[i] = Img(readoutRoot, "Relay" + (i + 1), Ui.NetsightArt.Disc(), ReadoutDim, new Vector2(Ui.ObjectiveStrip.PipX(i, 3), 0f), new Vector2(Ui.ObjectiveStrip.PipD, Ui.ObjectiveStrip.PipD), new Vector2(0.5f, 0.5f));
                { var po = relayPip[i].gameObject.AddComponent<Outline>(); po.effectColor = PipRing; po.effectDistance = new Vector2(2f, -2f); }   // S4 verify: unlit pips vanished over dark streets
                if (i >= 3) continue;
                camPip[i] = Img(readoutRoot, "Cam" + (i + 1), Ui.NetsightArt.Disc(), Feel.HlPalette.GovRed, new Vector2(Ui.ObjectiveStrip.CamX(i), 0f), new Vector2(Ui.ObjectiveStrip.CamD, Ui.ObjectiveStrip.CamD), new Vector2(0.5f, 0.5f));
                camPip[i].gameObject.AddComponent<Outline>().effectColor = PInk.Ink0;
            }
            var bt = Img(readoutRoot, "Bar", null, ReadoutDim, Vector2.zero, new Vector2(Ui.ObjectiveStrip.BarW, Ui.ObjectiveStrip.ReadoutH), new Vector2(0.5f, 0.5f)); barRoot = bt.rectTransform;
            bt.gameObject.AddComponent<Outline>().effectColor = PInk.Ink0;
            barFill = Img(barRoot, "Fill", fill, PInk.Cyan, Vector2.zero, Vector2.zero, new Vector2(0, 0));
            { var f = barFill.rectTransform; f.anchorMin = Vector2.zero; f.anchorMax = Vector2.one; f.offsetMin = new Vector2(2, 2); f.offsetMax = new Vector2(-2, -2); barFill.type = Image.Type.Filled; barFill.fillMethod = Image.FillMethod.Horizontal; }
            readoutRoot.gameObject.SetActive(false);
        }

        /// The strip's line as drawn (null when it is down), and the readout's kind as drawn (None when it is down): tests.
        public string ObjectiveLine => wave.gameObject.activeSelf && wave.text.Length > 0 ? wave.text : null;
        public Ui.ReadoutKind ReadoutShown { get; private set; }
        public RectTransform ReadoutRoot => readoutRoot;
        public int CamPipsShown { get { int n = 0; foreach (var c in camPip) if (c.gameObject.activeInHierarchy) n++; return n; } }
        public bool LockTickShown { get { foreach (var l in segLock) if (l.gameObject.activeInHierarchy) return true; return false; } }

        void TickReadout(Raid r, bool on, float udt)
        {
            var o = on ? Ui.ObjectiveStrip.Readout(r) : default;
            bool show = on && o.Kind != Ui.ReadoutKind.None;
            SetShown(readoutRoot, show);
            ReadoutShown = show ? o.Kind : Ui.ReadoutKind.None;
            if (!show) return;
            bool seg = o.Kind == Ui.ReadoutKind.Segments, pips = o.Kind == Ui.ReadoutKind.Pips, bar = o.Kind == Ui.ReadoutKind.Bar;
            bool calm = Feel.FeelSettings.Reduced;
            lockPulse = (lockPulse + udt) % 1f;   // the 2 Hz pulse repeats each half second: wrap so it never grows
            for (int i = 0; i < 5; i++)
            {
                bool segOn = seg && i < o.Count;   // QA F10: First Light shows its three segments, not five with the third lit
                SetShown(segTrack[i].rectTransform, segOn);
                if (!segOn) continue;
                segTrack[i].rectTransform.anchoredPosition = new Vector2(Ui.ObjectiveStrip.SegX(i, o.Count) + Ui.ObjectiveStrip.SegW * 0.5f, 0f);
                bool full = i < o.Lit, filling = i == o.Lit;
                segFill[i].fillAmount = full ? 1f : filling ? o.Part : 0f;
                segFill[i].color = full ? PInk.Pink : PInk.Cyan;
                SetShown(segElite[i].rectTransform, (o.EliteMask & (1 << i)) != 0);
                bool lockHere = o.Capped && i == o.Lit - 1;   // the full segment of the wave in play: its kills are left (GF-2)
                SetShown(segLock[i].rectTransform, lockHere);
                if (lockHere) segLock[i].rectTransform.localScale = Vector3.one * (o.Pulse && !calm ? 1f + 0.35f * (0.5f + 0.5f * Mathf.Sin(lockPulse * 2f * Mathf.PI * 2f)) : 1f);
            }
            for (int i = 0; i < 6; i++)
            {
                bool pipOn = pips && i < o.Count;
                SetShown(relayPip[i].rectTransform, pipOn);
                if (pipOn) { relayPip[i].rectTransform.anchoredPosition = new Vector2(Ui.ObjectiveStrip.PipX(i, o.Count), 0f); relayPip[i].color = i < o.Lit ? PInk.Cyan : PipUnlit; }
                if (i >= 3) continue;
                bool cam = seg && o.Cams >= 0;
                SetShown(camPip[i].rectTransform, cam);
                if (cam) camPip[i].rectTransform.anchoredPosition = new Vector2(Ui.ObjectiveStrip.CamX(i, o.Count), 0f);
                if (cam) camPip[i].color = i < o.Cams ? Feel.HlPalette.GovRed : ReadoutDim;   // a standing camera red, a broken one dim
            }
            SetShown(barRoot, bar);
            if (bar)
            {
                barFill.fillAmount = o.Part;
                barFill.color = o.Pink ? PInk.Pink : o.Paused ? Color.Lerp(PInk.Hex("a39d93"), PInk.Cyan, calm ? 0f : 0.25f + 0.25f * Mathf.Sin(Time.unscaledTime * 2f * Mathf.PI)) : PInk.Cyan;
            }
        }

        // A key cap (TAB): the key in a small ink panel with a fill behind it, at the end of the Bandwidth number (CapX). Pivot in the middle so the
        // nudge wiggle turns it about its centre.
        Image Cap(string name, string key, float row, float w, out Image capFill, out Text keyText)
        {
            var c = Img(combatRoot, name, panel, CardIdle, Vector2.zero, new Vector2(w, BarH), new Vector2(0, 0));
            var rt = c.rectTransform; rt.pivot = new Vector2(0.5f, 0.5f); rt.anchoredPosition = new Vector2(VitalsX + CapX + w * 0.5f, VitalsBottom + VitalsH + row - BarH * 0.5f);   // GDD-D253: with the block, bottom left
            var tr = Img(rt, "FillTrack", null, new Color(0f, 0f, 0f, 0f), Vector2.zero, Vector2.zero, Vector2.zero);
            { var t = tr.rectTransform; t.anchorMin = Vector2.zero; t.anchorMax = Vector2.one; t.offsetMin = new Vector2(4, 4); t.offsetMax = new Vector2(-4, -4); }
            capFill = Img(tr.rectTransform, "Fill", fill, PInk.Cyan, Vector2.zero, Vector2.zero, Vector2.zero); Stretch(capFill, 0f);
            keyText = Label(rt, key, shout, key.Length > 1 ? 22 : 26, PInk.Ink0, Vector2.zero, 0f); keyText.rectTransform.sizeDelta = new Vector2(w, BarH);
            return c;
        }

        // One cast-list row (UI S4): a white key cap (with a cooldown fill for R and Q) and the words in the shout font, the cost in cyan.
        void BuildCastRow(int i)
        {
            var row = Img(castWrap, i < 3 ? "Cast" + (i + 1) : i == 3 ? "PingChip" : "Ability", null, new Color(0, 0, 0, 0), new Vector2(VitalsX, CastBottom), new Vector2(CastW, CastH), new Vector2(0, 0)).rectTransform;
            castRow[i] = row; castGroup[i] = row.gameObject.AddComponent<CanvasGroup>(); castGroup[i].interactable = false; castGroup[i].blocksRaycasts = false;
            var cap = Img(row, "Key", panel, Color.white, new Vector2(CastH * 0.5f, -CastH * 0.5f), new Vector2(CastH, CastH), new Vector2(0, 1));
            cap.rectTransform.pivot = new Vector2(0.5f, 0.5f); castCap[i] = cap;
            var tr = Img(cap.rectTransform, "FillTrack", null, new Color(0f, 0f, 0f, 0f), Vector2.zero, Vector2.zero, Vector2.zero);
            { var t = tr.rectTransform; t.anchorMin = Vector2.zero; t.anchorMax = Vector2.one; t.offsetMin = new Vector2(4, 4); t.offsetMax = new Vector2(-4, -4); }
            castFill[i] = Img(tr.rectTransform, "Fill", fill, PInk.Cyan, Vector2.zero, Vector2.zero, Vector2.zero); Stretch(castFill[i], 0f);
            if (i < 3) tr.gameObject.SetActive(false);   // the powers have no cooldown: the dim says it
            castKey[i] = Label(cap.rectTransform, i < 3 ? (i + 1).ToString() : i == 3 ? "R" : "Q", shout, 24, PInk.Ink0, Vector2.zero, 0f); castKey[i].rectTransform.sizeDelta = new Vector2(CastH, CastH);
            castWord[i] = Label(row, "", shout, 30, Color.white, Vector2.zero, 2f);
            { var t = castWord[i].rectTransform; t.anchorMin = t.anchorMax = t.pivot = new Vector2(0, 0.5f); t.anchoredPosition = new Vector2(CastH + 10f, 0f); t.sizeDelta = new Vector2(CastW - CastH - 10f, CastH + 6f); castWord[i].alignment = TextAnchor.MiddleLeft; }
            castShown[i] = int.MinValue;
        }

        // A vitals bar (UI S4): its word on the left (outlined, the shout font), a white ink track with the fill, its number on the right.
        Image VBar(RectTransform parent, string label, Color c, float y, Color word, out Text lbl, out Text num)
        {
            var track = Img(parent, label, panel, Color.white, new Vector2(BarX, y), new Vector2(BarW, BarH), new Vector2(0, 1));
            var f = Img(track.rectTransform, "Fill", fill, c, Vector2.zero, Vector2.zero, Vector2.zero); Stretch(f, 4f); f.fillAmount = 1f;
            var edge = Img(track.rectTransform, "Edge", border, Color.white, Vector2.zero, Vector2.zero, new Vector2(0, 0));
            edge.rectTransform.anchorMax = Vector2.one; edge.rectTransform.sizeDelta = Vector2.zero;
            lbl = Label(parent, label, shout, label.Length > 7 ? 30 : 34, word, Vector2.zero, 2f);
            SideText(lbl, new Vector2(0, 1), new Vector2(WordW, BarH + 6f), new Vector2(0f, y + 3f), TextAnchor.MiddleLeft);
            num = Label(parent, "", shout, 34, Color.white, Vector2.zero, 2f);
            SideText(num, new Vector2(0, 1), new Vector2(NumW, BarH + 6f), new Vector2(NumX, y + 3f), TextAnchor.MiddleLeft);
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
            endTitle.text = won ? "EXTRACTED!" : Ui.ReportScreen.DestroyedWordFor(r.Truck != null && !r.Truck.Alive);
            endTitle.color = won ? PInk.Cyan : PInk.Pink;
            int kills = 0; foreach (var m in r.Mechs) kills += m.Kills;
            endBody.text = won
                ? $"{(r.Responses ? "Uplink hacked." : (r.Spec.Kind == RaidKind.Liberation && r.Spec.FirstLight ? "Three waves held." : "Five waves held."))} You banked {r.Banked} scrap.\n{kills} kills, {r.District.Broken + r.District.Fallen} pieces of the district down, {r.Clock:0} s."
                : $"Down {(r.Responses ? Ui.PlayerWords.StageWords(r.UplinkStage, r.RelaysPlaced, ExtractHud.BossKindOf(r) == BossKind.Warden ? "WARDEN" : "JUGGERNAUT").ToLowerInvariant() : "on wave " + r.Wave + " of " + r.Rules.Waves.Length)}. The scrap you carried is lost.\n{kills} kills, {r.Clock:0} s.";   // GDD-D228 (5): an Uplink raid by stage
        }

        int localIdx;   // the local pilot's mech, set each Tick: only their refused casts toast
        readonly Ui.CommsTakeover takeover = new Ui.CommsTakeover();

        // noGrade: the Perfect heavy that chained into a Tandem this tick (HlRunner): TANDEM is its grade, so the PERFECT line stays off, but the
        // tips and everything else still see it.
        public void OnEvent(in HlEvent e, bool noGrade = false, Raid raid = null)
        {
            radar?.Feed(e, raid);   // GDD-D253: enemy noise is the whole Krew's, before the partner filter
            // a partner's own feedback (their heavy grade, refusals, overheat, combo, casts) never prints on my HUD (kr0, 2026-11-07)
            var said = comms != null ? comms.Feed(e, Feel.FeelSettings.Reduced) : Ui.CommsBeat.None;   // the crew's comms: before the partner filter
            bool krewQuiet = takeover.Quiet(e, said);                      // the Krew card said this moment: its old toast stays quiet (Ui.CommsTakeover)
            { var kt = Ui.CommsTakeover.TipFor(said); if (kt.HasValue) tips?.KrewSaid(kt.Value); }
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
                    {
                        if (noGrade) break;
                        gradeNext = e.G;   // P2 (DP-14): the grade cuts into the centre lane at once; what it cuts waits (a card) or goes (a toast)
                        Lane.Push(Ui.LaneKind.Grade, gradeShow ??= GradeShow);
                        break;
                    }
                case HlEv.HeavyDenied: Toast("Heavy not charged"); break;
                case HlEv.DashDenied: if (e.B == 4) break; Toast(e.B == 2 ? "Overheated: no dash" : e.B == 1 ? $"Dash cooling: {e.V:0.0} s" : "Air dash used: land first"); refuseFlash = 1f; break;
                case HlEv.JetDenied: if (e.B == 4) break; Toast(e.B == 2 ? "Overheated: no jets" : e.B == 1 ? $"Jets cooling: {e.V:0.0} s" : "Jets spent: land first"); refuseFlash = 1f; break;
                case HlEv.TickBoom: if (!Hardlight.Runtime.Feel.FeelSettings.Reduced) refuseFlash = 1f; break;       // the blast flashes the heat bar
                case HlEv.BeamOff: if (e.B == 1) Toast("Beam dry: recharging"); break;
                case HlEv.Extracted: if (e.B > 0) Toast(HlGame.CubesLostLine(e.B)); break;
                case HlEv.PodMarker: if (Time.unscaledTime - podSaidAt > 2f) { podSaidAt = Time.unscaledTime; Toast(Feel.PodWatch.InboundLine); } break;   // GDD-D270: SailOut's POD INBOUND (one toast for a pair)
                case HlEv.Activated: holdFlash = 1f; break;                       // the ring flashes white as the boss comes
                case HlEv.ChargeStart: stripPop = 1f; break;
                case HlEv.ExtractOpen: stripPop = 1f; break;
                case HlEv.Combo: comboPop = 1f; break;
                case HlEv.SniperLock:                                    // a lock on a point within the hit radius of my mech: an edge mark toward the sniper's eye
                    { float dx = e.X2 - mechAt.x, dy = e.Y2 - mechAt.y, dz = e.Z2 - mechAt.z; if (dx * dx + dy * dy + dz * dz < 9f * HlRoster.SniperHitR * HlRoster.SniperHitR) { lockAt = new Vector3(e.X, e.Y, e.Z); lockT = LockMarkTime; } }
                    break;
                case HlEv.WaveStart: { var w = Ui.ObjectiveStrip.Toast(raid, e, out bool own); if (!own) w = HudText.WaveToast(e.A, RulesProfile.Default.Waves.Length); if (w != null) Toast(w, false, true); break; }      // wave 5 is the boss's: the banner says it
                case HlEv.WaveCleared: { var w = Ui.ObjectiveStrip.Toast(raid, e, out bool own); if (!own) w = HudText.ClearedToast(e.A, RulesProfile.Default.Waves.Length); if (w != null) Toast(w, true, true); break; }
                case HlEv.LibIncoming: { var w = Ui.ObjectiveStrip.Toast(raid, e, out _); if (w != null) Toast(w, false, true); break; }
                case HlEv.SpliceResponse: { var w = Ui.ObjectiveStrip.Toast(raid, e, out _); if (w != null) Toast(w, false, true); break; }   // GDD-D228 (5): RESPONSE INBOUND through the lane   // GDD-D211 (4): the call, 3 s ahead, with its Elite
                case HlEv.Overheat: if (!krewQuiet) Toast("Overheated: guns locked"); break;
                case HlEv.EnemySpawn:   // a Liberation's call named it (one toast)
                    if (e.V <= 0) break;
                    if (raid != eliteRaid) { eliteSaid.Clear(); eliteRaid = raid; }   // enemy ids start again in each raid
                    if (HudText.EliteInboundDue(raid != null && raid.BossFightUp, eliteSaid.Add(e.A)) && !krewQuiet) { Ui.ObjectiveStrip.Toast(raid, e, out bool own); if (!own) Toast("Elite walker inbound", false, true); }
                    break;
                case HlEv.EnemyOff:
                    if (Hardlight.Runtime.Feel.OffLook.HintDue(PlayerPrefs.GetInt(Hardlight.Runtime.Feel.OffLook.HintKey, 0) == 1, e.B))
                    { PlayerPrefs.SetInt(Hardlight.Runtime.Feel.OffLook.HintKey, 1); PlayerPrefs.Save(); Toast(Hardlight.Runtime.Feel.OffLook.HintText); }
                    break;
                case HlEv.CrateOpened: if (!krewQuiet) Toast($"Salvage crate: {ItemInfo.ItemName(e.B)}. Extract to keep it"); break;
                case HlEv.NetsightOut: Toast(Ui.PlayerWords.BandwidthOut); chipShake = 0.3f; Feel.UiSfx.Play(Feel.Sfx.PowerBuzz, 0.6f, 0.7f); break;   // GDD-D267: the views shut
                case HlEv.PowerDenied: if (e.A != localIdx) break; Toast(e.V >= 2 ? "Trace cooling down" : Ui.PlayerWords.NeedBandwidth); chipShake = 0.3f; break;
                case HlEv.PowerCast: { var pw = (Power)e.B; var nm = NetsightView.Name(pw); Toast(nm.Substring(0, 1) + nm.Substring(1).ToLowerInvariant()); break; }
            }
        }

        // The boss bar: shown only while a boss is alive. JUGGERNAUT; the fill is its health share in State red (it was crew pink); the notches mark
        // the phase changes; the pips show the phase; a WEAK POINT! flash in hazard yellow (and a hotter red fill) runs while the weak-point window
        // is open, so the player sees when hits count double.
        // Ship check QA-1, round 2: the bar takes a free band (Ui.BossBarPlace.Choose) clear of the boss's head-to-core column and of the
        // HUD pieces that are up (BusyFor), and WEAK POINT sits beside the core.
        float bossY = -1f; CanvasGroup bossFade, bossNameGroup;
        /// The boss name's alpha (tests): never under BossBarPlace.NameFloor.
        public float BossNameAlpha => bossNameGroup != null ? bossNameGroup.alpha : 1f;
        /// The boss bar's alpha (1, or BossBarPlace.FadedAlpha while the boss stands under it).
        public float BossBarAlpha => bossFade != null ? bossFade.alpha : 1f;
        readonly List<Rect> busy = new List<Rect>(12);
        public Rect BossBarRect => Ui.BossBarPlace.BarAt(bossY, ((RectTransform)transform).rect.size);
        /// The beat band pod tags and arrows keep out of (quiet beacons, rec 2), canvas units from the bottom left: the boss bar (its name, bar
        /// and beat; any boss that puts the bar up) with the top line while the beat sits there, else the Uplink strip card, else none.
        public Rect BeatBand
        {
            get
            {
                var canvas = ((RectTransform)transform).rect.size;
                if (!bossRoot.gameObject.activeInHierarchy && wave.gameObject.activeInHierarchy && shownLine != null)
                    return Ui.ObjectiveStrip.Area(canvas, shownCoop == true);   // GDD-D211: the objective strip, its line and readout
                return BeatBandFor(canvas, bossRoot.gameObject.activeInHierarchy ? bossY : -1f, beatOnTop, extractRoot.gameObject.activeInHierarchy);
            }
        }

        /// Where the strip card's top edge sits now, px down from the canvas top; -1 when the card is not up.
        public float StripTop => extractRoot.gameObject.activeSelf ? -extractRoot.anchoredPosition.y : -1f;
        public const float TopLineY = 60f, TopLineH = 72f;   // the top line (wave line, or the boss beat at wave 5) centred 60 px down
        public static Rect BeatBandFor(Vector2 canvas, float bossBarY, bool beatOnTop, bool stripUp)
        {
            float cx = canvas.x * 0.5f;
            if (bossBarY >= 0f)
            {
                var bar = Ui.BossBarPlace.BarAt(bossBarY, canvas);
                if (!beatOnTop) return bar;
                var top = new Rect(cx - ExtractW * 0.5f, canvas.y - TopLineY - TopLineH * 0.5f, ExtractW, TopLineH);
                return Rect.MinMaxRect(Mathf.Min(bar.xMin, top.xMin), Mathf.Min(bar.yMin, top.yMin), Mathf.Max(bar.xMax, top.xMax), Mathf.Max(bar.yMax, top.yMax));
            }
            if (stripUp) return new Rect(cx - ExtractW * 0.5f, canvas.y - ExtractTop - ExtractH, ExtractW, ExtractH);
            return default;
        }

        /// Which HUD pieces are up, for BusyFor.
        public struct HudUp { public bool Vitals, Scrap, Tip, Extract, Comms, Partner, Strip, Coop, Radar; public int Effects; public Vector2 TipAt; }   // Strip: the objective strip (GDD-D211)

        /// The canvas rects (bottom-left origin) of the HUD pieces that are up, from the same numbers Build lays them out with. The toast and
        /// the Convoy clock's sub line are left out: they come and go in seconds and the bar must not dance round them.
        public static void BusyFor(Vector2 canvas, in HudUp up, List<Rect> into)
        {
            into.Clear();
            float cx = canvas.x * 0.5f, cy = canvas.y * 0.5f;
            if (up.Vitals) into.Add(VitalsRect(canvas));                                   // the panel with its key caps (they sit inside its width)
            if (up.Vitals) into.Add(CastRect());                                            // the cast strip under the bars (GDD-D253)
            if (up.Radar) into.Add(Ui.MinimapRadar.RectIn(canvas));                          // the minimap radar, bottom right (GDD-D253)
            if (up.Scrap) into.Add(new Rect(canvas.x - 40f - Mathf.Max(ScrapW, Ui.CrackdownStrip.W), canvas.y - ScrapTop - ScrapH, Mathf.Max(ScrapW, Ui.CrackdownStrip.W), ScrapH + Ui.CrackdownStrip.Head));   // with the Crackdown strip above it (GDD-D137)
            if (up.Tip) into.Add(new Rect(cx + up.TipAt.x - Ui.TipCard.Width * 0.5f, cy + up.TipAt.y - Ui.TipCard.Height * 0.5f, Ui.TipCard.Width, Ui.TipCard.Height));
            if (up.Extract) into.Add(new Rect(cx - ExtractW * 0.5f, canvas.y - ExtractTop - ExtractH, ExtractW, ExtractH));   // the strip, its sub line inside it
            for (int i = 0; i < up.Effects && i < Ui.EffectChips.Capacity; i++) { var e = Ui.EffectChips.RectOf(i); into.Add(new Rect(e.x, canvas.y + e.y, e.width, e.height)); }
            if (up.Comms) into.Add(new Rect(Ui.CommsCard.At.x, canvas.y + Ui.CommsCard.TopFor(up.Effects) - Ui.CommsCard.Height, Ui.CommsCard.Width, Ui.CommsCard.Height));
            if (up.Strip) into.Add(Ui.ObjectiveStrip.Area(canvas, up.Coop));   // the objective strip, line and readout (S4 review M3)
            if (up.Partner) into.Add(new Rect(Ui.PartnerCard.At.x, canvas.y + Ui.PartnerCard.At.y - Ui.PartnerCard.Size.y, Ui.PartnerCard.Size.x, Ui.PartnerCard.Size.y));
        }

        /// The vitals panel in canvas pixels (bottom-left origin).
        public static Rect VitalsRect(Vector2 canvas) => new Rect(VitalsX, VitalsBottom, VitalsW, VitalsH);   // GDD-D253: bottom left

        HudUp LiveUp() => new HudUp
        {
            Vitals = p1Root.gameObject.activeInHierarchy, Scrap = scrapRoot.gameObject.activeInHierarchy,
            Tip = tipCard != null && tipCard.Visible, TipAt = tipCard != null ? tipCard.At : Vector2.zero, Extract = extractRoot.gameObject.activeInHierarchy,
            Comms = comms != null && comms.Visible, Effects = effects != null ? effects.Shown : 0, Partner = Partner != null && Partner.CardShown,
            Strip = wave.gameObject.activeInHierarchy && !bossRoot.gameObject.activeSelf, Coop = shownCoop == true,   // the strip yields to the boss bar (its line moves under it)
            Radar = radar != null && radar.Root.gameObject.activeInHierarchy,
        };

        void PlaceBossBar(Enemy boss, Camera cam, bool docked)
        {
            var canvas = ((RectTransform)transform).rect.size;
            Ui.BossBarPlace.Points(boss, out var core, out var head);
            var live = BossView.Live;
            if (live != null && live.EnemyId == boss.Id && live.CoreWorld(out var real)) core = real;
            Rect col = new Rect(); Vector2 coreAt = default; float corePx = 0f;
            if (cam != null) col = Ui.BossBarPlace.Column(core, head, boss.R, cam.transform.position, cam.transform.rotation, cam.fieldOfView, canvas, out coreAt, out corePx);
            BusyFor(canvas, LiveUp(), busy);
            float y = Ui.BossBarPlace.Home(canvas, busy, docked);   // release pass: always the top band, faded over the boss (never the bottom band over the barrage)
            if (!Mathf.Approximately(y, bossY))
            {
                bossY = y;
                bossRoot.anchorMin = bossRoot.anchorMax = new Vector2(0.5f, 0f); bossRoot.pivot = new Vector2(0.5f, 0f);
                bossRoot.anchoredPosition = new Vector2(0f, y);
            }
            var bar = Ui.BossBarPlace.BarAt(bossY, canvas);
            if (bossFade == null)
            {
                bossFade = bossRoot.gameObject.AddComponent<CanvasGroup>();
                // review 2026-11-18: the name keeps a 0.5 floor; track and pips fade
                bossNameGroup = bossLabelText.gameObject.AddComponent<CanvasGroup>(); bossNameGroup.ignoreParentGroups = true;
            }
            bossFade.alpha = Mathf.MoveTowards(bossFade.alpha, Ui.BossBarPlace.AlphaFor(bar, col), Time.unscaledDeltaTime * 4f);
            bossNameGroup.alpha = Mathf.Max(Ui.BossBarPlace.NameFloor, bossFade.alpha);
            bool onCanvas = col.width > 0f && coreAt.x > 0f && coreAt.x < canvas.x && coreAt.y > 0f && coreAt.y < canvas.y;
            bossWeak.rectTransform.anchoredPosition = onCanvas ? Ui.BossBarPlace.WeakAt(coreAt, corePx, bar, canvas) : Ui.BossBarPlace.WeakBesideBar(bar, canvas);
        }

        void TickBossBar(Raid r, bool show, Camera cam = null)
        {
            Enemy boss = null;
            foreach (var e in r.Enemies) if (e.Alive && e.Kind == EnemyKind.Boss) { boss = e; break; }
            bool on = boss != null && show && r.BossLanded;     // GDD-D116: the bar and its name come up at the landing, not while the boss falls
            if (bossRoot.gameObject.activeSelf != on) bossRoot.gameObject.SetActive(on);
            if (!on) { bossShown = -1; bossPhaseShown = -1; bossWeak.gameObject.SetActive(false); wardenPips.Tick(null, 0f, false); return; }
            if ((int)boss.Boss != bossKindShown) { bossKindShown = (int)boss.Boss; bossLabelText.text = BossLabel = Ui.PlayerWords.BossName(boss.Boss); }
            PlaceBossBar(boss, cam, ExtractHud.OnTop(r) && r.State == RaidState.Playing);   // the beat under the bar: docked near the top (review S5)
            float share = Mathf.Clamp01(boss.Hp / Mathf.Max(1f, boss.MaxHp));
            bossFill.fillAmount = share;
            wardenPips.Tick(boss, Time.unscaledDeltaTime, Hardlight.Runtime.Feel.FeelSettings.Reduced);
            bool resist = boss.Off > 0f;
            if (bossResist.gameObject.activeSelf != resist) bossResist.gameObject.SetActive(resist);
            if (resist) bossResist.rectTransform.sizeDelta = new Vector2(BossTrackW * Hardlight.Runtime.Feel.OffLook.ResistShare(boss.Off), 8f);
            if (boss.Phase != bossPhaseShown) { bossPhaseShown = boss.Phase; for (int i = 0; i < 3; i++) bossPip[i].color = i + 1 < boss.Phase ? PInk.Hex("5b564e") : i + 1 == boss.Phase || (boss.Phase == 0 && i == 0) ? Hardlight.Runtime.Feel.HlPalette.GovRed : PInk.Hex("a39d93"); }
            bool weak = boss.Weak > 0f;
            bool calm = Hardlight.Runtime.Feel.FeelSettings.Reduced;
            float blink = weak ? (calm ? 1f : 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 18f)) : 0f;
            // WEAK POINT! (kr0 report d748db60): pops in over WeakPopTime as the window opens, then pulses with the bar; reduced effects: no pop, no pulse
            if (bossWeak.gameObject.activeSelf != weak) { bossWeak.gameObject.SetActive(weak); weakPop = 0f; }
            if (weak)
            {
                weakPop = Mathf.Min(1f, weakPop + Time.unscaledDeltaTime / WeakPopTime);
                float pop = calm ? 1f : WeakPopScale(weakPop);
                bossWeak.color = Color.Lerp(Hazard, Color.white, calm ? 0f : 0.6f * blink);
                bossWeak.rectTransform.localScale = Vector3.one * pop * (calm ? 1f : 1f + 0.08f * blink);
            }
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
                if (street && r.BossIncomingT > 0f) stripPop = 1f;      // a small pop each second of the INCOMING count
                if (shownSub != null)
                {
                    extractSub.text = ExtractHud.Printable(shownSub);
                    bool ahead = ExtractHud.HasAhead(shownSub);
                    if (subArrow.gameObject.activeSelf != ahead) subArrow.gameObject.SetActive(ahead);
                    if (ahead) subArrow.rectTransform.anchoredPosition = new Vector2(-extractSub.preferredWidth * 0.5f - 22f, 0f);
                    extractSub.color = r.Choosing ? PInk.Pink : SubCyan;
                }
            }
            bool on = shownStrip != null && !beatOnTop && !Ui.ObjectiveStrip.Owns(r);   // GDD-D211: the objective strip says it now; the card is the old Uplink one (fixes UPLINK READY in a Liberation)
            SetShown(extractRoot, on);
            bool subOn = shownSub != null;
            if (extractSub.gameObject.activeSelf != subOn) extractSub.gameObject.SetActive(subOn);
            bool calm = Hardlight.Runtime.Feel.FeelSettings.Reduced;
            if (r.Charging) { int inside = r.InsideCount(); if (shownInside >= 0 && inside != shownInside) stripPop = 1f; shownInside = inside; } else shownInside = -1;
            stripPop = Mathf.MoveTowards(stripPop, 0, 2.5f * dt);
            if (on)
            {
                // F4/F5 feedback: dock the objective banner cleanly in the top band instead of the middle of the screen.
                float cardTop = TopLineY - ExtractH * 0.5f;   // the old card (non-owned kinds only now): where the top line sits
                extractRoot.anchoredPosition = new Vector2(0f, -cardTop);
                extractText.rectTransform.anchoredPosition = subOn ? new Vector2(0f, 17f) : Vector2.zero;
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
                extractText.color = r.BossIncomingT > 0f ? Feel.ThrowFeel.LockedRed : paused ? PInk.Pink : PInk.Ink0;
            }
            // the hold ring: round the crosshair while the local mech is in the zone before the boss; fills with its own ActivateT; a white flash as the boss comes
            holdFlash = Mathf.MoveTowards(holdFlash, 0, 3f * dt);
            // the let-go: the fill drains from where it was over UplinkFeel.DropTime in pink, the ring shakes a little (still with reduced effects)
            if (dropT >= 0f) { dropT += dt; if (dropT >= Feel.UplinkFeel.DropTime) { dropT = -1f; dropFrom = 0f; } }
            if (m.ActivateT > 0f) { dropT = -1f; dropFrom = 0f; }                  // held again: the live fill takes over
            dropShake = Mathf.MoveTowards(dropShake, 0f, 4f * dt);
            bool dimHold = street && !ExtractHud.HoldShown(r, m) && Feel.InteractFeel.DimKind(r, m, out _) == Raid.HoldTerminal;   // GDD-D207 (4): the dim ring at 2x reach
            bool hold = street && (ExtractHud.HoldShown(r, m) || dimHold || holdFlash > 0f || dropT >= 0f);
            if (holdRing.gameObject.activeSelf != hold) { holdRing.gameObject.SetActive(hold); holdTrack.gameObject.SetActive(hold); holdLabel.gameObject.SetActive(hold); }
            if (hold)
            {
                float live = ExtractHud.HoldFill(m, r, alpha * FixedClock.Dt);
                var console = new Vector3(r.ExtractX, r.ExtractY + HlTune.TerminalLineY, r.ExtractZ);
                float a = dimHold ? Feel.InteractFeel.DimAlpha : Feel.InteractFeel.PromptAlphaAt(cam, console);   // brighter in front of the camera
                {   // QA U2 (2026-12-06): on the terminal, kept on screen and out of the HUD's panels (the Krew card, the strip)
                    var size = ((RectTransform)transform).rect.size;
                    var at = cam != null ? ExtractHud.PromptAt(cam.WorldToViewportPoint(console), size) : Vector2.zero;
                    if (Dressing.LookProfile.HudKeep) at = Ui.HudKeepOut.KeepCentred(at, size, ExtractHud.PromptFoot);
                    holdRoot.anchoredPosition = at;
                }
                if (holdLabel.gameObject.activeSelf == dimHold) holdLabel.gameObject.SetActive(!dimHold);
                bool dropping = dropT >= 0f && live <= 0f;
                holdRing.fillAmount = holdFlash > 0f ? 1f : dropping ? Feel.UplinkFeel.DropFill(dropFrom, dropT) : live;
                var rc = Color.Lerp(dropping ? PInk.Pink : m.ActivateT > 0 ? PInk.Cyan : PInk.Hex("a39d93"), Color.white, holdFlash); rc.a *= a; holdRing.color = rc;
                var tc = holdTrack.color; tc.a = 0.45f * a; holdTrack.color = tc;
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
                if (inView) extractArrow.rectTransform.anchoredPosition = new Vector2(d.x * size.x, Mathf.Min(d.y * size.y, ExtractHud.ArrowTop * size.y));   // QA 2026-12-06 (U1): never under the objective strip
                else
                {
                    if (d.sqrMagnitude < 1e-4f) d = Vector2.up;
                    d.Normalize(); float k = Mathf.Min(0.44f * size.x / Mathf.Max(0.01f, Mathf.Abs(d.x)), (d.y > 0f ? ExtractHud.ArrowTop : 0.40f) * size.y / Mathf.Max(0.01f, Mathf.Abs(d.y)));
                    extractArrow.rectTransform.anchoredPosition = d * k;
                }
                if (Dressing.LookProfile.HudKeep) extractArrow.rectTransform.anchoredPosition = Ui.HudKeepOut.KeepCentred(extractArrow.rectTransform.anchoredPosition, size, ExtractHud.MarkerFoot);   // kr0 2026-12-07: never under the Krew card
                { int dm = ExtractHud.WholeMetres(r, m); if (dm != extractDistShown) { extractDistShown = dm; extractDist.text = dm + " M"; } }
                extractArrow.rectTransform.localScale = Vector3.one * (inView ? 0.8f : calm ? 1f : 1f + 0.1f * Mathf.Sin(Time.unscaledTime * 2f * Mathf.PI * 0.8f));
            }
        }

        /// The toast's centre, down from the canvas top: its home, or (a Convoy clock is up) under the clock, its OVERTIME sub line (op 2 playtest: OVERHEATED sat on the clock).
        public const float ToastH = 56f;
        public static float ToastY(bool convoyClock) => convoyClock ? Mission.MissionHudText.RaceTop + 70f + 26f + 10f + ToastH * 0.5f : 192f;
        /// GF-7: a raid's start clears the last raid's toast ("Left on the floor: n" must not greet the next drop).
        public void ClearToast() { Lane.Clear(); toastT = 0f; toastCleared = false; if (toast != null) toast.text = ""; }
        // P2 (DP-14): every toast line goes through the centre lane: shown at once when the lane is free, else queued (ToastLane.ToastWait at most)
        // call: a wave's arrival or end, an Elite inbound (GDD-D211 (4)): it cuts a card and is never dropped for waiting (ToastLane)
        void Toast(string s, bool cleared = false, bool call = false) => Lane.Push(call ? Ui.LaneKind.Call : Ui.LaneKind.Toast, toastShow ??= ToastShow, s, -1f, cleared ? 1 : 0);

        // the lane's show callbacks, cached (no closure per event): the words and the cleared flag ride on the lane's current item
        Action<bool> toastShow, gradeShow; Grade gradeNext;
        void ToastShow(bool on)
        {
            if (!on) { toastOn = null; toastT = 0f; toastCleared = false; return; }
            toastOn = Lane.CurrentKey; toast.text = toastOn; toastT = Ui.ToastLane.ToastTime; toastCleared = Lane.CurrentTag == 1;
        }
        void GradeShow(bool on)
        {
            if (!on) { gradeT = 0f; return; }
            var g = gradeNext;
            grade.text = g == Grade.Perfect ? "PERFECT!" : g == Grade.Good ? "GOOD" : "MISS";
            grade.color = g == Grade.Perfect ? PInk.Pink : g == Grade.Good ? PInk.Cyan : PInk.Hex("a39d93");
            gradeT = Ui.ToastLane.GradeTime;
        }

        /// P2 review 1: any HOLD E on screen holds the lane: the terminal, a relay, a vault door, First Light's junction box (the sim's own pick
        /// for the local mech in reach, as InteractFx and RelayFx draw it).
        public static bool PromptUp(Raid r, Mech m) => r != null && m != null && r.State == RaidState.Playing && !m.Dead && !m.InMap && r.HoldPick(m.Idx, out _) != Raid.HoldNone;

        /// The one centre lane (P2, DP-14): the grade, the Tandem stamp, the toast line and the ADDED TO cards take turns in it.
        public readonly Ui.ToastLane Lane = new Ui.ToastLane();
        Raid laneRaid; string laneBeat, toastOn; float laneBeatT = -1f;
        /// The lane's prompt hold: HOLD E's ring is up, or a First Light beat line changed within ToastLane.BeatHold.
        void TickLane(Raid r, Mech m, float udt)
        {
            if (!ReferenceEquals(r, laneRaid)) { laneRaid = r; Lane.Clear(); laneBeat = null; laneBeatT = -1f; }
            string beat = r.TutActive ? Ui.ObjectiveStrip.Line(r) : null;
            if (!ReferenceEquals(beat, laneBeat)) { laneBeat = beat; laneBeatT = beat != null ? 0f : -1f; }
            else if (laneBeatT >= 0f) { laneBeatT += udt; if (laneBeatT >= Ui.ToastLane.BeatHold) laneBeatT = -1f; }
            Lane.Prompt = holdLabel.gameObject.activeSelf || laneBeatT >= 0f || PromptUp(r, m);
            Lane.Training = r.TutActive;
            Lane.Tick(udt);
        }

        // GF-3 (build): a Perfect latch on a drone at 40 m lands at the frame edge and its halo is lost: while the winch stun runs and the
        // cable end is near or past the edge, a hazard ring sits at the edge toward it (the same colour as the halo), gently breathing.
        void TickWinchStun(Raid r, Mech m, Camera cam)
        {
            bool on = false; Vector2 at = default;
            if (m.WinchOn != 0 && !m.Dead && Street(m) && cam != null)
                foreach (var e in r.Enemies)
                    if (e.Id == m.WinchId)
                    {
                        if (Feel.WinchCues.StunMarkUp(m.WinchOn, e.WinchStun, e.Stag) && Feel.WinchCues.EdgeMark(cam.WorldToViewportPoint(new Vector3(m.WinchAx, m.WinchAy, m.WinchAz)), Feel.WinchCues.EdgeInset, out var vp))
                        {
                            var size = ((RectTransform)transform).rect.size;
                            at = new Vector2((vp.x - 0.5f) * size.x, (vp.y - 0.5f) * size.y); on = true;
                        }
                        break;
                    }
            if (winchStun.gameObject.activeSelf != on) winchStun.gameObject.SetActive(on);
            if (!on) return;
            winchStun.rectTransform.anchoredPosition = at;
            winchStun.rectTransform.localScale = Vector3.one * (Feel.FeelSettings.Reduced ? 1f : 1f + 0.12f * Mathf.Sin(Time.unscaledTime * 6f));
        }

        // U3: the reticle's heat arc. It fills with heat, warms from cyan to the bar's orange from 60%, and in the lockout (heat is 0 then) shows
        // full and orange, blinking slowly; with reduced effects it is solid.
        void TickHeatRing(Mech m)
        {
            bool on = !m.Dead && Street(m);
            if (heatRingArc.gameObject.activeSelf != on) { heatRingArc.gameObject.SetActive(on); heatRingTrack.gameObject.SetActive(on); }
            if (!on) return;
            bool locked = m.Over > 0f; float h01 = m.Heat / 100f;
            if (m.Overclock > 0f)
            {   // GDD-D189: an Overclock builds no heat: the arc reads OVERCLOCK (full, pink) and blinks for the last ReticleHeat.CountdownS seconds before the forced overheat
                heatRingArc.fillAmount = ReticleHeat.Span / 360f;
                var oc = PInk.Pink; oc.a = ReticleHeat.OverclockAlpha(m.Overclock, Time.unscaledTime, Feel.FeelSettings.Reduced);
                heatRingArc.color = oc; heatRingTrack.color = new Color(PInk.Pink.r, PInk.Pink.g, PInk.Pink.b, 0.3f);
                return;
            }
            heatRingArc.fillAmount = ReticleHeat.Fill(h01, locked) * ReticleHeat.Span / 360f;
            var c = ReticleHeat.Colour(h01, locked); c.a = ReticleHeat.Alpha(locked, Time.unscaledTime, Feel.FeelSettings.Reduced);
            heatRingArc.color = c;
            heatRingTrack.color = locked ? new Color(PInk.Orange.r, PInk.Orange.g, PInk.Orange.b, 0.35f) : new Color(0.08f, 0.07f, 0.12f, 0.45f);
        }

        // The latched mag-winch: the arc drains with WinchT (render time between ticks), the pips count WinchLeft out of what the latch began
        // with, a spent pip pops and goes dark, the last pulse flashes them all; the clutch (a press since the latch) brightens the arc.
        void TickWinch(Mech m, float alpha, float dt)
        {
            bool on = m.WinchOn != 0 && !m.Dead && Street(m);
            if (winchArc.gameObject.activeSelf != on) { winchArc.gameObject.SetActive(on); winchTrack.gameObject.SetActive(on); if (!on) pipsLeftShown = -1; }
            int total = on ? Mathf.Min(winchPip.Length, Feel.WinchCues.PipsTotal(m.WinchLeft, m.WinchNo)) : 0;
            bool hint = Feel.WinchCues.HintUp(winchHintSeen, on ? m.WinchOn : 0, m.WinchNo);
            if (winchHint.gameObject.activeSelf != hint) { if (!hint) winchHintSeen = true; winchHint.gameObject.SetActive(hint); }   // once it has shown and gone, it is spent
            bool calm = Feel.FeelSettings.Reduced;
            for (int i = 0; i < winchPip.Length; i++)
            {
                bool shown = i < total;
                if (winchPip[i].gameObject.activeSelf != shown) winchPip[i].gameObject.SetActive(shown);
                pipPop[i] = Mathf.MoveTowards(pipPop[i], 0f, 4f * dt);
            }
            if (!on) return;
            if (pipsLeftShown >= 0 && m.WinchLeft < pipsLeftShown)
            {   // a pulse spent a pip: it pops; the last pulse pops them all
                for (int i = m.WinchLeft; i < pipsLeftShown && i < winchPip.Length; i++) pipPop[i] = 1f;
                if (m.WinchLeft == 0) for (int i = 0; i < total; i++) pipPop[i] = 1f;
            }
            pipsLeftShown = m.WinchLeft;
            float wt = Mathf.Max(0f, m.WinchT - alpha * FixedClock.Dt);
            float a = Feel.WinchCues.ArcSpan * Feel.WinchCues.ArcFill(wt);
            winchArc.fillAmount = a / 360f; winchArc.rectTransform.localRotation = Quaternion.Euler(0, 0, a * 0.5f);   // centred over the crosshair as it drains
            clutchGlow = Mathf.MoveTowards(clutchGlow, m.WinchHeld ? 1f : 0f, (m.WinchHeld ? 14f : 4f) * dt);
            winchArc.color = Color.Lerp(PInk.Cyan, Color.white, clutchGlow * 0.6f);
            winchArc.rectTransform.localScale = winchTrack.rectTransform.localScale = Vector3.one * (1f + (calm ? 0f : 0.04f * clutchGlow));
            for (int i = 0; i < total; i++)
            {
                bool live = i < m.WinchLeft;
                winchPip[i].color = Color.Lerp(live ? PInk.Pink : new Color(PInk.Ink0.r, PInk.Ink0.g, PInk.Ink0.b, 0.55f), Color.white, pipPop[i]);
                winchPip[i].rectTransform.localScale = Vector3.one * (1f + (calm ? 0.2f : 0.7f) * pipPop[i] + (live ? 0.15f * clutchGlow : 0f));
            }
        }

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
        /// GDD-D270: the line when the local mech stands on a repair pod at full armour (HlPodFx, PodWatch.WaitLine).
        public void PodToast(string s) => Toast(s);
        float podSaidAt = -10f;
        readonly HashSet<int> eliteSaid = new HashSet<int>(); Raid eliteRaid;   // kr0 report a418c332: the Elites already announced this raid (HudText.EliteInboundDue)

        static readonly (byte bit, string name)[] DevNames = { (DevOps.God, "god"), (DevOps.Freeze, "freeze"), (DevOps.InfHeat, "infinite heat"), (DevOps.InfBandwidth, "infinite bandwidth"), (DevOps.InfAmmo, "infinite ammo"), (DevOps.TruckGod, "TRUCK GOD") };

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
                case DevOps.Crackdown: parts.Add("alert " + host.DevArg); break;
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

        /// The runner sets it each frame: true draws the crosshair on Tick's aim point instead of the screen centre (HlInput.AimOffCentre).
        public bool CrosshairAtAim;
        /// GDD-D267: a power is armed in Netsight vision (the runner sets these each frame): the crosshair gives way to the placement cursor at VisionScreen,
        /// and each new DeniedShots count (a fire or heavy press in a Netsight view) plays the refusal: the cursor flashes red and shakes, a buzz, a toast.
        public bool VisionOn; public Vector2 VisionScreen; public int DeniedShots;
        /// QA U8 (2026-12-06): Netsight vision is on (placing or not; the runner sets it each frame): the VISION ON chip shows beside the Tab key.
        public bool VisionShown;
        Text visChip;
        public bool VisionChipShown => visChip != null && visChip.gameObject.activeInHierarchy;
        int deniedSeen; float denyT;
        Image visCursor, visDot;
        public const float DenyTime = 0.35f;
        public bool VisionCursorShown => visCursor != null && visCursor.gameObject.activeSelf;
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
                wave.rectTransform.anchoredPosition = new Vector2(coop ? HudText.CoopWaveShift : 0f, -Ui.ObjectiveStrip.LineY);
            }
            armor.fillAmount = m.Armor / m.MaxArmor;
            TickLowArmour(r, m, TipDt >= 0 ? TipDt : Time.unscaledDeltaTime);
            float h01 = m.Heat / 100f;
            heat.fillAmount = h01;
            refuseFlash = Mathf.MoveTowards(refuseFlash, 0, 3f * dt);
            heat.color = Color.Lerp(HudText.HeatColour(h01, m.Over > 0), Color.white, refuseFlash);   // ink that warms toward pink near the lock; a refused dash or jet flashes it
            bool oc = m.Overclock > 0 && !m.Dead;
            float glow = Feel.OverclockFeel.HeatGlow(oc, Time.unscaledTime, Feel.FeelSettings.Reduced);
            heatGlow.enabled = glow > 0f; if (oc) heatGlow.color = new Color(PInk.Pink.r, PInk.Pink.g, PInk.Pink.b, glow);
            if (oc && m.Over <= 0) heat.color = Color.Lerp(heat.color, Color.white, glow * 0.35f);   // the bar burns brighter: heat builds x1.5
            if (m.Over > 0 && !m.Dead) heat.color = Color.Lerp(heat.color, Color.white, Feel.OverheatFeel.BarPulse(m.Over, Time.unscaledTime, Feel.FeelSettings.Reduced));   // kr0 report 8adc17c1: the locked bar throbs white-hot
            { var hl = HudText.HeatLabel(m.Over, oc); if (!ReferenceEquals(heatLabel.text, hl)) heatLabel.text = hl; }   // cached strings: none built per frame
            { int a = Mathf.CeilToInt(m.Armor), h = Mathf.RoundToInt(m.Heat); if (a != shownArmour) { shownArmour = a; armorNum.text = HudText.Num(a); } if (h != shownHeat) { shownHeat = h; heatNum.text = HudText.Num(h); } }
            effects.Tick(r, m, Time.unscaledTime, Feel.FeelSettings.Reduced);
            bool beam = m.Stats.Heavy == HeavyKind.Plasma;   // the plasma cutter: the heavy line is its energy
            atb.fillAmount = beam ? Raid.BeamFrac(m) : m.Atb / r.Rules.AtbFill;
            atb.color = beam ? (m.BeamLock ? new Color(1f, 0.25f, 0.2f) : Raid.BeamFrac(m) < 0.25f ? PInk.Orange : PInk.Cyan) : PInk.Cyan;
            atbLabel.text = beam ? (m.BeamLock ? "PLASMA: RECHARGING" : m.Beaming ? "PLASMA: BURNING" : "PLASMA: HOLD RMB")
                : Feel.WinchCues.Retracting(m.Retract, m.WinchOn, Feel.WinchCues.PipsTotal(m.WinchLeft, m.WinchNo)) ? "RETRACTING" : m.WinchOn != 0 ? Feel.WinchCues.Hint : m.Atb >= r.Rules.AtbFill ? "HEAVY READY: RMB" : "HEAVY";
            TickWinch(m, alpha, dt);
            TickHeatRing(m);
            TickWinchStun(r, m, cam);
            // the ring: 2.4x the crosshair at the press, meets it (1.0) on the 1.0 s target
            bool charging = m.Ring >= 0;
            cueRing = !charging && Ui.ObjectiveStrip.RingCue(r) && Street(m);   // P2 (GF-1): HEAVY's line names this ring: it pulses at its target size
            timing.enabled = charging || cueRing;
            if (cueRing)
            {
                bool calm = Feel.FeelSettings.Reduced;
                float k = calm ? 1f : 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2f * Mathf.PI * RingCueHz);
                timing.rectTransform.localScale = Vector3.one * (calm ? 1f : 1f + 0.08f * k);
                timing.color = new Color(1f, 1f, 1f, calm ? 0.85f : 0.45f + 0.5f * k);
            }
            if (charging)
            {
                // drawn from the press tick plus the render time since the last tick, so it closes smoothly
                float rt = m.Ring + alpha * FixedClock.Dt;
                float s = (72f + (30f - 72f) * rt / r.Rules.RingTarget) / 30f;
                timing.rectTransform.localScale = Vector3.one * Mathf.Max(0.2f, s);
                var g = TimingRing.Judge(r.Rules, rt);
                timing.color = g == Grade.Perfect ? Color.white : g == Grade.Good ? PInk.Cyan : PInk.Pink;
            }
            crossRing.rectTransform.localRotation = Quaternion.Euler(0, 0, Time.time * 20f);
            crossRing.color = (beam ? !m.BeamLock : m.Atb >= r.Rules.AtbFill) ? PInk.Cyan : PInk.Pink;
            gradeT -= dt; grade.gameObject.SetActive(gradeT > 0);
            grade.rectTransform.localScale = Vector3.one * (1f + Mathf.Max(0, gradeT - 0.5f));
            comboPop = Mathf.MoveTowards(comboPop, 0, 3 * dt);
            comboRoot.gameObject.SetActive(m.Combo >= 2 && Street(m));
            comboRoot.localScale = Vector3.one * (1f + comboPop * 0.35f);
            if (m.Combo != comboSeen) { comboSeen = m.Combo; comboAge = 0f; } else comboAge += TipDt >= 0 ? TipDt : Time.unscaledDeltaTime;
            comboGroup.alpha = ComboFade(comboAge);   // P2 (DP-17): a combo left standing fades back, it no longer shouts for 10 s
            // strings only when a value changes (reviewer G2): the top line is the objective strip's line (GDD-D211), kept strings compared by reference
            if (m.Combo != shownCombo) { shownCombo = m.Combo; comboX.text = "x" + m.Combo; }
            { var line = Ui.ObjectiveStrip.Line(r); if (!ReferenceEquals(line, shownLine)) { shownLine = line; wave.text = ExtractHud.Printable(line) ?? ""; beatKey = long.MinValue; } }
            if (m.Scrap != shownScrap) { shownScrap = m.Scrap; scrap.text = HudText.Num(m.Scrap); }
            TickLane(r, m, TipDt >= 0 ? TipDt : Time.unscaledDeltaTime);
            TickReveal(r);
            toastT -= dt; toast.gameObject.SetActive(toastT > 0);
            { bool clockUp = r.Truck != null && r.RaceOn && !r.Delivered; float ty = -ToastY(clockUp); if (!Mathf.Approximately(toast.rectTransform.anchoredPosition.y, ty)) toast.rectTransform.anchoredPosition = new Vector2(0, ty); }
            float udt = TipDt >= 0 ? TipDt : Time.unscaledDeltaTime;
            TickBossBar(r, Street(m), cam);
            TickBanner(r, Street(m), udt);
            TickCombo(r, m, alpha);
            TickExtract(r, m, cam, alpha, TipDt >= 0 ? TipDt : dt);
            { var kb = Keyboard.current; if (kb != null && KeysLive && r.State == RaidState.Playing && !m.InMap && !autopilot) KeyRefused(m.Loadout, kb.leftShiftKey.wasPressedThisFrame, kb.spaceKey.wasPressedThisFrame); }
            // the crosshair sits where the torso aims
            var sp = cam.WorldToScreenPoint(new Vector3(m.AimX, m.AimY, m.AimZ));
            var canvasRt = (RectTransform)transform;
            // centre, or on the aim point where the aim ray is not the camera's (Top-down, a lifted lens: CrosshairAtAim, set by the runner)
            var at = CrosshairAtAim ? (Vector2)cam.WorldToScreenPoint(aim) : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            if (CrosshairAtAim && cam.WorldToScreenPoint(aim).z <= 0) at = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            if (sp.z > 0 && RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRt, at, null, out var centre))
                crosshair.anchoredPosition = centre;
            Arrows(r, m, cam);
            TickSniperPaint(r, m, cam);
            TickShooterArrows(r, m, cam);
            TickCover(r, cam, TipDt >= 0 ? TipDt : Time.unscaledDeltaTime);
            DrawLockMark(cam, dt, m.InMap);
            // the Bandwidth bar in the vitals (the local pilot's own meter, GDD-D79): a gain pulses it (a white flash that settles to cyan)
            float bwv = m.Bw.Value;
            bw.fillAmount = bwv / HlTune.BandwidthMax;
            if (prevBw >= 0 && Hardlight.Runtime.Feel.PowerFx.Gained(prevBw, bwv)) bwPulse = 1f;
            bool draining = m.InNet && prevBw >= 0 && bwv < prevBw - 1e-5f;
            prevBw = bwv;
            bwPulse = Mathf.MoveTowards(bwPulse, 0, 4f * dt);
            // kr0 report 9dabf98f: a Netsight view draining the meter shows it: the bar throbs between a dim and a bright cyan and the track swells with it,
            // faster and in pink under BwDrainLow; reduced effects (F8): a steady colour, no swell
            bwDrain = Mathf.MoveTowards(bwDrain, draining ? 1f : 0f, (draining ? 8f : 3f) * dt);
            var bwCol = Color.Lerp(PInk.Cyan, Color.white, bwPulse); var numCol = (Color)PInk.Cyan; float swell = 1f;
            if (bwDrain > 0f)
            {
                bool low = bwv < BwDrainLow, calm = Hardlight.Runtime.Feel.FeelSettings.Reduced;
                float wave = calm ? 0.5f : 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * (low ? 16f : 9f));
                var hot = low ? (Color)PInk.Pink : new Color(0.8f, 1f, 1f);
                var dim = new Color(PInk.Cyan.r * 0.45f, PInk.Cyan.g * 0.45f, PInk.Cyan.b * 0.45f, 1f);
                bwCol = Color.Lerp(bwCol, Color.Lerp(dim, hot, wave), bwDrain);
                numCol = Color.Lerp(numCol, Color.Lerp(PInk.Cyan, hot, wave), bwDrain);
                if (!calm) swell = 1f + bwDrain * (low ? 0.3f : 0.18f) * wave;
            }
            bw.color = bwCol; bwNum.color = numCol;
            bw.rectTransform.parent.localScale = new Vector3(1f, swell, 1f);
            if ((int)bwv != shownBw) { shownBw = (int)bwv; bwNum.text = HudText.Num(shownBw); }
            // a tick at each open slot's cost with its cast key under it; it lights when the meter covers it, so a cast can be planned without the map
            var hand = m.Loadout.Hand; if (!Loadout.HandValid(hand)) hand = Loadout.MigrateHand(hand);
            bool any = false;
            for (int i = 0; i < Loadout.HandSize; i++)
            {
                var pw = (Power)hand[i]; bool open = pw != Power.None && !r.FlPowersHidden;   // GDD-D267: First Light shows no power until the hunt
                int mk = open ? m.Loadout.NetMkOf(hand[i]) : 1; float cost = open ? Bandwidth.Cost(pw, mk, m.Stats.Uplink) : 0f;
                bool lit = open && HudText.TickLit(bwv, cost); if (lit) any = true;
                int sig = open ? 1000 + hand[i] * 8 + mk + (m.Stats.Uplink ? 500 : 0) : 0;
                if (shownPower[i] != sig)
                {
                    shownPower[i] = sig; shownLit[i] = null;
                    if (bwTick[i].gameObject.activeSelf != open) { bwTick[i].gameObject.SetActive(open); bwTickLabel[i].gameObject.SetActive(open); }
                    if (open) { float x = HudText.TickX(cost, BarW); bwTick[i].anchoredPosition = new Vector2(x, TickY); tickXs[i] = x; }
                    tickOpen[i] = open; tickKeysDirty = true;
                }
                if (open && shownLit[i] != lit) { shownLit[i] = lit; var col = lit ? PInk.Pink : Color.white; bwTickImg[i].color = col; bwTickLabel[i].color = col; }
                // the cast list row of this slot: [n] NAME cost, dim under its cost
                if (castOn[i] != open) { castOn[i] = open; castLayout = -1; }
                if (open)
                {
                    int ck = sig * 1000 + Mathf.RoundToInt(cost);
                    if (castShown[i] != ck) { castShown[i] = ck; castWord[i].text = HudText.CastWords(NetsightView.Name(pw).ToUpperInvariant(), cost); castLayout = -1; }
                    castGroup[i].alpha = lit ? 1f : HudText.Dim;
                }
            }
            PlaceTickKeys();   // each ▼'s key beside it, clear of its neighbour
            tipCanCast = any;
            // TAB: lights pink when a power is affordable (the map is where it is cast); a refused cast shakes it
            chipShake = Mathf.MoveTowards(chipShake, 0, dt);
            float sh = Mathf.Sin(Time.unscaledTime * 70f) * 8f * (chipShake / 0.3f);
            tabCard.color = any ? PInk.Pink : CardIdle; tabKey.color = any ? Color.white : PInk.Ink0;
            hintRoot.anchoredPosition = tabAt + new Vector2(sh, 0f);
            TickTips(r, m, idx, cam, TipDt >= 0 ? TipDt : dt);
            if (comms.Tick(r, m, TipDt >= 0 ? TipDt : dt, Feel.FeelSettings.Reduced, any)) Feel.UiSfx.Play(Feel.Sfx.CommsClick);
            { var kt = Ui.CommsTakeover.TipFor(comms.Watched); if (kt.HasValue) tips?.KrewSaid(kt.Value); }   // NetsightReady: the Krew says TAB, the nudge stays quiet
            alertLevel.Tick(r, dt);   // GDD-D234
            alertBeat.Tick(r, Time.unscaledDeltaTime, Feel.FeelSettings.Reduced);
            { // [R] TRACE cost: ready when the meter covers it and the cooldown is over; the cap's fill is the cooldown, then the meter toward its cost
                float cost = Bandwidth.Cost(Power.Trace, m.Loadout.NetMkOf((int)Power.Trace), m.Stats.Uplink); bool okBw = HudText.TickLit(bwv, cost), okCd = m.PingCd <= 0, ready = okBw && okCd;
                pingFill.fillAmount = !okCd ? 1f - Mathf.Clamp01(m.PingCd / HlTune.PingCooldown) : Mathf.Clamp01(bwv / cost); pingFill.color = HudText.CapFill(ready);
                int ck = Mathf.RoundToInt(cost);
                if (castShown[3] != ck) { castShown[3] = ck; pingWord.text = HudText.CastWords("TRACE", cost); castLayout = -1; }
                castGroup[3].alpha = ready ? 1f : HudText.Dim;
                bool tOn = !r.FlTraceHidden;   // GDD-D267: First Light shows Trace once Dz33 asks for it
                if (castOn[3] != tOn) { castOn[3] = tOn; castLayout = -1; }
            }
            { // [Q] the shoulder (mortar, flash-vent), only when one is fitted; the cap fills with its cooldown (GDD HUD; canon shows none)
                var ak = m.Stats.Active; bool has = ak != ActiveKind.None;
                if (castOn[4] != has) { castOn[4] = has; castLayout = -1; }
                if (has)
                {
                    float cdMax = ak == ActiveKind.Mortar ? HlTune.MortarCd / Mathf.Max(0.1f, m.Stats.DmgMul) : HlTune.VentCd;
                    bool ready = m.AbilCd <= 0;
                    string word = ak == ActiveKind.Mortar ? "MORTAR" : "VENT";
                    if (!ReferenceEquals(shownAbil, word)) { shownAbil = word; abilName.text = word; castLayout = -1; }
                    abilFill.fillAmount = ready ? 1f : 1f - Mathf.Clamp01(m.AbilCd / cdMax); abilFill.color = HudText.CapFill(ready);
                    castGroup[4].alpha = ready ? 1f : HudText.Dim;
                }
            }
            { // the comms card rides up under the effect chips that are up (UI S4)
                int ef = effects != null ? effects.Shown : 0;
                if (ef != shownEffects) { shownEffects = ef; comms.Top = Ui.CommsCard.TopFor(ef); commsRt.anchoredPosition = new Vector2(Ui.CommsCard.At.x, comms.Top); }
                bool bossUp = r.Phase == ExtractPhase.Boss; if (!bossUp) foreach (var be in r.Enemies) if (be.Alive && be.Kind == EnemyKind.Boss) { bossUp = true; break; }
                comms.Size = Ui.CommsCard.ScaleFor(bossUp);   // QA U2: smaller while a boss is up
            }
            TickWiggle(TipDt >= 0 ? TipDt : dt);
            TickTabPulse(r, m, any);
            bool mapOpen = !Street(m);
            StreetShown = !mapOpen;
            SetShown(p1Root, !mapOpen); SetShown(scrapRoot, !mapOpen); SetShown(hintRoot, !mapOpen); SetShown(arrowsRoot, !mapOpen);
            radar.Tick(r, idx, cam, Ui.RadarRules.Shown(Ui.TrainingReveal.Mask(r), Ui.RadarSettings.On, !mapOpen, r.State == RaidState.Playing, Ui.MinimapRadar.Blocked), Time.unscaledDeltaTime);   // GDD-D253
            LayoutCast(!mapOpen);
            // the boss beat (UI S4): under the JUGGERNAUT bar while it is up, in cyan; the top line then hides. With no bar (an Elite alone) it stays on top.
            bool underBar = bossRoot.gameObject.activeSelf && ExtractHud.OnTop(r) && r.State == RaidState.Playing;
            if (underBar)
            {   // the zone bar under the boss bar (no words: kr0 2026-12-02)
                bossZoneFill.fillAmount = Mathf.Clamp01(r.Charge);
                bossZoneFill.color = ExtractHud.Paused(r) ? Color.Lerp(PInk.Hex("a39d93"), PInk.Cyan, Feel.FeelSettings.Reduced ? 0f : 0.25f + 0.25f * Mathf.Sin(Time.unscaledTime * 2f * Mathf.PI)) : PInk.Cyan;
            }
            if (bossZone.gameObject.activeSelf != underBar) bossZone.gameObject.SetActive(underBar);
            wave.gameObject.SetActive(!mapOpen && !underBar && wave.text.Length > 0);          // the map's frame carries the wave and the hint strip
            TickReadout(r, wave.gameObject.activeSelf, TipDt >= 0 ? TipDt : Time.unscaledDeltaTime);   // GDD-D211: the readout rides the line
            TickPlate(r);
            crosshair.gameObject.SetActive(!mapOpen && !VisionOn);
            { bool hr = !mapOpen && !VisionOn; if (holdRoot.gameObject.activeSelf != hr) holdRoot.gameObject.SetActive(hr); }   // the hold prompt hides with the crosshair, as it did under it
            { bool chip = VisionShown && !mapOpen; if (visChip.gameObject.activeSelf != chip) visChip.gameObject.SetActive(chip); }
            TickVisionCursor(mapOpen);
            if (Partner != null) Partner.Tick(r, idx, cam);
        }

        // GDD-D267: the vision cursor, and the refusal when a weapon is pressed in a Netsight view (red flash, shake, buzz, toast)
        void TickVisionCursor(bool mapOpen)
        {
            if (DeniedShots != deniedSeen)
            {
                bool fresh = DeniedShots > deniedSeen; deniedSeen = DeniedShots;
                if (fresh) { denyT = DenyTime; Feel.UiSfx.Play(Feel.Sfx.Denied, 0.55f, 0.8f); Toast(Ui.PlayerWords.WeaponsOffline); chipShake = 0.3f; }
            }
            denyT = Mathf.Max(0f, denyT - Time.unscaledDeltaTime);
            bool on = VisionOn && !mapOpen;
            if (visCursor.gameObject.activeSelf != on) visCursor.gameObject.SetActive(on);
            if (!on) return;
            var canvasRt = (RectTransform)transform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRt, VisionScreen, null, out var p)) return;
            float k = denyT / DenyTime;
            float shake = Feel.FeelSettings.Reduced ? 0f : Mathf.Sin(Time.unscaledTime * 90f) * 10f * k;
            visCursor.rectTransform.anchoredPosition = p + new Vector2(shake, 0f);
            visCursor.rectTransform.localScale = Vector3.one * (1f + 0.35f * k);
            var col = Color.Lerp(PInk.Cyan, new Color(1f, 0.2f, 0.25f), k);
            visCursor.color = col; visDot.color = col;
        }

        long beatKey = long.MinValue; string beatLine;

        public const float RingCueHz = 1.5f;
        /// P2 (DP-17): the combo's alpha ComboHold seconds after its last change: full, then it settles to ComboRest (it still shows the count).
        public const float ComboHold = 3f, ComboRest = 0.4f;
        public static float ComboFade(float age) => age <= ComboHold ? 1f : Mathf.Lerp(1f, ComboRest, Mathf.Clamp01((age - ComboHold) / 0.5f));

        // P2 (DP-2, GDD Feel "Low armour"): under LowArmour.Share the armour bar turns State red and a dark red edge creeps in and pulses with
        // a heartbeat; reduced effects: a steady edge, no pulse. Muted runs play nothing (AudioGate).
        void TickLowArmour(Raid r, Mech m, float udt)
        {
            bool low = LowArmour.Low(r, m) && Street(m);
            float share = m.MaxArmor > 0f ? m.Armor / m.MaxArmor : 1f;
            armor.color = low ? LowArmour.BarColour : PInk.Pink;
            if (!low) { lowT = 0f; heartT = 0f; if (lowEdge.gameObject.activeSelf) lowEdge.gameObject.SetActive(false); return; }
            bool calm = Feel.FeelSettings.Reduced;
            lowT += udt;
            if (!lowEdge.gameObject.activeSelf) lowEdge.gameObject.SetActive(true);
            var c = LowArmour.EdgeColour; c.a = LowArmour.EdgeAlpha(lowT, share, calm); lowEdge.color = c;
            heartT -= udt;
            if (heartT <= 0f) { heartT = 1f / LowArmour.Hz(share); Heartbeats++; Heart(); }
        }

        void Heart()
        {
            if (!Application.isPlaying || Feel.AudioGate.Muted) return;
            float level = Mathf.Clamp01(LowArmour.HeartVolume * Feel.UiSfx.Volume * Mathf.Clamp01(HlGame.EffectsVolume) * 2f);
            if (level <= 0.001f) return;
            if (heartVoice == null) { heartVoice = gameObject.AddComponent<AudioSource>(); heartVoice.playOnAwake = false; heartVoice.spatialBlend = 0f; heartClip = Feel.HlSynth.Heartbeat(); }
            heartVoice.PlayOneShot(heartClip, level);
        }

        // P2 (DP-13): the plate follows the line: up with it, as wide as the line or the readout, faded with it over a threat (HudCover); and the
        // global _HlStripBox (viewport units) for P3's holograms and screens, zero while the strip is down.
        void TickPlate(Raid r)
        {
            bool on = wave.gameObject.activeSelf;
            SetShown(stripPlate.rectTransform, on);
            var canvas = ((RectTransform)transform).rect.size;
            Vector4 box = Vector4.zero;
            if (on)
            {
                bool ro = ReadoutShown != Ui.ReadoutKind.None;
                float rw = ro ? Ui.ObjectiveStrip.ReadoutW(Ui.ObjectiveStrip.Readout(r)) : 0f;
                var rect = Ui.ObjectiveStrip.PlateRect(canvas, shownCoop == true, Mathf.Min(wave.preferredWidth, Ui.ObjectiveStrip.MaxW), rw, ro);
                StripPlateRect = rect;
                var rt = stripPlate.rectTransform;
                rt.sizeDelta = rect.size; rt.anchoredPosition = new Vector2(rect.center.x - canvas.x * 0.5f, -Ui.ObjectiveStrip.PlateTop);
                stripPlateGroup.alpha = waveGroup.alpha;
                box = Ui.ObjectiveStrip.StripBox(rect, canvas);
            }
            else StripPlateRect = default;
            if (box != stripBoxSet) { stripBoxSet = box; Shader.SetGlobalVector(Ui.ObjectiveStrip.StripBoxId, box); }
        }

        // P2 (DP-10): TAB pulses while a power is affordable and the pilot has not opened Netsight this raid (the Netsight nudge's wiggle wins).
        void TickTabPulse(Raid r, Mech m, bool canCast)
        {
            if (!ReferenceEquals(r, tabRaid)) { tabRaid = r; tabTaught = false; }
            if (m.InMap) tabTaught = true;
            if (wiggleWas == TipId.Netsight) return;
            bool pulse = TabPulses(canCast, tabTaught, r.State == RaidState.Playing && !m.Dead);
            float k = pulse && !Feel.FeelSettings.Reduced ? 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2f * Mathf.PI * TabPulseHz) : 0f;
            hintRoot.localScale = Vector3.one * (1f + 0.18f * k);
            TabPulsing = pulse;
        }
        public const float TabPulseHz = 1.2f;
        public static bool TabPulses(bool canCast, bool openedThisRaid, bool playing) => canCast && !openedThisRaid && playing;
        public bool TabPulsing { get; private set; }

        // P2 (DP-4): each sniper painting the local mech from outside the frame: an arrow at the edge toward it (PodWatch.EdgeArrow) and its laser
        // drawn from there to the mech, thin while it tracks and thick once locked, for the whole wind-up.
        void TickSniperPaint(Raid r, Mech m, Camera cam)
        {
            int n = 0;
            if (cam != null && !m.Dead && Street(m) && r.State == RaidState.Playing)
            {
                var chest = new Vector3(m.X, m.Y + HlTune.ChestY, m.Z);
                var size = ((RectTransform)transform).rect.size;
                float sw = Mathf.Max(1, cam.pixelWidth), sh = Mathf.Max(1, cam.pixelHeight), kx = size.x / sw, ky = size.y / sh;
                foreach (var e in r.Enemies)
                {
                    if (n >= paintArrow.Length) break;
                    if (!Feel.SniperLaser.Paints(e, chest)) continue;
                    var sp = cam.WorldToScreenPoint(Feel.SniperLaser.Eye(e));
                    if (!Feel.PodWatch.EdgeArrow(sp, sw, sh, Feel.SniperLaser.EdgeMargin * sh / 1080f, out var pos, out float ang)) continue;   // on screen: the world laser reads
                    var at = new Vector2((pos.x - sw * 0.5f) * kx, (pos.y - sh * 0.5f) * ky);
                    var ms = cam.WorldToScreenPoint(chest);
                    var to = ms.z > 0f ? new Vector2((ms.x - sw * 0.5f) * kx, (ms.y - sh * 0.5f) * ky) : Vector2.zero;
                    var a = paintArrow[n]; var b = paintBeam[n]; n++;
                    if (!a.gameObject.activeSelf) { a.gameObject.SetActive(true); b.gameObject.SetActive(true); }
                    a.rectTransform.anchoredPosition = at; a.rectTransform.localRotation = Quaternion.Euler(0f, 0f, ang + 90f);
                    bool locked = Feel.SniperLaser.Locked(e.Wind);
                    a.rectTransform.localScale = Vector3.one * (locked || Feel.FeelSettings.Reduced ? 1.15f : 1f + 0.12f * Mathf.Sin(Time.unscaledTime * 18f));
                    var d = to - at; float len = d.magnitude;
                    b.rectTransform.anchoredPosition = at; b.rectTransform.sizeDelta = new Vector2(Mathf.Max(0f, len - 40f), Feel.SniperLaser.EdgeWidth(e.Wind));
                    b.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                    var bc = Feel.HlPalette.GovGlow; bc.a = locked ? 0.95f : Feel.SniperLaser.DotOn(e.Wind, Time.time) ? 0.7f : 0.35f; b.color = bc;
                }
            }
            for (int i = n; i < paintArrow.Length; i++) if (paintArrow[i].gameObject.activeSelf) { paintArrow[i].gameObject.SetActive(false); paintBeam[i].gameObject.SetActive(false); }
        }

        /// QA F9 (2026-12-06): how many shooter arrows are up (tests).
        public int ShooterArrowsShown { get { int n = 0; foreach (var a in shooterArrow) if (a != null && a.gameObject.activeSelf) n++; return n; } }
        /// The metres round the mech within which an orb flying at it, or a drone winding up, gets an arrow when its drone is not in view.
        public const float ShooterReach = 45f;

        /// The drones shooting at m (an orb of theirs flies at it within ShooterReach, or they wind up within it), at most into.Length; returns the count.
        public static int Shooters(Raid r, Mech m, int[] into)
        {
            int n = 0;
            float reach2 = ShooterReach * ShooterReach;
            for (int i = 0; i < r.Orbs.Count && n < into.Length; i++)
            {
                var o = r.Orbs[i]; if (o.Red) continue;
                float dx = m.X - o.X, dz = m.Z - o.Z;
                if (dx * dx + dz * dz > reach2 || dx * o.Vx + dz * o.Vz <= 0f) continue;   // far, or flying away
                if (System.Array.IndexOf(into, o.From, 0, n) < 0) into[n++] = o.From;
            }
            foreach (var e in r.Enemies)
            {
                if (n >= into.Length) break;
                if (!e.Alive || e.Kind != EnemyKind.Drone || e.Wind <= 0f) continue;
                float dx = m.X - e.X, dz = m.Z - e.Z;
                if (dx * dx + dz * dz > reach2) continue;
                if (System.Array.IndexOf(into, e.Id, 0, n) < 0) into[n++] = e.Id;
            }
            return n;
        }

        void TickShooterArrows(Raid r, Mech m, Camera cam)
        {
            int shown = 0;
            if (cam != null && !m.Dead && Street(m) && r.State == RaidState.Playing)
            {
                int n = Shooters(r, m, shooterIds);
                var size = ((RectTransform)transform).rect.size;
                float sw = Mathf.Max(1, cam.pixelWidth), sh = Mathf.Max(1, cam.pixelHeight), kx = size.x / sw, ky = size.y / sh, k = sh / 1080f;
                float band = Feel.PodWatch.HudBottom * k;
                for (int j = 0; j < n && shown < shooterArrow.Length; j++)
                {
                    Enemy e = null; foreach (var x in r.Enemies) if (x.Id == shooterIds[j]) { e = x; break; }
                    if (e == null || !e.Alive) continue;
                    var sp = cam.WorldToScreenPoint(new Vector3(e.X, e.Y, e.Z));
                    bool seen = Feel.PodWatch.OnScreen(sp, sw, sh);
                    if (seen && sp.y > band) continue;   // in view, over the bottom HUD: the drone itself reads
                    Vector2 pos; float ang;
                    if (!Feel.PodWatch.EdgeArrow(sp, sw, sh, Feel.SniperLaser.EdgeMargin * k, out pos, out ang)) { pos = new Vector2(sp.x, band + 40f * k); ang = -90f; }   // under the vitals or the radar: point down at it
                    var a = shooterArrow[shown++];
                    if (!a.gameObject.activeSelf) a.gameObject.SetActive(true);
                    a.rectTransform.anchoredPosition = new Vector2((pos.x - sw * 0.5f) * kx, (pos.y - sh * 0.5f) * ky);
                    a.rectTransform.localRotation = Quaternion.Euler(0f, 0f, ang + 90f);
                    a.rectTransform.localScale = Vector3.one * (e.Wind > 0f && !Feel.FeelSettings.Reduced ? 1f + 0.15f * Mathf.Sin(Time.unscaledTime * 16f) : 1f);
                }
            }
            for (int i = shown; i < shooterArrow.Length; i++) if (shooterArrow[i].gameObject.activeSelf) shooterArrow[i].gameObject.SetActive(false);
        }

        // The cast strip's rows left to right with no gap for a hidden one: 1, 2, 3, R, Q (UI S4; one row since GDD-D253). Placed only when a row
        // comes or goes or its words change (each row as wide as its words).
        void LayoutCast(bool street)
        {
            int key = street ? 1 : 0; for (int i = 0; i < CastRows; i++) key = key * 2 + (castOn[i] ? 1 : 0);
            if (key == castLayout) return;
            castLayout = key; int k = 0; float x = 0f;
            for (int i = 0; i < CastRows; i++)
            {
                bool on = street && castOn[i];
                if (castRow[i].gameObject.activeSelf != on) castRow[i].gameObject.SetActive(on);
                if (on) { castRow[i].anchoredPosition = new Vector2(VitalsX + x, CastBottom); x += CastH + 10f + Mathf.Min(castWord[i].preferredWidth, CastW - CastH - 10f) + CastGap; k++; }   // GDD-D253: one row
            }
        }

        // The boss banner: once per boss, as it lands (alive, no longer dropping), for BossBanner.Seconds of unscaled time; under the map it runs on
        // unseen. Reduced effects: it fades in and out (BossBanner.Alpha), never scales; the slam is the juicer's.
        void TickBanner(Raid r, bool street, float udt)
        {
            if (!ReferenceEquals(r, bannerRaid)) { bannerRaid = r; bannerFor = 0; bannerT = -1f; bannerHush = 0f; }
            if (BossBanner.Due(r, bannerFor, out int id)) { bannerFor = id; bannerT = 0f; BannerCount++; bannerText.text = BossBanner.WordFor(r, id); }
            else if (bannerT >= 0f) { bannerT += udt; if (bannerT >= BossBanner.Seconds) { bannerT = -1f; bannerHush = BossBanner.CommsQuietAfter; } }
            else if (bannerHush > 0f) bannerHush -= udt;
            comms.Hush = bannerT >= 0f || bannerHush > 0f;   // kr0 report 315d3307: no Krew line over the boss's name banner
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

        /// P2 (GF-7): the tip card goes low: a Liberation, the local mech inside its zone.
        public static bool TipLow(Raid r, Mech m)
        {
            if (r == null || m == null || r.Spec == null || r.Spec.Kind != RaidKind.Liberation) return false;
            float dx = m.X - r.LibX, dz = m.Z - r.LibZ; return dx * dx + dz * dz <= r.LibR * r.LibR;
        }

        const int TipEnemyEvery = 4, TipEliteEvery = 10, TipViewEvery = 10;      // frames between the projections
        const float TipViewRange = 140f;                                         // an enemy further than this is not "seen"

        void TickTips(Raid r, Mech m, int idx, Camera cam, float dt)
        {
            TipsFor(r, idx);
            tips.Enabled = TipSettings.Show;
            if (tipResets != TipSettings.ResetCount) { tipResets = TipSettings.ResetCount; tips.ResetSeen(); }
            bool playing = r.State == RaidState.Playing;
            { var kb = Keyboard.current; if (kb != null && kb.hKey.wasPressedThisFrame && !Metr0niks.Feedback.FeedbackModal.OwnsKeys) tips.Hide(); }   // H hides the tips for the rest of the raid
            tipFrame++;
            var now = new Vector3(m.X, 0, m.Z);
            float moved = tipLastSet && playing ? (now - tipLast).magnitude : 0f;
            tipLast = now; tipLastSet = true;
            if (playing && tipFrame % TipViewEvery == 0) tipEnemyInView = EnemyInView(r, m, cam);
            float traceCost = Bandwidth.Cost(Power.Trace, m.Loadout.NetMkOf((int)Power.Trace), m.Stats.Uplink);
            var view = new NudgeView
            {
                Playing = playing && KeysLive, InMap = m.InNet, FirstLight = r.FlOn, Moved = moved, EnemyInView = tipEnemyInView,
                TraceReady = m.PingCd <= 0 && m.Bw.Value + 1e-4f >= traceCost, CanCast = tipCanCast, Beaming = m.Beaming,
                Training = r.TutActive,   // GDD-D213 (5)
                Quiet = TipNudges.QuietFor(r), Bandwidth = m.Bw.Value,   // P2 (GF-7, DP-10)
            };
            tips.Observe(view, KeysLive ? dt : 0f);
            if (playing && !m.InMap && tips.CurrentId == null && tips.NeedsElite && tipFrame % TipEliteEvery == 0 && EliteInView(r, cam)) tips.EliteSeen();
            bool inMapOk = !m.InMap || tips.ShowsInMap;
            string cur = tips.Enabled && playing && inMapOk ? tips.Current : null;
            if (cur != null && tipFrame % TipEnemyEvery == 0) CollectEnemyPoints(r, cam);
            else if (cur == null && tipEnemies.Count > 0) tipEnemies.Clear();
            var cross = crosshair.anchoredPosition;
            float floorY = -((RectTransform)transform).rect.height * 0.5f + HudBottom * 0.5f + Ui.TipCard.Height * 0.5f;
            bool low = TipLow(r, m);   // P2 (GF-7): in a Liberation's zone the card sits at the screen's floor, off the zone's centre
            if (tipCard.Tick(cur, !tips.Enabled || tips.Hidden || !inMapOk || !playing, dt, cross, tipEnemies, floorY, Feel.FeelSettings.Reduced, low, ((RectTransform)transform).rect.size)) Feel.UiSfx.Play(Feel.Sfx.TipChime);   // GDD-D253: clear of the bars and the radar
            // the clock and the once-per-device mark run only while the card is on screen (not behind the map, a pause or an enemy)
            bool drawn = tipCard.Visible;
            if (drawn) tips.ConfirmShown();
            tips.Tick(drawn && KeysLive ? dt : 0f);
            TickHintIcons(r, m, dt);
            TickUsePrompt(r, m, cam);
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

        public const int TickKeySize = 20;
        // Each ▼'s cast key sits under the bar at its mark (P2; it was beside the ▼, left or right, and read "2▾ ▼1").
        void PlaceTickKeys()
        {
            if (!tickKeysDirty) return; tickKeysDirty = false;
            for (int i = 0; i < Loadout.HandSize; i++)
            {
                if (!tickOpen[i]) continue;
                // P2 (DP-17): "2▾ ▼1" read as a stray mark: each key now sits under the bar at its ▼, a ruler, never beside a neighbour's ▼
                var tl = bwTickLabel[i]; var tr = tl.rectTransform;
                tr.pivot = new Vector2(0.5f, 1f); tl.alignment = TextAnchor.UpperCenter; tl.fontSize = TickKeySize;
                tr.anchoredPosition = new Vector2(tickXs[i], -BarH * 0.5f - 1f);
            }
        }

        // The threat ahead stays in sight (release pass 2026-11-18, playtester finding 6): the Uplink card and the top line fade to HudCover.Faded
        // while a street enemy (not the boss: its bar has its own placement) stands under them on screen, and come back when it leaves.
        CanvasGroup extractGroup, waveGroup;
        public float ExtractAlpha => extractGroup.alpha;
        public float TopLineAlpha => waveGroup.alpha;
        void TickCover(Raid r, Camera cam, float udt)
        {
            bool card = false, top = false;
            if (cam != null && r.State == RaidState.Playing)
            {
                var canvas = ((RectTransform)transform).rect.size; float cx = canvas.x * 0.5f;
                float cardTop = extractRoot.gameObject.activeSelf ? -extractRoot.anchoredPosition.y : ExtractTop;
                var cardR = new Rect(cx - ExtractW * 0.5f, canvas.y - cardTop - ExtractH, ExtractW, ExtractH);
                var topR = Ui.ObjectiveStrip.Area(canvas, shownCoop == true);   // the objective strip (GDD-D211)
                foreach (var e in r.Enemies)
                {
                    if (!e.Alive || e.Dropping || e.Kind == EnemyKind.Boss || e.Kind == EnemyKind.Part) continue;
                    var vp = cam.WorldToViewportPoint(new Vector3(e.X, e.CentreY, e.Z));
                    if (vp.z <= 0f) continue;
                    var pt = new Vector2(vp.x * canvas.x, vp.y * canvas.y);
                    card |= HudCover.Covers(cardR, pt); top |= HudCover.Covers(topR, pt);
                    if (card && top) break;
                }
            }
            extractGroup.alpha = HudCover.Step(extractGroup.alpha, card, udt);
            waveGroup.alpha = HudCover.Step(waveGroup.alpha, top, udt, HudCover.StripFaded);
        }

        // Release pass 2026-11-18 (playtester run 2, finding 8): an edge mark slides in along its own direction until it is clear of the
        // HUD pieces that are up (stat block, scrap and Crackdown, chips, the boss bar), so it never cuts BANDWIDTH or sits on the pips.
        public const float ArrowRadius = 30f;
        readonly List<Rect> arrowBusy = new List<Rect>(14);

        /// An arrow's centre-origin position, moved toward the screen centre along its own ray until its disc (radius) is clear of every busy
        /// rect (bottom-left canvas origin). Pure, for the test.
        public static Vector2 ClearOfHud(Vector2 pos, Vector2 canvas, IReadOnlyList<Rect> busy, float radius = ArrowRadius)
        {
            if (busy == null || busy.Count == 0) return pos;
            var half = canvas * 0.5f; float len = pos.magnitude; if (len < 1f) return pos;
            var dir = pos / len;
            for (float k = len; k > 40f; k -= 8f)
            {
                var p = dir * k + half; bool hit = false;
                for (int i = 0; i < busy.Count && !hit; i++) { var b = busy[i]; hit = p.x > b.xMin - radius && p.x < b.xMax + radius && p.y > b.yMin - radius && p.y < b.yMax + radius; }
                if (!hit) return dir * k;
            }
            return pos;
        }

        // Off-screen marks: enemies that are shooting, charging or marked, pinned to the screen edge.
        void Arrows(Raid r, Mech m, Camera cam)
        {
            int n = 0;
            var rt = (RectTransform)transform; var size = rt.rect.size;
            bool busyBuilt = false;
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
                else
                {
                    d.Normalize(); float k = Mathf.Min(0.44f * size.x / Mathf.Max(0.01f, Mathf.Abs(d.x)), 0.42f * size.y / Mathf.Max(0.01f, Mathf.Abs(d.y))); pos = d * k;
                    if (!busyBuilt)
                    {
                        busyBuilt = true; BusyFor(size, LiveUp(), arrowBusy);
                        if (bossRoot.gameObject.activeInHierarchy) arrowBusy.Add(BossBarRect);
                    }
                    pos = ClearOfHud(pos, size, arrowBusy);
                }
                if (n >= arrows.Count)
                {   // P2 (DP-17): the ring gets a pointer, so an edge mark reads as "a threat that way", not a stray dotted ring
                    var ar = Img(arrowsRoot, "Arrow", ringPlain, PInk.Orange, Vector2.zero, new Vector2(46, 46), new Vector2(0.5f, 0.5f));
                    var pt = Img(ar.rectTransform, "Pointer", Ui.HlUi.Down, PInk.Orange, Vector2.zero, new Vector2(22, 16), new Vector2(0.5f, 0.5f));
                    pt.gameObject.AddComponent<Outline>().effectColor = PInk.Ink0;
                    arrows.Add(ar);
                }
                var a = arrows[n++];
                a.gameObject.SetActive(true);
                a.rectTransform.anchoredPosition = pos;
                a.color = e.Marked ? PInk.Orange : PInk.Pink;
                {
                    var pt = (RectTransform)a.rectTransform.GetChild(0); bool off = !on;
                    if (pt.gameObject.activeSelf != off) pt.gameObject.SetActive(off);
                    if (off) { float ang = Mathf.Atan2(pos.y, pos.x); pt.anchoredPosition = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 30f; pt.localRotation = Quaternion.Euler(0f, 0f, ang * Mathf.Rad2Deg + 90f); pt.GetComponent<Image>().color = a.color; }
                }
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
    // OPENS; the boss up KILL THE JUGGERNAUT / THEN HOLD THE ZONE; the charge HOLD THE ZONE · n% / k/m IN ZONE; at 100% UPLINK READY / EXTRACT ▸ ENTER.
    public static class ExtractHud
    {
        /// QA 2026-12-06 (U1): the Uplink arrow's highest point, a share of the canvas height above the centre, so it stays under the objective strip (top 110 px of 1080).
        public const float ArrowTop = 0.33f;
        public const string HoldText = "HACK THE UPLINK", HoldPrompt = "HOLD E", LockedPrompt = "LOCKED IN", PausedText = "PAUSED · NOBODY IN THE ZONE", StillText = "STILL · DRAINS x2";
        public const string GetTo = "GET TO THE " + Ui.PlayerWords.UplinkCaps, ZoneOpens = "THE ZONE OPENS", DropBoss = "KILL THE " + Ui.PlayerWords.Juggernaut, DropWarden = "KILL THE " + Ui.PlayerWords.Warden,   // S4 review M3: one word for the boss action, KILL (D211)
            DropElite = "KILL THE ELITE", HoldZone = "HOLD THE ZONE", Ready = Ui.PlayerWords.UplinkCaps + " READY",
            ExtractEnter = "EXTRACT ▸ ENTER", Ahead = "▲ ";
        /// GDD-D265: the quiet Uplink ending. The boss down, HOLD E TO EXTRACT at the terminal (EXTRACT AT THE UPLINK away from it), then EXTRACTING n.
        public const string ExtractHoldText = "HOLD E TO EXTRACT", ExtractAt = "EXTRACT AT THE " + Ui.PlayerWords.UplinkCaps, Extracting = "EXTRACTING ";
        /// GDD-D265: EXTRACTING and the whole seconds left of the shared countdown (5, 4 ... 1).
        public static string ExtractingText(Raid r) => Extracting + Mathf.Max(1, Mathf.CeilToInt(r.ExtractLingerLeft - 1e-3f));
        /// GDD-D112 (main): the zone charges alongside the boss and holds at 100% until it dies; the beat then says so.
        /// NC-1 (narrative check, UI S4): the charged beat names what to drop ("IT" read as the Uplink). The GDD Charge line still says
        /// CHARGED · KILL THE BOSS; its text waits on kr0.
        public const string ChargedText = Ui.PlayerWords.UplinkCharged + " · " + DropBoss, ChargedElite = Ui.PlayerWords.UplinkCharged + " · " + DropElite,
            ChargedWarden = Ui.PlayerWords.UplinkCharged + " · " + DropWarden;
        /// The charged line for this raid's boss (WARDEN or JUGGERNAUT).
        public static string ChargedFor(Raid r) => BossKindOf(r) == BossKind.Warden ? ChargedWarden : ChargedText;

        /// The boss this beat names: the live boss's own kind, else the one the wave's table holds (release pass: the Warden read JUGGERNAUT).
        public static BossKind BossKindOf(Raid r)
        {
            foreach (var e in r.Enemies) if (e.Alive && e.Kind == EnemyKind.Boss) return e.Boss;
            return WaveTable.BossOf(r.Rules, r.Responses ? r.Rules.Waves.Length : r.Wave, r.LevelNo, out var k) ? k : BossKind.Juggernaut;   // GDD-D228: an Uplink raid's boss is its last row's
        }
        /// KILL THE JUGGERNAUT or KILL THE WARDEN, by the boss's kind (no allocation: both are constants).
        public static string DropBossFor(Raid r) => BossKindOf(r) == BossKind.Warden ? DropWarden : DropBoss;

        /// The beat goes to the top line (the wave line's place) while the boss is up, so the boss bar keeps its home under it.
        public static bool OnTop(Raid r) => r.Phase == ExtractPhase.Boss && !r.Choosing;

        /// The boss beat: KILL THE JUGGERNAUT while a boss is up (or still on its way), KILL THE ELITE when wave 5's charge waits on an Elite alone.
        public static string BossStrip(Raid r)
        {
            foreach (var e in r.Enemies) if (e.Alive && e.Kind == EnemyKind.Boss) return e.Boss == BossKind.Warden ? DropWarden : DropBoss;
            return r.ChargeBossId != 0 ? DropElite : DropBossFor(r);
        }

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
        /// GDD-D167: Uplink relays lock the terminal (in the approach, until min(placed, 2) are spliced): the strip names the relays
        /// (RelayFeel.Objective, NEXT RELAY n M), the edge arrow and the hold ring stay off, so nothing points at a terminal that refuses.
        public static bool Locked(Raid r) => r.RelaysShown;   // GF-1 (kr0 2026-11-23): the relays from wave 1's clear, not only the approach
        /// Whole metres in plan to the relay the guide points at (the sim's trail goal), -1 none.
        public static int NextRelayMetres(Raid r, Mech m) { int i = Feel.RelayFeel.NextRelay(r, m.X, m.Z); return i >= 0 ? Feel.RelayFeel.Metres(r.Relays[i], m.X, m.Z) : -1; }

        public static long Key(Raid r, Mech m)
        {
            bool approach = r.Phase == ExtractPhase.Approach, charge = r.Charging, locked = Locked(r);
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
            k = k * 2 + (locked ? 1 : 0);
            k = k * 8 + (r.Phase == ExtractPhase.Secure ? Mathf.Min(7, Mathf.CeilToInt(r.ExtractLingerLeft - 1e-3f)) : 0);   // GDD-D265: the countdown's second
            k = k * 4 + (locked ? Mathf.Min(3, r.RelaysSpliced) : 0);
            k = k * 100000 + (locked ? Mathf.Clamp(NextRelayMetres(r, m) + 1, 0, 99999) : approach || r.ExtractArmed ? Mathf.Clamp(WholeMetres(r, m), 0, 99999) : 0);   // GDD-D265: the metres to the terminal in Secure too
            return k;
        }

        /// The charge as a whole percent, rounded down so 100 shows only when it is full.
        public static int Percent(float charge) => Mathf.Clamp(Mathf.FloorToInt(charge * 100f + 1e-3f), 0, 100);

        public static bool Paused(Raid r) => r.Charging && !r.ChargedHold && r.InsideCount() == 0;

        /// The strip's beat: GET TO THE UPLINK while it waits, HOLD E · HACK IT in its reach (GDD-D103), the boss beat while the boss is up, the
        /// charge while it runs, UPLINK READY at 100%; null when it has nothing to say (the waves).
        public static string Strip(Raid r, Mech m)
        {
            if (r.Choosing) return r.Spec != null && r.Spec.Kind == RaidKind.Liberation ? Ui.ObjectiveStrip.Liberated : Ready;   // P2 (DP-13): LIBERATED never reads UPLINK READY
            switch (r.Phase)
            {
                case ExtractPhase.Approach: return Locked(r) ? Feel.RelayFeel.Objective(r.RelaysSpliced, r.RelaysRequired) : !m.Dead && r.InReach(m) ? HoldText : GetTo;
                case ExtractPhase.Boss: return null;   // kr0 2026-12-02: the boss fight has no strip words, only the name banner and Spooky J's one line
                case ExtractPhase.Charge:
                    {
                        if (r.ChargedHold) return ChargedFor(r);   // GDD-D112: full, but the boss lives
                        int inside = r.InsideCount();
                        return inside == 0 ? PausedText : HoldZone + " · " + Percent(r.Charge) + "%";
                    }
                case ExtractPhase.Secure: return r.ExtractLingerAt >= 0 ? ExtractingText(r) : !m.Dead && r.InReach(m) ? ExtractHoldText : ExtractAt;   // GDD-D265
                default: return Locked(r) ? Feel.RelayFeel.Objective(r.RelaysSpliced, r.RelaysRequired) : null;   // GF-1: the relays during the waves from wave 1's clear
            }
        }

        /// The sub line under the beat: how far (▲ n M), THE ZONE OPENS in reach, THEN HOLD THE ZONE under the boss, who is in the zone during the
        /// charge (when some living mechs are out: who is out and how fast it fills; it is slower, not broken), EXTRACT ▸ ENTER at 100%.
        public static string Sub(Raid r, Mech m)
        {
            if (r.Choosing) return ExtractEnter;
            switch (r.Phase)
            {
                case ExtractPhase.Approach:
                    if (Locked(r)) return null;   // F4 feedback: distance is already on the relay marker; skip redundant NEXT RELAY sub-line
                    return !m.Dead && r.InReach(m) ? ZoneOpens : Ahead + WholeMetres(r, m) + " M";
                case ExtractPhase.Boss: return null;
                case ExtractPhase.Charge:
                    {
                        int living = Living(r), inside = r.InsideCount();
                        if (inside == 0) return null;
                        if (inside >= living) return inside + "/" + living + " IN ZONE";
                        string speed = inside * 2 == living ? "HALF SPEED" : $"{Mathf.RoundToInt(100f * inside / living)}% SPEED";
                        if (!m.Dead && !r.InZone(m)) return "YOU ARE OUTSIDE · " + speed;
                        return (living - inside == 1 ? "PARTNER OUTSIDE · " : $"{living - inside} OUTSIDE · ") + speed;
                    }
                case ExtractPhase.Secure: return r.ExtractLingerAt >= 0 || m.Dead || r.InReach(m) ? null : Ahead + WholeMetres(r, m) + " M";   // GDD-D265: how far to the terminal
                default: return null;   // F4 feedback: no redundant NEXT RELAY sub-line during locked waves
            }
        }

        /// The hold ring and the prompt: before the activation, while the local mech's hold would take the terminal (GDD-D103, D207: Raid.HoldPick, the
        /// same arbitration as the hold, E held or not).
        /// QA U2 (2026-12-06): a hold prompt sits on the thing it works (the terminal's console, a relay's splice box), not at the reticle: its
        /// viewport point as a canvas position from the centre, clamped on screen (PromptEdgeX either side, PromptLow under the centre, PromptHigh
        /// over it so the words over the ring stay under the objective strip). Behind the camera: the centre, where it used to be.
        public const float PromptEdgeX = 0.42f, PromptLow = 0.30f, PromptHigh = 0.22f;
        public static Vector2 PromptAt(Vector3 viewport, Vector2 canvas)
        {
            if (viewport.z <= 0f) return Vector2.zero;
            return new Vector2(Mathf.Clamp((viewport.x - 0.5f) * canvas.x, -canvas.x * PromptEdgeX, canvas.x * PromptEdgeX),
                               Mathf.Clamp((viewport.y - 0.5f) * canvas.y, -canvas.y * PromptLow, canvas.y * PromptHigh));
        }
        /// The hold prompt's footprint round its anchor (the 190 px ring and the HOLD E line 128 px over it), canvas units, for the keep-out.
        public static readonly Rect PromptFoot = new Rect(-160f, -95f, 320f, 95f + 128f + 28f);
        /// The Uplink marker's footprint round its anchor (the 64 px beacon and its metres 50 px under it).
        public static readonly Rect MarkerFoot = new Rect(-80f, -50f - 15f, 160f, 50f + 15f + 32f);

        public static bool HoldShown(Raid r, Mech m) => (r.Phase == ExtractPhase.Approach || r.ExtractArmed) && !m.Dead && !r.RelaysLocked && r.HoldPick(m.Idx, out _) == Raid.HoldTerminal;   // GDD-D265: and the extract hold

        /// The prompt over the hold ring: HOLD E (never PRESS: the terminal wants a 2 s hold), LOCKED IN for the lock-in flash.
        public static string HoldLabel(bool locked) => locked ? LockedPrompt : HoldPrompt;

        /// The hold ring's fill: the mech's own ActivateT over the hold, carried on by the render time while it is held.
        public static float HoldFill(Mech m, RulesProfile rules, float renderSeconds) =>
            m.ActivateT <= 0 ? 0f : Mathf.Clamp01((m.ActivateT + renderSeconds) / Mathf.Max(0.01f, rules.ActivateHold));
        /// GDD-D265: the extract hold's fill (ExtractHold seconds, not the hack's).
        public static float ExtractFill(Mech m, float renderSeconds) => m.ActivateT <= 0 ? 0f : Mathf.Clamp01((m.ActivateT + renderSeconds) / HlTune.ExtractHold);

        /// GDD-D207 (2, 4): the live fill while this mech holds, else the terminal's kept progress as a part ring (Raid.TerminalHold).
        public static float HoldFill(Mech m, Raid r, float renderSeconds) =>
            r.Phase == ExtractPhase.Secure ? (m.ActivateT > 0 ? ExtractFill(m, renderSeconds) : r.ExtractHoldFill)   // GDD-D265
            : m.ActivateT > 0 ? HoldFill(m, r.Rules, renderSeconds) : r.Phase == ExtractPhase.Approach ? r.TerminalHold : 0f;

        /// The edge arrow points at the terminal while it waits (until the mech is in its reach), and back to the zone during the charge for a mech outside.
        public static bool ArrowShown(Raid r, Mech m) => !m.Dead && (r.Phase == ExtractPhase.Approach || r.ExtractArmed ? !r.InReach(m) && !r.RelaysLocked : (r.Charging || r.Phase == ExtractPhase.Boss || r.Phase == ExtractPhase.Charge) && !r.InZone(m));   // GDD-D265: back to the terminal for the extract hold   // QA 2026-12-02: the boss phase before it lands points at the zone too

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
        /// <summary>kr0 report a418c332: "Elite walker inbound" says a new Elite is landing. Never during an Uplink boss fight (GDD-D255, D261: nothing
        /// joins it, the fight shows only the boss), and never for an Elite already on the field that is only dropped in again (the unstuck
        /// redeploy re-sends its EnemySpawn). firstLanding: the first EnemySpawn this raid for that enemy id.</summary>
        public static bool EliteInboundDue(bool bossFight, bool firstLanding) => !bossFight && firstLanding;

        public static int Left(Raid r)
        {
            if (r.KillWave) return r.KillsLeft;   // GDD-D171: kills still needed, any mob
            int n = r.Unlanded; foreach (var e in r.Enemies) if (Raid.isWaveUnit(e)) n++; return n;
        }

        /// The waves the line counts: 1 to 4 (the fifth is the boss's: the beats and the banner say it).
        public static int Counted(RulesProfile rules) => Mathf.Max(1, rules.Waves.Length - 1);

        /// kr0 2026-11-18: once the last counted wave (wave 4) is done, no wave counter and no remaining count from then on: the Uplink phase
        /// owns the top. Done = the point is lit (any phase past Waves), or nothing of wave 4 is left (its clear tick: no "WAVE 4/4 · 0 LEFT").
        public static bool FinalWaveDone(Raid r, int left) =>
            r.Wave >= Counted(r.Rules) && (r.Phase != ExtractPhase.Waves || (left <= 0 && r.Unlanded == 0));

        /// WAVE n/4 · k LEFT in waves 1 to 4, GET READY before the first; null from the point lighting on (no "Final wave", no "WAVE 5/5").
        public static string WaveLine(Raid r) => WaveLine(r, Left(r));
        public static string WaveLine(Raid r, int left)
        {
            if (r.Done || r.Choosing || r.State != RaidState.Playing || r.Phase != ExtractPhase.Waves) return null;
            if (r.Responses) return r.UplinkStage <= 0 ? "GET READY" : null;   // GDD-D228: an Uplink raid counts no wave
            int n = Counted(r.Rules);
            if (r.Wave <= 0) return "GET READY";
            if (r.Wave > n || FinalWaveDone(r, left)) return null;
            return "WAVE " + r.Wave + "/" + n + " · " + left + " LEFT";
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

        static readonly string[] nums = new string[1000];
        /// A whole number as text, built once and kept (the bars' numbers, the scrap): no string per frame.
        public static string Num(int n) => n >= 0 && n < nums.Length ? nums[n] ??= n.ToString() : n.ToString();
        /// A cast-list row's words: the name in paper, the cost in crew cyan (canon hud-v1 "BLACKOUT 40").
        public static string CastWords(string name, float cost) => $"{name} <color=#44e0ff>{Mathf.RoundToInt(cost)}</color>";
        /// A row under its cost reads dim.
        public const float Dim = 0.45f;

        /// The pilot tag over the vitals: none in solo, P1 or P2 in co-op.
        public static string PilotTag(int slot, bool coop) => coop ? "P" + (slot + 1) : null;

        /// A Bandwidth tick lights exactly when the meter covers the power's cost.
        public static bool TickLit(float bandwidth, float cost) => bandwidth + 1e-4f >= cost;
        /// Where a cost sits along a bar of this width (the fill's 4 px inset on each side).
        public static float TickX(float cost, float width) => 4f + Mathf.Clamp01(cost / HlTune.BandwidthMax) * (width - 8f);
        /// The gap under which a mark's key moves to its left: the ▼ (14) plus the key (about 14) and a little air.
        public const float KeyGap = 36f;
        /// True when mark self's key goes on its left: another open mark sits to its right within KeyGap (ties: the lower slot keeps the right).
        public static bool KeyOnLeft(int self, float[] xs, bool[] open)
        {
            for (int j = 0; j < xs.Length; j++)
            {
                if (j == self || !open[j]) continue;
                float d = xs[j] - xs[self];
                if (d > 0f && d < KeyGap || d == 0f && j > self) return true;
            }
            return false;
        }

        /// A key cap's fill: pink when ready, cyan while it charges; both see-through so the key reads over it.
        public static Color CapFill(bool ready) { var c = ready ? PInk.Pink : PInk.Cyan; c.a = 0.55f; return c; }
    }

    // A HUD card over the threat ahead fades (release pass 2026-11-18): pure numbers, the tests read them.
    /// U3: heat on the reticle. Pure view maths so the tests can read it: the arc's span, its fill, its colour and its alpha.
    public static class ReticleHeat
    {
        public const float Span = 120f, WarnAt = 0.6f, BlinkHz = 2.5f;   // WarnAt is where the vitals bar starts to warm too (HudText.HeatColour)
        /// 0..1 of the arc: the heat, or full in the lockout (heat is 0 then, so the lock reads as a locked, full ring).
        public static float Fill(float heat01, bool locked) => locked ? 1f : Mathf.Clamp01(heat01);
        public static bool Warn(float heat01, bool locked) => locked || heat01 >= WarnAt;
        /// Crew cyan while cool, warming to the bar's orange from WarnAt to the lock; orange in the lockout.
        public static Color Colour(float heat01, bool locked) => locked ? PInk.Orange : Color.Lerp(PInk.Cyan, PInk.Orange, Mathf.InverseLerp(WarnAt, 1f, heat01));
        /// Solid unless locked; the lockout blinks slowly (never above 3 Hz), and with reduced effects it stays solid.
        public const float CountdownS = 3f;
        /// GDD-D189: solid while an Overclock has more than CountdownS left, then a blink (solid with reduced effects, the arc is still pink).
        public static float OverclockAlpha(float left, float t, bool reduced) => reduced || left > CountdownS ? 1f : 0.35f + 0.65f * (0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * BlinkHz * t));
        public static float Alpha(bool locked, float t, bool reduced) => !locked || reduced ? 1f : 0.45f + 0.55f * (0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * BlinkHz * t));
    }

    public static class HudCover
    {
        public const float Faded = 0.35f, Margin = 48f, Rate = 4f;   // alpha while covering; canvas px round the card; alpha per second
        /// True when an enemy's centre on the canvas (bottom-left origin) is under the card, or within Margin of it.
        public static bool Covers(Rect card, Vector2 pt) => pt.x >= card.xMin - Margin && pt.x <= card.xMax + Margin && pt.y >= card.yMin - Margin && pt.y <= card.yMax + Margin;
        /// The card's alpha one frame on: toward Faded while it covers a threat, back to 1 when clear.
        public static float Step(float alpha, bool covering, float dt) => Mathf.MoveTowards(alpha, covering ? Faded : 1f, Rate * Mathf.Max(0f, dt));
        /// QA F9 (2026-12-06): the objective strip only dims to StripFaded over a threat; at Faded it read as a ghost (a bug), and the line is the one thing to read.
        public const float StripFaded = 0.7f;
        public static float Step(float alpha, bool covering, float dt, float faded) => Mathf.MoveTowards(alpha, covering ? faded : 1f, Rate * Mathf.Max(0f, dt));
    }

    // The boss banner (canon uplink-boss-banner-v1, lettered JUGGERNAUT, kr0 2026-11-16): once per boss as it lands, Seconds long; then the bar.
    public static class BossBanner
    {
        public const string Word = Ui.PlayerWords.Juggernaut;
        /// The banner's word for the boss with this id: its own kind's name (WARDEN or JUGGERNAUT).
        public static string WordFor(Raid r, int id)
        {
            foreach (var e in r.Enemies) if (e.Id == id && e.Kind == EnemyKind.Boss) return Ui.PlayerWords.BossName(e.Boss);
            return Word;
        }
        public const float Seconds = 1.5f, FadeIn = 0.15f, FadeOut = 0.3f;
        /// kr0 report 315d3307: the Krew card stays quiet while the banner is up and this long after it (the boss's landing is its own moment).
        public const float CommsQuietAfter = 1.5f;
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

    // P2 (DP-2; GDD Feel "Low armour": below 35% armour the bar turns red and a dark red vignette creeps in from the edges). The plan said
    // under 30%; the GDD's 35% holds. A pulse paced like a heartbeat, quicker as the armour drops; reduced effects: a steady edge. Pure.
    public static class LowArmour
    {
        public const float Share = 0.35f;
        public const float HzHigh = 1.0f, HzLow = 1.8f;               // the beat at Share, and near zero armour
        public const float EdgeLo = 0.4f, EdgeHi = 0.85f, EdgeCalm = 0.6f, CreepIn = 0.6f;
        public const float HeartVolume = 0.45f;
        public static readonly Color EdgeColour = new Color(0.62f, 0.03f, 0.08f, 1f);   // dark State red
        public static readonly Color BarColour = Feel.HlPalette.GovGlow;

        /// The local mech is low: playing, alive, under Share of its armour.
        public static bool Low(Raid r, Mech m) => r != null && m != null && r.State == RaidState.Playing && !m.Dead && m.MaxArmor > 0f && m.Armor < Share * m.MaxArmor;

        /// The heartbeat's pace for an armour share: HzHigh at Share, HzLow at 0.
        public static float Hz(float share) => Mathf.Lerp(HzLow, HzHigh, Mathf.Clamp01(share / Share));

        /// The edge's alpha t seconds into the low state: it creeps in over CreepIn, then pulses with the heartbeat (a quick swell, a slow fall);
        /// reduced effects: the steady EdgeCalm.
        public static float EdgeAlpha(float t, float share, bool reduced)
        {
            float creep = Mathf.Clamp01(t / CreepIn);
            if (reduced) return EdgeCalm * creep;
            float ph = (t * Hz(share)) % 1f;
            float beat = ph < 0.15f ? ph / 0.15f : 1f - (ph - 0.15f) / 0.85f;
            return Mathf.Lerp(EdgeLo, EdgeHi, beat) * creep;
        }

        static Sprite edge;
        /// A soft frame: clear in the middle, dense toward the edges (a 64 x 36 alpha ramp, built once).
        public static Sprite EdgeSprite()
        {
            if (edge != null) return edge;
            const int w = 64, h = 36;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "low armour edge" };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = Mathf.Abs((x + 0.5f) / w * 2f - 1f), v = Mathf.Abs((y + 0.5f) / h * 2f - 1f);
                    float d = Mathf.Max(u, v * 0.92f), a = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((d - 0.55f) / 0.45f));
                    px[y * w + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            tex.SetPixels32(px); tex.Apply(false, true);
            return edge = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
        }
    }
}
