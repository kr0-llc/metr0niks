using System.Collections.Generic;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardlight.Runtime.Feel
{
    // The Warden, the Uplink boss (GDD-D133, plan W3): the feel layer. Views only (TDD-D16): reads the Warden's sim events and its Enemy/WardenState,
    // and the WardenView's pose (feet, hull), and writes nothing back; the sim never waits for an effect. Every attack has a ground tell and a sound
    // (readable threats): the barrage's four shell rings fill until each shell lands, the claw's sweep is the sim's exact wedge, the stomp is a ring
    // under the hull, the hatch a small ring under the belly, the collapse the hull's footprint. State palette only: government red tells, gunmetal
    // and grey smoke, white sparks; never crew pink or cyan (art/style/hardlight-ink.md).

    /// Event to cue for the Warden's events. Proportional: the leg break and the hull coming down are the loud ones, a shell is a mortar, a footfall
    /// (WardenFx) is a low thud; every tell is at least as loud as 0.9 of its strike (TellLoud). No cue holds the frame: WardenFx holds it only for the
    /// local pilot the strike hit (WardenFeel.HitStopFor), and for the pilot whose shot broke a leg.
    public static class WardenCues
    {
        public static Cue For(in HlEvent e)
        {
            switch (e.Type)
            {
                case HlEv.WardenBarrage: return new Cue { Sound = Sfx.MortarLaunch, Volume = 0.85f, Pitch = 0.7f, Trauma = 0.1f, World = true };
                case HlEv.WardenShellRing: return new Cue { Sound = Sfx.ShellWhistle, Volume = 0.6f, Pitch = 1f, World = true, Gap = 0.3f };   // the four rings come in one tick: one whistle
                case HlEv.WardenShell: return new Cue { Sound = Sfx.MortarBoom, Volume = 0.8f, Pitch = 1.1f, Trauma = 0.22f, World = true, Gap = 0.08f };
                case HlEv.WardenClawTell: return new Cue { Sound = Sfx.ClawWind, Volume = 0.95f, Pitch = 1f, Trauma = 0.04f, World = true };
                case HlEv.WardenClaw: return new Cue { Sound = Sfx.ClawSnap, Volume = 1f, Pitch = 1f, Trauma = 0.3f, Punch = -2f, World = true, Stop = Sfx.ClawWind };
                case HlEv.WardenStompTell: return new Cue { Sound = Sfx.StompWarn, Volume = 1f, Pitch = 1f, Trauma = 0.06f, World = true };
                case HlEv.WardenStomp: return new Cue { Sound = Sfx.BossSlam, Volume = 1f, Pitch = 0.8f, Trauma = 0.42f, Punch = -3f, World = true, Stop = Sfx.StompWarn };
                case HlEv.WardenHatch:
                    return e.B == 0 ? new Cue { Sound = Sfx.GripHiss, Volume = 0.8f, Pitch = 0.7f, World = true }
                                    : new Cue { Sound = Sfx.Clang, Volume = 0.7f, Pitch = 0.6f, Trauma = 0.08f, World = true };
                case HlEv.WardenLegBreak: return new Cue { Sound = Sfx.LegSnap, Volume = 1f, Pitch = 1f, Trauma = 0.45f, Punch = -4f, World = true };
                case HlEv.WardenCollapse:
                    return e.B == 0 ? new Cue { Sound = Sfx.HullGroan, Volume = 1f, Pitch = 1f, Trauma = 0.15f, World = true }
                                    : new Cue { Sound = Sfx.Boom, Volume = 1f, Pitch = 0.55f, Trauma = 0.5f, Punch = -5f, World = true };
                case HlEv.RiderFall:
                    return e.B == 0 ? new Cue { Sound = Sfx.FallWhine, Volume = 0.55f, Pitch = 1.2f, World = true }
                                    : new Cue { Sound = Sfx.Clang, Volume = 0.5f, Pitch = 1.3f, World = true };
                case HlEv.WardenPlatformBreak: return new Cue { Sound = Sfx.ShieldBreak, Volume = 0.9f, Pitch = 0.8f, Trauma = 0.2f, World = true };
                default: return default;
            }
        }

        public static bool Owns(HlEv t) => t == HlEv.WardenBarrage || t == HlEv.WardenShellRing || t == HlEv.WardenShell || t == HlEv.WardenClawTell || t == HlEv.WardenClaw
            || t == HlEv.WardenStompTell || t == HlEv.WardenStomp || t == HlEv.WardenHatch || t == HlEv.WardenLegBreak || t == HlEv.WardenCollapse || t == HlEv.RiderFall
            || t == HlEv.WardenPlatformBreak;
    }

    /// Pure numbers behind the Warden's look and its caps; the EditMode tests read them.
    public static class WardenFeel
    {
        public const int MaxShapes = 10, RingSegments = 48, StackCount = 4;
        public const float Lift = 0.2f;                               // the tells lie this far over the floor
        public const float StreakSeconds = 0.4f, StreakFrom = 26f;    // a shell's red streak falls for its last 0.4 s, from 26 m up
        public const float HitStopSeconds = 0.05f, BigHitStop = 0.07f;   // a strike on the local pilot; the leg break (the breaker) and the hull landing on me
        public const float ShudderSeconds = 0.8f, ShudderMetres = 0.35f, TrembleMetres = 0.06f;   // the leg break's lurch, then a tremble while it is staggered
        public const float EyeEvery = 0.08f;                          // the weak eye's glow: one red flare this often (a steady glow, never a strobe)
        public const float StepTrauma = 0.05f, StepVolume = 0.55f, StepMinMove = 0.2f;
        public const float HatchRingR = 4.5f;                         // the ticks drop 3 m round the belly
        public static readonly Color Red = GroundTells.SlamRed;
        /// Stack mouths in the hull's frame, metres (the hull base at y 0, face +z; ASSET-068 spec: stack tops 0.51 W up, four in a row behind the face).
        /// Read by eye off the canon sheet: the mesh has no sockets yet (spec step 8).
        public static readonly Vector3[] Stacks =
        {
            new Vector3(-4.5f, 13.4f, -1.3f), new Vector3(-1.5f, 13.4f, -1.3f), new Vector3(1.5f, 13.4f, -1.3f), new Vector3(4.5f, 13.4f, -1.3f),
        };
        public static readonly Vector3 Eye = new Vector3(0f, 5.2f, 6.9f);   // the eye cluster on the face block (hull frame, metres)

        /// The claw's reach on the floor plan, the sim's own wedge (RaidWarden.InClaw): ahead of the front edge ClawLo to ClawHi, within ClawHalfDeg of
        /// the heading; corners near-left, far-left, far-right, near-right in world space.
        public static void ClawCorners(float x, float y, float z, float head, Vector3[] c)
        {
            float near = HlWarden.HullHalfD + HlWarden.ClawLo, far = HlWarden.HullHalfD + HlWarden.ClawHi, t = Mathf.Sqrt(HlWarden.ClawTan2);
            Local(x, y, z, head, -t * near, near, out c[0]); Local(x, y, z, head, -t * far, far, out c[1]);
            Local(x, y, z, head, t * far, far, out c[2]); Local(x, y, z, head, t * near, near, out c[3]);
        }

        /// The hull's footprint (HullHalfW by HullHalfD round its centre, turned to the heading), as the collapse shades it.
        public static void HullCorners(float x, float y, float z, float head, float halfW, float halfD, Vector3[] c)
        {
            Local(x, y, z, head, -halfW, -halfD, out c[0]); Local(x, y, z, head, -halfW, halfD, out c[1]);
            Local(x, y, z, head, halfW, halfD, out c[2]); Local(x, y, z, head, halfW, -halfD, out c[3]);
        }

        /// The sim's body frame to world (RaidWarden.ToWorld): lx to the right, lz ahead.
        public static void Local(float x, float y, float z, float head, float lx, float lz, out Vector3 w)
        {
            float fx = Mathf.Sin(head), fz = Mathf.Cos(head);
            w = new Vector3(x + lx * fz + lz * fx, y, z - lx * fx + lz * fz);
        }

        /// The fill of a filling tell (0 at the call, 1 at the hit): the shell disc and the stomp disc grow to their edge as the hit nears.
        public static float Fill(float age, float total) => total <= 0f ? 1f : Mathf.Clamp01(age / total);
        /// A barrage shell's disc: filled from the call (a third of the ring, so a mark at the screen's edge reads as a filled tell, not a thin
        /// circle; release pass 2026-11-18), growing to the full ring at the hit.
        public const float ShellFillFrom = 0.35f, ShellLine = 0.6f;
        public static float ShellFill(float progress) => Mathf.Lerp(ShellFillFrom, 1f, Mathf.Clamp01(progress));

        /// The tell's pulse: faster as the hit nears, steady with reduced effects (never a strobe: at most 3.5 Hz).
        public static float Pulse(float age, float progress, bool reduced) => reduced ? 1f : 0.7f + 0.3f * Mathf.Sin(age * (8f + 14f * Mathf.Clamp01(progress)));

        /// Where a shell's streak is at tLeft seconds before its impact: from StreakFrom metres up, back toward the Warden, down to the impact.
        /// Null-free: k 0 at the top, 1 at the impact. Before the streak starts it returns false.
        public static bool Streak(float tLeft, out float k)
        {
            k = 1f - Mathf.Clamp01(tLeft / StreakSeconds);
            return tLeft <= StreakSeconds && tLeft > -0.02f;
        }

        /// Seconds this tick holds the local pilot's frame: `hold` when the tick holds a MechHit for that pilot within r of (x, z) and 6 m of y; else 0.
        /// From the tick's payloads alone, so both machines of a co-op raid agree on who is held, and a pilot the strike missed is never held.
        public static float HitStopFor(IReadOnlyList<HlEvent> tick, int localIdx, float x, float y, float z, float r, float hold)
        {
            if (tick == null) return 0f;
            for (int i = 0; i < tick.Count; i++)
            {
                var h = tick[i];
                if (h.Type != HlEv.MechHit || h.A != localIdx) continue;
                float dx = h.X - x, dz = h.Z - z;
                if (dx * dx + dz * dz <= r * r && Mathf.Abs(h.Y - y) <= 6f) return hold;
            }
            return 0f;
        }

        /// The lurch after a leg break: a decaying shake of the whole body, then a small tremble while it stays staggered. Deterministic (no randomness).
        public static Vector3 Shudder(float sinceBreak, bool staggered, bool reduced)
        {
            if (reduced) return Vector3.zero;
            float env = sinceBreak < ShudderSeconds ? ShudderMetres * (1f - sinceBreak / ShudderSeconds) : 0f;
            float amp = Mathf.Max(env, staggered ? TrembleMetres : 0f);
            if (amp <= 0f) return Vector3.zero;
            float t = sinceBreak;
            return new Vector3(Mathf.Sin(t * 53f), 0.4f * Mathf.Sin(t * 71f + 1.3f), Mathf.Sin(t * 61f + 0.7f)) * amp;
        }

        /// A footfall's camera trauma at metres from the camera's focus: small, and none past 60 m.
        public static float StepShake(float metres) => metres > 60f ? 0f : StepTrauma * FeelCues.Falloff(metres);
    }

    /// One ground tell: an outline and a fill on the floor (a ring, or a four-cornered shape). Pooled by WardenFx and DeckSmashFx.
    public sealed class GroundShape
    {
        public GameObject Go; public LineRenderer Line, Streak; public MeshRenderer Fill; public Mesh Mesh; public Material LineMat, FillMat, StreakMat;
        public int Kind, Owner, Idx; public float Age, Total, Radius; public Vector3 C, From;
        readonly Vector3[] verts = new Vector3[WardenFeel.RingSegments + 1];
        readonly Vector3[] ring = new Vector3[WardenFeel.RingSegments];
        static int[] fanTris, quadTris;

        public static GroundShape Make(Transform parent, string name)
        {
            var sprite = HlShaderRefs.Find("Sprites/Default");
            var s = new GroundShape { Go = new GameObject(name) };
            s.Go.transform.SetParent(parent, false);
            s.LineMat = new Material(sprite) { name = name + " line" }; s.FillMat = new Material(sprite) { name = name + " fill" };
            s.Line = s.Go.AddComponent<LineRenderer>(); s.Line.sharedMaterial = s.LineMat; s.Line.useWorldSpace = true; s.Line.loop = true;
            s.Line.shadowCastingMode = ShadowCastingMode.Off; s.Line.receiveShadows = false; s.Line.numCornerVertices = 2;
            var fill = new GameObject("fill"); fill.transform.SetParent(s.Go.transform, false);
            s.Mesh = new Mesh { name = name + " mesh" }; s.Mesh.MarkDynamic();
            fill.AddComponent<MeshFilter>().sharedMesh = s.Mesh;
            s.Fill = fill.AddComponent<MeshRenderer>(); s.Fill.sharedMaterial = s.FillMat; s.Fill.shadowCastingMode = ShadowCastingMode.Off; s.Fill.receiveShadows = false;
            return s;
        }

        /// A ring of radius r round c, its fill a disc of radius fillR (0 hides it).
        public void SetRing(Vector3 c, float r, float fillR)
        {
            int n = WardenFeel.RingSegments;
            for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2f / n; ring[i] = c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r; }
            Line.positionCount = n; Line.SetPositions(ring);
            if (fanTris == null)
            {
                fanTris = new int[n * 6];
                for (int i = 0; i < n; i++) { int a = i + 1, b = (i + 1) % n + 1; fanTris[i * 6] = 0; fanTris[i * 6 + 1] = a; fanTris[i * 6 + 2] = b; fanTris[i * 6 + 3] = 0; fanTris[i * 6 + 4] = b; fanTris[i * 6 + 5] = a; }
            }
            verts[0] = c; for (int i = 0; i < n; i++) verts[i + 1] = c + (ring[i] - c) * (r > 0f ? fillR / r : 0f);
            if (Mesh.vertexCount != n + 1) { Mesh.Clear(); Mesh.vertices = verts; Mesh.triangles = fanTris; } else Mesh.vertices = verts;
            Mesh.RecalculateBounds();
            Fill.enabled = fillR > 0.01f;
        }

        /// Four corners in order round the shape.
        public void SetQuad(Vector3[] c)
        {
            Line.positionCount = 4; for (int i = 0; i < 4; i++) Line.SetPosition(i, c[i]);
            if (quadTris == null) quadTris = new[] { 0, 1, 2, 0, 2, 3, 0, 2, 1, 0, 3, 2 };
            if (Mesh.vertexCount != 4) { Mesh.Clear(); Mesh.SetVertices(c, 0, 4); Mesh.triangles = quadTris; } else Mesh.SetVertices(c, 0, 4);
            Mesh.RecalculateBounds();
            Fill.enabled = true;
        }

        public void Colour(Color line, Color fill) { Line.startColor = Line.endColor = line; FillMat.color = fill; }

        public void ShowStreak(Vector3 a, Vector3 b, Color col)
        {
            if (Streak == null)
            {
                StreakMat = new Material(HlShaderRefs.Find("Sprites/Default")) { name = "shell streak" };
                Streak = new GameObject("streak").AddComponent<LineRenderer>(); Streak.transform.SetParent(Go.transform, false);
                Streak.sharedMaterial = StreakMat; Streak.useWorldSpace = true; Streak.positionCount = 2; Streak.shadowCastingMode = ShadowCastingMode.Off;
                Streak.widthCurve = new AnimationCurve(new Keyframe(0f, 0.15f), new Keyframe(1f, 1f)); Streak.numCapVertices = 2;
            }
            Streak.gameObject.SetActive(true); Streak.SetPosition(0, a); Streak.SetPosition(1, b); Streak.widthMultiplier = 0.7f;
            Streak.startColor = new Color(col.r, col.g, col.b, 0.2f); Streak.endColor = col;
        }

        public void HideStreak() { if (Streak != null && Streak.gameObject.activeSelf) Streak.gameObject.SetActive(false); }

        public void Destroy()
        {
            Kill(LineMat); Kill(FillMat); Kill(StreakMat); Kill(Mesh);
        }
        static void Kill(Object o) { if (o == null) return; if (Application.isPlaying) Object.Destroy(o); else Object.DestroyImmediate(o); }
    }

    /// Owns the Warden's feel: the ground tells, the shell streaks, the stack flashes, the leg-break lurch, the weak eye and the footfalls.
    /// Created by HlFeel. feel and runner may be null in tests (then only the shapes and the counters run; OnSim and Tick take the raid).
    public sealed class WardenFx : MonoBehaviour
    {
        public const int KShell = 1, KClaw = 2, KStomp = 3, KHatch = 4, KCollapse = 5;
        HlRunner runner; HlFeel feel;
        readonly List<GroundShape> live = new List<GroundShape>();
        readonly Stack<GroundShape> free = new Stack<GroundShape>();
        readonly Vector3[] corners = new Vector3[4];
        // the barrage ripple: stack i fires ShellStagger x i after the call
        readonly float[] stackDue = new float[WardenFeel.StackCount];
        int wardenId, viewId; WardenView view; float viewLook; float sinceBreak = 99f, eyeT; bool shook;
        readonly bool[] wasDown = new bool[4];
        public int Shapes => live.Count;
        public int Count(int kind) { int n = 0; foreach (var s in live) if (s.Kind == kind) n++; return n; }
        public int Flashes { get; private set; }
        public int Steps { get; private set; }
        public int Holds { get; private set; }
        public int Breaks { get; private set; }
        public Vector3 LastShudder { get; private set; }
        public bool TryShape(int kind, out GroundShape s) { foreach (var x in live) if (x.Kind == kind) { s = x; return true; } s = null; return false; }

        public void Init(HlRunner r, HlFeel f) { runner = r; feel = f; for (int i = 0; i < stackDue.Length; i++) stackDue[i] = -1f; }

        public void Clear()
        {
            for (int i = live.Count - 1; i >= 0; i--) Release(i);
            for (int i = 0; i < stackDue.Length; i++) stackDue[i] = -1f;
            Unshake(); wardenId = 0; viewId = 0; view = null; sinceBreak = 99f; eyeT = 0f;
            for (int l = 0; l < wasDown.Length; l++) wasDown[l] = false;
            if (feel != null && feel.Audio != null) { feel.Audio.StopAll(Sfx.ClawWind); feel.Audio.StopAll(Sfx.StompWarn); feel.Audio.StopAll(Sfx.HullGroan); }
        }

        public void OnSim(in HlEvent e) => OnSim(e, runner != null ? runner.Raid : null);

        public void OnSim(in HlEvent e, Raid raid)
        {
            if (raid == null || !WardenCues.Owns(e.Type)) return;
            bool reduced = FeelSettings.Reduced;
            switch (e.Type)
            {
                case HlEv.WardenBarrage:
                    wardenId = e.A;
                    for (int i = 0; i < stackDue.Length; i++) stackDue[i] = HlWarden.ShellStagger * i;   // the ripple along the four stacks
                    break;
                case HlEv.WardenShellRing:
                    {
                        var s = Take(KShell, e.A, e.B, Mathf.Max(0.1f, e.V));
                        s.C = new Vector3(e.X, e.Y + WardenFeel.Lift, e.Z); s.Radius = HlWarden.ShellR;
                        var w = Find(raid, e.A); s.From = w != null ? new Vector3(w.X, w.Y, w.Z) : s.C;
                        s.Line.widthMultiplier = WardenFeel.ShellLine; s.SetRing(s.C, s.Radius, s.Radius * WardenFeel.ShellFill(0f));
                        break;
                    }
                case HlEv.WardenShell:
                    {
                        End(KShell, e.A, (int)e.X2);
                        var at = new Vector3(e.X, e.Y, e.Z);
                        if (feel != null)
                        {
                            feel.Bursts.Floor(at.y - 0.5f);
                            feel.Bursts.Emit(Burst.RedFlare, at + Vector3.up, 1, Vector3.zero);
                            feel.Bursts.Emit(Burst.Shards, at, ThrowFeel.Count(14, reduced), Vector3.zero, HlWarden.ShellR * 0.5f);
                            if (!LookGate.LowQuality) feel.Bursts.Emit(Burst.DustRing, at, ThrowFeel.Count(22, reduced), Vector3.zero, HlWarden.ShellR);
                        }
                        Hold(e, at, HlWarden.ShellR, WardenFeel.HitStopSeconds);
                        break;
                    }
                case HlEv.WardenClawTell:
                    {
                        wardenId = e.A;
                        var s = Take(KClaw, e.A, 0, Mathf.Max(0.1f, e.V)); s.Line.widthMultiplier = 0.5f;
                        PlaceClaw(s, raid);
                        break;
                    }
                case HlEv.WardenClaw:
                    {
                        End(KClaw, e.A, -1);
                        var at = new Vector3(e.X, e.Y, e.Z);
                        if (feel != null)
                        {
                            feel.Bursts.Floor(at.y - 0.5f);
                            feel.Bursts.Emit(Burst.Sparks, at + Vector3.up * 2f, ThrowFeel.Count(20, reduced), Vector3.zero, 2f);
                            feel.Bursts.Emit(Burst.Dust, at, ThrowFeel.Count(14, reduced), Vector3.zero, 6f);
                        }
                        Hold(e, at, HlWarden.HullHalfD + HlWarden.ClawHi + 8f, WardenFeel.HitStopSeconds);   // anyone the wedge hit is within its far corner
                        break;
                    }
                case HlEv.WardenStompTell:
                    {
                        wardenId = e.A;
                        var s = Take(KStomp, e.A, 0, Mathf.Max(0.1f, e.V)); s.Radius = e.X2 > 0f ? e.X2 : HlWarden.StompR; s.Line.widthMultiplier = 0.6f;
                        s.C = new Vector3(e.X, e.Y + WardenFeel.Lift, e.Z); s.SetRing(s.C, s.Radius, 0f);
                        break;
                    }
                case HlEv.WardenStomp:
                    {
                        End(KStomp, e.A, -1);
                        var at = new Vector3(e.X, e.Y, e.Z);
                        if (feel != null)
                        {
                            feel.Bursts.Floor(at.y - 0.5f);
                            feel.Bursts.Emit(Burst.DustRing, at, ThrowFeel.Count(60, reduced), Vector3.zero, e.V > 0f ? e.V : HlWarden.StompR);
                            feel.Bursts.Emit(Burst.Shards, at, ThrowFeel.Count(24, reduced), Vector3.zero, 6f);
                        }
                        Hold(e, at, (e.V > 0f ? e.V : HlWarden.StompR) + 1f, WardenFeel.HitStopSeconds);
                        Push(at, 0.6f);
                        break;
                    }
                case HlEv.WardenHatch:
                    {
                        var belly = new Vector3(e.X, e.Y, e.Z);
                        if (e.B == 0)
                        {
                            var s = Take(KHatch, e.A, 0, Mathf.Max(0.1f, e.V)); s.Radius = WardenFeel.HatchRingR; s.Line.widthMultiplier = 0.35f;
                            float floor = raid.FloorAt(e.X, e.Z, 1f, e.Y - HlWarden.BellyY + 1f);
                            s.C = new Vector3(e.X, floor + WardenFeel.Lift, e.Z); s.SetRing(s.C, s.Radius, 0f);
                            if (feel != null) feel.Bursts.Emit(Burst.Steam, belly, ThrowFeel.Count(10, reduced), Vector3.down);
                        }
                        else
                        {
                            End(KHatch, e.A, -1);
                            if (feel != null) { feel.Bursts.Emit(Burst.Sparks, belly, ThrowFeel.Count(12, reduced), Vector3.up, 1.5f); feel.Bursts.Emit(Burst.RedFlare, belly, 1, Vector3.zero); }
                        }
                        break;
                    }
                case HlEv.WardenLegBreak:
                    {
                        wardenId = e.A; Breaks++; sinceBreak = 0f;
                        var at = new Vector3(e.X, e.Y, e.Z);
                        if (feel != null)
                        {
                            feel.Bursts.Floor(at.y - HlWarden.LegH * 0.5f - 0.5f);
                            feel.Bursts.Emit(Burst.Shards, at, ThrowFeel.Count(40, reduced), Vector3.zero, 3f);
                            feel.Bursts.Emit(Burst.Sparks, at, ThrowFeel.Count(24, reduced), Vector3.zero, 2f);
                            feel.Bursts.Emit(Burst.RedFlare, at + Vector3.up * 1.5f, 2, Vector3.zero);
                            feel.Bursts.Emit(Burst.Dust, new Vector3(at.x, at.y - HlWarden.LegH * 0.5f, at.z), ThrowFeel.Count(18, reduced), Vector3.zero, 4f);
                        }
                        // the pilot whose shot broke it: the frame holds a beat (only that pilot; both machines agree from X2)
                        if (runner != null && (int)e.X2 == runner.LocalIdx && e.X2 >= 0f)
                        {
                            Holds++;
                            if (feel != null) { feel.HoldFrame(WardenFeel.BigHitStop); feel.Hud.Impact(); }
                        }
                        Push(at, 0.5f);
                        break;
                    }
                case HlEv.WardenCollapse:
                    {
                        var at = new Vector3(e.X, e.Y, e.Z);
                        float halfW = e.X2 > 0f ? e.X2 : HlWarden.HullHalfW, halfD = e.Y2 > 0f ? e.Y2 : HlWarden.HullHalfD;
                        if (e.B == 0)
                        {
                            var s = Take(KCollapse, e.A, 0, Mathf.Max(0.1f, e.V)); s.Line.widthMultiplier = 0.7f;
                            WardenFeel.HullCorners(e.X, e.Y + WardenFeel.Lift, e.Z, e.Z2, halfW, halfD, corners); s.SetQuad(corners);
                        }
                        else
                        {
                            End(KCollapse, e.A, -1);
                            if (feel != null)
                            {
                                feel.Bursts.Floor(at.y - 0.5f);
                                feel.Bursts.Emit(Burst.DustRing, at, ThrowFeel.Count(80, reduced), Vector3.zero, halfW);
                                feel.Bursts.Emit(Burst.Shards, at + Vector3.up * 2f, ThrowFeel.Count(40, reduced), Vector3.zero, halfD);
                                WardenFeel.HullCorners(e.X, e.Y, e.Z, e.Z2, halfW, halfD, corners);
                                for (int i = 0; i < 4; i++) feel.Bursts.Emit(Burst.Dust, Vector3.Lerp(corners[i], corners[(i + 1) & 3], 0.5f), ThrowFeel.Count(14, reduced), Vector3.zero, halfD * 0.5f);
                            }
                            Hold(e, at, Mathf.Sqrt(halfW * halfW + halfD * halfD), WardenFeel.BigHitStop);
                            Push(at, 1.2f);
                        }
                        break;
                    }
                case HlEv.RiderFall:
                    if (feel != null)
                    {
                        var seat = new Vector3(e.X, e.Y, e.Z);
                        if (e.B == 0) feel.Bursts.Emit(Burst.Sparks, seat, ThrowFeel.Count(10, reduced), Vector3.up, 1f);
                        else feel.Bursts.Emit(Burst.RedFlare, seat + Vector3.up, 1, Vector3.zero);
                    }
                    break;
                case HlEv.WardenPlatformBreak:
                    if (feel != null)
                    {
                        var p = new Vector3(e.X, e.Y, e.Z);
                        feel.Bursts.Emit(Burst.Shards, p, ThrowFeel.Count(30, reduced), Vector3.zero, 2.5f);
                        feel.Bursts.Emit(Burst.Sparks, p, ThrowFeel.Count(16, reduced), Vector3.zero, 1.5f);
                    }
                    break;
            }
        }

        // ---- the shapes

        GroundShape Take(int kind, int owner, int idx, float total)
        {
            // one per kind and owner, except the shells (one per index): a tell delivered twice draws one
            for (int i = 0; i < live.Count; i++) if (live[i].Kind == kind && live[i].Owner == owner && (kind != KShell || live[i].Idx == idx)) { var o = live[i]; o.Age = 0f; o.Total = total; return o; }
            if (live.Count >= WardenFeel.MaxShapes) Release(0);
            var s = free.Count > 0 ? free.Pop() : GroundShape.Make(transform, "warden tell");
            s.Go.SetActive(true); s.Kind = kind; s.Owner = owner; s.Idx = idx; s.Age = 0f; s.Total = total; s.HideStreak();
            live.Add(s);
            return s;
        }

        void End(int kind, int owner, int idx)
        {
            for (int i = live.Count - 1; i >= 0; i--)
                if (live[i].Kind == kind && live[i].Owner == owner && (idx < 0 || live[i].Idx == idx)) Release(i);
        }

        void Release(int i) { var s = live[i]; s.HideStreak(); s.Go.SetActive(false); live.RemoveAt(i); free.Push(s); }

        void PlaceClaw(GroundShape s, Raid raid)
        {
            var w = Find(raid, s.Owner);
            if (w == null) return;
            WardenFeel.ClawCorners(w.X, w.Y + WardenFeel.Lift, w.Z, w.Head, corners);
            s.SetQuad(corners);
        }

        static Enemy Find(Raid raid, int id)
        {
            if (raid == null) return null;
            var list = raid.Enemies;
            for (int i = 0; i < list.Count; i++) if (list[i].Id == id && list[i].Alive) return list[i];
            return null;
        }

        void Hold(in HlEvent e, Vector3 at, float r, float seconds)
        {
            if (runner == null) return;
            float hs = WardenFeel.HitStopFor(runner.TickEvents, runner.LocalIdx, at.x, at.y, at.z, r, seconds);
            if (hs <= 0f) return;
            Holds++;
            if (feel != null) feel.HoldFrame(hs);
        }

        void Push(Vector3 at, float metres)
        {
            if (feel == null || runner == null || runner.Cam == null) return;
            var cp = runner.Cam.transform.position; float d = Vector3.Distance(cp, at);
            if (d > 90f) return;
            feel.CameraFx.PushToward(at - cp, metres * FeelCues.Falloff(d) * (FeelSettings.Reduced ? 0.5f : 1f));
        }

        // ---- per frame

        void Update() { Tick(Time.deltaTime, runner != null ? runner.Raid : null); }

        /// One frame: the tells' fill and pulse (and their end when the Warden leaves its tell), the shell streaks, the stack ripple, the lurch,
        /// the weak eye and the footfalls. No allocation.
        public void Tick(float dt, Raid raid)
        {
            bool reduced = FeelSettings.Reduced;
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var s = live[i]; s.Age += dt;
                var w = Find(raid, s.Owner);
                if (Over(s, w)) { Release(i); continue; }
                float p = WardenFeel.Fill(s.Age, s.Total), pulse = WardenFeel.Pulse(s.Age, p, reduced);
                var red = WardenFeel.Red;
                var lc = red; lc.a = Mathf.Clamp01(0.55f + 0.45f * pulse * Mathf.Clamp01(p * 4f));
                var fc = red; fc.a = (0.18f + 0.32f * p) * pulse;
                switch (s.Kind)
                {
                    case KShell:
                        s.SetRing(s.C, s.Radius, s.Radius * WardenFeel.ShellFill(p));
                        fc.a = Mathf.Max(fc.a, 0.3f * pulse);   // the shell's disc reads from the call
                        if (WardenFeel.Streak(s.Total - s.Age, out float k))
                        {
                            var back = s.From - s.C; back.y = 0f; back = back.sqrMagnitude > 1e-4f ? back.normalized * 8f : Vector3.zero;
                            var top = s.C + back + Vector3.up * WardenFeel.StreakFrom;
                            s.ShowStreak(Vector3.Lerp(top, s.C, Mathf.Max(0f, k - 0.3f)), Vector3.Lerp(top, s.C, k), HlPalette.GovFlash);
                        }
                        else s.HideStreak();
                        break;
                    case KClaw: PlaceClaw(s, raid); break;
                    case KStomp:
                    case KHatch:
                        if (w != null) s.C = new Vector3(w.X, s.C.y, w.Z);
                        s.SetRing(s.C, s.Radius, s.Radius * p);
                        break;
                }
                s.Colour(lc, fc);
            }
            if (raid == null) return;
            var war = Find(raid, wardenId);
            if (war == null || war.W == null) { war = null; foreach (var en in raid.Enemies) if (en.W != null && en.Alive) { war = en; break; } wardenId = war != null ? war.Id : 0; }   // List: no allocation
            if (war == null) { Unshake(); return; }
            Body(war, dt, reduced);
        }

        // A tell ends at its strike (the event), when the Warden goes, or once it has left that action (a leg break drops the tell: RaidWarden sets Act None).
        static bool Over(GroundShape s, Enemy w)
        {
            float slack = s.Kind == KShell || s.Kind == KCollapse ? 0.3f : HlWarden.LegStagger + 0.5f;
            if (s.Age > s.Total + slack) return true;
            if (s.Kind == KShell) return false;                       // the shells are in flight: they land whatever the Warden does
            if (w == null || w.W == null) return true;
            if (s.Age < 0.05f) return false;
            switch (s.Kind)
            {
                case KClaw: return w.W.Act != WardenAct.Claw;
                case KStomp: return w.W.Act != WardenAct.Stomp;
                case KHatch: return w.W.Act != WardenAct.Hatch;
                default: return false;
            }
        }

        void Body(Enemy war, float dt, bool reduced)
        {
            sinceBreak += dt;
            if (viewId != war.Id) { Unshake(); view = null; viewId = war.Id; viewLook = 0f; }
            if (view == null) { viewLook -= dt; if (viewLook <= 0f) { view = FindView(war.Id); viewLook = 0.5f; } }   // looked up twice a second at most, never per frame
            Transform hull = view != null && view.Rig != null ? view.Rig.Pivots[WardenRigData.Hull] : null;
            Transform at = hull != null ? hull : view != null ? view.transform : null;
            Vector3 Socket(Vector3 local) => hull != null ? hull.TransformPoint(local) : at != null ? at.TransformPoint(local + Vector3.up * HlWarden.BellyY) : new Vector3(war.X, war.Y + HlWarden.BellyY, war.Z) + local;

            // the barrage ripple: a flash, a red flare and a grey puff at each stack mouth in turn
            for (int i = 0; i < stackDue.Length; i++)
            {
                if (stackDue[i] < 0f) continue;
                stackDue[i] -= dt;
                if (stackDue[i] > 0f) continue;
                stackDue[i] = -1f; Flashes++;
                if (feel == null) continue;
                var m = Socket(WardenFeel.Stacks[i]);
                feel.Bursts.Emit(Burst.Muzzle, m, 1, Vector3.zero);
                feel.Bursts.Emit(Burst.RedFlare, m + Vector3.up * 0.6f, 1, Vector3.zero);
                if (!LookGate.LowQuality) feel.Bursts.Emit(Burst.Steam, m + Vector3.up, ThrowFeel.Count(6, reduced), Vector3.up);
            }

            // the weak eye: a steady red glow while staggered, its core open, or down
            bool weak = war.Stag > 0f || war.Weak > 0f || war.W.Down > 0;
            if (weak && feel != null)
            {
                eyeT -= dt;
                if (eyeT <= 0f) { eyeT = WardenFeel.EyeEvery; feel.Bursts.Emit(Burst.RedFlare, Socket(WardenFeel.Eye), 1, Vector3.zero); }
            }

            // the lurch after a leg break, and the tremble while staggered: the rig's root moves, the sim does not
            if (view != null && view.Rig != null && view.Rig.Root != null)
            {
                var off = WardenFeel.Shudder(sinceBreak, war.Stag > 0f && war.W.Down == 0, reduced);
                view.Rig.Root.localPosition = off; LastShudder = off; shook = off != Vector3.zero;
            }

            // footfalls: a foot that just planted thuds (not while it stands or crawls on its belly)
            var pose = view != null ? view.Pose : null;
            if (pose != null && view.Rig != null && war.W.Down == 0)
            {
                for (int l = 0; l < 4; l++)
                {
                    bool down = pose.Stance[l];
                    if (down && !wasDown[l] && pose.Move > WardenFeel.StepMinMove && !war.W.LegBroken(l))
                    {
                        Steps++;
                        var foot = view.Rig.Root.TransformPoint(pose.Tip[l]);
                        if (feel != null)
                        {
                            feel.Audio.Play(Sfx.WardenStep, WardenFeel.StepVolume, 0.92f + 0.05f * l, foot);
                            feel.Bursts.Emit(Burst.DustRing, foot, ThrowFeel.Count(10, reduced), Vector3.zero, 2f);
                            if (runner != null && runner.Cam != null) feel.CameraFx.Shake.Add(WardenFeel.StepShake(Vector3.Distance(runner.Cam.transform.position, foot)));
                        }
                    }
                    wasDown[l] = down;
                }
            }
        }

        WardenView FindView(int id)
        {
            if (runner == null || runner.Actors == null) return null;
            foreach (var v in runner.Actors.EnemyViews) if (v != null && v.Id == id) return v.GetComponent<WardenView>();
            return null;
        }

        void Unshake()
        {
            if (shook && view != null && view.Rig != null && view.Rig.Root != null) view.Rig.Root.localPosition = Vector3.zero;
            shook = false; LastShudder = Vector3.zero;
        }

        void OnDestroy()
        {
            foreach (var s in live) s.Destroy();
            foreach (var s in free) s.Destroy();
            live.Clear(); free.Clear();
        }
    }
}
