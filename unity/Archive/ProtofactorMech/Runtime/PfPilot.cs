using System.Collections.Generic;
using FrameMech;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProtofactorMech
{
    public enum PfMode { Off, Busy, Ground, Air, Dodge }

    // Walks the quadruped on the pack's in-place clips. The body is scaled to 8 m, so the clips' own speeds scale with it and the feet plant.
    public class PfPilot : MonoBehaviour
    {
        public Animator Anim;
        public FmCamera View;
        public PfGuns Guns;
        public float Scale = 1f, TurnRate = 110f, JumpSpeed = 15f, Gravity = 26f;

        public readonly Dictionary<string, float> Lengths = new Dictionary<string, float>();
        public PfMode Mode { get; private set; } = PfMode.Off;
        public bool Browsing;
        public bool CanFire => !Browsing && (Mode == PfMode.Ground || Mode == PfMode.Air || Mode == PfMode.Dodge);

        const float WalkFwd = 4.06f, WalkSide = 3.8f, DodgeFwd = 7.67f, DodgeSide = 7.04f;

        CharacterController cc;
        string current;
        PfMode after;
        float busy, fall;
        bool looking;
        Vector3 drift;

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            foreach (var c in Anim.runtimeAnimatorController.animationClips) Lengths[c.name] = c.length;
            current = "IdleInactive";
            Anim.Play(current);
        }

        void Start() { View.Stage(transform.eulerAngles.y, false); }

        public void Play(string state, float fade = 0.2f)
        {
            if (state == current) return;
            current = state;
            Anim.CrossFadeInFixedTime(state, fade, 0, 0f);
        }

        void Once(string state, PfMode then)
        {
            Mode = PfMode.Busy; after = then; busy = Lengths[state];
            Play(state);
        }

        void Update()
        {
            var k = Keyboard.current;
            float dt = Time.deltaTime;
            if (k == null || Browsing) return;
            var v = View.Steer(new Vector2((k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0), (k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0)), transform.eulerAngles.y);

            switch (Mode)
            {
                case PfMode.Off:
                    if (k.fKey.wasPressedThisFrame) { Once("Activate", PfMode.Ground); View.Follow(transform.eulerAngles.y); }
                    break;
                case PfMode.Busy:
                    if ((busy -= dt) > 0f) break;
                    Mode = after;
                    Play(Mode == PfMode.Off ? "IdleInactive" : "IdleActivated", 0.15f);
                    break;
                case PfMode.Ground: Ground(k, v, dt); break;
                case PfMode.Air: Air(dt); break;
                case PfMode.Dodge:
                    cc.Move((drift + Vector3.down * 2f) * dt);
                    if ((busy -= dt) <= 0f) { Mode = PfMode.Ground; Play("IdleActivated"); }
                    break;
            }
        }

        void Ground(Keyboard k, Vector2 v, float dt)
        {
            bool moving = v.sqrMagnitude > 0.01f;
            float turn = Mathf.DeltaAngle(transform.eulerAngles.y, View.Yaw);
            bool steer = moving || Guns.Aiming;
            if (steer) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.Euler(0f, View.Yaw, 0f), TurnRate * dt);

            if (k.fKey.wasPressedThisFrame) { Once("Deactivate", PfMode.Off); View.Stage(transform.eulerAngles.y, true); return; }
            if (k.spaceKey.wasPressedThisFrame)
            {
                Mode = PfMode.Air; fall = JumpSpeed; busy = Lengths["JumpToApex"];
                drift = Heading(v) * Scale;
                Play("JumpToApex", 0.1f);
                return;
            }
            if (moving && k.shiftKey.wasPressedThisFrame)
            {
                string d = Mathf.Abs(v.y) >= Mathf.Abs(v.x) ? (v.y > 0f ? "DodgeForward" : "DodgeBackwards") : (v.x > 0f ? "DodgeRight" : "DodgeLeft");
                drift = (transform.forward * v.y + transform.right * v.x).normalized * ((Mathf.Abs(v.y) >= Mathf.Abs(v.x) ? DodgeFwd : DodgeSide) * Scale);
                Mode = PfMode.Dodge; busy = Lengths[d];
                Play(d, 0.1f);
                return;
            }
            if (k.hKey.wasPressedThisFrame && !moving) { looking = true; busy = Lengths["IdleLookAround"]; Play("IdleLookAround"); }
            if (moving) looking = false;
            if (looking && (busy -= dt) > 0f) { cc.Move(Vector3.down * 2f * dt); return; }
            looking = false;

            // The pack has no turn clips: a side step, on the spot, sells the turn.
            if (moving) Play(Mathf.Abs(v.y) >= Mathf.Abs(v.x) ? (v.y > 0f ? "WalkForward" : "WalkBackwards") : (v.x > 0f ? "WalkRight" : "WalkLeft"));
            else if (steer && Mathf.Abs(turn) > 4f) Play(turn > 0f ? "WalkRight" : "WalkLeft");
            else Play("IdleActivated");
            cc.Move((Heading(v) * Scale + Vector3.down * 2f) * dt);
            if (!cc.isGrounded && !Physics.Raycast(transform.position + Vector3.up, Vector3.down, 3f, ~(1 << 2), QueryTriggerInteraction.Ignore))
            {
                Mode = PfMode.Air; fall = 0f; busy = 0f; drift = Heading(v) * Scale;
            }
        }

        Vector3 Heading(Vector2 v)
        {
            if (v.sqrMagnitude < 0.01f) return Vector3.zero;
            var dir = transform.forward * v.y * WalkFwd + transform.right * v.x * WalkSide;
            return dir.normalized * (Mathf.Abs(v.y) >= Mathf.Abs(v.x) ? WalkFwd : WalkSide);
        }

        void Air(float dt)
        {
            if ((busy -= dt) <= 0f) Play("InAirFalling");
            fall -= Gravity * dt;
            cc.Move((drift + Vector3.up * fall) * dt);
            if (!cc.isGrounded || fall > 0f) return;
            View.Kick(Mathf.Clamp(-fall * 0.03f, 0.1f, 0.6f));
            Once("Landing", PfMode.Ground);
        }
    }
}
