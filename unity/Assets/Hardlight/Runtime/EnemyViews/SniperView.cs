using Hardlight.Sim;
using UnityEngine;
using PInk = Hardlight.InkKit.Ink;
using Pal = Hardlight.Runtime.Feel.HlPalette;

namespace Hardlight.Runtime
{
    // The rooftop sniper after art/characters/rooftop-sniper: a lanky two-legged machine (never a soldier), a tall narrow head with three
    // red lamp eyes in a triangle, hazard bands on the shoulders, and a laser rifle longer than its body. The red targeting beam is the
    // tell: thin and flickering while it tracks the mech, thick and steady with a red ring on the ground once it has locked. Read from
    // the sim's Enemy (Wind, Ax..Az); changes no rule.
    public sealed class SniperView : MonoBehaviour
    {
        EnemyView host; Transform root, gun, lamp; float baseScale, landT, squat; bool wasAir; LineRenderer beam, ring; Material lampMat;
        const float RifleLen = 4.2f, Tip = 3.8f;

        public static SniperView Attach(EnemyView host, Enemy e)
        {
            var v = host.gameObject.AddComponent<SniperView>(); v.host = host; v.Build(e);
            return v;
        }

        void Build(Enemy e)
        {
            var gm = host.RM(RosterLook.Gunmetal); var red = host.RM(Pal.GovRed); var deep = host.RM(Pal.GovRedDeep);
            var haz = host.RM(RosterLook.Hazard); var eye = host.RM(Pal.GovGlow, true);
            root = PInk.Pivot(transform, "scale", Vector3.zero); baseScale = e.H / 3.6f; root.localScale = Vector3.one * baseScale;
            PInk.Cyl(root, new Vector3(0, 0.08f, 0), 3.0f, 0.16f, gm);                                              // the roof pad it stands on
            foreach (var s in new[] { -1, 1 })                                                                         // two lanky legs, knees bent back
            {
                PInk.Cyl(root, new Vector3(s * 0.38f, 0.55f, 0.1f), 0.16f, 1.1f, gm, new Vector3(-8, 0, 0));          // shin
                PInk.Ball(root, new Vector3(s * 0.38f, 1.12f, 0.18f), new Vector3(0.3f, 0.26f, 0.3f), deep);          // knee plate
                PInk.Cyl(root, new Vector3(s * 0.34f, 1.55f, 0.02f), 0.16f, 0.9f, gm, new Vector3(10, 0, 0));         // thigh
                PInk.Box(root, new Vector3(s * 0.38f, 0.1f, 0.25f), new Vector3(0.26f, 0.12f, 0.6f), deep);           // foot
            }
            PInk.Box(root, new Vector3(0, 1.95f, 0), new Vector3(0.9f, 0.3f, 0.46f), gm);                            // pelvis
            PInk.Box(root, new Vector3(0, 2.5f, 0), new Vector3(0.62f, 0.95f, 0.42f), red);                            // slim torso plates
            PInk.Box(root, new Vector3(0, 2.5f, -0.24f), new Vector3(0.4f, 0.6f, 0.1f), gm);                           // back pack
            foreach (var s in new[] { -1, 1 })
            {
                PInk.Box(root, new Vector3(s * 0.52f, 2.85f, 0), new Vector3(0.36f, 0.22f, 0.5f), red);                // shoulder plate
                PInk.Box(root, new Vector3(s * 0.52f, 2.85f, 0.255f), new Vector3(0.38f, 0.1f, 0.03f), haz);           // hazard band
                PInk.Cyl(root, new Vector3(s * 0.6f, 2.4f, 0.1f), 0.12f, 0.8f, gm, new Vector3(-20, 0, 0));            // arm
            }
            PInk.Box(root, new Vector3(0, 3.2f, 0.02f), new Vector3(0.32f, 0.68f, 0.34f), gm);                         // tall narrow head
            PInk.Box(root, new Vector3(0, 3.28f, 0.2f), new Vector3(0.22f, 0.5f, 0.04f), deep);                        // face plate
            PInk.Ball(root, new Vector3(-0.07f, 3.4f, 0.23f), Vector3.one * 0.075f, eye);                              // three red lamp eyes in a triangle
            PInk.Ball(root, new Vector3(0.07f, 3.4f, 0.23f), Vector3.one * 0.075f, eye);
            PInk.Ball(root, new Vector3(0, 3.22f, 0.23f), Vector3.one * 0.075f, eye);
            lampMat = host.RM(Pal.GovGlow, true);
            lamp = PInk.Ball(root, new Vector3(0, 3.62f, 0), Vector3.one * 0.14f, lampMat).transform;                  // a slow red pulse so it can be found
            gun = PInk.Pivot(root, "Gun", new Vector3(0.25f, 2.7f, 0.35f));
            PInk.Cyl(gun, new Vector3(0, 0, RifleLen * 0.5f - 0.4f), 0.17f, RifleLen, gm, new Vector3(90, 0, 0));      // the laser rifle, longer than the body
            PInk.Box(gun, new Vector3(0, 0.1f, 0.5f), new Vector3(0.18f, 0.18f, 0.9f), deep);                          // receiver
            PInk.Cyl(gun, new Vector3(0, 0.2f, 1.2f), 0.14f, 0.5f, gm, new Vector3(90, 0, 0));                         // scope
            PInk.Ball(gun, new Vector3(0, 0, Tip), Vector3.one * 0.2f, eye);                                           // muzzle glow
            beam = RosterLook.Line(transform, "laser", 0.1f);
            ring = RosterLook.Line(transform, "lock ring", 0.2f, 28, true);
        }

        // Crouch, leap, land: it squats (the tell), stretches in the air, and squashes on the landing before it stands again.
        void Leap(Enemy e)
        {
            bool jumping = e.State == EState.Jump, air = jumping && e.Crouch <= 0f;
            if (wasAir && !air) landT = 0.28f;
            wasAir = air;
            landT = Mathf.Max(0f, landT - Time.deltaTime);
            float want = 0f;                                                  // + stretched, - squashed
            if (jumping && e.Crouch > 0f) want = -0.38f;                      // crouching
            else if (air) want = 0.16f;                                       // in the air
            else if (landT > 0f) want = -0.3f * landT / 0.28f;               // the landing squash fades
            squat = Mathf.Lerp(squat, want, Time.deltaTime * (want < squat ? 22f : 12f));
            root.localScale = new Vector3(1f - squat * 0.45f, 1f + squat, 1f - squat * 0.45f) * baseScale;
        }

        void LateUpdate()
        {
            var e = host.Last; if (e == null) return;
            lamp.localScale = Vector3.one * (0.14f + 0.05f * Mathf.Sin(Time.time * 3f + e.Id));
            Leap(e);
            bool winding = e.Wind > 0 && !e.Dropping && e.State != EState.Jump;
            bool locked = winding && e.Wind <= HlRoster.SniperLockAt;
            // the rifle swings up or down at what it is aiming at; at rest it points a little down the street
            float pitch = 0.1f;
            if (winding)
            {
                var from = gun.position; var to = new Vector3(e.Ax, e.Ay, e.Az);
                var d = to - from; float h = new Vector2(d.x, d.z).magnitude;
                pitch = -Mathf.Atan2(d.y, Mathf.Max(0.1f, h));
            }
            gun.localRotation = Quaternion.Euler(pitch * Mathf.Rad2Deg, 0, 0);
            beam.gameObject.SetActive(winding); ring.gameObject.SetActive(locked);
            if (!winding) return;
            var tip = gun.TransformPoint(0, 0, Tip); var aim = new Vector3(e.Ax, e.Ay, e.Az);
            beam.SetPosition(0, tip); beam.SetPosition(1, aim);
            // tracking: a thin beam that flickers; locked: thick and steady, with the danger ring on the ground where the shot will land
            float far = Mathf.Clamp(Vector3.Distance(tip, aim) / 30f, 1f, 2.5f);                      // read stronger at distance
            beam.widthMultiplier = (locked ? 0.5f : 0.1f + 0.1f * (Mathf.Sin(Time.time * 40f) > 0 ? 1f : 0.35f)) * far;
            if (locked) { RosterLook.Ring(ring, aim.x, aim.y - (HlRunner.Instance?.Raid?.Move.ChestY ?? HlTune.ChestY) + 0.15f, aim.z, HlRoster.SniperHitR); ring.widthMultiplier = 0.3f; }
        }
    }
}
