using System;
using Hardlight.Netplay;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.InputSystem;
using PInk = Hardlight.InkKit.Ink;
using Metr0niks.Core;

namespace Hardlight.Runtime
{
    public enum Phase { Title, Garage, Splash, Raid, Report, Lobby, CityMap, RestStop, Collection }   // CityMap, RestStop: the op flow (slice 6a, HlGame.Ops); Collection: GDD-D140/D140 (CollectionScreen); appended

    // The M2 loop in the one Metr0niks - Latest Game scene: Title -> Garage -> Raid -> Report -> Garage. The district stays loaded;
    // the title camera orbits it. Writes the save at the moments EX-1 names: Drop in (the in-raid mark, before the first
    // tick), the death event (before anything else), Extracted (bank, level + 1, wear, mark cleared, in one write).
    public sealed partial class HlGame : MonoBehaviour
    {
        public static HlGame Instance { get; private set; }
        public static string SaveDirOverride;                     // tests point the save somewhere else (never kr0's file)
        // kr0 2026-11-18 (Review Desk, TDD-D40 / plan 16.6): "Resume code only (no disk saves)". The campaign, an op in progress included
        // (rest stop, checkpoint, armour: code v5's op block), lives in memory and moves between sessions as the resume code
        // (CampaignCode). The disk save (HlSaveStore and its write points, -hlsavedir, the sandbox, timestamped backups) stays behind this
        // flag as an opt-in: the dev console's `persist on|off`. Where a save goes is HlGame.SaveDir (HlSaveStore.ResolveDir). Settings
        // (PlayerPrefs) always persist. Exception (kr0 2026-11-23, TDD-D53): on WebGL a player signed in with Google gets it on for the session
        // (HlGame.Cloud: the save follows the account); guests and pages without an account stay resume-code only.
        public static bool PersistCampaign = false;
        public Phase Phase { get => phase; private set { phase = value; SyncOpScreens(); SyncCollection(); SyncWorldShown(); } }   // the setter shows the city map or the rest stop screen (HlGame.Ops), the collection, and the 3D world
        Phase phase;
        public HlSaveStore Store;
        public Campaign Campaign;
        public string LoadError;
        public bool IsPaused { get; private set; }

        // the last raid, for the report
        public int BankBefore, LevelBefore, LevelAfter; public bool LastWasDeath, LastClimbComplete;
        public int LastCubesLost;                              // the report's "Left on the floor: N" (Raid.CubesLost, GDD-D101: floor cubes are lost at the extract)
        /// The report line for the floor cubes left behind at the extract; null when none were.
        public static string CubesLostLine(int n) => n > 0 ? $"Left on the floor: {n}" : null;
        public string CubesLostReport => CubesLostLine(LastCubesLost);
        public int LastCrateItem; public bool LastCrateLeft;   // the report's salvage lines: the item this pilot carried out (SalvageRules code, 0 none) and whether a crate stayed on the street
        public LevelPlan LastPlan;

        // The raid seed (kr0 2026-11-02): blank = a fresh random seed for every drop-in; text typed in the garage = that seed, every time.
        // The garage shows the plan this seed gives, so Drop in plays exactly what the card says. RaidSeed is the seed of the current or last raid.
        public string SeedText = "";
        public int PendingSeed, RaidSeed;
        public int ChosenSeed => SeedCode.TryParseCode(RulesProfile.Default, SeedText, out int typed, out _) ? typed : PendingSeed;
        public bool SeedIsTyped => SeedCode.TryParseCode(RulesProfile.Default, SeedText, out _, out _);
        public void RollSeed() { PendingSeed = SeedCode.Roll(Environment.TickCount, Guid.NewGuid().GetHashCode()); ApplySeed(); }
        void ApplySeed() { if (Campaign != null) Campaign.ApplyCode(SeedText, PendingSeed); }   // a replay code also sets the level
        public void SetSeedText(string text) { SeedText = text ?? ""; ApplySeed(); }

        HlRunner run;
        TitleScreen title; DropSplash splash; SettingsScreen settings; Feel.HlMusic music; GarageScreen garage; ReportScreen report; PauseScreen pause; LoopHud loopHud; LobbyScreen lobby; NetOverlay overlay;
        public NetLink Link { get; private set; }
        public string PlayLink;                                   // the web play link for invites, once kr0 picks a host
        Transform garageRoot; public Garage.GarageMech GarageMech { get; private set; }
        float orbit, endT, pauseFillT; bool ended;
        public const float MouseDefault = 0.11f;
        public const string VolumeKey = "hl.volume", MouseKey = "hl.mouse", InvertKey = "hl.invertY", EffectsKey = "hl.effects";
        public float MouseSensitivity = MouseDefault; public bool InvertY; public float Volume = 1f, Music = Feel.HlMusic.DefaultVolume;
        public float Effects = 1f;                        // Settings: the effects volume (0..1); the feel layer multiplies every cue by it
        /// The effects volume for the feel layer (1 with no game).
        public static float EffectsVolume => Instance != null ? Instance.Effects : 1f;
        public int CameraIndex;                           // Settings: the camera view (CameraView), saved as hl.camera
        public bool RaidEnded => ended;
        /// True when the 3D district world is actually shown on screen (skip dressing builds at the 2D title backdrop / garage screens).
        public bool WorldShown => Phase == Phase.Raid || Phase == Phase.Report || (Phase == Phase.Lobby && !(lobby != null && lobby.CoversScreen)) || (Phase == Phase.Title && title != null && title.Backdrop != null && title.Backdrop.NeedsWorld);
        static readonly Vector3 GaragePos = new Vector3(96f, 140f, -160f);

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        void Start()
        {
            run = GetComponent<HlRunner>();
            Store = new HlSaveStore(SaveDir());   // tests, agents and the Editor never write kr0's file unless asked (HlGame.Ops, review H1)
            LoadSettings();
            var s = PersistCampaign ? Store.Load() : null;
            LoadError = s == null && PersistCampaign ? Store.LastError : null;
            if (s != null)
            {
                Campaign = new Campaign(s);
                if (Campaign.ResolveInterrupted(holdCoop: true)) { Save(s); LoadError = null; Toast = "Your last mission was left mid-way: it counts as a death."; }
                else if (Campaign.CoopEndPending) Toast = "Your last co-op mission was cut off. Rejoin the room to take its result; any other raid counts it as lost.";   // GDD-D158 round 4
            }
            LangSettings.Apply();   // GDD-D192: the saved language (or the system's on a first start) before any screen reads a word
            title = TitleScreen.Create(this); splash = DropSplash.Create(this); settings = SettingsScreen.Create(this); music = Feel.HlMusic.Create(this, run); garage = GarageScreen.Create(this); cityMap = CityMapScreen.Create(this); safehouse = SafehouseScreen.Create(this); report = ReportScreen.Create(this); collection = CollectionScreen.Create(this); pause = PauseScreen.Create(this); loopHud = LoopHud.Create(this, run);
            Link = NetLink.Create(transform); Link.OnDesync = WriteDesyncReport; Link.TuneSource = () => run.Tune; Link.RulesSource = () => run.Rules; Link.SpecSource = () => run.TakeSpec(); lobby = LobbyScreen.Create(this, Link); overlay = NetOverlay.Create(this, Link, run);
            lobby.Show(false); HlNetBoot.Attach(this, run);
            BuildGarageStage();
            run.SimEvent += OnSim;
            ShowTitle();
        }

        public string Toast;
        bool keepSeed;

        // ---- phases

        public void ShowTitle()
        {
            garageRoot.gameObject.SetActive(title.Backdrop.NeedsGarage); Phase = Phase.Title; run.Paused = true; run.CameraFree = true; SetHud(false);
            if (Campaign != null && GarageMech != null) GarageMech.Show(Campaign.ToLoadout(), Slot.ArmR, false);   // the bay shows what is fitted, never a preview
            title.Show(true); splash.Show(false); garage.Show(false); report.Show(false); lobby.Show(false);
            Cursor.lockState = CursorLockMode.None;
        }

        public void ShowGarage()
        {
            if (Campaign == null) NewCampaign();
            if (!SeedIsTyped && !keepSeed) RollSeed(); else ApplySeed();     // a fresh roll for this garage visit unless the player typed one, or came back from the splash
            keepSeed = false;
            bool afterNetRaid = netAfterRaid;
            coopGarage = CoopGarageNow();                      // after a co-op raid: the co-op garage while the room has a partner (HlGame.Coop)
            if (coopGarage) { NextAfterReport = OpAfter.Garage; if (afterNetRaid) { OpenCoopMap(); return; } }   // GDD-D232: after a co-op raid, the room's shared map
            else if (RouteAfterReport()) return;   // after an op raid: the city map or the rest stop (HlGame.Ops)
            garageRoot.gameObject.SetActive(true); Phase = Phase.Garage; run.Paused = true; run.CameraFree = true; SetHud(false);
            title.Show(false); splash.Show(false); report.Show(false); lobby.Show(false); garage.Show(true); garage.Refresh();
            Cursor.lockState = CursorLockMode.None;
            EnterMenuLens(Phase.Garage);
            OpeningOnGarage();   // GDD-D181: the opening's garage beats
        }

        /// N1 (verifier pass 2): a menu camera starts from its own pose on the entry frame. The raid's lens state (a hit-stop hold, its ease,
        /// shake, push and punch) is dropped and the camera is posed now, not on the next Update.
        void EnterMenuLens(Phase ph)
        {
            if (run == null || run.Cam == null) return;
            if (run.FeelLayer != null && run.FeelLayer.CameraFx != null) run.FeelLayer.CameraFx.Clear();
            CameraFor(ph);
        }

        // Writes the save; on an IO failure the state stays in memory, the player is told, and the next write point retries.
        public bool Save(CampaignSave s)
        {
            if (run != null && run.Raid != null && run.Raid.Dev.Used) SandboxDevRaid();   // a co-op raid the host's dev console touched
            if (!PersistCampaign) return true;                    // memory only: the resume code carries the campaign
            EnsureStore();
            if (Store.Write(s)) { if (SaveFailed) { SaveFailed = false; Toast = null; } return true; }
            SaveFailed = true; Toast = "Couldn't save: " + Store.LastError; Debug.LogWarning("[Hardlight] " + Store.LastError);
            return false;
        }
        public bool SaveFailed;

        // Co-op dev console (R1-2, R2-2): a raid where a host dev input landed (Raid.Dev.Used, the same on every machine) banks nothing
        // (EndDevRaid), and every later write of the session goes to a temp folder, as the dev console's own sandbox does. Release builds too.
        public const string DevRaidNote = "Dev mission: nothing banked";
        // TDD-D50 (Accepted, kr0 2026-11-19; exploit-hunter EX-1): a campaign a dev console command edited is a dev campaign (CampaignSave.Dev,
        // carried by the resume code). A raid on it banks nothing, the EndDevRaid way (a); in co-op a dev pilot in the room makes the raid bank
        // nothing for everyone (c). Release builds too: this is Runtime, not Hardlight.Dev.
        public const string DevCampaignNote = "Dev campaign: nothing banked";
        public const string DevRoomNote = "Mission with a dev pilot: nothing banked";
        public const string DevCodeNote = "Dev campaign: made with dev tools";
        /// The campaign carries the dev mark (the garage's and the title's DEV chip).
        public bool IsDevCampaign => Campaign != null && Campaign.Save.Dev;
        /// Dev console (DevConsole.Exec): a command edited the campaign, or changed a solo raid. Nothing clears the mark but a new campaign.
        public void MarkDevCampaign() { if (Campaign != null && !Campaign.Save.Dev) Campaign.MarkDev(); }
        /// TDD-D50 round 2 (exploit-hunter EX-2, review M1): the campaign in memory is being replaced (a new campaign over an old one, or a
        /// code load). The dev console clears its session switches (god, noclip, freeze, infinite) here; this clears the next raid's tune and
        /// rules (`tune`, `bosses`), so none of them carries into a clean campaign's raids.
        public static event Action CampaignReplaced;
        void ReplacingCampaign()
        {
            if (run != null) { run.Tune = null; run.Rules = null; }
            CampaignReplaced?.Invoke();
        }

        /// TDD-D50 round 2: the next raid's settings are a dev console's: a changed move tune (`tune`) or another rules profile (`bosses warden`).
        public static bool DevRules(HlMoveTune tune, RulesProfile rules) => (tune != null && !tune.IsDefault) || (rules != null && rules != RulesProfile.Default);

        /// TDD-D50 round 2 (review M2, EX-1, EX-3): a solo drop-in that plays a dev climb raid (`restart`, `level N`, `convoy`, `strike`) or a
        /// dev tune or rules marks the campaign: such a raid is outside the op flow or under dev numbers, so it banks nothing.
        public static bool DevDrop(bool devClimb, HlMoveTune tune, RulesProfile rules) => devClimb || DevRules(tune, rules);

        /// The last raid banked nothing and ended in this pilot's death (review m1): the receipt says MECH DESTROYED, not EXTRACTED.
        public bool LastNothingBankedDeath { get; private set; }

        /// The current co-op raid's Setup carried RaidSetup.DevRoomBit (a dev pilot was in the room at the start); false for a solo raid.
        public bool RaidDevRoom { get; private set; }

        /// Which note a raid's end shows when it banks nothing, or null when it banks: a dev raid (Raid.Dev.Used, or a dev `convoy`/`strike`)
        /// first, then this pilot's dev campaign, then a dev room for a clean pilot.
        public static string NothingBankedNote(bool devRaid, bool devCampaign, bool devRoom)
            => devRaid ? DevRaidNote : devCampaign ? DevCampaignNote : devRoom ? DevRoomNote : null;
        public bool DevSandboxed { get; private set; }
        public void SandboxDevRaid()
        {
            if (DevSandboxed) return;
            DevSandboxed = true;
            // the save it started on gets only the end of the in-raid mark (the dev raid banked nothing, R2-2), so it never reads as a death next launch
            if (PersistCampaign && Campaign != null && !Campaign.Save.InRaid) Store.Write(Campaign.Save);
            SaveDirOverride = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "hardlight-dev-" + Guid.NewGuid().ToString("N").Substring(0, 8));   // a fresh folder, whatever the save was
            Store = new HlSaveStore(SaveDirOverride);
            Debug.Log("[Hardlight] dev raid: save moved to a temp folder for the rest of the session");
        }

        public void NewCampaign()
        {
            if (PersistCampaign) { EnsureStore(); Store.Backup(); }   // the old save is kept as player-0.bak.json
            if (Campaign != null) ReplacingCampaign();      // TDD-D50 round 2 (EX-2): the old campaign's dev state stays with it
            DevClimb = false;                                // review M2: a NEW CLIMB never drops into the dev climb raid; `restart`/`level` set it after this
            int seed = Math.Abs(Environment.TickCount) % 1000000 + 1;
            Campaign = new Campaign(CampaignSave.NewCampaign(seed));
            Save(Campaign.Save);
            LoadError = null; ForgetCollectionMarks();
            SeedText = ""; RollSeed();   // review round 1 (11), GDD-D144: a new campaign draws a fresh seed base (StartOp takes PendingSeed), never the last campaign's typed or rolled one
        }

        // ---- the resume code (kr0 2026-11-03)

        public static string ShortCode(string c) => c == null ? "" : c.Length <= 26 ? c : c.Substring(0, 22) + "...";
        /// The last code put on the clipboard (tests read it: a batch run may have no clipboard).
        public static string LastCopied;
        public void CopyResumeCode() { var c = ResumeCode(); if (c != null) { GUIUtility.systemCopyBuffer = c; LastCopied = c; } }
        public string ResumeCode() => Campaign != null ? CampaignCode.Encode(Campaign.Save) : null;

        /// Loads a campaign from a pasted code. Returns null on success, else the reason (shown to the player).
        public string ResumeFromCode(string text)
        {
            var err = CampaignCode.Decode(text, RulesProfile.Default, out var save);
            if (err != null) return err;
            if (PersistCampaign) { EnsureStore(); Store.Backup(); }   // the save on disk is kept before the code replaces it (review M5)
            ReplacingCampaign();                                  // TDD-D50 round 2 (EX-2): a loaded code starts with no dev switches
            Campaign = new Campaign(save); LoadError = null; SeedText = ""; RollSeed(); DevClimb = false; ForgetCollectionMarks();
            Save(Campaign.Save);                                  // the loaded campaign is the save now (the old file is the backup)
            Toast = save.Dev ? DevCodeNote + ": alert " + save.Level + ", " + save.Bank + " scrap. Its missions bank nothing."   // TDD-D50
                             : "Campaign loaded from the code: level " + save.Level + ", " + save.Bank + " scrap.";
            return null;
        }

        /// Redraws whatever is on screen from the campaign and the raid (the dev console calls it after every change).
        public void RefreshUi()
        {
            if (run == null) return;
            switch (Phase)
            {
                case Phase.Title: title.Show(true); break;
                case Phase.Garage: garage.Refresh(); break;
                case Phase.CityMap: cityMap.Refresh(); break;
                case Phase.RestStop: safehouse.Refresh(); break;
                case Phase.Collection: collection.Refresh(); break;
                case Phase.Report: report.Open(run.Raid); report.Skip(); break;
                case Phase.Raid: run.RefreshMechViews(); break;
            }
        }

        public void ResetBrokenSave() { NewCampaign(); ShowGarage(); }

        /// The title's backdrop (TitleBackdrop): Loop (default), LiveGarage, CityOrbit or Still with a picture.
        public void SetBackdrop(TitleBackdrop.Mode mode, Texture2D still = null)
        {
            title.Backdrop.Set(mode, still);
            if (Phase == Phase.Title) { garageRoot.gameObject.SetActive(title.Backdrop.NeedsGarage); SyncWorldShown(); title.Backdrop.Begin(); }   // a loop picked on the title starts now
        }

        // The drop splash between the garage's DROP IN and the raid (ASSET-053/055, kr0 2026-11-03): it runs DropIn itself after
        // DropSplash.Hold seconds or a key. Nothing is written here: DropIn still writes the in-raid mark.
        public void ShowSplash()
        {
            if (Campaign == null) NewCampaign();
            garageRoot.gameObject.SetActive(true); Phase = Phase.Splash; run.Paused = true; run.CameraFree = true; SetHud(false);
            title.Show(false); garage.Show(false); report.Show(false); lobby.Show(false); splash.Show(true);
            Cursor.lockState = CursorLockMode.None;
            EnterMenuLens(Phase.Splash);
        }

        // kr0 2026-12-01 (7c982cdf): the splash is the loading screen. A solo drop from the splash keeps it up (the HUD, the pause and the cursor
        // wait) while the raid's first frame builds the district dressing (HlFeel.Update, seconds on the main thread), so the build never runs
        // behind a black or empty frame. LoadHoldTick lifts it once the dressing is built.
        bool loadHold; int loadHoldFrames;
        public bool LoadHeld => loadHold;
        /// The held splash lifts when the feel layer has built the raid's dressing; a missing layer or a build that never comes ends it after MaxHoldFrames.
        public const int MaxHoldFrames = 900;
        public static bool LoadHoldDone(bool dressed, int framesHeld) => dressed || framesHeld >= MaxHoldFrames;

        void LoadHoldTick()
        {
            if (!loadHold) return;
            if (Phase != Phase.Raid) { loadHold = false; return; }
            var feel = run.FeelLayer;
            if (!LoadHoldDone(feel == null || feel.DressedFor(run.Raid), ++loadHoldFrames)) return;
            loadHold = false; splash.Show(false); SetHud(true); run.CameraFree = false; run.Paused = IsPaused;
            if (!Application.isBatchMode) Cursor.lockState = CursorLockMode.Locked;
        }

        public void DropIn()
        {
            if (Campaign == null) NewCampaign();
            bool holdSplash = Phase == Phase.Splash && splash.gameObject.activeSelf && !splash.CoopLocked && !Application.isBatchMode;   // the solo splash, up on screen
            if (!PrepareSoloDrop(out var op)) return;      // HlGame.Ops: the op's step; or the city map or a rest stop opens instead
            RaidDevRoom = false;                           // TDD-D50 (c): a solo raid has no room
            if (DevDrop(DevClimb, run.Tune, run.Rules)) MarkDevCampaign();   // TDD-D50 round 2: a dev climb raid or dev numbers mark the campaign
            garageRoot.gameObject.SetActive(false); var save = Campaign.Save; LastReport = null;
            int seed = op.IsOp ? OpSeed(op) : ChosenSeed; RaidSeed = seed;
            int level = op.IsOp ? op.Alert : save.Level;   // an op raid plays at the op's alert (alert n = level n)
            BankBefore = save.Bank; LevelBefore = save.Level; LastPlan = op.IsOp ? OpPlan(op) : LevelPlan.For(seed, level);   // GDD-D185: an op mission rolls its own modifiers; the dev climb keeps its draw
            BeginRaidMark(seed);                           // the in-raid mark carries the op step (6a EX-7)
            Save(save);                                    // EX-1: the in-raid mark (and the seed) is on disk before the first tick
            if (op.IsOp) run.Spec = OpFlow.SpecFor(Campaign, op, true);   // GDD-D213: solo, so a first First Light trains; op 2's raids run on the Foundry Belt (the dev climb keeps its own `convoy` / `strike` spec)
            var keptRules = run.Rules;   // GDD-D144 (Proposed): a solo raid plays under the vows this save holds, applied over the dev profile when one is set; GDD-D153 (8): then the Defector's deals; co-op starts are untouched
            run.Rules = SoloRaidRules(keptRules);
            run.Restart(Campaign.ToLoadout(), level, LastPlan, seed);
            run.Rules = keptRules;
            AfterOpStart(true);
            if (run.Hud != null) run.Hud.ClearToast();   // GF-7
            Phase = Phase.Raid; ended = false; endT = 0; IsPaused = false;
            loadHold = holdSplash; loadHoldFrames = 0;
            title.Show(false); garage.Show(false); report.Show(false); lobby.Show(false);
            if (holdSplash) { splash.SetCoopLabel(Ui.SplashWords.Loading); run.CameraFree = true; run.Paused = true; SetHud(false); return; }   // LoadHoldTick lifts it
            splash.Show(false); SetHud(true);
            run.CameraFree = false; run.Paused = false;
            if (!Application.isBatchMode) Cursor.lockState = CursorLockMode.Locked;
        }

        void ShowReport()
        {
            garageRoot.gameObject.SetActive(false); Phase = Phase.Report; run.Paused = true; run.CameraFree = true; SetHud(false); splash.Show(false);
            report.Show(true); report.Open(run.Raid);
            Cursor.lockState = CursorLockMode.None;
        }

        void SetHud(bool on) { run.Hud.gameObject.SetActive(on); loopHud.gameObject.SetActive(on); }

        // ---- the save's write points (EX-1)

        void OnSim(HlEvent e)
        {
            if (Phase != Phase.Raid || ended) return;
            if (e.Type == HlEv.RaidLost) EndByDeath();
            else if (e.Type == HlEv.Extracted) OnExtracted();
        }

        // R2-2 (kr0-pending default): a raid a host dev input touched (Raid.Dev.Used, the same on every machine) banks nothing for anyone:
        // no scrap, no level, no wear, no death; the in-raid mark is cleared. So neither the save nor the resume code ever carries it.
        // TDD-D50: the same end for a raid on a dev campaign (a) and for a co-op raid with a dev pilot in the room (c). It runs first in
        // OnExtracted and EndByDeath, before anything banks (climb, op and dev climb raids, solo and co-op).
        bool EndDevRaid(bool death)
        {
            // a Convoy or Strike raid the dev console started (`convoy`, `strike`): nothing banks until the op flow plays real Convoys (op 2 waits for the Strike step)
            bool devConvoy = run.Raid != null && run.Raid.Spec != null && run.Raid.Spec.Kind != RaidKind.Uplink && !RaidOp.IsOp;
            if (!EndBankingNothing(run.Raid, devConvoy, RaidDevRoom, death)) return false;
            OnNetRaidOver();
            return true;
        }

        /// The campaign side of EndDevRaid: when the raid banks nothing (NothingBankedNote), ends it with no scrap, no level or op step,
        /// no wear, no death and no crate item, clears the in-raid mark, writes the save and shows the note. Returns false (and changes
        /// nothing) when the raid banks. Public so an EditMode test drives it without a scene.
        public bool EndBankingNothing(Raid raid, bool devConvoy, bool devRoom, bool death = false)
        {
            if (raid == null || Campaign == null) return false;
            var note = NothingBankedNote(raid.Dev.Used || devConvoy, IsDevCampaign, devRoom);
            if (note == null) return false;
            LastBankedNothing = true;
            ended = true; LastWasDeath = false; LastClimbComplete = false;   // no death counted: the report is a receipt with nothing banked
            LastCrateItem = 0; LastCrateLeft = false; LastCubesLost = 0; LastNothingBankedDeath = death;   // review m1: nothing from an earlier raid on it
            Campaign.Save.InRaid = false;
            LevelAfter = Campaign.Save.Level;
            Save(Campaign.Save);
            Toast = note;
            if (Link != null) Link.Toasts.Push(note, NetLink.Now, true);
            return true;
        }

        void OnExtracted()
        {
            SnapReport();
            if (EndDevRaid(false)) return;
            CollectTorn();   // I3: a tear on the last tick is filed before the bank pays its owed bonus
            BankCrackdown();                               // GDD-D158: the raid's end meter becomes this op's (or the climb's) meter (HlGame.Ops)
            LastNothingBankedDeath = false;
            {
                // Co-op (kr0 2026-11-15, 2026-11-18 GDD-D136): if anyone on the team extracts, the raid is a success for every pilot,
                // down or not: each takes its wear and moves to the next level; a pilot who is down banks nothing (no scrap, no crate item). A raid below the pilot's own level
                // banks and wears but does not climb. Each machine applies its own result.
                ended = true; LastWasDeath = false;
                LastClimbComplete = Campaign.ClimbCompleteAfter(Campaign.Save.Level);
                int lvl0 = Campaign.Save.Level, hi0 = Campaign.Save.Highest;
                LastCrateItem = run.Raid.Mechs[run.LocalIdx].Dead ? 0 : run.Raid.Mechs[run.LocalIdx].CrateItem; LastCrateLeft = run.Raid.CratesLeft > 0;   // GDD-D136: a downed pilot keeps no crate item
                LastCubesLost = run.Raid.CubesLost;
                if (RaidOp.IsOp) { OpExtracted(); LastClimbComplete = false; }   // HlGame.Ops: the op's step moves, not the climb
                else
                {
                    Campaign.Advance(run.Raid, run.LocalIdx);
                    if (run.NetLive && run.Raid.LevelNo < lvl0) { Campaign.Save.Level = lvl0; Campaign.Save.Highest = hi0; LastClimbComplete = false; }
                }
                LevelAfter = Campaign.Save.Level;
                Save(Campaign.Save);                       // EX-1: bank, level + 1, wear, mark cleared, in one write
                RecordRoomEnd(NetHost.EndExtracted);       // round 4: a guest who dropped takes this extract when it rejoins
                OnNetRaidOver();
            }
        }

        void EndByDeath()
        {
            SnapReport();
            if (EndDevRaid(true)) return;
            CollectTorn();   // I3: the cuts torn before the death stay collected
            BankCrackdown();                               // GDD-D158: the end meter first (the report's +N); a lost op then starts it over (HlGame.Ops)
            LastNothingBankedDeath = false;
            ended = true; LastWasDeath = true; LastClimbComplete = false; LastCrateItem = 0; LastCrateLeft = false; LastCubesLost = 0;   // a death loses the crate item with the scrap
            if (RaidOp.IsOp) OpLost(); else Campaign.Lose();   // HlGame.Ops: GDD-D158, this pilot's own op is lost (back to its first mission)
            LevelAfter = Campaign.Save.Level;
            Save(Campaign.Save);                           // EX-1: the death is on disk before the sting and the report
            if (run.Raid != null && run.Raid.State == RaidState.Lost) RecordRoomEnd(NetHost.EndLost);   // round 4: a team wipe, for a guest who dropped
            OnNetRaidOver();
        }

        public void Abandon() { if (Phase == Phase.Raid && !ended) { bool net = run.NetLive; EndByDeath(); IsPaused = false; endT = 99; if (net) LeaveNetRaid(); } }

        // ---- per frame

        readonly Hardlight.Web.EscLikeGate escGate = new Hardlight.Web.EscLikeGate();
        void Update()
        {
            SyncWorldShown();
            TickOpNote();   // HlGame.Ops: the op note strip (uGUI)
            CloudTick();    // HlGame.Cloud: WebGL cloud save (TDD-D53), a no-op elsewhere
            IntroTick();    // HlGame.Opening: beat 1's dark second, then Dz33
            LoadHoldTick(); // the solo splash stays until the raid's dressing is built
            int escLike = Hardlight.Web.HlWeb.TakeEscLike();   // drained every frame in every phase: a count from a menu or a raid end never lands on the next raid
            if (run == null || run.Raid == null) return;
            var k = Keyboard.current;
            if (Phase == Phase.Raid)
            {
                // co-op: the raid left Playing here but its end event was never dispatched (a fast-forward stepped over it): end it now (review 2026-11-07)
                if (!run.Cam.enabled) run.Cam.enabled = true;   // a raid always renders (the title loop turns the camera off)
                if (MissedTheEnd(run.NetLive, run.Raid.State, ended)) { if (run.Raid.State == RaidState.Extracted) OnExtracted(); else EndByDeath(); }
                float nowT = Time.unscaledTime; bool live = !ended && run.Raid.State == RaidState.Playing;
                if (k != null && k.escapeKey.wasPressedThisFrame && !ended && !Metr0niks.Feedback.FeedbackModal.OwnsKeys) { escGate.RealEsc(nowT); if (escGate.RealEscToggles(nowT)) RaidEsc(); }   // an Esc-like just opened it: the same press, no close
                else if (escGate.Frame(escLike, live, IsPaused, nowT, Hardlight.Web.HlWeb.GameReleasedAt)) SetPaused(true);   // the browser ate the Esc (fullscreen exit): open only, never close
                if (k != null && k.tKey.wasPressedThisFrame && live && !IsPaused && !SettingsOpen && !run.DevMuted && !KeyMap.Current.Uses(Key.T)) CycleCamera();   // kr0 2026-12-01 (8b22bd88): T changes the camera
                if (k != null && k.yKey.wasPressedThisFrame && live && !IsPaused && !SettingsOpen && !run.DevMuted && !KeyMap.Current.Uses(Key.Y)) CycleLook();   // GDD-D279 (kr0 2026-12-07): Y changes the look
                if (!ended) CollectTorn();   // I3: a torn cut joins the collection now, not at the bank
                SpendRelinkIfFired();        // GDD-D240: a fired Relink spike is spent at once, whatever happens after
                TrainedTick();               // GDD-D213, D249: the Trained bit once First Light's beats end
                if (ended) { run.Paused = true; if ((endT += Time.unscaledDeltaTime) > 1.6f) ShowReport(); }
                else if (run.NetLive) { run.Paused = false; RoomEdges(); run.InputMuted = IsPaused; }   // net play: the room's pause holds the frames (GDD-D139); my open menu on a running room mutes my mech
                else { run.Paused = IsPaused || loadHold; lastRoom = PauseState.Running; }
                if (ended && SettingsOpen) SettingsOpen = false;
                ShowPause(IsPaused && !ended && !SettingsOpen);
                bool modal = Ui.SettingsModal.HideHud(true, IsPaused, SettingsOpen, ended, run.NetLive && !RoomPaused);
                run.Hud.SetModal(modal); loopHud.SetModal(modal);
                Ui.MinimapRadar.Blocked = IsPaused || ended || (run.NetLive && RoomPaused);   // GDD-D253: the radar hides under a pause and the end card (the report and the splash hide the whole HUD)
            }
            else { ShowPause(false); run.Hud.SetModal(false); loopHud.SetModal(false); Ui.MinimapRadar.Blocked = false; CameraFor(Phase); MenuInput(k); }
            NetTick();
            AudioListener.volume = Feel.AudioGate.Listener(Volume);   // automated runs are silent unless METR0NIKS_AUDIO=1
            run.Chase.Sensitivity = MouseSensitivity; run.Chase.InvertY = InvertY; run.Chase.View = (CameraView)CameraIndex;
        }

        // Menus: the cursor is free and visible; a button always has focus, so Enter / Space press it; arrows move (uGUI
        // navigation), Tab and Shift+Tab step through the buttons; Esc goes back (garage to title, report to garage).
        void MenuInput(Keyboard k)
        {
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            var es = UnityEngine.EventSystems.EventSystem.current;
            if (es != null)
            {
                var cur = es.currentSelectedGameObject;
                if (cur == null || !cur.activeInHierarchy) { var d = DefaultButton(); if (d != null) es.SetSelectedGameObject(d); }
                if (k != null && k.tabKey.wasPressedThisFrame && !Metr0niks.Feedback.FeedbackModal.OwnsKeys) StepFocus(es, k.shiftKey.isPressed ? -1 : 1);
            }
            if (k != null && k.escapeKey.wasPressedThisFrame && !Metr0niks.Feedback.FeedbackModal.OwnsKeys && !(transmission != null && (transmission.Busy || transmission.EscFrame == Time.frameCount)) && !introRunning)   // GDD-D181: Esc skips a transmission first
            {
                if (SettingsOpen) SettingsOpen = false;                // Esc closes Settings first (and saves)
                else if (Phase == Phase.Title && title.Confirming) title.CancelAsk();
                else if (Phase == Phase.Title) SettingsOpen = true;    // kr0 2026-12-01 (d954c83d): Esc opens Settings on every menu screen, the title too
                else if (Phase == Phase.Lobby) LeaveLobby();
                else if (Phase == Phase.Garage) SettingsOpen = true;   // kr0 2026-11-23 (994d1d2f): Esc in the garage opens Settings; BACK leaves
                else if (Phase == Phase.Splash) { keepSeed = true; ShowGarage(); }   // back from the splash: the same seed, no reroll
                else if (Phase == Phase.Report) { if (!report.CloseDetail()) ShowGarage(); }   // 239269dd: Esc closes a large new poster first
                else if (Phase == Phase.CityMap) { if (!cityMap.Back()) MapToGarage(); }   // GDD-D230 (8): a camera move finishes, the district backs up to orbit, orbit to the garage
                else if (Phase == Phase.Collection) { if (!collection.CloseDetail()) CloseCollection(); }   // a6026d0a: Esc closes the large poster first
                else if (Phase == Phase.RestStop) { if (!safehouse.CancelDeal()) SettingsOpen = true; }   // GDD-D153 (8): Esc backs out of a selected Defector deal; with none selected it opens Settings like the garage (kr0 2026-12-01, d954c83d: Esc never drops you to the title)
            }
        }

        /// The garage's BACK key cap and Esc (UI build S3): to the title with the campaign kept in memory (CONTINUE waits); in co-op back to the lobby.
        /// T in a raid: the next camera view, saved like the Settings pick; the pitch resets to the new view's rest (as at a drop).
        public void CycleCamera()
        {
            CameraIndex = CameraViews.Next(CameraIndex); CameraViews.Save(CameraIndex); PlayerPrefs.Save();
            if (run == null || run.Chase == null) return;
            var v = (CameraView)CameraIndex; run.Chase.View = v;
            run.Chase.Pitch = v == CameraView.TopDown ? HlInput.TopPitch : ChaseCamera.RestPitch;
            if (run.Input != null) run.Input.ResetTopCursor();
        }

        /// Y in a raid (kr0 2026-12-07, GDD-D276, D279): the next look in the Settings Shader list, saved like the Settings pick, named in a toast.
        public void CycleLook()
        {
            int i = Dressing.LookProfile.CycleMenu();
            if (run != null && run.Hud != null) run.Hud.Notice(Loc.T("set.lookToast", Loc.T(Dressing.LookProfile.MenuKey(i))));
        }

        public void GarageBack() { if (Phase != Phase.Garage) return; if (InCoop) ReturnToLobby(); else ShowTitle(); }   // the same co-op check as DROP IN

        public GameObject DefaultButton() => SettingsOpen ? settings.Default : Phase == Phase.Lobby ? lobby.Default : Phase == Phase.Title ? title.Default : Phase == Phase.Garage ? garage.Default : Phase == Phase.Report ? report.Default : Phase == Phase.CityMap ? cityMap.Default : Phase == Phase.RestStop ? safehouse.Default : Phase == Phase.Collection ? collection.Default : null;

        static void StepFocus(UnityEngine.EventSystems.EventSystem es, int dir)
        {
            var list = new System.Collections.Generic.List<UnityEngine.UI.Selectable>();
            foreach (var s in UnityEngine.UI.Selectable.allSelectablesArray) if (s.isActiveAndEnabled && s.IsInteractable() && s.navigation.mode != UnityEngine.UI.Navigation.Mode.None) list.Add(s);
            if (list.Count == 0) return;
            list.Sort((a, b) => { var pa = a.transform.position; var pb = b.transform.position; int y = -pa.y.CompareTo(pb.y); return Mathf.Abs(pa.y - pb.y) > 8 ? y : pa.x.CompareTo(pb.x); });
            int i = list.FindIndex(s => s.gameObject == es.currentSelectedGameObject);
            i = ((i < 0 ? 0 : i + dir) % list.Count + list.Count) % list.Count;
            es.SetSelectedGameObject(list[i].gameObject);
        }

        // ---- the submit guard (verifier F1): a key press that opened a screen never also presses that screen's default button. When the phase
        // changes, the EventSystem's navigation events (submit, move, cancel) stay off for the opening frame and until Enter, numpad Enter and
        // Space have all been up for SubmitQuiet (so an auto-repeating held key never submits); the mouse is never blocked. One place for every menu a key opens (the report after an Enter extract, the garage, ...).
        Phase guardPhase = (Phase)(-1); bool guarding; UnityEngine.EventSystems.EventSystem guardEs;
        public bool SubmitGuarded => guarding;
        public static bool SubmitKeyDown(Keyboard k) => k != null && (k.enterKey.isPressed || k.numpadEnterKey.isPressed || k.spaceKey.isPressed);

        /// A submit key counts as held until it has been up this long: an OS key auto-repeat (X11 sends release and press pairs about every 30 ms
        /// while a key is held) must not read as a fresh press on the new screen (verifier F1: a held Enter skipped the receipt).
        public const float SubmitQuiet = 0.25f;
        float lastSubmitDown = -99f;

        void LateUpdate()
        {
            if (SubmitKeyDown(Keyboard.current)) lastSubmitDown = Time.unscaledTime;
            if (Phase != guardPhase)
            {   // the opening frame: navigation off on the EventSystem that is current now, remembered so the same one is turned back on
                guardPhase = Phase; EndGuard(); StartGuard();
                return;
            }
            // N4 (verifier pass 2: the dev console's Enter pressed NEW CLIMB, DROP IN and BACK TO THE GARAGE): while the console is open the
            // guard holds, and on the frame it closes it lifts by the same rule as a new screen (every submit key up for SubmitQuiet)
            if (DevConsoleOpen != null && DevConsoleOpen()) { if (!guarding) StartGuard(); return; }
            if (!guarding || Time.unscaledTime - lastSubmitDown < SubmitQuiet) return;
            EndGuard();
        }

        void StartGuard()
        {
            guarding = true; guardEs = EventSystemForGuard != null ? EventSystemForGuard() : UnityEngine.EventSystems.EventSystem.current; if (guardEs != null) guardEs.sendNavigationEvents = false;
        }

        /// The dev console is open (DevHost sets it; the Dev assembly sees Runtime, not the other way round). Null in a build without it.
        public static Func<bool> DevConsoleOpen;

        /// Turns navigation back on for the EventSystem the guard turned off (review round 3, G1: also when HlGame is disabled or destroyed).
        void EndGuard()
        {
            if (guarding && guardEs != null) guardEs.sendNavigationEvents = true;
            guarding = false; guardEs = null;
        }

        void OnDisable() => EndGuard();
        /// Tests: where the guard finds the current EventSystem (EditMode never enables one, so EventSystem.current stays empty there).
        public Func<UnityEngine.EventSystems.EventSystem> EventSystemForGuard;
        /// Tests: the next LateUpdate counts as a phase change (guards again).
        public void ResetGuardPhaseForTest() { guardPhase = (Phase)(-1); }

        void OnApplicationFocus(bool focus)
        {
            // losing focus pauses only a solo raid (not in batch, tests or the autopilot): co-op runs two copies on one PC with runInBackground (GDD-D139)
            if (!focus && Phase == Phase.Raid && !ended && !run.NetLive && !Application.isBatchMode && !run.Autopilot && run.ScriptedInput == null) SetPaused(true);
        }

        // Esc in a live raid: Settings closes first, then the abandon question, else the pause toggles.
        void RaidEsc()
        {
            if (SettingsOpen) SettingsOpen = false;
            else if (IsPaused && pause.Confirming) pause.SetConfirm(false);
            else SetPaused(!IsPaused);
        }

        /// Opens or closes my pause. Solo: the sim stands still. Co-op (GDD-D139): asks the room to pause or resume for everyone (the host
        /// decides: a refused pilot keeps the menu on a running raid, muted); the room's answer comes back through RoomEdges.
        public void SetPaused(bool p)
        {
            var room = RoomPause;
            SetLocalPause(p); if (SettingsOpen) SettingsOpen = false;
            if (!run.NetLive || run.Feed == null) return;
            if (p) { if (MayPauseRoom) run.Feed.RequestPause(true); }   // a dead pilot or an ended raid opens only my menu (EX-6)
            else if (CoopPauseRules.SendsResume(room)) run.Feed.RequestPause(false);   // a refused menu or the countdown sends nothing (EX-5)
        }

        /// This pilot may stop the co-op room: the raid is live and not over, and my mech is standing.
        public bool MayPauseRoom => run != null && run.Raid != null && CoopPauseRules.MayPauseRoom(ended, run.Raid.State == RaidState.Playing, run.Raid.Mechs[Mathf.Clamp(run.LocalIdx, 0, run.Raid.Mechs.Count - 1)].Dead);

        /// The feedback form that opened my pause closed: resume only a pause I made and still hold (review 7).
        public void EndFormPause()
        {
            switch (CoopPauseRules.OnFormClosed(run.NetLive, RoomPause, run.Feed != null ? run.Feed.PausedBy : -1, run.LocalIdx))
            {
                case CoopPauseRules.FormClose.Resume: SetPaused(false); break;
                case CoopPauseRules.FormClose.CloseLocal: SetLocalPause(false); break;
                default: break;   // my partner's pause: my pause screen stays
            }
        }

        void SetLocalPause(bool p)
        {
            IsPaused = p; if (run.NetLive) run.InputMuted = p; else run.Paused = p;
            if (p) HlCursor.Free(); else Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = p;
        }

        // ---- the co-op pause (GDD-D139): the room's state, read from the feed

        /// The room's pause in a co-op raid; Running solo.
        public PauseState RoomPause => run != null && run.NetLive && run.Feed != null ? run.Feed.PauseState : PauseState.Running;
        public bool RoomPaused => RoomPause != PauseState.Running;
        PauseState lastRoom;

        /// Who paused the room, for the pause screen: "YOU", the partner's name, or null while the room runs.
        public string PausedByName
        {
            get
            {
                if (!RoomPaused) return null;
                int by = run.Feed.PausedBy;
                if (by == run.LocalIdx) return "YOU";
                foreach (var p in run.Feed.Pilots) if (p.Slot == by && !string.IsNullOrEmpty(p.Name)) return p.Name.ToUpperInvariant();
                return "YOUR PARTNER";
            }
        }

        // The room changed: a pause (mine or my partner's) opens my pause screen; the countdown closes it (unless Settings or the
        // feedback form is open: then my mech stays muted until I close it) and drops presses made before the pause.
        void RoomEdges()
        {
            var now = RoomPause;
            var e = CoopPauseRules.OnRoom(lastRoom, now, IsPaused, KeysTaken);
            lastRoom = now;
            if (e.OpenMenu) { SetLocalPause(true); closeAfterCard = false; }
            if (e.ClearLatched) run.Input.ClearLatched();   // into the countdown and again out of it: nothing pressed before tick N+1 lands (EX-3)
            if (e.CloseLater && Metr0niks.Feedback.FeedbackModal.OwnsKeys) closeAfterCard = true;   // Settings keeps its old rule: the menu stays
            if (CoopPauseRules.CloseAfterCard(closeAfterCard, Metr0niks.Feedback.FeedbackModal.OwnsKeys, IsPaused, now)) { closeAfterCard = false; e.CloseMenu = true; }
            else if (closeAfterCard && (!IsPaused || now == PauseState.Paused)) closeAfterCard = false;
            if (e.CloseMenu) { if (pause != null && pause.Confirming) pause.SetConfirm(false); SetLocalPause(false); }
        }
        bool closeAfterCard;

        /// Settings or the feedback modal holds the keyboard: screens under it read no keys and the room's resume does not unmute my mech.
        public bool KeysTaken => KeysTakenBy(SettingsOpen);
        public static bool KeysTakenBy(bool settingsOpen) => settingsOpen || Metr0niks.Feedback.FeedbackModal.OwnsKeys;

        void CameraFor(Phase ph)
        {
            var cam = run.Cam;
            orbit += Time.unscaledDeltaTime * 4f;
            bool covered = (ph == Phase.Title && title.Backdrop.CoversScreen) || (ph == Phase.CityMap && cityMap.CoversScreen) || (ph == Phase.Lobby && lobby != null && lobby.CoversScreen);   // UI S4: the 3D camera is off while the title loop (or its poster) or the city map (GDD-D230, its own camera) fills the screen
            if (cam.enabled == covered) cam.enabled = !covered;
            if (ph == Phase.Title) { title.Backdrop.Place(cam, GaragePos, orbit); if (GarageMech != null) GarageMech.Turntable.rotation = Quaternion.Euler(0, 160f, 0); return; }
            if (ph == Phase.Garage || ph == Phase.Splash || ph == Phase.CityMap || ph == Phase.RestStop || ph == Phase.Collection)
            {
                // UI S4: the front view framed like canon garage-bay-v1 (the title's diorama from the front), with a slow breathing drift
                float t = Time.unscaledTime;
                Garage.GarageStage.FrontPose(GaragePos, t, GarageMech != null ? GarageMech.CamNudge : Vector3.zero, out var pos, out var rot);   // eases toward the chosen slot
                cam.transform.SetPositionAndRotation(pos, rot);
                cam.fieldOfView = Garage.GarageStage.FrontFov;
                if (GarageMech != null) GarageMech.Turntable.rotation = Quaternion.Euler(0, GarageMech.TurnYaw(t), 0);   // the frame sways on its turntable, front to the lens; the player can turn it (GarageMech)
                return;
            }
            // the report and the lobby: a slow orbit over the district
            TitleBackdrop.Pose(TitleBackdrop.Mode.CityOrbit, GaragePos, orbit, out var p, out var r, out var f);
            cam.transform.SetPositionAndRotation(p, r); cam.fieldOfView = f;
        }

        // the garage: the frame in a built workshop (Runtime/Garage), high over the district; shown in the Garage phase only
        void BuildGarageStage()
        {
            garageRoot = new GameObject("garage").transform;
            garageRoot.SetParent(transform, false);
            garageRoot.position = GaragePos;
            Garage.GarageStage.Build(garageRoot);                  // the built ink workshop (kr0 2026-11-02: not a floating platform)
            GarageMech = Garage.GarageMech.Create(garageRoot);    // the frame on the gantry shows the fitted and previewed parts (GarageScreen drives it)
            GarageMech.Show(Loadout.Starter(), Slot.ArmR, false);
        }

        // ---- pause (ink PauseScreen, with the mission note and the save code) and Settings (SettingsScreen)

        public PauseScreen Pause => pause;
        public int LocalSlot => run != null ? run.LocalIdx : 0;   // the report reads this pilot's waves (U1)
        /// The report's numbers, taken the moment the raid ends (round 2, review item 7): a teardown or a disconnect after it (LocalIdx back to
        /// 0) cannot swap in another pilot's waves.
        public Ui.ReportScreen.Snap LastReport { get; private set; }
        /// The last raid ended through EndBankingNothing (a dev raid, dev campaign or dev room): the receipt's shortfall is a dev mission, not a Sweep share.
        public bool LastBankedNothing { get; private set; }
        void SnapReport() { LastBankedNothing = false; if (run != null && run.Raid != null) LastReport = Ui.ReportScreen.Snapshot(run.Raid, run.LocalIdx); }

        void ShowPause(bool on)
        {
            if (pause == null) return;
            if (on != pause.gameObject.activeSelf) { pause.Show(on); pauseFillT = 0; }
            if (on && (pauseFillT -= Time.unscaledDeltaTime) <= 0) { pause.Fill(run.Raid, run.LocalIdx, run.NetLive && !RoomPaused, PausedByName); pauseFillT = 0.25f; }   // a refused co-op pause keeps running under the menu
        }

        /// Settings (SettingsScreen, uGUI): one screen for the title and the pause. Setting it false closes and saves.
        public bool SettingsOpen
        {
            get => settings != null && settings.IsOpen;
            set
            {
                if (settings == null || value == settings.IsOpen) return;
                if (value)
                {
                    settings.Closed = RefocusAfterSettings;
                    settings.Open(run != null && run.NetLive && !RoomPaused);   // the light dim only while the raid runs under it
                }
                else settings.Close();
            }
        }


        void RefocusAfterSettings()
        {
            var es = UnityEngine.EventSystems.EventSystem.current;
            var back = Phase == Phase.Raid ? pause.SettingsButton.gameObject : title.SettingsWord.gameObject;
            if (es != null && back.activeInHierarchy) es.SetSelectedGameObject(back);
        }

        public SettingsScreen Settings => settings;
        public TitleScreen Title => title;
        public DropSplash Splash => splash;
        public ReportScreen Report => report;
        public GarageScreen GarageUi => garage;   // the garage screen (UiFeel binds to it)
        public CollectionScreen CollectionUi => collection;

        // ---- the collection (GDD-D140 posters, GDD-D141 monsters, TDD-D45; Proposed). Views only: the masks are read from the save.

        CollectionScreen collection; Phase collectionFrom = Phase.Title;
        /// The save's poster and bestiary masks when the last raid dropped in (-1: no raid since the campaign was made or loaded). The report's
        /// NEW row and the collection's NEW stickers are what the bank added since then.
        public int PostersBefore = -1, BestiaryBefore = -1;
        int postersAck, monstersAck;   // the bits the collection screen has shown since that raid (a NEW sticker shows once)
        /// The cuts and monsters the last raid banked that the collection screen has not shown yet.
        public int UnseenPosters => Campaign == null || PostersBefore < 0 ? 0 : Campaign.Save.Records.Posters & ~PostersBefore & ~postersAck;
        public int UnseenMonsters => Campaign == null || BestiaryBefore < 0 ? 0 : Campaign.Save.Records.Bestiary & ~BestiaryBefore & ~monstersAck;
        /// The cuts and monsters the last raid added to the collection (the report's NEW row and strip; since I3 and kr0 2026-11-23 a death keeps what the raid filed at the tear or the kill; 0 after a dev raid).
        public int NewPostersLastRaid => Campaign == null || PostersBefore < 0 ? 0 : Campaign.Save.Records.Posters & ~PostersBefore;
        public int NewMonstersLastRaid => Campaign == null || BestiaryBefore < 0 ? 0 : Campaign.Save.Records.Bestiary & ~BestiaryBefore;

        /// The bonuses the save owed when the last raid dropped in (I3: cuts filed in a lost raid; -1 as PostersBefore).
        public int OwedBefore = -1;

        /// I3 (kr0's web report row I3): the cuts the local pilot has torn this raid (and, kr0 2026-11-23, the monsters it has killed) join the collection the moment they are torn, so a
        /// death, a lost raid or a quit keeps them; the new-poster bonus stays owed until an extract banks it (Campaign.CollectTorn). Nothing
        /// for a raid that banks nothing (a dev raid, a dev `convoy`/`strike`, a dev campaign or room: NothingBankedNote) or one a dev
        /// switch touched (Raid.Dev.Any, as CampaignExtensions.Collected). Co-op: each machine files its own pilot's tears. Polled each raid
        /// frame and once more at the end; a save write only when the collection grew.
        public void CollectTorn()
        {
            if (Campaign == null || run == null || run.Raid == null) return;
            var raid = run.Raid;
            if (raid.Dev.Any) raidDevSeen = true;   // latched: toggling the switch off again does not file the tears (review finding 4)
            if (CollectsNothing(raid, RaidOp.IsOp, IsDevCampaign, RaidDevRoom, raidDevSeen)) return;
            bool grew = Campaign.CollectTorn(raid.PropagandaCuts(run.LocalIdx));
            grew |= Campaign.CollectKilled(CampaignExtensions.KillsFiled(raid, run.LocalIdx));   // kr0 2026-11-23: monsters follow posters (filed at the kill; no bonus)
            if (grew) Save(Campaign.Save);
        }

        /// GDD-D240: the Relink spike fired in this solo raid (Mech.RelinkUsed): drop it from the save now, so a lost mission, a quit or a crash after
        /// it cannot keep it (GDD-D162 (6)). A co-op raid never gives a charge, so there is nothing to spend there.
        void SpendRelinkIfFired()
        {
            if (Campaign == null || run == null || run.Raid == null || run.NetLive) return;
            var ms = run.Raid.Mechs; int i = run.LocalIdx;
            if (i < 0 || i >= ms.Count || !ms[i].RelinkUsed) return;
            if (Campaign.SpendRelink()) Save(Campaign.Save);
        }

        /// True when the raid on now files nothing at the tear or the kill (CollectsNothing with this raid's dev latch); the feel cards read it.
        public bool FilesNothingNow => Campaign == null || run == null || run.Raid == null || raidDevSeen || CollectsNothing(run.Raid, RaidOp.IsOp, IsDevCampaign, RaidDevRoom);

        /// True when this raid's tears file nothing: the same raids that bank nothing (EndBankingNothing), plus a raid a dev switch touched.
        bool raidDevSeen;   // a dev switch was on at any poll of this raid; cleared when a raid drops in (SyncCollection)

        public static bool CollectsNothing(Raid raid, bool isOp, bool devCampaign, bool devRoom, bool devSeen = false)
        {
            if (devSeen) return true;
            bool devConvoy = raid.Spec != null && raid.Spec.Kind != RaidKind.Uplink && !isOp;
            return raid.Dev.Any || NothingBankedNote(raid.Dev.Used || devConvoy, devCampaign, devRoom) != null;
        }

        void ForgetCollectionMarks() { PostersBefore = BestiaryBefore = OwedBefore = -1; postersAck = monstersAck = 0; }

        // The Phase setter's hook: the collection is up in its phase only; a drop-in takes the masks the report and the stickers compare to.
        void SyncCollection()
        {
            if (collection != null) collection.Show(phase == Phase.Collection);
            if (phase == Phase.Raid && Campaign != null) { PostersBefore = Campaign.Save.Records.Posters; BestiaryBefore = Campaign.Save.Records.Bestiary; OwedBefore = Campaign.Save.Records.PostersOwed; Campaign.LastBonusCuts = 0; raidDevSeen = false; postersAck = monstersAck = 0; }
        }

        // Suspend the 3D district & dressing hierarchy whenever a 2D menu / garage plate covers the screen (avoids 8 FPS garage & megablock bleed-through).
        void SyncWorldShown()
        {
            if (run == null) return;
            bool show = WorldShown;
            if (run.DistrictView != null && run.DistrictView.gameObject.activeSelf != show) run.DistrictView.gameObject.SetActive(show);
            if (run.FeelLayer != null && run.FeelLayer.Dressing != null && run.FeelLayer.Dressing.gameObject.activeSelf != show) run.FeelLayer.Dressing.gameObject.SetActive(show);
        }

        /// Opens the collection (the title's small words, the garage's button via CollectionScreen.Open). Esc and BACK return there.
        public void ShowCollection()
        {
            if (collection == null || Phase == Phase.Collection || Phase == Phase.Raid) return;
            collectionFrom = Phase == Phase.Title ? Phase.Title : Phase.Garage;
            garageRoot.gameObject.SetActive(true); run.Paused = true; run.CameraFree = true; SetHud(false);
            title.Show(false); splash.Show(false); garage.Show(false); report.Show(false); lobby.Show(false);
            Phase = Phase.Collection;
            Cursor.lockState = CursorLockMode.None;
        }

        /// Back from the collection: its NEW stickers count as seen; the garage keeps its seed (as back from the splash).
        public void CloseCollection()
        {
            if (Phase != Phase.Collection) return;
            if (Campaign != null) { postersAck |= Campaign.Save.Records.Posters; monstersAck |= Campaign.Save.Records.Bestiary; }
            if (collectionFrom == Phase.Title) ShowTitle(); else { keepSeed = true; ShowGarage(); }
        }

        void LoadSettings()
        {
            Volume = PlayerPrefs.GetFloat(VolumeKey, 1f); Music = PlayerPrefs.GetFloat(Feel.HlMusic.Key, Feel.HlMusic.DefaultVolume); MouseSensitivity = PlayerPrefs.GetFloat(MouseKey, MouseDefault); InvertY = PlayerPrefs.GetInt(InvertKey, 0) == 1;
            Effects = PlayerPrefs.GetFloat(EffectsKey, 1f);
            CameraIndex = CameraViews.Load();
            Diag.DiagHost.Ensure(gameObject);   // the monitor, the perf log and the bug report live on this object; VSync and render scale go on screen
        }

        public void SaveSettings()
        {
            PlayerPrefs.SetFloat(VolumeKey, Volume); PlayerPrefs.SetFloat(Feel.HlMusic.Key, Music); PlayerPrefs.SetFloat(MouseKey, MouseSensitivity); PlayerPrefs.SetInt(InvertKey, InvertY ? 1 : 0);
            PlayerPrefs.SetFloat(EffectsKey, Effects); PlayerPrefs.SetInt(Feel.FeelSettings.Key, Feel.FeelSettings.Reduced ? 1 : 0); CameraViews.Save(CameraIndex); PlayerPrefs.Save();
        }
    }
}
