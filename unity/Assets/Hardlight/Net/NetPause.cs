using System;
using System.Collections.Generic;

namespace Hardlight.Netplay
{
    public enum PauseState : byte { Running = 0, Paused = 1, Resuming = 2 }
    public enum PauseResult { Unchanged, Paused, Resuming, Refused }
    public enum PauseRefusal { None, NotInRaid, Budget, BadSlot, Allowance }

    // The co-op pause (GDD-D139) as a plain state machine on the host's clock, like NetFlow: no engine, no sim. The host owns it and
    // stops closing frames while it is not Running, so every machine stands on the same closed tick and nothing about the raid moves.
    // Either pilot resumes (no vote: a partner is never held hostage); resuming runs a 3 s countdown and a pause during it pauses again.
    // Each pilot starts at most PauseBudget pauses in any rolling PauseWindow seconds (a refused pilot's menu opens on a running raid);
    // a pause lasts at most PauseMax seconds, then the countdown starts by itself; the pauser leaving starts the countdown.
    public sealed class NetPause
    {
        public const double PauseCountdown = 3.0, PauseWindow = 60.0, PauseMax = 300.0;   // the defaults (NetConfig carries the live values)
        public const double PauseAllowance = 120.0;   // kr0, 2026-11-18 (GDD-D139 starting value): paused seconds per pilot per raid
        public const int PauseBudget = 3;
        public const int NoSlot = 255;
        public readonly double Countdown, Window, Max, Allowance; public readonly int Budget;

        public NetPause(double countdown = PauseCountdown, int budget = PauseBudget, double window = PauseWindow, double max = PauseMax, double allowance = PauseAllowance)
        { Countdown = countdown; Budget = budget; Window = window; Max = max; Allowance = allowance; }

        public PauseState State { get; private set; }
        public int By { get; private set; } = NoSlot;          // the slot that paused (NoSlot while Running)
        public double Since { get; private set; }              // when the current pause started
        public double ResumeAt { get; private set; }           // when a Resuming countdown ends
        public bool Live { get; private set; }                 // a raid is on: requests outside one are refused
        public PauseRefusal LastRefusal { get; private set; }

        readonly Dictionary<int, List<double>> starts = new Dictionary<int, List<double>>();
        readonly Dictionary<int, double> used = new Dictionary<int, double>();   // paused seconds each pilot has spent this raid (as the pauser, countdown included)
        double accountedTo;

        /// Paused seconds the slot has used this raid (exploit EX-2), counted up to `now`.
        public double Used(int slot, double now) { Accrue(now); return used.TryGetValue(slot, out var u) ? u : 0; }

        // the time since the last call goes to whoever holds the pause (the pauser keeps it through the countdown)
        void Accrue(double now)
        {
            if (Frozen && By != NoSlot && now > accountedTo) used[By] = (used.TryGetValue(By, out var u) ? u : 0) + (now - accountedTo);
            accountedTo = Math.Max(accountedTo, now);
        }

        public bool Frozen => State != PauseState.Running;
        public double ResumeIn(double now) => State == PauseState.Resuming ? Math.Max(0, ResumeAt - now) : 0;

        /// A raid starts (or ends): back to Running with every pilot's budget full.
        public void Begin() { Reset(); Live = true; }
        public void End() { Reset(); Live = false; }
        void Reset() { State = PauseState.Running; By = NoSlot; Since = 0; ResumeAt = 0; starts.Clear(); used.Clear(); accountedTo = 0; LastRefusal = PauseRefusal.None; }

        /// How many pauses the slot may still start at `now` (the rolling window).
        public int BudgetLeft(int slot, double now)
        {
            if (!starts.TryGetValue(slot, out var l)) return Budget;
            l.RemoveAll(t => now - t >= Window);
            return Math.Max(0, Budget - l.Count);
        }

        /// A pilot asks to pause (on) or resume (off). Paused: the room stops (or a countdown is stopped); Resuming: the countdown starts;
        /// Refused: nothing changed and LastRefusal says why; Unchanged: it already was that way.
        public PauseResult Request(int slot, bool on, double now)
        {
            LastRefusal = PauseRefusal.None;
            if (!Live) return Refuse(PauseRefusal.NotInRaid);
            Accrue(now);
            if (slot < 0 || slot >= NoSlot) return Refuse(PauseRefusal.BadSlot);
            if (on)
            {
                if (State == PauseState.Paused) return PauseResult.Unchanged;
                if (Used(slot, now) >= Allowance) return Refuse(PauseRefusal.Allowance);
                if (BudgetLeft(slot, now) <= 0) return Refuse(PauseRefusal.Budget);
                if (!starts.TryGetValue(slot, out var l)) starts[slot] = l = new List<double>();
                l.Add(now);
                State = PauseState.Paused; By = slot; Since = now; ResumeAt = 0;
                return PauseResult.Paused;
            }
            if (State != PauseState.Paused) return PauseResult.Unchanged;   // running, or the countdown already runs
            StartCountdown(now);
            return PauseResult.Resuming;
        }

        PauseResult Refuse(PauseRefusal why) { LastRefusal = why; return PauseResult.Refused; }

        void StartCountdown(double now) { State = PauseState.Resuming; ResumeAt = now + Countdown; }

        /// The pilot in `slot` left or dropped: their pause counts down (the partner fights on).
        public bool PilotLeft(int slot, double now)
        {
            Accrue(now);
            if (State != PauseState.Paused || By != slot) return false;
            StartCountdown(now); return true;
        }

        /// Time passes: a pause past PauseMax, or a pauser past their Allowance, starts the countdown; a countdown that ran out runs the room.
        /// True when the state changed.
        public bool Tick(double now)
        {
            Accrue(now);
            if (State == PauseState.Paused && (now - Since >= Max || (used.TryGetValue(By, out var u) && u >= Allowance))) { StartCountdown(now); return true; }
            if (State == PauseState.Resuming && now >= ResumeAt) { State = PauseState.Running; By = NoSlot; ResumeAt = 0; return true; }
            return false;
        }
    }
}
