using Hardlight.Sim;
using UnityEngine;
using PInk = Hardlight.InkKit.Ink;
using Pal = Hardlight.Runtime.Feel.HlPalette;

namespace Hardlight.Runtime
{
    // The tick drone after art/characters/scuttler: a round red armoured tick on six short legs with one black and yellow hazard band,
    // exactly one eye (a red lamp in a hooded socket at the front) and a closed vented hatch on the back. No gun, no laser. Its legs
    // scurry with its speed; the eye is orange on the hunt and a fast red strobe while it rides a mech. Read from the sim's Enemy.
    public sealed class TickView : MonoBehaviour
    {
        EnemyView host; Transform body; readonly Transform[] legs = new Transform[6]; Renderer eye; Material eyeHunt, eyeLatched; float gait;

        public static TickView Attach(EnemyView host, Enemy e)
        {
            var v = host.gameObject.AddComponent<TickView>(); v.host = host; v.Build(e);
            return v;
        }

        void Build(Enemy e)
        {
            var red = host.RM(Pal.GovRed); var deep = host.RM(Pal.GovRedDeep); var dark = host.RM(Pal.GovDark); var haz = host.RM(RosterLook.Hazard);
            eyeHunt = host.RM(PInk.Orange, true); eyeLatched = host.RM(Pal.GovGlow, true);
            var root = PInk.Pivot(transform, "scale", Vector3.zero); root.localScale = Vector3.one * e.R;
            body = PInk.Pivot(root, "Body", new Vector3(0, 0.55f, 0));
            PInk.Ball(body, Vector3.zero, new Vector3(1.5f, 0.95f, 1.7f), red);                                      // the round shell
            PInk.Cyl(body, new Vector3(0, 0.05f, 0), 1.55f, 0.16f, haz);                                              // the hazard band
            PInk.Cyl(body, new Vector3(0, 0.05f, 0), 1.58f, 0.06f, dark);
            PInk.Box(body, new Vector3(0, 0.12f, 0.72f), new Vector3(0.5f, 0.34f, 0.3f), dark);                       // the hood over its one eye
            eye = PInk.Ball(body, new Vector3(0, 0.08f, 0.82f), Vector3.one * 0.22f, eyeHunt).GetComponent<Renderer>();
            PInk.Box(body, new Vector3(0, 0.46f, -0.3f), new Vector3(0.7f, 0.08f, 0.6f), dark);                       // the closed vented hatch
            for (int i = 0; i < 3; i++) PInk.Box(body, new Vector3(0, 0.51f, -0.15f - i * 0.16f), new Vector3(0.56f, 0.02f, 0.05f), deep);
            for (int i = 0; i < 6; i++)                                                                                 // six short legs
            {
                float side = i % 2 == 0 ? -1 : 1, z = (i / 2 - 1) * 0.5f;
                var hip = PInk.Pivot(body, "leg" + i, new Vector3(side * 0.55f, -0.15f, z));
                PInk.Cyl(hip, new Vector3(side * 0.28f, -0.2f, 0), 0.11f, 0.7f, dark, new Vector3(0, 0, side * 38));
                PInk.Ball(hip, new Vector3(side * 0.5f, -0.45f, 0), Vector3.one * 0.14f, deep);
                legs[i] = hip;
            }
        }

        void LateUpdate()
        {
            var e = host.Last; if (e == null) return;
            bool latched = e.Latch >= 0;
            float speed = new Vector2(e.Vx, e.Vz).magnitude + (e.KnockT > 0 ? 6f : 0f);
            gait += (speed * 1.6f + 3f) * Time.deltaTime;
            for (int i = 0; i < 6; i++) legs[i].localRotation = Quaternion.Euler(Mathf.Sin(gait * 2f + (i % 3) * 2.1f + (i % 2) * Mathf.PI) * 22f * Mathf.Clamp01(speed / 2f + 0.2f), 0, 0);
            body.localPosition = new Vector3(0, 0.55f + Mathf.Abs(Mathf.Sin(gait * 2f)) * 0.06f * Mathf.Clamp01(speed / 3f), 0);
            body.localRotation = Quaternion.Euler(e.Stag > 0 ? 70f : 0f, 0, Mathf.Sin(gait * 2f) * 3f);          // shaken off: it lies on its back for a moment
            // orange on the hunt, a fast red strobe while it rides a mech (this is the cue to dash or smash it off)
            // and for the last TickBeepFrom seconds before it goes off, a hard blink that speeds up and swells with the beeps (the tell: dash, jet or smash it off)
            float fuse = latched ? Mathf.Clamp01((e.T - (HlRoster.TickFuse - HlRoster.TickBeepFrom)) / HlRoster.TickBeepFrom) : 0f;
            bool strobe = latched && Mathf.Sin(Time.time * (18f + 50f * fuse) + e.Id) > 0f;
            eye.sharedMaterial = latched ? (strobe ? eyeLatched : eyeHunt) : eyeHunt;
            eye.transform.localScale = Vector3.one * (latched ? 0.3f + 0.35f * fuse : 0.22f);
            float swell = 1f + 0.22f * fuse * (0.5f + 0.5f * Mathf.Sin(Time.time * (30f + 60f * fuse)));
            body.localScale = Vector3.one * swell;
        }
    }
}
