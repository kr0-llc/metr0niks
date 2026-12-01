using UnityEngine;
using UnityEngine.UI;
using PInk = Hardlight.InkKit.Ink;

namespace Hardlight.Runtime.Ui
{
    // The title as a poster (ASSET-054 r1-a, kr0's keep 2026-11-16): the backdrop full-bleed (TitleBackdrop), the Metr0niks logo
    // bottom-left with its pink zero, one pink CONTINUE · LEVEL N (NEW CLIMB with no campaign), one line of small words
    // NEW CLIMB · CO-OP · SETTINGS · QUIT, and a cream card bottom-right to load a save code. NEW CLIMB and QUIT with a campaign
    // ask once, since the campaign lives only in memory and its save code. A save that fails its check shows why and offers a reset.
    public sealed class TitleScreen : MonoBehaviour
    {
        Button collectionWord, pasteBtn, loadBtn; Text haveCode; bool built;
        HlGame game; Button cont, newWord, coopWord, settingsWord, quitWord, reset, copy; Text error, toast, resumeError; InputField resume;
        RectTransform words; GameObject newDot; CanvasGroup main; Text devTag;
        /// TDD-D50: the small DEV tag on the save code card, shown while the campaign in memory carries the dev mark.
        public Text DevTag => devTag;
        public TitleBackdrop Backdrop { get; } = new TitleBackdrop();
        public HlUi.Confirm Ask { get; private set; }
        System.Action pending;
        public bool Confirming => Ask != null && Ask.Open;
        public Button Primary => cont;
        public Button NewClimbWord => newWord;
        public Button QuitWord => quitWord;
        public Button SettingsWord => settingsWord;
        public InputField ResumeField => resume;
        public GameObject Default => Confirming ? Ask.Buttons[Ask.Buttons.Length - 1].gameObject : cont.gameObject;
        public static string LostLine => Loc.T("tt.lost");

        public static TitleScreen Create(HlGame g)
        {
            var c = HlUi.Canvas("HlTitle", 30); c.transform.SetParent(g.transform, false);
            var s = c.gameObject.AddComponent<TitleScreen>(); s.game = g; s.Build(); return s;
        }

        void Build()
        {
            var top = HlUi.Node(transform, "Title");
            Backdrop.Attach(top);
            Backdrop.Set(TitleBackdrop.Mode.Loop, null, SavedClip);   // the garage loop by default; the rooftop one is the switch (hl.titleLoop = 1)
            // everything but the question sits under one CanvasGroup, switched off while Settings or the question is up, so Tab and the
            // arrows never reach a button behind a modal
            var root = HlUi.Node(top, "Main"); main = root.gameObject.AddComponent<CanvasGroup>();
            // a soft dark wash under the logo corner so the paper letters read on any backdrop
            HlUi.Img(root, "Wash", HlUi.SoftCorner, new Color(0.06f, 0.05f, 0.12f, 0.8f), new Vector2(0, 0), new Vector2(1240, 720), Vector2.zero);   // soft-edged, fading up and right
            Brand.Style(HlUi.Label(root, HlUi.Logo, 170, HlUi.Paper, new Vector2(-500, -110), new Vector2(900, 190), TextAnchor.MiddleLeft, true, 5f));   // the slashed pink 0 (kr0 2026-11-17)
            // kr0 2026-11-20: the game title is Metr0niks; no HARDLIGHT RAID line under the logo
            cont = HlUi.Button(root, Loc.T("tt.continue"), new Vector2(-640, -320), new Vector2(620, 104), PInk.Pink, Primary_, 56);

            // the small words, lined up by a layout so a hidden one leaves no gap
            words = HlUi.Img(root, "Words", null, new Color(0, 0, 0, 0), new Vector2(-950, -420), new Vector2(900, 64), new Vector2(0.5f, 0.5f)).rectTransform;
            words.pivot = new Vector2(0f, 0.5f);
            var row = words.gameObject.AddComponent<HorizontalLayoutGroup>(); row.childAlignment = TextAnchor.MiddleLeft; row.spacing = 10;
            row.childControlWidth = row.childControlHeight = true; row.childForceExpandWidth = row.childForceExpandHeight = false;
            newWord = HlUi.Word(words, Loc.T("tt.newcampaign"), Vector2.zero, () => AskFirst(StartNewClimb), 44);
            newDot = Dot(words);
            coopWord = HlUi.Word(words, Loc.T("tt.coop"), Vector2.zero, () => game.TryOpenLobby(), 44);   // GDD-D249: opens once the onboarding is done
            Dot(words);
            collectionWord = HlUi.Word(words, Loc.T("tt.collection"), Vector2.zero, () => game.ShowCollection(), 44); Dot(words);   // GDD-D140/D140: the posters and the bestiary
            settingsWord = HlUi.Word(words, Loc.T("tt.settings"), Vector2.zero, () => game.SettingsOpen = true, 44);
            Dot(words);
            quitWord = HlUi.Word(words, Loc.T("tt.quit"), Vector2.zero, () => AskFirst(Quit), 44);

            // the save code card (the only save while PersistCampaign is off)
            var card = HlUi.Img(root, "SaveCode", HlUi.Panel, HlUi.Paper, new Vector2(600, -390), new Vector2(640, 220), new Vector2(0.5f, 0.5f)).rectTransform;
            haveCode = HlUi.Label(card, Loc.T("tt.havecode"), 34, HlUi.Ink0, new Vector2(-20, 66), new Vector2(560, 50), TextAnchor.MiddleLeft);
            devTag = HlUi.Label(card, "DEV", 30, PInk.Pink, new Vector2(250, 66), new Vector2(100, 50), TextAnchor.MiddleCenter, true, 1.5f);   // TDD-D50: a dev campaign
            devTag.name = "DevTag"; devTag.gameObject.SetActive(false);
            resume = HlUi.Field(card, Loc.T("tt.pastehere"), new Vector2(-135, -4), new Vector2(310, 70), 30);
            pasteBtn = HlUi.Button(card, Loc.T("tt.paste"), new Vector2(90, -4), new Vector2(130, 66), HlUi.Dark, () => { resume.text = GUIUtility.systemCopyBuffer ?? ""; resumeError.text = ""; }, 30);
            loadBtn = HlUi.Button(card, Loc.T("tt.load"), new Vector2(240, -4), new Vector2(150, 66), PInk.Pink, Load, 30);
            resumeError = HlUi.Label(card, "", 24, PInk.Pink, new Vector2(0, -74), new Vector2(600, 56));

            LocBind.Bind(HlUi.Label(root, Loc.T("pz.f2hint"), 24, HlUi.Paper, new Vector2(0, -500), new Vector2(520, 34), TextAnchor.MiddleCenter, false, 1.5f), "pz.f2hint");   // kr0 2026-12-01 (93f5bd1f): a small F2 reminder
            error = HlUi.Label(root, "", 30, PInk.Pink, new Vector2(0, 400), new Vector2(1400, 60), TextAnchor.MiddleCenter, false, 2f);
            reset = HlUi.Button(root, Loc.T("tt.resetsave"), new Vector2(0, 320), new Vector2(460, 80), PInk.Pink, () => game.ResetBrokenSave(), 36);
            toast = HlUi.Label(root, "", 32, HlUi.Paper, new Vector2(0, 480), new Vector2(1400, 60), TextAnchor.MiddleCenter, false, 2f);

            Ask = HlUi.MakeConfirm(top, LostLine,
                (Loc.T("tt.copycode"), HlUi.Dark, () => CopyCode()),
                (Loc.T("tt.goon"), PInk.Pink, () => Go()),
                (Loc.T("tt.back"), HlUi.Dark, () => CancelAsk()));
            copy = Ask.Buttons[0];
            if (!built) Loc.Follow(this, Relabel);
            built = true;
        }

        // GDD-D192: the words follow the language at once (an open title re-reads them when Settings switches it)
        void OnEnable() { Relabel(); }   // the switch itself reaches it through Loc.Follow (set at build)

        public void Relabel()
        {
            if (!built) return;
            Fit(newWord, "tt.newcampaign"); Fit(coopWord, "tt.coop"); Fit(collectionWord, "tt.collection"); Fit(settingsWord, "tt.settings"); Fit(quitWord, "tt.quit");
            LocBind.Bind(pasteBtn, "tt.paste"); LocBind.Bind(loadBtn, "tt.load");
            haveCode.text = Loc.T("tt.havecode"); ((Text)resume.placeholder).text = Loc.T("tt.pastehere");
            HlUi.SetText(reset, Loc.T("tt.resetsave"));
            Ask.Message.text = LostLine;
            HlUi.SetText(Ask.Buttons[1], Loc.T("tt.goon")); HlUi.SetText(Ask.Buttons[2], Loc.T("tt.back")); HlUi.SetText(copy, Loc.T("tt.copycode"));
            if (gameObject.activeSelf && game != null) Show(true);
        }

        static void Fit(Button b, string key) { HlUi.SetText(b, Loc.T(key)); HlUi.FitWord(b); }

        static GameObject Dot(Transform parent)
        {
            var t = HlUi.Label(parent, "·", 44, HlUi.Paper, Vector2.zero, new Vector2(24, 60), TextAnchor.MiddleCenter, true, 2.5f);
            return t.gameObject;
        }

        /// Which loop the title plays (UI S4, open question 7: the garage by default, the rooftop as the switch).
        public const string LoopKey = "hl.titleLoop";
        public static TitleBackdrop.Clip SavedClip => PlayerPrefs.GetInt(LoopKey, 0) == 1 ? TitleBackdrop.Clip.Rooftop : TitleBackdrop.Clip.Garage;

        public void Show(bool on)
        {
            bool was = gameObject.activeSelf;
            gameObject.SetActive(on);
            if (!on) { if (Ask != null) Ask.Show(false); Backdrop.End(); return; }   // the loop stops and its RenderTexture is released
            if (!was || (!Backdrop.Playing && !Backdrop.Preparing)) Backdrop.Begin();   // every showing retries a loop that is not playing (verifier F3)
            var s = game.Campaign?.Save;
            HlUi.SetText(cont, PrimaryLabelAt(s == null ? 0 : s.Level > 0 || !Metr0niks.Core.Opening.Done(s.Opening) ? System.Math.Max(1, s.Level) : 0,   // GDD-D249: mid-onboarding reads CONTINUE
                 game.Campaign != null && game.Campaign.AtRestStop ? game.NextStepLabel() : null));
            newWord.gameObject.SetActive(s != null); newDot.SetActive(s != null);   // with no campaign the pink button is NEW CLIMB
            error.text = game.LoadError != null ? Loc.T("tt.cantload", game.LoadError) : "";
            reset.gameObject.SetActive(game.LoadError != null);
            toast.text = game.Toast ?? "";
            devTag.gameObject.SetActive(game.IsDevCampaign);   // TDD-D50
        }

        /// The pink button: CONTINUE with a campaign (level > 0), NEW CAMPAIGN without.
        /// kr0 2026-11-30: after SAVE & QUIT at a stop the button names the next step ("CONTINUE: UPLINK RAID"); elsewhere it stays CONTINUE.
        public static string PrimaryLabelAt(int level, string next) => level > 0 && !string.IsNullOrEmpty(next) ? PrimaryLabel(level) + ": " + next : PrimaryLabel(level);
        public static string PrimaryLabel(int level) => Loc.T(level > 0 ? "tt.continue" : "tt.newcampaign");   // kr0 2026-11-23 (fc37fec1): just CONTINUE, no alert text on the button

        void Primary_() { if (game.Campaign != null) Resume(); else StartNewClimb(); }

        // An op waiting at a stop reopens that stop (kr0 2026-11-30); a campaign whose Dz33 contact never closed plays the opening from it (GDD-D249).
        void Resume()
        {
            if (HlGame.ResumePlaysIntro(game.Campaign)) game.PlayIntro();
            else if (game.NextStepLabel() != null && !game.InCoop) game.ShowRestStop();
            else game.ShowGarage();
        }

        /// NEW CLIMB and QUIT drop the campaign held in memory: with one, ask once (COPY SAVE CODE / GO ON / BACK).
        public void AskFirst(System.Action go)
        {
            if (game.Campaign == null) { go(); return; }
            pending = go; HlUi.SetText(copy, Loc.T("tt.copycode")); Ask.Show(true);
        }

        void Update() { SyncInteractable(); Backdrop.Tick(Time.unscaledDeltaTime); }
        void OnDestroy() => Backdrop.End();
        public void SyncInteractable() { if (main != null) main.interactable = !(game.SettingsOpen || Confirming); }
        public bool MainInteractable => main != null && main.interactable;

        public void CancelAsk() { pending = null; if (Ask != null) Ask.Show(false); }

        void CopyCode() { game.CopyResumeCode(); HlUi.SetText(copy, Loc.T("tt.copied")); }
        void Go() { var g = pending; pending = null; Ask.Show(false); g?.Invoke(); }

        void StartNewClimb() { game.StartNewCampaign(); }   // GDD-D181: the opening plays (dark, Dz33, the city map with the garage open)

        void Load()
        {
            var err = game.ResumeFromCode(resume.text);
            if (err == null) { resumeError.text = ""; resume.text = ""; Resume(); }
            else resumeError.text = err;
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
