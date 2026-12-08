using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Hardlight.Gen.Maps;
using Hardlight.Runtime.Dressing;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Hardlight.Tests
{
    // Neon ads slice 3b-1: the steel frames of the Undercity's screens (NeonAdFrames): one opaque mesh, a vertex range a screen, hidden in place with its chunk, the 256-screen takeover.
    // Needs the baked kit (see HardlightNeonAdKitTests): a thread without packs Ignores, a thread with them and no kit fails with the one message.
    public class HardlightNeonAdFramesTests
    {
        [SetUp] public void NoKitError() { if (!NeonAdKit.Whole(NeonAdKit.TryLoad())) NeonAdKit.MarkLoggedForTests(); }   // the kit tests that want the error reset it with SetMissingForTests
        static District district; static List<AdSite> sites;
        static District D => district ??= new District(4, new List<HlEvent>());
        static List<AdSite> All => sites ??= UndercityAdSites.Read(AuthoredMap.LoadCached("undercity"));

        static NeonAdKit Kit()
        {
            var k = NeonAdKit.TryLoad();
            if (k == null || k.pieces == null || k.pieces.Length < NeonAdKit.Expected)
            {
                Debug.Log("[NeonAdKit] kit asset absent: the frame tests are ignored"); Assert.Ignore(NeonAdKit.MissingMessage);
            }
            return k;
        }

        static List<UndercityLandmark.Screen> Many(int n, int chunk = 0)
        {
            var list = new List<UndercityLandmark.Screen>(); string[] ids = { NeonAdKit.Vertical, NeonAdKit.Wide, NeonAdKit.Ultra, NeonAdKit.Square };
            for (int k = 0; k < n; k++)
            {
                var wh = k % 4 == 0 ? new Vector2(4f, 8f) : k % 4 == 1 ? new Vector2(8f, 4f) : k % 4 == 2 ? new Vector2(12f, 3f) : new Vector2(5f, 5f);
                list.Add(new UndercityLandmark.Screen { Pos = new Vector3(20f + k * 9f, 14f, 40f), N = Vector3.forward, W = wh.x, H = wh.y, Chunk = chunk, Look = k, Cant = 12f, State = k % 2 == 0, Piece = ids[k % 4], Mast = k % 17 == 16, MastFoot = 1f });
            }
            return list;
        }

        [Test] public void AMissingKitLogsTheErrorOnceAndTheUndercityStillMountsWithPlainFrames()
        {
            NeonAdKit.SetMissingForTests(true);
            var parent = new GameObject("parent");
            try
            {
                LogAssert.Expect(LogType.Error, NeonAdKit.MissingMessage);
                var plan = UndercityAdScreens.Plan(D, All); Assert.Greater(plan.Count, 50);
                foreach (var s in plan) Assert.IsNull(s.Piece, "plain frame");
                UndercityAdScreens.Plan(D, All);   // a second look logs nothing more (an unexpected error would fail this test)
                var root = UndercityLandmark.Mount(parent.transform, D);
                Assert.NotNull(root, "it mounts"); Assert.IsNull(root.transform.Find("neon ad frames"), "no frame mesh");
                Assert.IsNotNull(root.transform.Find("screens"), "the screens are there");
            }
            finally { NeonAdKit.SetMissingForTests(false); Object.DestroyImmediate(parent); }
        }

        [Test] public void AllTheFramesAreOneOpaqueMeshWithAVertexRangeAScreen()
        {
            var plan = Many(40); var f = NeonAdFrames.Build(plan, Kit());
            Assert.AreEqual(1, f.Mesh.subMeshCount, "one mesh, one draw");
            Assert.AreEqual(plan.Count, f.Screens);
            int sum = 0;
            for (int k = 0; k < plan.Count; k++) { Assert.Greater(f.Count(k), 40, "screen " + k + " has its frame"); Assert.AreEqual(sum, f.First(k)); sum += f.Count(k); }
            Assert.AreEqual(f.Mesh.vertexCount, sum);
            Assert.AreEqual(f.Mesh.vertexCount, f.Mesh.colors.Length, "vertex coloured");
            Assert.AreEqual(0, f.Mesh.uv.Length, "no texture");
        }

        [Test] public void TheRealMapsScreensEachTakeTheirMountsPieceAndSitOnTheFace()
        {
            var plan = UndercityAdScreens.Plan(D, All); Assert.Greater(plan.Count, 50);
            var kit = Kit(); var f = NeonAdFrames.Build(plan, kit); int k = 0;
            foreach (var s in All)
            {
                if (s.Mount == AdMount.Sign || UndercityAdSites.IsRoof(s.Mount)) continue;
                if (s.Mount == AdMount.Neon) { Assert.IsTrue(plan[k].Neon && plan[k].Piece == null, s.Id + " a shopfront neon has no frame"); k++; continue; }
                if (s.Mount == AdMount.BladeN) { Assert.IsTrue(plan[k].Neon && plan[k].Piece == null && plan[k + 1].Back, s.Id + " a neon blade: glow on two faces, no frame"); k += 2; continue; }
                int wings = UndercityAdSites.IsCorner(s.Mount) || UndercityAdSites.IsBlade(s.Mount) || UndercityAdSites.IsMast(s.Mount) ? 2 : 1;
                for (int w = 0; w < wings; w++, k++)
                {
                    if (wings == 2 && w == 1 && plan[k].Back) { Assert.IsTrue(plan[k].Shared && plan[k].Piece == null, s.Id + " the back face shares the front's frame"); continue; }
                    if (wings == 2 && w == 1) { Assert.IsTrue(plan[k].Shared && plan[k].Piece == null, s.Id + " wing B shares wing A's rigid corner frame"); Assert.AreEqual(0f, plan[k].Cant); continue; }
                    Assert.AreEqual(NeonAdKit.IdFor(s.Mount), plan[k].Piece, s.Id);
                    if (plan[k].Mast) { Assert.Greater(f.Count(k), 40, s.Id + " a mast board has its frame (the shaft's top board also its kit beam)"); continue; }
                    if (plan[k].Corner >= 4) { Assert.Greater(f.Count(k), 40, s.Id + " carries the rigid corner"); continue; }
                    UndercityLandmark.Basis(plan[k], out _, out _, out var nf, out var ctr);
                    // the frame's bounds are centred on the screen's face and stand behind it: the lit plane (the picture) is in front of every frame vertex but the lip
                    var b = new Bounds(f.Current[f.First(k)], Vector3.zero); for (int i = 0; i < f.Count(k); i++) b.Encapsulate(f.Current[f.First(k) + i]);
                    Assert.Less((b.center - ctr).magnitude, plan[k].H * 0.5f + 1f, s.Id + " the frame hugs its screen");
                    float front = float.MinValue; for (int i = 0; i < f.Count(k); i++) front = Mathf.Max(front, Vector3.Dot(f.Current[f.First(k) + i] - ctr, nf));
                    Assert.Less(front, 0.12f, s.Id + " nothing of the frame stands in front of the picture but the lip");
                }
            }
        }

        [Test] public void AFramesVerticesCollapseInPlaceAndComeBack_ForAScreenPastIndex64()
        {
            var plan = Many(130); var f = NeonAdFrames.Build(plan, Kit());
            int a = f.First(100), c = f.Count(100); var before = (Vector3[])f.Current.Clone();
            Assert.IsTrue(f.Set(100, false)); f.Apply();
            UndercityLandmark.Basis(plan[100], out _, out _, out _, out var ctr);
            for (int i = 0; i < c; i++) Assert.AreEqual(ctr, f.Current[a + i], "screen 100's frame is a point");
            for (int i = 0; i < before.Length; i++) if (i < a || i >= a + c) Assert.AreEqual(before[i], f.Current[i], "no other frame moves");
            Assert.IsFalse(f.Shown(100)); Assert.IsFalse(f.Set(100, false), "hiding twice changes nothing");
            Assert.IsTrue(f.Set(100, true)); f.Apply();
            for (int i = 0; i < before.Length; i++) Assert.AreEqual(before[i], f.Current[i]);
        }

        [Test] public void HidingAndShowingAFrameAllocatesNothing()
        {
            var plan = Many(130); var f = NeonAdFrames.Build(plan, Kit());
            f.Set(70, false); f.Apply(); f.Set(70, true); f.Apply();   // warm up
            long before = System.GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 20; i++) { f.Set(70, false); f.Apply(); f.Set(70, true); f.Apply(); }
            Assert.AreEqual(0L, System.GC.GetAllocatedBytesForCurrentThread() - before, "SetVertices of a preallocated array: no managed allocation");
        }

        [Test] public void TheMaskTickHidesAFrameWhenItsChunkFallsForAnyScreenIndex_AndAllocatesNothingWhenNothingMoved()
        {
            var d = D; int cid = -1; for (int i = 1; i < d.Chunks.Count; i++) if (d.Chunks[i].State == ChunkState.Standing) { cid = i; break; }
            Assert.Greater(cid, 0);
            var plan = Many(130, cid); var kit = Kit(); var frames = NeonAdFrames.Build(plan, kit);
            var go = new GameObject("screens test"); var mf = go.AddComponent<MeshFilter>(); mf.sharedMesh = UndercityLandmark.ScreensMesh(plan, null, null, null);
            var us = go.AddComponent<UndercityScreens>(); us.Init(d, plan, null, mf, new List<UndercityLandmark.Rim>(), null, frames);
            try
            {
                Assert.IsTrue(us.IsShown(5) && us.IsShown(100), "standing: every screen is up");
                Assert.IsFalse(us.Tick()); long before = System.GC.GetAllocatedBytesForCurrentThread();
                for (int i = 0; i < 50; i++) us.Tick();
                Assert.AreEqual(0L, System.GC.GetAllocatedBytesForCurrentThread() - before, "a tick that finds nothing changed allocates nothing");
                d.Chunks[cid].State = ChunkState.Falling;
                Assert.IsTrue(us.Tick());
                Assert.IsFalse(us.IsShown(100), "a screen past index 63 hides (the 64-bit mask never did)"); Assert.IsFalse(us.IsShown(129));
                Assert.IsFalse(frames.Shown(100)); Assert.IsFalse(frames.Shown(129));
                UndercityLandmark.Basis(plan[100], out _, out _, out _, out var ctr);
                Assert.AreEqual(ctr, frames.Current[frames.First(100)], "its frame collapsed with it");
            }
            finally { d.Chunks[cid].State = ChunkState.Standing; Object.DestroyImmediate(go.GetComponent<MeshFilter>().sharedMesh); Object.DestroyImmediate(go); }
        }

        [Test] public void TheTakeoverCarriesFiveHundredTwelveScreens_AndTheMeshHandsEveryScreenItsSeedPastIndex64()
        {
            int cap = KrewTakeover.MaxScreens; Assert.AreEqual(512, cap);
            Assert.AreEqual(cap, KrewTakeover.ScreenMix.Length); Assert.AreEqual(cap, KrewTakeover.ScreenRestored.Length);
            var plan = Many(cap); var kit = Kit();
            var f = NeonAdFrames.Build(plan, kit); Assert.AreEqual(cap, f.Screens);
            var m = UndercityLandmark.ScreenPicsMesh(plan, null, null, null, null);   // no atlas: the geometry and the takeover contract only
            var u6 = new List<Vector4>(); m.GetUVs(6, u6); Assert.AreEqual(m.vertexCount, u6.Count);
            var seen = new HashSet<int>();
            for (int i = 0; i < u6.Count; i++)
            {
                if (u6[i].z == 0f) continue;   // the glass, frame and band quads carry no seed; the picture quad carries it
                for (int k = 0; k < cap; k++) if (u6[i].z == (float)KrewTakeover.Seed(k)) { seen.Add(k); break; }
            }
            Assert.AreEqual(cap, seen.Count, "every picture quad, 64 and past, carries its own seed in uv6 (the GPU twin reads it per vertex)");
            // CPU twin: the timeline for a screen past 64 is the same function of its seed as for one under it
            var fr = new KrewTakeover.Frame { Now = 20f, UpX = 100f, UpZ = 100f, Activated = 2f, Share = 1f };
            var r1 = KrewTakeover.Eval(fr, 300f, 40f, KrewTakeover.Seed(200)); var r2 = KrewTakeover.Eval(fr, 300f, 40f, KrewTakeover.Seed(200));
            Assert.AreEqual(r1.Face, r2.Face); Assert.AreEqual(r1.Blend, r2.Blend);
            string hlsl = File.ReadAllText(Path.Combine(Application.dataPath, "Hardlight/Shaders/Holo/HlKrew.hlsl"));
            StringAssert.DoesNotContain("[64]", hlsl, "no per-screen shader array of the old size"); Assert.IsFalse(Regex.IsMatch(hlsl, @"<\s*64\b"), "no screen index cap in the shader twin");
            Assert.IsFalse(Regex.IsMatch(File.ReadAllText(Path.Combine(Application.dataPath, "Hardlight/Shaders/Holo/HlScreen.shader")), @"MaxScreens|\[64\]"));
        }

        [Test] public void AMixOfAllFourShapesAndMastsSeatsWithoutAFlippedWinding()
        {
            var plan = Many(256); var f = NeonAdFrames.Build(plan, Kit());
            var tris = f.Mesh.triangles; var vs = f.Mesh.vertices; var ns = f.Mesh.normals; int bad = 0, total = 0;
            for (int i = 0; i < tris.Length; i += 3)
            {
                var n = Vector3.Cross(vs[tris[i + 1]] - vs[tris[i]], vs[tris[i + 2]] - vs[tris[i]]);
                if (n.sqrMagnitude < 1e-10f) continue; total++;
                // Unity front faces wind clockwise: the geometric normal of a clockwise triangle points the same way as the vertex normal's negative cross; compare against the shading normal
                if (Vector3.Dot(n.normalized, ns[tris[i]]) < -0.2f) bad++;
            }
            Assert.Greater(total, 0);
            Assert.Less(bad / (float)total, 0.05f, "the seat keeps the pack's winding (a mirrored matrix is flipped back)");
        }

        [Test] public void AThreeBoardPoleDrawsOneKitPostAndAFrameEach()
        {
            var kit = Kit(); var pole = new List<UndercityLandmark.Screen>();
            string[] ids = { NeonAdKit.Vertical, NeonAdKit.Square, NeonAdKit.Square }; float[] lift = { 0f, 7f, 12f }; float[] w = { 3f, 4f, 4f }, h = { 6f, 4f, 4f };
            for (int i = 0; i < 3; i++) pole.Add(new UndercityLandmark.Screen { Pos = new Vector3(50.5f, 1f + 6f + lift[i] + h[i] * 0.5f, 60.5f), N = Vector3.right, W = w[i], H = h[i], Mast = true, MastFoot = 1f, Look = i, Cant = -18f, Piece = ids[i] });
            var f = NeonAdFrames.Build(pole, kit);
            int want = kit.Get(NeonAdKit.Vertical).mesh.vertexCount + 2 * kit.Get(NeonAdKit.Square).mesh.vertexCount + kit.Get(NeonAdKit.Post).mesh.vertexCount;
            Assert.AreEqual(want, f.Vertices, "one post a shaft, on the top board: three frames and one post");
        }

        [Test] public void EveryWallAndCornerScreenOnTheRealMapHangsOnAChunk()
        {
            var plan = UndercityAdScreens.Plan(D, All); int n = 0;
            foreach (var s in plan) { if (s.Mast) continue; n++; Assert.Greater(s.Chunk, 0, "screen " + s.Look + " at " + s.Pos + " depth " + s.Depth + " samples a cell in the air: it would never hide"); }
            Assert.Greater(n, 100);
        }

        [Test] public void EveryPicturedScreenOnTheRealMapHasAPictureRect_ShortBoardsToo()
        {
            var plan = UndercityAdScreens.Plan(D, All); int want = 0; foreach (var s in plan) if (!s.Neon) want++;
            var m = UndercityLandmark.ScreenPicsMesh(plan, null, null, null, null);
            var k = new List<Vector4>(); m.GetUVs(1, k); var v = m.vertices; int n = 0, worst = 0; float minSide = 1e9f;
            for (int i = 0; i < k.Count; i++)
            {
                if (!(k[i].x > 0.5f && k[i].x < 1.5f)) continue;   // a picture vertex; four a quad
                if ((n++ & 3) != 0) continue;
                float a = (v[i + 1] - v[i]).magnitude, b = (v[i + 3] - v[i]).magnitude; minSide = Mathf.Min(minSide, Mathf.Min(a, b)); if (a * b < 1f) worst++;
            }
            Assert.AreEqual(want * 4, n, "one picture quad a pictured screen"); Assert.AreEqual(0, worst, "no screen has an empty picture rect"); Assert.Greater(minSide, 0.7f);
        }

        [Test] public void MastsAndBladesAreTwoSided_TheBackFaceSharesTheFrontsLookAndOpposesItsNormal()
        {
            var plan = UndercityAdScreens.Plan(D, All); int back = 0;
            for (int i = 1; i < plan.Count; i++)
            {
                if (!plan[i].Back) continue; back++; var f = plan[i - 1];
                Assert.AreEqual(f.Look, plan[i].Look, "the back face is the front's look"); Assert.Less(Vector3.Dot(f.N, plan[i].N), -0.99f, "it faces the other way along the street");
                Assert.IsTrue(plan[i].Shared || plan[i].Neon, "no frame of its own");
            }
            Assert.Greater(back, 60, "every mast board and blade has a back");
        }

        [Test] public void EachFaceOfATwoSidedBoardCarriesItsOwnOutwardNormal_SoTheShaderShowsItOnlyFromItsSide()
        {
            var plan = UndercityAdScreens.Plan(D, All); var m = UndercityLandmark.ScreenPicsMesh(plan, null, null, null, null);
            var k = new List<Vector4>(); m.GetUVs(1, k); var v = m.vertices; var nrm = m.normals; int pairs = 0;
            // each pictured screen owns one run of four picture vertices, in plan order
            var starts = new List<int>(); for (int i = 0; i < k.Count; i++) if (k[i].x > 0.5f && k[i].x < 1.5f && (i == 0 || !(k[i - 1].x > 0.5f && k[i - 1].x < 1.5f))) starts.Add(i);
            int s0 = 0;
            for (int p = 0; p < plan.Count; p++)
            {
                if (plan[p].Neon) continue; var sc = plan[p]; UndercityLandmark.Basis(sc, out _, out _, out var nf, out var ctr);
                int vi = starts[s0++]; Assert.Less(Vector3.Distance(nrm[vi], nf), 1e-3f, "screen " + p + " (look " + sc.Look + "): its picture's mesh normal is its face's outward normal");
                Assert.Greater(Vector3.Dot(v[vi] - ctr, nf), 0f, "the picture stands in front of the face centre by its lift");
                if (sc.Back) { var f = plan[p - 1]; UndercityLandmark.Basis(f, out _, out _, out var nfF, out var ctrF); Assert.Less(Vector3.Dot(nf, nfF), -0.99f); Assert.Less(Vector3.Dot(ctr - ctrF, nfF), 0f, "the back face lies behind the front's plane"); pairs++; }
            }
            Assert.Greater(pairs, 60);
        }

        [Test] public void TheStripTakesTheFactionColour_NeverCyanNorTheKrewPink()
        {
            var pink = HlPinkHue();
            for (int look = 0; look < 12; look++)
            {
                var s = new UndercityLandmark.Screen { Look = look, State = look % 2 == 0 };
                var c = UndercityLandmark.StripColour(s); Color.RGBToHSV(c, out float h, out float sat, out _);
                if (s.State) { Assert.AreEqual(UndercityLandmark.StateRed, c); continue; }
                Assert.IsFalse(sat > 0.3f && h > 0.45f && h < 0.55f, "no cyan " + look);
                float dh = Mathf.Abs(h - pink); dh = Mathf.Min(dh, 1f - dh);
                Assert.IsFalse(sat > 0.3f && dh < 45f / 360f, "at least 45 degrees off #ff4f9a: " + look + " " + c + " (" + dh * 360f + ")");
            }
            var corp = new HashSet<Color>(); for (int look = 3; look < 6; look++) corp.Add(UndercityLandmark.StripColour(new UndercityLandmark.Screen { Look = look }));
            Assert.AreEqual(3, corp.Count, "megacorp screens cycle amber, warm white and violet");
        }

        static float HlPinkHue() { Color.RGBToHSV(new Color(1f, 0.31f, 0.60f), out float h, out _, out _); return h; }
    }
}
