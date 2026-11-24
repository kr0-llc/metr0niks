using System.Collections.Generic;
using Hardlight.Runtime.Dressing;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // kr0 2026-11-23: sign text is traditional Chinese (the district speaks Cantonese-coast Chinglish), and no sign says a word twice in a row.
    public class HardlightSignTextTests
    {
        // common simplified forms that differ from the traditional (every one of these has a different traditional character)
        const string Simplified = "热汤网乐诊鲜场拥馆办虚拟脱团结义洁举报邻获责国爱队静万楼号请运变废铁机时间买货贷钱药医门问东车见开关";

        static IEnumerable<string> Lines()
        {
            foreach (var w in SignWords.All) { yield return w.En; yield return w.Zh; if (w.Tag != null) yield return w.Tag; }
            var json = Resources.Load<TextAsset>("Undercity/sign-words");
            Assert.IsNotNull(json, "the shipped word list");
            var font = UcSignFont.Parse(json.text);
            foreach (var w in font.Words) { yield return w.En; yield return w.Zh; }
            foreach (var z in Hardlight.Runtime.Garage.GarageStage.WallTagsZh) yield return z;
        }

        [Test]
        public void SignWords_NoSimplifiedCharacters()
        {
            foreach (var line in Lines())
                foreach (char ch in line)
                    Assert.IsTrue(Simplified.IndexOf(ch) < 0, $"simplified '{ch}' in \"{line}\"");
        }

        [Test]
        public void SignWords_NoWordRepeatedInARow()
        {
            foreach (var line in Lines())
            {
                var words = line.ToLowerInvariant().Split(new[] { ' ', ',', '·', '-' }, System.StringSplitOptions.RemoveEmptyEntries);
                for (int i = 1; i < words.Length; i++) Assert.AreNotEqual(words[i - 1], words[i], $"repeated word in \"{line}\"");
            }
        }
    }
}
