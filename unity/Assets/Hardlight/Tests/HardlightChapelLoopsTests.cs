using System.Linq;
using Hardlight.Runtime.Ui;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // ASSET-077 chapel loops (views only): the asset, the three clips and posters ship, and the pick varies and is stable.
    public class HardlightChapelLoopsTests
    {
        [Test]
        public void TheAsset_HoldsThreeClips()
        {
            var refs = ChapelLoops.Get();
            Assert.IsNotNull(refs, "Resources/" + ChapelLoops.Path);
            Assert.AreEqual(ChapelLoops.Count, refs.Scenes.Length);
            for (int i = 0; i < ChapelLoops.Count; i++) Assert.IsNotNull(ChapelLoops.ClipFor(i), "clip " + i);
            Assert.IsNull(refs.For(-1)); Assert.IsNull(refs.For(ChapelLoops.Count));
        }

        [Test]
        public void EveryPoster_LoadsAsASpriteAndATexture()
        {
            for (int i = 0; i < ChapelLoops.Count; i++)
            {
                Assert.IsNotNull(Resources.Load<Sprite>(ChapelLoops.PosterPath(i)), "sprite " + ChapelLoops.PosterPath(i));
                var tex = Resources.Load<Texture2D>(ChapelLoops.PosterPath(i));
                Assert.IsNotNull(tex); Assert.AreEqual(16f / 9f, tex.width / (float)tex.height, 0.01f, "full screen 16:9");
            }
        }

        [Test]
        public void Pick_IsStable_InRange_AndVaries()
        {
            var picks = Enumerable.Range(0, 300).Select(s => ChapelLoops.Pick(s)).ToArray();
            Assert.IsTrue(picks.All(p => p >= 0 && p < ChapelLoops.Count));
            for (int i = 0; i < ChapelLoops.Count; i++) Assert.Greater(picks.Count(p => p == i), 60, "each chapel shows about a third of the time");
            Assert.AreEqual(ChapelLoops.Pick(1234), ChapelLoops.Pick(1234), "same seed, same chapel");
            Assert.IsTrue(Enumerable.Range(0, 300).Any(s => ChapelLoops.Pick(s) != ChapelLoops.Pick(s + 1)), "consecutive visits differ");
        }

        [Test]
        public void Pick_TheFoundryBelt_LeansToItsFurnaceChapel()
        {
            var picks = Enumerable.Range(0, 400).Select(s => ChapelLoops.Pick(s, true)).ToArray();
            int furnace = picks.Count(p => p == (int)ChapelLoops.Scene.Foundry);
            Assert.That(furnace, Is.InRange(160, 240), "about half");
            Assert.Greater(picks.Count(p => p == 1), 50); Assert.Greater(picks.Count(p => p == 2), 50);
        }
    }
}
