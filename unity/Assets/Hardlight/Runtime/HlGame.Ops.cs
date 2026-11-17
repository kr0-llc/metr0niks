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
        public string LastOpNote;                        // what the last op end did (log and tests)
        string standIn; float standInT;

        // ---- the save's folder (TDD-D40: the campaign is saved to disk; tests and automated runs never touch kr0's file)

        /// The folder the campaign save goes to: the override when set, a fresh temp folder for any automated run (the Test Runner,
        /// batchmode, -hlpreflight or -autopilot), else null (persistentDataPath/hardlight, kr0's real save).
        public static string SaveDirFor(string overrideDir, bool automated)
        {
            if (overrideDir != null) return overrideDir;
            return automated ? Path.Combine(Path.GetTempPath(), "hardlight-auto-" + Guid.NewGuid().ToString("N").Substring(0, 8)) : null;
        }
        // A game built without Start (an EditMode test's AddComponent) gets its store on first use, never kr0's folder in a test run.
        void EnsureStore() { if (Store == null) Store = new HlSaveStore(SaveDirFor(SaveDirOverride, AutomatedRun)); }
        static bool AutomatedRun => Application.isBatchMode || Feel.AudioGate.TestRun || Feel.AudioGate.Automated;

        /// Dev console "freshsave": a brand-new campaign on the current save (the old one is kept as player-0.bak.json).
        public string FreshSave()
        {
            if (Phase == Phase.Raid) return "leave the raid first";
            NewCampaign(); ShowGarage();
            return "fresh save: First Light is next" + (PersistCampaign ? " (old save kept as " + Path.GetFileName(Store.BackupPath) + ")" : "");
        }

        // ---- solo: what Drop in plays

        // Called first thing in DropIn. False: no raid starts (the city map or a rest stop opened instead).
        bool PrepareSoloDrop(out OpStamp stamp)
        {
            var d = OpFlow.SoloDrop(Campaign, ChosenSeed, out stamp);
            if (d == OpFlow.Drop.CityMap) { RaidOp = OpStamp.None; ShowCityMap(); return false; }
            if (d == OpFlow.Drop.RestStop) { RaidOp = OpStamp.None; Save(Campaign.Save); ShowRestStop(); return false; }
            RaidOp = stamp;
            return true;
        }

        // The seed, level and plan an op step's raid is built from: the step's own seed unless the player typed one, the op's alert.
        int OpSeed(OpStamp s) => SeedIsTyped ? ChosenSeed : OpFlow.RaidSeed(Campaign.Progress.OpSeed, s.Step);

        // After run.Restart (solo) or the net start: the carried armour (solo only) and the stand-in toast.
        void AfterOpStart(bool solo)
        {
            if (!RaidOp.IsOp) return;
            if (solo && run.Raid != null && run.Raid.Mechs.Count > 0)
            {
                // the raid has not ticked yet; Raid has no start-armour input until slice 3's RaidSpec, so the flow sets it here (solo only)
                var m = run.Raid.Mechs[0];
                m.Armor = Mathf.Clamp(OpFlow.StartArmor(Campaign), 1f, m.MaxArmor);
            }
            var op = Ops.Get(RaidOp.OpId);
            standIn = op != null ? OpFlow.StandInNote(RaidOp.Kind, op.District) : null;
            standInT = standIn != null ? 6f : 0f;
            if (standIn != null) { Toast = standIn; if (!solo && Link != null) Link.Toasts.Push(standIn, NetLink.Now, false); Debug.Log("[Hardlight] " + standIn); }
        }

        // ---- the end of an op raid (called from OnExtracted and EndByDeath)

        void OpExtracted()
        {
            int idx = run.LocalIdx;
            var res = OpFlow.Result(run.Raid, idx, RaidOp, true);
            bool alive = !run.Raid.Mechs[idx].Dead;
            NextAfterReport = OpFlow.Extracted(Campaign, RaidOp, res, alive, out LastOpNote);
            if (LastOpNote != null) Debug.Log("[Hardlight] op extract: " + LastOpNote);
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
            var err = resume ? null : Campaign.StartOp(id, ChosenSeed);
            if (err != null) return err;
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

        /// Rest stop: quit here. The op is saved at this stop; relaunching it resumes here.
        public string QuitAtRestStop()
        {
            var err = Campaign.QuitAtRestStop();
            if (err != null) return err;
            Save(Campaign.Save);
            ShowTitle();
            return null;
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

        void PushRoomOp()
        {
            if (Link == null || Link.Host == null) return;
            var s = RoomOp();
            Link.Host.SetOp(s.OpId, s.Step, (byte)s.Kind, s.Alert);
        }

        // At the net start, before BeginRaid: the op this raid plays for every machine, and this pilot's own op joins or moves on.
        void PrepareNetOp(RaidSetup setup)
        {
            OpStamp s;
            if (Link.Host != null) s = RoomOp();
            else
            {
                var c = Link.Client;
                s = c != null && c.HostOpId > 0 ? new OpStamp { OpId = c.HostOpId, Step = c.HostOpStep, Kind = (StepKind)c.HostOpKind, Alert = c.HostOpAlert } : OpStamp.None;
                if (s.IsOp && (Ops.Get(s.OpId) == null || s.Step < 0 || s.Step >= Ops.Get(s.OpId).Route.Length || Ops.Get(s.OpId).Route[s.Step] != s.Kind)) s = OpStamp.None;
            }
            OpFlow.JoinRoomOp(Campaign, s, setup.Seed);
            RaidOp = s;
        }

        // ---- the placeholder screens (IMGUI; slice 6b replaces them)

        Vector2 opScroll; string opMsg;

        // Drawn from HlGame.OnGUI. True when it drew a placeholder screen.
        bool OpGui()
        {
            if (Phase == Phase.Raid && standInT > 0 && standIn != null)
            {
                standInT -= Time.unscaledDeltaTime;
                GUI.Label(new Rect(Screen.width * 0.5f - 300, 72, 600, 40), standIn, GUI.skin.box);
                return false;
            }
            if (Phase != Phase.CityMap && Phase != Phase.RestStop) return false;
            float scale = Mathf.Max(1, Screen.height / 900f);
            GUI.matrix = Matrix4x4.Scale(Vector3.one * scale);
            float w = 560, h = 620;
            GUILayout.BeginArea(new Rect((Screen.width / scale - w) * 0.5f, (Screen.height / scale - h) * 0.5f, w, h), GUI.skin.box);
            if (Phase == Phase.CityMap) CityMapGui(); else RestStopGui();
            if (!string.IsNullOrEmpty(opMsg)) GUILayout.Label(opMsg);
            GUILayout.EndArea();
            return true;
        }

        void CityMapGui()
        {
            var p = Campaign.Progress;
            GUILayout.Label("CITY MAP (placeholder)  ·  bank " + Campaign.Save.Bank + " scrap");
            opScroll = GUILayout.BeginScrollView(opScroll);
            foreach (var op in Ops.All)
            {
                string state = p.IsDone(op.Id) ? "TAKEN" : p.IsUnlocked(op.Id) ? "OPEN" : "LOCKED";
                bool current = p.InOp && p.Op == op.Id;
                GUILayout.Label($"Op {op.Id}  {OpFlow.OpName(op.Id)}  ·  alert {op.Alert}  ·  {state}{(current ? $"  ·  IN PROGRESS, step {p.Step + 1}" : "")}");
                GUILayout.Label("   " + RouteLine(op, current ? p.Step : -1));
                GUI.enabled = p.IsUnlocked(op.Id) && (!p.InOp || current);
                if (GUILayout.Button(current ? "Resume" : p.IsDone(op.Id) ? "Sweep (60% scrap, no crate)" : "Start")) opMsg = PickOp(op.Id);
                GUI.enabled = true;
            }
            GUILayout.EndScrollView();
            if (p.InOp && GUILayout.Button($"Leave op {p.Op} (restarts at step 1 next time)")) opMsg = LeaveCurrentOp();
            if (GUILayout.Button("Back to the garage")) { opMsg = null; ShowGarage(); }
        }

        void RestStopGui()
        {
            var p = Campaign.Progress; var op = Campaign.CurrentOp; var k = Campaign.CurrentStep.Value;
            GUILayout.Label($"{OpFlow.Name(k).ToUpperInvariant()} (placeholder)  ·  op {op.Id} {OpFlow.OpName(op.Id)}, step {p.Step + 1} of {op.Route.Length}");
            GUILayout.Label("   " + RouteLine(op, p.Step));
            GUILayout.Label($"Checkpoint saved here. Armour {Campaign.ArmorNow()} / {Campaign.MaxArmorNow()}  ·  bank {Campaign.Save.Bank} scrap");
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
