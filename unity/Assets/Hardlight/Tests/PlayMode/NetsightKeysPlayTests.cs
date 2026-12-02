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
    // UI build S3 (kr0 2026-11-03): in the raid Tab opens and Tab closes the Netsight map, and Esc always pauses. Esc with the map open
    // pauses with the map kept, and resuming returns to the map; Esc in Settings closes Settings only. Real device input (InputTestFixture).
    public class NetsightKeysPlayTests : InputTestFixture
    {
        Keyboard kb; HlGame game; HlRunner run;

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Mouse>();
            kb = InputSystem.AddDevice<Keyboard>();
        }

        public override void TearDown() { HlGame.SaveDirOverride = null; base.TearDown(); }

        IEnumerator Load()
        {
            HlGame.SaveDirOverride = Path.Combine(Path.GetTempPath(), "hardlight-netkeys-" + System.Guid.NewGuid().ToString("N"));
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Scenes/Metr0niks - Latest Game.unity", new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#endif
            for (int i = 0; i < 3; i++) yield return null;
            game = HlGame.Instance; run = Object.FindFirstObjectByType<HlRunner>();
            game.NewCampaign(); game.ShowGarage(); game.DropIn();
            for (int i = 0; i < 3; i++) yield return null;
            Assert.AreEqual(Phase.Raid, game.Phase);
        }

        IEnumerator Tap(UnityEngine.InputSystem.Controls.KeyControl key)
        {
            Press(key); yield return null; yield return null;
            Release(key); yield return null; yield return null;
        }

        [UnityTest]
        public IEnumerator TabOpens_AndTabCloses_TheMap()
        {
            yield return Load();
            Assert.IsFalse(run.Net.Open);
            yield return Tap(kb.tabKey);
            Assert.IsTrue(run.Net.Open, "Tab opens the map");
            yield return Tap(kb.tabKey);
            Assert.IsFalse(run.Net.Open, "Tab closes it");
            Assert.IsFalse(game.IsPaused);
        }

        [UnityTest]
        public IEnumerator EscWithTheMapOpen_Pauses_AndTheMapIsStillOpenOnResume()
        {
            yield return Load();
            yield return Tap(kb.tabKey);
            Assert.IsTrue(run.Net.Open);
            yield return Tap(kb.escapeKey);
            Assert.IsTrue(game.IsPaused, "Esc pauses, as in the street");
            Assert.IsTrue(run.Input.NetsightOpen, "and never closes the map");
            yield return Tap(kb.escapeKey);
            Assert.IsFalse(game.IsPaused, "a second Esc resumes");
            for (int i = 0; i < 3; i++) yield return null;
            Assert.IsTrue(run.Net.Open, "back on the map");
            yield return Tap(kb.tabKey);
            Assert.IsFalse(run.Net.Open, "Tab is the only close");
        }

        [UnityTest]
        public IEnumerator EscInSettings_OverTheMap_ClosesSettingsOnly()
        {
            yield return Load();
            yield return Tap(kb.tabKey);
            yield return Tap(kb.escapeKey);
            Assert.IsTrue(game.IsPaused);
            game.SettingsOpen = true;
            for (int i = 0; i < 2; i++) yield return null;
            yield return Tap(kb.escapeKey);
            Assert.IsFalse(game.SettingsOpen, "Esc closed Settings");
            Assert.IsTrue(game.IsPaused, "the pause stays");
            Assert.IsTrue(run.Input.NetsightOpen, "the map stays");
        }

        // UI S4: L (KeyMap Act.Legend) folds the legend out and back with the map open; Tab still closes the map, Esc still pauses.
        [UnityTest]
        public IEnumerator L_TogglesTheLegend_TabStillCloses_EscStillPauses()
        {
            yield return Load();
            yield return Tap(kb.tabKey);
            Assert.IsTrue(run.Net.Open);
            var map = run.Net.Map;
            Assert.IsFalse(map.LegendOpen, "the legend starts folded");
            yield return Tap(kb.lKey);
            Assert.IsTrue(map.LegendOpen, "L shows the legend");
            Assert.IsTrue(run.Net.Open, "and keeps the map open");
            yield return Tap(kb.lKey);
            Assert.IsFalse(map.LegendOpen, "L again folds it");
            yield return Tap(kb.escapeKey);
            Assert.IsTrue(game.IsPaused, "Esc still pauses");
            yield return Tap(kb.escapeKey);
            for (int i = 0; i < 3; i++) yield return null;
            yield return Tap(kb.tabKey);
            Assert.IsFalse(run.Net.Open, "Tab still closes it");
        }
    }
}
