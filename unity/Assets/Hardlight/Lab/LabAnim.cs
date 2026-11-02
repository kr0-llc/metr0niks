using System;
using Hardlight.Runtime;
using Hardlight.Sim;
using UnityEngine;

namespace Hardlight.Lab
{
    // The animation viewer. Hardlight's rigs have no animation clips: the Breaker and the enemy views animate from state (velocity,
    // charge, an enemy's State and Stag). So a "clip" here is a named state, looped over a short time that the scrub bar moves.
    // The real view classes draw it (InkPoc.Breaker + TripoRig, EnemyView) on a pedestal; nothing in them is changed.
    // Playback speed scales the driven numbers (stride, timers); the Breaker's own idle bob follows Time.timeScale.
    public sealed class LabAnim
    {
        public enum RigKind { Mech, Drone, Walker }
        public sealed class Clip { public string Name; public float Length; public Action<LabAnim, float> Pose; }

        public RigKind Kind = RigKind.Mech;
        public bool Playing = true, Elite;
        public float ClipTime, Speed = 1f, Turn;       // ClipTime in seconds
        public int ClipIndex;
        public bool Spawned => root != null;
        public Clip[] Clips => Kind == RigKind.Mech ? MechClips : Kind == RigKind.Drone ? DroneClips : WalkerClips;

        GameObject root; InkPoc.Breaker breaker; EnemyView enemyView; Enemy enemy;
        float lastTime = -1f;
        const float MechVelK = 2f;      // the same conversion ActorViews.Render uses

        static void M(LabAnim a, Action<InkPoc.Breaker> f) { if (a.breaker) f(a.breaker); }
        static Vector3 Vel(LabAnim a, float v, float yawDeg) => Quaternion.Euler(0, yawDeg, 0) * Vector3.forward * (v * a.Speed / ActorViews.MechScale * MechVelK);
        static void Walk(InkPoc.Breaker b, Vector3 v) { b.velocity = v; b.grounded = true; b.jetting = false; b.firing = false; b.charge = b.strike = 0; }

        public static readonly Clip[] MechClips =
        {
            new Clip { Name = "Idle", Length = 2, Pose = (a, t) => M(a, b => Walk(b, Vector3.zero)) },
            new Clip { Name = "Walk (8 m/s)", Length = 2, Pose = (a, t) => M(a, b => Walk(b, Vel(a, HlTune.MechSpeed, b.aimYaw))) },
            new Clip { Name = "Dash (22 m/s)", Length = 2, Pose = (a, t) => M(a, b => Walk(b, Vel(a, HlTune.DashSpeed, b.aimYaw))) },
            new Clip { Name = "Backpedal", Length = 2, Pose = (a, t) => M(a, b => Walk(b, Vel(a, HlTune.MechSpeed, b.aimYaw + 180f))) },
            new Clip { Name = "Strafe", Length = 2, Pose = (a, t) => M(a, b => Walk(b, Vel(a, HlTune.MechSpeed, b.aimYaw + 90f))) },
            new Clip { Name = "Minigun", Length = 2, Pose = (a, t) => M(a, b => { Walk(b, Vector3.zero); b.firing = true; }) },
            new Clip { Name = "Heavy: charge, strike", Length = 2, Pose = (a, t) => M(a, b =>
                {
                    Walk(b, Vector3.zero);
                    b.charge = t < 1f ? t : 0f;                                           // the ring closes over RingTarget (1 s)
                    b.strike = t >= 1f && t < 1.4f ? 1f - (t - 1f) / 0.4f : 0f;           // PileT / 0.4
                }) },
            new Clip { Name = "Jet", Length = 2, Pose = (a, t) => M(a, b => { Walk(b, new Vector3(0, HlTune.JetVy * a.Speed / ActorViews.MechScale * MechVelK, 0)); b.grounded = false; b.jetting = true; }) },
            new Clip { Name = "Fall", Length = 2, Pose = (a, t) => M(a, b => { Walk(b, new Vector3(0, -12f, 0)); b.grounded = false; }) },
        };

        static void E(LabAnim a, Action<Enemy> f)
        {
            var e = a.enemy; if (e == null) return;
            e.State = EState.Hunt; e.Vx = e.Vz = 0; e.Stag = 0; e.KnockT = 0; e.Flash = 0;
            f(e);
        }

        public static readonly Clip[] DroneClips =
        {
            new Clip { Name = "Hover", Length = 2, Pose = (a, t) => E(a, e => { }) },
            new Clip { Name = "Strafe", Length = 2, Pose = (a, t) => E(a, e => e.Vx = HlTune.DroneSpeed * a.Speed) },
            new Clip { Name = "Stagger", Length = 2, Pose = (a, t) => E(a, e => e.Stag = 1) },
            new Clip { Name = "Knocked back", Length = 2, Pose = (a, t) => E(a, e => e.KnockT = 1) },
            new Clip { Name = "Hit flash", Length = 1, Pose = (a, t) => E(a, e => e.Flash = Mathf.Max(0f, 0.12f * (1f - t))) },
        };

        public static readonly Clip[] WalkerClips =
        {
            new Clip { Name = "Idle", Length = 2, Pose = (a, t) => E(a, e => { }) },
            new Clip { Name = "Walk", Length = 2, Pose = (a, t) => E(a, e => e.Vx = HlTune.WalkerSpeed * a.Speed) },
            new Clip { Name = "Tell (wind-up)", Length = 2, Pose = (a, t) => E(a, e => e.State = EState.Tell) },
            new Clip { Name = "Charge", Length = 2, Pose = (a, t) => E(a, e => { e.State = EState.Charge; e.Vx = HlTune.WalkerChargeSpeed * a.Speed; }) },
            new Clip { Name = "Recover", Length = 2, Pose = (a, t) => E(a, e => e.State = EState.Recover) },
            new Clip { Name = "Stagger", Length = 2, Pose = (a, t) => E(a, e => e.Stag = 1) },
            new Clip { Name = "Hit flash", Length = 1, Pose = (a, t) => E(a, e => e.Flash = Mathf.Max(0f, 0.12f * (1f - t))) },
        };

        // On a pedestal at `at`, facing the camera.
        public void Spawn(Raid raid, Vector3 at, Camera cam)
        {
            Despawn();
            at.y = raid.FloorAt(at.x, at.z, 1f, 40);
            root = new GameObject("lab pedestal");
            root.transform.position = at;
            var ped = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            UnityEngine.Object.Destroy(ped.GetComponent<Collider>());
            ped.transform.SetParent(root.transform, false); ped.transform.localScale = new Vector3(14f, 0.15f, 14f);
            Turn = Mathf.Atan2(cam.transform.position.x - at.x, cam.transform.position.z - at.z) * Mathf.Rad2Deg;
            ClipIndex = Mathf.Clamp(ClipIndex, 0, Clips.Length - 1);
            if (Kind == RigKind.Mech)
            {
                breaker = InkPoc.Breaker.Build(root.transform);
                breaker.transform.localScale = Vector3.one * ActorViews.MechScale;
                breaker.StrideLength = 3f; breaker.aimYaw = Turn;
                TripoRig.Attach(breaker);
                foreach (var r in breaker.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }
            else
            {
                bool drone = Kind == RigKind.Drone; float s = Elite && !drone ? HlTune.EliteSize : 1f;
                enemy = new Enemy
                {
                    Id = 900000, Kind = drone ? EnemyKind.Drone : EnemyKind.Walker, Elite = Elite && !drone, Hp = 1, MaxHp = 1,
                    X = at.x, Y = at.y + 0.15f + (drone ? HlTune.DroneHover : 0f), Z = at.z,
                    R = drone ? HlTune.DroneRadius : HlTune.WalkerRadius * s, H = drone ? 2f : HlTune.WalkerHeight * s,
                };
                enemyView = EnemyView.Make(root.transform, enemy);
            }
            ClipTime = 0; Playing = true;
        }

        public void Despawn() { if (root) UnityEngine.Object.Destroy(root); root = null; breaker = null; enemyView = null; enemy = null; }

        // Every frame, before the views' own LateUpdate / Render.
        public void Tick(float dt)
        {
            if (!Spawned) return;
            var clip = Clips[Mathf.Clamp(ClipIndex, 0, Clips.Length - 1)];
            if (Playing) ClipTime = (ClipTime + dt * Speed) % clip.Length;
            float shownTime = lastTime; lastTime = ClipTime;
            if (breaker)
            {
                breaker.enabled = Playing;                       // paused = the pose freezes (the rig animates in its own LateUpdate)
                breaker.aimYaw = Turn; clip.Pose(this, ClipTime);
                breaker.transform.position = root.transform.position + Vector3.up * 0.15f;
            }
            else if (enemyView)
            {
                clip.Pose(this, ClipTime);
                enemy.Head = Turn * Mathf.Deg2Rad;
                if (Playing || ClipTime != shownTime) { enemyView.Capture(enemy); enemyView.Render(1f); }   // paused: frozen, but a scrub still shows
            }
        }
    }
}
