using System.Collections.Generic;
using Hardlight.Sim;
using UnityEngine;

namespace Hardlight.Runtime.Dressing
{
    // Dao pays for propaganda (GDD-D135, Proposed; BOARD.md plan item 2): the raid's target list, built from the board placement.
    // Every board Billboards.Place puts in the district (paste-ups, banner and plate fields, wall, rooftop and pole boards, the plaza
    // screen, ad towers) is a target, State propaganda and megacorp ads alike (kr0 2026-11-20: "Mega Corp ads are propaganda"). Built with every look switch at its default and the budget fallbacks off, so
    // no `look` command and no budget drop can change the list (both co-op machines build the same one from the district seed). Each
    // box is quantized to integer decimetres; flush posters and fields get a street-side pad (exploit-hunter EX-7). The sim never
    // reads a float from here.
    public static class PropagandaTargets
    {
        public const int PadDm = 4;   // a flush poster or field is 0.4 m thick on the street side of its face, never into the wall

        static int cachedSeed = int.MinValue, cachedChunks = -1;
        static List<PropTarget> cached;
        static readonly System.WeakReference<District> cachedDistrict = new System.WeakReference<District>(null);   // never keeps an old raid's district alive

        /// The target list of a district built from seed, cached for that very district object (QA-2, 2026-11-18: a different district with
        /// the same seed and chunk count, e.g. another profile, never reuses the list).
        public static List<PropTarget> For(District d, int seed)
        {
            if (cached != null && cachedSeed == seed && cachedChunks == d.Chunks.Count && cachedDistrict.TryGetTarget(out var was) && ReferenceEquals(was, d))
                return new List<PropTarget>(cached);
            var list = Build(d, seed);
            cached = list; cachedSeed = seed; cachedChunks = d.Chunks.Count; cachedDistrict.SetTarget(d);
            return new List<PropTarget>(list);
        }

        /// Tests: true when the next For(d, seed) would come from the cache.
        public static bool Cached(District d, int seed) => cached != null && cachedSeed == seed && cachedChunks == d.Chunks.Count && cachedDistrict.TryGetTarget(out var was) && ReferenceEquals(was, d);

        /// Builds the list (no cache). The look switches HlDressing.Place reads and Billboards' budget fallbacks are set to their defaults
        /// for the call and put back after it, without raising LookProfile.Changed (nothing rebuilds).
        public static List<PropTarget> Build(District d, int seed)
        {
            bool signRule = LookProfile.SignRule, kinds = LookProfile.Kinds; int pasteCap = Billboards.PasteCap; bool poles = Billboards.PolesOn;
            List<Board> boards;
            try
            {
                LookProfile.SignRule = true; LookProfile.Kinds = true; Billboards.PasteCap = Billboards.MaxPasteGroups; Billboards.PolesOn = true;
                var items = HlDressing.Place(d, seed);
                boards = Billboards.Place(d, seed, items);
            }
            finally
            {
                LookProfile.SignRule = signRule; LookProfile.Kinds = kinds; Billboards.PasteCap = pasteCap; Billboards.PolesOn = poles;
            }
            return FromBoards(boards);
        }

        /// Every board of a placed list as a target, in Place order (Place keeps each board's index in that list).
        public static List<PropTarget> FromBoards(List<Board> boards)
        {
            var list = new List<PropTarget>();
            for (int i = 0; i < boards.Count; i++)
            {
                var b = boards[i];
                var t = new PropTarget
                {
                    Lx = Mathf.FloorToInt(b.Lo.x * 10f), Ly = Mathf.FloorToInt(b.Lo.y * 10f), Lz = Mathf.FloorToInt(b.Lo.z * 10f),
                    Hx = Mathf.CeilToInt(b.Hi.x * 10f), Hy = Mathf.CeilToInt(b.Hi.y * 10f), Hz = Mathf.CeilToInt(b.Hi.z * 10f),
                    Kind = (byte)b.Kind, Chunk = b.Chunk, Place = i, By = -1, Cut = CutOf(b.Cut),
                };
                if (b.Kind == BoardKind.PasteUp || b.Kind == BoardKind.Field)
                    t = PropTarget.PadFlush(t, b.Dir, Mathf.RoundToInt(Billboards.Plane(b.Dir, b.Pos) * 10f), PadDm);
                list.Add(t);
            }
            return list;
        }

        /// GDD-D140: a board's BoardRefs cut as its poster index in Collection.PosterIds; 255 (no bit) for a cut outside the collection.
        public static byte CutOf(int boardCut)
        {
            if (boardCut < 0 || boardCut >= BoardRefs.Cuts.Length) return 255;
            int k = Metr0niks.Core.Collection.PosterIndex(BoardRefs.Cuts[boardCut].Id);
            return k < 0 ? (byte)255 : (byte)k;
        }

        /// A 64-bit FNV of a list (tests pin it for seeds 4 and 42).
        public static ulong Hash(List<PropTarget> list)
        {
            ulong h = 1469598103934665603UL;
            void Mix(int v) { unchecked { h ^= (uint)v; h *= 1099511628211UL; } }
            foreach (var t in list) { Mix(t.Lx); Mix(t.Ly); Mix(t.Lz); Mix(t.Hx); Mix(t.Hy); Mix(t.Hz); Mix(t.Kind); Mix(t.Chunk); Mix(t.Place); Mix(t.Cut); }
            return h ^ (ulong)list.Count;
        }
    }
}
