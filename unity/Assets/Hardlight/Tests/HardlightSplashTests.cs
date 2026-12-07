using System.Linq;
using Hardlight.Runtime;
using Hardlight.Runtime.Feel;
using Hardlight.Runtime.Ui;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Hardlight.Tests
{
    // The animated drop splash (ASSET-055 r10 underpass, r12 smelter-row and freight-yard; kr0 2026-11-21 "build the splash"): the layers load
    // through the refs assets, the game variant of each sequence.json drives the beats, the end state is the landed canon frame with every UI
    // layer at rest, a skip shows that end state, reduced effects only fade, and the words match the art package. One rule per test.
    public class HardlightSplashTests
    {
        static readonly string[] Scenes = { "underpass", "smelter-row", "freight-yard" };
        bool reducedWas;

        [SetUp] public void Save() { reducedWas = FeelSettings.Reduced; }
        [TearDown] public void Restore() { FeelSettings.Reduced = reducedWas; }

        static OpStamp Step(int op, int step) { var d = Ops.Get(op); return new OpStamp { OpId = op, Step = step, Kind = d.Route[step], Alert = d.Alert }; }
        static SplashSequence Seq(string scene) => SplashScene.Get(scene).Seq;

        [Test]
        public void LoadHold_LiftsWhenDressed_OrAfterTheCap()
        {
            Assert.IsFalse(HlGame.LoadHoldDone(false, 1), "still building: the splash stays");
            Assert.IsTrue(HlGame.LoadHoldDone(true, 1), "dressing built: lift");
            Assert.IsTrue(HlGame.LoadHoldDone(false, HlGame.MaxHoldFrames), "never stuck on a build that does not come");
        }

        [Test]
        public void EveryScene_LoadsItsLayersThroughItsRefsAsset_FromArtNotResources()
        {
            foreach (var name in Scenes)
            {
                var sc = SplashScene.Get(name);
                Assert.IsNotNull(sc, name);
                foreach (var t in new[] { sc.Plate, sc.Breaker, sc.Dust }) Assert.IsNotNull(t, name);
                Assert.IsNotNull(sc.Sequence, name); Assert.IsNotNull(sc.DustBox, name);
                Assert.GreaterOrEqual(sc.Plate.width, 1920, name + ": the plate at full resolution");
                StringAssert.StartsWith("Assets/Hardlight/Art/Splash/" + name + "/", UnityEditor.AssetDatabase.GetAssetPath(sc.Plate), "the 2 MB rule: plates live outside Resources");
                if (name == "underpass") { Assert.IsNotNull(sc.Rest, "r10: the canon pixels between the limbs"); Assert.IsNull(sc.Canon); }
                else { Assert.IsNotNull(sc.Canon, name + ": r12 fades the canon in"); Assert.IsNull(sc.Rest); }
            }
        }

        [Test]
        public void EverySequence_PlaysTheGameVariant_AtTheSplashsHold()
        {
            foreach (var name in Scenes)
            {
                var q = Seq(name);
                Assert.AreEqual(DropSplash.Hold, q.Duration, 1e-4f, name);
                Assert.AreEqual(0.45f, q.FallStart, 1e-4f, name); Assert.AreEqual(0.15f, q.FallDur, 1e-4f, name); Assert.AreEqual(0.6f, q.Impact, 1e-4f, name);
                CollectionAssert.AreEquivalent(SplashPlayer.Layers, q.Timeline.Select(l => l.Id), name);
            }
        }

        [Test]
        public void TheBeats_RunPlateThenFallThenImpactThenUi()
        {
            foreach (var name in Scenes)
            {
                var q = Seq(name);
                var open = SplashPlayer.At(q, 0.2f, false);
                Assert.IsFalse(open.BreakerOn, name + ": the plate alone first"); Assert.AreEqual(1f, open.Dark, name + ": in the dark");
                var fall = SplashPlayer.At(q, q.FallStart + q.FallDur * 0.5f, false);
                Assert.IsTrue(fall.Falling, name); Assert.Less(fall.Dy, 0f, name + ": above its feet"); Assert.Greater(fall.AfterAlpha, 0f, name); Assert.AreEqual(0f, fall.DustAlpha, name);
                var hit = SplashPlayer.At(q, q.Impact + 0.01f, false);
                Assert.IsFalse(hit.Falling, name); Assert.AreEqual(0f, hit.Dy, name); Assert.AreEqual(0f, hit.Dark, name + ": the darkness cuts away at impact");
                Assert.Greater(hit.Flash, 0f, name); Assert.Greater(hit.Lens, 0f, name); Assert.Greater(hit.DustAlpha, 0f, name); Assert.AreNotEqual(0f, hit.ShakeX + hit.ShakeY, name);
                foreach (var l in q.Timeline) Assert.Greater(l.Start, q.Impact, name + ": " + l.Id + " comes in after the landing");
                float frame = q.LayerOf("frame").Start, op = q.LayerOf("op").Start, nm = q.LayerOf("name").Start, c1 = q.LayerOf("card1").Start, c3 = q.LayerOf("card3").Start, job = q.LayerOf("job").Start;
                Assert.That(frame < op && op < nm && nm < c1 && c1 < c3 && c3 < job, name + ": frame, op line, name, cards, then the job and the button");
            }
        }

        [Test]
        public void TheEndState_IsTheLandedCanonFrame_WithEveryUiLayerAtRest()
        {
            foreach (var name in Scenes)
            {
                var q = Seq(name); var f = SplashPlayer.At(q, DropSplash.Hold, false);
                Assert.AreEqual(0f, f.Dy, name); Assert.AreEqual(1f, f.Sx, 0.01f, name); Assert.AreEqual(1f, f.Sy, 0.01f, name + ": the squash has settled");
                Assert.AreEqual(0f, f.Dark, name); Assert.AreEqual(0f, f.Flash, name); Assert.AreEqual(0f, f.Lens, name); Assert.AreEqual(0f, f.ShakeX, name); Assert.AreEqual(0f, f.ShakeY, name);
                if (name == "underpass") Assert.AreEqual(1f, f.RestAlpha, name + ": the canon pixels back between the limbs");
                else { Assert.AreEqual(1f, f.CanonAlpha, name + ": the canon has taken over"); Assert.AreEqual(0f, f.FxAlpha, name); }
                for (int i = 0; i < SplashPlayer.Layers.Length; i++)
                {
                    var p = f.Ui[i]; var l = q.LayerOf(SplashPlayer.Layers[i]);
                    Assert.AreEqual(1f, p.Opacity, 1e-4f, name + " " + l.Id); Assert.AreEqual(0f, p.X, 1e-3f, l.Id); Assert.AreEqual(0f, p.Y, 1e-3f, l.Id);
                    Assert.AreEqual(1f, p.Scale, 1e-4f, l.Id); Assert.AreEqual(l.RestRot, p.Rot, 1e-4f, l.Id);
                }
                Assert.AreEqual(1f, f.Bar, name);
            }
        }

        [Test]
        public void ASkip_ShowsTheEndState()
        {
            var s = DropSplash.Create(null);
            try
            {
                s.gameObject.SetActive(true); s.Fill(Step(2, 2), 3, null); s.Seek(1.2f);
                Assert.Less(s.Frame.Ui[0].Opacity + s.Frame.Ui[7].Opacity, 2f, "mid-sequence: the drop button is not in yet");
                s.SkipToEnd();
                Assert.GreaterOrEqual(s.T, DropSplash.Hold);
                Assert.IsTrue(s.Frame.Ui.All(p => p.Opacity >= 1f), "every UI layer is on");
                Assert.AreEqual(1f, s.Picture.Canon.color.a, 1e-4f, "the canon still"); Assert.IsFalse(s.Picture.Darkness.gameObject.activeSelf);
            }
            finally { Object.DestroyImmediate(s.gameObject); }
        }

        [Test]
        public void ReducedEffects_HasNoShakeFlashOrAfterimages_TheLayersJustFade()
        {
            foreach (var name in Scenes)
            {
                var q = Seq(name);
                for (float t = 0f; t <= DropSplash.Hold; t += 0.01f)
                {
                    var f = SplashPlayer.At(q, t, true);
                    Assert.AreEqual(0f, f.ShakeX, name); Assert.AreEqual(0f, f.ShakeY, name); Assert.AreEqual(q.PlateScale, f.Zoom, name);
                    Assert.AreEqual(0f, f.Flash, name); Assert.AreEqual(0f, f.Lens, name); Assert.AreEqual(0f, f.AfterAlpha, name);
                    Assert.AreEqual(0f, f.Dy, name); Assert.AreEqual(1f, f.Sx, name); Assert.AreEqual(1f, f.Sy, name);
                    Assert.Less(f.RingQ, 0f, name); Assert.Less(f.ChipQ, 0f, name);
                    foreach (var p in f.Ui) { Assert.AreEqual(0f, p.X, name); Assert.AreEqual(0f, p.Y, name); Assert.AreEqual(1f, p.Scale, name); }
                }
                Assert.Greater(SplashPlayer.At(q, q.Impact, true).Dark, 0f, name + ": the darkness fades rather than cuts");
            }
        }

        [Test]
        public void TheOpLine_MatchesTheArtPackagesWords()
        {
            Assert.AreEqual("OP 1 · FIRST LIGHT", DropSplash.OpLine(Step(1, 0)), "kr0 2026-12-02: op 1 step 1 is the First Light mission");
            Assert.AreEqual(Seq("smelter-row").Op, DropSplash.OpLine(Step(2, 0)));
            Assert.AreEqual(Seq("freight-yard").Op, DropSplash.OpLine(Step(2, 2)));
        }

        [Test]
        public void TheDropButton_NamesTheMissionType()
        {
            Assert.AreEqual("DROP IN · FIRST LIGHT", SplashWords.DropButton(Step(1, 0)), "kr0 2026-12-02: First Light");
            Assert.AreEqual(Seq("underpass").DropButton, SplashWords.DropButton(Step(1, 2)), "the Undercity's Uplink raid");
            Assert.AreEqual(Seq("smelter-row").DropButton, SplashWords.DropButton(Step(2, 0)));
            Assert.AreEqual(Seq("freight-yard").DropButton, SplashWords.DropButton(Step(2, 2)));
            Assert.AreEqual("DROP IN", SplashWords.DropButton(OpStamp.None), "outside an op");
        }

        [Test]
        public void TheJobLine_IsPerMissionType()
        {
            Assert.AreEqual(Seq("smelter-row").Job, SplashWords.Job(StepKind.Convoy));
            Assert.AreEqual(Seq("freight-yard").Job, SplashWords.Job(StepKind.Strike));
            Assert.AreEqual(TipText.BriefingLine, SplashWords.Job(StepKind.Uplink), "the Uplink raid keeps the tip's line");
            Assert.AreEqual(SplashWords.Liberation, SplashWords.Job(StepKind.Liberation), "GDD-D208: a Liberation names its zone, no boss");
            Assert.AreEqual(SplashWords.FirstLight, SplashWords.Job(StepKind.FirstLight), "kr0 2026-12-02: First Light's job is the cameras, the drones, then the zone");
            StringAssert.Contains("four cameras", SplashWords.FirstLight); StringAssert.Contains("three waves", SplashWords.FirstLight);
            StringAssert.Contains("three waves", SplashWords.MissionInfo(StepKind.FirstLight)); StringAssert.DoesNotContain("five", SplashWords.MissionInfo(StepKind.FirstLight).ToLowerInvariant());
        }

        // GDD-D185 (6): each card shows its modifier's name and its line; GDD-D236: no contract card, its slot is the MISSION card (kr0 2026-12-01)
        [Test]
        public void TheSplashCards_ShowEveryConditionAndTwist_WithItsLine_AndNoContract()
        {
            var rules = RulesProfile.Default; var s = DropSplash.Create(null);
            try
            {
                foreach (Condition cd in MissionMods.Conditions) foreach (Twist t in MissionMods.Twists)   // Twist.None and Condition.None hide the card
                {
                    var plan = new LevelPlan { Level = 3, Condition = cd, Twist = t };
                    s.Fill(Step(1, 0), 1, plan, BossKind.Juggernaut, rules);
                    Assert.IsTrue(s.LayerNodes[3].gameObject.activeSelf, "the MISSION card in the old contract slot");
                    Assert.IsNotEmpty(s.Mission.text, "First Light's name");
                    Assert.AreEqual(SplashWords.MissionInfo(StepKind.FirstLight), s.MissionLine.text);
                    Assert.IsFalse(s.GetComponentsInChildren<UnityEngine.UI.Text>(true).Any(x => x.text.ToUpperInvariant().Contains("CONTRACT")));
                    Assert.AreEqual(LevelPlan.Name(cd), s.Condition.text);
                    Assert.AreEqual(LevelPlan.Desc(cd), s.ConditionLine.text); Assert.IsNotEmpty(s.ConditionLine.text);
                    Assert.AreEqual(SplashWords.TwistName(t), s.Twist.text);
                    Assert.AreEqual(LevelPlan.Desc(t), s.TwistLine.text); Assert.IsNotEmpty(s.TwistLine.text);
                }
            }
            finally { Object.DestroyImmediate(s.gameObject); }
        }

        // kr0 2026-12-01: "instead of slapping a contract on the splashscreen, slap info about the mission"
        [Test]
        public void TheMissionCard_NamesTheMissionType_AndSaysHowItRuns()
        {
            var s = DropSplash.Create(null);
            try
            {
                foreach (var (op, step, kind) in new[] { (1, 2, StepKind.Uplink), (2, 0, StepKind.Convoy), (2, 2, StepKind.Strike) })
                {
                    s.Fill(Step(op, step), 3, null);
                    Assert.AreEqual(OpFlow.Name(kind), s.Mission.text, kind.ToString());
                    Assert.AreEqual(SplashWords.MissionInfo(kind), s.MissionLine.text); Assert.IsNotEmpty(s.MissionLine.text);
                    StringAssert.DoesNotContain("boss", s.MissionLine.text.ToLowerInvariant(), "kr0: never the word boss on screen");
                }
                s.Fill(Step(1, 0), 3, null); Assert.AreEqual(OpFlow.Name(StepKind.FirstLight), s.Mission.text, "kr0 2026-12-02: op 1 step 0 is the First Light mission");
                StringAssert.Contains("Warden", SplashWords.MissionInfo(StepKind.Uplink, BossKind.Warden));
            }
            finally { Object.DestroyImmediate(s.gameObject); }
        }

        [Test]
        public void TheTwistCard_IsShownOnAnUplinkRaid_ButHiddenOnAConvoyAndASabotage()
        {
            var s = DropSplash.Create(null);
            try
            {
                var plan = new LevelPlan { Level = 2, Condition = Condition.Reinforced, Twist = Twist.DeeperInsertion };   // GDD-D215: no roll draws one now; the view rule stays
                s.Fill(Step(1, 2), 3, plan); Assert.IsTrue(s.TwistShown, "an Uplink raid");
                s.Fill(Step(1, 0), 3, plan); Assert.IsFalse(s.TwistShown, "First Light, a Liberation, has no twist (GF-6)");
                s.Fill(Step(2, 0), 3, plan); Assert.IsFalse(s.TwistShown, "a Convoy has no twist");
                s.Fill(Step(2, 2), 3, plan); Assert.IsFalse(s.TwistShown, "a Sabotage has no twist");
                s.Fill(OpStamp.None, 3, plan); Assert.IsTrue(s.TwistShown, "no op: the climb's Uplink raid");
            }
            finally { Object.DestroyImmediate(s.gameObject); }
        }

        // GDD-D215 (kr0 2026-11-30): no condition and no twist for now: the splash shows neither card, never an empty one
        [Test]
        public void TheSplash_HidesTheConditionAndTwistCards_WhenThePlanHasNone()
        {
            var s = DropSplash.Create(null);
            try
            {
                var none = new LevelPlan { Level = 2, Condition = Condition.None, Twist = Twist.None };
                s.Fill(Step(1, 2), 3, none); Assert.IsFalse(s.ConditionShown, "no condition card"); Assert.IsFalse(s.TwistShown, "no twist card");
                s.Fill(Step(1, 2), 3, new LevelPlan { Level = 2, Condition = Condition.HeatWave, Twist = Twist.None });
                Assert.IsTrue(s.ConditionShown, "a drawn condition still shows its card");
            }
            finally { Object.DestroyImmediate(s.gameObject); }
        }

        [Test]
        public void TheSplash_LettersTheScenesWords_OnScreen()
        {
            var s = DropSplash.Create(null);
            try
            {
                s.Fill(Step(2, 2), 3, LevelPlan.For(3, 2));
                Assert.AreEqual("freight-yard", s.Picture.Scene.name, "Sabotage drops into the freight yard");
                Assert.AreEqual("OP 2 · SABOTAGE", s.Level.text); Assert.AreEqual("FOUNDRY BELT", s.District.text);
                Assert.AreEqual(SplashWords.Sabotage, s.Job.text); Assert.AreEqual("DROP IN · SABOTAGE", s.DropLabel.text);
                Assert.IsFalse(s.TwistShown, "Sabotage: no twist card");
                Assert.AreEqual(0, s.GetComponentsInChildren<Button>(true).Length, "nothing to click: it drops in by itself");
            }
            finally { Object.DestroyImmediate(s.gameObject); }
        }

        [Test]
        public void TheFallLayers_SitUnderThePicturesMask()
        {
            var s = DropSplash.Create(null);
            try
            {
                s.Fill(Step(1, 0), 1, null);
                var mask = s.Picture.Clip.GetComponent<RectMask2D>(); Assert.IsNotNull(mask);
                Assert.IsTrue(s.Picture.Breaker.transform.IsChildOf(s.Picture.Clip), "the Breaker never draws on the dark band");
                Assert.IsTrue(s.Picture.Dust.transform.IsChildOf(s.Picture.Clip));
                Assert.AreEqual(Seq("underpass").ClipBottom, s.Picture.Clip.sizeDelta.y, 1e-3f);
            }
            finally { Object.DestroyImmediate(s.gameObject); }
        }

        [Test]
        public void ACardPops_WithItsOvershoot()
        {
            var l = Seq("smelter-row").LayerOf("card1");
            Assert.AreEqual(1.1f, SplashPlayer.Pose(l, l.Start + 0.7f * l.Dur, false).Scale, 1e-3f, "0.6 to 1.1 at 70%, back to 1");
            Assert.AreEqual(0.6f, SplashPlayer.Pose(l, l.Start + 1e-5f, false).Scale, 1e-2f);
        }

        [Test]
        public void TheUplinkJob_NamesTheBossTheRaidMeets()
        {
            Assert.AreEqual(BossKind.Juggernaut, SplashWords.UplinkBoss(null), "default rules: the Juggernaut");
            Assert.AreEqual(BossKind.Juggernaut, SplashWords.UplinkBoss(RulesProfile.Default));
            Assert.AreEqual(BossKind.Warden, SplashWords.UplinkBoss(RulesProfile.WardenUplink), "GDD-D133's switch on");
            StringAssert.Contains("Juggernaut", SplashWords.Job(StepKind.Uplink, BossKind.Juggernaut));
            StringAssert.Contains("Warden", SplashWords.Job(StepKind.Uplink, BossKind.Warden));
        }

        // GDD-D187: the Foundry Uplink's spec asks for the Warden, so its splash names the Warden; First Light's (no spec) still the Juggernaut.
        [Test]
        public void TheFoundryUplinkSplash_NamesTheWarden()
        {
            var foundry = Step(2, Ops.Get(2).Route.Length - 1);
            Assert.AreEqual(StepKind.Uplink, foundry.Kind);
            Assert.AreEqual(BossKind.Warden, SplashWords.UplinkBoss(null, OpFlow.SpecFor(foundry)));
            StringAssert.Contains("Warden", SplashWords.Job(foundry.Kind, SplashWords.UplinkBoss(null, OpFlow.SpecFor(foundry))));
            Assert.AreEqual(BossKind.Juggernaut, SplashWords.UplinkBoss(null, OpFlow.SpecFor(Step(1, 2))), "the Undercity's Uplink raid: the Juggernaut");
        }

        [Test]
        public void NoSplashString_SaysBoss()
        {
            var words = new System.Collections.Generic.List<string> { SplashWords.DropButton(OpStamp.None), DropSplash.OpLine(OpStamp.None), TipText.BriefingLine };
            foreach (var op in new[] { 1, 2 }) for (int i = 0; i < Ops.Get(op).Route.Length; i++) { var st = Step(op, i); words.Add(DropSplash.OpLine(st)); words.Add(SplashWords.DropButton(st)); words.Add(DropSplash.Title(st)); }
            foreach (StepKind k in System.Enum.GetValues(typeof(StepKind))) foreach (BossKind b in System.Enum.GetValues(typeof(BossKind))) words.Add(SplashWords.Job(k, b));
            foreach (Twist t in System.Enum.GetValues(typeof(Twist))) words.Add(SplashWords.TwistName(t));
            var s = DropSplash.Create(null);
            try
            {
                foreach (var st in new[] { Step(1, 0), Step(2, 0), Step(2, 2), Step(2, 4), OpStamp.None })
                    foreach (BossKind b in System.Enum.GetValues(typeof(BossKind)))
                    {
                        s.Fill(st, 5, LevelPlan.For(5, 2), b);
                        foreach (var t in s.GetComponentsInChildren<Text>(true)) words.Add(t.text);
                    }
            }
            finally { Object.DestroyImmediate(s.gameObject); }
            foreach (var w in words) StringAssert.DoesNotContain("BOSS", (w ?? "").ToUpperInvariant(), "kr0: \"boss\" is never on screen: " + w);
        }

        [Test]
        public void TheTwistCard_UsesTheShortNames()
        {
            Assert.AreEqual("Deeper insertion", SplashWords.TwistName(Twist.DeeperInsertion));
            Assert.AreEqual("Wave 4 elsewhere", SplashWords.TwistName(Twist.Wave5Elsewhere));
            Assert.AreEqual("Elite on wave 4", SplashWords.TwistName(Twist.Wave4Elite));
        }
    }
}
