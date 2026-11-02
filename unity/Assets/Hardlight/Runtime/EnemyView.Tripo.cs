using Hardlight.Sim;
using UnityEngine;
using PInk = Hardlight.InkKit.Ink;

namespace Hardlight.Runtime
{
    // The Tripo ink look of the police walker and the riot drone (art/hardlight/meshes): one rigid mesh each on the same
    // footprint and pivot as the primitive build, which stays underneath (hidden) so F1 can flip back. Government red is in
    // the baked texture. The mesh cannot swing legs or spin rotors, so the walker bobs, rolls and leans with the sim's state
    // and the drone hovers and tilts.
    public sealed partial class EnemyView
    {
        public static float WalkerLength = 1.0f, DroneSpan = 4.0f;    // multiples of the sim's height (walker) and radius (drone)

        Transform tripoRoot, tBody, tTell;
        bool tripoOn, tripoBuilt;
        float tH;

        void TripoInit(Enemy e)
        {
            TripoKit.Register(this);
            tH = Kind == EnemyKind.Drone ? e.R : e.H;
            BuildTripo();
            ApplyTripo(TripoKit.Enabled);
        }

        void OnDestroy() { TripoKit.Unregister(this); }

        void BuildTripo()
        {
            var a = TripoKit.Get(Kind == EnemyKind.Drone ? TripoPart.Drone : TripoPart.Walker);
            if (a == null) return;
            var mat = TripoKit.MakeMaterial(a, PInk.Orange);
            TripoKit.GradeGov(mat);
            if (Elite) mat.SetColor("_BaseColor", new Color(1f, 0.93f, 0.84f));    // an Elite walker is a shade warmer (never the crew's tan), on top of its 1.3 size
            mats.Add(mat);
            tripoRoot = new GameObject("tripo").transform;
            tripoRoot.SetParent(transform, false);
            float yaw = TripoKit.Yaw[(int)(Kind == EnemyKind.Drone ? TripoPart.Drone : TripoPart.Walker)];
            if (Kind == EnemyKind.Drone)
            {
                tBody = PInk.Pivot(tripoRoot, "Body", Vector3.zero);
                TripoKit.Mount(tBody, a, yaw, tH * DroneSpan, new Vector3(0.5f, 0.5f, 0.5f), Vector3.zero, mat, "tripo drone");
            }
            else
            {
                // pivot a little above the middle, so a lean tips the nose, not the whole walker about its feet
                tBody = PInk.Pivot(tripoRoot, "Body", new Vector3(0, tH * 0.4f, 0));
                TripoKit.Mount(tBody, a, yaw, tH * WalkerLength, new Vector3(0.5f, 0f, 0.5f), new Vector3(0, -tH * 0.4f, 0), mat, "tripo walker");
                tTell = PInk.Pivot(tBody, "tell", new Vector3(0, tH * 0.62f, 0));
                PInk.Ball(tTell, Vector3.zero, Vector3.one * tH * 0.16f, M(Feel.HlPalette.GovGlow, true));
                tTell.gameObject.SetActive(false);
            }
            tripoBuilt = true;
        }

        public void ApplyTripo(bool show)
        {
            tripoOn = show && tripoBuilt;
            if (primRoot != null) primRoot.gameObject.SetActive(!tripoOn);
            if (tripoRoot != null) tripoRoot.gameObject.SetActive(tripoOn);
        }

        void RenderTripo(Enemy e, float t, float stag)
        {
            if (Kind == EnemyKind.Drone)
            {
                tBody.localPosition = new Vector3(0, Mathf.Sin(t * 2.1f) * tH * 0.12f, 0);
                tBody.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.3f) * 6f + stag * 25f + (e.KnockT > 0 ? 30 : 0), 0, Mathf.Cos(t * 1.1f) * 6f);
                return;
            }
            float speed = new Vector2(e.Vx, e.Vz).magnitude;
            if (e.State == EState.Charge) speed = HlTune.WalkerChargeSpeed;
            phase += speed * Time.deltaTime * 0.9f;
            float walk = Mathf.Clamp01(speed / 2f);
            float lean = e.State == EState.Tell ? -12f : e.State == EState.Charge ? 18f : 0f;
            tBody.localPosition = new Vector3(0, tH * 0.4f + Mathf.Abs(Mathf.Sin(phase)) * tH * 0.035f * walk, 0);
            tBody.localRotation = Quaternion.Euler(lean - stag * 22f + Mathf.Sin(t * 9f) * stag * 6f + Mathf.Cos(phase * 2f) * 2f * walk, 0, Mathf.Sin(phase) * 3.5f * walk);
            tTell.gameObject.SetActive(e.State == EState.Tell || e.State == EState.Charge);
        }
    }
}
