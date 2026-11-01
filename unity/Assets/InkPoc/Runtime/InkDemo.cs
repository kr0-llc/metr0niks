using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace InkPoc
{
    /// The demo director: F9 toggles an autopilot that walks the street, shoots, lands timed strikes and jets
    /// (for clips and hands-off viewing). Shot(name) stages a capture pose and freezes time once it's in frame,
    /// so the Unity CLI can grab it: InkPoc.InkDemo.Shot("jet"), then game_view, then InkPoc.InkDemo.Resume().
    public class InkDemo : MonoBehaviour
    {
        public static InkDemo I { get; private set; }
        public static bool Autopilot;
        public static string Status = "idle";

        MechPilot P => InkPocBoot.I.Pilot;
        float autoT;
        int waypoint;
        static readonly Vector3[] Route = { new Vector3(-2, 0, -14), new Vector3(2, 0, 2), new Vector3(-3, 0, 18), new Vector3(4, 0, 34), new Vector3(0, 0, 10), new Vector3(3, 0, -8) };

        void Awake() => I = this;

        void Update()
        {
            var k = Keyboard.current;
            if (k != null && k.f9Key.wasPressedThisFrame) Autopilot = !Autopilot;
            if (Autopilot) Drive(); else if (Status == "idle") P.InputOverride = false;
        }

        void Drive()
        {
            P.InputOverride = true;
            autoT += Time.deltaTime;
            var pos = P.transform.position;
            var wp = Route[waypoint];
            var to = wp - pos; to.y = 0;
            if (to.magnitude < 2.5f) waypoint = (waypoint + 1) % Route.Length;

            // face the nearest dummy
            Dummy near = null; float best = 40f;
            foreach (var d in Dummy.All) { float dd = Vector3.Distance(d.transform.position, pos); if (dd < best) { best = dd; near = d; } }
            float yawTarget = near != null ? Mathf.Atan2(near.Centre.x - pos.x, near.Centre.z - pos.z) * Mathf.Rad2Deg : Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            P.CamYaw = Mathf.MoveTowardsAngle(P.CamYaw, yawTarget, 90f * Time.deltaTime);
            P.CamPitch = Mathf.Lerp(P.CamPitch, 6f, Time.deltaTime);
            var local = Quaternion.Euler(0, -P.CamYaw, 0) * to.normalized;

            var input = new PilotInput { move = new Vector2(local.x, local.z) * 0.8f };
            float cycle = autoT % 9f;
            input.fire = near != null && cycle > 1f && cycle < 3.2f;
            input.ads = cycle > 2f && cycle < 3.2f;
            if (cycle > 4.5f && cycle < 4.5f + MechPilot.PerfectAt) input.charge = true;
            input.jet = Mathf.Abs(cycle - 7f) < Time.deltaTime * 0.6f;
            if (near != null && best < 7f && cycle > 4.5f) input.move = Vector2.zero;
            P.Override = input;
        }

        public static void Shot(string name) { Resume(); I.StartCoroutine(I.Stage(name)); }

        public static void Resume()
        {
            Time.timeScale = 1f;
            Autopilot = false;
            Status = "idle";
            var p = InkPocBoot.I.Pilot;
            p.InputOverride = false;
            p.FreeCam = false;
            p.NetsightOn = false;
            InkPocBoot.I.Hud.gameObject.SetActive(true);
        }

        IEnumerator Hold(PilotInput input, float seconds)
        {
            P.InputOverride = true;
            float t = 0f;
            while (t < seconds) { P.Override = input; input.jet = false; t += Time.deltaTime; yield return null; }
        }

        IEnumerator Stage(string name)
        {
            Status = "staging " + name;
            var p = P;
            p.InputOverride = true;
            p.Override = default;
            p.Combo = 0;
            p.Heat = 0.35f;
            p.Netsight = p.NetsightOn ? 1f : 0f;
            switch (name)
            {
                case "street":
                    p.Teleport(new Vector3(-1.5f, 0.3f, -12f), 4f); p.CamPitch = 4f;
                    p.AddCombo(3);
                    yield return Hold(new PilotInput { fire = true }, 0.6f);
                    break;
                case "ads":
                    p.Teleport(new Vector3(-0.5f, 0.3f, -6f), -12f); p.CamPitch = 3f;
                    yield return Hold(new PilotInput { ads = true }, 0.6f);
                    yield return Hold(new PilotInput { ads = true, fire = true }, 0.4f);
                    break;
                case "jet":
                    p.Teleport(new Vector3(0f, 0.3f, -14f), 20f); p.CamPitch = -6f;
                    yield return Hold(new PilotInput { move = new Vector2(0, 1) }, 0.4f);
                    yield return Hold(new PilotInput { move = new Vector2(0.3f, 1), jet = true }, 0.38f);
                    break;
                case "strike":
                    p.Teleport(new Vector3(-1.2f, 0.3f, 3.5f), -8f); p.CamPitch = 6f;
                    yield return Hold(new PilotInput(), 0.3f);
                    p.AddCombo(2);
                    yield return Hold(new PilotInput { charge = true }, MechPilot.PerfectAt);
                    yield return Hold(new PilotInput(), 0.09f);
                    break;
                case "charge":
                    p.Teleport(new Vector3(-1.2f, 0.3f, 1f), -6f); p.CamPitch = 5f;
                    p.AddCombo(3);
                    yield return Hold(new PilotInput { charge = true }, 0.3f);
                    break;
                case "closeup":
                    InkPocBoot.I.Hud.gameObject.SetActive(false);
                    p.Teleport(new Vector3(-2.5f, 0.3f, -22f), 165f);
                    yield return Hold(new PilotInput(), 0.8f);
                    p.FreeCam = true;
                    var m = p.transform;
                    p.Cam.fieldOfView = 40f;
                    p.Cam.transform.position = m.position + Quaternion.Euler(0, p.CamYaw, 0) * new Vector3(-3.6f, 3.0f, 6.6f);
                    p.Cam.transform.LookAt(m.position + Vector3.up * 2.3f);
                    yield return Hold(new PilotInput(), 0.2f);
                    break;
                case "netsight":
                    p.Teleport(new Vector3(-1f, 0.3f, -2f), 0f);
                    p.NetsightOn = true;
                    yield return Hold(new PilotInput(), 1.4f);
                    break;
                case "plaza":
                    p.Teleport(new Vector3(-4f, 0.3f, 22f), 12f); p.CamPitch = -4f;
                    yield return Hold(new PilotInput { move = new Vector2(0, 0.6f) }, 1.0f);
                    break;
            }
            Time.timeScale = 0f;
            Status = "frozen " + name;
        }
    }
}
