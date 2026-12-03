using System.Collections.Generic;
using Hardlight.InkKit;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.Rendering;
using PInk = Hardlight.InkKit.Ink;
using Pal = Hardlight.Runtime.Feel.HlPalette;
using SniperLaser = Hardlight.Runtime.Feel.SniperLaser;

namespace Hardlight.Runtime
{
    // The rooftop sniper, rebuilt 2026-11-07 against the canon turnaround (art/characters/rooftop-sniper/canon/turnaround-v1.jpg,
    // ASSET-007): a lanky two-legged machine, never a soldier. Proportions are read off the front view (3.6 rig units tall, scaled to
    // the sim's height): a hammer head on a ribbed neck, a red crest swept back over a gunmetal face with three big red eyes; wide red
    // pauldrons with black and yellow hazard trim; a narrow red chest over a ribbed gunmetal waist; big red thighs, red knee caps,
    // long thin gunmetal shins and pointed feet; a twin-barrel rifle about 80% of its height with a red light on the receiver.
    // Legs and arms are two-bone chains solved each frame (SniperPose), so the crouch before a hop bends the knees, the hop tucks the
    // feet, the landing sinks into the hips, and both hands stay on the rifle while it ports across the body at rest and comes up to
    // the shoulder to aim. The red beam from the muzzle is the tell (thin and flickering while tracking, thick and solid with a dot on the chest once
    // locked). A shut-off sniper (Blackout) slumps with its rifle down. Read from the sim's Enemy; changes no rule.
    public sealed class SniperView : MonoBehaviour
    {
        // rig units (the figure is RigHeight tall; root scale = e.H / RigHeight)
        public const float RigHeight = 3.6f, HipY = 1.83f, Thigh = 0.86f, Shin = 0.9f, UpperArm = 0.6f, Forearm = 0.62f;
        public const float Tip = 2.2f;                                         // the muzzle, along the gun's +Z from the grip
        static readonly Vector3 HipAt = new Vector3(0.21f, -0.06f, 0f), FootAt = new Vector3(0.38f, 0.09f, 0.04f);
        static readonly Vector3 ShoulderAt = new Vector3(0.47f, 0.8f, 0.02f);
        static readonly Vector3 GunRest = new Vector3(0.14f, 0.4f, 0.3f), GunAim = new Vector3(0.2f, 0.74f, 0.24f);
        static readonly Vector3 GripR = new Vector3(0f, -0.1f, 0f), GripL = new Vector3(0f, -0.08f, 0.66f);

        // The telegraph (QA-3): the beam thickens through the whole wind-up and is full width ThickAt seconds before the shot (it was only at the lock,
        // 0.35 s out), and (GDD-D118) the laser lands as a dot on the target's chest; the floor ring is gone (SniperLaser).
        public const float ThickAt = 0.8f, ThinWidth = 0.1f, ThickWidth = 0.5f;
        public static float Progress(float wind) => Mathf.Clamp01((HlRoster.SniperWind - wind) / Mathf.Max(0.01f, HlRoster.SniperWind - ThickAt));   // 0 at the tell, 1 at ThickAt
        public static float BeamWidth(float wind, bool flicker)
        {
            float p = Progress(wind); p = p * p;
            float thin = ThinWidth * (flicker ? 1f : 0.55f);
            return Mathf.Lerp(thin, ThickWidth, p);
        }

        // Far perches read as a speck (Foundry op 2 verify: three snipers 40 m out in a 767 px capture): the receiver's red lamp grows with the lens
        // distance, so a perched sniper is a red point you can find. View only.
        public const float GlintFrom = 35f, GlintMax = 3.5f;
        public static float GlintScale(float lensDistance) => Mathf.Clamp(lensDistance / GlintFrom, 1f, GlintMax);

        // kr0 report d5f062a6: snipers are hard to see. A thin red ping column stands over a live sniper (a perch you can find from the street), grows with
        // lens distance, thickens and pulses while it aims. View only; reduced effects keep it steady and does not pulse.
        public const float BeaconHeight = 16f, BeaconBase = 0.18f, BeaconAimMul = 2.2f, BeaconMax = 3.5f;
        public static float BeaconWidth(float lensDistance, bool aiming, bool reduced, float time)
        {
            float w = BeaconBase * Mathf.Clamp(lensDistance / GlintFrom, 1f, BeaconMax);
            if (aiming) w *= BeaconAimMul * (reduced ? 1f : 1f + 0.25f * Mathf.Sin(time * 24f));
            return w;
        }

        EnemyView host; LineRenderer beacon; Transform root, hips, head, gun, lamp; float baseScale, landT, drop, aimW, slump; bool wasAir;
        readonly Transform[] thigh = new Transform[2], shin = new Transform[2], foot = new Transform[2], upper = new Transform[2], fore = new Transform[2];
        LineRenderer beam, dot;

        public static SniperView Attach(EnemyView host, Enemy e)
        {
            var v = host.gameObject.AddComponent<SniperView>(); v.host = host; v.Build(e);
            return v;
        }

        void Build(Enemy e)
        {
            // The primitives are laid out once per run and baked into one skinned mesh (SniperBake); every later sniper only makes the pivots,
            // the bones, and skips the 54 CreatePrimitive calls.
            bool mk = !SniperBake.Ready;
            GameObject Box(Transform p, Vector3 pos, Vector3 size, Material m, Vector3 euler = default) => mk ? PInk.Box(p, pos, size, m, euler) : null;
            GameObject Ball(Transform p, Vector3 pos, Vector3 size, Material m, Vector3 euler = default) => mk ? PInk.Ball(p, pos, size, m, euler) : null;
            GameObject Cyl(Transform p, Vector3 pos, float d, float len, Material m, Vector3 euler = default) => mk ? PInk.Cyl(p, pos, d, len, m, euler) : null;
            var gm = host.RM(RosterLook.Gunmetal); var red = host.RM(Pal.GovRed); var deep = host.RM(Pal.GovRedDeep);
            var dark = host.RM(Pal.GovDark); var haz = host.RM(RosterLook.Hazard); var black = host.RM(PInk.Ink0);
            var eye = host.RM(Pal.GovGlow, true);
            bool fam = Dressing.LookProfile.Fleet >= 2;                    // the State family (K): bone number plates and grey shin guards on the gunmetal; red and hazard stay
            var bone = fam ? host.RM(StatePalette.Bone) : gm; var grey = fam ? host.RM(StatePalette.Grey) : gm;
            root = PInk.Pivot(transform, "scale", Vector3.zero); baseScale = e.H / RigHeight; root.localScale = Vector3.one * baseScale;

            // legs: thigh and shin chains on the root, so the hips can sink while the feet stay planted
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1 : 1;
                thigh[i] = PInk.Pivot(root, "thigh", Vector3.zero);
                Ball(thigh[i], new Vector3(0, 0, 0), Vector3.one * 0.2f, gm);                                  // hip joint
                Ball(thigh[i], new Vector3(s * 0.02f, Thigh * 0.48f, 0.02f), new Vector3(0.28f, Thigh * 0.95f, 0.3f), red);   // the big rounded red thigh
                Ball(thigh[i], new Vector3(s * 0.15f, Thigh * 0.5f, 0f), new Vector3(0.05f, 0.22f, 0.16f), dark);           // side port
                shin[i] = PInk.Pivot(root, "shin", Vector3.zero);
                Ball(shin[i], Vector3.zero, Vector3.one * 0.17f, gm);                                         // knee joint
                Ball(shin[i], new Vector3(0, 0.02f, 0.11f), new Vector3(0.22f, 0.24f, 0.14f), red);           // red knee cap
                Box(shin[i], new Vector3(0, Shin * 0.24f, 0.03f), new Vector3(0.15f, Shin * 0.36f, 0.15f), grey);   // shin guard
                if (fam) Box(thigh[i], new Vector3(s * 0.02f, Thigh * 0.5f, 0.155f), new Vector3(0.1f, 0.15f, 0.02f), bone);   // bone number plate on the thigh
                Cyl(shin[i], new Vector3(0, Shin * 0.6f, 0), 0.09f, Shin * 0.75f, gm);                       // long thin shin
                Ball(shin[i], new Vector3(0, Shin, 0), Vector3.one * 0.11f, dark);                           // ankle
                foot[i] = PInk.Pivot(root, "foot", Vector3.zero);
                Box(foot[i], new Vector3(0, -0.05f, 0.14f), new Vector3(0.13f, 0.08f, 0.36f), gm);            // pointed foot
                Box(foot[i], new Vector3(0, -0.06f, 0.34f), new Vector3(0.08f, 0.06f, 0.14f), dark, new Vector3(12, 0, 0));
                Box(foot[i], new Vector3(0, -0.06f, -0.1f), new Vector3(0.08f, 0.06f, 0.12f), dark);          // heel spur
            }

            // everything above the hips hangs from one pivot, so the crouch and the landing sink the whole upper body
            hips = PInk.Pivot(root, "hips", new Vector3(0, HipY, 0));
            Box(hips, new Vector3(0, -0.02f, 0), new Vector3(0.5f, 0.26f, 0.34f), red);                       // pelvis
            Box(hips, new Vector3(0, -0.14f, 0.15f), new Vector3(0.26f, 0.24f, 0.08f), red, new Vector3(-10, 0, 0));   // groin plate
            Cyl(hips, new Vector3(0, 0.26f, 0), 0.15f, 0.36f, dark);                                          // spine
            for (int k = 0; k < 3; k++) Cyl(hips, new Vector3(0, 0.14f + k * 0.1f, 0), 0.32f - k * 0.02f, 0.06f, gm);   // ribbed waist
            Box(hips, new Vector3(0, 0.43f, 0), new Vector3(0.5f, 0.16f, 0.36f), gm);                         // rib cage
            Box(hips, new Vector3(0, 0.66f, 0.01f), new Vector3(0.62f, 0.38f, 0.4f), red, new Vector3(-4, 0, 0));      // red chest
            Box(hips, new Vector3(0, 0.62f, 0.2f), new Vector3(0.28f, 0.14f, 0.04f), bone);                   // chest plate (bone stencil under the family)
            foreach (var s in new[] { -1, 1 }) Box(hips, new Vector3(s * 0.2f, 0.72f, 0.215f), new Vector3(0.12f, 0.03f, 0.02f), eye);   // chest slit lights
            Box(hips, new Vector3(0, 0.64f, -0.24f), new Vector3(0.38f, 0.4f, 0.12f), gm);                    // back pack
            Box(hips, new Vector3(0, 0.6f, -0.305f), new Vector3(0.12f, 0.22f, 0.02f), dark);                 // vent
            Box(hips, new Vector3(0, 0.88f, 0), new Vector3(0.36f, 0.08f, 0.3f), gm);                         // collar
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1 : 1;
                Ball(hips, new Vector3(s * 0.45f, 0.78f, 0.02f), Vector3.one * 0.18f, gm);                    // shoulder joint
                var pd = mk ? PInk.Pivot(hips, "pauldron", new Vector3(s * 0.5f, 0.9f, 0f), new Vector3(0, 0, -s * 12f)) : null;   // only the bake needs it
                Box(pd, Vector3.zero, new Vector3(0.42f, 0.24f, 0.46f), red);                                 // wide red pauldron
                Box(pd, new Vector3(s * 0.05f, -0.15f, 0), new Vector3(0.34f, 0.08f, 0.4f), deep);            // its lip
                for (int k = 0; k < 5; k++)                                                                         // hazard trim along the outer top edge
                    Box(pd, new Vector3(s * 0.2f, 0.1f, -0.18f + k * 0.09f), new Vector3(0.05f, 0.07f, 0.09f), k % 2 == 0 ? haz : black);
                upper[i] = PInk.Pivot(hips, "upper arm", Vector3.zero);
                Cyl(upper[i], new Vector3(0, UpperArm * 0.5f, 0), 0.11f, UpperArm, gm);
                Ball(upper[i], new Vector3(0, UpperArm, 0), Vector3.one * 0.14f, dark);                       // elbow
                fore[i] = PInk.Pivot(hips, "forearm", Vector3.zero);
                Cyl(fore[i], new Vector3(0, Forearm * 0.5f, 0), 0.1f, Forearm, gm);                           // forearm strut
                Box(fore[i], new Vector3(0, Forearm * 0.42f, 0.02f), new Vector3(0.17f, Forearm * 0.62f, 0.17f), red);   // red forearm guard (a plate, not an oval)
                Box(fore[i], new Vector3(0, Forearm * 0.95f, 0), new Vector3(0.12f, 0.12f, 0.1f), dark);      // hand
            }

            // the hammer head on a ribbed neck: a red crest swept back over a gunmetal face with side lobes and three big red eyes
            Cyl(hips, new Vector3(0, 1.02f, 0.02f), 0.1f, 0.26f, dark);
            for (int k = 0; k < 3; k++) Cyl(hips, new Vector3(0, 0.95f + k * 0.07f, 0.02f), 0.16f, 0.03f, gm);
            head = PInk.Pivot(hips, "head", new Vector3(0, 1.14f, 0.03f));
            // the hammer head (canon side view): a wide gunmetal block running back from the face, with round lobes at the sides,
            // and the red crest swept back along its top as part of the same silhouette, rising to a fin at the back
            Box(head, new Vector3(0, 0.13f, -0.06f), new Vector3(0.44f, 0.26f, 0.52f), gm);                   // hammer block
            foreach (var s in new[] { -1, 1 }) Ball(head, new Vector3(s * 0.23f, 0.12f, 0.03f), new Vector3(0.18f, 0.2f, 0.28f), gm);   // side lobes
            Box(head, new Vector3(0, 0.29f, -0.1f), new Vector3(0.4f, 0.12f, 0.56f), red, new Vector3(-6, 0, 0)); // red crest along the top
            Box(head, new Vector3(0, 0.33f, -0.36f), new Vector3(0.3f, 0.14f, 0.18f), red, new Vector3(-22, 0, 0));   // swept-back fin
            Box(head, new Vector3(0, 0.235f, 0.205f), new Vector3(0.34f, 0.05f, 0.04f), deep);                // brow where crest meets face
            var lens = InkVolumeFactory.Lit(Pal.GovGlow, Pal.GovGlow * 4f, PInk.Orange); host.Track(lens);        // brighter than the trim lights (its own cached material: the trim lights keep x2.2)
            Cyl(head, new Vector3(0, 0.13f, 0.2f), 0.17f, 0.04f, black, new Vector3(90, 0, 0));              // eye socket
            Ball(head, new Vector3(0, 0.13f, 0.23f), Vector3.one * 0.13f, lens);                               // three big red eyes
            foreach (var s in new[] { -1, 1 }) Ball(head, new Vector3(s * 0.24f, 0.12f, 0.17f), Vector3.one * 0.11f, lens);
            lamp = PInk.Pivot(head, "lamp", new Vector3(0, 0.43f, -0.42f));                                         // a slow red pulse on the crest so it can be found (a pivot: Pose scales it)
            Ball(lamp, Vector3.zero, Vector3.one * LampSize, eye);

            // the rifle: grip at the pivot, +Z forward; stock, receiver with its red light, scope, twin barrels, muzzle
            gun = PInk.Pivot(hips, "Gun", GunRest);
            Box(gun, new Vector3(0, -0.02f, -0.42f), new Vector3(0.1f, 0.16f, 0.42f), gm);                    // stock
            Box(gun, new Vector3(0, -0.04f, -0.64f), new Vector3(0.11f, 0.2f, 0.05f), dark);                  // butt plate
            Box(gun, new Vector3(0, 0.02f, 0.18f), new Vector3(0.13f, 0.2f, 0.84f), gm);                      // receiver
            Box(gun, new Vector3(0, 0.04f, 0.26f), new Vector3(0.145f, 0.04f, 0.34f), eye);                   // red light strip
            Box(gun, new Vector3(0, -0.12f, -0.02f), new Vector3(0.07f, 0.14f, 0.08f), dark, new Vector3(15, 0, 0));   // pistol grip
            Cyl(gun, new Vector3(0, 0.17f, 0.16f), 0.08f, 0.52f, dark, new Vector3(90, 0, 0));                // scope
            foreach (var z in new[] { 0f, 0.3f }) Box(gun, new Vector3(0, 0.13f, z), new Vector3(0.04f, 0.06f, 0.04f), gm);
            Cyl(gun, new Vector3(0, 0.09f, 1.3f), 0.08f, 1.5f, gm, new Vector3(90, 0, 0));                    // twin barrels, a clear gap between
            Cyl(gun, new Vector3(0, -0.09f, 1.3f), 0.08f, 1.5f, gm, new Vector3(90, 0, 0));
            foreach (var z in new[] { 0.75f, 1.55f }) Box(gun, new Vector3(0, 0f, z), new Vector3(0.11f, 0.3f, 0.06f), dark);   // barrel clamps
            foreach (var y in new[] { -0.09f, 0.09f }) Box(gun, new Vector3(0, y, 2.08f), new Vector3(0.11f, 0.11f, 0.12f), dark);   // a brake on each barrel
            Ball(gun, new Vector3(0, 0f, Tip), Vector3.one * 0.13f, eye);                                     // muzzle glow, where the beam starts

            SniperBake.Skin(root, new[] { thigh[0], thigh[1], shin[0], shin[1], foot[0], foot[1], upper[0], upper[1], fore[0], fore[1], hips, head, gun, lamp });
            beam = RosterLook.Line(transform, "laser", 0.1f);
            beacon = RosterLook.Line(transform, "perch ping", BeaconBase);
            dot = RosterLook.Line(transform, "laser dot", 0.4f); dot.numCapVertices = 8;         // GDD-D118: a round dot where the laser lands on the body (no floor ring)
        }

        // Crouch, leap, land: the hips sink before the leap (the tell), the feet tuck in the air, the landing sinks and recovers.
        void Leap(Enemy e, out bool air)
        {
            bool jumping = e.State == EState.Jump; air = jumping && e.Crouch <= 0f;
            if (wasAir && !air) landT = 0.28f;
            wasAir = air;
            landT = Mathf.Max(0f, landT - Time.deltaTime);
            float want = 0f;                                                   // how far the hips sink (rig units)
            if (jumping && e.Crouch > 0f) want = 0.5f;                         // crouching
            else if (landT > 0f) want = 0.42f * landT / 0.28f;                 // the landing sink fades
            if (e.Off > 0f) want = Mathf.Max(want, 0.18f);                     // shut off: it sags
            drop = Mathf.Lerp(drop, want, Time.deltaTime * (want > drop ? 22f : 10f));
            float stretch = air ? 1.06f : 1f;                                  // a drawn stretch in the air
            root.localScale = new Vector3(baseScale / Mathf.Sqrt(stretch), baseScale * stretch, baseScale / Mathf.Sqrt(stretch));
        }

        void LateUpdate() => Pose();

        public const float LampSize = 0.08f;

        /// A pooled sniper starts a new life with no crouch, aim or slump left over.
        public void ResetState()
        {
            landT = 0f; drop = 0f; aimW = 0f; slump = 0f; wasAir = false;
            if (root != null) root.localScale = Vector3.one * baseScale;
            if (beam != null) beam.gameObject.SetActive(false);
            if (beacon != null) beacon.gameObject.SetActive(false);
            if (dot != null) dot.gameObject.SetActive(false);
        }

        // The laser and its dot are up through the whole wind-up (tracking and locked), not only once locked (QA-3).
        public static bool Winding(Enemy e) => e.Wind > 0 && !e.Dropping && e.State != EState.Jump && e.Off <= 0f;
        public bool DotShown => dot != null && dot.gameObject.activeSelf;
        public Vector3 DotAt { get; private set; }
        public bool BeamBlocked { get; private set; }
        public float BeamWidthNow => beam != null ? beam.widthMultiplier : 0f;
        public bool BeamShown => beam != null && beam.gameObject.activeSelf;

        // One frame of the pose from the sim's last state (LateUpdate; the tests call it directly).
        public void Pose()
        {
            var e = host.Last; if (e == null) return;
            var cam = Camera.main;
            float glint = cam != null ? GlintScale(Vector3.Distance(cam.transform.position, transform.position)) : 1f;
            lamp.localScale = Vector3.one * (1f + 0.375f * Mathf.Sin(Time.time * 3f + e.Id)) * glint;   // 0.08 +- 0.03 of the baked lamp, larger when far
            Leap(e, out bool air);
            bool winding = Winding(e);
            bool locked = winding && e.Wind <= HlRoster.SniperLockAt;
            if (beacon != null)
            {
                bool on = e.Alive && e.Off <= 0f; beacon.gameObject.SetActive(on);
                if (on)
                {
                    var b0 = transform.position + Vector3.up * Mathf.Max(1f, e.H);
                    beacon.SetPosition(0, b0); beacon.SetPosition(1, b0 + Vector3.up * BeaconHeight);
                    beacon.widthMultiplier = BeaconWidth(cam != null ? Vector3.Distance(cam.transform.position, transform.position) : 0f, winding, Feel.FeelSettings.Reduced, Time.time);
                }
            }
            slump = Mathf.MoveTowards(slump, e.Off > 0f ? 1f : 0f, Time.deltaTime * 3f);
            aimW = Mathf.MoveTowards(aimW, winding ? 1f : 0f, Time.deltaTime * 5f);

            // body: hips sink, the upper body leans in over the rifle while aiming, recoils on a stagger, sags when shut off
            float stag = e.Stag > 0 ? 1f : 0f;
            hips.localPosition = new Vector3(0, HipY - drop, -drop * 0.15f);
            hips.localRotation = Quaternion.Euler(3f * aimW + 10f * slump - 12f * stag + 14f * drop, 0, 0);
            head.localRotation = Quaternion.Euler(22f * slump, 0, 0);
            Legs(air);

            // the rifle ports across the body at rest and comes up to the shoulder to aim; it points at what it aims at
            var restRot = Quaternion.Euler(22f + 25f * slump, -34f, 8f);
            var aimRot = restRot;
            if (winding)
            {
                var d = hips.InverseTransformDirection(new Vector3(e.Ax, e.Ay, e.Az) - gun.position);
                if (d.sqrMagnitude > 1e-4f) aimRot = Quaternion.LookRotation(d.normalized, Vector3.up);
            }
            gun.localPosition = Vector3.Lerp(GunRest, GunAim, aimW);
            gun.localRotation = Quaternion.Slerp(restRot, aimRot, aimW);
            Arms();

            beam.gameObject.SetActive(winding); dot.gameObject.SetActive(winding);
            if (!winding) return;
            var tip = gun.TransformPoint(0, 0, Tip); var aim = new Vector3(e.Ax, e.Ay, e.Az);       // the sim's aim point: the target mech's chest
            var raid = HlRunner.Instance != null ? HlRunner.Instance.Raid : null;
            var end = SniperLaser.EndPoint(raid, tip, aim, out bool blocked); DotAt = end; BeamBlocked = blocked;   // a wall in the line ends the beam there, like the shot
            beam.SetPosition(0, tip); beam.SetPosition(1, end);
            // tracking: a thin beam that flickers and a small dot; locked: a thick steady beam and a big solid dot
            float far = Mathf.Clamp(Vector3.Distance(tip, end) / 30f, 1f, 2.5f);                      // read stronger at distance
            beam.widthMultiplier = SniperLaser.Width(e.Wind, Mathf.Sin(Time.time * 40f) > 0) * far;
            var back = (tip - end); back = back.sqrMagnitude > 1e-6f ? back.normalized : Vector3.up;
            dot.SetPosition(0, end + back * 0.06f); dot.SetPosition(1, end);
            dot.widthMultiplier = SniperLaser.DotOn(e.Wind, Time.time) ? SniperLaser.DotSize(e.Wind) * far : 0f;      // a tracking dot flickers by width, never by SetActive
        }

        void Legs(bool air)
        {
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1 : 1;
                var hip = hips.localPosition + new Vector3(s * HipAt.x, HipAt.y, HipAt.z);
                var ankle = new Vector3(s * FootAt.x, FootAt.y, FootAt.z);
                if (air) ankle += new Vector3(-s * 0.1f, 0.5f, -0.2f);                   // feet tucked under in the leap
                var knee = SniperPose.Joint(hip, ankle, Thigh, Shin, new Vector3(s * 0.25f, 0, 1f));
                SniperPose.Point(thigh[i], hip, knee, Vector3.forward);
                SniperPose.Point(shin[i], knee, ankle, Vector3.forward);
                var end = knee + (ankle - knee).normalized * Shin;
                foot[i].localPosition = end;
                foot[i].localRotation = Quaternion.Euler(air ? 35f : 0f, s * 8f, 0);
            }
        }

        void Arms()
        {
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1 : 1;
                var sh = new Vector3(s * ShoulderAt.x, ShoulderAt.y, ShoulderAt.z);
                var hand = hips.InverseTransformPoint(gun.TransformPoint(i == 0 ? GripL : GripR));
                var elbow = SniperPose.Joint(sh, hand, UpperArm, Forearm, new Vector3(s * 0.7f, -1f, -0.3f));
                SniperPose.Point(upper[i], sh, elbow, Vector3.forward);
                SniperPose.Point(fore[i], elbow, hand, Vector3.forward);
            }
        }
    }

    // The sniper's ~54 primitives, combined once per run into one static mesh per rigid pivot (14: two thighs, shins, feet, upper arms and
    // forearms, hips, head, gun, lamp), a submesh per material, each in its pivot's own space and shown by one MeshRenderer on a child of that
    // pivot, so Pose, Legs, Arms and the lamp's pulse move them exactly as they moved the primitives. The meshes are the same for every sniper
    // whatever its height (the figure's own units), so they are built once and shared. A sniper then draws as 14 mesh renderers (plus the beam,
    // ring and mark lines) in place of 99. The bake is static for the run and keeps the cached materials the primitives used (never copies), so a
    // regrade that changes those materials in place reaches every sniper; a material Unity destroys makes Ready false and the next sniper re-bakes. (A single skinned mesh was tried first: it cost more per sniper on this player, CPU skinning of
    // ~12k vertices a sniper; see tuning-runs/2026-11-13-mob-perf/README.md.)
    public static class SniperBake
    {
        public const int BoneCount = 14;
        public static int BakesForTests;                    // bake runs this run (a test reads it)
        static Mesh[] meshes; static Material[][] mats; static int bakedFleet;
        public static Mesh MeshOf(int bone) => meshes?[bone];
        public static bool Ready
        {
            get
            {
                if (meshes == null || bakedFleet != Dressing.LookProfile.Fleet) return false;   // a look switch re-bakes: the next sniper draws the new colours
                for (int i = 0; i < meshes.Length; i++)
                {
                    if (meshes[i] == null && mats[i] != null) return false;
                    if (mats[i] != null) foreach (var m in mats[i]) if (m == null) return false;
                }
                return true;
            }
        }

        /// Mounts each pivot's mesh on a child of the pivot (bones in the order of BoneCount); bakes first if no sniper has yet.
        public static void Skin(Transform root, Transform[] bones)
        {
            if (!Ready) Bake(root, bones);
            for (int i = 0; i < bones.Length; i++)
            {
                if (meshes[i] == null) continue;
                var go = new GameObject("baked");
                go.transform.SetParent(bones[i], false);
                go.AddComponent<MeshFilter>().sharedMesh = meshes[i];
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterials = mats[i]; mr.shadowCastingMode = ShadowCastingMode.On; mr.receiveShadows = true;
            }
        }

        static void Bake(Transform root, Transform[] bones)
        {
            var filters = root.GetComponentsInChildren<MeshFilter>(true);
            if (filters.Length == 0) throw new System.InvalidOperationException("SniperBake: no primitives to bake");
            var index = new Dictionary<Transform, int>();
            for (int i = 0; i < bones.Length; i++) index[bones[i]] = i;
            var order = new List<Material>[bones.Length]; var tris = new List<List<int>>[bones.Length];
            var pos = new List<Vector3>[bones.Length]; var nrm = new List<Vector3>[bones.Length]; var uv = new List<Vector2>[bones.Length];
            for (int i = 0; i < bones.Length; i++) { order[i] = new List<Material>(); tris[i] = new List<List<int>>(); pos[i] = new List<Vector3>(); nrm[i] = new List<Vector3>(); uv[i] = new List<Vector2>(); }
            foreach (var mf in filters)
            {
                var mr = mf.GetComponent<MeshRenderer>(); var src = mf.sharedMesh;
                if (mr == null || src == null) continue;
                int b = -1;
                for (var t = mf.transform.parent; t != null && b < 0; t = t.parent) if (index.TryGetValue(t, out int bi)) b = bi;
                if (b < 0) b = 10;                                         // hips: anything left on the root
                var m = bones[b].worldToLocalMatrix * mf.transform.localToWorldMatrix; var nm = m.inverse.transpose;
                int sub = order[b].IndexOf(mr.sharedMaterial);
                if (sub < 0) { order[b].Add(mr.sharedMaterial); tris[b].Add(new List<int>()); sub = order[b].Count - 1; }
                int at = pos[b].Count;
                var sv = src.vertices; var sn = src.normals; var su = src.uv;
                for (int v = 0; v < sv.Length; v++) { pos[b].Add(m.MultiplyPoint3x4(sv[v])); nrm[b].Add(nm.MultiplyVector(sn[v]).normalized); uv[b].Add(su.Length > v ? su[v] : Vector2.zero); }
                foreach (int t in src.triangles) tris[b][sub].Add(at + t);
            }
            var nm2 = new Mesh[bones.Length]; var nmat = new Material[bones.Length][];
            for (int b = 0; b < bones.Length; b++)
            {
                if (pos[b].Count == 0) continue;
                var mesh = new Mesh { name = "sniper bake " + bones[b].name };
                mesh.SetVertices(pos[b]); mesh.SetNormals(nrm[b]); mesh.SetUVs(0, uv[b]);
                mesh.subMeshCount = order[b].Count;
                for (int i = 0; i < order[b].Count; i++) mesh.SetTriangles(tris[b][i], i);
                mesh.RecalculateBounds(); mesh.hideFlags |= HideFlags.DontUnloadUnusedAsset;
                nm2[b] = mesh; nmat[b] = order[b].ToArray();
            }
            // the primitives are gone: the pivots stay
            foreach (var mf in filters) { if (Application.isPlaying) Object.Destroy(mf.gameObject); else Object.DestroyImmediate(mf.gameObject); }
            meshes = nm2; mats = nmat; bakedFleet = Dressing.LookProfile.Fleet; BakesForTests++;
        }
    }

    // Two-bone chains for the sniper's legs and arms (pure maths, tested in SniperLookTests).
    public static class SniperPose
    {
        // The middle joint of a chain from a towards c with bone lengths l1 and l2, bent towards hint. Out of reach, the chain
        // straightens towards c; too close, it folds as far as the lengths allow. |joint - a| is always l1.
        public static Vector3 Joint(Vector3 a, Vector3 c, float l1, float l2, Vector3 hint)
        {
            var d = c - a; float len = d.magnitude;
            var dir = len > 1e-5f ? d / len : Vector3.down;
            float dist = Mathf.Clamp(len, Mathf.Abs(l1 - l2) + 1e-3f, l1 + l2 - 1e-3f);
            float x = (l1 * l1 - l2 * l2 + dist * dist) / (2f * dist);
            float h = Mathf.Sqrt(Mathf.Max(0f, l1 * l1 - x * x));
            var bend = hint - Vector3.Dot(hint, dir) * dir;
            if (bend.sqrMagnitude < 1e-6f) bend = Vector3.Cross(dir, Vector3.right);
            if (bend.sqrMagnitude < 1e-6f) bend = Vector3.Cross(dir, Vector3.forward);
            return a + dir * x + bend.normalized * h;
        }

        // Turns a bone pivot at a so its +Y runs to b, with its +Z as near the hint as it can be.
        public static void Point(Transform bone, Vector3 a, Vector3 b, Vector3 hint)
        {
            bone.localPosition = a;
            var up = b - a; if (up.sqrMagnitude < 1e-8f) return;
            up.Normalize();
            var fwd = hint - Vector3.Dot(hint, up) * up;
            if (fwd.sqrMagnitude < 1e-6f) fwd = Vector3.Cross(Vector3.right, up);
            bone.localRotation = Quaternion.LookRotation(fwd.normalized, up);
        }
    }
}
