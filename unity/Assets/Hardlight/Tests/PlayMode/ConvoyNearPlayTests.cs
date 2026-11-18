using System.Collections;
using Hardlight.Gen;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Hardlight.Tests
{
    // The stay-near rule as a Player moment (GDD-D129, build plan slice 4): the pilot steps out of the truck's 12 m and the truck stops within one tick; back inside, it rolls again.
    // The raid is stepped one tick a frame with scripted inputs (the sim's own clock), so it needs no scene; it cannot run in the batch sandbox (PlayMode needs the Editor).
    public class ConvoyNearPlayTests
    {
        [UnityTest]
        public IEnumerator SteppingOutOfTwelveMetres_StopsTheTruckWithinOneTick_AndBackInRollsAgain()
        {
            var r = new Raid(RaidSpec.Convoy(2), 4, 1, true, 4);
            r.Mechs[0].Armor = r.Mechs[0].MaxArmor = 1e6f;
            r.Enemies.Clear();
            var inp = new PilotInput[1];
            void Stand(float behind)
            {
                var m = r.Mechs[0]; m.X = r.Truck.X - behind * r.Truck.Dx; m.Z = r.Truck.Z - behind * r.Truck.Dz; m.Y = r.FloorAt(m.X, m.Z, 3f, 40f);
                inp[0] = RaidFixtures.Idle(m).WithUse(r.CurStop == 0);
                r.Step(inp); r.Events.Clear();
            }
            int guard = 0;
            while (r.CurStop == 0 && guard++ < 600) { Stand(4f); yield return null; }   // E held at the cab: the truck starts
            for (int i = 0; i < 30; i++) { Stand(4f); yield return null; }
            Assert.IsTrue(r.Truck.Rolling, "inside 12 m it rolls");
            float arc = r.Truck.Arc;
            Stand(12.5f); yield return null;
            Assert.IsFalse(r.Truck.Rolling, "outside 12 m it holds within one tick"); Assert.AreEqual(0, r.Truck.Why);
            Stand(12.5f); yield return null;
            Assert.LessOrEqual(r.Truck.Arc - arc, 0.1f, "and has not moved on");
            Stand(5f); yield return null;
            Assert.IsTrue(r.Truck.Rolling, "back inside, it rolls again");
        }
    }
}
