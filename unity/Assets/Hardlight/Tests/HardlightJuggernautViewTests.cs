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
    public class HardlightJuggernautViewTests
    {
        bool before;
        Transform parent;
        [SetUp] public void Before() { before = TripoKit.Enabled; TripoKit.Set(true); parent = new GameObject("p").transform; }
        [TearDown]
        public void After()
        {
            // OnDestroy does not run in EditMode: unregister by hand
            foreach (var b in parent.GetComponentsInChildren<BossView>(true)) TripoKit.Unregister(b);
            foreach (var t in parent.GetComponentsInChildren<TickView>(true)) TripoKit.Unregister(t);
            foreach (var v in parent.GetComponentsInChildren<EnemyView>(true)) TripoKit.Unregister(v);
            Object.DestroyImmediate(parent.gameObject);
            TripoKit.Set(before);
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
            foreach (var r in j.Renderers) { Assert.That(r, Is.Not.Null); meshes.Add(r.GetComponent<MeshFilter>().sharedMesh); }
            Assert.That(meshes.Count, Is.EqualTo(6), "torso, super upper arm, super forearm, small arm, thigh, shin");
            Assert.That(j[Part.Torso].parent, Is.EqualTo(j.Body));
            Assert.That(j[Part.SuperUpperArm].parent, Is.EqualTo(j.Body));
            Assert.That(j[Part.SmallArm].parent, Is.EqualTo(j.Body));
            Assert.That(j[Part.SuperForearm].parent, Is.EqualTo(j[Part.SuperUpperArm]), "elbow");
            Assert.That(j[Part.ThighR].parent, Is.EqualTo(j.Root)); Assert.That(j[Part.ThighL].parent, Is.EqualTo(j.Root));
            Assert.That(j[Part.ShinR].parent, Is.EqualTo(j[Part.ThighR]), "right knee");
            Assert.That(j[Part.ShinL].parent, Is.EqualTo(j[Part.ThighL]), "left knee");
            foreach (var r in j.Renderers) { Assert.That(r.renderingLayerMask & Hardlight.Runtime.Feel.HlLook.ActorLayer, Is.Not.Zero, "the boss takes the mechs' 6 px actor line (mob perf plan H3, item 7)"); Assert.That(r.renderingLayerMask & Hardlight.Runtime.Feel.HlLook.EnemyLayer, Is.Zero, "and not the thin enemy line"); }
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
            foreach (var r in j.Renderers) bb.Encapsulate(r.bounds);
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

        static Enemy Fresh() { var e = Boss(); e.State = EState.Hunt; e.BlockCd = 30f; e.Aux = 30f; return e; }   // landed long ago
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
            if (r < 120) { e.State = EState.Recover; e.T = 2f * HlRoster.BossRecover - r * Dt; } else { e.State = EState.Hunt; e.T = 0f; }
        }

        // The charge: its tell (T = BossTell), the run (T = BossCharge), Recover (T = BossRecover; bossCharge sets Cd = BossCooldown as it
        // ends, and bossAI counts Cd down every tick), then Hunt at BossSpeed.
        static void ChargeAt(Enemy e, int k)
        {
            e.Vx = 0f; e.Vz = 0f;
            if (k < 54) { e.State = EState.Tell; e.T = HlRoster.BossTell - k * Dt; e.Cd = 0f; }
            else if (k < 54 + 108) { e.State = EState.Charge; e.T = HlRoster.BossCharge - (k - 54) * Dt; e.Cd = 0f; }
            else
            {
                e.Cd = JuggernautPose.BossCooldownAt(e) - (k - 162) * Dt;
                if (k < 54 + 108 + 60) { e.State = EState.Recover; e.T = HlRoster.BossRecover - (k - 162) * Dt; }
                else { e.State = EState.Hunt; e.T = 0f; e.Vz = HlRoster.BossSpeed; }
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
            e.Vx = 0f; e.Vz = 0f; e.Stag = 0f; e.Guard = false; e.Ricochet = false; e.Phase = 2;
            if (t < 20) { LandAt(e, t - 10); return; }
            if (t < 120) { LandAt(e, t - 10); e.Vz = HlRoster.BossSpeed; e.Z += e.Vz * Dt; return; }
            if (t < 330) { BlockAt(e, t - 120); e.Ricochet = true; return; }
            if (t < 400) { e.State = EState.Hunt; e.Weak = Mathf.Max(0f, HlRoster.CoreTime - (t - 330) * Dt); e.Vz = HlRoster.BossSpeed * 0.6f; e.Z += e.Vz * Dt; return; }
            if (t < 640) { SlamAt(e, t - 400); return; }
            if (t < 900) { ChargeAt(e, t - 640); return; }
            if (t < 970) { e.State = EState.Hunt; e.Stag = Mathf.Max(0f, HlTune.StaggerTime - (t - 900) * Dt); return; }
            e.State = EState.Roar; e.T = HlRoster.BossRoar - (t - 970) * Dt;
        }
        const int ScriptEnd = 1030;

        static void SamePose(BossView a, BossView c, string what)
        {
            var pa = a.LastPose; var pc = c.LastPose;
            Assert.That(pa.Lean, Is.EqualTo(pc.Lean), what); Assert.That(pa.HipL, Is.EqualTo(pc.HipL), what); Assert.That(pa.KneeR, Is.EqualTo(pc.KneeR), what);
            Assert.That(pa.Shoulder, Is.EqualTo(pc.Shoulder), what); Assert.That(pa.Pop, Is.EqualTo(pc.Pop), what); Assert.That(pa.Core, Is.EqualTo(pc.Core), what);
            foreach (Part p in System.Enum.GetValues(typeof(Part)))
                Assert.That(Quaternion.Angle(a.Body[p].localRotation, c.Body[p].localRotation), Is.LessThan(1e-3f), what + " " + p);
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
            ChargeAt(e, 20); b.Pose(e, 2020); var p = b.LastPose;
            Assert.That(p.Lean - idle.Lean, Is.GreaterThanOrEqualTo(20f), "leans 20 or more");
            Assert.That(Mathf.Min(p.KneeL, p.KneeR) - Mathf.Min(idle.KneeL, idle.KneeR), Is.GreaterThan(20f), "crouches");
            Assert.That(p.Shoulder.x - idle.Shoulder.x, Is.GreaterThan(30f), "the super arm drawn back");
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
            for (int k = 54 + 30; k < 54 + 108 + 60 + 60; k++)
            {
                ChargeAt(e, k); b.Pose(e, 3000 + k); var p = b.LastPose;
                if (have)
                {
                    string at = $"k {k} {e.State}";
                    float legs = Legs(p, last);
                    if (e.State == EState.Charge) steady = Mathf.Max(steady, legs);
                    else Assert.That(legs, Is.LessThanOrEqualTo(steady + 0.5f), at + ": a leg moved more in one tick than the running charge ever does");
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
        // with the world positions (the body is posed in place, so the ground it covers is added along its travel axis Z).
        delegate void Sample(int tick, JuggernautBody j, Enemy e, float u);
        void Walk(float speed, int phase, Sample each)
        {
            var e = Fresh(); e.Phase = phase; e.Vz = speed; var b = MakeBoss(e); var j = b.Body;
            for (int t = 0; t < 900; t++)
            {
                e.Z += speed / 60f; b.Pose(e, t);
                if (t >= 60) each(t, j, e, JuggernautPose.Phase(e, t));
            }
        }

        // Speeds the sim reaches: a slow turn, BossSpeed, and BossSpeed x BossEnrageSpeed in phase 3 (bossAI never moves it faster in Hunt).
        // Round 3: also well below nominal (a turn, a crowd, a Cryo slow): 0.3 and 0.5 x BossSpeed take short steps that stay planted.
        static readonly object[] Speeds = { new object[] { 0.3f * HlRoster.BossSpeed, 1 }, new object[] { 0.5f * HlRoster.BossSpeed, 1 }, new object[] { 1.0f, 1 },
            new object[] { HlRoster.BossSpeed, 1 }, new object[] { HlRoster.BossSpeed * HlRoster.BossEnrageSpeed, 3 } };

        [TestCaseSource(nameof(Speeds))]
        public void Lope_KnuckleSlidesUnder105PercentOfTheStrideDuringAPlant(float speed, int phase)
        {
            float worst = 0f, startZ = 0f; bool inPlant = false;
            Walk(speed, phase, (t, j, e, u) =>
            {
                float z = j.Fist().z + e.Z;
                if (u < 1f / 3f) { if (!inPlant) { inPlant = true; startZ = z; } worst = Mathf.Max(worst, Mathf.Abs(z - startZ)); } else inPlant = false;
            });
            Assert.That(worst, Is.LessThan(0.105f * JuggernautPose.StrideFor(HlRoster.BossHeight)), $"{worst:0.00} m at {speed} m/s");
        }

        [TestCaseSource(nameof(Speeds))]
        public void Lope_EachSoleSlidesUnderHalfAMetreDuringItsStance(float speed, int phase)
        {
            var sole = new Vector3(-0.0736f, -0.3f, -0.1663f);
            float worstL = 0f, worstR = 0f, startL = 0f, startR = 0f; bool inL = false, inR = false; float fs = -1f;
            Walk(speed, phase, (t, j, e, u) =>
            {
                if (fs < 0f) fs = JuggernautPose.StanceShare(e.H, JuggernautPose.DimsFor(j.MetresPerUnit));   // the share each foot stays planted
                float ur = u + 0.5f; if (ur >= 1f) ur -= 1f;
                float zl = j[Part.ShinL].Find("seat").TransformPoint(sole).z + e.Z, zr = j[Part.ShinR].Find("seat").TransformPoint(sole).z + e.Z;
                if (u < fs) { if (!inL) { inL = true; startL = zl; } worstL = Mathf.Max(worstL, Mathf.Abs(zl - startL)); } else inL = false;
                if (ur < fs) { if (!inR) { inR = true; startR = zr; } worstR = Mathf.Max(worstR, Mathf.Abs(zr - startR)); } else inR = false;
            });
            Assert.That(worstL, Is.LessThan(0.5f), $"left {worstL:0.00} m at {speed} m/s"); Assert.That(worstR, Is.LessThan(0.5f), $"right {worstR:0.00} m at {speed} m/s");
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

        [TestCase(1.0f), TestCase(2.18f), TestCase(3.0f)]
        public void RunningHips_StayWithinMinus15(float speed)
        {
            foreach (bool charge in new[] { false, true })
            {
                var e = Fresh(); var b = MakeBoss(e); float lo = 0f;
                for (int t = 0; t < 900; t++)
                {
                    e.Vz = speed; e.Z += speed / 60f;
                    if (charge) { e.State = EState.Charge; e.T = HlRoster.BossCharge - (t % 108) * Dt; } else e.State = EState.Hunt;
                    b.Pose(e, t); InRange(b.LastPose, $"{(charge ? "charge" : "lope")} {speed} m/s tick {t}");
                    lo = Mathf.Min(lo, Mathf.Min(b.LastPose.HipL, b.LastPose.HipR));
                }
                float share = charge ? 1f : Mathf.Min(1f, speed / HlRoster.BossSpeed);   // a slower boss takes a shorter step
                Assert.That(lo, Is.LessThan(-0.6f * JuggernautPose.HipBack * share), "the rear hip still swings back (a lope, not a shuffle)");
            }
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
    }
}
