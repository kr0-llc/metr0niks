using Hardlight.Sim;
using UnityEngine;
using PInk = Hardlight.InkKit.Ink;
using Pal = Hardlight.Runtime.Feel.HlPalette;

namespace Hardlight.Runtime
{
    // The wave-3 boss, the Juggernaut: 2.5 mech heights. Tripo look (default): the six ASSET-048 parts seated by the rig file
    // (JuggernautBody) in a heavy three-point lope; the primitive kit below (the police walker's frame with armoured shoulders, a ram
    // wedge, stacks and a slam fist) stays underneath for F1. Its three phases read from the vents: dim red in phase 1, amber in phase 2
    // (it can slam), white-hot and shaking in phase 3 (it calls ticks). The weak point is a chest core: an ember until a slam or a
    // dropped block (Enemy.CoreOpen), then it blazes amber-white for as long as the sim's Weak lasts. GDD-D105: the super-arm folds
    // across the chest on the block's tell (BlockTelling) and holds (Blocking), the shield plates (placeholder) spread in front, red for
    // a ricochet block. The slam's tell raises the super-arm and runs a red line to the pillar it will tear out. Read from the sim's Enemy.
    public sealed class BossView : MonoBehaviour, ITripoView
    {
        EnemyView host; Transform core, doorL, doorR, arm, rootShake, shield, prim; GameObject[] vents = new GameObject[3]; LineRenderer slamLine, slamRing;
        GameObject platesPlain, platesHot;   // GDD-D105 placeholder: the super-arm's shield plates, dark for a plain block, glowing red for a ricochet block
        float open, raise, spread; int lastPhase;
        float prevOff, offAge = -1f;         // Blackout: a boss shuts off for 3 s and shrugs it: a quick shudder and a flash at the start (GF-2)

        // the Tripo body
        JuggernautBody jug; Transform jugCore, jugShieldMount; readonly GameObject[] jugVents = new GameObject[3];
        Vector3 jugCoreAt; float gait; bool tripoOn;
        public JuggernautBody Body => jug;
        public bool TripoShowing => tripoOn;
        public float CoreGlow => open;       // 0 shut, 1 blazing (CoreOpen)
        public float BlockSpread => spread;  // 0 down, 1 the super-arm folded across the chest (BlockTelling, Blocking)
        public float SlamRaise => raise;     // 0 down, 1 the fist up (the slam's tell)

        // lope tuning (degrees, torso units); the critic's limits: the super shoulder, the elbow and the knees bend only a few degrees
        public static float HipSwing = 16f, KneeBend = 6f, ShoulderSwing = 4f, ElbowSwing = 3f, SmallArmSwing = 12f, Lean = 10f, Bob = 0.025f;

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
            prim = PInk.Pivot(rootShake, "prim", Vector3.zero);
            foreach (var s in new[] { -1, 1 })
            {
                PInk.Box(prim, new Vector3(s * r * 1.05f, h * 0.7f, 0), new Vector3(r * 0.9f, h * 0.17f, r * 1.3f), deep, new Vector3(0, 0, s * 10));   // armoured shoulders
                PInk.Box(prim, new Vector3(s * r * 1.05f, h * 0.7f, r * 0.66f), new Vector3(r * 0.92f, 0.3f, 0.06f), haz);                              // hazard band on each
                PInk.Cyl(prim, new Vector3(s * r * 0.5f, h * 0.88f, -r * 0.8f), 0.9f, h * 0.22f, dark);                                                 // smoke stacks
                PInk.Box(prim, new Vector3(s * r * 0.55f, h * 0.3f, r * 0.4f), new Vector3(r * 0.7f, 0.45f, r * 0.9f), haz);                            // hazard bands at the knees
            }
            PInk.Box(prim, new Vector3(0, h * 0.2f, r * 1.0f), new Vector3(r * 1.8f, h * 0.15f, 1.3f), dark, new Vector3(-12, 0, 0));                  // the ram wedge
            PInk.Box(prim, new Vector3(0, h * 0.23f, r * 1.0f + 0.5f), new Vector3(r * 1.7f, 0.2f, 0.2f), host.RM(Pal.GovPale));
            // vents: dim red, amber, white-hot; only the current phase's set is lit
            var colours = new[] { Pal.GovRedDeep, PInk.Hex("ff9a2a"), PInk.Hex("fff0c8") };
            var ventMats = new Material[3];
            for (int i = 0; i < 3; i++)
            {
                var g = new GameObject("vents" + (i + 1)); g.transform.SetParent(prim, false); vents[i] = g;
                var m = ventMats[i] = host.RM(colours[i], i > 0);
                foreach (var s in new[] { -1, 1 })
                    for (int k = 0; k < 3; k++)
                        PInk.Box(g.transform, new Vector3(s * r * 0.98f, h * (0.5f + k * 0.07f), r * 0.2f), new Vector3(0.12f, h * 0.035f, r * 0.8f), m);
                g.SetActive(i == 0);
            }
            // the weak point: a chest core behind two sliding doors
            var coreMat = host.RM(PInk.Hex("fff0c8"), true);
            core = PInk.Ball(prim, new Vector3(0, h * 0.6f, r * 0.9f), Vector3.one * 0.5f, coreMat).transform;
            doorL = PInk.Box(prim, new Vector3(-r * 0.3f, h * 0.6f, r * 1.02f), new Vector3(r * 0.62f, h * 0.17f, 0.3f), deep).transform;
            doorR = PInk.Box(prim, new Vector3(r * 0.3f, h * 0.6f, r * 1.02f), new Vector3(r * 0.62f, h * 0.17f, 0.3f), deep).transform;
            // the slam fist on a long right arm
            arm = PInk.Pivot(prim, "slam arm", new Vector3(r * 1.35f, h * 0.7f, r * 0.2f));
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
            BuildTripo(e, coreMat, ventMats);
            TripoKit.Register(this);
            ApplyTripo(TripoKit.Enabled);
        }

        // The ASSET-048 body at the sim's height; the core, the phase vents and the shield mount ride its torso (torso units).
        void BuildTripo(Enemy e, Material coreMat, Material[] ventMats)
        {
            jug = JuggernautBody.Build(rootShake, e.H, a =>
            {
                var m = TripoKit.MakeMaterial(a, PInk.Orange);   // no GradeGov: canon is State red on gunmetal, baked in the ink
                host.Track(m);
                return m;
            });
            if (jug == null) return;
            var torso = jug[JuggernautBody.Part.Torso];
            var ta = TripoKit.Get(TripoPart.JugTorso);
            var tb = TripoKit.Oriented(ta, TripoKit.Yaw[(int)TripoPart.JugTorso]);
            float k = JuggernautBody.NodeScale(TripoPart.JugTorso);
            jugCoreAt = k * TripoKit.Frac(tb, new Vector3(0.5f, 0.6f, 0.93f));
            jugCore = PInk.Ball(torso, jugCoreAt, Vector3.one * 0.06f, coreMat).transform;
            for (int i = 0; i < 3; i++)
            {
                var g = new GameObject("vents" + (i + 1)); g.transform.SetParent(torso, false); jugVents[i] = g;
                foreach (var s in new[] { -1, 1 })
                    for (int n = 0; n < 3; n++)
                        PInk.Box(g.transform, k * TripoKit.Frac(tb, new Vector3(0.5f + s * 0.18f, 0.55f + n * 0.06f, 0.04f)), new Vector3(0.12f, 0.02f, 0.03f), ventMats[i]);
                g.SetActive(i == 0);
            }
            // the shield plates are sized in metres: a mount at the chest that undoes the body's scale
            jugShieldMount = PInk.Pivot(torso, "shield mount", k * TripoKit.Frac(tb, new Vector3(0.5f, 0.55f, 1.15f)));
            jugShieldMount.localScale = Vector3.one / jug.Root.localScale.x;
        }

        public void ApplyTripo(bool show)
        {
            tripoOn = show && jug != null;
            if (prim != null) prim.gameObject.SetActive(!tripoOn);
            var pr = host != null ? host.PrimRoot : null;
            if (pr != null) pr.gameObject.SetActive(!tripoOn);
            if (jug != null) jug.Root.gameObject.SetActive(tripoOn);
            if (shield != null)
            {
                shield.SetParent(tripoOn ? jugShieldMount : rootShake, false);
                var lastE = host != null ? host.Last : null;
                float r = lastE != null ? lastE.R : HlRoster.BossRadius, h = lastE != null ? lastE.H : HlRoster.BossHeight;
                shield.localPosition = tripoOn ? Vector3.zero : new Vector3(r * 0.35f, h * 0.58f, r * 1.3f);
                shield.localRotation = Quaternion.identity;
            }
        }

        void OnDestroy() { TripoKit.Unregister(this); }
        void OnDisable() { if (host != null) host.ExtraFlash = 0f; offAge = -1f; prevOff = 0f; }     // a pooled view starts clean

        void LateUpdate() => Animate(Time.deltaTime, Time.time);

        /// One frame of the pose from the sim's Enemy (LateUpdate; tests call it with a fixed step).
        public void Animate(float dt, float t)
        {
            var e = host.Last; if (e == null) return;
            if (e.Phase != lastPhase)
            {
                lastPhase = e.Phase;
                for (int i = 0; i < 3; i++)
                {
                    bool lit = i == Mathf.Clamp(e.Phase, 1, 3) - 1;
                    vents[i].SetActive(lit);
                    if (jugVents[i] != null) jugVents[i].SetActive(lit);
                }
#if UNITY_EDITOR
                Debug.Log($"[boss {e.Id}] phase {e.Phase} at {e.Hp / e.MaxHp:P0} health");
#endif
            }
            // phase 3 shakes; a roar shakes harder
            float shake = (e.Phase >= 3 ? 0.12f : 0f) + (e.State == EState.Roar ? 0.35f : 0f);
            if (e.Off > 0f && prevOff <= 0f) offAge = 0f;
            prevOff = e.Off;
            float sh = 0f;
            if (offAge >= 0f)
            {
                offAge += dt;
                if (offAge >= Hardlight.Runtime.Feel.OffLook.ShudderSeconds) offAge = -1f;
                else sh = Hardlight.Runtime.Feel.OffLook.Shudder(offAge, Hardlight.Runtime.Feel.FeelSettings.Reduced);
            }
            host.ExtraFlash = offAge >= 0f && offAge < 0.3f ? Hardlight.Runtime.Feel.FeelSettings.Flash(0.6f * (1f - offAge / 0.3f)) : 0f;
            rootShake.localPosition = new Vector3(Mathf.Sin(t * 53f) * shake + sh, 0, Mathf.Cos(t * 47f) * shake);
            // the block (GDD-D105): the plates spread over the tell and stay up for the hold; the arm folds forward behind them
            float want = e.BlockTelling || e.Blocking ? 1f : 0f;
            spread = Mathf.MoveTowards(spread, want, dt * (want > 0f ? 1f / HlRoster.BlockTell : 6f));
            bool showShield = spread > 0.01f;
            if (shield.gameObject.activeSelf != showShield) shield.gameObject.SetActive(showShield);
            if (showShield)
            {
                shield.localScale = new Vector3(spread, 0.3f + 0.7f * spread, 1f);
                platesHot.SetActive(e.Ricochet); platesPlain.SetActive(!e.Ricochet);
            }
            // weak point: the chest core (GDD-D105 hook CoreOpen: after a slam, and for CoreTime after a block drops)
            bool weak = e.CoreOpen;
            open = Mathf.MoveTowards(open, weak ? 1f : 0f, dt * 5f);
            bool slam = e.State == EState.Slam;
            raise = Mathf.MoveTowards(raise, slam ? 1f : 0f, dt * (slam ? 2f : 5f));
            float pulse = Mathf.Sin(t * 14f);
            if (tripoOn) PoseTripo(e, dt, pulse);
            else PosePrim(e, pulse);
            // the slam: the fist goes up on the tell, a red line runs to the pillar and a ring marks its base
            if (slamLine.gameObject.activeSelf != slam) { slamLine.gameObject.SetActive(slam); slamRing.gameObject.SetActive(slam); }
            if (slam)
            {
                var from = tripoOn ? jug.Fist() : arm.TransformPoint(0, -e.H * 0.36f, 0); var to = new Vector3(e.Ax, e.Ay, e.Az);
                slamLine.SetPosition(0, from); slamLine.SetPosition(1, to);
                slamLine.widthMultiplier = 0.5f + 0.4f * (Mathf.Sin(t * 20f) > 0 ? 1f : 0.3f);
                RosterLook.Ring(slamRing, e.Ax, e.Ay - 2f, e.Az, 3.2f + Mathf.Sin(t * 12f) * 0.4f);
            }
        }

        void PosePrim(Enemy e, float pulse)
        {
            float r = e.R, h = e.H;
            doorL.localPosition = new Vector3(-r * (0.3f + open * 0.45f), h * 0.6f, r * 1.02f);
            doorR.localPosition = new Vector3(r * (0.3f + open * 0.45f), h * 0.6f, r * 1.02f);
            core.localScale = Vector3.one * Mathf.Lerp(0.5f, 2.6f + 0.4f * pulse, open);
            arm.localRotation = Quaternion.Euler(-165f * raise - 70f * spread, -35f * spread, 0);
        }

        // The three-point lope: short gorilla legs swing from the hips, the super-arm plants with the opposite leg (a few degrees: the
        // pads collide past that), the torso bobs, rolls onto the arm and leans into the walk. On top: the block folds the super-arm across
        // the chest, the slam's tell lifts it overhead, a charge leans in hard, a roar rears back, a stagger rocks it.
        void PoseTripo(Enemy e, float dt, float pulse)
        {
            float speed = new Vector2(e.Vx, e.Vz).magnitude;
            if (e.State == EState.Charge) speed = HlRoster.BossChargeSpeed;
            gait += speed * dt * 0.55f;
            float walk = Mathf.Clamp01(speed / 2f) * (1f - spread) * (1f - raise);
            float s = Mathf.Sin(gait), c = Mathf.Cos(gait);
            float stag = e.Stag > 0 ? 1f : 0f, roar = e.State == EState.Roar ? 1f : 0f;
            float charge = e.State == EState.Charge ? 1f : e.State == EState.Tell ? 0.4f : 0f;
            float lean = Lean * walk + 14f * charge - 12f * roar - 10f * stag + 6f * spread;
            jug.Body.localPosition = JuggernautBody.HipCentre + Vector3.up * (Mathf.Abs(s) * Bob * walk);
            jug.Body.localRotation = Quaternion.Euler(lean, 0, s * 3f * walk);
            jug.Turn(JuggernautBody.Part.ThighR, new Vector3(-s * HipSwing * walk - lean * 0.5f, 0, 0));
            jug.Turn(JuggernautBody.Part.ThighL, new Vector3(s * HipSwing * walk - lean * 0.5f, 0, 0));
            jug.Turn(JuggernautBody.Part.ShinR, new Vector3(Mathf.Max(0f, c) * KneeBend * walk, 0, 0));
            jug.Turn(JuggernautBody.Part.ShinL, new Vector3(Mathf.Max(0f, -c) * KneeBend * walk, 0, 0));
            // super-arm: plants with the left leg; folds across the chest to block; goes overhead for the slam
            jug.Turn(JuggernautBody.Part.SuperUpperArm, new Vector3(s * ShoulderSwing * walk - 55f * spread - 150f * raise - 8f * charge, -30f * spread, 15f * roar));
            jug.Turn(JuggernautBody.Part.SuperForearm, new Vector3(-c * ElbowSwing * walk - 40f * spread - 20f * raise, 0, 0));
            jug.Turn(JuggernautBody.Part.SmallArm, new Vector3(-s * SmallArmSwing * walk + 10f * charge, 0, -20f * roar));
            jugCore.localScale = Vector3.one * Mathf.Lerp(0.06f, 0.16f + 0.02f * pulse, open);
        }
    }
}
