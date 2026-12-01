using System.Collections.Generic;
using NUnit.Framework;

namespace Metr0niks.Core.Tests
{
    public class CampaignCodeTests
    {
        [TearDown] public void ShipTheTables() { Ops.ResetBuilt(); Stops.ResetBuilt(); }   // a test that narrows the built tables never leaks them

        static CampaignSave Rich()
        {
            var s = CampaignSave.NewCampaign(4242);
            s.Bank = 777; s.Level = 3; s.Highest = 4; s.ClimbSeed = 99123;
            s.Owned.Add(new OwnedPart { Id = "shotgun", Wear = 0.4f, Mk = 2 }); s.Fitted[(int)Slot.ArmR] = "shotgun";
            s.Owned.Add(new OwnedPart { Id = "slag", Wear = 0f, Mk = 1 }); s.Fitted[(int)Slot.Core] = "slag";
            s.Owned.Add(new OwnedPart { Id = "nanite" });
            s.Hand = new byte[] { 4, 1, 0 };   // a valid reordered hand: Supply and slot 3 are locked (GDD-D79), Ping is on R
            s.Records.Extracts = 6; s.Records.Deaths = 2; s.Records.BestCombo = 4; s.Records.MostBanked = 120; s.Records.ClimbsComplete = 1;
            return s;
        }

        [Test] public void ACode_RoundTripsTheWholeCampaign()
        {
            var s = Rich(); var code = CampaignCode.Encode(s);
            Assert.IsNull(CampaignCode.Decode(code, RulesProfile.Default, out var b));
            Assert.AreEqual(s.Bank, b.Bank); Assert.AreEqual(3, b.Level); Assert.AreEqual(4, b.Highest); Assert.AreEqual(99123, b.ClimbSeed);
            CollectionAssert.AreEqual(s.Fitted, b.Fitted); CollectionAssert.AreEqual(s.Hand, b.Hand);
            Assert.AreEqual(s.Owned.Count, b.Owned.Count);
            for (int i = 0; i < s.Owned.Count; i++) { Assert.AreEqual(s.Owned[i].Id, b.Owned[i].Id); Assert.AreEqual(s.Owned[i].Mk, b.Owned[i].Mk); Assert.AreEqual(s.Owned[i].Wear, b.Owned[i].Wear, 1f / 255f); }
            Assert.AreEqual(6, b.Records.Extracts); Assert.AreEqual(120, b.Records.MostBanked);
            Assert.IsFalse(b.InRaid);
        }
        [Test] public void TheCrateTakenFlag_RoundTripsInTheCode()
        {
            var s = Rich(); s.CrateTaken = true;
            Assert.IsNull(CampaignCode.Decode(CampaignCode.Encode(s), RulesProfile.Default, out var b)); Assert.IsTrue(b.CrateTaken);
            s.CrateTaken = false; Assert.IsNull(CampaignCode.Decode(CampaignCode.Encode(s), RulesProfile.Default, out b)); Assert.IsFalse(b.CrateTaken);
        }
        [Test] public void ACode_RoundTripsTorn()
        {
            var s = Rich(); s.Records.Torn = 314;
            Assert.IsNull(CampaignCode.Decode(CampaignCode.Encode(s), RulesProfile.Default, out var b));
            Assert.AreEqual(314, b.Records.Torn);
        }
        [Test] public void AVersion7Code_RoundTripsBothCollections()   // TDD-D45
        {
            var s = Rich(); s.Records.Posters = 0b1010_0101; s.Records.Bestiary = 0b101_0011;
            Assert.IsNull(CampaignCode.Decode(CampaignCode.Encode(s), RulesProfile.Default, out var b));
            Assert.AreEqual(0b1010_0101, b.Records.Posters); Assert.AreEqual(0b101_0011, b.Records.Bestiary);
        }
        [Test] public void AnOlderCode_IsRefused_AsFromAnOlderBuild()   // no backward compatibility (kr0 2026-11-18)
        {
            for (byte v = 1; v < CampaignCode.OldestRead; v++)
                Assert.AreEqual(CampaignCode.OlderBuild, CampaignCode.Decode(Recode(CampaignCode.Encode(Rich()), body => body[0] = v), RulesProfile.Default, out _), "version " + v);
        }
        [Test] public void ACodeWithAStrayCollectionBit_IsRefusedByValidate()
        {
            var s = Rich(); s.Records.Posters = 1 << Collection.PosterCuts;
            StringAssert.Contains("not a valid campaign", CampaignCode.Decode(CampaignCode.Encode(s), RulesProfile.Default, out _));
            s.Records.Posters = 0; s.Records.Bestiary = 1 << Collection.Monsters;
            StringAssert.Contains("not a valid campaign", CampaignCode.Decode(CampaignCode.Encode(s), RulesProfile.Default, out _));
        }
        // a code's body changed by edit, with a fresh checksum
        static string Recode(string code, System.Action<List<byte>> edit)
        {
            var body = new List<byte>(System.Convert.FromBase64String(Pad(code.Substring(4)))); body.RemoveRange(body.Count - 4, 4);
            edit(body);
            uint h = 2166136261u; foreach (var x in body) { h ^= x; h *= 16777619u; }
            for (int i = 0; i < 4; i++) body.Add((byte)(h >> (8 * i)));
            return "HL1-" + System.Convert.ToBase64String(body.ToArray()).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        }
        [Test] public void ACodeWithTornOutOfRange_IsRefusedByValidate()
        {
            var s = Rich(); s.Records.Torn = SaveRecords.MaxTorn + 1;
            StringAssert.Contains("not a valid campaign", CampaignCode.Decode(CampaignCode.Encode(s), RulesProfile.Default, out _));
            s.Records.Torn = -1;
            StringAssert.Contains("not a valid campaign", CampaignCode.Decode(CampaignCode.Encode(s), RulesProfile.Default, out _));
        }
        static string Pad(string t) { t = t.Replace('-', '+').Replace('_', '/'); return t.PadRight((t.Length + 3) / 4 * 4, '='); }
        [Test] public void ACode_IsShortAndCopyable()
        {
            var code = CampaignCode.Encode(Rich());
            Assert.Less(code.Length, 220); StringAssert.StartsWith("HL1-", code);
            Assert.IsTrue(System.Text.RegularExpressions.Regex.IsMatch(code, "^HL1-[A-Za-z0-9_-]+$"));
        }
        [Test] public void ACode_SurvivesWhitespaceAndLineWraps()
        {
            var code = CampaignCode.Encode(Rich()); var wrapped = "  " + code.Substring(0, 30) + "\r\n" + code.Substring(30) + " \n";
            Assert.IsNull(CampaignCode.Decode(wrapped, RulesProfile.Default, out _));
        }
        [Test] public void AChangedCharacter_FailsTheChecksum()
        {
            var code = CampaignCode.Encode(Rich()); var bad = code.Substring(0, 10) + (code[10] == 'A' ? 'B' : 'A') + code.Substring(11);
            StringAssert.Contains("checksum", CampaignCode.Decode(bad, RulesProfile.Default, out var s)); Assert.IsNull(s);
        }
        [Test] public void ATruncatedCode_IsRefusedWithAReason()
        {
            var code = CampaignCode.Encode(Rich());
            Assert.IsNotNull(CampaignCode.Decode(code.Substring(0, code.Length - 9), RulesProfile.Default, out _));
        }
        [Test] public void NoPrefixOrBlank_SaysWhatIsWrong()
        {
            StringAssert.Contains("Paste", CampaignCode.Decode("", RulesProfile.Default, out _));
            StringAssert.Contains("not a save code", CampaignCode.Decode("hello world", RulesProfile.Default, out _));
        }
        [Test] public void ACodeWithAnImpossibleCampaign_IsRefusedByValidate()
        {
            var s = Rich(); s.Level = 5; s.Highest = 2;     // level above highest + 1
            StringAssert.Contains("not a valid campaign", CampaignCode.Decode(CampaignCode.Encode(s), RulesProfile.Default, out _));
        }
        [Test] public void ACodeNeverCarriesTheInRaidMark()
        {
            var s = Rich(); s.InRaid = true; s.InRaidLevel = 3;
            CampaignCode.Decode(CampaignCode.Encode(s), RulesProfile.Default, out var b); Assert.IsFalse(b.InRaid);
        }
        [Test] public void ANewCampaignCode_LoadsAsAFreshCampaign()
        {
            CampaignCode.Decode(CampaignCode.Encode(CampaignSave.NewCampaign(5)), RulesProfile.Default, out var b);
            Assert.AreEqual(1, b.Level); Assert.AreEqual(0, b.Bank); Assert.IsNull(b.Validate(RulesProfile.Default));
        }

        // ---- TDD-D50: the dev mark rides the op block's flag byte (bit 2), version 8 unchanged

        [Test] public void TheDevMark_RoundTripsInTheCode()
        {
            var s = Rich(); s.Dev = true;
            Assert.IsNull(CampaignCode.Decode(CampaignCode.Encode(s), RulesProfile.Default, out var b)); Assert.IsTrue(b.Dev, "a dev campaign's code loads as dev");
            s.Dev = false; Assert.IsNull(CampaignCode.Decode(CampaignCode.Encode(s), RulesProfile.Default, out b)); Assert.IsFalse(b.Dev, "a clean code loads clean");
        }
        [Test] public void TheDevMark_SitsInBit2OfTheOpFlagByte_NextToInOpAndSweep()
        {
            var s = Rich(); s.Dev = true;
            var body = new List<byte>(System.Convert.FromBase64String(Pad(CampaignCode.Encode(s).Substring(4)))); body.RemoveRange(body.Count - 4, 4);
            Assert.AreEqual(CampaignCode.DevFlag, body[body.Count - CampaignCode.OpBlockBytes + 5], "flags: not in an op, no Sweep, the dev bit");
            Assert.AreEqual(4, CampaignCode.DevFlag);
        }
        [Test] public void AnUnknownOpFlagBit_IsStillRefused()
        {
            var code = Recode(CampaignCode.Encode(Rich()), b => b[b.Count - CampaignCode.OpBlockBytes + 5] = 32);   // only bits 0 to 2 are read since version 15 (16 keeps it)
            StringAssert.Contains("damaged", CampaignCode.Decode(code, RulesProfile.Default, out var s)); Assert.IsNull(s);
            code = Recode(CampaignCode.Encode(Rich()), b => b[b.Count - CampaignCode.OpBlockBytes + 5] = 4);
            Assert.IsNull(CampaignCode.Decode(code, RulesProfile.Default, out s)); Assert.IsTrue(s.Dev, "bit 2 alone is the dev mark");
        }
        [Test] public void TheDevMark_DoesNotBumpTheCodeVersion()
        {
            Assert.AreEqual(20, CampaignCode.Version);
            var s = Rich(); s.Dev = true;
            var body = System.Convert.FromBase64String(Pad(CampaignCode.Encode(s).Substring(4)));
            Assert.AreEqual(20, body[0]);
            Assert.AreEqual(CampaignCode.Encode(Rich()).Length, CampaignCode.Encode(s).Length, "no extra byte: the spare bit only");
        }

        // ---- GDD-D144 (kr0 2026-11-20): the vows and chapel arts seen ride the code (version 9)

        [Test] public void ACode_RoundTripsTheVowsAndChapelsSeen()
        {
            var s = Rich(); s.Records.VowsSeen = (1 << 0) | (1 << 4) | (1 << 9); s.Records.Chapels = 1;
            Assert.IsNull(CampaignCode.Decode(CampaignCode.Encode(s), RulesProfile.Default, out var b));
            Assert.AreEqual(s.Records.VowsSeen, b.Records.VowsSeen); Assert.AreEqual(1, b.Records.Chapels);
        }
        [Test] public void ACode_WithAnUnknownSeenVowOrChapel_IsRefused()
        {
            var s = Rich(); s.Records.VowsSeen = 1 << Vows.All.Length;
            StringAssert.Contains("vow", CampaignCode.Decode(CampaignCode.Encode(s), RulesProfile.Default, out _));
            s = Rich(); s.Records.Chapels = 1 << Collection.ChapelArts;
            StringAssert.Contains("chapel", CampaignCode.Decode(CampaignCode.Encode(s), RulesProfile.Default, out _));
        }
        [Test] public void AVersion8Code_IsRefusedAsOlder()
        {
            var code = Recode(CampaignCode.Encode(Rich()), b => b[0] = 8);
            Assert.AreEqual(CampaignCode.OlderBuild, CampaignCode.Decode(code, RulesProfile.Default, out var s)); Assert.IsNull(s);
        }

        // ---- collection round 2 (kr0 2026-11-20): 14 poster cuts (State 8, megacorp ads 6) and a bestiary of kills ride a version 10 code

        [Test] public void AVersion10Code_RoundTripsTheLastAdCut()
        {
            var s = Rich(); s.Records.Posters = (1 << 13) | (1 << 8) | 1; s.Records.Bestiary = 1 << Collection.Juggernaut;
            Assert.IsNull(CampaignCode.Decode(CampaignCode.Encode(s), RulesProfile.Default, out var b));
            Assert.AreEqual(s.Records.Posters, b.Records.Posters); Assert.AreEqual(s.Records.Bestiary, b.Records.Bestiary);
        }
        [Test] public void AVersion9Code_IsRefusedAsOlder()   // its bestiary bits came from spawns: no shim
        {
            var code = Recode(CampaignCode.Encode(Rich()), b => b[0] = 9);
            Assert.AreEqual(CampaignCode.OlderBuild, CampaignCode.Decode(code, RulesProfile.Default, out var s)); Assert.IsNull(s);
        }
        // ---- GDD-D153 (Unknown stops): version 11 carries the run count, this run's stop choices, the Wipe, the exposed types and the stall buys

        // GDD-D153 slices 2 and 3: the Defector, then the Night Bazaar, are built, so the stops of an older code would redraw: refused as older (Stops.cs)
        [Test] public void TheCodeVersion_IsTwenty_AndVersion10To18CodesAreRefusedAsOlder()   // 20: GDD-D234, the op timer; 19: GDD-D210, op 1 is Liberation, ?, Uplink
        {
            Assert.AreEqual(20, CampaignCode.Version); Assert.AreEqual(19, CampaignCode.OldestRead);
            foreach (byte v in new byte[] { 10, 11, 12, 13, 14, 15, 16, 17, 18 })
            {
                var code = Recode(CampaignCode.Encode(Rich()), b => b[0] = v);
                Assert.AreEqual(CampaignCode.OlderBuild, CampaignCode.Decode(code, RulesProfile.Default, out var s), "v" + v); Assert.IsNull(s);
            }
        }
        [Test] public void TheCode_RoundTripsTheStopFields()
        {
            Ops.ResetBuilt(); Stops.ChapelOnly();   // SkipVow below needs a Chapel
            var c = new Campaign(Rich());
            c.Progress.Take(1); Assert.IsNull(c.StartOp(1, 555)); Assert.IsNull(c.LeaveOp()); Assert.IsNull(c.StartOp(2, 555));   // run 2
            var op = c.CurrentOp;
            Assert.IsNull(c.CompleteRaid(new RaidResult { MaxArmor = 100f, ArmorEnd = 50f, Present = true, OpId = 2, OpStep = 0, Kind = op.Route[0] }));
            Assert.IsNull(c.SkipVow()); Assert.IsNull(c.LeaveRestStop());
            var p = c.Progress; p.Exposed = 0b10011; p.StallBought = 0b110000110;   // the stall mask is a ushort since v13
            Assert.IsNull(c.Save.Validate(RulesProfile.Default));
            Assert.IsNull(CampaignCode.Decode(CampaignCode.Encode(c.Save), RulesProfile.Default, out var b));
            var q = b.OpState;
            Assert.AreEqual(2, q.Run); Assert.AreEqual(1 << 1, q.StopDone); Assert.AreEqual(0b10011, q.Exposed); Assert.AreEqual(0b110000110, q.StallBought);
            Assert.AreEqual(2, q.Step); Assert.AreEqual(1, q.Checkpoint);
        }
        // GDD-D158 (code version 18): flag bits 3 (the Wipe) and 4 (the Heat) are retired and refused; the op's meter, the climb's and the
        // Stolen plans lore ride as three int32 at the end of the body
        [Test] public void TheRetiredWipeAndHeatBits_AreRefused()
        {
            foreach (byte bit in new byte[] { 8, 16 })
            {
                var code = Recode(CampaignCode.Encode(Rich()), b => b[b.Count - CampaignCode.OpBlockBytes + 5] = bit);
                StringAssert.Contains("damaged", CampaignCode.Decode(code, RulesProfile.Default, out var s), "bit " + bit); Assert.IsNull(s);
            }
        }
        [Test] public void TheCode_RoundTripsAnEightBitExposedMask()
        {
            Ops.ResetBuilt(); Stops.ResetBuilt();
            var c = new Campaign(Rich()); c.Progress.Take(1); Assert.IsNull(c.StartOp(2, 9));
            c.Progress.Exposed = Stops.ExposedMaskAll;
            Assert.AreEqual(255, Stops.ExposedMaskAll);
            Assert.IsNull(c.Save.Validate(RulesProfile.Default));
            Assert.IsNull(CampaignCode.Decode(CampaignCode.Encode(c.Save), RulesProfile.Default, out var b));
            Assert.AreEqual(255, b.OpState.Exposed, "all eight types: Drone, Tick and Warden ride bits 5 to 7");
        }
        [Test] public void AVersion18Code_RoundTripsTheOpAndClimbMeters_AndThePlansLore()
        {
            Ops.ResetBuilt(); Stops.ResetBuilt();
            var c = new Campaign(Rich()); c.Progress.Take(1); Assert.IsNull(c.StartOp(2, 9));
            c.Progress.Crack = 4321; c.Save.ClimbCrack = 777; c.Save.Records.PlansLore = 0b1000_0001;
            Assert.IsNull(c.Save.Validate(RulesProfile.Default));
            Assert.IsNull(CampaignCode.Decode(CampaignCode.Encode(c.Save), RulesProfile.Default, out var b));
            Assert.AreEqual(4321, b.OpState.Crack); Assert.AreEqual(777, b.ClimbCrack); Assert.AreEqual(0b1000_0001, b.Records.PlansLore);
            Assert.IsNull(CampaignCode.Decode(CampaignCode.Encode(Rich()), RulesProfile.Default, out b));
            Assert.AreEqual(0, b.OpState.Crack, "a new campaign's meter"); Assert.AreEqual(0, b.Records.PlansLore);
        }
        [Test] public void TheCrackBytes_AreTwelveBytes_JustBeforeTheOpTimer()   // version 20 (GDD-D234) appends the op timer after them
        {
            var s = Rich(); s.ClimbCrack = 1234; s.Records.PlansLore = 5;
            var body = new List<byte>(System.Convert.FromBase64String(Pad(CampaignCode.Encode(s).Substring(4)))); body.RemoveRange(body.Count - 4, 4);
            Assert.AreEqual(12, CampaignCode.CrackBytes); Assert.AreEqual(4, CampaignCode.OpTimeBytes);
            int end = body.Count - CampaignCode.OpTimeBytes;
            Assert.AreEqual(0, System.BitConverter.ToInt32(body.ToArray(), end - 12), "the op meter (no op)");
            Assert.AreEqual(1234, System.BitConverter.ToInt32(body.ToArray(), end - 8), "the climb's");
            Assert.AreEqual(5, System.BitConverter.ToInt32(body.ToArray(), end - 4), "the plans lore");
            Assert.AreEqual(0, System.BitConverter.ToInt32(body.ToArray(), end), "the op timer (no op)");
        }
        [Test] public void ACodeWithAMeterOutOfRange_AnOpMeterOutsideAnOp_OrUnknownLore_IsRefused()
        {
            var s = Rich(); s.ClimbCrack = -1;
            StringAssert.Contains("not a valid campaign", CampaignCode.Decode(CampaignCode.Encode(s), RulesProfile.Default, out _));
            s = Rich(); s.OpState.Crack = 300;
            StringAssert.Contains("not a valid campaign", CampaignCode.Decode(CampaignCode.Encode(s), RulesProfile.Default, out _));
            s = Rich(); s.Records.PlansLore = 1 << 8;
            StringAssert.Contains("not a valid campaign", CampaignCode.Decode(CampaignCode.Encode(s), RulesProfile.Default, out _));
        }

        [Test] public void ACodeWithPosterBit14_IsRefused()
        {
            var s = Rich(); s.Records.Posters = 1 << 14;
            StringAssert.Contains("not a valid campaign", CampaignCode.Decode(CampaignCode.Encode(s), RulesProfile.Default, out _));
        }

        // The sold mask is a uint32 with a bit per part: a 33rd part must widen it in a new code version (review minor 12, exploit-hunter EX-3).
        [Test] public void TheSoldMask_HasABitForEveryPart() => Assert.LessOrEqual(Parts.All.Length, 32);

        // GDD-D184 (3), code version 17: the parts sold to Dao ride the code, so a pasted code never brings a sold part back into the crate pool.
        [Test] public void TheCode_RoundTripsTheSoldParts()
        {
            var s = Rich(); s.Sold.Add("rail"); s.Sold.Add("cryo");
            Assert.IsNull(CampaignCode.Decode(CampaignCode.Encode(s), RulesProfile.Default, out var b));
            CollectionAssert.AreEquivalent(new[] { "rail", "cryo" }, b.Sold);
            Assert.IsNull(CampaignCode.Decode(CampaignCode.Encode(Rich()), RulesProfile.Default, out b)); Assert.AreEqual(0, b.Sold.Count, "nothing sold");
            var bad = Recode(CampaignCode.Encode(Rich()), x => x[x.Count - CampaignCode.SoldBytes - CampaignCode.CrackBytes] |= 1);   // bit 0 is the minigun, a starter; version 18 appends the Crackdown block after the mask
            StringAssert.Contains("not a valid campaign", CampaignCode.Decode(bad, RulesProfile.Default, out _));
        }
    }
}
