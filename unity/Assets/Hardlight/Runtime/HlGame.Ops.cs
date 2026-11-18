using System;
using System.IO;
using Hardlight.Netplay;
using UnityEngine;
using Metr0niks.Core;

namespace Hardlight.Runtime
{
    // The op flow in the game (build plan slice 6a, campaign spec sections 2, 4, 5 and 11). A new save plays op 1, First Light;
    // its extract opens the city map; a picked op runs its route step by step, each raid built from its step (a kind not built yet
    // plays as an Uplink raid in the Undercity, with a toast); rest stops write the checkpoint; a death returns to the garage and
    // the op resumes there. The decisions live in OpFlow (engine-free); this wires them to the phases, the save and the room.
    // The city map and the rest stop are IMGUI placeholders until slice 6b's CityMapScreen and SafehouseScreen.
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
            if (Phase == Phase.Raid) return "leave the raid first";
            DevClimb = false;
            NewCampaign(); ShowGarage();
            return "fresh campaign: First Light is next" + (PersistCampaign && Store != null ? " (save folder " + Store.Dir + ")" : " (resume code only; `code` prints it)");
        }

        // ---- solo: what Drop in plays

        // Called first thing in DropIn. False: no raid starts (the city map or a rest stop opened instead).
        bool PrepareSoloDrop(out OpStamp stamp)
        {
            stamp = OpStamp.None;
            if (DevClimb) { RaidOp = OpStamp.None; return true; }   // the dev climb raid (H2)
            var d = OpFlow.SoloDrop(Campaign, PendingSeed, out stamp);   // the roll, never a typed seed, becomes the seed base (EX-6)
            if (d == OpFlow.Drop.CityMap) { RaidOp = OpStamp.None; ShowCityMap(); return false; }
            if (d == OpFlow.Drop.RestStop) { RaidOp = OpStamp.None; Save(Campaign.Save); ShowRestStop(); return false; }
            RaidOp = stamp;
            return true;
        }

        // An op step's raid seed (EX-6, review M1/M3): RaidSeed(OpSeed, step), solo and co-op; a typed seed only on a Sweep.
        int OpSeed(OpStamp s) => OpFlow.SeedFor(Campaign, s, PendingSeed, SeedIsTyped ? ChosenSeed : (int?)null);

        /// What the next Drop in plays, for the garage and the briefing (review M6): an op step's seed and alert, else the chosen seed at
        /// the climb level. Null when Drop in opens the city map or a rest stop instead.
        public (int seed, int level, string what)? NextRaidPreview()
        {
            if (Campaign == null) return null;
            if (DevClimb) return (ChosenSeed, Campaign.Save.Level, null);
            var p = Campaign.Progress; OpStamp s;
            if (p == null) return (ChosenSeed, Campaign.Save.Level, null);
            if (p.InOp) { if (Campaign.AtRestStop) return null; s = OpFlow.Current(Campaign); }
            else if (!p.IsDone(Ops.FirstLight)) s = new OpStamp { OpId = Ops.FirstLight, Step = 0, Kind = StepKind.Uplink, Alert = Ops.Get(Ops.FirstLight).Alert };
            else return null;
            return (OpSeed(s), Math.Max(1, Math.Min(Campaign.Rules.MaxLevel, s.Alert)), $"OP {s.OpId} {OpFlow.OpName(s.OpId).ToUpperInvariant()} · STEP {s.Step + 1} {OpFlow.Name(s.Kind).ToUpperInvariant()} · ALERT {s.Alert}");
        }

        // The in-raid mark's op stamp (EX-7): a crash loses only this pilot's own step.
        void BeginRaidMark(int seed) { if (RaidOp.IsOp) Campaign.BeginRaid(seed, RaidOp.OpId, RaidOp.Step); else Campaign.BeginRaid(seed, -1, 0); }

        // After run.Restart (solo) or the net start: the carried armour (solo only).
        void AfterOpStart(bool solo)
        {
            if (!RaidOp.IsOp) return;
            if (solo && run.Raid != null && run.Raid.Mechs.Count > 0)
            {
                // the raid has not ticked yet; Raid has no start-armour input until slice 3's RaidSpec, so the flow sets it here (solo only)
                var m = run.Raid.Mechs[0];
                m.Armor = Mathf.Clamp(OpFlow.StartArmor(Campaign), 1f, m.MaxArmor);
            }
        }

        void ShowBanner(string text, bool inRaid) { banner = text; bannerInRaid = inRaid; bannerUntil = Time.unscaledTime + (inRaid ? 6f : 8f); }

        // ---- the end of an op raid (called from OnExtracted and EndByDeath)

        void OpExtracted()
        {
            int idx = run.LocalIdx;
            var res = OpFlow.Result(run.Raid, idx, RaidOp, true);
            if (run.NetLive) res.ArmorEnd = OpFlow.CoopArmorEnd(opStartArmor, res.Taken, res.ArmorEnd);   // EX-1: a co-op raid started full
            bool alive = !run.Raid.Mechs[idx].Dead;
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
            if (next == OpAfter.CityMap) { ShowCityMap(); return true; }
            if (next == OpAfter.RestStop && Campaign.AtRestStop) { ShowRestStop(); return true; }
            return false;
        }

        // ---- the phases (placeholders until slice 6b)

        public void ShowCityMap()
        {
            if (Campaign == null) NewCampaign();
            ShowOpPhase(Phase.CityMap);
        }

        public void ShowRestStop()
        {
            if (Campaign == null || !Campaign.AtRestStop) { ShowGarage(); return; }
            ShowOpPhase(Phase.RestStop);
        }

        void ShowOpPhase(Phase ph)
        {
            garageRoot.gameObject.SetActive(true); Phase = ph; run.Paused = true; run.CameraFree = true; SetHud(false);
            title.Show(false); briefing.Show(false); garage.Show(false); report.Show(false); lobby.Show(false);
            Cursor.lockState = CursorLockMode.None;
        }

        /// City map: start or resume op id (one op at a time: another op in progress must be left first). Null, or why not.
        public string PickOp(int id)
        {
            var p = Campaign.Progress;
            bool resume = p != null && p.InOp && p.Op == id;   // the op in progress plays on from its step: StartOp would rewind it to the checkpoint
            var err = resume ? null : Campaign.StartOp(id, PendingSeed);   // never a typed seed as the seed base (EX-6)
            if (err != null) return err;
            DevClimb = false;
            Save(Campaign.Save);
            if (Campaign.AtRestStop) ShowRestStop(); else DropIn();
            return null;
        }

        /// City map: leave the op in progress (plan 16.11). Null, or why not.
        public string LeaveCurrentOp() { var err = Campaign.LeaveOp(); if (err == null) Save(Campaign.Save); return err; }

        /// Rest stop: move on to the next step and drop into it.
        public string ContinueFromRestStop()
        {
            var err = Campaign.LeaveRestStop();
            if (err != null) return err;
            Save(Campaign.Save);
            DropIn();
            return null;
        }

        /// Rest stop: quit here. The op is saved at this stop (on disk when PersistCampaign is on); either way the resume code carries it, so
        /// it is copied and shown on the title.
        public string QuitAtRestStop()
        {
            var err = Campaign.QuitAtRestStop();
            if (err != null) return err;
            Save(Campaign.Save);
            CopyResumeCode();
            Toast = "Op saved at this rest stop. Resume code copied: " + ShortCode(ResumeCode()) + " (paste it under Replay a seed in the garage to carry on).";
            ShowTitle();
            return null;
        }

        /// Dev console `persist on|off`: the opt-in disk save (kr0 2026-11-18 chose the resume code only, so it is off by default).
        public string SetPersist(bool on)
        {
            if (on == PersistCampaign) return "disk saves are " + (on ? "on" : "off");
            PersistCampaign = on;
            if (!on) return "disk saves off: the resume code carries the campaign";
            EnsureStore();
            if (Campaign != null) Save(Campaign.Save);
            return "disk saves on, folder " + Store.Dir;
        }

        /// Safehouse: repair to full, as far as the bank pays (1 scrap per RepairPerScrap armour).
        public string RepairAtSafehouse()
        {
            int want = Campaign.MaxArmorNow() - Campaign.Progress.CarriedArmor;
            int afford = Campaign.Save.Bank * Math.Max(1, Campaign.Rules.RepairPerScrap);
            var err = Campaign.SafehouseRepair(Math.Min(want, afford));
            if (err == null) Save(Campaign.Save);
            return err;
        }

        // ---- co-op: the room plays the host's op step and alert (campaign spec section 11)

        /// The host's op as the room shows it; also sent to the guests in the lobby.
        public OpStamp RoomOp() => Campaign != null ? OpFlow.RoomOp(Campaign) : OpStamp.None;

        Action pushRoomOp;

        // The host's room op and its step seed, pushed on every change (NetTick, every frame in the lobby; SetOp is a no-op when nothing
        // changed) and once more as the raid is set up (NetHost.BeforeRaid), so host and guests stamp the same step (review M2/M4).
        void PushRoomOp()
        {
            if (Link == null || Link.Host == null || Campaign == null) return;
            var h = Link.Host;
            if (pushRoomOp == null) pushRoomOp = PushRoomOp;   // one delegate, not one a frame
            h.BeforeRaid = pushRoomOp;
            var s = RoomOp();
            h.SetOp(s.OpId, s.Step, (byte)s.Kind, s.Alert);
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

        // ---- the placeholder screens (IMGUI; slice 6b replaces them)

        Vector2 opScroll; string opMsg;

        // Drawn from HlGame.OnGUI. True when it drew a placeholder screen.
        bool OpGui()
        {
            if (banner != null && Time.unscaledTime < bannerUntil && (Phase == Phase.Raid) == bannerInRaid && Phase != Phase.Title)
                GUI.Label(new Rect(Screen.width * 0.5f - 320, 72, 640, 44), banner, GUI.skin.box);   // real time, not per OnGUI event (review L3)
            if (Phase != Phase.CityMap && Phase != Phase.RestStop) return false;
            var was = GUI.matrix; bool on = GUI.enabled;
            float scale = Mathf.Max(1, Screen.height / 900f);
            GUI.matrix = Matrix4x4.Scale(Vector3.one * scale);
            float w = 560, h = 620;
            try
            {
                GUILayout.BeginArea(new Rect((Screen.width / scale - w) * 0.5f, (Screen.height / scale - h) * 0.5f, w, h), GUI.skin.box);
                if (Phase == Phase.CityMap) CityMapGui(); else RestStopGui();
                if (!string.IsNullOrEmpty(opMsg)) GUILayout.Label(opMsg);
                GUILayout.EndArea();
            }
            finally { GUI.matrix = was; GUI.enabled = on; }   // review L4
            return true;
        }

        void CityMapGui()
        {
            var p = Campaign.Progress;
            GUILayout.Label("CITY MAP (placeholder)  ·  bank " + Campaign.Save.Bank + " scrap");
            bool anyNotBuilt = false;
            ResumeCodeGui();
            opScroll = GUILayout.BeginScrollView(opScroll);
            foreach (var op in Ops.All)
            {
                string state = p.IsDone(op.Id) ? "TAKEN" : p.IsUnlocked(op.Id) ? "OPEN" : "LOCKED";
                bool current = p.InOp && p.Op == op.Id;
                GUILayout.Label($"Op {op.Id}  {OpFlow.OpName(op.Id)}  ·  alert {op.Alert}  ·  {state}{(current ? $"  ·  IN PROGRESS, step {p.Step + 1}" : "")}");
                GUILayout.Label("   " + RouteLine(op, current ? p.Step : -1));
                var notBuilt = current ? null : OpFlow.NotBuiltLine(op.Id);   // an op in progress can always be resumed or left
                if (notBuilt != null) { GUILayout.Label("   " + notBuilt); anyNotBuilt = true; }
                GUI.enabled = p.IsUnlocked(op.Id) && (!p.InOp || current) && notBuilt == null;
                if (GUILayout.Button(current ? "Resume" : p.IsDone(op.Id) ? "Sweep (60% scrap, no crate)" : notBuilt != null ? "Not built yet" : "Start")) opMsg = PickOp(op.Id);
                GUI.enabled = true;
            }
            GUILayout.EndScrollView();
            if (anyNotBuilt) GUILayout.Label(OpFlow.NextOpsLine);
            if (p.InOp && GUILayout.Button($"Leave op {p.Op} (restarts at step 1 next time)")) opMsg = LeaveCurrentOp();
            if (GUILayout.Button("Back to the garage")) { opMsg = null; ShowGarage(); }
        }

        void RestStopGui()
        {
            var p = Campaign.Progress; var op = Campaign.CurrentOp; var k = Campaign.CurrentStep.Value;
            GUILayout.Label($"{OpFlow.Name(k).ToUpperInvariant()} (placeholder)  ·  op {op.Id} {OpFlow.OpName(op.Id)}, step {p.Step + 1} of {op.Route.Length}");
            GUILayout.Label("   " + RouteLine(op, p.Step));
            GUILayout.Label($"Checkpoint saved here. Armour {Campaign.ArmorNow()} / {Campaign.MaxArmorNow()}  ·  bank {Campaign.Save.Bank} scrap");
            ResumeCodeGui();
            if (k == StepKind.Safehouse)
            {
                int want = Campaign.MaxArmorNow() - p.CarriedArmor;
                GUI.enabled = want > 0 && Campaign.Save.Bank > 0;
                if (GUILayout.Button(want > 0 ? $"Repair to full ({Campaign.SafehouseRepairPrice(want)} scrap)" : "Armour is full")) opMsg = RepairAtSafehouse();
                GUI.enabled = true;
            }
            else GUILayout.Label($"The {OpFlow.Name(k)} isn't built yet: nothing to buy here.");
            var next = op.Route[p.Step + 1];
            if (GUILayout.Button($"Continue: {OpFlow.Name(next)}")) opMsg = ContinueFromRestStop();
            if (GUILayout.Button("Quit here (the op resumes at this stop)")) opMsg = QuitAtRestStop();
        }

        // The resume code carries the whole campaign, an op at its rest stop included: shown with a copy button at a rest stop and on the map.
        void ResumeCodeGui()
        {
            var code = ResumeCode(); if (code == null) return;
            GUILayout.BeginHorizontal();
            GUILayout.Label("Resume code: " + ShortCode(code));
            if (GUILayout.Button("COPY", GUILayout.Width(80))) { CopyResumeCode(); opMsg = "Resume code copied."; }
            GUILayout.EndHorizontal();
        }

        static string RouteLine(OpDef op, int at)
        {
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < op.Route.Length; i++)
            {
                if (i > 0) sb.Append(" > ");
                if (i == at) sb.Append('[');
                sb.Append(OpFlow.Name(op.Route[i]));
                if (i == at) sb.Append(']');
            }
            return sb.ToString();
        }
    }
}
