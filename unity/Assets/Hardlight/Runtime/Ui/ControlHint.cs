using Hardlight.Sim;

namespace Hardlight.Runtime.Ui
{
    /// <summary>GDD-D245: control hints as icons in the middle of the screen, shown only when the pilot needs them. Engine-free: which caps and words a
    /// moment calls for. Outside the training the TipNudges clocks decide the moment (a move nudge after 8 s still, a fire nudge with an enemy in
    /// view and no shot...); in First Light's beats the beat decides, after a short stall (before the Krew's first help line at 15 s).</summary>
    public static class ControlHint
    {
        public const float TrainingStall = 10f;   // a beat's hint shows this long into the beat, if its verb is still undone

        public enum Cap : byte { W, A, S, D, Space, Shift, Lmb, Rmb, Netsight, T, Y, Use, Extract }   // Use, Extract: GDD-D272's key pill (KeyMap Act.Use, Act.Extract)

        public static readonly Cap[] Move = { Cap.W, Cap.A, Cap.S, Cap.D };
        public static readonly Cap[] Jet = { Cap.Space }, Dash = { Cap.Shift }, JetDash = { Cap.Space, Cap.Shift };
        public static readonly Cap[] Fire = { Cap.Lmb }, Heavy = { Cap.Rmb }, Netsight = { Cap.Netsight };

        /// <summary>The caps a tip draws as icons (null: this tip has no icon).</summary>
        public static Cap[] CapsFor(TipId id, bool jetted, bool dashed, bool canDash)
        {
            switch (id)
            {
                case TipId.Move: return Move;
                case TipId.JumpDash: return !canDash ? Jet : !jetted && !dashed ? JetDash : !jetted ? Jet : !dashed ? Dash : JetDash;   // GDD-D280: both done, the air dash is left: Space, then Shift in the air
                case TipId.Fire: return Fire;
                case TipId.Heavy: return Heavy;
                case TipId.Netsight: return Netsight;
            }
            return null;
        }

        public static string Label(Cap c)
        {
            switch (c) { case Cap.Space: return "SPACE"; case Cap.Shift: return "SHIFT"; case Cap.Lmb: return "LMB"; case Cap.Rmb: return "RMB"; case Cap.Netsight: return "TAB"; case Cap.T: return "T"; case Cap.Y: return "Y"; case Cap.Use: return "E"; case Cap.Extract: return "ENTER"; default: return c.ToString(); }
        }

        /// <summary>The words under the caps (no key names: the icons carry them).</summary>
        public static string Words(TipId id, bool jetted, bool dashed, bool canDash)
        {
            switch (id)
            {
                case TipId.Move: return "MOVE";
                case TipId.JumpDash: return !canDash ? "JUMP JETS" : !jetted && !dashed ? "JETS AND DASH" : !jetted ? "JUMP JETS" : !dashed ? "DASH" : "JETS, THEN DASH IN THE AIR";   // GDD-D280: the air dash
                case TipId.Fire: return "FIRE";
                case TipId.Heavy: return "HEAVY · HOLD, LET GO ON THE RING";
                case TipId.Netsight: return "NETSIGHT VISION";
            }
            return "";
        }

        /// <summary>kr0 report d33b4700 (2026-12-07): nudges only when needed. The SCOUT strip and Dz33's line say "switch on Netsight" first; the TAB
        /// pill shows only once the pilot has gone ScoutStall seconds of the SCOUT without opening it.</summary>
        public const float ScoutStall = TrainingStall;
        public static TipId? ScoutPill(TipId? scout, float secondsInScout) => scout.HasValue && secondsInScout >= ScoutStall ? scout : null;

        /// <summary>kr0 playtest 2026-12-02 ("users need a hint for checking netsight"): First Light's SCOUT calls for the Netsight key (the pill waits for ScoutPill) until the pilot opens
        /// Netsight (the Label's TAB is the default; the HUD draws the pilot's own binding). Else null.</summary>
        public static TipId? ScoutTip(Raid r) => r != null && r.FlOn && r.State == RaidState.Playing && r.FlPhase == FlPhase.Scout && !r.FlNetsightSeen ? TipId.Netsight : (TipId?)null;

        /// <summary>The training beat in play, as the tip whose icon it wants, or null: nothing before TrainingStall seconds into the beat, none for a verb already done.</summary>
        /// <summary>kr0 2026-12-03: First Light's training opens by teaching T, the camera view, for its first CameraHintSecs (the MOVE beat), before any other pill.</summary>
        /// GDD-D276 (kr0 2026-12-07, "include it with the camera onboarding"): the same pill then teaches Y, the look (GDD-D280), from LookHintFrom to CameraHintSecs.
        public const float CameraHintSecs = TrainingStall, LookHintFrom = 5f;
        public static readonly Cap[] Camera = { Cap.T }, Look = { Cap.Y };
        public const string CameraWords = "CAMERA VIEW", LookWords = "CHANGE LOOK";
        public static bool CameraHint(Raid r) => r != null && r.FlOn && r.TutActive && r.TutStage == TutStep.Move && r.TutT < CameraHintSecs && r.State == RaidState.Playing;
        /// The camera pill's second half: Y, the look (GDD-D276).
        public static bool LookHint(Raid r) => CameraHint(r) && r.TutT >= LookHintFrom;

        /// <summary>GDD-D272 (HUD layout A): the box says EXTRACT and the key pill carries the key. While the Uplink's extract prompt runs (Raid.Choosing)
        /// the pill shows the extract cap (the HUD draws the pilot's own binding) with these words; the pill still waits for a free lane (QA F7).</summary>
        public static readonly Cap[] ExtractCaps = { Cap.Extract };
        public const string ExtractWords = "EXTRACT";
        public static bool ExtractHint(Raid r, Mech m) => r != null && m != null && r.Choosing && r.State == RaidState.Playing && !m.Dead && !m.InMap;

        public static TipId? TrainingTip(Raid r)
        {
            if (r == null || !r.TutActive || r.TutT < TrainingStall) return null;
            switch (r.TutStage)
            {
                case TutStep.Move: return TipId.Move;
                case TutStep.JetDash: return r.TutJetDone && r.TutDashDone && (r.TutAirDashDone || !r.TutWantsAirDash) ? (TipId?)null : TipId.JumpDash;
                case TutStep.Shoot: return TipId.Fire;
                case TutStep.Heavy: return TipId.Heavy;
            }
            return null;
        }
    }
}
