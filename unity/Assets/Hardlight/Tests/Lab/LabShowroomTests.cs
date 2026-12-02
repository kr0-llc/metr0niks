using System;
using System.Collections.Generic;
using Hardlight.Lab;
using Hardlight.Runtime;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.LabTests
{
    // The Showroom's catalogue, clip names, notes and UI sizes (no scene needed).
    public class LabShowroomTests
    {
        static string N(float v) => v.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);

        [Test]
        public void EveryEntryHasANameASourceAndAResolvableMesh()
        {
            var list = ShowroomCatalogue.Build();
            var names = new HashSet<string>();
            foreach (var e in list)
            {
                Assert.That(e.Name, Is.Not.Empty); Assert.That(names.Add(e.Name), Is.True, "duplicate name " + e.Name);
                Assert.That(e.Source, Is.Not.Empty, e.Name);
                Assert.That(ShowroomCatalogue.SourceExists(e), Is.True, e.Name + " source missing: " + e.Source);
                if (e.Assembled) continue;
                var a = TripoKit.Get(e.Part);
                Assert.That(a, Is.Not.Null, e.Name + " has no mesh in TripoKit");
                var st = ShowroomCatalogue.MeasureNative(a);
                Assert.That(st.Ok, Is.True, e.Name); Assert.That(st.Bounds.size.x * st.Bounds.size.y * st.Bounds.size.z, Is.GreaterThan(0f), e.Name);
            }
        }

        [Test]
        public void TheCatalogueHoldsTheFiveAssembledAssetsAndEveryTripoPart()
        {
            var list = ShowroomCatalogue.Build();
            int parts = 0, assembled = 0;
            foreach (var e in list) { if (e.Assembled) assembled++; else parts++; }
            // Breaker, drone, walker, Elite walker, Warden (W2)
            Assert.That(assembled, Is.EqualTo(5));
            Assert.That(parts, Is.EqualTo(Enum.GetValues(typeof(TripoPart)).Length));
            var all = string.Join("|", list.ConvertAll(e => e.Source));
            foreach (var f in new[] { "breaker-torso", "breaker-leg", "breaker-thigh", "breaker-shin", "breaker-arm-minigun", "breaker-arm-bunker", "breaker-minigun-housing", "breaker-barrels", "riot-drone", "police-walker", "walker-body", "walker-leg", "rubble-pile", "Warden/warden-hull" })
                Assert.That(all, Does.Contain(f + ".glb"), f);
        }

        [Test]
        public void ClipNamesReadTheirNumbersFromHlMoveTune()
        {
            var d = HlMoveTune.Default;
            var names = new List<string>(); foreach (var c in LabAnim.MechClips) names.Add(c.Name);
            Assert.That(names, Does.Contain($"Walk ({N(d.MechSpeed)} m/s)"));
            Assert.That(names, Does.Contain($"Dash ({N(d.DashSpeed)} m/s)"));
            Assert.That(names, Does.Contain($"Jet ({N(d.JetVy)} m/s up)"));
        }

        [Test]
        public void ANoteCarriesTheAssetTheClipAndTheCamera()
        {
            var t = LabNotes.Format(new LabNote
            {
                When = new DateTime(2026, 11, 2, 10, 0, 0), SceneTime = 4.2f, TimeScale = 1f, Text = "the shin looks flat",
                Asset = "Breaker shin (mesh) [Hardlight/Art/Meshes/breaker-shin.glb]", Anim = "Mech / Walk (8 m/s) at 0.50 s of 2, speed 1, turn 180, held, loop",
                Camera = "yaw 35, pitch 14, zoom 26.0 m, target (0.0, 4.0, 0.0)", Shot = "shots/showroom-1.png",
            });
            Assert.That(t, Does.StartWith("## 10:00:00 · showroom"));
            Assert.That(t, Does.Contain("- Asset: Breaker shin (mesh) [Hardlight/Art/Meshes/breaker-shin.glb]").And.Contain("- Animation: Mech / Walk (8 m/s) at 0.50 s")
                .And.Contain("- Camera: yaw 35, pitch 14, zoom 26.0 m").And.Contain("![shot](shots/showroom-1.png)").And.Contain("> the shin looks flat"));
            Assert.That(LabNotes.Format(new LabNote { When = new DateTime(2026, 11, 2), Asset = "x" }), Does.Contain("Animation: none (static mesh)"));
        }

        [Test]
        public void OnlyTheClipsThatAreAFunctionOfTimeClaimAnExactHeldPose()
        {
            Assert.That(System.Array.Find(LabAnim.MechClips, c => c.Name.StartsWith("Heavy")).Exact, Is.True);
            Assert.That(System.Array.Find(LabAnim.MechClips, c => c.Name.StartsWith("Walk")).Exact, Is.False, "the Breaker gait runs on its own clock");
            Assert.That(System.Array.Find(LabAnim.WalkerClips, c => c.Name == "Walk").Exact, Is.False);
            Assert.That(System.Array.Find(LabAnim.WalkerClips, c => c.Name.StartsWith("Tell")).Exact, Is.True);
        }

        [Test]
        public void PlayAtTheEndOfAClipThatDoesNotLoopStartsItAgain()
        {
            var a = new LabAnim { Loop = false };
            a.ClipTime = a.CurrentClip.Length - 0.001f; a.Playing = false;
            a.Play();
            Assert.That(a.Playing, Is.True); Assert.That(a.ClipTime, Is.EqualTo(0f));
            a.ClipTime = 1f; a.Playing = false; a.Play();
            Assert.That(a.ClipTime, Is.EqualTo(1f), "mid-clip it carries on from where it was");
        }

        [Test]
        public void StepAndHoldWrapAndClampInsideTheClip()
        {
            var a = new LabAnim(); float len = a.CurrentClip.Length;
            a.Hold(0f); a.Step(-1);
            Assert.That(a.ClipTime, Is.InRange(len - 0.1f, len)); Assert.That(a.Playing, Is.False);
            a.Hold(99f); Assert.That(a.ClipTime, Is.LessThan(len));
        }

        [Test]
        public void TheShowroomSceneHoldsNoRunner()
        {
            string scene = System.IO.File.ReadAllText(System.IO.Path.Combine(Application.dataPath, "Scenes", "Tools", "HardlightShowroom.unity"));
            Assert.That(scene, Does.Contain("ShowroomApp")); Assert.That(scene, Does.Not.Contain("HlRunner"));
        }
    }
}
