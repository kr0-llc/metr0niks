using Hardlight.Runtime.Dressing;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // kr0 2026-12-07 on TDD-D59: "i also want multiple profiles for looks". Look profiles: built-in sets, saved slots, one pick applies the whole set.
    // View only. One rule per test; every test puts the player's saved keys and the look back.
    public class HardlightLookProfilesTests
    {
        string[] keys; string[] strs; int[] ints; bool[] had; LookSet was;

        [SetUp]
        public void Keep()
        {
            keys = new[] { LookProfile.ProfileKey, LookProfile.ShaderKey, LookProfile.StyleKey, LookProfile.SlotKey + 0, LookProfile.SlotKey + 1, LookProfile.SlotKey + 2 };
            strs = new string[keys.Length]; ints = new int[keys.Length]; had = new bool[keys.Length];
            for (int i = 0; i < keys.Length; i++) { had[i] = PlayerPrefs.HasKey(keys[i]); strs[i] = PlayerPrefs.GetString(keys[i], ""); ints[i] = PlayerPrefs.GetInt(keys[i], 0); PlayerPrefs.DeleteKey(keys[i]); }
            was = LookProfile.Capture("was");
            LookProfile.Apply(LookProfile.Defaults("start"));
        }

        [TearDown]
        public void Restore()
        {
            for (int i = 0; i < keys.Length; i++)
            {
                PlayerPrefs.DeleteKey(keys[i]);
                if (!had[i]) continue;
                if (i >= 3) PlayerPrefs.SetString(keys[i], strs[i]); else PlayerPrefs.SetInt(keys[i], ints[i]);
            }
            LookProfile.Apply(was); LookProfile.RainSet = false;
        }

        [Test]
        public void ThreeBuiltins_TheFirstIsTheDefaultLook_AndShowsByDefault()
        {
            Assert.AreEqual(3, LookProfile.Builtins.Length);
            Assert.IsTrue(LookProfile.Builtins[0].SameLook(LookProfile.Defaults("")));
            Assert.AreEqual(0, LookProfile.ActiveProfile);
            for (int i = 1; i < LookProfile.Builtins.Length; i++) Assert.IsFalse(LookProfile.Builtins[i].SameLook(LookProfile.Builtins[0]), "each built-in is its own look");
        }

        [Test]
        public void PickingABuiltin_AppliesTheWholeSet_AndKeepsThePick()
        {
            Assert.IsTrue(LookProfile.PickProfile(2));
            var n = LookProfile.Builtins[2];
            Assert.AreEqual(n.Look, LookProfile.Shader); Assert.AreEqual(n.Grime, LookProfile.Grime); Assert.AreEqual(n.Sodium, LookProfile.Sodium); Assert.AreEqual(n.Rain, LookProfile.Rain);
            Assert.AreEqual(2, PlayerPrefs.GetInt(LookProfile.ProfileKey, -1)); Assert.AreEqual((int)n.Look, PlayerPrefs.GetInt(LookProfile.ShaderKey, -1), "the Shader dropdown follows");
            Assert.AreEqual(2, LookProfile.ActiveProfile);
        }

        [Test]
        public void SaveCurrent_KeepsTheTweakedLook_InASlot_ThatPicksItBack()
        {
            LookProfile.Apply(LookProfile.Defaults("")); LookProfile.SetFlatValue("flatshadow", "0.7");
            int n = LookProfile.SaveTarget(); Assert.AreEqual(0, n, "the first empty slot");
            int id = LookProfile.SaveSlot(n);
            Assert.IsTrue(LookProfile.IsSlot(id)); Assert.AreEqual(id, LookProfile.ActiveProfile);
            LookProfile.PickProfile(0); Assert.AreEqual(LookProfile.DefaultFlatShadow, LookProfile.FlatShadow, 1e-4f);
            Assert.IsTrue(LookProfile.PickProfile(id)); Assert.AreEqual(0.7f, LookProfile.FlatShadow, 1e-4f);
        }

        [Test]
        public void AnEmptySlot_DoesNothing_AndClearEmptiesASlot()
        {
            int id = LookProfile.Builtins.Length;
            Assert.IsFalse(LookProfile.PickProfile(id));
            LookProfile.SaveSlot(0); Assert.IsTrue(LookProfile.SlotSet(0, out _));
            LookProfile.ClearSlot(0); Assert.IsFalse(LookProfile.SlotSet(0, out _));
            Assert.AreEqual(0, PlayerPrefs.GetInt(LookProfile.ProfileKey, -1), "the pick falls back to Standard");
        }

        [Test]
        public void ASet_SurvivesItsText_AndABadSaveIsTheDefault()
        {
            var s = LookProfile.Builtins[1];
            Assert.IsTrue(LookSet.TryRead(s.Write(), out var back)); Assert.IsTrue(back.SameLook(s)); Assert.AreEqual(s.Name, back.Name);
            Assert.IsFalse(LookSet.TryRead("v1|x|99|0|2|0.5|0|0.4|4.5|2.5|1|0.8|0", out var bad)); Assert.IsTrue(bad.SameLook(LookProfile.Defaults("")));
            Assert.IsFalse(LookSet.TryRead("nonsense", out _));
        }

        [Test]
        public void LoadProfile_BringsBackTheTunables_AtStart()
        {
            LookProfile.SetFlatValue("flatsteps", "3"); int id = LookProfile.SaveSlot(1);
            LookProfile.Apply(LookProfile.Defaults(""));
            PlayerPrefs.SetInt(LookProfile.ProfileKey, id);
            LookProfile.LoadProfile();
            Assert.AreEqual(3f, LookProfile.FlatSteps);
        }
    }
}
