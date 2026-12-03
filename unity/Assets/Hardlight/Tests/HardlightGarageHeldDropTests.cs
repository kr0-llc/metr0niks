using System.Reflection;
using Hardlight.Runtime;
using Hardlight.Runtime.Ui;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Hardlight.Tests
{
    // kr0 report 4b79be81 (2026-12-02): "disable 'to metr0niks' on hover show the reason". A held drop looks disabled (a dark veil) and its reason shows
    // only while the pointer is over the button (or after a press, or on keyboard focus), on its own plate.
    public sealed class HardlightGarageHeldDropTests
    {
        GameObject root;
        [TearDown] public void Drop() { if (root != null) Object.DestroyImmediate(root); root = null; }

        static void Tick(GarageScreen s) => typeof(GarageScreen).GetMethod("DropNoteTick", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(s, null);

        GarageScreen Screen()
        {
            root = new GameObject("game"); var g = root.AddComponent<HlGame>(); g.Campaign = new Campaign(CampaignSave.NewCampaign(7));
            var s = GarageScreen.Create(g); s.Refresh(); return s;
        }

        static Transform Deep(GarageScreen s, string n) { foreach (var t in s.GetComponentsInChildren<Transform>(true)) if (t.name == n) return t; return null; }
        static Text Note(GarageScreen s) => Deep(s, "DropNote").GetComponent<Text>();

        [Test] public void AHeldDrop_ShowsItsVeil_ButTheReasonOnlyOnHover()
        {
            var s = Screen(); s.DropBlocker = () => "Fit a frame first";
            Tick(s);
            Assert.IsTrue(s.DropVeilOn, "the button looks disabled");
            Assert.AreEqual("", Note(s).text, "no reason until the pointer is over it");
            Assert.IsFalse(s.DropNoteShown);
            var cta = Deep(s, GarageScreen.CtaName).GetComponent<CtaHover>();
            cta.OnPointerEnter(new PointerEventData(EventSystem.current));
            Tick(s);
            Assert.AreEqual("Fit a frame first", Note(s).text, "the reason shows on hover");
            Assert.IsTrue(s.DropNoteShown, "on its own plate");
            cta.OnPointerExit(new PointerEventData(EventSystem.current));
            Tick(s);
            Assert.AreEqual("", Note(s).text, "and goes when the pointer leaves");
        }

        [Test] public void ADropThatGoes_HasNoVeilAndNoReason()
        {
            var s = Screen(); s.DropBlocker = () => null;
            var cta = Deep(s, GarageScreen.CtaName).GetComponent<CtaHover>();
            cta.OnPointerEnter(new PointerEventData(EventSystem.current));
            Tick(s);
            Assert.IsFalse(s.DropVeilOn); Assert.AreEqual("", Note(s).text); Assert.IsFalse(s.DropNoteShown);
        }
    }
}
