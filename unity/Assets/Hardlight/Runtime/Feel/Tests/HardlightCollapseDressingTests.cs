using System.Collections.Generic;
using Hardlight.Runtime.Dressing;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // kr0's playthrough, 2026-11-07: the enemy death burst played at the mech's feet, and floor debris hung in the air
    // when the floor under it fell. View rules only; the sim is untouched. One rule per test.
    public class HardlightCollapseDressingTests
    {
        static District district;
        static District D => district ??= new District(HlTune.Seed, null);

        // ---- the death burst

        [Test]
        public void EnemyKilledPlaysWhereTheEnemyDiedAfterItLeftTheList()
        {
            var raid = new Raid(HlTune.Seed, 1, false, HlTune.Seed);
            const int id = 987654;
            foreach (var en in raid.Enemies) Assert.AreNotEqual(id, en.Id);
            var e = new HlEvent { Type = HlEv.EnemyKilled, A = id, X = 41.5f, Y = 6.25f, Z = 73f };
            Assert.AreEqual(new Vector3(41.5f, 6.25f, 73f), HlFeel.Where(e, raid));
        }

        [Test]
        public void AnEventOfARemovedEnemyFallsBackToItsOwnPositionNotTheMechsFeet()
        {
            var raid = new Raid(HlTune.Seed, 1, false, HlTune.Seed);
            var m = raid.Mechs[0];
            var e = new HlEvent { Type = HlEv.KnockImpact, A = 987654, X = m.X + 20f, Y = m.Y + 3f, Z = m.Z - 12f };
            Assert.AreEqual(new Vector3(m.X + 20f, m.Y + 3f, m.Z - 12f), HlFeel.Where(e, raid));
        }

        // ---- what belongs to which chunk (pure placement)

        [Test]
        public void GroundDecalsGroupByTheChunkTheyLieOn()
        {
            var decals = new List<HlDressing.Decal>(); var piles = new List<HlDressing.Pile>();
            HlDressing.PlaceGround(D, HlTune.Seed, decals, piles);
            int onBreakable = 0;
            foreach (var dc in decals)
            {
                Assert.Greater(dc.Chunk, 0, $"decal at {dc.Pos} lies on a chunk");
                if (HlDressing.GroupOf(dc.Chunk) == 0) continue;
                onBreakable++;
                var c = D.Chunks[dc.Chunk];
                int floor = Mathf.FloorToInt(dc.Pos.y - 1f);
                Assert.That(floor, Is.InRange(c.MinY, c.MaxY), $"decal at {dc.Pos} lies on top of chunk {c.Id}");
            }
            Assert.Greater(onBreakable, 0, "some decals lie on floors that can fall (decks, raised blocks)");
        }

        [Test]
        public void DeckDecalsAreNotInTheStaticMesh()
        {
            var decals = new List<HlDressing.Decal>(); var piles = new List<HlDressing.Pile>();
            HlDressing.PlaceGround(D, HlTune.Seed, decals, piles);
            int deck = 0;
            foreach (var dc in decals)
                if (D.Chunks[dc.Chunk].Kind == ChunkKind.Span) { deck++; Assert.AreEqual(dc.Chunk, HlDressing.GroupOf(dc.Chunk)); }
            Assert.Greater(deck, 0, "the deck carries decals");
        }

        [Test]
        public void CratesBelongToTheFloorTheyStandOn()
        {
            int n = 0;
            foreach (var it in HlDressing.Place(D, HlTune.Seed))
            {
                if (it.Kind != HlDressing.Kind.Crate) continue;
                int x = Mathf.FloorToInt(it.Pos.x), y = Mathf.FloorToInt(it.Pos.y - it.Size.y * 0.5f) - 1, z = Mathf.FloorToInt(it.Pos.z);
                Assert.AreEqual(D.ChunkOf[D.Grid.Index(x, y, z)], it.Chunk, $"crate at {it.Pos}");
                n++;
            }
            Assert.Greater(n, 0);
        }

        // ---- the views: a falling chunk carries its dressing, a landed or broken one takes it away

        GameObject host;
        District live;

        HlDressing Dressed()
        {
            live = new District(HlTune.Seed, null);
            host = new GameObject("dressing test");
            var dr = host.AddComponent<HlDressing>();
            dr.Build(live, HlTune.Seed);
            return dr;
        }

        [TearDown]
        public void TearDown() { if (host) Object.DestroyImmediate(host); }

        int DeckWithDecals(HlDressing dr)
        {
            foreach (var c in live.Chunks) if (c.Kind == ChunkKind.Span && dr.DecalGroup(c.Id) != null) return c.Id;
            Assert.Fail("no deck span with decals");
            return -1;
        }

        [Test]
        public void DecalMeshesStayFew()
        {
            var dr = Dressed();
            int breakable = 0;
            foreach (var dc in dr.Decals) if (HlDressing.GroupOf(dc.Chunk) != 0) breakable++;
            Debug.Log($"DECAL MESHES {dr.DecalMeshCount} for {dr.Decals.Count} decals ({breakable} on breakable chunks)");
            Assert.LessOrEqual(dr.DecalMeshCount, 160);
        }

        [Test]
        public void AFallingChunksDecalsRideItsDrop()
        {
            var dr = Dressed(); int id = DeckWithDecals(dr);
            var g = dr.DecalGroup(id); float y0 = g.transform.position.y;
            var c = live.Chunks[id]; c.State = ChunkState.Falling; c.Drop = 5f; c.DropV = 0f;
            dr.OnChunkFall(id); dr.Follow(0f);
            Assert.AreEqual(y0 - 5f, g.transform.position.y, 1e-4f);
            Assert.IsTrue(g.activeInHierarchy);
        }

        [Test]
        public void RubbleOnAChunkRidesItsDrop()
        {
            var dr = Dressed(); int id = DeckWithDecals(dr);
            var c = live.Chunks[id];
            var top = new Vector3(c.CentreX, c.MaxY + 2f, c.CentreZ);
            dr.RubbleAt(top, 6f);
            Transform pile = null;
            foreach (var p in dr.Piles) if (p.chunk == id) pile = p.t;
            if (pile == null) Assert.Inconclusive("no rubble mesh in this project (TripoPart.Rubble missing)");
            float y0 = pile.position.y;
            c.State = ChunkState.Falling; c.Drop = 3f; c.DropV = 0f;
            dr.OnChunkFall(id); dr.Follow(0f);
            Assert.AreEqual(y0 - 3f, pile.position.y, 1e-4f);
        }

        [Test]
        public void ALandedChunkTakesItsDressing()
        {
            var dr = Dressed(); int id = DeckWithDecals(dr);
            var g = dr.DecalGroup(id);
            var c = live.Chunks[id]; c.State = ChunkState.Falling;
            dr.OnChunkFall(id);
            c.State = ChunkState.Gone; dr.OnChunkLanded(id);
            Assert.IsTrue(g == null, "the decals went with the landed piece");
            Assert.IsNull(dr.FallingRoot(id));
        }

        [Test]
        public void ABrokenChunkHidesItsDecalsAtOnce()
        {
            var dr = Dressed(); int id = DeckWithDecals(dr);
            var g = dr.DecalGroup(id);
            dr.OnChunkGone(id);
            Assert.IsFalse(g.activeSelf);
        }

        [Test]
        public void TheGroundsDecalsNeverMove()
        {
            var dr = Dressed();
            var g = dr.DecalGroup(District.GroundId);
            Assert.IsNotNull(g);
            dr.OnChunkFall(District.GroundId); dr.OnChunkGone(District.GroundId);
            Assert.IsTrue(g.activeSelf);
            Assert.AreEqual(0f, g.transform.position.y, 1e-5f);
        }

        [Test]
        public void SkybridgesHangOffTheWallsTheyAreSetInto()
        {
            var dr = Dressed();
            if (dr.BridgeCount == 0) Assert.Inconclusive("no skybridge mesh or span in this district");
            foreach (var (a, b) in dr.BridgeChunks) { Assert.Greater(a, District.GroundId); Assert.Greater(b, District.GroundId); }
        }

        [Test]
        public void PropsOnAFallingChunkRideItsDrop()
        {
            var dr = Dressed();
            for (int i = 0; i < dr.PropCount; i++)
            {
                int id = dr.PropChunk(i); var go = dr.PropObject(i);
                if (id <= District.GroundId || go == null || (dr.PropChunk2(i) != 0 && dr.PropChunk2(i) != id)) continue;
                float y0 = go.transform.position.y;
                var c = live.Chunks[id]; c.State = ChunkState.Falling; c.Drop = 4f; c.DropV = 0f;
                dr.OnChunkFall(id); dr.Follow(0f);
                Assert.IsTrue(go.activeSelf);
                Assert.AreEqual(y0 - 4f, go.transform.position.y, 1e-4f);
                return;
            }
            Assert.Inconclusive("no prop on a breakable chunk (Tripo meshes missing)");
        }

        // ---- reviewer round 1

        [Test]
        public void MechDeadPlaysOnTheMechThatDiedNotOnPlayerOne()
        {
            var raid = new Raid(HlTune.Seed, 2, false, HlTune.Seed);
            var e = new HlEvent { Type = HlEv.MechDead, A = 1, X = 12f, Y = 3f, Z = 55f };
            Assert.AreEqual(new Vector3(12f, 3f, 55f), HlFeel.Where(e, raid));
        }

        [Test]
        public void MechHitPlaysOnTheMechThatWasHit()
        {
            var raid = new Raid(HlTune.Seed, 2, false, HlTune.Seed);
            var m = raid.Mechs[1]; m.X += 30f;
            var e = new HlEvent { Type = HlEv.MechHit, A = m.Idx, X = 0f, Y = 0f, Z = 0f };
            Assert.AreEqual(new Vector3(m.X, m.Y, m.Z), HlFeel.Where(e, raid));
        }

        [Test]
        public void TheSimNeverBreaksAFallingChunk()
        {
            var events = new List<HlEvent>();
            var d = new District(HlTune.Seed, events);
            Chunk c = null;
            foreach (var k in d.Chunks) if (k.Kind == ChunkKind.Block && k.State == ChunkState.Standing && k.Cells.Count > 0) { c = k; break; }
            Assert.IsNotNull(c);
            c.State = ChunkState.Falling; events.Clear();
            int i = c.Cells[0], x = i % d.Grid.W, z = (i / d.Grid.W) % d.Grid.D, y = i / (d.Grid.W * d.Grid.D);
            Assert.IsFalse(d.Damage(x, y, z, 1e6f, 0));
            foreach (var e in events) Assert.AreNotEqual(HlEv.ChunkBroken, e.Type);
        }

        [Test]
        public void ALandedChunkFreesTheMeshesItsDressingUsed()
        {
            var dr = Dressed(); int id = DeckWithDecals(dr);
            int before = dr.OwnMeshCount;
            live.Chunks[id].State = ChunkState.Falling;
            dr.OnChunkFall(id);
            live.Chunks[id].State = ChunkState.Gone; dr.OnChunkLanded(id);
            Assert.Less(dr.OwnMeshCount, before);
        }

        [Test]
        public void ARebuildFreesTheOldMeshes()
        {
            var dr = Dressed();
            int first = dr.OwnMeshCount;
            dr.Build(live, HlTune.Seed);
            Assert.AreEqual(first, dr.OwnMeshCount);
        }

        [Test]
        public void RubbleThatWentWithItsChunkFreesTheCap()
        {
            var dr = Dressed(); int id = DeckWithDecals(dr);
            var c = live.Chunks[id];
            int before = dr.RubbleCount;
            dr.RubbleAt(new Vector3(c.CentreX, c.MaxY + 2f, c.CentreZ), 6f);
            if (dr.RubbleCount == before) Assert.Inconclusive("no rubble mesh in this project");
            c.State = ChunkState.Falling; dr.OnChunkFall(id);
            c.State = ChunkState.Gone; dr.OnChunkLanded(id);
            Assert.AreEqual(before, dr.RubbleCount);
        }
    }
}
