using Hardlight.Netplay;
using Hardlight.Runtime;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // The dev route's launch flags (HlNetBoot): -hlport keeps parallel two-copy test runs on one PC from joining each other's rooms (2026-11-30).
    public class HardlightNetBootTests
    {
        [Test] public void NoPortFlag_UsesTheDefaultLanPort() => Assert.AreEqual(NetSession.DefaultPort, HlNetBoot.Parse(new[] { "x", "-hlhostlan" }).Port);
        [Test] public void ThePortFlag_SetsTheLanPort() => Assert.AreEqual(7791, HlNetBoot.Parse(new[] { "x", "-hlip", "127.0.0.1", "-hlport", "7791" }).Port);
        [Test] public void ABadPortFlag_KeepsTheDefault() => Assert.AreEqual(NetSession.DefaultPort, HlNetBoot.Parse(new[] { "x", "-hlport", "zero" }).Port);
    }
}
