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

        static readonly Vector3 TorsoPivot = new Vector3(0.5f, 0f, 0.45f);
        static readonly Vector3 SocketL = new Vector3(0.08f, 0.58f, 0.55f), SocketR = new Vector3(0.92f, 0.58f, 0.55f);
        static readonly Vector3 MinigunPivot = new Vector3(0.75f, 0.85f, 0.14f), BunkerPivot = new Vector3(0.5f, 0.85f, 0.38f);
        static readonly Vector3 LegPivot = new Vector3(0.5f, 0.87f, 0.40f);
        static readonly Vector3 ArmLRest = new Vector3(-1.05f, 0.25f, 0.05f), ArmRRest = new Vector3(1.05f, 0.25f, 0.05f);

        Hardlight.InkKit.Breaker b;
        Renderer[] primitives;
        readonly List<GameObject> parts = new List<GameObject>();
        Transform armL, armR, legL, legR, thighL, thighR, shinL, shinR;
        Transform bunkerMesh, miniMesh;
        Vector3 socketL, socketR, bunkerAt, miniAt;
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
            miniMesh = TripoKit.Mount(armL, mini, yaw[1], MinigunScale, MinigunPivot, Vector3.zero, mMini, "tripo minigun").transform;
            miniAt = miniMesh.localPosition; parts.Add(armL.gameObject);
            armR = PInk.Pivot(b.TorsoPitch, "tripo armR", socketR);
            bunkerMesh = TripoKit.Mount(armR, bun, yaw[2], BunkerScale, BunkerPivot, Vector3.zero, mBun, "tripo bunker").transform;
            bunkerAt = bunkerMesh.localPosition; parts.Add(armR.gameObject);

            // legs: hip pivots under the pelvis, the right one mirrored
            thighL = b.Hips.Find("ThighL"); thighR = b.Hips.Find("ThighR");
            shinL = thighL != null ? thighL.Find("Shin") : null; shinR = thighR != null ? thighR.Find("Shin") : null;
            if (thighL == null || thighR == null || shinL == null || shinR == null) return;
            legL = PInk.Pivot(b.Hips, "tripo legL", new Vector3(-LegX, -0.1f, 0));
            TripoKit.Mount(legL, leg, yaw[3], LegScale, LegPivot, Vector3.zero, mLeg, "tripo leg");
            legR = PInk.Pivot(b.Hips, "tripo legR", new Vector3(LegX, -0.1f, 0));
            legR.localScale = new Vector3(-1, 1, 1);
            TripoKit.Mount(legR, leg, yaw[3], LegScale, LegPivot, Vector3.zero, mLeg, "tripo leg");
            parts.Add(legL.gameObject); parts.Add(legR.gameObject);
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
            if (!on) return;
            // arms follow the rig's: the shoulder sits at the socket plus whatever the rig moved the arm by
            armL.localPosition = socketL + (b.ArmL.localPosition - ArmLRest);
            armL.localRotation = b.ArmL.localRotation;
            // the barrels cannot spin (they are baked in), so a firing gun shudders instead
            Vector3 shake = b.firing ? new Vector3(Mathf.Sin(Time.time * 97f), Mathf.Sin(Time.time * 83f + 1f), 0) * 0.02f : Vector3.zero;
            miniMesh.localPosition = miniAt + shake;

            armR.localPosition = socketR + (b.ArmR.localPosition - ArmRRest);
            armR.localRotation = b.ArmR.localRotation;
            // the pile: the rig drives its lance out along the arm, so the whole bunker mesh slides with it
            bunkerMesh.localPosition = bunkerAt + Vector3.forward * (b.Lance.localPosition.z - 1.15f) * 0.9f;

            PoseLeg(legL, thighL, shinL);
            PoseLeg(legR, thighR, shinR);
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
