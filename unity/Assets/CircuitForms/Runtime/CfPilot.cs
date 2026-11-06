using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CircuitForms
{
    // The toy mech: walk, run, crouch, jump, and a chassis swap on Tab. No rules live here.
    [RequireComponent(typeof(CharacterController))]
    public class CfPilot : MonoBehaviour
    {
        public GameObject[] Chassis;
        public RuntimeAnimatorController Controller;
        public Avatar Rig;
        public Transform View;
        public CfLooks Looks;
        public float WalkSpeed = 3f, RunSpeed = 7f, CrouchSpeed = 1.5f, JumpSpeed = 8f, Gravity = 22f, TurnRate = 10f;

        public int ChassisIndex { get; private set; }
        public string ChassisName => Chassis[ChassisIndex].name;
        public Animator Anim { get; private set; }
        public bool Busy => lockT > 0f || Frozen;
        public bool Frozen;

        // Animator states cannot hold a dot.
        public static string StateName(string clip) => clip.Replace('.', '_');

        CharacterController cc;
        GameObject body;
        readonly Dictionary<string, float> lengths = new Dictionary<string, float>();
        string state;
        float vy, lockT, landT;
        bool air;
        Vector3 start;

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            foreach (var c in Controller.animationClips) lengths[StateName(c.name)] = c.length;
        }

        void Start() { start = transform.position; SetChassis(0); }

        public void SetChassis(int i)
        {
            ChassisIndex = (i + Chassis.Length) % Chassis.Length;
            if (body != null) Destroy(body);
            body = Instantiate(Chassis[ChassisIndex], transform);
            body.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            Anim = body.GetComponentInChildren<Animator>();
            Anim.avatar = Rig;
            Anim.runtimeAnimatorController = Controller;
            Anim.applyRootMotion = false;
            state = null;
            Looks.Dress(body);
        }

        // One-shot clip; holds the legs for lockFrac of its length.
        public void Act(string clip, float lockFrac)
        {
            Play(clip, 0.08f, true);
            lockT = lengths[clip] * lockFrac;
        }

        public void Play(string clip, float fade = 0.15f, bool restart = false)
        {
            if (clip == state && !restart) return;
            state = clip;
            Anim.CrossFadeInFixedTime(clip, fade, 0, 0f);
        }

        public float Length(string clip) => lengths[StateName(clip)];

        // Plays a clip with no state memory; used while Frozen. Reverse plays it backwards from its end.
        public void Clip(string clip, float fade, bool reverse = false)
        {
            var name = StateName(clip);
            Anim.speed = reverse ? -1f : 1f;
            Anim.CrossFadeInFixedTime(name, fade, 0, reverse ? lengths[name] : 0f);
        }

        public void Teleport(Vector3 pos, Quaternion rot)
        {
            cc.enabled = false;
            transform.SetPositionAndRotation(pos, rot);
            cc.enabled = true;
            vy = 0f; air = false; start = pos;
        }

        public void Release() { Frozen = false; state = null; lockT = 0f; Anim.speed = 1f; }

        public void FaceView()
        {
            transform.rotation = Quaternion.Euler(0f, View.eulerAngles.y, 0f);
        }

        void Update()
        {
            var k = Keyboard.current;
            if (k == null || Anim == null || Frozen) return;
            if (k.tabKey.wasPressedThisFrame) SetChassis(ChassisIndex + 1);
            if (transform.position.y < -30f) { cc.enabled = false; transform.position = start; cc.enabled = true; vy = 0f; }

            var input = new Vector2((k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0), (k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0));
            bool run = k.leftShiftKey.isPressed, crouch = k.leftCtrlKey.isPressed || k.cKey.isPressed;
            lockT -= Time.deltaTime; landT -= Time.deltaTime;

            var yaw = Quaternion.Euler(0f, View.eulerAngles.y, 0f);
            var dir = yaw * new Vector3(input.x, 0f, input.y);
            if (dir.sqrMagnitude > 1f) dir.Normalize();
            float speed = crouch ? CrouchSpeed : run ? RunSpeed : WalkSpeed;
            if (Busy && !air) speed = 0f;

            if (cc.isGrounded)
            {
                if (air) { air = false; landT = 0.25f; if (!Busy) Play("Mech_Jump_Land", 0.05f); }
                vy = -2f;
                if (k.spaceKey.wasPressedThisFrame && !Busy)
                {
                    vy = JumpSpeed; air = true;
                    Play("Mech_Jump_Start", 0.05f);
                }
            }
            else
            {
                vy -= Gravity * Time.deltaTime;
                if (!air && vy < -6f) air = true;
            }

            cc.Move((dir * speed + Vector3.up * vy) * Time.deltaTime);
            if (dir.sqrMagnitude > 0.01f && !Busy)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 1f - Mathf.Exp(-TurnRate * Time.deltaTime));

            if (Busy) return;
            if (air) { if (vy < 2f) Play("Mech_Jump_Mid"); return; }
            if (landT > 0f) return;
            if (dir.sqrMagnitude < 0.01f) Play(crouch ? "Mech_Crouch" : "Mech_Idle");
            else Play(crouch ? "Mech_CrouchWalk" : run ? "Mech_Run" : "Mech_Walk");
        }
    }
}
