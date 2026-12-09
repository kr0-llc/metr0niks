using Hardlight.Runtime.Dressing;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // LookProfile.Snapshot (Sandbox Look tab, slice 4): Capture then Apply restores the whole look, one Changed, a JSON round trip, and no PlayerPrefs write.
    public class LookProfileSnapshotTests
    {
        string shaderPref, stylePref;

        [SetUp] public void On() { LookProfile.SetAll(true); LookProfile.SetShader(LookProfile.DefaultShader); LookProfile.SetStyle(LookProfile.DefaultStyle); shaderPref = Pref(LookProfile.ShaderKey); stylePref = Pref(LookProfile.StyleKey); }
        [TearDown] public void Off() { LookProfile.SetAll(true); LookProfile.SetShader(LookProfile.DefaultShader); LookProfile.SetStyle(LookProfile.DefaultStyle); LookProfile.SetNight(NightMode.Auto); LookProfile.SetStateFleet(2); }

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
    }
}
