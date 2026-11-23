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
        static readonly Vector3 SocketL = new Vector3(0.08f, 0.58f, 0.55f), SocketR = new Vector3(0.92f, 0.58f, 0.55f);
        static readonly Vector3 MinigunPivot = new Vector3(0.75f, 0.85f, 0.14f), BunkerPivot = new Vector3(0.5f, 0.85f, 0.38f);
        static readonly Vector3 LegPivot = new Vector3(0.5f, 0.87f, 0.40f);
        static readonly Vector3 ArmLRest = new Vector3(-1.05f, 0.25f, 0.05f), ArmRRest = new Vector3(1.05f, 0.25f, 0.05f);

        Hardlight.InkKit.Breaker b;
        Renderer[] primitives;
        readonly List<GameObject> parts = new List<GameObject>();
        Transform armL, armR, legL, legR, thighL, thighR, shinL, shinR;
        Transform bunkerMesh, miniMesh, barrelPivot;
        bool split;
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
        string frameId;
        static readonly List<TripoRig> live = new List<TripoRig>();

        /// The pilot index picks the neon colours of the skin (P1 pink tags and cyan lamps, P2 the other way round, ...).
        public static TripoRig Attach(Hardlight.InkKit.Breaker breaker, int pilot = 0, string frame = null)
        {
            var r = breaker.gameObject.AddComponent<TripoRig>();
            r.pilot = pilot;
            r.frameId = string.IsNullOrEmpty(frame) ? TripoKit.CrewFrame : frame;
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
                var at = TripoKit.Point(tor, yaw, TorsoScale, TorsoPivot, TorsoAt, uvw);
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
            bool isTimO = frameId == "tim-o";
            var torPart = isTimO ? TripoPart.TimOTorso : TripoPart.Torso;
            var bunPart = isTimO ? TripoPart.TimODrill : TripoPart.Bunker;
            var houPart = isTimO ? TripoPart.TimOHousing : TripoPart.Housing;
            var barPart = isTimO ? TripoPart.TimOBarrels : TripoPart.Barrels;
            var thiPart = isTimO ? TripoPart.TimOThigh : TripoPart.Thigh;
            var shnPart = isTimO ? TripoPart.TimOShin : TripoPart.Shin;

            var tor = TripoKit.Get(torPart); var mini = TripoKit.Get(TripoPart.Minigun);
            var bun = TripoKit.Get(bunPart); var leg = TripoKit.Get(TripoPart.Leg);
            if (tor == null || bun == null || (!isTimO && (mini == null || leg == null)) || b.TorsoPitch == null) return;
            var net = PInk.Pink;
            var mTor = TripoKit.MakeMaterial(tor, net);
            var mBun = TripoKit.MakeMaterial(bun, net);
            TripoKit.GradeCrew(mTor); TripoKit.GradeCrew(mBun);
            Skin(mTor); Skin(mBun);
            var yaw = TripoKit.Yaw;
            int torIdx = (int)torPart, bunIdx = (int)bunPart;

            // torso on the pitch pivot, bottom centre just under it where the pelvis plate meets the legs
            parts.Add(TripoKit.Mount(b.TorsoPitch, tor, yaw[torIdx], TorsoScale, TorsoPivot, TorsoAt, mTor, "tripo torso"));
            socketL = TripoKit.Point(tor, yaw[torIdx], TorsoScale, TorsoPivot, TorsoAt, SocketL);
            socketR = TripoKit.Point(tor, yaw[torIdx], TorsoScale, TorsoPivot, TorsoAt, SocketR);
            BuildVents(tor, yaw[torIdx]);

            // arms: a pivot at each shoulder socket that copies the rig's arm pose (recoil, wind-back), the mesh hung from its shoulder
            armL = PInk.Pivot(b.TorsoPitch, "tripo armL", socketL);
            var hou = TripoKit.Get(houPart); var bar = TripoKit.Get(barPart);
            split = hou != null && bar != null && TripoKit.Get(thiPart) != null && TripoKit.Get(shnPart) != null;
            if (split)
            {
                var mHou = TripoKit.MakeMaterial(hou, net); var mBar = TripoKit.MakeMaterial(bar, net);
                TripoKit.GradeCrew(mHou); TripoKit.GradeCrew(mBar); Skin(mHou); Skin(mBar);
                miniMesh = TripoKit.Mount(armL, hou, yaw[(int)houPart], HousingScale, HousingShoulder, Vector3.zero, mHou, "tripo minigun housing").transform;
                var muzzle = TripoKit.Point(hou, yaw[(int)houPart], HousingScale, HousingShoulder, Vector3.zero, HousingMuzzle);
                barrelPivot = PInk.Pivot(armL, "tripo barrels", muzzle);
                TripoKit.Mount(barrelPivot, bar, yaw[(int)barPart], BarrelScale, BarrelSeat, Vector3.zero, mBar, "tripo barrel cluster");
                barrelAt = muzzle;
            }
            else if (mini != null)
            {
                var mMini = TripoKit.MakeMaterial(mini, net);
                TripoKit.GradeCrew(mMini); Skin(mMini);
                miniMesh = TripoKit.Mount(armL, mini, yaw[1], MinigunScale, MinigunPivot, Vector3.zero, mMini, "tripo minigun").transform;
            }
            miniAt = miniMesh != null ? miniMesh.localPosition : Vector3.zero; parts.Add(armL.gameObject);
            armR = PInk.Pivot(b.TorsoPitch, "tripo armR", socketR);
            bunkerMesh = TripoKit.Mount(armR, bun, yaw[bunIdx], BunkerScale, BunkerPivot, Vector3.zero, mBun, "tripo bunker").transform;
            bunkerAt = bunkerMesh.localPosition; parts.Add(armR.gameObject);

            // legs: v2 puts a thigh on each rig hip pivot and a shin on each rig Shin pivot, so the knee folds with the rig's walk cycle;
            // v1's one rigid leg (hip plus half the knee) stays as the fallback
            thighL = b.Hips.Find("ThighL"); thighR = b.Hips.Find("ThighR");
            shinL = thighL != null ? thighL.Find("Shin") : null; shinR = thighR != null ? thighR.Find("Shin") : null;
            if (thighL == null || thighR == null || shinL == null || shinR == null) return;
            var thi = TripoKit.Get(thiPart); var shn = TripoKit.Get(shnPart);
            if (split && thi != null && shn != null)
            {
                var mThi = TripoKit.MakeMaterial(thi, net); var mShn = TripoKit.MakeMaterial(shn, net);
                TripoKit.GradeCrew(mThi); TripoKit.GradeCrew(mShn); Skin(mThi); Skin(mShn);
                foreach (var side in new[] { -1, 1 })
                {
                    var th = side < 0 ? thighL : thighR; var sh = side < 0 ? shinL : shinR;
                    var hp = PInk.Pivot(th, "tripo thigh", Vector3.zero); var sp = PInk.Pivot(sh, "tripo shin", Vector3.zero);
                    hp.localScale = new Vector3(side * LegWiden, 1, LegWiden * 0.95f); sp.localScale = new Vector3(side * LegWiden, 1, LegWiden * 0.95f);    // wider legs, mirrored on the right (a hero mech stands on stout legs)
                    TripoKit.Mount(hp, thi, yaw[(int)thiPart], ThighScale, ThighHip, Vector3.zero, mThi, "tripo thigh mesh");
                    TripoKit.Mount(sp, shn, yaw[(int)shnPart], ShinScale, ShinKnee, Vector3.zero, mShn, "tripo shin mesh");
                    parts.Add(hp.gameObject); parts.Add(sp.gameObject);
                }
            }
            else if (leg != null)
            {
                split = false;
                var mLeg = TripoKit.MakeMaterial(leg, net);
                TripoKit.GradeCrew(mLeg); Skin(mLeg);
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

        // A fitted rail rifle or heavy replaces the weapon on its arm (ItemViews): that arm's Tripo mesh goes, the rig's own arm is shown instead.
        public void ReplaceArms(bool minigun, bool bunker) { hideMini = minigun; hideBunker = bunker; RefreshArms(); }
        void RefreshArms()
        {
            if (miniMesh != null) miniMesh.gameObject.SetActive(on && !hideMini);
            if (barrelPivot != null) barrelPivot.gameObject.SetActive(on && !hideMini);   // v2's split barrel cluster goes with its housing
            if (bunkerMesh != null) bunkerMesh.gameObject.SetActive(on && !hideBunker);
        }

        // Rebuild after the tuning statics change (Editor nudging).
        public void Rebuild()
        {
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
            if (split)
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
            }

            armR.localPosition = socketR + (b.ArmR.localPosition - ArmRRest);
            armR.localRotation = b.ArmR.localRotation;
            // the pile: the rig drives its lance out along the arm, so the whole bunker mesh slides with it
            bunkerMesh.localPosition = bunkerAt + Vector3.forward * (b.Lance.localPosition.z - 1.15f) * 0.9f;

            if (!split) { PoseLeg(legL, thighL, shinL); PoseLeg(legR, thighR, shinR); }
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
