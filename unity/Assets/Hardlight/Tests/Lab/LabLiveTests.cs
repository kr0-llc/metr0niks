using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Hardlight.Lab;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.LabTests
{
    // Lab redesign L4 (TDD-D48): live tuning, the Live/Restart tags and the sweep row.
    public class LabLiveTests
    {
        static Knob K(string key) => LabKnobs.Find(key) ?? throw new AssertionException("no knob " + key);

        // A value other than the default, inside the range (the middle of the longer side), the same each call.
        static float Other(Knob k)
        {
            float d = k.Default, v = d - k.Min > k.Max - d ? (k.Min + d) / 2f : (d + k.Max) / 2f;
            if (k.IsInt) v = (float)Math.Round(v); if (k.IsFlag) v = d >= 0.5f ? 0f : 1f;
            if (Math.Abs(v - d) < 1e-6f) v = k.IsInt ? (d < k.Max ? d + 1f : d - 1f) : v;
            return v;
        }

        // The Undercity with waves (the arena has none), a mech that walks east and fires, so movement, gun and wave numbers all act.
        static string Hash300(LabSession s, Knob live, float value)
        {
            var raid = s.Build(HlTune.Seed); var m = raid.Mechs[0];
            if (live != null) { s.Set(live, value); s.PushLive(raid); }
            for (int i = 0; i < 300; i++) raid.Step(new[] { PilotInput.Make(1f, 0, m.X + 40, m.Y + HlTune.EyeHeight, m.Z, PilotInput.Fire) });
            return raid.StateHash().ToString("x16");
        }

        static LabSession Session() => new LabSession { Arena = false, WavesOn = true, God = false, Level = 3 };

        [Test]
        public void LiveKnob_EqualsRebuild()
        {
            var bad = new List<string>();
            foreach (var k in LabKnobs.All)
            {
                if (!k.Live) continue;
                float v = Other(k);
                var built = Session(); built.Set(k, v);
                string a = Hash300(built, null, 0), b = Hash300(Session(), k, v);
                if (a != b) bad.Add(k.Key);
            }
            Assert.That(bad, Is.Empty, "these Live knobs differ from a rebuild at tick 300: put them in LabKnobs.RestartKeys");
        }

        [Test]
        public void LiveKnob_TestSeesTheSlider()
        {
            // control: the hash moves for most sliders (so equal hashes mean something), and a slider written to the session but never pushed is not in the raid
            string plain = Hash300(Session(), null, 0); int moved = 0; var inert = new List<string>();
            foreach (var k in LabKnobs.All) { var b = Session(); b.Set(k, Other(k)); if (Hash300(b, null, 0) != plain) moved++; else inert.Add(k.Key); }
            UnityEngine.Debug.Log($"[LabLive] {moved} of {LabKnobs.All.Count} sliders move the tick-300 hash; inert here: {string.Join(", ", inert)}");
            Assert.That(moved, Is.GreaterThan(LabKnobs.All.Count / 2));
            var s = Session(); var raid = s.Build(HlTune.Seed); s.Set(K("GunDmg"), 25f);
            var built = Session(); built.Set(K("GunDmg"), 25f);
            Assert.That(Hash300(built, null, 0), Is.Not.EqualTo(Hash300(Session(), null, 0)));
        }

        [Test]
        public void RestartKnobs_AreExactlyTheCached()
        {
            // a Restart knob really is cached: pushing it live must differ from a rebuild with it (else it is Live and the list is stale)
            var stale = new List<string>();
            foreach (var k in LabKnobs.All)
            {
                if (k.Live) continue;
                float v = Other(k);
                var built = Session(); built.Set(k, v);
                var s = Session(); var raid = s.Build(HlTune.Seed); s.Set(k, v);
                k.Set(raid.Rules, raid.Move, v);   // what a live push would do for it
                // the same pilot as Hash300
                var m = raid.Mechs[0];
                for (int i = 0; i < 300; i++) raid.Step(new[] { PilotInput.Make(1f, 0, m.X + 40, m.Y + HlTune.EyeHeight, m.Z, PilotInput.Fire) });
                if (raid.StateHash().ToString("x16") == Hash300(built, null, 0)) stale.Add(k.Key);
            }
            Assert.That(stale, Is.Empty, "these Restart knobs would work live: take them off LabKnobs.RestartKeys");
            Assert.That(LabKnobs.RestartKeys.OrderBy(x => x).ToArray(), Is.EqualTo(LabKnobs.All.Where(k => !k.Live).Select(k => k.Key).OrderBy(x => x).ToArray()));
            foreach (var key in LabKnobs.RestartKeys) Assert.That(LabKnobs.Find(key), Is.Not.Null, key + " is not a knob");
        }

        [Test]
        public void LivePush_KeepsTheArmourFractionAndLeavesDefaultAlone()
        {
            var s = Session(); var raid = s.Build(HlTune.Seed); var m = raid.Mechs[0];
            m.Armor = m.MaxArmor * 0.5f; float before = RulesProfile.Default.MechArmor;
            s.Set(K("MechArmor"), before * 2); s.PushLive(raid);
            Assert.That(m.MaxArmor, Is.EqualTo(before * 2).Within(1e-3f)); Assert.That(m.Armor / m.MaxArmor, Is.EqualTo(0.5f).Within(1e-3f));
            Assert.That(RulesProfile.Default.MechArmor, Is.EqualTo(before));
            Assert.That(s.Rules, Is.Not.SameAs(raid.Rules));
        }

        [Test]
        public void RestartKey_IgnoresLiveSlidersAndSeesRestartOnes()
        {
            var s = Session(); string k0 = s.RestartKey();
            s.Set(K("DashCooldown"), 3f); Assert.That(s.RestartKey(), Is.EqualTo(k0), "a Live slider is not pending");
            Assert.That(K("DashCooldown").Live, Is.True);
            if (LabKnobs.RestartKeys.Count > 0)
            {
                var r = LabKnobs.All.First(k => !k.Live); s.Set(r, Other(r));
                Assert.That(s.RestartKey(), Is.Not.EqualTo(k0)); Assert.That(s.PendingRestart(), Has.Count.EqualTo(1));
            }
            s.Level = 3; Assert.That(s.RestartKey(), Does.EndWith("|3"));
        }

        [Test]
        public void Preset_RoundTrip()
        {
            var s = new LabSession { Level = 2 }; s.Set(K("RingGood"), 0.5f); s.Set(K("GunDmg"), 7f);
            string dir = Path.Combine(Path.GetTempPath(), "hl-lab-" + Guid.NewGuid().ToString("N"));
            try
            {
                s.Save(dir, "round trip"); var t = new LabSession(); t.LoadFile(dir, "round trip");
                Assert.That(t.RulesHash(), Is.EqualTo(s.RulesHash())); Assert.That(t.Level, Is.EqualTo(2));
            }
            finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
        }

        [Test]
        public void SweepRow_HasTheFields()
        {
            var s = new LabSession { Arena = false, Level = 3 }; s.Set(K("RingGood"), 0.5f); s.Set(K("Wave1.Walkers"), 4f); s.Set(K("AirDash"), 0f);
            string line = LabSweepRow.Line(s, "floaty \"one\"", "note\nx", new DateTime(2026, 11, 18));
            foreach (var f in new[] { "\"date\":\"2026-11-18\"", "\"label\":\"floaty \\\"one\\\"\"", "\"persona\":\"kr0-hand\"", "\"source\":\"lab\"", "\"build\":", "\"profile\":\"undercity\"",
                                       "\"level\":3", "\"rulesHash\":\"" + s.RulesHash() + "\"", "\"tune\":{", "\"defaults\":{", "\"note\":" })
                StringAssert.Contains(f, line);
            StringAssert.Contains("\"RingGood\":0.5", line); StringAssert.Contains("\"Wave1.Walkers\":4", line); StringAssert.Contains("\"AirDash\":0", line);
            Assert.That(line.Contains("\n"), Is.False, "one line");
        }

        [Test]
        public void Save_AppendsOneSweepRowPerSave()
        {
            string dir = Path.Combine(Path.GetTempPath(), "hl-lab-" + Guid.NewGuid().ToString("N")), sweep = Path.Combine(dir, "sweep", "lab-presets.jsonl");
            try
            {
                var s = new LabSession(); s.Set(K("RingGood"), 0.5f);
                s.Save(Path.Combine(dir, "p"), "a", sweep); s.Save(Path.Combine(dir, "p"), "a", sweep);
                var lines = File.ReadAllLines(sweep); Assert.That(lines.Length, Is.EqualTo(2)); StringAssert.Contains("\"label\":\"a\"", lines[1]);
            }
            finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
        }
    }
}
