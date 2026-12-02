using System.IO;
using System.Linq;
using System.Reflection;
using Hardlight.InkKit;
using Hardlight.Runtime;
using Hardlight.Runtime.Feel;
using Hardlight.Runtime.Garage;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Hardlight.Tests
{
    // UI S4 fixes before main (verifier pass 2, art/hardlight/playtest/2026-11-16-ui-s4/README.md, N1 to N8, and kr0's 2026-11-17 brand and
    // wording). Views only; one rule per test.
    public class HardlightUiS4FixTests
    {
        HlGame g;
        [SetUp] public void Make() { g = new GameObject("game").AddComponent<HlGame>(); g.Campaign = new Campaign(CampaignSave.NewCampaign(7)); }
        [TearDown] public void Drop() { Object.DestroyImmediate(g.gameObject); HlGame.DevConsoleOpen = null; }

        // ---- N1: the garage camera always uses its own front pose

        [Test]
        public void GarageCamera_LooksAtTheBay_NeverTheSky()
        {
            var at = new Vector3(0f, 400f, 0f);
            foreach (float t in new[] { 0f, 3.3f, 17f, 120f, 9999f })
                foreach (var nudge in new[] { Vector3.zero, new Vector3(2f, 3f, 0f), new Vector3(-2f, -1f, 1f) })
                {
                    GarageStage.FrontPose(at, t, nudge, out var pos, out var rot);
                    var f = rot * Vector3.forward;
                    Assert.That(f.y, Is.InRange(-0.35f, 0.05f), $"level or a little down at t {t}, nudge {nudge}");
                    Assert.Greater(f.z, 0.9f, "toward the bay's back wall");
                    Assert.That((pos - at - GarageStage.FrontPos).magnitude, Is.LessThanOrEqualTo(GarageStage.FrontDrift.magnitude + 1e-4f), "the drift stays small");
                }
        }

        [Test]
        public void MenuCamera_TakesNoRaidLensHold()
        {
            var go = new GameObject("lens"); var cam = go.AddComponent<Camera>(); var fx = go.AddComponent<HlCameraFx>(); fx.Init(cam);
            try
            {
                var sky = Quaternion.Euler(-89f, 0f, 0f);
                cam.transform.SetPositionAndRotation(new Vector3(0, 20, 0), sky);
                bool menu = false; fx.MenuCamera = () => menu;
                fx.Hold(5f);                                                  // the raid's last hit-stop, with the lens pitched at the sky
                Assert.IsTrue(fx.Holding);
                GarageStage.FrontPose(Vector3.zero, 0f, Vector3.zero, out var pos, out var rot);
                cam.transform.SetPositionAndRotation(pos, rot);
                fx.RenderForTest(false);
                Assert.Less(Quaternion.Angle(sky, cam.transform.rotation), 0.01f, "self-test: in a raid the held pose renders");
                fx.RenderForTest(true);
                menu = true;                                                  // the garage
                fx.RenderForTest(false);
                Assert.Less(Quaternion.Angle(rot, cam.transform.rotation), 0.01f, "the garage renders its own pose");
                Assert.IsFalse(fx.Holding, "the raid's hold is dropped");
                fx.Hold(1f); Assert.IsFalse(fx.Holding, "no hold starts on a menu camera");
            }
            finally { typeof(HlCameraFx).GetMethod("OnDestroy", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(fx, null); Object.DestroyImmediate(go); }
        }

        // ---- N2: the night sky never reads as a dead screen

        [Test]
        public void NightSky_IsAnIndigoWash_NeverBlack()
        {
            foreach (var v in new[] { HlLook.Night, HlDayNight.Blend(1f) })
            {
                Assert.GreaterOrEqual(v.SkyTop.grayscale, HlLook.NightSkyFloor, "the zenith");
                Assert.GreaterOrEqual(v.Background.grayscale, HlLook.NightSkyFloor, "the clear colour");
                Assert.GreaterOrEqual(v.SkyBottom.grayscale - v.SkyTop.grayscale, 0.04f, "a lighter horizon: the sky has a gradient");
                Assert.Greater(v.SkyTop.b, v.SkyTop.r); Assert.Greater(v.SkyTop.b, v.SkyTop.g);   // indigo, not grey
            }
            Assert.Less(HlLook.Night.SkyTop.grayscale, HlLook.Day.SkyTop.grayscale, "still night");
        }

        // ---- N6: raid HUD lines hide when the report opens

        [Test]
        public void PodsLostLine_HidesOffTheStreet()
        {
            var go = new GameObject("pods");
            try
            {
                var hud = HlPodHud.Create(go.transform);
                hud.ShowLost(PodWatch.LostLine(2));
                hud.Tick(0.01f, true); Assert.IsTrue(hud.LostVisible, "on the street");
                hud.Tick(0.01f, false); Assert.IsFalse(hud.LostVisible, "behind the receipt: hidden");
            }
            finally { Object.DestroyImmediate(go); }
        }

        // ---- N7: one line at a time in the toast band

        [Test]
        public void BreatherStrip_WaitsForTheWaveClearedToast()
        {
            int waves = RulesProfile.Default.Waves.Length;
            Assert.IsTrue(LoopHud.BreatherShows(1, waves, 3f, false));
            Assert.IsFalse(LoopHud.BreatherShows(1, waves, 3f, true), "WAVE 1 CLEARED is up: the strip waits");
            Assert.IsFalse(LoopHud.BreatherShows(waves, waves, 3f, false), "no breather after the last wave");
            Assert.IsFalse(LoopHud.BreatherShows(1, waves, 0f, false), "no breather, no strip");
        }

        // Review S1 / pass 3: only the WAVE n CLEARED toast holds the countdown; a dash toast in the breather leaves it up
        [Test]
        public void BreatherStrip_IgnoresADashToast()
        {
            var hud = HlHud.Create();
            try
            {
                int waves = RulesProfile.Default.Waves.Length;
                hud.OnEvent(new HlEvent { Type = HlEv.WaveCleared, A = 1 });
                Assert.IsTrue(hud.ClearedToastUp, "self-test: WAVE 1 CLEARED is up");
                Assert.IsFalse(LoopHud.BreatherShows(1, waves, 3f, hud.ClearedToastUp));
                hud.Lane.Tick(1.0f);   // a second into WAVE 1 CLEARED
                hud.OnEvent(new HlEvent { Type = HlEv.DashDenied, A = 0, B = 1, V = 0.5f });
                Assert.AreEqual(1, hud.Lane.Waiting, "P2 (DP-14): the dash toast waits its turn in the centre lane");
                Assert.IsTrue(hud.ClearedToastUp, "the dash toast never replaces WAVE 1 CLEARED: the breather waits for it alone");
                Assert.IsFalse(LoopHud.BreatherShows(1, waves, 3f, hud.ClearedToastUp));
                hud.Lane.Tick(Hardlight.Runtime.Ui.ToastLane.ToastTime - 1.0f + 0.05f);   // the cleared toast ends while the dash toast is still fresh
                Assert.IsTrue(hud.ToastUp, "the dash toast is up");
                Assert.IsFalse(hud.ClearedToastUp, "a dash toast is not the cleared one");
                Assert.IsTrue(LoopHud.BreatherShows(1, waves, 3f, hud.ClearedToastUp), "the countdown still shows");
            }
            finally { Object.DestroyImmediate(hud.gameObject); }
        }

        // ---- pass 3: a falling pod's arrow reads its ground distance, not its altitude
        [Test]
        public void PodArrow_ReadsTheGroundDistance()
        {
            var mech = new Vector3(100f, 2f, 50f);
            Assert.AreEqual(14f, PodWatch.GroundMetres(mech, new Vector3(114f, 5100f, 50f)), 1e-3f, "a pod 14 m away, still high in the air");
            Assert.AreEqual("14 m", HlPodHud.DistText(PodWatch.GroundMetres(mech, new Vector3(100f, 900f, 64f))));
        }

        // ---- N8: the Shotgun reads as a gun; the part line stays inside the shelf

        [Test]
        public void Shotgun_ShowsTwoBores_NoGlowPlate()
        {
            var root = new GameObject("rig");
            try
            {
                var b = Breaker.Build(root.transform);
                var l = Loadout.Starter(); l.Fitted[(int)Parts.Get("shotgun").Slot] = "shotgun";
                ItemViews.Mount(b, l);
                var all = b.GetComponentsInChildren<Renderer>(true);
                var barrels = all.Where(r => r.name == ItemMounts.ShotgunBarrel).ToArray();
                var rings = all.Where(r => r.name == ItemMounts.ShotgunRing).ToArray();
                var bores = all.Where(r => r.name == ItemMounts.ShotgunBore).ToArray();
                Assert.AreEqual(2, barrels.Length); Assert.AreEqual(2, rings.Length); Assert.AreEqual(2, bores.Length);
                var fore = b.ArmL.Find("ForearmL");
                foreach (var ring in rings)
                {
                    var bore = bores.OrderBy(x => (x.transform.localPosition - ring.transform.localPosition).sqrMagnitude).First();
                    Assert.Greater(bore.transform.localPosition.z, ring.transform.localPosition.z, "the dark bore sits in front of its ring");
                    Assert.Less(ring.transform.localScale.x, 0.5f, "a ring the width of one barrel, not a plate over both");
                }
                Assert.IsFalse(fore.GetComponentsInChildren<Renderer>(true).Any(r => r.transform.localScale.x > 0.6f && r.transform.localScale.z < 0.2f && r.transform.localPosition.z > 2f), "no flat plate across the muzzles");
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void Garage_PartLine_HangsUnderTheTiles_ForEveryPart()
        {
            var s = GarageScreen.Create(g); s.Show(true); s.Refresh();
            var line = s.Line; var rt = line.rectTransform;
            Assert.IsTrue(line.gameObject.activeInHierarchy, "U2: the description line is on show in the detail panel");
            Assert.AreEqual(TextAnchor.UpperLeft, line.alignment, "it can only grow down");
            float top = rt.anchoredPosition.y + rt.sizeDelta.y / 2, bottom = rt.anchoredPosition.y - rt.sizeDelta.y / 2;
            Assert.LessOrEqual(top, GarageScreen.LineTop + 0.01f, "under the tile grid");
            Assert.GreaterOrEqual(bottom, -318f + 23f, "clear of the fit button (its top is at -295)");
            Assert.LessOrEqual(GarageScreen.LineTop, 154f - GarageScreen.ListH, "the line starts below the last visible tile row");
            foreach (var p in Parts.All)
            {
                line.text = GarageScreen.PartLine(p, p.Slot);
                Assert.LessOrEqual(line.preferredHeight, GarageScreen.LineH + 1f, p.Id + ": three lines at most");
                Assert.AreEqual(string.IsNullOrEmpty(p.Verb) ? p.Desc : p.Verb, GarageScreen.PartLine(p, p.Slot), p.Id + ": the verb, or the description when there is none");
            }
            Assert.AreEqual(Parts.Get("rail").Verb, GarageScreen.PartLine(Parts.Get("rail"), Slot.ArmR));
            Assert.AreEqual(Parts.Get("shotgun").Desc, GarageScreen.PartLine(Parts.Get("shotgun"), Slot.ArmR));
        }

        // ---- N4: the dev console's Enter never presses a screen's button

        [Test]
        public void DevConsoleOpen_HoldsTheSubmitGuard()
        {
            var es = new GameObject("es", typeof(UnityEngine.EventSystems.EventSystem)).GetComponent<UnityEngine.EventSystems.EventSystem>();
            g.EventSystemForGuard = () => es;
            var late = typeof(HlGame).GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.NonPublic);
            try
            {
                late.Invoke(g, null);                                     // the phase's opening frame
                if (HlGame.SubmitKeyDown(UnityEngine.InputSystem.Keyboard.current)) Assert.Inconclusive("a submit key is down on this machine");
                late.Invoke(g, null); Assert.IsFalse(g.SubmitGuarded, "self-test: keys up, menus take Enter");
                bool open = true; HlGame.DevConsoleOpen = () => open;
                for (int i = 0; i < 3; i++) { late.Invoke(g, null); Assert.IsTrue(g.SubmitGuarded, "console open: guarded"); Assert.IsFalse(es.sendNavigationEvents); }
                open = false;                                             // the frame it closes: the quiet rule decides (keys up here, so it lifts)
                late.Invoke(g, null); Assert.IsFalse(g.SubmitGuarded); Assert.IsTrue(es.sendNavigationEvents);
            }
            finally { Object.DestroyImmediate(es.gameObject); }
        }

        // ---- kr0 2026-11-17: the slashed zero

        [Test]
        public void EveryStyledWordmark_CarriesTheSlash()
        {
            var title = TitleScreen.Create(g); title.Show(true);
            var hud = HlHud.Create();
            try
            {
                int styled = 0;
                foreach (var t in title.GetComponentsInChildren<Text>(true).Concat(hud.GetComponentsInChildren<Text>(true)))
                {
                    if (!Brand.IsStyled(t.text)) continue;
                    styled++;
                    Assert.IsNotNull(t.GetComponent<SlashedZero>(), t.name + " '" + t.text + "' goes through Brand.Style");
                }
                Assert.GreaterOrEqual(styled, 2, "the title logo and the HUD's title wordmark");
            }
            finally { Object.DestroyImmediate(hud.gameObject); }
        }

        [Test]
        public void NoStyledZero_IsWrittenOutsideBrand()
        {
            var root = Path.Combine(Application.dataPath, "Hardlight");
            foreach (var dir in new[] { "Runtime", "Dev" })
                foreach (var f in Directory.GetFiles(Path.Combine(root, dir), "*.cs", SearchOption.AllDirectories))
                {
                    if (f.Replace('\\', '/').Contains("/Tests/") || Path.GetFileName(f) == "Brand.cs") continue;
                    StringAssert.DoesNotContain("<color=#ff4f9a>0</color>", File.ReadAllText(f), f + ": use Brand.WordmarkText, WordmarkCaps or Kr0Caps");
                }
        }

        [Test]
        public void SlashedZero_SitsOnThePinkZero()
        {
            var cgo = new GameObject("canvas", typeof(Canvas)); cgo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            try
            {
                var t = Brand.Style(HlUi.Label(cgo.transform, "", 120, HlUi.Paper, Vector2.zero, new Vector2(900, 190), TextAnchor.MiddleLeft, true, 5f), Brand.WordmarkText);
                Canvas.ForceUpdateCanvases(); t.SetVerticesDirty(); Canvas.ForceUpdateCanvases();
                var sz = t.GetComponent<SlashedZero>(); sz.Place();
                if (sz.Slashes == 0) Assert.Inconclusive("the canvas built no mesh in this batch run");
                Assert.AreEqual(1, sz.Slashes, "one pink glyph: the 0 (the outline copies are ink)");
                var zero = sz.Zeros[0]; var r = t.rectTransform.rect;
                Assert.IsTrue(r.Contains(zero.center), "inside the text box");
                Assert.Less(zero.center.x, r.center.x, "Metr0niks is left-aligned: the 0 is in the left half");
                var bar = t.transform.parent.Find(SlashedZero.BarName) as RectTransform; var edge = t.transform.parent.Find(SlashedZero.EdgeName) as RectTransform;
                Assert.IsNotNull(bar); Assert.IsNotNull(edge); Assert.IsNull(t.transform.parent.Find("Slash cut"), "kr0 2026-12-02: no dark cut any more, the slash is pink");
                Assert.AreEqual(1, t.transform.parent.GetComponentsInChildren<RectTransform>().Count(r => r.name == SlashedZero.BarName), "ONE slash");
                Assert.AreEqual((Color)Brand.Pink, bar.GetComponent<Image>().color, "a pink slash, like the website's 0");
                Assert.AreEqual((Color)Hardlight.InkKit.Ink.Ink0, edge.GetComponent<Image>().color, "with a thin dark outline");
                Assert.IsTrue(zero.Contains(t.rectTransform.InverseTransformPoint(bar.position)), "the slash crosses the 0");
                Assert.Greater(bar.GetSiblingIndex(), t.transform.GetSiblingIndex(), "the pink bar is over the ring");
                Assert.Less(edge.GetSiblingIndex(), t.transform.GetSiblingIndex(), "the outline is behind the ring: it shows in the hole and round the ends only");
                Assert.That(bar.localEulerAngles.z, Is.InRange(30f, 85f), "a / from lower left to upper right");
                Assert.Less(bar.sizeDelta.y, zero.width * 0.25f, "thin");
                Assert.Greater(edge.sizeDelta.y, bar.sizeDelta.y); Assert.Greater(edge.sizeDelta.x, bar.sizeDelta.x, "the outline is a little bigger all round");
            }
            finally { Object.DestroyImmediate(cgo); }
        }

        [Test]
        public void TheSlash_IsPink_OnAPanel_AndOnAPinkButton_WithAnInkOutline()
        {
            var cgo = new GameObject("canvas", typeof(Canvas)); cgo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            try
            {
                var panel = new GameObject("panel", typeof(RectTransform), typeof(Image)); panel.transform.SetParent(cgo.transform, false);
                panel.GetComponent<Image>().color = new Color(0.2f, 0.3f, 0.5f, 1f);
                var label = Brand.Style(HlUi.Label(panel.transform, "", 60, HlUi.Paper, Vector2.zero, new Vector2(600, 90), TextAnchor.MiddleLeft, true, 2f), Brand.WordmarkCaps);
                Canvas.ForceUpdateCanvases(); label.SetVerticesDirty(); Canvas.ForceUpdateCanvases();
                var sz = label.GetComponent<SlashedZero>(); sz.Place();
                if (sz.Slashes == 0) Assert.Inconclusive("the canvas built no mesh in this batch run");
                Assert.AreEqual((Color)Brand.Pink, panel.transform.Find(SlashedZero.BarName).GetComponent<Image>().color, "on a panel: pink, not the panel's colour");
                var pinkSz = StyledOnButton(cgo.transform, Hardlight.InkKit.Ink.Pink); pinkSz.Place();
                Assert.AreEqual((Color)Hardlight.InkKit.Ink.Ink0, SlashedZero.EdgeColor(), "the outline is the ink");
                Assert.IsTrue(pinkSz.OnPinkButton(), "on a pink button the ring keeps its dark rim and the slash its dark outline");
            }
            finally { Object.DestroyImmediate(cgo); }
        }

        // kr0 2026-11-30: the styled 0 gets a dark rim on a pink button only.
        static SlashedZero StyledOnButton(Transform canvas, Color button)
        {
            var b = HlUi.Button(canvas, "", Vector2.zero, new Vector2(600, 90), button, () => { }, 64);
            var t = Brand.Style(b.GetComponentInChildren<Text>(), PlayerWords.ToMetr0niks);
            Canvas.ForceUpdateCanvases(); t.SetVerticesDirty(); Canvas.ForceUpdateCanvases();
            return t.GetComponent<SlashedZero>();
        }

        [Test]
        public void ThePinkZero_GetsADarkRim_OnAPinkButton()
        {
            var cgo = new GameObject("canvas", typeof(Canvas)); cgo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            try
            {
                var sz = StyledOnButton(cgo.transform, Hardlight.InkKit.Ink.Pink);
                Assert.IsTrue(sz.OnPinkButton());
                if (sz.Slashes == 0) Assert.Inconclusive("the canvas built no mesh in this batch run");
                Assert.IsTrue(sz.Rimmed, "TO METR0NIKS: the 0 carries its ink rim");
            }
            finally { Object.DestroyImmediate(cgo); }
        }

        [Test]
        public void ThePinkZero_HasNoRim_OffAPinkButton()
        {
            var cgo = new GameObject("canvas", typeof(Canvas)); cgo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            try
            {
                var sz = StyledOnButton(cgo.transform, HlUi.Dark);
                Assert.IsFalse(sz.OnPinkButton());
                if (sz.Slashes == 0) Assert.Inconclusive("the canvas built no mesh in this batch run");
                Assert.IsFalse(sz.Rimmed, "a dark button: the 0 stays as it was");
                var label = Brand.Style(HlUi.Label(cgo.transform, "", 60, HlUi.Paper, new Vector2(0, 200), new Vector2(600, 90), TextAnchor.MiddleLeft, true, 2f), Brand.WordmarkCaps);
                Canvas.ForceUpdateCanvases(); label.SetVerticesDirty(); Canvas.ForceUpdateCanvases();
                Assert.IsFalse(label.GetComponent<SlashedZero>().Rimmed, "a plain label: no rim");
            }
            finally { Object.DestroyImmediate(cgo); }
        }

        [Test]
        public void GarageWallSign_CarriesTheSlash()
        {
            var root = new GameObject("wall");
            try
            {
                var tm = GarageKit.Tag(root.transform, Brand.WordmarkCaps + "  <size=40>REFIT BAY</size>", Vector3.zero, 0f, 1.8f, Color.white, FontStyle.BoldAndItalic);
                var slash = tm.transform.Find(Brand.SlashName);
                Assert.IsNotNull(slash, "the wall sign's pink 0 has its slash");
                Assert.IsNotNull(tm.transform.Find(Brand.SlashEdgeName), "with a thin dark outline behind it");
                Assert.AreEqual((Color32)Brand.Pink, (Color32)slash.GetComponent<MeshRenderer>().sharedMaterial.GetColor("_BaseColor"), "the slash is pink (kr0 2026-12-02), not a dark cut");
                var lb = tm.GetComponent<MeshRenderer>().localBounds;
                Assert.IsTrue(lb.Contains(new Vector3(slash.localPosition.x, slash.localPosition.y, lb.center.z)), "on the sign");
                Assert.Less(slash.localPosition.x, lb.center.x, "METR0NIKS comes first: the 0 is left of the middle");
                var kr0 = GarageKit.Tag(root.transform, Brand.Kr0Caps, Vector3.zero, 0f, 1.7f, Color.white);
                Assert.IsNotNull(kr0.transform.Find(Brand.SlashName), "the KR0 tag too");
                Assert.IsNull(GarageKit.Tag(root.transform, "AUTHORISED", Vector3.zero, 0f, 1f, Color.white).transform.Find(Brand.SlashName), "no slash on plain words");
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
