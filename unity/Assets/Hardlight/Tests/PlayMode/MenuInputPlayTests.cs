using System.Collections;
using System.IO;
using Hardlight.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Hardlight.Tests
{
    // The menus take real device input (kr0: "i can't seem to click"): a simulated mouse moves over a button and clicks it,
    // and the keyboard's Enter presses the focused one. InputTestFixture gives the test its own devices.
    public class MenuInputPlayTests : InputTestFixture
    {
        Mouse mouse; Keyboard keyboard; HlGame game;

        public override void Setup()
        {
            base.Setup();
            mouse = InputSystem.AddDevice<Mouse>();
            keyboard = InputSystem.AddDevice<Keyboard>();
        }

        IEnumerator Load()
        {
            HlGame.SaveDirOverride = Path.Combine(Path.GetTempPath(), "hardlight-menu-" + System.Guid.NewGuid().ToString("N"));
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Scenes/HardlightRaid.unity", new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#endif
            for (int i = 0; i < 3; i++) yield return null;
            game = HlGame.Instance;
            Assert.NotNull(game);
        }

        public override void TearDown() { HlGame.SaveDirOverride = null; base.TearDown(); }

        static Button Find(string label)
        {
            foreach (var b in Object.FindObjectsByType<Button>(FindObjectsSortMode.None))
                if (b.isActiveAndEnabled && b.GetComponentInChildren<Text>().text.StartsWith(label)) return b;
            Assert.Fail($"no active button '{label}'");
            return null;
        }

        IEnumerator Click(Button b)
        {
            var rt = (RectTransform)b.transform;
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(null, rt.TransformPoint(rt.rect.center));
            Move(mouse.position, screen);
            yield return null; yield return null;
            Press(mouse.leftButton); yield return null;
            Release(mouse.leftButton); yield return null; yield return null;
        }

        [UnityTest]
        public IEnumerator AMouseClick_OnTheTitle_ThenTheGarage_ReachesTheRaid()
        {
            yield return Load();
            Assert.AreEqual(Phase.Title, game.Phase);
            yield return Click(Find("NEW CAMPAIGN"));
            Assert.AreEqual(Phase.Garage, game.Phase, "the title's button took the click");
            Assert.AreEqual(CursorLockMode.None, Cursor.lockState, "the cursor stays free in a menu");
            yield return Click(Find("DROP IN"));
            Assert.AreEqual(Phase.Briefing, game.Phase, "the garage's Drop in opens the mission briefing");
            Assert.IsFalse(game.Campaign.Save.InRaid, "nothing is marked in-raid until DEPLOY");
            yield return Click(Find("DEPLOY"));
            Assert.AreEqual(Phase.Raid, game.Phase, "the briefing's Deploy took the click");
            Assert.IsTrue(game.Campaign.Save.InRaid);
        }

        [UnityTest]
        public IEnumerator Briefing_EscAndBack_ReturnToTheGarage_AndMusicSettingSaves()
        {
            yield return Load();
            game.NewCampaign(); game.ShowGarage(); game.ShowBriefing();
            Assert.AreEqual(Phase.Briefing, game.Phase);
            PressAndRelease(keyboard.escapeKey);
            for (int i = 0; i < 3; i++) yield return null;
            Assert.AreEqual(Phase.Garage, game.Phase);
            game.ShowBriefing(); yield return Click(Find("BACK TO THE GARAGE"));
            Assert.AreEqual(Phase.Garage, game.Phase);
            game.Music = 0f; game.SaveSettings();
            Assert.AreEqual(0f, PlayerPrefs.GetFloat("hl.music", 1f), "music off survives a restart");
            game.Music = Hardlight.Runtime.Feel.HlMusic.DefaultVolume; game.SaveSettings();
        }

        [UnityTest]
        public IEnumerator Enter_PressesTheFocusedButton_AndEscGoesBack()
        {
            yield return Load();
            for (int i = 0; i < 3; i++) yield return null;     // the title focuses its first button
            PressAndRelease(keyboard.enterKey);
            for (int i = 0; i < 3; i++) yield return null;
            Assert.AreEqual(Phase.Garage, game.Phase);
            PressAndRelease(keyboard.escapeKey);
            for (int i = 0; i < 3; i++) yield return null;
            Assert.AreEqual(Phase.Title, game.Phase);
        }
    }
}
