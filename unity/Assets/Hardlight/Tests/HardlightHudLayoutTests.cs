using System.Collections.Generic;
using System.IO;
using System.Linq;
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
        public void Hud_NoVitalsPanel_ThreeBarsWithNumbers()
        {
            using (var rig = new Rig())
            {
                var m = rig.Raid.Mechs[0]; m.Heat = 44f; m.Bw.Value = 46f; rig.Tick();
                var p1 = rig.Piece("Combat/P1");
                var img = p1.GetComponent<Image>(); Assert.IsTrue(img.sprite == null && img.color.a == 0f, "no cream panel (UI S4, canon hud-v1)");
                Assert.LessOrEqual(p1.sizeDelta.y, 200f, "the bars stay in 200 px");
                foreach (var n in new[] { "ARMOUR", "HEAT", "BANDWIDTH" }) Assert.IsNotNull(p1.Find(n), n + " bar");
                Assert.IsNotNull(p1.Find("HEAVY"), "the slim heavy line under heat");
                Assert.AreEqual("ARMOUR", rig.Hud.ArmourLabel); Assert.AreEqual("HEAT", rig.Hud.HeatLabel);
                Assert.AreEqual(Mathf.CeilToInt(m.Armor).ToString(), rig.Hud.ArmourNumber); Assert.AreEqual("44", rig.Hud.HeatNumber); Assert.AreEqual("46", rig.Hud.BandwidthNumber);
                m.Over = 2.5f; rig.Tick(); Assert.AreEqual("LOCKED 2.5 s", rig.Hud.HeatLabel, "HEAT says LOCKED n s");
                Assert.AreEqual(HlHud.Segments - 1, p1.Find("BANDWIDTH").Cast<Transform>().Count(t => t.name == "Seg"), "ten segments");
            }
        }

        [Test]
        public void Hud_BandwidthMarkersAtCost_KeyLabels()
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
                    Assert.AreEqual((i + 1).ToString(), rig.Hud.TickKey(i), "the ▼ carries its cast key");
                    var mark = rig.Piece("Combat/P1/BANDWIDTH/tick" + (i + 1));
                    Assert.AreEqual(HlUi.Down, mark.GetComponent<Image>().sprite, "a ▼ marker");
                    Assert.Greater(mark.anchoredPosition.y - mark.sizeDelta.y * 0.5f, HlHud.BarH * 0.5f, "above the bar");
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
                Assert.IsTrue(rig.Hud.CastRow(4).gameObject.activeSelf, "the Q row was up for the check");
            }
        }

        [Test]
        public void Hud_TopLeftStackBound()
        {
            var l = With("mortar"); l.Hand = new byte[] { 1, 4, 5 };   // five list rows: 1 2 3 R Q (a third slot holding Supply)
            using (var rig = new Rig(l))
            {
                var m = rig.Raid.Mechs[0]; m.Overclock = 5f; rig.Tick(); rig.Tick();
                Assert.AreEqual(5, rig.Hud.CastList().Count, "five rows up");
                Assert.IsTrue(rig.Hud.Effects.ChipActive(0), "an effect is up");
                var root = (RectTransform)rig.Hud.transform;
                foreach (var canvas in Canvases)
                {
                    var union = At(rig.Piece("Combat/P1"), root, canvas);
                    var parts = new List<RectTransform> { rig.Piece("Combat/Effect1"), rig.Piece("Combat/Comms") };
                    for (int i = 0; i < HlHud.CastRows; i++) parts.Add(rig.Hud.CastRow(i));
                    foreach (var r0 in parts)
                    {
                        var r = At(r0, root, canvas);
                        union = Rect.MinMaxRect(Mathf.Min(union.xMin, r.xMin), Mathf.Min(union.yMin, r.yMin), Mathf.Max(union.xMax, r.xMax), Mathf.Max(union.yMax, r.yMax));
                    }
                    Assert.LessOrEqual(canvas.y - union.yMin, 580f,   // 560 until the Krew comms card took a portrait (104 tall, kr0 2026-11-18)
                         $"{canvas}: the stack ends at y {canvas.y - union.yMin}");
                    var vitals = At(rig.Piece("Combat/P1"), root, canvas);
                    Assert.IsFalse(vitals.Overlaps(BossBarPlace.BarAt(BossBarPlace.TopY(canvas), canvas)), "the bars clear the boss bar's home");
                }
            }
        }

        [Test]
        public void Hud_CastListFromLoadout_DimUnderCost()
        {
            using (var rig = new Rig(With("mortar")))
            {
                var m = rig.Raid.Mechs[0]; var l = m.Loadout;
                float c0 = Bandwidth.Cost((Power)l.Hand[0], l.NetMkOf(l.Hand[0]), m.Stats.Uplink);
                m.Bw.Value = c0; rig.Tick();
                var list = rig.Hud.CastList();
                Assert.AreEqual(new[] { "1", "2", "R", "Q" }, list.Select(x => x.key).ToArray(), "the open slots, Trace, the shoulder (Q kept: kr0's default)");
                Assert.AreEqual(HudText.CastWords(NetsightView.Name((Power)l.Hand[0]).ToUpperInvariant(), c0), list[0].words, "[1] BLACKOUT 40");
                Assert.IsFalse(list[0].dim, "covered: lit");
                float c1 = Bandwidth.Cost((Power)l.Hand[1], l.NetMkOf(l.Hand[1]), m.Stats.Uplink);
                Assert.AreEqual(c1 > c0, list[1].dim, "a row under its cost is dim");
                m.Bw.Value = 0f; rig.Tick(); Assert.IsTrue(rig.Hud.CastList()[0].dim);
            }
            using (var rig = new Rig())
            {
                rig.Tick();
                Assert.IsFalse(rig.Hud.CastList().Any(x => x.key == "Q"), "no shoulder fitted: no Q row");
                Assert.IsFalse(rig.Hud.CastList().Any(x => x.key == "3"), "a locked third slot: no row");
            }
        }

        [Test]
        public void Hud_ScrapTopRight()
        {
            using (var rig = new Rig())
            {
                rig.Raid.Mechs[0].Scrap = 142; rig.Tick();
                Assert.AreEqual("142", rig.Hud.ScrapText, "the number by a gear (canon hud-v1)");
                Assert.IsTrue(rig.Hud.ScrapRoot.Find("Gear") != null, "a gear image (the shout font has no ⚙)");
                var root = (RectTransform)rig.Hud.transform;
                foreach (var canvas in Canvases)
                {
                    var r = At(rig.Hud.ScrapRoot, root, canvas);
                    Assert.Greater(r.xMin, canvas.x * 0.75f, $"{canvas}: right"); Assert.Greater(r.yMin, canvas.y * 0.6f, $"{canvas}: top");
                }
            }
        }

        [Test]
        public void Hud_ComboSitsUnderTheCrackdownAndScrap()
        {
            using (var rig = new Rig())
            {
                rig.Raid.Mechs[0].Combo = 3; rig.Tick();
                var root = (RectTransform)rig.Hud.transform;
                foreach (var canvas in Canvases)
                {
                    var scrap = At(rig.Hud.ScrapRoot, root, canvas); var combo = At(rig.Hud.ComboRoot, root, canvas);
                    // the combo root is a point (zero size) at the word's middle; the COMBO word rises ComboHead above it (the 4 degree tilt moves it a few px, hence the margin)
                    Assert.LessOrEqual(combo.yMax + HlHud.ComboHead, scrap.yMin - HlHud.ComboGap + 4f, $"{canvas}: the combo block starts below the scrap plate");
                }
            }
        }

        [Test]
        public void Hud_BossBeatUnderBar_NotTopLine()
        {
            using (var rig = new Rig())
            {
                var r = rig.Raid; r.Wave = 5; r.Phase = ExtractPhase.Boss;
                r.Enemies.Add(new Enemy { Id = 900, Kind = EnemyKind.Boss, Hp = 100, MaxHp = 100, X = r.Mechs[0].X, Z = r.Mechs[0].Z + 40, R = 4, H = 12 });
                rig.Tick();
                Assert.IsNull(rig.Hud.WaveText, "the top line hides while the bar carries the beat");
                Assert.AreEqual(ExtractHud.UnderBar(r), rig.Hud.BossBeatText);
                Assert.AreEqual("JUGGERNAUT", rig.Hud.BossLabel);
                // review S5: the bar docks near the top while it carries the beat (canon hud-v1)
                var c = new Vector2(1920f, 1080f);
                Assert.LessOrEqual(c.y - (BossBarPlace.TopY(c, true) + BossBarPlace.BarH), 40f, "docked: JUGGERNAUT within 40 px of the top");
                var size = ((RectTransform)rig.Hud.transform).rect.size;
                if (size.y >= 600f && rig.Hud.BossBarRect.y >= BossBarPlace.TopY(size, true) - 0.5f) Assert.LessOrEqual(size.y - rig.Hud.BossBarRect.yMax, 40f, "the live bar is docked");
            }
            var raid = new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1); raid.Phase = ExtractPhase.Boss;
            StringAssert.StartsWith("UPLINK CHARGING ", PlayerWords.UplinkCharging(40)); Assert.AreEqual("UPLINK CHARGING 40% · HOLD THE ZONE", PlayerWords.UplinkCharging(40));
            Assert.AreEqual("UPLINK CHARGED · DROP THE JUGGERNAUT", ExtractHud.ChargedText, "NC-1: names what to drop");
            Assert.AreEqual("UPLINK CHARGED · DROP THE ELITE", ExtractHud.ChargedElite, "NC-1: the Elite variant");
            // every beat fits under the bar at its size
            var go = new GameObject("beat width", typeof(RectTransform), typeof(Text));
            try
            {
                var t = go.GetComponent<Text>(); t.font = HlUi.Shout; t.fontSize = HlHud.BeatSize; t.horizontalOverflow = HorizontalWrapMode.Overflow;
                foreach (var s in new[] { PlayerWords.UplinkCharging(100), ExtractHud.ChargedText, ExtractHud.ChargedElite, ExtractHud.PausedText, ExtractHud.DropBoss })
                { t.text = s; Assert.LessOrEqual(t.preferredWidth + 8f, BossBarPlace.BarW, s + " fits under the bar"); }
            }
            finally { Object.DestroyImmediate(go); }
        }

        // Review R2-M1: in co-op the partner card takes the docked band (16:9, 16:10), so the bar goes to the old home under it, never to the bottom.
        [Test]
        public void Hud_CoopBossBar_StaysNearTheTop_ClearOfThePartnerCard()
        {
            foreach (var canvas in new[] { new Vector2(1920f, 1080f), new Vector2(1920f, 1200f) })
            {
                var busy = new List<Rect>();
                HlHud.BusyFor(canvas, new HlHud.HudUp { Vitals = true, Scrap = true, Partner = true }, busy);
                var partner = new Rect(PartnerCard.At.x, canvas.y + PartnerCard.At.y - PartnerCard.Size.y, PartnerCard.Size.x, PartnerCard.Size.y);
                Assert.IsTrue(BossBarPlace.BarAt(BossBarPlace.TopY(canvas, true), canvas).Overlaps(partner), canvas + ": self-test, the docked band meets the card");
                float y = BossBarPlace.Choose(BossBarPlace.TopY(canvas, true), new Rect(), canvas, busy, true);
                var bar = BossBarPlace.BarAt(y, canvas);
                Assert.LessOrEqual(canvas.y - bar.yMax, 230f, canvas + ": the bar's top within 230 px of the top");
                Assert.Greater(bar.yMin, canvas.y * 0.5f, canvas + ": never below the middle");
                Assert.IsFalse(bar.Overlaps(partner), canvas + ": clear of the partner card");
            }
            using (var rig = new Rig(null, 2))
            {   // the live 2-player HUD: the partner card is one of the busy rects it hands to Choose
                var r = rig.Raid; var m = r.Mechs[0]; r.Phase = ExtractPhase.Boss;
                r.Enemies.Add(new Enemy { Id = 901, Kind = EnemyKind.Boss, Hp = 100, MaxHp = 100, X = m.X, Z = m.Z - 80, R = 4, H = 12 });   // behind the lens: no column
                rig.Hud.SetLocalSlot(0); rig.Tick(); rig.Tick();
                var size = ((RectTransform)rig.Hud.transform).rect.size;
                if (size.x < 1900f || size.y < 1000f) return;   // the batch screen's canvas is too small to lay out: the pure check above holds
                var partner = new Rect(PartnerCard.At.x, size.y + PartnerCard.At.y - PartnerCard.Size.y, PartnerCard.Size.x, PartnerCard.Size.y);
                Assert.LessOrEqual(size.y - rig.Hud.BossBarRect.yMax, 230f); Assert.IsFalse(rig.Hud.BossBarRect.Overlaps(partner));
            }
        }

        [Test]
        public void Hud_ReticleUnchanged()
        {
            using (var rig = new Rig())
            {
                rig.Tick();
                var cross = rig.Piece("Combat/Crosshair");
                var want = new[] { ("Ring", 120f), ("Cross", 96f), ("HoldTrack", 190f), ("Hold", 190f), ("Text", 320f), ("Timing", 120f),
                    ("WinchTrack", 230f), ("WinchArc", 230f), ("WinchPip0", 16f), ("WinchPip1", 16f), ("WinchPip2", 16f), ("Text", 420f), ("HeatTrack", 160f), ("HeatArc", 160f),   // U3: heat on the reticle, a left arc inside the winch ring; GDD-D168 (9ed10d08): the latched winch's arc, pips and hint ride the crosshair, hidden until latched
                    ("Text", 1600f) };   // the S2 tree: rings, cross, the hold ring and label, timing, the grade
                Assert.AreEqual(want.Length, cross.childCount, "the crosshair group keeps its children");
                for (int i = 0; i < want.Length; i++)
                {
                    var c = (RectTransform)cross.GetChild(i);
                    Assert.AreEqual(want[i].Item1, c.name, "child " + i); Assert.AreEqual(want[i].Item2, c.sizeDelta.x, 0.01f, c.name + " size");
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
            lines.Add(ExtractHud.DropBoss + " · 99%"); lines.Add(ExtractHud.DropElite + " · 99%"); lines.Add(ExtractHud.ChargedTop); lines.Add(ExtractHud.ChargedEliteTop);   // UI S4: with the boss up its beat sits under the bar; an Elite alone keeps the top line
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
        /// The Warden is built (GDD-D133, behind its switch) and names itself when it is the boss (release pass 2026-11-18), so WARDEN is no longer banned.
        internal static bool IsBadBoss(string s) => Regex.IsMatch(s, @"\bBOSS\b");

        [Test]
        public void TwoMarksCloseTogether_PutTheLeftOnesKeyOnItsLeft()
        {
            var open = new[] { true, true, false };
            var xs = new[] { HudText.TickX(40f, HlHud.BarW), HudText.TickX(25f, HlHud.BarW), 0f };   // Blackout 40, Decoy 25: "▼2▼1" before
            Assert.IsFalse(HudText.KeyOnLeft(0, xs, open), "the right mark keeps its key on the right");
            Assert.IsTrue(HudText.KeyOnLeft(1, xs, open), "the left one moves its key to the left: 2▼ ▼1");
            xs[1] = HudText.TickX(5f, HlHud.BarW);
            Assert.IsFalse(HudText.KeyOnLeft(1, xs, open), "far apart: both keys on the right");
        }

        [Test]
        public void APodTagsLabel_ReadsAt720()
        {
            Assert.GreaterOrEqual(LoopHud.PodLabelSize * 720f / 1080f, 21f, "release pass: at least 21 px on a 720 screen");
        }

        [Test]
        public void ACardOverAThreat_FadesToFaded_AndComesBackWhenClear()
        {
            var card = new Rect(550, 754, HlHud.ExtractW, HlHud.ExtractH);
            Assert.IsTrue(HudCover.Covers(card, card.center), "a walker under the card");
            Assert.IsFalse(HudCover.Covers(card, new Vector2(card.center.x, card.yMin - 300f)), "one well below it");
            float a = 1f; for (int i = 0; i < 60; i++) a = HudCover.Step(a, true, 1f / 60f);
            Assert.AreEqual(HudCover.Faded, a, 1e-4f, "faded in a second");
            for (int i = 0; i < 60; i++) a = HudCover.Step(a, false, 1f / 60f);
            Assert.AreEqual(1f, a, 1e-4f, "back once clear");
        }

        [Test]
        public void TheWordScan_FailsOnPlantedOldNames_AndPassesTheNewOnes()
        {
            foreach (var bad in new[] { "ZONE CHARGED", "EXTRACTION  ·  50%", "EXTRACTING", "GET TO THE UPLINK NODE", "the uplink node", "Get to the Upl1nk", "UPL1NK" }) Assert.IsTrue(IsBad(bad), bad);
            foreach (var ok in new[] { "GET TO THE UPLINK", "Get to the Upl<color=#ff4f9a>1</color>nk...", "UPLINK READY", "EXTRACT ▸ ENTER", "EXTRACTED!", "HOLD THE ZONE · 40%" }) Assert.IsFalse(IsBad(ok), ok);
            Assert.IsTrue(IsBadBoss("BOSS")); Assert.IsFalse(IsBadBoss("WARDEN"), "the Warden names itself");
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
            var krew = KrewLines.Load();
            foreach (CommsBeat b in System.Enum.GetValues(typeof(CommsBeat)))
                for (int v = 0; v < krew.VariantCount(b); v++)
                {
                    var kl = krew.Variant(b, v);
                    Assert.IsFalse(IsBad(CommsLines.Styled(kl, kl.Length)), b + " (Krew line): " + CommsLines.Styled(kl, kl.Length));
                }
            for (var b = CommsBeat.GetToUplink; b <= CommsBeat.ChargeDone; b++)
            {
                var line = CommsLines.For(b);
                if (line == null) continue;   // JuggernautIncoming and ZonePaused speak only from the lines file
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

        // quiet beacons rec 2: no pod tag or arrow over the beat band (the boss bar and beat, else the Uplink strip card; "HOLD TREPAIRE")
        [Test]
        public void PodTagsAndArrows_StayOutOfTheBeatBand()
        {
            var canvas = new Vector2(1920, 1080);   // the HUD canvas at any 16:9 size (CanvasScaler, match 0.5)
            foreach (var px in new[] { new Vector2(1920, 1080), new Vector2(1280, 720) })
                foreach (var band in new[] { HlHud.BeatBandFor(canvas, Hardlight.Runtime.Ui.BossBarPlace.TopY(canvas, false), false, false), HlHud.BeatBandFor(canvas, Hardlight.Runtime.Ui.BossBarPlace.TopY(canvas, true), true, false), HlHud.BeatBandFor(canvas, -1f, false, true) })
                {
                    Assert.Greater(band.width, 0f);
                    // a tag dropped on the band's middle moves off it
                    var mid = band.center - canvas * 0.5f; var tag = PodTagLayout.Resolve(mid, canvas, -canvas.y * 0.5f + 330f, new List<Vector2>(), band);
                    var box = new Rect(tag.x - PodTagLayout.HalfW, tag.y - PodTagLayout.Below, PodTagLayout.HalfW * 2, PodTagLayout.Above + PodTagLayout.Below);
                    Assert.IsFalse(box.Overlaps(new Rect(band.x - canvas.x * 0.5f, band.y - canvas.y * 0.5f, band.width, band.height)), $"tag at {px}");
                    // an arrow toward a pod straight ahead and up, off the top of the screen, drops below the band with room
                    var keep = PodWatch.ToScreen(band, canvas, px.x, px.y);
                    for (float x = keep.xMin; x <= keep.xMax; x += 40f)
                    {
                        Assert.IsTrue(PodWatch.EdgeArrow(new Vector3(x, px.y + 600f, 30f), px.x, px.y, PodWatch.ArrowMargin * px.y / 1080f, keep, out var pos, out _));
                        if (pos.x < keep.xMin || pos.x > keep.xMax) continue;
                        float k = px.y / 1080f;
                        bool below = pos.y <= keep.yMin - PodWatch.ArrowRoom * k + 0.01f, above = pos.y - PodWatch.LabelDrop * k >= keep.yMax + PodWatch.ArrowRoom * k - 0.01f;
                        Assert.IsTrue(below || above, $"arrow at {pos} on {px}, band {keep}: the arrow and its label clear it");
                    }
                }
        }

        // ---- release pass 2026-11-18 (playtester run 2, findings 7, 8, 9, 11, 12)

        [Test]
        public void TheBossBar_StaysHome_AndFadesWhileTheBossIsUnderIt()
        {
            var c = new Vector2(1920f, 1080f);
            Assert.AreEqual(BossBarPlace.TopY(c, true), BossBarPlace.Home(c, null, true), "docked near the top");
            Assert.AreEqual(BossBarPlace.TopY(c, false), BossBarPlace.Home(c, new List<Rect> { BossBarPlace.BarAt(BossBarPlace.TopY(c, true), c) }, true), "the partner card's band: the old home, still the top");
            var bar = BossBarPlace.BarAt(BossBarPlace.TopY(c, true), c);
            Assert.AreEqual(BossBarPlace.FadedAlpha, BossBarPlace.AlphaFor(bar, Rect.MinMaxRect(900f, 600f, 1100f, 1200f)), "the boss under it: faded");
            Assert.AreEqual(1f, BossBarPlace.AlphaFor(bar, Rect.MinMaxRect(900f, 100f, 1100f, 400f)), "the boss below it: full");
            Assert.AreEqual(1f, BossBarPlace.AlphaFor(bar, new Rect()), "no boss on screen: full");
            Assert.GreaterOrEqual(BossBarPlace.NameFloor, 0.5f, "the name never fades past half");
        }

        [Test]
        public void AnEdgeMark_SlidesInClearOfTheHud_AlongItsOwnRay()
        {
            var c = new Vector2(1920f, 1080f); var busy = new List<Rect>(); HlHud.BusyFor(c, new HlHud.HudUp { Vitals = true, Scrap = true }, busy);
            var vit = HlHud.VitalsRect(c);
            var edge = new Vector2(vit.center.x - c.x * 0.5f, vit.center.y - c.y * 0.5f);   // a mark pinned on the stat block (it cut BANDWIDTH)
            var p = HlHud.ClearOfHud(edge, c, busy);
            var at = p + c * 0.5f;
            foreach (var r in busy) Assert.IsFalse(at.x > r.xMin - HlHud.ArrowRadius && at.x < r.xMax + HlHud.ArrowRadius && at.y > r.yMin - HlHud.ArrowRadius && at.y < r.yMax + HlHud.ArrowRadius, $"clear of {r}");
            Assert.Less(Vector2.Angle(edge, p), 0.5f, "it still points the same way");
            var free = new Vector2(0f, -400f); Assert.AreEqual(free, HlHud.ClearOfHud(free, c, busy), "a mark in the clear stays put");
        }

        [Test]
        public void PodArrowLabels_StackInsteadOfPrintingOnEachOther()
        {
            var placed = new List<Rect> { new Rect(400f, 300f, 160f, HlPodHud.LabelH) };
            var at = HlPodHud.StackLabel(new Vector2(500f, 310f), 180f, placed);
            Assert.IsFalse(new Rect(at.x - 90f, at.y - HlPodHud.LabelH * 0.5f, 180f, HlPodHud.LabelH).Overlaps(placed[0]), "REPAIR 87 M no longer lies on OVERCLOCK 65 M");
            Assert.AreEqual(new Vector2(500f, 600f), HlPodHud.StackLabel(new Vector2(500f, 600f), 180f, placed), "a free label stays");
        }

        [Test]
        public void PodTags_KeepOutOfTheContractStrip()
        {
            var c = new Vector2(1920f, 1080f); var strip = LoopHud.ContractStripRect(c);
            var keep = LoopHud.KeepWithStrip(default, c); Assert.AreEqual(strip, keep);
            var under = new Vector2(strip.center.x - c.x * 0.5f - 300f, strip.center.y - c.y * 0.5f);   // REPAIR 0.9 under the CONTRACT card
            var pos = PodTagLayout.Resolve(under, c, -c.y * 0.5f + 330f, new List<Vector2>(), keep);
            var box = new Rect(pos.x - PodTagLayout.HalfW + c.x * 0.5f, pos.y - PodTagLayout.Below + c.y * 0.5f, PodTagLayout.HalfW * 2f, PodTagLayout.Above + PodTagLayout.Below);
            Assert.IsFalse(box.Overlaps(strip));
        }

        [Test]
        public void TheCrackdownStrip_IsItsOwnBlock_WithATitleAndATierAndATallBar()
        {
            using (var rig = new Rig())
            {
                var cd = rig.Hud.Crackdown;
                Assert.GreaterOrEqual(CrackdownStrip.Gap, 8f, "clear of the scrap count, so it does not read as \"0 CRACKDOWN\"");
                Assert.AreEqual("CRACKDOWN · TIER 0", cd.LabelText.text); Assert.AreEqual("CRACKDOWN · TIER 9", CrackdownStrip.Label(9));   // GDD-D158: no MAX (implementer compile fix)
                Assert.GreaterOrEqual(cd.LabelText.fontSize, 28, "kr0 2026-11-20: more visible");
                Assert.GreaterOrEqual(cd.Bar.sizeDelta.y, 18f, "the meter is at least 18 px at 1080");
            }
        }

        [Test]
        public void TheCrackdownStrip_SitsOnADarkPlate_ForContrast()
        {
            using (var rig = new Rig())
            {
                var plate = rig.Hud.Crackdown.Backing;
                Assert.IsNotNull(plate);
                Assert.GreaterOrEqual(plate.color.a, 0.6f, "opaque enough to read over a bright street");
                Assert.Less(0.2126f * plate.color.r + 0.7152f * plate.color.g + 0.0722f * plate.color.b, 0.15f, "dark, so the State red and the label stand off it");
            }
        }

        [Test]
        public void TheCrackdownStrip_SitsAboveTheScrapCount_InItsKeepOutBox()
        {
            using (var rig = new Rig())
            {
                rig.Tick();
                var root = (RectTransform)rig.Hud.transform; var busy = new List<Rect>();
                foreach (var canvas in Canvases)
                {
                    var scrap = At(rig.Hud.ScrapRoot, root, canvas); var strip = At(rig.Hud.Crackdown.Root, root, canvas);
                    Assert.GreaterOrEqual(strip.yMin, scrap.yMax + 8f, $"{canvas}: kr0 2026-11-23: the Crackdown meter on top, the scrap count under it");
                    HlHud.BusyFor(canvas, new HlHud.HudUp { Scrap = true }, busy);
                    var box = busy[0];
                    Assert.GreaterOrEqual(strip.xMin, box.xMin - 0.5f, $"{canvas}: inside the scrap's keep-out box"); Assert.LessOrEqual(strip.xMax, box.xMax + 0.5f, $"{canvas}");
                    Assert.LessOrEqual(strip.yMax, box.yMax + 0.5f, $"{canvas}: the box reaches the plate's top"); Assert.GreaterOrEqual(scrap.yMin, box.yMin - 0.5f, $"{canvas}: and the scrap count's foot");
                    Assert.Greater(strip.yMin, canvas.y * 0.5f, $"{canvas}: still in the top half");
                }
            }
        }

        [Test]
        public void TheEffectChip_KeepsItsTitle_Line_AndBar_OnSeparateRows()
        {
            var host = new GameObject("chips", typeof(RectTransform));
            try
            {
                var row = EffectsRow.Create(host.transform);
                float Top(RectTransform r) => r.anchoredPosition.y;   // pivot top
                float Bottom(RectTransform r) => r.anchoredPosition.y - r.sizeDelta.y;
                var name = row.ChipNameRect(0); var line = row.ChipLineRect(0); var bar = row.ChipBar(0);
                Assert.GreaterOrEqual(Bottom(name) + 0.01f, Top(line), "the title is above the line");
                Assert.GreaterOrEqual(Bottom(line) + 0.01f, Top(bar), "the line is above the bar: the title is not on its own fill");
                Assert.GreaterOrEqual(Bottom(bar), -EffectChips.Height - 0.01f, "the bar stays in the chip");
                Assert.GreaterOrEqual(row.ChipLineSize(0), 22);
            }
            finally { Object.DestroyImmediate(host); }
        }

        // ---- op 2 playtest 2026-11-23 (U1, U2): text on text

        [Test]
        public void TheWaveCallStrip_StepsUnderTheToast_SoTheyNeverOverlap()
        {
            const float H = 1080f;
            float Top(float yUp) => H * 0.5f - yUp + LoopHud.StripH * 0.5f;                       // the strip's top, down from the canvas top
            float toastBottom = HlHud.ToastY(false) + HlHud.ToastH * 0.5f;
            Assert.AreEqual(LoopHud.StripHomeY, LoopHud.StripY(false, H), "no toast: home");
            Assert.GreaterOrEqual(Top(LoopHud.StripY(true, H)), toastBottom, "a toast up: the strip starts under it");
        }

        [Test]
        public void TheRelayTip_StepsOffAMarkerChip_AndStaysHomeOtherwise()
        {
            var canvas = new Vector2(1920f, 1080f); var home = RelayFx.CallAt + new Vector2(0f, -52f); var size = new Vector2(420f, 40f);
            var none = new List<Rect>();
            Assert.AreEqual(home, RelayFx.ClearTip(home, size, canvas, none), "nothing in the way: home");
            var tipRect = new Rect(canvas.x * 0.5f + home.x - size.x * 0.5f, canvas.y * 0.5f + home.y - size.y * 0.5f, size.x, size.y);
            var marker = new List<Rect> { RelayFx.MarkerRect(tipRect.center) };   // a marker standing right on the tip
            var at = RelayFx.ClearTip(home, size, canvas, marker);
            var moved = new Rect(canvas.x * 0.5f + at.x - size.x * 0.5f, canvas.y * 0.5f + at.y - size.y * 0.5f, size.x, size.y);
            Assert.AreNotEqual(home, at); Assert.IsFalse(moved.Overlaps(marker[0]), "the tip clears the marker");
        }

        [Test]
        public void TheKrewCard_ShrinksWhileABossIsUp()
        {
            Assert.AreEqual(1f, CommsCard.ScaleFor(false));
            Assert.Less(CommsCard.ScaleFor(true), 0.8f);
            using (var rig = new Rig())
            {
                rig.Tick(); var card = rig.Hud.Comms; Assert.IsNotNull(card);
                Assert.AreEqual(1f, card.Size, "no boss: full size");
            }
        }

        [Test] public void TheCallOutAndTip_AreInvisibleWhileTheSplicePromptShows()   // playtest 2026-11-25: cards half covered "HOLD E · SPLICE RELAY"
        {
            Assert.AreEqual(0f, RelayFeel.CallAlphaOver(true, 0.5f, RelayFeel.CallLife), "prompt up: nothing over it");
            Assert.AreEqual(RelayFeel.CallAlpha(0.5f, RelayFeel.CallLife), RelayFeel.CallAlphaOver(false, 0.5f, RelayFeel.CallLife), 1e-6f, "no prompt: the card's own fade");
            Assert.Greater(RelayFeel.CallAlpha(0.5f, RelayFeel.CallLife), 0f);
        }
    }
}
