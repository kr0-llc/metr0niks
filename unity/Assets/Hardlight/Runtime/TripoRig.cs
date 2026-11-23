using System.Collections.Generic;
using UnityEngine;
using PInk = Hardlight.InkKit.Ink;

namespace Hardlight.Runtime
{
    // The Breaker in Tripo ink meshes: torso, minigun arm, bunker arm and a leg (mirrored for the second) mounted on the
    // procedural rig's pivots, so Hardlight.InkKit.Breaker's animation (legs and torso apart, lag, recoil, wind-back and pile strike)
    // drives them. The PoC primitives stay under the same rig (hidden) so F1 can flip back. Runs after Breaker's LateUpdate.
    // Sizes are in the rig's own units (the Breaker is 3.7 tall; ActorViews scales it to HlTune.MechHeight).
    [DefaultExecutionOrder(100)]
    public sealed class TripoRig : MonoBehaviour, ITripoView
    {
        // tuning (rig units); public so the look can be nudged from the Editor
        public static float TorsoScale = 2.24f, MinigunScale = 1.55f, BunkerScale = 1.7f, LegScale = 1.9f;
        public static Vector3 TorsoAt = new Vector3(0, -0.25f, 0);
        public static float LegX = 0.4f;
        // v2 split parts (ASSET-033): scales in rig units, pivots as fractions of each mesh's bounds
        public static float LegWiden = 1.3f, ThighScale = 1.0f, ShinScale = 0.92f, HousingScale = 1.55f, BarrelScale = 1.05f;
        static readonly Vector3 ThighHip = new Vector3(0.5f, 0.92f, 0.45f), ShinKnee = new Vector3(0.5f, 0.93f, 0.45f);
        static readonly Vector3 HousingShoulder = new Vector3(0.5f, 0.70f, 0.10f), HousingMuzzle = new Vector3(0.5f, 0.50f, 1.0f), BarrelSeat = new Vector3(0.5f, 0.5f, 0.12f);

        static readonly Vector3 TorsoPivot = new Vector3(0.5f, 0f, 0.45f);
        public static Vector3 SocketL = new Vector3(0.08f, 0.58f, 0.55f), SocketR = new Vector3(0.92f, 0.58f, 0.55f);
        public static Vector3 MinigunPivot = new Vector3(0.75f, 0.85f, 0.14f), BunkerPivot = new Vector3(0.5f, 0.85f, 0.38f);
        static readonly Vector3 LegPivot = new Vector3(0.5f, 0.87f, 0.40f);
        static readonly Vector3 ArmLRest = new Vector3(-1.05f, 0.25f, 0.05f), ArmRRest = new Vector3(1.05f, 0.25f, 0.05f);

        Hardlight.InkKit.Breaker b;
        bool r5; float torYaw, tu; Vector3 torPivot, torAt;

        // A point of the mounted torso (fractions of its bounds), slimmed with it in r5/r6.
        Vector3 TorsoPoint(TripoAsset tor, Vector3 uvw)
        {
            var p = TripoKit.Point(tor, torYaw, TorsoScale, torPivot, torAt, uvw);
            if (!r5) return p;
            var d = p - torAt; return torAt + new Vector3(d.x * R5.TorsoWidth, d.y, d.z * R5.TorsoWidth);
        }

        static Material Grade(Material m) { TripoKit.GradeCrew(m); return m; }
        // Narrows a mounted mesh by w across its width and depth about its pivot point (r6: the torso 0.9 wide and deep). The yaw is about Y,
        // so an equal scale on the mesh's X and Z is the same scale on the oriented X and Z.
        static void Slim(Transform t, TripoAsset a, float yaw, float scale, Vector3 uvw, Vector3 target, float w)
        {
            var s = new Vector3(scale * w, scale, scale * w);
            t.localScale = s;
            t.localPosition = target - Vector3.Scale(s, TripoKit.Frac(TripoKit.Oriented(a, yaw), uvw));
        }
        // An r5 part's vertices are in torso units about its own pivot (export-unity.py): scale by tu, mirror X for the left leg.
        static void Hang(Transform pivot, TripoAsset a, float tu, int side, Material m, string name)
        {
            var go = TripoKit.Mount(pivot, a, 0f, tu, Vector3.zero, Vector3.zero, m, name);
            go.transform.localPosition = Vector3.zero;
            go.transform.localScale = new Vector3(side < 0 ? -tu : tu, tu, tu);   // the right leg is the baked one; X is the model's right in Unity
        }

        /// The kept r5 assembly (ASSET-051, art/characters/breaker/canon/assembled-r5-4-views.jpg) in rig units. Numbers from
        /// art/hardlight/meshes/breaker/breaker-r5.unity.json, in torso units (TU: the torso mesh is 1 tall) relative to the torso's bounds
        /// point (0.5, 0, 0.5), with glTF's X flipped to Unity's. The legs stay centred under the rig; the torso shifts to sit on the pelvis.
        public static class R5
        {
            public const float TorsoYaw = -5f;
            /// r6 proportions (kr0 keep 2026-11-21, against the canon turnaround): the torso 0.9 wide and deep, arms and weapons 1.7x.
            /// The thigh (1.25x) and shin (1.7x) girth is baked into the GLBs.
            public const float TorsoWidth = 0.9f, ArmScale = 1.7f;
            /// The light-gun shoulder (quality pass 2026-11-21): the torso wears a mirrored pauldron there (MirrorPauldron) and the minigun arm,
            /// its own shoulder plate cut off (GunShoulderCutY), hangs from under it like the bunker arm from the other one.
            public static Vector3 SocketL = new Vector3(0.08f, 0.66f, 0.55f), MinigunPivot = new Vector3(0.55f, 0.65f, 0.14f);                                               // glTF +5 (the centreline fix) is -5 about Unity's Y
            public static readonly Vector3 HipR = new Vector3(0.217f, -0.11325f, 0.08225f), HipL = new Vector3(-0.34977f, -0.1092f, 0.08225f);   // r6 (torso 0.9 wide and deep)
            public const float ThighLength = 0.45f, ShinToSole = 0.45f, SoleY = -1.01325f;
            public static readonly Vector3 TorsoBase = new Vector3(0.5f, 0f, 0.5f);
            public const float HipY = -0.1f;                                                 // the rig's hip joints sit 0.1 under the Hips pivot
            static Vector3 Mid => (HipR + HipL) * 0.5f;
            public static float HalfHipWidth => (HipR.x - HipL.x) * 0.5f;
            /// Hips-space point of the torso's bounds point (0.5, 0, 0.5): the hip midpoint stays at (0, HipY, 0).
            public static Vector3 TorsoBaseAt(float tu) => new Vector3(0, HipY, 0) - tu * Mid;
            public static Vector3 PelvisAt(float tu) => TorsoBaseAt(tu);                     // the pelvis is baked about the same point
            public static float HipHeight(float tu) => -HipY - tu * (SoleY - Mid.y);         // feet on the ground

            public static void SeatTorso(TripoAsset tor, float baseYaw, float scale, out float yaw, out Vector3 pivot, out Vector3 at, out float tu)
            {
                yaw = baseYaw + TorsoYaw; pivot = TorsoBase;
                tu = scale * TripoKit.Oriented(tor, yaw).size.y;
                at = TorsoBaseAt(tu) - new Vector3(0, 0.25f, 0);                             // TorsoPitch sits 0.25 above the Hips (Breaker.TorsoYaw)
            }

            /// Moves the rig's hip, knee and ankle pivots and the hip height to the r5 legs.
            public static void Fit(Hardlight.InkKit.Breaker b, float tu)
            {
                b.HipHeight = HipHeight(tu);
                foreach (var side in new[] { -1, 1 })
                {
                    var th = b.Hips.Find(side < 0 ? "ThighL" : "ThighR");
                    th.localPosition = new Vector3(side * HalfHipWidth * tu, HipY, 0);
                    var sh = th.Find("Shin"); sh.localPosition = new Vector3(0, -ThighLength * tu, 0);
                    var ft = sh.Find("Foot"); if (ft != null) ft.localPosition = new Vector3(0, -ShinToSole * tu, 0);
                }
            }
        }
        /// Joint drums (quality pass 2026-11-21, kr0: "knee and hip joints are misaligned and overlap oddly"): the kept thigh and shin only
        /// overlap about 0.1 torso units round the knee, so a stride opened a gap there, and the hip showed no joint at all. The canon
        /// turnaround has a dark axle drum at each knee and hip; each is a cylinder across the leg on the rig's own pivot (so it turns with the
        /// joint and always fills it). Torso units: x diameter, y length across the leg, z the end cap's diameter (0: none); the offset is
        /// (inward toward the pelvis, up, forward) from the pivot.
        public static Vector3 KneeDrum = new Vector3(0.15f, 0.24f, 0.1f), KneeDrumAt = new Vector3(0.015f, 0f, 0.02f);
        public static Vector3 HipDrum = new Vector3(0.14f, 0.2f, 0f), HipDrumAt = new Vector3(0.09f, 0f, 0f);
        public static Color DrumDark = new Color32(0x3a, 0x38, 0x3c, 0xff), DrumRib = new Color32(0x24, 0x22, 0x26, 0xff), DrumCap = new Color32(0x5f, 0x5b, 0x5c, 0xff);
        static void JointDrum(Transform pivot, int side, float tu, Vector3 size, Vector3 at, string name)
        {
            if (size.x <= 0f) return;
            var d = PInk.Pivot(pivot, name, new Vector3(-side * at.x, at.y, at.z) * tu);
            var axis = new Vector3(0, 0, 90);
            Ink(PInk.Cyl(d, Vector3.zero, size.x * tu, size.y * tu, PInk.Mat(DrumDark, PInk.Pink), axis));
            foreach (var f in new[] { -0.3f, 0.3f })   // two ribs, so it reads as a machined joint
                Ink(PInk.Cyl(d, new Vector3(f * size.y * tu, 0, 0), size.x * 1.12f * tu, size.y * 0.12f * tu, PInk.Mat(DrumRib, PInk.Pink), axis));
            if (size.z > 0f) Ink(PInk.Cyl(d, new Vector3(side * size.y * 0.5f * tu, 0, 0), size.z * tu, 0.03f * tu, PInk.Mat(DrumCap, PInk.Pink), axis));   // the capped outer end
        }
        static void Ink(GameObject g) { var r = g.GetComponent<MeshRenderer>(); r.renderingLayerMask |= Feel.HlLook.ActorLayer; }   // inked and hatched with the mech
        Renderer[] primitives;
        readonly List<GameObject> parts = new List<GameObject>();
        Transform armL, armR, legL, legR, thighL, thighR, shinL, shinR;
        Transform bunkerMesh, miniMesh, barrelPivot, gunSpin;   // gunSpin: the one-piece minigun's barrels, split off and spun about the gun's axis
        bool split, splitGun;   // splitGun: the v2 housing and barrel cluster on the minigun arm (not with r5/r6)
        Vector3 socketL, socketR, bunkerAt, miniAt, barrelAt;
        float kickPhase;
        // look 6: held-pose flinch on a hit (snap, hold 0.08 s, ease out) and squash and stretch on jet and landing
        float flinchT = -1f, flinchSign = 1f, squash, stretch = 1f; bool wasGrounded = true; Vector3 baseScale;
        public void Flinch() { flinchT = 0f; flinchSign = -flinchSign; }
        bool built, on, hideMini, hideBunker;

        public bool Built => built;
        public bool Showing => on;

        // the skin (MechSkins): every Tripo material of this rig, painted for this pilot
        readonly List<Material> skinned = new List<Material>();
        int pilot;
        static readonly List<TripoRig> live = new List<TripoRig>();

        /// The pilot index picks the neon colours of the skin (P1 pink tags and cyan lamps, P2 the other way round, ...).
        public static TripoRig Attach(Hardlight.InkKit.Breaker breaker, int pilot = 0)
        {
            var r = breaker.gameObject.AddComponent<TripoRig>();
            r.pilot = pilot;
            r.Setup(breaker);
            return r;
        }

        void Setup(Hardlight.InkKit.Breaker breaker)
        {
            b = breaker;
            primitives = b.GetComponentsInChildren<Renderer>(true);
            TripoKit.Register(this);
            live.Add(this);
            Build();
            ApplyTripo(TripoKit.Enabled);
        }

        void OnDestroy() { TripoKit.Unregister(this); live.Remove(this); FreeMaterials(); }

        // This rig made its Tripo and vent materials (TripoKit.MakeMaterial, PInk.Glow); it frees them when it goes or rebuilds.
        static void Kill(Object o) { if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }
        void FreeMaterials()
        {
            foreach (var m in skinned) if (m != null) Kill(m);
            skinned.Clear();
            if (ventMat != null) Kill(ventMat);
            ventMat = null; vents = null;
        }

        /// Repaints every live mech in the selected skin (an A/B from the Editor or a dev command: MechSkins.Selected, then this).
        public static void RepaintAll() { foreach (var r in live) if (r != null) r.Repaint(); }
        public void Repaint()
        {
            foreach (var m in skinned) if (m != null) MechSkins.Paint(m, MechSkins.Current, pilot);
            PaintVents();
        }

        // The skin's two exhaust vents on the torso's back glow in the pilot's lamp colour (canon Breaker: two glowing vents at the
        // back), so the chase camera, which mostly sees the back, gets the neon too. Hidden in the stock skin.
        public static Vector3 VentL = new Vector3(0.3f, 0.24f, 0.02f), VentR = new Vector3(0.7f, 0.24f, 0.02f);
        public static float VentSize = 0.28f;
        Transform vents; Material ventMat;
        void BuildVents(TripoAsset tor, float yaw)
        {
            vents = PInk.Pivot(b.TorsoPitch, "skin vents", Vector3.zero);
            ventMat = new Material(PInk.Glow(MechSkins.Cyan, 2.6f, MechSkins.Cyan)) { name = "skin vent" };   // own copy: PInk.Glow is a shared cache
            foreach (var uvw in new[] { VentL, VentR })
            {
                var at = TorsoPoint(tor, uvw);
                var v = PInk.Cyl(vents, at, VentSize, 0.08f, ventMat, new Vector3(90, 0, 0));
                v.GetComponent<MeshRenderer>().renderingLayerMask |= Feel.HlLook.ActorLayer;   // a lamp left out of the actor mask gets inked over
            }
            parts.Add(vents.gameObject);
            PaintVents();
        }
        void PaintVents()
        {
            if (vents == null) return;
            var s = MechSkins.Current; MechSkins.Neon(pilot, out _, out var lamp);
            vents.localScale = s.Stock ? Vector3.zero : Vector3.one;
            ventMat.SetColor("_BaseColor", lamp); ventMat.SetColor("_EmissionColor", lamp * 2.6f);
        }
        Material Skin(Material m) { MechSkins.Paint(m, MechSkins.Current, pilot); skinned.Add(m); return m; }

        void Build()
        {
            var tor = TripoKit.Get(TripoPart.Torso); var mini = TripoKit.Get(TripoPart.Minigun);
            var bun = TripoKit.Get(TripoPart.Bunker); var leg = TripoKit.Get(TripoPart.Leg);
            if (tor == null || mini == null || bun == null || leg == null || b.TorsoPitch == null) return;
            var net = PInk.Pink;
            var mTor = TripoKit.MakeMaterial(tor, net); var mMini = TripoKit.MakeMaterial(mini, net);
            var mBun = TripoKit.MakeMaterial(bun, net); var mLeg = TripoKit.MakeMaterial(leg, net);
            TripoKit.GradeCrew(mTor); TripoKit.GradeCrew(mMini); TripoKit.GradeCrew(mBun); TripoKit.GradeCrew(mLeg);
            Skin(mTor); Skin(mMini); Skin(mBun); Skin(mLeg);
            var yaw = TripoKit.Yaw;

            // torso on the pitch pivot, bottom centre just under it where the pelvis plate meets the legs. With the r5 pelvis and legs
            // (R5) the torso takes the kept assembly's place instead: yawed onto its mirror plane and seated on the pelvis.
            var pel = TripoKit.Get(TripoPart.BreakerPelvis); var thi5 = TripoKit.Get(TripoPart.BreakerR5Thigh); var shn5 = TripoKit.Get(TripoPart.BreakerR5Shin);
            r5 = pel != null && thi5 != null && shn5 != null && b.Hips.Find("ThighL") != null && b.Hips.Find("ThighR") != null;
            torYaw = yaw[0]; torPivot = TorsoPivot; torAt = TorsoAt;
            if (r5) R5.SeatTorso(tor, yaw[0], TorsoScale, out torYaw, out torPivot, out torAt, out tu);
            var torGo = TripoKit.Mount(b.TorsoPitch, tor, torYaw, TorsoScale, torPivot, torAt, mTor, "tripo torso");
            if (r5) Slim(torGo.transform, tor, torYaw, TorsoScale, torPivot, torAt, R5.TorsoWidth);
            if (r5) MirrorPauldron(tor, torGo);
            parts.Add(torGo);
            float arm = r5 ? R5.ArmScale : 1f;
            socketL = TorsoPoint(tor, r5 ? R5.SocketL : SocketL); socketR = TorsoPoint(tor, SocketR);
            BuildVents(tor, torYaw);

            // arms: a pivot at each shoulder socket that copies the rig's arm pose (recoil, wind-back), the mesh hung from its shoulder
            armL = PInk.Pivot(b.TorsoPitch, "tripo armL", socketL);
            var hou = TripoKit.Get(TripoPart.Housing); var bar = TripoKit.Get(TripoPart.Barrels);
            split = hou != null && bar != null && TripoKit.Get(TripoPart.Thigh) != null && TripoKit.Get(TripoPart.Shin) != null;
            // r5/r6 (canon assembled-r6): the one-piece minigun arm, as the kept assembly wears it. The v2 housing and barrel cluster
            // at the r6 1.7x scale came apart (the barrels hung off the housing's muzzle, the gun jutted sideways in the garage).
            splitGun = split && !r5;
            if (splitGun)
            {
                var mHou = TripoKit.MakeMaterial(hou, net); var mBar = TripoKit.MakeMaterial(bar, net);
                TripoKit.GradeCrew(mHou); TripoKit.GradeCrew(mBar); Skin(mHou); Skin(mBar);
                miniMesh = TripoKit.Mount(armL, hou, yaw[(int)TripoPart.Housing], HousingScale * arm, HousingShoulder, Vector3.zero, mHou, "tripo minigun housing").transform;
                var muzzle = TripoKit.Point(hou, yaw[(int)TripoPart.Housing], HousingScale * arm, HousingShoulder, Vector3.zero, HousingMuzzle);
                barrelPivot = PInk.Pivot(armL, "tripo barrels", muzzle);
                TripoKit.Mount(barrelPivot, bar, yaw[(int)TripoPart.Barrels], BarrelScale * arm, BarrelSeat, Vector3.zero, mBar, "tripo barrel cluster");
                barrelAt = muzzle;
            }
            else
            {
                miniMesh = TripoKit.Mount(armL, mini, yaw[1], MinigunScale * arm, r5 ? R5.MinigunPivot : MinigunPivot, Vector3.zero, mMini, "tripo minigun").transform;
                SplitBarrels(mini, miniMesh, mMini, r5 ? GunShoulderCutY : float.MaxValue);
            }
            miniAt = miniMesh.localPosition; parts.Add(armL.gameObject);
            armR = PInk.Pivot(b.TorsoPitch, "tripo armR", socketR);
            bunkerMesh = TripoKit.Mount(armR, bun, yaw[2], BunkerScale * arm, BunkerPivot, Vector3.zero, mBun, "tripo bunker").transform;
            bunkerAt = bunkerMesh.localPosition; parts.Add(armR.gameObject);

            // legs: v2 puts a thigh on each rig hip pivot and a shin on each rig Shin pivot, so the knee folds with the rig's walk cycle;
            // v1's one rigid leg (hip plus half the knee) stays as the fallback
            thighL = b.Hips.Find("ThighL"); thighR = b.Hips.Find("ThighR");
            shinL = thighL != null ? thighL.Find("Shin") : null; shinR = thighR != null ? thighR.Find("Shin") : null;
            if (thighL == null || thighR == null || shinL == null || shinR == null) return;
            if (r5)
            {
                // ASSET-051 r5 (kr0 keep 2026-11-21): the pelvis rides the hips, each thigh hangs from its hip ball and each shin from its
                // knee ball, so the rig's walk cycle drives the kept meshes; the rig's joints move to the assembly's (R5.Fit)
                var mPel = Skin(Grade(TripoKit.MakeMaterial(pel, net))); var mThi = Skin(Grade(TripoKit.MakeMaterial(thi5, net))); var mShn = Skin(Grade(TripoKit.MakeMaterial(shn5, net)));
                R5.Fit(b, tu);
                var pp = PInk.Pivot(b.Hips, "tripo pelvis", R5.PelvisAt(tu));
                Hang(pp, pel, tu, 1, mPel, "tripo pelvis mesh");
                foreach (var side in new[] { -1, 1 })
                {
                    var th = side < 0 ? thighL : thighR; var sh = side < 0 ? shinL : shinR;
                    var hp = PInk.Pivot(th, "tripo thigh", Vector3.zero); var sp = PInk.Pivot(sh, "tripo shin", Vector3.zero);
                    Hang(hp, thi5, tu, side, mThi, "tripo thigh mesh"); Hang(sp, shn5, tu, side, mShn, "tripo shin mesh");
                    JointDrum(hp, side, tu, HipDrum, HipDrumAt, "tripo hip drum"); JointDrum(sp, side, tu, KneeDrum, KneeDrumAt, "tripo knee drum");
                    parts.Add(hp.gameObject); parts.Add(sp.gameObject);
                }
                parts.Add(pp.gameObject);
                SplitSpike(bun, bunkerMesh, mBun);
                FitItemAnchors(torGo.transform, shn5, tu);
                built = true;
                return;
            }
            var thi = TripoKit.Get(TripoPart.Thigh); var shn = TripoKit.Get(TripoPart.Shin);
            if (split && thi != null && shn != null)
            {
                var mThi = TripoKit.MakeMaterial(thi, net); var mShn = TripoKit.MakeMaterial(shn, net);
                TripoKit.GradeCrew(mThi); TripoKit.GradeCrew(mShn); Skin(mThi); Skin(mShn);
                foreach (var side in new[] { -1, 1 })
                {
                    var th = side < 0 ? thighL : thighR; var sh = side < 0 ? shinL : shinR;
                    var hp = PInk.Pivot(th, "tripo thigh", Vector3.zero); var sp = PInk.Pivot(sh, "tripo shin", Vector3.zero);
                    hp.localScale = new Vector3(side * LegWiden, 1, LegWiden * 0.95f); sp.localScale = new Vector3(side * LegWiden, 1, LegWiden * 0.95f);    // wider legs, mirrored on the right (a hero mech stands on stout legs)
                    TripoKit.Mount(hp, thi, yaw[(int)TripoPart.Thigh], ThighScale, ThighHip, Vector3.zero, mThi, "tripo thigh mesh");
                    TripoKit.Mount(sp, shn, yaw[(int)TripoPart.Shin], ShinScale, ShinKnee, Vector3.zero, mShn, "tripo shin mesh");
                    parts.Add(hp.gameObject); parts.Add(sp.gameObject);
                }
            }
            else
            {
                split = false;
                legL = PInk.Pivot(b.Hips, "tripo legL", new Vector3(-LegX, -0.1f, 0));
                TripoKit.Mount(legL, leg, yaw[3], LegScale, LegPivot, Vector3.zero, mLeg, "tripo leg");
                legR = PInk.Pivot(b.Hips, "tripo legR", new Vector3(LegX, -0.1f, 0));
                legR.localScale = new Vector3(-1, 1, 1);
                TripoKit.Mount(legR, leg, yaw[3], LegScale, LegPivot, Vector3.zero, mLeg, "tripo leg");
                parts.Add(legL.gameObject); parts.Add(legR.gameObject);
            }
            built = true;
        }

        public void ApplyTripo(bool show)
        {
            on = show && built;
            if (primitives != null) foreach (var r in primitives) if (r != null) r.enabled = !on;
            foreach (var p in parts) if (p != null) p.SetActive(on);
            RefreshArms();
        }


        // The one-piece minigun arm (r5/r6, canon assembled-r6) keeps its look and its spin: the triangles of the barrel cluster (the front 45% of
        // the mesh, mesh-local -X is the muzzle) are copied into their own mesh on a pivot through the cluster's axis, and the arm mesh keeps the rest.
        // The pivot takes the rig's barrel spin in LateUpdate. Built once per mesh.
        static Mesh gunRest, gunBarrels; static Vector3 gunAxis; static Mesh gunSrc; static float gunCut;
        public static float BarrelCutX = -0.02f;   // mesh-local X: triangles whose centre is left of this are barrels
        public static float GunShoulderCutY = 0.12f;   // mesh-local Y: triangles whose centre is above this (the arm's shoulder plate and disc) go
        void SplitBarrels(TripoAsset a, Transform arm, Material mat, float cutY)
        {
            if (a == null || a.Mesh == null || !a.Mesh.isReadable) return;
            if (gunSrc != a.Mesh || gunRest == null || gunBarrels == null || gunCut != cutY)
            {
                var m = a.Mesh; var v = m.vertices; var tri = m.triangles;
                var rest = new List<int>(); var bar = new List<int>();
                Vector3 lo = new Vector3(1e9f, 1e9f, 1e9f), hi = -lo;
                for (int i = 0; i + 2 < tri.Length; i += 3)
                {
                    float cx = (v[tri[i]].x + v[tri[i + 1]].x + v[tri[i + 2]].x) / 3f;
                    float cy = (v[tri[i]].y + v[tri[i + 1]].y + v[tri[i + 2]].y) / 3f;
                    if (cy > cutY) continue;   // the arm's own square shoulder plate and disc: the torso's mirrored pauldron covers the shoulder now
                    var into = cx < BarrelCutX ? bar : rest;
                    into.Add(tri[i]); into.Add(tri[i + 1]); into.Add(tri[i + 2]);
                    if (cx < BarrelCutX - 0.2f) for (int k = 0; k < 3; k++) { lo = Vector3.Min(lo, v[tri[i + k]]); hi = Vector3.Max(hi, v[tri[i + k]]); }   // the tips: the cluster's axis
                }
                if (bar.Count == 0 || rest.Count == 0) return;
                gunRest = Instantiate(m); gunRest.name = "minigun rest"; gunRest.SetTriangles(rest, 0);
                gunBarrels = Instantiate(m); gunBarrels.name = "minigun barrels"; gunBarrels.SetTriangles(bar, 0);
                gunRest.RecalculateBounds(); gunBarrels.RecalculateBounds();
                gunAxis = new Vector3(0f, (lo.y + hi.y) * 0.5f, (lo.z + hi.z) * 0.5f); gunSrc = m; gunCut = cutY;
            }
            arm.GetComponent<MeshFilter>().sharedMesh = gunRest;
            gunSpin = PInk.Pivot(arm, "tripo gun spin", gunAxis);
            var bg = new GameObject("tripo barrels (one piece)"); bg.transform.SetParent(gunSpin, false); bg.transform.localPosition = -gunAxis;
            bg.AddComponent<MeshFilter>().sharedMesh = gunBarrels;
            var mr = bg.AddComponent<MeshRenderer>(); var src = arm.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat; mr.shadowCastingMode = src.shadowCastingMode; mr.receiveShadows = true; mr.renderingLayerMask = src.renderingLayerMask;
        }

        // The torso mesh is lopsided: a big rounded pauldron over the heavy arm, only an open socket ring over the light gun. The canon
        // turnaround (art/characters/breaker/canon/turnaround-v1.jpg) has a pauldron on both shoulders, so with r5/r6 the light-gun side wears
        // a mirror of the heavy side's. The body is symmetric about mesh-local z = PauldronMirrorZ (its paired vents and lamps say so):
        // every triangle more than PauldronCut out on the ring side (-z) goes, and every triangle more than
        // PauldronCut out on the pauldron side is copied across the mirror plane; the two bands overlap by
        // PauldronOverlap so the seam has no cracks. Built once per mesh.
        public static float PauldronMirrorZ = -0.082f, PauldronCut = 0.3f, PauldronOverlap = 0.04f;
        static Mesh torsoMirrored, torsoSrc; static Vector3 torsoKey;
        static void MirrorPauldron(TripoAsset a, GameObject torso)
        {
            if (a == null || a.Mesh == null || !a.Mesh.isReadable) return;
            var key = new Vector3(PauldronMirrorZ, PauldronCut, PauldronOverlap);
            if (torsoSrc != a.Mesh || torsoMirrored == null || torsoKey != key)
            {
                var m = a.Mesh; var v = m.vertices; var n = m.normals; var uv = m.uv; var tan = m.tangents; var col = m.colors; var tri = m.triangles;
                bool hasN = n.Length == v.Length, hasUv = uv.Length == v.Length, hasT = tan.Length == v.Length, hasC = col.Length == v.Length;
                var V = new List<Vector3>(v); var N = hasN ? new List<Vector3>(n) : null; var U = hasUv ? new List<Vector2>(uv) : null;
                var T = hasT ? new List<Vector4>(tan) : null; var C = hasC ? new List<Color>(col) : null;
                var keep = new List<int>(tri.Length + tri.Length / 4); var copy = new Dictionary<int, int>();
                int Mirror(int i)
                {
                    if (copy.TryGetValue(i, out var j)) return j;
                    j = V.Count; copy[i] = j;
                    var p = v[i]; V.Add(new Vector3(p.x, p.y, 2f * PauldronMirrorZ - p.z));
                    if (hasN) { var q = n[i]; N.Add(new Vector3(q.x, q.y, -q.z)); }
                    if (hasUv) U.Add(uv[i]);
                    if (hasT) { var t = tan[i]; T.Add(new Vector4(t.x, t.y, -t.z, -t.w)); }
                    if (hasC) C.Add(col[i]);
                    return j;
                }
                for (int i = 0; i + 2 < tri.Length; i += 3)
                {
                    float d = (v[tri[i]].z + v[tri[i + 1]].z + v[tri[i + 2]].z) / 3f - PauldronMirrorZ;   // > 0: the pauldron side
                    if (d < -PauldronCut - PauldronOverlap) continue;                                       // the socket ring
                    keep.Add(tri[i]); keep.Add(tri[i + 1]); keep.Add(tri[i + 2]);
                    if (d > PauldronCut - PauldronOverlap) { keep.Add(Mirror(tri[i])); keep.Add(Mirror(tri[i + 2])); keep.Add(Mirror(tri[i + 1])); }   // mirrored: flip the winding
                }
                if (torsoMirrored != null) Kill(torsoMirrored);
                torsoMirrored = new Mesh { name = m.name + " (two pauldrons)", indexFormat = V.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : m.indexFormat };
                torsoMirrored.SetVertices(V); if (hasN) torsoMirrored.SetNormals(N); if (hasUv) torsoMirrored.SetUVs(0, U);
                if (hasT) torsoMirrored.SetTangents(T); if (hasC) torsoMirrored.SetColors(C);
                torsoMirrored.SetTriangles(keep, 0); torsoMirrored.RecalculateBounds(); torsoSrc = m; torsoKey = key;
            }
            torso.GetComponent<MeshFilter>().sharedMesh = torsoMirrored;
        }

        // ---- item anchors (r5/r6, 2026-11-21): the item views (ItemViews, ItemMounts) are authored on the procedural rig's Body, forearms
        // and shins, which no longer line up with the kept meshes (arms 1.7x, a wider torso, longer legs). With the Tripo look on, each
        // anchor is fitted onto its mesh: the forearms ride the minigun's barrel axis and the bunker's spike axis (so a new light gun takes
        // the barrels' place, a new heavy the spike's, and the muzzle and lance tip follow), ItemBody maps the primitive body's bounds onto
        // the torso's (shoulder items land on the pauldrons, chest plates on the chest, reactors on the back), and ItemShin maps the
        // primitive shin and foot onto the kept shin. With the look off (F1) every anchor goes back to the primitives.
        public bool FitsItems => fitted;
        bool fitted;
        Transform foreL, foreR, foreLHome, foreRHome, fitL, fitR, itemBody, itemShoulder, itemChest, primBody; Vector3 shoulderAt, chestAt; readonly List<Transform> itemShins = new List<Transform>();
        Vector3 foreLAt, foreRAt, bodyAt, bodyScale; readonly List<Vector3> shinAt = new List<Vector3>(), shinScale = new List<Vector3>();
        Transform spike;
        public static float SpikeCutZ = -0.2f;                                  // bunker mesh-local z: triangles beyond it (toward -z) are the spike
        static readonly Vector3 SpikeBase = new Vector3(0f, -0.25f, -0.2f), SpikeTip = new Vector3(0f, -0.23f, -0.5f);   // the spike's axis, mesh-local
        const float PrimBarrelBase = 1.1f, PrimBarrelTip = 2.2f, PrimLanceBase = 1.15f, PrimLanceTip = 2.33f;          // the same along the primitive forearms

        static Mesh spikeRest, spikeMesh, spikeSrc;
        void SplitSpike(TripoAsset a, Transform arm, Material mat)
        {
            if (a == null || a.Mesh == null || !a.Mesh.isReadable || arm == null) return;
            if (spikeSrc != a.Mesh || spikeRest == null)
            {
                var m = a.Mesh; var v = m.vertices; var tri = m.triangles; var rest = new List<int>(); var sp = new List<int>();
                for (int i = 0; i + 2 < tri.Length; i += 3)
                {
                    float cz = (v[tri[i]].z + v[tri[i + 1]].z + v[tri[i + 2]].z) / 3f;
                    var into = cz < SpikeCutZ ? sp : rest; into.Add(tri[i]); into.Add(tri[i + 1]); into.Add(tri[i + 2]);
                }
                if (sp.Count == 0 || rest.Count == 0) return;
                spikeRest = Instantiate(m); spikeRest.name = "bunker rest"; spikeRest.SetTriangles(rest, 0); spikeRest.RecalculateBounds();
                spikeMesh = Instantiate(m); spikeMesh.name = "bunker spike"; spikeMesh.SetTriangles(sp, 0); spikeMesh.RecalculateBounds(); spikeSrc = m;
            }
            arm.GetComponent<MeshFilter>().sharedMesh = spikeRest;
            var go = new GameObject("tripo spike"); go.transform.SetParent(arm, false);
            go.AddComponent<MeshFilter>().sharedMesh = spikeMesh;
            var mr = go.AddComponent<MeshRenderer>(); var src = arm.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat; mr.shadowCastingMode = src.shadowCastingMode; mr.receiveShadows = true; mr.renderingLayerMask = src.renderingLayerMask;
            spike = go.transform;
        }

        // A pivot under parent whose local +z runs from a to b (parent space) and whose scale maps primLen primitive units onto |b - a|,
        // placed so the primitive point z = primAt lands on a.
        static Transform AxisPivot(Transform parent, string name, Vector3 a, Vector3 b, Vector3 up, float primAt, float primLen)
        {
            var dir = (b - a); float len = dir.magnitude; dir /= Mathf.Max(len, 1e-5f);
            var t = PInk.Pivot(parent, name, Vector3.zero);
            t.localRotation = Quaternion.LookRotation(dir, up);
            float s = len / primLen; t.localScale = Vector3.one * s;
            t.localPosition = a - dir * primAt * s;
            return t;
        }

        static Bounds LocalBounds(Transform space, Transform root, System.Func<Transform, bool> skip)
        {
            bool any = false; var bb = new Bounds();
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null || (skip != null && skip(mf.transform))) continue;
                var m = space.worldToLocalMatrix * mf.transform.localToWorldMatrix; var b = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var c = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var p = m.MultiplyPoint3x4(c);
                    if (!any) { bb = new Bounds(p, Vector3.zero); any = true; } else bb.Encapsulate(p);
                }
            }
            return bb;
        }
        static bool Under(Transform t, Transform root) { for (; t != null; t = t.parent) if (t == root) return true; return false; }
        static Vector3 Div(Vector3 a, Vector3 b) => new Vector3(a.x / Mathf.Max(b.x, 1e-4f), a.y / Mathf.Max(b.y, 1e-4f), a.z / Mathf.Max(b.z, 1e-4f));

        void FitItemAnchors(Transform torso, TripoAsset shin, float tu)
        {
            primBody = b.TorsoPitch.Find("Body");
            foreL = b.ArmL != null ? b.ArmL.Find("ForearmL") : null; foreR = b.ArmR != null ? b.ArmR.Find("ForearmR") : null;
            if (primBody == null || foreL == null || foreR == null || miniMesh == null || bunkerMesh == null) return;
            foreLHome = foreL.parent; foreRHome = foreR.parent; foreLAt = foreL.localPosition; foreRAt = foreR.localPosition;
            // forearms: the minigun's barrel axis (gunAxis, mesh-local -X is the muzzle) and the bunker's spike axis, in each arm pivot's space
            var mL = armL.worldToLocalMatrix * miniMesh.localToWorldMatrix;
            var bL = mL.MultiplyPoint3x4(new Vector3(BarrelCutX, gunAxis.y, gunAxis.z)); var tL = mL.MultiplyPoint3x4(new Vector3(-0.5f, gunAxis.y, gunAxis.z));
            fitL = AxisPivot(armL, "item forearm L", bL, tL, mL.MultiplyVector(Vector3.up), PrimBarrelBase, PrimBarrelTip - PrimBarrelBase);
            var mR = armR.worldToLocalMatrix * bunkerMesh.localToWorldMatrix;
            fitR = AxisPivot(armR, "item forearm R", mR.MultiplyPoint3x4(SpikeBase), mR.MultiplyPoint3x4(SpikeTip), mR.MultiplyVector(Vector3.up), PrimLanceBase, PrimLanceTip - PrimLanceBase);
            // the body: the primitive body's own shapes (not the arms) onto the torso mesh, per axis
            var pb = LocalBounds(b.TorsoPitch, primBody, t => (b.ArmL != null && Under(t, b.ArmL)) || (b.ArmR != null && Under(t, b.ArmR)));
            var tb = LocalBounds(b.TorsoPitch, torso, null);
            bodyScale = Div(tb.size, pb.size);
            bodyAt = tb.center - Vector3.Scale(bodyScale, pb.center - primBody.localPosition);
            itemBody = PInk.Pivot(b.TorsoPitch, "ItemBody", primBody.localPosition);
            // the light-gun shoulder: shoulder items (mortar, magnet, uplink, cryo, flash-vent) stand on the primitive pad at about
            // body (-1, 0.8, -0.05); seat that point on the top of the mirrored pauldron instead
            var top = PauldronTop(torso);
            shoulderAt = top - ShoulderSeat;
            itemShoulder = PInk.Pivot(b.TorsoPitch, "ItemShoulder", primBody.localPosition);
            // the chest: chest plates (nanite, composite, slag) sit on the primitive ball's front (body z 0.8); move them back onto the
            // torso's own front at that height (the whole-bounds map leaves them standing off it)
            var chestY = bodyAt.y + bodyScale.y * ChestSeat.y; var mapped = bodyAt.z + bodyScale.z * ChestSeat.z;
            chestAt = bodyAt + new Vector3(0f, 0f, ChestFront(torso, tb.center.x, chestY) - mapped);
            itemChest = PInk.Pivot(b.TorsoPitch, "ItemChest", primBody.localPosition);
            // the shins: the primitive shin and foot (knee at 0, sole 0.9 down, 0.62 wide, z -0.355 to 0.62) onto the kept shin
            var pShin = new Bounds(new Vector3(0f, -0.45f, 0.1325f), new Vector3(0.62f, 0.9f, 0.975f));
            foreach (var th in new[] { thighL, thighR })
            {
                var sh = th != null ? th.Find("Shin") : null; var mesh = sh != null ? sh.Find("tripo shin") : null;
                if (mesh == null) continue;
                var sb = LocalBounds(sh, mesh, t => t.parent != null && t.parent.name.Contains("drum"));   // the shin mesh, not its knee drum
                var sc = new Vector3(sb.size.x / pShin.size.x, -sb.min.y / 0.9f, sb.size.z / pShin.size.z);
                shinScale.Add(sc); shinAt.Add(new Vector3(sb.center.x - sc.x * pShin.center.x, 0f, sb.center.z - sc.z * pShin.center.z));
                var it = PInk.Pivot(sh, "ItemShin", Vector3.zero); PInk.Pivot(it, "ItemFoot", new Vector3(0f, -0.59f, 0f));   // treads hang 0.31 under the foot: their bottom on the sole
                itemShins.Add(it);
            }
            fitted = true;
        }

        public static float PauldronTopOut = 0.36f;   // past this from the mirror plane it is the dome, not the back fins
        public static Vector3 ShoulderSeat = new Vector3(-1.0f, 0.8f, -0.05f);   // body-local point the shoulder items stand on
        // The top of the mirrored pauldron (the light-gun side), in TorsoPitch space: the highest drawn corners out past PauldronTopOut.
        Vector3 PauldronTop(Transform torso)
        {
            var m = torso.GetComponent<MeshFilter>().sharedMesh; var v = m.vertices; var tri = m.triangles;
            float best = float.MinValue; var sum = Vector3.zero; int n = 0;
            foreach (var i in tri) if (v[i].z - PauldronMirrorZ < -PauldronTopOut && v[i].y > best) best = v[i].y;
            foreach (var i in tri) if (v[i].z - PauldronMirrorZ < -PauldronTopOut && v[i].y > best - 0.03f) { sum += v[i]; n++; }
            var top = n > 0 ? sum / n : Vector3.zero;
            return b.TorsoPitch.InverseTransformPoint(torso.TransformPoint(top));
        }

        public static Vector3 ChestSeat = new Vector3(0f, -0.4f, 0.8f);   // body-local point on the primitive chest front
        // The torso's front (largest z) near x = cx and height y, in TorsoPitch space, from the drawn corners.
        float ChestFront(Transform torso, float cx, float y)
        {
            var m = b.TorsoPitch.worldToLocalMatrix * torso.localToWorldMatrix; var mesh = torso.GetComponent<MeshFilter>().sharedMesh;
            var v = mesh.vertices; float best = float.MinValue;
            foreach (var i in mesh.triangles)
            {
                var p = m.MultiplyPoint3x4(v[i]);
                if (Mathf.Abs(p.x - cx) < 0.3f && Mathf.Abs(p.y - y) < 0.2f && p.z > best) best = p.z;
            }
            return best > float.MinValue ? best : y;
        }

        // Look on: the anchors sit on the kept meshes; look off: on the primitives (the forearms go home to the rig's arms).
        void PlaceItemAnchors(bool tripo)
        {
            if (!fitted) return;
            foreL.SetParent(tripo ? fitL : foreLHome, false); foreR.SetParent(tripo ? fitR : foreRHome, false);
            foreL.localPosition = tripo ? Vector3.zero : foreLAt; foreR.localPosition = tripo ? Vector3.zero : foreRAt;
            foreL.localRotation = Quaternion.identity; foreR.localRotation = Quaternion.identity;
            itemBody.localPosition = tripo ? bodyAt : primBody.localPosition; itemBody.localScale = tripo ? bodyScale : Vector3.one;
            itemShoulder.localPosition = tripo ? shoulderAt : primBody.localPosition;
            itemChest.localPosition = tripo ? chestAt : primBody.localPosition; itemChest.localScale = tripo ? bodyScale : Vector3.one;
            for (int i = 0; i < itemShins.Count; i++) { itemShins[i].localPosition = tripo ? shinAt[i] : Vector3.zero; itemShins[i].localScale = tripo ? shinScale[i] : Vector3.one; }
        }

        // A fitted rail rifle or heavy replaces the weapon on its arm (ItemViews): that arm's Tripo mesh goes, the rig's own arm is shown instead.
        public void ReplaceArms(bool minigun, bool bunker) { hideMini = minigun; hideBunker = bunker; RefreshArms(); }
        void RefreshArms()
        {
            if (fitted)
            {
                // r5/r6: a new light gun takes the barrels' place and a new heavy the spike's; the arms stay (FitItemAnchors)
                if (miniMesh != null) miniMesh.gameObject.SetActive(on);
                if (gunSpin != null) gunSpin.gameObject.SetActive(on && !hideMini);
                if (bunkerMesh != null) bunkerMesh.gameObject.SetActive(on);
                if (spike != null) spike.gameObject.SetActive(on && !hideBunker);
                PlaceItemAnchors(on);
                return;
            }
            if (miniMesh != null) miniMesh.gameObject.SetActive(on && !hideMini);
            if (barrelPivot != null) barrelPivot.gameObject.SetActive(on && !hideMini);   // v2's split barrel cluster goes with its housing
            if (bunkerMesh != null) bunkerMesh.gameObject.SetActive(on && !hideBunker);
        }

        // Rebuild after the tuning statics change (Editor nudging).
        public void Rebuild()
        {
            if (fitted)   // the forearms ride pivots that are about to go: home first, and drop the old anchors
            {
                PlaceItemAnchors(false); fitted = false;
                if (itemBody != null) Kill(itemBody.gameObject);
                if (itemShoulder != null) Kill(itemShoulder.gameObject);
                if (itemChest != null) Kill(itemChest.gameObject);
                foreach (var t in itemShins) if (t != null) Kill(t.gameObject);
                itemShins.Clear(); shinAt.Clear(); shinScale.Clear();
            }
            foreach (var p in parts) if (p != null) Kill(p);
            parts.Clear(); FreeMaterials(); built = false;
            Build(); ApplyTripo(TripoKit.Enabled);
        }

        void LateUpdate()
        {
            if (baseScale == Vector3.zero) baseScale = b.transform.localScale;
            float dt = Time.deltaTime;
            if (b.grounded && !wasGrounded) squash = 1f;
            wasGrounded = b.grounded;
            squash = Mathf.MoveTowards(squash, 0f, dt * 4f);
            stretch = Mathf.MoveTowards(stretch, b.jetting ? 1.07f : 1f, dt * 0.6f);
            float sy = stretch - squash * 0.12f, sxz = 1f / Mathf.Sqrt(sy);
            b.transform.localScale = new Vector3(baseScale.x * sxz, baseScale.y * sy, baseScale.z * sxz);
            if (flinchT >= 0f)
            {
                flinchT += dt;
                float k = flinchT < 0.08f ? 1f : 1f - Mathf.Clamp01((flinchT - 0.08f) / 0.3f);
                if (flinchT > 0.38f) flinchT = -1f;
                b.TorsoPitch.localRotation *= Quaternion.Euler(-10f * k, 0, flinchSign * 4f * k);
            }
            if (!on) return;
            // arms follow the rig's: the shoulder sits at the socket plus whatever the rig moved the arm by
            armL.localPosition = socketL + (b.ArmL.localPosition - ArmLRest);
            armL.localRotation = b.ArmL.localRotation;
            if (splitGun)
            {
                // the barrel cluster takes the rig's spin (spun up while firing, spun down over a few tenths of a second); each shot kicks the gun
                // back 0.06 m: snap to the pose, hold it two frames, then ease out (no blend in)
                barrelPivot.localRotation = b.Barrels.localRotation;
                float kick = 0f;
                if (b.firing)
                {
                    kickPhase += Time.deltaTime * 11f; kickPhase -= Mathf.Floor(kickPhase);
                    kick = kickPhase < 0.18f ? 1f : Mathf.Pow(1f - (kickPhase - 0.18f) / 0.82f, 2f);
                }
                var back = Vector3.back * kick * 0.06f;
                miniMesh.localPosition = miniAt + back; barrelPivot.localPosition = barrelAt + back;
            }
            else
            {
                Vector3 shake = b.firing ? new Vector3(Mathf.Sin(Time.time * 97f), Mathf.Sin(Time.time * 83f + 1f), 0) * 0.02f : Vector3.zero;
                miniMesh.localPosition = miniAt + shake;
                if (gunSpin != null) gunSpin.localRotation = Quaternion.AngleAxis(b.Barrels.localEulerAngles.z, Vector3.right);
            }

            armR.localPosition = socketR + (b.ArmR.localPosition - ArmRRest);
            armR.localRotation = b.ArmR.localRotation;
            // the pile: the rig drives its lance out along the arm, so the whole bunker mesh slides with it
            bunkerMesh.localPosition = bunkerAt + Vector3.forward * (b.Lance.localPosition.z - 1.15f) * 0.9f;

            if (!split && legL != null) { PoseLeg(legL, thighL, shinL); PoseLeg(legR, thighR, shinR); }
        }

        // A rigid leg takes the hip swing plus half the knee bend, so the foot stays near level and the stride still reads.
        static void PoseLeg(Transform leg, Transform thigh, Transform shin)
        {
            float hip = Mathf.DeltaAngle(0, thigh.localEulerAngles.x), knee = Mathf.DeltaAngle(0, shin.localEulerAngles.x);
            leg.localRotation = Quaternion.Euler(hip + knee * 0.5f, 0, 0);
            var p = leg.localPosition; p.y = -0.1f + Mathf.Max(0, knee) / 52f * 0.1f; leg.localPosition = p;
        }
    }

    /// One paint job for the crew mech's Tripo meshes (HlInkLit grade and skin values). After FrameMech's FmSkin table.
    public struct MechSkin
    {
        public string Name; public bool Stock;
        public Color BodyDark, BodyLight, AccentDark, AccentLight;
        public float TagGlow, LampGlow, Rim;   // Rim: a pilot-colour edge glow (fresnel), so the chase camera sees the pilot from behind
    }

    // Mech skins (kr0 2026-11-07: "mech is just pink; give it a cooler cyberpunk skin"). Borrowed from FrameMech's skin table
    // (FrameMech/Editor/FmSkinTable.cs, its "Krew Stolen" job: dark slate, pink marks, pink lights) but kept in the ink look: the
    // baked Tripo ink stays, the grade maps its plates to a graphite body over a near-black frame, and the bake's most saturated
    // pink (graffiti tags, the lens) and cyan (lamps) are repainted as neon in the pilot's colours and glow (HlInkLit _Skin*).
    // Crew colours only: pink and cyan, never government red (InkLookTests, MechSkinTests). The old pink is kept as "Krew pink".
    public static class MechSkins
    {
        public static readonly Color Pink = Feel.HlPalette.Hex("ff4f9a"), Cyan = Feel.HlPalette.Hex("38e1ff");

        public static readonly MechSkin[] All =
        {
            new MechSkin { Name = "Night Krew", BodyDark = Feel.HlPalette.Hex("2a2829"), BodyLight = Feel.HlPalette.Hex("5f5b5c"),
                AccentDark = Feel.HlPalette.Hex("151416"), AccentLight = Feel.HlPalette.Hex("38363a"), TagGlow = 2.6f, LampGlow = 2.2f, Rim = 0.9f },
            new MechSkin { Name = "Krew pink", Stock = true },
        };

        /// The default is the cyberpunk skin (index 0); 1 is the old dusty pink.
        public static int Selected = 0;
        public static MechSkin Current => All[Mathf.Clamp(Selected, 0, All.Length - 1)];

        /// Per-pilot neon, so co-op mechs tell apart: P1 pink tags and cyan lamps, P2 cyan and pink, P3 all pink, P4 all cyan.
        public static void Neon(int pilot, out Color tag, out Color lamp)
        {
            switch (((pilot % 4) + 4) % 4)
            {
                case 1: tag = Cyan; lamp = Pink; break;
                case 2: tag = Pink; lamp = Pink; break;
                case 3: tag = Cyan; lamp = Cyan; break;
                default: tag = Pink; lamp = Cyan; break;
            }
        }

        /// Paints a material already graded by TripoKit.GradeCrew. The stock skin undoes everything this sets.
        public static void Paint(Material m, MechSkin s, int pilot)
        {
            if (s.Stock)
            {
                TripoKit.GradeCrew(m);
                m.SetFloat("_GradeKeep", 0.8f);
                m.SetColor("_SkinTag", Color.clear); m.SetColor("_SkinLight", Color.clear); m.SetFloat("_SkinRim", 0f);
                return;
            }
            m.SetColor("_GradeBodyDark", s.BodyDark); m.SetColor("_GradeBodyLight", s.BodyLight);
            m.SetColor("_GradeAccDark", s.AccentDark); m.SetColor("_GradeAccLight", s.AccentLight);
            m.SetColor("_GradeDark", s.BodyDark); m.SetColor("_GradeMid", Color.Lerp(s.BodyDark, s.BodyLight, 0.5f)); m.SetColor("_GradeLight", s.BodyLight);   // ink v2 off reads the same
            m.SetFloat("_GradeKeep", 0f);                                            // the bake's pink is the neon's job now
            Neon(pilot, out var tag, out var lamp);
            tag.a = 1f; lamp.a = 1f;
            m.SetColor("_SkinTag", tag); m.SetColor("_SkinLight", lamp);
            m.SetVector("_SkinGlow", new Vector4(s.TagGlow, s.LampGlow, 0.38f, 0.55f));
            m.SetFloat("_SkinRim", s.Rim);
        }
    }
}
