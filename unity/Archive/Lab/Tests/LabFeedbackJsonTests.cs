using Hardlight.Lab;
using Hardlight.Sim;
using NUnit.Framework;

namespace Hardlight.LabTests
{
    // The Lab's report context (LabFeedback.Json, the shared feedback modal's `context` for game "hardlight-lab"): its shape in EditMode, so
    // tier 2 --changed catches a change without the PlayMode test (review 10; was FeedbackPost_LabSurface).
    public class LabFeedbackJsonTests
    {
        [Test] public void Json_CarriesModePresetChangedSpawnedAndTheRaid()
        {
            var s = new LabSession { PresetName = "heavy", Level = 2 };
            var gun = LabKnobs.Find("GunDmg"); Assert.NotNull(gun); s.Set(gun, gun.Default + 1f);
            var sp = new LabSpawner(); sp.Total = 3; sp.ByUnit[0] = 3;
            var raid = s.Build(HlTune.Seed);
            string j = LabFeedback.Json(s, LabMode.Tuning, "Walker", true, sp, raid);
            StringAssert.StartsWith("{\"mode\":\"tuning\",\"preset\":\"heavy\",\"rulesHash\":", j);
            StringAssert.Contains("\"level\":2", j);
            StringAssert.Contains("\"combat\":true", j);
            StringAssert.Contains("\"possessing\":\"Walker\"", j);
            StringAssert.Contains("\"changed\":[{\"key\":\"GunDmg\"", j);
            StringAssert.Contains("\"spawned\":{\"total\":3,\"units\":{\"" + LabSpawner.Name(LabSpawner.Units[0]) + "\":3}}", j);
            StringAssert.Contains("\"raidSeed\":", j);
            StringAssert.Contains("\"mech\":{\"x\":", j);
            StringAssert.EndsWith("}", j);
        }

        [Test] public void Json_WithNoRaid_AndNothingChanged_HasEmptyListsAndNoRaidFields()
        {
            string j = LabFeedback.Json(new LabSession(), LabMode.Arena, null, false, new LabSpawner(), null);
            StringAssert.Contains("\"mode\":\"arena\"", j);
            StringAssert.Contains("\"possessing\":null", j);
            StringAssert.Contains("\"changed\":[]", j);
            StringAssert.Contains("\"spawned\":{\"total\":0,\"units\":{}}", j);
            StringAssert.DoesNotContain("\"tick\"", j);
            StringAssert.DoesNotContain("\"mech\"", j);
        }
    }
}
