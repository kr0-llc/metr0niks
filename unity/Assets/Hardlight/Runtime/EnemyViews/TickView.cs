using Hardlight.Sim;
using UnityEngine;
using PInk = Hardlight.InkKit.Ink;
using Pal = Hardlight.Runtime.Feel.HlPalette;

namespace Hardlight.Runtime
{
    // The tick drone after art/characters/tick-drone: a round red armoured tick on six short legs with one black and yellow hazard band,
    // exactly one eye (a red lamp in a hooded socket at the front) and a closed vented hatch on the back. No gun, no laser. Its legs
    // scurry with its speed; the eye is orange on the hunt and a fast red strobe while it rides a mech. Read from the sim's Enemy.
    // Tripo look (default, ASSET-049): the hull mesh and one leg mesh mounted six times on the hips (tick.rig.json: hip ball at u 0.50,
    // v 0.97, w 0.48), splayed out and swung about X; the primitive build stays underneath for F1. The lamp is drawn over the hull's eye.
    // GDD-D104: on a wall it lies flat on the face (its back along the face's normal, head up or down the way it climbs) and skitters
    // at the climb's slower rate. Climbing and SurfaceNormal are the hooks; both looks hang from the same root, so both follow them.
    public sealed class TickView : MonoBehaviour, ITripoView
    {
        public bool Climbing { get; private set; }
        public Vector3 SurfaceNormal { get; private set; } = Vector3.up;   // world space: up on a floor, the face's outward normal on a wall
        EnemyView host; Transform root, body, prim, tripo, hull; float climbT; readonly Transform[] legs = new Transform[6]; readonly Transform[] tLegs = new Transform[6];
        Renderer eye; Material eyeHunt, eyeLatched; float gait; bool tripoOn, farLod; readonly MeshFilter[] legMesh = new MeshFilter[6];
        public const int LegCount = 6;
        public Transform Hull => hull;
        public Transform Leg(int i) => tLegs[i];
        public bool TripoShowing => tripoOn;
        public float StepPhase => gait;       // steps taken so far, from the sim's speed (one step = both tripods have planted once)
        public bool FarLod => farLod;

        // Tripo tuning, in body units (the root is scaled to the sim's radius)
        public static float HullSize = 1.9f, LegLength = 1.35f, LegSplay = 42f, Swing = 22f;
        static readonly Vector3 HullCentre = new Vector3(0.5f, 0.5f, 0.5f), LegHip = new Vector3(0.5f, 0.97f, 0.48f);

        public static TickView Attach(EnemyView host, Enemy e)
        {
            var v = host.gameObject.AddComponent<TickView>(); v.host = host; v.Build(e);
            return v;
        }

        void Build(Enemy e)
        {
            var red = host.RM(Pal.GovRed); var deep = host.RM(Pal.GovRedDeep); var dark = host.RM(Pal.GovDark); var haz = host.RM(RosterLook.Hazard);
            eyeHunt = Dressing.LookProfile.Fleet >= 2 ? EnemyView.AmberLensMat() : host.RM(PInk.Orange, true); eyeLatched = host.RM(Pal.GovGlow, true);   // the family: the State sodium-amber lens on the hunt, the red strobe when latched
            root = PInk.Pivot(transform, "scale", Vector3.zero); root.localScale = Vector3.one * e.R;
            body = PInk.Pivot(root, "Body", new Vector3(0, 0.55f, 0));
            prim = PInk.Pivot(body, "prim", Vector3.zero);
            PInk.Ball(prim, Vector3.zero, new Vector3(1.5f, 0.95f, 1.7f), red);                                      // the round shell
            PInk.Cyl(prim, new Vector3(0, 0.05f, 0), 1.55f, 0.16f, haz);                                              // the hazard band
            PInk.Cyl(prim, new Vector3(0, 0.05f, 0), 1.58f, 0.06f, dark);
            PInk.Box(prim, new Vector3(0, 0.12f, 0.72f), new Vector3(0.5f, 0.34f, 0.3f), dark);                       // the hood over its one eye
            PInk.Box(prim, new Vector3(0, 0.46f, -0.3f), new Vector3(0.7f, 0.08f, 0.6f), dark);                       // the closed vented hatch
            for (int i = 0; i < 3; i++) PInk.Box(prim, new Vector3(0, 0.51f, -0.15f - i * 0.16f), new Vector3(0.56f, 0.02f, 0.05f), deep);
            for (int i = 0; i < 6; i++)                                                                                 // six short legs
            {
                float side = i % 2 == 0 ? -1 : 1, z = (i / 2 - 1) * 0.5f;
                var hip = PInk.Pivot(prim, "leg" + i, new Vector3(side * 0.55f, -0.15f, z));
                PInk.Cyl(hip, new Vector3(side * 0.28f, -0.2f, 0), 0.11f, 0.7f, dark, new Vector3(0, 0, side * 38));
                PInk.Ball(hip, new Vector3(side * 0.5f, -0.45f, 0), Vector3.one * 0.14f, deep);
                legs[i] = hip;
            }
            eye = PInk.Ball(body, new Vector3(0, 0.08f, 0.82f), Vector3.one * 0.22f, eyeHunt).GetComponent<Renderer>();
            BuildTripo();
            TripoKit.Register(this);
            ApplyTripo(TripoKit.Enabled);
        }

        // Hull centred on the body pivot and lifted so the splayed feet stand on the floor; the legs hang from the README's hips.
        void BuildTripo()
        {
            var ha = TripoKit.Get(TripoPart.TickHull); var la = TripoKit.Get(TripoPart.TickLeg);
            if (ha == null || la == null) return;
            var mh = TripoKit.MakeMaterial(ha, PInk.Orange); var ml = TripoKit.MakeMaterial(la, PInk.Orange);
            // no GradeGov: canon is a red ball with a gunmetal underside, and the baked ink already has it; GradeTick leaves the bake straight until
            // StateFleet 2 (K: red ball, grey legs, bone plates, hazard belt, amber lamp)
            TripoKit.GradeTick(mh, StateRole.Tick); TripoKit.GradeTick(ml, StateRole.TickLeg);
            host.Track(mh); host.Track(ml);
            float yh = TripoKit.Yaw[(int)TripoPart.TickHull], yl = TripoKit.Yaw[(int)TripoPart.TickLeg];
            float hullScale = HullSize / TripoKit.Oriented(ha, yh).size.y, legScale = LegLength / TripoKit.Oriented(la, yl).size.y;
            // stand height: the hips sit 0.15 under the centre; a splayed leg drops LegLength * cos(splay)
            float rad = HullSize * 0.5f;
            float lift = 0.15f * rad + LegLength * Mathf.Cos(LegSplay * Mathf.Deg2Rad) - 0.55f;   // the body pivot is 0.55 over the floor
            tripo = PInk.Pivot(body, "tripo", new Vector3(0, lift, 0));
            hull = TripoKit.Mount(tripo, ha, yh, hullScale, HullCentre, Vector3.zero, mh, "tripo tick hull", enemy: true).transform;   // the 3.2 px enemy line
            for (int i = 0; i < LegCount; i++)
            {
                float side = i % 2 == 0 ? -1 : 1, z = (i / 2 - 1) * 0.55f * rad;
                var hip = PInk.Pivot(tripo, "tick leg" + i, new Vector3(side * 0.55f * rad, -0.15f * rad, z));
                legMesh[i] = TripoKit.Mount(hip, la, yl, legScale, LegHip, Vector3.zero, ml, "tripo tick leg", enemy: true).GetComponent<MeshFilter>();
                tLegs[i] = hip;
            }
            eyeAt = TripoKit.Point(ha, yh, hullScale, HullCentre, new Vector3(0, lift, 0), new Vector3(0.5f, 0.56f, 0.99f));
        }
        Vector3 eyeAt;

        public void ApplyTripo(bool show)
        {
            tripoOn = show && tripo != null;
            prim.gameObject.SetActive(!tripoOn);
            if (tripo != null) tripo.gameObject.SetActive(tripoOn);
            eye.transform.localPosition = tripoOn ? eyeAt : new Vector3(0, 0.08f, 0.82f);
        }

        /// The far leg (TickLegLod1, the 998-tri decimated mesh: same texture, same seat) past FarLodOut from the camera, back inside FarLodBack.
        public void SetFarLod(bool far)
        {
            if (far == farLod) return;
            var a = TripoKit.Get(far ? TripoPart.TickLegLod1 : TripoPart.TickLeg);
            if (a == null) return;
            farLod = far;
            for (int i = 0; i < 6; i++) if (legMesh[i] != null) legMesh[i].sharedMesh = a.Mesh;
        }

        void OnDestroy() { TripoKit.Unregister(this); }

        // The camera's position, looked up once a frame for every tick (Camera.main searches the scene). Tests set Eye instead.
        public static Vector3? Eye;
        static int camFrame = -1; static Vector3 camPos; static bool camOk;
        static bool CameraPos(out Vector3 pos)
        {
            if (Eye.HasValue) { pos = Eye.Value; return true; }
            if (camFrame != Time.frameCount)
            {
                camFrame = Time.frameCount; var c = Camera.main;
                camOk = c != null; camPos = camOk ? c.transform.position : Vector3.zero;
            }
            pos = camPos; return camOk;
        }

        void LateUpdate() => Animate(Time.deltaTime, Time.time);

        /// One frame of the pose from the sim's Enemy (LateUpdate; tests call it with a fixed step).
        public void Animate(float dt, float now)
        {
            var e = host.Last; if (e == null) return;
            bool latched = e.Latch >= 0;
            Climbing = e.Climbing;
            SurfaceNormal = e.Climbing ? new Vector3(e.Nx, 0, e.Nz) : Vector3.up;
            // on a face: the host faces the wall (Head), so pitching the root -90 puts its back along the normal and its head up the wall;
            // going down it turns head-first. Eased so grabbing and topping out read as a roll, not a pop.
            climbT = Mathf.MoveTowards(climbT, e.Climbing ? 1f : 0f, dt * 8f);
            var onFace = Quaternion.Euler(-90f, 0, 0) * (e.Vy < 0 ? Quaternion.Euler(0, 180f, 0) : Quaternion.identity);
            root.localRotation = Quaternion.Slerp(Quaternion.identity, onFace, climbT);
            root.localPosition = new Vector3(0, climbT * 0.7f, climbT * 0.2f);
            float speed = e.Climbing ? Mathf.Abs(e.Vy) : new Vector2(e.Vx, e.Vz).magnitude + (e.KnockT > 0 ? 6f : 0f);   // the climb's own, slower skitter
            gait = TickGait.Advance(gait, speed * dt, dt);               // distance travelled over the stride, capped at 8 steps a second
            float amp = Mathf.Clamp01(speed / 2f + 0.2f), run = Mathf.Clamp01(speed / 3f);
            for (int i = 0; i < 6; i++)
            {
                float u = TickGait.LegPhase(gait, i);
                float sw = TickGait.Swing(u) * Swing * amp;
                legs[i].localRotation = Quaternion.Euler(sw, 0, 0);
                if (tLegs[i] != null)
                {
                    float side = i % 2 == 0 ? -1 : 1;
                    float lift = TickGait.Lift(u) * 10f * amp;                        // a foot lifts (splays wider) in its swing
                    tLegs[i].localRotation = Quaternion.Euler(0, 0, side * (LegSplay + lift)) * Quaternion.Euler(sw, 0, 0);
                }
            }
            body.localPosition = new Vector3(0, 0.55f + TickGait.BobAt(gait) * run, 0);
            body.localRotation = Quaternion.Euler(e.Stag > 0 ? 70f : TickGait.PitchDeg * run, 0, 0);          // shaken off: it lies on its back for a moment; else it leans into the run
            if (CameraPos(out var cam)) SetFarLod(TickGait.FarLodAt((cam - transform.position).magnitude, farLod));
            // orange on the hunt, a fast red strobe while it rides a mech (this is the cue to dash or smash it off)
            // and for the last TickBeepFrom seconds before it goes off, a hard blink that speeds up and swells with the beeps (the tell: dash, jet or smash it off)
            float fuse = latched ? Mathf.Clamp01((e.T - (HlRoster.TickFuse - HlRoster.TickBeepFrom)) / HlRoster.TickBeepFrom) : 0f;
            bool strobe = latched && Mathf.Sin(now * (18f + 50f * fuse) + e.Id) > 0f;
            eye.sharedMaterial = latched ? (strobe ? eyeLatched : eyeHunt) : eyeHunt;
            eye.transform.localScale = Vector3.one * (latched ? 0.3f + 0.35f * fuse : 0.22f);
            float swell = 1f + 0.22f * fuse * (0.5f + 0.5f * Mathf.Sin(now * (30f + 60f * fuse)));
            body.localScale = Vector3.one * swell;
        }
    }
}

namespace Hardlight.Runtime
{
    /// The tick's gait as pure functions of distance travelled (the sim's speed), never Time.time, so every co-op view poses alike.
    /// One step is both tripods planting once; a tripod plants for PlantHold of its step, then swings.
    public static class TickGait
    {
        public const float StepRateCap = 8f, PlantHold = 0.4f, BobM = 0.12f, PitchDeg = 4f;
        public const float FarLodOut = 27f, FarLodBack = 23f;   // hysteresis: the far leg past 27 m, the full leg again inside 23 m (no swap flicker at 25)
        public const float StrideM = 0.6f;                 // body units a step covers; past 8 steps/s the legs fall behind the ground instead

        public static float Advance(float phase, float dist, float dt) => phase + Mathf.Min(dist / StrideM, StepRateCap * dt);
        /// Whether the far leg shows at this distance, given whether it shows now.
        public static bool FarLodAt(float distToCamera, bool far) => far ? distToCamera > FarLodBack : distToCamera > FarLodOut;

        /// Tripod A (legs 0, 3, 4) against tripod B (1, 2, 5), half a step apart.
        public static float LegPhase(float gait, int leg) { float u = gait + ((leg % 2) == ((leg / 2) % 2) ? 0f : 0.5f); return u - Mathf.Floor(u); }
        public static bool Planted(float u) => u < PlantHold;

        /// -1 (foot forward) to +1 (foot back): a straight slide through the plant (the foot is still), then an eased swing home.
        public static float Swing(float u)
        {
            if (u < PlantHold) return Mathf.Lerp(-1f, 1f, u / PlantHold);
            float k = (u - PlantHold) / (1f - PlantHold); k = k * k * (3f - 2f * k);
            return Mathf.Lerp(1f, -1f, k);
        }
        public static float Lift(float u) => u < PlantHold ? 0f : Mathf.Sin(Mathf.PI * (u - PlantHold) / (1f - PlantHold));
        public static float BobAt(float gait) => BobM * Mathf.Abs(Mathf.Sin(gait * Mathf.PI * 2f));
    }
}
