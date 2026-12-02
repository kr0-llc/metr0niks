using UnityEngine;
using UnityEngine.InputSystem;

namespace SailOut
{
    public enum SoMove { Ground, Air, Fly }

    // Bell-E: the FRAME mech, moving like the Breaker from Hardlight (feel numbers ported, no Hardlight code):
    // top speed 8 m/s reached in 0.4 s, harder braking, a 22 m/s dash for 0.4 s on a 1.2 s cooldown (one air dash per airtime,
    // flat), a 15 m/s jump with a heavier fall, and a jet burst on a second Space press in the air. Steered relative to the camera.
    // Speeds are real metres: the mech is 4 m tall, so Scale only sizes the model and the ground-contact numbers.
    public class SoMech : MonoBehaviour
    {
        public Animator Anim;
        public Transform View;            // the camera; moves are relative to its yaw
        public float Scale = 1f;
        public float WalkSpeed = 4.5f, RunSpeed = 8f, FlySpeed = 30f, Climb = 12f, TurnRate = 720f;
        public float AccelTime = 0.4f, BrakeMul = 1.6f, AirControl = 0.45f;
        public float JumpSpeed = 15f, Gravity = 30f, FallMul = 1.5f, JetVy = 17f, JetCooldown = 1.2f, Coyote = 0.1f, JumpBuffer = 0.12f;
        public float DashSpeed = 22f, DashTime = 0.4f, DashCooldown = 1.2f;
        public bool AlwaysRun = false;    // off: walk by default, hold Shift to run. On: run by default, Shift walks
        public bool Controlled = true;
        public bool Armed = true;         // P-1: only Bell-E carries weapons; on the other frames the weapon keys do nothing

        public SoMove Move { get; private set; }
        public bool Running { get; private set; }
        public float SpeedNow { get; private set; }
        public float DashLeft => Mathf.Max(0f, dashCd);
        public float JetLeft => Mathf.Max(0f, jetCd);
        public bool Dashing => dashT > 0f;
        public float FaceUntil;           // weapons: face the camera until this time
        public System.Action<Vector3, bool> OnDash;   // direction, in the air
        public System.Action<bool> OnJump;
        public System.Action<float> OnLand;             // downward speed at touchdown
        public System.Action<bool> OnTurn;              // a turn in place began (true: to the right)
        public Vector3 Velocity => hv + Vector3.up * vy;
        public bool Turning { get; private set; }
        // Test seam (scripted play checks drive these from the Editor; zero in play): move stick, a dash press, a jump press.
        [System.NonSerialized] public Vector2 TestMove;
        [System.NonSerialized] public bool TestDash, TestJump, TestRun;            // true for the jet burst, false for the jump
        [System.NonSerialized] public bool TestJumpHeld;                        // U-4: Space held through the rise (no short hop)

        CharacterController cc;
        SoDrive drive;
        SoChaseCam chase;
        float vy, dashT, dashCd, jetCd, coyote, jumpBuf;
        bool airDashReady = true, jetReady = true, fast;
        Vector3 hv, dashDir;
        float baseAnimSpeed = 1f;

        void Start()
        {
            cc = GetComponent<CharacterController>();
            drive = new SoDrive(Anim);
            drive.Play("Idle_1", 0f);
            if (View) chase = View.GetComponent<SoChaseCam>();
        }

        public SoDrive Drive => drive;

        // P-1: a new body takes over (SoFrames). Position, yaw and velocity live here, so they carry over; the animation picks up from the move state.
        // A null animator is a body that animates by code (the Breaker).
        public void Rebind(Animator a)
        {
            Anim = a; baseAnimSpeed = 1f; Turning = false;
            drive = new SoDrive(a);
            if (Move == SoMove.Fly) drive.Play("Fly_F_loop", 0f);
            else if (Move == SoMove.Air) drive.Play("Jump_Idle_Fall_loop", 0f);
            else drive.Play("Idle_1", 0f);
        }
        public bool Standing => Move == SoMove.Ground && hv.sqrMagnitude < 0.5f && !drive.Busy;

        [Unity.Pipeline.MethodReload.MethodReload] public void Update()
        {
            if (drive == null || cc == null) return;   // not started yet
            float dt = Time.deltaTime;
            drive.Tick(dt);
            dashCd -= dt; jetCd -= dt;
            if (Anim) Anim.speed = chase && chase.Holding ? 0f : baseAnimSpeed;
            var k = Keyboard.current;
            var m = Mouse.current;
            Vector2 input = Vector2.zero;
            bool jump = false, fly = false, up = false, down = false, melee = false, run = false, dash = false;
            if (Controlled && k != null)
            {
                input = new Vector2((k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0), (k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0));
                run = k.leftShiftKey.isPressed;
                jump = k.spaceKey.wasPressedThisFrame;
                up = k.spaceKey.isPressed; down = k.leftCtrlKey.isPressed;
                fly = k.fKey.wasPressedThisFrame;
                dash = k.qKey.wasPressedThisFrame || (Move != SoMove.Fly && k.leftCtrlKey.wasPressedThisFrame)
                    || (Move == SoMove.Air && k.leftShiftKey.wasPressedThisFrame);   // Shift pressed while airborne: the air dash
                melee = Armed && k.vKey.wasPressedThisFrame;   // the left mouse button is Bell-E's saw gun now
            }
            run |= Controlled && TestRun;
            Running = run;
            fast = AlwaysRun ? !run : run;
            if (Controlled) { input += TestMove; if (input.sqrMagnitude > 1f) input.Normalize(); jump |= TestJump; dash |= TestDash && Move != SoMove.Fly; TestJump = TestDash = false; }
            if (jump) jumpBuf = JumpBuffer; else jumpBuf -= dt;
            if (chase) chase.Lean = Mathf.Clamp(-Vector3.Dot(hv, View.right) * 0.3f, -3.5f, 3.5f);
            float yaw = View ? View.eulerAngles.y : transform.eulerAngles.y;
            var look = Quaternion.Euler(0f, yaw, 0f);
            var wish = look * new Vector3(input.x, 0f, input.y);
            if (wish.sqrMagnitude > 1f) wish.Normalize();
            if (Time.time < FaceUntil && Move != SoMove.Fly) Turn(look, dt);

            if (dash && Move != SoMove.Fly) TryDash(input, wish, look);
            switch (Move)
            {
                case SoMove.Ground: Ground(dt, input, wish, look, fly, melee); break;
                case SoMove.Air: Air(dt, input, wish, look, fly, jump); break;
                case SoMove.Fly: Fly(dt, input, wish, look, up, down, fly); break;
            }
        }

        void TryDash(Vector2 input, Vector3 wish, Quaternion look)
        {
            bool air = Move == SoMove.Air;
            if (dashCd > 0f || dashT > 0f || (air && !airDashReady)) return;
            // Toward the stick; with none, the way the camera faces (a forward burst).
            dashDir = wish.sqrMagnitude > 0.01f ? wish.normalized : look * Vector3.forward;
            dashT = DashTime; dashCd = DashCooldown;
            if (air) { airDashReady = false; vy = 0f; }
            string dir = input.sqrMagnitude < 0.01f || input.y > 0.3f ? "F" : input.y < -0.3f ? "B" : input.x > 0 ? "R" : "L";
            // The pack's own clips: slide forward and back, a dodge to either side; in the air a flying dodge to the side, flight forward.
            string clip = air ? (dir == "L" || dir == "R" ? "Fly_Dodge_" + dir : "Fly_F") : (dir == "L" || dir == "R" ? "Dodge_1_" + dir : "Slide_" + dir);
            drive.Cancel(); drive.Snap(clip, 0.06f);
            baseAnimSpeed = clip.StartsWith("Dodge") ? 2.4f : clip.StartsWith("Fly_Dodge") ? 3.2f : 1f;
            Turning = false;
            Turn(look, 1f);
            OnDash?.Invoke(dashDir, air);
            if (chase) { chase.Fov(14f, 0.35f); chase.Shake(0.25f, 0.2f); chase.Punch(-1.5f, 0f); }
        }

        void Ground(float dt, Vector2 input, Vector3 wish, Quaternion look, bool fly, bool melee)
        {
            if (fly) { EnterFly(); return; }
            bool grounded = cc.isGrounded;
            if (grounded) { coyote = Coyote; airDashReady = true; jetReady = true; }
            else coyote -= dt;
            if (!grounded && coyote <= 0f && dashT <= 0f) { Move = SoMove.Air; drive.Chain("Jump_Idle_Fall_Start", 1.2f, "Jump_Idle_Fall_loop"); return; }
            if (jumpBuf > 0f && dashT <= 0f) { Jump(dt); return; }
            if (melee && !drive.Busy) drive.Once("Melee_1", "Idle_1");
            if (drive.Interruptible && (input.sqrMagnitude > 0.01f || dashT > 0f)) drive.Cancel();
            if (input.sqrMagnitude > 0.01f && Turning) { Turning = false; drive.Cancel(); }
            bool moving = input.sqrMagnitude > 0.01f && !drive.Busy;
            float top = (fast ? RunSpeed : WalkSpeed) * SoOverdrive.Speed;
            if (dashT > 0f)
            {
                dashT -= dt;
                hv = dashDir * DashSpeed;
                if (dashT <= 0f)
                {
                    // Out of the dash: back to top speed at once, and back into the stride.
                    if (hv.magnitude > top) hv = hv.normalized * top;
                    drive.Cancel();
                    if (input.sqrMagnitude > 0.01f) drive.Snap(Gait(input), 0.12f); else drive.Play("Idle_1", 0.2f);
                }
            }
            else if (moving)
            {
                Turn(look, dt);
                string dir = input.y > 0.3f ? "F" : input.y < -0.3f ? "B" : input.x > 0 ? "R" : "L";
                if (dir == "B") top = WalkSpeed * 1.5f;
                drive.Go(Gait(input), "Idle_1");
                hv = Vector3.MoveTowards(hv, wish.normalized * top * Mathf.Min(1f, wish.magnitude + 0.001f), top / AccelTime * dt);
                // Stride speed follows the ground speed so the feet do not skate.
                baseAnimSpeed = Mathf.Clamp(hv.magnitude / (fast ? 5.5f : 1.3f), 0.8f, fast ? 1.5f : 1.8f);
            }
            else
            {
                hv = Vector3.MoveTowards(hv, Vector3.zero, RunSpeed / AccelTime * BrakeMul * dt);
                baseAnimSpeed = 1f;
                TurnInPlace(look, dt);
            }
            vy = -2f;
            SpeedNow = hv.magnitude;
            cc.Move((hv + Vector3.up * vy) * dt);
        }

        // Standing still with the camera well off the body's heading: the pack's turn-in-place clips (Start, loop, End) while the body swings round.
        void TurnInPlace(Quaternion look, float dt)
        {
            float diff = Mathf.DeltaAngle(transform.eulerAngles.y, look.eulerAngles.y);
            if (!Turning && Mathf.Abs(diff) > 65f && !drive.Busy)
            {
                Turning = true; OnTurn?.Invoke(diff > 0f);
                drive.Go(diff > 0f ? "Idle_rot_R" : "Idle_rot_L", "Idle_1");
            }
            if (Turning)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, look, 200f * dt);
                if (Mathf.Abs(Mathf.DeltaAngle(transform.eulerAngles.y, look.eulerAngles.y)) < 6f) { Turning = false; drive.Go(null, "Idle_1"); }
            }
            else if (!drive.Busy || drive.Interruptible) drive.Go(null, "Idle_1");
        }

        string Gait(Vector2 input)
        {
            string dir = input.y > 0.3f ? "F" : input.y < -0.3f ? "B" : input.x > 0 ? "R" : "L";
            return dir == "F" ? (fast ? "Idle_Run_F" : "Walk_F")
                 : dir == "B" ? "Walk_B"
                 : (fast ? "Idle_Run_" : "Idle_Walk_") + dir;
        }

        void Jump(float dt)
        {
            jumpBuf = 0f; coyote = 0f;
            vy = JumpSpeed; Move = SoMove.Air;
            drive.Cancel(); drive.Chain("Jump_Idle_Fall_Start", 0.8f, "Jump_Idle_Fall_loop");
            baseAnimSpeed = 1.8f; Turning = false;
            OnJump?.Invoke(false);
            if (chase) chase.Punch(1.2f, 0f);
            cc.Move((hv + Vector3.up * vy) * dt);
        }

        void Air(float dt, Vector2 input, Vector3 wish, Quaternion look, bool fly, bool jump)
        {
            if (fly) { EnterFly(); return; }
            if (dashT <= 0f) baseAnimSpeed = Mathf.MoveTowards(baseAnimSpeed, 1f, 3f * dt);
            if (dashT > 0f)
            {
                dashT -= dt;
                hv = dashDir * DashSpeed; vy = 0f;       // an air dash is flat: no height gained or lost
                if (dashT <= 0f) { if (hv.magnitude > RunSpeed) hv = hv.normalized * RunSpeed; drive.Cancel(); drive.Play("Jump_Idle_Fall_loop", 0.2f); }
            }
            else
            {
                // Air control is a fraction of the ground's; a dash's speed bleeds off toward top speed.
                float top = fast ? RunSpeed : WalkSpeed;
                if (hv.magnitude > RunSpeed) hv = Vector3.MoveTowards(hv, hv.normalized * RunSpeed, 25f * dt);
                hv = Vector3.MoveTowards(hv, wish * top * 1.0f, top / AccelTime * AirControl * dt);
                // Short hop: releasing Space cuts the rise (the key is read by Update; jumpBuf only fires the jump).
                bool held = (Keyboard.current != null && Keyboard.current.spaceKey.isPressed && !SoInput.Blocked) || TestJumpHeld;
                float g = Gravity * (vy < 0f ? FallMul : (held ? 1f : 1.8f));
                vy -= g * dt;
                if (jump && jetReady && jetCd <= 0f)
                {
                    // Jet: the Breaker's second push, once per airtime.
                    vy = JetVy; jetReady = false; jetCd = JetCooldown;
                    drive.Chain("Jump_Idle_Fall_Start", 0.6f, "Jump_Idle_Fall_loop");
                    OnJump?.Invoke(true);
                    if (chase) { chase.Punch(1.8f, 0f); chase.Shake(0.2f, 0.18f); }
                }
            }
            var flags = cc.Move((hv + Vector3.up * vy) * dt);
            SpeedNow = hv.magnitude;
            if ((flags & CollisionFlags.Above) != 0 && vy > 0f) vy = 0f;
            if ((flags & CollisionFlags.Below) != 0 && vy <= 0f)
            {
                float impact = Mathf.Max(0f, -vy);
                Move = SoMove.Ground; vy = 0f; dashT = 0f; baseAnimSpeed = 1.4f;
                drive.Once("Jump_Idle_Fall_End", "Idle_1", 0.1f, true);
                OnLand?.Invoke(impact);
            }
        }

        void EnterFly()
        {
            Move = SoMove.Fly; vy = 0f; hv = Vector3.zero; dashT = 0f; baseAnimSpeed = 1f;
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
            vy = 0f; hv = Vector3.zero; dashT = 0f;
            if (fly) EnterFly();
            else { Move = SoMove.Ground; drive.Go(null, null); drive.Play("Idle_1", 0f); }
        }

        void Turn(Quaternion look, float dt)
        {
            transform.rotation = Quaternion.RotateTowards(transform.rotation, look, TurnRate * dt);
        }
    }
}
