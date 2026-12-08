using Hardlight.Runtime;
using Hardlight.Runtime.Feel;
using Hardlight.Runtime.Intro;
using Hardlight.Runtime.Ui;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // kr0 2026-12-02: NEW CAMPAIGN's intro reel (the city, then the Krew's signal), the brand glitch ported from the site, every Krew
    // transmission glitching in, and the garage's first visit (no UI, Spooky J's line, then the UI glitches in). EditMode, no render.
    public sealed class HardlightIntroReelTests
    {
        GameObject root;
        [SetUp] public void Full() { FeelSettings.Reduced = false; }
        [TearDown] public void Drop() { if (root != null) Object.DestroyImmediate(root); root = null; FeelSettings.Reduced = false; }

        // ---- the glitch (pure)

        [Test] public void GlitchIn_StartsHidden_AndEndsStill()
        {
            var a = GlitchFx.Sample(GlitchKind.In, 0f); Assert.AreEqual(0f, a.Alpha);
            var z = GlitchFx.Sample(GlitchKind.In, 1f); Assert.AreEqual(1f, z.Alpha); Assert.AreEqual(0f, z.Dx); Assert.AreEqual(0f, z.ClipBottom); Assert.AreEqual(0f, z.Hue);
        }

        [Test] public void GlitchOut_EndsHidden()
        {
            Assert.AreEqual(1f, GlitchFx.Sample(GlitchKind.Out, 0f).Alpha);
            Assert.AreEqual(0f, GlitchFx.Sample(GlitchKind.Out, 1f).Alpha);
        }

        [Test] public void Glitch_IsStepped_LikeTheSite_APoseHoldsUntilTheNextKey()
        {
            Assert.AreEqual(GlitchFx.Sample(GlitchKind.In, 0.12f).Dx, GlitchFx.Sample(GlitchKind.In, 0.23f).Dx);
            Assert.AreNotEqual(GlitchFx.Sample(GlitchKind.In, 0.23f).Dx, GlitchFx.Sample(GlitchKind.In, 0.24f).Dx);
            Assert.Greater(GlitchFx.Sample(GlitchKind.In, 0.4f).ClipBottom, 0f, "the half-clip of clip-path: inset(0 0 50% 0)");
        }

        [Test] public void Burst_EndsWhereItStarted()
        {
            var z = GlitchFx.Sample(GlitchKind.Burst, 1f);
            Assert.AreEqual(0f, z.Dx); Assert.AreEqual(0f, z.Dy); Assert.AreEqual(1f, z.Alpha); Assert.AreEqual(0f, z.ClipTop + z.ClipBottom);
        }

        [Test] public void GlitchFx_PutsThePieceBack_AndRunsDoneOnce()
        {
            root = new GameObject("piece", typeof(RectTransform)); var rt = (RectTransform)root.transform; rt.anchoredPosition = new Vector2(10, 20);
            int done = 0; var fx = GlitchFx.On(rt); fx.Play(GlitchKind.In, () => done++);
            fx.Tick(0.15f); Assert.AreNotEqual(new Vector2(10, 20), rt.anchoredPosition, "it jitters");
            for (int i = 0; i < 30; i++) fx.Tick(0.05f);
            Assert.AreEqual(1, done); Assert.IsFalse(fx.Playing); Assert.AreEqual(new Vector2(10, 20), rt.anchoredPosition); Assert.AreEqual(1f, fx.Alpha);
        }

        [Test] public void Reduced_IsAPlainFade()
        {
            FeelSettings.Reduced = true;
            root = new GameObject("piece", typeof(RectTransform)); var rt = (RectTransform)root.transform;
            var fx = GlitchFx.On(rt); fx.Play(GlitchKind.In); fx.Tick(0.15f);
            Assert.AreEqual(Vector2.zero, rt.anchoredPosition, "no jitter");
            Assert.AreEqual(GlitchFx.ReducedAlpha(GlitchKind.In, 0.15f), fx.Alpha, 1e-4f);
        }

        // ---- the reel

        [Test] public void Machine_PlaysTheFourScenes_ThenTheSignal_InOrder()
        {
            var m = new IntroMachine(); m.Start();
            foreach (var b in new[] { IntroBeat.Crowd, IntroBeat.Visor, IntroBeat.Dose, IntroBeat.Watch, IntroBeat.Intercept })
            { Assert.AreEqual(b, m.Beat); Assert.IsTrue(m.Tick(IntroMachine.Times[(int)b])); }
            Assert.IsFalse(m.Running);
        }

        [Test] public void APress_EndsOneBeat_AndNeverSkipsTheReel()
        {
            var m = new IntroMachine(); m.Start();
            m.Hurry(); m.Hurry(); m.Tick(0f); Assert.AreEqual(IntroBeat.Visor, m.Beat, "two presses in one beat end only that beat");
        }

        [Test] public void Reel_TypesItsCaptions_AndHandsOverOnce()
        {
            root = new GameObject("game"); var r = IntroReel.Create(root.transform); int done = 0;
            r.Play(() => done++);
            Assert.AreEqual(IntroBeat.Crowd, r.Beat); Assert.IsTrue(r.gameObject.activeSelf);
            for (int i = 0; i < 40; i++) r.Tick(0.05f);
            Assert.That(IntroReel.Captions[0], Does.StartWith(r.Caption)); Assert.Greater(r.Caption.Length, 10);
            for (int i = 0; i < (int)(IntroMachine.Total / 0.05f) + 20; i++) r.Tick(0.05f);
            Assert.AreEqual(1, done); Assert.IsFalse(r.Running); Assert.IsFalse(r.gameObject.activeSelf, "the reel lets go of the screen");
        }

        [Test] public void Captions_KeepTheHouseWords()
        {
            foreach (var c in IntroReel.Captions) Assert.That(c.ToUpperInvariant(), Does.Not.Contain("BOSS"));
            StringAssert.Contains("KREW", IntroReel.SignalWords);
        }

        [Test] public void TheKiosk_ServesTheQueueInsideTheBeat()
        {
            Assert.Less(IntroReel.ServedAt(IntroReel.Queue - 1) + 0.4f, IntroMachine.Times[(int)IntroBeat.Dose]);
        }

        // ---- transmissions and the garage

        [Test] public void ATransmission_GlitchesIn()
        {
            root = new GameObject("game"); var t = Transmission.Create(root.transform);
            t.Say(KrewSpeaker.Dz33, "yo");
            var fx = t.Window.GetComponent<GlitchFx>(); Assert.IsNotNull(fx); Assert.IsTrue(fx.Playing); Assert.AreEqual(GlitchKind.In, fx.Kind);
        }

        [Test] public void GarageFirstVisit_HidesTheUi_UntilSpookysLineCloses_ThenGlitchesItIn()
        {
            var g = new GameObject("game").AddComponent<HlGame>(); root = g.gameObject;
            var s = CampaignSave.NewCampaign(7); s.Opening = Opening.Intro; g.Campaign = new Campaign(s);
            var gs = GarageScreen.Create(g); gs.Show(true);
            var op = GarageOpening.Attach(g, gs); op.OnShown();
            Assert.IsTrue(op.UiHidden, "only the bay shows");
            Assert.AreEqual(KrewSpeaker.SpookyJ, g.Transmission.Speaker);
            g.Transmission.Advance(); g.Transmission.Advance();
            Assert.IsTrue(g.Campaign.OpeningHas(Opening.GarageMet));
            var fx = op.UiRoot.GetComponent<GlitchFx>(); Assert.IsTrue(fx.Playing); Assert.AreEqual(GlitchKind.In, fx.Kind);
            Assert.IsTrue(fx.Group.interactable && fx.Group.blocksRaycasts, "clickable at once; only the look still glitches");
            for (int i = 0; i < 30; i++) fx.Tick(0.05f);
            Assert.IsFalse(op.UiHidden); Assert.AreEqual(1f, fx.Alpha);
        }

        // QA U1 (2026-12-07 release candidate): POWERS opened before EQUIP showed no TO METR0NIKS, and EQUIP then cleared the fitted powers.
        [Test] public void PowersBeforeEquip_ShowsTheDropButton_AndEquipKeepsTheFittedPowers()
        {
            var g = new GameObject("game").AddComponent<HlGame>(); root = g.gameObject;
            var s = CampaignSave.NewCampaign(7); s.Opening = Opening.Intro | Opening.GarageMet; g.Campaign = new Campaign(s);
            var gs = GarageScreen.Create(g); gs.Show(true);
            var op = GarageOpening.Attach(g, gs); op.OnShown();
            Assert.IsFalse(gs.DropButton.gameObject.activeSelf, "PARTS before EQUIP: EQUIP stands in its place");
            gs.OpenTab(GarageScreen.Tab.Powers);
            Assert.IsTrue(gs.DropButton.gameObject.activeSelf, "POWERS before EQUIP: TO METR0NIKS shows and says what is missing");
            Assert.That(gs.DropBlocker(), Does.Contain("EQUIP"));
            var hand = (byte[])g.Campaign.Save.Hand.Clone();
            Assert.That(hand[0] != 0 && hand[1] != 0, "both open slots hold a power");
            Assert.IsTrue(gs.CloseFolds());
            Assert.IsFalse(gs.DropButton.gameObject.activeSelf, "back on PARTS: EQUIP again");
            op.EquipButton.onClick.Invoke();
            CollectionAssert.AreEqual(hand, g.Campaign.Save.Hand, "EQUIP keeps the powers fitted before it");
            Assert.IsTrue(g.Campaign.OpeningGarageDone, "frame and powers in: the garage gate opens");
        }

        [Test] public void EquipFirst_StillEmptiesThePowerSlots()
        {
            var g = new GameObject("game").AddComponent<HlGame>(); root = g.gameObject;
            var s = CampaignSave.NewCampaign(7); s.Opening = Opening.Intro | Opening.GarageMet; g.Campaign = new Campaign(s);
            var gs = GarageScreen.Create(g); gs.Show(true);
            var op = GarageOpening.Attach(g, gs); op.OnShown();
            op.EquipButton.onClick.Invoke();
            Assert.AreEqual(0, g.Campaign.Save.Hand[0]); Assert.AreEqual(0, g.Campaign.Save.Hand[1]);
            Assert.IsFalse(g.Campaign.OpeningGarageDone);
        }

        [Test] public void GarageLaterVisits_ShowTheUi()
        {
            var g = new GameObject("game").AddComponent<HlGame>(); root = g.gameObject;
            var s = CampaignSave.NewCampaign(7); s.Opening = Opening.Intro; g.Campaign = new Campaign(s); g.Campaign.MarkOpening(Opening.GarageMet);
            var gs = GarageScreen.Create(g); gs.Show(true);
            var op = GarageOpening.Attach(g, gs); op.OnShown();
            Assert.IsFalse(op.UiHidden);
        }
    }
}
