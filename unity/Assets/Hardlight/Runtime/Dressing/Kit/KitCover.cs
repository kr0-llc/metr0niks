using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Hardlight.Gen;
using Hardlight.Sim;
using UnityEngine;

namespace Hardlight.Runtime.Dressing
{
    // The Foundry kit's plan per district level, and what it covers (kit plan slice 2, round 2).
    //  - PlanFor: one KitPlan per RaidLevel reference (a weak table: the level's 28 MB go with it), built only from an undamaged grid, so a
    //    mid-raid first mount (`look kit on` after a break) keeps the voxel look and a restart, a new level with its own alert and mission
    //    (Strike supports differ by alert, K10), builds its own. DistrictView and HlDressing share it, so the plan is built once.
    //  - Push: the street dressing that hangs flush on a wall face (signs, shutters, trims, posters, wall boards) moves out by the relief of the
    //    skin over its wall, so the neon and the paste-ups stay in front of the kit (round 2, tech-artist finding 5). View only, like both.
    public static class KitCover
    {
        static ConditionalWeakTable<RaidLevel, KitPlanResult> plans = new ConditionalWeakTable<RaidLevel, KitPlanResult>();
        static ConditionalWeakTable<KitPlanResult, Dictionary<long, List<Vector3>>> covers = new ConditionalWeakTable<KitPlanResult, Dictionary<long, List<Vector3>>>();

        /// Forgets every cached plan (tests).
        public static void Forget()
        {
            plans = new ConditionalWeakTable<RaidLevel, KitPlanResult>();
            covers = new ConditionalWeakTable<KitPlanResult, Dictionary<long, List<Vector3>>>();
        }

        /// The kit plan of a district's level: cached by the level reference, built once from the undamaged layout. Null (and why) when the
        /// district is not the Foundry Belt, has no layout that fits its grid, or has already lost a chunk before its first plan.
        public static KitPlanResult PlanFor(District d, out string why)
        {
            why = null;
            if (d == null || d.Level == null || d.Level.Profile != ProfileId.FoundryBelt) return null;
            if (plans.TryGetValue(d.Level, out var plan)) return plan;
            if (d.Broken > 0 || d.Fallen > 0) { why = $"the district already lost {d.Broken + d.Fallen} chunks (no plan from a damaged grid)"; return null; }
            var layout = d.Level.Foundry ?? DistrictView.FoundryLayout?.Invoke(d.Level.Seed);
            if (layout == null || layout.Level == null || layout.Level.Grid == null) { why = "no Foundry layout"; return null; }
            var lg = layout.Level.Grid; var g = d.Grid;
            if (lg.W != g.W || lg.H != g.H || lg.D != g.D) { why = "the layout is not this district's"; return null; }
            plan = KitPlan.Build(layout, d.Level.Seed);
            plans.Add(d.Level, plan);
            return plan;
        }

        public static KitPlanResult PlanFor(District d) => PlanFor(d, out _);

        // the dressing's directions (HlDressing.DX/DZ: east, west, north, south) for the kit's faces (north, east, south, west)
        static readonly int[] DirOfFace = { 2, 0, 3, 1 };
        static long Key(int x, int z, int dir) => ((long)x * 8192 + z) * 4 + dir;

        // wall cell and direction -> the skins on it: (world y low, world y high, relief)
        static Dictionary<long, List<Vector3>> Cover(KitPlanResult plan)
        {
            if (covers.TryGetValue(plan, out var map)) return map;
            map = new Dictionary<long, List<Vector3>>();
            foreach (var i in plan.Instances)
            {
                if (i.Face < 0 || i.Face >= KitPlan.Roof || !KitCatalog.TryGet(i.Piece, out var p)) continue;
                if (p.Relief > KitCatalog.MaxRelief) continue;   // the canopy and its posts stand 2 m out, overhead or free: nothing hangs in front of them
                float r = i.Flat ? KitCatalog.Skin : p.Relief;
                KitPlan.FaceOrigin(plan.Buildings[i.Building].Rect, i.Face, out int ox, out int oz, out _);
                bool down = p.Shape == KitShape.Pipe && i.Variant == KitPlan.VDown;
                for (int du = down ? -1 : 0; du < (down ? 1 : i.W); du++)
                {
                    KitPlan.Cell(ox, oz, i.Face, i.U + du, false, out int x, out int z);
                    long k = Key(x, z, DirOfFace[i.Face]);
                    if (!map.TryGetValue(k, out var list)) map[k] = list = new List<Vector3>();
                    list.Add(new Vector3(1 + i.Y, 1 + i.Y + i.Hgt, r));
                }
            }
            covers.Add(plan, map);
            return map;
        }

        /// The deepest skin relief over a wall: cells along the face from the wall cell (x, z) out to halfWidth either side, facing dir
        /// (HlDressing's directions), between world heights y0 and y1. 0 where no skin stands.
        public static float ReliefAt(KitPlanResult plan, int x, int z, int dir, float halfWidth, float y0, float y1)
        {
            if (plan == null) return 0f;
            var map = Cover(plan);
            int tx = dir < 2 ? 0 : 1, tz = dir < 2 ? 1 : 0, n = Mathf.Max(0, Mathf.FloorToInt(halfWidth));
            float best = 0f;
            for (int k = -n; k <= n; k++)
            {
                if (!map.TryGetValue(Key(x + k * tx, z + k * tz, dir), out var list)) continue;
                foreach (var s in list) if (s.x < y1 && s.y > y0 && s.z > best) best = s.z;
            }
            return best;
        }

        static Vector3 Out(int dir) => new Vector3(dir == 0 ? 1 : dir == 1 ? -1 : 0, 0, dir == 2 ? 1 : dir == 3 ? -1 : 0);

        /// How far a dressing item moves out (0 if no skin covers it): the relief of the skin behind it plus the skin's own standoff. Cables
        /// span streets between two walls and stay put.
        public static float PushOf(KitPlanResult plan, in HlDressing.Item it)
        {
            if (it.Kind == HlDressing.Kind.Cable || it.Dir < 0 || it.Dir > 3) return 0f;
            float r = ReliefAt(plan, it.Cx, it.Cz, it.Dir, it.Size.x * 0.5f, it.Pos.y - it.Size.y * 0.5f, it.Pos.y + it.Size.y * 0.5f);
            return r > 0f ? r + KitCatalog.Skin : 0f;
        }

        /// Moves every wall item out past the skin behind it; returns how many moved.
        public static int Push(KitPlanResult plan, List<HlDressing.Item> items)
        {
            int moved = 0;
            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i];
                float d = PushOf(plan, it);
                if (d <= 0f) continue;
                it.Pos += Out(it.Dir) * d; items[i] = it; moved++;
            }
            return moved;
        }

        /// The wall cell a board's face stands on: across the face from its back plane, along it from its centre.
        static void BoardCell(in Board b, out int x, out int z)
        {
            int dir = b.Dir; float s = dir == 0 || dir == 2 ? 1f : -1f;
            bool box = b.Lo != b.Hi;
            float back = dir == 0 ? (box ? b.Lo.x : b.Pos.x) : dir == 1 ? (box ? b.Hi.x : b.Pos.x) : dir == 2 ? (box ? b.Lo.z : b.Pos.z) : (box ? b.Hi.z : b.Pos.z);
            int across = Mathf.FloorToInt(back - s * 0.5f);
            if (dir < 2) { x = across; z = Mathf.FloorToInt(b.Pos.z); } else { x = Mathf.FloorToInt(b.Pos.x); z = across; }
        }

        /// How far a wall board moves out (rooftop and pole boards stand free and stay).
        public static float PushOf(KitPlanResult plan, in Board b)
        {
            if (b.Standalone || b.Dir < 0 || b.Dir > 3) return 0f;
            BoardCell(b, out int x, out int z);
            float r = ReliefAt(plan, x, z, b.Dir, b.W * 0.5f, b.Bottom, b.Top);
            return r > 0f ? r + KitCatalog.Skin : 0f;
        }

        public static int Push(KitPlanResult plan, List<Board> boards)
        {
            int moved = 0;
            for (int i = 0; i < boards.Count; i++)
            {
                var b = boards[i];
                float d = PushOf(plan, b);
                if (d <= 0f) continue;
                var o = Out(b.Dir) * d;
                b.Pos += o; b.Lo += o; b.Hi += o; b.PanelLo += o; b.PanelHi += o; b.Foot += o;
                boards[i] = b; moved++;
            }
            return moved;
        }
    }
}
