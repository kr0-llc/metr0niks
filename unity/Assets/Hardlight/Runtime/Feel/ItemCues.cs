using Hardlight.Sim;
using Metr0niks.Core;
using UnityEngine;

namespace Hardlight.Runtime.Feel
{
    // The event-to-cue map for Pack A (plan A2, item 3: each part has a fire effect). Pure, like FeelCues, which hands it the
    // events it does not know: the plasma and rail shots (HlEv.Shot with V 2 and 3) and the item events. Proportional by design:
    // the plasma is a quiet buzz at 14 a second, the rail and a mortar landing are loud.
    public static class ItemCues
    {
        public static Cue Shot(in HlEvent e)
        {
            bool hit = e.B != 0, rail = e.V >= 3f;
            if (rail)
                return new Cue { Sound = Sfx.RailShot, Volume = 0.95f, Pitch = 1f, Burst = hit ? Burst.Sparks : Burst.None, Count = 10, Trauma = 0.3f, Punch = -2.5f, World = true, Gap = 0.25f };
            return new Cue { Sound = Sfx.PlasmaBeam, Volume = 0.3f, Pitch = 1f, Burst = e.B == 2 ? Burst.Chips : hit ? Burst.Sparks : Burst.None, Count = 3, Trauma = 0.015f, World = true, Gap = 0.06f };
        }

        public enum CrateKind : byte { Part, Supply, Slot }

        // Which sort of item a crate gave (SalvageRules codes: 1..N a part, 100 Supply, 101 the third slot): picks the tint and the chime.
        public static CrateKind CrateClass(int item) => item == SalvageRules.SupplyItem ? CrateKind.Supply : item == SalvageRules.Slot3Item ? CrateKind.Slot : CrateKind.Part;

        public static Cue For(in HlEvent e)
        {
            switch (e.Type)
            {
                case HlEv.MortarLaunch: return new Cue { Sound = Sfx.MortarLaunch, Volume = 0.85f, Pitch = e.B == 0 ? 1f : 0.92f, Trauma = 0.16f, World = true };
                case HlEv.MortarImpact: return new Cue { Sound = Sfx.MortarBoom, Volume = 1f, Pitch = e.B == 0 ? 1f : 0.9f, Trauma = 0.42f, HitStop = 0.04f, World = true };
                case HlEv.VentDump: return new Cue { Sound = Sfx.VentBlast, Volume = 0.9f, Pitch = 1f, Trauma = 0.1f, Flash = e.B == 1 ? 0.3f : 0.15f, Punch = 3f };
                case HlEv.WinchHook:
                    if (e.B == 4) return new Cue { Sound = Sfx.WinchTear, Volume = 1f, Pitch = 1f, Trauma = 0.5f, HitStop = 0.07f, Punch = -5f, Flash = 0.5f, World = true };
                    return new Cue { Sound = Sfx.WinchFire, Volume = e.B == 0 ? 0.45f : 0.85f, Pitch = e.B == 0 ? 0.8f : 1f, Trauma = e.B == 0 ? 0.04f : 0.18f, World = true };
                case HlEv.WinchReel: return WinchCues.Reel(e);
                case HlEv.WinchRelease: return WinchCues.Release(e);
                case HlEv.NaniteRepair: return new Cue { Sound = Sfx.NaniteTick, Volume = e.B == 1 ? 0.45f : 0.28f, Pitch = 1f, Gap = 0.4f };
                case HlEv.CrateDropped: return new Cue { Sound = Sfx.Land, Volume = 0.7f, Pitch = 0.8f, Trauma = 0.12f, World = true };
                // the grab is a short thump; the reveal that follows it is the chime, higher for a Netsight item than for a part (GDD-D88)
                case HlEv.CratePicked: return new Cue { Sound = Sfx.Land, Volume = 0.45f, Pitch = 1.3f, Trauma = 0.05f, Punch = -1.5f };
                case HlEv.CrateOpened: return new Cue { Sound = Sfx.CratePick, Volume = 0.9f, Pitch = CrateClass(e.B) == CrateKind.Part ? 1f : 1.25f, Flash = 0.25f, Punch = -2f };
                case HlEv.CrateLost: return new Cue { Sound = Sfx.Denied, Volume = 0.3f, Pitch = 0.6f, World = true, Gap = 0.3f };
                case HlEv.BeamReady: return new Cue { Sound = Sfx.Ping, Volume = 0.45f, Pitch = 1.7f };            // the cutter's meter is full: a high tick
                case HlEv.BeamOff: return e.B == 1 ? new Cue { Sound = Sfx.Denied, Volume = 0.4f, Pitch = 0.7f } : default;   // it ran dry
                case HlEv.AbilityReady: return new Cue { Sound = Sfx.Ping, Volume = 0.4f, Pitch = 1.3f };
                case HlEv.AbilityDenied: return new Cue { Sound = Sfx.Denied, Volume = 0.4f, Pitch = e.B == 2 ? 0.8f : 1f, Gap = 0.2f };
                // Blackout (GDD-D76): a power-down groan as the lamp goes, a bright chime on the reboot, a heavy thud for a drone that lands dead
                case HlEv.EnemyOff: return new Cue { Sound = Sfx.Denied, Volume = 0.35f, Pitch = 0.55f, World = true, Gap = 0.1f };
                case HlEv.EnemyOn: return new Cue { Sound = Sfx.Ping, Volume = 0.4f, Pitch = 1.9f, World = true, Gap = 0.1f };
                case HlEv.DroneDown: return new Cue { Sound = Sfx.Land, Volume = 0.85f, Pitch = 0.7f, Trauma = 0.22f, World = true };
                default: return RosterCues.For(e);
            }
        }
    }

    // The mag-winch reel (GDD-D168, D170; game-feel plan review GF-5, GF-7, GF-9, GF-10). Pure, so the EditMode tests read it; ItemFx draws the
    // held cable and plays the voices, PolishFx the cable letting go, HlHud the latched arc and pips. The sim never waits for any of it (TDD-D16).
    // Sounds are HlSynth winch voices played by ItemFx (never Sfx: the RateGate table holds 127 of 128), so every cue here has Sound None.
    // Camera: a mech pulled by its own cable gets a directional push and a short FOV widen, never random shake (self-motion); shake only
    // when a pulled enemy arrives (ItemFx, Y2 seconds after the pulse). Proportional: the last pulse is the biggest.
    public static class WinchCues
    {
        public enum Voice : byte { None, Clutch, Reel, ReelFinal, Arrive, Spent, Timeout, Gone, Snap, Off, DrumLock, LockClack }   // LockClack: the last pulse's lock, its own voice (R-7)

        /// Release reasons (WinchRelease B): spent, timeout, target gone, overheat or snap, dead/revived/teleported, home (the drum locks).
        public const int Spent = 0, Timeout = 1, Gone = 2, Snap = 3, Off = 4, Home = 5;

        /// Which pulse this is, 1..WinchPulses, from V (pulses left after it): the last pulse of a latch (V 0) is always the big one, a Miss
        /// latch's single pulse included.
        public static int PulseNo(float leftAfter) { int n = HlTune.WinchPulses - (int)System.Math.Round(leftAfter); return n < 1 ? 1 : n > HlTune.WinchPulses ? HlTune.WinchPulses : n; }
        public static bool Final(float leftAfter) => leftAfter < 0.5f;

        /// The clank-and-ratchet climbs a step a pulse; the last one is its own heavier clip (ReelFinal) on top of the climb.
        public static float ReelPitch(int n) => 0.94f + 0.12f * (n - 1);
        public static float ReelVolume(int n) => 0.6f + 0.15f * (n - 1);
        public static Voice ReelVoice(float leftAfter) => Final(leftAfter) ? Voice.ReelFinal : Voice.Reel;

        /// R-7 (D170 (7) review): the last pulse's lock clack lands when its yank ends, Y2 s after the pulse (a mech reeled home can run
        /// about 1 s), not at a fixed time in the clip. A pull the sim stops early (at the stop distance) ends the latch with B 0 or B 5
        /// first: the clack lands on that release instead, once.
        public static float ClackAt(float yankSeconds) => yankSeconds > 0.05f ? yankSeconds : 0.05f;
        public static bool ClackOnRelease(int b) => b == Spent || b == Home;

        /// GDD-D170 (8), kr0 2026-11-22: a latch on a tick riding a partner throws every tick off that partner (TickShaken V 3, B the partner,
        /// the tick's KnockBy the winch pilot). It is the winch pilot's throw, not the partner's shake-off and not a point-blank shot: no muzzle
        /// flash or red flare, no rider-owned cue, a light knock-off in the cable's cyan (the hooked tick's WinchHook follows in the same tick).
        public static bool TickThrown(float v) => v >= 2.5f;
        /// The point-blank shot that shook a tick off (V 2 only): the muzzle flash and the red flare.
        public static bool TickPointBlank(float v) => v >= 1.5f && v < 2.5f;
        public const float ThrownVolume = 0.35f, ThrownPitch = 1.05f;
        public const int ThrownSparks = 8;

        /// True when the pulse moves the pilot (a wall or a heavy enemy) rather than the target.
        public static bool MechPull(int b) => b == 2 || b == 3;

        /// The mech pull's lens: a widen in degrees (positive) and a push along the pull in metres; the final pulse is the biggest.
        public static float PullWiden(int n, bool final) => final ? 3.5f : 1.5f + 0.5f * (n - 1);
        public static float PullPush(int n, bool final) => final ? 1.3f : 0.6f + 0.2f * (n - 1);

        /// A pulled enemy landing at the end of its yank: the only winch shake. Capped well under a Perfect's 0.55.
        public static float ArriveTrauma(int n, bool final) => final ? 0.22f : 0.1f + 0.04f * (n - 1);
        public const float ArriveMax = 0.22f;

        /// The table's cue for a pulse: silent (ItemFx plays the voice), no trauma, no hit-stop; a mech pull widens the lens.
        public static Cue Reel(in HlEvent e)
        {
            int n = PulseNo(e.V); bool fin = Final(e.V);
            return new Cue { Sound = Sfx.None, Punch = MechPull(e.B) ? PullWiden(n, fin) : 0f, World = true };
        }

        /// The table's cue for the cable letting go: silent here, no camera at all (a release is information, not an impact).
        public static Cue Release(in HlEvent e) => new Cue { Sound = Sfx.None, World = true };

        /// One voice per release reason, all different (GF-10): spent winds in, timeout fizzles slack, gone whips free, snap twangs,
        /// off is a soft click, home is the drum-lock clunk.
        public static Voice ReleaseVoice(int b)
        {
            switch (b)
            {
                case Spent: return Voice.Spent;
                case Timeout: return Voice.Timeout;
                case Gone: return Voice.Gone;
                case Snap: return Voice.Snap;
                case Off: return Voice.Off;
                case Home: return Voice.DrumLock;
                default: return Voice.None;
            }
        }
        public static float ReleaseVolume(int b) => b == Off ? 0.3f : b == Timeout ? 0.5f : b == Snap || b == Home ? 0.85f : 0.65f;
        public const float ClutchVolume = 0.4f, ArriveVolume = 0.8f;
        /// A partner's winch is a thing in the street: its voices play at their mech, quieter.
        public const float PartnerVolume = 0.6f;

        // ---- the held cable (ItemFx)

        /// The throw: the cable's end flies from the arm to the anchor over ThrowTime after the latch.
        public const float ThrowTime = 0.09f;
        public static float ThrowReach(float sinceLatch) => sinceLatch <= 0f ? 0f : sinceLatch >= ThrowTime ? 1f : sinceLatch / ThrowTime;

        /// How slack the held cable is (a share of its length): loose while idle, nearly straight with the clutch in, taut while a yank runs.
        public const float IdleSag = 0.22f, ClutchSag = 0.07f, TautSag = 0.008f;
        public static float SagTarget(bool clutch, bool yanking) => yanking ? TautSag : clutch ? ClutchSag : IdleSag;
        /// It snaps taut fast and relaxes slowly (per second).
        public const float TightenRate = 18f, RelaxRate = 0.9f;
        public static float SagStep(float sag, float target, float dt) =>
            target < sag ? System.Math.Max(target, sag - TightenRate * dt) : System.Math.Min(target, sag + RelaxRate * dt);

        /// GF-7 (build): the held cable reads as a latch, not the aim line: dim crew cyan, at least CableMinPx wide on screen
        /// (CableBase metres up close). dist is the cable's middle from the camera.
        public const float CableBase = 0.3f, CableMinPx = 2.5f;
        public static float CableWidth(float dist, float fovDeg, float screenH) =>
            Mathf.Max(CableBase, CableMinPx * 2f * Mathf.Max(0f, dist) * Mathf.Tan(fovDeg * 0.5f * Mathf.Deg2Rad) / Mathf.Max(1f, screenH));

        /// The arrival thump plays on a pulled enemy that is alive and not falling (GF-1 build: a sniper carried off its ledge is still in
        /// the air at the yank's end; its landing is SniperFell's own cue).
        public static bool ArriveNow(bool alive, float fallFrom) => alive && fallFrom <= 0f;

        /// GF-5 (build): after a pull to a heavy enemy a pink ring at the pilot's feet tells the mech from the walker it is now touching.
        public static bool FootRing(int b) => b == 3;
        public const float FootRingRadius = 4.5f, FootRingLife = 0.6f;

        /// GF-3 (build): the stun mark at the cable end shows while a winch Perfect's stun runs on the latched enemy...
        public static bool StunMarkUp(int winchOn, bool winchStun, float stag) => (winchOn == 1 || winchOn == 3) && winchStun && stag > 0f;
        public const float EdgeInset = 0.08f;
        /// ...and only near or past the frame edge (the halo is on screen otherwise): vp is the anchor's viewport point; clamped is where
        /// the mark goes, pulled inside the inset (a point behind the camera is mirrored and pushed to the edge).
        public static bool EdgeMark(Vector3 vp, float inset, out Vector2 clamped)
        {
            var d = new Vector2(vp.x - 0.5f, vp.y - 0.5f);
            if (vp.z < 0f) d = -d;
            float lim = 0.5f - inset;
            bool inside = vp.z > 0f && Mathf.Abs(d.x) <= lim && Mathf.Abs(d.y) <= lim;
            if (inside) { clamped = new Vector2(vp.x, vp.y); return false; }
            if (d.sqrMagnitude < 1e-6f) d = Vector2.down;
            float k = Mathf.Min(lim / Mathf.Max(1e-4f, Mathf.Abs(d.x)), lim / Mathf.Max(1e-4f, Mathf.Abs(d.y)));
            if (vp.z > 0f) k = Mathf.Min(k, 1f);
            clamped = new Vector2(0.5f, 0.5f) + d * k;
            return true;
        }

        /// The drum turns a notch a pulse; the last pulse winds three.
        public const float Notch = 45f;
        public static float DrumTurn(bool final) => final ? Notch * 3f : Notch;

        // ---- the latched HUD (HlHud): a draining arc over the crosshair plus pips, nothing like the timing ring

        public const float ArcSpan = 100f;   // degrees of the arc at a full latch
        public static float ArcFill(float winchT, float latch = HlTune.WinchLatch) => winchT <= 0f ? 0f : winchT >= latch ? 1f : winchT / latch;   // latch: the raid's WinchLatch (Sandbox 8b)
        /// Pips the latch started with: 3, or 1 after a Miss launch (GDD-D170 (6)); left plus fired.
        public static int PipsTotal(int left, int fired) => System.Math.Max(0, left + fired);
        public const string Hint = "CLICK RMB \u00b7 REEL";
        /// The one-time hint: a pilot's first latch this session, gone after its first pulse or the release.
        public static bool HintUp(bool shownBefore, int winchOn, int fired) => !shownBefore && winchOn != 0 && fired == 0;

        /// The Miss retract view (GF-10): after a Miss launch the heavy line reads RETRACTING from the launch until the cable lets go,
        /// even when the sim's Retract runs out first.
        public static bool Retracting(float retract, int winchOn, int pipsTotal) => retract > 0f || (winchOn != 0 && pipsTotal <= HlTune.WinchMissPulses);
    }
}
