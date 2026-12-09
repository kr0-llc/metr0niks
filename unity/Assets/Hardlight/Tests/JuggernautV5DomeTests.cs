using Hardlight.Runtime;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // kr0 2026-12-09: the Juggernaut V5's block is the modeler's sumo block under our energy dome (JuggernautV5Dome), a State slogan scrolling
    // round it, in a forcefield violet rather than red. A view test (Unity tier): the dome covers the block's 120 degrees, follows the sim's
    // block (grows over the tell, holds, folds back), runs hot on a ricochet block, and never writes a rule. One rule per test.
    public class JuggernautV5DomeTests
    {
        bool v5Before, tripoBefore, domeBefore; Transform parent;
        [SetUp] public void Before() { domeBefore = JuggernautV5View.DomeBlock; JuggernautV5View.DomeBlock = true; v5Before = BossView.V5; BossView.V5 = true; tripoBefore = TripoKit.Enabled; TripoKit.Set(true); parent = new GameObject("p").transform; }
        [TearDown]
        public void After()
        {
            foreach (var b in parent.GetComponentsInChildren<BossView>(true)) { b.V5Dome?.Dispose(); b.V5View?.Dispose(); TripoKit.Unregister(b); }
            foreach (var v in parent.GetComponentsInChildren<EnemyView>(true)) TripoKit.Unregister(v);
            Object.DestroyImmediate(parent.gameObject);
            TripoKit.Set(tripoBefore); BossView.V5 = v5Before; JuggernautV5View.DomeBlock = domeBefore;
        }

        static Enemy Boss() => new Enemy { Id = 7, Kind = EnemyKind.Boss, Alive = true, R = HlRoster.BossRadius, H = HlRoster.BossHeight, Phase = 1, Hp = 900, MaxHp = 900, BlockCd = 999f, Aux = 999f };
        BossView MakeBoss(Enemy e) { var v = EnemyView.Make(parent, e); v.Capture(e); v.Render(1f); var b = v.GetComponent<BossView>(); b.Animate(1f / 60f, 0f); return b; }
        static void Run(BossView b, int frames) { for (int i = 0; i < frames; i++) b.Animate(1f / 60f, i / 60f); }
        static JuggernautV5Dome Dome(BossView b) { Assume.That(b.V5Dome, Is.Not.Null, "the dome shader is in the build"); return b.V5Dome; }

        [Test]
        public void TheSlogan_IsAStateLine_FromSignWords()
        {
            var text = JuggernautV5Dome.SloganText();
            StringAssert.Contains("SMILE, YOU ARE SAFE", text);
            foreach (var w in Hardlight.Runtime.Dressing.SignWords.All)
                if (text.Contains(w.En.ToUpperInvariant())) Assert.AreEqual(Hardlight.Runtime.Dressing.SignFaction.State, w.Faction, w.Id + ": only State words on the State's shield");
        }

        [Test]
        public void TheWordStrip_DrawsLetters_AndBlankForSpace()
        {
            int lit = 0; foreach (var p in JuggernautV5Dome.WordPixels("A B", 64, out _)) if (p > 128) lit++;
            Assert.Greater(lit, 100, "two letters of ink");
            foreach (var p in JuggernautV5Dome.WordPixels("   ", 64, out _)) Assert.AreEqual(0, p);
            var t = JuggernautV5Dome.WordStrip(JuggernautV5Dome.SloganText(), 128);
            try { Assert.AreEqual(128, t.height); Assert.AreEqual(TextureWrapMode.Repeat, t.wrapModeU, "the slogan loops round"); }
            finally { Object.DestroyImmediate(t); }
        }

        [Test]
        public void TheBand_CoversTheBlocksFront120Degrees()
        {
            var m = JuggernautV5Dome.BandMesh(HlRoster.BlockHalfAngle, JuggernautV5Dome.ElLo, JuggernautV5Dome.ElHi, 24, 8);
            try
            {
                float most = 0f; foreach (var v in m.vertices) most = Mathf.Max(most, Mathf.Abs(Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg));
                Assert.AreEqual(HlRoster.BlockHalfAngle, most, 0.5f, "the arc ends where the block's cover ends");
            }
            finally { Object.DestroyImmediate(m); }
        }

        [Test]
        public void TheColour_IsAForcefieldViolet_NotRedCyanOrPink()
        {
            Color.RGBToHSV(JuggernautV5Dome.Violet, out float h, out float s, out _);
            Assert.That(h * 360f, Is.InRange(235f, 275f), "violet: off cyan (190), Krew pink (335) and the State red (0)");
            Assert.Greater(s, 0.3f);
        }

        [Test]
        public void TheDome_GrowsOverTheTell_HoldsUp_AndFoldsAfter()
        {
            var e = Boss(); var b = MakeBoss(e); var d = Dome(b);
            Run(b, 5); Assert.IsFalse(d.Drawn, "down while it walks");
            e.State = EState.Block; e.Guard = false; e.T = HlRoster.BlockTell * 0.5f; e.Vz = 0f; b.GetComponent<EnemyView>().Capture(e); Run(b, 1);
            Assert.AreEqual(0.5f, d.Show, 0.02f, "half up halfway through the tell");
            e.Guard = true; e.T = HlRoster.BlockHold; b.GetComponent<EnemyView>().Capture(e); Run(b, 1);
            Assert.AreEqual(1f, d.Show, 1e-3f, "up through the hold");
            Assert.AreEqual(0f, b.V5Shield != null ? b.V5Shield.Deploy : 0f, 1e-3f, "the arm shield stays folded under the dome");
            e.State = EState.Hunt; e.Guard = false; b.GetComponent<EnemyView>().Capture(e); Run(b, Mathf.CeilToInt(JuggernautV5Dome.FoldTime * 60f) + 1);
            Assert.AreEqual(0f, d.Show, 1e-3f, "folded inside FoldTime");
        }

        [Test]
        public void ARicochetBlock_RunsHot()
        {
            var e = Boss(); var b = MakeBoss(e); var d = Dome(b);
            e.State = EState.Block; e.Guard = true; e.T = 1f; e.Ricochet = true; e.Vz = 0f; b.GetComponent<EnemyView>().Capture(e); Run(b, 30);
            Assert.AreEqual(1f, d.Heat, 1e-3f, "the ricochet block's amber warning");
        }

        [Test]
        public void TheDome_StandsInFront_FacingTheBoss()
        {
            var e = Boss(); var b = MakeBoss(e); var d = Dome(b);
            e.State = EState.Block; e.Guard = true; e.T = 1f; e.Vz = 0f; b.GetComponent<EnemyView>().Capture(e); Run(b, 2);
            var front = b.transform.InverseTransformPoint(d.SurfaceAt(0f, 8f));
            Assert.Greater(front.z, 8f, "the dome's face is well ahead of the boss's chest");
            Assert.AreEqual(0f, front.x, 0.5f);
        }

        [Test]
        public void ThePlatesSwitch_PutsTheArmShieldBack()
        {
            JuggernautV5View.DomeBlock = false;
            var e = Boss(); var b = MakeBoss(e);
            e.State = EState.Block; e.Guard = true; e.T = 1f; e.Vz = 0f; b.GetComponent<EnemyView>().Capture(e); Run(b, 2);
            if (b.V5Dome != null) Assert.IsFalse(b.V5Dome.Drawn, "no dome with the plates");
            Assume.That(b.V5Shield, Is.Not.Null); Assert.AreEqual(1f, b.V5Shield.Deploy, 1e-3f, "the arm shield is up");
        }
    }
}
