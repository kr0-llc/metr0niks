using System;

namespace Voxel2
{
    public enum DriveScheme { ThirdPerson, TwinStick }
    public enum ActionState { Free, Locked, Dead }

    // Every number that tunes the drive feel, in one place. Speeds come from the package's ThirdPerson.cs
    // (MoveSpeed 4, runSpeed 8, rotationSpeed 10, JumpHeight 5 used as a jump velocity, WalkSpeed 1.5 sprinting)
    // and FollowPlayer.cs (mouse 3, pitch -45..89, damping 10). Those suit a 1.8 m character, so speeds,
    // jump velocity and gravity scale with the unit's height.
    public static class DriveTuning
    {
        public const float MoveSpeed = 4f, RunBonus = 8f, RotationSpeed = 10f;
        public const float JumpVelocity = 5f, Gravity = 9.81f;          // apex 1.27 m at scale 1
        public const float SprintWalkSpeed = 1.5f, RestWalkSpeed = 1f;
        public const float HeightRef = 1.8f, MinScale = 0.6f, MaxScale = 2f;
        public const float MouseDegPerPixel = 0.15f, PitchMin = -45f, PitchMax = 89f, OrbitDamping = 10f, DefaultPitch = 20f;

        public static float Scale(float height)
        {
            if (float.IsNaN(height) || height <= 0f) return 1f;
            float s = height / HeightRef;
            return s < MinScale ? MinScale : (s > MaxScale ? MaxScale : s);
        }
        public static float WalkSpeed(float height, bool sprint) { return (MoveSpeed + (sprint ? RunBonus : 0f)) * Scale(height); }
        public static float JumpApex(float height) { float s = Scale(height); float v = JumpVelocity * s; return v * v / (2f * Gravity * s); }
    }

    public struct DriveInput
    {
        public float MoveX, MoveY, CamYaw;
        public bool Sprint, JumpPressed, AttackPressed, ResetPressed, EscPressed;
        public int ClipKey;   // 1..9, 0 = none
    }

    public struct DriveIntent
    {
        public float DirX, DirZ;
        public bool Moving, Sprint, Jump, Attack, Reset, ReleaseCursor;
        public int ClipIndex;   // index into the unit's clip list, -1 = none
    }

    public static class DriveMapper
    {
        // clipOrder maps number keys to clip indexes (ClipLayout.Order). Dead units only answer to Reset.
        public static DriveIntent Map(DriveInput i, bool grounded, ActionState state, int[] clipOrder)
        {
            var it = new DriveIntent { ClipIndex = -1, Reset = i.ResetPressed, ReleaseCursor = i.EscPressed };
            if (state == ActionState.Dead) return it;
            if (i.ClipKey >= 1 && clipOrder != null && i.ClipKey <= clipOrder.Length) it.ClipIndex = clipOrder[i.ClipKey - 1];
            if (state == ActionState.Locked) return it;
            DriveMath.CameraRelative(i.CamYaw, i.MoveX, i.MoveY, out it.DirX, out it.DirZ);
            it.Moving = it.DirX != 0f || it.DirZ != 0f;
            it.Sprint = i.Sprint && it.Moving;
            it.Jump = i.JumpPressed && grounded;
            it.Attack = i.AttackPressed;
            return it;
        }

        // Esc toggles the cursor lock; everything else leaves it.
        public static bool NextCursorLocked(bool locked, DriveIntent it) { return it.ReleaseCursor ? !locked : locked; }
    }

    // Vertical motion on a flat floor: no Rigidbody, no collider. Y is height above the floor.
    public struct JumpBody
    {
        public float Y, Vy;
        public bool Grounded { get { return Y <= 0f && Vy <= 0f; } }
        public bool Jump(float velocity) { if (!Grounded) return false; Vy = velocity; return true; }
        public void Step(float dt, float gravity)
        {
            if (Grounded || dt <= 0f) return;
            Vy -= gravity * dt; Y += Vy * dt;
            if (Y <= 0f) { Y = 0f; Vy = 0f; }
        }
    }

    // One animation played over the locomotion. Death holds its last frame until Reset.
    public class OneShot
    {
        public bool Active, Dead, Locks;
        public int Clip = -1;
        public float Time, Length;

        public void Start(int clip, float length, bool locks, bool dead)
        {
            Active = true; Clip = clip; Length = Math.Max(length, 0.01f); Time = 0f; Locks = locks || dead; Dead = dead;
        }
        public bool Held { get { return Active && Dead && Time >= Length; } }
        public ActionState State { get { return !Active ? ActionState.Free : (Dead ? ActionState.Dead : (Locks ? ActionState.Locked : ActionState.Free)); } }
        public void Tick(float dt)
        {
            if (!Active || Held || dt <= 0f) return;
            Time += dt;
            if (Time >= Length) { Time = Length; if (!Dead) Active = false; }
        }
        public void Reset() { Active = Dead = Locks = false; Clip = -1; Time = Length = 0f; }
    }

    public static class ClipLayout
    {
        static readonly string[] Canonical = { "Idle", "Walk", "Run", "Attack", "Hit", "Death", "Jump" };

        // Number keys 1..9 -> clip indexes: the canonical clips the unit has, in that order, then any others by name.
        public static int[] Order(string[] names)
        {
            var list = new System.Collections.Generic.List<int>();
            if (names == null) return list.ToArray();
            foreach (var c in Canonical) { int i = Array.IndexOf(names, c); if (i >= 0) list.Add(i); }
            var rest = new System.Collections.Generic.List<int>();
            for (int i = 0; i < names.Length; i++) if (!list.Contains(i)) rest.Add(i);
            rest.Sort((a, b) => string.CompareOrdinal(names[a], names[b]));
            list.AddRange(rest);
            if (list.Count > 9) list.RemoveRange(9, list.Count - 9);
            return list.ToArray();
        }
        public static int Find(string[] names, string clip) { return names == null ? -1 : Array.IndexOf(names, clip); }
    }

    public static class ControlsHelp
    {
        public static string[] ViewerLines(bool deluxeShown)
        {
            return new[]
            {
                "RMB orbit, wheel zoom, F reframe, [ ] previous or next, R next robot, C city street",
                "Tab drives the focused robot (a character plinth goes to the nearest robot)",
                deluxeShown ? "D hide the Deluxe mech; M swaps its OBJ and FBX builds" : "D show Deluxe mech (no animations)",
                "X part catalogue by itself (turntable); with a robot focused: pick a module, Place (P), Swap, Restore, nudge, Backspace removes the last part",
                "Changing robot resets its parts; Tab drive and Esc keep them until you change robot",
                "H this panel",
            };
        }

        public static string[] Lines(DriveScheme scheme, bool hasActor, bool hasJumpClip)
        {
            var l = new System.Collections.Generic.List<string>();
            if (scheme == DriveScheme.ThirdPerson)
            {
                l.Add("WASD move (camera relative), mouse orbit, Shift sprint");
                l.Add(hasActor && hasJumpClip ? "Space jump (plays the Jump clip)" : "Space jump (moves the body; this unit has no Jump clip)");
            }
            else
            {
                l.Add("WASD legs, mouse X torso twist, Shift sprint");
                l.Add(hasActor && hasJumpClip ? "Space jump (plays the Jump clip)" : "Space jump (moves the body; this unit has no Jump clip)");
            }
            if (hasActor) { l.Add("Left mouse or F attack (pauses movement for the clip)"); l.Add("1-9 play a clip once, R respawn after Death"); }
            else l.Add("This unit has no animation clips");
            l.Add("T switch scheme (torso twist needs a Spine bone), Esc release or grab the cursor, H this panel, Tab back to the viewer");
            return l.ToArray();
        }
    }
}
