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
        public float WalkSpeed = 5f, RunSpeed = 12f, SlideSpeed = 24f, FlySpeed = 42f, Climb = 16f, Strafe = 18f;
        public float Rise = 8f, Fall = 11f, Gravity = 30f, TurnRate = 5f, DodgeSpeed = 26f, Ceiling = 60f;

        public FmDrive Drive { get; private set; }
        public FmMode Mode { get; private set; } = FmMode.Off;
        public bool Running { get; private set; }
        public bool Browsing;
        public int VariantIndex { get; private set; }
        public string VariantName => Variants[VariantIndex].name;
        public bool CanFire => Mode == FmMode.Ground || Mode == FmMode.Slide || Mode == FmMode.Air;

        CharacterController cc;
        GameObject body;
        FmMode after;
        float lockT, dodgeT, lastSpace, spaceHeld, vy, lastYaw, yawRate;
        Vector3 dodge, start;
        bool dodgeTwo, meleeTwo, reloading;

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
            Looks.Dress(body);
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
            if (transform.position.y < -30f) Teleport(start);

            yawRate = Mathf.Lerp(yawRate, Mathf.DeltaAngle(lastYaw, View.Yaw) / Mathf.Max(dt, 0.001f), 1f - Mathf.Exp(-12f * dt));
            lastYaw = View.Yaw;
            var input = new Vector2((k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0), (k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0));
            bool tap = false;
            if (k.spaceKey.wasPressedThisFrame) { tap = Time.time - lastSpace < 0.3f; lastSpace = Time.time; spaceHeld = 0f; }
            spaceHeld = k.spaceKey.isPressed ? spaceHeld + dt : 0f;

            switch (Mode)
            {
                case FmMode.Off: if (k.fKey.wasPressedThisFrame) Lock("Close", "Idle_1", FmMode.Ground); break;
                case FmMode.Locked: Locked(dt); break;
                case FmMode.Ground: Ground(k, input, tap, dt); break;
                case FmMode.Slide: Slide(k, input, tap, dt); break;
                case FmMode.Air: Air(input, dt); break;
                case FmMode.Fly: Fly(k, input, dt); break;
                case FmMode.Arty: Arty(k, dt); break;
            }
        }

        void Lock(string clip, string then, FmMode next)
        {
            Drive.Once(clip, 0.15f, then);
            lockT = Drive.Lengths[clip]; after = next; Mode = FmMode.Locked; dodge = Vector3.zero;
        }

        void Locked(float dt)
        {
            lockT -= dt;
            Push(dodge, dt);
            if (lockT <= 0f) { Mode = after; dodge = Vector3.zero; }
        }

        void Ground(Keyboard k, Vector2 input, bool tap, float dt)
        {
            if (k.cKey.wasPressedThisFrame) Running = !Running;
            if (k.fKey.wasPressedThisFrame && !Guns.Combat) { Lock("Open", null, FmMode.Off); return; }
            if (k.tabKey.wasPressedThisFrame) { EnterFly(); return; }
            if (k.eKey.wasPressedThisFrame && Guns.Armed) { EnterArty(); return; }
            if (k.vKey.wasPressedThisFrame)
            {
                meleeTwo = !meleeTwo;
                Guns.Melee();
                Lock(meleeTwo ? "Melee_1" : "Melee_2", "Idle_1", FmMode.Ground);
                return;
            }
            if (tap) { Lock(Guns.Combat ? "Idle_1_to_slide_T" : "Idle_1_to_slide", "Slide_Idle_1", FmMode.Slide); return; }
            if (spaceHeld > 0.25f) { EnterAir(); return; }
            if (TryDodge(k, input)) return;

            var dir = Dir(input);
            bool moving = dir.sqrMagnitude > 0.01f;
            if (Guns.Combat)
            {
                Face(View.Yaw, dt);
                Push(dir * (Running && input.y >= 0f ? RunSpeed : WalkSpeed), dt);
                if (moving) Drive.Go(CombatGait(input), null);
                else if (Mathf.Abs(yawRate) > 40f) Drive.Go(yawRate < 0f ? "Idle_rot_L_T" : "Idle_rot_R_T", null);
                else Drive.Go(null, null);
                return;
            }
            if (moving) Face(Quaternion.LookRotation(dir).eulerAngles.y, dt);
            Push(dir * (Running ? RunSpeed : WalkSpeed), dt);
            Drive.Go(moving ? (Running ? "Idle_Run_F" : "Walk_F") : null, "Idle_1");
            if (!moving && Drive.Gait == null && Drive.Current != "Idle_1" && !Drive.Current.EndsWith("_End")) Drive.Play("Idle_1");
        }

        void Slide(Keyboard k, Vector2 input, bool tap, float dt)
        {
            if (k.tabKey.wasPressedThisFrame) { EnterFly(); return; }
            if (k.eKey.wasPressedThisFrame && Guns.Armed) { EnterArty(); return; }
            if (TryDodge(k, input)) return;
            var dir = Dir(input);
            bool moving = dir.sqrMagnitude > 0.01f;
            if (tap && !moving) { Lock("Slide_to_Idle_1", "Idle_1", FmMode.Ground); return; }
            if (spaceHeld > 0.25f) { EnterAir(); return; }
            Face(View.Yaw, dt);
            Push(dir * SlideSpeed, dt);
            if (moving) Drive.Go(SlideGait(input), "Slide_Idle_1");
            else if (Mathf.Abs(yawRate) > 40f) Drive.Go(yawRate < 0f ? "Slide_rot_L" : "Slide_rot_R", "Slide_Idle_1");
            else Drive.Go(null, "Slide_Idle_1");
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
            if (vy < 0f && cc.isGrounded) Lock("Jump_Idle_Fall_End", "Slide_Idle_1", FmMode.Slide);
        }

        void EnterFly()
        {
            Mode = FmMode.Fly;
            Guns.Stand();
            Drive.Once("Fly_F_Start", 0.2f, "Fly_F_loop");
            cc.Move(Vector3.up * 1.5f);
            dodgeT = 0f;
        }

        void Fly(Keyboard k, Vector2 input, float dt)
        {
            if (k.tabKey.wasPressedThisFrame)
            {
                Drive.Once("Fly_F_End", 0.25f, "Jump_Idle_Fall_loop");
                Mode = FmMode.Air;
                return;
            }
            Face(View.Yaw, dt);
            var vel = transform.forward * FlySpeed + Vector3.up * (input.y * Climb) + transform.right * (input.x * Strafe);
            dodgeT -= dt;
            if (dodgeT > 0f) vel += dodge;
            else if (k.leftShiftKey.isPressed && input.x != 0f)
            {
                string clip = input.x < 0f ? "Fly_Dodge_L" : "Fly_Dodge_R";
                dodgeT = Drive.Lengths[clip] * 0.6f; dodge = transform.right * (input.x * DodgeSpeed * 1.6f);
                Drive.Once(clip, 0.1f, "Fly_F_loop");
            }
            cc.Move(vel * dt);
            if (dodgeT > 0f || Drive.Current == "Fly_F_Start") return;
            Drive.Go(input.y > 0f ? "Fly_F_up" : input.y < 0f ? "Fly_F_down" : input.x < 0f ? "Fly_L" : input.x > 0f ? "Fly_R" : "Fly_F", null);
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
            Drive.Go(Mathf.Abs(yawRate) > 30f ? (yawRate < 0f ? "Arty_rot_L_T" : "Arty_rot_R_T") : null, null);
        }

        bool TryDodge(Keyboard k, Vector2 input)
        {
            if (!Guns.Combat || !k.leftShiftKey.wasPressedThisFrame || input.x == 0f) return false;
            dodgeTwo = !dodgeTwo;
            string clip = (dodgeTwo ? "Dodge_1_" : "Dodge_2_") + (input.x < 0f ? "L" : "R") + "_T";
            Lock(clip, "Slide_Idle_1", FmMode.Slide);
            dodge = Quaternion.Euler(0f, View.Yaw, 0f) * Vector3.right * (input.x * DodgeSpeed);
            return true;
        }

        static string Heading(Vector2 input, bool slide)
        {
            if (input.y > 0f) return input.x < 0f ? "F_L45" : input.x > 0f ? "F_R45" : "F";
            if (input.y < 0f) return input.x < 0f ? "B_L45" : input.x > 0f ? "B_R45" : "B";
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
