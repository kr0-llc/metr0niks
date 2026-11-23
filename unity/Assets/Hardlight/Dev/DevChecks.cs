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

        Raid seen; int lastWave, progressTick; ulong lastSig, lastPilot; bool jumpOk, pilotActive;
        int holdTick = -1, chooseTick = -1; float lastChooseT;   // R2-3: since when a pilot holds Use at the terminal; since when the Extract timer has not moved

        /// Forgets the snapshot and the switches (a new Play).
        public void Reset() { seen = null; Watch = false; StallSeconds = DefaultStall; jumpOk = false; }

        /// The console's own wave, level or restart: the next wave change is not a skip.
        public void AllowJump() => jumpOk = true;

        /// Runs every oracle. reportShown: the game's report screen is up (a report while the raid still plays is out of order).
        public string Check(Raid r, bool reportShown = false)
        {
            if (r == null) return "ok: no mission";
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
                bool convoyOut = r.Truck != null && (r.Delivered || r.BailTaken);   // Convoy fun round 1 (audit F6): a Convoy leaves by the exit after the delivery or by the Krew pickup, in phase Waves
                if (!convoyOut && (r.Phase == ExtractPhase.Waves || r.Phase == ExtractPhase.Approach)) fails.Add("FAIL sequence: extracted in phase " + r.Phase + ", before the terminal was activated");
                if (r.Truck != null && r.BailTaken && r.Delivered) fails.Add("FAIL sequence: the Convoy bailed out after its delivery");
                if (r.ChargeBossId > 0)
                    foreach (var e in r.Enemies)
                        if (e.Alive && e.Id == r.ChargeBossId) { fails.Add("FAIL sequence: extracted with wave 5's " + e.Kind.ToString().ToLowerInvariant() + " " + e.Id + " alive"); break; }
            }
            if (reportShown && r.State == RaidState.Playing) fails.Add("FAIL sequence: the report is up while the mission still plays");
            // a co-op dev raid (a host op landed) may jump waves on every machine: no skip there
            if (seen == r && !jumpOk && !r.Dev.Used && r.Wave != lastWave && (r.Wave > lastWave + 1 || r.Wave < lastWave))
                fails.Add("FAIL sequence: wave " + lastWave + " to " + r.Wave + " with no console jump");
        }

        // ---- softlock: no progress for StallSeconds in a running raid while a pilot is playing (review #4)
        // Game progress: wave, kills, enemy HP (damage dealt), phase, charge, boss phase, the wave queue, the choose prompt. A softlock is
        // the game failing to move on although a pilot plays: it counts only in Waves, Boss and Charge (the sim's own phases), not with
        // freeze on, and only when a pilot moved (an 8 m cell), fired or held Use since the last progress. A pilot who waits (an idle
        // god mech, the walk to the terminal in Approach, the Extract prompt) is the one holding the raid, so it is never a softlock.

        public const float PilotCell = 8f;

        static ulong Signature(Raid r)
        {
            var h = StateHasher.Start();
            int kills = 0; foreach (var m in r.Mechs) kills += m.Kills;
            int boss = 0; double hp = 0;
            foreach (var e in r.Enemies) { if (!e.Alive) continue; if (e.Kind == EnemyKind.Boss) boss += e.Phase; if (!float.IsNaN(e.Hp) && !float.IsInfinity(e.Hp)) hp += e.Hp; }
            h.U((ulong)(uint)r.Wave); h.U((ulong)(uint)kills); h.U((ulong)r.Phase); h.U((ulong)(uint)(int)Math.Floor(r.Charge * 100f));
            h.U((ulong)(uint)boss); h.U((ulong)(uint)r.Queue.Count); h.U(r.Choosing ? 1UL : 0UL); h.U((ulong)(long)Math.Floor(hp / 10.0));
            if (r.Truck != null)   // Convoy fun round 1 (audit F6): the truck's metres, the stop's progress, the dock, the clamp's armour and the bail hold are progress too
            {
                h.U((ulong)(long)Math.Floor(r.Truck.Arc)); h.U((ulong)(uint)r.NextStop); h.U((ulong)(long)Math.Floor(r.StopT * 2f)); h.U((ulong)(long)Math.Floor(r.DockFill * 100f));
                h.U((ulong)(long)Math.Floor(r.ClampHp / 5f)); h.U(r.ClampOn ? 1UL : 0UL); h.U((ulong)(uint)r.ClamperId); h.U((ulong)(long)Math.Floor(r.BailHoldT * 4f));
                h.U((ulong)(long)Math.Floor(r.ForkFill(0) * 4f)); h.U((ulong)(long)Math.Floor(r.ForkFill(1) * 4f)); h.U((ulong)(uint)r.Branch);
            }
            return h.Value;
        }

        static ulong PilotSignature(Raid r)
        {
            var h = StateHasher.Start();
            foreach (var m in r.Mechs)
            {
                if (m.Dead || float.IsNaN(m.X) || float.IsNaN(m.Z)) continue;
                h.U((ulong)(long)Math.Floor(m.X / PilotCell)); h.U((ulong)(long)Math.Floor(m.Z / PilotCell)); h.U(m.ActivateT > 0 ? 1UL : 0UL);
            }
            return h.Value;
        }

        static bool AnyFiring(Raid r) { foreach (var m in r.Mechs) if (!m.Dead && m.Firing) return true; return false; }

        /// The phases in which the sim itself must move the raid on (Approach and the Extract prompt have their own rules in Stall).
        static bool GameDriven(Raid r) => !r.Choosing && (r.Phase == ExtractPhase.Waves || r.Phase == ExtractPhase.Boss || r.Phase == ExtractPhase.Charge);

        /// R2-2: in Boss and Charge the raid waits on the pilots when the charge is full and holds for the boss's death (ChargedHold), or when the
        /// charge would fill but no living mech stands in the zone.
        static bool PilotsHold(Raid r) => r.ChargedHold || (r.Charging && r.InsideCount() == 0);

        static bool AnyHolding(Raid r) { foreach (var m in r.Mechs) if (!m.Dead && m.ActivateT > 0) return true; return false; }

        void Stall(Raid r, List<string> fails)
        {
            if (seen != r || r.State != RaidState.Playing) return;
            // R2-3: the Extract prompt's timer must run down, and a held terminal must start wave 5 (the hold is ActivateHold, a second or two)
            if (r.Choosing)
            {
                if (chooseTick >= 0 && r.ChooseT == lastChooseT && (r.Tick - chooseTick) * FixedClock.Dt >= StallSeconds)
                    fails.Add("FAIL softlock: the Extract prompt's timer stopped at " + F(r.ChooseT) + " s for " + F((r.Tick - chooseTick) * FixedClock.Dt) + " s");
                return;
            }
            if (r.Phase == ExtractPhase.Approach)
            {
                if (holdTick >= 0 && AnyHolding(r) && (r.Tick - holdTick) * FixedClock.Dt >= StallSeconds)
                    fails.Add("FAIL softlock: a pilot has held Use at the terminal for " + F((r.Tick - holdTick) * FixedClock.Dt) + " s and wave 5 never started");
                return;
            }
            ulong sig = Signature(r);
            if (sig != lastSig) return;                               // Observe moves the progress mark
            bool active = pilotActive || PilotSignature(r) != lastPilot || AnyFiring(r);
            if (!active || !GameDriven(r) || r.Dev.Freeze || PilotsHold(r)) return;
            float idle = (r.Tick - progressTick) * FixedClock.Dt;
            if (idle >= StallSeconds) fails.Add("FAIL softlock: a pilot plays but no wave, kill, damage, charge or phase progress for " + F(idle) + " s (wave " + r.Wave + ", phase " + r.Phase + ")");
        }

        /// <summary>`log state`'s Convoy fields (Convoy fun round 1, audit F6): the clock, overtime, the fuse and budget, the clamp and clamper, the bail and the fork.
        /// Empty for any other mission. Starts with a comma, for StateJson.</summary>
        public static string RaceJson(Raid r)
        {
            if (r == null || r.Truck == null) return "";
            var sb = new System.Text.StringBuilder(",\"race\":{");
            sb.Append("\"on\":").Append(r.RaceOn ? "true" : "false").Append(",\"clock\":").Append(F(r.RaceT)).Append(",\"overtime\":").Append(r.Overtime ? "true" : "false")
              .Append(",\"fuse\":").Append(F(r.OtFuse)).Append(",\"budget\":").Append(F(r.OtBudget))
              .Append(",\"truck\":{\"arc\":").Append(F(r.Truck.Arc)).Append(",\"armor\":").Append(F(r.Truck.Armor)).Append(",\"max\":").Append(F(r.Truck.MaxArmor)).Append(",\"rolling\":").Append(r.Truck.Rolling ? "true" : "false").Append(",\"why\":").Append(r.Truck.Why).Append('}')
              .Append(",\"stop\":").Append(r.CurStop).Append(",\"next\":").Append(r.NextStop).Append(",\"stopT\":").Append(F(r.StopT)).Append(",\"dock\":").Append(F(r.DockFill))
              .Append(",\"clamp\":{\"on\":").Append(r.ClampOn ? "true" : "false").Append(",\"hp\":").Append(F(r.ClampHp)).Append(",\"clamper\":").Append(r.ClamperId).Append(",\"bolt\":").Append(F(r.ClampBoltT)).Append('}')
              .Append(",\"bail\":{\"lit\":").Append(r.BailLit ? "true" : "false").Append(",\"t\":").Append(F(r.BailT)).Append(",\"hold\":").Append(F(r.BailHoldT)).Append(",\"taken\":").Append(r.BailTaken ? "true" : "false").Append('}')
              .Append(",\"fork\":{\"branch\":").Append(r.Branch).Append(",\"a\":").Append(F(r.ForkFill(0))).Append(",\"b\":").Append(F(r.ForkFill(1))).Append(",\"split\":").Append(r.ForkSplit ? "true" : "false").Append(",\"splitT\":").Append(F(r.ForkSplitT)).Append('}')
              .Append(",\"away\":[");
            bool first = true;
            for (int i = 1; i < r.Mechs.Count; i++) if (r.IsAway(i)) { if (!first) sb.Append(','); sb.Append(i); first = false; }
            sb.Append("],\"delivered\":").Append(r.Delivered ? "true" : "false").Append('}');
            return sb.ToString();
        }

        void Observe(Raid r)
        {
            ulong sig = Signature(r), pilot = PilotSignature(r);
            bool fresh = seen != r;
            if (fresh) { seen = r; lastSig = sig; lastPilot = pilot; pilotActive = false; progressTick = r.Tick; lastWave = r.Wave; jumpOk = false; holdTick = -1; chooseTick = -1; }
            else
            {
                if (sig != lastSig) { lastSig = sig; progressTick = r.Tick; pilotActive = false; }
                else if (pilot != lastPilot || AnyFiring(r)) pilotActive = true;
                lastPilot = pilot;
                if (r.Wave != lastWave) { lastWave = r.Wave; jumpOk = false; }
            }
            if (r.Phase == ExtractPhase.Approach && AnyHolding(r)) { if (holdTick < 0) holdTick = r.Tick; } else holdTick = -1;
            if (!r.Choosing) chooseTick = -1;
            else if (chooseTick < 0 || r.ChooseT != lastChooseT) { chooseTick = r.Tick; lastChooseT = r.ChooseT; }
        }
    }
}
