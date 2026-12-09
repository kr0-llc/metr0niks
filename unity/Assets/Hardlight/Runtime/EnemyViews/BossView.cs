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
    // GDD-D268 (kr0 2026-12-05): the default body is now the Juggernaut Robot V5 (JuggernautV5View: the modeler's skinned robot, its clips played
    // from the sim state), with the weak point on its back skull; BossView.V5 = false (dev `jug r12`) shows the Tripo r12 body above again.
    public sealed class BossView : MonoBehaviour, ITripoView
    {
        EnemyView host; Transform core, doorL, doorR, arm, rootShake, shield, prim; GameObject[] vents = new GameObject[3]; LineRenderer slamLine, slamRing;
        GameObject platesPlain, platesHot;   // GDD-D105 placeholder: the super-arm's shield plates, dark for a plain block, glowing red for a ricochet block
        // the gorilla gait's deploy: three plate pivots that unfold off the forearm one after another (Pose.Plate0..2, Snap), each with a plain, a ricochet and a glow-edge part
        Transform platesBeat; readonly Transform[] plates = new Transform[3]; readonly Vector3[] plateOpen = new Vector3[3]; readonly Quaternion[] plateRot = new Quaternion[3];
        readonly GameObject[] platePlain = new GameObject[3], plateHot = new GameObject[3]; Material edgeMat;
        public static float ShieldSize = 0.6f;   // the wall as drawn is 0.42 of the boss's height tall and covers its head (22 m capture): 0.6 keeps it under the chin; an art-thread note (a shorter plate, or a smaller wall)
        public static float EdgeGlow = 0.6f;   // the plates' State red edge: under the post stack's 0.9 pink line
        public Transform Plate(int i) => plates[i];
        // the real ASSET-048 shield (rig.json "shield"): five plates under the super forearm, folded along it until the block
        readonly Transform[] shieldPlates = new Transform[5]; readonly GameObject[] shieldEdges = new GameObject[5]; readonly Material[] shieldMats = new Material[2]; float shownShieldGlow = -1f;
        public Transform ShieldPlate(int i) => shieldPlates[i];
        public bool RealShield => shieldPlates[0] != null;
        float open, raise, spread; int lastPhase;
        float prevOff, offAge = -1f;         // Blackout: a boss shuts off for 3 s and shrugs it: a quick shudder and a flash at the start (GF-2)

        // the Tripo body
        JuggernautBody jug; Transform jugCore, jugShieldMount; readonly GameObject[] jugVents = new GameObject[3];
        readonly Transform[] jugVentBoxes = new Transform[18]; readonly Vector3[] jugVentRest = new Vector3[18];
        Vector3 jugCoreAt; bool tripoOn;
        JuggernautPose.Dims dims; JuggernautPose.Pose pose; float tickAcc; Raid raid; Material coreMat, hotMat; float shownHot = -1f, shownCore = -1f;
        readonly System.Collections.Generic.List<Material> jugMats = new System.Collections.Generic.List<Material>(6);
        public JuggernautBody Body => jug;
        /// The weak point the HUD and the hit ticks point at: the v5 back skull while v5 shows, else the Tripo chest core.
        public Transform TripoCore => v5On ? v5.Skull : jugCore;

        // ---- the Juggernaut Robot V5 (GDD-D268): built on first show, drawn instead of the Tripo body (which stays built for the r12 toggle)
        JuggernautV5View v5; bool v5On, v5Tried; Material v5Mat;
        JuggernautV5Shield v5Shield; JuggernautV5WeakFx v5Fx; JuggernautV5Dome v5Dome;
        /// The v5's open-weak-point effects (kr0 report d748db60).
        public JuggernautV5WeakFx V5WeakFx => v5Fx;
        public JuggernautV5View V5View => v5;
        /// The v5's arm shield (kr0 report a418c332; null when the build has no Block clip: the chest stand-in shows instead).
        public JuggernautV5Shield V5Shield => v5Shield;
        public JuggernautV5Dome V5Dome => v5Dome;
        public bool V5Showing => v5On;
        /// The look of the v5 body: the boss profile lifted (the modeler's base colour is very dark, baked shading; the FLAT pass is an art-thread item).
        public static TripoKit.LookProfile V5Look = new TripoKit.LookProfile
        {
            Name = "boss v5", Saturation = 1.1f, Gamma = 0.8f, Brightness = 1.8f, Hatch = 0.9f,
            GradeAmount = 0.6f, GradeKeep = 1f, GradeKeepLo = 0.12f, GradeKeepHi = 0.30f, GradeGamma = 0.55f, GradeGain = 1.6f,
            GradeDark = Feel.HlPalette.Hex("2b2f36"), GradeMid = Feel.HlPalette.Hex("4a505a"), GradeLight = Feel.HlPalette.Hex("e6dfd3"),
        };
        static bool useV5 = true;
        /// GDD-D268's switch (dev `jug v5|r12`): on (the default), the Robot V5 body; off, the Tripo r12 body and its procedural pose. Flipping it re-shows every live boss.
        public static bool V5
        {
            get => useV5;
            set { if (useV5 == value) return; useV5 = value; for (int i = all.Count - 1; i >= 0; i--) { if (all[i] == null) all.RemoveAt(i); else all[i].ApplyTripo(TripoKit.Enabled); } }
        }
        public bool TripoShowing => tripoOn;
        public float CoreGlow => open;       // 0 shut, 1 blazing (CoreOpen)
        public float BlockSpread => spread;  // 0 down, 1 the super-arm folded across the chest (BlockTelling, Blocking)
        public float SlamRaise => raise;     // 0 down, 1 the fist up (the slam's tell)
        public JuggernautPose.Pose LastPose => pose;
        /// The hand the drone rides in (JuggernautPose.Arm picks the arm): the juicer parents the drone view here once Held (0.3 s into the grab) and leaves it when the
        /// boss releases. The anchor sits in torso units under the rig's scale, so place the view by world position and world scale, never by local scale.
        public Transform HeldAnchor => v5On ? v5.Grip : jug != null && tripoOn ? jug.HeldAnchor(JuggernautPose.Arm) : null;
        public bool Held => pose.Held;
        /// Where the drone rides, in world space: the hand's palm (HeldAnchor.position, so the scaled rig root is already in it). Use this, never HeldAnchor.localPosition.
        public Vector3 HeldWorld => HeldAnchor != null ? HeldAnchor.position : transform.position;
        /// The drone id the boss holds or reaches for (0 none): Enemy.Grip.
        public int GripId => host != null && host.Last != null ? host.Last.Grip : 0;
        public JuggernautPose.Dims Dims => dims;

        // A/B switches (eval in Play): PopOut slides the super shoulder pivot out of its deep seat for a block, a slam or a knuckle plant
        // (plan item 1; off = the rig's rest seat, the pad sweeps into the torso). The pose numbers themselves are JuggernautPose statics.
        public static bool PopOut = true;
        /// The gorilla read (kr0 2026-11-16, round 2 plan item 2; A/B by eval in Play, `Hardlight.Runtime.BossView.GorillaGait = false`): on, the lean-50 lateral-sequence knuckle-walk,
        /// the three-point half-bound gallop, the 11/14/18 m strides, the fist solved onto the floor, the core-window rear-up, and the M1 short shin plus the M2 head cut free
        /// (counter-pitched against the lean); off, today's gait and parts exactly. Flipping it rebuilds every live boss body.
        public static bool GorillaGait
        {
            get => JuggernautPose.Gorilla;
            set { if (JuggernautPose.Gorilla == value) return; JuggernautPose.Gorilla = value; for (int i = all.Count - 1; i >= 0; i--) { if (all[i] == null) all.RemoveAt(i); else all[i].Rebuild(); } }
        }
        static readonly System.Collections.Generic.List<BossView> all = new System.Collections.Generic.List<BossView>(2);
        Material[] ventMatsBuilt;
        // Emission strengths (statics, so they can be tuned live). The ricochet plates glow in GlowRed, a saturated government red: emitting
        // the albedo red (#e0283c) washed out to salmon under the night look at 0.8 (round 3 captures, saturation 0.59).
        /// The v5 arm shield's armour, inset and frame colours: the V5's red and graphite as they read under its look (V5Look), not the walkers' GovRed.
        public static Color V5ShieldRed = PInk.Hex("d8243e"), V5ShieldInset = PInk.Hex("2e2a36"), V5ShieldGraphite = PInk.Hex("3a3d48");   // the plain inset graphite, so a ricochet block's glowing faces stand out at 40 m (critic 2026-12-07)
        public static float V5RicochetFace = 0.7f, V5RicochetFacePulse = 1.0f;   // the arm shield's ricochet faces: brighter than the old plates (RicochetGlow), under the post stack's pink-white limit
        public static float RicochetGlow = 0.35f, RicochetPulseGlow = 0.8f, CoreGlowStrength = 0.6f, CorePulseGlow = 0.9f;
        public static Color GlowRed = new Color(1f, 0.02f, 0.06f);
        public const float LensShut = 0.06f, LensOpen = 0.24f, LensPulse = 0.05f;   // the lens in torso units (GF-3: 0.16 read as a dot at 40 m)   // emission strengths of the ricochet plates and the core lens: the plan said 1.2, but the post stack tonemaps any red past about 1.0 to pink-white (captures at 1.2 and 1.3 read pink and cream)

        /// The r11 hump's marks as fractions of its bounds (front +Z): the core low on the short chest, the phase vents on the back, the shield mount in front of the core.
        public static Vector3 HumpCoreUvw = new Vector3(0.5f, 0.43f, 0.97f), HumpVentUvw = new Vector3(0.5f, 0.5f, 0.03f), HumpShieldUvw = new Vector3(0.5f, 0.43f, 1.2f);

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
            // the core lens: amber-red (plan item 5) at a low glow, so it blooms red, not the cream-white disk the 2.2 glow made
            coreMat = new Material(PInk.Glow(PInk.Hex("ff6a3a"), CoreGlowStrength, PInk.Orange)); host.Track(coreMat);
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
            // the ricochet plates glow government red at a low strength (plan item 4): RosterLook.Laser at 2.2 bloomed to pink-white
            var hot = hotMat = new Material(PInk.Glow(TripoKit.BossRed, RicochetGlow, PInk.Orange)); host.Track(hot);
            for (int k = -1; k <= 1; k++)
            {
                var pos = new Vector3(k * r * 0.62f, 0, -Mathf.Abs(k) * 0.5f); var size = new Vector3(r * 0.7f, h * 0.42f, 0.45f); var rot = new Vector3(0, -k * 20f, 0);
                PInk.Box(platesPlain.transform, pos, size, deep, rot);
                PInk.Box(platesHot.transform, pos, size, hot, rot);
            }
            // the gorilla gait's deploy (kr0's mark): the same three plates on their own pivots, so each unfolds off the forearm on its beat, with a State red glow edge
            edgeMat = new Material(PInk.Glow(GlowRed, EdgeGlow, PInk.Orange)); host.Track(edgeMat);
            platesBeat = new GameObject("plates beat").transform; platesBeat.SetParent(shield, false);
            for (int k = -1; k <= 1; k++)
            {
                int i = k + 1;
                var pos = new Vector3(k * r * 0.62f, 0, -Mathf.Abs(k) * 0.5f); var size = new Vector3(r * 0.7f, h * 0.42f, 0.45f);
                var pv = new GameObject("plate " + i).transform; pv.SetParent(platesBeat, false); pv.localPosition = pos; pv.localRotation = Quaternion.Euler(0, -k * 20f, 0);
                plateOpen[i] = pos; plateRot[i] = pv.localRotation; plates[i] = pv;
                platePlain[i] = PInk.Box(pv, Vector3.zero, size, deep).gameObject; plateHot[i] = PInk.Box(pv, Vector3.zero, size, hot).gameObject;
                PInk.Box(pv, new Vector3(0, size.y * 0.5f, -size.z * 0.6f), new Vector3(size.x * 1.02f, 0.18f, 0.12f), edgeMat);    // the top edge
                PInk.Box(pv, new Vector3(k == 0 ? 0f : k * size.x * 0.5f, 0, -size.z * 0.6f), new Vector3(0.14f, size.y * (k == 0 ? 0f : 1.02f), 0.12f), edgeMat);   // the outer edge (the side plates)
            }
            platesBeat.gameObject.SetActive(false);
            shield.gameObject.SetActive(false);
            slamLine = RosterLook.Line(transform, "slam line", 0.7f);
            slamRing = RosterLook.Line(transform, "slam ring", 0.5f, 32, true);
            ventMatsBuilt = ventMats;
            BuildTripo(e, coreMat, ventMats);
            if (V5) EnsureV5(e.H);
            all.Add(this);
            TripoKit.Register(this);
            ApplyTripo(TripoKit.Enabled);
            // the chest core (GDD-D105's damage route) and the shield are never hidden round the lens (EnemyView.HideAroundLens)
            host.KeepDrawn(core); host.KeepDrawn(shield);   // the primitive core and the shield (the Tripo core registers in BuildTripo)
        }

        // The ASSET-048 body at the sim's height; the core, the phase vents and the shield mount ride its torso (torso units).
        void BuildTripo(Enemy e, Material coreMat, Material[] ventMats)
        {
            jug = JuggernautBody.Build(rootShake, e.H, a =>
            {
                var m = TripoKit.MakeMaterial(a, PInk.Orange, Look);   // the boss profile: a light grade, red kept (plan item 6); not GradeGov
                host.Track(m); jugMats.Add(m);
                return m;
            });
            if (jug == null) return;
            dims = JuggernautPose.DimsFor(jug.MetresPerUnit, jug.Lo);
            var torso = jug[JuggernautBody.Part.Torso];
            // the marks sit at fractions of the torso's bounds: today's torso (its M2 cut keeps the frame, so the old bounds), or the r11 hump (centred, its core lower on the chest)
            bool hump = jug.BuiltParts >= JuggernautBody.PartSet.R11;
            Bounds tb; float k;
            if (hump) { tb = JuggernautBody.Asset(JuggernautBody.Seats[(int)JuggernautBody.Part.Torso]).Mesh.bounds; k = 1f; }
            else { tb = TripoKit.Oriented(TripoKit.Get(TripoPart.JugTorso), TripoKit.Yaw[(int)TripoPart.JugTorso]); k = JuggernautBody.NodeScale(TripoPart.JugTorso); }
            Vector3 coreUvw = hump ? HumpCoreUvw : new Vector3(0.5f, 0.6f, 0.93f), ventUvw = hump ? HumpVentUvw : new Vector3(0.5f, 0.55f, 0.04f), shieldUvw = hump ? HumpShieldUvw : new Vector3(0.5f, 0.55f, 1.15f);
            jugCoreAt = k * TripoKit.Frac(tb, coreUvw);
            jugCore = PInk.Ball(torso, jugCoreAt, Vector3.one * 0.06f, coreMat).transform;
            host.KeepDrawn(jugCore);   // the Tripo chest core, registered the moment it exists (never hidden round the lens)
            int vb = 0;
            for (int i = 0; i < 3; i++)
            {
                var g = new GameObject("vents" + (i + 1)); g.transform.SetParent(torso, false); jugVents[i] = g;
                foreach (var s in new[] { -1, 1 })
                    for (int n = 0; n < 3; n++)
                    {
                        var box = PInk.Box(g.transform, k * TripoKit.Frac(tb, ventUvw + new Vector3(s * 0.18f, n * 0.06f, 0f)), new Vector3(0.12f, 0.02f, 0.03f), ventMats[i]).transform;
                        jugVentBoxes[vb] = box; jugVentRest[vb] = box.localPosition; vb++;
                    }
                g.SetActive(i == 0);
            }
            BuildShieldPlates();
            // the shield plates are sized in metres: a mount at the chest that undoes the body's scale
            jugShieldMount = PInk.Pivot(torso, "shield mount", k * TripoKit.Frac(tb, shieldUvw));
            jugShieldMount.localScale = Vector3.one / jug.Root.localScale.x;
        }

        // The five shield plates on the super forearm's scene frame (the seat holder, so they share its scale): each pivot is the plate's hinge knuckle.
        void BuildShieldPlates()
        {
            for (int i = 0; i < 5; i++) { shieldPlates[i] = null; shieldEdges[i] = null; }
            if (!JuggernautBody.ShieldReady) return;
            var holder = jug[JuggernautBody.Part.SuperForearm].Find("seat");
            for (int i = 0; i < 5; i++)
            {
                var sp = JuggernautBody.ShieldPlates[i]; var a = JuggernautBody.ExtraAsset(sp.Glb); int mi = sp.Glb == JuggernautBody.ShieldCentre ? 0 : 1;
                if (shieldMats[mi] == null) { shieldMats[mi] = TripoKit.MakeMaterial(a, PInk.Orange, Look); host.Track(shieldMats[mi]); jugMats.Add(shieldMats[mi]); }
                var pv = new GameObject("shield plate " + i).transform; pv.SetParent(holder, false);
                pv.localPosition = JuggernautBody.ShieldPlatePos(i, 0f); pv.localRotation = JuggernautBody.ShieldPlateRot(i, 0f); pv.localScale = Vector3.one * (JuggernautBody.ShieldScaleInForearm * sp.Scale * ShieldSize / JuggernautBody.Stretch);   // the rig sized the plates against a forearm of its own length: the stretched forearm would grow them with it
                var go = new GameObject("tripo " + a.Name); go.transform.SetParent(pv, false);
                go.AddComponent<MeshFilter>().sharedMesh = a.Mesh; var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = shieldMats[mi]; mr.renderingLayerMask |= Feel.HlLook.ActorLayer;
                // the State red edge along the plate's free end (+Y), lit while the plate stands in the wall
                var bb = a.Mesh.bounds;
                shieldEdges[i] = PInk.Box(pv, new Vector3(bb.center.x, bb.max.y, bb.max.z), new Vector3(bb.size.x * 0.95f, bb.size.y * 0.05f, bb.size.z * 0.4f), edgeMat).gameObject;
                shieldEdges[i].SetActive(false);
                shieldPlates[i] = pv;
            }
            host.KeepDrawn(shieldPlates[2]);   // never hidden round the lens, like the placeholder shield
        }

        // The v5 body, once: the ink material on its base colour map, the skull lens on coreMat, the phase vents on the vent materials.
        bool EnsureV5(float h)
        {
            if (v5 != null) return true;
            if (v5Tried) return false;
            v5Tried = true;
            if (!JuggernautV5View.Load(out var prefab, out _)) return false;
            v5Mat = TripoKit.MakeMaterial(new TripoAsset { Name = "juggernaut-v5", Tex = JuggernautV5View.BaseMap(prefab) }, PInk.Orange, V5Look);
            host.Track(v5Mat);   // not in jugMats: a gait Rebuild frees those
            v5 = JuggernautV5View.Build(rootShake, h, v5Mat, host.RM(Pal.GovDark), coreMat, ventMatsBuilt);
            if (v5 == null) return false;
            v5.Root.gameObject.SetActive(false);
            v5.SetPhase(lastPhase > 0 ? lastPhase : 1);
            host.KeepDrawn(v5.Skull); host.KeepDrawn(v5.FrontLens);
            // the arm shield (kr0 report a418c332): our riot shield on the guard forearm, in the body's colours, its glows the boss's State red
            var edge = new Material(PInk.Glow(GlowRed, EdgeGlow, PInk.Orange)); host.Track(edge);
            var hot = new Material(PInk.Glow(GlowRed, RicochetGlow, PInk.Orange)); host.Track(hot);
            v5Shield = JuggernautV5Shield.Build(v5, host.RM(V5ShieldRed), host.RM(V5ShieldInset), host.RM(V5ShieldGraphite), host.RM(RosterLook.Hazard), host.RM(PInk.Ink0), host.RM(PInk.Slate), edge, hot);
            if (v5Shield != null) host.KeepDrawn(v5Shield.Root);
            v5Dome = JuggernautV5Dome.Build(v5);   // kr0 2026-12-09: the sumo block's energy dome with a State slogan (JuggernautV5View.DomeBlock)
            v5Fx = new JuggernautV5WeakFx(v5, host.Track);   // kr0 report d748db60: the open weak point's rings, hot core and hit flash on both lenses
            if (v5.Skin != null) host.KeepDrawn(v5.Skin.transform);   // review must-fix 1: one skin is the whole body; a lens inside its box must not blank the boss (AddParts keeps the lens out of the limbs)
            host.RenderersChanged();   // a body built after the first Render: the flash, lights-out and lens lists take it in
            reachRends = null;
            return true;
        }

        public void ApplyTripo(bool show)
        {
            tripoOn = show && jug != null;
            var lastE = host != null ? host.Last : null;
            v5On = tripoOn && V5 && EnsureV5(lastE != null ? lastE.H : HlRoster.BossHeight);
            if (v5 != null) v5.Root.gameObject.SetActive(v5On);
            if (prim != null) prim.gameObject.SetActive(!tripoOn);
            var pr = host != null ? host.PrimRoot : null;
            if (pr != null) pr.gameObject.SetActive(!tripoOn);
            if (jug != null) jug.Root.gameObject.SetActive(tripoOn && !v5On);
            if (shield != null)
            {
                shield.SetParent(v5On ? v5.ShieldMount : tripoOn ? jugShieldMount : rootShake, false);
                float r = lastE != null ? lastE.R : HlRoster.BossRadius, h = lastE != null ? lastE.H : HlRoster.BossHeight;
                shield.localPosition = tripoOn ? Vector3.zero : new Vector3(r * 0.35f, h * 0.58f, r * 1.3f);
                shield.localRotation = Quaternion.identity;
            }
        }

        static TripoKit.LookProfile Look => TripoKit.BossLook ? TripoKit.LookProfile.Boss : TripoKit.LookProfile.Walker;
        /// Re-grades the body's materials from TripoKit.BossLook (the A/B).
        public void ApplyLook() { var look = Look; foreach (var m in jugMats) TripoKit.Apply(m, look); }

        void OnDestroy() { TripoKit.Unregister(this); all.Remove(this); v5Dome?.Dispose(); v5?.Dispose(); }

        /// Builds the Tripo body again from the parts GorillaGait picks (M1 and M2, or today's): the old body goes, the core, vents and shield mount come back on the new torso.
        public void Rebuild()
        {
            if (jug == null || jug.BuiltParts == JuggernautBody.Parts) return;
            if (shield != null) shield.SetParent(rootShake, false);
            var old = jug.Root.gameObject; old.SetActive(false);
            if (Application.isPlaying) Destroy(old); else DestroyImmediate(old);
            foreach (var m in jugMats) if (m != null) { if (Application.isPlaying) Destroy(m); else DestroyImmediate(m); }   // boss materials are its own (never shared); the host's list tolerates freed ones
            jug = null; jugMats.Clear(); reachRends = null; shownHot = shownCore = shownShieldGlow = -1f; shieldMats[0] = shieldMats[1] = null;
            for (int i = 0; i < jugVents.Length; i++) jugVents[i] = null;
            for (int i = 0; i < jugVentBoxes.Length; i++) jugVentBoxes[i] = null;
            var e = host != null ? host.Last : null;
            BuildTripo(e != null ? e : new Enemy { H = HlRoster.BossHeight, R = HlRoster.BossRadius, Phase = 1 }, coreMat, ventMatsBuilt);
            lastPhase = -1;
            ApplyTripo(TripoKit.Enabled);
        }
        // A pooled or re-enabled view starts clean. The pose keeps no history (JuggernautPose is a function of the snapshot and the tick),
        // so the only state to drop is the Raid it read the tick from and the test-only tick counter.
        // The HUD keeps the boss bar and WEAK POINT off the real chest core (Ui.BossBarPlace, ship check QA-1).
        public static BossView Live { get; private set; }
        public int EnemyId => host != null ? host.Id : -1;
        public bool CoreWorld(out Vector3 p)
        {
            var t = v5On ? V5LensFacing() : tripoOn ? jugCore : core;
            if (t != null && t.gameObject.activeInHierarchy) { p = t.position; return true; }
            p = default; return false;
        }
        /// The v5 lens the player's camera sees (kr0 report d748db60): the chest twin from in front of the boss, the back skull from behind.
        public Transform V5LensFacing(Camera cam = null)
        {
            if (v5 == null) return null;
            if (cam == null) cam = HlRunner.Instance != null && HlRunner.Instance.Cam != null ? HlRunner.Instance.Cam : Camera.main;
            if (cam == null || v5.FrontLens == null) return v5.Skull;
            return Vector3.Dot(cam.transform.position - transform.position, v5.Root.forward) > 0f ? v5.FrontLens : v5.Skull;
        }
        void OnEnable() { Live = this; }
        void OnDisable() { if (Live == this) Live = null; if (host != null) host.ExtraFlash = 0f; offAge = -1f; prevOff = 0f; prevU = -1f; raid = null; tickAcc = 0f; shownHot = shownCore = -1f; }

        void LateUpdate()
        {
            raid = HlRunner.Instance != null ? HlRunner.Instance.Raid : null;   // a restart or a net join builds a new Raid: never keep the old one
            Animate(Time.deltaTime, Time.time);
            MeasureReach();
        }

        // How far the body reaches out from its feet across the ground, and how high, from the shown renderers' world bounds (the arms in a slam
        // or a knuckle plant stand well past the sim radius): the chase lens keeps out of this (ChaseCamera.WidenBoss, ship check QA-2).
        public float Reach { get; private set; }
        public float Top { get; private set; }
        Renderer[] reachRends;
        /// The shown body parts' world boxes (limbs, torso, plates), refreshed with Reach: the chase lens keeps out of each (QA-2).
        public readonly System.Collections.Generic.List<Bounds> Parts = new System.Collections.Generic.List<Bounds>(16);
        public void MeasureReach()
        {
            if (reachRends == null || reachRends.Length == 0) reachRends = GetComponentsInChildren<Renderer>(true);
            var o = transform.position; float r = 0f, top = 0f;
            Parts.Clear();
            foreach (var rd in reachRends)
            {
                if (rd == null || !rd.enabled || !rd.gameObject.activeInHierarchy || !(rd is MeshRenderer || rd is SkinnedMeshRenderer)) continue;
                var b = rd.bounds;
                if (b.size.x + b.size.y + b.size.z > 3f && !(v5On && rd is SkinnedMeshRenderer)) Parts.Add(b);   // the v5 skin is one box of the whole body: its limbs go in below   // the limbs and plates as boxes; vents and lamps are too small to hide the lens in
                float dx = Mathf.Max(Mathf.Abs(b.min.x - o.x), Mathf.Abs(b.max.x - o.x)), dz = Mathf.Max(Mathf.Abs(b.min.z - o.z), Mathf.Abs(b.max.z - o.z));
                r = Mathf.Max(r, Mathf.Sqrt(dx * dx + dz * dz)); top = Mathf.Max(top, b.max.y - o.y);
            }
            if (v5On) v5.AddParts(Parts);
            Reach = r; Top = top;
        }

        /// Ticks since this boss's newest red ricochet bolt left the shield, from the sim's orbs (Life counts down from RicochetLife), or Never.
        public static int RicochetAge(Raid r, int id)
        {
            if (r == null) return JuggernautPose.Never;
            int best = JuggernautPose.Never;
            for (int i = 0; i < r.Orbs.Count; i++)
            {
                var o = r.Orbs[i];
                if (!o.Red || o.From != id) continue;
                int age = Mathf.RoundToInt((HlRoster.RicochetLife - o.Life) * JuggernautPose.Hz);
                if (best == JuggernautPose.Never || age < best) best = age;
            }
            return best;
        }

        /// One frame of the pose from the sim's Enemy (LateUpdate; tests call it with a fixed step). The pose itself is a function of the
        /// sim tick (the runner's Raid.Tick; without a runner, dt accumulated at 60 Hz): see Pose.
        public void Animate(float dt, float t)
        {
            var e = host.Last; if (e == null) return;
            if (jug != null && jug.BuiltParts != JuggernautBody.Parts) Rebuild();   // the switch was written directly (JuggernautPose.Gorilla): never pose a body of the other part set
            int tick;
            if (raid != null) tick = raid.Tick; else { tickAcc += dt * JuggernautPose.Hz; tick = (int)tickAcc; }
            if (e.Phase != lastPhase)
            {
                lastPhase = e.Phase;
                for (int i = 0; i < 3; i++)
                {
                    bool lit = i == Mathf.Clamp(e.Phase, 1, 3) - 1;
                    vents[i].SetActive(lit);
                    if (jugVents[i] != null) jugVents[i].SetActive(lit);
                }
                v5?.SetPhase(e.Phase);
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
            // the pose (GDD-D105 hooks BlockTelling, Blocking, Ricochet, CoreOpen; the slam from State and T): pure in JuggernautPose
            ReachAt(e, out float ry, out float rp);
            pose = JuggernautPose.Compute(e, tick, in dims, RicochetAge(raid, e.Id), ry, rp, LobFlying(e), JuggernautPose.ThrowCooldownFull(e, raid != null ? raid.LevelNo : 0));
            spread = pose.Spread; open = pose.Core; raise = pose.Raise;
            if (tripoOn && !v5On) PlantDust(e);   // v5: no plant dust until the clips' plant frames are marked (a gap)
            Glows();
            bool slam = e.State == EState.Slam; float pulse = Mathf.Sin(t * 14f);
            if (v5On) { v5.Animate(e, LobFlying(e), dt, pose.Core, pose.CorePulse); v5Fx?.Tick(e, dt, pose.Core, pose.CorePulse, HlRunner.Instance != null && HlRunner.Instance.FeelLayer != null ? HlRunner.Instance.FeelLayer.Bursts : null); }
            else if (tripoOn) ApplyPose(e);
            else PosePrim(e, pulse);
            if (tripoOn && host.TellPivot != null && host.TellPivot.gameObject.activeSelf) host.TellPivot.gameObject.SetActive(false);   // item 8: no walker tell ball through the chest
            SlabLook(e);   // GDD-D147: the rubble hurl's slab, in the hand for the tell
            ShieldLook(e, dt);   // after the body is posed: the plates fold from where the forearm is this tick
            // the slam: the fist goes up on the tell, a red line runs to the pillar and a ring marks its base
            if (slamLine.gameObject.activeSelf != slam) { slamLine.gameObject.SetActive(slam); slamRing.gameObject.SetActive(slam); }
            if (slam)
            {
                var from = v5On ? (v5.Grip != null ? v5.Grip.position : transform.position + Vector3.up * e.H * 0.6f) : tripoOn ? jug.Fist() : arm.TransformPoint(0, -e.H * 0.36f, 0); var to = new Vector3(e.Ax, e.Ay, e.Az);
                slamLine.SetPosition(0, from); slamLine.SetPosition(1, to);
                slamLine.widthMultiplier = 0.5f + 0.4f * (Mathf.Sin(t * 20f) > 0 ? 1f : 0.3f);
                RosterLook.Ring(slamRing, e.Ax, e.Ay - 2f, e.Az, 3.2f + Mathf.Sin(t * 12f) * 0.4f);
            }
        }

        // GDD-D147 (the Juggernaut's rubble hurl, a view-only prop): the slab is ripped out of the road in front of the boss over the tell's first SlabRipSeconds and held
        // overhead in the hand (the pose is the throw's hold) until the throw; from there the thrown slab is LobView's. Drawn at the hand's world point, never under the rig's scale.
        Transform slab;
        public const float SlabRipSeconds = 0.4f;
        public bool SlabShowing => slab != null && slab.gameObject.activeSelf;
        void SlabLook(Enemy e)
        {
            bool on = tripoOn && Raid.HurlTelling(e);
            if (!on) { if (slab != null && slab.gameObject.activeSelf) slab.gameObject.SetActive(false); return; }
            if (slab == null)
            {
                slab = new GameObject("hurl slab").transform; slab.SetParent(transform, false);
                var conc = host.RM(Hardlight.Runtime.Feel.LobView.SlabConcrete); var bar = host.RM(Pal.GovDark);
                PInk.Box(slab, Vector3.zero, new Vector3(5.2f, 1.3f, 3.6f), conc);
                PInk.Box(slab, new Vector3(1.4f, 0.8f, 0.3f), new Vector3(1.7f, 0.6f, 1.5f), conc, new Vector3(0f, 25f, 12f));
                PInk.Box(slab, new Vector3(-1.2f, -0.75f, 0.4f), new Vector3(0.2f, 0.2f, 2.8f), bar, new Vector3(10f, 0f, 0f));
            }
            float since = Mathf.Max(0f, HlRoster.HurlTell - e.T), rip = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(since / SlabRipSeconds));
            var hand = HeldWorld + Vector3.up * 2.2f;
            var road = transform.position + new Vector3(Mathf.Sin(e.Head), 0f, Mathf.Cos(e.Head)) * (e.R + 2f) + Vector3.up * 0.5f;
            slab.position = Vector3.Lerp(road, hand, rip);
            slab.rotation = Quaternion.Euler(Mathf.Lerp(0f, 12f, rip), since * 40f, 0f);
            slab.localScale = Vector3.one * Mathf.Lerp(0.6f, 1f, rip);
            if (!slab.gameObject.activeSelf) slab.gameObject.SetActive(true);
        }

        // The reach of a grab: the yaw and elevation from the boss to the drone it grips (the sim's Raid has it; none: straight ahead).
        void ReachAt(Enemy e, out float yaw, out float pitch)
        {
            yaw = 0f; pitch = 0f;
            if (e.State != EState.Grab || e.Grip <= 0 || raid == null) return;
            for (int i = 0; i < raid.Enemies.Count; i++)
            {
                var d = raid.Enemies[i];
                if (d.Id == e.Grip) { JuggernautPose.ReachAngles(e, d.X, d.Y, d.Z, out yaw, out pitch); return; }
            }
        }

        // Plant dust (GF-1, view only): a puff at each foot and at the fist as the gait phase passes its plant (the left foot at 0, the right at the pose's FootOff, the fist at FistAt;
        // today's gait: the fist with the left foot, the right at 0.5). The phase comes from the pose (a pure function of the tick); the puffs go through the Feel layer's capped burst
        // pool (no allocation, scaled by Reduced effects).
        float prevU = -1f;
        static bool Passed(float prev, float u, float at) { float a = prev - at, b = u - at; a -= Mathf.Floor(a); b -= Mathf.Floor(b); return b < a && a - b > 0.5f; }   // the phase wrapped past at
        void PlantDust(Enemy e)
        {
            float u = pose.Phase; var fl = HlRunner.Instance != null ? HlRunner.Instance.FeelLayer : null;
            if (fl == null || fl.Bursts == null || pose.Walk < 0.5f || e.Dropping) { prevU = u; return; }
            bool any = prevU >= 0f;
            bool left = any && Passed(prevU, u, 0f), right = any && Passed(prevU, u, pose.FootOff), fist = any && Passed(prevU, u, pose.FistAt);
            prevU = u;
            if (!left && !right && !fist) return;
            float ground = transform.position.y; int n = e.State == EState.Charge ? 3 : pose.Gallop > 0.5f ? 2 : 1;
            if (left || right)
            {
                var seat = jug[left ? JuggernautBody.Part.ShinL : JuggernautBody.Part.ShinR].GetChild(0);
                var foot = seat.TransformPoint(JuggernautBody.SoleScene); foot.y = ground;
                fl.Bursts.Emit(Hardlight.Runtime.Feel.Burst.Dust, foot, n, Vector3.zero, 1.2f);
            }
            if (fist) { var f = jug.Fist(); f.y = ground; fl.Bursts.Emit(Hardlight.Runtime.Feel.Burst.Dust, f, n, Vector3.zero, 1.2f); }
        }

        // A drone this boss threw is still in flight (the Recover after it is the release's, not a charge's or a shot-dead drone's).
        bool LobFlying(Enemy e)
        {
            if (e.State != EState.Recover || raid == null) return false;
            for (int i = 0; i < raid.Lobs.Count; i++) if (raid.Lobs[i].From == e.Id) return true;
            return false;
        }

        void PosePrim(Enemy e, float pulse)
        {
            float r = e.R, h = e.H;
            doorL.localPosition = new Vector3(-r * (0.3f + open * 0.45f), h * 0.6f, r * 1.02f);
            doorR.localPosition = new Vector3(r * (0.3f + open * 0.45f), h * 0.6f, r * 1.02f);
            core.localScale = Vector3.one * Mathf.Lerp(0.5f, 2.6f + 0.4f * pulse, open);
            arm.localRotation = Quaternion.Euler(-165f * raise - 70f * spread, -35f * spread, 0);
        }

        /// Poses the body for this tick from the sim's Enemy; tests drive it directly (no engine time).
        public void Pose(Enemy e, int tick, int ricochetAge = JuggernautPose.Never, float reachYaw = 0f, float reachPitch = 0f, bool released = false, float throwCdFull = 0f)
        {
            if (jug != null && jug.BuiltParts != JuggernautBody.Parts) Rebuild();
            pose = JuggernautPose.Compute(e, tick, in dims, ricochetAge, reachYaw, reachPitch, released, throwCdFull);
            spread = pose.Spread; open = pose.Core; raise = pose.Raise;
            Glows();
            if (jug != null) ApplyPose(e);
            ShieldLook(e, 1f / JuggernautPose.Hz);
        }

        // The shield: today's single spread (off), or the gorilla deploy's three plates, each unfolding off the forearm on its beat: from edge-on and small at the forearm to open,
        // with the snap's overshoot at full spread. Pure of the pose (Plate0..2, Snap come from the sim's block timers).
        void ShieldLook(Enemy e, float dt)
        {
            if (v5On && v5Dome != null && JuggernautV5View.DomeBlock)
            {   // the v5's energy dome (kr0 2026-12-09); the arm shield stays folded on the forearm
                if (shield.gameObject.activeSelf) shield.gameObject.SetActive(false);
                v5Dome.Animate(e, dt, pose.RicochetPulse);
                v5Shield?.Animate(null, dt, 0f);
                return;
            }
            v5Dome?.Animate(null, dt, 0f);
            if (v5On && v5Shield != null) { if (shield.gameObject.activeSelf) shield.gameObject.SetActive(false); v5Shield.Animate(e, dt, pose.RicochetPulse); return; }   // the v5's arm shield
            if (RealShield && tripoOn && !v5On) { RealShieldLook(e); if (shield.gameObject.activeSelf) shield.gameObject.SetActive(false); return; }
            bool beats = JuggernautPose.Gorilla && tripoOn && !v5On && jug != null;   // v5 has no plates: the single spread of three plates on the chest mount (the stand-in)
            float most = beats ? Mathf.Max(pose.Plate0, Mathf.Max(pose.Plate1, pose.Plate2)) : spread;
            bool show = most > 0.01f;
            if (shield.gameObject.activeSelf != show) shield.gameObject.SetActive(show);
            if (!show) return;
            if (platesBeat.gameObject.activeSelf != beats) platesBeat.gameObject.SetActive(beats);
            platesPlain.SetActive(!beats && !e.Ricochet); platesHot.SetActive(!beats && e.Ricochet);
            if (!beats) { shield.localScale = new Vector3(spread, 0.3f + 0.7f * spread, 1f); return; }
            shield.localScale = Vector3.one;
            var fore = shield.InverseTransformPoint(jug[JuggernautBody.Part.SuperForearm].position);   // where each plate folds from
            for (int i = 0; i < 3; i++)
            {
                float b = i == 0 ? pose.Plate0 : i == 1 ? pose.Plate1 : pose.Plate2;
                var pv = plates[i];
                pv.gameObject.SetActive(b > 0.01f);
                pv.localPosition = Vector3.LerpUnclamped(fore, plateOpen[i], b);
                pv.localRotation = plateRot[i] * Quaternion.Euler(0f, (1f - b) * (i == 1 ? 90f : -90f * (i - 1)), 0f);   // edge-on to the camera while folded
                pv.localScale = Vector3.one * Mathf.Lerp(0.2f, 1f, b) * (1f + pose.Snap);
                if (platePlain[i].activeSelf == e.Ricochet) { platePlain[i].SetActive(!e.Ricochet); plateHot[i].SetActive(e.Ricochet); }
            }
        }

        // The five real plates: slid and swung by JuggernautPose.ShieldPlate (the snap overshoots the swing), the State red edge lit while a plate stands up, and the whole plate
        // glowing State red on a ricochet block (the ink shader has no emission map, so the rig's emissive mask cannot be read yet: a change request to the State skins slice).
        void RealShieldLook(Enemy e)
        {
            for (int i = 0; i < 5; i++)
            {
                JuggernautPose.ShieldPlate(i, 5, pose, out float slide, out float swing);
                var pv = shieldPlates[i];
                pv.localPosition = JuggernautBody.ShieldPlatePos(i, slide);
                pv.localRotation = JuggernautBody.ShieldPlateRot(i, swing * (1f + pose.Snap));
                bool edge = swing > 0.3f; if (shieldEdges[i].activeSelf != edge) shieldEdges[i].SetActive(edge);
            }
            float g = e.Ricochet && (e.Blocking || e.BlockTelling) ? HotGlow : 0f;
            if (g != shownShieldGlow) { shownShieldGlow = g; foreach (var m in shieldMats) if (m != null) m.SetColor(EmissionId, GlowRed * g); }
        }

        /// The ricochet plates' glow: RicochetGlow, up to RicochetPulseGlow for a bolt (GF-2, still government red); the lens brightens
        /// with its 2 Hz pulse while the core is open (GF-3).
        public float HotGlow => Mathf.Lerp(RicochetGlow, RicochetPulseGlow, pose.RicochetPulse);
        public float LensGlow => Mathf.Lerp(CoreGlowStrength, CorePulseGlow, pose.CorePulse * pose.Core);
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        void Glows()
        {
            float h = HotGlow, c = LensGlow;
            if (hotMat != null && h != shownHot) { shownHot = h; hotMat.SetColor(EmissionId, GlowRed * h); }
            if (coreMat != null && c != shownCore) { shownCore = c; coreMat.SetColor(EmissionId, CoreColour * c); }
        }
        public static readonly Color CoreColour = PInk.Hex("ff6a3a");

        // Writes the computed pose onto the rig: the body (torso and arms) leans, rolls and bobs about the hip centre; the legs hang from
        // the root, which drops so bent legs keep their soles down; the super shoulder pops out of its seat; the vents slide and the lens pulses.
        void ApplyPose(Enemy e)
        {
            var p = pose; float k = dims.MetresPerUnit;
            jug.RootDrop(p.RootDropU);
            jug.Body.localPosition = JuggernautBody.HipCentre + Vector3.up * (p.BodyLiftM / k);
            jug.Body.localRotation = Quaternion.Euler(p.Lean, 0, p.Roll);
            jug.Turn(JuggernautBody.Part.ThighR, new Vector3(-p.HipR, 0, p.LegRoll));
            jug.Turn(JuggernautBody.Part.ThighL, new Vector3(-p.HipL, 0, 0));
            jug.Turn(JuggernautBody.Part.ShinR, new Vector3(p.KneeR, 0, 0));
            jug.Turn(JuggernautBody.Part.ShinL, new Vector3(p.KneeL, 0, 0));
            jug.Turn(JuggernautBody.Part.SuperUpperArm, p.Shoulder);
            jug.Turn(JuggernautBody.Part.SuperForearm, p.Elbow);
            if (p.ForearmRoll != 0f && RealShield)   // the guard's twist about the forearm's own axis: the plates stand up in front of the chest
                jug[JuggernautBody.Part.SuperForearm].localRotation *= Quaternion.AngleAxis(p.ForearmRoll, (JuggernautBody.ForearmTip - JuggernautBody.Seats[(int)JuggernautBody.Part.SuperForearm].Ball).normalized);
            jug.Turn(JuggernautBody.Part.SmallArm, p.SmallArm);
            if (jug[JuggernautBody.Part.Head] != null) jug.Turn(JuggernautBody.Part.Head, new Vector3(p.Head, 0f, 0f));   // M2: the gaze stays level against the lean
            jug.ShoulderPop(PopOut ? JuggernautPose.PopOutU * p.Pop : 0f, p.Sink);
            jugCore.localScale = Vector3.one * Mathf.Lerp(LensShut, LensOpen + LensPulse * p.CorePulse, p.Core);
            for (int i = 0; i < 18; i++)
            {
                if (jugVentBoxes[i] == null) break;
                int n = i % 3; float side = (i / 3) % 2 == 0 ? -1f : 1f;
                jugVentBoxes[i].localPosition = jugVentRest[i] + new Vector3(side * 0.09f, (n - 1) * 0.045f, 0f) * p.Core;   // wide enough to read at 40 m
            }
        }
    }
}
