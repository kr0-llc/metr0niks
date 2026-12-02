using UnityEngine;
using UnityEngine.InputSystem;

namespace SailOut
{
    // P-2 (kr0 2026-12-01): the Uplink run starts on foot. A mannequin walks out of a garage beside the insertion point to the open mech,
    // hops in, the hatch closes, and control passes to the mech. Any key skips. Only the Uplink scene carries this component (the scene
    // builder adds it); the Lab keeps the mech's plain start. The mission clock and the drones wait (SoUplinkMission.Hold) until the hand-over.
    public class SoPilotIntro : MonoBehaviour
    {
        public SoUplinkMission Mission;
        public SoMech Mech;
        public SoChaseCam Chase;
        public float WalkSpeed = 2.4f, GarageGap = 9f, StartBack = 2.5f, StopShort = 2.0f, HopTime = 0.85f, CloseTime = 0.6f, ViewDistance = 18f;

        // Parked (kr0 2026-12-02): the Uplink run starts in the mech again; flip to false to bring the walk-out back.
        public static bool Parked = true;

        public static bool Active { get; private set; }
        public bool Done { get; private set; }

        enum Step { Wait, Walk, Hop, Close, End }
        Step step = Step.Wait;
        float t, startFrame, savedDist, walkLen;
        Vector3 origin, side, fwd, hopFrom, cockpit;
        Transform pilot, hatch, armL, armR, legL, legR, garage, body;
        Material grey, dark, pink;
        float timeout; Vector3 camLook;
        Vector3 CamPoint => origin;

        float Clear(Vector3 dir, float len)
        {
            return Physics.Raycast(origin + Vector3.up * 1.5f, dir, out var hit, len, ~(1 << 2), QueryTriggerInteraction.Ignore) ? hit.distance : len;
        }

        void Awake()
        {
            if (Parked) { Done = true; enabled = false; return; }
            Active = true; SoInput.Intro = true;
            if (Mission) Mission.Hold = true;
        }

        void OnDestroy() { Release(); }

        void Release()
        {
            Active = false; SoInput.Intro = false;
            if (Mission) Mission.Hold = false;
        }

        static Material Mat(Color c, bool glow = false)
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = new Material(sh) { color = c };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (glow && m.HasProperty("_EmissionColor")) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * 2.5f); }
            return m;
        }

        static Transform Prim(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Material m, bool collider = false)
        {
            var g = GameObject.CreatePrimitive(type);
            if (!collider) Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false); g.transform.localPosition = pos; g.transform.localScale = scale;
            g.GetComponent<Renderer>().sharedMaterial = m;
            return g.transform;
        }

        // A limb that swings from its top: the capsule hangs from a pivot.
        static Transform Limb(Transform parent, Vector3 at, float len, float width, Material m)
        {
            var pivot = new GameObject("limb").transform;
            pivot.SetParent(parent, false); pivot.localPosition = at;
            Prim(PrimitiveType.Capsule, pivot, new Vector3(0, -len * 0.5f, 0), new Vector3(width, len * 0.5f, width), m);
            return pivot;
        }

        void Build()
        {
            var yawQ = Quaternion.Euler(0, Mech.transform.eulerAngles.y, 0);
            fwd = yawQ * Vector3.forward;
            origin = Mech.transform.position;
            // the garage goes where the street is open: the mech's left, right or behind, whichever clears the most room
            side = yawQ * Vector3.left; float best = -1f;
            foreach (var d in new[] { yawQ * Vector3.left, yawQ * Vector3.right, -fwd })
            {
                float room = Clear(d, GarageGap + 11f);
                if (room > best + 0.01f) { best = room; side = d; }
            }
            // the camera looks across the walk from the clearer flank
            camLook = Quaternion.Euler(0, 90, 0) * side; float cb = -1f;
            foreach (var ang in new[] { 90f, -90f, 60f, -60f, 120f, -120f })
            {
                var look = Quaternion.Euler(0, ang, 0) * side;
                float room = Clear(-look, ViewDistance) - Mathf.Abs(Mathf.Abs(ang) - 90f) * 0.02f;
                if (room > cb + 0.01f) { cb = room; camLook = look; }
            }
            grey = Mat(new Color(0.62f, 0.64f, 0.68f)); dark = Mat(new Color(0.16f, 0.17f, 0.2f)); pink = Mat(new Color(1f, 0.31f, 0.6f), true);

            // the garage: a floor, three walls, a roof and a lit door frame, open toward the mech
            garage = new GameObject("Pilot garage").transform;
            garage.SetPositionAndRotation(origin + side * (GarageGap + 5f), Quaternion.LookRotation(-side));   // local +z faces the mech
            var wall = Mat(new Color(0.22f, 0.24f, 0.28f)); var trim = Mat(new Color(1f, 0.31f, 0.6f), true);
            Prim(PrimitiveType.Cube, garage, new Vector3(0, -0.15f, 0), new Vector3(10f, 0.3f, 10f), dark, true);
            Prim(PrimitiveType.Cube, garage, new Vector3(0, 3.2f, -5f), new Vector3(10f, 6.4f, 0.4f), wall, true);
            Prim(PrimitiveType.Cube, garage, new Vector3(-5f, 3.2f, 0), new Vector3(0.4f, 6.4f, 10f), wall, true);
            Prim(PrimitiveType.Cube, garage, new Vector3(5f, 3.2f, 0), new Vector3(0.4f, 6.4f, 10f), wall, true);
            Prim(PrimitiveType.Cube, garage, new Vector3(0, 6.6f, 0), new Vector3(10.6f, 0.4f, 10.6f), wall, true);
            Prim(PrimitiveType.Cube, garage, new Vector3(0, 5.6f, 5f), new Vector3(10f, 0.25f, 0.25f), trim);
            Prim(PrimitiveType.Cube, garage, new Vector3(-5f, 2.8f, 5f), new Vector3(0.25f, 5.6f, 0.25f), trim);
            Prim(PrimitiveType.Cube, garage, new Vector3(5f, 2.8f, 5f), new Vector3(0.25f, 5.6f, 0.25f), trim);
            var lamp = new GameObject("lamp").AddComponent<Light>(); lamp.transform.SetParent(garage, false); lamp.transform.localPosition = new Vector3(0, 5f, 1f);
            lamp.type = LightType.Point; lamp.range = 14f; lamp.intensity = 6f; lamp.color = new Color(1f, 0.8f, 0.85f);

            // the mannequin, 1.8 m tall: a torso, a head with a pink visor, swinging arms and legs
            pilot = new GameObject("Pilot").transform;
            body = new GameObject("body").transform; body.SetParent(pilot, false);
            Prim(PrimitiveType.Capsule, body, new Vector3(0, 1.2f, 0), new Vector3(0.42f, 0.36f, 0.26f), grey);
            Prim(PrimitiveType.Sphere, body, new Vector3(0, 1.66f, 0), Vector3.one * 0.26f, grey);
            Prim(PrimitiveType.Cube, body, new Vector3(0, 1.68f, 0.1f), new Vector3(0.2f, 0.07f, 0.1f), pink);
            armL = Limb(body, new Vector3(-0.28f, 1.45f, 0), 0.62f, 0.12f, grey);
            armR = Limb(body, new Vector3(0.28f, 1.45f, 0), 0.62f, 0.12f, grey);
            legL = Limb(body, new Vector3(-0.11f, 0.86f, 0), 0.86f, 0.16f, dark);
            legR = Limb(body, new Vector3(0.11f, 0.86f, 0), 0.86f, 0.16f, dark);
            walkLen = GarageGap + 5f - StopShort - StartBack;
            pilot.position = origin + side * (GarageGap + StartBack + walkLen) ;
            pilot.rotation = Quaternion.LookRotation(-side);
            foreach (var r in pilot.GetComponentsInChildren<Renderer>()) r.gameObject.layer = 0;

            // the open hatch: a plate hinged at the back of the cockpit, raised
            cockpit = Mech.transform.TransformPoint(new Vector3(0f, 3.2f, 0.2f));
            hatch = new GameObject("Mech hatch").transform;
            hatch.SetParent(Mech.transform, false); hatch.localPosition = new Vector3(0f, 3.5f, -0.5f);
            Prim(PrimitiveType.Cube, hatch, new Vector3(0, 0.05f, 0.9f), new Vector3(1.5f, 0.1f, 1.8f), Mat(new Color(0.2f, 0.9f, 1f, 1f), true));
            hatch.localRotation = Quaternion.Euler(-75f, 0, 0);

            if (Chase) { savedDist = Chase.Distance; }
        }

        void Update()
        {
            if (Done) return;
            var k = Keyboard.current;
            timeout += Time.unscaledDeltaTime;
            if (step == Step.Wait)
            {
                if ((!Mission || !Mech) && timeout > 5f) { End(); return; }   // a mis-wired scene must not hold the controls
                if (!Mission || !Mech || Mission.RunId < 1) return;
                Build();
                if (Chase) { Chase.Distance = ViewDistance; Chase.Pitch = 14f; Chase.Yaw = Quaternion.LookRotation(camLook).eulerAngles.y; }
                startFrame = Time.frameCount; t = 0f; step = Step.Walk;
                return;
            }
            if (k != null && k.anyKey.wasPressedThisFrame && Time.frameCount > startFrame + 1) { End(); return; }
            float dt = Time.deltaTime;
            t += dt;
            switch (step)
            {
                case Step.Walk:
                {
                    float d = Mathf.Min(t * WalkSpeed, walkLen);
                    pilot.position = origin + side * (GarageGap + StartBack + walkLen - d);
                    float ph = t * WalkSpeed * 3.2f, sw = 38f * Mathf.Sin(ph);
                    legL.localRotation = Quaternion.Euler(sw, 0, 0); legR.localRotation = Quaternion.Euler(-sw, 0, 0);
                    armL.localRotation = Quaternion.Euler(-sw * 0.8f, 0, 0); armR.localRotation = Quaternion.Euler(sw * 0.8f, 0, 0);
                    body.localPosition = new Vector3(0, Mathf.Abs(Mathf.Sin(ph)) * 0.05f, 0);
                    if (d >= walkLen) { step = Step.Hop; t = 0f; hopFrom = pilot.position; body.localPosition = Vector3.zero; legL.localRotation = legR.localRotation = Quaternion.identity; }
                    break;
                }
                case Step.Hop:
                {
                    float k01 = Mathf.Clamp01(t / HopTime), e = k01 * k01 * (3f - 2f * k01);
                    var p = Vector3.Lerp(hopFrom, cockpit - Vector3.up * 0.9f, e);
                    p.y += Mathf.Sin(k01 * Mathf.PI) * 1.4f;
                    pilot.position = p;
                    armL.localRotation = armR.localRotation = Quaternion.Euler(-150f * Mathf.Sin(k01 * Mathf.PI), 0, 0);
                    legL.localRotation = legR.localRotation = Quaternion.Euler(-40f * Mathf.Sin(k01 * Mathf.PI), 0, 0);
                    pilot.localScale = Vector3.one * Mathf.Lerp(1f, 0.15f, Mathf.Clamp01((k01 - 0.7f) / 0.3f));
                    if (k01 >= 1f) { pilot.gameObject.SetActive(false); step = Step.Close; t = 0f; }
                    break;
                }
                case Step.Close:
                {
                    float k01 = Mathf.Clamp01(t / CloseTime), e = k01 * k01;
                    hatch.localRotation = Quaternion.Euler(Mathf.Lerp(-75f, 0f, e), 0, 0);
                    if (Chase) Chase.Distance = Mathf.Lerp(ViewDistance, savedDist, k01);
                    if (k01 >= 1f)
                    {
                        if (Chase) { Chase.Shake(0.2f, 0.15f); }
                        step = Step.End; t = 0f;
                    }
                    break;
                }
                case Step.End:
                    if (t > 0.25f) End();
                    break;
            }
        }

        // Control passes to the mech: the clock and the drones start, the camera returns, the props go (the garage stays as a landmark).
        void End()
        {
            Done = true;
            if (Chase) Chase.Distance = savedDist > 0f ? savedDist : Chase.Distance;
            if (pilot) Destroy(pilot.gameObject);
            if (hatch) Destroy(hatch.gameObject);
            Release();
            enabled = false;
        }
    }
}
