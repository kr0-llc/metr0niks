using UnityEngine;
using UnityEngine.InputSystem;

namespace SailOut
{
    public enum SoMove { Ground, Air, Fly }

    // Drives one FRAME mech: walk, run, strafe, jump, fly and a melee swing, steered relative to the camera.
    // Walk and run speeds are the clips' own (Root travel over clip length, from FrameMech), scaled with the mech.
    public class SoMech : MonoBehaviour
    {
        public Animator Anim;
        public Transform View;            // the camera; moves are relative to its yaw
        public float Scale = 1f;
        public float WalkSpeed = 2.7f, RunSpeed = 12.6f, FlySpeed = 30f, Climb = 12f, JumpSpeed = 22f, Gravity = 30f, TurnRate = 360f;
        public bool Controlled = true;

        public SoMove Move { get; private set; }
        public bool Running { get; private set; }
        public float SpeedNow { get; private set; }

        CharacterController cc;
        SoDrive drive;
        float vy, speed;

        void Start()
        {
            cc = GetComponent<CharacterController>();
            drive = new SoDrive(Anim);
            drive.Play("Idle_1", 0f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            drive.Tick(dt);
            var k = Keyboard.current;
            var m = Mouse.current;
            Vector2 input = Vector2.zero;
            bool jump = false, fly = false, up = false, down = false, melee = false, run = false;
            if (Controlled && k != null)
            {
                input = new Vector2((k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0), (k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0));
                run = k.leftShiftKey.isPressed;
                jump = k.spaceKey.wasPressedThisFrame;
                up = k.spaceKey.isPressed; down = k.leftCtrlKey.isPressed;
                fly = k.fKey.wasPressedThisFrame;
                melee = m != null && m.leftButton.wasPressedThisFrame && Cursor.lockState == CursorLockMode.Locked;
            }
            Running = run;
            float yaw = View ? View.eulerAngles.y : transform.eulerAngles.y;
            var look = Quaternion.Euler(0f, yaw, 0f);
            var wish = look * new Vector3(input.x, 0f, input.y);
            if (wish.sqrMagnitude > 1f) wish.Normalize();

            switch (Move)
            {
                case SoMove.Ground: Ground(dt, input, wish, look, jump, fly, melee); break;
                case SoMove.Air: Air(dt, wish, fly); break;
                case SoMove.Fly: Fly(dt, input, wish, look, up, down, fly); break;
            }
        }

        void Ground(float dt, Vector2 input, Vector3 wish, Quaternion look, bool jump, bool fly, bool melee)
        {
            if (fly) { EnterFly(); return; }
            if (!cc.isGrounded) { Move = SoMove.Air; drive.Once("Jump_Idle_Fall_Start", "Jump_Idle_Fall_loop"); return; }
            if (jump) { vy = JumpSpeed * Mathf.Sqrt(Scale); Move = SoMove.Air; drive.Once("Jump_Idle_Fall_Start", "Jump_Idle_Fall_loop"); cc.Move(Vector3.up * vy * dt); return; }
            if (melee && !drive.Busy) { drive.Once("Melee_1", "Idle_1"); }
            bool moving = input.sqrMagnitude > 0.01f && !drive.Busy;
            if (moving)
            {
                // Face the camera's heading; sideways keys strafe, S backs up.
                Turn(look, dt);
                string dir = input.y > 0.3f ? "F" : input.y < -0.3f ? "B" : input.x > 0 ? "R" : "L";
                string gait = dir == "F" ? (Running ? "Idle_Run_F" : "Walk_F")
                            : dir == "B" ? "Walk_B"
                            : (Running ? "Idle_Run_" : "Idle_Walk_") + dir;
                drive.Go(gait, "Idle_1");
                float target = (Running && dir != "B" ? RunSpeed : WalkSpeed) * Scale;
                speed = Mathf.MoveTowards(speed, target, 40f * Scale * dt);
            }
            else
            {
                if (!drive.Busy) drive.Go(null, "Idle_1");
                speed = Mathf.MoveTowards(speed, 0f, 40f * Scale * dt);
            }
            vy = -2f;
            var v = (moving ? wish.normalized : transform.forward * 0f) * speed;
            if (!moving && speed > 0f) v = lastDir * speed;
            if (moving) lastDir = wish.normalized;
            SpeedNow = speed;
            cc.Move((v + Vector3.up * vy) * dt);
        }
        Vector3 lastDir;

        void Air(float dt, Vector3 wish, bool fly)
        {
            if (fly) { EnterFly(); return; }
            vy -= Gravity * Scale * dt;
            var v = wish * WalkSpeed * 2f * Scale + Vector3.up * vy;
            var flags = cc.Move(v * dt);
            SpeedNow = new Vector3(v.x, 0, v.z).magnitude;
            if ((flags & CollisionFlags.Below) != 0 && vy < 0f)
            {
                Move = SoMove.Ground; vy = 0f; speed = 0f;
                drive.Once("Jump_Idle_Fall_End", "Idle_1");
            }
        }

        void EnterFly()
        {
            Move = SoMove.Fly; vy = 0f;
            drive.Go(null, null);
            drive.Play("Fly_F_loop", 0.3f);
        }

        void Fly(float dt, Vector2 input, Vector3 wish, Quaternion look, bool up, bool down, bool fly)
        {
            if (fly) { Move = SoMove.Air; vy = 0f; drive.Once("Jump_Idle_Fall_Start", "Jump_Idle_Fall_loop"); return; }
            Turn(look, dt);
            float lift = (up ? 1 : 0) - (down ? 1 : 0);
            string gait = lift > 0 ? "Fly_F_up" : lift < 0 ? "Fly_F_down" : input.x > 0.3f && input.y < 0.3f ? "Fly_R" : input.x < -0.3f && input.y < 0.3f ? "Fly_L" : "Fly_F";
            drive.Go(gait, "Fly_F_loop");
            var v = wish * FlySpeed * (Running ? 2f : 1f) + Vector3.up * lift * Climb;   // flight keeps full speed at any mech size: no feet to match
            SpeedNow = v.magnitude;
            var flags = cc.Move(v * dt);
            if ((flags & CollisionFlags.Below) != 0 && lift <= 0f && input.sqrMagnitude < 0.01f)
            {
                Move = SoMove.Ground; drive.Go(null, null); drive.Play("Idle_1", 0.4f);
            }
        }

        // Puts the mech somewhere new: on its feet, or hovering when there is no ground under it.
        public void Warp(Vector3 at, float yaw, bool fly)
        {
            if (!cc) cc = GetComponent<CharacterController>();
            if (drive == null) drive = new SoDrive(Anim);
            cc.enabled = false;
            transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            cc.enabled = true;
            vy = 0f; speed = 0f;
            if (fly) EnterFly();
            else { Move = SoMove.Ground; drive.Go(null, null); drive.Play("Idle_1", 0f); }
        }

        void Turn(Quaternion look, float dt)
        {
            transform.rotation = Quaternion.RotateTowards(transform.rotation, look, TurnRate * dt);
        }
    }
}
