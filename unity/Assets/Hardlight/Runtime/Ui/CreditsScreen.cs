using System.Collections.Generic;
using Metr0niks.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using PInk = Hardlight.InkKit.Ink;

namespace Hardlight.Runtime.Ui
{
    // The first Undercity take's credits (GDD-D223, kr0 2026-11-30: "After district 1 is complete, show short credits, prompt user to continue
    // with unfinished content. Invite them to submit feedback with ? key."). After the report of the first solo, own-step extract that takes
    // op 1 (not a Sweep, not co-op) the city map opens with this over it: a short roll (about 20 s; kr0 report 7f3a5738: it cannot be skipped, on a solid dark ground), then
    // one card: UNDERCITY TAKEN, a line that the next districts are still being built, CONTINUE (the city map with the Foundry Belt selected)
    // and FEEDBACK (the in-game form); "Press ? to tell us what you think" (the ? key opens the feedback modal through FeedbackHotkey, as everywhere).
    // Transient: nothing is saved, so a quit on the report misses it. View and flow only; HlGame.Ops arms it and rolls it (2 lines).
    public sealed class CreditsScreen : MonoBehaviour
    {
        /// The roll's length, and the order of its canvas: over the city map (30), under Settings and its feedback form (45) and transmissions (90).
        public const float RollTime = 40f;   // kr0 2026-12-07: the roll grew to the website's list; 40 s keeps the old scroll speed
        public const int Order = 40;
        /// kr0 report e698ea92 (2026-12-07): a click speeds the roll up (still never skipped): a mouse button, Space or Enter held runs it
        /// SpeedUp times as fast, and a click keeps it fast for FastHold seconds after the press, so tapping keeps it fast too.
        public const float SpeedUp = 4f, FastHold = 0.6f;
        public const string SpeedPrompt = "CLICK OR HOLD TO SPEED UP";
        /// The roll's rate: SpeedUp while held or just clicked, else 1.
        public static float Rate(bool held, float sinceClick) => held || sinceClick < FastHold ? SpeedUp : 1f;
        public const string TakenHead = "UNDERCITY TAKEN";
        public const string StillBuilding = "The Krew's network is live in the Undercity. The next districts are still being built: the Foundry Belt is open now, more is coming.";
        public const string FeedbackAsk = "Press ? to tell us what you think";
        public const string ContinueWord = "CONTINUE", FeedbackWord = "FEEDBACK";
        public const string ContinuePrompt = "PRESS ENTER TO CONTINUE";
        /// The ground behind the roll and the card: solid dark, so the map never shows through (kr0 report 7f3a5738).
        public static readonly Color Ground = new Color(0.03f, 0.03f, 0.05f, 1f);

        /// The credit lines, top to bottom. kr0 2026-12-07: "make in game credits match the website": the same people, roles, packs, fonts and
        /// notes as the landing credits page (`landing/build_about.py`, section 09 credits); change both together. A line starting with "#" is a head.
        /// kr0 and Metr0niks carry the pink 0 (Brand).
        public static readonly string[] Lines =
        {
            "#" + Brand.WordmarkCaps,
            "HARDLIGHT RAID",
            "",
            "#CONCEPT AND PRODUCTION",
            "kr" + Brand.PinkZero,
            "",
            "#PLAY TESTING, SPANISH LANGUAGE REGIONALIZATION",
            "mushislove",
            "",
            "#MUSIC AND SFX, INCLUDING FINDER KEEPS",
            "My Love Mhz",
            "",
            "#3D MODELING AND ANIMATION",
            "Stumoya",          // the Juggernaut (Robot V5) model; kr0 2026-12-06: its licence asks for this credit
            "",
            "#LENT THEIR LIKENESS OR PSEUDONYM",
            "Dz33",
            "Y-hat",
            "Spooky Johnson",
            "",
            "#UNITY ASSETS",
            "FRAME Project, LPSF",
            "Neon City Bundle and Neon Ads, Daelonik Artworks",
            "Flat Kit: Toon Shading and Water, Dustyroom",
            "CircuitForms Mech_00, jimmys7777",
            "ProtoFactor mechs, ProtoFactor",
            "",
            "#FONTS",
            "Bangers, Vernon Adams",
            "Patrick Hand SC",
            "",
            "#ART",
            "Made with AI image tools",
            "Picked and approved by kr" + Brand.PinkZero,
            "Made with Unity",
            "",
            "#AI ASSISTANCE",
            "Music, sound effects and Unity development",
            "",
            "#THANK YOU FOR PLAYING",
        };

        // ---- when it rolls (static rules, so tests read them without a scene)

        /// Due after this extract: op 1 was not taken before it and is taken after it, on the pilot's own step, solo, not a Sweep.
        public static bool DueAfter(int opId, bool takenBefore, bool takenAfter, bool ownStep, bool coop, bool sweep) =>
            opId == Ops.FirstLight && !takenBefore && takenAfter && ownStep && !coop && !sweep;

        static HlGame armedFor; static bool armedTakenBefore;
        /// HlGame.Ops, at an op extract before the campaign moves: remembers whether this raid can turn op 1 done for this pilot.
        public static void Arm(HlGame g, Campaign c, OpStamp s, bool coop)
        {
            armedFor = null;
            if (g == null || c == null || c.Progress == null) return;
            bool before = c.Progress.IsDone(Ops.FirstLight);
            if (!DueAfter(s.OpId, before, true, OpFlow.OwnStep(c, s), coop, c.Progress.Sweep)) return;
            armedFor = g; armedTakenBefore = before;
        }

        /// HlGame.Ops, after the report: true once (the arm is spent) when the armed extract did take op 1.
        public static bool TakeDue(HlGame g)
        {
            if (g == null || !ReferenceEquals(armedFor, g)) return false;
            armedFor = null;
            var p = g.Campaign != null ? g.Campaign.Progress : null;
            return p != null && !armedTakenBefore && p.IsDone(Ops.FirstLight);
        }

        /// True while the roll or its card is up on this game (HlGame's menu Esc then skips it instead of leaving the city map).
        public static bool Up(HlGame g)
        {
            if (g == null) return false;
            var s = g.GetComponentInChildren<CreditsScreen>(true);
            return s != null && (s.gameObject.activeSelf || s.closedFrame == Time.frameCount);   // the Esc that closed it is not the map's
        }

        /// Shows the roll over the city map (built once per game, then reused).
        public static CreditsScreen Roll(HlGame g)
        {
            var s = g != null ? g.GetComponentInChildren<CreditsScreen>(true) : null;
            if (s == null) s = Create(g);
            s.Begin();
            return s;
        }

        // ---- the screen

        HlGame game;
        RectTransform scroll, card; float t, sinceClick = 99f; bool onCard; int closedFrame = -1, focusAt = -1;
        GameObject speedHint;
        Button skipCatcher;
        public bool OnCard => onCard;
        public RectTransform Card => card;
        public RectTransform Scroll => scroll;
        public Button ContinueButton { get; private set; }
        public Button FeedbackButton { get; private set; }
        public float Elapsed => t;

        public static CreditsScreen Create(HlGame g)
        {
            var c = HlUi.Canvas("HlCredits", Order); if (g != null) c.transform.SetParent(g.transform, false);
            var s = c.gameObject.AddComponent<CreditsScreen>(); s.game = g; s.Build();
            c.gameObject.SetActive(false);
            return s;
        }

        public const float LineStep = 64f, HeadSize = 30, NameSize = 44;
        /// The roll's height in canvas px (every line), and how far it travels: from under the screen's foot to above its top.
        public static float RollHeight => Lines.Length * LineStep;
        public static float RollTravel => 1080f + RollHeight;

        void Build()
        {
            var root = HlUi.Node(transform, "Credits");
            var dim = HlUi.Img(root, "Dim", null, Ground, Vector2.zero, new Vector2(4000, 3000), new Vector2(0.5f, 0.5f));
            dim.raycastTarget = true;   // the map under it takes no clicks while the credits are up
            // the dim holds the keyboard focus during the roll, so Enter or Space never submits the city map's START under it; a click speeds the roll up, never skips it (report e698ea92)
            skipCatcher = dim.gameObject.AddComponent<Button>(); skipCatcher.transition = Selectable.Transition.None;
            var nav = skipCatcher.navigation; nav.mode = Navigation.Mode.None; skipCatcher.navigation = nav;
            var view = HlUi.Img(root, "View", null, new Color(0, 0, 0, 0), Vector2.zero, new Vector2(1200, 1080), new Vector2(0.5f, 0.5f));
            view.gameObject.AddComponent<RectMask2D>(); view.raycastTarget = false;
            scroll = HlUi.Node(view.rectTransform, "Roll");
            scroll.anchorMin = scroll.anchorMax = scroll.pivot = new Vector2(0.5f, 0.5f); scroll.sizeDelta = new Vector2(1200, RollHeight);
            for (int i = 0; i < Lines.Length; i++)
            {
                string l = Lines[i]; if (l.Length == 0) continue;
                bool head = l[0] == '#'; string words = head ? l.Substring(1) : l;
                var tx = HlUi.Label(scroll, "", head ? (int)HeadSize : (int)NameSize, head ? CityMapScreen.Amber : CityMapScreen.Cream,
                    new Vector2(0, RollHeight / 2 - LineStep / 2 - i * LineStep), new Vector2(1100, LineStep), TextAnchor.MiddleCenter, true, head ? 1f : 2f);
                tx.supportRichText = true; tx.horizontalOverflow = HorizontalWrapMode.Overflow;
                Brand.Style(tx, words);   // the slash on a pink 0 (none on a plain line)
            }
            speedHint = HlUi.Label(root, SpeedPrompt, 22, CityMapScreen.Dim, new Vector2(0, -505), new Vector2(900, 34), TextAnchor.MiddleCenter, true, 1f).gameObject;
            speedHint.name = "SpeedHint"; speedHint.GetComponent<Graphic>().raycastTarget = false;

            // the card: UNDERCITY TAKEN, the still-being-built line, CONTINUE and FEEDBACK, the ? ask
            card = HlUi.Img(root, "Card", HlUi.Panel, CityMapScreen.Teal, Vector2.zero, new Vector2(820, 520), new Vector2(0.5f, 0.5f)).rectTransform;
            HlUi.Img(card, "Edge", HlUi.Border, PInk.Pink, Vector2.zero, new Vector2(820, 520), new Vector2(0.5f, 0.5f)).raycastTarget = false;
            HlUi.Label(card, TakenHead, 64, CityMapScreen.Cream, new Vector2(0, 186), new Vector2(760, 80), TextAnchor.MiddleCenter, true, 2.5f).name = "Head";
            HlUi.Label(card, StillBuilding, 26, CityMapScreen.Dim, new Vector2(0, 76), new Vector2(720, 110), TextAnchor.MiddleCenter).name = "Line";
            ContinueButton = HlUi.Button(card, ContinueWord, new Vector2(-170, -60), new Vector2(300, 84), PInk.Pink, PressContinue, 44);
            FeedbackButton = HlUi.Button(card, FeedbackWord, new Vector2(170, -60), new Vector2(300, 84), HlUi.Dark, PressFeedback, 40);   // white words on the dark key (paper read white on cream)
            HlUi.Label(card, FeedbackAsk, 28, CityMapScreen.Amber, new Vector2(0, -170), new Vector2(720, 40), TextAnchor.MiddleCenter, true, 1f).name = "Ask";
            HlUi.Label(card, ContinuePrompt, 30, CityMapScreen.Cream, new Vector2(0, -222), new Vector2(720, 40), TextAnchor.MiddleCenter, true, 2f).name = "Prompt";
            card.gameObject.SetActive(false);
        }

        /// Starts the roll from the top.
        public void Begin()
        {
            t = 0f; sinceClick = 99f; onCard = false;
            gameObject.SetActive(true); speedHint.SetActive(true);
            card.gameObject.SetActive(false); scroll.gameObject.SetActive(true);
            Place(0f);
            var es = UnityEngine.EventSystems.EventSystem.current; if (es != null) es.SetSelectedGameObject(skipCatcher.gameObject);
        }

        /// The roll's centre y at time t: it rises from under the foot to above the top over RollTime.
        public static float RollY(float time) => -540f - RollHeight / 2f + RollTravel * Mathf.Clamp01(time / RollTime);
        void Place(float time) => scroll.anchoredPosition = new Vector2(0, RollY(time));

        /// Moves the roll on by dt seconds of roll time; the card shows at its end (Update, and a seam for tests).
        public void Advance(float dt)
        {
            if (onCard) return;
            t += dt; Place(t);
            if (t >= RollTime) ShowCard();
        }

        /// The roll has ended: the card with the continue prompt (nothing the pilot presses calls this; a seam for tests).
        public void Finish() { if (!onCard) ShowCard(); }

        void ShowCard()
        {
            onCard = true; scroll.gameObject.SetActive(false); card.gameObject.SetActive(true); speedHint.SetActive(false);
            focusAt = Time.frameCount + 1;   // CONTINUE takes the focus next frame, so the Enter that skipped the roll does not also press it
        }

        /// CONTINUE: the card goes and the city map selects the Foundry Belt (op 2), where the campaign goes next.
        public void PressContinue()
        {
            if (!onCard) return;   // the roll cannot be left early
            closedFrame = Time.frameCount; gameObject.SetActive(false);
            var map = game != null ? game.GetComponentInChildren<CityMapScreen>(true) : null;
            if (map != null) map.Select(Ops.FirstLight + 1);
        }

        /// FEEDBACK: the shared feedback modal (FeedbackModal, as F2 opens it); the card stays under it.
        public void PressFeedback() => OpenForm?.Invoke(game);

        /// What FEEDBACK does (a seam for EditMode tests).
        public static System.Action<HlGame> OpenForm = g => Metr0niks.Feedback.FeedbackModal.Begin();

        void Update()
        {
            if ((game != null && game.SettingsOpen) || Metr0niks.Feedback.FeedbackModal.OwnsKeys) return;   // Settings or the feedback modal is up: the keys and their typing belong to it
            if (!onCard)
            {
                var m = Mouse.current; var kb = Keyboard.current;
                bool pressed = m != null && (m.leftButton.wasPressedThisFrame || m.rightButton.wasPressedThisFrame);
                bool held = m != null && (m.leftButton.isPressed || m.rightButton.isPressed) || kb != null && (kb.spaceKey.isPressed || kb.enterKey.isPressed || kb.numpadEnterKey.isPressed);
                sinceClick = pressed ? 0f : sinceClick + Time.unscaledDeltaTime;
                Advance(Time.unscaledDeltaTime * Rate(held, sinceClick));
            }
            else
            {
                if (focusAt > 0 && Time.frameCount >= focusAt) { focusAt = -1; var es = UnityEngine.EventSystems.EventSystem.current; if (es != null) es.SetSelectedGameObject(ContinueButton.gameObject); }
                var k = Keyboard.current;
                if (k != null && (k.escapeKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame) && focusAt < 0) PressContinue();   // Enter or Esc on the card: on to the map (never back to the garage)
            }
        }
    }
}
