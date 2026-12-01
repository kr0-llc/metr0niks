using System;
using System.IO;
using Hardlight.Netplay;
using Hardlight.Runtime.Ui;
using UnityEngine;
using Metr0niks.Core;

namespace Hardlight.Runtime
{
    // The op flow in the game (build plan slice 6a, campaign spec sections 2, 4, 5 and 11). A new save plays op 1, First Light;
    // its extract opens the city map; a picked op runs its route step by step, each raid built from its step (OpFlow.SpecFor: op 2's Convoy,
    // Strike and Uplink run on the Foundry Belt; an op with an unbuilt kind cannot start); rest stops write the checkpoint; a death returns to the garage and
    // the op resumes there. The decisions live in OpFlow (engine-free); this wires them to the phases, the save and the room.
    // The city map and the rest stop are uGUI screens (slice 6b: CityMapScreen, SafehouseScreen).
    public sealed partial class HlGame
    {
        /// The op step the current or last raid was started for (OpStamp.None: a climb raid).
        public OpStamp RaidOp { get; private set; }
        /// Where the report's Continue leads (consumed by ShowGarage).
        public OpAfter NextAfterReport { get; private set; }
        public string LastOpNote;                        // what the last op end did (shown as a banner and logged)
        /// Dev console (`level N`, `restart`, level scenarios, 6a review H2): Drop in plays the old climb raid at Save.Level on the chosen
        /// seed, outside the op flow, as before 6a. Cleared by `op N` and `freshsave`.
        public bool DevClimb;
        string banner; float bannerUntil; bool bannerInRaid;   // the op notes (a room op that did not check out in the raid, the extract note after it); real time
        float opStartArmor;                              // this pilot's carried armour when a co-op op raid started (EX-1)

        // ---- the save's folder (TDD-D40, 6a review H1: kr0's real save is written only by a real session that asked for it)

        /// The folder this session's campaign save goes to (HlSaveStore.ResolveDir); null is kr0's real save in a built player only.
        public static string SaveDir()
        {
            string env = null; try { env = Environment.GetEnvironmentVariable(HlSaveStore.EnvSaveDir); } catch (Exception) { }
            return HlSaveStore.ResolveDir(SaveDirOverride, Environment.GetCommandLineArgs(), env, AutomatedRun, Application.isEditor, HlSaveStore.UseRealSaveInEditor);
        }
        // A game built without Start (an EditMode test's AddComponent) gets its store on first use, never kr0's folder in a test run.
        void EnsureStore() { if (Store == null) Store = new HlSaveStore(SaveDir()); }
        static bool AutomatedRun => Application.isBatchMode || Feel.AudioGate.TestRun || Feel.AudioGate.Automated;

        /// Dev console "freshsave" (the console sandboxes the session first): a brand-new campaign; the old file is kept as a timestamped backup.
        public string FreshSave()
        {
            if (Phase == Phase.Raid) return "leave the mission first";
            DevClimb = false;
            NewCampaign(); Campaign.Save.Opening = Opening.ConsoleFresh; Save(Campaign.Save);   // QA-5: untrained, so First Light trains
            ShowGarage();
            return "fresh campaign: First Light is next" + (PersistCampaign && Store != null ? " (save folder " + Store.Dir + ")" : " (save code only; `code` prints it)");
        }

        // ---- GDD-D213: First Light's training (RaidTutorial)

        /// The raid now trains and its beats are running (the pause's SKIP TRAINING row and the HUD's hint read it).
        public bool Training => Phase == Phase.Raid && run != null && run.Raid != null && run.Raid.TutActive && !run.NetLive;

        /// SKIP TRAINING (the pause row): the beats end now (Raid.SkipTutorial, solo between ticks: co-op never trains), the Trained bit is
        /// set and saved, and the raid resumes.
        public void SkipTraining()
        {
            if (!Training) return;
            run.Raid.SkipTutorial();
            TrainedTick();
            SetPaused(false);
        }

        /// Marks Opening.Trained once the beats ended or were skipped, or once a training raid ends any way (a loss plays the plain Liberation
        /// next time, GDD-D213 (4)). Every frame of a raid; a no-op once the bit is set.
        void TrainedTick()
        {
            var r = run != null ? run.Raid : null;
            if (Campaign == null || r == null || !r.TutOn || Campaign.OpeningHas(Opening.Trained)) return;
            if (!r.TutFinished && !ended && r.State == Hardlight.Sim.RaidState.Playing) return;
            Campaign.MarkOpening(Opening.Trained); Save(Campaign.Save);
        }

        // ---- solo: what Drop in plays

        // Called first thing in DropIn. False: no raid starts (the city map or a rest stop opened instead).
        bool PrepareSoloDrop(out OpStamp stamp)
        {
            stamp = OpStamp.None;
            ResolveHeldCoop();   // round 4: never rejoined, so a solo raid resolves it first
            if (DevClimb) { RaidOp = OpStamp.None; return true; }   // the dev climb raid (H2)
            var d = OpFlow.SoloDrop(Campaign, PendingSeed, out stamp);   // the roll, never a typed seed, becomes the seed base (EX-6)
            if (d == OpFlow.Drop.CityMap) { RaidOp = OpStamp.None; ShowCityMap(); return false; }
            if (d == OpFlow.Drop.RestStop) { RaidOp = OpStamp.None; Save(Campaign.Save); ShowRestStop(); return false; }
            RaidOp = stamp;
            return true;
        }

        // An op step's raid seed (EX-6, review M1/M3): RaidSeed(OpSeed, step), solo and co-op; a typed seed only on a Sweep.
        int OpSeed(OpStamp s) => OpFlow.SeedFor(Campaign, s, PendingSeed, SeedIsTyped ? ChosenSeed : (int?)null);

        /// GDD-D185: the modifiers op step s rolls (MissionMods, on its own stream: the raid seed and every placement stay put).
        LevelPlan OpPlan(OpStamp s) => OpFlow.PlanFor(Campaign, s, PendingSeed);

        /// The modifiers the next Drop in plays, for the drop splash: the op step's roll (GDD-D185), else the dev climb's draw at the chosen
        /// seed and level. Null when Drop in opens the city map or a rest stop instead.
        public LevelPlan NextRaidPlan()
        {
            var next = NextRaidPreview(); if (!next.HasValue) return null;
            var s = NextRaidStamp();
            return s.IsOp ? OpPlan(s) : LevelPlan.For(next.Value.seed, next.Value.level);
        }

        /// What the next Drop in plays, for the garage and the drop splash (review M6): an op step's seed and alert, else the chosen seed at
        /// the climb level. Null when Drop in opens the city map or a rest stop instead.
        public (int seed, int level, string what)? NextRaidPreview()
        {
            if (Campaign == null) return null;
            if (DevClimb || Campaign.Progress == null) return (ChosenSeed, Campaign.Save.Level, null);
            var s = NextRaidStamp();
            if (!s.IsOp) return null;
            return (OpSeed(s), Math.Max(1, Math.Min(Campaign.Rules.MaxLevel, s.Alert)), $"OP {s.OpId} {OpFlow.OpName(s.OpId).ToUpperInvariant()} · STEP {s.Step + 1} {OpFlow.Name(s.Kind).ToUpperInvariant()}");
        }

        /// The op step the next Drop in plays (the drop splash names it, ASSET-055 r5): this pilot's op step, or First Light on a save that
        /// has not taken it. None for the dev climb, a rest stop, or when Drop in opens the city map.
        public OpStamp NextRaidStamp()
        {
            if (Campaign == null || DevClimb) return OpStamp.None;
            var p = Campaign.Progress; if (p == null) return OpStamp.None;
            if (p.InOp) return Campaign.AtRestStop ? OpStamp.None : OpFlow.Current(Campaign);
            if (!p.IsDone(Ops.FirstLight)) return new OpStamp { OpId = Ops.FirstLight, Step = 0, Kind = Ops.Get(Ops.FirstLight).Route[0], Alert = Ops.Get(Ops.FirstLight).Alert };   // GDD-D210: First Light, the Liberation
            return OpStamp.None;
        }

        // The in-raid mark's op stamp (EX-7): a crash loses only this pilot's own op (GDD-D158 (4)).
        void BeginRaidMark(int seed)
        {
            if (RaidOp.IsOp) Campaign.BeginRaid(seed, RaidOp.OpId, RaidOp.Step); else Campaign.BeginRaid(seed, -1, 0);
        }
        /// <summary>Tests (no scene): stamps the raid as DropIn and StartNetDrop do, for this op step.</summary>
        public void BeginRaidMark(OpStamp op, int seed) { RaidOp = op; BeginRaidMark(seed); }

        // ---- the op's Crackdown meter (GDD-D158, Accepted by kr0 2026-11-21)

        /// <summary>The meter a raid of this stamp ends into (Campaign.EndCrack): the op's id for an op raid (only a pilot whose own op it is takes
        /// it, EX-2), -1 the climb's clock for a solo or hosted climb, 0 none for a guest in a climb room (a free raid touches neither).</summary>
        public static int CrackOpFor(OpStamp op, bool netGuest) => op.IsOp ? op.OpId : netGuest ? 0 : -1;
        bool NetGuestNow => run != null && run.NetLive && Link != null && Link.Host == null;

        /// <summary>A mission's end meter: called first in OnExtracted and EndByDeath, after EndDevRaid (a raid that banks nothing keeps no meter
        /// either), before the extract or the loss is applied: the raid's end meter becomes this op's (every pilot whose op is the room's takes
        /// the room's same end meter, EX-2), or the climb's. A lost op then starts it over at 0 (Campaign.LoseOp). Returns the raid's gain (the
        /// report's +N), 0 when no meter took it.</summary>
        public int BankCrackdown(Hardlight.Sim.Raid raid)
        {
            LastCrackReset = false;
            if (Campaign == null || raid == null) return 0;
            bool set = Campaign.EndCrack(CrackOpFor(RaidOp, NetGuestNow), raid.CrackdownPts, raid.CrackdownResets);   // GDD-D208 (EX-5/GF-5): a LIBERATED extract resets the op's meter
            if (RaidOp.IsOp) Campaign.EndOpTime(RaidOp.OpId, raid.Tick);   // GDD-D234: the mission's time joins the op timer (this pilot's own op only)
            LastCrackReset = set && raid.CrackdownResets && RaidOp.IsOp;
            return set ? raid.CrackdownGained : 0;
        }
        void BankCrackdown() => BankCrackdown(run != null ? run.Raid : null);
        /// <summary>The last BankCrackdown reset this pilot's own op meter (a LIBERATED extract of this pilot's op; the report's CRACKDOWN RESET stamp, GF-3).</summary>
        public bool LastCrackReset { get; private set; }

        /// <summary>GDD-D158 round 4 (EX-1, EX-2): applies the host's recorded result of this pilot's last raid in the room (OpFlow.RoomEnd) to
        /// the in-raid mark a drop or a crash left, saves, and says so. False when it did not match this pilot's mark.</summary>
        public bool ApplyRoomEnd(byte end, int op, int step, int crack = 0)
        {
            if (Campaign == null || !OpFlow.RoomEnd(Campaign, end, op, step, crack, out var note)) return false;
            Save(Campaign.Save);
            Toast = note;
            if (Link != null) Link.Toasts.Push(note, NetLink.Now, end == NetHost.EndLost);
            return true;
        }
        // Takes the result the host sent on this pilot's Welcome, if any, and applies it. True when it changed the save.
        bool TakeRoomEnd() { var cl = Link != null ? Link.Client : null; return cl != null && cl.TakeRoomEnd(out var e, out var op, out var st, out var cr) && ApplyRoomEnd(e, op, st, cr); }

        /// <summary>Round 4/5: a held co-op mark the pilot never rejoined for (kr0: a crash is a wipe) is resolved as lost before a solo
        /// drop, a pick on the city map or leaving the op. True when it resolved one.</summary>
        public bool ResolveHeldCoop()
        {
            if (Campaign == null || !Campaign.CoopEndPending) return false;
            Campaign.ResolveInterrupted(); Save(Campaign.Save); Toast = "Your cut-off co-op mission counts as lost.";
            return true;
        }

        // The host's side: how the room's raid ended, for a guest who dropped or crashed and rejoins (NetHost.RecordEnd). Before EndRaid.
        void RecordRoomEnd(byte end) { if (run != null && run.NetLive && Link != null && Link.Host != null) Link.Host.RecordEnd(end, run.Raid != null ? run.Raid.CrackdownPts : 0); }

        /// <summary>GDD-D158 (4), exploit-hunter EX-1: a mission someone else ended (the host left, the room ended without this pilot): no death,
        /// no loss and no meter: this pilot's op stays as it was at the mission's start. The in-raid mark clears so a restart is no crash.</summary>
        public void KeepOpAfterRoomEnd()
        {
            if (Campaign == null) return;
            Campaign.Save.InRaid = false; Campaign.Save.InRaidCoop = false; Save(Campaign.Save);   // round 5: both marks together
        }

        // After run.Restart (solo) or the net start: the carried armour (solo only).
        void AfterOpStart(bool solo)
        {
            if (!RaidOp.IsOp) return;
            if (solo && run.Raid != null && run.Raid.Mechs.Count > 0)
            {
                // the raid has not ticked yet; RaidSpec has no start-armour input (kr0 2026-11-18: no start floor), so the flow sets it here (solo only)
                var m = run.Raid.Mechs[0];
                m.Armor = Mathf.Clamp(OpFlow.StartArmor(Campaign), 1f, m.MaxArmor);
            }
        }

        void ShowBanner(string text, bool inRaid) => ShowOpNote(text, inRaid, Time.unscaledTime);

        // ---- the end of an op raid (called from OnExtracted and EndByDeath)

        void OpExtracted()
        {
            int idx = run.LocalIdx;
            var res = OpFlow.Result(run.Raid, idx, RaidOp, true);
            res.Coop = run.NetLive;   // a co-op raid (OpFlow and the campaign read it)
            if (run.NetLive) res.ArmorEnd = OpFlow.CoopArmorEnd(opStartArmor, res.Taken, res.ArmorEnd);   // EX-1: a co-op raid started full
            bool alive = !run.Raid.Mechs[idx].Dead;
            CreditsScreen.Arm(this, Campaign, RaidOp, run.NetLive);   // GDD-D223: this extract may take op 1 for the first time
            NextAfterReport = OpFlow.Extracted(Campaign, RaidOp, res, alive, out LastOpNote);
            if (LastOpNote != null)
            {
                Debug.Log("[Hardlight] op extract: " + LastOpNote);
                ShowBanner(LastOpNote, false);
                if (run.NetLive && Link != null) Link.Toasts.Push(LastOpNote, NetLink.Now, false);
            }
        }

        void OpLost() { NextAfterReport = OpFlow.Lost(Campaign, RaidOp); LastOpNote = null; }

        // ShowGarage's hook: after the report, the city map or the rest stop instead of the garage (solo garage only; a co-op room
        // keeps its co-op garage and lobby). Returns true when it opened something else.
        bool RouteAfterReport()
        {
            var next = NextAfterReport; NextAfterReport = OpAfter.Garage;
            if (next == OpAfter.CityMap && CreditsScreen.TakeDue(this)) { ShowCityMap(); CreditsScreen.Roll(this); return true; }   // GDD-D223: the credits over the map, once
            if (next == OpAfter.CityMap) { ShowCityMap(); return true; }
            if (next == OpAfter.RestStop && Campaign.AtRestStop) { ShowRestStop(); return true; }
            return false;
        }

        // ---- the phases

        // The dev views bypass never outlives a play session (domain reload may be off).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetDevViewsBypass() => OpFlow.DevViewsBypass = false;

        public void ShowCityMap()
        {
            if (Campaign == null) NewCampaign();
            if (CoopMapLive) { OpenCoopMap(); return; }    // in a room the map is the room's (slice D, GDD-D232)
            coopMap = false;
            ShowOpPhase(Phase.CityMap);
        }

        /// GDD-D153: the type of the Unknown stop this pilot stands on (Chapel, Night Bazaar, the Defector), or null at a mission. In co-op every
        /// stop is a Chapel (GDD-D153 (10)). The stop screen titles itself by it (Stops.Title).
        public StopType? CurrentStop => Campaign != null ? Campaign.CurrentStopFor(StopIsCoop) : null;
        /// GDD-D153 (10): this visit to the stop plays as co-op (a Chapel: repair, no vows). Decided once, on arrival (ArriveAtStop), never
        /// re-read from the live link, so the title, repair and vows of one visit always agree (review 2026-11-20 item 2). Not saved.
        public bool StopIsCoop { get; private set; }
        /// Arrival at a stop: fixes StopIsCoop for this visit. ShowRestStop passes whether a co-op link is up; tests call it directly.
        public void ArriveAtStop(bool coop) => StopIsCoop = coop;
        /// The vows this visit offers (none in co-op), for the stop screen.
        public VowDef[] StopVowOffer() => Campaign != null ? Campaign.VowOffer(StopIsCoop) : null;

        public void ShowRestStop()
        {
            if (Campaign == null || !Campaign.AtRestStop) { ShowGarage(); return; }
            ArriveAtStop(InCoop || (Link != null && Link.Feed != null));   // the stop screen's co-op line reads the same link
            if (Campaign.SeeSafehouse(StopIsCoop)) Save(Campaign.Save);   // GDD-D144: the vows shown at a Chapel and its art join the collection now (none on a dev campaign)
            ShowOpPhase(Phase.RestStop);
        }

        void ShowOpPhase(Phase ph)
        {
            garageRoot.gameObject.SetActive(ph != Phase.CityMap); Phase = ph; run.Paused = true; run.CameraFree = true; SetHud(false);   // GDD-D230: the map is its own hologram world; the garage diorama rests under it
            title.Show(false); splash.Show(false); garage.Show(false); report.Show(false); lobby.Show(false);
            Cursor.lockState = CursorLockMode.None;
        }

        /// City map: start or resume op id (one op at a time: another op in progress must be left first). Null, or why not.
        public string PickOp(int id)
        {
            ResolveHeldCoop();   // round 5: a held co-op mark never blocks the map (StartOp refuses in a raid)
            var p = Campaign.Progress;
            bool resume = p != null && p.InOp && p.Op == id;   // the op in progress plays on from its step: StartOp would rewind it to the checkpoint
            if (Ops.Get(id) != null && !Ops.DistrictBuilt(Ops.Get(id).District)) return OpFlow.NotBuiltLine(id);   // GDD-D153 (1): never resume an op whose district is not built (a hand-made code)
            if (Ops.Startable(id) && !OpFlow.Playable(id)) return OpFlow.ComingSoonLine(id);   // release gate: no Convoy or Strike without its views (start or resume); dev `op N` bypasses
            var err = resume ? null : Campaign.StartOp(id, PendingSeed);   // never a typed seed as the seed base (EX-6)
            if (err != null) return err;
            DevClimb = false;
            Save(Campaign.Save);
            if (Campaign.AtRestStop) ShowRestStop();
            else if (PickShowsSplash(Link != null && Link.Feed != null, NextRaidPreview().HasValue)) ShowSplash();   // deep playtest 2026-11-23: a solo START or RESUME shows the drop splash (condition, twist; GDD-D185 (6)); it runs DropIn on a key or its timer
            else DropIn();
            return null;
        }

        /// City map START or RESUME: through the drop splash for a solo raid, straight to DropIn in co-op or when no raid is next.
        public static bool PickShowsSplash(bool coopLink, bool raidNext) => !coopLink && raidNext;

        /// City map: leave the op in progress (plan 16.11). Null, or why not.
        public string LeaveCurrentOp() { ResolveHeldCoop(); var err = Campaign.LeaveOp(); if (err == null) Save(Campaign.Save); return err; }

        /// The next step's name in capitals ("UPLINK RAID") while the op waits at a stop; null otherwise. The title's CONTINUE wears it.
        public string NextStepLabel()
        {
            var c = Campaign; var op = c != null ? c.CurrentOp : null;
            if (op == null || !c.AtRestStop) return null;
            return StopFeel.RouteName(op.Route[System.Math.Min(c.Progress.Step + 1, op.Route.Length - 1)]).ToUpperInvariant();
        }

        /// Rest stop: move on to the next step and drop into it.
        public string ContinueFromRestStop()
        {
            var err = Campaign.LeaveRestStop(StopIsCoop);
            if (err != null) return err;
            Save(Campaign.Save);
            if (PickShowsSplash(Link != null && Link.Feed != null, NextRaidPreview().HasValue)) ShowSplash();   // GF-1: the same splash rule as the city map's START
            else DropIn();
            return null;
        }

        /// Rest stop: SAVE & QUIT. The op is saved at this stop (on disk when PersistCampaign is on; the resume code carries it either way).
        public string QuitAtRestStop()
        {
            var err = Campaign.QuitAtRestStop(StopIsCoop);   // EX-1: a co-op visit closes the stop's solo choice
            if (err != null) return err;
            Save(Campaign.Save);
            Toast = "Op saved at this stop.";   // kr0 2026-11-30: no save-code button on the stop; the title's CONTINUE names the next step
            ShowTitle();
            return null;
        }

        /// Dev console `persist on|off`: the opt-in disk save (kr0 2026-11-18 chose the resume code only, so it is off by default).
        public string SetPersist(bool on)
        {
            if (on == PersistCampaign) return "disk saves are " + (on ? "on" : "off");
            PersistCampaign = on;
            if (!on) return "disk saves off: the save code carries the campaign";
            EnsureStore();
            if (Campaign != null) Save(Campaign.Save);
            return "disk saves on, folder " + Store.Dir;
        }

        /// Chapel: repair to full, free (kr0 2026-11-23). Night Bazaar (GDD-D153 (5)): to full as far as the bank pays, at the
        /// stall's rate (Campaign.StallArmourPerScrap: 2 armour a scrap, 1 under Tithe).
        public string RepairAtSafehouse()
        {
            int want = Campaign.MaxArmorNow() - Campaign.Progress.CarriedArmor;
            if (CurrentStop == StopType.Bazaar)
            {
                var e = Campaign.StallRepair(Math.Min(want, Campaign.Save.Bank * Campaign.StallArmourPerScrap));
                if (e == null) Save(Campaign.Save);
                return e;
            }
            var err = Campaign.SafehouseRepair(want, StopIsCoop);   // the Chapel repairs for free (kr0 2026-11-23)
            if (err == null) Save(Campaign.Save);
            return err;
        }

        /// Chapel (GDD-D144): take one of the offered vows for the whole campaign. Null, or why not.
        public string TakeVow(int id) { var err = Campaign.TakeVow(id, StopIsCoop); if (err == null) Save(Campaign.Save); return err; }
        /// Chapel (GDD-D144): walk on with no vow; the offer does not come back this run.
        public string SkipVow() { var err = Campaign.SkipVow(StopIsCoop); if (err == null) Save(Campaign.Save); return err; }

        /// The Defector (GDD-D158 (6)): Expunge records, -1,000 Crackdown. Null, or why not. Solo only (a co-op stop is a Chapel).
        public string TakeExpunge() { if (StopIsCoop) return "no deal is offered here"; var err = Campaign.TakeExpunge(); if (err == null) Save(Campaign.Save); return err; }
        /// The Defector (GDD-D158 (5)): Stolen plans for the offered unit type (Stops.Unit), +1,250 Crackdown. Null, or why not.
        public string TakePlans(int unit) { if (StopIsCoop) return "no deal is offered here"; var err = Campaign.TakePlans(unit); if (err == null) Save(Campaign.Save); return err; }
        /// The Defector: walk on with no deal.
        public string WalkOnFromDefector() { if (StopIsCoop) return "no deal is offered here"; var err = Campaign.WalkOnFromDefector(); if (err == null) Save(Campaign.Save); return err; }

        /// The Night Bazaar (GDD-D153 (7)): buy the good on stall card `slot`; malfunction says the Netsight install surged. Null, or why not.
        public string BuyAtStall(int slot, out bool malfunction)
        {
            malfunction = false;
            if (StopIsCoop) return "the stall is closed";
            var err = Campaign.BuyAtStall(slot, out malfunction);
            if (err == null) Save(Campaign.Save);
            return err;
        }
        /// The Night Bazaar: walk on; the stall closes for this visit, repair stays open.
        /// GDD-D240: the Night Bazaar's Relink spike card: pay and carry one (solo only).
        public string BuyRelink() { if (StopIsCoop) return "the stall is closed"; var err = Campaign.BuyRelink(); if (err == null) Save(Campaign.Save); return err; }
        public string WalkOnFromStall() { if (StopIsCoop) return "the stall is closed"; var err = Campaign.WalkOnFromStall(); if (err == null) Save(Campaign.Save); return err; }

        // The rules a solo raid plays under (DropIn): the vows this save holds, over the dev profile when one is set (GDD-D144), then the
        // exposed types (GDD-D153 (8)) and this op's Crackdown meter as the start (GDD-D158; Campaign.StopRules). Null (the
        // run's own default) when none of them applies.
        public RulesProfile SoloRaidRules(RulesProfile kept)
        {
            var r = kept;
            if (Campaign.Save.Vows != 0) r = kept == null ? Campaign.VowedRules : Vows.Apply(kept, Campaign.Save.Vows);
            var withStops = Campaign.StopRules(r);
            return ReferenceEquals(withStops, r ?? Campaign.Rules) ? r : withStops;
        }

        // ---- co-op: the room plays the host's op step and alert (campaign spec section 11)

        /// The host's op as the room shows it; also sent to the guests in the lobby.
        public OpStamp RoomOp() => Campaign != null ? OpFlow.RoomOp(Campaign) : OpStamp.None;

        Action pushRoomOp; bool opSpecSet; Func<LevelPlan> roomPlan;

        // GDD-D185 (5): the modifiers of the op step the host last stamped on the room (NetHost.SetOp), or null (no op: the climb's draw).
        LevelPlan RoomPlan()
        {
            var h = Link != null ? Link.Host : null;
            if (h == null || h.OpId <= 0 || Campaign == null) return null;
            return OpPlan(new OpStamp { OpId = h.OpId, Step = h.OpStep, Kind = (StepKind)h.OpKind, Alert = h.OpAlert });
        }

        /// Set by the dev console when `convoy` or `strike` is chosen in a co-op lobby; PushRoomOp then leaves that spec alone until the raid starts (the spec is taken then).
        public bool DevSpecPending;
        public static bool DevSpecWins(Hardlight.Sim.RaidSpec pending, bool devFlag) => devFlag && pending != null;

        // The host's room op and its step seed, pushed on every change (NetTick, every frame in the lobby; SetOp is a no-op when nothing
        // changed) and once more as the raid is set up (NetHost.BeforeRaid), so host and guests stamp the same step (review M2/M4).
        void PushRoomOp()
        {
            if (Link == null || Link.Host == null || Campaign == null) return;
            var h = Link.Host;
            if (pushRoomOp == null) pushRoomOp = PushRoomOp;   // one delegate, not one a frame
            h.BeforeRaid = pushRoomOp;
            if (roomPlan == null) roomPlan = RoomPlan;     // GDD-D185 (5): the host's roll is the room's; asked once as the raid is set up, it rides the Setup to every guest
            h.PlanSource = roomPlan;
            if (DevSpecPending && (run == null || run.Spec == null)) DevSpecPending = false;   // the raid took the dev spec: back to the room op
            if (DevSpecWins(run != null ? run.Spec : null, DevSpecPending)) { h.SetOp(0, 0, 0, 0); return; }   // a dev `convoy`/`strike` set in the lobby wins until that raid starts (op 2 co-op H1): it is a dev raid, no op stamp
            var s = RoomOp();
            if (s.IsOp) { run.Spec = OpFlow.SpecFor(Campaign, s); opSpecSet = true; }   // the host's step spec rides the Setup wire (SpecSource); guests build the same raid
            else if (opSpecSet) { run.Spec = null; opSpecSet = false; }
            h.SetOp(s.OpId, s.Step, (byte)s.Kind, s.Alert);
            h.SetLocalCrack(s.IsOp ? s.OpId : -1, Math.Max(0, Campaign.CrackFor(s.IsOp ? s.OpId : -1)));   // GDD-D158: the host's meter for the room's op, or its climb clock
            h.OpTicks = s.IsOp ? Campaign.OpTicksFor(s.OpId) : 0;   // GDD-D234: the host's op timer rides the Setup (protocol 117)
            if (s.IsOp) h.Seed = OpSeed(s);                // the step's own seed, not the garage roll (review M1, EX-6)
        }

        // At the net start, before BeginRaid: every machine (the host too) reads the op the room's last Lobby message carried, checks it
        // against the setup (EX-8), and this pilot's own op joins or moves on from its rest stop.
        void PrepareNetOp(RaidSetup setup)
        {
            int id, step, alert; byte kind;
            if (Link.Host != null) { var h = Link.Host; id = h.OpId; step = h.OpStep; kind = h.OpKind; alert = h.OpAlert; }
            else { var c = Link.Client; id = c != null ? c.HostOpId : 0; step = c != null ? c.HostOpStep : 0; kind = c != null ? c.HostOpKind : (byte)0; alert = c != null ? c.HostOpAlert : 0; }
            var s = id > 0 ? OpFlow.CheckRoomStamp(id, step, kind, alert, setup.Level, Campaign.Rules) : OpStamp.None;
            if (id > 0 && !s.IsOp) { ShowBanner("The room's op did not check out: a free raid, your op does not move.", true); Debug.LogWarning($"[Hardlight] room op {id}/{step}/{kind}/{alert} at level {setup.Level} rejected"); }
            OpFlow.JoinRoomOp(Campaign, s, PendingSeed);
            RaidOp = s;
            opStartArmor = s.IsOp ? Campaign.ArmorNow() : 0f;
        }

        // ---- the op screens (slice 6b: CityMapScreen and SafehouseScreen, uGUI) and the banner

        CityMapScreen cityMap; SafehouseScreen safehouse;

        // The Phase setter's hook: exactly one of the two op screens is up in its phase. Null before Start has built them.
        void SyncOpScreens()
        {
            if (cityMap != null) cityMap.Show(Phase == Phase.CityMap);
            if (safehouse != null) safehouse.Show(Phase == Phase.RestStop);
        }


        // The op note (a room op that did not check out, the extract note after it): a uGUI strip on its own overlay canvas, built on
        // first use (release pass 2026-11-18: it was IMGUI from OnGUI, which the no-IMGUI rule forbids in the player's path).
        GameObject opNoteRoot; UnityEngine.UI.Text opNoteText;
        /// Tests: the op note on screen now, or null.
        public string OpNoteShown => opNoteRoot != null && opNoteRoot.activeSelf ? opNoteText.text : null;
        /// The op note shows while its time runs, in the kind of screen it was posted for (raid or not), never on the title.
        public static bool OpNoteOn(string text, float now, float until, bool postedForRaid, Phase at) => text != null && now < until && (at == Phase.Raid) == postedForRaid && at != Phase.Title;
        /// Posts the op note (the same as the flow's own notes): 6 s in a raid, 8 s on the menus.
        public void ShowOpNote(string text, bool inRaid, float now) { banner = text; bannerInRaid = inRaid; bannerUntil = now + (inRaid ? 6f : 8f); }
        void TickOpNote() => TickOpNote(Time.unscaledTime, Phase);
        /// One frame of the strip at this time and phase (tests call it directly).
        public void TickOpNote(float now, Phase at)
        {
            bool on = OpNoteOn(banner, now, bannerUntil, bannerInRaid, at);
            if (on && opNoteRoot == null)
            {
                opNoteRoot = new GameObject("OpNote", typeof(RectTransform), typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler));
                opNoteRoot.transform.SetParent(transform, false);
                var cv = opNoteRoot.GetComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 900;
                var sc = opNoteRoot.GetComponent<UnityEngine.UI.CanvasScaler>(); sc.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 1f;
                var bg = HlUi.Img(opNoteRoot.transform, "Note", HlUi.Panel, HlUi.Paper, new Vector2(0, 540 - 110), new Vector2(1000, 64), new Vector2(0.5f, 0.5f));
                opNoteText = HlUi.Label(bg.rectTransform, "", 24, HlUi.Ink0, Vector2.zero, new Vector2(960, 60), TextAnchor.MiddleCenter);
            }
            if (opNoteRoot == null) return;
            if (opNoteRoot.activeSelf != on) opNoteRoot.SetActive(on);
            if (on && !ReferenceEquals(opNoteText.text, banner)) opNoteText.text = banner;
        }
    }
}
