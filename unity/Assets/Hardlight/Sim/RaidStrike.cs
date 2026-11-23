using System;
using System.Collections.Generic;
using Hardlight.Gen;
using Metr0niks.Core;

namespace Hardlight.Sim
{
    /// <summary>One Strike site: its garrison, the supports a charge brings down, and the charge's state (Open, then Planted, then Blown; a disarm goes back to Open).</summary>
    public sealed class StrikeSite
    {
        public int Id;
        public Garrison G;
        public readonly List<int[]> Legs = new List<int[]>();   // x, y, z of every support a charge can be planted at (the gallery's three legs; the chimney and the pump house have one)
        public readonly List<int> Chunks = new List<int>();     // the District chunk of each leg (-1 none)
        public byte State;                                      // 0 Open, 1 Planted, 2 Blown
        public int Leg;                                         // the leg the charge sits on
        public int PlantedBy = -1;
        public float Fuse, Disarm;
        public int DisarmBy = -1;
        public bool QuietPaid;                                  // the quiet bonus pays once a site
        public float Plant;                                     // GDD-D157 (2): the site's kept plant progress, seconds (0 to PlantHold; cleared whenever the site leaves Open)
        public const byte Open = 0, Planted = 1, Blown = 2;
        public float LegX(int k) => Legs[k][0] + 0.5f;
        public float LegZ(int k) => Legs[k][2] + 0.5f;
    }

    // The Strike (GDD-D129, build plan slice 5): three guarded sites (RaidGarrison holds each site's garrison, its alert and its response), a charge
    // per site, a fuse, then the pickup. Hold Use (E) within PlantR of a support for PlantHold seconds to plant; FuseTime later the support
    // collapses through the district's own collapse rules (District.Collapse: the chunk and what rests on it creak, fall and land); an enemy
    // standing on a charge for DisarmHold seconds disarms it; the last blast lights the pickup and drops one final response; hold Use at the
    // pickup for PickupHold seconds to extract. Every random draw is the raid's own stream, in tick order; no trig.
    public sealed partial class Raid
    {
        public readonly List<StrikeSite> Strikes = new List<StrikeSite>();
        public bool PickupOn;                                   // the last charge went off: the pickup is lit
        public float PickupX, PickupY, PickupZ;
        public int StrikeBlown => blown;
        bool strikeInit, finalDone;
        int blown;
        float[] pickT = new float[0];                           // per mech: seconds held at the pickup
        int[] plantAt = new int[0];                             // per mech: the site it is holding E at this tick (-1 none)
        bool[] plantNew = new bool[0];                          // per mech: it took hold this tick (the PlantStart beat)
        readonly List<int> plantLeg = new List<int>();          // per site: the leg its first holder this tick is at (-1 nobody holds)

        // GDD-D157 (2), Proposed, built at its default 2026-11-21: kept progress drains at PlantDecay x dt while nobody holds E at the site. Pinned in HardlightStrikeTests.
        /// <summary>Seconds of kept plant progress lost per second while nobody holds E at the site.</summary>
        public static float PlantDecay = 0.5f;

        /// <summary>A mech's plant hold as a share, 0 to 1 (the view's ring): its site's progress while it holds E there, else 0.</summary>
        public float PlantShare(int mech)
        {
            if (mech < 0 || mech >= plantAt.Length || plantAt[mech] < 0) return 0f;
            return PlantProgress(plantAt[mech]);
        }
        /// <summary>GDD-D157 (2): a site's kept plant progress as a share, 0 to 1, held or not (the ring's kept, draining arc); 0 for no such site.</summary>
        public float PlantProgress(int siteId) => siteId >= 0 && siteId < Strikes.Count ? Math.Min(1f, Strikes[siteId].Plant / Tune.PlantHold) : 0f;
        public float PickupShare(int mech) => mech < pickT.Length && pickT[mech] > 0 ? Math.Min(1f, pickT[mech] / Tune.PickupHold) : 0f;

        void updateStrike(float dt, PilotInput[] inputs)
        {
            if (!strikeInit) initStrike();
            if (Strikes.Count == 0) return;
            checkGone();
            updatePlanting(dt, inputs);
            foreach (var s in Strikes) stepCharge(s, dt);
            // a second alert at one site doubles its response (rate and cap; RaidGarrison reads Mul)
            foreach (var s in Strikes)
                if (s.G.Alerts >= 2 && s.G.Mul < 2f) { s.G.Mul = 2f; if (s.G.Alerted) s.G.RespT = Math.Min(s.G.RespT, Tune.ResponseEvery / s.G.Mul); }
            if (PickupOn) updatePickup(dt, inputs);
        }

        // ---- setup: the sites of the district's mission layout, each with its garrison

        void initStrike()
        {
            strikeInit = true;
            pickT = new float[Mechs.Count]; plantAt = new int[Mechs.Count]; plantNew = new bool[Mechs.Count];
            for (int i = 0; i < plantAt.Length; i++) plantAt[i] = -1;
            var M = Level.Mission;
            if (M == null || M.Strike == null || M.Strike.Length == 0) return;   // a Strike on a district with no mission layout (the Undercity) has no sites of its own: a test adds garrisons by hand
            for (int i = 0; i < M.Strike.Length; i++)
            {
                var site = M.Strike[i];
                var s = new StrikeSite { Id = Strikes.Count, G = AddGarrison(site.X + site.W * 0.5f, site.Z + site.D * 0.5f) };
                foreach (var mk in Level.Marks)
                    if (mk.Kind == MarkKind.Support && mk.X >= site.X && mk.X < site.X + site.W && mk.Z >= site.Z && mk.Z < site.Z + site.D) s.Legs.Add(new[] { mk.X, mk.Y, mk.Z });
                if (s.Legs.Count == 0) s.Legs.Add(site.Support);
                foreach (var leg in s.Legs) s.Chunks.Add(District.SupportChunkAt(leg[0], leg[2]));
                Strikes.Add(s);
                placeGuards(s, site, i);
            }
            Emit(HlEv.StrikeStart, Strikes.Count, 0, M.Pickup[0], M.Pickup[1], M.Pickup[2]);
        }

        // Site 1: half of wave 1, no sniper. Site 2: half of wave 2. Site 3: half of wave 2, Site3Bulwarks Bulwarks and a roof sniper (build plan section 6, defaults).
        void placeGuards(StrikeSite s, Site site, int i)
        {
            var T = Tune;
            WaveTable.Counts(Rules, i == 0 ? 1 : 2, LevelNo, Plan, out int drones, out int walkers, out int elites);
            int d = Share(drones, T.GarrisonShare), w = Share(walkers, T.GarrisonShare), bw = i == 2 && HlRoster.BulwarksOn ? T.Site3Bulwarks : 0;   // GDD-D190
            int total = d + w + bw, k = 0;
            for (int n = 0; n < total; n++)
            {
                var kind = n < w ? EnemyKind.Walker : n < w + bw ? EnemyKind.Bulwark : EnemyKind.Drone;
                guardAt(s, site, kind, k++);
            }
            if (i == 2 && site.Perch != null) guardAt(s, site, EnemyKind.Sniper, k, site.Perch);
        }

        static int Share(int n, float share) => n <= 0 ? 0 : Math.Max(1, (int)Math.Ceiling(n * share - 1e-4f));

        void guardAt(StrikeSite s, Site site, EnemyKind kind, int n, int[] at = null)
        {
            int[] p = at ?? (site.Posts != null && site.Posts.Length > 0 ? site.Posts[n % site.Posts.Length] : site.Support);
            float x = p[0] + 0.5f, z = p[2] + 0.5f;
            BodyOf(kind, false, out float r, out float h);
            if (at == null && n >= (site.Posts != null ? site.Posts.Length : 1))   // a second guard on a post stands a few metres off it, when there is room
            {
                float ox = x + 2.5f * (n / Math.Max(1, site.Posts.Length)), fy = FloorAt(ox, z, r, p[1] + 3f);
                if (!Blocked(ox, z, fy, r, h)) x = ox;
            }
            float y = FloorAt(x, z, r, p[1] + 3f);
            AddGuard(s.G, kind, false, x, y, z, n);
        }

        // ---- planting: hold Use near a support

        // GDD-D157 (2): each site keeps its own progress. While at least one living mech holds E in reach it gains dt a tick (two pilots do not stack);
        // while nobody does it is capped at PlantHold - 1 (EX-5) and drains at PlantDecay to 0. It plants at PlantHold.
        void updatePlanting(float dt, PilotInput[] inputs)
        {
            var T = Tune;
            while (plantLeg.Count < Strikes.Count) plantLeg.Add(-1);
            for (int k = 0; k < Strikes.Count; k++) plantLeg[k] = -1;
            for (int i = 0; i < Mechs.Count; i++)
            {
                var m = Mechs[i];
                bool use = !m.Dead && inputs != null && i < inputs.Length && inputs[i].Using;
                StrikeSite site = null; int leg = -1;
                if (use) site = plantTarget(m, out leg);
                plantNew[i] = false;
                if (site != null)
                {
                    if (plantAt[i] != site.Id) plantNew[i] = true;
                    plantAt[i] = site.Id;
                    if (plantLeg[site.Id] < 0) plantLeg[site.Id] = leg;
                }
                else if (plantAt[i] >= 0)
                {
                    Emit(HlEv.PlantStart, plantAt[i], m.Idx, m.X, m.Y, m.Z, -1f);   // let go or walked off: V -1
                    plantAt[i] = -1;
                }
            }
            foreach (var s in Strikes)
            {
                if (s.State != StrikeSite.Open) { s.Plant = 0; continue; }
                if (plantLeg[s.Id] < 0)
                {
                    if (s.Plant > 0) s.Plant = Math.Max(0f, Math.Min(s.Plant, T.PlantHold - 1f) - PlantDecay * dt);   // EX-5: kept, but never more than PlantHold - 1
                    continue;
                }
                s.Plant += dt;
                int leg = plantLeg[s.Id];
                if (s.Plant >= T.PlantHold - 1e-4f)
                {
                    for (int i = 0; i < Mechs.Count; i++) if (plantAt[i] == s.Id) { plant(s, leg, Mechs[i]); break; }   // the first holder plants
                    continue;
                }
                bool beat = (int)Math.Round(s.Plant * FixedClock.Hz) % 15 == 0;
                for (int i = 0; i < Mechs.Count; i++)
                    if (plantAt[i] == s.Id && (beat || plantNew[i]))
                        Emit(HlEv.PlantStart, s.Id, Mechs[i].Idx, s.LegX(leg), s.Legs[leg][1], s.LegZ(leg), s.Plant / T.PlantHold);
            }
        }

        // The Open site with a support in reach of the mech (nearest first), or null.
        StrikeSite plantTarget(Mech m, out int leg)
        {
            StrikeSite best = null; leg = -1; float bd = float.MaxValue, R = Tune.PlantR;
            foreach (var s in Strikes)
            {
                if (s.State != StrikeSite.Open) continue;
                for (int k = 0; k < s.Legs.Count; k++)
                {
                    if (s.Chunks[k] < 0 || District.Chunks[s.Chunks[k]].State != ChunkState.Standing && District.Chunks[s.Chunks[k]].State != ChunkState.Creaking) continue;
                    float d2 = ReachSq(District.Chunks[s.Chunks[k]], m.X, m.Z);
                    if (d2 > R * R || Math.Abs(m.Y - s.Legs[k][1]) > 8f || d2 >= bd) continue;
                    bd = d2; best = s; leg = k;
                }
            }
            return best;
        }

        /// <summary>A view query, no rule: the Open site with a standing support the mech is over (within PlantR in xz) but too far above to plant at (more than 8 m up), or null. The HUD says to drop down.</summary>
        public StrikeSite PlantAbove(Mech m)
        {
            if (m == null || m.Dead) return null;
            foreach (var s in Strikes)
            {
                if (s.State != StrikeSite.Open) continue;
                for (int k = 0; k < s.Legs.Count; k++)
                {
                    if (s.Chunks[k] < 0 || District.Chunks[s.Chunks[k]].State != ChunkState.Standing && District.Chunks[s.Chunks[k]].State != ChunkState.Creaking) continue;
                    if (ReachSq(District.Chunks[s.Chunks[k]], m.X, m.Z) <= Tune.PlantR * Tune.PlantR && m.Y - s.Legs[k][1] > 8f) return s;
                }
            }
            return null;
        }

        /// <summary>Squared metres from (x, z) to the nearest point of the chunk's footprint: PlantR is measured to the support's edge, not its centre (a chimney base is 8 m wide and a mech is 2 m across).</summary>
        public static float ReachSq(Chunk c, float x, float z)
        {
            float dx = Math.Max(Math.Max(c.MinX - x, 0f), x - (c.MaxX + 1)), dz = Math.Max(Math.Max(c.MinZ - z, 0f), z - (c.MaxZ + 1));
            return dx * dx + dz * dz;
        }

        void plant(StrikeSite s, int leg, Mech by)
        {
            s.State = StrikeSite.Planted; s.Leg = leg; s.PlantedBy = by.Idx; s.Fuse = Tune.FuseTime; s.Disarm = 0; s.DisarmBy = -1;
            s.Plant = 0;
            for (int i = 0; i < plantAt.Length; i++) if (plantAt[i] == s.Id) plantAt[i] = -1;
            Emit(HlEv.ChargePlanted, s.Id, by.Idx, s.LegX(leg), s.Legs[leg][1], s.LegZ(leg), s.Fuse);
            if (s.G.Alerts == 0 && !s.QuietPaid)   // the quiet bonus: planted with no alert ever raised at the site, once a site
            {
                s.QuietPaid = true;
                int pay = Rules.QuietPay;
                foreach (var q in Mechs) if (!q.Dead) q.Scrap += pay;
                Emit(HlEv.QuietBonus, s.Id, pay, s.G.X, 0, s.G.Z);
            }
        }

        // ---- the fuse and the disarm

        void stepCharge(StrikeSite s, float dt)
        {
            if (s.State != StrikeSite.Planted) return;
            var T = Tune;
            float cx = s.LegX(s.Leg), cz = s.LegZ(s.Leg), cy = s.Legs[s.Leg][1];
            int on = -1;
            foreach (var e in Enemies)
            {
                if (!e.Alive || e.Dropping || e.Off > 0 || e.Kind == EnemyKind.Drone || (e.Site >= 0 && !e.Alerted)) continue;   // a guard at its post has not noticed anything
                if (ReachSq(District.Chunks[s.Chunks[s.Leg]], e.X, e.Z) <= T.PlantR * T.PlantR && Math.Abs(e.Y - cy) <= 8f) { on = e.Id; break; }
            }
            if (on >= 0)
            {
                if (s.Disarm <= 0) { s.DisarmBy = on; Emit(HlEv.DisarmStart, s.Id, on, cx, cy, cz); }
                if ((s.Disarm += dt) >= T.DisarmHold - 1e-4f)
                {
                    s.State = StrikeSite.Open; s.Fuse = 0; s.Disarm = 0; s.PlantedBy = -1; s.DisarmBy = -1; s.Plant = 0;   // EX-6: a disarmed site starts its plant afresh
                    Emit(HlEv.ChargeDisarmed, s.Id, 0, cx, cy, cz);
                    return;
                }
            }
            else s.Disarm = 0;
            float was = s.Fuse; s.Fuse -= dt;
            if (s.Fuse <= 1e-4f) { blow(s); return; }
            if ((int)Math.Ceiling(was - 1e-4f) != (int)Math.Ceiling(s.Fuse - 1e-4f)) Emit(HlEv.FuseTick, s.Id, 0, cx, cy, cz, s.Fuse);   // once a second
        }

        // The charge goes off: every chunk of collapseSet lets go through the district's collapse rules (one settle). The hurt comes when the pieces land
        // (ApplyLandings): an enemy under one takes the landing's damage, a mech ChargeMechDmg once (it replaces LandMechDmg for a charge's pieces).
        void blow(StrikeSite s)
        {
            s.State = StrikeSite.Blown; s.Fuse = 0; blown++;
            int by = s.PlantedBy;
            District.Collapse(collapseSet(s), by, true);   // a Sabotage charge: the only thing that brings a support down (GDD-D164)
            payBlast(s, s.LegX(s.Leg), s.Legs[s.Leg][1], s.LegZ(s.Leg));
        }

        void payBlast(StrikeSite s, float cx, float cy, float cz)
        {
            int pay = Rules.ChargePay;
            foreach (var q in Mechs) if (!q.Dead) q.Scrap += pay;
            Emit(HlEv.ChargeBlown, s.Id, pay, cx, cy, cz, Tune.ChargeMechDmg);   // B: scrap paid to each living mech; V: what a mech under a landing piece takes, a creak (CreakTime) and a fall later
            if (blown >= Strikes.Count) lightPickup();
        }

        // A site whose supports were shot down before anyone planted (or that were gone from the start) counts as blown: nothing is left to plant on, and the pickup must not wait for it.
        void checkGone()
        {
            foreach (var s in Strikes)
            {
                if (s.State != StrikeSite.Open) continue;
                bool any = false;
                foreach (int id in s.Chunks) if (id >= 0 && (District.Chunks[id].State == ChunkState.Standing || District.Chunks[id].State == ChunkState.Creaking)) { any = true; break; }
                if (any) continue;
                s.State = StrikeSite.Blown; s.Plant = 0; blown++;   // EX-6: leaving Open clears the kept progress
                payBlast(s, s.LegX(0), s.Legs[0][1], s.LegZ(0));
            }
        }

        // What a charge brings down: each support chunk, the base chunks touching its footprint (within CollapseR), and the chunks stacked over them whose
        // centre sits inside that footprint. The rest of the district is left to the support rules (Settle): whatever then reaches no ground falls with it.
        readonly List<Chunk> dropSet = new List<Chunk>();
        List<Chunk> collapseSet(StrikeSite s)
        {
            dropSet.Clear();
            var D = District;
            foreach (int id in s.Chunks)
            {
                if (id < 0) continue;
                var c = D.Chunks[id];
                if (c.MaxX < 0) continue;
                int x0 = c.MinX, x1 = c.MaxX, z0 = c.MinZ, z1 = c.MaxZ;
                var base_ = new List<Chunk> { c };
                foreach (var o in D.Chunks)
                    if (o != c && o.Kind == ChunkKind.Block && o.State == ChunkState.Standing && o.MinY == 1 && o.MaxX >= 0 && touches(o, c, Tune.CollapseR))
                        base_.Add(o);
                foreach (var b in base_) { x0 = Math.Min(x0, b.MinX); x1 = Math.Max(x1, b.MaxX); z0 = Math.Min(z0, b.MinZ); z1 = Math.Max(z1, b.MaxZ); if (!dropSet.Contains(b)) dropSet.Add(b); }
                foreach (var o in D.Chunks)
                    if (o.Kind == ChunkKind.Block && o.State == ChunkState.Standing && o.MinY > 1 && o.MaxX >= 0 && o.CentreX >= x0 - 1 && o.CentreX <= x1 + 2 && o.CentreZ >= z0 - 1 && o.CentreZ <= z1 + 2 && !dropSet.Contains(o))
                        dropSet.Add(o);
            }
            return dropSet;
        }

        // True when the two footprints are within d metres of each other (the gap between their boxes).
        static bool touches(Chunk a, Chunk b, float d)
        {
            float dx = Math.Max(Math.Max(a.MinX - (b.MaxX + 1), b.MinX - (a.MaxX + 1)), 0f), dz = Math.Max(Math.Max(a.MinZ - (b.MaxZ + 1), b.MinZ - (a.MaxZ + 1)), 0f);
            return dx * dx + dz * dz <= d * d;
        }

        // ---- the pickup: it lights after the last blast, with one final response of wave 3's size

        void lightPickup()
        {
            var M = Level.Mission;
            PickupOn = true; PickupX = M.Pickup[0] + 0.5f; PickupY = M.Pickup[1]; PickupZ = M.Pickup[2] + 0.5f;
            Emit(HlEv.PickupLit, 0, 0, PickupX, PickupY, PickupZ);
            if (finalDone) return;
            finalDone = true;
            WaveTable.Counts(Rules, 3, LevelNo, Plan, out int drones, out int walkers, out int elites);
            WaveTable.Roster(Rules, 3, LevelNo, out int snipers, out int ticks, out int bulwarks);
            if (!HlRoster.BulwarksOn) bulwarks = 0;   // GDD-D190
            var at = new Garrison { Id = -1, X = PickupX, Z = PickupZ };
            int n = 0;
            for (int k = 0; k < drones + walkers + elites + bulwarks + ticks; k++)
            {
                var kind = k < drones ? EnemyKind.Drone : k < drones + walkers + elites ? EnemyKind.Walker : k < drones + walkers + elites + bulwarks ? EnemyKind.Bulwark : EnemyKind.Tick;
                int node = pickAroundSite(at, Tune.ResponseLo, Tune.ResponseHi);
                if (node < 0) continue;
                dropIn(kind, kind == EnemyKind.Walker && k >= drones + walkers, Nav.NX[node], Nav.NZ[node], Nav.NY[node]);
                n++;
            }
            for (int k = 0; k < snipers; k++) { spawnSniper(); n++; }
            Emit(HlEv.FinalResponse, n, 0, PickupX, PickupY, PickupZ);
        }

        void updatePickup(float dt, PilotInput[] inputs)
        {
            float R = Tune.PickupR;
            for (int i = 0; i < Mechs.Count; i++)
            {
                var m = Mechs[i];
                bool use = !m.Dead && inputs != null && i < inputs.Length && inputs[i].Using && Dist2(m.X, m.Z, PickupX, PickupZ) <= R * R && Math.Abs(m.Y - PickupY) <= 8f;
                if (use)
                {
                    bool first = pickT[i] <= 0;
                    pickT[i] += dt;
                    if (pickT[i] >= Tune.PickupHold - 1e-4f) { for (int k = 0; k < pickT.Length; k++) pickT[k] = 0; extract(); return; }
                    if (first || (int)Math.Round(pickT[i] * FixedClock.Hz) % 15 == 0) Emit(HlEv.PickupHold, m.Idx, 0, PickupX, PickupY, PickupZ, pickT[i] / Tune.PickupHold);
                }
                else if (pickT[i] > 0) { Emit(HlEv.PickupHold, m.Idx, 0, PickupX, PickupY, PickupZ, 0f); pickT[i] = 0; }
            }
        }

        // Hashed only for a raid with Strike sites, so every other raid hashes as before.
        void HashStrike(ref StateHasher h)
        {
            if (Strikes.Count == 0) return;
            h.U(0x57A1); h.U((ulong)Strikes.Count); h.B(PickupOn); h.B(finalDone); h.U((ulong)blown);
            foreach (var s in Strikes) { h.U(s.State); h.U((ulong)s.Leg); h.U((ulong)(s.PlantedBy + 1)); h.F(s.Fuse); h.F(s.Disarm); h.B(s.QuietPaid); h.F(s.Plant); }
            for (int i = 0; i < plantAt.Length; i++) { h.U((ulong)(plantAt[i] + 1)); h.F(pickT[i]); }
        }
    }
}
