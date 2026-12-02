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
    // ConvoyView and StrikeView (hand-offs A and B) live on the HlFeel object; the test finds them by type name.
    public class Op2SmokePlayTests
    {
        HlRunner run;

        IEnumerator Load()
        {
            HlGame.SaveDirOverride = Path.Combine(Path.GetTempPath(), "hardlight-play-" + System.Guid.NewGuid().ToString("N"));
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Scenes/Metr0niks - Latest Game.unity", new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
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
            Assert.AreEqual(RaidState.Playing, run.Raid.State);
            if (viewName != null) Assert.IsNotNull(FindByName(viewName), viewName + " lives on the HlFeel object");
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
            return Smoke(OpFlow.FoundryUplink(2), RaidKind.Uplink, null);   // GDD-D187: the Warden's spec
        }

        // GDD-D187: through the real scene, the Foundry Uplink's wave 5 drops the Warden; it lands and a mech's gun hurts it (hull or a part).
        [UnityTest] public IEnumerator FoundryUplink_TheWardenLandsAndIsHit()
        {
            yield return Load();
            run.Spec = OpFlow.FoundryUplink(2); run.Restart();
            var r = run.Raid; r.Dev.God = true;
            r.DevJumpWave(r.Rules.Waves.Length);
            Enemy w = null;
            for (int f = 0; f < 60 * 20 && w == null; f++)
            {
                foreach (var e in r.Enemies) if (e.Alive && e.W != null && !e.Dropping && e.W.Legs[0] != null) w = e;
                var m0 = r.Mechs[0];
                run.ScriptedInput = PilotInput.Make(0, 0, m0.X + 40, m0.Y + 7, m0.Z, 0);
                run.StepTicks(1);
                yield return null;
            }
            Assert.IsNotNull(w, "the Warden landed within 20 s of the wave");
            var m = r.Mechs[0];
            r.DevTeleport(m, w.X + 22f, w.Z);
            bool hit = false;
            for (int f = 0; f < 60 * 8 && !hit; f++)
            {
                run.ScriptedInput = PilotInput.Make(0, 0, w.X, w.CentreY, w.Z, PilotInput.Fire);
                run.StepTicks(1);
                yield return null;
                hit = w.Hp < w.MaxHp;
                foreach (var l in w.W.Legs) if (l != null && l.Hp < l.MaxHp) hit = true;
                foreach (var p in w.W.Plats) if (p != null && p.Hp < p.MaxHp) hit = true;
            }
            run.ScriptedInput = null;
            Assert.IsTrue(hit, "the mech's gun hurt the Warden");
        }
    }
}
