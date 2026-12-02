using System.Collections;
using Hardlight.Runtime;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Metr0niks.Core;

namespace Hardlight.Tests
{
    // GDD-D144: a solo DropIn with vows builds the raid under VowedRules, layers the vows over a dev profile, and puts run.Rules back (a leaked profile would hit the next restart and the net start).
    public class VowDropInPlayTests
    {
        IEnumerator Boot()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Scenes/Metr0niks - Latest Game.unity", new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#endif
            yield return null; yield return null;
        }

        [UnityTest]
        public IEnumerator SoloDropIn_WithGlass_BuildsUnderTheVows_AndRestoresRunRules()
        {
            yield return Boot();
            var run = Object.FindFirstObjectByType<HlRunner>(); var game = HlGame.Instance;
            game.NewCampaign(); game.Campaign.Save.Vows = 1 << 3; game.ShowGarage();
            run.Rules = null; game.DropIn(); yield return null;
            Assert.AreEqual(game.Campaign.VowedRules.MechArmor, run.Raid.Rules.MechArmor, 1e-3f, "the raid plays under the vowed rules");
            Assert.Less(run.Raid.Rules.MechArmor, RulesProfile.Default.MechArmor);
            Assert.IsNull(run.Rules, "run.Rules is null again after the build");
        }

        [UnityTest]
        public IEnumerator SoloDropIn_WithVowsOverADevProfile_LayersThem_AndRestoresTheDevProfile()
        {
            yield return Boot();
            var run = Object.FindFirstObjectByType<HlRunner>(); var game = HlGame.Instance;
            game.NewCampaign(); game.Campaign.Save.Vows = 1 << 3; game.ShowGarage();
            var dev = RulesProfile.Default.With(x => x.MechArmor = 200f);
            run.Rules = dev; game.DropIn(); yield return null;
            Assert.AreEqual(200f * 0.75f, run.Raid.Rules.MechArmor, 1e-2f, "Glass is layered over the dev armour");
            Assert.AreSame(dev, run.Rules, "the dev profile is back for the next restart");
        }
    }
}
