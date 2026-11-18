using System;
using System.Collections.Generic;
using System.Globalization;
using Hardlight.Sim;
using Metr0niks.Core;

namespace Hardlight.Dev
{
    // The break-it oracles `check` runs over a raid's public state (QA plan 2026-11-18; the oracles are in hardlight.md "Dev tools").
    // Read only and deterministic: it never writes the raid, and the same raid state and the same call history give the same answer.
    // The checker keeps only its own snapshot (the last progress it saw, the last wave), so a stall or a skipped wave can be told
    // between two calls. One line per failure: "FAIL <oracle>: what", or "ok". This one covers nan, softlock and sequence; crash
    // (an exception in the log), exploit and desync (two machines' `log state` hashes) are read from logs by the QA agent.
    public sealed class DevChecks
    {
        public const float DefaultStall = 60f;
        /// Living enemies at most before `nan` calls it a cap breach (the console spawns 40 a command; mobperf-200 is the heaviest preset).
        public int AliveCap = 250;
        /// Seconds of no wave, kill, charge or phase progress in a running raid before `softlock`.
        public float StallSeconds = DefaultStall;
        /// `check watch on`: DevWatch runs Check once a raid second.
        public bool Watch;
        public const float FloorSlack = 2f, SkySlack = 100f;   // under the floor below -2 m; above the district top + 100 m (a drop-in starts 45 m up)

        Raid seen; int lastWave, progressTick; ulong lastSig; bool jumpOk;

        /// Forgets the snapshot and the switches (a new Play).
        public void Reset() { seen = null; Watch = false; StallSeconds = DefaultStall; jumpOk = false; }

        /// The console's own wave, level or restart: the next wave change is not a skip.
        public void AllowJump() => jumpOk = true;

        /// Runs every oracle. reportShown: the game's report screen is up (a report while the raid still plays is out of order).
        public string Check(Raid r, bool reportShown = false)
        {
            if (r == null) return "ok: no raid";
            var fails = new List<string>();
            Nan(r, fails);
            Sequence(r, reportShown, fails);
            Stall(r, fails);
            Observe(r);
            return fails.Count == 0 ? "ok" : string.Join("\n", fails);
        }

        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        static string F(float v) => v.ToString("0.##", Inv);
        static bool Bad(float v) => float.IsNaN(v) || float.IsInfinity(v);

        // ---- nan: numbers that are not numbers, bodies out of the box, meters out of range, too many enemies

        void Nan(Raid r, List<string> fails)
        {
            var g = r.District.Grid;
            foreach (var m in r.Mechs)
            {
                string who = "mech " + m.Idx;
                if (Bad(m.X) || Bad(m.Y) || Bad(m.Z) || Bad(m.Vx) || Bad(m.Vy) || Bad(m.Vz)) fails.Add("FAIL nan: " + who + " position or speed is not a number");
                else if (m.X < 0 || m.X > g.W || m.Z < 0 || m.Z > g.D) fails.Add("FAIL nan: " + who + " outside the district box at " + F(m.X) + ", " + F(m.Z));
                else if (m.Y < -FloorSlack) fails.Add("FAIL nan: " + who + " under the floor at y " + F(m.Y));
                else if (m.Y > g.H + SkySlack) fails.Add("FAIL nan: " + who + " above the district at y " + F(m.Y));
                if (Bad(m.Armor) || Bad(m.MaxArmor) || m.Armor < 0 || m.Armor > m.MaxArmor + 0.01f) fails.Add("FAIL nan: " + who + " armour " + F(m.Armor) + " / " + F(m.MaxArmor));
                if (Bad(m.Heat) || m.Heat < 0 || m.Heat > 100f) fails.Add("FAIL nan: " + who + " heat " + F(m.Heat));
                if (Bad(m.Bw.Value) || m.Bw.Value < 0 || m.Bw.Value > HlTune.BandwidthMax) fails.Add("FAIL nan: " + who + " Bandwidth " + F(m.Bw.Value));
                if (m.Scrap < 0) fails.Add("FAIL nan: " + who + " scrap " + m.Scrap);
            }
            int alive = 0;
            foreach (var e in r.Enemies)
            {
                if (!e.Alive) continue;
                alive++;
                string who = e.Kind.ToString().ToLowerInvariant() + " " + e.Id;
                if (Bad(e.X) || Bad(e.Y) || Bad(e.Z) || Bad(e.Vx) || Bad(e.Vy) || Bad(e.Vz) || Bad(e.Hp)) fails.Add("FAIL nan: " + who + " position, speed or HP is not a number");
                else if (e.X < 0 || e.X > g.W || e.Z < 0 || e.Z > g.D) fails.Add("FAIL nan: " + who + " outside the district box at " + F(e.X) + ", " + F(e.Z));
                else if (e.Y < -FloorSlack) fails.Add("FAIL nan: " + who + " under the floor at y " + F(e.Y));
                else if (e.Y > g.H + SkySlack) fails.Add("FAIL nan: " + who + " above the district at y " + F(e.Y));
            }
            if (alive > AliveCap) fails.Add("FAIL nan: " + alive + " enemies alive, over the cap of " + AliveCap);
        }

        // ---- sequence: a state out of order

        void Sequence(Raid r, bool reportShown, List<string> fails)
        {
            if (r.State == RaidState.Extracted)
            {
                if (r.Phase == ExtractPhase.Waves || r.Phase == ExtractPhase.Approach) fails.Add("FAIL sequence: extracted in phase " + r.Phase + ", before the terminal was activated");
                if (r.ChargeBossId > 0)
                    foreach (var e in r.Enemies)
                        if (e.Alive && e.Id == r.ChargeBossId) { fails.Add("FAIL sequence: extracted with wave 5's " + e.Kind.ToString().ToLowerInvariant() + " " + e.Id + " alive"); break; }
            }
            if (reportShown && r.State == RaidState.Playing) fails.Add("FAIL sequence: the report is up while the raid still plays");
            // a co-op dev raid (a host op landed) may jump waves on every machine: no skip there
            if (seen == r && !jumpOk && !r.Dev.Used && r.Wave != lastWave && (r.Wave > lastWave + 1 || r.Wave < lastWave))
                fails.Add("FAIL sequence: wave " + lastWave + " to " + r.Wave + " with no console jump");
        }

        // ---- softlock: no progress for StallSeconds in a running raid

        static ulong Signature(Raid r)
        {
            var h = StateHasher.Start();
            int kills = 0; foreach (var m in r.Mechs) kills += m.Kills;
            int boss = 0; foreach (var e in r.Enemies) if (e.Alive && e.Kind == EnemyKind.Boss) boss += e.Phase;
            h.U((ulong)(uint)r.Wave); h.U((ulong)(uint)kills); h.U((ulong)r.Phase); h.U((ulong)(uint)(int)Math.Floor(r.Charge * 100f));
            h.U((ulong)(uint)boss); h.U((ulong)(uint)r.Queue.Count); h.U(r.Choosing ? 1UL : 0UL);
            return h.Value;
        }

        void Stall(Raid r, List<string> fails)
        {
            if (seen != r || r.State != RaidState.Playing) return;
            ulong sig = Signature(r);
            if (sig != lastSig) return;                               // Observe moves the progress mark
            float idle = (r.Tick - progressTick) * FixedClock.Dt;
            if (idle >= StallSeconds) fails.Add("FAIL softlock: no wave, kill, charge or phase progress for " + F(idle) + " s (wave " + r.Wave + ", phase " + r.Phase + (r.Dev.Freeze ? ", freeze on" : "") + ")");
        }

        void Observe(Raid r)
        {
            ulong sig = Signature(r);
            if (seen != r) { seen = r; lastSig = sig; progressTick = r.Tick; lastWave = r.Wave; jumpOk = false; return; }
            if (sig != lastSig) { lastSig = sig; progressTick = r.Tick; }
            if (r.Wave != lastWave) { lastWave = r.Wave; jumpOk = false; }
        }
    }
}
