using NUnit.Framework;
using UnityEngine;

namespace SailOut.Tests
{
    // U-4: the console's `god` stops damage to the player mech only, and is off by default.
    public class SoGodModeTests
    {
        GameObject a, b;

        [TearDown]
        public void Down() { SoHealth.God = false; SoHealth.Player = null; if (a) Object.DestroyImmediate(a); if (b) Object.DestroyImmediate(b); }

        [Test]
        public void GodModeBlocksDamageToThePlayerOnly()
        {
            a = new GameObject("player"); var p = a.AddComponent<SoHealth>(); p.Max = p.Hp = 100f; SoHealth.Player = p;
            b = new GameObject("other"); var o = b.AddComponent<SoHealth>(); o.Max = o.Hp = 100f;
            SoHealth.God = true;
            p.Damage(40f, Vector3.zero); o.Damage(40f, Vector3.zero);
            Assert.AreEqual(100f, p.Hp, "god: the player takes no damage");
            Assert.AreEqual(60f, o.Hp, "god covers only the player");
            SoHealth.God = false;
            p.Damage(40f, Vector3.zero);
            Assert.AreEqual(60f, p.Hp, "god off: damage lands");
        }
    }
}
