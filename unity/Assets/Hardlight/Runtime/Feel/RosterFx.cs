using System.Collections.Generic;
using Hardlight.InkKit;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardlight.Runtime.Feel
{
    // What the roster events add on top of the shared cue (views only). Pure, so the EditMode tests read it: the juice pass for the ticks,
    // the sniper, the Bulwark and the boss. Every extra here is small and rate limited by RosterFx; none touches a rule.
    public struct Extra
    {
        public float Hurt;          // screen-edge red pulse (0..1)
        public bool HeatFlash;      // the heat bar flashes
        public bool Impact;         // the ink impact frame
        public bool Trail;          // a speed-line trail along the leap
        public float Push;          // camera push in metres
        public Sfx Second;          // a second sound layered on the cue's
        public float SecondPitch, SecondVolume;
        public float Gap;           // the extras for this event type fire at most once per Gap seconds
    }

    public static class RosterExtras
    {
        public const int MaxTrails = 6;
        public const float TrailLife = 0.55f, TrailWidth = 1.1f;

        public static Extra For(in HlEvent e)
        {
            switch (e.Type)
            {
                case HlEv.TickLatched: return new Extra { Hurt = 0.12f, Gap = 0.1f };
                case HlEv.TickBeep: return new Extra { Gap = 0.05f };
                case HlEv.TickBoom: return new Extra { Hurt = 0.2f, HeatFlash = true, Gap = 0.1f };
                case HlEv.TickShaken: return new Extra { Gap = 0.05f };
                case HlEv.SniperHop: return new Extra { Trail = true, Gap = 0.2f };
                case HlEv.BulwarkBash: return e.B == 1 ? new Extra { Impact = true, Gap = 0.2f } : default;
                case HlEv.ShieldBlock: return new Extra { Second = Sfx.Ping, SecondPitch = 2.2f, SecondVolume = 0.3f, Gap = 0.08f };
                case HlEv.BossPhase: return e.B >= 2 ? new Extra { Push = 1.6f, Impact = true, Gap = 0.5f } : default;
                case HlEv.BossTell: return e.B == 2 ? new Extra { Gap = 0.5f } : default;
                case HlEv.BossDown: return new Extra { Impact = true, Push = 2f, Hurt = 0.3f, Gap = 0.5f };
                default: return default;
            }
        }

        // The roster events that ask for a held frame: the shield plate shattering, the boss's slam and its fall. Same caps as the rest.
        public static bool HoldsFrame(HlEv t) => t == HlEv.ShieldBreak || t == HlEv.BossSlam || t == HlEv.BossDown;
    }

    // The revive's numbers (workstream G): a column of sparks and, on the revived pilot's screen, a small punch in.
    public static class ReviveLook
    {
        public const int Sparks = 30;
        public const float Punch = -3f;
    }

    // Draws the extras: red clamp pulses, spark arcs, a speed-line trail along the sniper's leap, pillar dust for the boss's slam.
    public sealed class RosterFx : MonoBehaviour
    {
        HlRunner runner; HlFeel feel; Material trailMat;
        readonly RateGate gate = new RateGate();
        readonly Stack<LineRenderer> free = new Stack<LineRenderer>();
        readonly List<Trail> trails = new List<Trail>();
        public int ActiveTrails => trails.Count;
        struct Trail { public LineRenderer Lr; public float T; }

        public void Init(HlRunner r, HlFeel f)
        {
            runner = r; feel = f;
            trailMat = InkVolumeFactory.Blob(HlPalette.GovGlow * 1.8f, 1f, 0f);
        }

        public void OnSim(in HlEvent e)
        {
            var x = RosterExtras.For(e);
            var at = new Vector3(e.X, e.Y, e.Z);
            bool isRoster = e.Type >= HlEv.SniperTell;
            if (!isRoster) return;
            if (x.Gap > 0 && !gate.Pass(100 + (int)e.Type % 27, Time.unscaledTime, x.Gap)) return;
            if (x.Hurt > 0) feel.Hud.Hurt(x.Hurt);
            if (x.Impact) feel.Hud.Impact();
            if (x.Push > 0 && runner.Cam != null) feel.CameraFx.PushToward(at - runner.Cam.transform.position, x.Push);
            if (x.Second != Sfx.None) feel.Audio.Play(x.Second, x.SecondVolume, x.SecondPitch, at);
            if (x.Trail && !FeelSettings.Reduced) AddTrail(at, new Vector3(e.X2, e.Y2, e.Z2));
            switch (e.Type)
            {
                case HlEv.TickBeep: feel.Bursts.Emit(Burst.RedFlare, at, 1, Vector3.zero, 1f); break;
                case HlEv.TickBoom: feel.Bursts.Emit(Burst.Kill, at, 16, Vector3.zero, 0.7f); break;
                case HlEv.TickShaken:
                    if (WinchCues.TickThrown(e.V))
                    {   // GDD-D170 (8): thrown off a partner by a winch latch: a small cyan spray along the throw, nothing on the rider's screen
                        var dir = Vector3.up; var raid = runner.Raid;
                        if (raid != null) foreach (var en in raid.Enemies) if (en.Id == e.A) { var k = new Vector3(en.KVx, 0.6f, en.KVz); if (k.sqrMagnitude > 0.5f) dir = k.normalized; break; }
                        feel.Bursts.Emit(Burst.Sparks, at + Vector3.up * 0.5f, WinchCues.ThrownSparks, dir, 0.9f, Hardlight.InkKit.Ink.Cyan);
                        break;
                    }
                    feel.Bursts.Emit(Burst.Sparks, at + Vector3.up * 0.5f, 14, Vector3.down, 1f);          // an arc of sparks as it is flung
                    if (WinchCues.TickPointBlank(e.V)) { feel.Bursts.Emit(Burst.Muzzle, at, 1, Vector3.zero, 1f); feel.Bursts.Emit(Burst.RedFlare, at, 1, Vector3.zero, 1f); }
                    break;
                case HlEv.BossTell:
                    if (e.B == 2) { feel.Bursts.Floor(e.Y2 - 4f); feel.Bursts.Emit(Burst.Dust, new Vector3(e.X2, e.Y2, e.Z2), 10, Vector3.down, 2f); }   // dust sifting off the gripped pillar
                    break;
                case HlEv.BossDown:
                    feel.Bursts.Emit(Burst.Kill, at + Vector3.up * 6f, 60, Vector3.zero, 2.6f);
                    break;
                case HlEv.Revived:
                    // the reboot: a column of sparks in the revived pilot's colour and a dust ring at its feet, on both screens; the
                    // revived pilot's own screen also gets the impact frame and a small lens punch (it is their moment)
                    feel.Bursts.Floor(at.y - 0.5f);
                    feel.Bursts.Emit(Burst.Sparks, at + Vector3.up * 2f, ReviveLook.Sparks, Vector3.up, 2f, Hardlight.Runtime.Ui.PartnerCard.SlotColour(e.A));
                    feel.Bursts.Emit(Burst.DustRing, at, 16, Vector3.zero, 3f);
                    if (e.A == runner.LocalIdx) { feel.Hud.Impact(); feel.CameraFx.Punch(ReviveLook.Punch); }
                    break;
            }
        }

        // A short speed-line trail along the leap's parabola, fading out.
        void AddTrail(Vector3 a, Vector3 b)
        {
            if (trails.Count >= RosterExtras.MaxTrails) return;
            var lr = free.Count > 0 ? free.Pop() : null;
            if (lr == null)
            {
                lr = new GameObject("leap trail").AddComponent<LineRenderer>();
                lr.transform.SetParent(transform, false); lr.shadowCastingMode = ShadowCastingMode.Off; lr.useWorldSpace = true;
            }
            lr.gameObject.SetActive(true); lr.sharedMaterial = trailMat; lr.widthMultiplier = RosterExtras.TrailWidth;
            const int N = 10; lr.positionCount = N;
            for (int i = 0; i < N; i++) { float f = i / (N - 1f); lr.SetPosition(i, Vector3.Lerp(a, b, f) + Vector3.up * (4f * HlRoster.SniperHopArc * f * (1f - f))); }
            trails.Add(new Trail { Lr = lr, T = RosterExtras.TrailLife });
        }

        void Update()
        {
            for (int i = trails.Count - 1; i >= 0; i--)
            {
                var t = trails[i]; t.T -= Time.deltaTime;
                if (t.T <= 0) { t.Lr.gameObject.SetActive(false); free.Push(t.Lr); trails.RemoveAt(i); continue; }
                t.Lr.widthMultiplier = RosterExtras.TrailWidth * t.T / RosterExtras.TrailLife; trails[i] = t;
            }
        }
    }
}
