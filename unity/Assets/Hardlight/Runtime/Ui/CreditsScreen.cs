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
    // op 1 (not a Sweep, not co-op) the city map opens with this over it: a short roll (about 20 s; Space, Enter or Esc skips to the end), then
    // one card: UNDERCITY TAKEN, a line that the next districts are still being built, CONTINUE (the city map with the Foundry Belt selected)
    // and FEEDBACK (the in-game form); "Press ? to tell us what you think" (the ? key opens the form through FeedbackHotkey, as everywhere).
    // Transient: nothing is saved, so a quit on the report misses it. View and flow only; HlGame.Ops arms it and rolls it (2 lines).
    public sealed class CreditsScreen : MonoBehaviour
    {
        /// The roll's length, and the order of its canvas: over the city map (30), under Settings and its feedback form (45) and transmissions (90).
        public const float RollTime = 20f; public const int Order = 40;
        public const string TakenHead = "UNDERCITY TAKEN";
        public const string StillBuilding = "The Krew's network is live in the Undercity. The next districts are still being built: the Foundry Belt is open now, more is coming.";
        public const string FeedbackAsk = "Press ? to tell us what you think";
        public const string ContinueWord = "CONTINUE", FeedbackWord = "FEEDBACK";
        public const string SkipHint = "SPACE · ENTER · ESC  SKIP";

        /// The credit lines, top to bottom (kr0 2026-11-30: "kr0 / mushislove / my love mhz / dz33 / JJ", then Spooky Johnson and Y-Hat). A line starting with "#" is a head.
        /// kr0 and Metr0niks carry the pink 0 (Brand). No asset-pack line: no licence in the repo asks for one (fonts are OFL with their
        /// licence files shipped beside them; the Downtown kit is CC0).
        public static readonly string[] Lines =
        {
            "#" + Brand.WordmarkCaps,
            "HARDLIGHT RAID",
            "",
            "#A GAME BY",
            "kr" + Brand.PinkZero,
            "",
            "#WITH",
            "mushislove",
            "my love mhz",
            "dz33",
            "JJ",
            "Spooky Johnson",   // q-d1-polish-calls (kr0 2026-11-30): "add "Spooky Johnson" and "Y-Hat" to credits"; the shout font sets them in caps
            "Y-Hat",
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
        RectTransform scroll, card; float t; bool onCard; int closedFrame = -1, focusAt = -1;
        Text skipHint; Button skipCatcher;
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
            var dim = HlUi.Img(root, "Dim", null, new Color(0.04f, 0.04f, 0.06f, 0.94f), Vector2.zero, new Vector2(4000, 3000), new Vector2(0.5f, 0.5f));
            dim.raycastTarget = true;   // the map under it takes no clicks while the credits are up
            // the dim holds the keyboard focus during the roll, so Enter or Space never submits the city map's START under it; a click skips
            skipCatcher = dim.gameObject.AddComponent<Button>(); skipCatcher.transition = Selectable.Transition.None;
            var nav = skipCatcher.navigation; nav.mode = Navigation.Mode.None; skipCatcher.navigation = nav; skipCatcher.onClick.AddListener(Skip);
            var view = HlUi.Img(root, "View", null, new Color(0, 0, 0, 0), Vector2.zero, new Vector2(1200, 1080), new Vector2(0.5f, 0.5f));
            view.gameObject.AddComponent<RectMask2D>(); view.raycastTarget = false;
            scroll = HlUi.Node(view.rectTransform, "Roll");
            scroll.anchorMin = scroll.anchorMax = scroll.pivot = new Vector2(0.5f, 0.5f); scroll.sizeDelta = new Vector2(1200, RollHeight);
            for (int i = 0; i < Lines.Length; i++)
            {
                string l = Lines[i]; if (l.Length == 0) continue;
                bool head = l[0] == '#'; string words = head ? l.Substring(1) : l;
                var tx = HlUi.Label(scroll, "", head ? (int)HeadSize : (int)NameSize, head ? CityMapScreen.Sodium : CityMapScreen.White,
                    new Vector2(0, RollHeight / 2 - LineStep / 2 - i * LineStep), new Vector2(1100, LineStep), TextAnchor.MiddleCenter, true, head ? 1f : 2f);
                tx.supportRichText = true; tx.horizontalOverflow = HorizontalWrapMode.Overflow;
                Brand.Style(tx, words);   // the slash on a pink 0 (none on a plain line)
            }
            skipHint = HlUi.Label(root, SkipHint, 20, CityMapScreen.Grey, new Vector2(0, -500), new Vector2(600, 28), TextAnchor.MiddleCenter, true, 1f);

            // the card: UNDERCITY TAKEN, the still-being-built line, CONTINUE and FEEDBACK, the ? ask
            card = HlUi.Img(root, "Card", HlUi.Panel, CityMapScreen.Gunmetal, Vector2.zero, new Vector2(820, 520), new Vector2(0.5f, 0.5f)).rectTransform;
            HlUi.Img(card, "Edge", HlUi.Border, PInk.Pink, Vector2.zero, new Vector2(820, 520), new Vector2(0.5f, 0.5f)).raycastTarget = false;
            HlUi.Label(card, TakenHead, 64, CityMapScreen.White, new Vector2(0, 186), new Vector2(760, 80), TextAnchor.MiddleCenter, true, 2.5f).name = "Head";
            HlUi.Label(card, StillBuilding, 26, CityMapScreen.Grey, new Vector2(0, 76), new Vector2(720, 110), TextAnchor.MiddleCenter).name = "Line";
            ContinueButton = HlUi.Button(card, ContinueWord, new Vector2(-170, -60), new Vector2(300, 84), PInk.Pink, PressContinue, 44);
            FeedbackButton = HlUi.Button(card, FeedbackWord, new Vector2(170, -60), new Vector2(300, 84), HlUi.Dark, PressFeedback, 40);   // white words on the dark key (paper read white on cream)
            HlUi.Label(card, FeedbackAsk, 28, CityMapScreen.Sodium, new Vector2(0, -170), new Vector2(720, 40), TextAnchor.MiddleCenter, true, 1f).name = "Ask";
            card.gameObject.SetActive(false);
        }

        /// Starts the roll from the top.
        public void Begin()
        {
            t = 0f; onCard = false;
            gameObject.SetActive(true);
            card.gameObject.SetActive(false); scroll.gameObject.SetActive(true); skipHint.gameObject.SetActive(true);
            Place(0f);
            var es = UnityEngine.EventSystems.EventSystem.current; if (es != null) es.SetSelectedGameObject(skipCatcher.gameObject);
        }

        /// The roll's centre y at time t: it rises from under the foot to above the top over RollTime.
        public static float RollY(float time) => -540f - RollHeight / 2f + RollTravel * Mathf.Clamp01(time / RollTime);
        void Place(float time) => scroll.anchoredPosition = new Vector2(0, RollY(time));

        /// Space, Enter or Esc during the roll: straight to the card.
        public void Skip() { if (!onCard) ShowCard(); }

        void ShowCard()
        {
            onCard = true; scroll.gameObject.SetActive(false); skipHint.gameObject.SetActive(false); card.gameObject.SetActive(true);
            focusAt = Time.frameCount + 1;   // CONTINUE takes the focus next frame, so the Enter that skipped the roll does not also press it
        }

        /// CONTINUE: the card goes and the city map selects the Foundry Belt (op 2), where the campaign goes next.
        public void PressContinue()
        {
            closedFrame = Time.frameCount; gameObject.SetActive(false);
            var map = game != null ? game.GetComponentInChildren<CityMapScreen>(true) : null;
            if (map != null) map.Select(Ops.FirstLight + 1);
        }

        /// FEEDBACK: the in-game form (Settings' report page, as its own button opens it); the card stays under it.
        public void PressFeedback() => OpenForm?.Invoke(game);

        /// What FEEDBACK does (a seam for EditMode tests, which have no Settings screen or report panel).
        public static System.Action<HlGame> OpenForm = g =>
        {
            if (g != null) g.SettingsOpen = true;
            var b = Diag.BugReportPanel.Instance; if (b != null) b.Begin();
        };

        void Update()
        {
            if (game != null && game.SettingsOpen) return;   // the form is up: the ? key and its typing belong to it
            if (!onCard)
            {
                t += Time.unscaledDeltaTime; Place(t);
                var k = Keyboard.current;
                bool skip = k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.escapeKey.wasPressedThisFrame);
                if (skip || t >= RollTime) ShowCard();
            }
            else
            {
                if (focusAt > 0 && Time.frameCount >= focusAt) { focusAt = -1; var es = UnityEngine.EventSystems.EventSystem.current; if (es != null) es.SetSelectedGameObject(ContinueButton.gameObject); }
                var k = Keyboard.current;
                if (k != null && k.escapeKey.wasPressedThisFrame) PressContinue();   // Esc on the card: on to the map (never back to the garage)
            }
        }
    }
}
