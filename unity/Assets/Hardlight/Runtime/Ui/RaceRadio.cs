using System;
using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Runtime.Mission;
using Hardlight.Sim;
using UnityEngine;

namespace Hardlight.Runtime.Ui
{
    // The Krew's race radio (GDD-D169 (6), Convoy fun rounds 1 and 1b): the IMPOUND race said, not only shown. Its own beats, said-mask and lines file
    // (Resources/Text/krew-race-comms.json), shown through the Krew comms card's one outside entry point (CommsCard.Say), so CommsBeat's byte enum
    // and 32-bit said-mask stay as they are. The queue: one line every RaceQueue.Gap s at most and only on a card that has been clear for
    // RaceQueue.Quiet s, Dao's lines first, any other line waiting more than RaceQueue.MaxWait s dropped.
    // kr0 2026-11-30 (Review Desk, convoy radio: "they are so short they don't really read well. make sure they are clear. reduce number. we
    // don't want to spam either."): five race slots speak, one full-sentence line each (no variant pool): ClockStart, Left30, ClampBolted,
    // StopClear and Impounded; Delivered is CommsBeat.ConvoyDelivered's line (Comms.cs). Every other beat stays in the enum (its byte and
    // said-mask bit never move) but has no words, so it never reaches the card (RaceLines.Speaks).
    // View only: it reads sim events and polls the raid, and never writes a rule (TDD-D16).
    public enum RaceBeat : byte
    {
        None,
        ClockStart, Left30, Overtime, ClampBolted, ClampOff, StopClear,   // Dz33: the clock and the clamp
        DockGateWest, DockGateEast, CraneDeck, QuayApproach,              // Dz33, round 1b: the dock's gates, the crane deck, the quay approach
        Depot, Armour25, Dock, LastLoad,                                    // Dao: the job and the pay (GDD-D182: the bail lines are gone)
        HazardNear, HazardPour, HazardCrush, DoorAhead, DoorSealed,       // Dz33, round 2 (GDD-D195): the first armed hazard in reach, a pour, a drop's kills, the first door, a sealed door
        RunnerSeen,                                                       // Dz33, round 2 (GDD-D195 (9)): the first truck runner of a raid
        HazardSwing,                                                      // Dz33: a crane sweep fired (its own words; the pour's "Hot floor" read wrong for a swinging arm, playtest U4)
        Impounded,                                                        // Dao (kr0 2026-11-30): the clock ran out and the State took the truck (HlEv.Impounded; the raid is lost the same tick)
    }

    public static class RaceLines
    {
        // The lore-writer's revision (content/text/_proposed/2026-11-23-convoy-radio.yaml, 2026-11-30, status proposed until kr0 accepts it):
        // one clear sentence per kept slot, saying what happened and what to do. Apostrophes are fine (the HUD letter font has them).
        /// <summary>The beat a fired hazard's kind calls: a pour's floor, a sweep's arm (a drop waits for its kills: HazardCrush on its end; burst and live have no record).
        /// Those beats are silent since 2026-11-30 (no words); the mapping stays for the picker.</summary>
        public static RaceBeat FireBeat(HazardKind k) => k == HazardKind.Sweep ? RaceBeat.HazardSwing : k == HazardKind.Drop ? RaceBeat.HazardCrush : RaceBeat.HazardPour;

        /// The five race beats that speak (kr0 2026-11-30: "reduce number"). Overtime, ClampOff, Armour25, Dock, LastLoad, the dock's gate, deck and
        /// quay calls, the depot line, the hazard, door and runner calls are cut: the HUD's own clock, clamp bar, tells and markers carry them.
        public static readonly RaceBeat[] Speaking = { RaceBeat.ClockStart, RaceBeat.Left30, RaceBeat.ClampBolted, RaceBeat.StopClear, RaceBeat.Impounded };
        public static bool Speaks(RaceBeat b) => Array.IndexOf(Speaking, b) >= 0;

        public static string[] For(RaceBeat b)
        {
            switch (b)
            {
                case RaceBeat.ClockStart: return new[] { "The impound clock is running: three minutes to get the truck to the dock." };   // MissionTune.RaceStart is 180 s (test-pinned)
                case RaceBeat.Left30: return new[] { "Thirty seconds left. Clear a stop to add time, or the State takes the truck." };
                case RaceBeat.ClampBolted: return new[] { "A State clamp is bolted to the truck. Shoot the clamp off to free it." };
                case RaceBeat.StopClear: return new[] { "Stop cleared and time added to the clock. Get the truck moving to the next one." };
                case RaceBeat.Impounded: return new[] { "The clock ran out and the State impounded the truck. The cores are gone, so head home." };
                default: return null;
            }
        }

        /// A beat that goes up the moment the card can take it, past the queue's Gap: the impound ends the raid the same tick.
        public static bool Urgent(RaceBeat b) => b == RaceBeat.Impounded;

        public static KrewSpeaker Speaker(RaceBeat b) => (b >= RaceBeat.Depot && b <= RaceBeat.LastLoad) || b == RaceBeat.Impounded ? KrewSpeaker.Dao : b == RaceBeat.None ? KrewSpeaker.None : KrewSpeaker.Dz33;

        /// Beats that can come again in a raid (each clamp, each stop, each surge), with a cooldown; the rest are once a raid.
        public static float Cooldown(RaceBeat b)
        {
            switch (b)
            {
                case RaceBeat.ClampBolted: case RaceBeat.ClampOff: return 25f;
                case RaceBeat.StopClear: return 60f;
                case RaceBeat.DockGateWest: case RaceBeat.DockGateEast: return 12f;
                case RaceBeat.HazardPour: case RaceBeat.HazardCrush: case RaceBeat.HazardSwing: return 20f;
                case RaceBeat.DoorSealed: return 30f;
                default: return -1f;
            }
        }
    }

    // The words: Resources/Text/krew-race-comms.json ({"proposed":true,"lines":[{"event":"ClockStart","speaker":"dz33","variants":[...]}]}) over the
    // fallback. A variant is picked from the raid seed and the beat's name (FNV-1a), so a replay and the co-op partner read the same line.
    public sealed class RaceWords
    {
        public const string ResourcePath = "Text/krew-race-comms";
        [Serializable] sealed class FileJson { public bool proposed = false; public LineJson[] lines = null; }
        [Serializable] sealed class LineJson { public string @event = null; public string speaker = null; public string[] variants = null; }

        readonly string[][] words = new string[Enum.GetValues(typeof(RaceBeat)).Length][];
        readonly KrewSpeaker[] who = new KrewSpeaker[Enum.GetValues(typeof(RaceBeat)).Length];
        public bool Proposed { get; private set; }
        public bool FromFile { get; private set; }
        public readonly List<string> Unknown = new List<string>();

        public static RaceWords Fallback()
        {
            var w = new RaceWords();
            foreach (RaceBeat b in Enum.GetValues(typeof(RaceBeat))) { w.words[(int)b] = RaceLines.For(b); w.who[(int)b] = RaceLines.Speaker(b); }
            return w;
        }

        public static RaceWords Parse(string json)
        {
            var w = Fallback();
            if (string.IsNullOrWhiteSpace(json)) return w;
            FileJson f; try { f = JsonUtility.FromJson<FileJson>(json); } catch (ArgumentException) { return w; }
            if (f == null || f.lines == null) return w;
            w.Proposed = f.proposed;
            foreach (var l in f.lines)
            {
                if (l == null) continue;
                if (!Enum.TryParse(l.@event ?? "", false, out RaceBeat b) || b == RaceBeat.None || !Enum.IsDefined(typeof(RaceBeat), b)) { if (!string.IsNullOrEmpty(l.@event)) w.Unknown.Add(l.@event); continue; }
                if (!RaceLines.Speaks(b)) continue;   // a cut slot stays silent even if an old file still names it
                var vs = new List<string>(); if (l.variants != null) foreach (var v in l.variants) if (!string.IsNullOrWhiteSpace(v)) { vs.Add(v.Trim()); break; }   // one line per slot (kr0 2026-11-30)
                if (vs.Count == 0) continue;
                w.words[(int)b] = vs.ToArray(); var sp = Krew.Parse(l.speaker); w.who[(int)b] = sp != KrewSpeaker.None ? sp : RaceLines.Speaker(b);
                w.FromFile = true;
            }
            return w;
        }

        static RaceWords loaded;
        public static RaceWords Load() { if (loaded != null) return loaded; var t = Resources.Load<TextAsset>(ResourcePath); return loaded = Parse(t != null ? t.text : null); }

        public bool Has(RaceBeat b) => b != RaceBeat.None && words[(int)b] != null && words[(int)b].Length > 0;
        public KrewSpeaker Speaker(RaceBeat b) => Has(b) ? who[(int)b] : KrewSpeaker.None;
        public int Count(RaceBeat b) => Has(b) ? words[(int)b].Length : 0;
        public string Variant(RaceBeat b, int i) => Has(b) ? words[(int)b][i] : null;
        public string Line(RaceBeat b, int seed) => Has(b) ? words[(int)b][Pick(seed, b, words[(int)b].Length)] : null;

        public static int Pick(int seed, RaceBeat b, int count)
        {
            if (count <= 1) return 0;
            unchecked
            {
                uint h = 2166136261u;
                for (int i = 0; i < 4; i++) { h ^= (byte)(seed >> (8 * i)); h *= 16777619u; }
                var name = b.ToString(); for (int i = 0; i < name.Length; i++) { h ^= name[i]; h *= 16777619u; }
                return (int)(h % (uint)count);
            }
        }
    }

    // D169's queue: at most one line every Gap seconds; Dao's waiting lines go before anyone else's; a line from anyone else that has waited
    // MaxWait seconds is dropped (the moment has passed). An urgent line (RaceLines.Urgent) skips the Gap. Fixed capacity, no allocation per frame.
    // kr0 2026-11-30 ("we don't want to spam"): Gap 6 s (was 3) and the card must have been clear for Quiet s, so two cards never stack; MaxWait
    // 8 s (was 4) so a clamp call that lands during another line still gets said once the card clears.
    public sealed class RaceQueue
    {
        public const float Gap = 6f, MaxWait = 8f, Quiet = 1.5f; public const int Capacity = 8;
        readonly RaceBeat[] beat = new RaceBeat[Capacity]; readonly float[] age = new float[Capacity]; int n;
        float since = Gap;
        public int Count => n;
        public RaceBeat Peek(int i) => i < n ? beat[i] : RaceBeat.None;
        public bool HasUrgent { get { for (int i = 0; i < n; i++) if (RaceLines.Urgent(beat[i])) return true; return false; } }

        public void Push(RaceBeat b)
        {
            if (b == RaceBeat.None) return;
            for (int i = 0; i < n; i++) if (beat[i] == b) return;   // one of each waiting
            if (n == Capacity) RemoveAt(0);
            beat[n] = b; age[n] = 0f; n++;
        }

        /// One frame: ages and drops, then hands out the next line when the gap has passed and the card is free (None otherwise).
        public RaceBeat Step(float dt, bool cardFree)
        {
            since += dt;
            for (int i = n - 1; i >= 0; i--) { age[i] += dt; if (RaceLines.Speaker(beat[i]) != KrewSpeaker.Dao && age[i] > MaxWait) RemoveAt(i); }
            if (n == 0 || !cardFree) return RaceBeat.None;
            int urgent = -1; for (int i = 0; i < n; i++) if (RaceLines.Urgent(beat[i])) { urgent = i; break; }
            if (urgent < 0 && since < Gap) return RaceBeat.None;
            int pick = urgent >= 0 ? urgent : 0; if (urgent < 0) for (int i = 0; i < n; i++) if (RaceLines.Speaker(beat[i]) == KrewSpeaker.Dao) { pick = i; break; }
            var b = beat[pick]; RemoveAt(pick); since = 0f;
            return b;
        }

        void RemoveAt(int i) { for (int k = i; k + 1 < n; k++) { beat[k] = beat[k + 1]; age[k] = age[k + 1]; } n--; }
        public void Clear() { n = 0; since = Gap; }
    }

    // Which race beat an event or a moment is. Once-a-raid beats keep a said-mask; repeating beats (RaceLines.Cooldown) keep their last time.
    public sealed class RacePicker
    {
        int said; readonly float[] last = new float[32]; float clock; int dropOpen = int.MinValue, dropKills;
        float prevRace = -1f, prevArc = -1f;
        public bool Said(RaceBeat b) => (said & (1 << (int)b)) != 0;

        public void Clear() { said = 0; for (int i = 0; i < last.Length; i++) last[i] = -999f; clock = 0f; prevRace = -1f; prevArc = -1f; dropOpen = int.MinValue; dropKills = 0; }
        public RacePicker() { Clear(); }

        public RaceBeat Note(in HlEvent e, Raid r)
        {
            switch (e.Type)
            {
                case HlEv.Overtime: return e.A == 1 ? Once(RaceBeat.Overtime) : RaceBeat.None;
                case HlEv.ClampOn: return Again(RaceBeat.ClampBolted);
                case HlEv.ClampOff: return e.B == 0 ? Again(RaceBeat.ClampOff) : RaceBeat.None;
                case HlEv.RaceAdd: return e.B == 0 && e.A > 0 ? Again(RaceBeat.StopClear) : RaceBeat.None;
                case HlEv.LastLoad: return Once(RaceBeat.LastLoad);
                case HlEv.Impounded: return Once(RaceBeat.Impounded);
                case HlEv.StopStart: return e.B == (int)StopKind.Dock ? Once(RaceBeat.Dock) : RaceBeat.None;
                // round 2 (GDD-D195): a pour fires; a drop that killed (its kills come between its fire and its end, in the same tick); a door sealed; the first door
                case HlEv.HazardFire: if (e.B == (int)HazardKind.Drop) { dropOpen = e.A; dropKills = 0; return RaceBeat.None; } return Again(RaceLines.FireBeat((HazardKind)e.B));
                case HlEv.EnemyKilled: if (dropOpen != int.MinValue) dropKills++; return RaceBeat.None;
                case HlEv.HazardEnd: { bool crush = e.A == dropOpen && dropKills > 0; if (e.A == dropOpen) dropOpen = int.MinValue; return crush ? Again(RaceBeat.HazardCrush) : RaceBeat.None; }
                case HlEv.DoorShut: return Again(RaceBeat.DoorSealed);
                case HlEv.DoorOpen: return Once(RaceBeat.DoorAhead);
                case HlEv.EnemySpawn:
                    if (r == null || r.Truck == null || !r.LastLoadOn || r.Delivered) return RaceBeat.None;
                    { int g = ConvoyRaceText.GateOf(e.X); return g == 0 ? Again(RaceBeat.DockGateWest) : g == 1 ? Again(RaceBeat.DockGateEast) : RaceBeat.None; }   // GDD-D183: the surge's gate by its landing x
                default: return RaceBeat.None;
            }
        }

        /// The raid's polled moments, at most one a frame: the depot, the clock starting, 0:30, the truck at a quarter, the dock's crane deck, the quay approach.
        public RaceBeat Watch(float dt, Raid r)
        {
            clock += dt;
            if (r == null || r.Truck == null || r.State != RaidState.Playing) return RaceBeat.None;
            var t = r.Truck; var stops = r.Level?.Mission?.Stops;
            RaceBeat b = RaceBeat.None;
            if (!Said(RaceBeat.Depot) && r.CurStop == 0) b = Once(RaceBeat.Depot);
            else if (!Said(RaceBeat.ClockStart) && r.RaceOn && !r.Delivered) b = Once(RaceBeat.ClockStart);
            else if (!Said(RaceBeat.Left30) && r.RaceOn && !r.Overtime && prevRace > ConvoyRaceText.PulseAt && r.RaceT <= ConvoyRaceText.PulseAt && r.RaceT > 0f) b = Once(RaceBeat.Left30);
            else if (!Said(RaceBeat.Armour25) && t.Alive && !r.Delivered && t.MaxArmor > 0f && t.Armor <= t.MaxArmor * 0.25f) b = Once(RaceBeat.Armour25);
            else if (!Said(RaceBeat.CraneDeck) && Said(RaceBeat.Dock) && r.Level?.Foundry?.DeckSpot != null && r.CurStop >= 0 && stops != null && stops[r.CurStop].Kind == StopKind.Dock) b = Once(RaceBeat.CraneDeck);
            else if (!Said(RaceBeat.HazardNear) && HazardInReach(r)) b = Once(RaceBeat.HazardNear);
            else if (!Said(RaceBeat.RunnerSeen) && RunnerAlive(r)) b = Once(RaceBeat.RunnerSeen);
            else if (!Said(RaceBeat.QuayApproach) && stops != null && prevArc >= 0f)
            {
                for (int i = 0; i < stops.Length; i++) if (stops[i].Kind == StopKind.QuayGate && prevArc < stops[i].Arc && t.Arc >= stops[i].Arc) { b = Once(RaceBeat.QuayApproach); break; }
            }
            prevRace = r.RaceOn && !r.Overtime ? r.RaceT : -1f; prevArc = t.Arc;
            return b;
        }

        /// A living truck runner (Enemy.Runner, GDD-D195 (9)) is on the field: the first time, Dz33 calls it.
        public static bool RunnerAlive(Raid r)
        {
            if (r == null) return false;
            foreach (var e in r.Enemies) if (e.Alive && e.Runner) return true;
            return false;
        }

        /// A pilot within ConvoyHazardFeel.FootR of an armed hazard's trigger (the footprint shows): the first time, Dz33 says what the lamp is.
        public static bool HazardInReach(Raid r)
        {
            if (r == null || r.Hazards.Count == 0) return false;
            float rr = Feel.ConvoyHazardFeel.FootR * Feel.ConvoyHazardFeel.FootR;
            foreach (var hz in r.Hazards)
            {
                if (hz.State != HazardState.Armed) continue;
                foreach (var m in r.Mechs) { if (m.Dead) continue; float dx = m.X - hz.Rec.CX, dz = m.Z - hz.Rec.CZ; if (dx * dx + dz * dz <= rr) return true; }
            }
            return false;
        }

        RaceBeat Once(RaceBeat b) { if (Said(b)) return RaceBeat.None; said |= 1 << (int)b; return b; }
        RaceBeat Again(RaceBeat b) { float cd = RaceLines.Cooldown(b); if (cd < 0f) return Once(b); if (clock - last[(int)b] < cd) return RaceBeat.None; last[(int)b] = clock; said |= 1 << (int)b; return b; }
    }

    // The radio itself: picker, queue and words, handing each line to the comms card.
    public sealed class RaceRadio
    {
        public readonly RacePicker Picker = new RacePicker();
        public readonly RaceQueue Queue = new RaceQueue();
        RaceWords words;
        /// The words (loaded on first use, never in a constructor: ConvoyView holds the radio in a field initializer, where Resources.Load is not allowed).
        public RaceWords Words { get => words ??= RaceWords.Load(); set => words = value; }
        Raid raid;
        public RaceBeat LastSaid { get; private set; }
        public string LastLine { get; private set; }
        public int LinesSaid { get; private set; }

        public void Reset() { Picker.Clear(); Queue.Clear(); raid = null; LastSaid = RaceBeat.None; LastLine = null; LinesSaid = 0; }

        void Meet(Raid r) { if (!ReferenceEquals(r, raid)) { Reset(); raid = r; } }

        public void OnSim(in HlEvent e, Raid r)
        {
            if (r == null || r.Truck == null) return;
            Meet(r);
            var b = Picker.Note(e, r);
            if (Words.Has(b)) Queue.Push(b);
        }

        /// One frame. `card` may be null (tests): then a line is "said" whenever the queue hands one out.
        public RaceBeat Tick(float dt, Raid r, CommsCard card)
        {
            if (r == null || r.Truck == null) return RaceBeat.None;
            Meet(r);
            var w = Picker.Watch(dt, r); if (Words.Has(w)) Queue.Push(w);
            bool free = card == null || (card.CanSay && (Queue.HasUrgent || (card.SaidLine == null && card.QuietFor >= RaceQueue.Quiet)));   // never over or straight after another card (the impound may cut a race line short)
            var b = Queue.Step(dt, free);
            if (b == RaceBeat.None) return b;
            var line = Words.Line(b, r.Seed);
            if (card != null && !card.Say(Words.Speaker(b), line)) return RaceBeat.None;
            LastSaid = b; LastLine = line; LinesSaid++;
            return b;
        }
    }
}
