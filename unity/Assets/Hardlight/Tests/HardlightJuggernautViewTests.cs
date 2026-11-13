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
            // the boss takes the mech's 6 px line (plan item 7): ApplyLayers (the first LateUpdate) takes the thinner enemy layer off
            b.ApplyLayers();
            foreach (var r in j.Renderers)
            {
                Assert.That(r.renderingLayerMask & Hardlight.Runtime.Feel.HlLook.ActorLayer, Is.Not.Zero, "actor outline layer");
                Assert.That(r.renderingLayerMask & Hardlight.Runtime.Feel.HlLook.EnemyLayer, Is.Zero, "not the enemy line");
            }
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

        // ---- H3 pure poses (plan items 1 to 4, 11): everything below is a function of the sim tick and the Enemy snapshot

        static Enemy Fresh() { var e = Boss(); e.State = EState.Hunt; return e; }
        float PopMag(BossView b) => (b.Body[Part.SuperUpperArm].localPosition - b.Body.RestPos[(int)Part.SuperUpperArm]).magnitude;

        // A block from tick 0: the tell for 30 ticks, then the guard up; State leaves Block at endTick.
        static void BlockAt(Enemy e, int tick, int endTick)
        {
            e.State = tick < endTick ? EState.Block : EState.Hunt;
            e.Guard = tick >= 30 && tick < endTick;
            e.T = tick < 30 ? HlRoster.BlockTell - tick / 60f : 1f;
        }

        [Test]
        public void PopOut_ReachesTwentyHundredthsByTick6()
        {
            var e = Fresh(); var b = MakeBoss(e);
            for (int t = 0; t <= 6; t++) { BlockAt(e, t, 1000); b.Pose(e, t); }
            Assert.That(PopMag(b), Is.EqualTo(0.20f).Within(0.005f));
        }

        [Test]
        public void PopOut_IsFlatThroughTheHold()
        {
            var e = Fresh(); var b = MakeBoss(e);
            for (int t = 0; t <= 100; t++)
            {
                BlockAt(e, t, 1000); b.Pose(e, t);
                if (t >= 6) Assert.That(PopMag(b), Is.EqualTo(0.20f).Within(0.002f), "held, not slid, at tick " + t);
            }
            Assert.That(e.Guard, Is.True);
        }

        [Test]
        public void PopOut_IsBackUnderSixHundredthsTwentyTicksAfterTheBlock()
        {
            var e = Fresh(); var b = MakeBoss(e);
            for (int t = 0; t <= 100; t++) { BlockAt(e, t, 80); b.Pose(e, t); }
            Assert.That(e.State, Is.EqualTo(EState.Hunt));
            Assert.That(PopMag(b), Is.LessThan(0.06f));
        }

        [Test]
        public void Hold_IsOneInTheHoldAndZeroAfterTheSettle()
        {
            for (int t = 0; t < 15; t++) Assert.That(JuggernautPose.Hold(t, 15, 30), Is.EqualTo(1f), "tick " + t);
            Assert.That(JuggernautPose.Hold(45, 15, 30), Is.EqualTo(0f).Within(1e-5f));
            Assert.That(JuggernautPose.Hold(-1, 15, 30), Is.EqualTo(0f));
            Assert.That(JuggernautPose.Hold(30, 15, 30), Is.EqualTo(0.5f).Within(1e-4f), "halfway down at the middle of the settle");
        }

        [Test]
        public void Landing_StartsTheCrouchWhenDroppingEnds()
        {
            var e = Fresh(); e.Dropping = true; var b = MakeBoss(e);
            for (int t = 0; t < 10; t++) b.Pose(e, t);
            Assert.That(b.PoseMemory.LandTick, Is.EqualTo(JuggernautPose.Never));
            e.Dropping = false; b.Pose(e, 10);
            Assert.That(b.PoseMemory.LandTick, Is.EqualTo(10));
            b.Pose(e, 11);
            Assert.That(b.LastPose.KneeL, Is.GreaterThan(JuggernautPose.LandKnee * 0.9f), "knees bent on touchdown");
        }

        const int Base = 100;   // the slam starts at a later tick than the view's first frame, so the state change is seen

        [Test]
        public void Slam_RaiseIsOneAtTick18AndFlatToTheDrop()
        {
            var e = Fresh(); var b = MakeBoss(e); e.State = EState.Slam; e.Ax = 10; e.Az = 10;
            for (int t = 0; t <= 74; t++)
            {
                e.T = 1.3f - t / 60f; b.Pose(e, Base + t);
                if (t >= 18) Assert.That(b.LastPose.Raise, Is.EqualTo(1f).Within(1e-4f), "tick " + t);
                else if (t == 9) Assert.That(b.LastPose.Raise, Is.EqualTo(0.5f).Within(0.02f));
                Assert.That(b.LastPose.Impact, Is.EqualTo(0f).Within(1e-4f), "no impact before the last 4 ticks, tick " + t);
            }
        }

        [Test]
        public void Slam_ImpactRisesOverTheLastFourTicksOfTheTell()
        {
            var e = Fresh(); var b = MakeBoss(e); e.State = EState.Slam;
            for (int t = 0; t <= 77; t++)
            {
                e.T = 1.3f - t / 60f; b.Pose(e, Base + t);
                if (t == 76) Assert.That(b.LastPose.Impact, Is.EqualTo(1f - 2f / 4f).Within(0.02f));
                if (t == 77) Assert.That(b.LastPose.Impact, Is.EqualTo(1f - 1f / 4f).Within(0.02f));
            }
        }

        [Test]
        public void Slam_ImpactPoseHoldsTwentyFourTicksThenIsGoneBy69()
        {
            var e = Fresh(); var b = MakeBoss(e); e.State = EState.Slam;
            for (int t = 0; t <= 77; t++) { e.T = 1.3f - t / 60f; b.Pose(e, Base + t); }
            e.State = EState.Recover; e.T = 1f;
            for (int k = 0; k <= 69; k++)
            {
                b.Pose(e, Base + 78 + k);
                if (k < 24) Assert.That(b.LastPose.Impact, Is.EqualTo(1f).Within(1e-4f), "hold, k " + k);
            }
            Assert.That(b.LastPose.Impact, Is.EqualTo(0f).Within(1e-4f));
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

        [Test]
        public void TwoRigs_FedTheSameSnapshotsPoseIdentically()
        {
            var e = Fresh(); var a = MakeBoss(e); var c = MakeBoss(e);
            for (int t = 0; t < 400; t++)
            {
                e.Z += 2.18f / 60f; e.State = t < 150 ? EState.Hunt : t < 200 ? EState.Slam : EState.Recover; e.T = 1.3f - (t - 150) / 60f;
                a.Pose(e, t); c.Pose(e, t);
            }
            var pa = a.LastPose; var pc = c.LastPose;
            Assert.That(pa.Lean, Is.EqualTo(pc.Lean)); Assert.That(pa.Shoulder, Is.EqualTo(pc.Shoulder)); Assert.That(pa.HipL, Is.EqualTo(pc.HipL));
            Assert.That(pa.Pop, Is.EqualTo(pc.Pop)); Assert.That(pa.Impact, Is.EqualTo(pc.Impact));
            foreach (Part p in System.Enum.GetValues(typeof(Part)))
                Assert.That(a.Body[p].localRotation, Is.EqualTo(c.Body[p].localRotation), p.ToString());
        }

        // Walks the boss at a speed for 900 ticks and calls back each tick after 240 with the world positions (the body is posed in place, so
        // the ground it covers is added along its travel axis Z).
        delegate void Sample(int tick, JuggernautBody j, Enemy e, float u);
        void Walk(float speed, Sample each)
        {
            var e = Fresh(); var b = MakeBoss(e); var j = b.Body;
            for (int t = 0; t < 900; t++)
            {
                e.Z += speed / 60f; b.Pose(e, t);
                if (t >= 240) each(t, j, e, JuggernautPose.Phase(e, b.PoseMemory));
            }
        }

        [TestCase(1.0f), TestCase(2.18f), TestCase(3.0f)]
        public void Lope_KnuckleSlidesUnder105PercentOfTheStrideDuringAPlant(float speed)
        {
            float worst = 0f, startZ = 0f; bool inPlant = false;
            Walk(speed, (t, j, e, u) =>
            {
                float z = j.Fist().z + e.Z;
                if (u < 1f / 3f) { if (!inPlant) { inPlant = true; startZ = z; } worst = Mathf.Max(worst, Mathf.Abs(z - startZ)); } else inPlant = false;
            });
            Assert.That(worst, Is.LessThan(0.105f * JuggernautPose.StrideFor(HlRoster.BossHeight)), $"{worst:0.00} m at {speed} m/s");
        }

        [TestCase(1.0f), TestCase(2.18f), TestCase(3.0f)]
        public void Lope_EachSoleSlidesUnderHalfAMetreDuringItsStance(float speed)
        {
            var sole = new Vector3(-0.0736f, -0.3f, -0.1663f);
            float worstL = 0f, worstR = 0f, startL = 0f, startR = 0f; bool inL = false, inR = false; float fs = -1f;
            Walk(speed, (t, j, e, u) =>
            {
                if (fs < 0f) fs = JuggernautPose.StanceShare(e.H, JuggernautPose.DimsFor(j.MetresPerUnit));   // the share each foot stays planted
                float ur = u + 0.5f; if (ur >= 1f) ur -= 1f;
                float zl = j[Part.ShinL].Find("seat").TransformPoint(sole).z + e.Z, zr = j[Part.ShinR].Find("seat").TransformPoint(sole).z + e.Z;
                if (u < fs) { if (!inL) { inL = true; startL = zl; } worstL = Mathf.Max(worstL, Mathf.Abs(zl - startL)); } else inL = false;
                if (ur < fs) { if (!inR) { inR = true; startR = zr; } worstR = Mathf.Max(worstR, Mathf.Abs(zr - startR)); } else inR = false;
            });
            Assert.That(worstL, Is.LessThan(0.5f), $"left {worstL:0.00} m at {speed} m/s"); Assert.That(worstR, Is.LessThan(0.5f), $"right {worstR:0.00} m at {speed} m/s");
        }

        // Every state poses within the rig's bend ranges (UNITY-HANDOFF "Super arm bend range"; juggernaut.rig.json).
        // The rear hip is held to the rig note's -15 in every state (the lope and charge swing forward to HipFront, back only to HipBack 14).
        const float HipMin = -15f;
        static void InRange(JuggernautPose.Pose p, string what, float hipMin = HipMin)
        {
            Assert.That(p.Shoulder.x, Is.InRange(-200f, 40f), what + " shoulder");
            Assert.That(p.Elbow.x, Is.InRange(-20f, 60f), what + " elbow");
            Assert.That(p.KneeL, Is.InRange(0f, 45f), what + " knee L"); Assert.That(p.KneeR, Is.InRange(0f, 45f), what + " knee R");
            Assert.That(p.HipL, Is.InRange(hipMin, 50f), what + " hip L"); Assert.That(p.HipR, Is.InRange(hipMin, 50f), what + " hip R");
        }

        [TestCase("idle"), TestCase("lope"), TestCase("land"), TestCase("blockTell"), TestCase("blockHold"), TestCase("ricochet"), TestCase("slamTell"),
         TestCase("slamImpact"), TestCase("coreOpen"), TestCase("stagger"), TestCase("charge"), TestCase("roar"), TestCase("recover")]
        public void EveryState_PosesWithinTheRigsBendRanges(string state)
        {
            var e = Fresh(); var b = MakeBoss(e);
            for (int t = 0; t < 300; t++)
            {
                e.Dropping = state == "land" && t < 20;
                e.Z += (state == "lope" || state == "charge" ? 2.18f : 0f) / 60f;
                e.State = state switch { "blockTell" or "blockHold" or "ricochet" => EState.Block, "slamTell" or "slamImpact" => EState.Slam, "charge" => EState.Charge, "roar" => EState.Roar, "recover" => EState.Recover, _ => EState.Hunt };
                e.Guard = state == "blockHold" || state == "ricochet"; e.Ricochet = state == "ricochet";
                e.Weak = state == "coreOpen" ? 2f : 0f; e.Stag = state == "stagger" ? 1f : 0f;
                e.T = state == "slamTell" ? 1.3f - t / 60f : state == "slamImpact" ? 1.3f - t / 60f : 1f;
                b.Pose(e, t); InRange(b.LastPose, state + " tick " + t);
            }
        }

        // The rear hip stays inside -15 at every lope speed the plan names, in the lope and the charge (the gait runs on distance, so the
        // range is the same at any speed; this pins it).
        [TestCase("lope", 1.0f), TestCase("lope", 2.18f), TestCase("lope", 3.0f), TestCase("charge", 1.0f), TestCase("charge", 2.18f), TestCase("charge", 3.0f)]
        public void RunningHips_StayWithinMinus15(string state, float speed)
        {
            var e = Fresh(); var b = MakeBoss(e); float lo = 0f;
            for (int t = 0; t < 900; t++)
            {
                e.Z += speed / 60f; e.State = state == "charge" ? EState.Charge : EState.Hunt;
                b.Pose(e, t); InRange(b.LastPose, $"{state} {speed} m/s tick {t}");
                lo = Mathf.Min(lo, Mathf.Min(b.LastPose.HipL, b.LastPose.HipR));
            }
            Assert.That(lo, Is.LessThan(-10f), "the rear hip still swings back (a lope, not a shuffle)");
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
