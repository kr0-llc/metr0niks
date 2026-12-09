using Hardlight.Sim;
using Metr0niks.Core;
using UnityEngine;

namespace Hardlight.Runtime
{
    // The moving parts of Pack A's mounted items (kr0's board marks, 2026-11-02). A plain view on a Breaker: ItemViews.Mount builds
    // the meshes and hands this component the pivots to drive; the raid binds it (Bind) and every frame it reads the pilot's sim state
    // and poses them. It never writes a rule.
    //   plasma cutter  an energy-cell tube that drains and refills with the meter, a flame that burns while the beam is held
    //   siege mortar   a shoulder turret ring that yaws to the aim point, 360 degrees, above the body and clear of the cockpit
    //   Nanite core    two small repair hands in a chest window: a sway at idle, quick reaching strokes into the energy field while repairing
    public sealed class ItemRig : MonoBehaviour
    {
        // plasma cutter
        public Transform CellFill; public Material CellMat, FlameMat, CoreMat; public Transform Flame, FlameCore;
        // mortar
        public Transform TurretYaw; public GameObject[] Shells;
        // Nanite core
        public Transform[] HandBase, HandElbow, HandPalm; public Transform Field; public Material FieldMat;

        // the rig's own arm primitives that must stay visible when a Tripo ink mesh would have covered them (a replaced weapon arm), and the
        // Tripo mesh of that arm to hide
        public Renderer[] ForceOn;

        Raid raid; int idx = -1;
        float flame, work, turretYaw;
        bool turretInit;

        static readonly Color Full = new Color(1f, 0.62f, 0.2f), Low = new Color(1f, 0.15f, 0.1f), Rest = new Color(0.45f, 0.95f, 1f);
        static readonly Color Green = new Color(0.36f, 1f, 0.54f);

        public void Bind(Raid r, int mechIdx) { raid = r; idx = mechIdx; }

        // Pure poses, so EditMode can read them (no scene).
        public static float HandStroke(float t, float work, int hand)
            => Mathf.Lerp(Mathf.Sin(t * 1.3f + hand * 2f) * 6f, 18f + Mathf.Sin(t * 11f + hand * Mathf.PI) * 34f, work);

        public static Color CellColour(float frac, bool locked, float t)
        {
            if (locked) return Color.Lerp(Low * 0.25f, Rest * 0.9f, frac) * (0.6f + 0.4f * Mathf.Sin(t * 14f));   // empty and refilling: a slow cyan climb with a nervous flicker
            return Color.Lerp(Low, Full, Mathf.Clamp01(frac * 2f));
        }

        void LateUpdate()
        {
            if (ForceOn != null) foreach (var r in ForceOn) if (r != null) r.enabled = true;   // F1 and the Tripo toggle switch every rig primitive off
            Mech m = raid != null && idx >= 0 && idx < raid.Mechs.Count ? raid.Mechs[idx] : null;
            float dt = Time.deltaTime, t = Time.time;
            if (CellFill != null || Flame != null) Plasma(m, dt, t);
            if (TurretYaw != null) Turret(m, dt);
            if (HandBase != null) Hands(m, dt, t);
        }

        void Plasma(Mech m, float dt, float t)
        {
            bool has = m != null && m.Stats.Heavy == HeavyKind.Plasma;
            float frac = has ? Raid.BeamFrac(m, raid.Move) : 1f;   // Sandbox 8b: the raid's PlasmaCap
            if (CellFill != null)
            {
                CellFill.localScale = new Vector3(1f, 1f, Mathf.Max(0.02f, frac));
                if (CellMat != null) CellMat.SetColor("_EmissionColor", CellColour(frac, has && m.BeamLock, t) * 2.6f);
            }
            bool on = has && m.Beaming && !m.Dead;
            flame = Mathf.MoveTowards(flame, on ? 1f : 0f, (on ? 10f : 7f) * dt);
            if (Flame != null)
            {
                Flame.gameObject.SetActive(flame > 0.02f);
                if (FlameCore != null) FlameCore.gameObject.SetActive(flame > 0.02f);
                float flick = 0.85f + 0.15f * Mathf.Sin(t * 53f) + 0.1f * Mathf.Sin(t * 97f);
                Flame.localScale = new Vector3(0.5f * (0.8f + 0.2f * flick), 3.2f * flame * flick, 0.5f * (0.8f + 0.2f * flick));
                if (FlameCore != null) FlameCore.localScale = new Vector3(0.26f, 2.4f * flame * flick, 0.26f);
            }
        }

        void Turret(Mech m, float dt)
        {
            bool has = m != null && m.Stats.Active == ActiveKind.Mortar;
            if (has && !m.Dead)
            {
                float ex = m.AimX - m.X, ez = m.AimZ - m.Z;
                if (ex * ex + ez * ez > 1f)
                {
                    float want = Mathf.Atan2(ex, ez) * Mathf.Rad2Deg;
                    if (!turretInit) { turretYaw = want; turretInit = true; }
                    turretYaw = Mathf.MoveTowardsAngle(turretYaw, want, 520f * dt);   // free to the cursor, all the way round
                }
            }
            TurretYaw.rotation = Quaternion.Euler(0f, turretYaw, 0f);
            if (Shells != null && has) foreach (var s in Shells) if (s != null) s.SetActive(m.AbilCd <= 0f);   // loaded when ready
        }

        void Hands(Mech m, float dt, float t)
        {
            bool has = m != null && m.Stats.Nanite;
            bool repairing = has && !m.Dead && m.UnhitT >= raid.Move.NaniteDelay && m.Armor < m.MaxArmor - 1e-3f;
            work = Mathf.MoveTowards(work, repairing ? 1f : 0f, 3.5f * dt);
            for (int i = 0; i < HandBase.Length; i++)
            {
                float a = HandStroke(t, work, i), dir = i == 0 ? 1f : -1f;   // the left hand reaches along +x, the right along -x
                HandBase[i].localRotation = Quaternion.Euler(0, 0, dir * (a + 8f));
                if (HandElbow[i] != null) HandElbow[i].localRotation = Quaternion.Euler(0, 0, -dir * (a * 0.7f + 14f * work));
                if (HandPalm[i] != null) HandPalm[i].localRotation = Quaternion.Euler(0, 0, dir * Mathf.Sin(t * 17f + i) * 14f * work);
            }
            if (Field != null)
            {
                float pulse = 1f + (0.06f + 0.12f * work) * Mathf.Sin(t * (2f + 8f * work));
                Field.localScale = new Vector3(0.4f, 0.28f, 0.12f) * pulse;
                if (FieldMat != null) FieldMat.SetColor("_EmissionColor", Green * (1.1f + 1.8f * work + 0.3f * Mathf.Sin(t * 2.2f)));
            }
        }
    }
}
