using System.Collections.Generic;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using Metr0niks.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Hardlight.Runtime.Feel
{
    // State vaults and cameras (GDD-D166), the feel and view layer. Views only (TDD-D16): it polls Raid.Vaults, Raid.Cameras and the vault
    // counters (no new HlEv) and listens to WaveCleared and ExtractOpen; the sim never waits on it. The HUD half is VaultFx.Hud.cs.
    //   the door     a gunmetal plate on the wall with an amber frame; the frame and a ground spill glow up within GlowR (60 m), dark beyond;
    //                cracked, the plate swings open and the frame goes grey; sealed (from the Uplink's activation) grey and dark too
    //   a camera     a gunmetal body aimed at its door, a red lens, a faint red cone to the door (within ConeR, thinned under 10 m so it never
    //                washes the screen); on a mast when no wall holds it; shot, it droops, the lens goes dark, a spark puff, a quiet crack and,
    //                while its vault is shut, a 1 s "CAMERA DOWN · SQUAD -1"
    //   the hold     doors not sealed, within reach (VaultTune.Reach) "HOLD E · CRACK VAULT" over the crosshair, "SQUAD n · k CAMERAS" under it,
    //                an amber 3 s ring (Vault.Hold); a soft tick each half second, a blip on a let-go; the chase lens eases 2.5 m aside and 1.5 m
    //                up over 0.4 s while the local pilot holds, so the door and its burst are in view
    //   the breach   gunmetal chips, amber and red sparks and dust from the door, a door boom, the State siren, a trauma kick by distance, a short
    //                held frame and lens push for its pilot; then "RESPONSE SQUAD INBOUND · n" (y +200); each squad unit's drop gets a 2 s
    //                State-red edge tick toward it and a red ping on Netsight
    //   the nudge    alert 1 only: once, VaultNudge.Delay (sim ticks) after wave 1's clear (an Uplink raid, GDD-D228: UplinkDelay, 6 s, after the
    //                first splice) with no vault cracked, Dz33's line on the
    //                Krew card when the lines file has one, else a 1.7 s "STATE VAULT NEARBY · CHECK NETSIGHT AFTER THIS WAVE"; the nearest
    //                vault's 8 s Netsight pulse waits for the next lull (the next wave clear or the Uplink lighting) or the next Netsight open
    //   the seal     the Uplink lights with vaults shut: once, "VAULTS SEAL AT ACTIVATION · n LEFT"
    //   the Krew     VaultNearby, VaultCameras, VaultCracked, VaultSealed at every alert; the key prompt, the street marker and the breach
    //                payoff (counter, banner, lens beat): VaultFx.Beats.cs
    // Timing that gates a beat runs on the sim's tick (nothing advances under a pause), and a rejoin's fast-forward (a tick jump) is taken in
    // silently. Reduced effects (F8): bursts halved, no held frame, shake scaled by the camera fx, no throb on the map. Nothing strobes.

    /// Pure numbers and words behind the vault feel; the EditMode tests read them.
    public static class VaultFeel
    {
        public const float GlowR = 60f, ConeR = 50f, HoldTickGap = 0.5f;
        // kr0 2026-12-02: a State camera by the zone is 1.6x the vault camera, throws a slow red-amber beam to the ground and pans +-35 degrees over 7 s (decoration only).
        public const float LibCamScale = 1.6f, LibSweepDeg = 35f, LibSweepPeriod = 7f, LibBeamR = 4.5f, LibBeamAlpha = 0.2f, LibBeamReach = 26f;
        /// <summary>The beam's pan off its heading (degrees): a sine (ease in and out at each end), phase-offset per camera; steady with reduced effects.</summary>
        public static float LibSweep(float t, int index, bool reduced) => reduced ? 0f : LibSweepDeg * Mathf.Sin((t / LibSweepPeriod + index * 0.31f) * Mathf.PI * 2f);
        public const float BreachTrauma = InteractFeel.DoneShake, BreachHold = 0.07f, BreachPunch = InteractFeel.LensPunch, NearR = 12f, FarR = 80f;
        public const float CallLife = 3.2f, NudgeLife = 1.7f, CamDownLife = 1f, SealLife = 3f, CallIn = 0.18f, CallOut = 0.6f, SquadCallDelay = 0.35f;
        public const float EaseSide = 3.5f, EaseUp = 1.5f, EaseTime = 0.4f, DropTickLife = 2f;
        public const int Chips = 18, Sparks = 14, RedSparks = 8, Dust = 8, Cubes = 10, CamSparks = 8, CamChips = 4, MaxBurst = 60, MaxDropTicks = 6;
        /// A tick gap larger than this between two frames is a rejoin's fast-forward: taken in silently.
        public const int JumpTicks = 30;
        public const string Crack = "CRACK VAULT", CamDownText = "CAMERA DOWN · SQUAD -1";
        /// Where the call-out card sits on the 1920 x 1080 HUD (GF-6: above the crosshair, clear of the edge arrows) and its least width.
        public static readonly Vector2 CallAt = new Vector2(0f, 200f);
        public const float CallW = 600f;

        /// The hold prompt with the bound Use key (E by default).
        public static string Prompt(string useKey = "E") => "HOLD " + useKey + " · " + Crack;
        /// The price chip shows from this far (plan, and within PriceDy of the door's floor) while a camera stands over a shut, unsealed door.
        public const float PriceR = 12f, PriceDy = 6f;
        /// While the squad card shows, edge-arrow labels under it drop to this alpha (game-feel r2 GF-1).
        public const float UnderCardAlpha = 0.3f;
        public const int CallFont = 34, PriceFont = 30;

        /// The price chip's words: only "SQUAD n" in State red (rich text), the cameras in the chip's Bone.
        public static string PriceChip(int standingCams) => "<color=#ff2a3c>SQUAD " + SquadSize(standingCams) + "</color> · " + standingCams + (standingCams == 1 ? " CAMERA" : " CAMERAS");

        /// The vault whose price chip shows: the nearest shut vault within PriceR with a camera standing, doors unsealed; -1 none.
        public static int PriceVault(Raid raid, Mech m)
        {
            if (raid == null || m == null || m.Dead || m.InMap || raid.VaultsSealed || raid.State != RaidState.Playing) return -1;
            int best = -1; float bd = PriceR * PriceR;
            var vs = raid.Vaults;
            for (int i = 0; i < vs.Count; i++)
            {
                var v = vs[i];
                if (v.Cracked || Mathf.Abs(m.Y - v.Floor) > PriceDy || Standing(raid, v) == 0) continue;
                float d = (m.X - v.X) * (m.X - v.X) + (m.Z - v.Z) * (m.Z - v.Z);
                if (d <= bd) { bd = d; best = i; }
            }
            return best;
        }

        /// The prompt's sub-line: the squad a breach calls now and the cameras that still watch the door.
        public static string SquadLine(int standingCams) => "SQUAD " + SquadSize(standingCams) + " · " + standingCams + (standingCams == 1 ? " CAMERA" : " CAMERAS");

        /// The fallback nudge (Dz33's comms line replaces it when the lines file has a VaultNearby line): after the wave, never into it.
        /// kr0 2026-12-02: First Light's hunt sends the pilot to the vault camera 0 stands by.
        public const string HuntVaultText = "CHECK THE VAULT · HOLD E AT ITS DOOR";
        public static string NudgeText() => "STATE VAULT NEARBY · CHECK NETSIGHT AFTER THIS WAVE";
        /// GDD-D209, D228: an Uplink raid has no waves to wait out: the fallback names no wave there (waves: false in an Uplink raid).
        public static string NudgeText(bool waves) => waves ? NudgeText() : "STATE VAULT NEARBY · CHECK NETSIGHT";
        /// First Light teaches in order (no vault call-out before the wave-1 nudge) only where a wave 1 clears: never in an Uplink raid
        /// (GDD-D209, D228; waveFree), where the vault lines would wait on a wave that never comes.
        public static bool WaitForNudge(int alert, bool waveFree) => alert == 1 && !waveFree;

        /// The response squad's call-out: 2 drones and a walker per standing camera.
        public static string SquadText(int units) => "RESPONSE SQUAD INBOUND · " + units;
        public static int SquadSize(int standingCams) => VaultTune.SquadDrones + VaultTune.SquadWalkersPerCam * standingCams;

        /// The seal warning when the Uplink lights with vaults still shut (none when every vault is open).
        public static string SealText(int left) => left > 0 ? "VAULTS SEAL AT ACTIVATION · " + left + " LEFT" : null;

        /// The door glow at plan distance d: 0 beyond GlowR, rising to 1 at the door (eased, so it wakes as you come round the corner).
        public static float Glow(float d) => d >= GlowR ? 0f : Mathf.SmoothStep(0f, 1f, 1f - Mathf.Max(0f, d) / GlowR);

        /// The door glow with the doors sealed (from the Uplink's activation, Raid.VaultsSealed): dark, so a sealed door never invites a detour.
        public static float DoorGlow(float d, bool shut) => shut ? 0f : Glow(d);

        /// A camera cone's strength at plan distance d from the local mech: 0 beyond ConeR.
        public static float Cone(float d) => d >= ConeR ? 0f : Mathf.Clamp01((ConeR - d) / 15f);
        /// GF-11: up close (d from the door) the cone thins to 30% so it never washes the screen red.
        public static float ConeNear(float d) => Mathf.Clamp01(0.3f + (d - 4f) / 10f);

        /// The breach's shake falls off with distance: full within NearR, none past FarR.
        public static float Fall(float d) => 1f - Mathf.Clamp01((d - NearR) / (FarR - NearR));

        /// A burst's count, halved with reduced effects (at least 1).
        public static int Count(int n, bool reduced) => reduced ? Mathf.Max(1, n / 2) : n;

        /// The whole breach burst stays under MaxBurst particles.
        public static int BreachParticles(bool reduced) => Count(Chips, reduced) + Count(Sparks, reduced) + Count(RedSparks, reduced) + Count(Dust, reduced) + Count(Cubes, reduced);

        /// The mech is in the door's reach in plan and height (VaultTune.Reach, ReachDy; the sim adds the line rule, Raid.InVaultReach).
        public static bool InReach(Vault v, float x, float y, float z)
            => v != null && (x - v.X) * (x - v.X) + (z - v.Z) * (z - v.Z) <= VaultTune.Reach * VaultTune.Reach && Mathf.Abs(y - v.Floor) <= VaultTune.ReachDy;

        /// The vault whose prompt shows for a mech (GDD-D207 (3, 4)): the one the sim's hold would take now, E held or not (Raid.HoldPick: a shut
        /// door in reach with a clear line, nearest the aim within 60 degrees, else the nearest), doors not sealed; -1 none.
        public static int PromptVault(Raid raid, Mech m)
        {
            if (raid == null || m == null || m.Dead || m.InMap || raid.VaultsSealed || raid.State != RaidState.Playing) return -1;
            return raid.HoldPick(m.Idx, out int idx) == Raid.HoldVault && idx >= 0 && idx < raid.Vaults.Count ? idx : -1;
        }

        /// The cameras still standing over a vault.
        public static int Standing(Raid raid, Vault v)
        {
            int n = 0; var cs = raid.Cameras;
            for (int k = 0; k < v.Cams.Length; k++) { int ci = v.Cams[k]; if (ci >= 0 && ci < cs.Count && !cs[ci].Broken) n++; }
            return n;
        }

        /// The nearest shut vault to (x, z) in plan; -1 none.
        public static int Nearest(Raid raid, float x, float z)
        {
            int best = -1; float bd = float.MaxValue;
            if (raid == null) return -1;
            var vs = raid.Vaults;
            for (int i = 0; i < vs.Count; i++)
            {
                if (vs[i].Cracked) continue;
                float d = (vs[i].X - x) * (vs[i].X - x) + (vs[i].Z - z) * (vs[i].Z - z);
                if (d < bd) { bd = d; best = i; }
            }
            return best;
        }

        /// The local pilot is holding a shut vault's door (the camera ease): the vault index, else -1.
        public static int Holding(Raid raid, int local)
        {
            var vs = raid.Vaults;
            for (int i = 0; i < vs.Count; i++) if (!vs[i].Cracked && vs[i].HoldBy == local && vs[i].HoldTicks > 0) return i;
            return -1;
        }

        /// The camera ease (0..1) after dt toward holding or not: EaseTime each way.
        public static float Ease(float e, bool holding, float dt) => Mathf.MoveTowards(e, holding ? 1f : 0f, dt / EaseTime);

        /// A call-out's alpha at age: eases in, holds, fades; never flashes.
        public static float CallAlpha(float age, float life) => age < 0f || age >= life ? 0f : Mathf.Min(Mathf.Clamp01(age / CallIn), Mathf.Clamp01((life - age) / CallOut));

        // ---- the feel pass after kr0's playtest (2026-11-22: "i'm not sure what is the point of opening vault. i didn't get any feedback. the
        // krew didn't call them out. it wasn't obvious i needed to use netsight.")

        /// The breach banner (y +200) and the squad card under it (y +132), so the two never share a slot.
        public const float BannerLife = 3.4f, TabLife = 4f;
        public static readonly Vector2 SquadAt = new Vector2(0f, 132f);
        /// The banner: what the vault paid and where it pays, the pod named (GDD-D178: every vault drops one).
        /// "VAULT CRACKED · +10 CUBES + REPAIR POD · BANK THEM AT EXTRACT", "+ OVERCLOCK POD", then " + CRATE" when one dropped.
        public static string Banner(int cubes, PodType? pod, bool crate)
            => "VAULT CRACKED · " + CubesText(cubes) + (pod.HasValue ? " + " + PodName(pod.Value) + " POD" : "") + (crate ? " + CRATE" : "") + " · BANK THEM AT EXTRACT";
        public static string PodName(PodType t) => t == PodType.Repair ? "REPAIR" : "OVERCLOCK";
        /// The big counter that pops off the door: "+10 CUBES".
        public static string CubesText(int cubes) => "+" + cubes + " CUBES";
        public const float CounterDelay = 0.25f;   // GF-8: the +N CUBES counter pops after the CRACKED stamp (0 s), so the words do not overlap on the mech
        public const float CounterLife = 1.6f, CounterRise = 90f, CounterPop = 0.18f, CounterPopScale = 1.5f; public const int CounterFont = 80;   // game-feel r3 GF-4: bigger (was 64 pt, 1.25)
        /// The counter is kept this far in from the screen's sides and top, and this high off its bottom (1080 p canvas units).
        public const float CounterEdge = 300f, CounterFloor = 420f;
        /// The counter's scale at age: a 1.25 pop eased to 1 over CounterPop (none under reduced effects).
        public static float CounterScale(float age, bool reduced) => reduced ? 1f : 1f + (CounterPopScale - 1f) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(age / CounterPop)));

        /// The first call-out of a session teaches the key: "TAB · NETSIGHT SHOWS THE VAULT" (the bound Netsight key).
        public static string TabPrompt(string netsightKey = "TAB") => netsightKey + " · NETSIGHT SHOWS THE VAULT";

        /// The street marker over the nearest shut vault once the Krew has called one out: amber diamond, "VAULT 85 M", edge-clamped.
        public const float MarkerNear = 15f, MarkerGone = 7f;
        /// GF-2: the marker's keep-in top (px from the screen's top), so its diamond never rises into the call slot (y +200, 60 tall).
        public const float MarkerTop = 430f;
        public static string MarkerText(int metres) => "VAULT " + metres + " M";
        /// The marker's alpha at plan distance d: full from MarkerNear out, fading to nothing at MarkerGone (the door glows by then).
        public static float MarkerAlpha(float d) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((d - MarkerGone) / (MarkerNear - MarkerGone)));

        /// The breacher's camera beat: the lens pulls back and lifts over BeatOut, holds, and settles back; half as far under reduced effects.
        public const float BeatBack = 2.5f, BeatLift = 1.5f, BeatOut = 0.3f, BeatHold = 0.4f, BeatBackTime = 0.6f;
        /// The beat's strength (0..1) at age (seconds since the breach): eased out in 0.3 s, held, eased back; 0 before and after.
        public static float Beat(float age)
        {
            if (age < 0f) return 0f;
            if (age < BeatOut) { float x = age / BeatOut; return 1f - (1f - x) * (1f - x); }
            if (age < BeatOut + BeatHold) return 1f;
            float k = (age - BeatOut - BeatHold) / BeatBackTime;
            return k >= 1f ? 0f : 1f - Mathf.SmoothStep(0f, 1f, k);
        }
        public static float BeatScale(bool reduced) => reduced ? 0.5f : 1f;
    }

    /// First Light's vault nudge: once a raid, at alert 1 only, Delay after wave 1's clear on the sim's clock (a pause stops it), and only while
    /// no vault is cracked. Its Netsight pulse waits (PulseDue) for the next lull: the next wave clear, the Uplink lighting, or the map opening.
    public sealed class VaultNudge
    {
        public const float Delay = 1.2f;
        public static int DelayTicks => Mathf.RoundToInt(Delay * FixedClock.Hz);
        int armedAt = -1;
        public bool Shown { get; private set; }
        public bool Armed => armedAt >= 0;
        /// The pulse is owed: the nudge showed and its pulse has not started.
        public bool PulseOwed { get; private set; }

        public void Clear() { armedAt = -1; Shown = false; PulseOwed = false; }
        /// A rejoin's fast-forward: whatever was pending is dropped for the raid (no beat replays late).
        public void Skip() { if (!Shown) Shown = true; armedAt = -1; PulseOwed = false; }
        /// The Krew said VaultNearby first (a vault came within 60 m): the nudge is spent and its pulse is owed.
        public void Said() { if (Shown) return; Shown = true; armedAt = -1; PulseOwed = true; }

        /// A wave's clear at sim tick `tick`: arms the nudge when it is wave 1's, at alert 1, with a vault on the map and none cracked.
        public void OnWaveCleared(int wave, int alert, int vaults, int cracked, int tick)
        {
            if (Shown || armedAt >= 0) return;
            if (wave == 1 && alert == 1 && vaults > 0 && cracked == 0) armedAt = tick;
        }

        // GDD-D228: an Uplink raid has no wave 1 to clear. There the nudge keys on the first splice: it shows UplinkDelay after it (the
        // response has landed and Dz33's ResponseFirst bark has been read), so the vault is pointed at once the relays have taught Netsight.
        public const float UplinkDelay = 6f;
        public static int UplinkDelayTicks => Mathf.RoundToInt(UplinkDelay * FixedClock.Hz);

        /// The relays spliced now and the last splice's tick, in an Uplink raid: arms the nudge at the first splice, alert 1, a vault on the map
        /// and none cracked. A splice older than the delay (a join or a rejoin's fast-forward) is taken in silently.
        public void OnSplice(int spliced, int alert, int vaults, int cracked, int spliceTick, int now)
        {
            if (Shown || armedAt >= 0 || spliced < 1) return;
            if (alert != 1 || vaults <= 0 || cracked > 0 || spliceTick < 0 || now - spliceTick >= UplinkDelayTicks) { Shown = true; return; }
            armedAt = spliceTick + UplinkDelayTicks - DelayTicks;   // Tick waits DelayTicks from armedAt
        }

        /// True on the one frame the nudge shows (sim tick `tick`). A vault cracked while it waits cancels it for the raid.
        public bool Tick(int tick, int cracked)
        {
            if (armedAt < 0 || Shown) return false;
            if (cracked > 0) { armedAt = -1; Shown = true; return false; }
            if (tick - armedAt < DelayTicks) return false;
            Shown = true; armedAt = -1; PulseOwed = true;
            return true;
        }

        /// True once, when the owed pulse may start: a lull came (a later wave clear or the Uplink lighting) or the map is open.
        public bool PulseDue(bool lull, bool mapOpen)
        {
            if (!PulseOwed || !(lull || mapOpen)) return false;
            PulseOwed = false;
            return true;
        }
    }

    /// Draws the vaults and cameras in the street, the hold prompt, the breach, the squad and the nudge. Mounted by HlRunner after the feel layer.
    public sealed partial class VaultFx : MonoBehaviour
    {
        sealed class Door { public Transform Root, Plate; public Material Frame; public Renderer Spill; public Material SpillMat; public Vector3 At, Normal; public float Open; }
        sealed class CamView { public Transform Body; public Renderer Cone; public Material Lens, ConeMat; public bool Broken; public bool Lib; public float Yaw, Pitch; public int Index; }

        static readonly Color Gunmetal = HlPalette.Hex("3b4048"), Amber = HlPalette.Hex("ffb02e"), GreyFrame = HlPalette.Hex("6c6f7a");
        HlRunner runner; HlFeel feel;
        Raid seen;
        readonly List<Door> doors = new List<Door>();
        readonly List<CamView> camViews = new List<CamView>();
        readonly List<CamView> libCamViews = new List<CamView>();   // GDD-D214 (S7, plain): the Liberation's State cameras, the vault camera's mesh facing the zone
        readonly VaultNudge nudge = new VaultNudge();
        Transform world; Material plateMat; Texture2D soft; Mesh cone;
        int libCamsBroken, lastLibCamTick = -1;
        int breaches, camsBroken, squadLanded, lastCrackTick = -1, lastCamTick = -1, lastSquadTick = -1, lastTick = -1;
        float holdTickT, squadCallT = -1f; int squadCallN; int lastHold = -1;
        bool lullSeen, sealCalled;
        /// P2: the activation found vaults still shut (the Krew line and the map say it; the street shows no call). Tests.
        public bool SealWarned { get; private set; }

        public int Breaches => breaches;
        public int NudgesShown { get; private set; }
        public int SquadCalls { get; private set; }
        public int CamDownCalls { get; private set; }
        /// The Liberation cameras drawn, and those drawn broken (tests).
        public int LibCamViews => libCamViews.Count;
        public int LibCamViewsBroken { get { int n = 0; foreach (var c in libCamViews) if (c.Broken) n++; return n; } }
        public VaultNudge Nudge => nudge;

        public void Init(HlRunner r)
        {
            runner = r; feel = r != null ? r.FeelLayer : null;
            if (runner != null) { runner.SimEvent -= OnSim; runner.SimEvent += OnSim; }
            if (r != null && GetComponent<InteractFx>() == null) gameObject.AddComponent<InteractFx>().Init(r);   // GDD-D207 (5): the beats every E-hold shares
        }

        void OnEnable() { if (runner != null) { runner.SimEvent -= OnSim; runner.SimEvent += OnSim; } }
        void OnDisable() { if (runner != null) runner.SimEvent -= OnSim; }

        // Events arrive only from dispatched ticks (a rejoin's fast-forward clears its events unseen).
        void OnSim(HlEvent e)
        {
            if (runner == null || runner.Raid == null) return;
            var raid = runner.Raid;
            if (e.Type == HlEv.WaveCleared)
            {
                if (nudge.Shown) lullSeen = true;                                   // a later clear: the owed pulse may run
                nudge.OnWaveCleared(e.A, raid.Spec.Alert, raid.Vaults.Count, NetsightVaults.Cracked(raid), raid.Tick);
            }
            else if (e.Type == HlEv.ExtractOpen)
            {
                lullSeen = true;
                // P2 (DP-14): the seal leaves the centre: at the activation the centre belongs to HOLD E and the relay; the Netsight map shows the
                // vaults sealed and Dz33's VaultSealed line says it, so no street call stacks on the prompt
                if (!sealCalled) { sealCalled = true; SealWarned = VaultFeel.SealText(NetsightVaults.Left(raid)) != null && raid.Vaults.Count > 0; }
            }
        }

        // ---- the raid changes: rebuild the street pieces, take the counters as they stand (a view never replays a breach)

        void Rebuild(Raid raid)
        {
            seen = raid;
            if (world != null) Destroy(world.gameObject);
            for (int i = 0; i < doors.Count; i++) { Kill(doors[i].Frame); Kill(doors[i].SpillMat); }
            for (int i = 0; i < camViews.Count; i++) { Kill(camViews[i].Lens); Kill(camViews[i].ConeMat); }
            for (int i = 0; i < libCamViews.Count; i++) { Kill(libCamViews[i].Lens); Kill(libCamViews[i].ConeMat); }
            libCamViews.Clear();
            doors.Clear(); camViews.Clear(); nudge.Clear(); beats.Clear(raid); beats.WaitForNudge = raid != null && !raid.FlOn && VaultFeel.WaitForNudge(raid.Spec.Alert, UplinkStageFeel.WaveFree(raid));   // First Light's hunt names its vault as the pilot nears it (kr0 2026-12-02), not after wave 1
            tabPending = false; counterAge = -1f; lullSeen = false; sealCalled = false; SealWarned = false;   // (these sat inside the comment above since c96e3bc5: no reset between raids)
            squadCallT = -1f; lastHold = -1;
            ClearHud();
            var map = Map; if (map != null) map.ClearPulse();
            TakeCounters(raid);
            if (raid == null || raid.Vaults.Count == 0 && raid.LibCameras.Count == 0) return;   // kr0 2026-12-02: a First Light raid may have cameras and no vault
            world = new GameObject("vaults").transform; world.SetParent(transform, false);
            if (plateMat == null) { plateMat = new Material(HlPalette.Lit) { name = "vault gunmetal" }; plateMat.SetColor("_BaseColor", Gunmetal); }
            for (int i = 0; i < raid.Vaults.Count; i++) doors.Add(MakeDoor(raid, raid.Vaults[i]));
            for (int i = 0; i < raid.Cameras.Count; i++) camViews.Add(MakeCam(raid, raid.Cameras[i]));
            var lz = new Vector3(raid.LibX, raid.LibY + 2f, raid.LibZ);
            for (int i = 0; i < raid.LibCameras.Count; i++) libCamViews.Add(MakeCam(raid, raid.LibCameras[i], lz));
        }

        // kr0 2026-12-02: First Light's cameras stand in the world only once the hunt begins (Raid.LibCamsShown), like their markers.
        static void ShowLibCam(CamView cv, Raid raid)
        {
            var g = cv.Body.parent.gameObject; bool on = raid.LibCamsShown;
            if (g.activeSelf != on) g.SetActive(on);
        }

        // The counters as they stand now: nothing before this frame is played.
        void TakeCounters(Raid raid)
        {
            libCamsBroken = raid != null ? raid.LibCamsBroken : 0; lastLibCamTick = raid != null ? raid.LastLibCamTick : -1;
            breaches = raid != null ? raid.VaultBreaches : 0; camsBroken = raid != null ? raid.CamerasBroken : 0; squadLanded = raid != null ? raid.SquadLanded : 0;
            lastCrackTick = raid != null ? raid.LastBreachTick : -1; lastCamTick = raid != null ? raid.LastCameraTick : -1; lastSquadTick = raid != null ? raid.LastSquadTick : -1;
            lastTick = raid != null ? raid.Tick : -1;
        }

        NetsightVaults Map => runner != null && runner.Net != null && runner.Net.Map != null ? runner.Net.Map.Vaults : null;

        Door MakeDoor(Raid raid, Vault v)
        {
            var n = Facing(raid.District, v);
            var root = new GameObject("vault " + v.Index).transform; root.SetParent(world, false);
            var at = new Vector3(v.X, v.Floor, v.Z) - n * 0.5f;                     // the wall's face, behind the door cell's centre
            root.position = at; root.rotation = Quaternion.LookRotation(n, Vector3.up);
            var frame = new Material(HlPalette.Lit) { name = "vault frame" }; frame.SetColor("_BaseColor", Amber * 0.6f);
            // the plate hangs on a hinge at its left edge, so it can swing open into the street
            var hinge = new GameObject("hinge").transform; hinge.SetParent(root, false); hinge.localPosition = new Vector3(-2f, 0f, 0.25f);
            Piece(hinge, PrimitiveType.Cube, new Vector3(2f, 2.5f, 0f), new Vector3(4f, 5f, 0.4f), plateMat, "plate");
            Piece(hinge, PrimitiveType.Cube, new Vector3(2f, 2.5f, 0.22f), new Vector3(0.5f, 0.5f, 0.1f), frame, "lock");
            Piece(root, PrimitiveType.Cube, new Vector3(-2.25f, 2.75f, 0.2f), new Vector3(0.35f, 5.5f, 0.4f), frame, "frame left");
            Piece(root, PrimitiveType.Cube, new Vector3(2.25f, 2.75f, 0.2f), new Vector3(0.35f, 5.5f, 0.4f), frame, "frame right");
            Piece(root, PrimitiveType.Cube, new Vector3(0f, 5.35f, 0.2f), new Vector3(4.85f, 0.35f, 0.4f), frame, "frame top");
            // the amber spill on the street in front of the door
            if (soft == null) soft = SoftDisc();
            var spillMat = new Material(HlShaderRefs.Find("Sprites/Default")) { name = "vault spill", mainTexture = soft };
            var spill = new GameObject("spill", typeof(MeshFilter), typeof(MeshRenderer));
            spill.transform.SetParent(root, false); spill.transform.localPosition = new Vector3(0f, 0.06f, 3f); spill.transform.localScale = new Vector3(9f, 1f, 7f);
            spill.GetComponent<MeshFilter>().sharedMesh = PrimitiveMeshes.GroundQuad();
            var sr = spill.GetComponent<MeshRenderer>(); sr.sharedMaterial = spillMat; sr.shadowCastingMode = ShadowCastingMode.Off; sr.receiveShadows = false;
            var d = new Door { Root = root, Plate = hinge, Frame = frame, Spill = sr, SpillMat = spillMat, At = new Vector3(v.X, v.DoorY, v.Z), Normal = n, Open = v.Cracked ? 1f : 0f };
            Shade(d, v, 0f, 0f);
            return d;
        }

        // target: what it faces (a Liberation camera: the zone); null for a vault camera (its door)
        CamView MakeCam(Raid raid, VaultCamera c, Vector3? target = null)
        {
            var root = new GameObject((target.HasValue ? "liberation camera " : "vault camera ") + c.Index).transform; root.SetParent(world, false);
            var at = new Vector3(c.X, c.Y, c.Z); root.position = at;
            var v = c.Vault >= 0 && c.Vault < raid.Vaults.Count ? raid.Vaults[c.Vault] : null;
            var look = target.HasValue ? target.Value - at : v != null ? new Vector3(v.X, v.DoorY, v.Z) - at : Vector3.down;
            if (look.sqrMagnitude < 0.01f) look = Vector3.forward;
            float ground = Mast(raid.District, c);
            bool flCam = target.HasValue && raid.FlOn;
            if (flCam) ground = c.Y - FlTune.LensUp;                                  // kr0 2026-12-02: First Light's lens floats 6 m over a street node: a slim pole always stands under it
            if (ground >= 0f)                                                         // no wall holds it: a pole down to the street
            {
                float h = c.Y - ground;
                Piece(root, PrimitiveType.Cylinder, new Vector3(0f, -h * 0.5f, 0f), new Vector3(flCam ? 0.22f : 0.3f, h * 0.5f, flCam ? 0.22f : 0.3f), plateMat, "mast");
                if (flCam) Piece(root, PrimitiveType.Cube, new Vector3(0f, -h + 0.12f, 0f), new Vector3(0.9f, 0.24f, 0.9f), plateMat, "mast foot");
            }
            var body = new GameObject("body").transform; body.SetParent(root, false); body.rotation = Quaternion.LookRotation(look.normalized, Vector3.up);
            bool lib = target.HasValue;
            if (lib) body.localScale = Vector3.one * VaultFeel.LibCamScale;      // kr0 2026-12-02: bigger, so it reads as a thing to shoot
            Piece(body, PrimitiveType.Cube, Vector3.zero, new Vector3(0.8f, 0.7f, 1.4f), plateMat, "housing");
            var lens = new Material(HlPalette.Lit) { name = "vault camera lens" };
            Piece(body, PrimitiveType.Sphere, new Vector3(0f, 0f, 0.72f), Vector3.one * 0.5f, lens, "lens");
            if (cone == null) cone = ConeMesh(12);
            var coneMat = new Material(HlShaderRefs.Find("Sprites/Default")) { name = "vault camera cone" };
            var cg = new GameObject("cone", typeof(MeshFilter), typeof(MeshRenderer));
            cg.transform.SetParent(body, false); cg.transform.localPosition = new Vector3(0f, 0f, 0.8f);
            float len = Mathf.Max(1f, look.magnitude - 0.8f);
            cg.transform.localScale = new Vector3(2.6f, 2.6f, len);
            cg.GetComponent<MeshFilter>().sharedMesh = cone;
            var cr = cg.GetComponent<MeshRenderer>(); cr.sharedMaterial = coneMat; cr.shadowCastingMode = ShadowCastingMode.Off; cr.receiveShadows = false;
            var cv = new CamView { Body = body, Cone = cr, Lens = lens, ConeMat = coneMat, Lib = lib, Index = c.Index };
            if (lib)
            {
                // the beam: from the lens toward the ground ahead of it (heading = the zone), swept by Update; the cone's rim is VaultFeel.LibBeamR wide at the far end
                var flat = new Vector3(look.x, 0f, look.z); if (flat.sqrMagnitude < 0.01f) flat = Vector3.forward;
                float reach = Mathf.Min(VaultFeel.LibBeamReach, flat.magnitude * 0.7f + 6f), floor = ground >= 0f ? ground : raid.LibY, h = Mathf.Max(3f, c.Y - floor);
                cv.Yaw = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg; cv.Pitch = Mathf.Atan2(h, reach) * Mathf.Rad2Deg;
                float blen = Mathf.Sqrt(h * h + reach * reach);
                cg.transform.localPosition = new Vector3(0f, 0f, 0.72f);
                cg.transform.localScale = new Vector3(VaultFeel.LibBeamR, VaultFeel.LibBeamR, blen) / VaultFeel.LibCamScale;
                coneMat.color = BeamColor();
                body.rotation = Quaternion.Euler(cv.Pitch, cv.Yaw, 0f);
            }
            Break(cv, c.Broken);
            return cv;
        }

        static Color BeamColor() { var col = Color.Lerp(HlPalette.GovGlow, Amber, 0.35f); col.a = VaultFeel.LibBeamAlpha; return col; }

        static void Break(CamView cv, bool broken)
        {
            cv.Broken = broken;
            cv.Lens.SetColor("_BaseColor", broken ? HlPalette.Hex("3a3a40") : HlPalette.GovGlow);
            cv.Lens.SetColor("_EmissionColor", broken ? Color.black : HlPalette.GovGlow * 2.6f);
            if (broken && cv.Lib) cv.Body.rotation = Quaternion.Euler(cv.Pitch, cv.Yaw, 0f);   // the droop starts from the heading, not from wherever the sweep was
            if (broken) cv.Body.rotation = Quaternion.AngleAxis(38f, cv.Body.right) * cv.Body.rotation * Quaternion.Euler(0f, 0f, 14f);   // it droops on its mount
            cv.Cone.enabled = !broken;
        }

        // the door's light: the frame's emission and the spill follow the glow; grey and dark once cracked
        void Shade(Door d, Vault v, float glow, float now, bool shut = false)
        {
            if (v.Cracked || shut)
            {
                d.Frame.SetColor("_BaseColor", GreyFrame); d.Frame.SetColor("_EmissionColor", Color.black);
                d.Spill.enabled = false;
                return;
            }
            bool calm = FeelSettings.Reduced;
            float breathe = calm ? 1f : 0.85f + 0.15f * Mathf.Sin(now * 2.2f + v.Index);   // a slow breath (0.35 Hz), never a blink
            d.Frame.SetColor("_BaseColor", Amber * 0.6f);
            d.Frame.SetColor("_EmissionColor", Amber * (0.15f + 1.7f * glow * breathe));
            d.Spill.enabled = glow > 0.01f;
            if (d.Spill.enabled) { var c = Amber; c.a = 0.45f * glow * breathe; d.SpillMat.color = c; }
        }

        // ---- per frame

        void Update()
        {
            var raid = runner != null ? runner.Raid : null;
            if (!ReferenceEquals(raid, seen)) Rebuild(raid);
            float now = Time.unscaledTime, dt = Time.unscaledDeltaTime;
            if (raid == null || doors.Count == 0)
            {
                ShowPrompt(-1, null, null, false, 1f); ShowPrice(-1); TickHud(dt, null); TickPayoff(dt, null, null);
                if (raid != null && libCamViews.Count > 0)   // kr0 2026-12-02: First Light's cameras on a map with no vault still sweep and fall
                {
                    if (feel == null && runner != null) feel = runner.FeelLayer;
                    for (int i = 0; i < libCamViews.Count && i < raid.LibCameras.Count; i++)
                    {
                        var cv = libCamViews[i];
                        ShowLibCam(cv, raid);
                        if (raid.LibCameras[i].Broken && !cv.Broken) Break(cv, true);
                        cv.Cone.enabled = !cv.Broken;
                        if (!cv.Broken) cv.Body.rotation = Quaternion.Euler(cv.Pitch, cv.Yaw + VaultFeel.LibSweep(now, cv.Index, FeelSettings.Reduced), 0f);
                    }
                    LibCamerasDown(raid, Mathf.Clamp(runner.LocalIdx, 0, Mathf.Max(0, raid.Mechs.Count - 1)));
                }
                return;
            }
            if (feel == null && runner != null) feel = runner.FeelLayer;
            if (raid.Tick - lastTick > VaultFeel.JumpTicks) { TakeCounters(raid); nudge.Skip(); beats.Skip(raid); }   // a rejoin's fast-forward: no late beats
            lastTick = raid.Tick;
            int local = Mathf.Clamp(runner.LocalIdx, 0, Mathf.Max(0, raid.Mechs.Count - 1));
            var m = raid.Mechs.Count > 0 ? raid.Mechs[local] : null;
            var vs = raid.Vaults;
            bool sealedAll = raid.VaultsSealed;
            for (int i = 0; i < doors.Count && i < vs.Count; i++)
            {
                var d = doors[i]; var v = vs[i];
                float dist = m != null ? Plan(m.X, m.Z, v.X, v.Z) : float.MaxValue;
                if (v.Cracked && d.Open < 1f) d.Open = Mathf.MoveTowards(d.Open, 1f, dt / (FeelSettings.Reduced ? 0.5f : 0.22f));
                d.Plate.localRotation = Quaternion.Euler(0f, -100f * EaseOut(d.Open), 0f);
                Shade(d, v, VaultFeel.DoorGlow(dist, sealedAll), now, sealedAll);
            }
            var cs = raid.Cameras;
            for (int i = 0; i < camViews.Count && i < cs.Count; i++)
            {
                var cv = camViews[i]; var c = cs[i];
                if (c.Broken && !cv.Broken) Break(cv, true);
                if (cv.Broken) continue;
                var v = c.Vault >= 0 && c.Vault < vs.Count ? vs[c.Vault] : null;
                bool watching = v != null && !v.Cracked && !sealedAll;                 // nothing left to watch: the cone goes out
                float a = m != null && watching ? VaultFeel.Cone(Plan(m.X, m.Z, c.X, c.Z)) * VaultFeel.ConeNear(Plan(m.X, m.Z, v.X, v.Z)) : 0f;
                cv.Cone.enabled = a > 0.01f;
                if (cv.Cone.enabled) { var col = HlPalette.GovGlow; col.a = 0.13f * a; cv.ConeMat.color = col; }
            }
            for (int i = 0; i < libCamViews.Count && i < raid.LibCameras.Count; i++)   // GDD-D214: no cone (it watches the whole block), a droop once broken
            {
                var cv = libCamViews[i];
                ShowLibCam(cv, raid);
                if (raid.LibCameras[i].Broken && !cv.Broken) Break(cv, true);
                cv.Cone.enabled = !cv.Broken;   // kr0 2026-12-02: the beam sweeps until the camera falls (decoration: the sim reads none of it)
                if (!cv.Broken) cv.Body.rotation = Quaternion.Euler(cv.Pitch, cv.Yaw + VaultFeel.LibSweep(now, cv.Index, FeelSettings.Reduced), 0f);
            }
            Breach(raid, local);
            CamerasDown(raid, local);
            LibCamerasDown(raid, local);
            SquadDrops(raid, now);
            Hold(raid, m, local, dt);
            if (UplinkStageFeel.WaveFree(raid)) nudge.OnSplice(raid.RelaysSpliced, raid.Spec.Alert, raid.Vaults.Count, NetsightVaults.Cracked(raid), raid.LastSpliceTick, raid.Tick);   // GDD-D228: no wave 1 to clear
            if (nudge.Tick(raid.Tick, NetsightVaults.Cracked(raid))) beats.Force();   // First Light: the Krew's VaultNearby, whatever the distance
            SayBeats(raid, m, dt);
            if (nudge.PulseDue(lullSeen, runner.Net != null && runner.Net.Open))
            {
                int near = m != null ? VaultFeel.Nearest(raid, m.X, m.Z) : -1;
                var map = Map; if (near >= 0 && map != null) map.Pulse(near, now);
            }
            if (squadCallT >= 0f && (squadCallT -= dt) < 0f) { Squad(VaultFeel.SquadText(squadCallN)); SquadCalls++; }
            TickHud(dt, raid);
            TickPayoff(dt, raid, m);
        }

        // A new breach (or more than one in a frame): the burst, the boom and the siren, the shake by distance; the held frame for its pilot.
        void Breach(Raid raid, int local)
        {
            if (raid.VaultBreaches == breaches) return;
            breaches = raid.VaultBreaches;
            var cam = runner.Cam;
            var vs = raid.Vaults;
            for (int i = 0; i < vs.Count; i++)
            {
                var v = vs[i];
                if (!v.Cracked || v.CrackedTick <= lastCrackTick) continue;
                var door = v.Index < doors.Count ? doors[v.Index] : null;
                var n = door != null ? door.Normal : Vector3.forward;
                var at = new Vector3(v.X, v.DoorY, v.Z) + n * 0.6f;
                bool reduced = FeelSettings.Reduced;
                if (feel != null)
                {
                    feel.Bursts.Floor(v.Floor);
                    feel.Bursts.Emit(Burst.Chips, at, VaultFeel.Count(VaultFeel.Chips, reduced), n, 1.5f, Gunmetal);
                    feel.Bursts.Emit(Burst.Chips, at + Vector3.up * 0.5f, VaultFeel.Count(VaultFeel.Cubes, reduced), n + Vector3.up * 0.8f, 1.9f, Amber);   // GF-4: amber cubes in the spray (the sim's ScrapDropped still pays)
                    feel.Bursts.Emit(Burst.Sparks, at, VaultFeel.Count(VaultFeel.Sparks, reduced), n + Vector3.up * 0.5f, 1.3f, Amber);
                    feel.Bursts.Emit(Burst.Sparks, at + Vector3.up, VaultFeel.Count(VaultFeel.RedSparks, reduced), Vector3.up, 1.1f, HlPalette.GovGlow);
                    feel.Bursts.Emit(Burst.Dust, new Vector3(at.x, v.Floor + 0.4f, at.z), VaultFeel.Count(VaultFeel.Dust, reduced), n, 1.7f);
                    feel.Audio.Play(Sfx.Boom, 0.85f, 0.72f, at);
                    feel.Audio.Play(Sfx.Crack, 0.6f, 0.8f, at);
                    feel.Audio.Play(Sfx.FarSiren, 0.8f, 1.12f, at);                    // the State siren: the block knows
                    float dist = cam != null ? Vector3.Distance(cam.transform.position, at) : 0f;
                    feel.CameraFx.Shake.Add(VaultFeel.BreachTrauma * VaultFeel.Fall(dist));
                    if (v.CrackedBy == local)
                    {
                        feel.HoldFrame(VaultFeel.BreachHold);
                        feel.CameraFx.Punch(-FeelSettings.Punch(VaultFeel.BreachPunch));   // the lens beat (Payoff) pulls back instead of the old push in
                    }
                }
                Payoff(v, at, v.CrackedBy == local);
                squadCallN = VaultFeel.SquadSize(VaultFeel.Standing(raid, v)); squadCallT = VaultFeel.SquadCallDelay;
                var map = Map; if (map != null && map.PulseVault == v.Index) map.ClearPulse();
            }
            lastCrackTick = raid.LastBreachTick;
        }

        // A camera shot: a small spark puff and a quiet crack, a hair of shake only for the pilot who shot it; while its vault is shut and
        // unsealed, the 1 s "CAMERA DOWN · SQUAD -1" card. Proportional: a camera is not a kill.
        void CamerasDown(Raid raid, int local)
        {
            if (raid.CamerasBroken == camsBroken) return;
            camsBroken = raid.CamerasBroken;
            var cs = raid.Cameras; var vs = raid.Vaults;
            for (int i = 0; i < cs.Count; i++)
            {
                var c = cs[i];
                if (!c.Broken || c.BrokenTick <= lastCamTick) continue;
                var v = c.Vault >= 0 && c.Vault < vs.Count ? vs[c.Vault] : null;
                if (v != null && !v.Cracked && !raid.VaultsSealed) { Call(VaultFeel.CamDownText, Ui.Krew.Cyan, VaultFeel.CamDownLife); CamDownCalls++; }
                if (feel == null) continue;
                var at = new Vector3(c.X, c.Y, c.Z);
                bool reduced = FeelSettings.Reduced;
                feel.Bursts.Emit(Burst.Sparks, at, VaultFeel.Count(VaultFeel.CamSparks, reduced), Vector3.down, 0.9f, HlPalette.GovGlow);
                feel.Bursts.Emit(Burst.Chips, at, VaultFeel.Count(VaultFeel.CamChips, reduced), Vector3.down, 0.7f, Gunmetal);
                feel.Audio.Play(Sfx.Crack, 0.4f, 1.45f, at);
                if (c.BrokenBy == local) feel.CameraFx.Shake.Add(0.03f);
            }
            lastCamTick = raid.LastCameraTick;
        }

        // GDD-D214 (S7 juice, LibCamFeel): a Liberation camera's pop. A spark spray off the lens, a short upward glint of glass, gunmetal
        // chips; a glass tinkle over a low clunk of the mount; a hair of shake for the pilot who shot it (a partner near it by distance). The
        // last lens adds a second spray, a power-down and a 40 ms client hold for its breaker. Proportional: a camera is not a kill. Reduced
        // effects halve the bursts; FeelSettings drops the hold and scales the shake.
        void LibCamerasDown(Raid raid, int local)
        {
            if (raid.LibCamsBroken == libCamsBroken) return;
            libCamsBroken = raid.LibCamsBroken;
            var cs = raid.LibCameras;
            var cam = runner != null ? runner.Cam : null;
            bool lastDone = false;
            for (int i = 0; i < cs.Count; i++)
            {
                var c = cs[i];
                if (!c.Broken || c.BrokenTick <= lastLibCamTick || feel == null) continue;
                var at = new Vector3(c.X, c.Y, c.Z);
                bool reduced = FeelSettings.Reduced, mine = c.BrokenBy == local;
                bool last = raid.LibCamsLeft == 0 && !lastDone;                  // a blast that takes two at once plays one "last" pop
                if (last) lastDone = true;
                feel.Bursts.Emit(Burst.Sparks, at, LibCamFeel.Count(LibCamFeel.Sparks, reduced), Vector3.down, 0.9f);
                feel.Bursts.Emit(Burst.Sparks, at, LibCamFeel.Count(LibCamFeel.Glass, reduced), Vector3.down * 0.3f, 0.5f);   // the glass glint: a short spray up and out
                feel.Bursts.Emit(Burst.Chips, at, LibCamFeel.Count(LibCamFeel.Chips, reduced), Vector3.down, 0.7f);
                if (last) feel.Bursts.Emit(Burst.Sparks, at, LibCamFeel.Count(LibCamFeel.LastSparks, reduced), Vector3.up, 1.1f);
                feel.Audio.Play(Sfx.Ping, LibCamFeel.GlassVol, LibCamFeel.GlassPitch, at);     // the glass tinkle
                feel.Audio.Play(Sfx.Crack, LibCamFeel.SnapVol, LibCamFeel.SnapPitch, at);
                feel.Audio.Play(Sfx.Clang, LibCamFeel.ClunkVol, LibCamFeel.ClunkPitch, at);    // the low clunk of the mount
                if (!raid.FlOn) feel.Audio.Play(Sfx.FarSiren, 0.75f, 1.12f, at);                               // kr0 2026-12-02: the alarm; the patrol it calls lands near the camera
                if (last) feel.Audio.Play(Sfx.PowerDown, LibCamFeel.DeadVol, LibCamFeel.DeadPitch, at);
                float dist = cam != null ? Vector3.Distance(cam.transform.position, at) : float.MaxValue;
                feel.CameraFx.Shake.Add(LibCamFeel.Trauma(mine, last, dist));
                float hold = LibCamFeel.Hold(mine, last);
                if (hold > 0f) feel.HoldFrame(hold);
            }
            lastLibCamTick = raid.LastLibCamTick;
        }

        // Each response-squad unit that landed since the last frame: a 2 s edge tick toward it and a ping on Netsight (GF-7).
        void SquadDrops(Raid raid, float now)
        {
            if (raid.SquadLanded == squadLanded) return;
            squadLanded = raid.SquadLanded;
            var es = raid.Enemies; var map = Map;
            for (int i = 0; i < es.Count; i++)
            {
                var e = es[i];
                if (e.Vault < 0 || e.SquadAt <= lastSquadTick || !e.Alive) continue;
                var at = new Vector3(e.X, e.CentreY, e.Z);
                AddDropTick(at, now);
                if (map != null) map.AddPing(at, now);
            }
            lastSquadTick = raid.LastSquadTick;
        }

        // The hold's sounds: a soft tick as it fills for the local pilot, a blip on a let-go; and the prompt and the camera ease (Hud).
        void Hold(Raid raid, Mech m, int local, float dt)
        {
            int vi = VaultFeel.PromptVault(raid, m);
            bool live = runner.Game == null || runner.Game.Phase == Phase.Raid;
            bool dim = false;
            if (vi < 0 && InteractFeel.DimKind(raid, m, out int di) == Raid.HoldVault) { vi = di; dim = true; }   // GDD-D207 (4): the dim ring at 2x reach
            var vv = vi >= 0 ? raid.Vaults[vi] : null;
            ShowPrompt(live ? vi : -1, vv, raid, dim, vv != null ? InteractFeel.PromptAlphaAt(runner.Cam, new Vector3(vv.X, vv.DoorY, vv.Z)) : 1f);
            int pv = live ? VaultFeel.PriceVault(raid, m) : -1;
            ShowPrice(pv >= 0 ? VaultFeel.Standing(raid, raid.Vaults[pv]) : -1);
            int holding = VaultFeel.Holding(raid, local);
            EaseLens(holding >= 0 && live, dt);
            if (holding >= 0 && feel != null)
            {
                holdTickT -= dt;
                if (holdTickT <= 0f) { holdTickT = VaultFeel.HoldTickGap; feel.Audio.Play(Sfx.HoldTick, 0.35f, 0.9f + 0.35f * raid.Vaults[holding].Hold, null); }
            }
            else
            {
                if (lastHold >= 0 && feel != null && lastHold < raid.Vaults.Count && !raid.Vaults[lastHold].Cracked) feel.Audio.Play(Sfx.HoldLost, 0.3f, 1f, null);
                holdTickT = 0f;
            }
            lastHold = holding;
        }

        // ---- helpers

        static float Plan(float ax, float az, float bx, float bz) => Mathf.Sqrt((ax - bx) * (ax - bx) + (az - bz) * (az - bz));
        static float EaseOut(float x) { x = Mathf.Clamp01(x); return 1f - (1f - x) * (1f - x) * (1f - x); }

        // The door's outward normal: from the solid wall cell beside the door cell toward the street.
        static Vector3 Facing(District d, Vault v)
        {
            int x = Mathf.FloorToInt(v.X), z = Mathf.FloorToInt(v.Z), y = Mathf.FloorToInt(v.Floor) + 1;
            if (d != null)
            {
                if (d.Solid(x - 1, y, z) && d.Solid(x - 1, y + 2, z)) return Vector3.right;
                if (d.Solid(x + 1, y, z) && d.Solid(x + 1, y + 2, z)) return Vector3.left;
                if (d.Solid(x, y, z - 1) && d.Solid(x, y + 2, z - 1)) return Vector3.forward;
                if (d.Solid(x, y, z + 1) && d.Solid(x, y + 2, z + 1)) return Vector3.back;
                if (d.Solid(x - 1, y, z)) return Vector3.right;
                if (d.Solid(x + 1, y, z)) return Vector3.left;
                if (d.Solid(x, y, z - 1)) return Vector3.forward;
                if (d.Solid(x, y, z + 1)) return Vector3.back;
            }
            return Vector3.forward;
        }

        // A camera with no wall beside its cell stands on a mast: the street's height under it (-1: on a wall).
        static float Mast(District d, VaultCamera c)
        {
            if (d == null) return -1f;
            int x = Mathf.FloorToInt(c.X), z = Mathf.FloorToInt(c.Z), y = Mathf.FloorToInt(c.Y - 0.5f);
            if (d.Solid(x + 1, y, z) || d.Solid(x - 1, y, z) || d.Solid(x, y, z + 1) || d.Solid(x, y, z - 1)) return -1f;
            for (int k = y - 1; k >= 0; k--) if (d.Solid(x, k, z)) return k + 1;
            return 0f;
        }

        static void Piece(Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Material mat, string name)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false); go.transform.localPosition = pos; go.transform.localScale = scale;
            go.GetComponent<MeshFilter>().sharedMesh = PrimitiveMeshes.Get(type);
            var r = go.GetComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off;
        }

        // An open cone along +z: apex at the origin, a unit-radius rim at z = 1 (scaled to the door). Drawn both sides by Sprites/Default.
        static Mesh ConeMesh(int seg)
        {
            var vs = new Vector3[seg + 1]; var tri = new int[seg * 3];
            vs[0] = Vector3.zero;
            for (int i = 0; i < seg; i++) { float a = i * Mathf.PI * 2f / seg; vs[i + 1] = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 1f); }
            for (int i = 0; i < seg; i++) { tri[i * 3] = 0; tri[i * 3 + 1] = 1 + i; tri[i * 3 + 2] = 1 + (i + 1) % seg; }
            var m = new Mesh { name = "vault camera cone", vertices = vs, triangles = tri };
            m.RecalculateBounds();
            return m;
        }

        // A soft round spot (white, alpha falling to the rim), for the door's ground spill.
        static Texture2D SoftDisc()
        {
            const int n = 64;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "vault spill", wrapMode = TextureWrapMode.Clamp };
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
            for (int i = 0; i < doors.Count; i++) { Kill(doors[i].Frame); Kill(doors[i].SpillMat); }
            for (int i = 0; i < camViews.Count; i++) { Kill(camViews[i].Lens); Kill(camViews[i].ConeMat); }
            for (int i = 0; i < libCamViews.Count; i++) { Kill(libCamViews[i].Lens); Kill(libCamViews[i].ConeMat); }
            Kill(plateMat); Kill(soft); Kill(cone);
            UnEase(); UnBeat();
        }
    }
}
