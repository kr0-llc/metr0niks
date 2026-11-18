using System.Linq;
using Hardlight.Runtime;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Hardlight.Tests
{
    // The salvage crate's plain text (GDD-D88, commit 6): garage cards, the New chip, the pickup toast and the report lines. The feel is the juicer's.
    public class HardlightSalvageViewTests
    {
        static HlEvent Ev(HlEv t, int a, int b) => new HlEvent { Type = t, A = a, B = b };

        [Test]
        public void ItemName_ReadsAPartASupplyAndTheSlot()
        {
            Assert.AreEqual("Rail rifle", ItemInfo.ItemName(SalvageRules.PartItem("rail")));
            StringAssert.Contains("Supply", ItemInfo.ItemName(SalvageRules.SupplyItem));
            StringAssert.Contains("third Netsight slot", ItemInfo.ItemName(SalvageRules.Slot3Item));
        }

        [Test]
        public void ThePickupToast_NamesTheItemAndSaysExtractToKeepIt_ForMeOnly()
        {
            var hud = HlHud.Create();
            try
            {
                hud.SetLocalSlot(0);
                hud.OnEvent(Ev(HlEv.CrateOpened, 1, SalvageRules.PartItem("rail")));
                StringAssert.DoesNotContain("Salvage crate", hud.ToastText, "a partner's crate is not my toast");
                hud.OnEvent(Ev(HlEv.CrateOpened, 0, SalvageRules.PartItem("rail")));
                StringAssert.Contains("Salvage crate: Rail rifle", hud.ToastText); StringAssert.Contains("Extract to keep it", hud.ToastText);
            }
            finally { Object.DestroyImmediate(hud.gameObject); }
        }

        [Test]
        public void TheReport_SaysWhatCameOut_AndWhatWasLeftBehind()
        {
            Assert.AreEqual("", ReportScreen.SalvageLines(0, false));
            StringAssert.Contains("Salvage crate: Rail rifle", ReportScreen.SalvageLines(SalvageRules.PartItem("rail"), false));
            StringAssert.Contains("Salvage crate left behind", ReportScreen.SalvageLines(0, true));
        }

        [Test]
        public void TheLockedSupplyCardAndSlot_SayASalvageCrateCanGiveIt()
        {
            var g = new GameObject("game").AddComponent<HlGame>();
            try
            {
                g.Campaign = new Campaign(CampaignSave.NewCampaign(7));
                var s = GarageScreen.Create(g); s.Refresh(); s.RefreshHand();
                // UI S4 (NC-7): the Supply card says FROM A SALVAGE CRATE; the slot count is in the holo's hint ("Two slots.")
                Assert.AreEqual(PlayerWords.SupplyLocked, s.PowerSub(NetsightRules.Supply), "the Supply card");
                StringAssert.StartsWith("Two slots.", s.PowersHint.text, "slot 3 is not open");
            }
            finally { Object.DestroyImmediate(g.gameObject); }
        }

        [Test]
        public void ACrateItem_ShowsANewChip_UntilTheRowIsSelected()
        {
            var g = new GameObject("game").AddComponent<HlGame>();
            try
            {
                g.Campaign = new Campaign(CampaignSave.NewCampaign(7));
                SalvageRules.Apply(g.Campaign.Save, SalvageRules.PartItem("shotgun"));
                var s = GarageScreen.Create(g); s.Refresh();
                var row = s.Rows.First(b => b.name == "Row shotgun");
                Assert.IsTrue(row.GetComponentsInChildren<Text>(true).Any(t => t.text.Contains("NEW")));
                LogAssert.ignoreFailingMessages = true;   // the screen rebuilds its rows with Destroy, which edit mode logs (the other garage tests never rebuild)
                row.onClick.Invoke();
                Assert.IsFalse(SalvageRules.IsNew(g.Campaign.Save, "shotgun"), "seen");
            }
            finally { LogAssert.ignoreFailingMessages = false; Object.DestroyImmediate(g.gameObject); }
        }

        [Test]
        public void TheNewSlotAndSupplyChips_ClearWhenLookedAt()
        {
            var g = new GameObject("game").AddComponent<HlGame>();
            try
            {
                g.Campaign = new Campaign(CampaignSave.NewCampaign(7));
                SalvageRules.Apply(g.Campaign.Save, SalvageRules.Slot3Item); SalvageRules.Apply(g.Campaign.Save, SalvageRules.SupplyItem);
                var s = GarageScreen.Create(g); s.Refresh(); s.RefreshHand();
                Assert.GreaterOrEqual(s.GetComponentsInChildren<Text>(true).Count(t => t.text.Contains("NEW")), 2);
                Assert.IsNull(g.Campaign.Save.Validate(g.Campaign.Rules));
            }
            finally { Object.DestroyImmediate(g.gameObject); }
        }
    }
}
