using Hardlight.Sim;
using UnityEngine;
using PInk = Hardlight.InkKit.Ink;
using Pal = Hardlight.Runtime.Feel.HlPalette;

namespace Hardlight.Runtime
{
    // The wave-3 boss: the police walker's frame built up to 2.5 mech heights (16 m) with armoured shoulders, a ram wedge, smoke stacks,
    // hazard bands and a slam fist, all in government red. Its three phases read from the vents on its flanks: dim red in phase 1,
    // amber in phase 2 (it can slam), white-hot and shaking in phase 3 (it calls ticks). The weak point is a chest core behind two hatch
    // doors: shut until a slam, then the doors slide apart and the core blazes amber-white for as long as the sim's Weak lasts, and a
    // hit anywhere counts double. GDD-D105: the block's shield plates (placeholder) spread in front of the core; the core also opens when a block drops. During the slam's tell the fist rises and a red line runs to the pillar it will tear out. Read from the sim's Enemy.
    public sealed class BossView : MonoBehaviour
    {
        EnemyView host; Transform core, doorL, doorR, arm, rootShake, shield; GameObject[] vents = new GameObject[3]; LineRenderer slamLine, slamRing;
        GameObject platesPlain, platesHot;   // GDD-D105 placeholder: the super-arm's shield plates, dark for a plain block, glowing red for a ricochet block
        float open, raise, spread; int lastPhase;
        float prevOff, offAge = -1f;         // Blackout: a boss shuts off for 3 s and shrugs it: a quick shudder and a flash at the start (GF-2)

        public static BossView Attach(EnemyView host, Enemy e)
        {
            var v = host.gameObject.AddComponent<BossView>(); v.host = host; v.Build(e);
            return v;
        }

        void Build(Enemy e)
        {
            var red = host.RM(Pal.GovRed); var deep = host.RM(Pal.GovRedDeep); var dark = host.RM(Pal.GovDark); var haz = host.RM(RosterLook.Hazard);
            float h = e.H, r = e.R;
            rootShake = PInk.Pivot(transform, "boss kit", Vector3.zero);
            foreach (var s in new[] { -1, 1 })
            {
                PInk.Box(rootShake, new Vector3(s * r * 1.05f, h * 0.7f, 0), new Vector3(r * 0.9f, h * 0.17f, r * 1.3f), deep, new Vector3(0, 0, s * 10));   // armoured shoulders
                PInk.Box(rootShake, new Vector3(s * r * 1.05f, h * 0.7f, r * 0.66f), new Vector3(r * 0.92f, 0.3f, 0.06f), haz);                              // hazard band on each
                PInk.Cyl(rootShake, new Vector3(s * r * 0.5f, h * 0.88f, -r * 0.8f), 0.9f, h * 0.22f, dark);                                                 // smoke stacks
                PInk.Box(rootShake, new Vector3(s * r * 0.55f, h * 0.3f, r * 0.4f), new Vector3(r * 0.7f, 0.45f, r * 0.9f), haz);                            // hazard bands at the knees
            }
            PInk.Box(rootShake, new Vector3(0, h * 0.2f, r * 1.0f), new Vector3(r * 1.8f, h * 0.15f, 1.3f), dark, new Vector3(-12, 0, 0));                  // the ram wedge
            PInk.Box(rootShake, new Vector3(0, h * 0.23f, r * 1.0f + 0.5f), new Vector3(r * 1.7f, 0.2f, 0.2f), host.RM(Pal.GovPale));
            // vents: dim red, amber, white-hot; only the current phase's set is lit
            var colours = new[] { Pal.GovRedDeep, PInk.Hex("ff9a2a"), PInk.Hex("fff0c8") };
            for (int i = 0; i < 3; i++)
            {
                var g = new GameObject("vents" + (i + 1)); g.transform.SetParent(rootShake, false); vents[i] = g;
                var m = host.RM(colours[i], i > 0);
                foreach (var s in new[] { -1, 1 })
                    for (int k = 0; k < 3; k++)
                        PInk.Box(g.transform, new Vector3(s * r * 0.98f, h * (0.5f + k * 0.07f), r * 0.2f), new Vector3(0.12f, h * 0.035f, r * 0.8f), m);
                g.SetActive(i == 0);
            }
            // the weak point: a chest core behind two sliding doors
            var coreMat = host.RM(PInk.Hex("fff0c8"), true);
            core = PInk.Ball(rootShake, new Vector3(0, h * 0.6f, r * 0.9f), Vector3.one * 0.5f, coreMat).transform;
            doorL = PInk.Box(rootShake, new Vector3(-r * 0.3f, h * 0.6f, r * 1.02f), new Vector3(r * 0.62f, h * 0.17f, 0.3f), deep).transform;
            doorR = PInk.Box(rootShake, new Vector3(r * 0.3f, h * 0.6f, r * 1.02f), new Vector3(r * 0.62f, h * 0.17f, 0.3f), deep).transform;
            // the slam fist on a long right arm
            arm = PInk.Pivot(rootShake, "slam arm", new Vector3(r * 1.35f, h * 0.7f, r * 0.2f));
            PInk.Cyl(arm, new Vector3(0, -h * 0.17f, 0), 1.3f, h * 0.34f, deep);
            PInk.Ball(arm, new Vector3(0, -h * 0.36f, 0), Vector3.one * 2.3f, red);
            PInk.Box(arm, new Vector3(0, -h * 0.4f, 0.4f), new Vector3(1.6f, 0.3f, 1.6f), haz);
            // GDD-D105 placeholder (the art thread makes the real model): three plates in front of the chest that spread on the block's tell
            // and cover the core while the block holds; the ricochet set glows red. Read from Enemy.BlockTelling, Blocking and Ricochet.
            shield = PInk.Pivot(rootShake, "block shield", new Vector3(r * 0.35f, h * 0.58f, r * 1.3f));
            platesPlain = new GameObject("plates plain"); platesPlain.transform.SetParent(shield, false);
            platesHot = new GameObject("plates ricochet"); platesHot.transform.SetParent(shield, false);
            var hot = host.RM(RosterLook.Laser, true);
            for (int k = -1; k <= 1; k++)
            {
                var pos = new Vector3(k * r * 0.62f, 0, -Mathf.Abs(k) * 0.5f); var size = new Vector3(r * 0.7f, h * 0.42f, 0.45f); var rot = new Vector3(0, -k * 20f, 0);
                PInk.Box(platesPlain.transform, pos, size, deep, rot);
                PInk.Box(platesHot.transform, pos, size, hot, rot);
            }
            shield.gameObject.SetActive(false);
            slamLine = RosterLook.Line(transform, "slam line", 0.7f);
            slamRing = RosterLook.Line(transform, "slam ring", 0.5f, 32, true);
        }

        void OnDisable() { if (host != null) host.ExtraFlash = 0f; offAge = -1f; prevOff = 0f; }     // a pooled view starts clean

        void LateUpdate()
        {
            var e = host.Last; if (e == null) return;
            if (e.Phase != lastPhase)
            {
                lastPhase = e.Phase;
                for (int i = 0; i < 3; i++) vents[i].SetActive(i == Mathf.Clamp(e.Phase, 1, 3) - 1);
#if UNITY_EDITOR
                Debug.Log($"[boss {e.Id}] phase {e.Phase} at {e.Hp / e.MaxHp:P0} health");
#endif
            }
            float t = Time.time;
            // phase 3 shakes; a roar shakes harder
            float shake = (e.Phase >= 3 ? 0.12f : 0f) + (e.State == EState.Roar ? 0.35f : 0f);
            if (e.Off > 0f && prevOff <= 0f) offAge = 0f;
            prevOff = e.Off;
            float sh = 0f;
            if (offAge >= 0f)
            {
                offAge += Time.deltaTime;
                if (offAge >= Hardlight.Runtime.Feel.OffLook.ShudderSeconds) offAge = -1f;
                else sh = Hardlight.Runtime.Feel.OffLook.Shudder(offAge, Hardlight.Runtime.Feel.FeelSettings.Reduced);
            }
            host.ExtraFlash = offAge >= 0f && offAge < 0.3f ? Hardlight.Runtime.Feel.FeelSettings.Flash(0.6f * (1f - offAge / 0.3f)) : 0f;
            rootShake.localPosition = new Vector3(Mathf.Sin(t * 53f) * shake + sh, 0, Mathf.Cos(t * 47f) * shake);
            // the block (GDD-D105): the plates spread over the tell and stay up for the hold; the arm folds forward behind them
            float want = e.BlockTelling || e.Blocking ? 1f : 0f;
            spread = Mathf.MoveTowards(spread, want, Time.deltaTime * (want > 0f ? 1f / HlRoster.BlockTell : 6f));
            bool showShield = spread > 0.01f;
            if (shield.gameObject.activeSelf != showShield) shield.gameObject.SetActive(showShield);
            if (showShield)
            {
                shield.localScale = new Vector3(spread, 0.3f + 0.7f * spread, 1f);
                platesHot.SetActive(e.Ricochet); platesPlain.SetActive(!e.Ricochet);
            }
            // weak point: the chest core (GDD-D105 hook CoreOpen: after a slam, and for CoreTime after a block drops)
            bool weak = e.CoreOpen;
            open = Mathf.MoveTowards(open, weak ? 1f : 0f, Time.deltaTime * 5f);
            float r = e.R, h = e.H;
            doorL.localPosition = new Vector3(-r * (0.3f + open * 0.45f), h * 0.6f, r * 1.02f);
            doorR.localPosition = new Vector3(r * (0.3f + open * 0.45f), h * 0.6f, r * 1.02f);
            core.localScale = Vector3.one * Mathf.Lerp(0.5f, 2.6f + 0.4f * Mathf.Sin(t * 14f), open);
            // the slam: the fist goes up on the tell, a red line runs to the pillar and a ring marks its base
            bool slam = e.State == EState.Slam;
            raise = Mathf.MoveTowards(raise, slam ? 1f : 0f, Time.deltaTime * (slam ? 2f : 5f));
            arm.localRotation = Quaternion.Euler(-165f * raise - 70f * spread, -35f * spread, 0);
            slamLine.gameObject.SetActive(slam); slamRing.gameObject.SetActive(slam);
            if (slam)
            {
                var from = arm.TransformPoint(0, -h * 0.36f, 0); var to = new Vector3(e.Ax, e.Ay, e.Az);
                slamLine.SetPosition(0, from); slamLine.SetPosition(1, to);
                slamLine.widthMultiplier = 0.5f + 0.4f * (Mathf.Sin(t * 20f) > 0 ? 1f : 0.3f);
                RosterLook.Ring(slamRing, e.Ax, e.Ay - 2f, e.Az, 3.2f + Mathf.Sin(t * 12f) * 0.4f);
            }
        }
    }
}
