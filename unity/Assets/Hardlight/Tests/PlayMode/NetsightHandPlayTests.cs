using System.Collections;
using System.IO;
using Hardlight.Runtime;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Hardlight.Tests
{
    // The Netsight redesign through real device input (2026-11-02): Tab toggles the overlay (press to open, press to close), keys 1 to 3 cast
    // the hand's power in that slot at the map cursor while it is open, and the Settings camera view switches the chase camera.
    public class NetsightHandPlayTests : InputTestFixture
    {
        Keyboard kb; Mouse mouse; HlGame game; HlRunner run;

        public override void Setup()
        {
            base.Setup();
            mouse = InputSystem.AddDevice<Mouse>();
            kb = InputSystem.AddDevice<Keyboard>();
        }

        IEnumerator Load()
        {
            HlGame.SaveDirOverride = Path.Combine(Path.GetTempPath(), "hardlight-hand-" + System.Guid.NewGuid().ToString("N"));
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Scenes/Metr0niks - Latest Game.unity", new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#endif
            for (int i = 0; i < 3; i++) yield return null;
            game = HlGame.Instance; run = Object.FindFirstObjectByType<HlRunner>();
            game.NewCampaign(); game.ShowGarage(); game.DropIn();
            for (int i = 0; i < 3; i++) yield return null;
        }

        // Wait for the sim, not for frames: in batch mode a frame can be shorter than a tick, so a fixed frame count may see no step at all.
        static IEnumerator Ticks(Raid raid, int n)
        {
            int t0 = raid.Tick, guard = 0;
            while (raid.Tick < t0 + n && guard++ < 2000) yield return null;
        }

        IEnumerator Tap(UnityEngine.InputSystem.Controls.KeyControl key)
        {
            Press(key); yield return null; yield return null;
            Release(key); yield return null; yield return null;
        }

        [UnityTest]
        public IEnumerator Tab_Toggles_AndSlotKeysCastTheHand()
        {
            yield return Load();
            var raid = run.Raid; raid.Mechs[0].Bw.Value = 100;
            Assert.IsFalse(run.Net.VisionOpen);
            yield return Tap(kb.tabKey);
            Assert.IsTrue(run.Net.VisionOpen, "Tab turns vision on");
            yield return Ticks(raid, 4);
            Assert.IsTrue(run.Net.VisionOpen, "and it stays open after the key is let go (no hold)");
            Assert.IsTrue(raid.Mechs[0].InVision, "Tab is Netsight vision (GDD-D267)");
            // slot 1 of the default hand is Blackout
            yield return Tap(kb.digit1Key);
            yield return Ticks(raid, 4);
            Assert.AreEqual(0, raid.Blackouts.Count, "key 1 only arms the slot (kr0 2026-12-05: the mouse places it)");
            Assert.IsTrue(run.Input.Placing && run.Net.VisionPlacing, "armed: the mouse is the placement cursor");
            yield return Tap(kb.digit1Key);
            yield return Ticks(raid, 4);
            Assert.AreEqual(1, raid.Blackouts.Count, "key 1 again cast the slot-1 power");
            Assert.IsFalse(run.Input.Placing, "and the mouse looks again");
            Assert.AreEqual(100f - HlTune.BlackoutCost, raid.Mechs[0].Bw.Value, 2f);
            // put Supply in slot 1 and cast again
            raid.Mechs[0].Loadout.Hand = new byte[] { (byte)Power.Supply, (byte)Power.Decoy, (byte)Power.Blackout };
            int pods = raid.Pods.Count;
            yield return Tap(kb.digit1Key); yield return Tap(kb.digit1Key);
            yield return Ticks(raid, 4);
            Assert.AreEqual(pods + 1, raid.Pods.Count, "the hand decides what slot 1 casts");
            yield return Tap(kb.tabKey);
            yield return Ticks(raid, 4);
            Assert.IsFalse(run.Net.VisionOpen, "Tab again closes it");
            // a slot key with the overlay closed does nothing
            float bw = raid.Mechs[0].Bw.Value;
            yield return Tap(kb.digit2Key);
            Assert.GreaterOrEqual(raid.Mechs[0].Bw.Value, bw - 0.01f, "nothing spent");
            HlGame.SaveDirOverride = null;
        }

        [UnityTest]
        public IEnumerator TheCameraSetting_SwitchesTheView()
        {
            yield return Load();
            var chase = run.Chase;
            game.CameraIndex = 0; for (int i = 0; i < 10; i++) yield return null;
            Assert.AreEqual(CameraView.Chase, chase.View);
            var near = chase.Params();
            float dChase = Vector3.Distance(run.Cam.transform.position, chase.Pivot);
            game.CameraIndex = 1; for (int i = 0; i < 30; i++) yield return null;
            Assert.AreEqual(CameraView.FarChase, chase.View);
            Assert.AreEqual(near.Distance * 1.3f, chase.Params().Distance, 1e-3f); Assert.AreEqual(near.Height + 4f, chase.Params().Height, 1e-3f);
            game.CameraIndex = 2; for (int i = 0; i < 30; i++) yield return null;
            Assert.AreEqual(CameraView.Shoulder, chase.View); Assert.Less(chase.Params().Distance, near.Distance);
            game.CameraIndex = 3; for (int i = 0; i < 30; i++) yield return null;
            Assert.AreEqual(CameraView.TopDown, chase.View);
            Assert.GreaterOrEqual(chase.Pitch, 40f, "the tactical view looks down");
            game.CameraIndex = 0; for (int i = 0; i < 30; i++) yield return null;
            Assert.Greater(dChase, 1f);
            HlGame.SaveDirOverride = null;
        }
    }
}
