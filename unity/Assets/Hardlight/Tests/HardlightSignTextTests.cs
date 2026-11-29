using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Runtime.Dressing;
using Hardlight.Sim;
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

        // the shop-word shutter sign ("新鮮市場 / FRESH MARKET" on a cyan box at station 03) took the crew's cyan: a sign that names a shop is never pink or cyan
        [Test]
        public void ShopSigns_NeverPinkOrCyanUnlessTheKr0Egg()
        {
            foreach (var seed in new[] { 1, 2, 3, 4 })
            {
                var d = new District(seed, new List<HlEvent>(), ProfileId.Undercity);
                int words = 0;
                foreach (var it in HlDressing.Place(d, seed))
                {
                    bool sign = it.Kind == HlDressing.Kind.Graffiti || it.Kind == HlDressing.Kind.BladeSign || it.Kind == HlDressing.Kind.FasciaSign || it.Kind == HlDressing.Kind.VerticalSign;
                    if (!sign || it.Ad || it.Word <= 0 || it.Word > SignWords.All.Length) continue;
                    var w = SignWords.All[it.Word - 1];
                    if (w.PinkZero || w.Faction != SignFaction.Shop || HlDressing.EggBuilding(it.Bkey)) continue;   // the Krew's egg building is pink
                    words++;
                    Color.RGBToHSV(it.Colour, out float h, out float s, out _);
                    Assert.IsTrue(s < 0.25f || h * 360f <= 50f || h * 360f >= 350f, $"seed {seed}: {w.En} {it.Kind} in {it.Colour}");
                }
                Assert.Greater(words, 0, "seed " + seed + " has shop-word signs");
            }
        }
    }
}
