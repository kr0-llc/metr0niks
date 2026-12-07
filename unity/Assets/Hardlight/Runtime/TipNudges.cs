using System.Collections.Generic;
using Hardlight.Sim;
using Metr0niks.Core;

namespace Hardlight.Runtime
{
    public enum TipId { Move, JumpDash, Fire, Heavy, Trace, Netsight, NetsightCast, Overheat, Elite, Crate }

    /// What the HUD reads from the sim for the nudges each frame (view side; nothing here writes the sim).
    public struct NudgeView
    {
        public bool Playing;      // the raid is running and the keys are live (not paused, not held)
        public bool InMap;        // the local pilot has Netsight open
        public float Moved;       // metres the local mech moved this frame
        public bool EnemyInView;  // a live enemy is on screen
        public bool TraceReady;   // Trace (R) is off cooldown and the meter covers it
        public bool CanCast;      // the meter covers at least one power in the hand
        public bool Beaming;      // the plasma cutter is burning (its heavy has no Heavy event)
        public bool Training;     // GDD-D213 (5): First Light's beats run: the move, jump-dash, fire and heavy nudges stay quiet (the beats teach them)
        public bool Quiet;        // P2 (GF-7): First Light from its beats to wave 1's first breather: no nudge starts (moments wait in their queue)
        public bool FirstLight;   // GDD-D267 (kr0 2026-12-03): First Light's scout teaches Netsight itself: no Netsight nudge there
        public float Bandwidth;   // P2 (DP-10): the local pilot's meter: the first time it reaches NetsightAt, the TAB line (once a device)
    }

    // Training nudges (GDD-D106, kr0 2026-11-13: "let the user explore features and if they haven't used them or there is a specific
    // scenario then we can gently nudge them"). No staged first-raid cards: each nudge waits for the player to leave a feature unused
    // for a while in the moment it would help, shows once per device, one at a time, never while the pilot is taking damage, and is
    // dropped for good once the feature is used. The moment tips (first overheat, Elite, crate, boss, zone charge) share the one slot.
    // Engine-free: the HUD owns the clock, the persistence (TipSettings) and the drawing (Ui.TipCard), and wiggles the Trace chip and the
    // Netsight hint while their nudge is up.
    public sealed class TipNudges
    {
        // start values (named so tuning is one line)
        public const float IdleMove = 8f;            // standing still this long at the start: the move nudge
        public const float MoveMetres = 3f;          // walked this far: the player can move
        public const float JumpDashAfter = 25f;      // seconds of play without a jet or a dash
        public const float FireAfter = 8f;           // seconds with an enemy in view and no shot
        public const float HeavyAfter = 12f;         // seconds with an enemy in view and no heavy
        public const float TraceAfter = 10f;         // seconds with no enemy in view, Trace ready and never cast
        public const float NetsightAfter = 8f;       // seconds with a castable hand power and Netsight never opened
        public const float NetsightCastAfter = 6f;   // seconds inside Netsight with a castable power and no cast
        public const float HurtQuiet = 3f;           // no new tip this long after the pilot is hit
        public const float Gap = 4f;                 // between two tips
        public const float NudgeSeconds = 5f, MomentSeconds = 6f;
        public const float NetsightAt = 40f;         // P2 (DP-10): Bandwidth this high for the first time: "Bandwidth ready. TAB opens Netsight" (a Blackout's cost)

        /// P2 (GF-7): the nudges stay quiet in First Light from the drop to wave 1's first breather (the beats, the cameras, Dz33 and GET IN THE
        /// ZONE own those seconds).
        public static bool QuietFor(Raid r) => r != null && r.TutOn && r.Spec.Kind == RaidKind.Liberation && (r.TutActive || (r.TutFinished && r.LibWavesEnded < 1));

        static readonly string[] Names = { "move", "jumpdash", "fire", "heavy", "trace", "netsight", "netsightcast", "overheat", "elite", "crate" };
        public static string IdName(TipId id) => Names[(int)id];
        public static bool IsNudge(TipId id) => id <= TipId.NetsightCast;
        const int Count = 12;

        readonly int me; readonly bool canDash, hasHeavy; readonly string moveText, fireText, heavyText, jetDashText, jetText, dashText, castText;
        readonly HashSet<string> seen; readonly System.Action<string> markSeen;
        readonly bool[] used = new bool[Count], triggered = new bool[Count], krew = new bool[Count];
        readonly Queue<TipId> moments = new Queue<TipId>(8);
        float idle, played, enemyT, quietT, bwT, mapT, hurtT, gapT, left, moved;
        bool jetted, dashed, wasInMap, confirmed, bwDue;
        TipId? current;

        /// GDD-D245: what the control-hint icons read: the legs dash, the jets and dash used so far.
        public bool CanDash => canDash; public bool Jetted => jetted; public bool Dashed => dashed;
        /// kr0 2026-12-02 (desk 3fd17365, GDD-D245): outside First Light's training there are no key hint pills: the move, fire, heavy and jump-dash nudges are off.
        /// Tests of the clocks set this on.
        public static bool ControlNudges = false;
        public bool Enabled = true, Hidden;
        public TipId? CurrentId => Hidden || !Enabled ? null : current;
        public string Current => CurrentId.HasValue ? TextOf(current.Value) : null;
        /// True while the Elite moment tip can still happen: the HUD looks for an Elite in view only then.
        public bool NeedsElite => Enabled && !Hidden && !triggered[(int)TipId.Elite] && !krew[(int)TipId.Elite] && !seen.Contains(IdName(TipId.Elite));
        /// The Netsight-cast nudge is the one tip drawn over the map.
        public bool ShowsInMap => CurrentId == TipId.NetsightCast;
        /// The HUD element to wiggle while the current tip is drawn: Trace's R chip or the Netsight hint.
        public TipId? Wiggle => CurrentId == TipId.Trace || CurrentId == TipId.Netsight ? CurrentId : null;

        public TipNudges(Loadout loadout, int localMech = 0, bool enabled = true, ICollection<string> seen = null, System.Action<string> markSeen = null)
        {
            me = localMech; Enabled = enabled;
            this.seen = seen != null ? new HashSet<string>(seen) : new HashSet<string>(); this.markSeen = markSeen;
            var legs = loadout == null ? null : Parts.Get(loadout.Fitted[(int)Slot.Legs]);
            var gun = loadout == null ? null : Parts.Get(loadout.Fitted[(int)Slot.ArmR]);
            var heavy = loadout == null ? null : Parts.Get(loadout.Fitted[(int)Slot.ArmL]);
            canDash = ControlsLine.Dashes(legs); hasHeavy = loadout == null || heavy != null;
            moveText = "";   // kr0 2026-12-03: the WASD nudge is gone (the training teaches moving)
            castText = Ui.PlayerWords.CastNudge(Ui.PlayerWords.CastSlots(loadout));   // the keys of the open slots (UI build S3), never a fixed "1 to 3"
            jetDashText = "SPACE: jets  ·  SHIFT: dash"; jetText = "SPACE: jump jets"; dashText = "SHIFT: dash";
            fireText = "LMB: fire" + (gun != null ? " (" + gun.Name + ")" : "");
            heavyText = heavy == null ? "" : heavy.Heavy == HeavyKind.Plasma ? "RMB: hold to cut (" + heavy.Name + ")" : "RMB: hold, let go on the ring (" + heavy.Name + ")";
        }

        public string TextOf(TipId id)
        {
            switch (id)
            {
                case TipId.Move: return moveText;
                case TipId.JumpDash: return !jetted && !dashed ? jetDashText : !jetted ? jetText : dashText;
                case TipId.Fire: return fireText;
                case TipId.Heavy: return heavyText;
                case TipId.Trace: return "R: Trace shows every enemy near you";
                case TipId.Netsight: return "Bandwidth ready. TAB opens Netsight";
                case TipId.NetsightCast: return castText;
                case TipId.Overheat: return "Heat 100: locked 3 s. Ease off the trigger";
                case TipId.Elite: return "The Riot Captain: an Elite. It may carry a crate";
                case TipId.Crate: return "The Elite dropped a crate: walk into it";
            }
            return "";
        }

        // ---- feeds: the HUD calls these

        public void EliteSeen() => Moment(TipId.Elite);
        /// <summary>Tests: start a moment tip by id (the crate's tip has no live trigger since kr0 report 96e99329; the card's tests still use it as "a moment tip").</summary>
        public void Moment_ForTest(TipId id) => Moment(id);

        public void Feed(in HlEvent e)
        {
            switch (e.Type)
            {
                case HlEv.Dash: if (e.A == me) { dashed = true; JumpDashCheck(); } break;
                case HlEv.Jet: if (e.A == me) { jetted = true; JumpDashCheck(); } break;
                case HlEv.Shot: if (e.A == me) Use(TipId.Fire); break;
                case HlEv.Heavy: case HlEv.RingStart: if (e.A == me) Use(TipId.Heavy); break;
                case HlEv.PowerCast: if (e.A == me) Use(e.B == (int)Power.Trace ? TipId.Trace : TipId.NetsightCast); break;
                case HlEv.MechHit: if (e.A == me) hurtT = HurtQuiet; break;
                case HlEv.Overheat: if (e.A == me) Moment(TipId.Overheat); break;
                // kr0 report 96e99329 (2026-12-07): no "walk into the crate" tip on CrateDropped; the crate's beam and pickup say it (TipId.Crate stays for old saves' seen list)
            }
        }

        /// The nudge clocks: dt of play, with what the HUD sees this frame. No allocation.
        public void Observe(in NudgeView v, float dt)
        {
            if (hurtT > 0) hurtT -= dt;
            if (!current.HasValue && gapT > 0) gapT -= dt;
            if (v.InMap && !wasInMap) Use(TipId.Netsight);
            if (!bwDue && v.Bandwidth >= NetsightAt && !used[(int)TipId.Netsight]) bwDue = true;   // DP-10: owed until shown or Netsight is opened
            wasInMap = v.InMap;
            if (v.Beaming) Use(TipId.Heavy);
            moved += v.Moved; if (moved >= MoveMetres) Use(TipId.Move);
            if (!v.Playing) return;
            played += dt;
            idle = v.Moved > 0.01f ? 0f : idle + dt;
            enemyT = v.EnemyInView ? enemyT + dt : 0f;
            quietT = v.EnemyInView || !v.TraceReady ? 0f : quietT + dt;
            bwT = v.CanCast && !v.InMap ? bwT + dt : 0f;
            mapT = v.CanCast && v.InMap ? mapT + dt : 0f;
            // a nudge on screen whose moment has passed goes (the map closed under the cast nudge)
            if (current == TipId.NetsightCast && !v.InMap) End();
            if (v.Training && current.HasValue && Taught(current.Value)) End();   // GDD-D213 (5): a beat teaches it now
            if (current.HasValue || !Enabled || Hidden || hurtT > 0 || gapT > 0 || v.Quiet) return;
            if (v.FirstLight) bwDue = false;
            if (bwDue && !v.InMap) { bwDue = false; if (!used[(int)TipId.Netsight] && !krew[(int)TipId.Netsight] && !seen.Contains(IdName(TipId.Netsight))) { Show(TipId.Netsight, NudgeSeconds); return; } }   // DP-10; kr0 report 082e1a91: quiet once Dz33 said TAB (one message per fact)
            while (moments.Count > 0) { var mo = moments.Dequeue(); if (krew[(int)mo]) continue; Show(mo, MomentSeconds); return; }
            if (v.InMap) { if (mapT >= NetsightCastAfter) Offer(TipId.NetsightCast); return; }
            // each branch falls through when its nudge is refused (seen or used), so a spent one never blocks the rest
            if (ControlNudges && !v.Training && idle >= IdleMove && Offer(TipId.Move)) { }
            else if (ControlNudges && !v.Training && enemyT >= FireAfter && Offer(TipId.Fire)) { }
            else if (ControlNudges && !v.Training && hasHeavy && enemyT >= HeavyAfter && Offer(TipId.Heavy)) { }
            else if (ControlNudges && !v.Training && canDash && played >= JumpDashAfter && Offer(TipId.JumpDash)) { }
            else if (quietT >= TraceAfter && Offer(TipId.Trace)) { }
            else if (!v.FirstLight && bwT >= NetsightAfter && Offer(TipId.Netsight)) { }
        }

        /// The display clock: runs only while the card is on screen.
        public void Tick(float dt)
        {
            if (current.HasValue && Enabled && !Hidden) { left -= dt; if (left <= 0) End(); }
        }

        /// The HUD calls this once it has drawn the current tip: it is marked seen only now, never while it sat behind the map.
        public void ConfirmShown()
        {
            if (!current.HasValue || confirmed || Hidden || !Enabled) return;
            confirmed = true; Mark(current.Value);
        }

        /// "Reset tips" in the pause: the tips seen so far can show again, in the raid that is running too (a moment already spent this raid stays spent).
        public void ResetSeen() => seen.Clear();

        /// The Krew card said this moment in its own words (Ui.CommsTakeover): its tip stays quiet for the rest of this raid and goes now if it
        /// is up. Not marked seen: a raid whose lines have no words for the beat still gets the tip.
        public void KrewSaid(TipId id) { krew[(int)id] = true; if (current == id) End(); }

        /// H hides the tips for the rest of the raid.
        public void Hide() { Hidden = true; current = null; moments.Clear(); }

        /// GDD-D213 (5): the nudges First Light's beats teach (quiet while they run).
        public static bool Taught(TipId id) => id == TipId.Move || id == TipId.JumpDash || id == TipId.Fire || id == TipId.Heavy;

        // ---- internals

        bool Offer(TipId id)
        {
            if (used[(int)id] || krew[(int)id] || seen.Contains(IdName(id))) return false;
            Show(id, NudgeSeconds); return true;
        }

        void Show(TipId id, float seconds) { current = id; left = seconds; confirmed = false; }

        void Moment(TipId id)
        {
            if (!Enabled || Hidden || triggered[(int)id] || krew[(int)id]) return;
            triggered[(int)id] = true;
            if (seen.Contains(IdName(id))) return;
            if (!current.HasValue && hurtT <= 0 && gapT <= 0) Show(id, MomentSeconds); else moments.Enqueue(id);
        }

        // The player used the feature: its nudge never comes (on this device), and goes now if it is up.
        void Use(TipId id)
        {
            if (used[(int)id]) return;
            used[(int)id] = true;
            if (Enabled) Mark(id);
            if (current == id) End();
        }

        void JumpDashCheck() { if (jetted && (dashed || !canDash)) Use(TipId.JumpDash); }

        void Mark(TipId id) { var n = IdName(id); if (seen.Add(n)) markSeen?.Invoke(n); }

        void End() { current = null; gapT = Gap; }
    }
}
