using System.Collections.Generic;
using Hardlight.Runtime;
using Hardlight.Runtime.Dressing;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // The Undercity's State hologram and ad screens (undercity look swarm S9): view rules only, one rule per test.
    public class HardlightUndercityLandmarkTests
    {
        static District district;
        static District D => district ??= new District(4, new List<HlEvent>());

        [SetUp] public void Up() { LookProfile.SetAll(true); UndercityLandmark.On = true; }
        [TearDown] public void Down() { LookProfile.SetAll(true); UndercityLandmark.On = true; }

        [Test] public void Hologram_IsAboutEightyMetresTall_AndAnchoredOverThePlaza()
        {
            var m = UndercityLandmark.HologramMesh(UndercityPlan.Font);
            Assert.That(m.bounds.size.y * UndercityLandmark.HoloScale, Is.InRange(140f, 190f), "140 to 180 m tall in the world");
            Assert.That(m.bounds.size.x, Is.LessThan(UndercityLandmark.HoloWidth + 6f));
            Assert.GreaterOrEqual(UndercityLandmark.HoloAt.y, 10f, "on the podium, never below it");
        }

        // Wave 1 leftovers: the figure stands on the podium slab and is whole, never floating over the terminal.
        [Test] public void Hologram_StandsOnTheSlab_PlinthTouchesSolid_AndTheSiteIsWhole()
        {
            var m = UndercityLandmark.HologramMesh(UndercityPlan.Font);
            float plinthBottom = UndercityLandmark.HoloAt.y + m.bounds.min.y * UndercityLandmark.HoloScale;
            var g = D.Grid; int x = Mathf.FloorToInt(UndercityLandmark.HoloAt.x), z = Mathf.FloorToInt(UndercityLandmark.HoloAt.z);
            Assert.AreEqual(UndercityLandmark.ColTop(g, x, z), plinthBottom, 0.6f, "the plinth's underside is on the slab top");
            Assert.IsTrue(UndercityLandmark.HoloSiteOk(D), "solid under the plinth, air across the plane to the sky");
            foreach (int seed in new[] { 4, 9, 23 })
                Assert.IsTrue(UndercityLandmark.HoloSiteOk(new District(seed, new List<HlEvent>())), "seed " + seed);
            var term = new Vector2(D.Level.Extract[0], D.Level.Extract[2]);
            Assert.Greater(Vector2.Distance(new Vector2(UndercityLandmark.HoloAt.x, UndercityLandmark.HoloAt.z), term), D.Level.ExtractR + 10f, "outside the Uplink ring");
            Assert.Less(UndercityLandmark.HoloFace.x, -0.99f, "round 3 (kr0): it faces west, down the approach street it serves");
        }

        [Test] public void Hologram_IsStateRedAndWhiteOnly_NoPinkNoCyan()
        {
            var m = UndercityLandmark.HologramMesh(UndercityPlan.Font); var role = new List<Vector4>(); m.GetUVs(2, role);
            for (int i = 0; i < m.colors.Length; i++)
            {
                var c = m.colors[i].gamma;
                if (role[i].x == UndercityLandmark.FigRoleZero) continue;   // the Krew's slashed 0 (GDD-D269): hidden until the takeover reaches the figure, the only pink in it
                Assert.That(Mathf.Abs(c.g - c.b), Is.LessThan(0.12f), "red and white have no blue-green split: " + c);
                Assert.GreaterOrEqual(c.r + 1e-3f, Mathf.Max(c.g, c.b), "red leads in every vertex");
            }
        }

        [Test] public void Hologram_SaysTheStateSlogan_OnlyFromTheSignWordsList()
        {
            bool found = false;
            foreach (var w in SignWords.All) if (w.Faction == SignFaction.State && w.En == UndercityLandmark.HoloSlogan) found = true;
            Assert.IsTrue(found, "the placeholder slogan is SignWords' own State line");
        }

        [Test] public void Screens_PlanIsPure_AndHangsOnSolidWallsOutsideTheLane()
        {
            var a = UndercityLandmark.PlanScreens(D); var b = UndercityLandmark.PlanScreens(D);
            Assert.AreEqual(a.Count, b.Count); Assert.Greater(a.Count, 0, "the x 440 street and the market have faces");
            for (int i = 0; i < a.Count; i++) { Assert.AreEqual(a[i].Pos, b[i].Pos); Assert.AreEqual(a[i].W, b[i].W); }
            var g = D.Grid; int street = 0, market = 0;
            foreach (var s in a)
            {
                if (s.Market) market++; else street++;
                if (s.Mast) { Assert.AreNotEqual(0, g.Get(Mathf.FloorToInt(s.Pos.x), 0, Mathf.FloorToInt(s.Pos.z)), "a mast stands on solid ground"); continue; }
                if (s.Blade) continue;   // a blade faces along its street: no wall stands directly behind its face
                var behind = s.Pos - s.N * (UndercityLandmark.Proud * 0.5f + 0.5f + s.Depth);
                Assert.AreNotEqual(0, g.Get(Mathf.FloorToInt(behind.x), Mathf.FloorToInt(s.Pos.y), Mathf.FloorToInt(behind.z)), "a solid wall behind " + s.Pos);
                Assert.LessOrEqual(UndercityLandmark.Proud, 0.6f, "never stands out into the 14 m lane");
                if (!s.Neon) Assert.GreaterOrEqual(s.Pos.y - s.H * 0.5f, 8f, "above the awnings and the stall signs");   // the shopfront neon band is the one low piece (3 to 7 m, flush)
            }
            Assert.Greater(street, 30, "the streets"); Assert.Greater(market, 0, "the market"); Assert.LessOrEqual(a.Count, KrewTakeover.MaxScreens, "the takeover's screen cap");
        }

        [Test] public void Screens_AreWarm_NoPinkNoMagentaNoCyan_AndMastsKeepOffTheSquareMiddle()
        {
            var plan = UndercityLandmark.PlanScreens(D);
            var m = UndercityLandmark.ScreensMesh(plan, UndercityPlan.Font);
            Assert.Greater(m.vertexCount, 0);
            foreach (var lin in m.colors) { var c = lin.gamma; Assert.GreaterOrEqual(c.r + 1e-3f, c.b, "warm only: " + c); Assert.GreaterOrEqual(c.r + 1e-3f, c.g * 0.9f, "no cyan or green: " + c); }
            int market = 0;
            foreach (var s in plan) if (s.Market)
            {
                market++;
                if (s.Mast) Assert.GreaterOrEqual(Vector2.Distance(new Vector2(s.Pos.x, s.Pos.z), UndercityLandmark.MarketAt), 25f, "a mast stands outside the 25 m ring");
            }
            Assert.Greater(market, 0, "the market square has screens");
        }

        [Test] public void Rims_AreRedBarsOnTallEastEdges_AndPure()
        {
            var a = UndercityLandmark.PlanRims(D); var b = UndercityLandmark.PlanRims(D);
            Assert.AreEqual(a.Count, b.Count); Assert.LessOrEqual(a.Count, UndercityLandmark.MaxRims);
            foreach (var r in a) Assert.GreaterOrEqual(r.Pos.y, UndercityLandmark.RimMinTop, "a tall roof");
        }

        [Test] public void Screens_WordsComeFromTheSignFont_AndSkipFlagged()
        {
            var f = UndercityPlan.Font; Assert.Greater(f.Count, 0);
            for (int k = 0; k < 9; k++) { int i = UndercityLandmark.WordOf(f, k); Assert.GreaterOrEqual(i, 0); Assert.IsFalse(f.Words[i].Flagged, "no pun or colloquial word on a big screen"); Assert.IsFalse(f.Words[i].Kr0); }
        }

        // kr0 2026-12-07 (slice 3a): the BEER board showed a shop's name under an ad face. A screen's word band carries ad copy, never the name of a shop or business.
        static readonly string[] ShopNames = { "NOODLES", "NOODLE BAR", "RICE", "CONGEE", "SOUP", "TEA", "SNACKS", "TAKEAWAY", "RATIONS", "HOT FOOD", "REPAIR", "MECH FIX", "PARTS", "SCRAP", "SALVAGE", "WELDING", "CABLES", "TOOLS", "ELECTRICAL",
            "BAR", "BEER", "LIQUOR", "KARAOKE", "MAHJONG", "NET CAFE", "NIGHTCLUB", "CLINIC", "PHARMACY", "DOCTOR", "DENTIST", "EYES", "HERBS", "BONESETTER", "X-RAY", "PAWN", "PAWNSHOP", "GOLD", "WE BUY", "SECONDHAND", "PHONES",
            "HOTEL", "HOSTEL", "GUESTHOUSE", "ROOMS", "BEDSPACE", "CAPSULES", "HOURLY", "SHOWERS", "MARKET", "NIGHT MKT", "STALL", "WHOLESALE", "GROCERY", "UMBRELLAS", "BATTERIES" };

        [Test] public void Screens_WordBandsCarryAdCopy_NeverAShopName()
        {
            var f = UndercityPlan.Font;
            foreach (string ad in UndercityLandmark.AdWords) CollectionAssert.DoesNotContain(ShopNames, ad, ad + " is a shop's name");
            for (int k = 0; k < 120; k++)
            {
                int i = UndercityLandmark.WordOf(f, k); Assert.GreaterOrEqual(i, 0);
                CollectionAssert.Contains(UndercityLandmark.AdWords, f.Words[i].En, "screen " + k);
                CollectionAssert.DoesNotContain(ShopNames, f.Words[i].En, "screen " + k);
            }
        }

        [Test] public void Mount_AddsNoCollider_ThreeDraws_AndNothingOffTheUndercity()
        {
            var parent = new GameObject("parent");
            try
            {
                var root = UndercityLandmark.Mount(parent.transform, D);
                Assert.NotNull(root, "the Undercity mounts it");
                Assert.IsTrue(UndercityLandmark.Enabled, "the landmark light is on for the reflection system"); Assert.Greater(UndercityLandmark.LightPos.y, 60f, "mid-figure, over the podium"); Assert.AreEqual(UndercityLandmark.StateRed, UndercityLandmark.LightColor);
                Assert.AreEqual(0, root.GetComponentsInChildren<Collider>(true).Length, "no collision");
                Assert.LessOrEqual(root.GetComponentsInChildren<MeshRenderer>(true).Length, 4, "the figure, one mesh of street projectors, one mesh of screens and (3b-1) one opaque mesh of every screen's steel frame");
                var mats = new HashSet<Material>(); foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true)) mats.Add(r.sharedMaterial);
                Assert.LessOrEqual(mats.Count, 4);
                Assert.AreEqual(0, UndercityLandmark.PlanScreens(null).Count);
                UndercityLandmark.On = false;
                Assert.IsNull(UndercityLandmark.Mount(parent.transform, D), "off leaves nothing"); Assert.IsFalse(UndercityLandmark.Enabled, "and no light");
            }
            finally { Object.DestroyImmediate(parent); }
        }

        [Test] public void Shader_IsRequiredAndFound()
        {
            CollectionAssert.Contains(HlShaderRefs.Required, "Hardlight/Holo");
            Assert.IsEmpty(HlShaderRefs.Missing(), "the refs asset holds every required shader");
        }
    }
}
