using System.Collections;
using System.IO;
using Hardlight.Gen;
using Hardlight.Runtime;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Hardlight.Tests
{
    // Op 2's three raid kinds through the real scene and HlRunner: 600 frames of idle input with E held, no exception or error in the log, the raid still Playing.
    // The view components (ConvoyView, StrikeView) land with hand-offs A and B; until they are in the scene their check is Inconclusive.
    public class Op2SmokePlayTests
    {
        HlRunner run;

        IEnumerator Load()
        {
            HlGame.SaveDirOverride = Path.Combine(Path.GetTempPath(), "hardlight-play-" + System.Guid.NewGuid().ToString("N"));
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Scenes/HardlightRaid.unity", new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#endif
            yield return null; yield return null;
            run = Object.FindFirstObjectByType<HlRunner>();
            Assert.NotNull(run, "the scene has its runner");
            HlGame.Instance?.NewCampaign();
            run.Paused = false;
        }

        [TearDown] public void After() { if (run != null) run.ScriptedInput = null; HlGame.SaveDirOverride = null; }

        IEnumerator Smoke(RaidSpec spec, RaidKind kind, string viewName)
        {
            yield return Load();
            run.Spec = spec; run.Restart();
            Assert.AreEqual(kind, run.Raid.Spec.Kind);
            var r = run.Raid; r.Mechs[0].Armor = r.Mechs[0].MaxArmor = 1e6f;
            for (int f = 0; f < 600; f++)
            {
                var m = run.Raid.Mechs[0];
                run.ScriptedInput = PilotInput.Make(0, 0, m.X + 40, m.Y + 7, m.Z, 0).WithUse(true);
                run.StepTicks(1);
                yield return null;
            }
            run.ScriptedInput = null;
            LogAssert.NoUnexpectedReceived();
            Assert.AreEqual(RaidState.Playing, run.Raid.State);
            if (viewName != null && FindByName(viewName) == null) Assert.Inconclusive(viewName + " is not in the scene (hand-off A or B not merged yet)");
        }

        static Component FindByName(string n)
        {
            foreach (var c in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)) if (c != null && c.GetType().Name == n) return c;
            return null;
        }

        [UnityTest] public IEnumerator Convoy_600Frames_NoErrors() => Smoke(RaidSpec.Convoy(2), RaidKind.Convoy, "ConvoyView");
        [UnityTest] public IEnumerator Strike_600Frames_NoErrors() => Smoke(RaidSpec.Strike(2), RaidKind.Strike, "StrikeView");
        [UnityTest] public IEnumerator FoundryUplink_600Frames_NoErrors()
        {
            var spec = new RaidSpec { Kind = RaidKind.Uplink, Profile = ProfileId.FoundryBelt, Rule = RaidRule.FurnaceDraft, Alert = 2, Tune = MissionTune.Default.With(t => t.UplinkSnipers = OpFlow.FoundryUplinkSnipers) };
            return Smoke(spec, RaidKind.Uplink, null);
        }
    }
}
