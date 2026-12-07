using Hardlight.Sim;
using System.Collections.Generic;
using System.Linq;
using Hardlight.Runtime;
using Hardlight.Runtime.Ui;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Hardlight.Tests
{
    // GDD-D192: English or Spanish in Settings (our own string tables, Loc). One rule per test; a test that switches the language puts it back.
    public class HardlightLangTests
    {
        // GDD-D265: these tests pin the charge and the Extract prompt; the quiet Uplink ending has its own class (HardlightUplinkEndTests).
        [SetUp] public void OldUplinkEnd() => Raid.QuietUplinkEnd = false;
        [TearDown] public void QuietUplinkEndBack() => Raid.QuietUplinkEnd = true;

        bool hadKey; int savedVal; HlGame g;

        [SetUp]
        public void Make()
        {
            hadKey = PlayerPrefs.HasKey(LangSettings.Key); savedVal = PlayerPrefs.GetInt(LangSettings.Key, 0);
            Loc.Source = ResourceSourceForTests; Loc.Reload();
            Loc.Set(Lang.En);
        }

        [TearDown]
        public void Drop()
        {
            Loc.Set(Lang.En); Loc.Reload();
            if (hadKey) PlayerPrefs.SetInt(LangSettings.Key, savedVal); else PlayerPrefs.DeleteKey(LangSettings.Key);
            if (g != null) Object.DestroyImmediate(g.gameObject);
        }

        static string ResourceSourceForTests(Lang l) { var ta = Resources.Load<TextAsset>("Text/lang/" + Loc.Code(l)); return ta != null ? ta.text : null; }

        [Test]
        public void EveryEnglishKey_HasASpanishKey_AndNoSpanishKeyIsOrphaned()
        {
            var en = Loc.Table(Lang.En).Keys.ToList(); var es = Loc.Table(Lang.Es).Keys.ToList();
            Assert.Greater(en.Count, 100, "the English table loaded");
            CollectionAssert.IsEmpty(en.Except(es).ToList(), "keys the Spanish table lacks");
            CollectionAssert.IsEmpty(es.Except(en).ToList(), "Spanish keys with no English key");
        }

        [Test]
        public void EverySpanishLine_KeepsTheSamePlaceholdersAsTheEnglishOne()
        {
            var bad = new List<string>();
            foreach (var kv in Loc.Table(Lang.En))
            {
                var es = Loc.Table(Lang.Es)[kv.Key];
                for (int i = 0; i < 4; i++) if (kv.Value.Contains("{" + i + "}") != es.Contains("{" + i + "}")) bad.Add(kv.Key);
            }
            CollectionAssert.IsEmpty(bad);
        }

        [Test]
        public void ASpanishKeyMissing_FallsBackToEnglish_AndLogsOnceNotPerLookup()
        {
            Loc.Source = l => l == Lang.En ? "{\"a\": \"Hello\", \"b\": \"Bye\"}" : "{\"a\": \"Hola\"}"; Loc.Reload();
            Loc.Set(Lang.Es);
            Assert.AreEqual("Hola", Loc.T("a"));
            UnityEngine.TestTools.LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("\"b\" missing in es"));
            Assert.AreEqual("Bye", Loc.T("b")); Assert.AreEqual("Bye", Loc.T("b")); Assert.AreEqual("Bye", Loc.T("b"));
            Assert.AreEqual(1, Loc.MissingLogged, "one log for the key");
            UnityEngine.TestTools.LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("\"zzz\" missing in en"));
            Assert.AreEqual("zzz", Loc.T("zzz"), "a key in neither table reads as itself");
        }

        [Test]
        public void TheParser_ReadsEscapesAndSkipsNotes()
        {
            var d = Loc.Parse("{\"_note\": \"x\", \"k\": \"a\\nb \\\"q\\\" \\u00f1\", \"n\": \"\u00bf?\"}");
            Assert.AreEqual(2, d.Count);
            Assert.AreEqual("a\nb \"q\" \u00f1", d["k"]); Assert.AreEqual("\u00bf?", d["n"]); Assert.IsFalse(d.ContainsKey("_note"));
        }

        [Test]
        public void Format_IsCultureFree()
        {
            Assert.AreEqual("Kills \u00d71500", PlayerWords.KillsLine(1500));
            Loc.Set(Lang.Es); Assert.AreEqual("Bajas \u00d71500", PlayerWords.KillsLine(1500));
        }

        [Test]
        public void ChoosingALanguage_IsSaved_AndASystemLanguageSetsTheFirstStart()
        {
            PlayerPrefs.DeleteKey(LangSettings.Key);
            Assert.AreEqual(Lang.Es, LangSettings.Initial(SystemLanguage.Spanish));
            Assert.AreEqual(Lang.En, LangSettings.Initial(SystemLanguage.German));
            LangSettings.Choose(Lang.Es);
            Assert.AreEqual(Lang.Es, Loc.Current);
            Assert.AreEqual(Lang.Es, LangSettings.Initial(SystemLanguage.English), "the saved choice beats the system");
        }

        [Test]
        public void TheSettingsLanguageRow_SwitchesAnOpenScreenAtOnce()
        {
            g = new GameObject("game").AddComponent<HlGame>();
            var s = SettingsScreen.Create(g); s.Open(false);
            Assert.AreEqual("SETTINGS", Label(s, "set.title"));
            s.LangChips[1].onClick.Invoke();
            Assert.AreEqual(Lang.Es, Loc.Current);
            Assert.AreEqual("AJUSTES", s.GetComponentsInChildren<Text>(true).First(t => t.text == "AJUSTES").text);
            Assert.AreEqual("Idioma", s.GetComponentsInChildren<Text>(true).First(t => t.text == "Idioma").text);
            Assert.AreEqual("ESPA\u00d1OL", s.LangChips[1].GetComponentInChildren<Text>().text);
            Assert.AreEqual("TRASERA", s.Cameras[0].GetComponentInChildren<Text>().text);
            s.LangChips[0].onClick.Invoke();
            Assert.AreEqual("SETTINGS", s.GetComponentsInChildren<Text>(true).First(t => t.text == "SETTINGS").text);
        }

        [Test]
        public void ASwitch_RebuildsAnOpenPauseAndTitle()
        {
            g = new GameObject("game").AddComponent<HlGame>();
            var title = TitleScreen.Create(g); title.Show(true);
            var pause = PauseScreen.Create(g); pause.Show(true);
            Loc.Set(Lang.Es);
            Assert.AreEqual("AJUSTES", title.SettingsWord.GetComponentInChildren<Text>().text);
            Assert.AreEqual("SALIR", title.QuitWord.GetComponentInChildren<Text>().text);
            Assert.AreEqual("NUEVA CAMPA\u00d1A", title.Primary.GetComponentInChildren<Text>().text);
            Assert.AreEqual("REANUDAR", pause.GetComponentsInChildren<Text>(true).First(t => t.text == "REANUDAR").text);
            Assert.AreEqual(PauseScreen.TipsLabel(TipSettings.Show), pause.TipsToggle.GetComponentInChildren<Text>().text); StringAssert.StartsWith("CONSEJOS", pause.TipsToggle.GetComponentInChildren<Text>().text);
            Loc.Set(Lang.En);
            Assert.AreEqual("QUIT", title.QuitWord.GetComponentInChildren<Text>().text);
        }

        [Test]
        public void BothFonts_HaveTheSpanishLetters()
        {
            foreach (var f in new[] { HlUi.Letter, HlUi.Shout })
            {
                Assert.IsNotNull(f);
                const string need = "\u00e1\u00e9\u00ed\u00f3\u00fa\u00fc\u00f1\u00c1\u00c9\u00cd\u00d3\u00da\u00d1\u00bf\u00a1";
                f.RequestCharactersInTexture(need, 28, FontStyle.Normal);
                foreach (var c in need) Assert.IsTrue(f.HasCharacter(c), f.name + " lacks " + c);
            }
        }

        [Test]
        public void TheSpanishWordsOfTheFirstScreens_FitTheirBoxes()
        {
            g = new GameObject("game").AddComponent<HlGame>();
            var title = TitleScreen.Create(g); title.Show(true);
            var pause = PauseScreen.Create(g); pause.Show(true);
            var set = SettingsScreen.Create(g); set.Open(false);
            Loc.Set(Lang.Es);
            var over = new List<(float w, string msg)>();
            foreach (Component c in new Component[] { title, pause, set })
                foreach (var t in c.GetComponentsInChildren<Text>(false))
                {
                    if (string.IsNullOrEmpty(t.text) || t.text.Contains("<")) continue;
                    var rt = t.rectTransform; float box = rt.rect.width;
                    if (rt.rect.height > t.fontSize * 1.7f || t.horizontalOverflow == HorizontalWrapMode.Overflow || box < 20) continue;   // wrapping boxes and fitted word buttons grow on their own
                    float w = t.cachedTextGeneratorForLayout.GetPreferredWidth(t.text, t.GetGenerationSettings(Vector2.zero)) / t.pixelsPerUnit;
                    if (w > box + 1f) over.Add((w - box, $"{c.name}/'{t.text}' needs {w:0} in {box:0}"));
                }
            // the 20 widest overruns are the report: none may be left (the layout is in canvas units, the same at 1280x720 and 21:9)
            CollectionAssert.IsEmpty(over.OrderByDescending(o => o.w).Take(20).Select(o => o.msg).ToList());
        }

        static string Label(Component c, string key) => c.GetComponentsInChildren<Text>(true).First(t => t.text == Loc.T(key)).text;
    }
}
