using UnityEngine;

namespace Hardlight.InkKit
{
    /// The Breaker from ink-players-b, built from primitives: a round pink torso with mismatched panels and one
    /// pink eye, a rotary minigun on the left arm, a pile-bunker lance on the right, a twin reactor pack with
    /// jump-jet nozzles, and chunky legs. All animation is procedural and driven by the pilot's state.
    public class Breaker : MonoBehaviour
    {
        // driven by MechPilot each frame
        [HideInInspector] public Vector3 velocity;
        [HideInInspector] public float aimYaw, aimPitch;      // world degrees
        [HideInInspector] public bool firing, grounded = true, jetting;
        [HideInInspector] public float charge;                // 0..1 while the heavy arm winds up
        [HideInInspector] public float strike;                // 1 at the moment of the strike, decays to 0
        /// The body lag's targets integrated over this frame (pitch, roll; degree-seconds), when the driver knows them better than a frame
        /// difference (Hardlight: ActorViews' TickLag integrates each sim tick's acceleration over the visual time the frame covers, so a one-tick
        /// dash leans the same at any frame rate and the lean settles while no tick runs). Null: the lag reads (velocity - last frame's) / dt.
        public Vector2? ExternalLagImpulse;

        public Transform Hips, TorsoYaw, TorsoPitch, ArmL, ArmR, Barrels, Lance, Muzzle, LanceTip;
        public Transform[] Nozzles;
        Transform thighL, thighR, shinL, shinR, footL, footR;

        public float StrideLength = 2.6f;
        public float LegYaw { get; private set; }
        float phase, torsoYawWorld, spin, recoil, lagPitch, lagRoll, bobVel;
        Vector3 lastVel;

        public static Breaker Build(Transform parent)
        {
            var root = new GameObject("Breaker");
            root.transform.SetParent(parent, false);
            var b = root.AddComponent<Breaker>();
            b.Construct();
            return b;
        }

        void Construct()
        {
            var pink = Ink.Mat(Ink.MechPink, Ink.Pink);
            var pinkDeep = Ink.Mat(Ink.MechPinkDeep, Ink.Pink);
            var grey = Ink.Mat(Ink.MechGrey, Ink.Pink);
            var dark = Ink.Mat(Ink.Hex("4f5166"), Ink.Pink);
            var cream = Ink.Mat(Ink.Cream, Ink.Pink);
            var cyan = Ink.Mat(Ink.Hex("8fd3d8"), Ink.Pink);
            var eye = Ink.Glow(Ink.Pink, 2.6f, Ink.Pink);
            var lens = Ink.Mat(Ink.Hex("2b1d2c"), Ink.Pink);

            Hips = Ink.Pivot(transform, "Hips", new Vector3(0, 1.55f, 0));
            Ink.Box(Hips, Vector3.zero, new Vector3(1.05f, 0.45f, 0.75f), dark);
            Ink.Box(Hips, new Vector3(0, -0.15f, 0.3f), new Vector3(0.5f, 0.35f, 0.3f), grey);
            thighL = Leg(Hips, -1, pink, grey, dark, cream, out shinL, out footL);
            thighR = Leg(Hips, 1, pink, grey, dark, cream, out shinR, out footR);

            TorsoYaw = Ink.Pivot(Hips, "TorsoYaw", new Vector3(0, 0.25f, 0));
            TorsoPitch = Ink.Pivot(TorsoYaw, "TorsoPitch", Vector3.zero);
            var body = Ink.Pivot(TorsoPitch, "Body", new Vector3(0, 0.75f, 0));
            Ink.Ball(body, Vector3.zero, new Vector3(1.75f, 1.55f, 1.6f), pink);
            Ink.Cyl(body, new Vector3(0, -0.35f, 0), 1.55f, 0.35f, grey);                         // waist band
            // mismatched panels riveted on the shell
            Ink.Box(body, new Vector3(0.45f, 0.35f, 0.62f), new Vector3(0.55f, 0.45f, 0.3f), pinkDeep, new Vector3(-18, -28, 6));
            Ink.Box(body, new Vector3(-0.5f, 0.3f, 0.6f), new Vector3(0.45f, 0.5f, 0.3f), grey, new Vector3(-15, 30, -4));
            Ink.Box(body, new Vector3(0.55f, -0.15f, 0.55f), new Vector3(0.3f, 0.25f, 0.25f), cyan, new Vector3(0, -35, 0));
            Ink.Box(body, new Vector3(-0.15f, 0.72f, 0.15f), new Vector3(0.9f, 0.25f, 0.8f), pinkDeep, new Vector3(-10, 0, 0));
            Ink.Box(body, new Vector3(-0.62f, -0.2f, 0.4f), new Vector3(0.35f, 0.3f, 0.35f), cream, new Vector3(0, 35, 0));
            // the eye: a dark socket, a pink lens ring and a glowing core
            Ink.Cyl(body, new Vector3(0, 0.05f, 0.74f), 0.62f, 0.22f, dark, new Vector3(90, 0, 0));
            Ink.Cyl(body, new Vector3(0, 0.05f, 0.84f), 0.48f, 0.06f, eye, new Vector3(90, 0, 0));
            Ink.Cyl(body, new Vector3(0, 0.05f, 0.86f), 0.3f, 0.06f, lens, new Vector3(90, 0, 0));
            Ink.Cyl(body, new Vector3(0, 0.05f, 0.88f), 0.12f, 0.04f, eye, new Vector3(90, 0, 0));
            // vents and a chest light
            for (int i = 0; i < 3; i++)
                Ink.Box(body, new Vector3(0.0f, -0.42f + i * 0.0f, 0.72f), new Vector3(0.5f - i * 0.12f, 0.05f, 0.06f), dark).transform.localPosition += new Vector3(0, -i * 0.09f, -i * 0.02f);
            // shoulders
            foreach (var s in new[] { -1, 1 })
            {
                Ink.Box(body, new Vector3(s * 0.92f, 0.45f, 0), new Vector3(0.75f, 0.55f, 0.95f), grey, new Vector3(0, 0, s * -14));
                Ink.Box(body, new Vector3(s * 1.0f, 0.62f, 0), new Vector3(0.7f, 0.12f, 0.9f), pink, new Vector3(0, 0, s * -14));
            }
            // reactor pack: two upright cylinders with jet nozzles underneath
            Nozzles = new Transform[2];
            foreach (var s in new[] { -1, 1 })
            {
                Ink.Cyl(body, new Vector3(s * 0.38f, 0.25f, -0.85f), 0.5f, 1.3f, cream);
                Ink.Cyl(body, new Vector3(s * 0.38f, 0.92f, -0.85f), 0.42f, 0.08f, eye);
                Ink.Cyl(body, new Vector3(s * 0.38f, -0.5f, -0.85f), 0.36f, 0.25f, dark);
                Nozzles[s < 0 ? 0 : 1] = Ink.Pivot(body, "Nozzle", new Vector3(s * 0.38f, -0.65f, -0.85f));
            }
            Ink.Box(body, new Vector3(0, 0.25f, -0.72f), new Vector3(0.4f, 0.8f, 0.3f), dark);

            // left arm: the rotary minigun
            ArmL = Ink.Pivot(body, "ArmL", new Vector3(-1.05f, 0.25f, 0.05f));
            Ink.Cyl(ArmL, new Vector3(0, -0.25f, 0), 0.32f, 0.6f, dark);
            var forearmL = Ink.Pivot(ArmL, "ForearmL", new Vector3(-0.05f, -0.55f, 0.1f));
            Ink.Box(forearmL, new Vector3(0, 0, 0.25f), new Vector3(0.55f, 0.55f, 0.9f), pink);
            Ink.Cyl(forearmL, new Vector3(0, 0, 0.85f), 0.62f, 0.5f, grey, new Vector3(90, 0, 0));
            Barrels = Ink.Pivot(forearmL, "Barrels", new Vector3(0, 0, 1.1f));
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                Ink.Cyl(Barrels, new Vector3(Mathf.Cos(a) * 0.17f, Mathf.Sin(a) * 0.17f, 0.55f), 0.11f, 1.1f, dark, new Vector3(90, 0, 0));
            }
            Ink.Cyl(Barrels, new Vector3(0, 0, 0.75f), 0.5f, 0.1f, grey, new Vector3(90, 0, 0));
            Ink.Cyl(Barrels, new Vector3(0, 0, 0.15f), 0.48f, 0.12f, pinkDeep, new Vector3(90, 0, 0));
            Muzzle = Ink.Pivot(forearmL, "Muzzle", new Vector3(0, 0, 2.25f));

            // right arm: the pile bunker, a heavy housing with a lance that drives forward
            ArmR = Ink.Pivot(body, "ArmR", new Vector3(1.05f, 0.25f, 0.05f));
            Ink.Cyl(ArmR, new Vector3(0, -0.25f, 0), 0.34f, 0.6f, dark);
            var forearmR = Ink.Pivot(ArmR, "ForearmR", new Vector3(0.08f, -0.6f, 0.1f));
            Ink.Box(forearmR, new Vector3(0, 0, 0.3f), new Vector3(0.72f, 0.72f, 1.2f), pink);
            Ink.Box(forearmR, new Vector3(0, 0.38f, 0.3f), new Vector3(0.5f, 0.1f, 1.0f), cream);
            Ink.Box(forearmR, new Vector3(0.38f, 0, 0.2f), new Vector3(0.1f, 0.5f, 0.7f), grey);
            Ink.Cyl(forearmR, new Vector3(0, 0, 1.0f), 0.5f, 0.4f, dark, new Vector3(90, 0, 0));
            Lance = Ink.Pivot(forearmR, "Lance", new Vector3(0, 0, 1.15f));
            Ink.Cyl(Lance, new Vector3(0, 0, 0.35f), 0.22f, 0.9f, grey, new Vector3(90, 0, 0));
            Ink.ConeObj(Lance, new Vector3(0, 0, 0.75f), new Vector3(0.32f, 0.85f, 0.32f), Ink.Mat(Ink.Hex("c9c6d3"), Ink.Pink), new Vector3(90, 0, 0));
            LanceTip = Ink.Pivot(Lance, "Tip", new Vector3(0, 0, 1.6f));
        }

        Transform Leg(Transform hips, int s, Material pink, Material grey, Material dark, Material cream, out Transform shin, out Transform foot)
        {
            var thigh = Ink.Pivot(hips, s < 0 ? "ThighL" : "ThighR", new Vector3(s * 0.48f, -0.1f, 0));
            Ink.Ball(thigh, Vector3.zero, Vector3.one * 0.45f, dark);
            Ink.Box(thigh, new Vector3(s * 0.05f, -0.42f, 0), new Vector3(0.42f, 0.75f, 0.5f), grey);
            Ink.Box(thigh, new Vector3(s * 0.1f, -0.38f, 0.05f), new Vector3(0.3f, 0.55f, 0.5f), pink, new Vector3(0, 0, s * 4));
            shin = Ink.Pivot(thigh, "Shin", new Vector3(s * 0.05f, -0.82f, 0));
            Ink.Ball(shin, Vector3.zero, Vector3.one * 0.42f, dark);
            Ink.Box(shin, new Vector3(0, -0.38f, 0), new Vector3(0.52f, 0.75f, 0.58f), grey);
            Ink.Box(shin, new Vector3(0, -0.3f, 0.27f), new Vector3(0.44f, 0.5f, 0.12f), cream, new Vector3(-6, 0, 0));
            Ink.Box(shin, new Vector3(0, 0.02f, 0.22f), new Vector3(0.36f, 0.22f, 0.12f), pink, new Vector3(-20, 0, 0));
            foot = Ink.Pivot(shin, "Foot", new Vector3(0, -0.72f, 0));
            Ink.Box(foot, new Vector3(0, -0.07f, 0.12f), new Vector3(0.62f, 0.22f, 0.95f), dark);
            Ink.Box(foot, new Vector3(0, -0.02f, 0.5f), new Vector3(0.56f, 0.16f, 0.3f), pink, new Vector3(-12, 0, 0));
            return thigh;
        }

        /// The body lag's targets for an acceleration (local: x right, z forward, Breaker units): x pitch, y roll, in degrees.
        public static Vector2 LagTarget(Vector3 localAccel) => new Vector2(Mathf.Clamp(-localAccel.z * 0.6f, -9f, 9f), Mathf.Clamp(localAccel.x * 0.5f, -6f, 6f));

        /// One frame of dt of the body lag that tilts the hips toward target (LagTarget; pitch also leans into the stride). Frame-rate
        /// independent: pitch is a SmoothDamp, roll eases by 1 - exp(-6 dt). Kept separate so a test can run it at any fps.
        public static void LagStep(ref float lagPitch, ref float pitchVel, ref float lagRoll, Vector2 target, float stride, float dt)
        {
            lagPitch = Mathf.SmoothDamp(lagPitch, target.x + stride * 5f, ref pitchVel, 0.18f, Mathf.Infinity, dt);
            lagRoll = Mathf.Lerp(lagRoll, target.y, 1f - Mathf.Exp(-6f * dt));
        }

        /// The walk cycle math, kept separate so it can be tested: returns thigh swing and knee bend (degrees)
        /// for a leg at the given gait phase and stride amount (0 idle, 1 full walk).
        public static Vector2 LegPose(float phase, float stride)
        {
            float swing = Mathf.Sin(phase) * 30f * stride;
            float knee = Mathf.Max(0f, Mathf.Sin(phase + Mathf.PI * 0.5f)) * 52f * stride;
            return new Vector2(swing, knee);
        }

        void LateUpdate()
        {
            float dt = Mathf.Max(Time.deltaTime, 0.0001f);
            var flat = new Vector3(velocity.x, 0, velocity.z);
            float speed = flat.magnitude;

            // legs face the way they walk; walking backwards (relative to the aim) runs the cycle in reverse
            float aimDelta = speed > 0.3f ? Mathf.DeltaAngle(aimYaw, Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg) : 0f;
            bool backwards = Mathf.Abs(aimDelta) > 110f;
            float targetLegYaw = speed > 0.3f ? Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg + (backwards ? 180f : 0f) : LegYaw;
            if (speed <= 0.3f && Mathf.Abs(Mathf.DeltaAngle(LegYaw, aimYaw)) > 60f) targetLegYaw = aimYaw; // shuffle round when the torso twists too far
            LegYaw = Mathf.MoveTowardsAngle(LegYaw, targetLegYaw, 260f * dt);
            transform.rotation = Quaternion.Euler(0, LegYaw, 0);

            float stride = Mathf.Clamp01(speed / 6f);
            if (!grounded) stride = 0f;
            phase += (backwards ? -1f : 1f) * speed / StrideLength * Mathf.PI * dt;
            if (stride < 0.05f) phase = Mathf.MoveTowards(phase, Mathf.Round(phase / Mathf.PI) * Mathf.PI, 4f * dt);

            var l = LegPose(phase, stride);
            var r = LegPose(phase + Mathf.PI, stride);
            float tuck = jetting || !grounded ? 1f : 0f;
            ApplyLeg(thighL, shinL, footL, l, tuck);
            ApplyLeg(thighR, shinR, footR, r, tuck);

            // body: a heavy bob twice per cycle, sway, idle breathing, and lag that tilts against acceleration
            // Hardlight hands over the frame's integrated targets (ExternalLagImpulse, Mac performance plan S3); the Lab, garage and old
            // scenes keep the frame difference
            Vector2 target;
            if (ExternalLagImpulse.HasValue)
            {
                var t = ExternalLagImpulse.Value / dt;
                target = new Vector2(Mathf.Clamp(t.x, -18f, 18f), Mathf.Clamp(t.y, -12f, 12f));   // a catch-up frame may run ahead of real time: at most 2x the lean
            }
            else target = LagTarget(Quaternion.Euler(0, -LegYaw, 0) * ((velocity - lastVel) / dt));
            lastVel = velocity;
            LagStep(ref lagPitch, ref bobVel, ref lagRoll, target, stride, dt);
            float bob = -Mathf.Abs(Mathf.Cos(phase)) * 0.12f * stride + Mathf.Sin(Time.time * 1.6f) * 0.02f * (1 - stride);
            Hips.localPosition = new Vector3(0, 1.55f + bob - tuck * 0.15f, 0);
            Hips.localRotation = Quaternion.Euler(lagPitch + tuck * 10f, 0, Mathf.Sin(phase) * 3f * stride - lagRoll);

            // torso yaw follows the aim with lag; pitch follows the aim more quickly
            torsoYawWorld = Mathf.SmoothDampAngle(torsoYawWorld, aimYaw, ref yawVel, 0.12f);
            TorsoYaw.localRotation = Quaternion.Euler(0, Mathf.DeltaAngle(LegYaw, torsoYawWorld), 0);
            TorsoPitch.localRotation = Quaternion.Euler(Mathf.Clamp(aimPitch, -25f, 30f) * 0.45f - lagPitch, 0, 0);

            // minigun: barrels spin up while firing, kick back each shot
            float spinTarget = firing ? 1800f : 0f;
            spin = Mathf.MoveTowards(spin, spinTarget, (firing ? 3600f : 900f) * dt);
            Barrels.localRotation *= Quaternion.Euler(0, 0, spin * dt);
            recoil = Mathf.MoveTowards(recoil, 0f, 3f * dt);
            float armPitch = Mathf.Clamp(aimPitch, -25f, 30f) * 0.55f;
            ArmL.localRotation = Quaternion.Euler(armPitch - recoil * 6f, 0, 0);
            ArmL.localPosition = new Vector3(-1.05f, 0.25f, 0.05f - recoil * 0.12f);

            // pile bunker: winds back while charging, then the lance drives out on the strike
            float windBack = charge * 38f;
            float punch = strike;
            ArmR.localRotation = Quaternion.Euler(armPitch + windBack - punch * 20f, -charge * 14f + punch * 6f, 0);
            ArmR.localPosition = new Vector3(1.05f, 0.25f, 0.05f - charge * 0.35f + punch * 0.45f);
            Lance.localPosition = new Vector3(0, 0, 1.15f - charge * 0.35f + Mathf.Pow(punch, 0.5f) * 1.3f);
            PoseScenarioMesh(bob, stride);
        }

        float yawVel;

        // ---- the Scenario image-to-3D mesh (art/ink-poc/breaker.glb): one rigid textured mesh, no rig ----
        Transform meshPivot;
        Renderer[] procedural;
        public bool HasScenarioMesh => meshPivot != null;
        public bool UseScenarioMesh { get; private set; }

        /// Loads the GLB from Resources, gives every part InkLit with its baked texture, and scales it to the
        /// procedural mech's height. Returns false if the mesh isn't there (glTFast missing or no file).
        public bool AttachScenarioMesh(float height = 3.7f)
        {
            var prefab = Resources.Load<GameObject>("Hardlight/breaker-retired");
            if (prefab == null) return false;
            procedural = GetComponentsInChildren<Renderer>();
            meshPivot = Ink.Pivot(transform, "ScenarioMesh", Vector3.zero);
            var inst = Instantiate(prefab, meshPivot, false);
            foreach (var r in inst.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    Texture tex = null;
                    if (mats[i] != null)
                        foreach (var prop in new[] { "baseColorTexture", "_BaseMap", "_MainTex" })
                            if (mats[i].HasProperty(prop) && mats[i].GetTexture(prop) != null) { tex = mats[i].GetTexture(prop); break; }
                    var m = new Material(Shader.Find("Hardlight/Kit/InkLit"));
                    m.SetColor("_BaseColor", Color.white);
                    m.SetTexture("_BaseMap", tex);
                    m.SetFloat("_MapSaturation", 1.35f);
                    m.SetFloat("_HatchDensity", 1.4f);
                    m.SetColor("_NetColor", Ink.Pink);
                    mats[i] = m;
                }
                r.sharedMaterials = mats;
            }
            var b = new Bounds(inst.transform.position, Vector3.zero);
            foreach (var r in inst.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
            float s = height / Mathf.Max(0.01f, b.size.y);
            inst.transform.localScale *= s;
            inst.transform.localPosition = new Vector3(-(b.center.x - transform.position.x) * s, -(b.min.y - transform.position.y) * s, -(b.center.z - transform.position.z) * s);
            SetScenarioMesh(false);
            return true;
        }

        public void SetScenarioMesh(bool on)
        {
            if (meshPivot == null) on = false;
            UseScenarioMesh = on;
            if (meshPivot != null) meshPivot.gameObject.SetActive(on);
            if (procedural != null) foreach (var r in procedural) if (r != null) r.enabled = !on;
        }

        void PoseScenarioMesh(float bob, float stride)
        {
            if (!UseScenarioMesh) return;
            // a rigid mesh can only bob, lean and turn: the whole body faces the aim, the walk is a sway
            meshPivot.localPosition = new Vector3(0, bob + Mathf.Abs(Mathf.Sin(phase)) * 0.06f * stride, 0);
            meshPivot.localRotation = Quaternion.Euler(lagPitch * 0.6f, Mathf.DeltaAngle(LegYaw, torsoYawWorld) + MeshYawOffset, Mathf.Sin(phase) * 4f * stride - lagRoll);
        }

        /// The GLB's facing, in degrees, if Tripo exported it turned.
        public float MeshYawOffset;

        public void Kick() => recoil = 1f;

        void ApplyLeg(Transform thigh, Transform shin, Transform foot, Vector2 pose, float tuck)
        {
            thigh.localRotation = Quaternion.Euler(-pose.x - tuck * 35f, 0, 0);
            shin.localRotation = Quaternion.Euler(pose.y + tuck * 60f, 0, 0);
            foot.localRotation = Quaternion.Euler(pose.x * 0.5f - pose.y * 0.4f - tuck * 15f, 0, 0);
        }
    }
}
