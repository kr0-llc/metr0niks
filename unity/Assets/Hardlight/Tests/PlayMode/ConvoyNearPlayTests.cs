using System.Collections;
using Hardlight.Gen;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Hardlight.Tests
{
    // The stay-near rule as a Player moment (GDD-D129, build plan slice 4): the pilot steps out of the truck's 12 m and the truck stops once the leash's grace (MissionTune.NearGrace, 0.3 s) is spent; back inside, it rolls again.
    // The raid is stepped one tick a frame with scripted inputs (the sim's own clock), so it needs no scene; it cannot run in the batch sandbox (PlayMode needs the Editor).
    public class ConvoyNearPlayTests
    {
        [UnityTest]
        public IEnumerator SteppingOutOfTwelveMetres_StopsTheTruckAfterTheGrace_AndBackInRollsAgain()
        {
            var r = new Raid(RaidSpec.Convoy(2), 4, 1, true, 4);
            r.Mechs[0].Armor = r.Mechs[0].MaxArmor = 1e6f;
            r.Enemies.Clear();
            var inp = new PilotInput[1];
            void Stand(float behind)
            {
                var m = r.Mechs[0]; m.X = r.Truck.X - behind * r.Truck.Dx; m.Z = r.Truck.Z - behind * r.Truck.Dz; m.Y = r.FloorAt(m.X, m.Z, 3f, r.Truck.Y + 4f);
                Raid.Forward(m.Aim, out float fx, out float fz);   // built here, not with the Editor-only RaidFixtures: this asmdef does not reference Hardlight.Tests
                inp[0] = PilotInput.Make(0, 0, m.X + fx * 40, m.Y + HlTune.EyeHeight, m.Z + fz * 40, 0).WithUse(r.CurStop == 0);
                r.Step(inp); r.Events.Clear();
            }
            int guard = 0;
            while (r.CurStop == 0 && guard++ < 600) { Stand(4f); yield return null; }   // E held at the cab: the truck starts
            for (int i = 0; i < 30; i++) { Stand(4f); yield return null; }
            Assert.IsTrue(r.Truck.Rolling, "inside 12 m it rolls");
            float arc = r.Truck.Arc;
            for (int i = 0; i < 24; i++) { Stand(12.5f); yield return null; }   // 0.4 s: past the 0.3 s grace
            Assert.IsFalse(r.Truck.Rolling, "outside 12 m it holds once the grace is spent"); Assert.AreEqual(0, r.Truck.Why);
            arc = r.Truck.Arc;
            for (int i = 0; i < 6; i++) { Stand(12.5f); yield return null; }
            Assert.LessOrEqual(r.Truck.Arc - arc, 0.01f, "and has not moved on");
            Stand(5f); yield return null;
            Assert.IsTrue(r.Truck.Rolling, "back inside, it rolls again");
        }
    }
}
