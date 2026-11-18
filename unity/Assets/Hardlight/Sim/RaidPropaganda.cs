using System;
using System.Collections.Generic;
using Metr0niks.Core;

namespace Hardlight.Sim
{
    // One State propaganda board as a target (GDD-D135, Proposed; BOARD.md "Dao pays for propaganda", items 1 to 3). The view builds the
    // list from the board placement (Runtime/Dressing/PropagandaTargets) and hands it to the raid once before the first tick; the sim
    // only reads integer boxes, so both co-op machines tear the same boards on the same tick. Named PropTarget, not the plan's Prop:
    // Hardlight.Gen already has a Prop (the edge-band breakables).
    public struct PropTarget
    {
        public int Lx, Ly, Lz, Hx, Hy, Hz;   // the board's box in integer decimetres (world metres x 10)
        public byte Kind;                    // the view's BoardKind (PasteUp 0, Field 1, Wall 2, Rooftop 3, Pole 4, PlazaScreen 5)
        public byte Cut;                     // GDD-D139: the poster cut it shows, its index in Collection.PosterIds (bit of Records.Posters)
        public int Chunk;                    // the District chunk it hangs on: it falls when that chunk breaks
        public int Place;                    // its index in Billboards.Place's list (the juicer's down set)
        public bool Down;                    // torn down this raid
        public int By;                       // the pilot credited (-1 nobody: an enemy's collapse, a dead pilot)

        public float CX => (Lx + Hx) * 0.05f;
        public float CY => (Ly + Hy) * 0.05f;
        public float CZ => (Lz + Hz) * 0.05f;

        /// A flush poster or field (exploit-hunter EX-7): its box becomes padDm decimetres thick on the street side of the wall plane
        /// (planeDm, decimetres) and never reaches into the wall, so a shot that stops on the wall face still crosses it while a ray
        /// grazing along the wall further out than the pad tears nothing. dir is the face's outward direction (0 +x, 1 -x, 2 +z, 3 -z).
        public static PropTarget PadFlush(PropTarget t, int dir, int planeDm, int padDm)
        {
            switch (dir)
            {
                case 0: t.Lx = planeDm; t.Hx = Math.Max(t.Hx, planeDm + padDm); break;
                case 1: t.Hx = planeDm; t.Lx = Math.Min(t.Lx, planeDm - padDm); break;
                case 2: t.Lz = planeDm; t.Hz = Math.Max(t.Hz, planeDm + padDm); break;
                default: t.Hz = planeDm; t.Lz = Math.Min(t.Lz, planeDm - padDm); break;
            }
            return t;
        }
    }

    // Dao pays for propaganda (GDD-D135 default): one hit from any weapon ray or heavy tears a State board down, and a board falls with
    // its chunk (credited to the chunk's LastBy). The tearing pilot gets HlTune.PropPay scrap into the raid wallet, up to HlTune.PropCap
    // a raid; the tally (WaveStats.Propaganda) counts every board, past the cap too. DetMath-safe: multiplies, divides and compares only.
    public sealed partial class Raid
    {
        PropTarget[] props = Array.Empty<PropTarget>();
        int[] propPaid = Array.Empty<int>();
        int[] propCuts = Array.Empty<int>();
        ulong propFnv;

        /// The raid's targets (empty for every raid built without a list: goldens, replays, sim tests).
        public IReadOnlyList<PropTarget> Propaganda => props;
        /// Scrap Dao has paid pilot p this raid (at most HlTune.PropCap).
        public int PropagandaPaid(int p) => p >= 0 && p < propPaid.Length ? propPaid[p] : 0;
        /// GDD-D139: the poster cuts pilot p tore this raid (Collection bits). Not hashed: it only reads Down, By and Cut, which the hash
        /// already holds, and nothing in the sim reads it back. Campaign.BankExtract pays the new ones and adds them to the collection.
        public int PropagandaCuts(int p) => p >= 0 && p < propCuts.Length ? propCuts[p] : 0;

        /// Hands the raid its target list, once, before the first tick (HlRunner, solo and co-op paths). Every target starts up.
        public void SetPropaganda(IReadOnlyList<PropTarget> list)
        {
            if (Tick != 0) throw new InvalidOperationException("SetPropaganda after the first tick");
            int n = list != null ? list.Count : 0;
            props = new PropTarget[n]; propPaid = new int[Mechs.Count]; propCuts = new int[Mechs.Count];
            ulong h = 1469598103934665603UL;
            void Mix(int v) { unchecked { h ^= (uint)v; h *= 1099511628211UL; } }
            for (int i = 0; i < n; i++)
            {
                var t = list[i]; t.Down = false; t.By = -1; props[i] = t;
                Mix(t.Lx); Mix(t.Ly); Mix(t.Lz); Mix(t.Hx); Mix(t.Hy); Mix(t.Hz); Mix(t.Kind); Mix(t.Chunk); Mix(t.Place); Mix(t.Cut);
            }
            propFnv = h ^ (ulong)n;
        }

        /// The slab test: does the segment from o along the unit u, len metres long, cross the box (decimetres)?
        public static bool PropSlab(float ox, float oy, float oz, float ux, float uy, float uz, float len, in PropTarget b)
        {
            float t0 = 0f, t1 = len;
            return Slab(ox, ux, b.Lx * 0.1f, b.Hx * 0.1f, ref t0, ref t1) && Slab(oy, uy, b.Ly * 0.1f, b.Hy * 0.1f, ref t0, ref t1)
                && Slab(oz, uz, b.Lz * 0.1f, b.Hz * 0.1f, ref t0, ref t1);
        }

        static bool Slab(float o, float u, float lo, float hi, ref float t0, ref float t1)
        {
            if (u == 0f) return o >= lo && o <= hi;
            float a = (lo - o) / u, b = (hi - o) / u;
            if (a > b) { float s = a; a = b; b = s; }
            if (a > t0) t0 = a;
            if (b < t1) t1 = b;
            return t0 <= t1;
        }

        // A weapon ray resolved (its best, the length it really travelled): every standing board it crosses is torn, credited to by.
        internal void propRay(int by, float ox, float oy, float oz, float ux, float uy, float uz, float len)
        {
            for (int i = 0; i < props.Length; i++)
            {
                if (props[i].Down || !propStands(props[i].Chunk)) continue;
                if (PropSlab(ox, oy, oz, ux, uy, uz, len, props[i])) propTear(i, by);
            }
        }

        // A chunk broke: its boards fall with it, credited to by (the chunk's LastBy; -1 when an enemy broke it: no credit, no pay).
        internal void propChunk(int chunkId, int by)
        {
            for (int i = 0; i < props.Length; i++) if (!props[i].Down && props[i].Chunk == chunkId) propTear(i, by);
        }

        // A board on a falling or gone chunk is out of reach (its box no longer stands where the board is drawn).
        bool propStands(int chunkId)
        {
            if (chunkId <= 0 || chunkId >= District.Chunks.Count) return true;
            var s = District.Chunks[chunkId].State;
            return s == ChunkState.Standing || s == ChunkState.Creaking;
        }

        void propTear(int i, int by)
        {
            bool credit = by >= 0 && by < Mechs.Count && !Mechs[by].Dead;
            if (!credit) by = -1;
            props[i].Down = true; props[i].By = by;
            int pay = 0;
            if (credit)
            {
                var st = Stats.At(by, Wave); st.Propaganda++;
                if (props[i].Cut < Collection.PosterCuts) propCuts[by] |= 1 << props[i].Cut;   // GDD-D139: the tearer's own cut
                pay = Math.Max(0, Math.Min(HlTune.PropPay, HlTune.PropCap - propPaid[by]));
                if (pay > 0) { Mechs[by].Scrap += pay; propPaid[by] += pay; st.ScrapPropaganda += pay; }
            }
            var t = props[i];
            Emit(HlEv.PropagandaDown, i, by, t.CX, t.CY, t.CZ, pay);
        }

        // Only when the raid has a list: every raid built without one hashes as it did before (goldens, InputLog replays).
        void HashPropaganda(ref StateHasher h)
        {
            if (props.Length == 0) return;
            h.U(0xB0A2DUL); h.U(propFnv);
            for (int i = 0; i < props.Length; i++) if (props[i].Down) { h.U((ulong)i); h.U((ulong)(props[i].By + 1)); }
            foreach (int p in propPaid) h.U((ulong)p);
        }

        // ---- GDD-D140: the bestiary. Every monster that spawns in the raid is seen by the team; CampaignExtensions.Advance and OpFlow
        // hand SeenMask to each pilot who banks the raid. Not hashed and never read by the sim (a record, not a rule input).
        int seenKinds;
        readonly List<Enemy> seenBosses = new List<Enemy>();   // a boss's BossKind is set after dropIn emits (RaidWarden): read it when asked

        /// The monsters seen this raid, as Collection bits (Drone .. Warden).
        public int SeenMask
        {
            get
            {
                int m = seenKinds;
                foreach (var b in seenBosses) m |= 1 << (b.Boss == BossKind.Warden ? Collection.Warden : Collection.Juggernaut);
                return m;
            }
        }

        // Called where an enemy is made (dropIn, after its EnemySpawn). A Warden leg or rider platform (Part) is not a monster.
        void seen(Enemy e)
        {
            switch (e.Kind)
            {
                case EnemyKind.Drone: seenKinds |= 1 << Collection.Drone; break;
                case EnemyKind.Walker: seenKinds |= 1 << Collection.Walker; break;
                case EnemyKind.Sniper: seenKinds |= 1 << Collection.Sniper; break;
                case EnemyKind.Tick: seenKinds |= 1 << Collection.Tick; break;
                case EnemyKind.Bulwark: seenKinds |= 1 << Collection.Bulwark; break;
                case EnemyKind.Boss: if (!seenBosses.Contains(e)) seenBosses.Add(e); break;
            }
        }
    }
}
