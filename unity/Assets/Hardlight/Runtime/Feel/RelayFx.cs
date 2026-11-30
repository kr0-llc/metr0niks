using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using Metr0niks.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardlight.Runtime.Feel
{
    // Uplink relays (GDD-D167), the feel and view layer. Views only (TDD-D16): it polls Raid.Relays and the relay counters (no new HlEv) and
    // listens to WaveCleared (never in an Uplink raid: it has no waves, GDD-D209, D228; UplinkStageFeel says which raids) and ExtractOpen (in an
    // Uplink raid, the drop); the sim never waits on it. The splice responses' streaks and bark are ResponseFx's. The HUD half is RelayFx.Hud.cs, the map half Ui/NetsightRelays.cs.
    //   the mast     a gunmetal pole with a splice box, a cyan screen and a lamp; the lamp, the screen and a ground spill glow cyan within GlowR
    //                (60 m), dark beyond; a notched ring of 12 round the box shows its kept progress (Relay.Hold), lit notch by notch; spliced,
    //                every notch lit and the lamp steady and dim
    //   the guards   when a relay's guards take their posts (60 m, Relay.Posted), a dust puff, a few red sparks and a soft landing at each post,
    //                so they never pop in
    //   the hold     within the sim's reach "HOLD E · SPLICE RELAY" (with "· 40% KEPT" when it has kept progress) over a notched cyan ring; a soft
    //                tick each half second while the local pilot holds; a latch click on a let-go (never the fail sound: the progress stays)
    //   the splice   a cyan spark burst and the lock-in click at the mast, a hair of shake for its pilot, "RELAY SPLICED · n OF N"; the beacon
    //                lights one more tower segment; the last one needed in the approach: "UPLINK OPEN" and the beacon turns back to cyan
    //   the lock     from wave 4's clear while relays are needed the beacon column is grey-red with one tower segment per needed relay (lit per
    //                splice), the Uplink strip reads "SPLICE RELAYS n OF N" with "NEXT RELAY n M" (HlHud, ExtractHud.Locked: no terminal arrow, no hold ring), a cyan marker over
    //                the next relay; "LOCKED · RELAYS n OF N" at the clear; E at the locked terminal: "LOCKED · RELAYS n OF N · NEXT n M" and a
    //                3 s pulse on every relay still needed (on screen or at the edge with metres)
    //   the re-seat  "RELAY MOVED", the mast stands at its new spot at once, a 2 s cyan ghost column fades at the old one
    //   the keys     GF-10: each relay's hold ticks and lock-in click have their own pitch (RelayFeel.Key by relay index)
    //   First Light  alert 1 only (in an Uplink raid with splice responses: the lock at the drop owes the pulse and the tip): at wave 3's clear with relays needed, Dz33's line when the lines file has one, else a short toast and, once a
    //                session, "TAB · NETSIGHT shows the relays"; the nearest relay's 8 s Netsight pulse runs the next time the map is open
    //   2nd splice   GDD-D228, Uplink raid, alert 1: wave 3's nudge re-keyed: RelayNudge.SecondSpliceDelay (4 s) after the second splice with a
    //                relay still needed, Dz33's RelaysNearby line (else the toast) and the nearest relay's Netsight pulse at the next map open
    //   all early    every relay needed spliced before wave 4's clear: "UPLINK OPEN" at the clear (and the Krew's line when the file has one)
    // Timing that gates a beat runs on the sim's tick or its events; a rejoin's fast-forward (a tick jump) is taken in silently. Reduced effects
    // (F8): bursts halved, no shake, no throb or breath. Nothing strobes: every pulse is under 1 Hz.

    /// Pure numbers and words behind the relay feel; the EditMode tests read them.
    public static class RelayFeel
    {
        public const float GlowR = 60f, HoldTickGap = 0.5f, SpliceTrauma = 0.05f, NearR = 12f, FarR = 80f;
        public const float CallLife = 2.6f, LockLife = 3.4f, OpenLife = 3.2f, MovedLife = 2.2f, NudgeLife = 3f, PressLife = 2.4f;
        public const float GhostLife = 2f, PressPulse = 3f, FlashLife = 1.2f;
        /// GF-5: the locked beacon's segments: 10 m bands from 12 m up, 4 m apart, 2.4 times the column's width (it widens with distance).
        public const float SegmentBase = 12f, SegmentHeight = 10f, SegmentGap = 4f, SegmentWiden = 2.4f;
        public const int NotchCount = 12, SpliceSparks = 14, SpliceDust = 6, GuardDust = 5, GuardSparks = 3, MaxBurst = 40, MaxMarkers = 4;
        /// A tick gap larger than this between two frames is a rejoin's fast-forward: taken in silently.
        public const int JumpTicks = 30;
        /// The locked beacon: grey with a State-red cast (GF-4), never the crew's cyan until the relays are spliced.
        public static readonly Color LockedBeacon = new Color(0.56f, 0.38f, 0.4f);
        public const string Splice = "SPLICE RELAY", Moved = "RELAY MOVED", Open = "UPLINK OPEN", Kept = "KEPT";

        /// The hold prompt with the bound Use key (E by default).
        public static string Prompt(string useKey = "E") => "HOLD " + useKey + " · " + Splice;
        /// The prompt with the relay's kept progress (GF-6): "HOLD E · SPLICE RELAY · 40% KEPT"; no KEPT part at 0.
        public static string PromptKept(string useKey, int keptPercent) => keptPercent > 0 && keptPercent < 100 ? Prompt(useKey) + " · " + keptPercent + "% " + Kept : Prompt(useKey);
        /// A hold fraction as a whole percent, rounded down so 100 shows only when full.
        public static int Percent(float hold) => Mathf.Clamp(Mathf.FloorToInt(hold * 100f + 1e-3f), 0, 100);
        /// The notches lit for a kept progress (0..NotchCount).
        public static int Notches(float hold) => Mathf.Clamp(Mathf.FloorToInt(hold * NotchCount + 1e-3f), 0, NotchCount);

        /// The Uplink objective while any relay is needed (GF-4): "SPLICE RELAYS n OF N" (N the relays the lock asks for, never a hard-coded 2).
        public static string Objective(int spliced, int required) => "SPLICE RELAYS " + Mathf.Min(spliced, required) + " OF " + required;
        /// The lock's call-out at wave 4's clear: "LOCKED · RELAYS n OF N".
        public static string LockCall(int spliced, int required) => "LOCKED · RELAYS " + Mathf.Min(spliced, required) + " OF " + required;
        /// The distance to the next relay: "NEXT 85 M".
        public static string Next(int metres) => "NEXT " + metres + " M";
        /// The objective's sub line: "NEXT RELAY 85 M".
        public static string NextRelay(int metres) => "NEXT RELAY " + metres + " M";
        /// E at the locked terminal: "LOCKED · RELAYS n OF N · NEXT 85 M" (no NEXT part when no relay is left to walk to).
        public static string PressCall(int spliced, int required, int metres) => metres >= 0 ? LockCall(spliced, required) + " · " + Next(metres) : LockCall(spliced, required);
        /// A splice's call-out: "RELAY SPLICED · n OF N".
        public static string SplicedCall(int spliced, int required) => "RELAY SPLICED · " + Mathf.Min(spliced, required) + " OF " + required;
        /// A marker's words over a relay: "RELAY 85 M".
        public static string Marker(int metres) => "RELAY " + metres + " M";

        /// First Light's fallback nudge at wave 3's clear (Dz33's comms line replaces it when the lines file has a RelaysNearby line).
        public static string NudgeText() => "UPLINK RELAYS LOCK THE TERMINAL · SPLICE THEM NOW";
        /// The one-time tip under it, with the bound Netsight key.
        public static string Tip(string netsightKey = "TAB") => netsightKey + " · NETSIGHT shows the relays";

        /// The locked beacon's tower segments: one per relay the lock asks for, lit one per splice.
        public static int Segments(int required) => Mathf.Max(0, required);
        public static int LitSegments(int spliced, int required) => Mathf.Clamp(spliced, 0, Mathf.Max(0, required));
        /// The beacon reads locked: the point is lit (the approach) and the lock still holds.
        /// GF-8: the sky beam over an unspliced relay in the approach, BeamH tall and BeamW wide (reads to about 450 m).
        public const float BeamH = 90f, BeamW = 0.9f;
        /// GF-6: the jet cell's ring (JetRingD across) shows within JetNear of it; the chip within JetChipR while the mech is below the roof.
        public const float JetRingD = 6f, JetNear = 40f, JetChipR = 12f;
        public static string JetChip(string key) => "JET \u00b7 " + key;
        public static bool BeaconLocked(Raid r) => r != null && r.RelaysShown;   // GF-1 (kr0 2026-11-23): from wave 1's clear, not only the approach

        /// The mast's glow at plan distance d: 0 beyond GlowR, rising to 1 at the mast (eased).
        public static float Glow(float d) => d >= GlowR ? 0f : Mathf.SmoothStep(0f, 1f, 1f - Mathf.Max(0f, d) / GlowR);
        /// GF-10 (GDD-D209): each relay has its own key, so the hold ticks and the lock-in click tell the relays apart by ear: semitones 0, +3,
        /// +5 and -2 by relay index (wrapping past four), the hold's climb (up to +40%) on top. Never past about 1.9 times the base pitch.
        static readonly float[] keys = { 1f, 1.1892f, 1.3348f, 0.8909f };
        public const float HoldClimb = 0.4f, LockPitch = 1.15f;
        public static float Key(int relay) => relay < 0 ? 1f : keys[relay % keys.Length];
        /// A hold tick's pitch on relay `relay` with kept progress `hold` (0..1).
        public static float HoldPitch(int relay, float hold) => Key(relay) * (1f + HoldClimb * Mathf.Clamp01(hold));
        /// The lock-in click's pitch when relay `relay` is spliced.
        public static float SplicePitch(int relay) => LockPitch * Key(relay);

        /// The splice's shake falls off with distance: full within NearR, none past FarR.
        public static float Fall(float d) => 1f - Mathf.Clamp01((d - NearR) / (FarR - NearR));
        /// A burst's count, halved with reduced effects (at least 1).
        public static int Count(int n, bool reduced) => reduced ? Mathf.Max(1, n / 2) : n;
        /// The whole splice burst stays under MaxBurst particles.
        public static int SpliceParticles(bool reduced) => Count(SpliceSparks, reduced) + Count(SpliceDust, reduced);
        /// One post's puff (a relay posts 2 or 3 guards: at most 24 particles).
        public static int GuardParticles(bool reduced) => Count(GuardDust, reduced) + Count(GuardSparks, reduced);

        /// A call-out's alpha at age: eases in, holds, fades; never flashes.
        /// A call-out or tip card's alpha while the splice prompt may be up: nothing draws over the prompt (playtest 2026-11-25).
        public static float CallAlphaOver(bool promptUp, float age, float life) => promptUp ? 0f : CallAlpha(age, life);
        public static float CallAlpha(float age, float life) => VaultFeel.CallAlpha(age, life);
        /// The ghost column's alpha at age (0..GhostLife): eases out, never blinks.
        public static float GhostAlpha(float age) => age < 0f || age >= GhostLife ? 0f : 1f - Mathf.SmoothStep(0f, 1f, age / GhostLife);
        /// The HUD pulse's ring scale at age: a slow outward ring (0.8 Hz), still in reduced effects.
        public static float PulseScale(float age, bool calm) => calm ? 1.3f : 1f + 0.8f * (age * 0.8f - Mathf.Floor(age * 0.8f));

        /// The relay whose prompt shows for a mech (GDD-D207 (3, 4)): the one the sim's hold would take now, E held or not (Raid.HoldPick: in reach,
        /// nearest the aim within 60 degrees, else the nearest), so the prompt and the hold always name the same object; -1 none.
        public static int PromptRelay(Raid raid, Mech m)
        {
            if (raid == null || m == null || m.Dead || m.InMap || raid.State != RaidState.Playing || raid.Phase >= ExtractPhase.Boss) return -1;
            return raid.HoldPick(m.Idx, out int idx) == Raid.HoldRelay && idx >= 0 && idx < raid.Relays.Count ? idx : -1;
        }

        /// The local pilot is holding a relay (the hold ticks): its index, else -1.
        public static int Holding(Raid raid, int local)
        {
            var rs = raid.Relays;
            for (int i = 0; i < rs.Count; i++) if (!rs[i].Spliced && rs[i].HoldBy == local && local >= 0) return i;
            return -1;
        }

        /// The relay the guide points at: the sim's trail goal while it is a relay, else the nearest unspliced relay to (x, z) while any is
        /// needed; -1 none.
        public static int NextRelay(Raid raid, float x, float z)
        {
            if (raid == null || !raid.RelaysLocked) return -1;
            int g = raid.TrailGoalRelay;
            var rs = raid.Relays;
            if (g >= 0 && g < rs.Count && !rs[g].Spliced) return g;
            return Nearest(raid, x, z);
        }

        /// The nearest unspliced relay to (x, z) in plan; -1 none.
        public static int Nearest(Raid raid, float x, float z)
        {
            if (raid == null) return -1;
            int best = -1; float bd = float.MaxValue; var rs = raid.Relays;
            for (int i = 0; i < rs.Count; i++)
            {
                if (rs[i].Spliced) continue;
                float d = (rs[i].X - x) * (rs[i].X - x) + (rs[i].Z - z) * (rs[i].Z - z);
                if (d < bd) { bd = d; best = i; }
            }
            return best;
        }

        /// Whole metres in plan from (x, z) to relay r.
        public static int Metres(Relay r, float x, float z) => Mathf.RoundToInt(Mathf.Sqrt((r.X - x) * (r.X - x) + (r.Z - z) * (r.Z - z)));

        /// The relays a locked press pulses: every one still unspliced while the lock holds (any of them opens it).
        public static int PulseCount(Raid raid)
        {
            if (raid == null || !raid.RelaysLocked) return 0;
            int n = 0; var rs = raid.Relays; for (int i = 0; i < rs.Count; i++) if (!rs[i].Spliced) n++;
            return n;
        }
    }

    /// GDD-D228, D229: an Uplink raid has no waves (Raid.Wave stays 0, no WaveStart or WaveCleared). The views that used to key on a wave key
    /// on the raid's stage instead, read from the relay and extract state: 1 from the drop, one more per relay spliced (at most 4), 5 from the
    /// hack (the boss and the charge). Liberation and every other raid keep their wave. Pure, so the tests read it; views only.
    public static class UplinkStageFeel
    {
        public const int BossStage = 5;
        /// A raid with no waves: the Uplink raid (GDD-D228). Liberation keeps its five waves.
        public static bool WaveFree(RaidKind kind) => kind == RaidKind.Uplink;
        public static bool WaveFree(Raid r) => r != null && r.Spec != null && WaveFree(r.Spec.Kind);

        /// The Uplink stage: 1 from the drop, + 1 a splice (at most 4), BossStage from the activation on.
        public static int Stage(ExtractPhase phase, int spliced)
        {
            if (phase == ExtractPhase.Boss || phase == ExtractPhase.Charge || phase == ExtractPhase.Choose) return BossStage;
            return 1 + Mathf.Clamp(spliced, 0, BossStage - 2);
        }

        /// The number the music reads where it read the wave: the wave in a raid with waves; in an Uplink raid 5 (the boss track) from the
        /// hack, else 1 (the district's raid track). Never 3: no splice plays the boss track.
        public static int MusicWave(RaidKind kind, ExtractPhase phase, int spliced, int wave)
            => !WaveFree(kind) ? wave : Stage(phase, spliced) >= BossStage ? BossStage : 1;
        public static int MusicWave(Raid r) => r == null ? 0 : r.Responses ? (r.UplinkStage >= BossStage ? BossStage : 1)   // the sim's own stage (Raid.UplinkStage)
            : MusicWave(r.Spec != null ? r.Spec.Kind : RaidKind.Liberation, r.Phase, r.RelaysSpliced, r.Wave);

        /// The number the ambience's combat pulse reads where it read the wave: the wave, or the Uplink stage (1..5), so the pulse is there from
        /// the drop and climbs with each splice and the hack.
        public static int PulseWave(RaidKind kind, ExtractPhase phase, int spliced, int wave) => !WaveFree(kind) ? wave : Stage(phase, spliced);
        public static int PulseWave(Raid r) => r == null ? 0 : r.Responses ? Mathf.Max(1, r.UplinkStage)   // the sim's own stage (Raid.UplinkStage)
            : PulseWave(r.Spec != null ? r.Spec.Kind : RaidKind.Liberation, r.Phase, r.RelaysSpliced, r.Wave);
    }

    /// The relays' beats at the wave clears (views only): First Light's nudge at wave 3's clear (alert 1, relays needed, once a raid), and at
    /// wave 4's clear (the Uplink lighting) LOCKED with relays needed, else UPLINK OPEN when the district has relays. The nudge owes the
    /// nearest relay's Netsight pulse until the map is next open.
    public enum RelayBeat : byte { None, Nudge, Locked, Open }

    public sealed class RelayNudge
    {
        bool nudged, lit;
        public bool PulseOwed { get; private set; }
        public void Clear() { nudged = false; lit = false; PulseOwed = false; lateAt = -1; lateDone = false; }
        /// A rejoin's fast-forward: an owed pulse and a waiting reminder are dropped (no beat replays late).
        public void Skip() { PulseOwed = false; if (lateAt >= 0) { lateAt = -1; lateDone = true; } }

        /// A wave's clear: the nudge at wave 3, alert 1, with relays still needed; once a raid. Never in a raid with no waves (waveFree: the
        /// Uplink raid, GDD-D228), whatever event reaches it.
        public RelayBeat OnWaveCleared(int wave, int alert, int placed, int needed, bool waveFree = false)
        {
            if (waveFree || nudged || placed <= 0 || wave != 3 || alert != 1 || needed <= 0) return RelayBeat.None;
            nudged = true; PulseOwed = true;
            return RelayBeat.Nudge;
        }

        /// The Uplink lighting (wave 4's clear): LOCKED with relays needed, UPLINK OPEN when every needed relay was spliced first; once a raid.
        public RelayBeat OnLit(int placed, int needed)
        {
            if (lit || placed <= 0) return RelayBeat.None;
            lit = true; PulseOwed = PulseOwed && needed > 0;
            return needed > 0 ? RelayBeat.Locked : RelayBeat.Open;
        }

        /// GDD-D209: an Uplink raid lights its terminal locked at the drop and has no wave 3 to clear, so at alert 1 the lock at the drop owes the
        /// nearest relay's Netsight pulse and the one-time Netsight tip instead (true: show the tip); once a raid, and never after the wave-3 nudge.
        public bool OnDropLock(int alert, int needed)
        {
            if (nudged || alert != 1 || needed <= 0) return false;
            nudged = true; PulseOwed = true;
            return true;
        }

        // GDD-D228: wave 3's clear (First Light's nudge) has no twin in an Uplink raid; its slot is the second splice's response. At alert 1,
        // with a relay still needed, the second splice arms the reminder; it speaks SecondSpliceDelay after the splice (the response has
        // landed and Dz33's ResponseSecond bark has been read), and owes the nearest relay's Netsight pulse again. Once a raid.
        public const float SecondSpliceDelay = 4f;
        public static int SecondSpliceTicks => Mathf.RoundToInt(SecondSpliceDelay * FixedClock.Hz);
        int lateAt = -1; bool lateDone;
        public bool LateArmed => lateAt >= 0;

        /// The relays spliced now and the last splice's tick: arms the reminder at the second splice, at alert 1 with a relay still needed;
        /// once. A splice older than the delay (a join or a rejoin's fast-forward) is taken in silently: no late beat.
        public void OnSplices(int spliced, int alert, int needed, int spliceTick, int now)
        {
            if (lateDone || lateAt >= 0 || spliced < 2) return;
            if (alert != 1 || needed <= 0 || spliceTick < 0 || now - spliceTick >= SecondSpliceTicks) { lateDone = true; return; }
            lateAt = spliceTick;
        }

        /// True on the one frame the reminder speaks; a last splice while it waits (no relay needed) cancels it.
        public bool LateTick(int tick, int needed)
        {
            if (lateAt < 0 || lateDone) return false;
            if (needed <= 0) { lateAt = -1; lateDone = true; return false; }
            if (tick - lateAt < SecondSpliceTicks) return false;
            lateAt = -1; lateDone = true; PulseOwed = true;
            return true;
        }

        /// True once, when the owed pulse may start (the map is open).
        public bool PulseDue(bool mapOpen, int needed)
        {
            if (!PulseOwed) return false;
            if (needed <= 0) { PulseOwed = false; return false; }
            if (!mapOpen) return false;
            PulseOwed = false;
            return true;
        }
    }

    /// E at the locked terminal: Raid.LockedPressTick moves every tick a pilot holds it; a new press is a jump past a held run.
    public sealed class LockedPress
    {
        /// Ticks without a press that end a hold (a quarter second: a slow frame never splits one hold into two presses).
        public static int Gap => Mathf.Max(3, FixedClock.Hz / 4);
        int last = -1;
        public void Take(int tick) { last = tick; }
        /// True when (tick, by) is a new press by the local pilot (not the same hold carried on).
        public bool New(int pressTick, int by, int local)
        {
            if (pressTick < 0 || pressTick == last) return false;
            bool fresh = last < 0 || pressTick - last > Gap;
            last = pressTick;
            return fresh && by == local;
        }
    }

    /// Draws the relays in the street, the hold, the splice, the lock and the beats. Mounted by HlRunner after the vaults.
    public sealed partial class RelayFx : MonoBehaviour
    {
        sealed class Mast
        {
            public Transform Root, Ring; public Material Lamp, Screen, SpillMat; public Renderer Spill; public Renderer[] Notch;
            public int Lit = -1, Moves; public bool Spliced, Posted; public float Flash;
            public Transform Ghost; public Material GhostMat; public float GhostAge = -1f;
            public GameObject Beam, JetRing;   // GF-8 the sky beam; GF-6 the jet cell's ring (a Roof relay with a jet only)
        }

        static readonly Color Gunmetal = HlPalette.Hex("3b4048"), Dark = HlPalette.Hex("24262c");
        static readonly Color Cyan = Hardlight.InkKit.Ink.Cyan;
        static bool tipShown;                                   // the Netsight tip shows once a session

        HlRunner runner; HlFeel feel;
        Raid seen;
        readonly List<Mast> masts = new List<Mast>();
        readonly RelayNudge nudge = new RelayNudge();
        readonly LockedPress press = new LockedPress();
        Transform world; Material bodyMat, notchOn, notchOff, segOff, segOn, inkMat, beamMat; Texture2D soft;
        Transform segRoot; Renderer[] segs = new Renderer[0]; Renderer beaconR; MaterialPropertyBlock mpb; bool tinted; float segFlash = -1f;
        int lastSpliceTick = -1, lastMoveTick = -1, lastTick = -1, lastHold = -1, lastLitSeg = -1, jetChipFor = -1;
        bool jetChipShown;
        float holdTickT;
        bool wasLocked;

        public int NudgesShown { get; private set; }
        /// GDD-D228: the second splice's reminders shown in an Uplink raid (tests).
        public int LateNudges { get; private set; }
        public int MovedCalls { get; private set; }
        public int OpenCalls { get; private set; }
        public int PressCalls { get; private set; }
        public RelayNudge Nudge => nudge;
        /// The beacon is drawn locked (grey-red) and how many tower segments are lit (tests and captures).
        public bool BeaconTinted => tinted;
        public int SegmentsLit => lastLitSeg;

        public void Init(HlRunner r)
        {
            runner = r; feel = r != null ? r.FeelLayer : null;
            if (runner != null) { runner.SimEvent -= OnSim; runner.SimEvent += OnSim; }
            if (r != null && GetComponent<ResponseFx>() == null) gameObject.AddComponent<ResponseFx>().Init(r);   // GDD-D209 GF-10: the splice responses' sky streaks
        }

        void OnEnable() { if (runner != null) { runner.SimEvent -= OnSim; runner.SimEvent += OnSim; } }
        void OnDisable() { if (runner != null) runner.SimEvent -= OnSim; }

        // Events arrive only from dispatched ticks (a rejoin's fast-forward clears its events unseen).
        void OnSim(HlEvent e)
        {
            if (runner == null || runner.Raid == null) return;
            var raid = runner.Raid;
            if (raid.RelaysPlaced == 0) return;
            if (e.Type == HlEv.WaveCleared)
            {
                if (nudge.OnWaveCleared(e.A, raid.Spec.Alert, raid.RelaysPlaced, raid.RelaysNeeded, UplinkStageFeel.WaveFree(raid)) == RelayBeat.Nudge) ShowNudge();
            }
            else if (e.Type == HlEv.ExtractOpen)
            {
                var beat = nudge.OnLit(raid.RelaysPlaced, raid.RelaysNeeded);
                if (beat == RelayBeat.Locked)
                {
                    Call(RelayFeel.LockCall(raid.RelaysSpliced, raid.RelaysRequired), RelayFeel.LockedBeacon, RelayFeel.LockLife);
                    Say(CommsBeat.RelaysLocked);
                    if (UplinkStageFeel.WaveFree(raid) && nudge.OnDropLock(raid.Spec.Alert, raid.RelaysNeeded) && !tipShown)   // GDD-D209, D228: no wave 3 to nudge at
                    { tipShown = true; Tip(RelayFeel.Tip(KeyMap.KeyLabel(KeyMap.Current.Get(Act.Netsight)).ToUpperInvariant())); }
                }
                else if (beat == RelayBeat.Open) ShowOpen(raid);
            }
        }

        // ---- the raid changes: rebuild the masts, take the counters as they stand (a view never replays a splice)

        void Rebuild(Raid raid)
        {
            seen = raid;
            if (world != null) Destroy(world.gameObject);
            for (int i = 0; i < masts.Count; i++) { Kill(masts[i].Lamp); Kill(masts[i].Screen); Kill(masts[i].SpillMat); Kill(masts[i].GhostMat); }
            Untint(); masts.Clear(); nudge.Clear(); segs = new Renderer[0]; segRoot = null; beaconR = null; segFlash = -1f; lastLitSeg = -1; wasLocked = false;
            lastHold = -1;
            ClearHud();
            var map = Map; if (map != null) map.ClearPulse();
            TakeCounters(raid);
            if (raid == null || raid.RelaysPlaced == 0) return;
            world = new GameObject("relays").transform; world.SetParent(transform, false);
            if (bodyMat == null)
            {
                bodyMat = Lit("relay gunmetal", Gunmetal, Color.black);
                notchOff = Lit("relay notch off", Dark, Color.black);
                notchOn = Lit("relay notch on", Cyan, Cyan * 2.2f);
                segOff = Lit("relay segment off", Dark, RelayFeel.LockedBeacon * 0.15f);   // an empty dark slot on the grey-red column
                inkMat = Lit("relay segment ink", HlPalette.Hex("14121c"), Color.black);
                segOn = Lit("relay segment on", Color.Lerp(Cyan, Color.white, 0.35f), Cyan * 4.5f);   // GF-5: white-hot cyan, reads at 150 m
            }
            var rs = raid.Relays;
            for (int i = 0; i < rs.Count; i++) masts.Add(MakeMast(rs[i]));
        }

        void TakeCounters(Raid raid)
        {
            lastSpliceTick = raid != null ? raid.LastSpliceTick : -1; lastMoveTick = raid != null ? raid.LastMoveTick : -1;
            lastTick = raid != null ? raid.Tick : -1;
            press.Take(raid != null ? raid.LockedPressTick : -1);
            if (raid == null) return;
            var rs = raid.Relays;
            for (int i = 0; i < masts.Count && i < rs.Count; i++) { masts[i].Spliced = rs[i].Spliced; masts[i].Posted = rs[i].Posted; masts[i].Moves = rs[i].Moves; }
        }

        NetsightRelays Map => runner != null && runner.Net != null && runner.Net.Map != null ? runner.Net.Map.Relays : null;

        Mast MakeMast(Relay r)
        {
            var root = new GameObject("relay " + r.Index).transform; root.SetParent(world, false);
            root.position = new Vector3(r.X, r.Floor, r.Z);
            Piece(root, PrimitiveType.Cube, new Vector3(0f, 0.15f, 0f), new Vector3(1.6f, 0.3f, 1.6f), bodyMat, "foot");
            Piece(root, PrimitiveType.Cylinder, new Vector3(0f, 3.6f, 0f), new Vector3(0.35f, 3.6f, 0.35f), bodyMat, "pole");
            Piece(root, PrimitiveType.Cube, new Vector3(0f, 6.4f, 0f), new Vector3(2.6f, 0.16f, 0.16f), bodyMat, "crossbar");
            Piece(root, PrimitiveType.Cube, new Vector3(0f, RelaySites.RelayMid, 0f), new Vector3(1.3f, 1.3f, 1.0f), bodyMat, "splice box");
            var screen = Lit("relay screen", Cyan * 0.4f, Color.black);
            Piece(root, PrimitiveType.Cube, new Vector3(0f, RelaySites.RelayMid + 0.1f, 0.52f), new Vector3(0.95f, 0.7f, 0.06f), screen, "screen front");
            Piece(root, PrimitiveType.Cube, new Vector3(0f, RelaySites.RelayMid + 0.1f, -0.52f), new Vector3(0.95f, 0.7f, 0.06f), screen, "screen back");
            var lamp = Lit("relay lamp", Cyan * 0.4f, Color.black);
            Piece(root, PrimitiveType.Sphere, new Vector3(0f, 7.45f, 0f), Vector3.one * 0.8f, lamp, "lamp");
            // the notched ring of kept progress round the box: 12 notches clockwise from north, seen from above
            var ring = new GameObject("kept ring").transform; ring.SetParent(root, false); ring.localPosition = new Vector3(0f, RelaySites.RelayMid, 0f);
            var notch = new Renderer[RelayFeel.NotchCount];
            for (int k = 0; k < notch.Length; k++)
            {
                float a = (k + 0.5f) * Mathf.PI * 2f / notch.Length;
                var go = Piece(ring, PrimitiveType.Cube, new Vector3(Mathf.Sin(a) * 2.1f, 0f, Mathf.Cos(a) * 2.1f), new Vector3(0.85f, 0.24f, 0.3f), notchOff, "notch " + k);
                go.transform.localRotation = Quaternion.Euler(0f, a * Mathf.Rad2Deg, 0f);
                notch[k] = go.GetComponent<Renderer>();
            }
            if (soft == null) soft = SoftDisc();
            var spillMat = new Material(HlShaderRefs.Find("Sprites/Default")) { name = "relay spill", mainTexture = soft };
            var spill = Quad(root, "spill", spillMat, new Vector3(0f, 0.06f, 0f), new Vector3(9f, 1f, 9f));
            var ghostMat = new Material(HlShaderRefs.Find("Sprites/Default")) { name = "relay ghost" };
            var ghost = new GameObject("ghost").transform; ghost.SetParent(world, false);
            Piece(ghost, PrimitiveType.Cylinder, new Vector3(0f, 5f, 0f), new Vector3(1.6f, 5f, 1.6f), ghostMat, "ghost column");
            ghost.gameObject.SetActive(false);
            var m = new Mast { Root = root, Ring = ring, Lamp = lamp, Screen = screen, Spill = spill, SpillMat = spillMat, Notch = notch, Spliced = r.Spliced, Posted = r.Posted, Moves = r.Moves, Ghost = ghost, GhostMat = ghostMat };
            // GF-8 (game-feel 2026-11-23, the Foundry relay tour): a thin cyan sky beam over the mast, BeamH tall, so an unspliced relay
            // reads from about 450 m in the approach (more than a screen-edge chevron); view only
            if (beamMat == null) beamMat = Lit("relay sky beam", Color.Lerp(Cyan, Color.white, 0.2f), Cyan * 2.6f);
            m.Beam = Piece(root, PrimitiveType.Cylinder, new Vector3(0f, 8f + RelayFeel.BeamH * 0.5f, 0f), new Vector3(RelayFeel.BeamW, RelayFeel.BeamH * 0.5f, RelayFeel.BeamW), beamMat, "sky beam");
            m.Beam.SetActive(false);
            // GF-6: a Roof relay's jet cell gets a ring on the floor (the place to jet from), shown near it in the approach
            if (r.Kind == RelayKind.Roof && r.HasJet)
            {
                var jr = new GameObject("jet ring").transform; jr.SetParent(world, false); jr.position = new Vector3(r.JetX, r.JetY + 1.06f, r.JetZ);
                var jm = new Material(HlShaderRefs.Find("Sprites/Default")) { name = "relay jet ring", mainTexture = soft, color = new Color(Cyan.r, Cyan.g, Cyan.b, 0.8f) };
                Quad(jr, "ring", jm, Vector3.zero, new Vector3(RelayFeel.JetRingD, 1f, RelayFeel.JetRingD));
                m.JetRing = jr.gameObject; m.JetRing.SetActive(false);
            }
            return m;
        }

        // ---- per frame

        void Update()
        {
            var raid = runner != null ? runner.Raid : null;
            if (!ReferenceEquals(raid, seen)) Rebuild(raid);
            float now = Time.unscaledTime, dt = Time.unscaledDeltaTime;
            if (raid == null || masts.Count == 0) { ShowPrompt(-1, null, false, 1f); TickHud(dt, null, null, now); return; }
            if (feel == null && runner != null) feel = runner.FeelLayer;
            if (raid.Tick - lastTick > RelayFeel.JumpTicks) { TakeCounters(raid); nudge.Skip(); }   // a rejoin's fast-forward: no late beats
            lastTick = raid.Tick;
            int local = Mathf.Clamp(runner.LocalIdx, 0, Mathf.Max(0, raid.Mechs.Count - 1));
            var m = raid.Mechs.Count > 0 ? raid.Mechs[local] : null;
            var rs = raid.Relays;
            bool calm = FeelSettings.Reduced;
            for (int i = 0; i < masts.Count && i < rs.Count; i++)
            {
                var mast = masts[i]; var r = rs[i];
                if (r.Moves != mast.Moves) Moved(mast, r);
                if (r.Posted && !mast.Posted) Posted(raid, r);
                mast.Posted = r.Posted;
                float dist = m != null ? Plan(m.X, m.Z, r.X, r.Z) : float.MaxValue;
                Shade(mast, r, RelayFeel.Glow(dist), now, calm, dt);
                TickGhost(mast, dt);
                bool wanted = RelayFeel.BeaconLocked(raid) && !r.Spliced && !HlPhoto.On;
                if (mast.Beam != null && mast.Beam.activeSelf != wanted) mast.Beam.SetActive(wanted);
                if (mast.JetRing != null)
                {
                    bool near = wanted && m != null && Plan(m.X, m.Z, r.JetX, r.JetZ) < RelayFeel.JetNear;
                    if (mast.JetRing.activeSelf != near) mast.JetRing.SetActive(near);
                    bool chip = near && Plan(m.X, m.Z, r.JetX, r.JetZ) < RelayFeel.JetChipR && m.Y < r.Floor - 2f;
                    if (chip && !jetChipShown) Tip(RelayFeel.JetChip(KeyMap.KeyLabel(KeyMap.Current.Get(Act.Jet)).ToUpperInvariant()));
                    if (i == jetChipFor || chip) { jetChipShown = chip; jetChipFor = chip ? i : -1; }
                }
            }
            // The breather call-out ("RELAYS n OF N · NEXT m M") is gone (playtest 2026-11-25): the Uplink strip already says SPLICE RELAYS n OF N with NEXT RELAY m M live,
            // and the call's distance was a snapshot at the breather, so the two disagreed. One strip, one distance.
            Splices(raid, local);
            Hold(raid, m, local, dt);
            TickBeacon(raid, now, dt, calm);
            Pressed(raid, m, local, now);
            if (UplinkStageFeel.WaveFree(raid))   // GDD-D228: the second splice's reminder (wave 3's nudge has no clear to key on here)
            {
                nudge.OnSplices(raid.RelaysSpliced, raid.Spec.Alert, raid.RelaysNeeded, raid.LastSpliceTick, raid.Tick);
                if (nudge.LateTick(raid.Tick, raid.RelaysNeeded)) { LateNudges++; if (!Say(CommsBeat.RelaysNearby)) { Call(RelayFeel.NudgeText(), Cyan, RelayFeel.NudgeLife); UiSfx.Play(Sfx.TipChime, 0.35f, 1f); } }
            }
            var map = Map;
            if (nudge.PulseDue(runner.Net != null && runner.Net.Open, raid.RelaysNeeded))
            {
                int near = m != null ? RelayFeel.Nearest(raid, m.X, m.Z) : -1;
                if (near >= 0 && map != null) map.Pulse(near, now);
            }
            TickHud(dt, raid, m, now);
        }

        // The mast's light: the lamp breathes and the spill shows within GlowR; spliced, the lamp holds steady and dim; the ring's notches
        // follow the kept progress (swapped only when the count changes).
        void Shade(Mast mast, Relay r, float glow, float now, bool calm, float dt)
        {
            int lit = mast.Spliced ? RelayFeel.NotchCount : RelayFeel.Notches(r.Hold);
            if (lit != mast.Lit)
            {
                for (int k = 0; k < mast.Notch.Length; k++) mast.Notch[k].sharedMaterial = k < lit ? notchOn : notchOff;
                mast.Lit = lit;
            }
            mast.Flash = Mathf.MoveTowards(mast.Flash, 0f, dt / RelayFeel.FlashLife);
            bool ring = glow > 0.01f || mast.Flash > 0f || mast.Spliced;
            if (mast.Ring.gameObject.activeSelf != ring) mast.Ring.gameObject.SetActive(ring);
            if (mast.Spliced)
            {
                float f = mast.Flash;
                mast.Lamp.SetColor("_EmissionColor", Cyan * (0.6f + 3f * f));
                mast.Screen.SetColor("_EmissionColor", Cyan * (0.5f + 2f * f));
                mast.Spill.enabled = f > 0.01f || glow > 0.01f;
                if (mast.Spill.enabled) { var c = Cyan; c.a = 0.18f * Mathf.Max(glow, 0f) + 0.5f * f; mast.SpillMat.color = c; }
                return;
            }
            float breathe = calm ? 1f : 0.8f + 0.2f * Mathf.Sin(now * 2.5f + r.Index);   // 0.4 Hz, never a blink
            bool held = r.HoldBy >= 0;
            mast.Lamp.SetColor("_EmissionColor", Cyan * (0.25f + 2.2f * glow * breathe + (held ? 1f : 0f)));
            mast.Screen.SetColor("_EmissionColor", Cyan * (0.1f + 1.6f * glow * (held ? 1.4f : 1f)));
            mast.Spill.enabled = glow > 0.01f;
            if (mast.Spill.enabled) { var c = Cyan; c.a = 0.4f * glow * breathe; mast.SpillMat.color = c; }
        }

        // A re-seat: the mast stands at its new spot at once, the ghost glows at the old one for GhostLife, and "RELAY MOVED".
        void Moved(Mast mast, Relay r)
        {
            mast.Moves = r.Moves;
            mast.Root.position = new Vector3(r.X, r.Floor, r.Z);
            mast.Ghost.position = new Vector3(r.OldX, r.OldFloor, r.OldZ);
            mast.Ghost.gameObject.SetActive(true); mast.GhostAge = 0f;
            Call(RelayFeel.Moved, Cyan, RelayFeel.MovedLife); MovedCalls++;
            if (feel != null) feel.Audio.Play(Sfx.NetOut, 0.4f, 0.9f, null);
            if (Map != null) Map.Moved(r.Index, Time.unscaledTime);
        }

        void TickGhost(Mast mast, float dt)
        {
            if (mast.GhostAge < 0f) return;
            mast.GhostAge += dt;
            float a = RelayFeel.GhostAlpha(mast.GhostAge);
            if (a <= 0f) { mast.GhostAge = -1f; mast.Ghost.gameObject.SetActive(false); return; }
            var c = Cyan; c.a = 0.35f * a; mast.GhostMat.color = c;
        }

        // The guards take their posts (60 m): a small dust puff and a few red sparks at each post and a soft landing, so they never pop in.
        void Posted(Raid raid, Relay r)
        {
            if (feel == null) return;
            bool reduced = FeelSettings.Reduced;
            var es = raid.Enemies; int n = 0;
            for (int i = 0; i < es.Count; i++)
            {
                var e = es[i];
                if (!e.Alive || !e.Relay || e.RelayOf != r.Index || e.RespOf >= 0) continue;
                var at = new Vector3(e.X, e.CentreY, e.Z);
                feel.Bursts.Emit(Burst.Dust, new Vector3(e.X, e.Y + 0.3f, e.Z), RelayFeel.Count(RelayFeel.GuardDust, reduced), Vector3.up, 1.2f);
                feel.Bursts.Emit(Burst.Sparks, at, RelayFeel.Count(RelayFeel.GuardSparks, reduced), Vector3.down, 0.8f, HlPalette.GovGlow);
                if (n++ == 0) feel.Audio.Play(Sfx.Land, 0.3f, 1.25f, at);
            }
        }

        // A new splice (or more than one in a frame): the burst and the lock-in click at the mast, a hair of shake for its pilot, the call-out,
        // the map's link line pulse; the last one needed in the approach opens the Uplink.
        void Splices(Raid raid, int local)
        {
            if (raid.LastSpliceTick == lastSpliceTick) return;
            var rs = raid.Relays; var cam = runner.Cam;
            for (int i = 0; i < rs.Count && i < masts.Count; i++)
            {
                var r = rs[i]; var mast = masts[i];
                if (!r.Spliced || mast.Spliced) continue;
                mast.Spliced = true; mast.Flash = 1f; mast.Lit = -1;
                bool reduced = FeelSettings.Reduced;
                var at = new Vector3(r.X, r.BoxY, r.Z);
                if (feel != null && !r.Cut)
                {
                    feel.Bursts.Emit(Burst.Sparks, at, RelayFeel.Count(RelayFeel.SpliceSparks, reduced), Vector3.up, 1.1f, Cyan);
                    feel.Bursts.Emit(Burst.Dust, new Vector3(r.X, r.Floor + 0.3f, r.Z), RelayFeel.Count(RelayFeel.SpliceDust, reduced), Vector3.up, 1.2f);
                    feel.Audio.Play(Sfx.UplinkLock, r.SplicedBy == local ? 0.6f : 0.4f, RelayFeel.SplicePitch(r.Index), at);
                    if (r.SplicedBy == local)
                    {
                        float dist = cam != null ? Vector3.Distance(cam.transform.position, at) : 0f;
                        feel.CameraFx.Shake.Add(RelayFeel.SpliceTrauma * RelayFeel.Fall(dist) * FeelSettings.ShakeScale);
                    }
                }
                bool opens = !raid.RelaysLocked && raid.Phase == ExtractPhase.Approach && raid.LastSpliceRelay == r.Index;
                if (opens) ShowOpen(raid);
                else Call(RelayFeel.SplicedCall(raid.RelaysSpliced, raid.RelaysRequired), Cyan, RelayFeel.CallLife);
            }
            lastSpliceTick = raid.LastSpliceTick;
        }

        // The hold's sounds: a soft tick as the ring fills for the local pilot; a latch click on a let-go (the progress stays: not the fail sound).
        void Hold(Raid raid, Mech m, int local, float dt)
        {
            int ri = RelayFeel.PromptRelay(raid, m);
            bool live = runner.Game == null || runner.Game.Phase == Phase.Raid;
            bool dim = false;
            if (ri < 0 && InteractFeel.DimKind(raid, m, out int di) == Raid.HoldRelay) { ri = di; dim = true; }   // GDD-D207 (4): the dim ring at 2x reach
            var rr = ri >= 0 ? raid.Relays[ri] : null;
            ShowPrompt(live ? ri : -1, rr, dim, rr != null ? InteractFeel.PromptAlphaAt(runner.Cam, new Vector3(rr.X, rr.BoxY, rr.Z)) : 1f);
            int holding = RelayFeel.Holding(raid, local);
            if (holding >= 0 && feel != null)
            {
                holdTickT -= dt;
                if (holdTickT <= 0f) { holdTickT = RelayFeel.HoldTickGap; feel.Audio.Play(Sfx.HoldTick, 0.32f, RelayFeel.HoldPitch(holding, raid.Relays[holding].Hold), null); }
            }
            else
            {
                if (lastHold >= 0 && feel != null && lastHold < raid.Relays.Count && !raid.Relays[lastHold].Spliced) feel.Audio.Play(Sfx.Clang, 0.22f, 1.9f, null);   // the latch
                holdTickT = 0f;
            }
            lastHold = holding;
        }

        // ---- the locked beacon: the column grey-red through a property block (the district view's own materials are untouched) and one tower
        // segment per needed relay round it, lit one per splice; on the last splice they flash cyan and go.

        void TickBeacon(Raid raid, float now, float dt, bool calm)
        {
            bool locked = RelayFeel.BeaconLocked(raid);
            var dv = runner.DistrictView;
            if (locked && beaconR == null && dv != null) { var t = dv.transform.Find("extract beacon"); if (t != null) beaconR = t.GetComponent<Renderer>(); }
            if (locked && beaconR != null && dv.BeaconShown)
            {
                if (mpb == null) mpb = new MaterialPropertyBlock();
                beaconR.GetPropertyBlock(mpb); mpb.SetColor("_Colour", RelayFeel.LockedBeacon); beaconR.SetPropertyBlock(mpb); tinted = true;
            }
            else if (tinted) Untint();
            if (wasLocked && !locked && raid.Phase == ExtractPhase.Approach) segFlash = 0f;
            wasLocked = locked;
            int need = RelayFeel.Segments(raid.RelaysRequired);
            bool show = (locked || segFlash >= 0f) && dv != null && dv.BeaconShown && need > 0 && !HlPhoto.On;   // photo mode hides the column: the segments too
            if (!show) { if (segRoot != null && segRoot.gameObject.activeSelf) segRoot.gameObject.SetActive(false); return; }
            if (segRoot == null || segs.Length != need) BuildSegments(need);
            if (!segRoot.gameObject.activeSelf) segRoot.gameObject.SetActive(true);
            var p = new Vector3(raid.ExtractX, raid.ExtractY, raid.ExtractZ);
            var cam = runner.Cam;
            float w = DistrictView.WidthAt(cam != null ? Vector3.Distance(cam.transform.position, p) : 0f) * RelayFeel.SegmentWiden;
            segRoot.position = p; segRoot.localScale = new Vector3(w, 1f, w);
            int lit = RelayFeel.LitSegments(raid.RelaysSpliced, raid.RelaysRequired);
            if (segFlash >= 0f)
            {
                segFlash += dt;
                if (segFlash >= RelayFeel.FlashLife) { segFlash = -1f; segRoot.gameObject.SetActive(false); return; }
                lit = need;
                float s = 1f + (calm ? 0f : 0.25f * (1f - segFlash / RelayFeel.FlashLife));
                segRoot.localScale = new Vector3(w * s, 1f, w * s);
            }
            if (lit != lastLitSeg)
            {
                for (int i = 0; i < segs.Length; i++) segs[i].sharedMaterial = i < lit ? segOn : segOff;
                lastLitSeg = lit;
            }
        }

        void BuildSegments(int n)
        {
            if (segRoot != null) Destroy(segRoot.gameObject);
            segRoot = new GameObject("relay beacon segments").transform; segRoot.SetParent(world, false);
            segs = new Renderer[n]; lastLitSeg = -1;
            for (int i = 0; i < n; i++)   // from the bottom: the first splice lights the lowest segment
            {
                float y = RelayFeel.SegmentBase + i * (RelayFeel.SegmentHeight + RelayFeel.SegmentGap);
                segs[i] = Piece(segRoot, PrimitiveType.Cylinder, new Vector3(0f, y + RelayFeel.SegmentHeight * 0.5f, 0f), new Vector3(1f, RelayFeel.SegmentHeight * 0.5f, 1f), segOff, "segment " + i).GetComponent<Renderer>();
                // GF-5: ink collars top and bottom, a touch wider, so each segment reads as its own drawn band against the column
                Piece(segRoot, PrimitiveType.Cylinder, new Vector3(0f, y, 0f), new Vector3(1.1f, 0.45f, 1.1f), inkMat, "collar low " + i);
                Piece(segRoot, PrimitiveType.Cylinder, new Vector3(0f, y + RelayFeel.SegmentHeight, 0f), new Vector3(1.1f, 0.45f, 1.1f), inkMat, "collar high " + i);
            }
        }

        void Untint()
        {
            if (beaconR != null) { if (mpb == null) mpb = new MaterialPropertyBlock(); beaconR.GetPropertyBlock(mpb); mpb.Clear(); beaconR.SetPropertyBlock(mpb); }
            tinted = false;
        }

        // ---- E at the locked terminal: the call with the next relay's metres and a 3 s pulse on every relay still needed

        void Pressed(Raid raid, Mech m, int local, float now)
        {
            if (!press.New(raid.LockedPressTick, raid.LockedPressBy, local)) return;
            int next = m != null ? RelayFeel.NextRelay(raid, m.X, m.Z) : -1;
            int metres = next >= 0 ? RelayFeel.Metres(raid.Relays[next], m.X, m.Z) : -1;
            Call(RelayFeel.PressCall(raid.RelaysSpliced, raid.RelaysRequired, metres), RelayFeel.LockedBeacon, RelayFeel.PressLife); PressCalls++;
            PulseMarkers(now);
            if (feel != null) feel.Audio.Play(Sfx.Denied, 0.3f, 0.85f, null);
        }

        void ShowOpen(Raid raid)
        {
            OpenCalls++;
            Call(RelayFeel.Open, Cyan, RelayFeel.OpenLife);
            var comms = runner != null && runner.Hud != null ? runner.Hud.Comms : null;
            if (!ResponseFeel.OpenSaid(comms != null ? comms.Queue.Current : CommsBeat.None, comms != null ? comms.Queue.Waiting : CommsBeat.None))
                Say(CommsBeat.UplinkOpen);   // GF-10: the splice's own bark already said the Uplink is open (ResponseOpen); one line, not two
            if (feel != null) feel.Audio.Play(Sfx.BeaconUp, 0.55f, 1.1f, null);
        }

        void ShowNudge()
        {
            NudgesShown++;
            if (!Say(CommsBeat.RelaysNearby)) { Call(RelayFeel.NudgeText(), Cyan, RelayFeel.NudgeLife); UiSfx.Play(Sfx.TipChime, 0.35f, 1f); }
            if (!tipShown) { tipShown = true; Tip(RelayFeel.Tip(KeyMap.KeyLabel(KeyMap.Current.Get(Act.Netsight)).ToUpperInvariant())); }
        }

        // The Krew's line for a beat when the lines file has words for it (true: said).
        bool Say(CommsBeat b)
        {
            var comms = runner != null && runner.Hud != null ? runner.Hud.Comms : null;
            if (comms == null || comms.Queue.Lines(b) == null) return false;
            comms.Queue.Push(b, FeelSettings.Reduced);
            return true;
        }

        // ---- helpers

        static float Plan(float ax, float az, float bx, float bz) => Mathf.Sqrt((ax - bx) * (ax - bx) + (az - bz) * (az - bz));

        static Material Lit(string name, Color baseCol, Color emission)
        {
            var m = new Material(HlPalette.Lit) { name = name };
            m.SetColor("_BaseColor", baseCol); m.SetColor("_EmissionColor", emission);
            return m;
        }

        static GameObject Piece(Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Material mat, string name)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false); go.transform.localPosition = pos; go.transform.localScale = scale;
            go.GetComponent<MeshFilter>().sharedMesh = PrimitiveMeshes.Get(type);
            var r = go.GetComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        static Renderer Quad(Transform parent, string name, Material mat, Vector3 pos, Vector3 scale)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false); go.transform.localPosition = pos; go.transform.localScale = scale;
            go.GetComponent<MeshFilter>().sharedMesh = PrimitiveMeshes.GroundQuad();
            var r = go.GetComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            return r;
        }

        // A soft round spot (white, alpha falling to the rim), for the ground spill and the ghost.
        static Texture2D SoftDisc()
        {
            const int n = 64;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "relay spill", wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    float dx = (i + 0.5f) / n * 2f - 1f, dy = (j + 0.5f) / n * 2f - 1f, r = Mathf.Sqrt(dx * dx + dy * dy);
                    px[j * n + i] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01(1f - r) * Mathf.Clamp01(1f - r)));
                }
            t.SetPixels32(px); t.Apply(false, true);
            return t;
        }

        static void Kill(Object o) { if (o == null) return; if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }

        void OnDestroy()
        {
            Untint();
            for (int i = 0; i < masts.Count; i++) { Kill(masts[i].Lamp); Kill(masts[i].Screen); Kill(masts[i].SpillMat); Kill(masts[i].GhostMat); }
            Kill(bodyMat); Kill(notchOn); Kill(notchOff); Kill(segOff); Kill(segOn); Kill(inkMat); Kill(soft);
        }
    }
}
