using Hardlight.Runtime;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Part = Hardlight.Runtime.JuggernautBody.Part;

namespace Hardlight.Tests
{
    // The ASSET-048 Juggernaut and ASSET-049 tick drone meshes in their views (2026-11-13): the rig file's chain, the seat maths, the
    // GDD-D105 and GDD-D104 hooks on the new parts, and no garbage per frame. View logic only; nothing here touches a rule.
    // Runs for both values of BossView.GorillaGait (review round 1, must-fix 1): the budget suite holds for today's gait and for the gorilla read.
    [TestFixture(true)]
    [TestFixture(false)]
    public class HardlightJuggernautViewTests
    {
        readonly bool G;
        public HardlightJuggernautViewTests(bool gorilla) { G = gorilla; }
        void GorillaOnly() { if (!G) Assert.Ignore("the gorilla gait only (BossView.GorillaGait on)"); }
        bool before, gorillaBefore;
        Transform parent;
        bool v5Before;
        // These pin the Tripo r12 body and its procedural pose (GDD-D268 made the Robot V5 the default: BossView.V5 off here, JuggernautV5ViewTests covers v5)
        [SetUp] public void Before() { v5Before = BossView.V5; BossView.V5 = false; before = TripoKit.Enabled; TripoKit.Set(true); gorillaBefore = JuggernautPose.Gorilla; JuggernautPose.Gorilla = G; JuggernautBody.HideGorillaPartsForTests = false; JuggernautBody.HideR11ForTests = false; JuggernautBody.HideR12ForTests = false; JuggernautBody.HideShieldForTests = false; parent = new GameObject("p").transform; }
        [TearDown]
        public void After()
        {
            // OnDestroy does not run in EditMode: unregister by hand
            foreach (var b in parent.GetComponentsInChildren<BossView>(true)) TripoKit.Unregister(b);
            foreach (var t in parent.GetComponentsInChildren<TickView>(true)) TripoKit.Unregister(t);
            foreach (var v in parent.GetComponentsInChildren<EnemyView>(true)) TripoKit.Unregister(v);
            Object.DestroyImmediate(parent.gameObject);
            TripoKit.Set(before); JuggernautPose.Gorilla = gorillaBefore; JuggernautBody.HideGorillaPartsForTests = false; BossView.V5 = v5Before;
        }

        static Enemy Boss() => new Enemy { Id = 7, Kind = EnemyKind.Boss, R = HlRoster.BossRadius, H = HlRoster.BossHeight, Phase = 1, Hp = 900, MaxHp = 900 };
        static Enemy Tick() => new Enemy { Id = 8, Kind = EnemyKind.Tick, R = HlRoster.TickRadius, H = HlRoster.TickHeight };

        BossView MakeBoss(Enemy e)
        {
            var v = EnemyView.Make(parent, e); v.Capture(e);
            var b = v.GetComponent<BossView>();
            b.Animate(0.02f, 0f);
            return b;
        }

        TickView MakeTick(Enemy e)
        {
            var v = EnemyView.Make(parent, e); v.Capture(e);
            var t = v.GetComponent<TickView>();
            t.Animate(0.02f, 0f);
            return t;
        }

        static readonly TripoPart[] NewParts = { TripoPart.JugTorso, TripoPart.JugUpperArm, TripoPart.JugForearm, TripoPart.JugSmallArm, TripoPart.JugThigh, TripoPart.JugShin, TripoPart.TickHull, TripoPart.TickLeg };

        // The node turn and scale the code copies must be the GLB's own scene nodes, or the rig's measured points miss the mesh.
        [Test]
        public void NodeYawAndScale_MatchTheImportedGlb()
        {
            foreach (var p in NewParts)
            {
                var name = TripoKit.Get(p).Name;
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Hardlight/Art/Meshes/" + name + ".glb");
                Assert.That(prefab, Is.Not.Null, name);
                var mf = prefab.GetComponentInChildren<MeshFilter>(true);
                var glb = mf.transform.localToWorldMatrix;   // the prefab root is the GLB's -90 scene node, so both nodes count
                var ours = Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0, TripoKit.Yaw[(int)p], 0), Vector3.one * JuggernautBody.NodeScale(p));
                foreach (var pt in new[] { new Vector3(0.5f, 0, 0), new Vector3(0, 0.5f, 0), new Vector3(0, 0, 0.5f), new Vector3(0.3f, -0.2f, 0.4f) })
                    Assert.That((glb.MultiplyPoint3x4(pt) - ours.MultiplyPoint3x4(pt)).magnitude, Is.LessThan(0.003f), name + " at " + pt);
            }
        }

        [Test]
        public void Juggernaut_BuildsAllSixPartsOnTheRigsChain()
        {
            var b = MakeBoss(Boss());
            Assert.That(b.TripoShowing, Is.True);
            var j = b.Body;
            Assert.That(j, Is.Not.Null);
            var meshes = new System.Collections.Generic.HashSet<Mesh>();
            for (int i = 0; i < j.Count; i++) { var r = j.Renderers[i]; Assert.That(r, Is.Not.Null); meshes.Add(r.GetComponent<MeshFilter>().sharedMesh); }   // nine with the gorilla parts, eight without
            if (G)
            {
                Assert.That(meshes.Count, Is.EqualTo(7), "headless torso (M2), head (M2), super upper arm, super forearm, small arm, thigh, short shin (M1)");
                Assert.That(j[Part.Head].parent, Is.EqualTo(j[Part.Torso]), "the head rides the torso, pivoting at the neck");
                Assert.That(HlMeshRefs.TryGet(JuggernautBody.HeadGlb, out var headMesh, out _), Is.True, "the M2 head is in HlMeshRefs");
                Assert.That(j[Part.Head].Find("seat").GetChild(0).GetComponent<MeshFilter>().sharedMesh, Is.EqualTo(headMesh));
            }
            else { Assert.That(meshes.Count, Is.EqualTo(6), "torso, super upper arm, super forearm, small arm, thigh, shin"); Assert.That(j[Part.Head], Is.Null); }
            Assert.That(j[Part.Torso].parent, Is.EqualTo(j.Body));
            Assert.That(j[Part.SuperUpperArm].parent, Is.EqualTo(j.Body));
            Assert.That(j[Part.SmallArm].parent, Is.EqualTo(j.Body));
            Assert.That(j[Part.SuperForearm].parent, Is.EqualTo(j[Part.SuperUpperArm]), "elbow");
            Assert.That(j[Part.ThighR].parent, Is.EqualTo(j.Root)); Assert.That(j[Part.ThighL].parent, Is.EqualTo(j.Root));
            Assert.That(j[Part.ShinR].parent, Is.EqualTo(j[Part.ThighR]), "right knee");
            Assert.That(j[Part.ShinL].parent, Is.EqualTo(j[Part.ThighL]), "left knee");
            foreach (var r in j.Renderers) { if (r == null) continue; Assert.That(r.renderingLayerMask & Hardlight.Runtime.Feel.HlLook.ActorLayer, Is.Not.Zero, "the boss takes the mechs' 6 px actor line (mob perf plan H3, item 7)"); Assert.That(r.renderingLayerMask & Hardlight.Runtime.Feel.HlLook.EnemyLayer, Is.Zero, "and not the thin enemy line"); }
        }

        // Each ball centre (a pivot) sits on its parent's measured cup seat, both legs (the left mirrored).
        [Test]
        public void Juggernaut_BallsSitInTheirCups()
        {
            var j = MakeBoss(Boss()).Body;
            float tol = 0.02f * j.Root.lossyScale.x;   // 2 % of the torso height
            Vector3 Seat(Part p, Vector3 scenePoint) => j[p].Find("seat").TransformPoint(scenePoint);
            Assert.That((j[Part.SuperForearm].position - Seat(Part.SuperUpperArm, JuggernautBody.UpperArmElbowSeat)).magnitude, Is.LessThan(tol), "elbow");
            Assert.That((j[Part.ShinR].position - Seat(Part.ThighR, JuggernautBody.ThighKneeSeat)).magnitude, Is.LessThan(tol), "right knee");
            Assert.That((j[Part.ShinL].position - Seat(Part.ThighL, JuggernautBody.ThighKneeSeat)).magnitude, Is.LessThan(tol), "left knee");
        }

        [Test]
        public void Juggernaut_StandsOnItsSolesAtTheSimsHeight()
        {
            var e = Boss(); var j = MakeBoss(e).Body;
            var bb = j.Renderers[0].bounds;
            foreach (var r in j.Renderers) if (r != null) bb.Encapsulate(r.bounds);
            Assert.That(bb.min.y, Is.EqualTo(0f).Within(0.15f * e.H), "soles near the floor");
            Assert.That(bb.size.y, Is.EqualTo(e.H).Within(0.15f * e.H), "2.5 mech heights");
            Assert.That(e.H, Is.GreaterThan(2f * HlTune.MechHeight), "far bigger than a Krew mech");
        }

        [Test]
        public void Juggernaut_BlockFoldsTheSuperArm()
        {
            var e = Boss(); var b = MakeBoss(e); var arm = b.Body[Part.SuperUpperArm];
            var rest = arm.localRotation;
            e.State = EState.Block; e.Guard = false;                       // BlockTelling
            Assert.That(e.BlockTelling, Is.True);
            for (int i = 0; i < 100; i++) b.Animate(0.02f, i * 0.02f);
            Assert.That(b.BlockSpread, Is.EqualTo(1f).Within(1e-3f));
            Assert.That(Quaternion.Angle(rest, arm.localRotation), Is.GreaterThan(30f), "the super-arm folds across the chest");
            e.Guard = true;                                                // Blocking
            Assert.That(e.Blocking, Is.True);
            b.Animate(0.02f, 2f);
            Assert.That(b.BlockSpread, Is.EqualTo(1f).Within(1e-3f), "it holds");
            e.State = EState.Hunt; e.Guard = false;
            for (int i = 0; i < 50; i++) b.Animate(0.02f, 3f + i * 0.02f);
            Assert.That(Quaternion.Angle(rest, arm.localRotation), Is.LessThan(5f), "and drops back");
        }

        [Test]
        public void Juggernaut_CoreGlowsWhileOpen()
        {
            var e = Boss(); var b = MakeBoss(e);
            float shut = CoreSize(b);
            e.Weak = 2f;
            Assert.That(e.CoreOpen, Is.True);
            for (int i = 0; i < 30; i++) b.Animate(0.02f, 0f);
            Assert.That(b.CoreGlow, Is.EqualTo(1f).Within(1e-3f));
            Assert.That(CoreSize(b), Is.GreaterThan(shut * 2f));
        }

        static float CoreSize(BossView b)
        {
            foreach (Transform c in b.Body[Part.Torso]) if (c.name == "Sphere") return c.localScale.x;
            Assert.Fail("no core under the torso"); return 0f;
        }

        [Test]
        public void Juggernaut_SlamRaisesTheFist()
        {
            var e = Boss(); var b = MakeBoss(e);
            float low = b.Body.Fist().y;
            e.State = EState.Slam; e.Ax = 10; e.Az = 10;
            for (int i = 0; i < 60; i++) b.Animate(0.02f, 0f);
            Assert.That(b.SlamRaise, Is.EqualTo(1f).Within(1e-3f));
            Assert.That(b.Body.Fist().y, Is.GreaterThan(low + 0.3f * e.H), "the fist goes up on the tell");
        }

        [Test]
        public void Juggernaut_F1FlipsToThePrimitives()
        {
            var b = MakeBoss(Boss());
            b.ApplyTripo(false);
            Assert.That(b.Body.Root.gameObject.activeSelf, Is.False);
            Assert.That(b.transform.Find("boss kit/prim").gameObject.activeSelf, Is.True);
            b.ApplyTripo(true);
            Assert.That(b.Body.Root.gameObject.activeSelf, Is.True);
        }

        [Test]
        public void Tick_BuildsHullAndSixLegs()
        {
            var t = MakeTick(Tick());
            Assert.That(t.TripoShowing, Is.True);
            Assert.That(t.Hull.GetComponent<MeshFilter>().sharedMesh, Is.EqualTo(TripoKit.Get(TripoPart.TickHull).Mesh));
            for (int i = 0; i < TickView.LegCount; i++)
                Assert.That(t.Leg(i).GetComponentInChildren<MeshFilter>().sharedMesh, Is.EqualTo(TripoKit.Get(TripoPart.TickLeg).Mesh), "leg " + i);
        }

        [Test]
        public void Tick_LegsSkitterWithSpeed()
        {
            var e = Tick(); var t = MakeTick(e);
            e.Vx = 4f;
            var a = t.Leg(0).localRotation;
            t.Animate(0.05f, 0f);
            Assert.That(Quaternion.Angle(a, t.Leg(0).localRotation), Is.GreaterThan(1f));
        }

        // GDD-D104: on a wall its back lies along the face's normal (the hull's up follows SurfaceNormal).
        [Test]
        public void Tick_ClimbingTurnsTheHullOntoTheWall()
        {
            var e = Tick(); var t = MakeTick(e);
            e.Climbing = true; e.Nx = 0; e.Nz = -1; e.Vy = 1f;   // the view faces +Z, into a wall whose face points back at it
            for (int i = 0; i < 20; i++) t.Animate(0.02f, 0f);
            Assert.That(t.Climbing, Is.True);
            Assert.That(Vector3.Dot(t.Hull.up, t.SurfaceNormal.normalized), Is.GreaterThan(0.95f));
            e.Climbing = false;
            for (int i = 0; i < 20; i++) t.Animate(0.02f, 0f);
            Assert.That(Vector3.Dot(t.Hull.up, Vector3.up), Is.GreaterThan(0.95f), "back on the floor");
        }

        // ---- H3 pure poses: every pose is a function of the Enemy snapshot and the sim tick (review round 1, must-fixes 1 to 3). The
        // scenarios below set the sim's own timers exactly as RaidBoss runs them, so the view reads what a real raid would hand it.

        static Enemy Fresh() { var e = Boss(); e.State = EState.Hunt; e.BlockCd = 30f; e.Aux = 30f; e.Cd = -1f; return e; }   // landed long ago; Cd -1: the cooldown ran out more than a second ago, so no charge left a Recover to ease out of (Cd 0 sits 0 to 12 ticks past the end of the Recover once BossRecover is 0.7 s and the enraged cooldown is 0.5 x, which holds the stride half in)
        float PopMag(BossView b) => (b.Body[Part.SuperUpperArm].localPosition - b.Body.RestPos[(int)Part.SuperUpperArm]).magnitude;
        const float Dt = 1f / 60f;

        // A block from k = 0 (startBlock: T = BlockTell, BlockCd = BlockEvery), the guard after the tell (T = BlockHold, counting down),
        // then dropBlock (Hunt, Weak = CoreTime counting down).
        static void BlockAt(Enemy e, int k, int hold = 180)
        {
            e.BlockCd = HlRoster.BlockEvery - k * Dt;
            if (k < 30) { e.State = EState.Block; e.Guard = false; e.T = HlRoster.BlockTell - k * Dt; }
            else if (k < 30 + hold) { e.State = EState.Block; e.Guard = true; e.T = HlRoster.BlockHold - (k - 30) * Dt; }
            else { e.State = EState.Hunt; e.Guard = false; e.T = 0f; e.Weak = Mathf.Max(0f, HlRoster.CoreTime - (k - 30 - hold) * Dt); }
        }

        // A slam from k = 0 (T = BossSlamTell), doSlam at k = 78 (Recover, T = 2 x BossRecover, Weak = BossWeakTime), Hunt after Recover.
        static void SlamAt(Enemy e, int k)
        {
            if (k < 78) { e.State = EState.Slam; e.T = HlRoster.BossSlamTell - k * Dt; e.Weak = 0f; return; }
            int r = k - 78; e.Weak = Mathf.Max(0f, HlRoster.BossWeakTime - r * Dt);
            if (r < Mathf.RoundToInt(2f * HlRoster.BossRecover / Dt)) { e.State = EState.Recover; e.T = 2f * HlRoster.BossRecover - r * Dt; } else { e.State = EState.Hunt; e.T = 0f; }
        }

        // The charge: its tell (T = BossTell), the run (T = BossCharge), Recover (T = BossRecover; bossCharge sets Cd = BossCooldown as it
        // ends, and bossAI counts Cd down every tick), then Hunt at BossSpeed.
        const int RecT = (int)(HlRoster.BossRecover * 60f + 0.5f);   // the charge's Recover in ticks (GDD-D147: 0.7 s = 42; it was a literal 60)
        static void ChargeAt(Enemy e, int k)
        {
            e.Vx = 0f; e.Vz = 0f;
            if (k < 54) { e.State = EState.Tell; e.T = HlRoster.BossTell - k * Dt; e.Cd = 0f; }
            else if (k < 54 + 108) { e.State = EState.Charge; e.T = HlRoster.BossCharge - (k - 54) * Dt; e.Cd = 0f; }
            else
            {
                e.Cd = JuggernautPose.BossCooldownAt(e) - (k - 162) * Dt;
                if (k < 54 + 108 + RecT) { e.State = EState.Recover; e.T = HlRoster.BossRecover - (k - 162) * Dt; }
                else { e.State = EState.Hunt; e.T = 0f; e.Vz = JuggernautPose.WalkRef; }
            }
        }

        // A landing at k = 0 (landRoster: BlockCd = BlockFirst, Aux = BossSlamEvery / 2, both counting down after).
        static void LandAt(Enemy e, int k)
        {
            e.Dropping = k < 0; e.State = EState.Hunt;
            if (k >= 0) { e.BlockCd = HlRoster.BlockFirst - k * Dt; e.Aux = HlRoster.BossSlamEvery * 0.5f - k * Dt; }
        }

        // One raid's worth of states by tick: a landing, a lope, a block, a slam (phase 2), a charge, a stagger, a roar.
        static void Script(Enemy e, int t)
        {
            e.Vx = 0f; e.Vz = 0f; e.Stag = 0f; e.Guard = false; e.Ricochet = false; e.Phase = 2; e.Grip = 0; e.Thrown = false;
            if (t < 20) { LandAt(e, t - 10); return; }
            if (t < 120) { LandAt(e, t - 10); e.Vz = JuggernautPose.WalkRef; e.Z += e.Vz * Dt; return; }
            if (t < 330) { BlockAt(e, t - 120); e.Ricochet = true; return; }
            if (t < 400) { e.State = EState.Hunt; e.Weak = Mathf.Max(0f, HlRoster.CoreTime - (t - 330) * Dt); e.Vz = JuggernautPose.WalkRef * 0.6f; e.Z += e.Vz * Dt; return; }
            if (t < 640) { SlamAt(e, t - 400); return; }
            if (t < 900) { ChargeAt(e, t - 640); return; }
            if (t < 970) { e.State = EState.Hunt; e.Stag = Mathf.Max(0f, HlTune.StaggerTime - (t - 900) * Dt); return; }
            if (t < 1030) { e.State = EState.Roar; e.T = HlRoster.BossRoar - (t - 970) * Dt; return; }
            if (t < 1130) { e.State = EState.Hunt; e.Vz = JuggernautPose.GallopRef * 0.88f; e.Z += e.Vz * Dt; return; }   // a gallop (7.4 m/s)
            if (t < 1240) { DroneBeats(e, t - 1130); return; }
            e.State = EState.Hunt; e.Vz = JuggernautPose.WalkRef; e.Z += e.Vz * Dt;
        }
        const int ScriptEnd = 1300;

        // The drone beats as the sim will run them (GDD-D111): Grab 0.6 s (36 ticks, T counting down, Grip the drone id), Throw 0.9 s (54), the release
        // (Recover, T = ThrowRecover; Thrown is the test's marker for a Lob in flight: the view reads raid.Lobs), then Hunt; k counts from the grab's first tick.
        // The beat lengths in ticks come from the sim's constants (HlRoster.GrabTime and ThrowTell via JuggernautPose; they were literals 36 and 54 at 0.6 s and 0.9 s).
        static readonly int GrabTk = (int)System.Math.Round(JuggernautPose.GrabTime * JuggernautPose.Hz), ThrowTk = (int)System.Math.Round(JuggernautPose.ThrowTime * JuggernautPose.Hz);
        static int ThrowEnd => GrabTk + ThrowTk;   // the release's first tick (was 90)
        static void DroneBeats(Enemy e, int k)
        {
            e.Vx = 0f; e.Vz = 0f; e.Grip = 0; e.Thrown = false; e.Head = 0f; 
            if (k < GrabTk) { e.State = EState.Grab; e.T = JuggernautPose.GrabTime - k * Dt; e.Grip = 5; }
            else if (k < ThrowEnd) { e.State = EState.Throw; e.T = JuggernautPose.ThrowTime - (k - GrabTk) * Dt; e.Grip = 5; }
            else if (k < ThrowEnd + 24) { e.State = EState.Recover; e.T = JuggernautPose.ThrowRecoverTime - (k - ThrowEnd) * Dt; e.Thrown = true; e.Cd = 0f; }
            else { e.State = EState.Hunt; e.T = 0f; e.Vz = JuggernautPose.WalkRef; e.Cd = 0f; }
        }
        // a drone shot dead in the hold: Throw, then the break's Recover (0.8 s, Grip = -1)
        static void BreakBeats(Enemy e, int k)
        {
            e.Vx = 0f; e.Vz = 0f; e.Grip = 0; e.Thrown = false; 
            int br = GrabTk + 34;   // shot dead 34 ticks into the held tell (was 70 = 36 + 34)
            if (k < GrabTk) { e.State = EState.Grab; e.T = JuggernautPose.GrabTime - k * Dt; e.Grip = 5; }
            else if (k < br) { e.State = EState.Throw; e.T = JuggernautPose.ThrowTime - (k - GrabTk) * Dt; e.Grip = 5; }
            else if (k < br + 48) { e.State = EState.Recover; e.T = JuggernautPose.BreakRecover - (k - br) * Dt; e.Cd = 0f; }
            else { e.State = EState.Hunt; e.T = 0f; e.Vz = JuggernautPose.WalkRef; e.Cd = 0f; }
        }

        static void SamePose(BossView a, BossView c, string what)
        {
            var pa = a.LastPose; var pc = c.LastPose;
            Assert.That(pa.Lean, Is.EqualTo(pc.Lean), what); Assert.That(pa.HipL, Is.EqualTo(pc.HipL), what); Assert.That(pa.KneeR, Is.EqualTo(pc.KneeR), what);
            Assert.That(pa.Shoulder, Is.EqualTo(pc.Shoulder), what); Assert.That(pa.Pop, Is.EqualTo(pc.Pop), what); Assert.That(pa.Core, Is.EqualTo(pc.Core), what);
            foreach (Part p in System.Enum.GetValues(typeof(Part)))
                if (a.Body[p] != null || c.Body[p] != null) Assert.That(Quaternion.Angle(a.Body[p].localRotation, c.Body[p].localRotation), Is.LessThan(1e-3f), what + " " + p);
        }

        // The late-join case: a view built 300 ticks into the raid poses every later tick exactly as the view that saw it all.
        [Test]
        public void Pose_IsTheSameForAViewBuiltLater_TheLateJoin()
        {
            var e = Fresh(); var a = MakeBoss(e); BossView c = null;
            for (int t = 0; t < ScriptEnd; t++)
            {
                Script(e, t); a.Pose(e, t);
                if (t == 300) c = MakeBoss(e);
                if (c != null) { c.Pose(e, t); SamePose(a, c, "tick " + t); }
            }
        }

        // Any frame rate: a view that only samples every third tick shows, at those ticks, exactly what the every-tick view shows.
        [Test]
        public void Pose_IsTheSameWhicheverTicksAViewSamples()
        {
            var e = Fresh(); var a = MakeBoss(e); var c = MakeBoss(e);
            for (int t = 0; t < ScriptEnd; t++)
            {
                Script(e, t); a.Pose(e, t);
                if (t % 3 == 0) { c.Pose(e, t); SamePose(a, c, "tick " + t); }
            }
        }

        // A pooled or rebuilt view keeps nothing from its last raid: disabled, re-enabled and fed a new raid's snapshot, it poses as a new view.
        [Test]
        public void PooledView_PosesLikeANewViewAfterReuse()
        {
            var e = Fresh(); var a = MakeBoss(e);
            for (int t = 0; t < 600; t++) { Script(e, t); a.Pose(e, t); }
            a.enabled = false; a.enabled = true;
            var f = Fresh(); var c = MakeBoss(f);
            for (int t = 0; t < 60; t++) { Script(f, t); a.Pose(f, t); c.Pose(f, t); SamePose(a, c, "tick " + t); }
        }

        [Test]
        public void PopOut_ReachesTwentyHundredthsByTick6()
        {
            var e = Fresh(); var b = MakeBoss(e);
            for (int k = 0; k <= 6; k++) { BlockAt(e, k); b.Pose(e, 500 + k); }
            Assert.That(PopMag(b), Is.EqualTo(JuggernautPose.PopOutU).Within(0.005f));
        }

        [Test]
        public void PopOut_IsFlatThroughTheHold()
        {
            var e = Fresh(); var b = MakeBoss(e);
            for (int k = 6; k < 210; k++) { BlockAt(e, k); b.Pose(e, 500 + k); Assert.That(PopMag(b), Is.EqualTo(JuggernautPose.PopOutU).Within(0.002f), "held, not slid, k " + k); }
        }

        [Test]
        public void PopOut_EasesBackAfterTheDrop_NeverJumping()
        {
            var e = Fresh(); var b = MakeBoss(e); float last = -1f;
            for (int k = 200; k <= 240; k++)
            {
                BlockAt(e, k); b.Pose(e, 500 + k); float m = PopMag(b);
                if (last >= 0f) Assert.That(Mathf.Abs(m - last), Is.LessThan(0.035f), "k " + k);
                last = m;
            }
            Assert.That(e.State, Is.EqualTo(EState.Hunt)); Assert.That(last, Is.LessThan(0.01f), "back in its deep seat");
        }

        [Test]
        public void Hold_IsOneThenEasesDownToZero_NeverRising()
        {
            Assert.That(JuggernautPose.Hold(-1, 15, 30), Is.EqualTo(0f), "nothing before it starts");
            float prev = 1f;
            for (int t = 0; t <= 60; t++)
            {
                float h = JuggernautPose.Hold(t, 15, 30);
                Assert.That(h, Is.LessThanOrEqualTo(prev + 1e-6f), "never rises, t " + t); prev = h;
                if (t < 15) Assert.That(h, Is.EqualTo(1f));
                if (t >= 45) Assert.That(h, Is.EqualTo(0f).Within(1e-5f));
            }
        }

        [Test]
        public void Landing_CrouchesFromTheSimsLandingTimers_AndNotAfterABlock()
        {
            var e = Fresh(); var b = MakeBoss(e);
            LandAt(e, -1); b.Pose(e, 100);
            Assert.That(JuggernautPose.ClocksOf(e).Land, Is.EqualTo(JuggernautPose.Never), "still in the air");
            LandAt(e, 1); b.Pose(e, 102);
            Assert.That(JuggernautPose.ClocksOf(e).Land, Is.EqualTo(1));
            Assert.That(b.LastPose.KneeL, Is.GreaterThan(JuggernautPose.LandKnee * 0.9f), "knees bent on touchdown");
            LandAt(e, 400); BlockAt(e, 0); e.BlockCd = HlRoster.BlockFirst;   // a block whose BlockCd passes BlockFirst: Aux disagrees
            e.State = EState.Hunt; e.Weak = 0f;
            Assert.That(JuggernautPose.ClocksOf(e).Land, Is.EqualTo(JuggernautPose.Never), "a block's cooldown is not a landing");
        }

        [Test]
        public void Slam_RaiseIsOneAtTick18AndFlatToTheDrop()
        {
            var e = Fresh(); var b = MakeBoss(e); e.Ax = 10; e.Az = 10;
            for (int k = 0; k <= 74; k++)
            {
                SlamAt(e, k); b.Pose(e, 1000 + k);
                if (k >= 18) Assert.That(b.LastPose.Raise, Is.EqualTo(1f).Within(1e-4f), "k " + k);
                else if (k == 9) Assert.That(b.LastPose.Raise, Is.EqualTo(0.5f).Within(0.02f));
                Assert.That(b.LastPose.Impact, Is.EqualTo(0f).Within(1e-4f), "no impact before the last 4 ticks, k " + k);
            }
        }

        // GF-1: the wind-up is a drawn pose at 40 m: the fist overhead, a crouch, the torso rearing back 16 to 20 degrees.
        [Test]
        public void Slam_WindUp_FistOverhead_Crouched_TorsoRearedBack()
        {
            var e = Fresh(); var b = MakeBoss(e);
            float idleFist = b.Body.Fist().y;
            SlamAt(e, 40); b.Pose(e, 1040);
            var p = b.LastPose;
            Assert.That(-p.Lean, Is.InRange(16f, 20f), "reared back");
            Assert.That(Mathf.Min(p.KneeL, p.KneeR), Is.GreaterThan(20f), "crouched");
            Assert.That(b.Body.Fist().y, Is.GreaterThan(0.85f * e.H), "the fist over the head");
            Assert.That(b.Body.Fist().y - idleFist, Is.GreaterThan(0.5f * e.H));
        }

        [Test]
        public void Slam_ImpactRisesOverTheLastFourTicksOfTheTell()
        {
            var e = Fresh(); var b = MakeBoss(e);
            for (int k = 0; k <= 77; k++)
            {
                SlamAt(e, k); b.Pose(e, 1000 + k);
                if (k == 76) Assert.That(b.LastPose.Impact, Is.EqualTo(1f - 2f / 4f).Within(0.02f));
                if (k == 77) Assert.That(b.LastPose.Impact, Is.EqualTo(1f - 1f / 4f).Within(0.02f));
            }
        }

        // Should-fix 6: the impact holds, then eases out inside the 120-tick Recover, so nothing snaps when the boss goes back to Hunt.
        [Test]
        public void Slam_ImpactHoldsThenEasesOutInsideRecover_NoSnapAtTheExit()
        {
            var e = Fresh(); var b = MakeBoss(e);
            JuggernautPose.Pose last = default;
            for (int k = 78; k <= 78 + 125; k++)
            {
                SlamAt(e, k); b.Pose(e, 1000 + k); var p = b.LastPose; int r = k - 78;
                if (r < 24) Assert.That(p.Impact, Is.EqualTo(1f).Within(1e-4f), "held, r " + r);
                if (r >= 69) Assert.That(p.Impact, Is.EqualTo(0f).Within(1e-4f), "gone by 69, r " + r);
                if (r > 0)
                {
                    Assert.That(Mathf.Abs(p.Lean - last.Lean), Is.LessThan(2f), "lean continuous, r " + r);
                    Assert.That(Mathf.Abs(p.KneeL - last.KneeL), Is.LessThan(2f), "knee continuous, r " + r);
                    Assert.That(Mathf.Abs(p.Shoulder.x - last.Shoulder.x), Is.LessThan(5f), "arm continuous, r " + r);
                }
                last = p;
            }
            Assert.That(e.State, Is.EqualTo(EState.Hunt));
        }

        // Must-fix 4: the charge tell reads at 40 m as a drawn pose (crouch, lean, the super arm drawn back), not a 10 degree lean.
        [Test]
        public void ChargeTell_IsADrawnPose_FarFromIdle()
        {
            var e = Fresh(); var b = MakeBoss(e);
            b.Pose(e, 2000); var idle = b.LastPose; var idleFist = b.Body.Fist();
            if (G) { var w = Fresh(); w.Vz = JuggernautPose.WalkRef; var bw = MakeBoss(w); bw.Pose(w, 2000); idleFist = bw.Body.Fist(); }   // the gorilla tell interrupts a knuckle-walk: its fist must read against the walking fist
            ChargeAt(e, 20); b.Pose(e, 2020); var p = b.LastPose;
            Assert.That(p.Lean - idle.Lean, Is.GreaterThanOrEqualTo(20f), "leans 20 or more");
            Assert.That(Mathf.Min(p.KneeL, p.KneeR) - Mathf.Min(idle.KneeL, idle.KneeR), Is.GreaterThan(20f), "crouches");
            if (JuggernautPose.Gorilla) Assert.That(p.Shoulder.x + p.Lean, Is.GreaterThan(30f), "the super arm drawn back from plumb under the lean");
            else Assert.That(p.Shoulder.x - idle.Shoulder.x, Is.GreaterThan(30f), "the super arm drawn back");
            Assert.That((b.Body.Fist() - idleFist).magnitude, Is.GreaterThan(0.12f * e.H), "the fist moves a long way: it reads at range");
            Assert.That(p.Tell, Is.EqualTo(1f).Within(1e-4f), "in after TellIn ticks and held");
        }

        // Round 3: across a charge, its Recover and the return to Hunt the pose never jumps (no tick changes a joint more than the running
        // charge itself does from one tick to the next), and wherever a stride shows on two ticks in a row the gait phase moves on by one
        // tick's worth (the phase only changes cadence while no stride shows).
        [Test]
        public void ChargeToRecoverToHunt_IsContinuous_AndThePhaseNeverJumpsWhileAStrideShows()
        {
            var e = Fresh(); var b = MakeBoss(e); JuggernautPose.Pose last = default; bool have = false;
            float steady = 0f;   // the largest leg change per tick inside the steady charge (its own stride at 10.9 m/s)
            static float Legs(JuggernautPose.Pose p, JuggernautPose.Pose q) => Mathf.Max(Mathf.Max(Mathf.Abs(p.HipL - q.HipL), Mathf.Abs(p.HipR - q.HipR)), Mathf.Max(Mathf.Abs(p.KneeL - q.KneeL), Mathf.Abs(p.KneeR - q.KneeR)));
            for (int k = 54 + 30; k < 54 + 108 + RecT + 60; k++)
            {
                ChargeAt(e, k); b.Pose(e, 3000 + k); var p = b.LastPose;
                if (have)
                {
                    string at = $"k {k} {e.State}";
                    float legs = Legs(p, last);
                    if (e.State == EState.Charge) steady = Mathf.Max(steady, legs);
                    else Assert.That(legs, Is.LessThanOrEqualTo(steady + (G && e.State == EState.Recover ? 2f : 0.5f)), at + ": a leg moved more in one tick than the running charge ever does");   // gorilla, the charge's Recover: the reach terms hold their running values there (they had swung 0.04 in six ticks, 13 degrees of knee on a nearly straight leg); measured 5.5 against the steady charge's 7.5, so the 2 degree margin is slack
                    Assert.That(Mathf.Abs(p.Lean - last.Lean), Is.LessThan(6f), at + " lean");
                    Assert.That((p.Shoulder - last.Shoulder).magnitude, Is.LessThan(15f), at + " shoulder");
                    if (p.Walk > 0f && last.Walk > 0f)
                    {
                        float du = p.Phase - last.Phase; du -= Mathf.Floor(du);
                        Assert.That(du, Is.LessThan(0.1f), at + " the phase jumped while a stride showed");
                    }
                }
                last = p; have = true;
            }
            Assert.That(steady, Is.GreaterThan(1f), "the charge does run");
            Assert.That(e.State, Is.EqualTo(EState.Hunt));
            Assert.That(last.Walk, Is.EqualTo(1f).Within(1e-4f), "and it lopes again");
        }

        // V-g round 3 note: a slow Hunt after the charge's Recover (the walk at 5.46 and a 3 m/s crawl) hands over without a leg step bigger than 2 degrees
        // beyond the steady charge's own per-tick change.
        [TestCase(6.006f)]
        [TestCase(3f)]
        public void ChargeRecoverToSlowHunt_LegStepAtTheHandoverIsBounded(float huntSpeed)
        {
            var e = Fresh(); var b = MakeBoss(e); JuggernautPose.Pose last = default; bool have = false; float steady = 0f, worst = 0f; int worstK = -1;
            static float Legs(JuggernautPose.Pose p, JuggernautPose.Pose q) => Mathf.Max(Mathf.Max(Mathf.Abs(p.HipL - q.HipL), Mathf.Abs(p.HipR - q.HipR)), Mathf.Max(Mathf.Abs(p.KneeL - q.KneeL), Mathf.Abs(p.KneeR - q.KneeR)));
            for (int k = 54 + 30; k < 54 + 108 + RecT + 90; k++)
            {
                ChargeAt(e, k); if (e.State == EState.Hunt) e.Vz = huntSpeed;
                b.Pose(e, 3000 + k); var p = b.LastPose;
                if (have)
                {
                    float legs = Legs(p, last);
                    if (e.State == EState.Charge) steady = Mathf.Max(steady, legs);
                    else if (k >= 54 + 108 + RecT - 6 && legs - steady > worst) { worst = legs - steady; worstK = k; }
                }
                last = p; have = true;
            }
            Assert.That(worst, Is.LessThanOrEqualTo(2f), $"hunt {huntSpeed}: the leg step at the handover exceeds the steady charge's by {worst} degrees at k {worstK} (steady {steady})");
        }

        // GF-2: a bolt off the ricochet shield pulses the plates for RicochetHold ticks; the glow stays government red, never pink.
        [Test]
        public void Ricochet_PulsesTheShield_AndStaysGovernmentRed()
        {
            var e = Fresh(); var b = MakeBoss(e);
            BlockAt(e, 100); e.Ricochet = true;
            b.Pose(e, 700); Assert.That(b.HotGlow, Is.EqualTo(BossView.RicochetGlow).Within(1e-4f), "no bolt, no pulse");
            for (int age = 0; age < JuggernautPose.RicochetHold; age++) { b.Pose(e, 700, age); Assert.That(b.HotGlow, Is.EqualTo(BossView.RicochetPulseGlow).Within(1e-4f), "age " + age); }
            b.Pose(e, 700, JuggernautPose.RicochetHold + JuggernautPose.RicochetFade); Assert.That(b.HotGlow, Is.EqualTo(BossView.RicochetGlow).Within(1e-4f), "faded");
            Assert.That(BossView.RicochetPulseGlow, Is.LessThanOrEqualTo(0.9f), "the post stack pinks red past about 1.0");
            Assert.That(Hardlight.Runtime.Feel.HlPalette.IsGovernmentRed(BossView.GlowRed * BossView.RicochetPulseGlow), Is.True, "the emitted colour");
            Color.RGBToHSV(BossView.GlowRed, out float gh, out float gs, out _);
            Assert.That(gs, Is.GreaterThan(0.9f), "a saturated red: emitting the albedo red washed out to salmon under the night look");
            Assert.That(Mathf.Min(Mathf.Abs(gh * 360f - 360f), gh * 360f), Is.LessThan(8f), "hue on red");
            e.Ricochet = false; b.Pose(e, 700, 0); Assert.That(b.HotGlow, Is.EqualTo(BossView.RicochetGlow).Within(1e-4f), "a plain block never pulses");
        }

        // GF-3: the open lens is a couple of metres across and pulses at 2 Hz from the sim's Weak timer.
        [Test]
        public void CoreWindow_LensIsBigEnoughToRead_AndPulsesAt2Hz()
        {
            var e = Fresh(); var b = MakeBoss(e);
            Assert.That(BossView.LensOpen * b.Body.MetresPerUnit, Is.GreaterThan(2f), "metres across when open");
            Assert.That(BossView.LensOpen, Is.GreaterThan(3f * BossView.LensShut));
            e.Weak = 1.0625f; b.Pose(e, 50); float p0 = b.LastPose.CorePulse;
            e.Weak = 0.5625f; b.Pose(e, 80); Assert.That(b.LastPose.CorePulse, Is.EqualTo(p0).Within(1e-3f), "a 0.5 s period");
            e.Weak = 1.3125f; b.Pose(e, 65); Assert.That(Mathf.Abs(b.LastPose.CorePulse - p0), Is.GreaterThan(0.5f), "out of phase half a period on");
            Assert.That(BossView.CorePulseGlow, Is.LessThanOrEqualTo(0.9f), "amber, not cream");
        }

        [Test]
        public void BossReds_AreGovernmentRed_NeverPink()
        {
            Assert.That(Hardlight.Runtime.Feel.HlPalette.IsGovernmentRed(TripoKit.BossRed), Is.True, "ricochet set");
            Assert.That(Hardlight.Runtime.Feel.HlPalette.IsGovernmentRed(Hardlight.Runtime.Feel.HlPalette.GovRedDeep), Is.True, "plates");
            Color.RGBToHSV(TripoKit.BossRed, out float h, out _, out _);
            Color.RGBToHSV(Hardlight.Runtime.Feel.HlPalette.Hex("e0283c"), out float h0, out _, out _);
            Assert.That(Mathf.Abs(h - h0) * 360f, Is.LessThan(8f), "hue within 8 degrees of #e0283c");
        }

        [Test]
        public void BossGrade_DarkAndMidStopsAreGunmetal_AndKeepsTheBakedRed()
        {
            var lp = TripoKit.LookProfile.Boss;
            foreach (var c in new[] { lp.GradeDark, lp.GradeMid }) Assert.That(c.r, Is.LessThan(c.g + 0.1f), "gunmetal, not red: " + c);
            Assert.That(lp.GradeKeep, Is.EqualTo(1f));
        }

        [Test]
        public void SlamLineAndSniperLaser_StayGovernmentRed_AtALowGlow()
        {
            Assert.That(Hardlight.Runtime.Feel.HlPalette.IsGovernmentRed(RosterLook.LineColour), Is.True);
            Assert.That(Hardlight.Runtime.Feel.HlPalette.IsGovernmentRed(RosterLook.Laser), Is.True);
            Assert.That(RosterLook.LineGlow, Is.LessThanOrEqualTo(0.9f), "2.2 tonemapped to pink in the captures");
            var lr = RosterLook.Line(parent, "t", 0.5f);
            Assert.That(lr.sharedMaterial, Is.Not.Null);
        }

        [Test]
        public void Boss_HasNoWalkerTellBall_WhileTheTripoBodyShows()
        {
            var e = Fresh(); var b = MakeBoss(e);
            var tell = b.GetComponent<EnemyView>().TellPivot;
            tell.gameObject.SetActive(true);
            e.State = EState.Tell; b.Animate(0.02f, 0f);
            Assert.That(tell.gameObject.activeSelf, Is.False);
        }

        // Walks the boss at a speed for 900 ticks (the sim's velocity and position, as bossAI moves it) and calls back each tick after 60
        // with the world positions (the body is posed in place, so the ground it covers is added along its travel axis Z). charge: the charge's run
        // (State Charge for 108 ticks, restarted when it ends, so only the later ticks of each run count).
        delegate void Sample(int tick, JuggernautBody j, Enemy e, float u, JuggernautPose.Pose p);
        void Walk(float speed, int phase, Sample each, bool charge = false)
        {
            var e = Fresh(); e.Phase = phase; e.Vz = speed; var b = MakeBoss(e); var j = b.Body;
            for (int t = 0; t < 900; t++)
            {
                e.Z += speed / 60f;
                if (charge) { e.State = EState.Charge; e.T = HlRoster.BossCharge - (JuggernautPose.ChargeIn + 2 + t % 60) * Dt; }   // one long charge: past the run's ease-in, which is not what these measure
                b.Pose(e, t);
                if (t >= 60) each(t, j, e, JuggernautPose.Phase(e, t), b.LastPose);
            }
        }

        // Speeds the sim reaches (GDD-D110): a slow turn, 1.0, the walk (5.46), the gallop (7.4 above 30 m), the cap (8.4), an enraged walk (x1.25) and the charge
        // (12.7). Round 3: also well below nominal (a turn, a crowd, a Cryo slow): 0.3 and 0.5 x the walk take short steps that stay planted.
        const float Cap = 8.4f;
        static readonly object[] Speeds = { new object[] { 0.3f * JuggernautPose.WalkRef, 1, false }, new object[] { 0.5f * JuggernautPose.WalkRef, 1, false }, new object[] { 1.0f, 1, false }, new object[] { JuggernautPose.WalkRef, 1, false },
            new object[] { 7.4f, 1, false }, new object[] { Cap, 3, false }, new object[] { JuggernautPose.WalkRef * HlRoster.BossEnrageSpeed, 3, false }, new object[] { JuggernautPose.ChargeRef, 1, true } };

        // The stride the pose shows at this speed: its sweep (the gait's stride at the gallop weight, scaled by how much of it this speed covers)
        static float ShownStride(Enemy e, float speed, bool charge) => JuggernautPose.StrideOf(e.H, JuggernautPose.GallopWeight(speed, charge), charge);

        [TestCaseSource(nameof(Speeds))]
        public void Lope_KnuckleSlidesUnder105PercentOfTheStrideDuringAPlant(float speed, int phase, bool charge)
        {
            float worst = 0f, startZ = 0f, stride = 0f; bool inPlant = false;
            Walk(speed, phase, (t, j, e, u, p) =>
            {
                stride = ShownStride(e, speed, charge);
                float z = j.Fist().z + e.Z;
                if (p.Plant) { if (!inPlant) { inPlant = true; startZ = z; } worst = Mathf.Max(worst, Mathf.Abs(z - startZ)); } else inPlant = false;
            }, charge);
            Assert.That(worst, Is.LessThan(0.105f * stride), $"{worst:0.00} m at {speed} m/s");
        }

        [TestCaseSource(nameof(Speeds))]
        public void Lope_EachSoleSlidesUnderHalfAMetreDuringItsStance(float speed, int phase, bool charge)
        {
            var sole = new Vector3(-0.0736f, -0.3f, -0.1663f);
            float worstL = 0f, worstR = 0f, startL = 0f, startR = 0f; bool inL = false, inR = false; float fs = -1f;
            Walk(speed, phase, (t, j, e, u, p) =>
            {
                if (fs < 0f) fs = JuggernautPose.StanceShare(e.H, JuggernautPose.DimsFor(j.MetresPerUnit), JuggernautPose.GallopWeight(speed, charge));   // the share each foot stays planted
                float ur = u - p.FootOff; ur -= Mathf.Floor(ur);   // the right foot's own phase (0.5 at the walk, 0.06 in the half-bound)
                float zl = j[Part.ShinL].Find("seat").TransformPoint(sole).z + e.Z, zr = j[Part.ShinR].Find("seat").TransformPoint(sole).z + e.Z;
                if (u < fs) { if (!inL) { inL = true; startL = zl; } worstL = Mathf.Max(worstL, Mathf.Abs(zl - startL)); } else inL = false;
                if (ur < fs) { if (!inR) { inR = true; startR = zr; } worstR = Mathf.Max(worstR, Mathf.Abs(zr - startR)); } else inR = false;
            }, charge);
            Assert.That(worstL, Is.LessThan(0.5f), $"left {worstL:0.00} m at {speed} m/s"); Assert.That(worstR, Is.LessThan(0.5f), $"right {worstR:0.00} m at {speed} m/s");
        }

        // The soles stay on the floor through a stance: no sinking under it, no floating more than a few decimetres.
        [TestCaseSource(nameof(Speeds))]
        public void Lope_PlantedSolesStayOnTheFloor(float speed, int phase, bool charge)
        {
            var sole = new Vector3(-0.0736f, -0.3f, -0.1663f);
            float lo = 99f, hi = -99f, fs = -1f;
            Walk(speed, phase, (t, j, e, u, p) =>
            {
                if (fs < 0f) fs = JuggernautPose.StanceShare(e.H, JuggernautPose.DimsFor(j.MetresPerUnit), JuggernautPose.GallopWeight(speed, charge));
                if (u > 0.05f * fs && u < 0.95f * fs) { float y = j[Part.ShinL].Find("seat").TransformPoint(sole).y; lo = Mathf.Min(lo, y); hi = Mathf.Max(hi, y); }
            }, charge);
            Assert.That(lo, Is.GreaterThan(-0.15f), $"sinks {lo:0.00} m at {speed} m/s"); Assert.That(hi, Is.LessThan(0.3f), $"floats {hi:0.00} m at {speed} m/s");
        }

        // The knuckle plant of the chosen reach option (option 1 of UNITY-HANDOFF "Gorilla gait reach": lean 35, pop-out, a crouch, the super forearm stretched):
        // through the middle of a plant the fist is on the ground, within a hand's breadth (3 % of the height) below or above it, at the walk and at the gallop.
        [TestCase(6.006f, false), TestCase(7.4f, false), TestCase(8.4f, false)]
        public void Knuckle_PlantsOnTheGround_AtTheChosenReachOption(float speed, bool charge)
        {
            float lo = 99f, hi = -99f, H = HlRoster.BossHeight; int n = 0;
            Walk(speed, 1, (t, j, e, u, p) =>
            {
                float share = p.FistShare, v = u - p.FistAt; v -= Mathf.Floor(v);   // the fist's own phase: 0 at its strike
                if (v > 0.3f * share && v < 0.7f * share) { float y = j.Fist().y / H; lo = Mathf.Min(lo, y); hi = Mathf.Max(hi, y); n++; }
            }, charge);
            Assert.That(n, Is.GreaterThan(20));
            Assert.That(lo, Is.GreaterThan(-0.03f), $"fist buried {lo:0.000} H at {speed} m/s");
            Assert.That(hi, Is.LessThan(speed > 6.5f ? 0.07f : 0.03f), $"fist hangs {hi:0.000} H above the floor at {speed} m/s");
        }

        // Every state poses within the rig's bend ranges (UNITY-HANDOFF "Super arm bend range"; juggernaut.rig.json); the rear hip to -15.
        const float HipMin = -15f;
        static void InRange(JuggernautPose.Pose p, string what)
        {
            Assert.That(p.Shoulder.x, Is.InRange(-200f, 40f), what + " shoulder");
            Assert.That(p.Elbow.x, Is.InRange(-20f, 60f), what + " elbow");
            Assert.That(p.KneeL, Is.InRange(0f, 45f), what + " knee L"); Assert.That(p.KneeR, Is.InRange(0f, 45f), what + " knee R");
            Assert.That(p.HipL, Is.InRange(HipMin, 50f), what + " hip L"); Assert.That(p.HipR, Is.InRange(HipMin, 50f), what + " hip R");
        }

        [Test]
        public void EveryTickOfARaid_PosesWithinTheRigsBendRanges()
        {
            var e = Fresh(); var b = MakeBoss(e);
            for (int t = 0; t < ScriptEnd; t++) { Script(e, t); b.Pose(e, t); InRange(b.LastPose, $"tick {t} {e.State}"); }
        }

        // The speeds the plan asks for (GDD-D110): 1.0, the walk 5.46, the gallop 7.4, the charge 12.7 (and the 8.4 cap). Every pose stays inside the bend ranges,
        // the rear hip never past -15, and the stride still swings (a lope, not a shuffle).
        [TestCase(1.0f), TestCase(6.006f), TestCase(7.4f), TestCase(8.4f), TestCase(13.832f)]
        public void RunningHips_StayWithinMinus15_AndKneesWithinTheRange(float speed)
        {
            foreach (bool charge in new[] { false, true })
            {
                if (charge && speed < 12f || !charge && speed > 9f) continue;
                var e = Fresh(); var b = MakeBoss(e); float lo = 99f, hi = -99f;
                for (int t = 0; t < 900; t++)
                {
                    e.Vz = speed; e.Z += speed / 60f;
                    if (charge) { e.State = EState.Charge; e.T = HlRoster.BossCharge - (t % 108) * Dt; } else e.State = EState.Hunt;
                    b.Pose(e, t); InRange(b.LastPose, $"{(charge ? "charge" : "lope")} {speed} m/s tick {t}");
                    lo = Mathf.Min(lo, Mathf.Min(b.LastPose.HipL, b.LastPose.HipR)); hi = Mathf.Max(hi, Mathf.Max(b.LastPose.HipL, b.LastPose.HipR));
                }
                float amp = charge ? 1f : Mathf.Min(1f, speed / JuggernautPose.WalkRef);
                Assert.That(hi - lo, Is.GreaterThan(12f * amp), $"the hips still swing at {speed} m/s");
            }
        }

        // The gallop is a smooth step of the sim's speed about 6.5 m/s: nothing flickers when the speed hovers there (a switch would flip the lean, the crouch and the stride).
        [Test]
        public void GallopSwitch_HasNoFlickerAcrossItsBand()
        {
            Assert.That(JuggernautPose.GallopWeight(JuggernautPose.WalkRef, false), Is.EqualTo(0f), "the walk is the walk"); Assert.That(JuggernautPose.GallopWeight(7.4f, false), Is.EqualTo(1f), "the gallop is the gallop"); Assert.That(JuggernautPose.GallopWeight(8.4f, false), Is.EqualTo(1f));
            Assert.That(JuggernautPose.GallopWeight(JuggernautPose.GallopOn, false), Is.EqualTo(0.5f).Within(1e-3f), "the band's middle is halfway");
            float last = 0f; for (float v = 5.3f; v <= 7.3f; v += 0.01f) { float g = JuggernautPose.GallopWeight(v, false); Assert.That(g, Is.GreaterThanOrEqualTo(last - 1e-6f), "monotonic"); Assert.That(g - last, Is.LessThan(0.05f), "no step"); last = g; }
            var e = Fresh(); var b = MakeBoss(e); var c = MakeBoss(e);
            // the sim's speed flips by 0.02 m/s across the line, and by 0.2 m/s: the pose changes in proportion (no switch), at the same gait phase
            float on = JuggernautPose.GallopOn;
            foreach (var (lo, hi, legLim, leanLim) in new[] { (on - 0.01f, on + 0.01f, 8f, 0.6f), (on - 0.1f, on + 0.1f, 40f, 4f) })
            {
                float worstLean = 0f, worstLeg = 0f;
                for (int t = 0; t < 300; t++)
                {
                    e.Vz = lo; b.Pose(e, t); e.Vz = hi; c.Pose(e, t);
                    worstLean = Mathf.Max(worstLean, Mathf.Abs(b.LastPose.Lean - c.LastPose.Lean));
                    worstLeg = Mathf.Max(worstLeg, Mathf.Abs(b.LastPose.HipL - c.LastPose.HipL), Mathf.Abs(b.LastPose.KneeL - c.LastPose.KneeL), Mathf.Abs(b.LastPose.HipR - c.LastPose.HipR), Mathf.Abs(b.LastPose.KneeR - c.LastPose.KneeR));
                }
                Assert.That(worstLean, Is.LessThan(leanLim), $"lean at {lo} vs {hi}"); Assert.That(worstLeg, Is.LessThan(legLim), $"legs at {lo} vs {hi}");
            }
        }

        // The gallop has a flight beat (both feet off the ground at once); the walk always has a foot down.
        [Test]
        public void Gallop_HasAFlightBeat_TheWalkNever()
        {
            var sole = new Vector3(-0.0736f, -0.3f, -0.1663f);
            foreach (var speed in new[] { JuggernautPose.WalkRef, 8.4f })
            {
                var e = Fresh(); e.Vz = speed; var b = MakeBoss(e); var j = b.Body; int flight = 0, n = 0;
                for (int t = 0; t < 400; t++)
                {
                    e.Z += speed / 60f; b.Pose(e, t); if (t < 60) continue; n++;
                    float yl = j[Part.ShinL].Find("seat").TransformPoint(sole).y, yr = j[Part.ShinR].Find("seat").TransformPoint(sole).y;
                    if (yl > 0.15f && yr > 0.15f) flight++;
                }
                if (speed > 6.5f) Assert.That(flight, Is.GreaterThan(n / 33), "both feet clear of the floor for a beat");
                else if (!JuggernautPose.Gorilla) Assert.That(flight, Is.EqualTo(0), "the walk keeps a foot down");
                else Assert.That(flight, Is.LessThan(n / 8), "the gorilla walk: at most a brief gap between the feet, which the fist does not fully cover (Gorilla_WalkHasALimbDown91PercentOfTheTime)");
            }
        }

        // The bob: the walk 0.10 m peak to peak by the bob term (plus the arc of the hips), the gallop 0.30 m (GF-1 raised it from the plan's 0.14), the torso term alone.
        [Test]
        public void Bob_IsTheSpecsAtTheWalkAndTheGallop()
        {
            foreach (var (speed, bob) in G ? new[] { (JuggernautPose.WalkRef, JuggernautPose.BobWG), (8.4f, JuggernautPose.BobGG) } : new[] { (JuggernautPose.WalkRef, JuggernautPose.BobW), (8.4f, JuggernautPose.BobG) })   // gorilla: the walk vaults 0.4 m over the arm; the gallop's 0.3 m torso bob (its hips add the flight's rise, Gorilla_GallopHeaves)
            {
                var e = Fresh(); e.Vz = speed; var b = MakeBoss(e); float lo = 99f, hi = -99f;
                for (int t = 0; t < 300; t++) { e.Z += speed / 60f; b.Pose(e, t); lo = Mathf.Min(lo, b.LastPose.BodyLiftM); hi = Mathf.Max(hi, b.LastPose.BodyLiftM); }
                Assert.That(hi - lo, Is.EqualTo(bob).Within(0.02f), $"{speed} m/s");
            }
            // today's gait (GorillaGait off) keeps its numbers for the A/B
            Assert.That(JuggernautPose.BobG, Is.EqualTo(0.30f), "GF-1: the plan's 0.14 m read as nothing at 40 m"); Assert.That(JuggernautPose.StrideG, Is.EqualTo(9.5f).Within(0.3f), "a 9.5 m stride at 7.4 m/s: about 9");
            Assert.That(JuggernautPose.LeanW, Is.EqualTo(35f)); Assert.That(JuggernautPose.LeanG, Is.InRange(35f, 40f), "GF-1: more lean than the plan's 30 to 35, so the gallop reads head-on");
            Assert.That(JuggernautPose.PlantW, Is.EqualTo(0.30f), "the walk's fist plant holds 0.3 of the cycle");
        }

        // The view's speeds are the sim's once slice S lands (GDD-D110: BossSpeed 3.0 x SpeedK, BossChargeSpeed 7.0 x SpeedK).
        [Test]
        public void ViewSpeeds_MatchTheSim_OnceSliceSLands()
        {
            if (HlRoster.BossSpeed < 5f) Assert.Inconclusive($"slice S has not landed (BossSpeed {HlRoster.BossSpeed:0.00} m/s); the view uses GDD-D110's {JuggernautPose.WalkRef:0.00}");
            Assert.That(JuggernautPose.WalkRef, Is.EqualTo(HlRoster.BossSpeed).Within(0.01f)); Assert.That(JuggernautPose.ChargeRef, Is.EqualTo(HlRoster.BossChargeSpeed).Within(0.01f));
        }

        // ---- the drone beats (GDD-D111). Poses read the sim's own timers, as the Grab and Throw states will set them.
        const float OverheadMin = 0.85f;
        Vector3 Hand(BossView b) => b.HeldAnchor.position;

        [TestCase(GrabArm.Small), TestCase(GrabArm.Super)]
        public void Grab_Hold_Release_StayInTheBendRanges_AndTheHeldAnchorRises(GrabArm arm)
        {
            var was = JuggernautPose.Arm; JuggernautPose.Arm = arm;
            try
            {
                var e = Fresh(); var b = MakeBoss(e); float H = e.H;
                Vector3 prev = default; float maxStep = 0f, holdTop = 0f;
                for (int k = 0; k < 160; k++)
                {
                    DroneBeats(e, k); b.Pose(e, 4000 + k, JuggernautPose.Never, 20f, 15f, e.Thrown);
                    InRange(b.LastPose, $"{arm} beat {k} {e.State}");
                    var h = Hand(b);
                    if (k >= JuggernautPose.HeldAfter && k < ThrowEnd) { Assert.That(b.Held, Is.True, "the drone follows the hand from 0.3 s into the grab: " + k); if (k >= GrabTk && k < ThrowEnd) holdTop = Mathf.Max(holdTop, h.y); }
                    if (k > 0 && k < ThrowEnd - 1) maxStep = Mathf.Max(maxStep, (h - prev).magnitude);
                    if (k < JuggernautPose.HeldAfter) Assert.That(b.Held, Is.False, "not held before 0.3 s: " + k);
                    prev = h;
                }
                Assert.That(maxStep, Is.LessThan((G && arm == GrabArm.Super ? 0.14f : 0.1f) * H), "the hand moves smoothly through the grab and the hold (gorilla, super arm: it lifts off the planted fist, 2.06 m in a tick on r12)");
                Assert.That(holdTop, Is.GreaterThan(OverheadMin * H), $"the {arm} hand holds the drone overhead (anchor y {holdTop:0.0} of {H:0.0})");
            }
            finally { JuggernautPose.Arm = was; }
        }

        [Test]
        public void Hold_ArchesTheTorsoBack20_AndTheReleaseSnapsForwardIn4Ticks()
        {
            var e = Fresh(); var b = MakeBoss(e);
            DroneBeats(e, 60); b.Pose(e, 5000, JuggernautPose.Never, 0f, 0f, e.Thrown);
            Assert.That(-b.LastPose.Lean, Is.InRange(18f, 22f), "reared back about 20 degrees through the throw tell");
            var torsoUp = b.Body[Part.Torso].up; float pitchBack = Mathf.Atan2(-Vector3.Dot(torsoUp, b.Body.Root.forward), Vector3.Dot(torsoUp, Vector3.up)) * Mathf.Rad2Deg;
            Assert.That(pitchBack, Is.InRange(18f, 22f), "and the torso itself is pitched back that far (the rule, read from the rig, not the constant)");
            float hold = b.LastPose.Lean; var anchor0 = Hand(b);
            DroneBeats(e, ThrowEnd); b.Pose(e, 5090, JuggernautPose.Never, 0f, 0f, e.Thrown); Assert.That(b.LastPose.Lean, Is.EqualTo(hold).Within(0.5f), "the release starts from the hold: no pop");
            DroneBeats(e, ThrowEnd + 4); b.Pose(e, 5094, JuggernautPose.Never, 0f, 0f, e.Thrown);
            Assert.That(b.LastPose.Lean - hold, Is.GreaterThan(35f), "4 ticks later the torso is pitched forward");
            Assert.That((Hand(b) - anchor0).magnitude, Is.GreaterThan(0.2f * e.H), "and the hand has swung a long way");
            DroneBeats(e, ThrowEnd + 4 + 19); b.Pose(e, 5118, JuggernautPose.Never, 0f, 0f, e.Thrown);
            Assert.That(b.LastPose.Lean, Is.EqualTo(JuggernautPose.LeanWalk).Within(3f), "the follow-through (the sim's 24 tick Recover: 4 snap + 20) has handed over to the walk's stance, which Hunt continues");
        }

        // Grab, Throw, the release's Recover and Hunt join with no jump: no joint moves more in one tick than the release's own snap does.
        [Test]
        public void GrabThrowRecoverHunt_AreContinuous()
        {
            var e = Fresh(); var b = MakeBoss(e); JuggernautPose.Pose last = default; Vector3 lastHand = default; bool have = false;
            for (int k = 0; k < 260; k++)
            {
                DroneBeats(e, k); b.Pose(e, 6000 + k, JuggernautPose.Never, 0f, 0f, e.Thrown); var p = b.LastPose; var h = Hand(b);
                if (have)
                {
                    bool snap = k >= ThrowEnd && k <= ThrowEnd + 6;
                    float lim = snap ? 18f : 6f;   // the snap's own speed; the stride coming back in over its 12 ticks
                    string at = $"k {k} {e.State}";
                    Assert.That(Mathf.Abs(p.Lean - last.Lean), Is.LessThan(lim), at + " lean");
                    Assert.That((p.Shoulder - last.Shoulder).magnitude, Is.LessThan(snap ? 48f : 14f), at + " super shoulder");
                    Assert.That(Mathf.Abs(p.SmallArm.x - last.SmallArm.x), Is.LessThan(snap ? 48f : 14f), at + " small arm");
                    Assert.That(Mathf.Abs(p.KneeL - last.KneeL), Is.LessThan(snap ? 20f : 16f), at + " knee");   // 16: the steady walk's own knee moves 14.9 degrees a tick in the off gait at 6.0 m/s (13.4 at the old 5.46, 0.86 Hz now, 0.78 Hz then), so 12 was only under it by luck of the phase
                    Assert.That((h - lastHand).magnitude, Is.LessThan(snap ? 0.5f * e.H : 0.12f * e.H), at + " hand");
                }
                last = p; lastHand = h; have = true;
            }
            Assert.That(e.State, Is.EqualTo(EState.Hunt));
        }

        // A shot-dead held drone (BossGripBreak): the Recover that follows (Grip = -1) recoils from the hold and eases out, no pop either side.
        [Test]
        public void GripBreak_RecoilsFromTheHold_AndEasesOut()
        {
            var e = Fresh(); var b = MakeBoss(e); JuggernautPose.Pose last = default; float worst = 0f, rear = 0f; bool have = false;
            for (int k = 0; k < 200; k++)
            {
                BreakBeats(e, k); b.Pose(e, 7000 + k, JuggernautPose.Never, 0f, 0f, false); var p = b.LastPose; InRange(p, "break " + k);
                if (e.State == EState.Recover) { rear = Mathf.Min(rear, p.Lean); Assert.That(p.Held, Is.False, "the drone is gone"); }
                if (have && k < GrabTk + 34 + 70) worst = Mathf.Max(worst, Mathf.Abs(p.Lean - last.Lean));
                last = p; have = true;
            }
            Assert.That(rear, Is.LessThan(-JuggernautPose.ArchBack - 6f), "it rocks back further than the hold");
            Assert.That(worst, Is.LessThan(12f), "in a few ticks, never a pop");
        }

        // Pure of the snapshot: two rigs fed the same drone beats pose identically at every tick, and a rig built mid-beat catches up (the late join).
        [Test]
        public void DroneBeats_ArePureOfTheSnapshot_TwoRigsAgree()
        {
            var e = Fresh(); var a = MakeBoss(e); BossView c = null;
            for (int k = 0; k < 260; k++)
            {
                DroneBeats(e, k); a.Pose(e, 8000 + k, JuggernautPose.Never, 10f, 12f, e.Thrown);
                if (k == 50) c = MakeBoss(e);
                if (c != null) { c.Pose(e, 8000 + k, JuggernautPose.Never, 10f, 12f, e.Thrown); SamePose(a, c, "k " + k); Assert.That((Hand(a) - Hand(c)).magnitude, Is.LessThan(1e-4f), "anchor k " + k); Assert.That(a.Held, Is.EqualTo(c.Held)); }
            }
        }

        // Against slice S's real sim: a boss grabs a hovering drone, holds it and throws it; the view poses every tick from the live Enemy and Raid.
        [Test]
        public void RealRaid_GrabHoldRelease_PoseInRange_HeldOverhead_AndTheReleaseIsRead()
        {
            var r = new Raid(HlTune.Seed, 1, false, HlTune.Seed, HlTune.MechSpeed, new[] { Metr0niks.Core.Loadout.Starter() }, 3);
            r.Dev.God = false; var m = r.Mechs[0]; Raid.Forward(m.Aim, out float fx, out float fz);
            r.Queue.Clear(); r.ClearEnemies(); r.Orbs.Clear();
            var b = r.SpawnAt(EnemyKind.Boss, false, (float)System.Math.Round(m.X + fx * 30f), (float)System.Math.Round(m.Z + fz * 30f));
            b.Dropping = false; b.Y = r.FloorAt(b.X, b.Z, b.R, m.Y + 1.5f); b.Vy = 0; b.Phase = 1; b.Cd = 999; b.Aux = 999; b.Swarm = 999; b.BlockCd = 999; b.ThrowCd = 0; b.Hp = b.MaxHp = 100000f;
            b.Head = (float)System.Math.Atan2(m.X - b.X, m.Z - b.Z);
            var d = r.SpawnAt(EnemyKind.Drone, false, b.X + 6f, b.Z); d.Dropping = false; d.Vy = 0; d.Y = b.Y + 8f; d.Cd = 9999f; d.Wind = 0;
            var v = MakeBoss(b); float H = b.H; int grab = 0, thr = 0, rel = 0, huntTicks = 0; JuggernautPose.Pose last2 = default; bool have2 = false; float worstLean = 0f, worstLeg = 0f, worstArm = 0f; float holdTop = 0f; bool heldSeen = false;
            for (int i = 0; i < 400; i++)
            {
                var f = new PilotInput[1]; Raid.Forward(m.Aim, out float ax, out float az); f[0] = PilotInput.Make(0, 0, m.X + ax * 40, m.Y + HlTune.EyeHeight, m.Z + az * 40, 0);
                r.Step(f); v.GetComponent<EnemyView>().Capture(b);
                float ry = 0, rp = 0; if (b.State == EState.Grab) JuggernautPose.ReachAngles(b, d.X, d.Y, d.Z, out ry, out rp);
                bool lob = false; foreach (var l in r.Lobs) if (l.From == b.Id) lob = true;
                v.Pose(b, r.Tick, JuggernautPose.Never, ry, rp, b.State == EState.Recover && lob, JuggernautPose.ThrowCooldownFull(b, r.LevelNo));
                InRange(v.LastPose, $"tick {i} {b.State}");
                var cl = JuggernautPose.ClocksOf(b, b.State == EState.Recover && lob, JuggernautPose.ThrowCooldownFull(b, r.LevelNo));
                if (b.State == EState.Grab) { grab++; Assert.That(cl.Grab, Is.InRange(0, GrabTk + 1)); }
                if (b.State == EState.Throw) { thr++; Assert.That(v.Held, Is.True); heldSeen = true; holdTop = Mathf.Max(holdTop, Hand(v).y - b.Y); Assert.That(-v.LastPose.Lean, Is.InRange(15f, 22f)); }
                if (b.State == EState.Recover && lob) { rel++; Assert.That(cl.Release, Is.InRange(0, 25), "the release's Recover is read as a release, not a charge's"); Assert.That(v.Held, Is.False); }
                // past the release into Hunt, on the live sim: no joint snaps once the release's own 4 tick snap is over
                if (rel > 8 && have2)
                {
                    var q = v.LastPose;
                    worstLean = Mathf.Max(worstLean, Mathf.Abs(q.Lean - last2.Lean)); worstLeg = Mathf.Max(worstLeg, Mathf.Abs(q.KneeL - last2.KneeL), Mathf.Abs(q.HipL - last2.HipL), Mathf.Abs(q.KneeR - last2.KneeR));
                    worstArm = Mathf.Max(worstArm, (q.Shoulder - last2.Shoulder).magnitude, Mathf.Abs(q.SmallArm.x - last2.SmallArm.x));
                }
                if (rel > 0) { last2 = v.LastPose; have2 = true; }
                if (rel > 0 && b.State == EState.Hunt) { huntTicks++; if (huntTicks > 40) break; }
            }
            Assert.That(grab, Is.InRange(GrabTk - 2, GrabTk + 2), "the grab (HlRoster.GrabTime)"); Assert.That(thr, Is.InRange(ThrowTk - 2, ThrowTk + 2), "the held tell (HlRoster.ThrowTell)"); Assert.That(rel, Is.InRange(22, 26), "0.4 s release Recover"); Assert.That(heldSeen, Is.True);
            Assert.That(holdTop, Is.GreaterThan(0.85f * H), "the drone's anchor is overhead through the throw tell");
            Assert.That(huntTicks, Is.GreaterThan(40), "the run went on into Hunt");
            Assert.That(worstLean, Is.LessThan(6f), "live sim: the lean never snaps from the release's Recover into Hunt"); Assert.That(worstLeg, Is.LessThan(24f), "nor the legs"); Assert.That(worstArm, Is.LessThan(14f), "nor the arms");
        }

        // ---- round 2 (review 2026-11-14): the anchor on the palm, the forearm's clearances, no pop into Hunt, pins, a finite sweep.
        static readonly (EState, float)[] AllStates = { (EState.Hunt, 0f), (EState.Tell, 0.5f), (EState.Charge, 1f), (EState.Recover, 0.3f), (EState.Jump, 0.2f), (EState.Slam, 0.8f), (EState.Roar, 0.5f), (EState.Block, 1f), (EState.Grab, 0.3f), (EState.Throw, 0.5f) };

        [TestCase(GrabArm.Small), TestCase(GrabArm.Super)]
        public void HeldWorld_IsOnThePalm_AtGrab18_ThrowAndRelease0(GrabArm arm)
        {
            var was = JuggernautPose.Arm; JuggernautPose.Arm = arm;
            try
            {
                var e = Fresh(); var b = MakeBoss(e); float H = e.H; var j = b.Body;
                foreach (int k in new[] { 18, 36, 90 })   // Grab tick 18, Throw tick 0, Release tick 0
                {
                    DroneBeats(e, k); b.Pose(e, 9500 + k, JuggernautPose.Never, 0f, 20f, e.Thrown);
                    Vector3 expect;
                    if (arm == GrabArm.Super) expect = j.Fist();
                    else { var sm = JuggernautBody.Seats[(int)Part.SmallArm]; expect = j[Part.SmallArm].TransformPoint(sm.Scale * (Vector3.Lerp(sm.Ball, JuggernautBody.SmallHandTip, 1f - JuggernautBody.HandInset) - sm.Ball)); }
                    Assert.That((b.HeldWorld - expect).magnitude, Is.LessThan(0.05f * H), $"{arm} k {k}: the anchor is the palm");
                    Assert.That(b.HeldWorld, Is.EqualTo(b.HeldAnchor.position), "world, with the rig's scale in it");
                    Assert.That((b.HeldWorld - b.HeldAnchor.localPosition).magnitude, Is.GreaterThan(0.5f), "the local value is not what a view should read");
                    if (arm == GrabArm.Small) { var sm = JuggernautBody.Seats[(int)Part.SmallArm]; var tip = j[Part.SmallArm].TransformPoint(sm.Scale * (JuggernautBody.SmallHandTip - sm.Ball)); Assert.That((b.HeldWorld - tip).magnitude, Is.LessThan(0.06f * H), "within a palm of the fingertips"); }
                    if (k >= 36 && k < 90) Assert.That(b.HeldWorld.y, Is.GreaterThan(0.85f * H), "overhead in the hold");
                }
            }
            finally { JuggernautPose.Arm = was; }
        }

        [Test]
        public void ForearmStretch_IsAConst_AndRestReachFollowsIt()
        {
            foreach (var name in new[] { "ForearmStretch", "ForearmStretchGorilla" }) Assert.That(typeof(JuggernautBody).GetField(name).IsLiteral, Is.True, name + ": a const: the IK and the mesh cannot disagree");
            foreach (bool gor in new[] { true, false })
            {
                JuggernautPose.Gorilla = gor;
                var b = MakeBoss(Fresh()); var s = JuggernautBody.Seats[(int)Part.SuperForearm];
                Assert.That(b.Body[Part.SuperForearm].Find("seat").localScale.y, Is.EqualTo(JuggernautBody.ForearmScale).Within(1e-4f));
                Assert.That(JuggernautBody.ForearmScale, Is.EqualTo(s.Scale * JuggernautBody.Stretch).Within(1e-5f));
                Assert.That(JuggernautBody.Stretch, Is.EqualTo(!gor ? JuggernautBody.ForearmStretch : JuggernautBody.Parts == JuggernautBody.PartSet.R12 ? JuggernautBody.ForearmStretchR12 : JuggernautBody.Parts == JuggernautBody.PartSet.R11 ? JuggernautBody.ForearmStretchR11 : JuggernautBody.ForearmStretchGorilla));
            }
            Assert.That(JuggernautBody.ForearmStretch, Is.EqualTo(1.10f), "today's: the art thread's measured option (kmul 0.95 to 1.045)");
            Assert.That(JuggernautBody.ForearmStretchGorilla, Is.EqualTo(1.10f), "the gorilla gait: 1.04 left the walk's fist 0.52 m off the floor (measured, review round 1)");
        }

        // The cup seating at the deepest shoulder sink (gallop plant), the pop-out and the longer forearm: the elbow and knees stay in their cups, the shoulder ball stays within 2.3 radii of the cup mouth.
        [TestCase(6.006f), TestCase(7.4f), TestCase(8.4f)]
        public void CupSeating_HoldsAtMaxSinkAndPopOut(float speed)
        {
            var e = Fresh(); e.Vz = speed; var b = MakeBoss(e); var j = b.Body; float tol = 0.02f * j.Root.lossyScale.x; float worstShoulder = 0f, worstElbow = 0f, worstKnee = 0f, maxSink = 0f;
            Vector3 Seat(Part p, Vector3 scenePoint) => j[p].Find("seat").TransformPoint(scenePoint);
            for (int t = 0; t < 400; t++)
            {
                e.Z += speed / 60f; b.Pose(e, t); if (t < 60) continue;
                maxSink = Mathf.Max(maxSink, b.LastPose.Sink);
                worstElbow = Mathf.Max(worstElbow, (j[Part.SuperForearm].position - Seat(Part.SuperUpperArm, JuggernautBody.UpperArmElbowSeat)).magnitude);
                worstKnee = Mathf.Max(worstKnee, (j[Part.ShinR].position - Seat(Part.ThighR, JuggernautBody.ThighKneeSeat)).magnitude, (j[Part.ShinL].position - Seat(Part.ThighL, JuggernautBody.ThighKneeSeat)).magnitude);
                var mouth = j.RestPos[(int)Part.SuperUpperArm] + JuggernautBody.ShoulderCupAxis * JuggernautPose.PopOutU * b.LastPose.Pop;
                worstShoulder = Mathf.Max(worstShoulder, (j[Part.SuperUpperArm].localPosition - mouth).magnitude);
            }
            if (!JuggernautPose.Gorilla) Assert.That(maxSink, Is.GreaterThan(speed > 6.5f ? 0.07f : 0.06f), "the test reaches the deepest sink")   /* the walk (6.0) is the full-stride walk and sinks PlantSinkW = 0.07 exactly, the gallop 0.08 */;
            else Assert.That(maxSink, Is.EqualTo(0f), "the gorilla gait solves the fist onto the floor: no shoulder sink");
            Assert.That(worstElbow, Is.LessThan(tol)); Assert.That(worstKnee, Is.LessThan(tol));
            Assert.That(worstShoulder, Is.LessThan(2.3f * 0.044f), "the shoulder ball stays within 2.3 cup radii (0.044) of the popped seat");
        }

        // The longer forearm against the core lens and the shield: while the core is open the forearm's box does not hold the lens, at any walk or gallop phase; in a block the
        // folded forearm stays where it was measured against the plate mount.
        [TestCase(6.006f), TestCase(7.4f), TestCase(8.4f)]
        public void Forearm_NeverCoversTheOpenCoreLens(float speed)
        {
            var e = Fresh(); e.Vz = speed; var b = MakeBoss(e); var j = b.Body; int n = 0;
            for (int t = 0; t < 300; t++)
            {
                e.Z += speed / 60f; e.Weak = 2f; b.Pose(e, t); if (t < 60) continue; n++;
                Assert.That(e.CoreOpen && b.LastPose.Core > 0.5f, Is.True);
                var r = j.Renderers[(int)Part.SuperForearm]; var local = r.transform.InverseTransformPoint(b.TripoCore.position);
                var box = r.GetComponent<MeshFilter>().sharedMesh.bounds;
                Assert.That(box.Contains(local), Is.False, $"the forearm's box holds the open lens at tick {t}");
            }
            Assert.That(n, Is.GreaterThan(100));
        }

        [Test]
        public void Forearm_StaysWhereMeasured_AgainstTheShieldPlates_InABlock()
        {
            var e = Fresh(); var b = MakeBoss(e); var j = b.Body;
            BlockAt(e, 100); b.Pose(e, 12000);
            Assert.That(b.BlockSpread, Is.EqualTo(1f).Within(1e-3f));
            var shield = b.transform.Find("boss kit/juggernaut/body/torso/shield mount/block shield"); Assert.That(shield, Is.Not.Null);
            var fr = j.Renderers[(int)Part.SuperForearm]; float plates = j.Root.InverseTransformPoint(shield.position).z;
            float front = j.Root.InverseTransformPoint(fr.bounds.center + new Vector3(0, 0, fr.bounds.extents.z)).z, centre = j.Root.InverseTransformPoint(fr.bounds.center).z;
            // measured 2026-11-14 at ForearmStretch 1.10 (torso units, Root frame): plates mount 0.448, forearm centre 0.656, front 1.056. The H3 block lays the folded forearm across the
            // chest in front of the placeholder plates (the art thread replaces them); this pins that it does not creep further out, and stays within a forearm length of the mount.
            Assert.That(front, Is.LessThan(b.Body.BuiltParts == JuggernautBody.PartSet.R12 ? 1.34f : b.Body.BuiltParts == JuggernautBody.PartSet.R11 ? 1.20f : 1.15f), "the folded forearm's front stays where it was measured (r11: 1.158; r12 with its elbow out and stretch 1.4: 1.321, 2026-11-16)");
            Assert.That(centre - plates, Is.LessThan(0.3f), "and its centre stays within 0.3 torso units of the plate mount");
            var lens = b.TripoCore.position; var box = fr.GetComponent<MeshFilter>().sharedMesh.bounds;
            if (!G) Assert.That(box.Contains(fr.transform.InverseTransformPoint(lens)), Is.False, "nor over the lens");   // (the gorilla guard holds the forearm and its wall across the chest on purpose: the shield covers the core while it holds, GDD-D105)
        }

        // Round 2 must-fix 3: Recover to Hunt after a release or a shot-dead drone has no pop. The Recover's last 12 ticks blend the beat into the walk's stance, which Hunt
        // (full speed at once, no Cd to ramp from) then continues.
        [Test]
        public void RecoverToHunt_AfterAThrowOrABreak_JoinsWithoutAPop()
        {
            foreach (var kind in new[] { "throw", "break" })
            {
                var e = Fresh(); var b = MakeBoss(e); JuggernautPose.Pose last = default; bool have = false; float worstLean = 0f, worstLeg = 0f, worstArm = 0f; int hunt0 = kind == "throw" ? ThrowEnd + 24 : GrabTk + 34 + 48, from = kind == "throw" ? ThrowEnd + 10 : GrabTk + 34 + 30;   // the beats follow HlRoster.GrabTime and ThrowTell (were 114, 118 and 100 at 0.6 and 0.9 s)
                for (int k = from; k < hunt0 + 40; k++)
                {
                    if (kind == "throw") DroneBeats(e, k); else BreakBeats(e, k);
                    b.Pose(e, 13000 + k, JuggernautPose.Never, 0f, 0f, kind == "throw" && e.State == EState.Recover); var p = b.LastPose; InRange(p, kind + " " + k);
                    if (have)
                    {
                        worstLean = Mathf.Max(worstLean, Mathf.Abs(p.Lean - last.Lean)); worstArm = Mathf.Max(worstArm, (p.Shoulder - last.Shoulder).magnitude, Mathf.Abs(p.SmallArm.x - last.SmallArm.x));
                        worstLeg = Mathf.Max(worstLeg, Mathf.Abs(p.KneeL - last.KneeL), Mathf.Abs(p.KneeR - last.KneeR), Mathf.Abs(p.HipL - last.HipL), Mathf.Abs(p.HipR - last.HipR));
                    }
                    last = p; have = true;
                }
                Assert.That(worstLean, Is.LessThan(6f), kind + ": lean never snaps across Recover to Hunt (it was 35 degrees in one tick)");
                Assert.That(worstLeg, Is.LessThan(24f), kind + ": nor the legs (they hand over in the last 4 ticks only: a boss standing in Recover must not walk in place)"); Assert.That(worstArm, Is.LessThan(14f), kind + ": nor the arms");
                Assert.That(last.Walk, Is.EqualTo(1f).Within(1e-3f), kind + ": Hunt walks");
            }
        }

        // The recover-kind inference rests on sim constants; pin them so a retune is loud (an explicit sim flag would be cleaner).
        [Test]
        public void RecoverKinds_PinTheSimConstantsTheViewInfersFrom()
        {
            Assert.That(HlRoster.LobFlightMin, Is.GreaterThan(HlRoster.ThrowRecover), "a lob is still in flight through the release's whole Recover: that is how the view tells a release from a shot-dead drone");
            Assert.That(HlRoster.GripRecover, Is.GreaterThan(HlRoster.ThrowRecover));
            int minGap = Mathf.RoundToInt((HlRoster.BossRecover + HlRoster.GrabTime + HlRoster.ThrowTell) * JuggernautPose.Hz);   // charge Recover begins to a release's Recover begins, at the least
            foreach (int phase in new[] { 1, 2, 3 })
            {
                var e = Fresh(); e.Phase = phase; float cd = JuggernautPose.BossCooldownAt(e);
                Assert.That(cd, Is.LessThan(minGap / (float)JuggernautPose.Hz), "Cd has run out before the next throw's Recover, so its value never reads as a charge's");
                for (int t = 0; t <= Mathf.RoundToInt(HlRoster.GripRecover * JuggernautPose.Hz); t++)
                    for (float c = cd - minGap / (float)JuggernautPose.Hz; c > -12f; c -= 0.37f)
                    {
                        e.State = EState.Recover; e.T = HlRoster.GripRecover - t * Dt; e.Cd = c; e.Weak = 0f;
                        var k = JuggernautPose.ClocksOf(e, false);
                        Assert.That(k.Rise, Is.EqualTo(JuggernautPose.Never), $"phase {phase} T {e.T:0.00} Cd {c:0.00}: not read as a charge's Recover");
                    }
            }
        }

        // Every pose field is finite at every speed from 0 to 14 and in every state (no NaN or infinity from the IK).
        [Test]
        public void Pose_IsFinite_AtEverySpeedAndState()
        {
            var d = JuggernautPose.DimsFor(MakeBoss(Fresh()).Body.MetresPerUnit);
            static bool Ok(float f) => !float.IsNaN(f) && !float.IsInfinity(f);
            static bool V(Vector3 v) => Ok(v.x) && Ok(v.y) && Ok(v.z);
            foreach (var (st, t) in AllStates)
                for (float v = 0f; v <= 14.01f; v += 0.1f)
                    foreach (int tick in new[] { 0, 37, 1000 })
                        foreach (var arm in new[] { GrabArm.Small, GrabArm.Super })
                        {
                            JuggernautPose.Arm = arm;
                            var e = Fresh(); e.State = st; e.T = t; e.Vz = v; e.Grip = 5; e.Guard = st == EState.Block; e.Phase = tick == 37 ? 3 : 1; e.Weak = tick == 0 ? 2f : 0f;
                            foreach (bool rel in new[] { false, true })
                            {
                                var p = JuggernautPose.Compute(e, tick, d, JuggernautPose.Never, 20f, 30f, rel);
                                bool good = Ok(p.Lean) && Ok(p.Roll) && Ok(p.BodyLiftM) && Ok(p.RootDropU) && Ok(p.HipR) && Ok(p.KneeR) && Ok(p.HipL) && Ok(p.KneeL) && V(p.Shoulder) && V(p.Elbow) && V(p.SmallArm)
                                    && Ok(p.Pop) && Ok(p.Spread) && Ok(p.Cover) && Ok(p.Raise) && Ok(p.Impact) && Ok(p.Core) && Ok(p.CorePulse) && Ok(p.Tell) && Ok(p.RicochetPulse) && Ok(p.Walk) && Ok(p.Phase) && Ok(p.Gallop)
                                    && Ok(p.Grab) && Ok(p.Arch) && Ok(p.Release) && Ok(p.Break) && Ok(p.Sink);
                                Assert.That(good, Is.True, $"{st} v {v:0.0} tick {tick} {arm} released {rel}");
                            }
                        }
            JuggernautPose.Arm = GrabArm.Small;
        }

        // The enraged walk: phase 3 multiplies the walk by 1.25 (6.0 -> 7.5 m/s), which sits in the gallop band (weight 1 since GDD-D147 moved the band to 6.0..7.4): an enraged Juggernaut gallops even when it only walks. Intended:
        // the plan's phase-3 boss is faster and more formidable; the gait just reads it. Pinned so a retune of the band or the multiplier is a decision.
        [Test]
        public void EnragedWalk_IsNearlyAGallop_OnPurpose()
        {
            float v = JuggernautPose.WalkRef * HlRoster.BossEnrageSpeed; Assert.That(v, Is.EqualTo(7.5f).Within(0.02f));
            Assert.That(JuggernautPose.GallopWeight(v, false), Is.InRange(0.99f, 1f));
            var e = Fresh(); e.Phase = 3; e.Vz = v; var b = MakeBoss(e); float lo = 99f, hi = -99f;
            for (int t = 0; t < 300; t++) { e.Z += v / 60f; b.Pose(e, t); InRange(b.LastPose, "enraged " + t); lo = Mathf.Min(lo, b.LastPose.Walk); hi = Mathf.Max(hi, b.LastPose.Walk); }
            Assert.That(hi, Is.LessThanOrEqualTo(1.25f)); Assert.That(lo, Is.GreaterThan(0.5f), "it strides, in range");
        }

        // The reach: the yaw and elevation of the drone from the boss's shoulder, in its own heading.
        [Test]
        public void ReachAngles_ReadTheDroneInTheBossFrame()
        {
            var e = Boss(); e.X = 10; e.Z = 10; e.Y = 0; e.Head = 0f;   // facing +Z
            JuggernautPose.ReachAngles(e, 10, e.H * 0.7f + 8f, 18, out float yaw, out float pitch);
            Assert.That(yaw, Is.EqualTo(0f).Within(0.1f)); Assert.That(pitch, Is.EqualTo(45f).Within(0.1f), "8 m up and 8 m ahead");
            JuggernautPose.ReachAngles(e, 18, e.H * 0.7f, 10, out yaw, out pitch);
            Assert.That(yaw, Is.EqualTo(90f).Within(0.1f), "to its +X side"); Assert.That(pitch, Is.EqualTo(0f).Within(0.1f));
            e.Head = Mathf.PI * 0.5f;
            JuggernautPose.ReachAngles(e, 18, e.H * 0.7f, 10, out yaw, out _);
            Assert.That(yaw, Is.EqualTo(0f).Within(0.1f), "facing +X, the same drone is dead ahead");
        }

        // GDD-D105 hooks stay intact at the new speeds: a block over a gallop folds the plates and holds, and the gait yields to it.
        [Test]
        public void BlockHooks_StillWork_OverTheGallop()
        {
            var e = Fresh(); var b = MakeBoss(e); e.Vz = 7.4f;
            BlockAt(e, 40); e.Vz = 7.4f; b.Pose(e, 9000);
            Assert.That(b.BlockSpread, Is.EqualTo(1f).Within(1e-3f)); Assert.That(b.LastPose.Walk, Is.EqualTo(0f).Within(1e-3f), "the stride yields to the block");
            e.Weak = 1f; e.State = EState.Hunt; e.Guard = false; Assert.That(e.CoreOpen, Is.True);
        }

        // ---- the gorilla read (round 2 plan item 2; review 2026-11-16-gorilla-read-review.md POSE 1 to 7), BossView.GorillaGait on

        // The M1 and M2 GLBs mount in the scene frame as they are (no node yaw or scale), so the rig's measured points land on them.
        [Test]
        public void GorillaParts_AreInTheSceneFrame_AndTheSwitchRebuildsTheBody()
        {
            GorillaOnly();
            foreach (var name in new[] { JuggernautBody.TorsoHeadless, JuggernautBody.HeadGlb, JuggernautBody.ShinShort, JuggernautBody.TorsoHump })
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Hardlight/Art/Meshes/" + name + ".glb");
                Assert.That(prefab, Is.Not.Null, name);
                var glb = prefab.GetComponentInChildren<MeshFilter>(true).transform.localToWorldMatrix;
                foreach (var pt in new[] { new Vector3(0.5f, 0, 0), new Vector3(0, 0.5f, 0), new Vector3(0, 0, 0.5f) })
                    Assert.That((glb.MultiplyPoint3x4(pt) - pt).magnitude, Is.LessThan(0.003f), name + ": identity nodes");
            }
            {   // the r10 arm keeps Tripo's nodes: the code's yaw and scale must be the GLB's
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Hardlight/Art/Meshes/" + JuggernautBody.UpperArmR10 + ".glb");
                var glb = prefab.GetComponentInChildren<MeshFilter>(true).transform.localToWorldMatrix;
                var ours = Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0, 50.37f, 0), Vector3.one * 0.50024f);
                foreach (var pt in new[] { new Vector3(0.5f, 0, 0), new Vector3(0, 0.5f, 0), new Vector3(0, 0, 0.5f) }) Assert.That((glb.MultiplyPoint3x4(pt) - ours.MultiplyPoint3x4(pt)).magnitude, Is.LessThan(0.003f), "r10 arm nodes");
            }
            var e = Fresh(); var b = MakeBoss(e);
            Assert.That(b.Body.Count, Is.EqualTo(9)); Assert.That(b.Body.BuiltParts, Is.EqualTo(JuggernautBody.PartSet.R12), "r12 is imported: the gorilla gait wears it");
            Assert.That(JuggernautBody.ShinLen, Is.EqualTo(0.45f).Within(0.005f), "assembly_r11: the M1 shin at 1.0451, 0.45 torso units");
            Debug.Log($"GORILLA r12 height {b.Body.Height:0.000} torso units, {b.Body.MetresPerUnit:0.00} m per unit");
            BossView.GorillaGait = false;
            try
            {
                Assert.That(b.Body.Count, Is.EqualTo(8), "off: today's eight parts"); Assert.That(b.Body[Part.Head], Is.Null);
                Assert.That(b.Body.Height, Is.EqualTo(1.72f).Within(0.03f));
                var bb = b.Body.Renderers[0].bounds; foreach (var r in b.Body.Renderers) if (r != null) bb.Encapsulate(r.bounds);
                Assert.That(bb.size.y, Is.EqualTo(e.H).Within(0.15f * e.H), "and still the sim's height");
                b.Pose(e, 10); Assert.That(b.TripoCore, Is.Not.Null); Assert.That(b.TripoCore.parent, Is.EqualTo(b.Body[Part.Torso]), "the core rides the new torso");
            }
            finally { BossView.GorillaGait = true; }
            Assert.That(b.Body.Count, Is.EqualTo(9), "back on: rebuilt with the head");
        }

        // Strides 11 m at the walk (0.55 Hz, about 110 ticks), 14 m in the gallop, 18 m in the charge (0.77 Hz); the cadence is the walk's for the lope and the gallop, so the phase never jumps.
        [Test]
        public void Gorilla_StridesAndCadence()
        {
            GorillaOnly();
            var e = Fresh(); float H = e.H;
            Assert.That(JuggernautPose.StrideOf(H, 0f, false), Is.EqualTo(11f).Within(0.01f)); Assert.That(JuggernautPose.StrideOf(H, 1f, false), Is.EqualTo(14f).Within(0.01f)); Assert.That(JuggernautPose.StrideOf(H, 1f, true), Is.EqualTo(18f).Within(0.01f));
            Assert.That(JuggernautPose.Cadence(e, false), Is.EqualTo(JuggernautPose.WalkRef / 11f).Within(0.01f), "the walk: 0.55 Hz (6.0 m/s over 11 m; GDD-D147 kept the strides and raised the cadence from 0.50)");
            Assert.That(JuggernautPose.CycleTicks(e), Is.EqualTo(110f).Within(2f));
            Assert.That(JuggernautPose.Cadence(e, true), Is.EqualTo(JuggernautPose.ChargeRef / 18f).Within(0.01f), "the charge: 0.77 Hz");
            JuggernautPose.Gorilla = false;
            Assert.That(JuggernautPose.StrideOf(H, 0f, false), Is.EqualTo(7f).Within(0.01f), "off: today's 7 m"); Assert.That(JuggernautPose.Cadence(e, false), Is.EqualTo(JuggernautPose.WalkRef / 7f).Within(0.01f));
        }

        // The walk's fist is down 0.60 to 0.65 of the cycle (the plan's 0.62), measured on the posed rig: Plant ticks over all ticks at the walk's speed.
        [Test]
        public void Gorilla_WalkFistDownShare_Is60To65Percent()
        {
            GorillaOnly();
            int down = 0, n = 0;
            Walk(JuggernautPose.WalkRef, 1, (t, j, e, u, p) => { n++; if (p.Plant) down++; });
            float share = down / (float)n;
            Debug.Log("GORILLA " + $"walk fist-down share {share:0.000} over {n} ticks");
            Assert.That(share, Is.InRange(0.60f, 0.65f));
        }

        // Lateral sequence at the walk: left foot (0), right foot (0.5), the fist a quarter cycle after the right foot (0.75). Read from the tick each limb's plant starts on the posed rig.
        [Test]
        public void Gorilla_WalkIsALateralSequence_RightFootThenFistAQuarterLater()
        {
            GorillaOnly();
            float leftAt = -1f, rightAt = -1f, fistAt = -1f; bool lastPlant = false; float lastU = -1f;
            var sole = JuggernautBody.SoleScene;
            float prevYl = 99f, prevYr = 99f;
            Walk(JuggernautPose.WalkRef, 1, (t, j, e, u, p) =>
            {
                if (p.Plant && !lastPlant && fistAt < 0f && t > 200) fistAt = u;
                lastPlant = p.Plant;
                float ur = u - p.FootOff; ur -= Mathf.Floor(ur);
                if (lastU >= 0f && u < lastU && leftAt < 0f && t > 200) leftAt = u;
                if (lastU >= 0f && t > 200 && rightAt < 0f) { float pr = lastU - p.FootOff; pr -= Mathf.Floor(pr); if (ur < pr) rightAt = u; }
                lastU = u;
            });
            Debug.Log("GORILLA " + $"plant phases: left {leftAt:0.000} right {rightAt:0.000} fist {fistAt:0.000}");
            Assert.That(leftAt, Is.LessThan(0.02f), "the left foot plants at 0");
            Assert.That(rightAt, Is.EqualTo(0.5f).Within(0.02f), "the right foot half a cycle on");
            Assert.That(fistAt, Is.EqualTo(0.75f).Within(0.02f), "the fist a quarter cycle after the right foot (a lateral sequence, not a trot's diagonal pair)");
        }

        // The half-bound: the feet's offset blends from 0.5 at the walk to 0.06 at the gallop (at most 0.08), the charge too; the fist strikes before the feet (0.60 of the left foot's cycle).
        [Test]
        public void Gorilla_GallopIsAHalfBound_FeetAsAPair()
        {
            GorillaOnly();
            var d = JuggernautPose.DimsFor(MakeBoss(Fresh()).Body.MetresPerUnit);
            var e = Fresh(); e.Vz = JuggernautPose.WalkRef; var pw = JuggernautPose.Compute(e, 100, d);
            Assert.That(pw.FootOff, Is.EqualTo(0.5f).Within(1e-3f)); Assert.That(pw.FistAt, Is.EqualTo(0.75f).Within(1e-3f)); Assert.That(pw.FistShare, Is.EqualTo(0.62f).Within(1e-3f));
            foreach (var v in new[] { 7.4f, 8.4f })
            {
                e.Vz = v; var pg = JuggernautPose.Compute(e, 100, d);
                Assert.That(pg.FootOff, Is.LessThanOrEqualTo(0.08f), "the legs swing through as a pair at " + v); Assert.That(pg.FistAt, Is.EqualTo(0.60f).Within(0.01f)); Assert.That(pg.FistShare, Is.EqualTo(0.28f).Within(0.01f));
            }
            ChargeAt(e, 100); var pc = JuggernautPose.Compute(e, 100, d); Assert.That(pc.FootOff, Is.EqualTo(0.06f).Within(1e-3f), "the charge is the full bound");
            float last = 0.5f;
            for (float v = 5.0f; v <= 7.6f; v += 0.05f) { e.State = EState.Hunt; e.Vz = v; float o = JuggernautPose.Compute(e, 100, d).FootOff; Assert.That(o, Is.LessThanOrEqualTo(last + 1e-5f), "blends, never jumps back"); Assert.That(last - o, Is.LessThan(0.08f), "no step at " + v); last = o; }
        }

        // The gorilla walk always has a limb down: a foot (within 0.15 m of the floor) or the planted fist.
        [Test]
        public void Gorilla_WalkHasALimbDown91PercentOfTheTime()
        {
            GorillaOnly();
            int none = 0, n = 0; var sole = JuggernautBody.SoleScene;
            Walk(JuggernautPose.WalkRef, 1, (t, j, e, u, p) => { n++; float yl = j[Part.ShinL].Find("seat").TransformPoint(sole).y, yr = j[Part.ShinR].Find("seat").TransformPoint(sole).y; if (yl > 0.15f && yr > 0.15f && !p.Plant) none++; });
            Debug.Log($"GORILLA walk with no limb down: {none} of {n} ticks ({100f * none / n:0.0} %)");
            Assert.That(none / (float)n, Is.LessThan(0.09f), "at most a brief gap: the r12 legs cannot span an 11 m stride with a foot always down (measured 7 %, 2026-11-16)");
        }

        // Lean: walk 50, gallop 52 rocking +-9 (forward on the fist strike), charge 60 (the plan's numbers; past canon's 25, kr0's call).
        [TestCase(6.006f, false, 50f, 3f), TestCase(8.4f, false, 52f, 18f), TestCase(13.832f, true, 60f, 18f)]
        public void Gorilla_LeanAndRock(float speed, bool charge, float mean, float rockP2P)
        {
            GorillaOnly();
            float lo = 99f, hi = -99f, sum = 0f; int n = 0;
            Walk(speed, 1, (t, j, e, u, p) => { lo = Mathf.Min(lo, p.Lean); hi = Mathf.Max(hi, p.Lean); sum += p.Lean; n++; }, charge);
            Debug.Log("GORILLA " + $"{speed} m/s charge {charge}: lean mean {sum / n:0.0}, {lo:0.0} to {hi:0.0}");
            Assert.That(sum / n, Is.EqualTo(mean).Within(1.5f)); Assert.That(hi - lo, Is.EqualTo(rockP2P).Within(2.5f));
        }

        // The upper body comes in over 24 ticks: from a charge's Recover back into Hunt, and from the tell into the charge, the lean never moves more than 4 degrees a tick.
        [Test]
        public void Gorilla_LeanRampsOverTheModeChange_NoSnap()
        {
            GorillaOnly();
            var e = Fresh(); var b = MakeBoss(e); float last = float.NaN, worst = 0f; int reached = -1;
            for (int k = 0; k < 54 + 108 + RecT + 80; k++)
            {
                ChargeAt(e, k); b.Pose(e, 3000 + k); float l = b.LastPose.Lean;
                if (!float.IsNaN(last) && k > 54 - 30) worst = Mathf.Max(worst, Mathf.Abs(l - last));   // from the held tell on (it starts from a standstill here)
                if (e.State == EState.Hunt && reached < 0 && l > 0.9f * JuggernautPose.LeanWG) reached = k - (54 + 108 + RecT);
                last = l;
            }
            Debug.Log("GORILLA " + $"worst lean step {worst:0.00} deg/tick; Hunt reaches 90% of 50 after {reached} ticks");
            Assert.That(worst, Is.LessThan(6f), "kr0's 16-tick mode change: 50 degrees eased over 16 ticks is at most 4.7 a tick"); Assert.That(reached, Is.InRange(10, JuggernautPose.LeanIn + 4));
        }

        // The core window: at lean 50 the chest faces the floor, so while CoreOpen the body rears up to lean 20 or less (the plan's kr0 call, built behind the switch), and comes back down after.
        [Test]
        public void Gorilla_RearsUpWhileTheCoreIsOpen()
        {
            GorillaOnly();
            var e = Fresh(); e.Vz = JuggernautPose.WalkRef; var b = MakeBoss(e);
            for (int t = 0; t < 60; t++) { e.Z += e.Vz / 60f; b.Pose(e, t); }
            Assert.That(b.LastPose.Lean, Is.GreaterThan(40f), "walking: leaning");
            // a block that drops (dropBlock: Hunt with Weak = CoreTime): the window opens over the lens slide, the body comes up with it, walking on
            float worst = 0f, last = float.NaN, lowest = 99f;
            for (int k = 30 + 180; k < 30 + 180 + 100; k++)
            {
                BlockAt(e, k); e.Vz = JuggernautPose.WalkRef; e.Z += e.Vz / 60f; b.Pose(e, 60 + k); var p = b.LastPose;
                if (!float.IsNaN(last)) worst = Mathf.Max(worst, Mathf.Abs(p.Lean - last)); last = p.Lean;
                int since = k - 210;
                if (since > JuggernautPose.RearIn + 2 && e.CoreOpen && e.Weak * 60f > JuggernautPose.RearIn + 2) { Assert.That(p.Lean, Is.LessThanOrEqualTo(20f), "reared up, since the drop " + since); Assert.That(p.Rear, Is.GreaterThan(0.99f)); lowest = Mathf.Min(lowest, p.Lean); }
            }
            Debug.Log($"GORILLA rear-up: worst lean step {worst:0.0}, reared to {lowest:0.0}");
            Assert.That(worst, Is.LessThan(6f), "it comes up over the lens slide, not in a tick");
            BlockAt(e, 210 + JuggernautPose.RearIn + 5); b.Pose(e, 400);   // the rear-up is in
            var torsoUp = b.Body[Part.Torso].up; Assert.That(Vector3.Angle(torsoUp, Vector3.up), Is.LessThan(22f), "the torso itself stands up: the chest faces forward");
            // the slam's impact hold stays down: the rear-up waits for it
            var s = Fresh(); var c = MakeBoss(s); SlamAt(s, 78 + 10); c.Pose(s, 5000);
            Assert.That(c.LastPose.Impact, Is.EqualTo(1f).Within(1e-3f)); Assert.That(c.LastPose.Rear, Is.EqualTo(0f).Within(1e-3f), "not over the impact hold");
            JuggernautPose.Gorilla = false; c.Pose(e, 300); Assert.That(c.LastPose.Rear, Is.EqualTo(0f), "off: no rear-up");
        }

        // The head counter-pitches against the lean: on r11/r12 0.85 x lean capped at 50 (HeadCounter, HeadMax), on M1/M2 0.6 and 30; the face looks out level-ish, not at the floor.
        [Test]
        public void Gorilla_HeadKeepsTheGazeLevel_Clamped()
        {
            GorillaOnly();
            var e = Fresh(); e.Vz = JuggernautPose.WalkRef; var b = MakeBoss(e); float worstClamp = 0f;
            for (int t = 0; t < 300; t++)
            {
                e.Z += e.Vz / 60f; b.Pose(e, t); var p = b.LastPose;
                Assert.That(p.Head, Is.EqualTo(-Mathf.Clamp(JuggernautPose.HeadCounter * p.Lean, -JuggernautPose.HeadMax, JuggernautPose.HeadMax)).Within(1e-3f), "r11");
                worstClamp = Mathf.Max(worstClamp, Mathf.Abs(p.Head));
            }
            Assert.That(worstClamp, Is.LessThanOrEqualTo(JuggernautPose.HeadMax)); Assert.That(worstClamp, Is.LessThan(JuggernautPose.HeadMax), "at the walk the head is under its cap, so the rock moves it");
            float headPitch = Vector3.SignedAngle(Vector3.up, b.Body[Part.Head].up, Vector3.right), torsoPitch = Vector3.SignedAngle(Vector3.up, b.Body[Part.Torso].up, Vector3.right);
            Debug.Log("GORILLA " + $"torso pitch {torsoPitch:0.0}, head pitch {headPitch:0.0}");
            Assert.That(headPitch, Is.LessThan(torsoPitch - 25f), "the head pitches back against the trunk");
        }

        // The gallop heaves: the hips rise through the flight (the whole rig, soles off the floor) plus the torso bob: about 1.2 m peak to peak at the shoulder line.
        [Test]
        public void Gorilla_GallopHeaves_About1Point2Metres()
        {
            GorillaOnly();
            float lo = 99f, hi = -99f;
            Walk(8.4f, 1, (t, j, e, u, p) => { float y = j[Part.Torso].position.y; lo = Mathf.Min(lo, y); hi = Mathf.Max(hi, y); });
            Debug.Log("GORILLA " + $"gallop torso heave {hi - lo:0.00} m");
            Assert.That(hi - lo, Is.InRange(1.0f, 1.8f));
        }

        // The fist's solve: the forward kinematics agrees with the built rig (so the IK and the mesh cannot disagree), and the solved fist lands on the floor.
        [Test]
        public void Gorilla_FistKinematicsMatchTheRig()
        {
            GorillaOnly();
            var e = Fresh(); e.Vz = JuggernautPose.WalkRef; var b = MakeBoss(e); var j = b.Body; float worst = 0f;
            for (int t = 0; t < 240; t += 7)
            {
                e.Z += 7f * e.Vz / 60f; b.Pose(e, t); var p = b.LastPose;
                var f = JuggernautPose.FistRoot(p.Lean, p.Roll, p.BodyLiftM / j.MetresPerUnit, JuggernautPose.PopOutU * p.Pop, p.Shoulder.x, p.Elbow.x, out _);
                var world = j.Root.TransformPoint(f);
                worst = Mathf.Max(worst, (world - j.Fist()).magnitude);
            }
            Assert.That(worst, Is.LessThan(0.02f * e.H), $"FK off the rig by {worst:0.00} m");
        }

        // Today's gait is untouched behind the switch: off, the walk leans 35 and the fist plants with the left foot for 0.3 of the cycle.
        [Test]
        public void GorillaOff_IsTodaysGait()
        {
            if (G) Assert.Ignore("runs in the off fixture");
            JuggernautPose.Gorilla = false;
            int down = 0, n = 0; float sum = 0f;
            Walk(JuggernautPose.WalkRef, 1, (t, j, e, u, p) => { n++; sum += p.Lean; if (p.Plant) down++; Assert.That(p.FistAt, Is.EqualTo(0f)); Assert.That(p.FootOff, Is.EqualTo(0.5f)); Assert.That(p.Head, Is.EqualTo(0f)); });
            Assert.That(down / (float)n, Is.EqualTo(0.30f).Within(0.03f)); Assert.That(sum / n, Is.EqualTo(35f).Within(1.5f));
        }

        // A one-line report of the budgets at the new strides (read in the test log; the asserts are the tests above).
        // ---- review round 1 (2026-11-16)

        // Must-fix 1: with the switch off the boss poses tick for tick as main's JuggernautPose did before the gorilla read (a frozen copy, JuggernautPoseMain), over the walk,
        // the gallop, the cap, the charge, a whole scripted raid (landing, block, slam, charge, stagger, roar, gallop) and the drone beats.
        [Test]
        public void GorillaOff_IsMainsPoseTickForTick()
        {
            if (G) Assert.Ignore("runs in the off fixture");
            float mpu = MakeBoss(Fresh()).Body.MetresPerUnit;
            var d = JuggernautPose.DimsFor(mpu); var dm = JuggernautPoseMain.DimsFor(mpu);
            Assert.That(d.ThighLen, Is.EqualTo(dm.ThighLen)); Assert.That(d.ShinLen, Is.EqualTo(dm.ShinLen)); Assert.That(d.Reach, Is.EqualTo(dm.Reach));
            int n = 0; float worst = 0f; string where = "";
            void Same(Enemy e, int t, string what, bool rel = false, float cd = 0f, int ricAge = int.MinValue / 2)
            {
                int never = JuggernautPose.Never; Assert.That(never, Is.EqualTo(JuggernautPoseMain.Never));
                var a = JuggernautPose.Compute(e, t, d, ricAge, 10f, 12f, rel, cd); var b = JuggernautPoseMain.Compute(e, t, dm, ricAge, 10f, 12f, rel, cd);
                float[] x = { a.Lean, a.Roll, a.BodyLiftM, a.RootDropU, a.HipL, a.HipR, a.KneeL, a.KneeR, a.Shoulder.x, a.Shoulder.y, a.Shoulder.z, a.Elbow.x, a.Elbow.y, a.Elbow.z, a.SmallArm.x, a.SmallArm.y, a.SmallArm.z, a.Pop, a.Sink, a.Walk, a.Phase, a.Core, a.CorePulse, a.Spread, a.Cover, a.Raise, a.Impact, a.Tell, a.Grab, a.Arch, a.Release, a.Break, a.Gallop, a.RicochetPulse };
                float[] y = { b.Lean, b.Roll, b.BodyLiftM, b.RootDropU, b.HipL, b.HipR, b.KneeL, b.KneeR, b.Shoulder.x, b.Shoulder.y, b.Shoulder.z, b.Elbow.x, b.Elbow.y, b.Elbow.z, b.SmallArm.x, b.SmallArm.y, b.SmallArm.z, b.Pop, b.Sink, b.Walk, b.Phase, b.Core, b.CorePulse, b.Spread, b.Cover, b.Raise, b.Impact, b.Tell, b.Grab, b.Arch, b.Release, b.Break, b.Gallop, b.RicochetPulse };
                for (int i = 0; i < x.Length; i++) { float dd = Mathf.Abs(x[i] - y[i]); if (dd > worst) { worst = dd; where = $"{what} tick {t} field {i}: {x[i]} vs {y[i]}"; } }
                Assert.That(a.Plant, Is.EqualTo(b.Plant), what + " plant, tick " + t); Assert.That(a.Held, Is.EqualTo(b.Held), what + " held, tick " + t); n++;
            }
            foreach (var (v, charge) in new[] { (JuggernautPose.WalkRef, false), (7.4f, false), (8.4f, false), (JuggernautPose.WalkRef * HlRoster.BossEnrageSpeed, false), (JuggernautPose.ChargeRef, true) })
            {
                var e = Fresh(); e.Vz = v; if (v > 6.8f && v < 6.9f) e.Phase = 3;
                for (int t = 0; t < 600; t++) { if (charge) { e.State = EState.Charge; e.T = HlRoster.BossCharge - (t % 108) * Dt; } Same(e, t, $"{v} m/s"); }
            }
            var s = Fresh(); for (int t = 0; t < ScriptEnd; t++) { Script(s, t); Same(s, t, "raid " + s.State); }
            var g = Fresh(); for (int k = 0; k < 260; k++) { DroneBeats(g, k); Same(g, 6000 + k, "drone " + g.State, g.Thrown, 7f); }   // Release (Thrown), Held, Arch, Grab
            var br = Fresh(); for (int k = 0; k < 200; k++) { BreakBeats(br, k); Same(br, 7000 + k, "break " + br.State); }                  // Break, Held
            // a ricochet block with a bolt age (RicochetPulse), the core window (CorePulse, Cover), the slam (Raise, Impact), a Perfect's stagger, a Blackout, a drop from the sky, a Jump
            var ri = Fresh(); ri.Ricochet = true; for (int k = 30; k < 30 + 200; k++) { BlockAt(ri, k); ri.Ricochet = true; Same(ri, 8000 + k, "ricochet " + ri.State, false, 0f, (k - 30) % 12); }
            var cw = Fresh(); for (int k = 30 + 180; k < 30 + 180 + 130; k++) { BlockAt(cw, k); cw.Weak = Mathf.Max(0f, HlRoster.CoreTime - (k - 210) * Dt); Same(cw, 8500 + k, "core window"); }
            var sl = Fresh(); for (int k = 0; k < 78 + 130; k++) { SlamAt(sl, k); Same(sl, 9000 + k, "slam " + sl.State); }
            var bl = Fresh(); bl.Vz = JuggernautPose.WalkRef; for (int k = 0; k < 90; k++) { bl.Stag = Mathf.Max(0f, HlTune.StaggerTime - k * Dt); Same(bl, 9500 + k, "stagger"); }
            var off = Fresh(); off.Vz = JuggernautPose.WalkRef; for (int k = 0; k < 220; k++) { off.Off = Mathf.Max(0f, 3f - k * Dt); Same(off, 9800 + k, "blackout"); }
            var dr = Fresh(); dr.Vz = JuggernautPose.WalkRef; for (int k = 0; k < 120; k++) { LandAt(dr, k - 60); dr.Vz = k >= 60 ? JuggernautPose.WalkRef : 0f; Same(dr, 10000 + k, "dropping and landing"); }
            var jp = Fresh(); jp.Vz = JuggernautPose.WalkRef; jp.State = EState.Jump; for (int k = 0; k < 90; k++) { jp.T = 1.2f - k * Dt; Same(jp, 10200 + k, "jump"); }
            Debug.Log($"GORILLA off vs main: {n} poses, worst field difference {worst:g3} ({where})");
            Assert.That(worst, Is.LessThan(1e-4f), where);
        }

        // Must-fix 3: a build without the M1/M2 GLBs (no Rebuild Mesh Refs) wears today's parts, never the walker primitives.
        [Test]
        public void GorillaParts_Missing_FallBackToTodaysParts()
        {
            GorillaOnly();
            JuggernautBody.HideGorillaPartsForTests = true;
            var b = MakeBoss(Fresh());
            Assert.That(b.TripoShowing, Is.True, "the Tripo body, not the primitives");
            Assert.That(b.Body.Count, Is.EqualTo(8)); Assert.That(b.Body.BuiltGorilla, Is.False); Assert.That(b.Body[Part.Head], Is.Null);
            Assert.That(b.Body.Renderers[(int)Part.Torso].GetComponent<MeshFilter>().sharedMesh, Is.EqualTo(TripoKit.Get(TripoPart.JugTorso).Mesh), "today's torso");
            Assert.That(JuggernautBody.Stretch, Is.EqualTo(JuggernautBody.ForearmStretch), "and today's forearm");
            var e = Fresh(); e.Vz = JuggernautPose.WalkRef; for (int t = 0; t < 200; t++) { e.Z += e.Vz / 60f; b.Pose(e, t); InRange(b.LastPose, "fallback " + t); }
            JuggernautBody.HideGorillaPartsForTests = false; b.Pose(e, 201);
            Assert.That(b.Body.Count, Is.EqualTo(9), "the parts come back on the next pose");
        }

        // The guard's wall stays under the eyes (the 22 m and 40 m front captures, `r4-shield-headline-*.jpg`): the highest plate point is below the head's centre, and the wall is centred on the
        // chest core to within half its width.
        [Test]
        public void ShieldWall_StaysBelowTheHead_AndCoversTheCore()
        {
            GorillaOnly();
            var e = Fresh(); var b = MakeBoss(e); BlockAt(e, 100); b.Pose(e, 1100);
            float g = b.transform.position.y, top = -99f, minLat = 99f, maxLat = -99f; b.CoreWorld(out var core); var head = b.Body[Part.Head].position;
            var right = Vector3.Cross(Vector3.up, b.Body.Root.forward);
            for (int i = 0; i < 5; i++)
            {
                foreach (var r in b.ShieldPlate(i).GetComponentsInChildren<MeshRenderer>()) top = Mathf.Max(top, r.bounds.max.y);
                float lat = Vector3.Dot(b.ShieldPlate(i).position - core, right); minLat = Mathf.Min(minLat, lat); maxLat = Mathf.Max(maxLat, lat);
            }
            Debug.Log($"GORILLA wall top {(top - g) / e.H:0.00} H, head {(head.y - g) / e.H:0.00} H, core {(core.y - g) / e.H:0.00} H, lateral {minLat:0.0}..{maxLat:0.0} m");
            Assert.That(top, Is.LessThan(head.y), "the wall stays under the head's centre (the eyes sit above it)");
            Assert.That(core.y, Is.GreaterThan(g + 0.4f * e.H), "(sanity: the core is chest high)"); Assert.That(minLat, Is.LessThan(0.5f)); Assert.That(maxLat, Is.GreaterThan(-0.5f), "the wall spans the core's line");
        }

        // Without the r12 GLBs the gorilla gait wears r11.
        [Test]
        public void R12Missing_FallsBackToR11()
        {
            GorillaOnly();
            JuggernautBody.HideR12ForTests = true;
            try { var b = MakeBoss(Fresh()); Assert.That(b.Body.BuiltParts, Is.EqualTo(JuggernautBody.PartSet.R11)); Assert.That(b.Body.Count, Is.EqualTo(9)); }
            finally { JuggernautBody.HideR12ForTests = false; }
        }

        // Without the r11 GLBs the gorilla gait wears M1/M2 (the headless r9 torso and the head), still 9 parts.
        [Test]
        public void R11Missing_FallsBackToM1M2()
        {
            GorillaOnly();
            JuggernautBody.HideR11ForTests = true;
            try
            {
                var b = MakeBoss(Fresh());
                Assert.That(b.Body.BuiltParts, Is.EqualTo(JuggernautBody.PartSet.M1M2)); Assert.That(b.Body.Count, Is.EqualTo(9)); Assert.That(b.TripoShowing, Is.True);
                Assert.That(JuggernautBody.HipCentre.y, Is.EqualTo(-0.438f).Within(1e-4f));
            }
            finally { JuggernautBody.HideR11ForTests = false; }
        }

        // Must-fix 2: writing the switch directly (not through BossView.GorillaGait) never leaves a body of the other part set: the next pose rebuilds it.
        [Test]
        public void DirectWriteOfTheSwitch_RebuildsOnTheNextPose()
        {
            GorillaOnly();
            var e = Fresh(); var b = MakeBoss(e); Assert.That(b.Body.Count, Is.EqualTo(9));
            JuggernautPose.Gorilla = false; b.Pose(e, 1); Assert.That(b.Body.Count, Is.EqualTo(8)); Assert.That(b.Body.BuiltGorilla, Is.False);
            JuggernautPose.Gorilla = true; b.Animate(Dt, 0f); Assert.That(b.Body.Count, Is.EqualTo(9), "Animate checks too");
        }

        // Should-fix 5: the rear-up never jumps: across a slam's impact into its Recover (the core opens with the impact and the rear-up waits for the hold), into Hunt, and across a
        // block's drop (the plates retract as the core opens): every tick, lean under 3 degrees, either arm under 6.
        [Test]
        public void RearUp_IsContinuous_AcrossTheSlamAndTheBlockDrop()
        {
            var e = Fresh(); var b = MakeBoss(e); JuggernautPose.Pose last = default; bool have = false; float wl = 0f, wa = 0f, ws = 0f, rearMax = 0f;
            void Step(string at)
            {
                var p = b.LastPose; rearMax = Mathf.Max(rearMax, p.Rear);
                if (have) { wl = Mathf.Max(wl, Mathf.Abs(p.Lean - last.Lean)); wa = Mathf.Max(wa, (p.Shoulder - last.Shoulder).magnitude); ws = Mathf.Max(ws, (p.SmallArm - last.SmallArm).magnitude); }
                InRange(p, at); last = p; have = true;
            }
            for (int k = 74; k < 78 + 120 + 60; k++) { SlamAt(e, k); b.Pose(e, 1000 + k); if (k > 80) Step("slam " + k); }   // from the impact (the drop's own 4-tick snap is the slam's beat)
            Debug.Log($"GORILLA rear across the slam: lean {wl:0.0}, super arm {wa:0.0}, small arm {ws:0.0} deg/tick, rear {rearMax:0.00}");
            Assert.That(wl, Is.LessThan(3f)); Assert.That(wa, Is.LessThan(6f)); Assert.That(ws, Is.LessThan(6f));
            if (G) Assert.That(rearMax, Is.GreaterThan(0.9f), "the slam's open core does rear it up"); else Assert.That(rearMax, Is.EqualTo(0f));
            var f = Fresh(); var c = MakeBoss(f); b = c; have = false; wl = wa = ws = 0f;
            for (int k = 200; k < 30 + 180 + 120; k++) { BlockAt(f, k); f.Vz = JuggernautPose.WalkRef; f.Z += f.Vz / 60f; c.Pose(f, 2000 + k); Step("block " + k); }
            Debug.Log($"GORILLA rear across the block drop: lean {wl:0.0}, super arm {wa:0.0}, small arm {ws:0.0} deg/tick");
            Assert.That(wl, Is.LessThan(4f)); Assert.That(wa, Is.LessThan(8.5f), "(6.8 on r11, 7.9 on r12: main's own fold-away of the blocking arm over the plates' 12 ticks)"); Assert.That(ws, Is.LessThan(7f), "(6.6 on r12)");
        }

        // Should-fix 6: a stagger into a block, a landing into the first stride: the lean never snaps (no fade from a stride that was not there).
        [Test]
        public void Lean_NeverSnaps_FromAStaggerIntoABlock_OrALandingIntoHunt()
        {
            GorillaOnly();   // today's gait snaps its 35 degree lean into any block, as main does (GorillaOff_IsMainsPoseTickForTick keeps it so)
            var e = Fresh(); var b = MakeBoss(e); float worst = 0f, last = float.NaN;
            for (int t = 0; t < 60; t++) { e.State = EState.Hunt; e.Vz = JuggernautPose.WalkRef; e.Z += e.Vz / 60f; b.Pose(e, t); }
            last = b.LastPose.Lean;
            // a Perfect cancels the block's tell into a stagger that runs out while the boss still blocks, then a new block starts
            for (int k = 0; k < 80; k++) { BlockAt(e, k); e.Stag = Mathf.Max(0f, HlTune.StaggerTime - k * Dt); /* the sim counts Stag down to 0 */ b.Pose(e, 60 + k); worst = Mathf.Max(worst, Mathf.Abs(b.LastPose.Lean - last)); last = b.LastPose.Lean; }
            Debug.Log($"GORILLA stagger into a block: worst lean step {worst:0.0}");
            Assert.That(worst, Is.LessThan(4.8f), "stagger into a block: the lean goes 50 to -25 over 28 ticks, no snap (at most about 4 a tick; it was 10 with a 6 tick rock back)");
            var f = Fresh(); var c = MakeBoss(f); worst = 0f; last = float.NaN;
            for (int t = -20; t < 120; t++) { LandAt(f, t); f.Vz = t >= 0 ? JuggernautPose.WalkRef : 0f; f.Z += f.Vz / 60f; c.Pose(f, 500 + t); if (!float.IsNaN(last) && t > 0) worst = Mathf.Max(worst, Mathf.Abs(c.LastPose.Lean - last)); last = c.LastPose.Lean; }
            Debug.Log($"GORILLA landing into Hunt: worst lean step {worst:0.0} (after the touchdown tick: the landing's 20 degree pitch on touchdown is main's landing beat)");
            Assert.That(worst, Is.LessThan(4f), "landing into the first stride");
        }

        // Should-fix 7a: SolveFist lands the knuckle where it is asked to, over a sweep of lean, roll and floor points the arm can reach.
        [Test]
        public void SolveFist_ResidualIsTiny_EverywhereTheArmReaches()
        {
            GorillaOnly();
            // targets the arm can surely reach: forward kinematics of a grid of shoulder and elbow angles; the solve starts from its own guess and must land on each
            int n = 0; float worst = 0f;
            for (float lean = 30f; lean <= 65f; lean += 5f)
                for (float roll = -6f; roll <= 6f; roll += 6f)
                    for (float sx0 = -lean - 40f; sx0 <= -lean + 30f; sx0 += 5f)
                        for (float el0 = 0f; el0 <= 50f; el0 += 5f)
                        {
                            var t = JuggernautPose.FistRoot(lean, roll, 0f, JuggernautPose.PopOutU, sx0, el0, out var sh);
                            float dy = t.y - sh.y, dz = t.z - sh.z;
                            if (dy > -0.6f || Mathf.Sqrt(dy * dy + dz * dz) > 0.96f * JuggernautPose.ReachOfTheArm) continue;   // the planting band: below the shoulder, inside the solve's reach clamp
                            JuggernautPose.SolveFist(lean, roll, 0f, JuggernautPose.PopOutU, t.y, t.z, out float sx, out float el);
                            var f = JuggernautPose.FistRoot(lean, roll, 0f, JuggernautPose.PopOutU, sx, el, out _);
                            worst = Mathf.Max(worst, Mathf.Abs(f.y - t.y), Mathf.Abs(f.z - t.z)); n++;
                        }
            Debug.Log($"GORILLA SolveFist: {n} reachable targets, worst residual {worst:g3} torso units");
            Assert.That(worst, Is.LessThan(0.002f), "within 2 cm");
        }

        // Should-fix 7b: as the floor point walks out past the arm's reach (the elbow at its clamp), the solved arm moves smoothly, never jumps.
        [Test]
        public void SolveFist_IsContinuous_IntoAndPastTheClamp()
        {
            GorillaOnly();
            float lean = 50f; JuggernautPose.FistRoot(lean, 0f, 0f, JuggernautPose.PopOutU, -lean, 0f, out var sh);
            float lastS = float.NaN, lastE = 0f, worstS = 0f, worstE = 0f;
            for (float dz = -1.2f; dz <= 1.2f; dz += 0.004f)
            {
                JuggernautPose.SolveFist(lean, 0f, 0f, JuggernautPose.PopOutU, sh.y - 0.9f, sh.z + dz, out float sx, out float el);
                Assert.That(float.IsNaN(sx) || float.IsNaN(el), Is.False);
                if (!float.IsNaN(lastS)) { worstS = Mathf.Max(worstS, Mathf.Abs(sx - lastS)); worstE = Mathf.Max(worstE, Mathf.Abs(el - lastE)); }
                lastS = sx; lastE = el;
            }
            Debug.Log($"GORILLA SolveFist sweep: worst shoulder step {worstS:0.00}, elbow step {worstE:0.00} deg per 4 cm");
            Assert.That(worstS, Is.LessThan(3f)); Assert.That(worstE, Is.LessThan(3f));
        }

        // Should-fix 7c: through every walk and gallop plant the knuckle is within 0.1 m of the floor (the walk's plant ends hovered 0.52 m in r1).
        [TestCase(3.003f, 1, false), TestCase(6.006f, 1, false), TestCase(7.4f, 1, false), TestCase(8.4f, 3, false), TestCase(13.832f, 1, true)]
        public void Gorilla_PlantedFist_IsOnTheFloor(float speed, int phase, bool charge)
        {
            GorillaOnly();
            float hi = -9f, lo = 9f; int n = 0;
            Walk(speed, phase, (t, j, e, u, p) => { if (!p.Plant) return; float y = j.Fist().y; hi = Mathf.Max(hi, y); lo = Mathf.Min(lo, y); n++; }, charge);
            Debug.Log($"GORILLA planted fist at {speed} m/s: {lo:0.00} to {hi:0.00} m");
            Assert.That(n, Is.GreaterThan(30)); Assert.That(hi, Is.LessThan(0.1f), "hovers"); Assert.That(lo, Is.GreaterThan(-0.1f), "buried");
        }

        // Should-fix 8: the Hunt window never falls under a tick, in any phase, at any cooldown the sim leaves, at levels 1, 3 and 5.
        [Test]
        public void HuntWindow_IsAtLeastATick_InEveryPhase()
        {
            var d = JuggernautPose.DimsFor(MakeBoss(Fresh()).Body.MetresPerUnit);
            foreach (int phase in new[] { 1, 2, 3 })
                foreach (int level in new[] { 1, 3, 5 })
                    for (float cd = -1f; cd <= 3f; cd += 1f / 60f)
                    {
                        var e = Fresh(); e.Phase = phase; e.Cd = cd; e.Vz = JuggernautPose.WalkRef; e.ThrowCd = 1f;
                        var p = JuggernautPose.Compute(e, 100, d, JuggernautPose.Never, 0f, 0f, false, JuggernautPose.ThrowCooldownFull(e, level));
                        Assert.That(float.IsNaN(p.Lean) || float.IsNaN(p.Walk) || float.IsNaN(p.HipL), Is.False, $"phase {phase} level {level} Cd {cd:0.00}");
                        var c = JuggernautPose.ClocksOf(e); if (c.HuntIn != JuggernautPose.Never) Assert.That(c.HuntIn, Is.GreaterThanOrEqualTo(0));
                    }
        }

        // ---- kr0's mark (Review Desk ASSET-048, 2026-11-16): RUN on all fours when it moves, STAND when it idles or attacks; a cooler shield deploy

        // STAND in idle, block, slam, roar, grab, throw and the core window; RUN when it moves. Run is the pose's own blend, from the sim snapshot and tick only.
        [Test]
        public void Modes_StandInEachStandingState_RunWhenMoving()
        {
            GorillaOnly();
            var d = JuggernautPose.DimsFor(MakeBoss(Fresh()).Body.MetresPerUnit);
            JuggernautPose.Pose P(Enemy x, int t) => JuggernautPose.Compute(x, t, d);
            var e = Fresh(); e.Vz = JuggernautPose.WalkRef; Assert.That(P(e, 300).Run, Is.GreaterThan(0.95f), "walking: runs on all fours");
            e.Vz = 8.4f; Assert.That(P(e, 300).Run, Is.GreaterThan(0.95f), "galloping");
            ChargeAt(e, 54 + 40); Assert.That(P(e, 300).Run, Is.GreaterThan(0.95f), "charging");
            e = Fresh(); e.Vz = 0f; Assert.That(P(e, 300).Run, Is.LessThan(0.05f), "idle: stands");
            e = Fresh(); BlockAt(e, 60); Assert.That(P(e, 300).Run, Is.LessThan(0.05f), "block (guard)");
            e = Fresh(); SlamAt(e, 40); Assert.That(P(e, 300).Run, Is.LessThan(0.05f), "slam");
            e = Fresh(); e.State = EState.Roar; e.T = HlRoster.BossRoar - 30 * Dt; Assert.That(P(e, 300).Run, Is.LessThan(0.05f), "roar");
            e = Fresh(); DroneBeats(e, 30); Assert.That(P(e, 300).Run, Is.LessThan(0.05f), "grab");
            e = Fresh(); DroneBeats(e, 60); Assert.That(P(e, 300).Run, Is.LessThan(0.05f), "throw");
            e = Fresh(); e.Vz = JuggernautPose.WalkRef; BlockAt(e, 30 + 180 + 40); e.Vz = JuggernautPose.WalkRef; Assert.That(P(e, 300).Run, Is.LessThan(0.05f), "core window: reared up, walking on");
        }

        // The sim's deceleration of a boss that has reached its goal (RaidBoss: `b.Vx *= .8f`, a literal there): read from a real boss run to a mech standing on it, never typed here.
        static float simDecel = -1f;
        static float SimDecel()
        {
            if (simDecel > 0f) return simDecel;
            var r = new Raid(HlTune.Seed, 1, false, HlTune.Seed, HlTune.MechSpeed, new[] { Metr0niks.Core.Loadout.Starter() }, 3);
            r.Dev.God = true; var m = r.Mechs[0]; r.Queue.Clear(); r.ClearEnemies(); r.Orbs.Clear();
            var b = r.SpawnAt(EnemyKind.Boss, false, (float)System.Math.Round(m.X), (float)System.Math.Round(m.Z));
            b.Dropping = false; b.Y = r.FloorAt(b.X, b.Z, b.R, m.Y + 1.5f); b.Vy = 0; b.Phase = 1; b.Cd = 999; b.Aux = 999; b.Swarm = 999; b.BlockCd = 999; b.ThrowCd = 999; b.Hp = b.MaxHp = 100000f;
            b.Vx = 0f; b.Vz = 6f; float sum = 0f; int n = 0, grew = 0;
            for (int i = 0; i < 8; i++)
            {
                var f = new PilotInput[1]; f[0] = PilotInput.Make(0, 0, m.X, m.Y + HlTune.EyeHeight, m.Z + 40, 0);
                m.X = b.X; m.Z = b.Z; float before = Mathf.Sqrt(b.Vx * b.Vx + b.Vz * b.Vz); r.Step(f); float after = Mathf.Sqrt(b.Vx * b.Vx + b.Vz * b.Vz);
                if (i > 0 && before > 0.05f) { sum += after / before; n++; if (after > before) grew++; }
            }
            Debug.Log($"GORILLA sim deceleration: {n} ticks, mean ratio {(n > 0 ? sum / n : 0f):0.0000}");
            Assert.That(n, Is.GreaterThan(3), "the real boss decelerated at its goal (State " + b.State + ")"); Assert.That(grew, Is.EqualTo(0));
            return simDecel = sum / n;
        }

        [Test]
        public void SimDeceleration_IsWhatTheViewAssumes()
        {
            Assert.That(SimDecel(), Is.EqualTo(0.8f).Within(1e-3f), "RaidBoss's `*= .8` per tick: the stop in Modes_TransitionsTakeAbout16Ticks follows it");
        }

        // Rising onto the legs and dropping back to the knuckles take LeanIn (16) ticks, keyed on sim state, and never jump: walk into block, slam, roar and grab; a walk that
        // comes to a stop (the sim eases a boss's speed by 0.8 a tick at its goal); and a block drop back into the run.
        [Test]
        public void Modes_TransitionsTakeAbout16Ticks_AndNeverJump()
        {
            GorillaOnly();
            var d = JuggernautPose.DimsFor(MakeBoss(Fresh()).Body.MetresPerUnit);
            foreach (var kind in new[] { "block", "slam", "roar", "grab", "stop", "drop" })
            {
                var e = Fresh(); e.Vz = JuggernautPose.WalkRef; float lastLean = float.NaN, lastRun = float.NaN, worstLean = 0f, worstRun = 0f; int reached = -1; Vector3 lastSh = default; float worstSh = 0f;
                for (int k = -30; k < 80; k++)
                {
                    if (k < 0) { e.State = EState.Hunt; e.Vz = JuggernautPose.WalkRef; }
                    else if (kind == "block") BlockAt(e, k);
                    else if (kind == "slam") SlamAt(e, k);
                    else if (kind == "roar") { e.State = EState.Roar; e.T = HlRoster.BossRoar - k * Dt; }
                    else if (kind == "grab") DroneBeats(e, k);
                    else if (kind == "stop") { e.State = EState.Hunt; e.Vz *= SimDecel(); }
                    else { BlockAt(e, 30 + 180 + k); e.Vz = JuggernautPose.WalkRef; e.Weak = 0f; }   // dropped, core shut: back to the run
                    var p = JuggernautPose.Compute(e, 400 + k, d);
                    if (!float.IsNaN(lastLean) && !(kind == "slam" && k >= 74)) { worstLean = Mathf.Max(worstLean, Mathf.Abs(p.Lean - lastLean)); worstRun = Mathf.Max(worstRun, Mathf.Abs(p.Run - lastRun)); worstSh = Mathf.Max(worstSh, (p.Shoulder - lastSh).magnitude); }
                    bool done = kind == "drop" ? p.Run > 0.95f : p.Run < 0.05f;
                    if (k >= 0 && reached < 0 && done) reached = k;
                    lastLean = p.Lean; lastRun = p.Run; lastSh = p.Shoulder;
                }
                Debug.Log($"GORILLA mode {kind}: reached in {reached} ticks, worst lean {worstLean:0.0}, run {worstRun:0.00}, shoulder {worstSh:0.0} per tick");
                Assert.That(reached, Is.InRange(0, kind == "stop" ? 32 : 24), kind + ": the mode changes within about 16 ticks (a stop: as fast as the sim's own 0.8 a tick deceleration lets it)");
                Assert.That(worstLean, Is.LessThan(kind == "stop" || kind == "drop" ? 6f : 9f), kind + " lean (the slam's rear-back, the block's lean and the roar's are their own beats on top of the 16-tick mode change)");
                Assert.That(worstRun, Is.LessThan(0.15f), kind + " run blend");
            }
        }

        // The shield deploy's three beats across the 0.5 s tell: the plates slide out along the forearm (0 to 9), swing up into the wall from the centre outwards (9 to 22), snap past
        // the wall (22 to 28) and hold through the guard; on the drop the outer plates swing down first, then all slide home. Real plates (rig.json "shield") when imported.
        [Test]
        public void Shield_DeploysInThreeBeats_SnapsHolds_AndRetracts()
        {
            GorillaOnly();
            var e = Fresh(); var b = MakeBoss(e);
            Assert.That(b.RealShield, Is.True, "the ASSET-048 shield plates are imported");
            JuggernautPose.Pose At(int k) { BlockAt(e, k); b.Pose(e, 700 + k); return b.LastPose; }
            void Plate(in JuggernautPose.Pose p, int i, out float sl, out float sw) => JuggernautPose.ShieldPlate(i, 5, p, out sl, out sw);
            var p0 = At(5); Plate(p0, 2, out float sl, out float sw); Assert.That(sl, Is.InRange(0.05f, 0.95f), "beat 1: sliding out"); Assert.That(sw, Is.EqualTo(0f));
            var p1 = At(14); Plate(p1, 2, out sl, out sw); Assert.That(sl, Is.EqualTo(1f).Within(1e-3f)); Assert.That(sw, Is.InRange(0.05f, 0.95f), "beat 2: the centre plate swings up");
            Plate(p1, 0, out _, out float swOuter); Assert.That(swOuter, Is.LessThan(sw), "the outer plates follow");
            var p2 = At(25); for (int i = 0; i < 5; i++) { Plate(p2, i, out _, out sw); Assert.That(sw, Is.EqualTo(1f).Within(1e-3f), "all up, plate " + i); }
            Assert.That(p2.Snap, Is.GreaterThan(0.1f), "beat 3: the snap past the wall");
            var p3 = At(29); Assert.That(p3.Snap, Is.EqualTo(0f).Within(1e-3f)); var p4 = At(100); Plate(p4, 4, out sl, out sw); Assert.That(sl + sw, Is.EqualTo(2f).Within(1e-3f), "held through the guard");
            // the deployed plates stand off the forearm: plate 2's hinge turned its deployed 90 degrees
            Assert.That(Quaternion.Angle(b.ShieldPlate(2).localRotation, JuggernautBody.ShieldPlateRot(2, 0f)), Is.EqualTo(90f).Within(1f));
            var d0 = At(30 + 180 + 1); Plate(d0, 0, out _, out float swO); Plate(d0, 2, out _, out float swC); Assert.That(swO, Is.LessThan(swC + 1e-4f), "the drop: the outer plates go down first");
            var d1 = At(30 + 180 + 13); for (int i = 0; i < 5; i++) { Plate(d1, i, out sl, out sw); Assert.That(sl + sw, Is.EqualTo(0f).Within(1e-3f), "folded home, plate " + i); }
            Assert.That(Hardlight.Runtime.Feel.HlPalette.IsGovernmentRed(BossView.GlowRed * BossView.EdgeGlow), Is.True, "the edges glow State red"); Assert.That(BossView.EdgeGlow, Is.LessThanOrEqualTo(0.9f));
            // pure: a rig built mid-deploy shows the same plates
            At(17); var c = MakeBoss(e); c.Pose(e, 700 + 17);
            for (int i = 0; i < 5; i++) Assert.That(Quaternion.Angle(b.ShieldPlate(i).localRotation, c.ShieldPlate(i).localRotation), Is.LessThan(1e-3f));
        }

        // The beats are fractions of the sim's block tell (HlRoster.BlockTell), never literals: retuned to 0.4 s the snap still ends inside the tell, every plate is up before it starts, and
        // the drop's retract is the view's own BlockOff.
        [Test]
        public void ShieldBeats_AreTheSimsBlockTell_AndEndInsideIt()
        {
            GorillaOnly();
            var now = JuggernautPose.ShieldBeatsNow; Assert.That(now.Tell, Is.EqualTo(Mathf.RoundToInt(HlRoster.BlockTell * 60f)), "by reference to HlRoster.BlockTell");
            foreach (float tell in new[] { 0.3f, 0.4f, 0.5f, 0.6f, 0.9f })
            {
                int T = Mathf.RoundToInt(tell * 60f); var bt = JuggernautPose.ShieldBeatsFor(T);
                Assert.That(bt.SnapAt + bt.SnapLen, Is.LessThanOrEqualTo(T), $"the snap ends inside a {tell} s tell");
                Assert.That(bt.Slide + bt.Stagger + bt.Swing, Is.LessThanOrEqualTo(bt.SnapAt), $"every plate is up before the snap, tell {tell} s");
                var p = new JuggernautPose.Pose { ShieldTell = T, ShieldTick = bt.SnapAt, ShieldDrop = JuggernautPose.Never };
                for (int i = 0; i < 5; i++) { JuggernautPose.ShieldPlate(i, 5, p, out float sl, out float sw); Assert.That(sl, Is.EqualTo(1f).Within(1e-3f)); Assert.That(sw, Is.EqualTo(1f).Within(1e-3f), $"plate {i} up at the snap, tell {tell} s"); }
            }
            var e = Fresh(); var b = MakeBoss(e); float snapMax = 0f;
            for (int k = 0; k < 30 + 5; k++) { BlockAt(e, k); b.Pose(e, 900 + k); if (k >= bt30().SnapAt + bt30().SnapLen) Assert.That(b.LastPose.Snap, Is.EqualTo(0f).Within(1e-4f), "no snap after it ends, tick " + k); snapMax = Mathf.Max(snapMax, b.LastPose.Snap); }
            Assert.That(snapMax, Is.GreaterThan(0.1f));
            JuggernautPose.ShieldBeats bt30() => JuggernautPose.ShieldBeatsNow;
        }

        // The hinge data (mount, rest rotation, plate scale, each plate's angle, slide and lift) is read from rig.json: a re-export that moves them fails here.
        [Test]
        public void ShieldHinges_MatchRigJson()
        {
            GorillaOnly();
            string path = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "../../art/hardlight/meshes/juggernaut/juggernaut.rig.json"));
            Assert.That(System.IO.File.Exists(path), Is.True, path);
            string json = System.IO.File.ReadAllText(path); int i0 = json.IndexOf("\"shield\"", System.StringComparison.Ordinal); Assert.That(i0, Is.GreaterThan(0));
            string sh = json.Substring(i0);
            float[] Arr(string key, string from)
            {
                int k = from.IndexOf("\"" + key + "\"", System.StringComparison.Ordinal); Assert.That(k, Is.GreaterThanOrEqualTo(0), key);
                int a = from.IndexOf('[', k), z = from.IndexOf(']', a); var parts = from.Substring(a + 1, z - a - 1).Split(',');
                var r = new float[parts.Length]; for (int q = 0; q < parts.Length; q++) r[q] = float.Parse(parts[q], System.Globalization.CultureInfo.InvariantCulture); return r;
            }
            float Num(string key, string from) { int k = from.IndexOf("\"" + key + "\"", System.StringComparison.Ordinal); int c = from.IndexOf(':', k) + 1; int e2 = from.IndexOfAny(new[] { ',', '}' }, c); return float.Parse(from.Substring(c, e2 - c), System.Globalization.CultureInfo.InvariantCulture); }
            var mount = Arr("mount_forearm", sh); Assert.That(JuggernautBody.ShieldMount.x, Is.EqualTo(-mount[0]).Within(1e-4f)); Assert.That(JuggernautBody.ShieldMount.y, Is.EqualTo(mount[1]).Within(1e-4f)); Assert.That(JuggernautBody.ShieldMount.z, Is.EqualTo(mount[2]).Within(1e-4f));
            var rot = Arr("plate_rest_rotation_xyzw", sh); var want = new Quaternion(rot[0], -rot[1], -rot[2], rot[3]); Assert.That(Quaternion.Angle(JuggernautBody.ShieldRest, want), Is.LessThan(0.05f));
            Assert.That(JuggernautBody.ShieldScaleInForearm, Is.EqualTo(Num("plate_scale_in_forearm", sh)).Within(1e-4f));
            int pi = sh.IndexOf("\"plates\"", System.StringComparison.Ordinal); string plates = sh.Substring(pi); int at = 0;
            for (int q = 0; q < 5; q++)
            {
                at = plates.IndexOf("\"part\"", at, System.StringComparison.Ordinal); string one = plates.Substring(at, plates.IndexOf('}', at) - at); at += 6;
                var pl = JuggernautBody.ShieldPlates[q];
                Assert.That(pl.Angle, Is.EqualTo(Num("deployed_angle_deg", one)).Within(1e-3f), "plate " + q + " angle"); Assert.That(pl.Scale, Is.EqualTo(Num("scale", one)).Within(1e-4f), "plate " + q + " scale");
                var sl = Arr("deployed_slide_forearm", one); Assert.That(pl.Slide.x, Is.EqualTo(-sl[0]).Within(1e-4f)); Assert.That(pl.Slide.y, Is.EqualTo(sl[1]).Within(1e-4f)); Assert.That(pl.Slide.z, Is.EqualTo(sl[2]).Within(1e-4f));
                var lf = Arr("stack_lift_forearm", one); Assert.That(pl.Lift.x, Is.EqualTo(-lf[0]).Within(1e-4f)); Assert.That(pl.Lift.y, Is.EqualTo(lf[1]).Within(1e-4f)); Assert.That(pl.Lift.z, Is.EqualTo(lf[2]).Within(1e-4f));
            }
        }

        // Without the shield GLBs the gorilla gait deploys the placeholder plates on the same beats.
        [Test]
        public void Shield_Placeholder_UsesTheSameBeats()
        {
            GorillaOnly();
            JuggernautBody.HideShieldForTests = true;
            try
            {
                var e = Fresh(); var b = MakeBoss(e); Assert.That(b.RealShield, Is.False);
                BlockAt(e, 25); b.Pose(e, 725); Assert.That(b.Plate(1).gameObject.activeInHierarchy, Is.True); Assert.That(b.LastPose.Plate1, Is.EqualTo(1f).Within(1e-3f));
                BlockAt(e, 3); b.Pose(e, 703); Assert.That(b.LastPose.Plate1, Is.EqualTo(0f), "still sliding: no plate up yet");
            }
            finally { JuggernautBody.HideShieldForTests = false; }
        }

        // kr0's mark "the arm clips into it" (Review Desk ASSET-048): the super forearm and the shield plates stay out of the torso, thighs and shins, in every pose that shows the arm: standing,
        // the walk, the gallop (lean 52), the charge (lean 60, the arm lowest), the guard with the plates deployed, the slam's wind-up and impact, the grab and the throw. Counted as vertices (every 7th)
        // inside the body parts' bounding boxes shrunk to 80 %; with no shoulder abduction the walk's mean was 63 (worst 439), at 12 degrees 1.5 (worst 9).
        static readonly (string, float)[] ClipBudget = { ("stand", 0f), ("run", 0f), ("gallop", 0f), ("charge", 0f), ("guard", 0f), ("slam", 0f), ("impact", 0f), ("grab", 0f), ("throw", 0f) };
        int ArmVerticesInsideTheBody(BossView b, Enemy e, int tick)
        {
            var j = b.Body; b.Pose(e, tick, JuggernautPose.Never, 20f, 15f);
            var solids = new[] { Part.Torso, Part.ThighR, Part.ThighL, Part.ShinR, Part.ShinL };
            var arm = new System.Collections.Generic.List<Renderer> { j.Renderers[(int)Part.SuperForearm] };
            for (int i = 0; i < 5; i++) if (b.ShieldPlate(i) != null && b.ShieldPlate(i).gameObject.activeInHierarchy) arm.Add(b.ShieldPlate(i).GetComponentInChildren<MeshRenderer>());
            int inside = 0;
            foreach (var ar in arm)
            {
                var vs = ar.GetComponent<MeshFilter>().sharedMesh.vertices;
                for (int v = 0; v < vs.Length; v += 7)
                {
                    var w = ar.transform.TransformPoint(vs[v]);
                    foreach (var sp in solids)
                    {
                        var so = j.Renderers[(int)sp]; var mb = so.GetComponent<MeshFilter>().sharedMesh.bounds; var l = so.transform.InverseTransformPoint(w); var ex = mb.extents * 0.8f;
                        if (Mathf.Abs(l.x - mb.center.x) < ex.x && Mathf.Abs(l.y - mb.center.y) < ex.y && Mathf.Abs(l.z - mb.center.z) < ex.z) { inside++; break; }
                    }
                }
            }
            return inside;
        }

        [Test]
        public void Arm_DoesNotClipIntoTheBody_InAnyPose()
        {
            GorillaOnly();
            var b = MakeBoss(Fresh()); var sb = new System.Text.StringBuilder(); bool fail = false;
            // measured 2026-11-16 with the right thigh rolled inward 20 degrees in the bound (worst vertices inside: stand 0, run 0, gallop 38, charge 22, guard 7, slam, impact, grab, throw 0); each limit is twice its measurement, or 4 where it measured 0 (rolled 0, the gallop was 469 and the charge 416)
            var limit = new System.Collections.Generic.Dictionary<string, int> { { "stand", 4 }, { "run", 4 }, { "gallop", 76 }, { "charge", 44 }, { "guard", 14 }, { "slam", 4 }, { "impact", 4 }, { "grab", 4 }, { "throw", 4 } };
            foreach (var (name, _) in ClipBudget)
            {
                int worst = 0; long total = 0; int n = 0;
                for (int t = 0; t < (name == "stand" || name == "guard" || name == "slam" || name == "impact" || name == "grab" || name == "throw" ? 3 : 12); t++)
                {
                    var e = Fresh(); int tick = 3000 + t * 10;
                    switch (name)
                    {
                        case "run": e.Vz = JuggernautPose.WalkRef; break;
                        case "gallop": e.Vz = 8.4f; break;
                        case "charge": ChargeAt(e, 54 + 20 + t * 8); e.Vz = JuggernautPose.ChargeRef; break;
                        case "guard": BlockAt(e, 60 + t * 40); break;
                        case "slam": SlamAt(e, 30 + t * 20); break;
                        case "impact": SlamAt(e, 78 + 10 + t * 20); break;
                        case "grab": DroneBeats(e, 18 + t * 8); break;
                        case "throw": DroneBeats(e, 40 + t * 20); break;
                    }
                    int inside = ArmVerticesInsideTheBody(b, e, tick); worst = Mathf.Max(worst, inside); total += inside; n++;
                }
                sb.Append($"{name}: mean {total / (float)n:0.0}, worst {worst}; ");
                if (worst > limit[name]) fail = true;
            }
            Debug.Log("GORILLA arm clipping: " + sb);
            Assert.That(fail, Is.False, sb.ToString());
        }

        [Test, Explicit("a log of the budgets at every speed, not a test")]
        public void Gorilla_BudgetReport()
        {
            foreach (var row in Speeds)
            {
                var a = (object[])row; float speed = (float)a[0]; int phase = (int)a[1]; bool charge = (bool)a[2];
                float dropStep = 0f, lastDrop = float.NaN; float fistWorst = 0f, fistStart = 0f, soleWorst = 0f, soleStart = 0f, fistHi = -9f, fistLo = 9f, elLo = 99f, elHi = -99f, stride = 0f; bool inP = false, inS = false; int fs = 0, n = 0;
                Walk(speed, phase, (t, j, e, u, p) =>
                {
                    stride = ShownStride(e, speed, charge); n++;
                    float dm = p.RootDropU * j.MetresPerUnit; if (!float.IsNaN(lastDrop)) dropStep = Mathf.Max(dropStep, Mathf.Abs(dm - lastDrop)); lastDrop = dm;
                    float z = j.Fist().z + e.Z;
                    if (p.Plant) { if (!inP) { inP = true; fistStart = z; } fistWorst = Mathf.Max(fistWorst, Mathf.Abs(z - fistStart)); fistHi = Mathf.Max(fistHi, j.Fist().y); fistLo = Mathf.Min(fistLo, j.Fist().y); elLo = Mathf.Min(elLo, p.Elbow.x); elHi = Mathf.Max(elHi, p.Elbow.x); fs++; } else inP = false;
                    float share = JuggernautPose.StanceShare(e.H, JuggernautPose.DimsFor(j.MetresPerUnit), JuggernautPose.GallopWeight(speed, charge));
                    float zl = j[Part.ShinL].Find("seat").TransformPoint(JuggernautBody.SoleScene).z + e.Z;
                    if (u < share) { if (!inS) { inS = true; soleStart = zl; } soleWorst = Mathf.Max(soleWorst, Mathf.Abs(zl - soleStart)); } else inS = false;
                }, charge);
                Debug.Log("GORILLA " + $"{speed:0.00} m/s ph{phase} charge {charge}: stride {stride:0.0} m; knuckle skate {fistWorst:0.00} m ({100f * fistWorst / stride:0.0}% of stride; budget 10.5%); sole slide {soleWorst:0.00} m (budget 0.5); fist y {fistLo:0.00}..{fistHi:0.00} m; elbow {elLo:0}..{elHi:0}; fist down {fs / (float)n:0.00}; worst hip height step {dropStep:0.00} m/tick");
            }
            Assert.Pass();
        }

        [Test]
        public void Views_AllocateNothingPerFrame()
        {
            var eb = Boss(); var b = MakeBoss(eb);
            var et = Tick(); var t = MakeTick(et);
            eb.Vx = 2f; eb.State = EState.Slam; et.Climbing = true; et.Nz = -1; et.Vy = 1f;
            for (int i = 0; i < 10; i++) { b.Animate(0.02f, i * 0.02f); t.Animate(0.02f, i * 0.02f); }   // warm up (the phase log, first poses)
            long before = System.GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 200; i++) { b.Animate(0.02f, i * 0.02f); t.Animate(0.02f, i * 0.02f); }
            Assert.That(System.GC.GetAllocatedBytesForCurrentThread() - before, Is.EqualTo(0));
        }

        // The block's deploy, hold and drop (the real shield plates and the ricochet glow in the gorilla gait, the placeholder plates in the off one): nothing allocated per frame.
        [Test]
        public void BlockAndShieldPath_AllocatesNothingPerFrame()
        {
            var eb = Fresh(); var b = MakeBoss(eb); eb.Ricochet = true;
            for (int k = 0; k < 40; k++) { BlockAt(eb, k); b.Animate(0.02f, k * 0.02f); }   // warm up (first poses, the plates' first activation, the glow's first write)
            long before = System.GC.GetAllocatedBytesForCurrentThread();
            for (int k = 0; k < 300; k++) { BlockAt(eb, k); eb.Ricochet = true; b.Animate(0.02f, k * 0.02f); }   // the tell, the guard and the drop with its core window
            Assert.That(System.GC.GetAllocatedBytesForCurrentThread() - before, Is.EqualTo(0));
        }

        // A charge into a continuing chase: the sim does not move a boss in the charge's Recover (RaidBoss: `Fall` only; its velocity is stale), so it stands there and runs again when Hunt
        // resumes: no moving boss loses its lean, and the lean never snaps across the stand.
        [Test]
        public void ChargeIntoAChase_StandsInRecover_RunsWhenHuntResumes_WithoutASnap()
        {
            GorillaOnly();
            var e = Fresh(); var b = MakeBoss(e); float last = float.NaN, worst = 0f, standRun = 1f, resumeRun = 0f;
            for (int k = 54 + 30; k < 54 + 108 + RecT + 80; k++)
            {
                ChargeAt(e, k); if (k >= 54 + 108 + RecT) e.Vz = JuggernautPose.WalkRef; b.Pose(e, 3000 + k); var p = b.LastPose;
                if (!float.IsNaN(last)) worst = Mathf.Max(worst, Mathf.Abs(p.Lean - last)); last = p.Lean;
                if (e.State == EState.Recover && k - (54 + 108) > 30) standRun = Mathf.Min(standRun, p.Run);
                if (e.State == EState.Hunt && k - (54 + 108 + RecT) == JuggernautPose.LeanIn + 8) resumeRun = p.Run;
            }
            Debug.Log($"GORILLA charge into a chase: worst lean step {worst:0.0}, run in the Recover {standRun:0.00}, 24 ticks into Hunt {resumeRun:0.00}");
            Assert.That(standRun, Is.LessThan(0.05f), "it stands through the sim's still Recover"); Assert.That(resumeRun, Is.GreaterThan(0.95f), "and runs again once Hunt resumes");
            Assert.That(worst, Is.LessThan(6f));
        }
    }
}
