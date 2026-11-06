using UnityEngine;
using UnityEngine.InputSystem;

namespace CircuitForms
{
    // Four verbs to try the pack's clips: LMB melee chain, RMB arm cannon, R twin cannon, Q shoulder battery (two shapes).
    [RequireComponent(typeof(CfPilot))]
    public class CfWeapons : MonoBehaviour
    {
        static readonly string[] Chain = { "Mech_Attack1_L", "Mech_Attack1_R", "Mech_Attack2_L", "Mech_Attack2_R", "Mech_Attack3_L", "Mech_Attack3_R" };
        public CfCamera Cam;
        public LineRenderer Tracer;
        public float MeleeReach = 3.5f, ChestHeight = 2.5f;

        CfPilot pilot;
        int chain, side, side2, shoulder;
        float chainT, hitT, tracerT;
        readonly Collider[] hits = new Collider[16];

        void Awake() { pilot = GetComponent<CfPilot>(); }

        void Update()
        {
            var m = Mouse.current; var k = Keyboard.current;
            if (m == null || k == null || pilot.Anim == null) return;
            chainT -= Time.deltaTime;
            tracerT -= Time.deltaTime;
            Tracer.enabled = tracerT > 0f;

            if (hitT > 0f && (hitT -= Time.deltaTime) <= 0f) Swing();
            if (pilot.Busy || Cursor.lockState != CursorLockMode.Locked) return;

            if (m.leftButton.wasPressedThisFrame)
            {
                if (chainT <= 0f) chain = 0;
                pilot.FaceView();
                pilot.Act(Chain[chain], 0.7f);
                chain = (chain + 1) % Chain.Length;
                chainT = 1.2f; hitT = 0.25f;
            }
            else if (m.rightButton.isPressed)
            {
                pilot.FaceView();
                side ^= 1;
                pilot.Act(side == 0 ? "Mech_Shoot_L" : "Mech_Shoot_R", 0.5f);
                Fire(1);
            }
            else if (k.rKey.isPressed)
            {
                pilot.FaceView();
                side2 ^= 1;
                pilot.Act(side2 == 0 ? "Mech_Shoot2_L" : "Mech_Shoot2_R", 0.5f);
                Fire(2);
            }
            else if (k.qKey.wasPressedThisFrame)
            {
                pilot.FaceView();
                shoulder ^= 1;
                pilot.Act(shoulder == 0 ? "Mech_ShoulderShoot1" : "Mech_ShoulderShoot2", 0.8f);
                Fire(3);
            }
        }

        void Swing()
        {
            var at = transform.position + transform.forward * MeleeReach * 0.6f + Vector3.up * ChestHeight * 0.6f;
            int n = Physics.OverlapSphereNonAlloc(at, MeleeReach, hits);
            bool landed = false;
            for (int i = 0; i < n; i++)
                if (hits[i].TryGetComponent<CfDummy>(out var d)) { d.Hit(transform.position, 1); landed = true; }
            if (landed) Cam.Kick(0.18f);
        }

        void Fire(int damage)
        {
            var from = transform.position + Vector3.up * ChestHeight + transform.forward;
            var aim = Cam.transform.position + Cam.transform.forward * 200f;
            if (Physics.Raycast(Cam.transform.position, Cam.transform.forward, out var ray, 200f, ~(1 << 2), QueryTriggerInteraction.Ignore))
            {
                aim = ray.point;
                if (ray.collider.TryGetComponent<CfDummy>(out var d)) d.Hit(transform.position, damage);
            }
            Tracer.SetPosition(0, from); Tracer.SetPosition(1, aim);
            tracerT = 0.06f;
            Cam.Kick(0.05f * damage);
        }
    }
}
