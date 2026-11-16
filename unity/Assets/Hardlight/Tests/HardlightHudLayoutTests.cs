using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Hardlight.Runtime;
using Hardlight.Runtime.Feel;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Hardlight.Tests
{
    // UI build S2, the raid HUD (kr0's ASSET-057 notes, 2026-11-15: armour and heat as bars, the Bandwidth meter with them and its ticks, no flat
    // card at the bottom; LORE-D8: one name, Uplink, and JUGGERNAUT on the boss). Views only; one rule per test.
    public class HardlightHudLayoutTests
    {
        static Loadout With(params string[] ids)
        {
            var l = Loadout.Starter();
            foreach (var id in ids) l.Fitted[(int)Parts.Get(id).Slot] = id;
            return l;
        }

        sealed class Rig : System.IDisposable
        {
            public HlHud Hud; public Camera Cam; public Raid Raid;
            public Rig(Loadout l = null, int players = 1)
            {
                Raid = players == 1 ? new Raid(HlTune.Seed, 1, false, HlTune.Seed, HlTune.MechSpeed, new[] { l ?? Loadout.Starter() }, 1, null)
                                    : new Raid(HlTune.Seed, players, true, HlTune.Seed, null, null, 1);
                Hud = HlHud.Create(); Hud.TipDt = 0.016f;
                var go = new GameObject("hud layout cam"); Cam = go.AddComponent<Camera>();
                var m = Raid.Mechs[0]; go.transform.position = new Vector3(m.X, m.Y + 12f, m.Z - 20f); go.transform.LookAt(new Vector3(m.X, m.Y, m.Z));
            }
            public void Tick(int idx = 0) => Hud.Tick(Raid, idx, Cam, Vector3.zero, false);
            public RectTransform Piece(string path) { var t = Hud.transform.Find(path) as RectTransform; Assert.IsNotNull(t, path); return t; }
            public void Dispose() { Object.DestroyImmediate(Hud.gameObject); Object.DestroyImmediate(Cam.gameObject); }
        }

        // A RectTransform's rect on a canvas of this size (bottom-left origin), from its anchors and offsets up to the HUD's root: the layout as
        // the CanvasScaler would place it at that size, whatever the batch Editor's own screen is. Scale and rotation are left out.
        static Rect At(RectTransform rt, RectTransform root, Vector2 canvas)
        {
            if (rt == root) return new Rect(0f, 0f, canvas.x, canvas.y);
            var p = At((RectTransform)rt.parent, root, canvas);
            var min = p.min + Vector2.Scale(rt.anchorMin, p.size) + rt.offsetMin;
            var max = p.min + Vector2.Scale(rt.anchorMax, p.size) + rt.offsetMax;
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        static readonly Vector2[] Canvases = { new Vector2(1920f, 1080f), new Vector2(1920f, 1200f), new Vector2(2520f, 1080f) };   // 16:9, 16:10, 21:9 (Expand)

        // ---- the vitals panel

        [Test]
        public void TheVitalsPanel_HoldsArmourHeatHeavyAndBandwidth_InAtMost200Px()
        {
            using (var rig = new Rig())
            {
                rig.Tick();
                var p1 = rig.Piece("Combat/P1");
                Assert.LessOrEqual(p1.sizeDelta.y, 200f, "at most 200 px high at 1080 p");
                foreach (var n in new[] { "ARMOUR", "HEAT", "HEAVY", "BANDWIDTH" }) Assert.IsNotNull(p1.Find(n), n + " is in the vitals panel");
                Assert.AreEqual("ARMOUR", rig.Hud.ArmourLabel); Assert.AreEqual("HEAT", rig.Hud.HeatLabel);
            }
        }

        [Test]
        public void TheBandwidthBar_HasOneTickPerOpenSlot_AtItsCost_WithTheMkAndTheUplinkAntenna()
        {
            var l = With("uplink"); l.NetMk[l.Hand[0]] = 2;
            using (var rig = new Rig(l))
            {
                var m = rig.Raid.Mechs[0]; Assert.IsTrue(m.Stats.Uplink, "the antenna is fitted");
                rig.Tick();
                for (int i = 0; i < Loadout.HandSize; i++)
                {
                    var pw = (Power)l.Hand[i];
                    if (pw == Power.None) { Assert.IsNull(rig.Hud.TickX(i), "a closed slot has no tick"); continue; }
                    float cost = Bandwidth.Cost(pw, l.NetMkOf(l.Hand[i]), true);
                    Assert.AreEqual(HudText.TickX(cost, HlHud.BarW), rig.Hud.TickX(i).Value, 1e-3f, pw + " sits at its cost");
                    Assert.AreEqual((i + 1).ToString(), rig.Hud.TickKey(i), "the tick carries its cast key");
                }
                Assert.AreNotEqual(Bandwidth.Cost((Power)l.Hand[0], 2, true), Bandwidth.Cost((Power)l.Hand[0], 1, false), "Mk II with the antenna moves the tick");
            }
        }

        [Test]
        public void ATick_LightsExactlyWhenTheMeterCoversItsCost()
        {
            using (var rig = new Rig())
            {
                var m = rig.Raid.Mechs[0]; var pw = (Power)m.Loadout.Hand[0];
                float cost = Bandwidth.Cost(pw, m.Loadout.NetMkOf(m.Loadout.Hand[0]), m.Stats.Uplink);
                m.Bw.Value = cost - 0.5f; rig.Tick(); Assert.IsFalse(rig.Hud.TickLit(0), "short by half a point");
                m.Bw.Value = cost; rig.Tick(); Assert.IsTrue(rig.Hud.TickLit(0), "covered");
                Assert.IsTrue(HudText.TickLit(cost, cost)); Assert.IsFalse(HudText.TickLit(cost - 0.01f, cost));
            }
        }

        [Test]
        public void TheTabCap_LightsWhenAPowerIsAffordable()
        {
            using (var rig = new Rig())
            {
                var m = rig.Raid.Mechs[0];
                m.Bw.Value = 0f; rig.Tick(); Assert.IsFalse(rig.Hud.TabLit);
                m.Bw.Value = HlTune.BandwidthMax; rig.Tick(); Assert.IsTrue(rig.Hud.TabLit);
            }
        }

        [Test]
        public void Solo_ShowsNoP1Anywhere_CoopHeadsTheVitalsWithThePilotTagInItsColour()
        {
            using (var rig = new Rig())
            {
                rig.Hud.SetLocalSlot(0); rig.Tick();
                Assert.IsNull(rig.Hud.PilotTagShown);
                foreach (var t in rig.Hud.GetComponentsInChildren<Text>(false))
                    Assert.IsFalse(Regex.IsMatch(t.text, @"\bP\d\b"), "solo prints a pilot number: " + t.text);
            }
            using (var rig = new Rig(null, 2))
            {
                rig.Hud.SetLocalSlot(1); rig.Tick(1);
                Assert.AreEqual("P2", rig.Hud.PilotTagShown);
                var tag = rig.Piece("Combat/P1").GetComponentsInChildren<Text>(false);
                bool coloured = false; foreach (var t in tag) if (t.text == "P2" && t.color == PartnerCard.SlotColour(1)) coloured = true;
                Assert.IsTrue(coloured, "the tag is in the pilot's colour");
            }
        }

        [Test]
        public void ArmourAndHeat_DifferByColour_AtEveryHeat_AndHeatWarmsTowardOrangeNearTheLock()
        {
            using (var rig = new Rig())
            {
                var m = rig.Raid.Mechs[0];
                foreach (float h in new[] { 10f, 95f }) { m.Heat = h; rig.Tick(); AssertDistinct(rig.Hud.ArmourColour, rig.Hud.HeatColour, "heat " + h); }
                m.Heat = 100f; m.Over = 2f; rig.Tick(); AssertDistinct(rig.Hud.ArmourColour, rig.Hud.HeatColour, "locked");
            }
            var cool = HudText.HeatColour(0.1f, false); var hot = HudText.HeatColour(0.95f, false);
            Assert.AreEqual(HudText.HeatCool, cool);
            Assert.Greater(hot.r, cool.r + 0.3f, "near the lock it is nearly orange");
            Assert.AreEqual(Hardlight.InkKit.Ink.Orange, HudText.HeatColour(1f, true), "locked: orange");
            Assert.AreEqual("LOCKED 2.5 s", HudText.HeatLabel(2.5f, false)); Assert.AreEqual("HEAT x1.5", HudText.HeatLabel(0f, true)); Assert.AreEqual("HEAT", HudText.HeatLabel(0f, false));
            Assert.AreSame(HudText.HeatLabel(1.23f, false), HudText.HeatLabel(1.21f, false), "built once per tenth");
        }

        // Distinct enough to read apart at a glance: the channels differ by at least 0.25 in sum (pink #ff4f9a vs orange differs in green and blue).
        static void AssertDistinct(Color a, Color b, string what) =>
            Assert.Greater(Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b), 0.25f, what + ": armour " + a + " vs heat " + b);

        // ---- the bottom cleared, the top-left stack

        [Test]
        public void NothingOfTheCombatRoot_SitsInTheBottom20Percent_InSolo_ButTheTipTheCrosshairAndThePods()
        {
            using (var rig = new Rig(With("mortar")))
            {
                rig.Tick();
                var root = (RectTransform)rig.Hud.transform; var combat = rig.Piece("Combat");
                var exempt = new HashSet<string> { "Tip", "TipGhostA", "TipGhostB", "Crosshair", "Arrows" };   // the tip and nudge card, the crosshair group, pods and edge marks
                foreach (var canvas in Canvases)
                    foreach (var g in combat.GetComponentsInChildren<Graphic>(false))
                    {
                        bool skip = false;
                        for (var t = g.transform; t != combat; t = t.parent) if (exempt.Contains(t.name)) { skip = true; break; }
                        if (skip || !g.enabled) continue;
                        var r = At(g.rectTransform, root, canvas);
                        Assert.GreaterOrEqual(r.yMin, canvas.y * 0.2f - 0.5f, $"{canvas}: {g.name} under {g.transform.parent.name} sits in the bottom 20% at {r}");
                    }
                Assert.IsTrue(rig.Hud.AbilityCap.gameObject.activeSelf, "the Q cap was up for the check");
            }
        }

        [Test]
        public void TheTopLeftStack_EndsAbove440_WithCommsAnEffectAndTheConditionUp()
        {
            using (var rig = new Rig())
            {
                var m = rig.Raid.Mechs[0]; m.Overclock = 5f; rig.Tick();
                Assert.IsTrue(rig.Hud.Effects.ChipActive(0), "an effect is up");
                var root = (RectTransform)rig.Hud.transform;
                foreach (var canvas in Canvases)
                {
                    var union = At(rig.Piece("Combat/P1"), root, canvas);
                    foreach (var path in new[] { "Combat/Effect1", "Combat/Comms" })
                    {
                        var r = At(rig.Piece(path), root, canvas);
                        union = Rect.MinMaxRect(Mathf.Min(union.xMin, r.xMin), Mathf.Min(union.yMin, r.yMin), Mathf.Max(union.xMax, r.xMax), Mathf.Max(union.yMax, r.yMax));
                    }
                    var chip = LoopHud.ChipAt(false);   // LoopHud's own canvas, the same scaler: top-left anchored
                    float chipFoot = -chip.y + LoopHud.ChipH;
                    Assert.LessOrEqual(canvas.y - union.yMin, 440f, $"{canvas}: the stack ends at y {canvas.y - union.yMin}");
                    Assert.LessOrEqual(chipFoot, HlHud.VitalsTop + HlHud.VitalsH, "the condition tag sits inside the vitals panel");
                    var vitals = At(rig.Piece("Combat/P1"), root, canvas);
                    Assert.IsFalse(vitals.Overlaps(BossBarPlace.BarAt(BossBarPlace.TopY(canvas), canvas)), "the vitals clear the boss bar's home");
                }
            }
        }

        [Test]
        public void InCoop_ThePartnerCard_SitsRightOfTheVitals()
        {
            Assert.GreaterOrEqual(PartnerCard.At.x, HlHud.VitalsX + HlHud.VitalsW, "right of the panel");
            Assert.AreEqual(-HlHud.VitalsTop, PartnerCard.At.y, "level with it");
        }

        // Review S2 M1: every string the top line can carry, measured in its font, clears the vitals in solo and the partner card in co-op.
        [Test]
        public void EveryTopLine_ClearsTheVitalsInSolo_AndThePartnerCardInCoop()
        {
            var lines = new List<string> { "GET READY", "WAVE 4/4 · 99 LEFT", "WAVE 4/4 · 199 LEFT" };
            var r = new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1); r.Phase = ExtractPhase.Boss;
            lines.Add(HudText.TopLine(r, 0));                                   // no boss up yet: the Juggernaut is on its way
            r.ChargeBossId = 77; lines.Add(HudText.TopLine(r, 0));              // the Elite alone
            CollectionAssert.Contains(lines, ExtractHud.DropBoss); CollectionAssert.Contains(lines, ExtractHud.DropElite);
            // GDD-D112 (main): the charge rides the boss beat, and the hold at 100% says so
            lines.Add(ExtractHud.DropBoss + " · 99%"); lines.Add(ExtractHud.DropElite + " · 99%"); lines.Add(ExtractHud.ChargedText); lines.Add(ExtractHud.ChargedElite);
            var go = new GameObject("top line width", typeof(RectTransform), typeof(Text));
            try
            {
                var t = go.GetComponent<Text>(); t.font = HlUi.Shout; t.fontSize = 52; t.horizontalOverflow = HorizontalWrapMode.Overflow;
                foreach (var s in lines)
                {
                    t.text = s; float half = t.preferredWidth * 0.5f + 6f;   // its outline and shadow in
                    Assert.Greater(1920f * 0.5f - half, HlHud.VitalsX + HlHud.VitalsW, "solo: " + s + " clears the vitals");
                    Assert.Greater(1920f * 0.5f + HudText.CoopWaveShift - half, PartnerCard.At.x + PartnerCard.Size.x, "co-op: " + s + " clears the partner card");
                }
            }
            finally { Object.DestroyImmediate(go); }
        }

        // Review S2 S2: a tick is a notch over the bar's top rim, never through the BANDWIDTH word.
        [Test]
        public void TheTicks_SitOnTheTopRim_ClearOfTheBandwidthWord()
        {
            using (var rig = new Rig())
            {
                rig.Tick();
                Assert.IsTrue(rig.Hud.TickX(0).HasValue);
                var tick = rig.Piece("Combat/P1/BANDWIDTH/tick1");
                float foot = tick.anchoredPosition.y - tick.sizeDelta.y * 0.5f;
                Assert.GreaterOrEqual(foot, HlHud.WordH * 0.5f, "the notch's foot is above the word's glyphs");
                Assert.LessOrEqual(foot, HlHud.BarH * 0.5f, "and it still touches the bar");
            }
        }

        [Test]
        public void TheFooterControlsLine_IsGone()
        {
            Assert.IsNull(typeof(HlHud).GetProperty("FooterText"), "no FooterText");
            using (var rig = new Rig())
            {
                rig.Tick();
                foreach (var t in rig.Hud.GetComponentsInChildren<Text>(false)) StringAssert.DoesNotContain("LMB", t.text, "no line of keys on the raid HUD");
                foreach (var name in new[] { "Hand1", "Hand2", "Hand3", "Net" }) Assert.IsNull(rig.Hud.transform.Find("Combat/" + name), name + " (the old bottom hand) is gone");
            }
        }

        // ---- the wave line

        [Test]
        public void TheWaveLine_CountsWaves1To4_AndSaysNothingAtTheFifth()
        {
            var r = new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1); r.Wave = 0;
            Assert.AreEqual("GET READY", HudText.WaveLine(r, 0));
            for (int w = 1; w <= 4; w++) { r.Wave = w; Assert.AreEqual($"WAVE {w}/4 · 7 LEFT", HudText.WaveLine(r, 7)); }
            r.Wave = 5; Assert.IsNull(HudText.WaveLine(r, 3), "no WAVE 5/5");
            r.Wave = 4; r.Phase = ExtractPhase.Approach; Assert.IsNull(HudText.WaveLine(r, 0), "the Uplink beats take over");
        }

        [Test]
        public void TheWaveToasts_SayLastWaveOnTheFourth_AndNothingAtTheFifth()
        {
            Assert.AreEqual("Wave 2", HudText.WaveToast(2, 5)); Assert.AreEqual("Last wave", HudText.WaveToast(4, 5)); Assert.IsNull(HudText.WaveToast(5, 5));
            Assert.AreEqual("Wave 4 cleared", HudText.ClearedToast(4, 5)); Assert.IsNull(HudText.ClearedToast(5, 5));
        }

        // ---- the words (a scan with a self-test, like the Ping one in HardlightBandwidthGainTests)

        static readonly string[] Scanned = { "Runtime/HlHud.cs", "Runtime/Ui/LoopHud.cs", "Runtime/Ui/Comms.cs", "Runtime/Ui/PartnerCard.cs", "Runtime/Ui/EffectsRow.cs",
            "Runtime/Ui/NetsightScreen.cs", "Runtime/Ui/NetsightDash.cs", "Runtime/Ui/PlayerWords.cs", "Runtime/NetsightView.cs", "Runtime/TipNudges.cs", "Runtime/FirstRaidTip.cs" };
        // the boss's words are checked where the beats, the banner and the bar are made
        static readonly string[] BossScanned = { "Runtime/HlHud.cs", "Runtime/Ui/PlayerWords.cs" };

        /// True when a player string uses an old name for the objective's beats: EXTRACTION, ZONE CHARGED, EXTRACTING, "uplink node" (any case),
        /// or the leet "Upl1nk" with a bare 1 (the 1 must carry the crew pink, LORE-D8).
        internal static bool IsBad(string s)
        {
            if (s.Contains("EXTRACTION") || s.Contains("ZONE CHARGED") || s.Contains("EXTRACTING")) return true;
            if (Regex.IsMatch(s, @"(?i)uplink\s+node")) return true;
            return Regex.IsMatch(s.Replace("Upl<color=#ff4f9a>1</color>nk", "").Replace("UPL<color=#ff4f9a>1</color>NK", ""), @"(?i)upl1nk");
        }

        /// The boss's words in the beats, the banner and the bar: JUGGERNAUT, never BOSS (the old bar label) or WARDEN (an unbuilt boss, NC-3).
        internal static bool IsBadBoss(string s) => Regex.IsMatch(s, @"\bBOSS\b") || Regex.IsMatch(s, @"(?i)\bwarden\b");

        [Test]
        public void TheWordScan_FailsOnPlantedOldNames_AndPassesTheNewOnes()
        {
            foreach (var bad in new[] { "ZONE CHARGED", "EXTRACTION  ·  50%", "EXTRACTING", "GET TO THE UPLINK NODE", "the uplink node", "Get to the Upl1nk", "UPL1NK" }) Assert.IsTrue(IsBad(bad), bad);
            foreach (var ok in new[] { "GET TO THE UPLINK", "Get to the Upl<color=#ff4f9a>1</color>nk...", "UPLINK READY", "EXTRACT ▸ ENTER", "EXTRACTED!", "HOLD THE ZONE · 40%" }) Assert.IsFalse(IsBad(ok), ok);
            Assert.IsTrue(IsBadBoss("BOSS")); Assert.IsTrue(IsBadBoss("WARDEN")); Assert.IsTrue(IsBadBoss("Warden · weak point"));
            Assert.IsFalse(IsBadBoss("JUGGERNAUT")); Assert.IsFalse(IsBadBoss("Boss")); Assert.IsFalse(IsBadBoss("DROP THE JUGGERNAUT"));
        }

        [Test]
        public void NoPlayerString_UsesAnOldNameForTheUplinkBeats_OrABareUpl1nk()
        {
            var lit = new Regex("\"((?:[^\"\\\\]|\\\\.)*)\"");
            var bad = new List<string>();
            foreach (var rel in Scanned)
            {
                string path = Path.Combine(Application.dataPath, "Hardlight", rel);
                Assert.IsTrue(File.Exists(path), rel + " exists");
                bool comms = rel.EndsWith("Comms.cs");   // CommsLines' raw lines carry the plain 1: the card prints them through Styled (next test)
                foreach (var line in File.ReadAllLines(path))
                    foreach (Match m in lit.Matches(HardlightBandwidthGainTests.StripComment(line)))
                    {
                        var s = m.Groups[1].Value;
                        if (comms) s = Regex.Replace(s, @"(?i)upl1nk", "Upl<color=#ff4f9a>1</color>nk");
                        if (IsBad(s)) bad.Add(Path.GetFileName(path) + ": " + s);
                    }
            }
            foreach (var rel in BossScanned)
                foreach (var line in File.ReadAllLines(Path.Combine(Application.dataPath, "Hardlight", rel)))
                    foreach (Match m in lit.Matches(HardlightBandwidthGainTests.StripComment(line)))
                        if (IsBadBoss(m.Groups[1].Value)) bad.Add(rel + ": " + m.Groups[1].Value);
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        [Test]
        public void EveryCommsLine_AsPrinted_ColoursTheUpl1nksOne()
        {
            for (var b = CommsBeat.GetToUplink; b <= CommsBeat.ChargeDone; b++)
            {
                var line = CommsLines.For(b);
                Assert.IsFalse(IsBad(CommsLines.Styled(line, line.Length)), b + ": " + CommsLines.Styled(line, line.Length));
            }
            StringAssert.Contains("Upl<color=#ff4f9a>1</color>nk", CommsLines.Styled(CommsLines.GetToUplink, CommsLines.GetToUplink.Length));
        }

        [Test]
        public void OneName_TheHudTheMapAndTheWordsSayUplink()
        {
            Assert.AreEqual("Uplink", PlayerWords.Uplink); Assert.AreEqual("UPLINK", PlayerWords.UplinkCaps);
            StringAssert.Contains(PlayerWords.UplinkCaps, ExtractHud.GetTo); StringAssert.Contains(PlayerWords.UplinkCaps, ExtractHud.Ready);
            var r = new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1); r.Phase = ExtractPhase.Approach;
            StringAssert.StartsWith("UPLINK", NetsightView.ExtractLabel(r, r.Mechs[0]));
            r.Phase = ExtractPhase.Choose; Assert.AreEqual(ExtractHud.Ready, NetsightView.ExtractLabel(r, r.Mechs[0]));
        }
    }
}
