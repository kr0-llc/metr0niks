using System.Collections.Generic;
using Hardlight.Runtime.Droids;
using Hardlight.Sim;
using Metr0niks.Core;
using UnityEngine;

namespace Hardlight.Runtime.Feel
{
    // GDD-D278: the field repair droids' feel (DroidView draws them plain). Views only (TDD-D16): listens to the droid events and polls
    // Raid.Droids read-only; existing cues and sounds only, no new asset. Per droid:
    //   broken     a small spark spit from the body every IdleGap (within IdleR of the camera; a faint static crackle within NearR)
    //   fixing     weld sparks at the body while anyone holds E on it; the holder hears the relay's hold loop (HoldTick climbing with the
    //              kept fix, a latch Clang on a let-go: the progress stays)
    //   fixed      a rise puff: dust ring off the floor, sparks up, the revive reboot sound (a hair of shake for the fixer)
    //   used       the pod pickup cue (PodTake, its shake and lens punch for the user; quieter at a partner's droid)
    //   working    weld (repair) or hack (Overclock) sparks and a glow flicker from the body once it reaches the mech; the apply's
    //              Repaired / Overclock cues are FeelCues' (as for a pod), plus a finishing spark pop at the body
    //   spent      (downed first, or stolen) a power-down fizz: sparks, dust, PodLost and PowerDown at the body
    // Reduced effects (F8) halve every spark count (DroidFeelMath.Count) and the shake and punch go through FeelSettings.
    public sealed class DroidFeel : MonoBehaviour
    {
        HlRunner runner; HlFeel feel; DroidView view;
        Raid seen;
        readonly List<float> sparkT = new List<float>();       // per droid: seconds to its next spark spit (idle, weld or work)
        readonly List<DroidState> was = new List<DroidState>(); // per droid: its state last frame (the apply's finishing pop)
        float holdTickT; int lastHold = -1;                      // the local pilot's fix hold loop (the relay's)

        public void Init(HlRunner r, HlFeel f, DroidView v)
        {
            runner = r; feel = f; view = v;
            if (runner != null) runner.SimEvent += OnRunnerEvent;
        }

        void OnDestroy() { if (runner != null) runner.SimEvent -= OnRunnerEvent; }

        void OnRunnerEvent(HlEvent e) => OnSim(e);

        int Local => runner != null ? runner.LocalIdx : 0;

        Vector3 Body(int i, Vector3 fallback)
        {
            var p = view != null ? view.BodyAt(i) : Vector3.zero;
            return p == Vector3.zero ? fallback : p;
        }

        public void OnSim(in HlEvent e)
        {
            var beat = DroidFeelMath.BeatFor(e.Type);
            if (beat == DroidBeat.None || feel == null) return;
            bool reduced = FeelSettings.Reduced;
            var spot = new Vector3(e.X, e.Y, e.Z);
            var at = Body(e.A, spot + Vector3.up * 0.5f);
            bool mine = e.B == Local;
            switch (beat)
            {
                case DroidBeat.Rise:
                    feel.Bursts.Emit(Burst.DustRing, spot, DroidFeelMath.Count(DroidFeelMath.RiseDust, reduced), Vector3.zero, 0.8f);
                    feel.Bursts.Emit(Burst.Sparks, at, DroidFeelMath.Count(DroidFeelMath.RiseSparks, reduced), Vector3.down, 1.2f);
                    feel.Audio.Play(Sfx.ReviveUp, mine ? DroidFeelMath.RiseVolume : DroidFeelMath.RiseVolume * DroidFeelMath.PartnerShare, 1.1f, at);
                    if (mine) feel.CameraFx.Shake.Add(DroidFeelMath.RiseTrauma * FeelSettings.ShakeScale);
                    lastHold = -1; holdTickT = 0f;   // the fix landed: no latch click after it
                    break;
                case DroidBeat.Pickup:
                    // FeelCues' PodTaken for the taker: PodTake 0.7, 16 sparks, trauma 0.05, punch -1.5
                    feel.Bursts.Emit(Burst.Sparks, at, DroidFeelMath.Count(DroidFeelMath.PickupSparks, reduced), Vector3.down);
                    if (mine)
                    {
                        feel.Audio.Play(Sfx.PodTake, DroidFeelMath.PickupVolume, 1f, null);
                        feel.CameraFx.Shake.Add(DroidFeelMath.PickupTrauma * FeelSettings.ShakeScale);
                        feel.CameraFx.Punch(FeelSettings.Punch(DroidFeelMath.PickupPunch));
                    }
                    else feel.Audio.Play(Sfx.PodTake, DroidFeelMath.PickupVolume * DroidFeelMath.PartnerShare, 1f, at);
                    break;
                case DroidBeat.Fizzle:
                    // HlPodFx's lost-pod fizzle, at the droid's body, with the power-down under it
                    feel.Bursts.Emit(Burst.Sparks, at, DroidFeelMath.Count(DroidFeelMath.FizzleSparks, reduced), Vector3.up, 1.6f);
                    feel.Bursts.Emit(Burst.Dust, at + Vector3.down * 0.4f, DroidFeelMath.Count(DroidFeelMath.FizzleDust, reduced), Vector3.zero, 1.2f);
                    feel.Audio.Play(Sfx.PodLost, DroidFeelMath.FizzleVolume, 1f, at);
                    feel.Audio.Play(Sfx.PowerDown, DroidFeelMath.FizzleVolume * 0.8f, 0.8f, at);
                    break;
                case DroidBeat.Wait:
                    if (mine) feel.Audio.Play(Sfx.Denied, DroidFeelMath.WaitVolume, 1.2f, null);   // DroidView shows the wait line; a soft no under it
                    break;
            }
        }

        void LateUpdate()
        {
            var raid = runner != null ? runner.Raid : null;
            if (raid == null || feel == null) return;
            if (!ReferenceEquals(raid, seen)) { seen = raid; sparkT.Clear(); was.Clear(); lastHold = -1; holdTickT = 0f; }
            var droids = raid.Droids;
            while (sparkT.Count < droids.Count) { sparkT.Add(DroidFeelMath.IdleGap * DroidFeelMath.Stagger(sparkT.Count)); was.Add(droids[was.Count].State); }
            if (raid.State != RaidState.Playing || runner.Paused) { StopHold(); return; }
            float dt = Time.deltaTime;
            bool reduced = FeelSettings.Reduced;
            var cam = runner.Cam;
            var camAt = cam != null ? cam.transform.position : Vector3.zero;
            int local = Local, holding = -1, emitted = 0;
            for (int i = 0; i < droids.Count; i++)
            {
                var d = droids[i];
                var at = Body(i, new Vector3(d.X, d.Floor + 0.5f, d.Z));
                float metres = cam != null ? Vector3.Distance(camAt, at) : 0f;
                var prev = was[i]; was[i] = d.State;
                if (prev == DroidState.Bound && d.State == DroidState.Spent && d.UsedBy >= 0 && metres <= DroidFeelMath.IdleR)
                    feel.Bursts.Emit(Burst.Sparks, at, DroidFeelMath.Count(DroidFeelMath.DoneSparks, reduced), Vector3.down, 1.2f);   // the apply: a finishing pop
                if (d.State == DroidState.Broken && d.HoldBy == local && local >= 0) holding = i;
                var mode = DroidFeelMath.ModeOf(d.State, d.HoldBy >= 0, raid.DroidWork(d), d.Type == PodType.Overclock);
                if (mode == SparkMode.None || metres > DroidFeelMath.IdleR) continue;
                sparkT[i] -= dt;
                if (sparkT[i] > 0f) continue;
                if (emitted >= DroidFeelMath.MaxSpitsPerFrame) continue;   // the cap: the rest spit next frame
                emitted++;
                sparkT[i] = DroidFeelMath.Gap(mode) * (0.8f + 0.4f * DroidFeelMath.Stagger(i + Time.frameCount));
                Spit(raid, d, mode, at, metres, reduced);
            }
            Hold(raid, holding, dt);
        }

        void Spit(Raid raid, Droid d, SparkMode mode, Vector3 at, float metres, bool reduced)
        {
            switch (mode)
            {
                case SparkMode.Idle:
                    feel.Bursts.Emit(Burst.Sparks, at + Vector3.up * 0.3f, DroidFeelMath.Count(DroidFeelMath.IdleSparks, reduced), Vector3.down, 0.6f);
                    if (metres <= DroidFeelMath.NearR) feel.Audio.Play(Sfx.BlackoutZap, DroidFeelMath.IdleVolume, 1.4f, at);
                    break;
                case SparkMode.Fix:
                    feel.Bursts.Emit(Burst.Sparks, at, DroidFeelMath.Count(DroidFeelMath.WeldSparks, reduced), Vector3.down, 0.9f);
                    feel.Bursts.Emit(Burst.Muzzle, at, 1, Vector3.zero);
                    break;
                case SparkMode.Weld:
                case SparkMode.Hack:
                {
                    var q = d.BoundTo >= 0 && d.BoundTo < raid.Mechs.Count ? raid.Mechs[d.BoundTo] : null;
                    var toward = q != null ? (new Vector3(q.X, q.Y + raid.Move.ChestY, q.Z) - at) : Vector3.down;
                    var dir = toward.sqrMagnitude > 0.01f ? -toward.normalized : Vector3.down;   // Emit throws sparks against dir: they spray onto the mech
                    int n = mode == SparkMode.Weld ? DroidFeelMath.WeldSparks : DroidFeelMath.HackSparks;
                    feel.Bursts.Emit(Burst.Sparks, at - dir * 0.6f, DroidFeelMath.Count(n, reduced), dir, 0.8f);
                    feel.Bursts.Emit(Burst.Muzzle, at - dir * 0.6f, 1, Vector3.zero);
                    if (d.BoundTo == Local) feel.Audio.Play(Sfx.NaniteTick, DroidFeelMath.WorkVolume, mode == SparkMode.Weld ? 1f : 1.35f, null);
                    break;
                }
            }
        }

        // The relay's hold loop for the local pilot's fix: a tick climbing with the kept fix, a latch click on a let-go (the progress stays).
        void Hold(Raid raid, int holding, float dt)
        {
            if (holding >= 0)
            {
                holdTickT -= dt;
                if (holdTickT <= 0f) { holdTickT = RelayFeel.HoldTickGap; feel.Audio.Play(Sfx.HoldTick, 0.32f, ExtractFeel.HoldPitch(raid.Droids[holding].Hold), null); }
            }
            else StopHold(raid);
            lastHold = holding;
        }

        void StopHold(Raid raid = null)
        {
            if (raid != null && lastHold >= 0 && lastHold < raid.Droids.Count && raid.Droids[lastHold].State == DroidState.Broken)
                feel.Audio.Play(Sfx.Clang, 0.22f, 1.9f, null);   // the latch
            lastHold = -1; holdTickT = 0f;
        }
    }

    public enum DroidBeat : byte { None, Rise, Pickup, Fizzle, Wait }
    public enum SparkMode : byte { None, Idle, Fix, Weld, Hack }

    // DroidFeel's numbers and maps. Pure, so the tests read them.
    public static class DroidFeelMath
    {
        public const float IdleGap = 1.4f, FixGap = 0.12f, WorkGap = 0.14f;    // seconds between spark spits: broken idle, held fix, work at the mech
        public const float IdleR = 60f, NearR = 20f;                            // sparks within IdleR of the camera (the tag's reach); the crackle within NearR
        public const int MaxSpitsPerFrame = 4;                                  // a cap on spark spits a frame, over all droids
        public const int IdleSparks = 4, WeldSparks = 6, HackSparks = 3, RiseSparks = 14, RiseDust = 10, PickupSparks = 16, DoneSparks = 12, FizzleSparks = 22, FizzleDust = 8;
        public const float RiseVolume = 0.5f, PickupVolume = 0.7f, FizzleVolume = 0.4f, WaitVolume = 0.25f, IdleVolume = 0.08f, WorkVolume = 0.18f, PartnerShare = 0.55f;
        public const float RiseTrauma = 0.04f, PickupTrauma = 0.05f, PickupPunch = -1.5f;

        /// The beat a droid event plays (None: not a droid event).
        public static DroidBeat BeatFor(HlEv t)
        {
            switch (t)
            {
                case HlEv.DroidFixed: return DroidBeat.Rise;
                case HlEv.DroidUsed: return DroidBeat.Pickup;
                case HlEv.DroidStolen: case HlEv.DroidSpent: return DroidBeat.Fizzle;
                case HlEv.DroidRefused: return DroidBeat.Wait;
                default: return DroidBeat.None;
            }
        }

        /// The spark mode of a droid now: idle while broken, fix while held, weld or hack once a bound droid reaches its mech (DroidView.FlyShare).
        public static SparkMode ModeOf(DroidState s, bool held, float work, bool overclock)
        {
            switch (s)
            {
                case DroidState.Broken: return held ? SparkMode.Fix : SparkMode.Idle;
                case DroidState.Bound: return work < DroidView.FlyShare ? SparkMode.None : overclock ? SparkMode.Hack : SparkMode.Weld;
                default: return SparkMode.None;
            }
        }

        public static float Gap(SparkMode m) => m == SparkMode.Idle ? IdleGap : m == SparkMode.Fix ? FixGap : WorkGap;

        /// Reduced effects halve the sparks (never below one).
        public static int Count(int n, bool reduced) => reduced ? Mathf.Max(1, n / 2) : n;

        /// A stable 0..1 spread by index, so droids never spit in step.
        public static float Stagger(int i) { uint h = (uint)i * 2654435761u; return (h >> 8 & 0xffff) / 65535f; }
    }
}
