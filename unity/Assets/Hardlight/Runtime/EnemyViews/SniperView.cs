using System.Collections.Generic;
using Hardlight.InkKit;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.Rendering;
using PInk = Hardlight.InkKit.Ink;
using Pal = Hardlight.Runtime.Feel.HlPalette;

namespace Hardlight.Runtime
{
    // The rooftop sniper, rebuilt 2026-11-07 against the canon turnaround (art/characters/rooftop-sniper/canon/turnaround-v1.jpg,
    // ASSET-007): a lanky two-legged machine, never a soldier. Proportions are read off the front view (3.6 rig units tall, scaled to
    // the sim's height): a hammer head on a ribbed neck, a red crest swept back over a gunmetal face with three big red eyes; wide red
    // pauldrons with black and yellow hazard trim; a narrow red chest over a ribbed gunmetal waist; big red thighs, red knee caps,
    // long thin gunmetal shins and pointed feet; a twin-barrel rifle about 80% of its height with a red light on the receiver.
    // Legs and arms are two-bone chains solved each frame (SniperPose), so the crouch before a hop bends the knees, the hop tucks the
    // feet, the landing sinks into the hips, and both hands stay on the rifle while it ports across the body at rest and comes up to
    // the shoulder to aim. The red beam from the muzzle is the tell (thin and flickering while tracking, thick with a ground ring once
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
        // 0.35 s out), and the danger ring is on the ground from the first frame, closing from RingOpen x the hit radius onto it as the aim locks.
        public const float ThickAt = 0.8f, RingOpen = 2.4f, ThinWidth = 0.1f, ThickWidth = 0.5f;
        public static float Progress(float wind) => Mathf.Clamp01((HlRoster.SniperWind - wind) / Mathf.Max(0.01f, HlRoster.SniperWind - ThickAt));   // 0 at the tell, 1 at ThickAt
        public static float BeamWidth(float wind, bool flicker)
        {
            float p = Progress(wind); p = p * p;
            float thin = ThinWidth * (flicker ? 1f : 0.55f);
            return Mathf.Lerp(thin, ThickWidth, p);
        }
        public static float RingRadius(float wind)
        {
            float k = Mathf.Clamp01((HlRoster.SniperWind - wind) / Mathf.Max(0.01f, HlRoster.SniperWind - HlRoster.SniperLockAt));   // 0 at the tell, 1 at the lock
            return HlRoster.SniperHitR * Mathf.Lerp(RingOpen, 1f, k);
        }

        EnemyView host; Transform root, hips, head, gun, lamp; float baseScale, landT, drop, aimW, slump; bool wasAir;
        readonly Transform[] thigh = new Transform[2], shin = new Transform[2], foot = new Transform[2], upper = new Transform[2], fore = new Transform[2];
        LineRenderer beam, ring; Material ringMat;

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
                Box(shin[i], new Vector3(0, Shin * 0.24f, 0.03f), new Vector3(0.15f, Shin * 0.36f, 0.15f), gm);   // shin guard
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
            Box(hips, new Vector3(0, 0.62f, 0.2f), new Vector3(0.28f, 0.14f, 0.04f), gm);                     // chest plate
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
            lamp = PInk.Pivot(head, "lamp", new Vector3(0, 0.43f, -0.42f));                                         // a slow red pulse on the crest so it can be found (a bone: Pose scales it)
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
            ring = RosterLook.Line(transform, "lock ring", 0.2f, 28, true);
            var over = HlShaderRefs.Find("Hardlight/NetMark");                                         // flat red drawn over the district, so a deck above the mech does not hide the ring
            if (over != null) ring.sharedMaterial = ringMat = new Material(over) { name = "sniper ring over", color = RosterLook.Laser };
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
            if (ring != null) ring.gameObject.SetActive(false);
        }

        // The ring is on the ground through the whole wind-up (tracking and locked), not only once locked (QA-3).
        public static bool Winding(Enemy e) => e.Wind > 0 && !e.Dropping && e.State != EState.Jump && e.Off <= 0f;
        public bool RingShown => ring != null && ring.gameObject.activeSelf;
        public bool BeamShown => beam != null && beam.gameObject.activeSelf;

        void OnDestroy() { if (ringMat != null) { if (Application.isPlaying) Destroy(ringMat); else DestroyImmediate(ringMat); } }

        // One frame of the pose from the sim's last state (LateUpdate; the tests call it directly).
        public void Pose()
        {
            var e = host.Last; if (e == null) return;
            lamp.localScale = Vector3.one * (1f + 0.375f * Mathf.Sin(Time.time * 3f + e.Id));   // 0.08 +- 0.03 of the baked lamp
            Leap(e, out bool air);
            bool winding = Winding(e);
            bool locked = winding && e.Wind <= HlRoster.SniperLockAt;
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

            beam.gameObject.SetActive(winding); ring.gameObject.SetActive(winding);
            if (!winding) return;
            var tip = gun.TransformPoint(0, 0, Tip); var aim = new Vector3(e.Ax, e.Ay, e.Az);
            beam.SetPosition(0, tip); beam.SetPosition(1, aim);
            // tracking: a thin beam that flickers; locked: thick and steady, with the danger ring on the ground where the shot will land
            float far = Mathf.Clamp(Vector3.Distance(tip, aim) / 30f, 1f, 2.5f);                      // read stronger at distance
            beam.widthMultiplier = BeamWidth(e.Wind, Mathf.Sin(Time.time * 40f) > 0) * far;
            RosterLook.Ring(ring, aim.x, aim.y - (HlRunner.Instance?.Raid?.Move.ChestY ?? HlTune.ChestY) + 0.15f, aim.z, RingRadius(e.Wind));
            ring.widthMultiplier = locked ? 0.45f : 0.22f + 0.1f * Progress(e.Wind);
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

    // The sniper's ~54 primitives, combined once per run into one skinned mesh: a submesh per material, one bone per rigid pivot (14: two
    // thighs, shins, feet, upper arms and forearms, hips, head, gun, lamp), every vertex weighted 1.0 to its nearest pivot. The mesh is in the
    // figure's own (root) space, so it is the same for every sniper whatever its height; the bone poses (SniperPose, Pose) are unchanged.
    // A sniper then draws as 1 skinned renderer (plus the beam and ring lines) in place of 99 mesh renderers.
    public static class SniperBake
    {
        public const int BoneCount = 14;
        public static int Bakes;                    // meshes built this run (a test reads it)
        static Mesh mesh; static Material[] mats;
        public static Mesh Mesh => mesh;
        public static bool Ready => mesh != null && mats != null && System.Array.TrueForAll(mats, m => m != null);

        public static SkinnedMeshRenderer Skin(Transform root, Transform[] bones)
        {
            if (!Ready) Bake(root, bones);
            var smr = root.gameObject.AddComponent<SkinnedMeshRenderer>();
            smr.sharedMesh = mesh; smr.sharedMaterials = mats; smr.bones = bones; smr.rootBone = root;
            smr.localBounds = new Bounds(new Vector3(0f, 1.8f, 0.3f), new Vector3(5.2f, 5.2f, 6.4f));   // the rig's reach with the rifle up and a leap's stretch
            smr.updateWhenOffscreen = false; smr.shadowCastingMode = ShadowCastingMode.On; smr.receiveShadows = true;
            return smr;
        }

        static void Bake(Transform root, Transform[] bones)
        {
            var filters = root.GetComponentsInChildren<MeshFilter>(true);
            if (filters.Length == 0) throw new System.InvalidOperationException("SniperBake: no primitives to bake");
            var index = new Dictionary<Transform, int>();
            for (int i = 0; i < bones.Length; i++) index[bones[i]] = i;
            var order = new List<Material>(); var tris = new List<List<int>>();
            var pos = new List<Vector3>(); var nrm = new List<Vector3>(); var uv = new List<Vector2>(); var bw = new List<BoneWeight>();
            var toRoot = root.worldToLocalMatrix;
            foreach (var mf in filters)
            {
                var mr = mf.GetComponent<MeshRenderer>(); var src = mf.sharedMesh;
                if (mr == null || src == null) continue;
                int bone = -1;
                for (var t = mf.transform.parent; t != null && bone < 0; t = t.parent) if (index.TryGetValue(t, out int bi)) bone = bi;
                if (bone < 0) bone = 10;                                   // hips: anything left on the root
                var m = toRoot * mf.transform.localToWorldMatrix; var nm = m.inverse.transpose;
                int sub = order.IndexOf(mr.sharedMaterial);
                if (sub < 0) { order.Add(mr.sharedMaterial); tris.Add(new List<int>()); sub = order.Count - 1; }
                int at = pos.Count;
                var sv = src.vertices; var sn = src.normals; var su = src.uv;
                for (int v = 0; v < sv.Length; v++)
                {
                    pos.Add(m.MultiplyPoint3x4(sv[v])); nrm.Add(nm.MultiplyVector(sn[v]).normalized); uv.Add(su.Length > v ? su[v] : Vector2.zero);
                    bw.Add(new BoneWeight { boneIndex0 = bone, weight0 = 1f });
                }
                foreach (int t in src.triangles) tris[sub].Add(at + t);
            }
            var bind = new Matrix4x4[bones.Length];
            for (int i = 0; i < bones.Length; i++) bind[i] = bones[i].worldToLocalMatrix * root.localToWorldMatrix;
            var nmesh = new Mesh { name = "sniper bake" };
            if (pos.Count > 65000) nmesh.indexFormat = IndexFormat.UInt32;
            nmesh.SetVertices(pos); nmesh.SetNormals(nrm); nmesh.SetUVs(0, uv);
            nmesh.subMeshCount = order.Count;
            for (int i = 0; i < order.Count; i++) nmesh.SetTriangles(tris[i], i);
            nmesh.boneWeights = bw.ToArray(); nmesh.bindposes = bind;
            nmesh.RecalculateBounds();
            nmesh.hideFlags |= HideFlags.DontUnloadUnusedAsset;
            // the primitives are gone: the pivots stay, so Pose, Legs, Arms and the lamp's pulse are untouched
            foreach (var mf in filters) { if (Application.isPlaying) Object.Destroy(mf.gameObject); else Object.DestroyImmediate(mf.gameObject); }
            mesh = nmesh; mats = order.ToArray(); Bakes++;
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
