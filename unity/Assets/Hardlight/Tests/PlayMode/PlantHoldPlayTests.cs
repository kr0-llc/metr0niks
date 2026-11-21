using System.Collections;
using Hardlight.Gen;
using Hardlight.Runtime;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Hardlight.Tests
{
    // The Strike's plant hold and the pickup hold through the real keyboard (GDD-D129): E is the Uplink's hold key, read by HlInput as PilotInput.Use,
    // and the Strike reads the same bit (no new input). The raid is built in the test (the scene's op flow plays a Strike as an Uplink raid until
    // slice 6a wires RaidSpec), so this drives HlInput.Read against a Foundry Strike raid directly. Cannot run in the cloud thread: the verifier runs it in the Editor.
    public class PlantHoldPlayTests : InputTestFixture
    {
        Keyboard kb;
        UnityEngine.GameObject camGo;

        // HlInput.Read aims through the chase camera (a null one threw in these tests from the start, release pass 2026-11-18): give it a bare one.
        HlInput NewInput()
        {
            camGo = new UnityEngine.GameObject("PlantHoldCam");
            var cam = camGo.AddComponent<UnityEngine.Camera>();
            var chase = camGo.AddComponent<ChaseCamera>(); chase.Cam = cam;
            return new HlInput { Chase = chase };
        }

        public override void TearDown()
        {
            if (camGo != null) UnityEngine.Object.DestroyImmediate(camGo);
            base.TearDown();
        }

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<UnityEngine.InputSystem.Mouse>();
            kb = InputSystem.AddDevice<Keyboard>();
        }

        static Raid MakeStrike()
        {
            var spec = RaidSpec.Uplink(2).With(s => { s.Kind = RaidKind.Strike; s.Profile = ProfileId.FoundryBelt; s.Rule = RaidRule.FurnaceDraft; });
            var r = new Raid(spec, 77, 1, true, 4);
            r.Mechs[0].Armor = r.Mechs[0].MaxArmor = 1e6f;
            r.Step(null); r.ClearEnemies();
            return r;
        }

        // Steps the raid n ticks with the keyboard read through HlInput each tick.
        static void Tick(Raid r, HlInput input, int n) { for (int i = 0; i < n; i++) r.Step(new[] { input.Read(r, 0) }); }

        [Test]
        public void HoldingE_NearASupport_PlantsAfterPlantHold_AndLettingGoKeepsTheProgress()   // GDD-D157 (2): the site keeps its plant progress
        {
            var r = MakeStrike(); var input = NewInput();
            var s = r.Strikes[1]; var c = r.District.Chunks[s.Chunks[0]];
            var m = r.Mechs[0];
            m.X = c.MaxX + 1 + 2.6f; m.Z = c.CentreZ; m.Y = r.FloorAt(m.X, m.Z, 2f, 6);
            Press(kb.eKey);
            Tick(r, input, 120);
            Assert.AreEqual(StrikeSite.Open, s.State, "two seconds is not the hold");
            Assert.Greater(r.PlantShare(0), 0.3f, "the ring is filling");
            Release(kb.eKey);
            Tick(r, input, 2);
            Assert.AreEqual(0f, r.PlantShare(0), "letting go: this mech holds nothing");
            float kept = r.PlantProgress(s.Id) * r.Tune.PlantHold;
            Assert.Greater(kept, 1f, "letting go keeps the site's progress (GDD-D157 (2))");
            Press(kb.eKey);
            Tick(r, input, (int)((r.Tune.PlantHold - kept + 0.3f) * 60));
            Release(kb.eKey);
            Assert.AreEqual(StrikeSite.Planted, s.State, "the second hold plants in PlantHold minus the kept progress, not PlantHold");
        }

        [Test]
        public void HoldingE_AwayFromEverySupport_PlantsNothing()
        {
            var r = MakeStrike(); var input = NewInput();
            Press(kb.eKey);
            Tick(r, input, 6 * 60);
            Release(kb.eKey);
            foreach (var s in r.Strikes) Assert.AreEqual(StrikeSite.Open, s.State);
        }
    }
}
