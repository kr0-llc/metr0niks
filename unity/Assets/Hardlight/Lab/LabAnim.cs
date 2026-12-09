using System;
using Hardlight.InkKit;
using Hardlight.Runtime;
using Hardlight.Sim;
using UnityEngine;

namespace Hardlight.Lab
{
    // The animation viewer. Hardlight's rigs have no animation clips: the Breaker and the enemy views animate from state (velocity,
    // charge, an enemy's State and Stag). So a "clip" here is a named state, looped over a short time that the scrub bar moves.
    // The real view classes draw it (Breaker + TripoRig, EnemyView) on a pedestal; nothing in them is changed.
    // Playback speed scales the driven numbers (stride, timers); the Breaker's own idle bob follows Time.timeScale.
    public sealed class LabAnim
    {
        public enum RigKind { Mech, Drone, Walker, Warden, Sniper, Tick, Bulwark, Juggernaut }
        public sealed class Clip { public string Name; public float Length; public Action<LabAnim, float> Pose; public bool Exact; }   // Exact: the pose is a function of the clip time; else part of it (a gait) runs on the rig's own clock

        public RigKind Kind = RigKind.Mech;
        public bool Playing = true, Elite, Loop = true, DrawPedestal = true;
        public Material PedestalMat;
        public float ClipTime, Speed = 1f, Turn;       // ClipTime in seconds
        public int ClipIndex;
        public bool Spawned => root != null;
        public GameObject Root => root;
        public Breaker Rig => breaker;
        public Clip[] Clips => ClipsOf(Kind);
        public static Clip[] ClipsOf(RigKind k)
        {
            switch (k)
            {
                case RigKind.Mech: return MechClips;
                case RigKind.Drone: return DroneClips;
                case RigKind.Warden: return WardenClips;
                case RigKind.Sniper: return SniperClips;
                case RigKind.Tick: return TickClips;
                case RigKind.Bulwark: return BulwarkClips;
                case RigKind.Juggernaut: return JuggernautClips;
                default: return WalkerClips;
            }
        }

        // What a rig's poses really are, for the Review tab to say plainly (never fake a clip): the Juggernaut's view plays skinned animation clips
        // (JuggernautV5View, picked from the sim state); every other view animates from numbers (a gait, a state, a timer), so its "clips" are named states.
        public static string SourceOf(RigKind k) => k == RigKind.Juggernaut
            ? "Skinned animation clips (Robot V5, a playable graph picked from the sim state); the r12 procedural gait when the build has no V5 model"
            : k == RigKind.Warden ? "Procedural gait (WardenGait, a pure function of the clip time)"
            : "Procedural: the view animates from sim numbers, each clip below is a named state";

        GameObject root; Breaker breaker; EnemyView enemyView; Enemy enemy; WardenRig warden; readonly WardenPose wardenPose = new WardenPose();
        public WardenRig Warden => warden;
        float lastTime = -1f, lastTurn = float.NaN;
        const float MechVelK = 2f;      // the same conversion ActorViews.Render uses

        static HlMoveTune D => HlMoveTune.Default;                     // clip names and speeds read the tune, never a typed number
        static string N(float v) => v.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
        static void M(LabAnim a, Action<Breaker> f) { if (a.breaker) f(a.breaker); }
        static Vector3 Vel(LabAnim a, float v, float yawDeg) => Quaternion.Euler(0, yawDeg, 0) * Vector3.forward * (v * a.Speed / ActorViews.MechScale * MechVelK);
        static void Walk(Breaker b, Vector3 v) { b.velocity = v; b.grounded = true; b.jetting = false; b.firing = false; b.charge = b.strike = 0; }

        public static readonly Clip[] MechClips =
        {
            new Clip { Name = "Idle", Length = 2, Pose = (a, t) => M(a, b => Walk(b, Vector3.zero)) },
            new Clip { Name = $"Walk ({N(D.MechSpeed)} m/s)", Length = 2, Pose = (a, t) => M(a, b => Walk(b, Vel(a, D.MechSpeed, b.aimYaw))) },
            new Clip { Name = $"Dash ({N(D.DashSpeed)} m/s)", Length = 2, Pose = (a, t) => M(a, b => Walk(b, Vel(a, D.DashSpeed, b.aimYaw))) },
            new Clip { Name = "Backpedal", Length = 2, Pose = (a, t) => M(a, b => Walk(b, Vel(a, D.MechSpeed, b.aimYaw + 180f))) },
            new Clip { Name = "Strafe", Length = 2, Pose = (a, t) => M(a, b => Walk(b, Vel(a, D.MechSpeed, b.aimYaw + 90f))) },
            new Clip { Name = "Minigun", Length = 2, Pose = (a, t) => M(a, b => { Walk(b, Vector3.zero); b.firing = true; }) },
            new Clip { Name = "Heavy: charge, strike", Exact = true, Length = 2, Pose = (a, t) => M(a, b =>
                {
                    Walk(b, Vector3.zero);
                    b.charge = t < 1f ? t : 0f;                                           // the ring closes over RingTarget (1 s)
                    b.strike = t >= 1f && t < 1.4f ? 1f - (t - 1f) / 0.4f : 0f;           // PileT / 0.4
                }) },
            new Clip { Name = $"Jet ({N(D.JetVy)} m/s up)", Length = 2, Pose = (a, t) => M(a, b => { Walk(b, new Vector3(0, D.JetVy * a.Speed / ActorViews.MechScale * MechVelK, 0)); b.grounded = false; b.jetting = true; }) },
            new Clip { Name = "Fall", Length = 2, Pose = (a, t) => M(a, b => { Walk(b, new Vector3(0, -12f, 0)); b.grounded = false; }) },
        };

        static void E(LabAnim a, Action<Enemy> f)
        {
            var e = a.enemy; if (e == null) return;
            e.State = EState.Hunt; e.Vx = e.Vz = 0; e.Stag = 0; e.KnockT = 0; e.Flash = 0;
            e.T = 0; e.Off = 0; e.Wind = 0; e.Shield = 0; e.Guard = false; e.Latch = -1; e.Crouch = 0; e.Phase = 1;
            f(e);
        }

        public static readonly Clip[] DroneClips =
        {
            new Clip { Name = "Hover", Exact = true, Length = 2, Pose = (a, t) => E(a, e => { }) },
            new Clip { Name = "Strafe", Length = 2, Pose = (a, t) => E(a, e => e.Vx = D.DroneSpeed * a.Speed) },
            new Clip { Name = "Stagger", Exact = true, Length = 2, Pose = (a, t) => E(a, e => e.Stag = 1) },
            new Clip { Name = "Knocked back", Exact = true, Length = 2, Pose = (a, t) => E(a, e => e.KnockT = 1) },
            new Clip { Name = "Hit flash", Exact = true, Length = 1, Pose = (a, t) => E(a, e => e.Flash = Mathf.Max(0f, 0.12f * (1f - t))) },
        };

        public static readonly Clip[] WalkerClips =
        {
            new Clip { Name = "Idle", Exact = true, Length = 2, Pose = (a, t) => E(a, e => { }) },
            new Clip { Name = "Walk", Length = 2, Pose = (a, t) => E(a, e => e.Vx = D.WalkerSpeed * a.Speed) },
            new Clip { Name = "Tell (wind-up)", Exact = true, Length = 2, Pose = (a, t) => E(a, e => e.State = EState.Tell) },
            new Clip { Name = "Charge", Length = 2, Pose = (a, t) => E(a, e => { e.State = EState.Charge; e.Vx = D.WalkerChargeSpeed * a.Speed; }) },
            new Clip { Name = "Recover", Exact = true, Length = 2, Pose = (a, t) => E(a, e => e.State = EState.Recover) },
            new Clip { Name = "Stagger", Exact = true, Length = 2, Pose = (a, t) => E(a, e => e.Stag = 1) },
            new Clip { Name = "Hit flash", Exact = true, Length = 1, Pose = (a, t) => E(a, e => e.Flash = Mathf.Max(0f, 0.12f * (1f - t))) },
        };


        // ---- the rest of the roster (plan 2026-12-09 slice 3): each view reads the Enemy the Lab keeps, as in the raid.
        static void Aim(Enemy e, float turn) { e.Ax = e.X + Mathf.Sin(turn * Mathf.Deg2Rad) * 30f; e.Ay = e.Y + 4f; e.Az = e.Z + Mathf.Cos(turn * Mathf.Deg2Rad) * 30f; }

        public static readonly Clip[] SniperClips =
        {
            new Clip { Name = "Idle (rifle ported)", Length = 2, Pose = (a, t) => E(a, e => { }) },
            new Clip { Name = "Aim: laser tracking", Length = 2, Pose = (a, t) => E(a, e => { e.Wind = HlRoster.SniperWind; Aim(e, a.Turn); }) },
            new Clip { Name = "Aim: locked", Length = 2, Pose = (a, t) => E(a, e => { e.Wind = HlRoster.SniperLockAt * 0.5f; Aim(e, a.Turn); }) },
            new Clip { Name = "Crouch before a leap", Length = 2, Pose = (a, t) => E(a, e => { e.State = EState.Jump; e.Crouch = HlRoster.SniperCrouch; }) },
            new Clip { Name = "Stagger", Length = 2, Pose = (a, t) => E(a, e => e.Stag = 1) },
            new Clip { Name = "Shut off (Blackout)", Length = 2, Pose = (a, t) => E(a, e => e.Off = 5) },
        };

        public static readonly Clip[] TickClips =
        {
            new Clip { Name = "Idle", Length = 2, Pose = (a, t) => E(a, e => { }) },
            new Clip { Name = "Skitter", Length = 2, Pose = (a, t) => E(a, e => e.Vx = 3.5f * a.Speed) },
            new Clip { Name = $"Latched: fuse ({N(HlRoster.TickFuse)} s)", Exact = true, Length = HlRoster.TickFuse, Pose = (a, t) => E(a, e => { e.Latch = 0; e.T = t; }) },
            new Clip { Name = "Shaken off (on its back)", Length = 2, Pose = (a, t) => E(a, e => e.Stag = 1) },
            new Clip { Name = "Knocked back", Length = 2, Pose = (a, t) => E(a, e => e.KnockT = 1) },
        };

        public static readonly Clip[] BulwarkClips =
        {
            new Clip { Name = "Idle (shield up)", Length = 2, Pose = (a, t) => E(a, e => { }) },
            new Clip { Name = "Walk", Length = 2, Pose = (a, t) => E(a, e => e.Vx = HlRoster.BulwarkSpeed * a.Speed) },
            new Clip { Name = "Bash: wind-up, blow", Length = 1.6f, Pose = (a, t) => E(a, e => { if (t < HlRoster.BashTell) { e.State = EState.Tell; e.T = HlRoster.BashTell - t; } else { e.State = EState.Recover; e.T = 1f; } }) },
            new Clip { Name = "Shield broken, recovers", Length = 3, Pose = (a, t) => E(a, e => e.Shield = 3f - t) },
            new Clip { Name = "Stagger", Length = 2, Pose = (a, t) => E(a, e => e.Stag = 1) },
        };

        // The Juggernaut: JuggernautV5View.Choose turns the sim state into a skinned clip and a point in it, so each clip here sets the state and the
        // timer left (the same numbers the raid runs); Length is the state's own time.
        static Clip Jug(string name, EState st, float total, Action<Enemy, float> extra = null) =>
            new Clip { Name = name, Length = total, Pose = (a, t) => E(a, e => { e.State = st; e.T = Mathf.Max(0.001f, total - t); extra?.Invoke(e, t); }) };

        public static readonly Clip[] JuggernautClips =
        {
            new Clip { Name = "Idle", Length = 3, Pose = (a, t) => E(a, e => { }) },
            new Clip { Name = "Walk", Length = 2, Pose = (a, t) => E(a, e => e.Vx = JuggernautV5View.WalkRef * a.Speed) },
            new Clip { Name = "Run", Length = 2, Pose = (a, t) => E(a, e => e.Vx = JuggernautV5View.RunRef * a.Speed) },
            Jug("Charge: tell", EState.Tell, HlRoster.BossTell),
            new Clip { Name = "Charge: run", Length = 2, Pose = (a, t) => E(a, e => { e.State = EState.Charge; e.Vx = HlRoster.BossChargeSpeed * a.Speed; }) },
            Jug("Pillar slam", EState.Slam, HlRoster.BossSlamTell),
            Jug("Ground smash", EState.Smash, HlRoster.SmashTell),
            Jug("Block: fold, hold", EState.Block, HlRoster.BlockTell + HlRoster.BlockHold, (e, t) => { bool hold = t >= HlRoster.BlockTell; e.Guard = hold; e.T = hold ? HlRoster.BlockHold + HlRoster.BlockTell - t : HlRoster.BlockTell - t; }),
            Jug("Grab", EState.Grab, HlRoster.GrabTime),
            Jug("Throw tell", EState.Throw, HlRoster.ThrowTell),
            Jug("Rubble hurl", EState.Hurl, HlRoster.HurlTell),
            Jug("Roar", EState.Roar, HlRoster.BossRoar),
            Jug("Enrage (phase 3 roar)", EState.Roar, HlRoster.BossRoar, (e, t) => e.Phase = 3),
            Jug("Leap: crouch, air", EState.Jump, HlRoster.LeapTell + HlRoster.LeapAir),
            new Clip { Name = "Stagger", Length = HlTune.StaggerTime, Pose = (a, t) => E(a, e => e.Stag = Mathf.Max(0.001f, HlTune.StaggerTime - t)) },
            new Clip { Name = "Shut off (Blackout)", Length = 3, Pose = (a, t) => E(a, e => e.Off = Mathf.Max(0.001f, 3f - t)) },
        };

        // The Warden (plan W2): its gait and poses are pure functions of the clip time here (WardenGait), so every clip is exact.
        // Walk: a 40 m circle (20 m radius) at the GDD-D133 walk, 1.5 m/s, the travel rounded so the loop lands on a whole gait cycle (a 1 % rescale:
        // about 5 cm of planted slip in this preview only, not a gait bug). The clips are stateless (no WardenFeet): steady motion only.
        public const float WardenWalk = 1.5f, WardenCircleR = 20f, WardenTurnDeg = 25f;
        static float WardenLoop => 2f * Mathf.PI * WardenCircleR / WardenWalk;
        static void W(LabAnim a, float t, Vector3 pos, float headingDeg, WardenGaitInput g)
        {
            if (a.warden == null) return;
            g.Time = t;
            WardenGait.Evaluate(g, a.warden.Rest, a.wardenPose);
            a.warden.Apply(a.wardenPose);
            a.warden.Root.localPosition = pos;
            a.warden.Root.localRotation = Quaternion.Euler(0f, a.Turn + headingDeg, 0f);
        }
        static float Ramp(float t, float a, float b) => Mathf.Clamp01((t - a) / (b - a));
        public static readonly Clip[] WardenClips =
        {
            new Clip { Name = "Walk (40 m circle, 1.5 m/s)", Exact = true, Length = WardenLoop, Pose = (a, t) =>
                {
                    float w = WardenWalk / WardenCircleR;                                  // rad/s, turning right round the centre
                    var vel = new Vector2(0f, WardenWalk);
                    float rate = WardenGait.TravelRate(vel, w), loop = rate * WardenLoop;
                    float cycles = Mathf.Max(1f, Mathf.Round(loop / WardenGait.Stride));
                    float ang = w * t;                                                       // heading change so far
                    var pos = new Vector3(WardenCircleR * (1f - Mathf.Cos(ang)), 0f, WardenCircleR * Mathf.Sin(ang)) - new Vector3(WardenCircleR, 0f, 0f);
                    pos = Quaternion.Euler(0f, a.Turn, 0f) * pos;
                    W(a, t, pos, ang * Mathf.Rad2Deg, new WardenGaitInput { Travel = rate * t * (cycles * WardenGait.Stride / loop), Velocity = vel, TurnRate = w });
                } },
            new Clip { Name = "Walk straight (on the spot)", Exact = true, Length = 8f, Pose = (a, t) =>
                W(a, t, Vector3.zero, 0f, new WardenGaitInput { Travel = WardenWalk * t, Velocity = new Vector2(0f, WardenWalk) }) },
            new Clip { Name = "Turn in place (25 deg/s)", Exact = true, Length = 360f / WardenTurnDeg, Pose = (a, t) =>
                {
                    float w = WardenTurnDeg * Mathf.Deg2Rad;
                    W(a, t, Vector3.zero, WardenTurnDeg * t, new WardenGaitInput { Travel = WardenGait.TravelRate(Vector2.zero, w) * t, TurnRate = w });
                } },
            new Clip { Name = "Idle", Exact = true, Length = 6f, Pose = (a, t) => W(a, t, Vector3.zero, 0f, default) },
            new Clip { Name = "Claw tell, snap", Exact = true, Length = 2.6f, Pose = (a, t) =>
                W(a, t, Vector3.zero, 0f, new WardenGaitInput { ClawOpen = Ramp(t, 0f, 0.3f), ClawStrike = Ramp(t, 0.8f, 0.95f) * (1f - Ramp(t, 1.5f, 2.3f)) }) },
            new Clip { Name = "Stomp (rear, slam)", Exact = true, Length = 3f, Pose = (a, t) =>
                W(a, t, Vector3.zero, 0f, new WardenGaitInput { Stomp = t < 1f ? ProcGait.Smooth(0f, 1f, t) : 1f - Ramp(t, 1f, 1.15f) }) },
            new Clip { Name = "Collapse (1.2 s)", Exact = true, Length = 3f, Pose = (a, t) =>
                W(a, t, Vector3.zero, 0f, new WardenGaitInput { Collapse = ProcGait.Smooth(0f, 1.2f, t) }) },
        };

        // On a pedestal at `at`, facing the camera (the raid gives the floor height).
        public void Spawn(Raid raid, Vector3 at, Camera cam) { at.y = raid.FloorAt(at.x, at.z, 1f, 40); Spawn(at, cam); }

        // The same with the floor height given: at.y is where the pedestal's foot stands. The Showroom has no raid.
        public void Spawn(Vector3 at, Camera cam)
        {
            Despawn();
            root = new GameObject("lab pedestal");
            root.transform.position = at;
            if (DrawPedestal && Kind != RigKind.Warden)
            {
                var ped = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Kill(ped.GetComponent<Collider>());
                ped.transform.SetParent(root.transform, false); ped.transform.localScale = new Vector3(14f, 0.15f, 14f);
                if (PedestalMat != null) ped.GetComponent<Renderer>().sharedMaterial = PedestalMat;
            }
            Turn = Mathf.Atan2(cam.transform.position.x - at.x, cam.transform.position.z - at.z) * Mathf.Rad2Deg;
            ClipIndex = Mathf.Clamp(ClipIndex, 0, Clips.Length - 1);
            if (Kind == RigKind.Mech)
            {
                breaker = Breaker.Build(root.transform);
                breaker.transform.localScale = Vector3.one * ActorViews.MechScale;
                breaker.StrideLength = 3f; breaker.aimYaw = Turn;
                TripoRig.Attach(breaker);
                foreach (var r in breaker.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }
            else if (Kind == RigKind.Warden)
            {
                warden = WardenRig.Build(root.transform, a => TripoKit.MakeMaterial(a, Ink.Orange, TripoKit.LookProfile.Boss));
                if (warden == null) Debug.LogWarning("Lab: the Warden parts are not in HlMeshRefs (Hardlight > Build > Rebuild Mesh Refs)");
                else foreach (var r in warden.Renderers) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }
            else
            {
                enemy = NewEnemy(Kind, Elite, at);
                enemyView = EnemyView.Make(root.transform, enemy);
            }
            ClipTime = 0; Playing = true;
        }

        // The Lab's stand-in for the sim's Enemy: body size from the same constants the raid uses (Raid.BodyOf).
        public static Enemy NewEnemy(RigKind kind, bool elite, Vector3 at)
        {
            var e = new Enemy { Id = 900000, Hp = 1, MaxHp = 1, X = at.x, Y = at.y + 0.15f, Z = at.z, Phase = 1 };
            switch (kind)
            {
                case RigKind.Drone: e.Kind = EnemyKind.Drone; e.R = HlTune.DroneRadius; e.H = 2f; e.Y += HlTune.DroneHover; break;
                case RigKind.Sniper: e.Kind = EnemyKind.Sniper; e.R = HlRoster.SniperRadius; e.H = HlRoster.SniperHeight; break;
                case RigKind.Tick: e.Kind = EnemyKind.Tick; e.R = HlRoster.TickRadius; e.H = HlRoster.TickHeight; break;
                case RigKind.Bulwark: e.Kind = EnemyKind.Bulwark; e.R = HlRoster.BulwarkRadius; e.H = HlRoster.BulwarkHeight; break;
                case RigKind.Juggernaut: e.Kind = EnemyKind.Boss; e.R = HlRoster.BossRadius; e.H = HlRoster.BossHeight; break;
                default: { float s = elite ? HlTune.EliteSize : 1f; e.Kind = EnemyKind.Walker; e.Elite = elite; e.R = HlTune.WalkerRadius * s; e.H = HlTune.WalkerHeight * s; break; }
            }
            return e;
        }

        static void Kill(UnityEngine.Object o) { if (Application.isPlaying) UnityEngine.Object.Destroy(o); else UnityEngine.Object.DestroyImmediate(o); }

        public void Despawn()
        {
            // the Warden's materials are made per spawn (one per GLB): free them with it
            if (warden != null) { var done = new System.Collections.Generic.HashSet<Material>(); foreach (var r in warden.Renderers) if (r != null && r.sharedMaterial != null && done.Add(r.sharedMaterial)) Kill(r.sharedMaterial); }
            if (root) Kill(root); root = null; breaker = null; enemyView = null; enemy = null; warden = null;
        }

        public Clip CurrentClip => Clips[Mathf.Clamp(ClipIndex, 0, Clips.Length - 1)];

        // Play; at the end of a clip that does not loop it starts again from 0.
        public void Play() { if (!Loop && ClipTime >= CurrentClip.Length - 0.01f) ClipTime = 0; Playing = true; }

        // Hold the pose at a time (the frame step and the scrub bar).
        public void Hold(float t) { Playing = false; ClipTime = Mathf.Clamp(t, 0f, CurrentClip.Length - 0.001f); }
        public void Step(int frames, float fps = 30f) { float len = CurrentClip.Length; Hold(((ClipTime + frames / fps) % len + len) % len); }

        // Every frame, before the views' own LateUpdate / Render.
        public void Tick(float dt)
        {
            if (!Spawned) return;
            var clip = CurrentClip;
            if (Playing)
            {
                ClipTime += dt * Speed;
                if (ClipTime >= clip.Length) { if (Loop) ClipTime %= clip.Length; else { ClipTime = clip.Length - 0.001f; Playing = false; } }
            }
            float shownTime = lastTime; lastTime = ClipTime;
            bool changed = Playing || ClipTime != shownTime || Turn != lastTurn; lastTurn = Turn;
            if (breaker)
            {
                breaker.enabled = changed;                       // paused = the pose freezes (the rig animates in its own LateUpdate); a scrub lets it run one frame
                breaker.aimYaw = Turn; clip.Pose(this, ClipTime);
                breaker.transform.position = root.transform.position + Vector3.up * 0.15f;
            }
            else if (warden != null)
            {
                if (changed) clip.Pose(this, ClipTime);
            }
            else if (enemyView)
            {
                clip.Pose(this, ClipTime);
                enemy.Head = Turn * Mathf.Deg2Rad;
                if (changed) { enemyView.Capture(enemy); enemyView.Render(1f); }
            }
        }
    }
}
