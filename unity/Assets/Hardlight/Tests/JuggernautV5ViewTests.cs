using Hardlight.Runtime;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;
using Clip = Hardlight.Runtime.JuggernautV5View.Clip;

namespace Hardlight.Tests
{
    // GDD-D268 (kr0 2026-12-05): the Juggernaut Robot V5 in BossView. A view test (Unity tier, never the sim tier): the model loads with its 23 clips (the modeler's 22 and our Gallop),
    // stands at the sim's height, carries the weak point on its back skull, and plays the clip the move table picks. One rule per test.
    public class JuggernautV5ViewTests
    {
        bool v5Before, tripoBefore, domeBefore; Transform parent;
        // the arm shield's tests run with the plates block (kr0 2026-12-09 made the dome the default; `jug block plates` is the arm shield)
        [SetUp] public void Before() { domeBefore = JuggernautV5View.DomeBlock; JuggernautV5View.DomeBlock = false; v5Before = BossView.V5; BossView.V5 = true; tripoBefore = TripoKit.Enabled; TripoKit.Set(true); parent = new GameObject("p").transform; }
        [TearDown]
        public void After()
        {
            // OnDestroy does not run in EditMode: free the graphs and unregister by hand
            foreach (var b in parent.GetComponentsInChildren<BossView>(true)) { b.V5View?.Dispose(); TripoKit.Unregister(b); }
            foreach (var v in parent.GetComponentsInChildren<EnemyView>(true)) TripoKit.Unregister(v);
            Object.DestroyImmediate(parent.gameObject);
            TripoKit.Set(tripoBefore); BossView.V5 = v5Before; JuggernautV5View.DomeBlock = domeBefore;
        }

        static Enemy Boss() => new Enemy { Id = 7, Kind = EnemyKind.Boss, Alive = true, R = HlRoster.BossRadius, H = HlRoster.BossHeight, Phase = 1, Hp = 900, MaxHp = 900, BlockCd = 999f, Aux = 999f };

        BossView MakeBoss(Enemy e)
        {
            var v = EnemyView.Make(parent, e); v.Capture(e); v.Render(1f);
            var b = v.GetComponent<BossView>();
            b.Animate(1f / 60f, 0f);
            return b;
        }

        static void Run(BossView b, int frames, float t0 = 0f) { for (int i = 0; i < frames; i++) b.Animate(1f / 60f, t0 + i / 60f); }

        [Test]
        public void TheModel_LoadsWithAll23Clips_AndShowsByDefault()
        {
            var b = MakeBoss(Boss());
            Assert.IsTrue(b.V5Showing, "v5 is the default body");
            Assert.AreEqual(JuggernautV5View.ClipCount, b.V5View.ClipsLoaded, "every delivered clip came in as an AnimationClip");
            Assert.IsNotNull(b.V5View.Skin, "the skinned body");
            Assert.IsFalse(b.Body.Root.gameObject.activeSelf, "the Tripo r12 body is hidden under it");
        }

        [Test]
        public void TheModelsFrame_IsTheArtFiles_ChestAndHeadInRestPose()
        {
            var v = MakeBoss(Boss()).V5View;
            Assert.That(Vector3.Distance(v.ChestRest, new Vector3(0f, 0.98f, 0f)), Is.LessThan(0.05f), "chest bone " + v.ChestRest);
            Assert.That(Vector3.Distance(v.HeadRest, new Vector3(0f, 1.25f, 0.05f)), Is.LessThan(0.05f), "head bone " + v.HeadRest);
        }

        [Test]
        public void ItStands_AtTheSimsHeight()
        {
            var e = Boss(); var v = MakeBoss(e).V5View;
            Assert.AreEqual(e.H, v.MetresPerUnit * JuggernautV5View.ModelHeight, 1e-3f);
        }

        [Test]
        public void TheWeakPoint_SitsOnTheBackSkull_BehindTheChestBone()
        {
            var e = Boss(); var b = MakeBoss(e); var v = b.V5View;
            Assert.IsTrue(v.Skull.IsChildOf(v.Plate), "it rides the chest plate's part bone"); Assert.AreEqual(JuggernautV5View.PlateBone, v.Plate.name.Substring(v.Plate.name.LastIndexOf(':') + 1));
            var local = b.transform.InverseTransformPoint(v.Skull.position); var chest = b.transform.InverseTransformPoint(v.Chest.position);
            Assert.Less(local.z, chest.z - 0.2f * v.MetresPerUnit, "behind the chest bone, on the back (-Z in the boss's frame)");
            Assert.That(local.y, Is.InRange(0.55f * e.H, 0.85f * e.H), "at the skull's height");
            Assert.IsTrue(b.CoreWorld(out var p)); Assert.AreEqual(v.Skull.position, p, "the HUD's core is the skull");
            Assert.AreEqual(v.Skull, b.TripoCore);
        }

        [Test]
        public void TheWeakPoint_BlazesWhileTheCoreIsOpen()
        {
            var e = Boss(); var b = MakeBoss(e); Run(b, 5);
            float shut = b.V5View.Skull.lossyScale.x;
            e.Weak = 2f; b.GetComponent<EnemyView>().Capture(e); Run(b, 30);
            Assert.Greater(b.V5View.Skull.lossyScale.x, 2f * shut, "the lens opens while CoreOpen");
        }

        [Test]
        public void TheWeakPoint_HasATwinOnTheChestFront_ThatOpensWithIt()   // kr0 report a418c332: visible from all sides
        {
            var e = Boss(); var b = MakeBoss(e); var v = b.V5View;
            Assert.IsTrue(v.FrontLens.IsChildOf(v.Plate), "it rides the chest plate's part bone");
            var front = b.transform.InverseTransformPoint(v.FrontLens.position); var chest = b.transform.InverseTransformPoint(v.Chest.position);
            Assert.Greater(front.z, chest.z + 0.2f * v.MetresPerUnit, "in front of the chest bone (+Z in the boss's frame)");
            Run(b, 5); e.Weak = 2f; b.GetComponent<EnemyView>().Capture(e); Run(b, 30);
            Assert.AreEqual(v.Skull.lossyScale.x, v.FrontLens.lossyScale.x, 1e-4f, "it opens with the skull");
        }

        [Test]
        public void TheShield_RidesTheGuardForearm()   // kr0 report a418c332: "put the shield on the bosses arm"
        {
            var e = Boss(); var v = MakeBoss(e).V5View;
            Assume.That(v.ClipsLoaded, Is.GreaterThan(0), "the clips are loaded");
            Assert.IsNotNull(v.ShieldArm, "a forearm carries it");
            Assert.IsTrue(v.ShieldArm == v.ForearmL || v.ShieldArm == v.ForearmR || v.ShieldArm == v.ElbowL || v.ShieldArm == v.ElbowR, "one of the forearms");
            Assert.IsTrue(v.ShieldMount.IsChildOf(v.ShieldArm), "it moves with the arm");
            Assert.AreEqual(1f, v.ShieldMount.lossyScale.x, 0.05f, "a mount in metres");
        }

        // ---- the arm shield (kr0 report a418c332, kr0 2026-12-06 "make it look good"): JuggernautV5Shield on the guard forearm

        internal static void Set(BossView b, Enemy e) => b.GetComponent<EnemyView>().Capture(e);
        internal static JuggernautV5Shield Shield(BossView b) { Assume.That(b.V5Shield, Is.Not.Null, "the build has the Block clip"); return b.V5Shield; }
        internal static void Block(Enemy e, bool guard, float t, bool ricochet = false) { e.State = EState.Block; e.Guard = guard; e.T = t; e.Ricochet = ricochet; e.Vz = 0f; }
        // the open staves' spread across the boss's front (metres, between the outer staves' centres)
        static float Spread(BossView b, JuggernautV5Shield s) => Mathf.Abs(b.transform.InverseTransformPoint(s.Stave(0).position).x - b.transform.InverseTransformPoint(s.Stave(JuggernautV5Shield.Staves - 1).position).x);

        [Test]
        public void TheArmShield_IsFolded_WhenNotBlocking()
        {
            var e = Boss(); e.Vz = 6f; var b = MakeBoss(e); Run(b, 40); var s = Shield(b);
            Assert.AreEqual(0f, s.Deploy, "folded while it walks");
            Assert.Less(Spread(b, s), 1f, "the staves stacked on the rail");
            for (int i = 0; i < JuggernautV5Shield.Staves; i++)
                Assert.Less(Vector3.Distance(s.Stave(i).position, s.Rail.position), 3.5f, "stave " + i + " lies on the rail");
            Assert.IsFalse(s.RicochetShown);
        }

        [Test]
        public void TheArmShield_OpensOverTheTell_CentreFirst()
        {
            var e = Boss(); var b = MakeBoss(e); var s = Shield(b);
            Block(e, false, HlRoster.BlockTell * 0.62f); Set(b, e); Run(b, 1);
            Assert.AreEqual(0.38f, s.Deploy, 1e-3f, "the deploy follows the sim's tell timer");
            Assume.That(JuggernautV5Shield.StaveStart(0), Is.GreaterThan(0.38f), "the outer pair's beat is later than this point");
            var root = b.transform;
            float inner = Mathf.Abs(root.InverseTransformPoint(s.Stave(1).position).x - root.InverseTransformPoint(s.Stave(2).position).x);
            float outer = Mathf.Abs(root.InverseTransformPoint(s.Stave(0).position).x - root.InverseTransformPoint(s.Stave(2).position).x);
            Assert.Greater(inner, 0.5f * JuggernautV5Shield.Pitch, "the inner pair is sliding out");
            Assert.Less(outer, 2f * JuggernautV5Shield.Pitch * 0.5f, "the outer pair waits its beat");
            Block(e, false, HlRoster.BlockTell * 0.05f); Set(b, e); Run(b, 1);
            Assert.Greater(s.Deploy, 0.9f, "nearly open as the tell ends");
        }

        [Test]
        public void TheArmShield_StandsOpen_InFrontOfTheBoss_DuringTheHold()
        {
            var e = Boss(); var b = MakeBoss(e); var s = Shield(b);
            Block(e, true, HlRoster.BlockHold * 0.5f); Set(b, e); Run(b, 30);
            Assert.AreEqual(1f, s.Deploy);
            Assert.Greater(Spread(b, s), 5.5f, "a wall across the front (about 6.4 m between the outer staves' middles)");
            Assert.Greater(Vector3.Dot(s.Carriage.forward, b.transform.forward), Mathf.Cos((JuggernautV5Shield.Angle + 8f) * Mathf.Deg2Rad), "it faces the way the boss faces (turned Angle across the body)");
            var wall = b.transform.InverseTransformPoint(s.Carriage.position); var chest = b.transform.InverseTransformPoint(b.V5View.FrontLens.position);
            Assert.Greater(wall.z, chest.z + 3f, "ahead of the chest");
            Assert.That(wall.y, Is.InRange(0.5f * e.H, 0.85f * e.H), "at chest and head height");
        }

        [Test]
        public void TheArmShield_ClearsTheBody_ThroughTheHold()
        {
            var e = Boss(); var b = MakeBoss(e); var s = Shield(b); var v = b.V5View; var baked = new Mesh();
            try
            {
                foreach (float share in new[] { 0.99f, 0.6f, 0.3f, 0.01f })
                {
                    Block(e, true, HlRoster.BlockHold * share); Set(b, e); Run(b, 20);
                    v.Skin.BakeMesh(baked, false);   // unscaled: the skin sits under the scaled holder, so its position and rotation place the vertices in metres
                    var m = Matrix4x4.TRS(v.Skin.transform.position, v.Skin.transform.rotation, Vector3.one); var verts = baked.vertices; int inside = 0;
                    for (int i = 0; i < JuggernautV5Shield.Staves; i++)
                    {
                        var st = s.Stave(i); var half = new Vector3(JuggernautV5Shield.StaveW, JuggernautV5Shield.StaveH, JuggernautV5Shield.StaveT) * 0.5f;
                        foreach (var p in verts)
                        {
                            var q = st.InverseTransformPoint(m.MultiplyPoint3x4(p));
                            if (Mathf.Abs(q.x) < half.x && Mathf.Abs(q.y) < half.y && Mathf.Abs(q.z) < half.z + 0.15f) inside++;
                        }
                    }
                    Assert.AreEqual(0, inside, $"no body vertex inside a stave at {share:P0} of the hold");
                }
            }
            finally { Object.DestroyImmediate(baked); }
        }

        [Test]
        public void TheArmShield_GlowsRed_OnlyOnARicochetBlock()
        {
            var e = Boss(); var b = MakeBoss(e); var s = Shield(b);
            Block(e, true, 1f); Set(b, e); Run(b, 10);
            Assert.IsFalse(s.RicochetShown, "a plain block"); Assert.AreEqual(0f, s.FaceGlowNow);
            Block(e, true, 1f, ricochet: true); Set(b, e); Run(b, 10);
            Assert.IsTrue(s.RicochetShown, "a ricochet block"); Assert.Greater(s.FaceGlowNow, 0f);
        }

        [Test]
        public void TheArmShield_RicochetPulse_IsSteadyUnderReducedEffects()
        {
            var e = Boss(); var b = MakeBoss(e); var s = Shield(b); bool was = Hardlight.Runtime.Feel.FeelSettings.Reduced;
            try
            {
                Block(e, true, 1f, ricochet: true);
                Hardlight.Runtime.Feel.FeelSettings.Reduced = false; s.Animate(e, 1f / 60f, 1f); float full = s.FaceGlowNow;
                Hardlight.Runtime.Feel.FeelSettings.Reduced = true; s.Animate(e, 1f / 60f, 1f); float reduced = s.FaceGlowNow;
                Assert.Greater(full, BossView.V5RicochetFace, "a bolt pulses the face");
                Assert.AreEqual(BossView.V5RicochetFace, reduced, 1e-4f, "reduced effects: a steady glow, no flash");
            }
            finally { Hardlight.Runtime.Feel.FeelSettings.Reduced = was; }
        }

        [Test]
        public void TheArmShield_FoldsBack_FastAfterTheDrop()
        {
            var e = Boss(); var b = MakeBoss(e); var s = Shield(b);
            Block(e, true, 0.1f); Set(b, e); Run(b, 10); Assert.AreEqual(1f, s.Deploy);
            e.State = EState.Hunt; e.Guard = false; e.T = 0f; e.Weak = HlRoster.CoreTime; Set(b, e);
            Run(b, 3); Assert.That(s.Deploy, Is.InRange(0.01f, 0.99f), "it folds over a few frames, not in one");
            Run(b, Mathf.CeilToInt(JuggernautV5Shield.FoldTime * 60f)); Assert.AreEqual(0f, s.Deploy, "folded inside FoldTime, while the core is open");
            Assert.Less(Spread(b, s), 1f, "the staves are back on the rail");
        }

        [Test]
        public void TheArmShield_RidesTheForearm()
        {
            var e = Boss(); e.Vz = 6f; var b = MakeBoss(e); var s = Shield(b); var arm = b.V5View.ShieldArm;
            Assert.IsTrue(s.Root.IsChildOf(arm), "under the guard forearm's part bone");
            Run(b, 10); var a = arm.InverseTransformPoint(s.Rail.position); var w0 = s.Rail.position;
            Run(b, 20, 0.5f); var c = arm.InverseTransformPoint(s.Rail.position);
            Assert.Less(Vector3.Distance(a, c), 1e-3f, "fixed on the forearm");
            Assert.Greater(Vector3.Distance(w0, s.Rail.position), 0.2f, "and swinging with it as it walks");
        }

        [Test]
        public void TheWeakPointLabel_FollowsTheLensTheCameraSees()   // kr0 report d748db60
        {
            var b = MakeBoss(Boss()); var v = b.V5View; var cam = new GameObject("cam").AddComponent<Camera>();
            try
            {
                cam.transform.position = b.transform.position + b.transform.forward * 30f + Vector3.up * 10f;
                Assert.AreEqual(v.FrontLens, b.V5LensFacing(cam), "from in front: the chest lens");
                cam.transform.position = b.transform.position - b.transform.forward * 30f + Vector3.up * 10f;
                Assert.AreEqual(v.Skull, b.V5LensFacing(cam), "from behind: the back skull");
            }
            finally { Object.DestroyImmediate(cam.gameObject); }
        }

        [Test]
        public void TheOpenWeakPoint_ShowsItsRings_AndAnswersEachHit()   // kr0 report d748db60: "the weakpoint juice isn't showing"
        {
            var e = Boss(); var b = MakeBoss(e); var fx = b.V5WeakFx; Assert.IsNotNull(fx); bool was = Hardlight.Runtime.Feel.FeelSettings.Reduced;
            try
            {
                Hardlight.Runtime.Feel.FeelSettings.Reduced = false;
                Run(b, 5); Assert.IsFalse(fx.IrisShown, "shut: no ring");
                e.Weak = HlRoster.CoreTime; Set(b, e); Run(b, 20);
                Assert.AreEqual(1, fx.Opens, "the window opening is seen once"); Assert.IsTrue(fx.IrisShown, "the weak-point yellow ring is up");
                float shut = b.V5View.Skull.lossyScale.x;
                e.Hp -= 20f; Set(b, e); Run(b, 1);
                Assert.AreEqual(1, fx.Hits, "a hit on the open weak point"); Assert.Greater(fx.Kick, 0f, "kicks the lens");
                Assert.Greater(b.V5View.Skull.lossyScale.x, shut, "the lens swells on the hit");
                Run(b, 20); Assert.AreEqual(0f, fx.Kick, 1e-4f, "and settles");
                Hardlight.Runtime.Feel.FeelSettings.Reduced = true; e.Hp -= 20f; Set(b, e); Run(b, 1);
                Assert.AreEqual(0f, fx.Kick, "reduced effects: no kick");
                e.Weak = 0f; Set(b, e); Run(b, 40); Assert.IsFalse(fx.IrisShown, "the ring goes when the window shuts");
            }
            finally { Hardlight.Runtime.Feel.FeelSettings.Reduced = was; }
        }

        [Test]
        public void TheWeakPointLabel_PopsIn()   // kr0 report d748db60: a small pop as the window opens
        {
            Assert.AreEqual(0.4f, HlHud.WeakPopScale(0f), 1e-4f);
            Assert.Greater(HlHud.WeakPopScale(0.66f), 1.1f, "past full size");
            Assert.AreEqual(1f, HlHud.WeakPopScale(1f), 1e-4f, "and settles");
        }

        [Test]
        public void TheClips_MoveTheBones()
        {
            var e = Boss(); e.Vz = 6f; var b = MakeBoss(e); var v = b.V5View;
            Run(b, 20); var a = v.HandL.localRotation;
            Run(b, 20, 1f); var c = v.HandL.localRotation;
            Assert.Greater(Quaternion.Angle(a, c), 0.5f, "the walk loop poses the claw (the clip's paths bind to the bones)");
        }

        [Test]
        public void TheDronesHand_IsAV5ClawBone()
        {
            var v = MakeBoss(Boss()); var j = v.V5View;
            Assert.IsTrue(v.HeldAnchor == j.HandL || v.HeldAnchor == j.HandR);
        }

        [Test]
        public void ThePickedClip_TakesTheMixer()
        {
            var e = Boss(); var b = MakeBoss(e);
            e.State = EState.Slam; e.T = HlRoster.BossSlamTell * 0.5f; b.GetComponent<EnemyView>().Capture(e); Run(b, 30);
            Assert.AreEqual(Clip.PillarSlam, b.V5View.Current.Clip);
            Assert.AreEqual(1f, b.V5View.Weight(Clip.PillarSlam), 1e-3f, "crossfaded in");
            Assert.AreEqual(0f, b.V5View.Weight(Clip.Walk), 1e-3f, "and the walk out");
        }

        [Test]
        public void Galloping_TheGallopTakesTheMixer()
        {
            var e = Boss(); e.Vz = JuggernautV5View.RunRef; var b = MakeBoss(e);
            b.GetComponent<EnemyView>().Capture(e); Run(b, 30);
            Assert.AreEqual(Clip.Gallop, b.V5View.Current.Clip);
            Assert.AreEqual(1f, b.V5View.Weight(Clip.Gallop), 1e-3f, "our Gallop is in the build and has the mixer");
            Assert.AreEqual(0f, b.V5View.Weight(Clip.Run), 1e-3f);
        }

        // The Gallop clip on a bare instance of the model (model units, soles at 0): the skin baked at every frame of the loop.
        static (GameObject go, SkinnedMeshRenderer smr, AnimationClip clip) GallopModel()
        {
            Assert.IsTrue(JuggernautV5View.Load(out var prefab, out var clips));
            var clip = clips[(int)Clip.Gallop]; Assert.IsNotNull(clip, "the build has the Gallop");
            var go = Object.Instantiate(prefab); go.transform.position = Vector3.zero; go.transform.rotation = Quaternion.identity; go.transform.localScale = Vector3.one;
            return (go, go.GetComponentInChildren<SkinnedMeshRenderer>(true), clip);
        }

        [Test]
        public void TheGallop_PlantsKnucklesAndSoles_OnTheFloor_NeverThrough()
        {
            var (go, smr, clip) = GallopModel();
            try
            {
                // each limb's vertices by the bone that carries them: a claw (its wrist and finger bones), a foot (its foot parts)
                var bones = smr.bones; var mesh = smr.sharedMesh; var bw = mesh.boneWeights;
                int Limb(string n)
                {
                    n = n.Substring(n.LastIndexOf(':') + 1);
                    if (n.StartsWith("JUG_V3_L_") && !n.StartsWith("JUG_V3_L_Leg")) return 0;
                    if (n.StartsWith("JUG_V3_R_") && !n.StartsWith("JUG_V3_R_Leg")) return 1;
                    if (n.StartsWith("PART_JUG_L_Foot") || n.StartsWith("PART_JUG_L_Ankle") || n.StartsWith("PART_JUG_L_HeelDetail")) return 2;
                    if (n.StartsWith("PART_JUG_R_Foot") || n.StartsWith("PART_JUG_R_Ankle") || n.StartsWith("PART_JUG_R_HeelDetail")) return 3;
                    return -1;
                }
                var limbOf = new int[bones.Length]; for (int i = 0; i < bones.Length; i++) limbOf[i] = bones[i] != null ? Limb(bones[i].name) : -1;
                var baked = new Mesh(); var lowest = new float[] { 9f, 9f, 9f, 9f }; float floor = 9f; string floorAt = "";
                int frames = Mathf.RoundToInt(clip.length * 24f);   // authored at 24 fps (the importer resamples the curves)
                Assert.That(frames, Is.InRange(16, 20), "16 to 20 frames a loop");
                for (int f = 0; f < frames; f++)
                {
                    clip.SampleAnimation(go, f / 24f);
                    smr.BakeMesh(baked, true);   // the renderer's scale baked in: place with its position and rotation only
                    var v = baked.vertices; var m = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
                    var low = new float[] { 9f, 9f, 9f, 9f };
                    for (int i = 0; i < v.Length; i++)
                    {
                        float y = m.MultiplyPoint3x4(v[i]).y;
                        if (y < floor) { floor = y; floorAt = "frame " + f + ", bone " + (bones[bw[i].boneIndex0] != null ? bones[bw[i].boneIndex0].name : "?"); }
                        int l = bw[i].weight0 > 0.3f ? limbOf[bw[i].boneIndex0] : -1;
                        if (l >= 0) low[l] = Mathf.Min(low[l], y);
                    }
                    for (int l = 0; l < 4; l++) lowest[l] = Mathf.Min(lowest[l], low[l]);
                }
                Object.DestroyImmediate(baked);
                const float Touch = 0.004f;   // model units (the model is 1.423 tall): 5 cm on the 16 m boss
                Assert.GreaterOrEqual(floor, -Touch, "nothing sinks through the floor at any frame (lowest: " + floorAt + ")");
                string[] names = { "left knuckles", "right knuckles", "left sole", "right sole" };
                for (int l = 0; l < 4; l++) Assert.LessOrEqual(lowest[l], Touch, names[l] + " plant on the floor");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void TheGallop_LoopCloses()
        {
            var (go, smr, clip) = GallopModel();
            try
            {
                var ts = go.GetComponentsInChildren<Transform>(true);
                clip.SampleAnimation(go, 0f);
                var p0 = new Vector3[ts.Length]; var r0 = new Quaternion[ts.Length];
                for (int i = 0; i < ts.Length; i++) { p0[i] = ts[i].localPosition; r0[i] = ts[i].localRotation; }
                clip.SampleAnimation(go, clip.length);
                for (int i = 0; i < ts.Length; i++)
                {
                    Assert.Less(Vector3.Distance(p0[i], ts[i].localPosition), 1e-3f, ts[i].name + " moves across the seam");
                    Assert.Less(Quaternion.Angle(r0[i], ts[i].localRotation), 0.1f, ts[i].name + " turns across the seam");
                }
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void Standing_PlaysTheIdleClip_WithNoBob()
        {
            var b = MakeBoss(Boss()); Run(b, 30);
            Assert.AreEqual(1f, b.V5View.Weight(Clip.Idle), 1e-3f, "the delivered Idle has the mixer");
            Assert.AreEqual(0f, b.V5View.Model.transform.localPosition.y, 1e-6f, "the held-frame bob is only for a build without the Idle");
        }

        [Test]
        public void TheR12Switch_ShowsTheTripoBodyAgain()
        {
            var b = MakeBoss(Boss());
            BossView.V5 = false;
            Assert.IsFalse(b.V5Showing); Assert.IsFalse(b.V5View.Root.gameObject.activeSelf); Assert.IsTrue(b.Body.Root.gameObject.activeSelf);
            BossView.V5 = true;
            Assert.IsTrue(b.V5Showing);
        }

        [Test]
        public void ALensInsideTheBodysBox_NeverBlanksTheSkin()
        {
            var e = Boss(); var b = MakeBoss(e); var v = b.GetComponent<EnemyView>(); var skin = b.V5View.Skin;
            var was = EnemyView.LensAt;
            try
            {
                var box = skin.bounds;
                EnemyView.LensAt = box.center + new Vector3(box.extents.x * 0.3f, 0f, 0f);   // between an arm and the torso, inside the skin's inner box
                v.Render(1f);
                Assert.IsFalse(skin.forceRenderingOff, "the one skin is the whole boss: it stays drawn");
            }
            finally { EnemyView.LensAt = was; v.Render(1f); }
        }

        // ---- the move table (JuggernautV5View.Choose): one rule each

        static JuggernautV5View.Pick Pick(Enemy e, EState prev = EState.Hunt, bool released = false, float off = 0f) => JuggernautV5View.Choose(e, prev, released, off);

        [Test] public void Standing_LoopsTheIdle_AtItsOwnPace() { var p = Pick(Boss()); Assert.AreEqual(Clip.Idle, p.Clip); Assert.IsTrue(p.Idle); Assert.IsTrue(p.Loop); Assert.AreEqual(1f, p.Rate, 1e-3f); }
        [Test] public void Walking_LoopsTheWalk_AtTheSimsPace() { var e = Boss(); e.Vz = JuggernautV5View.WalkRef; var p = Pick(e); Assert.AreEqual(Clip.Walk, p.Clip); Assert.IsTrue(p.Loop); Assert.AreEqual(1f, p.Rate, 1e-3f); }
        // kr0 report e726febb ("the juggernaut is not running like a gorilla"): the gallop and the charge play our knuckle Gallop
        [Test] public void Galloping_LoopsTheGallop_AtTheSimsPace() { var e = Boss(); e.Vz = JuggernautV5View.RunRef; var p = Pick(e); Assert.AreEqual(Clip.Gallop, p.Clip); Assert.IsTrue(p.Loop); Assert.AreEqual(1f, p.Rate, 1e-3f); }
        [Test] public void TheCharge_LoopsTheFunnyRun_AtItsOwnPace()
        {
            var e = Boss(); e.State = EState.Charge; e.Vz = 13.8f; e.T = 1f; var p = Pick(e);
            Assert.AreEqual(Clip.Run16, p.Clip, "kr0 2026-12-09: the charge is the modeler's funny run"); Assert.IsTrue(p.Loop);
            Assert.AreEqual(13.8f / JuggernautV5View.Run16Ref, p.Rate, 0.02f, "playback x the charge speed over the run's own ground speed");
        }
        [Test]
        public void WithTheFunnyChargeOff_TheChargeLoopsTheGallop()
        {
            bool was = JuggernautV5View.FunnyCharge; JuggernautV5View.FunnyCharge = false;
            try { var e = Boss(); e.State = EState.Charge; e.Vz = 13.8f; e.T = 1f; var p = Pick(e); Assert.AreEqual(Clip.Gallop, p.Clip); Assert.Greater(p.Rate, 1.5f); }
            finally { JuggernautV5View.FunnyCharge = was; }
        }
        [Test]
        public void WithTheGallopSwitchOff_TheGallopAndChargeRunUpright()
        {
            bool was = JuggernautV5View.GallopOn; JuggernautV5View.GallopOn = false;
            try
            {
                var e = Boss(); e.Vz = 8.1f; Assert.AreEqual(Clip.Run, Pick(e).Clip);
                bool funny = JuggernautV5View.FunnyCharge; JuggernautV5View.FunnyCharge = false;
                try { e.State = EState.Charge; e.T = 1f; Assert.AreEqual(Clip.Run, Pick(e).Clip); }
                finally { JuggernautV5View.FunnyCharge = funny; }
            }
            finally { JuggernautV5View.GallopOn = was; }
        }
        [Test] public void TheChargesTell_PlaysTheChargeClip() { var e = Boss(); e.State = EState.Tell; e.T = HlRoster.BossTell; Assert.AreEqual(Clip.Charge, Pick(e).Clip); }
        [Test] public void TheBlock_WithPlates_PlaysTheBlockClip() { var e = Boss(); e.State = EState.Block; e.Guard = true; e.T = 1f; Assert.AreEqual(Clip.Block, Pick(e).Clip); }
        [Test]
        public void TheBlock_WithTheDome_PlaysTheSumoBlock_TellThenHold()
        {
            JuggernautV5View.DomeBlock = true;
            var e = Boss(); e.State = EState.Block; e.Guard = false; e.T = HlRoster.BlockTell;
            var p = Pick(e); Assert.AreEqual(Clip.SumoBlock, p.Clip); Assert.AreEqual(0f, p.U, 1e-3f, "the tell starts at the clip's start");
            e.T = 0.01f; Assert.AreEqual(JuggernautV5View.SumoGuard, Pick(e).U, 0.01f, "the tell ends at the guard");
            e.Guard = true; e.T = HlRoster.BlockHold; Assert.AreEqual(JuggernautV5View.SumoGuard, Pick(e).U, 1e-3f, "the hold starts at the guard");
            e.T = 0.01f; Assert.AreEqual(JuggernautV5View.SumoRelease, Pick(e).U, 0.01f, "and braces until the release");
        }
        [Test] public void TheGrab_PlaysGrabThrow() { var e = Boss(); e.State = EState.Grab; e.T = HlRoster.GrabTime; Assert.AreEqual(Clip.GrabThrow, Pick(e).Clip); }
        [Test] public void ASlamsRecover_PlaysTheSlamsTail() { var e = Boss(); e.State = EState.Recover; e.T = HlRoster.BossRecover; var p = Pick(e, EState.Slam); Assert.AreEqual(Clip.PillarSlam, p.Clip); Assert.GreaterOrEqual(p.U, 0.6f); }
        [Test] public void AShutOff_PlaysShutOff_OverItsLength() { var e = Boss(); e.Off = 1f; var p = Pick(e, off: 2f); Assert.AreEqual(Clip.ShutOff, p.Clip); Assert.AreEqual(0.5f, p.U, 1e-3f); }
        [Test] public void TheDeckRearUp_StretchesOverDeckSmashTell() { var e = Boss(); e.State = EState.Smash; e.DeckStep = Raid.DeckTell; e.T = HlRoster.DeckSmashTell; var p = Pick(e); Assert.AreEqual(Clip.GroundSmash, p.Clip); Assert.AreEqual(0f, p.U, 1e-4f); }
        [Test] public void RidingTheDeckSpan_BracesInLand() { var e = Boss(); e.State = EState.Recover; e.DeckStep = Raid.DeckRide; e.T = 1f; Assert.AreEqual(Clip.Land, Pick(e, EState.Smash).Clip); }
        [Test] public void TheDeckLanding_PlaysLand() { var e = Boss(); e.State = EState.Recover; e.DeckStep = Raid.DeckLanded; e.T = HlRoster.BossRecover; Assert.AreEqual(Clip.Land, Pick(e, EState.Smash).Clip); }
        [Test] public void AStagger_PlaysStagger() { var e = Boss(); e.Stag = HlTune.StaggerTime; Assert.AreEqual(Clip.Stagger, Pick(e).Clip); }

        [Test]
        public void ATell_StretchesItsSegment_OverTheSimsTimer()
        {
            var e = Boss(); e.State = EState.Slam;
            e.T = HlRoster.BossSlamTell; Assert.AreEqual(0f, Pick(e).U, 1e-4f, "the clip starts as the tell does");
            e.T = 0f; Assert.AreEqual(0.6f, Pick(e).U, 1e-4f, "and reaches the blow as the tell ends");
        }
    }
}
