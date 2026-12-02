using UnityEngine;

namespace Voxel2
{
    // The mecha as one driveable thing: two builds (rigid OBJ parts, skinned FBX) under one heading root.
    public class MechRig : MonoBehaviour
    {
        public enum Build { Obj, Fbx }

        public const float MaxSpeed = 7f, TurnRate = 120f, Accel = 10f, Brake = 14f, TorsoLimit = 120f;

        public Transform ObjVisual, FbxVisual;      // facing wrappers
        public Transform ObjTorso, ObjLegs;         // OBJ assembly nodes
        public RobotBuilder Builder;                // parts placed on this robot (drive copy)
        public RobotActor Actor;                    // set for a Voxel Robots prefab: locomotion drives its Animator
        public float SpeedScale = 1f;               // smaller robots walk slower
        public Transform SpineBone;                 // FBX torso bone (null when the FBX has none)
        public float Height = 6.5f;
        public Vector3 Home;                        // where ResetPose puts it
        public JumpBody Body;                       // height above the floor (jump)
        Vector2 moveDir;                            // last third-person direction, so a stop coasts along it
        public float Heading, AimYaw, Speed, TorsoRelative;
        public Build Active { get; private set; } = Build.Obj;
        public bool FbxHasTorsoBone => SpineBone != null;

        Quaternion spineLocal0, spineLastBase, spineLastApplied;
        bool spineHasApplied;
        Vector3 spineAxisInParent;
        float phase;
        readonly System.Collections.Generic.Dictionary<string, Renderer> parts = new System.Collections.Generic.Dictionary<string, Renderer>();

        public void RegisterPart(string partName, Renderer r) { parts[partName] = r; }
        public bool PartVisible(string partName) { return parts.TryGetValue(partName, out var r) && r.enabled; }
        public void SetPartVisible(string partName, bool on) { if (parts.TryGetValue(partName, out var r)) r.enabled = on; }

        public void SetFbxSpine(Transform spine)
        {
            SpineBone = spine;
            if (spine == null) return;
            spineLocal0 = spine.localRotation;
            spineHasApplied = false;
            // World up expressed in the bone's parent space, taken at rest (heading 0).
            spineAxisInParent = Quaternion.Inverse(spine.parent.rotation) * Vector3.up;
        }

        public void SetBuild(Build b)
        {
            Active = b;
            if (ObjVisual != null) ObjVisual.gameObject.SetActive(b == Build.Obj);
            if (FbxVisual != null) FbxVisual.gameObject.SetActive(b == Build.Fbx);
        }

        public void ResetPose()
        {
            Body = default; moveDir = Vector2.zero;
            transform.position = Home; Heading = AimYaw = Speed = TorsoRelative = 0f; phase = 0f;
            if (Actor != null) Actor.RestLocomotion();
            Apply(0f);
        }

        // move: x = strafe, y = forward, each -1..1 (relative to where the torso aims). mouseDx in degrees.
        public void Drive(Vector2 move, float mouseDx, float dt)
        {
            AimYaw = DriveMath.Wrap180(AimYaw + mouseDx);
            float stick = Mathf.Min(move.magnitude, 1f);
            float err = 0f;
            if (stick > 0.01f)
            {
                float want = AimYaw + Mathf.Atan2(move.x, move.y) * Mathf.Rad2Deg;
                err = DriveMath.Wrap180(want - Heading);
                Heading = DriveMath.StepHeading(Heading, want, TurnRate, dt);
            }
            float max = MaxSpeed * SpeedScale;
            Speed = DriveMath.RampSpeed(Speed, DriveMath.TargetSpeed(max, stick, err), Accel * SpeedScale, Brake * SpeedScale, dt);
            transform.position += Quaternion.Euler(0f, Heading, 0f) * Vector3.forward * (Speed * dt);
            TorsoRelative = DriveMath.ClampTorso(AimYaw - Heading, TorsoLimit);
            AimYaw = DriveMath.Wrap180(Heading + TorsoRelative);
            Apply(dt);
        }

        void Apply(float dt)
        {
            transform.rotation = Quaternion.Euler(0f, Heading, 0f);
            if (ObjTorso != null) ObjTorso.localRotation = Quaternion.Euler(0f, TorsoRelative, 0f);
            if (SpineBone != null && Actor == null)
                SpineBone.localRotation = Quaternion.AngleAxis(TorsoRelative, spineAxisInParent) * spineLocal0;
            if (Actor != null)
            {
                // Walk (bool) and WalkSpeed (float, the walk state's speed multiplier) exist in every robot controller.
                bool moving = Speed > 0.1f * SpeedScale;
                Actor.SetLocomotion(moving, moving ? Mathf.Lerp(0.8f, 1.4f, Mathf.Clamp01(Speed / (MaxSpeed * SpeedScale))) : 1f);
                return;
            }
            // No walk clip exists in the FBX: a small footfall bob gives the slide some weight.
            phase += Speed * dt * 0.9f;
            float bob = Mathf.Abs(Mathf.Sin(phase)) * 0.12f * (Speed / MaxSpeed);
            if (ObjVisual != null) ObjVisual.localPosition = new Vector3(0f, bob, 0f);
            if (FbxVisual != null) FbxVisual.localPosition = new Vector3(0f, bob, 0f);
        }

        // Jump and gravity on the flat floor, scaled by the unit's height.
        public void StepVertical(bool jump, float dt)
        {
            float s = DriveTuning.Scale(Height);
            if (jump) Body.Jump(DriveTuning.JumpVelocity * s);
            Body.Step(dt, DriveTuning.Gravity * s);
            var p = transform.position; p.y = Body.Y; transform.position = p;
        }

        // Third-person scheme (the package's ThirdPerson.cs): the intent's direction is already camera relative;
        // the body turns toward it and moves at MoveSpeed, plus RunBonus while sprinting, scaled by height.
        public void DriveThirdPerson(DriveIntent it, float dt)
        {
            float target = it.Moving ? DriveTuning.WalkSpeed(Height, it.Sprint) : 0f;
            float s = DriveTuning.Scale(Height);
            Speed = DriveMath.RampSpeed(Speed, target, 60f * s, 80f * s, dt);
            if (it.Moving)
            {
                moveDir = new Vector2(it.DirX, it.DirZ).normalized;
                Heading = DriveMath.TurnToward(Heading, Mathf.Atan2(it.DirX, it.DirZ) * Mathf.Rad2Deg, DriveTuning.RotationSpeed, dt);
            }
            var p = transform.position;
            p.x += moveDir.x * Speed * dt; p.z += moveDir.y * Speed * dt;
            transform.position = p;
            TorsoRelative = 0f; AimYaw = Heading;
            StepVertical(it.Jump, dt);
            Apply(dt);
            if (Actor != null)
                Actor.SetLocomotion(it.Moving || Speed > 0.1f * s, it.Sprint ? DriveTuning.SprintWalkSpeed : DriveTuning.RestWalkSpeed);
        }

        // After the Animator has written the pose, twist the torso bone on top of it. Never compounds: when the
        // Animator left the bone alone (a state with no Spine curve) the base is the one captured last frame.
        void LateUpdate() { if (Actor != null) ApplyAnimatedTwist(); }

        public void ApplyAnimatedTwist()
        {
            if (SpineBone == null) return;
            var cur = SpineBone.localRotation;
            var baseRot = spineHasApplied && Quaternion.Angle(cur, spineLastApplied) < 0.001f ? spineLastBase : cur;
            spineLastBase = baseRot;
            SpineBone.localRotation = Quaternion.AngleAxis(TorsoRelative, spineAxisInParent) * baseRot;
            spineLastApplied = SpineBone.localRotation;
            spineHasApplied = true;
        }
    }
}
