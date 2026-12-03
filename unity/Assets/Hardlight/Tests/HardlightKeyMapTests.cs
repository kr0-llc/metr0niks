using System.IO;
using Hardlight.Runtime;
using NUnit.Framework;
using UnityEngine.InputSystem;

namespace Hardlight.Tests
{
    public class HardlightKeyMapTests
    {
        [Test]
        public void Defaults_EqualTheOldHardCodedKeys()
        {
            var m = KeyMap.Default;
            Assert.AreEqual(Key.W, m.Get(Act.Forward)); Assert.AreEqual(Key.S, m.Get(Act.Back));
            Assert.AreEqual(Key.A, m.Get(Act.Left)); Assert.AreEqual(Key.D, m.Get(Act.Right));
            Assert.AreEqual(Key.LeftShift, m.Get(Act.Dash)); Assert.AreEqual(Key.Space, m.Get(Act.Jet));
            Assert.AreEqual(Key.Q, m.Get(Act.Ability)); Assert.AreEqual(Key.R, m.Get(Act.Ping));
            Assert.AreEqual(Key.E, m.Get(Act.Use)); Assert.AreEqual(Key.Enter, m.Get(Act.Extract));
            Assert.AreEqual(Key.M, m.Get(Act.Netsight)); Assert.AreEqual(Key.Tab, m.Get(Act.Vision));
            Assert.AreEqual(Key.Digit1, m.Get(Act.Slot1)); Assert.AreEqual(Key.Digit2, m.Get(Act.Slot2)); Assert.AreEqual(Key.Digit3, m.Get(Act.Slot3));
        }

        [Test]
        public void Set_SwapsWhenTheKeyIsBoundElsewhere()
        {
            var m = KeyMap.Default;
            Assert.IsTrue(m.Set(Act.Jet, Key.Q));
            Assert.AreEqual(Key.Q, m.Get(Act.Jet));
            Assert.AreEqual(Key.Space, m.Get(Act.Ability));
        }

        [Test]
        public void Set_RefusesEscapeF8AndNoneAndChangesNothing()
        {
            var m = KeyMap.Default; string before = m.Serialize();
            Assert.IsFalse(m.Set(Act.Jet, Key.Escape));
            Assert.IsFalse(m.Set(Act.Jet, Key.F8));
            Assert.IsFalse(m.Set(Act.Jet, Key.H));
            Assert.IsFalse(m.Set(Act.Jet, Key.None));
            Assert.AreEqual(before, m.Serialize());
        }

        [Test]
        public void Set_RefusesKeysTheGameReadsElsewhere()
        {
            // a remap onto a fixed second key, the dev console or the map zoom would fire two things from one press
            var m = KeyMap.Default; string before = m.Serialize();
            foreach (var k in new[] { Key.UpArrow, Key.DownArrow, Key.LeftArrow, Key.RightArrow, Key.RightShift, Key.NumpadEnter, Key.Backquote, Key.Equals, Key.Minus })
                Assert.IsFalse(m.Set(Act.Jet, k), k.ToString());
            Assert.AreEqual(before, m.Serialize());
            Assert.AreEqual(Key.Space, KeyMap.Parse("Jet=UpArrow;").Get(Act.Jet));
        }

        [Test]
        public void Set_TheKeyTheActionHolds_IsANoOpThatSucceeds()
        {
            var m = KeyMap.Default; string before = m.Serialize();
            Assert.IsTrue(m.Set(Act.Jet, Key.Space));
            Assert.AreEqual(before, m.Serialize());
        }

        [Test]
        public void ManySets_KeepEveryKeyDistinctAndReadable()
        {
            // the keyboard indexer throws past OEM5, so every bound key must sit in 1..OEM5
            var m = KeyMap.Default; var rng = new System.Random(7);
            for (int n = 0; n < 2000; n++) m.Set((Act)rng.Next(KeyMap.Count), (Key)rng.Next(0, 140));
            var seen = new System.Collections.Generic.HashSet<Key>();
            for (int i = 0; i < KeyMap.Count; i++)
            {
                var k = m.Get((Act)i);
                Assert.IsTrue(seen.Add(k), "two actions on " + k);
                Assert.IsTrue(k > Key.None && k <= Key.OEM5, k.ToString());
            }
            Assert.IsFalse(KeyMap.Allowed(Key.F13)); Assert.IsFalse(KeyMap.Allowed(Key.LeftMeta)); Assert.IsFalse(KeyMap.Allowed(Key.CapsLock));
        }

        [Test]
        public void Parse_APartialFileSwapsLikeSet()
        {
            var p = KeyMap.Parse("Jet=Q;");
            Assert.AreEqual(Key.Q, p.Get(Act.Jet)); Assert.AreEqual(Key.Space, p.Get(Act.Ability));
        }

        [Test]
        public void Load_ACorruptOrEmptyFileGivesDefaults()
        {
            string dir = Path.Combine(Path.GetTempPath(), "hl-keymap-" + System.Guid.NewGuid().ToString("N")), path = Path.Combine(dir, "keys.json");
            try
            {
                Directory.CreateDirectory(dir); string def = KeyMap.Default.Serialize();
                File.WriteAllText(path, "{ not json"); Assert.AreEqual(def, KeyMap.Load(path).Serialize());
                File.WriteAllText(path, "{\"map\":null}"); Assert.AreEqual(def, KeyMap.Load(path).Serialize());
            }
            finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
        }

        [Test]
        public void Parse_ASwapWrittenOutKeepsBothKeys()
        {
            // a saved map where two actions traded keys reads back as written, whatever the entry order
            var p = KeyMap.Parse("Back=W;Forward=S;");
            Assert.AreEqual(Key.S, p.Get(Act.Forward)); Assert.AreEqual(Key.W, p.Get(Act.Back));
        }

        [Test]
        public void SerializeThenParse_RoundTripsAChangedMap()
        {
            var m = KeyMap.Default; m.Set(Act.Dash, Key.F); m.Set(Act.Forward, Key.Z); m.Set(Act.Slot1, Key.Digit3);
            var p = KeyMap.Parse(m.Serialize());
            for (int i = 0; i < KeyMap.Count; i++) Assert.AreEqual(m.Get((Act)i), p.Get((Act)i), ((Act)i).ToString());
        }

        [Test]
        public void Parse_GarbageEmptyAndNullGiveDefaults()
        {
            string def = KeyMap.Default.Serialize();
            Assert.AreEqual(def, KeyMap.Parse("???;;=;==x;Jet").Serialize());
            Assert.AreEqual(def, KeyMap.Parse("").Serialize());
            Assert.AreEqual(def, KeyMap.Parse(null).Serialize());
        }

        [Test]
        public void Parse_OneBadEntryKeepsTheGoodOnes()
        {
            var p = KeyMap.Parse("Dash=F;Jet=Escape;Ping=NoSuchKey;Nope=G;");
            Assert.AreEqual(Key.F, p.Get(Act.Dash));
            Assert.AreEqual(Key.Space, p.Get(Act.Jet));
            Assert.AreEqual(Key.R, p.Get(Act.Ping));
        }

        [Test]
        public void Parse_DuplicateKeyKeepsTheFirstEntry()
        {
            var p = KeyMap.Parse("Dash=F;Jet=F;");
            Assert.AreEqual(Key.F, p.Get(Act.Dash));
            Assert.AreEqual(Key.Space, p.Get(Act.Jet));
        }

        [Test]
        public void EveryAction_HasALabel()
        {
            var m = KeyMap.Default;
            for (int i = 0; i < KeyMap.Count; i++) Assert.IsNotEmpty(m.Label((Act)i), ((Act)i).ToString());
            Assert.AreEqual("Shift", m.Label(Act.Dash)); Assert.AreEqual("1", m.Label(Act.Slot1)); Assert.AreEqual("W", m.Label(Act.Forward));
        }

        [Test]
        public void SaveThenLoad_RoundTripsThroughATempFile()
        {
            string dir = Path.Combine(Path.GetTempPath(), "hl-keymap-" + System.Guid.NewGuid().ToString("N")), path = Path.Combine(dir, "keys.json");
            try
            {
                var m = KeyMap.Default; m.Set(Act.Ping, Key.G);
                Assert.IsTrue(m.Save(path));
                Assert.AreEqual(m.Serialize(), KeyMap.Load(path).Serialize());
                Assert.IsTrue(m.Save(path));   // replacing an existing file works too
                Assert.AreEqual(KeyMap.Default.Serialize(), KeyMap.Load(Path.Combine(dir, "missing.json")).Serialize());
            }
            finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
        }
    }
}
