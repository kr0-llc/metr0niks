using System.IO;
using Hardlight.Gen;
using Hardlight.Runtime;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.LabTests
{
    // The FoundryLab scene (TDD-D58, plan tasks S1 and S2): the scene file points at the app script, and the specs the panel starts build real
    // Foundry raids whose relays splice and whose Uplink boss is the Warden.
    public class FoundryLabTests
    {
        static string Root => Path.GetFullPath(Path.Combine(Application.dataPath, ".."));

        [Test]
        public void TheSceneFileReferencesTheAppScript()
        {
            var meta = File.ReadAllText(Path.Combine(Root, "Assets/Hardlight/Lab/FoundryLabApp.cs.meta"));
            var guid = meta.Split('\n')[1].Replace("guid:", "").Trim();
            var scene = File.ReadAllText(Path.Combine(Root, "Assets/Scenes/FoundryLab.unity"));
            StringAssert.Contains(guid, scene);
            StringAssert.Contains("m_Name: FoundryLab", scene);
        }

        [TestCase(RaidKind.Convoy)]
        [TestCase(RaidKind.Strike)]
        public void ConvoyAndSabotageSpecsBuildOnTheFoundry(RaidKind kind)
        {
            var spec = kind == RaidKind.Strike ? RaidSpec.Strike(2) : RaidSpec.Convoy(2);
            var raid = new Raid(spec, HlTune.Seed, 1, true, HlTune.Seed, null, null, null, null, null);
            Assert.AreEqual(ProfileId.FoundryBelt, spec.Profile);
            Assert.AreEqual(kind, spec.Kind);
            Assert.NotNull(raid.Mechs[0]);
        }

        [Test]
        public void TheWardenUplinkSplicesAllRelaysAndOpensTheTerminal()
        {
            var spec = OpFlow.FoundryUplink(2);
            var raid = new Raid(spec, HlTune.Seed, 1, true, HlTune.Seed, null, null, null, null, null);
            Assert.AreEqual(BossKind.Warden, spec.Boss);
            Assert.Greater(raid.Relays.Count, 0);
            raid.DevSplice(-1);
            Assert.IsFalse(raid.RelaysLocked, "all relays spliced opens the terminal");
            Assert.Greater(raid.ExtractX, 0f);
        }
    }
}
