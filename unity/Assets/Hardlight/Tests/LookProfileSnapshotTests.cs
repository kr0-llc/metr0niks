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

        [SetUp] public void On() { LookProfile.ResetShipped(); LookProfile.SetAll(true); LookProfile.SetShader(LookProfile.DefaultShader); LookProfile.SetStyle(LookProfile.DefaultStyle); shaderPref = Pref(LookProfile.ShaderKey); stylePref = Pref(LookProfile.StyleKey); }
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
            Assert.That(LookProfile.SetShippedHidden(d, 7, true), Is.True, "Cel hides (no built-in profile uses it)");
            Assert.That(LookProfile.SetShippedHidden(d, 2, true), Is.False, "the default cannot be hidden");
            Assert.That(LookProfile.MoveShipped(d, 0, 1), Is.True); Assert.That(LookProfile.MoveShipped(d, 0, -1), Is.False, "nothing above the first");
            Assert.That(LookProfile.UseShipped(d), Is.True, LookProfile.ShippedProblem);
            Assert.That(LookProfile.Menu.Length, Is.EqualTo(LookProfile.CodeMenu.Length - 1));
            Assert.That(LookProfile.InMenu(ShaderLook.Cel, FlatKitStyle.CleanInk), Is.False);
            foreach (var m in LookProfile.Menu) Assert.That(m.Look, Is.Not.EqualTo(ShaderLook.Cel));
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
                PlayerPrefs.SetInt(SK, (int)ShaderLook.Cel);
                Assert.That(LookProfile.Saved, Is.EqualTo(ShaderLook.Cel), "the code table ships Cel");
                var d = LookProfile.CodeShipped();
                Assert.That(LookProfile.SetShippedHidden(d, 7, true), Is.True); Assert.That(LookProfile.SetShippedHidden(d, 3, true), Is.True);   // Cel, Flat Kit: Two band
                Assert.That(LookProfile.UseShipped(d), Is.True, LookProfile.ShippedProblem);
                Assert.That(LookProfile.Saved, Is.EqualTo(LookProfile.DefaultShader), "a saved Cel the list now hides is the default");
                PlayerPrefs.SetInt(SK, (int)ShaderLook.FlatKit); PlayerPrefs.SetInt(ST, (int)FlatKitStyle.TwoBand);
                Assert.That(LookProfile.Saved, Is.EqualTo(LookProfile.DefaultShader));
                Assert.That(LookProfile.SavedStyle, Is.EqualTo(LookProfile.DefaultStyle), "a saved Two band the list now hides is Bold");
                PlayerPrefs.SetInt(ST, (int)FlatKitStyle.Comic);
                Assert.That(LookProfile.SavedStyle, Is.EqualTo(FlatKitStyle.Comic), "a shipped style is kept");
                PlayerPrefs.SetInt(SK, (int)ShaderLook.Ink);
                Assert.That(LookProfile.Saved, Is.EqualTo(ShaderLook.Ink), "a shipped look is kept");
            }
            finally
            {
                if (hadS) PlayerPrefs.SetInt(SK, oldS); else PlayerPrefs.DeleteKey(SK);
                if (hadT) PlayerPrefs.SetInt(ST, oldT); else PlayerPrefs.DeleteKey(ST);
            }
        }

        // ---- slice 5 fix pass (reviewer 2026-12-09, tech-artist 2026-12-09)

        static void Keep(System.Collections.Generic.List<(string k, bool has, int v, string s)> l, string key) => l.Add((key, PlayerPrefs.HasKey(key), PlayerPrefs.GetInt(key, 0), PlayerPrefs.GetString(key, "")));
        static void Restore(System.Collections.Generic.List<(string k, bool has, int v, string s)> l)
        {
            foreach (var e in l)
            {
                PlayerPrefs.DeleteKey(e.k);
                if (!e.has) continue;
                if (e.k.StartsWith(LookProfile.SlotKey)) PlayerPrefs.SetString(e.k, e.s); else PlayerPrefs.SetInt(e.k, e.v);
            }
        }

        [Test]
        public void HidingALookABuiltinProfileUses_IsRefused()
        {
            var d = LookProfile.CodeShipped();
            Assert.That(LookProfile.SetShippedHidden(d, 6, true), Is.False, "Ink: the Noir rain profile puts it on");
            Assert.That(LookProfile.SetShippedHidden(d, 4, true), Is.False, "Flat Kit Comic: the Bold comic profile puts it on");
            Assert.That(LookProfile.SetShippedHidden(d, 2, true), Is.False, "the default, as before");
            Assert.That(LookProfile.SetShippedHidden(d, 3, true), Is.True, "Flat Kit Two band: no profile uses it");
            Assert.That(LookProfile.UsedByBuiltinProfile(ShaderLook.FlatKit, FlatKitStyle.Comic, out var p), Is.True); Assert.That(p, Is.EqualTo("Bold comic"));
            Assert.That(LookProfile.UsedByBuiltinProfile(ShaderLook.FlatKit, FlatKitStyle.TwoBand, out _), Is.False);
            // the file itself (not only the checkbox) is refused, so a hand edit cannot do it either
            var bad = LookProfile.CodeShipped(); bad.looks[6].hidden = true;
            Assert.That(LookProfile.ValidateShipped(bad, out var why), Is.False); StringAssert.Contains("Noir rain", why);
            Assert.That(LookProfile.UseShipped(bad), Is.False); AssertMenuIsCodeTable();
        }

        [Test]
        public void UseShipped_MovesTheLookOnToTheDefault_WhenTheNewListHidesIt()
        {
            LookProfile.SetShader(ShaderLook.Cel);
            var d = LookProfile.CodeShipped(); LookProfile.SetShippedHidden(d, 7, true);
            Assert.That(LookProfile.UseShipped(d), Is.True, LookProfile.ShippedProblem);
            Assert.That(LookProfile.Shader, Is.EqualTo(LookProfile.DefaultShader));
            Assert.That(LookProfile.Style, Is.EqualTo(LookProfile.DefaultStyle));
            Assert.That(LookProfile.InMenu(LookProfile.Shader, LookProfile.Style), Is.True);
        }

        [Test]
        public void ASavedSlotWhoseLookIsHidden_FallsBackToTheDefaultLook()
        {
            var keep = new System.Collections.Generic.List<(string, bool, int, string)>();
            string slot0 = LookProfile.SlotKey + 0;
            Keep(keep, LookProfile.ProfileKey); Keep(keep, slot0); Keep(keep, LookProfile.ShaderKey); Keep(keep, LookProfile.StyleKey);
            try
            {
                var set = LookProfile.Defaults("My look 1"); set.Look = ShaderLook.Cel; set.CelLine = 7f;
                PlayerPrefs.SetString(slot0, set.Write());
                Assert.That(LookProfile.SlotSet(0, out var before), Is.True); Assert.That(before.Look, Is.EqualTo(ShaderLook.Cel), "the code table ships Cel");
                var d = LookProfile.CodeShipped(); LookProfile.SetShippedHidden(d, 7, true);
                Assert.That(LookProfile.UseShipped(d), Is.True, LookProfile.ShippedProblem);
                Assert.That(LookProfile.SlotSet(0, out var s), Is.True);
                Assert.That((s.Look, s.Style), Is.EqualTo((LookProfile.DefaultShader, LookProfile.DefaultStyle)), "the hidden look is the default look");
                Assert.That(s.CelLine, Is.EqualTo(7f), "its tunables stay");
                Assert.That(LookProfile.PickProfile(LookProfile.Builtins.Length), Is.True);
                Assert.That(LookProfile.Shader, Is.EqualTo(LookProfile.DefaultShader), "picking the slot never puts a hidden look on");
                Assert.That(PlayerPrefs.GetInt(LookProfile.ShaderKey), Is.EqualTo((int)LookProfile.DefaultShader), "and the saved pick agrees");
                PlayerPrefs.SetInt(LookProfile.ProfileKey, LookProfile.Builtins.Length);
                LookProfile.SetShader(ShaderLook.Ink); LookProfile.LoadProfile();
                Assert.That(LookProfile.CelLine, Is.EqualTo(7f), "LoadProfile reads the slot's tunables");
                Assert.That(LookProfile.InMenu(LookProfile.Shader, LookProfile.Style), Is.True);
            }
            finally { Restore(keep); }
        }

        [Test]
        public void ShippedStamp_MovesWhenTheListChanges()
        {
            int a = LookProfile.ShippedStamp;
            Assert.That(LookProfile.UseShipped(LookProfile.CodeShipped()), Is.True);
            int b = LookProfile.ShippedStamp; Assert.That(b, Is.Not.EqualTo(a));
            LookProfile.ResetShipped();
            Assert.That(LookProfile.ShippedStamp, Is.Not.EqualTo(b), "a reset is a change too");
        }

        [Test]
        public void ResetShipped_RereadsTheFile_AfterAnApply()
        {
            // the SubsystemRegistration hook (ResetShippedOnLoad) calls ResetShipped: with no domain reload a Sandbox Apply must not outlive the Play session
            var d = LookProfile.CodeShipped(); LookProfile.SetShippedHidden(d, 7, true);
            Assert.That(LookProfile.UseShipped(d), Is.True);
            Assert.That(LookProfile.Menu.Length, Is.EqualTo(LookProfile.CodeMenu.Length - 1));
            LookProfile.ResetShipped();
            Assert.That(LookProfile.LoadShipped(), Is.True, LookProfile.ShippedProblem);
            Assert.That(LookProfile.Menu.Length, Is.EqualTo(LookProfile.CodeMenu.Length), "the file's list, not the applied one");
        }

        [Test]
        public void LookAndStyleNames_AreEnumNamesOnly()
        {
            Assert.That(LookProfile.ParseName("flat", out ShaderLook l), Is.True); Assert.That(l, Is.EqualTo(ShaderLook.Flat));
            Assert.That(LookProfile.ParseName("FlatKit", out l), Is.True); Assert.That(l, Is.EqualTo(ShaderLook.FlatKit));
            foreach (var bad in new[] { "6", "-1", "+2", "Flat, Ink", "Flat,Ink", "Sparkle", "", null, " Flat" })
                Assert.That(LookProfile.ParseName(bad, out l), Is.False, "'" + bad + "'");
            var d = LookProfile.CodeShipped();
            d.looks[7].look = "2"; Assert.That(LookProfile.ValidateShipped(d, out _), Is.False, "a number is not a look name");
            d = LookProfile.CodeShipped(); d.looks[7].look = "Cel, CelAll"; Assert.That(LookProfile.ValidateShipped(d, out _), Is.False, "nor a flag list");
            d = LookProfile.CodeShipped(); d.looks[2].style = "1"; Assert.That(LookProfile.ValidateShipped(d, out _), Is.False, "nor a style number");
            d = LookProfile.CodeShipped(); d.looks[7].style = "0"; Assert.That(LookProfile.ValidateShipped(d, out _), Is.False, "even for a look that ignores its style");
        }

        [Test]
        public void ResetLook_PutsEveryTunableAtItsDefault_InOneChanged()
        {
            Twist();
            LookProfile.SetFacadeValue("roofvariety", "0.2"); LookProfile.SetFacadeValue("facadefade", "200"); LookProfile.SetFlatValue("flatgrade", "0.6"); LookProfile.SetCelValue("celenemy", "6");
            LookProfile.SetInkLine("actorline", 8f); LookProfile.SetInkLine("enemyline", 5f); LookProfile.SetInkLine("silhouette", 5f); LookProfile.SetInkLine("interior", 1.9f);
            LookProfile.SetShader(ShaderLook.Ink); LookProfile.SetQuality(true); LookProfile.SetRainMode(1);
            int n = 0; System.Action h = () => n++;
            LookProfile.Changed += h;
            try { LookProfile.ResetLook(); } finally { LookProfile.Changed -= h; }
            Assert.That(n, Is.EqualTo(1));
            Assert.That(LookProfile.FlatSteps, Is.EqualTo(LookProfile.DefaultFlatSteps)); Assert.That(LookProfile.FlatShadow, Is.EqualTo(LookProfile.DefaultFlatShadow)); Assert.That(LookProfile.FlatGrade, Is.EqualTo(LookProfile.DefaultFlatGrade));
            Assert.That(LookProfile.CelBand, Is.EqualTo(LookProfile.DefaultCelBand)); Assert.That(LookProfile.CelLine, Is.EqualTo(LookProfile.DefaultCelLine)); Assert.That(LookProfile.CelEnemyLine, Is.EqualTo(LookProfile.DefaultCelEnemyLine));
            Assert.That(LookProfile.FacadeFade, Is.EqualTo(LookProfile.DefaultFacadeFade)); Assert.That(LookProfile.Sodium, Is.EqualTo(LookProfile.DefaultSodium));
            Assert.That(LookProfile.RoofVariety, Is.EqualTo(LookProfile.DefaultRoofVariety)); Assert.That(LookProfile.Grime, Is.EqualTo(LookProfile.DefaultGrime));
            Assert.That(LookProfile.LineWeight, Is.EqualTo(LookProfile.DefaultLineWeight)); Assert.That(LookProfile.StateFleet, Is.EqualTo(2));
            Assert.That(LookProfile.InkActorLine, Is.EqualTo(LookProfile.DefaultInkActorLine)); Assert.That(LookProfile.InkEnemyLine, Is.EqualTo(LookProfile.DefaultInkEnemyLine));
            Assert.That(LookProfile.InkSilhouette, Is.EqualTo(LookProfile.DefaultInkSilhouette)); Assert.That(LookProfile.InkInterior, Is.EqualTo(LookProfile.DefaultInkInterior));
            Assert.That(LookProfile.NightSwitch, Is.EqualTo(NightMode.Auto)); Assert.That(LookProfile.Decals, Is.True); Assert.That(LookProfile.LowQuality, Is.False);
            Assert.That(LookProfile.RainMode, Is.EqualTo(0)); Assert.That(LookProfile.KitWarm, Is.True);
            Assert.That(LookProfile.Shader, Is.EqualTo(ShaderLook.Ink), "the shader pick stays");
        }

        [Test]
        public void InkLines_AreClamped_AndRideTheSnapshot()
        {
            LookProfile.SetInkLine("actorline", 99f); Assert.That(LookProfile.InkActorLine, Is.EqualTo(10f));
            LookProfile.SetInkLine("enemyline", -3f); Assert.That(LookProfile.InkEnemyLine, Is.EqualTo(1f));
            LookProfile.SetInkLine("silhouette", 4.25f); LookProfile.SetInkLine("interior", 0.1f); Assert.That(LookProfile.InkInterior, Is.EqualTo(0.5f));
            Assert.Throws<System.ArgumentException>(() => LookProfile.SetInkLine("nosuch", 1f));
            var snap = LookProfile.Capture();
            Assert.That(LookProfile.TryFromJson(LookProfile.ToJson(snap), out var back), Is.True);
            LookProfile.ResetLook();
            LookProfile.Apply(back);
            Assert.That(LookProfile.InkActorLine, Is.EqualTo(10f)); Assert.That(LookProfile.InkSilhouette, Is.EqualTo(4.25f)); Assert.That(LookProfile.InkInterior, Is.EqualTo(0.5f));
            var old = LookProfile.Capture(); old.inkActorLine = old.inkEnemyLine = old.inkSilhouette = old.inkInterior = 0f;   // a file from before slice 5
            LookProfile.Apply(old);
            Assert.That(LookProfile.InkActorLine, Is.EqualTo(LookProfile.DefaultInkActorLine), "a missing line is the default");
            LookProfile.ResetLook();
        }

        [Test]
        public void RainMode_AutoOnOff()
        {
            Assert.That(LookProfile.RainMode, Is.EqualTo(0));
            LookProfile.SetRainMode(1); Assert.That((LookProfile.RainSet, LookProfile.Rain, LookProfile.RainMode), Is.EqualTo((true, true, 1)));
            LookProfile.SetRainMode(2); Assert.That((LookProfile.RainSet, LookProfile.Rain, LookProfile.RainMode), Is.EqualTo((true, false, 2)));
            LookProfile.SetRainMode(0); Assert.That((LookProfile.RainSet, LookProfile.Rain, LookProfile.RainMode), Is.EqualTo((false, false, 0)));
        }

        [Test]
        public void SaveSlotAndLook_WritesTheShaderAndStyleKeysToo()
        {
            var keep = new System.Collections.Generic.List<(string, bool, int, string)>();
            Keep(keep, LookProfile.ProfileKey); Keep(keep, LookProfile.SlotKey + 1); Keep(keep, LookProfile.ShaderKey); Keep(keep, LookProfile.StyleKey);
            try
            {
                LookProfile.SetShader(ShaderLook.FlatKit); LookProfile.SetStyle(FlatKitStyle.Comic);
                PlayerPrefs.SetInt(LookProfile.ShaderKey, (int)ShaderLook.Ink); PlayerPrefs.SetInt(LookProfile.StyleKey, (int)FlatKitStyle.CleanInk);
                int id = LookProfile.SaveSlotAndLook(1);
                Assert.That(id, Is.EqualTo(LookProfile.Builtins.Length + 1));
                Assert.That(PlayerPrefs.GetInt(LookProfile.ShaderKey), Is.EqualTo((int)ShaderLook.FlatKit));
                Assert.That(PlayerPrefs.GetInt(LookProfile.StyleKey), Is.EqualTo((int)FlatKitStyle.Comic));
                Assert.That(LookProfile.ActiveProfile, Is.EqualTo(id), "the slot reads as the profile showing");
            }
            finally { Restore(keep); }
        }
    }
}
