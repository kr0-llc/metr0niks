using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Hardlight.Runtime;
using Hardlight.Runtime.Dressing;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;
using F = Hardlight.Runtime.Dressing.KrewTakeover.Face;

namespace Hardlight.Tests
{
    // The Krew's takeover of the Undercity's screens (GDD-D269, Undercity ads takeover slice 1): the timeline's CPU twin (KrewTakeover), the view that feeds the
    // shaders (KrewTakeoverView) and the rules the shaders must keep (the globals, no "wave" anywhere). View only: nothing here reads or writes a sim rule.
    public class HardlightKrewTakeoverTests
    {
        // GDD-D265: these tests pin the charge and the Extract prompt; the quiet Uplink ending has its own class (HardlightUplinkEndTests).
        [SetUp] public void OldUplinkEnd() => Raid.QuietUplinkEnd = false;
        [TearDown] public void QuietUplinkEndBack() => Raid.QuietUplinkEnd = true;

        const float Dt = 1f / 60f;
        static District district;
        static District D => district ??= new District(4, new List<HlEvent>());

        [SetUp] public void Up() { LookProfile.SetAll(true); UndercityLandmark.On = true; KrewTakeover.ClearMix(); if (!NeonAdKit.Whole(NeonAdKit.TryLoad())) NeonAdKit.MarkLoggedForTests(); }   // no baked kit on a runner: the one missing-kit error is not this class's subject
        [TearDown] public void Down() { LookProfile.SetAll(true); UndercityLandmark.On = true; KrewTakeover.ClearMix(); }

        static KrewTakeover.Frame Fr(float now = 0f) { var f = new KrewTakeover.Frame { Now = now, UpX = 0f, UpZ = 0f }; return f; }
        static KrewTakeover.Result At(KrewTakeover.Frame f, float x, float z, uint seed, float t) { f.Now = t; return KrewTakeover.Eval(f, x, z, seed); }

        // ---- the seeded hash and the shader's twin

        [Test]
        public void Seeds_AreStableById_AndDifferPerScreen()
        {
            var seen = new HashSet<uint>();
            for (int i = 0; i < 40; i++) { Assert.AreEqual(KrewTakeover.Seed(i), KrewTakeover.Seed(i)); Assert.Less(KrewTakeover.Seed(i), 1u << 24, "exact in a float"); seen.Add(KrewTakeover.Seed(i)); }
            Assert.AreEqual(40, seen.Count);
            Assert.AreEqual(KrewTakeover.H(123u, 4u, 5u), KrewTakeover.H(123u, 4u, 5u)); Assert.That(KrewTakeover.H(123u, 4u, 5u), Is.InRange(0f, 1f));
            var a = KrewTakeover.Eval(Fr(), 10f, 10f, 5u); var b = KrewTakeover.Eval(Fr(), 10f, 10f, 5u); Assert.AreEqual(a.Face, b.Face);
        }

        [Test]
        public void ShaderConstants_MatchTheCpuTwin_AndTheLampJitterIsSeedZero()
        {
            string hlsl = File.ReadAllText(Path.Combine(Application.dataPath, "Hardlight/Shaders/Holo/HlKrew.hlsl"));
            float C(string name) { var m = Regex.Match(hlsl, name + @"\s*=\s*([0-9.]+)"); Assert.IsTrue(m.Success, name); return float.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture); }
            Assert.AreEqual(KrewTakeover.SpliceRadius, C("KREW_SPLICE_R")); Assert.AreEqual(KrewTakeover.SpliceTear, C("KREW_SPLICE_TEAR")); Assert.AreEqual(KrewTakeover.SpliceFlashFrom, C("KREW_FLASH_FROM"));
            Assert.AreEqual(KrewTakeover.SpliceFlashTo, C("KREW_FLASH_TO")); Assert.AreEqual(KrewTakeover.SpliceJitter, C("KREW_SPLICE_JIT")); Assert.AreEqual(KrewTakeover.SpliceGap, C("KREW_SPLICE_GAP"));
            Assert.AreEqual(KrewTakeover.FrontSpeed, C("KREW_FRONT_SPEED")); Assert.AreEqual(KrewTakeover.FrontCap, C("KREW_FRONT_CAP")); Assert.AreEqual(KrewTakeover.FrontJitter, C("KREW_FRONT_JIT"));
            Assert.AreEqual(KrewTakeover.MoshTime, C("KREW_MOSH")); Assert.AreEqual(KrewTakeover.QuietTo, C("KREW_QUIET_TO")); Assert.AreEqual(KrewTakeover.ShareBase, C("KREW_SHARE_BASE")); Assert.AreEqual(KrewTakeover.ShareCap, C("KREW_SHARE_CAP")); Assert.AreEqual(KrewTakeover.RestoredMax, C("KREW_RESTORED_MAX")); Assert.AreEqual(KrewTakeover.HoldTear, C("KREW_HOLD_TEAR")); Assert.AreEqual(KrewTakeover.HeldMin, C("KREW_HELD_MIN")); Assert.AreEqual(KrewTakeover.HeldSpan, C("KREW_HELD_SPAN")); Assert.AreEqual(KrewTakeover.MinSlot, C("KREW_MIN_SLOT"));
            Assert.AreEqual(KrewTakeover.MaxSlot, C("KREW_MAX_SLOT")); Assert.AreEqual(KrewTakeover.TakenSpread, C("KREW_TAKEN_SPREAD")); Assert.AreEqual(KrewTakeover.FadeTime, C("KREW_FADE")); Assert.AreEqual(KrewTakeover.LampTime, C("KREW_LAMP"));
            string ink = File.ReadAllText(Path.Combine(Application.dataPath, "Hardlight/Shaders/HlInkLit.shader"));
            var j = Regex.Match(ink, @"\+ ([0-9.]+)\);\s*\n\s*if \(u < 0\.0 \|\| u >= 0\.6\)"); Assert.IsTrue(j.Success, "the lamp line");
            Assert.AreEqual(KrewTakeover.FrontJitter * KrewTakeover.H(0u, 0u, 2u), float.Parse(j.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture), 1e-4f, "HlInkLit's literal is the seed-0 jitter");
        }

        // ---- (a) the splice

        [Test]
        public void Splice_TearsWithinTheRadius_OneAndAHalfSeconds_ThenBackToState()
        {
            var f = Fr(); f.Relay(0, 0f, 0f, 10f);
            for (uint seed = 1; seed < 30; seed++)
            {
                bool tore = false, flashed = false; float last = 0f;
                for (float t = 9f; t < 14f; t += Dt)
                {
                    var r = At(f, 70f, 0f, seed, t);
                    if (r.Tear > 0f) { tore = true; last = t; }
                    if (r.Face == F.Krew) flashed = true;
                    Assert.AreEqual(-1f, r.Mosh, "a splice is no datamosh");
                }
                Assert.IsTrue(tore && flashed, "seed " + seed + ": a tear with a Krew flash");
                Assert.LessOrEqual(last, 10f + KrewTakeover.SpliceJitter + KrewTakeover.SpliceTear + 0.02f, "it is over 1.5 s after it starts");
                Assert.AreEqual(F.Normal, At(f, 70f, 0f, seed, 14f).Face, "back to State"); Assert.AreEqual(0f, At(f, 70f, 0f, seed, 14f).Tear);
                for (float t = 9f; t < 14f; t += 0.05f) { var r = At(f, KrewTakeover.SpliceRadius + 10f, 0f, seed, t); Assert.AreEqual(0f, r.Tear, "past the radius is out of reach"); Assert.AreEqual(F.Normal, r.Face); }
            }
        }

        [Test]
        public void Splice_TwoRelaysCutWithinOneAndAHalfSeconds_PlayOnce()
        {
            var f = Fr(); f.Relay(0, 0f, 0f, 10f); f.Relay(1, 5f, 0f, 10.6f);
            var both = new List<float>(); var one = new List<float>(); var g = Fr(); g.Relay(0, 0f, 0f, 10f);
            for (float t = 9f; t < 14f; t += Dt) { both.Add(At(f, 20f, 0f, 3u, t).Tear); one.Add(At(g, 20f, 0f, 3u, t).Tear); }
            CollectionAssert.AreEqual(one, both, "the second cut inside 1.5 s adds nothing");
        }

        // ---- (b) the front, (c) the hold, (d) taken and held

        [Test]
        public void Front_ArrivesAtDistanceOverSixty_DatamoshesFourTenthsThenFlipsKrew()
        {
            foreach (float d in new[] { 60f, 120f, 240f, 360f })
            {
                var f = Fr(); f.Activated = 20f; uint seed = 77u;
                float ar = 20f + KrewTakeover.Arrival(d, seed);
                Assert.AreEqual(20f + d / 60f + KrewTakeover.FrontJitter * KrewTakeover.H(seed, 0u, 2u), ar, 1e-4f, "arrival = d / 60 plus a seeded jitter under 0.15 s");
                var before = At(f, d, 0f, seed, ar - 0.02f); Assert.AreEqual(F.Normal, before.Face); Assert.AreEqual(-1f, before.Mosh); Assert.AreEqual(0f, before.Tear);
                var m = At(f, d, 0f, seed, ar + 0.2f); Assert.AreEqual(F.Normal, m.Face, "still the old face while it datamoshes"); Assert.That(m.Mosh, Is.InRange(0f, 1f)); Assert.AreEqual(1f, m.Tear);
                var k = At(f, d, 0f, seed, ar + KrewTakeover.MoshTime + 0.02f); Assert.AreEqual(F.Krew, k.Face); Assert.AreEqual(-1f, k.Mosh); Assert.AreEqual(1f, k.Blend);
            }
        }

        [Test]
        public void QuietWindow_SevenToFourteenSeconds_KeepsEveryScreenStillOnKrew()
        {
            var f = Fr(); f.Activated = 20f; f.Share = 0f;   // the worst case: the State would take everything back the moment it may
            for (uint seed = 1; seed <= 80; seed++)
                for (float d = 0f; d <= 700f; d += 35f)
                    for (float t = 20f + KrewTakeover.QuietFrom; t < 20f + KrewTakeover.QuietTo; t += 0.1f)
                    { var r = At(f, d, 0f, seed, t); Assert.AreEqual(F.Krew, r.Face, "seed " + seed + " d " + d + " t " + t); Assert.AreEqual(-1f, r.Mosh); Assert.AreEqual(0f, r.Tear); }
        }

        [Test]
        public void Hold_KrewShareFollowsTheCharge_AndTheStateNeverSettles()
        {
            // share = min(0.85, 0.5 + 0.5 x charge); SIGNAL RESTORED shows at most RestoredMax s of a slot
            float Restored(float charge, out float longest)
            {
                var f = Fr(); f.Activated = 0f; f.Share = charge; int rest = 0, n = 0; longest = 0f;
                for (uint seed = 1; seed <= 120; seed++)
                {
                    float run = 0f;
                    for (float t = 20f; t < 80f; t += Dt)
                    {
                        var r = At(f, 100f, 0f, seed, t); n++;
                        if (r.Face == F.Restored) { rest++; run += Dt; longest = Mathf.Max(longest, run); } else { Assert.AreEqual(F.Krew, r.Face); run = 0f; }
                    }
                }
                return rest / (float)n;
            }
            float r0 = Restored(0f, out float l0), r1 = Restored(1f, out float l1);
            Assert.LessOrEqual(l0, KrewTakeover.RestoredMax + 0.1f, "the State never holds a screen past 2 s"); Assert.LessOrEqual(l1, KrewTakeover.RestoredMax + 0.1f);
            Assert.Greater(r0, 0.1f, "no charge: the State cuts in"); Assert.Less(r0, 0.4f, "but the Krew hold the rest");
            Assert.Less(r1, r0, "more charge, less State"); Assert.Greater(r1, 0f, "the share caps at 0.85: a full charge still lets the State flicker until it is taken");
            Assert.Less(Restored(0.5f, out _), r0 + 1e-4f);
        }

        [Test]
        public void Hold_SideChangesGetAShortTear()
        {
            var f = Fr(); f.Activated = 0f; f.Share = 0f; int tore = 0;
            for (uint seed = 1; seed <= 60; seed++)
            {
                bool prevRest = At(f, 100f, 0f, seed, 39.9f).Face == F.Restored; float lastChange = -999f;
                for (float t = 40f; t < 100f; t += Dt / 2f)
                {
                    var r = At(f, 100f, 0f, seed, t); bool rest = r.Face == F.Restored;
                    if (rest != prevRest) { lastChange = t; prevRest = rest; if (r.Tear > 0f) tore++; }
                    if (r.Tear > 0f && lastChange > 0f) Assert.Less(t - lastChange, KrewTakeover.HoldTear + 0.1f, "a tear only in the 0.4 s after a change");
                }
            }
            Assert.Greater(tore, 20, "the side changes tear");
        }

        [Test]
        public void Taken_StaysKrew_WhateverTheCharge()
        {
            var t = Fr(); t.Activated = 0f; t.Taken = 50f; t.Share = 0f;
            for (uint seed = 1; seed <= 60; seed++) for (float x = 51f; x < 90f; x += 0.7f) { var r = At(t, 150f, 0f, seed, x); Assert.AreEqual(F.Krew, r.Face); Assert.AreEqual(1f, r.Blend); }
        }

        [Test]
        public void KrewHeld_IsMostlyNormal_AndGlitchesToKrewWithinEvery40Seconds_NeverMoreThanTwoSecondsAtATime()
        {
            var h = Fr(); h.Held = true; float dt = Dt / 2f;
            for (uint seed = 1; seed <= 60; seed++)
            {
                float krew = 0f, run = 0f, longest = 0f, total = 0f; var starts = new List<float>(); var changes = new List<float>(); F prev = F.Normal;
                for (float t = 0f; t < 200f; t += dt)
                {
                    var r = At(h, 150f, 0f, seed, t); total += dt;
                    Assert.AreNotEqual(F.Restored, r.Face); Assert.AreEqual(-1f, r.Mosh);
                    if (r.Face == F.Krew) { krew += dt; run += dt; longest = Mathf.Max(longest, run); if (prev != F.Krew) starts.Add(t); } else run = 0f;
                    if (r.Face != prev) { changes.Add(t); prev = r.Face; }
                }
                Assert.Less(krew / total, 0.08f, "seed " + seed + ": mostly the normal faces"); Assert.LessOrEqual(longest, 2f, "never more than 2 s of Krew at a time");
                Assert.GreaterOrEqual(starts.Count, 4, "seed " + seed + ": a glitch every 20 to 40 s");
                for (int i = 1; i < starts.Count; i++) Assert.LessOrEqual(starts[i] - starts[i - 1], 2f * (KrewTakeover.HeldMin + KrewTakeover.HeldSpan), "no gap past two periods");
                for (float w = 0f; w + 40f < 200f; w += 10f) { int n = 0; foreach (var s0 in starts) if (s0 >= w && s0 < w + 40f + 2f) n++; Assert.GreaterOrEqual(n, 1, "seed " + seed + ": a glitch inside the window at " + w); }
                for (int i = 0; i + 3 < changes.Count; i++) Assert.Greater(changes[i + 3] - changes[i], 1f);
            }
            var red = Fr(); red.Held = true; red.Reduced = true;
            for (uint seed = 1; seed <= 20; seed++) for (float t = 0f; t < 120f; t += 0.5f) { var r = At(red, 150f, 0f, seed, t); Assert.AreEqual(F.Normal, r.Face); Assert.AreEqual(0f, r.Tear); }
        }

        [Test]
        public void FullRun_ChangesAFaceAtMostThreeTimesInAnyOneSecond()
        {
            var rnd = new System.Random(2026);
            for (int round = 0; round < 6; round++)
            {
                var f = Fr(); f.UpX = 380f; f.UpZ = 260f;
                f.Relay(0, 100f, 200f, 4f + round * 0.3f); f.Relay(1, 140f, 210f, 4.9f + round * 0.3f); f.Relay(2, 300f, 300f, 9f); f.Relay(3, 200f, 150f, 9.4f);
                f.Activated = 15f; f.Taken = 55f;
                for (int sc = 0; sc < 40; sc++)
                {
                    float x = (float)rnd.NextDouble() * 760f, z = (float)rnd.NextDouble() * 500f; uint seed = KrewTakeover.Seed(sc + round * 40);
                    var times = new List<float>(); F prev = F.Normal;
                    for (float t = 0f; t < 70f; t += Dt)
                    {
                        f.Share = Mathf.Clamp01((t - 16f) / 36f);
                        var r = At(f, x, z, seed, t);
                        if (r.Face != prev) { times.Add(t); prev = r.Face; }
                    }
                    for (int i = 0; i + 3 < times.Count; i++) Assert.Greater(times[i + 3] - times[i], 1f, "screen " + sc + ": more than 3 changes inside a second at t=" + times[i]);
                }
            }
        }

        [Test]
        public void Reduced_NoTearNoMoshNoHoldFlips_ACrossFadeOfHalfASecond()
        {
            var f = Fr(); f.Reduced = true; f.UpX = 0f; f.UpZ = 0f; f.Relay(0, 0f, 0f, 3f); f.Activated = 10f; f.Share = 0f;
            for (uint seed = 1; seed <= 30; seed++)
            {
                F prev = F.Normal; int changes = 0; float lastBlend = 0f;
                for (float t = 0f; t < 80f; t += Dt)
                {
                    var r = At(f, 90f, 30f, seed, t);
                    Assert.AreEqual(0f, r.Tear, "no tear"); Assert.AreEqual(-1f, r.Mosh, "no mosh"); Assert.AreNotEqual(F.Restored, r.Face, "no hold flips");
                    if (r.Face != prev) { changes++; prev = r.Face; } else if (r.Face == F.Krew) { Assert.GreaterOrEqual(r.Blend + 1e-4f, lastBlend); }
                    lastBlend = r.Face == F.Krew ? r.Blend : 0f;
                }
                Assert.AreEqual(1, changes, "one change, and a fade");
            }
            float ar = 10f + KrewTakeover.Arrival(Mathf.Sqrt(90f * 90f + 30f * 30f), 5u);
            var mid = At(f, 90f, 30f, 5u, ar + 0.25f); Assert.AreEqual(F.Krew, mid.Face); Assert.That(mid.Blend, Is.EqualTo(0.5f).Within(0.01f));
            Assert.AreEqual(1f, KrewTakeover.Lamp(f, 10f, 10f), "no lamp stutter when reduced");
        }

        [Test]
        public void Lamps_StutterOnceAsTheFrontPasses_TwoDarkBeatsInSixTenthsOfASecond()
        {
            var f = Fr(); f.Activated = 5f; float x = 120f, z = 0f, ar = 5f + KrewTakeover.Arrival(120f, 0u);
            var onsets = new List<float>(); float prev = 1f;
            for (float t = 0f; t < 30f; t += Dt / 4f)
            {
                f.Now = t; float k = KrewTakeover.Lamp(f, x, z);
                if (t < ar || t >= ar + KrewTakeover.LampTime) Assert.AreEqual(1f, k, "lit outside the window (t " + t + ")");
                if (k < 1f && prev >= 1f) onsets.Add(t);
                prev = k;
            }
            Assert.AreEqual(2, onsets.Count, "two dark beats, once, as the front passes");
            for (int i = 0; i + 3 < onsets.Count; i++) Assert.Greater(onsets[i + 3] - onsets[i], 1f);
        }

        [Test]
        public void TearBlocks_ReRollAtMostThreeTimesASecond()
        {
            for (uint seed = 1; seed <= 40; seed++)
                for (int row = 0; row < 10; row++)
                {
                    var changes = new List<float>(); bool prev = false;
                    for (float t = 100f; t < 104f; t += Dt / 4f)
                    {
                        bool on = KrewTakeover.BlockOn(seed, row, t, 1f);   // the worst case: a full tear, 28% of the rows
                        if (on != prev) changes.Add(t); prev = on;
                    }
                    for (int i = 0; i + 3 < changes.Count; i++) Assert.GreaterOrEqual(changes[i + 3] - changes[i], 0.99f, "seed " + seed + " row " + row + ": block on or off more than 3 times inside a second");
                }
            Assert.IsFalse(KrewTakeover.BlockOn(3u, 2, 10f, 0f), "no tear, no blocks");
        }

        // ---- spill, and the view

        [Test]
        public void Spill_GoesPinkAsTheKrewTakeAScreen_AndRedWhenTheStateRestoresIt()
        {
            var faces = ScreenFaces.Load(); Assume.That(faces != null, "the screen atlas");
            UndercityLandmark.ScreenPicsMesh(UndercityLandmark.PlanScreens(D), UndercityPlan.Font, faces, null, null);
            const int look = 0; KrewTakeover.ScreenMix[look] = 0f;
            var before = UndercityLandmark.AdSpill(look, 1f, true, false);
            KrewTakeover.ScreenMix[look] = 1f; var after = UndercityLandmark.AdSpill(look, 1f, true, false);
            Assert.Greater(after.r, after.g * 1.5f, "pink: red over green"); Assert.Greater(after.b, after.g, "pink: blue over green"); Assert.AreNotEqual(before, after);
            KrewTakeover.ScreenMix[look] = 0f; KrewTakeover.ScreenRestored[look] = true; var red = UndercityLandmark.AdSpill(look, 1f, true, false);
            Assert.Greater(red.r, red.b * 2f, "the State's red");
        }

        static (Raid, GameObject, KrewTakeoverView, List<UndercityLandmark.Screen>) Rig()
        {
            var raid = new Raid(RaidSpec.Uplink(1), 77, 1);
            var plan = UndercityLandmark.PlanScreens(raid.District); var go = new GameObject("krew view test"); var v = go.AddComponent<KrewTakeoverView>(); v.Init(plan);
            return (raid, go, v, plan);
        }

        [Test]
        public void View_ReadsTheRaidClock_Relays_Activation_AndPhase()
        {
            var (raid, go, v, plan) = Rig();
            try
            {
                var f = new KrewTakeover.Frame();
                KrewTakeoverView.Fill(f, raid, false, false);
                Assert.AreEqual(raid.Tick * Dt, f.Now, 1e-5f); Assert.AreEqual(-1f, f.Activated); Assert.AreEqual(-1f, f.Taken); Assert.AreEqual(raid.ExtractX, f.UpX); Assert.AreEqual(raid.ExtractZ, f.UpZ);
                for (int i = 0; i < Mathf.Min(3, raid.Relays.Count); i++) { Assert.AreEqual(raid.Relays[i].X, f.Relays[i * 4]); Assert.AreEqual(-1f, f.Relays[i * 4 + 2], "not spliced yet"); }
                Assert.AreEqual(-1f, f.Relays[3 * 4 + 2], "the fourth slot is empty on a three-relay map");
                raid.DevSpliceRelays();
                KrewTakeoverView.Fill(f, raid, false, false);
                Assert.GreaterOrEqual(f.Relays[2], 0f, "a spliced relay carries its tick as seconds");
                Assert.AreEqual(raid.Relays[0].SplicedTick * Dt, f.Relays[2], 1e-5f);
                Assert.IsFalse(f.Held); KrewTakeoverView.Fill(f, raid, true, true); Assert.IsTrue(f.Held); Assert.IsTrue(f.Reduced);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void View_TickAllocatesNothing_OnAFakeRaid()
        {
            var (raid, go, v, plan) = Rig();
            try
            {
                for (int i = 0; i < 8; i++) v.Step(raid, false, false, false);   // warm: the relays list, the shader ids
                int gcs = System.GC.CollectionCount(0); long a = System.GC.GetAllocatedBytesForCurrentThread();
                for (int i = 0; i < 200; i++) v.Step(raid, i > 100, i % 2 == 0, false);
                long b = System.GC.GetAllocatedBytesForCurrentThread();
                Assert.AreEqual(0L, b - a, "no per-frame allocation in the view tick"); Assert.AreEqual(gcs, System.GC.CollectionCount(0), "and no collection");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void Mount_NoMaterialOrMeshSwap_AfterTheTakeoverRuns_DrawCallsFlat()
        {
            var parent = new GameObject("parent");
            try
            {
                var root = UndercityLandmark.Mount(parent.transform, D); Assert.NotNull(root);
                var scr = root.transform.Find("screens"); Assume.That(scr != null, "the screens mounted");
                var view = scr.GetComponent<KrewTakeoverView>(); Assert.NotNull(view, "added in Mount beside the screens");
                var mr = scr.GetComponent<MeshRenderer>(); var mf = scr.GetComponent<MeshFilter>();
                var mat = mr.sharedMaterial; var mesh = mf.sharedMesh; int renderers = root.GetComponentsInChildren<MeshRenderer>().Length;
                var raid = new Raid(RaidSpec.Uplink(1), 77, 1);
                for (int i = 0; i < 4; i++) { view.Step(raid, false, i == 3, i == 2); raid.DevSpliceRelays(); }
                Assert.AreSame(mat, mr.sharedMaterial, "no material swap"); Assert.AreSame(mesh, mf.sharedMesh, "no mesh rebuild");
                Assert.AreEqual(renderers, root.GetComponentsInChildren<MeshRenderer>().Length, "draw calls flat");
            }
            finally { Object.DestroyImmediate(parent); }
        }

        [Test]
        public void PlazaFigure_HasTheEyeAndASlashedZero_InOneMesh()
        {
            var m = UndercityLandmark.HologramMesh(UndercityPlan.Font, true); var u2 = new List<Vector4>(); m.GetUVs(2, u2);
            int eye = 0, zero = 0; foreach (var p in u2) { if (p.x == UndercityLandmark.FigRoleEye) eye++; else if (p.x == UndercityLandmark.FigRoleZero) zero++; }
            Assert.Greater(eye, 0, "the State's eye"); Assert.Greater(zero, 0, "the Krew's slashed 0");
            for (int i = 0; i < u2.Count; i++) if (u2[i].x > 0.5f) { Assert.AreEqual(UndercityLandmark.HoloAt.x, u2[i].y); Assert.AreEqual(UndercityLandmark.HoloAt.z, u2[i].z); Assert.AreEqual(0f, u2[i].w, "not a street projector"); }
            for (int i = 0; i < u2.Count; i++) if (u2[i].x == UndercityLandmark.FigRoleZero) { var c = m.colors[i].gamma; Assert.Greater(c.r, 0.9f); Assert.Less(c.g, 0.4f); Assert.Greater(c.b, 0.45f, "Krew pink #ff4f9a"); }
        }

        [Test]
        public void Held_OnAGuest_DecodesOncePerArray_AndAllocatesNothingAfter()
        {
            var m = new CityMapState { UseRoom = true, RoomStates = 2 };   // op 1 Done in the room view
            var bytes = m.Encode();
            Assert.IsFalse(KrewTakeoverView.HeldFrom(true, null, null), "no room state yet: not held");
            Assert.IsTrue(KrewTakeoverView.HeldFrom(true, bytes, null));
            long a = System.GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 500; i++) Assert.IsTrue(KrewTakeoverView.HeldFrom(true, bytes, null));
            Assert.AreEqual(0L, System.GC.GetAllocatedBytesForCurrentThread() - a, "a guest's frame does no decode and no allocation");
            m.RoomStates = 0; var open = m.Encode(); Assert.IsFalse(KrewTakeoverView.HeldFrom(true, open, null), "a new array is read again");
        }

        [Test]
        public void NonUplinkRaid_LeavesTheTakeoverOff_ButKeepsTheKrewHeldRevisitAndTheSplices()
        {
            var raid = new Raid(RaidSpec.Liberation(1), 77, 1); raid.ActivatedAt = raid.Tick; raid.Phase = ExtractPhase.Choose; raid.PhaseTick = raid.Tick; raid.Charge = 1f;
            var f = new KrewTakeover.Frame(); KrewTakeoverView.Fill(f, raid, false, false);
            Assert.AreEqual(-1f, f.Activated, "no front outside the Uplink raid"); Assert.AreEqual(-1f, f.Taken, "no taken beat outside the Uplink raid"); Assert.AreEqual(0f, f.Share);
            for (float t = 0f; t < 30f; t += 0.5f) { var r = At(f, f.UpX + 50f, f.UpZ, 9u, t); Assert.AreEqual(F.Normal, r.Face); Assert.AreEqual(-1f, r.Mosh); }
            KrewTakeoverView.Fill(f, raid, true, false); Assert.IsTrue(f.Held, "a Krew-held revisit shows the faces on any Undercity raid");
            bool glitched = false; for (float t = 0f; t < 41f; t += 0.1f) if (At(f, 100f, 100f, 3u, t).Face == F.Krew) glitched = true; Assert.IsTrue(glitched, "a held screen glitches into Krew within 40 s");
            var up = new Raid(RaidSpec.Uplink(1), 77, 1); up.ActivatedAt = 120; KrewTakeoverView.Fill(f, up, false, false); Assert.AreEqual(120 * Dt, f.Activated, 1e-5f, "the Uplink raid plays it");
        }

        [Test]
        public void Taken_IsThePhasesOwnTick_TheSameWhateverFrameAPeerFirstLooks()
        {
            var raid = new Raid(RaidSpec.Uplink(1), 77, 1); raid.Phase = ExtractPhase.Choose; raid.PhaseTick = 777;
            var a = new KrewTakeover.Frame(); var b = new KrewTakeover.Frame();
            raid.Tick = 800; KrewTakeoverView.Fill(a, raid, false, false); raid.Tick = 4000; KrewTakeoverView.Fill(b, raid, false, false);
            Assert.AreEqual(777 * Dt, a.Taken, 1e-5f); Assert.AreEqual(a.Taken, b.Taken);
        }

        // ---- the files

        [Test]
        public void Shaders_CompileWithoutErrors_WithTheTakeoverInThem()
        {
            foreach (var name in new[] { "Hardlight/Screen", "Hardlight/Holo", "Hardlight/InkLit" })
            {
                var sh = HlShaderRefs.Find(name); Assume.That(sh != null, name);
                var msgs = new System.Text.StringBuilder();
                for (int i = 0; i < UnityEditor.ShaderUtil.GetShaderMessageCount(sh); i++) { var m = UnityEditor.ShaderUtil.GetShaderMessages(sh)[i]; if (m.severity == UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error) msgs.AppendLine(m.file + ":" + m.line + " " + m.message); }
                Assert.IsFalse(UnityEditor.ShaderUtil.ShaderHasError(sh), name + " has shader errors:\n" + msgs);
            }
        }

        [Test]
        public void Shaders_NameTheGlobals_AndNoFileSaysWave()
        {
            string root = Path.Combine(Application.dataPath, "Hardlight");
            string krew = File.ReadAllText(Path.Combine(root, "Shaders/Holo/HlKrew.hlsl")), view = File.ReadAllText(Path.Combine(root, "Runtime/Dressing/Undercity/KrewTakeoverView.cs"));
            foreach (var g in new[] { "_KrewNow", "_KrewRelay", "_KrewUplink", "_KrewShare", "_KrewHeld", "_KrewCalm", "_KrewFrontT0" })
            { StringAssert.Contains(g, krew, g + " in the include"); StringAssert.Contains(g, view, g + " set by the view"); }
            StringAssert.Contains("_HlKrewLamp", File.ReadAllText(Path.Combine(root, "Shaders/HlInkLit.shader"))); StringAssert.Contains("_HlKrewLamp", view);
            StringAssert.Contains("HlKrew.hlsl", File.ReadAllText(Path.Combine(root, "Shaders/Holo/HlScreen.shader"))); StringAssert.Contains("HlKrew.hlsl", File.ReadAllText(Path.Combine(root, "Shaders/Holo/HlHolo.shader")));
            foreach (var rel in new[] { "Shaders/Holo/HlKrew.hlsl", "Shaders/Holo/HlScreen.shader", "Shaders/Holo/HlHolo.shader", "Runtime/Dressing/Undercity/KrewTakeover.cs", "Runtime/Dressing/Undercity/KrewTakeoverView.cs" })
                Assert.IsFalse(Regex.IsMatch(File.ReadAllText(Path.Combine(root, rel)), "(?i)wave"), rel + ": no 'wave' in any name or text");
        }
    }
}
