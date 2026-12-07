using System;
using Hardlight.Sim;
using Metr0niks.Core;
using UnityEngine;

namespace Hardlight.Runtime.Ui
{
    /// <summary>What the objective readout under the strip's line draws (GDD-D211 (3)).</summary>
    public enum ReadoutKind { None, Segments, Pips, Bar }

    /// <summary>One readout: five wave segments (three in First Light) (Liberation), three relay pips (Uplink) or a zone or Extract bar.</summary>
    public struct StripReadout
    {
        public ReadoutKind Kind;
        public int Count, Lit;        // segments or pips in all, and how many are full or spliced
        public float Part;            // Segments: the fill of segment Lit (the one filling), 0..1; Bar: the bar's fill
        public int EliteMask;         // Segments: bit i set when wave i + 1 holds an Elite
        public bool Capped;           // Segments: the segment in play is full and waits on its kills (the lock tick)
        public bool Pulse;            // Segments: capped with the last few marked (GF-2): the lock tick pulses
        public bool Paused;           // Bar: nobody in the zone (greys)
        public bool Pink;             // Bar: the Extract prompt's run-out
        public int Cams;              // GDD-D214 (5): standing Liberation cameras as pips beside the bar; -1 hidden (no cameras on this raid)
    }

    // GDD-D211 (S4, option A): the top of the screen shows one short line (what to do now) and under it one progress readout, per mission kind.
    // No wave counter, no kill count, no metres or direction: those live on the world markers and their edge arrows. Wave arrivals and Elites
    // are 2 s toasts under it. Pure: reads a Raid, the HUD draws it and the tests call it directly. Convoy, Strike and Sabotage keep their own
    // strips (MissionHud), so the line is null for them; while the boss bar is up the bar and its beat stand in (the strip hides).
    public static class ObjectiveStrip
    {
        // ---- words (every line 28 characters or fewer; HardlightObjectiveStripTests)
        /// <summary>GDD-D228 (5): the arrival toast of a splice's response in an Uplink raid.</summary>
        public const string ResponseInbound = "RESPONSE INBOUND";
        public const string HoldBlock = "HOLD THE BLOCK", ClearWave = "CLEAR THE WAVE", StateIn = "STATE IN THE ZONE", GetIn = "GET IN THE ZONE",
            BreakCams = "BREAK THE CAMERAS", Liberated = "LIBERATED · EXTRACT";   // GDD-D272: no key names in objective lines (the key pill shows the key)
        public const string Splice = "SPLICE THE RELAYS", Hack = "HACK THE UPLINK", HoldZone = "HOLD THE ZONE", ExtractEnter = "EXTRACT",   // GDD-D272: was "EXTRACT ▸ ENTER"; the key is on the key pill
            GetReady = "GET READY";
        // GDD-D213, kr0 2026-12-02 (desk 608bd4da, 7dede434): First Light's card is a quest line, two or three words, no key names
        // (the small icon hint names the key only when the pilot stalls, GDD-D245)
        public const string TutMove = "MOVE TO POINT", TutJetDash = "JUMP AND DASH", TutJet = "JUMP", TutDash = "DASH", TutAirDash = "AIR DASH",
            TutShoot = "SHOOT THE DRONES", TutHeavy = "LAND THE HEAVY", TutCut = "CUT THE WALKER", TutBox = "SPLICE THE BOX";
        // P2 (GF-1, DP-9): HEAVY's line waits for the walker to land; GF-3: the box's line comes BoxDelay after the HEAVY pass (PERFECT's read)
        public const string WalkerIncoming = "WALKER INCOMING";
        public const float BoxDelay = 1.2f;
        // P2 (DP-6): the cameras are named from wave 1 while they stand (the pips beside the segments count them)
        public const string HoldBlock3 = HoldBlock + " · 3 CAMERAS", HoldBlock2 = HoldBlock + " · 2 CAMERAS", HoldBlock1 = HoldBlock + " · 1 CAMERA";
        // kr0 2026-12-02: First Light's hunt. The line is DESTROY THE CAMERAS; the six camera pips under it
        // show how many of the six are down. SECURE THE AREA is the zone (the waves), as before.
        public const string CheckNetsight = "SWITCH ON NETSIGHT", TraceCameras = "TRACE THE CAMERAS", LeaveNetsight = "LEAVE NETSIGHT", SecureArea = "SECURE THE AREA";   // GDD-D267: vision, Trace, leave
        public const int MaxChars = 28;

        // ---- layout, canvas px at the 1920 x 1080 reference (HlHud's scaler expands, so 1280 x 720 is the same canvas)
        public const float MaxW = 520f;                          // the plan's cap at 1080p: the strip never runs wider
        public const float LineY = 54f, LineH = 46f;             // the line's centre down from the top, its box height
        public const int LineSize = 40, LineMinSize = 24;        // best fit inside MaxW: a 28-character line never overruns it
        public const float ReadoutY = 94f, ReadoutH = 18f;       // the readout's centre down from the top
        public const float SegW = 64f, SegGap = 8f;              // five segments: 352 px (three in the First Light mission)
        public const float PipD = 22f, PipGap = 14f;             // three relay pips: 94 px
        public const float BarW = 352f;
        public const float CamGap = 18f, CamD = 16f, CamStep = 24f;   // the camera pips right of the segments (to 258 px from the centre)
        public const float Bottom = ReadoutY + ReadoutH * 0.5f;  // the strip's foot, 103 px down: the toast (from 164) sits clear under it
        // P2 (DP-13): the strip sits on the cream paper plate the comms cards use, ink words on it, so the State hologram's glare and a
        // threat under it never wash it out. The plate spans the line and the readout with PlatePad round them.
        public const float PlatePad = 10f, PlatePadX = 24f;
        public const float PlateTop = LineY - LineH * 0.5f - PlatePad;   // 21 px down
        /// The plate's height: the line alone, or down to the readout's foot.
        public static float PlateH(bool readout) => (readout ? Bottom : LineY + LineH * 0.5f) + PlatePad - PlateTop;
        /// The plate's width: the line's drawn width or the readout's, whichever is wider, with PlatePadX each side; never past MaxW + the pad.
        public static float PlateW(float lineW, float readoutW) => Mathf.Min(MaxW, Mathf.Max(lineW, readoutW)) + 2f * PlatePadX;
        /// The plate in canvas px from the bottom left.
        public static Rect PlateRect(Vector2 canvas, bool coop, float lineW, float readoutW, bool readout)
        {
            float w = PlateW(lineW, readoutW), h = PlateH(readout);
            return new Rect(CentreX(canvas, coop) - w * 0.5f, canvas.y - PlateTop - h, w, h);
        }
        /// P2 for P3: the global shader vector the HUD sets to the plate's rect in viewport units (xMin, yMin, xMax, yMax; 0..1, bottom-left
        /// origin), all zero while the strip is down. P3's holograms and screens dim inside it.
        public const string StripBoxId = "_HlStripBox";
        public static Vector4 StripBox(Rect plate, Vector2 canvas) => canvas.x <= 0f || canvas.y <= 0f ? Vector4.zero
            : new Vector4(plate.xMin / canvas.x, plate.yMin / canvas.y, plate.xMax / canvas.x, plate.yMax / canvas.y);
        public static float SegmentsW => SegmentsWOf(5);
        /// <summary>QA F10 (2026-12-06): n segments wide (three in First Light, five elsewhere).</summary>
        public static float SegmentsWOf(int n) => n * SegW + Mathf.Max(0, n - 1) * SegGap;

        /// <summary>GDD-D214 (5): the cameras still standing in a Liberation (Raid.LibCamsLeft, S7), -1 when none stands or the raid has none: the
        /// three pips show only while a camera stands. A hook so a test can feed it.</summary>
        public static Func<Raid, int> CamsLeft = LibCamsLeft;
        public static int LibCamsLeft(Raid r) { int n = r != null && r.Spec != null && r.Spec.Kind == RaidKind.Liberation && r.LibCamsShown ? r.LibCamsLeft : 0; return n > 0 ? n : -1; }   // GDD-D213: hidden until First Light's box shows them

        /// <summary>The kinds the strip speaks for: the Uplink raid and Liberation.</summary>
        public static bool Owns(Raid r) => r != null && r.Spec != null && (r.Spec.Kind == RaidKind.Uplink || r.Spec.Kind == RaidKind.Liberation);

        /// <summary>The Uplink raid counts its waves only in the old one-wave rules (no splice responses): the breather strip and the wave toasts
        /// belong there alone (GDD-D209: an Uplink raid has no counter; Liberation's waves are its segments).</summary>
        public static bool CountedWaves(Raid r) => r != null && r.Spec != null && r.Spec.Kind == RaidKind.Uplink && !r.Responses;

        /// <summary>The strip is drawn: a kind it speaks for, playing (or LIBERATED's prompt), the street view, and no boss bar up.</summary>
        public static bool Shown(Raid r, bool street, bool bossBarUp) => street && !bossBarUp && Line(r) != null;

        /// <summary>The one line, or null when the strip has nothing to say (another kind, not playing).</summary>
        public static string Line(Raid r)
        {
            if (!Owns(r) || r.State != RaidState.Playing) return null;
            return r.Spec.Kind == RaidKind.Liberation ? LibLine(r) : UplinkLine(r);
        }

        /// <summary>kr0 2026-12-02: First Light's own line for its Scout, Hunt and Waves phases (pure; null for Training, whose beats TutLine speaks, for Extract,
        /// whose prompt is LIBERATED, and for any raid that is not First Light).</summary>
        public static string FirstLightText(Raid r)
        {
            if (r == null || !r.FlOn || r.Liberated) return null;
            switch (r.FlPhase)
            {
                case FlPhase.Scout: return !r.FlNetsightSeen ? CheckNetsight : !r.FlTraced ? TraceCameras : LeaveNetsight;
                case FlPhase.Hunt: return DestroyCameras;  
                case FlPhase.Waves:
                    if (!r.LibStarted) return SecureArea;
                    if (r.LibHeld) return StateIn;
                    if (LibCapped(r)) return ClearWave;
                    if (r.LibInside == 0 && r.Breather <= 0f) return GetIn;
                    return SecureArea;
                default: return null;
            }
        }

        /// kr0 2026-12-02: the hunt's line is just DESTROY THE CAMERAS; the six pips under it count the cameras down.
        public const string DestroyCameras = "DESTROY THE CAMERAS";

        static string LibLine(Raid r)
        {
            if (r.TutActive) return TutLine(r);   // GDD-D213: First Light's beats
            var fl = FirstLightText(r); if (fl != null) return fl;
            if (r.Liberated) return Liberated;
            if (r.LibCamsWait) return BreakCams;   // GDD-D214 (4): the sim's own wait (S7 review minor 5); the count is the camera pips beside the bar (D211: no count in the line)
            if (!r.LibStarted) return GetIn;
            if (r.LibHeld) return StateIn;
            if (LibCapped(r)) return ClearWave;
            if (r.LibInside == 0 && r.Breather <= 0f) return GetIn;
            return HoldLine(CamsLeft(r));
        }

        /// HOLD THE BLOCK, with the cameras still standing named (P2, DP-6): "HOLD THE BLOCK · 3 CAMERAS"; plain once none stands.
        public static string HoldLine(int cams) => cams >= 3 ? HoldBlock3 : cams == 2 ? HoldBlock2 : cams == 1 ? HoldBlock1 : HoldBlock;

        /// P2 (GF-1, DP-9): First Light's training walker is still dropping (or not down yet): the HEAVY line and Dz33's wait for its landing.
        public static bool WalkerDropping(Raid r)
        {
            if (r == null || r.TutStage != TutStep.Heavy) return false;
            foreach (var e in r.Enemies) if (e.Alive && e.Id == r.TutWalkerId) return e.Dropping;
            return true;
        }

        /// P2 (GF-3): the HOLD E beat's line waits BoxDelay after the HEAVY pass, so PERFECT and the bestiary have the frame to themselves.
        public static bool BoxWaits(Raid r) => r != null && r.TutStage == TutStep.Box && r.TutT < BoxDelay && r.TutHint == 0;

        /// P2 (GF-1): the HEAVY line is up (walker landed, a ringed heavy): the reticle's timing ring pulses at its target size to show which
        /// ring "RELEASE ON RING" means.
        public static bool RingCue(Raid r)
        {
            var l = Line(r);
            return l != null && (ReferenceEquals(l, TutHeavy));
        }

        /// <summary>GDD-D213: the beat's line. JET AND DASH drops each verb once it is done (the tick).</summary>
        public static string TutLine(Raid r)
        {
            switch (r.TutStage)
            {
                case TutStep.Move: return null;      // kr0 2026-12-03: no quest card for MOVE or JETS AND DASH: Dz33's line and the key pills say it once
                case TutStep.JetDash: return null;
                case TutStep.Shoot: return TutShoot;
                case TutStep.Heavy: return WalkerDropping(r) ? WalkerIncoming : r.TutCutter ? TutCut : TutHeavy;   // review M2: the cutter has no ring
                case TutStep.Box: return BoxWaits(r) ? null : TutBox;
                default: return null;
            }
        }


        /// <summary>The segment in play is full and its kills are left: CLEAR THE WAVE and the lock tick.</summary>
        public static bool LibCapped(Raid r) => r.LibStarted && r.Wave > 0 && r.LibNext == 0 && r.Breather <= 0f && r.LibWavesEnded < r.Wave
            && r.LibFill >= r.LibCap - 1e-5f && !r.LibWaveCleared;

        static string UplinkLine(Raid r)
        {
            if (r.Choosing) return ExtractEnter;
            switch (r.Phase)
            {
                case ExtractPhase.Approach: return r.RelaysShown ? Splice : Hack;
                case ExtractPhase.Boss: return null;   // kr0 2026-12-02: the boss fight has no strip words, only the name banner and Spooky J's one line
                case ExtractPhase.Charge:
                    if (r.ChargedHold) return null;
                    return r.InsideCount() == 0 ? GetIn : HoldZone;
                case ExtractPhase.Secure: return r.ExtractLingerAt >= 0 ? ExtractHud.ExtractingText(r) : ExtractHud.ExtractAt;   // GDD-D265: the quiet Uplink ending; the box names no key, HOLD E stays on the terminal prompt (GDD-D272)
                default:
                    if (r.RelaysShown) return Splice;
                    return r.Wave <= 0 ? GetReady : ClearWave;   // the old counted waves (no splice responses): no counter, the line only
            }
        }

        /// <summary>The readout under the line.</summary>
        public static StripReadout Readout(Raid r)
        {
            var o = new StripReadout { Cams = -1 };
            if (!Owns(r) || r.State != RaidState.Playing) return o;
            if (r.Choosing) { o.Kind = ReadoutKind.Bar; o.Part = ExtractHud.ChooseFill(r); o.Pink = true; return o; }   // review M2: the 6 s run-out, both kinds
            if (r.Spec.Kind == RaidKind.Liberation && r.TutActive)   // GDD-D213: a pip per verb or drone, the box's hold as a bar; nothing for MOVE and HEAVY
            {
                switch (r.TutStage)
                {
                    case TutStep.JetDash: o.Kind = ReadoutKind.Pips; o.Count = r.TutWantsAirDash ? 3 : 2; o.Lit = (r.TutJetDone ? 1 : 0) + (r.TutDashDone ? 1 : 0) + (r.TutAirDashDone ? 1 : 0); break;   // GDD-D280: the air dash is the third pip
                    case TutStep.Shoot: o.Kind = ReadoutKind.Pips; o.Count = TutTune.Drones; o.Lit = Mathf.Min(o.Count, r.TutDronesDown); break;
                    case TutStep.Box: o.Kind = ReadoutKind.Bar; o.Part = r.TutBoxHold; break;
                }
                return o;
            }
            if (r.FlOn && r.FlPhase == FlPhase.Hunt)   // kr0 2026-12-02: a pip per State camera, lit once it is down
            {
                o.Kind = ReadoutKind.Pips; o.Count = Mathf.Max(1, r.FlCamsTotal); o.Lit = Mathf.Clamp(r.FlCamsTotal - r.FlCamsLeft, 0, o.Count);
                return o;
            }
            if (r.FlOn && r.FlPhase == FlPhase.Scout) return o;   // nothing to count yet
            if (r.Spec.Kind == RaidKind.Liberation)
            {
                o.Kind = ReadoutKind.Segments; o.Count = r.LibSegmentsTotal;
                o.Lit = r.Liberated ? r.LibSegmentsTotal : r.LibSegments;
                o.Part = o.Lit >= r.LibSegmentsTotal ? 0f : Mathf.Clamp01(r.LibFill * r.LibSegmentsTotal - o.Lit);
                o.EliteMask = EliteMask(r);
                o.Capped = !r.Liberated && LibCapped(r);
                if (o.Capped) foreach (var e in r.Enemies) if (e.Marked && Raid.isWaveUnit(e)) { o.Pulse = true; break; }
                o.Cams = r.Liberated ? -1 : CamsLeft(r);
                return o;
            }
            if (r.Phase == ExtractPhase.Secure) { o.Kind = ReadoutKind.Bar; o.Part = r.ExtractHoldFill; o.Pink = true; return o; }   // GDD-D265: the extract hold, then full through the countdown
            if (r.QuietEnd && r.Phase == ExtractPhase.Boss) return o;   // GDD-D265: no charge in an Uplink raid
            if (r.Phase == ExtractPhase.Boss || r.Phase == ExtractPhase.Charge)
            {
                o.Kind = ReadoutKind.Bar; o.Part = Mathf.Clamp01(r.Charge); o.Paused = r.Charging && !r.ChargedHold && r.InsideCount() == 0;
                return o;
            }
            if (r.RelaysPlaced > 0 && (r.Phase == ExtractPhase.Approach || r.RelaysShown))
            {
                o.Kind = ReadoutKind.Pips; o.Count = Mathf.Min(3, r.RelaysRequired); o.Lit = Mathf.Min(o.Count, r.RelaysSpliced);
            }
            return o;
        }

        // ---- toasts (GDD-D211 (4)): a wave's arrival, its Elite and its end, 2 s under the strip; never a standing counter

        /// <summary>The toast for this event on this raid, or null for none. handled is true when the strip owns the event (the HUD's old wave
        /// toasts stay quiet).</summary>
        public static string Toast(Raid r, in HlEvent e, out bool handled)
        {
            handled = false;
            if (r == null || r.Spec == null) return null;
            if (r.Spec.Kind == RaidKind.Liberation)
            {
                switch (e.Type)
                {
                    case HlEv.LibIncoming: handled = true; return EliteWave(r, e.A) ? "Wave " + e.A + " · Elite incoming" : "Wave " + e.A + " incoming";
                    case HlEv.WaveStart: handled = true; return null;    // the call 3 s ahead said it
                    case HlEv.EnemySpawn: if (e.V > 0) { handled = true; return null; } break;   // review minor 2: the call named the Elite; one toast
                    case HlEv.WaveCleared: handled = true; return e.A < r.LibSegmentsTotal ? "Wave " + e.A + " held" : null;   // the last wave's end is LIBERATED
                }
                return null;
            }
            if (r.Spec.Kind == RaidKind.Uplink && r.Responses && (e.Type == HlEv.WaveStart || e.Type == HlEv.WaveCleared)) { handled = true; return null; }   // GDD-D209: no counted waves
            if (r.Spec.Kind == RaidKind.Uplink && r.Responses && e.Type == HlEv.SpliceResponse && e.B >= 0) { handled = true; return ResponseInbound; }   // GDD-D228 (5): a splice's arrival, never a wave
            return null;
        }

        static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Raid, System.Runtime.CompilerServices.StrongBox<int>> masks =
            new System.Runtime.CompilerServices.ConditionalWeakTable<Raid, System.Runtime.CompilerServices.StrongBox<int>>();
        /// <summary>Bit i set when wave i + 1 holds an Elite; worked out once per raid (the table is fixed for it) and held weakly.</summary>
        public static int EliteMask(Raid r)
        {
            if (masks.TryGetValue(r, out var box)) return box.Value;
            int m = 0;
            for (int w = 1; w <= r.LibSegmentsTotal; w++) if (EliteWave(r, w)) m |= 1 << (w - 1);
            masks.Add(r, new System.Runtime.CompilerServices.StrongBox<int>(m));
            return m;
        }

        /// <summary>Wave n of this raid's table holds an Elite.</summary>
        public static bool EliteWave(Raid r, int wave)
        {
            if (wave < 1 || wave > r.Rules.Waves.Length) return false;
            WaveTable.Counts(r.Rules, wave, r.LevelNo, r.Plan, out _, out _, out int el);
            return el > 0;
        }

        // ---- rects, canvas px from the bottom left

        /// <summary>The strip's centre x: the canvas middle, stepped right of the partner card in co-op.</summary>
        public static float CentreX(Vector2 canvas, bool coop) => canvas.x * 0.5f + (coop ? HudText.CoopWaveShift : 0f);

        /// <summary>The whole strip (the line and the readout with its camera pips): MaxW wide, from the line's top to the readout's foot.</summary>
        public static Rect Area(Vector2 canvas, bool coop)
        {
            float top = LineY - LineH * 0.5f;
            return new Rect(CentreX(canvas, coop) - MaxW * 0.5f, canvas.y - Bottom, MaxW, Bottom - top);
        }

        /// <summary>The readout's drawn width for this readout (the camera pips in).</summary>
        public static float ReadoutW(in StripReadout o)
        {
            switch (o.Kind)
            {
                case ReadoutKind.Segments: return SegmentsWOf(o.Count > 0 ? o.Count : 5) + (o.Cams >= 0 ? 2f * (CamGap + 2f * CamStep + CamD) : 0f);   // centred on the segments: both sides
                case ReadoutKind.Pips: return o.Count * PipD + (o.Count - 1) * PipGap;
                case ReadoutKind.Bar: return BarW;
                default: return 0f;
            }
        }

        /// <summary>Where segment i sits, its left edge from the strip's centre.</summary>
        public static float SegX(int i) => SegX(i, 5);
        /// <summary>Where segment i of n sits, its left edge from the strip's centre (the n segments centred).</summary>
        public static float SegX(int i, int n) => -SegmentsWOf(n) * 0.5f + i * (SegW + SegGap);
        /// <summary>Where pip i of n sits, its centre from the strip's centre.</summary>
        public static float PipX(int i, int n) => (i - (n - 1) * 0.5f) * (PipD + PipGap);
        /// <summary>Where camera pip i sits, its centre from the strip's centre (right of the segments).</summary>
        public static float CamX(int i) => CamX(i, 5);
        /// <summary>Camera pip i right of n segments.</summary>
        public static float CamX(int i, int n) => SegmentsWOf(n) * 0.5f + CamGap + CamD * 0.5f + i * CamStep;
    }
}
