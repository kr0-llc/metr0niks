using Hardlight.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    public class HardlightShaderTests
    {
        [Test]
        public void EveryRequiredShaderIsHeldByTheResourcesAsset()
        {
            // The same path a build uses: only Resources assets (and what they reference) survive Shader.Find in a player.
            Assert.That(HlShaderRefs.Missing(), Is.Empty);
        }

        [Test]
        public void EveryRequiredShaderResolvesByName()
        {
            foreach (var n in HlShaderRefs.Required) Assert.That(Shader.Find(n), Is.Not.Null, n);
        }
    }
}
