using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CircuitForms
{
    // A ladder column: Start is where the Enter clip begins (4 m to the side), Levels is the climb steps before the Exit.
    public class CfLadder : MonoBehaviour
    {
        public Vector3 Start;
        public Vector3 Right;      // the way the mech faces while on the ladder
        public int Levels;
        public bool Reach(Vector3 p)
        {
            var d = p - Start; float dy = Mathf.Abs(d.y); d.y = 0f;
            return d.magnitude < 2.5f && dy < 1.5f;
        }
    }

    // A wall button: freezes its own and the nearest door's animator until pressed.
    public class CfButton : MonoBehaviour
    {
        public Animator Button, Door;
        public bool Reach(Vector3 p)
        {
            var d = transform.position - p; float dy = Mathf.Abs(d.y); d.y = 0f;
            return d.magnitude < 3.5f && dy < 2.5f;
        }

        void Awake()
        {
            if (Button != null) Button.speed = 0f;
            if (Door != null) Door.speed = 0f;
        }

        public void Fire()
        {
            foreach (var a in new[] { Button, Door })
            {
                if (a == null) continue;
                a.speed = 1f;
                a.Play(a.GetCurrentAnimatorStateInfo(0).fullPathHash, 0, 0f);
            }
            fired = true;
        }

        bool fired;

        // The pack's clips loop; run each once and hold the last pose.
        void Update()
        {
            if (!fired) return;
            fired = Hold(Button) | Hold(Door);
        }

        static bool Hold(Animator a)
        {
            if (a == null || a.speed == 0f) return false;
            var st = a.GetCurrentAnimatorStateInfo(0);
            if (st.normalizedTime < 0.9f) return true;   // the door controller loops two states, so never wait for 1
            a.Play(st.fullPathHash, 0, 0.999f);
            a.speed = 0f;
            return false;
        }
    }

    // E climbs a ladder or presses a button; G hops between ladders for testing.
    [RequireComponent(typeof(CfPilot))]
    public class CfInteract : MonoBehaviour
    {
        public CfLadder[] Ladders;
        public CfButton[] Buttons;
        public string Prompt { get; private set; }

        const float Step = 4f;   // one ladder piece, and the travel baked into the climb clips
        CfPilot pilot;
        bool busy;
        int hop;

        void Awake() { pilot = GetComponent<CfPilot>(); }

        void Update()
        {
            Prompt = null;
            var k = Keyboard.current;
            if (k == null || busy || pilot.Anim == null || pilot.Busy) return;
            if (k.gKey.wasPressedThisFrame && Ladders.Length > 0)
            {
                var l = Ladders[hop++ % Ladders.Length];
                pilot.Teleport(l.Start + Vector3.up * 0.05f, Quaternion.LookRotation(l.Right));
                return;
            }
            var p = transform.position;
            var ladder = NearestLadder(p);
            var button = ladder == null ? NearestButton(p) : null;
            Prompt = ladder != null ? "E  climb" : button != null ? "E  press button" : null;
            if (!k.eKey.wasPressedThisFrame) return;
            if (ladder != null) Climb(ladder); else if (button != null) Press(button);
        }

        CfLadder NearestLadder(Vector3 p)
        {
            foreach (var l in Ladders) if (l.Reach(p)) return l;
            return null;
        }

        CfButton NearestButton(Vector3 p)
        {
            CfButton best = null; float bd = float.MaxValue;
            foreach (var b in Buttons)
                if (b.Reach(p) && (b.transform.position - p).sqrMagnitude < bd) { best = b; bd = (b.transform.position - p).sqrMagnitude; }
            return best;
        }

        public void Climb(CfLadder l) { if (!busy) StartCoroutine(ClimbRoutine(l)); }
        public void Press(CfButton b) { if (!busy) StartCoroutine(PressRoutine(b)); }

        IEnumerator PressRoutine(CfButton b)
        {
            busy = true; pilot.Frozen = true;
            var to = b.transform.position - transform.position; to.y = 0f;
            if (to.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(to);
            pilot.Clip("Mech_PressButton", 0.1f);
            yield return new WaitForSeconds(0.5f);
            b.Fire();
            yield return new WaitForSeconds(0.7f);
            pilot.Release();
            busy = false;
        }

        IEnumerator ClimbRoutine(CfLadder l)
        {
            busy = true; pilot.Frozen = true;
            var face = Quaternion.LookRotation(l.Right);
            pilot.Teleport(l.Start, face);
            pilot.Clip("Mech_Climb_Enter", 0f);
            yield return new WaitForSeconds(pilot.Length("Mech_Climb_Enter"));
            Move(Step * l.Right);
            pilot.Clip("Mech_Climb_Idle", 0f);

            int level = 0;
            var k = Keyboard.current;
            while (true)
            {
                yield return null;
                if (k.spaceKey.wasPressedThisFrame || (level == 0 && k.sKey.wasPressedThisFrame))
                {
                    pilot.Teleport(l.Start + Vector3.up * (level * Step + 0.05f), face);   // hop off the side
                    break;
                }
                if (k.wKey.isPressed && level < l.Levels)
                {
                    pilot.Clip("Mech_Climb_Climb", 0f);
                    yield return new WaitForSeconds(pilot.Length("Mech_Climb_Climb"));
                    Move(Step * Vector3.up); level++;
                    pilot.Clip("Mech_Climb_Idle", 0f);
                }
                else if (k.wKey.isPressed)
                {
                    pilot.Clip("Mech_Climb_Exit", 0f);
                    yield return new WaitForSeconds(pilot.Length("Mech_Climb_Exit"));
                    Move(Step * Vector3.up + Step * l.Right + Vector3.up * 0.05f);
                    break;
                }
                else if (k.sKey.isPressed && level > 0)
                {
                    Move(-Step * Vector3.up); level--;
                    pilot.Clip("Mech_Climb_Climb", 0f, true);
                    yield return new WaitForSeconds(pilot.Length("Mech_Climb_Climb"));
                    pilot.Clip("Mech_Climb_Idle", 0f);
                }
            }
            pilot.Release();
            busy = false;
        }

        void Move(Vector3 by) { pilot.Teleport(transform.position + by, transform.rotation); }
    }
}
