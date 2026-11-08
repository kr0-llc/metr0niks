using System.Collections.Generic;
using UnityEngine;
using PInk = Hardlight.InkKit.Ink;

namespace Hardlight.Runtime
{
    // The Breaker in Tripo ink meshes: torso, minigun arm, bunker arm and a leg (mirrored for the second) mounted on the
    // procedural rig's pivots, so Hardlight.InkKit.Breaker's animation (legs and torso apart, lag, recoil, wind-back and pile strike)
    // drives them. The PoC primitives stay under the same rig (hidden) so F1 can flip back. Runs after Breaker's LateUpdate.
    // Sizes are in the rig's own units (the Breaker is 3.7 tall; ActorViews scales it to HlTune.MechHeight).
    [DefaultExecutionOrder(100)]
    public sealed class TripoRig : MonoBehaviour, ITripoView
    {
        // tuning (rig units); public so the look can be nudged from the Editor
        public static float TorsoScale = 2.24f, MinigunScale = 1.55f, BunkerScale = 1.7f, LegScale = 1.9f;
        public static Vector3 TorsoAt = new Vector3(0, -0.25f, 0);
        public static float LegX = 0.4f;
        // v2 split parts (ASSET-033): scales in rig units, pivots as fractions of each mesh's bounds
        public static float LegWiden = 1.3f, ThighScale = 1.0f, ShinScale = 0.92f, HousingScale = 1.55f, BarrelScale = 1.05f;
        static readonly Vector3 ThighHip = new Vector3(0.5f, 0.92f, 0.45f), ShinKnee = new Vector3(0.5f, 0.93f, 0.45f);
        static readonly Vector3 HousingShoulder = new Vector3(0.5f, 0.70f, 0.10f), HousingMuzzle = new Vector3(0.5f, 0.50f, 1.0f), BarrelSeat = new Vector3(0.5f, 0.5f, 0.12f);

        static readonly Vector3 TorsoPivot = new Vector3(0.5f, 0f, 0.45f);
        static readonly Vector3 SocketL = new Vector3(0.08f, 0.58f, 0.55f), SocketR = new Vector3(0.92f, 0.58f, 0.55f);
        static readonly Vector3 MinigunPivot = new Vector3(0.75f, 0.85f, 0.14f), BunkerPivot = new Vector3(0.5f, 0.85f, 0.38f);
        static readonly Vector3 LegPivot = new Vector3(0.5f, 0.87f, 0.40f);
        static readonly Vector3 ArmLRest = new Vector3(-1.05f, 0.25f, 0.05f), ArmRRest = new Vector3(1.05f, 0.25f, 0.05f);

        Hardlight.InkKit.Breaker b;
        Renderer[] primitives;
        readonly List<GameObject> parts = new List<GameObject>();
        Transform armL, armR, legL, legR, thighL, thighR, shinL, shinR;
        Transform bunkerMesh, miniMesh, barrelPivot;
        bool split;
        Vector3 socketL, socketR, bunkerAt, miniAt, barrelAt;
        float kickPhase;
        // look 6: held-pose flinch on a hit (snap, hold 0.08 s, ease out) and squash and stretch on jet and landing
        float flinchT = -1f, flinchSign = 1f, squash, stretch = 1f; bool wasGrounded = true; Vector3 baseScale;
        public void Flinch() { flinchT = 0f; flinchSign = -flinchSign; }
        bool built, on, hideMini, hideBunker;

        public bool Built => built;
        public bool Showing => on;

        public static TripoRig Attach(Hardlight.InkKit.Breaker breaker)
        {
            var r = breaker.gameObject.AddComponent<TripoRig>();
            r.Setup(breaker);
            return r;
        }

        void Setup(Hardlight.InkKit.Breaker breaker)
        {
            b = breaker;
            primitives = b.GetComponentsInChildren<Renderer>(true);
            TripoKit.Register(this);
            Build();
            ApplyTripo(TripoKit.Enabled);
        }

        void OnDestroy() { TripoKit.Unregister(this); }

        void Build()
        {
            var tor = TripoKit.Get(TripoPart.Torso); var mini = TripoKit.Get(TripoPart.Minigun);
            var bun = TripoKit.Get(TripoPart.Bunker); var leg = TripoKit.Get(TripoPart.Leg);
            if (tor == null || mini == null || bun == null || leg == null || b.TorsoPitch == null) return;
            var net = PInk.Pink;
            var mTor = TripoKit.MakeMaterial(tor, net); var mMini = TripoKit.MakeMaterial(mini, net);
            var mBun = TripoKit.MakeMaterial(bun, net); var mLeg = TripoKit.MakeMaterial(leg, net);
            TripoKit.GradeCrew(mTor); TripoKit.GradeCrew(mMini); TripoKit.GradeCrew(mBun); TripoKit.GradeCrew(mLeg);
            var yaw = TripoKit.Yaw;

            // torso on the pitch pivot, bottom centre just under it where the pelvis plate meets the legs
            parts.Add(TripoKit.Mount(b.TorsoPitch, tor, yaw[0], TorsoScale, TorsoPivot, TorsoAt, mTor, "tripo torso"));
            socketL = TripoKit.Point(tor, yaw[0], TorsoScale, TorsoPivot, TorsoAt, SocketL);
            socketR = TripoKit.Point(tor, yaw[0], TorsoScale, TorsoPivot, TorsoAt, SocketR);

            // arms: a pivot at each shoulder socket that copies the rig's arm pose (recoil, wind-back), the mesh hung from its shoulder
            armL = PInk.Pivot(b.TorsoPitch, "tripo armL", socketL);
            var hou = TripoKit.Get(TripoPart.Housing); var bar = TripoKit.Get(TripoPart.Barrels);
            split = hou != null && bar != null && TripoKit.Get(TripoPart.Thigh) != null && TripoKit.Get(TripoPart.Shin) != null;
            if (split)
            {
                var mHou = TripoKit.MakeMaterial(hou, net); var mBar = TripoKit.MakeMaterial(bar, net);
                TripoKit.GradeCrew(mHou); TripoKit.GradeCrew(mBar);
                miniMesh = TripoKit.Mount(armL, hou, yaw[(int)TripoPart.Housing], HousingScale, HousingShoulder, Vector3.zero, mHou, "tripo minigun housing").transform;
                var muzzle = TripoKit.Point(hou, yaw[(int)TripoPart.Housing], HousingScale, HousingShoulder, Vector3.zero, HousingMuzzle);
                barrelPivot = PInk.Pivot(armL, "tripo barrels", muzzle);
                TripoKit.Mount(barrelPivot, bar, yaw[(int)TripoPart.Barrels], BarrelScale, BarrelSeat, Vector3.zero, mBar, "tripo barrel cluster");
                barrelAt = muzzle;
            }
            else miniMesh = TripoKit.Mount(armL, mini, yaw[1], MinigunScale, MinigunPivot, Vector3.zero, mMini, "tripo minigun").transform;
            miniAt = miniMesh.localPosition; parts.Add(armL.gameObject);
            armR = PInk.Pivot(b.TorsoPitch, "tripo armR", socketR);
            bunkerMesh = TripoKit.Mount(armR, bun, yaw[2], BunkerScale, BunkerPivot, Vector3.zero, mBun, "tripo bunker").transform;
            bunkerAt = bunkerMesh.localPosition; parts.Add(armR.gameObject);

            // legs: v2 puts a thigh on each rig hip pivot and a shin on each rig Shin pivot, so the knee folds with the rig's walk cycle;
            // v1's one rigid leg (hip plus half the knee) stays as the fallback
            thighL = b.Hips.Find("ThighL"); thighR = b.Hips.Find("ThighR");
            shinL = thighL != null ? thighL.Find("Shin") : null; shinR = thighR != null ? thighR.Find("Shin") : null;
            if (thighL == null || thighR == null || shinL == null || shinR == null) return;
            var thi = TripoKit.Get(TripoPart.Thigh); var shn = TripoKit.Get(TripoPart.Shin);
            if (split && thi != null && shn != null)
            {
                var mThi = TripoKit.MakeMaterial(thi, net); var mShn = TripoKit.MakeMaterial(shn, net);
                TripoKit.GradeCrew(mThi); TripoKit.GradeCrew(mShn);
                foreach (var side in new[] { -1, 1 })
                {
                    var th = side < 0 ? thighL : thighR; var sh = side < 0 ? shinL : shinR;
                    var hp = PInk.Pivot(th, "tripo thigh", Vector3.zero); var sp = PInk.Pivot(sh, "tripo shin", Vector3.zero);
                    hp.localScale = new Vector3(side * LegWiden, 1, LegWiden * 0.95f); sp.localScale = new Vector3(side * LegWiden, 1, LegWiden * 0.95f);    // wider legs, mirrored on the right (a hero mech stands on stout legs)
                    TripoKit.Mount(hp, thi, yaw[(int)TripoPart.Thigh], ThighScale, ThighHip, Vector3.zero, mThi, "tripo thigh mesh");
                    TripoKit.Mount(sp, shn, yaw[(int)TripoPart.Shin], ShinScale, ShinKnee, Vector3.zero, mShn, "tripo shin mesh");
                    parts.Add(hp.gameObject); parts.Add(sp.gameObject);
                }
            }
            else
            {
                split = false;
                legL = PInk.Pivot(b.Hips, "tripo legL", new Vector3(-LegX, -0.1f, 0));
                TripoKit.Mount(legL, leg, yaw[3], LegScale, LegPivot, Vector3.zero, mLeg, "tripo leg");
                legR = PInk.Pivot(b.Hips, "tripo legR", new Vector3(LegX, -0.1f, 0));
                legR.localScale = new Vector3(-1, 1, 1);
                TripoKit.Mount(legR, leg, yaw[3], LegScale, LegPivot, Vector3.zero, mLeg, "tripo leg");
                parts.Add(legL.gameObject); parts.Add(legR.gameObject);
            }
            built = true;
        }

        public void ApplyTripo(bool show)
        {
            on = show && built;
            if (primitives != null) foreach (var r in primitives) if (r != null) r.enabled = !on;
            foreach (var p in parts) if (p != null) p.SetActive(on);
            RefreshArms();
        }

        // A fitted rail rifle or heavy replaces the weapon on its arm (ItemViews): that arm's Tripo mesh goes, the rig's own arm is shown instead.
        public void ReplaceArms(bool minigun, bool bunker) { hideMini = minigun; hideBunker = bunker; RefreshArms(); }
        void RefreshArms()
        {
            if (miniMesh != null) miniMesh.gameObject.SetActive(on && !hideMini);
            if (barrelPivot != null) barrelPivot.gameObject.SetActive(on && !hideMini);   // v2's split barrel cluster goes with its housing
            if (bunkerMesh != null) bunkerMesh.gameObject.SetActive(on && !hideBunker);
        }

        // Rebuild after the tuning statics change (Editor nudging).
        public void Rebuild()
        {
            foreach (var p in parts) if (p != null) Destroy(p);
            parts.Clear(); built = false;
            Build(); ApplyTripo(TripoKit.Enabled);
        }

        void LateUpdate()
        {
            if (baseScale == Vector3.zero) baseScale = b.transform.localScale;
            float dt = Time.deltaTime;
            if (b.grounded && !wasGrounded) squash = 1f;
            wasGrounded = b.grounded;
            squash = Mathf.MoveTowards(squash, 0f, dt * 4f);
            stretch = Mathf.MoveTowards(stretch, b.jetting ? 1.07f : 1f, dt * 0.6f);
            float sy = stretch - squash * 0.12f, sxz = 1f / Mathf.Sqrt(sy);
            b.transform.localScale = new Vector3(baseScale.x * sxz, baseScale.y * sy, baseScale.z * sxz);
            if (flinchT >= 0f)
            {
                flinchT += dt;
                float k = flinchT < 0.08f ? 1f : 1f - Mathf.Clamp01((flinchT - 0.08f) / 0.3f);
                if (flinchT > 0.38f) flinchT = -1f;
                b.TorsoPitch.localRotation *= Quaternion.Euler(-10f * k, 0, flinchSign * 4f * k);
            }
            if (!on) return;
            // arms follow the rig's: the shoulder sits at the socket plus whatever the rig moved the arm by
            armL.localPosition = socketL + (b.ArmL.localPosition - ArmLRest);
            armL.localRotation = b.ArmL.localRotation;
            if (split)
            {
                // the barrel cluster takes the rig's spin (spun up while firing, spun down over a few tenths of a second); each shot kicks the gun
                // back 0.06 m: snap to the pose, hold it two frames, then ease out (no blend in)
                barrelPivot.localRotation = b.Barrels.localRotation;
                float kick = 0f;
                if (b.firing)
                {
                    kickPhase += Time.deltaTime * 11f; kickPhase -= Mathf.Floor(kickPhase);
                    kick = kickPhase < 0.18f ? 1f : Mathf.Pow(1f - (kickPhase - 0.18f) / 0.82f, 2f);
                }
                var back = Vector3.back * kick * 0.06f;
                miniMesh.localPosition = miniAt + back; barrelPivot.localPosition = barrelAt + back;
            }
            else
            {
                Vector3 shake = b.firing ? new Vector3(Mathf.Sin(Time.time * 97f), Mathf.Sin(Time.time * 83f + 1f), 0) * 0.02f : Vector3.zero;
                miniMesh.localPosition = miniAt + shake;
            }

            armR.localPosition = socketR + (b.ArmR.localPosition - ArmRRest);
            armR.localRotation = b.ArmR.localRotation;
            // the pile: the rig drives its lance out along the arm, so the whole bunker mesh slides with it
            bunkerMesh.localPosition = bunkerAt + Vector3.forward * (b.Lance.localPosition.z - 1.15f) * 0.9f;

            if (!split) { PoseLeg(legL, thighL, shinL); PoseLeg(legR, thighR, shinR); }
        }

        // A rigid leg takes the hip swing plus half the knee bend, so the foot stays near level and the stride still reads.
        static void PoseLeg(Transform leg, Transform thigh, Transform shin)
        {
            float hip = Mathf.DeltaAngle(0, thigh.localEulerAngles.x), knee = Mathf.DeltaAngle(0, shin.localEulerAngles.x);
            leg.localRotation = Quaternion.Euler(hip + knee * 0.5f, 0, 0);
            var p = leg.localPosition; p.y = -0.1f + Mathf.Max(0, knee) / 52f * 0.1f; leg.localPosition = p;
        }
    }
}
