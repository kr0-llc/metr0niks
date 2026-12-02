using UnityEngine;
using UnityEngine.InputSystem;

namespace FrameMech
{
    public enum FmMode { Off, Ground, Slide, Air, Fly, Arty, Locked }

    // The control scheme of the pack's FRAME_Readme_EN.pdf: walk or run, slide, flight, combat, shoulder cannon. No rules live here.
    [RequireComponent(typeof(CharacterController))]
    public class FmPilot : MonoBehaviour
    {
        public GameObject[] Variants;
        public RuntimeAnimatorController Controller;
        public Avatar Rig;
        public FmCamera View;
        public FmLooks Looks;
        public FmGuns Guns;
        // Walk, run, slide and dodge are the speeds baked into the clips (Root travel over clip length).
        public float WalkSpeed = 2.7f, RunSpeed = 12.6f, SlideSpeed = 30f, DodgeSpeed = 20f, Accel = 45f;
        public float FlySpeed = 45f, Climb = 16f, Strafe = 22f, FlyAccel = 60f;
        public float Rise = 8f, Fall = 11f, Gravity = 30f, TurnRate = 5f, Ceiling = 120f, Bound = 390f;

        public FmDrive Drive { get; private set; }
        public FmMode Mode { get; private set; } = FmMode.Off;
        public bool Running { get; private set; }
        public bool Browsing;
        public int VariantIndex { get; private set; }
        public string VariantName => Variants[VariantIndex].name;
        public bool CanFire => Mode == FmMode.Ground || Mode == FmMode.Slide || Mode == FmMode.Air;

        const float Dead = 0.38f;   // sin 22.5: a key turned by a fixed view still reads as one of eight headings

        CharacterController cc;
        GameObject body;
        FmMode after;
        float lockT, dodgeT, spaceHeld, vy, lastYaw, yawRate, speed;
        Vector3 dodge, start, flyVel;
        bool dodgeTwo, meleeTwo, reloading, turning;
        System.Action done;

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            Drive = new FmDrive(Controller);
            start = transform.position;
        }

        void Start() { SetVariant(0); }

        public void SetVariant(int i)
        {
            VariantIndex = (i + Variants.Length) % Variants.Length;
            if (body != null) Destroy(body);
            body = Instantiate(Variants[VariantIndex], transform);
            body.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            Drive.Anim = FmRig.Wire(body, Controller, Rig);
            Drive.Clear();
            Looks.Dress(body, true);
            Guns.Bind(body, Drive.Anim);
            if (Mode == FmMode.Off) Drive.Hold("Open");
            else { Mode = FmMode.Ground; Drive.Play("Idle_1"); }
        }

        void Update()
        {
            var k = Keyboard.current;
            if (k == null || Drive.Anim == null) return;
            float dt = Time.deltaTime;
            Drive.Tick(dt);
            if (Browsing) return;
            if (k.gKey.wasPressedThisFrame) SetVariant(VariantIndex + 1);
            var at = transform.position;
            if (at.y < -30f) Teleport(start);
            else if (Mathf.Abs(at.x) > Bound || Mathf.Abs(at.z) > Bound)
                Teleport(new Vector3(Mathf.Clamp(at.x, -Bound, Bound), at.y, Mathf.Clamp(at.z, -Bound, Bound)));

            yawRate = Mathf.Lerp(yawRate, Mathf.DeltaAngle(lastYaw, View.Yaw) / Mathf.Max(dt, 0.001f), 1f - Mathf.Exp(-12f * dt));
            lastYaw = View.Yaw;
            var input = View.Steer(new Vector2((k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0), (k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0)), View.Yaw);
            if (k.spaceKey.wasPressedThisFrame) spaceHeld = 0f;
            spaceHeld = k.spaceKey.isPressed ? spaceHeld + dt : 0f;
            if (View.Swinging && (Mode == FmMode.Ground || Mode == FmMode.Slide))
            {
                // the camera is still swinging round behind the mech: hold still until it is there
                Push(Vector3.zero, dt);
                return;
            }

            switch (Mode)
            {
                case FmMode.Off: if (k.fKey.wasPressedThisFrame) PowerUp(); break;
                case FmMode.Locked: Locked(dt); break;
                case FmMode.Ground: Ground(k, input, dt); break;
                case FmMode.Slide: Slide(k, input, dt); break;
                case FmMode.Air: Air(input, dt); break;
                case FmMode.Fly: Fly(k, input, dt); break;
                case FmMode.Arty: Arty(k, dt); break;
            }
        }

        void Lock(string clip, string then, FmMode next, System.Action onDone = null)
        {
            Drive.Once(clip, 0.15f, then);
            lockT = Drive.Lengths[clip]; after = next; Mode = FmMode.Locked; dodge = Vector3.zero; done = onDone; speed = 0f;
        }

        void Locked(float dt)
        {
            lockT -= dt;
            Push(dodge, dt);
            if (lockT > 0f) return;
            Mode = after; dodge = Vector3.zero;
            var d = done; done = null;
            d?.Invoke();
        }

        // The camera waits for the cockpit to close, then swings round behind the mech.
        void PowerUp() { Lock("Close", "Idle_1", FmMode.Ground, () => View.Follow(transform.eulerAngles.y)); }

        void PowerDown() { Lock("Open", null, FmMode.Off, () => View.Stage(transform.eulerAngles.y, true)); }

        void Ground(Keyboard k, Vector2 input, float dt)
        {
            if (k.cKey.wasPressedThisFrame) Running = !Running;
            if (k.fKey.wasPressedThisFrame && !Guns.Combat) { PowerDown(); return; }
            if (k.tabKey.wasPressedThisFrame) { EnterFly(); return; }
            if (k.eKey.wasPressedThisFrame && Guns.Armed) { EnterArty(); return; }
            if (k.vKey.wasPressedThisFrame)
            {
                meleeTwo = !meleeTwo;
                Guns.Melee();
                Lock(meleeTwo ? "Melee_1" : "Melee_2", "Idle_1", FmMode.Ground);
                return;
            }
            if (spaceHeld > 0.25f) { EnterAir(); return; }
            if (TryDodge(k, input)) return;

            var dir = Dir(input);
            bool moving = dir.sqrMagnitude > 0.01f;
            if (k.leftShiftKey.isPressed)
            {
                // Shift: boots on. Standing still plays the pack's lift-off clip first.
                if (moving) { Mode = FmMode.Slide; return; }
                else if (k.leftShiftKey.wasPressedThisFrame) { Lock(Guns.Combat ? "Idle_1_to_slide_T" : "Idle_1_to_slide", "Slide_Idle_1", FmMode.Slide); return; }
            }
            if (Guns.Combat)
            {
                Face(View.Yaw, dt);
                Push(dir * Ramp(Running && input.y >= 0f ? RunSpeed : WalkSpeed, dir, dt), dt);
                Drive.Go(moving ? CombatGait(input) : Turn("Idle_rot_L_T", "Idle_rot_R_T"), null);
                return;
            }
            if (moving) Face(Quaternion.LookRotation(dir).eulerAngles.y, dt);
            Push(dir * Ramp(Running ? RunSpeed : WalkSpeed, dir, dt), dt);
            Drive.Go(moving ? (Running ? "Idle_Run_F" : "Walk_F") : null, "Idle_1");
            if (!moving) Drive.Settle("Idle_1");
        }

        // A turn clip only for a real swing of the view, and it holds until the swing is over: small aim moves must not restart it.
        string Turn(string left, string right)
        {
            float rate = Mathf.Abs(yawRate);
            turning = turning ? rate > 25f : rate > 90f;
            return turning ? (yawRate < 0f ? left : right) : null;
        }

        // Slide is held on Shift. Letting go while moving drops straight back to walk or run (the speed eases down); letting go
        // standing still plays the pack's land clip.
        void Slide(Keyboard k, Vector2 input, float dt)
        {
            if (k.tabKey.wasPressedThisFrame) { EnterFly(); return; }
            if (k.eKey.wasPressedThisFrame && Guns.Armed) { EnterArty(); return; }
            if (TryDodge(k, input)) return;
            var dir = Dir(input);
            bool moving = dir.sqrMagnitude > 0.01f;
            if (!k.leftShiftKey.isPressed)
            {
                if (moving || speed > WalkSpeed * 3f) { Mode = FmMode.Ground; Drive.Go(null, null); return; }
                Lock("Slide_to_Idle_1", "Idle_1", FmMode.Ground);
                return;
            }
            if (spaceHeld > 0.25f) { EnterAir(); return; }
            Face(View.Yaw, dt);
            Push(dir * Ramp(SlideSpeed, dir, dt), dt);
            Drive.Go(moving ? SlideGait(input) : Turn("Slide_rot_L", "Slide_rot_R"), "Slide_Idle_1");
            if (!moving) Drive.Settle("Slide_Idle_1");
        }

        void EnterAir()
        {
            Mode = FmMode.Air;
            Drive.Once("Jump_Idle_Fall_Start", 0.2f, "Jump_Idle_Fall_loop");
        }

        void Air(Vector2 input, float dt)
        {
            vy = spaceHeld > 0f && transform.position.y < Ceiling ? Rise : -Fall;
            Face(View.Yaw, dt);
            cc.Move((Dir(input) * SlideSpeed * 0.6f + Vector3.up * vy) * dt);
            if (vy < 0f && cc.isGrounded) Lock("Jump_Idle_Fall_End", "Idle_1", FmMode.Ground);
        }

        void EnterFly()
        {
            Mode = FmMode.Fly;
            Guns.Stand();
            Drive.Once("Jump_Idle_Fall_Start", 0.2f, "Jump_Idle_Fall_loop");
            cc.Move(Vector3.up * 1.5f);
            dodgeT = 0f; flyVel = Vector3.up * Climb;
        }

        // Hovers until told otherwise. The readme's flight never stops moving, which ran off the range in seconds.
        void Fly(Keyboard k, Vector2 input, float dt)
        {
            if (k.tabKey.wasPressedThisFrame)
            {
                Drive.Once("Jump_Idle_Fall_loop", 0.4f);
                Mode = FmMode.Air;
                return;
            }
            Face(View.Yaw, dt);
            float lift = (k.spaceKey.isPressed ? 1 : 0) - (k.leftCtrlKey.isPressed ? 1 : 0);
            var look = Quaternion.Euler(View.FlyPitch, View.Yaw, 0f);
            var steer = View.Fixed ? Dir(input) * FlySpeed : look * Vector3.forward * (input.y * FlySpeed) + look * Vector3.right * (input.x * Strafe);
            var want = steer + Vector3.up * (lift * Climb);
            flyVel = Vector3.MoveTowards(flyVel, want, FlyAccel * dt);
            dodgeT -= dt;
            if (dodgeT > 0f) { cc.Move((flyVel + dodge) * dt); return; }
            if (k.leftShiftKey.wasPressedThisFrame && Sideways(k, input))
            {
                string clip = input.x < 0f ? "Fly_Dodge_L" : "Fly_Dodge_R";
                dodgeT = Drive.Lengths[clip] * 0.6f; dodge = (View.Fixed ? Dir(input) : look * Vector3.right * Mathf.Sign(input.x)) * (DodgeSpeed * 2f);
                Drive.Once(clip, 0.1f, "Jump_Idle_Fall_loop");
            }
            cc.Move(flyVel * dt);
            string gait = lift > 0f ? "Fly_F_up" : lift < 0f ? "Fly_F_down" : input.x < -Dead ? "Fly_L" : input.x > Dead ? "Fly_R" : Mathf.Abs(input.y) > Dead ? "Fly_F" : null;
            Drive.Go(gait, "Jump_Idle_Fall_loop");
        }

        void EnterArty()
        {
            Mode = FmMode.Arty; reloading = false;
            Drive.Go(null, null);
        }

        void Arty(Keyboard k, float dt)
        {
            Face(View.Yaw, dt);
            Push(Vector3.zero, dt);
            lockT -= dt;
            if (reloading && lockT > 0f) return;
            reloading = false;
            if (k.eKey.wasPressedThisFrame) { Mode = FmMode.Ground; Drive.Once("Idle_1", 0.3f); return; }
            var m = Mouse.current;
            if (m != null && m.leftButton.wasPressedThisFrame && Cursor.lockState == CursorLockMode.Locked)
            {
                string shot = View.Pitch < -10f ? "Arty_Shot_U" : "Arty_Shot_F";
                Guns.Shell();
                Drive.Once(shot, 0.1f, "Arty_Reload");
                lockT = Drive.Lengths[shot] + Drive.Lengths["Arty_Reload"]; reloading = true;
                return;
            }
            Drive.Go(Turn("Arty_rot_L_T", "Arty_rot_R_T"), null);
        }

        bool TryDodge(Keyboard k, Vector2 input)
        {
            if (!Guns.Combat || !k.leftShiftKey.wasPressedThisFrame || !Sideways(k, input)) return false;
            dodgeTwo = !dodgeTwo;
            string clip = (dodgeTwo ? "Dodge_1_" : "Dodge_2_") + (input.x < 0f ? "L" : "R") + "_T";
            Lock(clip, "Slide_Idle_1", FmMode.Slide);
            dodge = (View.Fixed ? Dir(input) : Quaternion.Euler(0f, View.Yaw, 0f) * Vector3.right * Mathf.Sign(input.x)) * DodgeSpeed;
            return true;
        }

        // A dodge is Shift with A or D. In a fixed view those keys mean the screen, so the dodge goes by the screen, whatever the aim.
        bool Sideways(Keyboard k, Vector2 input) => View.Fixed ? k.aKey.isPressed != k.dKey.isPressed : Mathf.Abs(input.x) > Dead;

        static string Heading(Vector2 input, bool slide)
        {
            if (input.y > Dead) return input.x < -Dead ? "F_L45" : input.x > Dead ? "F_R45" : "F";
            if (input.y < -Dead) return input.x < -Dead ? "B_L45" : input.x > Dead ? "B_R45" : "B";
            if (slide) return input.x < 0f ? "L" : "R";
            return input.x < 0f ? "F_L90" : "F_R90";
        }

        string CombatGait(Vector2 input)
        {
            string aim = View.Pitch < -8f ? "TU" : View.Pitch > 22f ? "TD" : "T";
            return (Running && input.y >= 0f ? "Run_" : "Walk_") + Heading(input, false) + "_" + aim;
        }

        string SlideGait(Vector2 input) => "Slide_" + Heading(input, true) + (Guns.Combat ? "_T" : "");

        Vector3 Dir(Vector2 input)
        {
            var d = Quaternion.Euler(0f, View.Yaw, 0f) * new Vector3(input.x, 0f, input.y);
            return d.sqrMagnitude > 1f ? d.normalized : d;
        }

        void Face(float yaw, float dt)
        {
            float y = Mathf.LerpAngle(transform.eulerAngles.y, yaw, 1f - Mathf.Exp(-TurnRate * dt));
            transform.rotation = Quaternion.Euler(0f, y, 0f);
        }

        // The mover eases to the target speed, so a slide ends with a glide instead of a stop, and a walk does not jump to 30 m/s.
        float Ramp(float target, Vector3 dir, float dt)
        {
            speed = Mathf.MoveTowards(speed, dir.sqrMagnitude > 0.01f ? target : 0f, Accel * dt);
            return speed;
        }

        void Push(Vector3 velocity, float dt)
        {
            vy = cc.isGrounded ? -2f : vy - Gravity * dt;
            cc.Move((velocity + Vector3.up * vy) * dt);
        }

        void Teleport(Vector3 pos)
        {
            cc.enabled = false; transform.position = pos; cc.enabled = true; vy = 0f;
        }
    }
}
