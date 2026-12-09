using Hardlight.Runtime.Dressing;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // LookProfile.Snapshot (Sandbox Look tab, slice 4): Capture then Apply restores the whole look, one Changed, a JSON round trip, and no PlayerPrefs write.
    // Slice 5: the shipped looks file (Resources/Looks/shipped-looks.json) is the Settings list; today's file is the code table; a bad file falls back.
    public class LookProfileSnapshotTests
    {
        string shaderPref, stylePref;

        [SetUp] public void On() { LookProfile.SetAll(true); LookProfile.SetShader(LookProfile.DefaultShader); LookProfile.SetStyle(LookProfile.DefaultStyle); shaderPref = Pref(LookProfile.ShaderKey); stylePref = Pref(LookProfile.StyleKey); }
        [TearDown] public void Off() { LookProfile.ResetShipped(); LookProfile.SetAll(true); LookProfile.SetShader(LookProfile.DefaultShader); LookProfile.SetStyle(LookProfile.DefaultStyle); LookProfile.SetNight(NightMode.Auto); LookProfile.SetStateFleet(2); }

        static string Pref(string key) => PlayerPrefs.HasKey(key) ? PlayerPrefs.GetInt(key).ToString() : "none";

        static void Twist()
        {
            LookProfile.SetShader(ShaderLook.Ink); LookProfile.SetStyle(FlatKitStyle.Comic);
            LookProfile.SetFlatValue("flatsteps", "3"); LookProfile.SetFlatValue("flatshadow", "0.7"); LookProfile.SetCelValue("celline", "9"); LookProfile.SetCelValue("celband", "0.6");
            LookProfile.SetFacadeValue("grime", "1.7"); LookProfile.SetFacadeValue("sodium", "0.3"); LookProfile.SetLineWeight("0.4");
            LookProfile.SetStateFleet(1); LookProfile.SetNight(NightMode.Fixed, 0.25f); LookProfile.SetKitWalls("slate");
            LookProfile.Set("decals", false); LookProfile.Set("adpirate", true); LookProfile.Set("rain", true);
        }

        [Test]
        public void CaptureThenApply_RestoresDescribeExactly()
        {
            Twist();
            string before = LookProfile.Describe();
            var snap = LookProfile.Capture();
            LookProfile.SetAll(true); LookProfile.SetShader(ShaderLook.Plain); LookProfile.SetFlatValue("flatsteps", "1");
            Assert.That(LookProfile.Describe(), Is.Not.EqualTo(before));
            LookProfile.Apply(snap);
            Assert.That(LookProfile.Describe(), Is.EqualTo(before));
            Assert.That(LookProfile.Style, Is.EqualTo(FlatKitStyle.Comic));
        }

        [Test]
        public void Apply_RaisesChangedOnce()
        {
            Twist();
            var snap = LookProfile.Capture();
            LookProfile.SetAll(true);
            int n = 0; System.Action h = () => n++;
            LookProfile.Changed += h;
            try { LookProfile.Apply(snap); } finally { LookProfile.Changed -= h; }
            Assert.That(n, Is.EqualTo(1));
        }

        [Test]
        public void Json_RoundTrips_AndBadTextIsRefused()
        {
            Twist();
            string before = LookProfile.Describe();
            string json = LookProfile.ToJson(LookProfile.Capture());
            Assert.That(LookProfile.TryFromJson(json, out var back), Is.True);
            LookProfile.SetAll(true); LookProfile.SetShader(ShaderLook.Cel);
            LookProfile.Apply(back);
            Assert.That(LookProfile.Describe(), Is.EqualTo(before));
            Assert.That(LookProfile.TryFromJson("", out _), Is.False);
            Assert.That(LookProfile.TryFromJson("{not json", out _), Is.False);
            Assert.That(LookProfile.TryFromJson("{\"version\":99}", out _), Is.False);
        }

        [Test]
        public void Apply_ClampsValues_AndSkipsUnknownSwitches()
        {
            var s = LookProfile.Capture();
            s.flatSteps = 99f; s.celLine = -4f; s.grime = 50f; s.stateFleet = 7; s.shader = 99;
            s.switchNames = new[] { "nosuchswitch", "decals" }; s.switchValues = new[] { true, false };
            LookProfile.Apply(s);
            Assert.That(LookProfile.FlatSteps, Is.EqualTo(4f)); Assert.That(LookProfile.CelLine, Is.EqualTo(1f)); Assert.That(LookProfile.Grime, Is.EqualTo(2f));
            Assert.That(LookProfile.StateFleet, Is.EqualTo(2)); Assert.That(LookProfile.Shader, Is.EqualTo(LookProfile.DefaultShader)); Assert.That(LookProfile.Decals, Is.False);
        }

        [Test]
        public void CaptureAndApply_NeverWriteThePlayersSettingsKeys()
        {
            Twist();
            var snap = LookProfile.Capture();
            LookProfile.Apply(snap);
            LookProfile.SetShader(ShaderLook.Flat); LookProfile.SetStyle(FlatKitStyle.TwoBand);   // what a Sandbox pick calls
            Assert.That(Pref(LookProfile.ShaderKey), Is.EqualTo(shaderPref));
            Assert.That(Pref(LookProfile.StyleKey), Is.EqualTo(stylePref));
        }
    
        // ---- slice 5: the shipped looks as data

        static void AssertMenuIsCodeTable()
        {
            Assert.That(LookProfile.ShippedFromFile, Is.False);
            Assert.That(LookProfile.Menu, Is.SameAs(LookProfile.CodeMenu));
            for (int i = 0; i < LookProfile.CodeMenu.Length; i++) Assert.That(LookProfile.MenuKey(i), Is.EqualTo("set.look" + i));
        }

        [Test]
        public void ShippedFile_Today_IsTheCodeTable()
        {
            LookProfile.ResetShipped();
            AssertMenuIsCodeTable();   // before the file is read, Menu is the code table (nothing reads data in a static initialiser)
            Assert.That(LookProfile.LoadShipped(), Is.True, "Resources/Looks/shipped-looks.json reads: " + LookProfile.ShippedProblem);
            Assert.That(LookProfile.ShippedFromFile, Is.True);
            Assert.That(LookProfile.Menu.Length, Is.EqualTo(LookProfile.CodeMenu.Length));
            for (int i = 0; i < LookProfile.CodeMenu.Length; i++)
            {
                Assert.That(LookProfile.Menu[i], Is.EqualTo(LookProfile.CodeMenu[i]), "entry " + i);
                Assert.That(LookProfile.MenuKey(i), Is.EqualTo("set.look" + i), "entry " + i + " keeps its Loc key");
                Assert.That(LookProfile.MenuId(i), Is.EqualTo(LookProfile.CodeMenuIds[i]), "entry " + i + " id");
            }
            Assert.That(LookProfile.DefaultMenuIndex, Is.EqualTo(2), "Flat Kit: Bold stays the default (GDD-D276)");
            var d = LookProfile.ShippedCopy();
            Assert.That(d.defaultLook, Is.EqualTo(LookProfile.CodeShipped().defaultLook));
            foreach (var e in d.looks) Assert.That(e.hidden, Is.False, e.id + " ships today");
        }

        [Test]
        public void ShippedFile_MissingOrBad_FallsBackToTheCodeTable()
        {
            string Good() => LookProfile.ShippedToJson(LookProfile.CodeShipped());
            Assert.That(LookProfile.UseShippedJson(Good()), Is.True, LookProfile.ShippedProblem);
            Assert.That(LookProfile.UseShippedJson(""), Is.False); AssertMenuIsCodeTable();
            Assert.That(LookProfile.UseShippedJson("{not json"), Is.False); AssertMenuIsCodeTable();
            var v2 = LookProfile.CodeShipped(); v2.version = 2;
            Assert.That(LookProfile.UseShippedJson(LookProfile.ShippedToJson(v2)), Is.False, "a version this build does not read"); AssertMenuIsCodeTable();

            var dupe = LookProfile.CodeShipped(); dupe.looks[3].id = dupe.looks[1].id;
            Assert.That(LookProfile.UseShipped(dupe), Is.False, "ids are unique"); AssertMenuIsCodeTable();
            var noName = LookProfile.CodeShipped(); noName.looks[4].name = "";
            Assert.That(LookProfile.UseShipped(noName), Is.False, "every entry has a Loc name"); AssertMenuIsCodeTable();
            var odd = LookProfile.CodeShipped(); odd.looks[5].look = "Sparkle";
            Assert.That(LookProfile.UseShipped(odd), Is.False, "a look this build does not have"); AssertMenuIsCodeTable();
            var twice = LookProfile.CodeShipped(); twice.looks[7].look = "Ink";
            Assert.That(LookProfile.UseShipped(twice), Is.False, "two shipped entries with one look"); AssertMenuIsCodeTable();
            var lost = LookProfile.CodeShipped(); lost.defaultLook = "nosuch";
            Assert.That(LookProfile.UseShipped(lost), Is.False, "the default must be listed"); AssertMenuIsCodeTable();
            var hid = LookProfile.CodeShipped(); hid.looks[2].hidden = true;
            Assert.That(LookProfile.UseShipped(hid), Is.False, "the default must ship"); AssertMenuIsCodeTable();
            var moved = LookProfile.CodeShipped(); moved.defaultLook = "flat";
            Assert.That(LookProfile.UseShipped(moved), Is.False, "the file cannot move the default (kr0's call, GDD-D276)"); AssertMenuIsCodeTable();
        }

        [Test]
        public void HiddenLooks_AreNotInTheMenu_AndOrderFollowsTheFile()
        {
            var d = LookProfile.CodeShipped();
            Assert.That(LookProfile.SetShippedHidden(d, 6, true), Is.True, "Ink hides");
            Assert.That(LookProfile.SetShippedHidden(d, 2, true), Is.False, "the default cannot be hidden");
            Assert.That(LookProfile.MoveShipped(d, 0, 1), Is.True); Assert.That(LookProfile.MoveShipped(d, 0, -1), Is.False, "nothing above the first");
            Assert.That(LookProfile.UseShipped(d), Is.True, LookProfile.ShippedProblem);
            Assert.That(LookProfile.Menu.Length, Is.EqualTo(LookProfile.CodeMenu.Length - 1));
            Assert.That(LookProfile.InMenu(ShaderLook.Ink, FlatKitStyle.CleanInk), Is.False);
            foreach (var m in LookProfile.Menu) Assert.That(m.Look, Is.Not.EqualTo(ShaderLook.Ink));
            Assert.That(LookProfile.Menu[0], Is.EqualTo((ShaderLook.FlatKit, FlatKitStyle.CleanInk)), "Flat Kit: Clean ink moved up");
            Assert.That(LookProfile.MenuKey(0), Is.EqualTo("set.look1"), "an entry keeps its own Loc key wherever it sits");
            Assert.That(LookProfile.Menu[LookProfile.DefaultMenuIndex], Is.EqualTo((LookProfile.DefaultShader, LookProfile.DefaultStyle)));
            Assert.That(LookProfile.ShippedCopy().looks.Length, Is.EqualTo(LookProfile.CodeMenu.Length), "the hidden entry stays in the file");
        }

        [Test]
        public void SavedPickOfAHiddenLook_FallsBackToTheDefault()
        {
            string SK = LookProfile.ShaderKey, ST = LookProfile.StyleKey;
            bool hadS = PlayerPrefs.HasKey(SK), hadT = PlayerPrefs.HasKey(ST); int oldS = PlayerPrefs.GetInt(SK, 0), oldT = PlayerPrefs.GetInt(ST, 0);
            try
            {
                PlayerPrefs.SetInt(SK, (int)ShaderLook.Ink);
                Assert.That(LookProfile.Saved, Is.EqualTo(ShaderLook.Ink), "the code table ships Ink");
                var d = LookProfile.CodeShipped();
                LookProfile.SetShippedHidden(d, 6, true); LookProfile.SetShippedHidden(d, 4, true);   // Ink, Flat Kit: Comic
                Assert.That(LookProfile.UseShipped(d), Is.True, LookProfile.ShippedProblem);
                Assert.That(LookProfile.Saved, Is.EqualTo(LookProfile.DefaultShader), "a saved Ink the list now hides is the default");
                PlayerPrefs.SetInt(SK, (int)ShaderLook.FlatKit); PlayerPrefs.SetInt(ST, (int)FlatKitStyle.Comic);
                Assert.That(LookProfile.Saved, Is.EqualTo(LookProfile.DefaultShader));
                Assert.That(LookProfile.SavedStyle, Is.EqualTo(LookProfile.DefaultStyle), "a saved Comic the list now hides is Bold");
                PlayerPrefs.SetInt(ST, (int)FlatKitStyle.TwoBand);
                Assert.That(LookProfile.SavedStyle, Is.EqualTo(FlatKitStyle.TwoBand), "a shipped style is kept");
                PlayerPrefs.SetInt(SK, (int)ShaderLook.Cel);
                Assert.That(LookProfile.Saved, Is.EqualTo(ShaderLook.Cel), "a shipped look is kept");
            }
            finally
            {
                if (hadS) PlayerPrefs.SetInt(SK, oldS); else PlayerPrefs.DeleteKey(SK);
                if (hadT) PlayerPrefs.SetInt(ST, oldT); else PlayerPrefs.DeleteKey(ST);
            }
        }
    }
}
