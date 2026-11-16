using Hardlight.Sim;
using UnityEngine;
using PInk = Hardlight.InkKit.Ink;
using Pal = Hardlight.Runtime.Feel.HlPalette;

namespace Hardlight.Runtime
{
    // The Bulwark after art/characters/bulwark: the police walker's body behind a tall red riot shield with hazard bands and a glowing red
    // viewing slit, an open back with exposed machinery and a glowing red power core. The shield is the readable rule: it stands up in
    // front while the sim's Shield is 0, and when a Perfect or a collapse breaks it the plate drops and tilts and flickers until it returns.
    // The bash tell pulls the plate back; the blow thrusts it forward. Read from the sim's Enemy.
    public sealed class BulwarkView : MonoBehaviour
    {
        // The bash telegraph (QA-3): the plate pulls back further and further through the 0.55 s tell (BackMax, was a flat 1.2 m), so the blow reads from the side
        // and from the front; the red fan on the ground is GroundTells'. The break flash is a white-hot slab over the plate for FlashFor seconds.
        public const float BackMax = 2.8f, ThrustOut = 1.0f, FlashFor = 0.22f;
        public static float PlateTarget(EState state, float tLeft, bool broken)
        {
            if (state == EState.Tell) { float p = Mathf.Clamp01(1f - tLeft / HlRoster.BashTell); return -BackMax * (0.35f + 0.65f * p); }
            return state == EState.Recover && !broken ? ThrustOut : 0f;
        }

        Transform flash; float flashT;
        EnemyView host; Transform plate, core; Material coreMat; float lift = 1f, thrust; float wasShield, lastHead, lean;

        public static BulwarkView Attach(EnemyView host, Enemy e)
        {
            var v = host.gameObject.AddComponent<BulwarkView>(); v.host = host; v.Build(e); host.KeepDrawn(v.plate); host.KeepDrawn(v.core);
            return v;
        }

        void Build(Enemy e)
        {
            var red = host.RM(Pal.GovRed); var deep = host.RM(Pal.GovRedDeep); var dark = host.RM(Pal.GovDark); var haz = host.RM(RosterLook.Hazard);
            var slit = host.RM(Pal.GovGlow, true); coreMat = host.RM(Pal.GovGlow, true);
            bool fam = Dressing.LookProfile.Fleet >= 2;                    // the State family (K): the hazard bands are white (bone) on a red shield over a gunmetal body
            if (fam) haz = host.RM(StatePalette.Bone);
            float h = e.H, r = e.R;
            plate = PInk.Pivot(transform, "shield", new Vector3(0, 0, r + 0.7f));                                       // wielded in front, the body shows round it
            PInk.Box(plate, new Vector3(0, h * 0.5f, 0), new Vector3(r * 1.7f, h * 0.78f, 0.45f), red);                  // the slab
            PInk.Box(plate, new Vector3(0, h * 0.5f, 0.24f), new Vector3(r * 1.5f, h * 0.7f, 0.06f), deep);              // inset face
            PInk.Box(plate, new Vector3(0, h * 0.86f, 0.3f), new Vector3(r * 1.1f, 0.22f, 0.05f), slit);                 // the glowing red viewing slit
            foreach (float k in new[] { 0.28f, 0.62f })                                                                  // hazard bands across it
                PInk.Box(plate, new Vector3(0, h * k, 0.3f), new Vector3(r * 1.5f, 0.42f, 0.05f), haz, new Vector3(0, 0, -7));
            PInk.Box(plate, new Vector3(0, h * 0.1f, 0.3f), new Vector3(r * 1.7f, 0.3f, 0.12f), dark);                   // bottom skid
            if (fam) PInk.Box(plate, new Vector3(-r * 0.55f, h * 0.62f, 0.34f), new Vector3(r * 0.34f, h * 0.12f, 0.04f), host.RM(StatePalette.Bone));   // number plate
            flash = PInk.Box(plate, new Vector3(0, h * 0.5f, 0.34f), new Vector3(r * 1.8f, h * 0.84f, 0.06f), host.RM(Color.white, true)).transform; flash.gameObject.SetActive(false);   // the break flash
            core = PInk.Ball(transform, new Vector3(0, h * 0.55f, -r * 0.95f), Vector3.one * 1.1f, coreMat).transform;   // the exposed power core on the open back
            PInk.Box(transform, new Vector3(0, h * 0.55f, -r * 0.8f), new Vector3(r * 1.1f, h * 0.35f, 0.5f), dark);     // the open back's machinery
        }

        void LateUpdate()
        {
            var e = host.Last; if (e == null) return;
            bool broken = e.Shield > 0;
            lift = Mathf.MoveTowards(lift, broken ? 0f : 1f, Time.deltaTime * (broken ? 6f : 4f));
            // bash: pulled back on the tell, thrust out as it lands
            float want = PlateTarget(e.State, e.T, broken);
            thrust = Mathf.Lerp(thrust, want, Time.deltaTime * (want > thrust ? 14f : 8f));
            if (broken && wasShield <= 0f) flashT = FlashFor;                                                           // the shield just broke
            wasShield = e.Shield; flashT = Mathf.Max(0f, flashT - Time.deltaTime);
            flash.gameObject.SetActive(flashT > 0f && (flashT > FlashFor * 0.5f || Mathf.Sin(Time.time * 60f) > 0));
            float flick = broken && e.Shield < 1.2f && Mathf.Sin(Time.time * 30f) > 0 ? 0.8f : 1f;                      // about to come back: it flickers
            plate.localRotation = Quaternion.Euler((1f - lift) * 62f, 0, 0);
            plate.localPosition = new Vector3(0, -(1f - lift) * 0.8f, host.Last.R + 0.7f + thrust);
            plate.localScale = Vector3.one * flick;
            // the core brightens and pulses when the shield is down: the back and the sides are the way in
            float pulse = 1f + (broken ? 0.45f : 0.12f) * Mathf.Sin(Time.time * (broken ? 12f : 3f));
            core.localScale = Vector3.one * 1.1f * pulse;
            // it is slow to turn: the whole slab leans into the turn, more the harder it is turning, so a mech can see it is still coming round
            float dh = Mathf.DeltaAngle(lastHead * Mathf.Rad2Deg, e.Head * Mathf.Rad2Deg) * Mathf.Deg2Rad; lastHead = e.Head;
            float turning = Mathf.Clamp(dh / Mathf.Max(0.001f, Time.deltaTime) / HlRoster.BulwarkTurn, -1.5f, 1.5f);
            lean = Mathf.Lerp(lean, turning * 7f, Time.deltaTime * 6f);
            plate.localRotation *= Quaternion.Euler(thrust * 9f, 0, -lean);                                   // the wind-up rocks the plate back, the blow pitches it forward
            core.localPosition = new Vector3(lean * 0.05f, core.localPosition.y, core.localPosition.z);
        }
    }
}
