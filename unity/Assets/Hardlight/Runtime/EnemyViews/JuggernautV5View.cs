using Hardlight.Sim;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using PInk = Hardlight.InkKit.Ink;

namespace Hardlight.Runtime
{
    // The Juggernaut Robot V5 (GDD-D268, kr0 2026-12-05: "change juggernaut to not have a bigger arm. We want the skull ... put the weak point there"):
    // the modeler's skinned robot (art/hardlight/meshes/juggernaut-v5, 78 bones, 20 clips at 24 fps plus our generated Gallop, in place, T-pose bind) at the sim's height, played by a
    // PlayableGraph (no AnimatorController asset, no root motion: the sim owns the position) from the boss's sim state. View only: it reads Enemy and
    // never writes a rule. BossView owns it (BossView.V5, dev `jug v5|r12`) and hangs the weak point and the phase vents on the chest plate's part bone (PART_JUG_CoreMoun_9031467) and the arm shield
    // (JuggernautV5Shield, ours in code until the modeler's plates) on the guard forearm.
    //
    // Sim move -> clip -> timing (Choose; every segment is a share [a, b] of the clip, stretched over the sim's timer, so the clip ends when the move does):
    //   Off (Blackout shut-off, Off > 0)        ShutOff 0..1        over the shut-off's own length (the Off seen when it began)
    //   Stag > 0 (a Perfect's stagger)          Stagger 0..1        over HlTune.StaggerTime
    //   Dropping (the landing from the sky)     Jump 0.55, held     the top of the jump while it falls
    //   just landed (JuggernautPose Clocks.Land) Land 0..1          over LandHold + LandSettle ticks (0.75 s)
    //   Hunt, standing (< IdleBelow m/s)        Idle loop           the modeler's Idle (4 s, delivered 2026-12-04); a build without it holds Walk frame 0 with a slow bob (IdleBob)
    //   Hunt, walking                           Walk loop           playback x speed / WalkRef (6.0 m/s = the clip's own pace), 0.5 to 1.8
    //   Hunt, galloping (>= RunFrom m/s)        Gallop loop         playback x speed / RunRef (8.4 m/s, the clip's own ground speed), 0.5 to 1.8: the two-arm knuckle gallop
    //                                                               (ours, gallop-v5.py; kr0 report e726febb); Run loop when GallopOn is off or the build has no Gallop
    //   Hunt + ShoulderT (the bash's tell)      ShoulderBash 0..0.6 over HlRoster.ShoulderTell (the bash lands at its end)
    //   Tell (the charge's tell)                Charge 0..0.45      over HlRoster.BossTell
    //   Charge                                  Run16 loop          the modeler's funny run (kr0 2026-12-09 "add the funny run"), playback x speed / Run16Ref (18 m/s, its own
    //                                                               ground speed: 0.77 at the charge's 13.8); FunnyCharge off (dev `jug charge gallop`) or no Run16: the Gallop loop, as the gallop
    //   Recover after a charge                  Charge 0.8..1       over HlRoster.BossRecover
    //   Slam (the pillar slam's tell)           PillarSlam 0..0.6   over HlRoster.BossSlamTell
    //   Recover after a slam                    PillarSlam 0.6..1   over 2 x BossRecover (the impact)
    //   Smash (the ground smash's tell)         GroundSmash 0..0.55 over HlRoster.SmashTell (the deck rear-up, DeckStep DeckTell: over DeckSmashTell)
    //   Recover riding the deck span (DeckRide) Land 0, held;  Recover after the deck landing (DeckLanded): Land 0..1 over BossRecover
    //   Recover after a smash                   GroundSmash 0.55..1 over BossRecover
    //   Block, tell                             SumoBlock 0..0.27   over HlRoster.BlockTell: the modeler's sumo block (2026-12-07), arms up into the guard; the
    //                                                               dome (JuggernautV5Dome) rises with it. DomeBlock off (dev `jug block plates`) or no SumoBlock: Block 0..0.35
    //   Block, holding (Guard)                  SumoBlock 0.27..0.73 over HlRoster.BlockHold (the braced hold); plates: Block 0.35..0.5
    //   the block's drop (Clocks.Drop, Weak)    CoreOpen 0..1       over HlRoster.CoreTime (the core window after a block)
    //   Grab                                    GrabThrow 0..0.4    over HlRoster.GrabTime
    //   Throw (held overhead, the ring)         GrabThrow 0.4..0.7  over HlRoster.ThrowTell
    //   Recover after the release               GrabThrow 0.7..1    over HlRoster.ThrowRecover
    //   Recover after a broken grip             Stagger 0..1        over HlRoster.GripRecover
    //   Hurl (the rubble hurl's tell)           RubbleHurl 0..0.7   over HlRoster.HurlTell
    //   Recover after a hurl                    RubbleHurl 0.7..1   over HlRoster.HurlRecover
    //   Roar (the swarm or the drone call)      Roar 0..1           over BossRoar or CallTell; phase 3's swarm roar plays Enrage 0..1 instead
    //   Roar (the quake ring's tell, Quaking)   Enrage 0..0.8       over HlRoster.QuakeRingTell; its Recover Enrage 0.8..1 over BossRecover
    //   Jump (the leap's crouch, T > LeapAir)   Jump 0..0.4         over HlRoster.LeapTell
    //   Jump (in the air)                       Jump 0.4..1         over HlRoster.LeapAir
    //   Recover after a leap                    Land 0..1           over HlRoster.LeapRecover
    //   anything else                           Idle loop           (the idle)
    // Unused clips: Death (the view goes with the enemy on the tick it dies and a wreck stands in: a corpse view would need its own piece),
    // HeavyPunch and LightPunch (no sim move: the boss has no punch). Gaps: the knuckle plant's dust, the modeler's shield plates (ours stand in), opening vents.
    public sealed class JuggernautV5View
    {
        public enum Clip { Block, Charge, CoreOpen, Death, Enrage, GrabThrow, GroundSmash, HeavyPunch, Jump, Land, LightPunch, PillarSlam, Roar, RubbleHurl, Run, ShoulderBash, ShutOff, Stagger, Walk, Idle, Gallop, Run16, SumoBlock }
        public const int ClipCount = 23;
        /// The knuckle gallop for the gallop and the charge (kr0 report e726febb, "the juggernaut is not running like a gorilla"); off: the modeler's upright Run (an A/B, dev eval).
        public static bool GallopOn = true;
        static Clip Fast => GallopOn ? Clip.Gallop : Clip.Run;
        /// kr0 2026-12-09: the charge plays the modeler's funny run (Run16); off (dev `jug charge gallop`): the gallop, as before.
        public static bool FunnyCharge = true;
        /// kr0 2026-12-09: the block is the modeler's sumo block under our energy dome (JuggernautV5Dome); off (dev `jug block plates`): the Block clip and the arm shield.
        public static bool DomeBlock = true;
        public static float Run16Ref = 18f;          // m/s: the funny run's own ground speed (its planted foot, measured on the build)
        public static float SumoGuard = 0.27f, SumoRelease = 0.73f;   // the sumo block's arms reach the guard at 0.27 and start down at 0.73 (measured: frames 18 and 46 of 60)
        public const float ModelHeight = 1.423f;                                  // the model's height in its own units (soles at 0)
        public static readonly Vector3 SkullModel = new Vector3(0f, 1.125f, -0.276f);   // the back skull, the weak point: the centre of the white skull painted on the back plate (model space, rest pose; its surface faces -Z)
        public static readonly Vector3 ChestFrontModel = new Vector3(0f, 1.00f, 0.42f); // in front of the chest: the block's stand-in plates hung here before kr0 report a418c332 (a build with no Block clip still does)
        public static readonly Vector3 ChestLensModel = new Vector3(0f, 1.00f, 0.298f);  // kr0 report a418c332 ("the weakpoint should be visible from all sides"): a second lens on the chest's front face, the skull's twin (measured on the GLB: the plate's front at y 1.0)

        // Tuning (statics, so they can be set live by eval in Play).
        public static float Fade = 0.15f, IdleBelow = 0.4f, RunFrom = 7.0f, WalkRef = 3.3f * HlTune.SpeedK, RunRef = 8.4f, RateLo = 0.5f, RateHi = 1.8f;
        public static float IdleBobM = 0.12f, IdleBobHz = 0.45f, IdleU = 0f;
        public static float SkullShutM = 1.1f, SkullOpenM = 3.4f, SkullPulseM = 0.6f;   // the skull lens across, in metres (the Tripo core's LensShut/LensOpen at 20 m)
        public static float GuardU = 0.45f;          // the Block clip's guard (its hold is 0.35..0.5): the shield is fitted to the forearm in this pose

        public struct Pick
        {
            public Clip Clip; public float U; public bool Loop; public float Rate; public bool Idle;
            public override string ToString() => Loop ? $"{Clip} loop x{Rate:0.00}" : $"{Clip} {U:0.00}" + (Idle ? " (idle hold)" : "");
        }
        /// Standing still: the Idle loop at its own pace (Show falls back to the held Walk frame and the bob when the build has no Idle).
        static Pick IdleLoop() => new Pick { Clip = Clip.Idle, Loop = true, Rate = 1f, Idle = true };

        static Pick Seg(Clip c, float a, float b, float t, float total) => new Pick { Clip = c, U = Mathf.Lerp(a, b, total > 0f ? Mathf.Clamp01(1f - t / total) : 1f) };
        static Pick Hold(Clip c, float u, bool idle = false) => new Pick { Clip = c, U = u, Idle = idle };
        static Pick LoopOf(Clip c, float speed, float refSpeed) => new Pick { Clip = c, Loop = true, Rate = Mathf.Clamp(speed / refSpeed, RateLo, RateHi) };

        /// The clip and the point in it for this sim state (the table above). prev: the state before the current Recover; released: a Lob of this boss
        /// is in flight (a release's Recover, not a broken grip's); offTotal: the shut-off's length as it began. Pure: tests call it directly.
        public static Pick Choose(Enemy e, EState prev, bool released, float offTotal)
        {
            if (e.Off > 0f) return Seg(Clip.ShutOff, 0f, 1f, e.Off, Mathf.Max(offTotal, e.Off));
            if (e.Stag > 0f) return Seg(Clip.Stagger, 0f, 1f, Mathf.Min(e.Stag, HlTune.StaggerTime), HlTune.StaggerTime);
            if (e.Dropping) return Hold(Clip.Jump, 0.55f);
            var c = JuggernautPose.ClocksOf(e, released);
            float speed = JuggernautPose.Speed(e);
            switch (e.State)
            {
                case EState.Hunt:
                    if (Raid.ShoulderTelling(e)) return Seg(Clip.ShoulderBash, 0f, 0.6f, e.ShoulderT, HlRoster.ShoulderTell);
                    if (c.Drop != JuggernautPose.Never) return Seg(Clip.CoreOpen, 0f, 1f, HlRoster.CoreTime - c.Drop / (float)JuggernautPose.Hz, HlRoster.CoreTime);
                    if (c.Land != JuggernautPose.Never && c.Land < JuggernautPose.LandHold + JuggernautPose.LandSettle && speed < IdleBelow)
                        return Seg(Clip.Land, 0f, 1f, (JuggernautPose.LandHold + JuggernautPose.LandSettle - c.Land) / (float)JuggernautPose.Hz, (JuggernautPose.LandHold + JuggernautPose.LandSettle) / (float)JuggernautPose.Hz);
                    if (speed < IdleBelow) return IdleLoop();
                    return speed >= RunFrom ? LoopOf(Fast, speed, RunRef) : LoopOf(Clip.Walk, speed, WalkRef);
                case EState.Tell: return Seg(Clip.Charge, 0f, 0.45f, e.T, HlRoster.BossTell);
                case EState.Charge: return FunnyCharge ? LoopOf(Clip.Run16, Mathf.Max(speed, JuggernautPose.ChargeRef), Run16Ref) : LoopOf(Fast, Mathf.Max(speed, JuggernautPose.ChargeRef), RunRef);
                case EState.Slam: return Seg(Clip.PillarSlam, 0f, 0.6f, e.T, HlRoster.BossSlamTell);
                case EState.Smash: return Seg(Clip.GroundSmash, 0f, 0.55f, e.T, e.DeckStep == Raid.DeckTell ? HlRoster.DeckSmashTell : HlRoster.SmashTell);   // the deck rear-up is a longer Smash
                case EState.Block:
                    if (DomeBlock) return e.Guard ? Seg(Clip.SumoBlock, SumoGuard, SumoRelease, e.T, HlRoster.BlockHold) : Seg(Clip.SumoBlock, 0f, SumoGuard, e.T, HlRoster.BlockTell);
                    return e.Guard ? Seg(Clip.Block, 0.35f, 0.5f, e.T, HlRoster.BlockHold) : Seg(Clip.Block, 0f, 0.35f, e.T, HlRoster.BlockTell);
                case EState.Grab: return Seg(Clip.GrabThrow, 0f, 0.4f, e.T, HlRoster.GrabTime);
                case EState.Throw: return Seg(Clip.GrabThrow, 0.4f, 0.7f, e.T, HlRoster.ThrowTell);
                case EState.Hurl: return Seg(Clip.RubbleHurl, 0f, 0.7f, e.T, HlRoster.HurlTell);
                case EState.Roar:
                    if (e.Quaking) return Seg(Clip.Enrage, 0f, 0.8f, e.T, HlRoster.QuakeRingTell);
                    if (e.Calling) return Seg(Clip.Roar, 0f, 1f, e.T, HlRoster.CallTell);
                    return Seg(e.Phase >= 3 ? Clip.Enrage : Clip.Roar, 0f, 1f, e.T, HlRoster.BossRoar);
                case EState.Jump:
                    return e.T > HlRoster.LeapAir ? Seg(Clip.Jump, 0f, 0.4f, e.T - HlRoster.LeapAir, HlRoster.LeapTell) : Seg(Clip.Jump, 0.4f, 1f, e.T, HlRoster.LeapAir);
                case EState.Recover:
                    if (e.DeckStep == Raid.DeckRide) return Hold(Clip.Land, 0f);   // riding the creaking, falling span: braced for the landing
                    if (e.DeckStep == Raid.DeckLanded && prev == EState.Smash) return Seg(Clip.Land, 0f, 1f, e.T, HlRoster.BossRecover);   // down with the span
                    switch (prev)
                    {
                        case EState.Slam: return Seg(Clip.PillarSlam, 0.6f, 1f, e.T, 2f * HlRoster.BossRecover);
                        case EState.Smash: return Seg(Clip.GroundSmash, 0.55f, 1f, e.T, HlRoster.BossRecover);
                        case EState.Charge: return Seg(Clip.Charge, 0.8f, 1f, e.T, HlRoster.BossRecover);
                        case EState.Hurl: return Seg(Clip.RubbleHurl, 0.7f, 1f, e.T, HlRoster.HurlRecover);
                        case EState.Roar: return Seg(Clip.Enrage, 0.8f, 1f, e.T, HlRoster.BossRecover);
                        case EState.Jump: return Seg(Clip.Land, 0f, 1f, e.T, HlRoster.LeapRecover);
                        case EState.Grab: case EState.Throw:
                            return released ? Seg(Clip.GrabThrow, 0.7f, 1f, e.T, HlRoster.ThrowRecover) : Seg(Clip.Stagger, 0f, 1f, e.T, HlRoster.GripRecover);
                    }
                    if (c.SlamRecover) return Seg(Clip.PillarSlam, 0.6f, 1f, e.T, 2f * HlRoster.BossRecover);   // a view built mid-Recover has no prev
                    return IdleLoop();
            }
            return IdleLoop();
        }

        // ---- the loaded model

        /// The model and its clips (HlMeshRefs, written by Hardlight > Build > Rebuild Juggernaut V5 Refs; in the Editor the GLB itself as a fallback).
        public static bool Load(out GameObject prefab, out AnimationClip[] clips)
        {
            var r = HlMeshRefs.Instance;
            prefab = r != null ? r.juggernautV5 : null;
            var list = r != null ? r.juggernautV5Clips : null;
#if UNITY_EDITOR
            if (prefab == null || list == null || list.Length == 0)
            {
                const string path = "Assets/Hardlight/Art/Meshes/JuggernautV5/juggernaut-v5.glb";
                prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var found = new System.Collections.Generic.List<AnimationClip>();
                foreach (var o in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path)) if (o is AnimationClip ac && !ac.name.StartsWith("__preview")) found.Add(ac);
                list = found.ToArray();
            }
#endif
            clips = new AnimationClip[ClipCount];
            if (prefab == null || list == null) return false;
            foreach (var ac in list)
            {
                if (ac == null) continue;
                for (int i = 0; i < ClipCount; i++) if (ac.name == ((Clip)i).ToString()) clips[i] = ac;
            }
            return true;
        }

        public Transform Root { get; private set; }          // the holder: metres per model unit = Root.localScale.x; feet at its origin, facing +Z
        public GameObject Model { get; private set; }
        public Animator Animator { get; private set; }
        public SkinnedMeshRenderer Skin { get; private set; }
        public Transform Pelvis, Chest, Head, HandL, HandR, ElbowL, ElbowR, ShoulderL, ShoulderR, HipL, HipR, KneeL, KneeR, FootL, FootR;
        // The rigid parts' own bones (the rebuilt GLB, 2026-12-05: PART_<mesh>, one root bone per rigid piece, pivot at the model origin): they carry the visible
        // motion; the original bones drive only the two skinned claws. The marks ride Plate (the chest plate, PART_JUG_CoreMoun_9031467).
        public Transform Plate, HeadPart, PelvisPart, UpperArmL, UpperArmR, ForearmL, ForearmR, ThighL, ThighR, ShinL, ShinR;
        public const string PlateBone = "PART_JUG_CoreMoun_9031467";
        /// The hand that grabs (the higher one at the grab's lift, found at build): the drone rides it, the slam line starts at it.
        public Transform Grip { get; private set; }
        public Transform Skull { get; private set; }         // the weak point marker on the back skull (a child of Plate, PART_JUG_CoreMoun_9031467)
        public Transform ShieldMount { get; private set; }   // metres (scale 1 in the world): the arm shield's frame on the guard forearm (kr0 report a418c332), else the chest
        /// The guard pose (Block at GuardU) in ShieldMount's frame (metres, +Z the boss's front, +Y up): the forearm's elbow and palm joints and the chest bone. JuggernautV5Shield fits itself to these.
        public Vector3 GuardElbow { get; private set; }
        public Vector3 GuardHand { get; private set; }
        public Vector3 GuardChest { get; private set; }
        public Transform FrontLens { get; private set; }     // the weak point's twin on the chest front (kr0 report a418c332): the skull and this show it from every side
        /// The forearm part the shield rides (null: no Block clip or no arm bones, so it stays on the chest).
        public Transform ShieldArm { get; private set; }
        public Transform VentRoot { get; private set; }
        public readonly GameObject[] Vents = new GameObject[3];
        readonly Transform[] ventBars = new Transform[18]; readonly Vector3[] ventRest = new Vector3[18];
        public int ClipsLoaded { get; private set; }
        public float MetresPerUnit => Root.localScale.x;
        /// The chest and head bones in the holder's frame at build (the rest pose, model units): (0, 0.98, 0) and (0, 1.25, 0.05) when the frame is the model's.
        public Vector3 ChestRest { get; private set; }
        public Vector3 HeadRest { get; private set; }
        float chestScale;   // the mark bone's (Plate's) world scale at build (metres per bone unit)

        readonly AnimationClip[] clips = new AnimationClip[ClipCount];
        readonly AnimationClipPlayable[] plays = new AnimationClipPlayable[ClipCount];
        readonly float[] weights = new float[ClipCount], loopU = new float[ClipCount];
        PlayableGraph graph; AnimationMixerPlayable mixer;
        public Pick Current { get; private set; }
        EState prev = EState.Hunt; float offTotal, lastOff, bobT;

        public static JuggernautV5View Build(Transform parent, float height, Material body, Material joints, Material core, Material[] ventMats)
        {
            if (!Load(out var prefab, out var loaded)) return null;
            SweepDestroyed();
            var v = new JuggernautV5View(); live.Add(v);
            v.Root = new GameObject("jug v5").transform; v.Root.SetParent(parent, false);
            v.Root.localScale = Vector3.one * (height / ModelHeight);
            v.Model = Object.Instantiate(prefab, v.Root);   // keeps the prefab's own local transform: the holder's frame is the model's
            v.Model.name = "juggernaut-v5";
            v.Skin = v.Model.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (v.Skin != null)
            {
                v.Skin.updateWhenOffscreen = true;
                var sm = v.Skin.sharedMaterials;
                for (int i = 0; i < sm.Length; i++) sm[i] = sm[i] != null && sm[i].name.Contains("Hip") ? joints : body;
                v.Skin.sharedMaterials = sm;
            }
            v.FindBones();
            v.Animator = v.Model.GetComponentInChildren<Animator>(true);
            if (v.Animator == null) v.Animator = v.Model.AddComponent<Animator>();
            v.Animator.applyRootMotion = false; v.Animator.cullingMode = AnimatorCullingMode.AlwaysAnimate; v.Animator.runtimeAnimatorController = null;
            // the marks are placed in the rest pose (the bind), before the graph first poses the body
            v.PlaceMarks(core, ventMats);
            v.BuildGraph(loaded);
            v.MountShieldOnArm();
            v.PickGrip();
            return v;
        }

        /// The base colour map of the imported body material (glTFast names it baseColorTexture), for the ink material.
        public static Texture BaseMap(GameObject prefab)
        {
            var smr = prefab != null ? prefab.GetComponentInChildren<SkinnedMeshRenderer>(true) : null;
            if (smr == null) return null;
            foreach (var m in smr.sharedMaterials)
            {
                if (m == null || m.name.Contains("Hip")) continue;
                foreach (var prop in new[] { "baseColorTexture", "_BaseMap", "_MainTex" })
                    if (m.HasProperty(prop) && m.GetTexture(prop) != null) return m.GetTexture(prop);
            }
            return null;
        }

        void FindBones()
        {
            foreach (var t in Model.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name; int k = n.LastIndexOf(':'); if (k >= 0) n = n.Substring(k + 1);
                switch (n)
                {
                    case PlateBone: Plate = t; break;
                    case "PART_JUG_HeadShell_GEO": HeadPart = t; break;
                    case "PART_JUG_PelvisShell_GEO": PelvisPart = t; break;
                    case "PART_JUG_L_UpperArm_GEO": UpperArmL = t; break;
                    case "PART_JUG_R_UpperArm_GEO": UpperArmR = t; break;
                    case "PART_JUG_L_Forearm_GEO": ForearmL = t; break;
                    case "PART_JUG_R_Forearm_GEO": ForearmR = t; break;
                    case "PART_JUG_L_Thigh_GEO": ThighL = t; break;
                    case "PART_JUG_R_Thigh_GEO": ThighR = t; break;
                    case "PART_JUG_L_Shin_GEO": ShinL = t; break;
                    case "PART_JUG_R_Shin_GEO": ShinR = t; break;
                    case "JUG_V3_Pelvis_JNT": Pelvis = t; break;
                    case "JUG_V3_Chest_JNT": Chest = t; break;
                    case "JUG_V3_Head_JNT": Head = t; break;
                    case "JUG_V3_L_Ring_01_JNT": HandL = t.parent; break;   // the claw's palm: the finger roots' parent
                    case "JUG_V3_R_Ring_01_JNT": HandR = t.parent; break;
                    case "JUG_V3_L_Leg_Hip_JNT": HipL = t; break;
                    case "JUG_V3_R_Leg_Hip_JNT": HipR = t; break;
                }
            }
            ElbowL = HandL != null ? HandL.parent : null; ElbowR = HandR != null ? HandR.parent : null;
            ShoulderL = ElbowL != null ? ElbowL.parent : null; ShoulderR = ElbowR != null ? ElbowR.parent : null;
            KneeL = FirstChild(HipL); FootL = FirstChild(KneeL); KneeR = FirstChild(HipR); FootR = FirstChild(KneeR);
            if (Chest == null) Chest = Model.transform;
            if (Plate == null) Plate = Chest;   // an older build without part bones
        }
        static Transform FirstChild(Transform t) => t != null && t.childCount > 0 ? t.GetChild(0) : null;

        void PlaceMarks(Material core, Material[] ventMats)
        {
            ChestRest = Root.InverseTransformPoint(Chest.position); HeadRest = Head != null ? Root.InverseTransformPoint(Head.position) : Vector3.zero;
            chestScale = Mathf.Max(1e-6f, Plate.lossyScale.x);
            // the chase lens's limb boxes: each joint's rest point held in the rigid part that moves it, so the boxes follow the visible pieces
            limbs.Clear();
            Limb(PelvisPart, Pelvis, HeadPart, Head, 0.16f);
            Limb(UpperArmL, ShoulderL, UpperArmL, ElbowL, 0.07f); Limb(ForearmL, ElbowL, ForearmL, HandL, 0.08f);
            Limb(UpperArmR, ShoulderR, UpperArmR, ElbowR, 0.07f); Limb(ForearmR, ElbowR, ForearmR, HandR, 0.08f);
            Limb(ThighL, HipL, ThighL, KneeL, 0.07f); Limb(ShinL, KneeL, ShinL, FootL, 0.07f);
            Limb(ThighR, HipR, ThighR, KneeR, 0.07f); Limb(ShinR, KneeR, ShinR, FootR, 0.07f);
            float s = 1f / chestScale;   // metres to chest units
            // the skull lens: a ball on the back plate, pushed out a little so it shows; sized in metres by Animate
            var at = Root.TransformPoint(SkullModel + new Vector3(0f, 0f, -0.012f));
            Skull = PInk.Ball(Plate, Vector3.zero, Vector3.one * SkullShutM * s, core).transform;
            Skull.name = "skull weak point"; Skull.position = at;
            FrontLens = PInk.Ball(Plate, Vector3.zero, Vector3.one * SkullShutM * s, core).transform;
            FrontLens.name = "chest weak point"; FrontLens.position = Root.TransformPoint(ChestLensModel + new Vector3(0f, 0f, 0.012f));
            // the phase vents: two columns of three bars either side of the skull, only the phase's set lit
            VentRoot = new GameObject("skull vents").transform; VentRoot.SetParent(Plate, false);
            VentRoot.position = Root.TransformPoint(SkullModel + new Vector3(0f, 0f, -0.006f)); VentRoot.rotation = Root.rotation;
            VentRoot.localScale = Vector3.one * (MetresPerUnit / chestScale);   // the vents' own unit is a model unit
            int vb = 0;
            for (int i = 0; i < 3; i++)
            {
                var g = new GameObject("vents" + (i + 1)); g.transform.SetParent(VentRoot, false); Vents[i] = g;
                foreach (var side in new[] { -1, 1 })
                    for (int n = 0; n < 3; n++)
                    {
                        var bar = PInk.Box(g.transform, new Vector3(side * 0.075f, (n - 1) * 0.028f, 0f), new Vector3(0.045f, 0.009f, 0.012f), ventMats != null && i < ventMats.Length ? ventMats[i] : core).transform;
                        ventBars[vb] = bar; ventRest[vb] = bar.localPosition; vb++;
                    }
                g.SetActive(i == 0);
            }
            // the shield stand-in's mount, in front of the chest, one metre per unit
            ShieldMount = new GameObject("v5 shield mount").transform; ShieldMount.SetParent(Plate, false);
            ShieldMount.position = Root.TransformPoint(ChestFrontModel); ShieldMount.rotation = Root.rotation;
            ShieldMount.localScale = Vector3.one * s;
        }

        void BuildGraph(AnimationClip[] loaded)
        {
            graph = PlayableGraph.Create("juggernaut v5");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            mixer = AnimationMixerPlayable.Create(graph, ClipCount);
            var output = AnimationPlayableOutput.Create(graph, "jug", Animator);
            output.SetSourcePlayable(mixer);
            ClipsLoaded = 0;
            for (int i = 0; i < ClipCount; i++)
            {
                clips[i] = loaded[i];
                if (clips[i] == null) continue;
                ClipsLoaded++;
                var p = AnimationClipPlayable.Create(graph, clips[i]);
                p.SetApplyFootIK(false); p.SetApplyPlayableIK(false);
                graph.Connect(p, 0, mixer, i);
                plays[i] = p;
            }
            graph.Play();
        }

        // kr0 report a418c332 ("put the shield on the bosses arm"): the shield rides the guard forearm, the one whose claw is further forward at the Block
        // clip's guard (GuardU). The mount is placed in that pose at the forearm's middle (between its elbow and palm joints), facing the boss's front, one
        // metre per unit; the guard's joints are kept in its frame for JuggernautV5Shield's fit. It then rides the forearm's part bone through every clip.
        void MountShieldOnArm()
        {
            if (clips[(int)Clip.Block] == null || HandL == null || HandR == null || ElbowL == null || ElbowR == null) return;
            Show(Hold(Clip.Block, GuardU), true);
            bool left = Root.InverseTransformPoint(HandL.position).z >= Root.InverseTransformPoint(HandR.position).z;
            Transform hand = left ? HandL : HandR, elbow = left ? ElbowL : ElbowR, fore = left ? ForearmL : ForearmR;
            if (fore == null) fore = elbow;
            var mid = Vector3.Lerp(elbow.position, hand.position, 0.5f);
            ShieldMount.SetParent(fore, true);
            ShieldMount.SetPositionAndRotation(mid, Root.rotation);
            var ls = fore.lossyScale; ShieldMount.localScale = new Vector3(1f / Mathf.Max(1e-6f, ls.x), 1f / Mathf.Max(1e-6f, ls.y), 1f / Mathf.Max(1e-6f, ls.z));
            GuardElbow = ShieldMount.InverseTransformPoint(elbow.position); GuardHand = ShieldMount.InverseTransformPoint(hand.position); GuardChest = ShieldMount.InverseTransformPoint(Chest.position);
            ShieldArm = fore;
            Show(IdleLoop(), true);
        }

        // The grab hand: the one higher at the grab's lift (GrabThrow 0.45); the right claw when the clip is missing.
        void PickGrip()
        {
            Grip = HandR != null ? HandR : HandL;
            if (HandL == null || HandR == null || clips[(int)Clip.GrabThrow] == null) return;
            Show(Hold(Clip.GrabThrow, 0.45f), true);
            Grip = HandL.position.y > HandR.position.y ? HandL : HandR;
            Show(IdleLoop(), true);
        }

        public float Length(Clip c) => clips[(int)c] != null ? clips[(int)c].length : 0f;

        /// One frame from the sim's Enemy: picks the clip (Choose), crossfades to it, sets its time, evaluates the graph, places the bob, sizes the lens
        /// and slides the vents. open: the core window's share (BossView's pose, 0 shut to 1 blazing); pulse its 2 Hz pulse.
        public void Animate(Enemy e, bool released, float dt, float open, float pulse)
        {
            if (e.State != EState.Recover) prev = e.State;
            if (e.Off > 0f && lastOff <= 0f) offTotal = e.Off;
            lastOff = e.Off;
            var pick = Choose(e, prev, released, offTotal);
            Current = pick;
            var shown = Show(pick, false, dt);
            // the idle bob (only the held Walk frame of a build without the Idle clip breathes), and the skull lens and vents (metres)
            bobT += dt;
            float bob = shown.Idle && !shown.Loop ? IdleBobM * Mathf.Sin(bobT * IdleBobHz * 2f * Mathf.PI) : 0f;
            Model.transform.localPosition = new Vector3(0f, bob / Mathf.Max(1e-6f, MetresPerUnit), 0f);
            Skull.localScale = Vector3.one * (Mathf.Lerp(SkullShutM, SkullOpenM + SkullPulseM * pulse, open) / chestScale);
            FrontLens.localScale = Skull.localScale;
            for (int i = 0; i < ventBars.Length; i++)
            {
                if (ventBars[i] == null) break;
                int n = i % 3; float side = (i / 3) % 2 == 0 ? -1f : 1f;
                ventBars[i].localPosition = ventRest[i] + new Vector3(side * 0.03f, (n - 1) * 0.012f, 0f) * open;
            }
        }

        public void SetPhase(int phase) { for (int i = 0; i < 3; i++) if (Vents[i] != null) Vents[i].SetActive(i == Mathf.Clamp(phase, 1, 3) - 1); }

        // Weights toward the picked clip over Fade seconds (snap: at once), its time from the pick, then one manual evaluation. Returns what it showed
        // (a missing Gallop shows the Run, any other missing clip the held Walk frame).
        Pick Show(Pick pick, bool snap, float dt = 0f)
        {
            if (!graph.IsValid()) return pick;
            int cur = (int)pick.Clip;
            if (clips[cur] == null && pick.Clip == Clip.Run16) { cur = (int)Clip.Gallop; pick.Clip = Clip.Gallop; pick.Rate *= Run16Ref / RunRef; pick.Rate = Mathf.Clamp(pick.Rate, RateLo, RateHi); }   // no funny run: the gallop
            if (clips[cur] == null && pick.Clip == Clip.SumoBlock) { cur = (int)Clip.Block; pick.Clip = Clip.Block; pick.U = pick.U < SumoGuard ? pick.U / SumoGuard * 0.35f : 0.35f + (pick.U - SumoGuard) / (SumoRelease - SumoGuard) * 0.15f; }   // no sumo block: the Block clip
            if (clips[cur] == null && pick.Clip == Clip.Gallop) { cur = (int)Clip.Run; pick.Clip = Clip.Run; }   // a build without our Gallop runs upright
            if (clips[cur] == null) { cur = (int)Clip.Walk; pick = Hold(Clip.Walk, IdleU, true); if (clips[cur] == null) return pick; }
            float len = clips[cur].length;
            if (pick.Loop)
            {
                loopU[cur] += dt * pick.Rate / Mathf.Max(1e-3f, len);
                loopU[cur] -= Mathf.Floor(loopU[cur]);
                plays[cur].SetTime(loopU[cur] * len);
            }
            else plays[cur].SetTime(Mathf.Clamp01(pick.U) * len * 0.999f);
            float step = snap || Fade <= 0f ? 1f : dt / Fade, sum = 0f;
            for (int i = 0; i < ClipCount; i++)
            {
                if (clips[i] == null) continue;
                weights[i] = Mathf.MoveTowards(weights[i], i == cur ? 1f : 0f, step);
                sum += weights[i];
            }
            for (int i = 0; i < ClipCount; i++) if (clips[i] != null) mixer.SetInputWeight(i, sum > 0f ? weights[i] / sum : (i == cur ? 1f : 0f));
            graph.Evaluate(0f);
            return pick;
        }

        /// The weight the mixer gives a clip now (tests).
        public float Weight(Clip c) => weights[(int)c];

        /// The limbs as world boxes for the chase lens (BossView.Parts): the one skinned mesh's box is the whole body, so the lens would keep out of all of it.
        public void AddParts(System.Collections.Generic.List<Bounds> parts)
        {
            float k = MetresPerUnit;
            foreach (var l in limbs)
            {
                var box = new Bounds(l.A.TransformPoint(l.At), Vector3.zero); box.Encapsulate(l.B.TransformPoint(l.Bt)); box.Expand(2f * l.R * k);
                parts.Add(box);
            }
        }
        struct LimbSeg { public Transform A, B; public Vector3 At, Bt; public float R; }
        readonly System.Collections.Generic.List<LimbSeg> limbs = new System.Collections.Generic.List<LimbSeg>(9);
        // A segment from joint ja to joint jb (original bones, read in the rest pose) carried by the parts pa and pb; the joints themselves when a part is missing.
        void Limb(Transform pa, Transform ja, Transform pb, Transform jb, float r)
        {
            if (ja == null || jb == null) return;
            if (pa == null) pa = ja; if (pb == null) pb = jb;
            limbs.Add(new LimbSeg { A = pa, B = pb, At = pa.InverseTransformPoint(ja.position), Bt = pb.InverseTransformPoint(jb.position), R = r });
        }

        public void Dispose() { if (graph.IsValid()) graph.Destroy(); live.Remove(this); }

        // A view destroyed without OnDestroy (EditMode tests: DestroyImmediate runs no OnDestroy there) leaves its graph: the next build frees it.
        static readonly System.Collections.Generic.List<JuggernautV5View> live = new System.Collections.Generic.List<JuggernautV5View>(2);
        static void SweepDestroyed()
        {
            for (int i = live.Count - 1; i >= 0; i--)
                if (live[i].Model == null) { if (live[i].graph.IsValid()) live[i].graph.Destroy(); live.RemoveAt(i); }
        }
    }
}
