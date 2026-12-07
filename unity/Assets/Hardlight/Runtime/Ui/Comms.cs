using System;
using System.Collections.Generic;
using Hardlight.Sim;
using Metr0niks.Core;
using UnityEngine;
using UnityEngine.UI;
using PInk = Hardlight.InkKit.Ink;

namespace Hardlight.Runtime.Ui
{
    // Krew comms (kr0 2026-11-13: "make the communications like 'Get to the Upl1nk...'"; 2026-11-18: "in-game communications come from the
    // Krew, each message with a portrait on its side"). Short radio lines on the HUD, typed on like the tip card, the brand's glitched digits in
    // pink, each said by a Krew member (Dz33, Dao Mandela, Spooky J) with their portrait on the left. Not tips: always on, whatever Show tips
    // says. One line at a time, top left under the pilot stack, never over the crosshair. View only: reads sim events and the local mech, never writes.
    //
    // Uplink beats run in story order (the queue drops a waiting beat when a later one comes). The side beats (before GetToUplink) can come any
    // time in the raid; they only speak when the lines file has words for them (the fallback is today's five Uplink lines).
    public enum CommsBeat : byte
    {
        None,
        NetsightReady, Overheat, EliteInbound, CrateOpened,                      // side beats: any time, words only from the lines file
        CrackdownRising, CrackdownHigh, CrackdownMax,                            // side beats (GDD-D137): Crackdown tiers 1, 3 and 5; these have fallback words
        ConvoyStart, TruckStalled, ForkAhead, ConvoyDelivered,                   // side beats (playtest 2026-11-21): the Convoy said, not only shown; fallback words
        SabotageStart, ChargeSet, PickupLit,                                     // side beats (playtest 2026-11-21): Sabotage's start, first charge, pickup
        TicksInbound, TickLatched,                                               // side beats (GDD-D171, kr0 2026-11-22): the first tick pack (kr0 2026-12-01, 44dfcb32: hold RMB, let go on the ring) and the first tick on the local hull (dash it off); fallback words
        VaultNearby,                                                             // side beat (GDD-D166): the first shut vault within 60 m, or First Light's nudge; words only from the lines file (VaultFx shows its toast without them)
        VaultCameras, VaultCracked, VaultSealed,                                 // side beats (playtest 2026-11-22): a standing camera over a shut door, the breach, the seal at activation; words only from the lines file (VaultFx)
        RelaysNearby, RelaysLocked, UplinkOpen,                                  // side beats (GDD-D167): the relay nudge (an Uplink raid: the second splice's reminder, GDD-D228), the lock, all spliced early; words only from the lines file (RelayFx toasts without them)
        HazardLure,                                                              // side beat (GDD-D206 GF-10): two or more enemies first stand in an armed crew hazard's area (CrewHazardView); words only from the lines file
        ResponseFirst, ResponseSecond, ResponseOpen,                             // side beats (GDD-D209 GF-10): a splice kicks the nest: the first splice's response, a later one's, the splice that opens the Uplink (ResponseFeel.Beat); words only from the lines file
        LibCamsNudge,                                                            // side beat (kr0 2026-12-01, aef55fec): a Liberation's wave 2 (First Light: wave 3) is called and no State camera is down yet: go break them; fallback words
        LibCamFirst, LibCamNext, LibCamsBlind,                                   // side beats (GDD-D214 S7 juice): the first Liberation camera down, any later but the last (each time), the last ("they're blind"); LibCamFeel.Beat; words only from the lines file
        VaultRemind,                                                             // side beat (kr0 2026-12-01, 4cb4305d): a breachable vault is still shut and the local mech is hurt (under VaultHurtShare) or has gone VaultQuietSecs without a vault; at most VaultRemindMax a raid, VaultRemindGap apart; fallback words
        LowArmour,                                                               // side beat (P2, DP-2): the local mech first under Feel.LowArmour.Share this raid, Spooky J; words only from the lines file (a draft until kr0 picks)
        FlSnipers,                                                               // side beat (kr0 2026-12-02): First Light's hunt, two cameras left and snipers drop in, Spooky J, once a raid
        FlScout, FlCams, FlHuntCleared,                                                // side beats (kr0 2026-12-02): First Light's Scout (open Netsight) and its hunt cleared (secure the area), Dz33, once a raid each; the hunt itself is silent (the strip carries the counts); words only from the lines file
        LibWave1Hint, LibWave2Hint,                                              // side beats (GDD-D242 (3)): First Light's waves 1 and 2 as each is called (HlEv.LibIncoming), one lesson each, Dz33; words only from the lines file ([Draft] until kr0 picks)
        GetToUplink, InReach, Activated, Grown, ZonePaused, ChargeDone,
        OverclockFirst,                                                          // side beat (GDD-D189): the first Overclock a pilot ever takes on this device (the tips seen set), Spooky J
        // GDD-D213: First Light's beats, Dz33, in story order (a later beat drops a waiting earlier one); each beat's line, its 30 s help line, the
        // HEAVY Miss count and the last line. Words only from the lines file (placeholders marked proposed until kr0 accepts the lore-writer's)
        TutMove, TutMoveHelp, TutJetDash, TutJetDashHelp, TutShoot, TutShootHelp, TutHeavy, TutHeavyMiss, TutHeavyHelp, TutBox, TutBoxHelp, TutDone,
        FlBandwidth,                                                             // side beat (GDD-D267, kr0 2026-12-03): First Light's scout, the cameras traced: Dz33 warns about Bandwidth, once a raid
        BossFocus,                                                               // side beat (kr0 2026-12-02): an Uplink raid's boss touches down; a few seconds after its name banner Spooky J tells the pilot to focus the boss and its weak point (the one boss line); once a raid; words only from the lines file
    }

    public enum KrewSpeaker : byte { None, Dz33, Dao, SpookyJ }

    // The three speakers: the name as the card prints it, the tag colour (crew pink or cyan, never the State's red), the portrait in Resources.
    public static class Krew
    {
        public const string PortraitFolder = "Ui/Portraits/";
        public static readonly Color Cyan = PInk.Hex("1aa8c8");   // the strip's sub-line cyan: dark enough for a white name on it
        public static readonly Color Pink = Brand.Pink;
        public static readonly KrewSpeaker[] All = { KrewSpeaker.Dz33, KrewSpeaker.Dao, KrewSpeaker.SpookyJ };

        public static string Name(KrewSpeaker s) => s == KrewSpeaker.Dz33 ? "DZ33" : s == KrewSpeaker.Dao ? "DAO" : s == KrewSpeaker.SpookyJ ? "SPOOKY J" : "";
        public static string Initials(KrewSpeaker s) => s == KrewSpeaker.Dz33 ? "DZ" : s == KrewSpeaker.Dao ? "DM" : s == KrewSpeaker.SpookyJ ? "SJ" : "";
        /// Dz33 is the Netsight hacker: cyan. Dao and Spooky J: the crew pink.
        public static Color Colour(KrewSpeaker s) => s == KrewSpeaker.Dz33 ? Cyan : Pink;
        /// The portrait file in Resources/Ui/Portraits (a square head-and-shoulders crop of the character's canon sheet).
        public static string PortraitFile(KrewSpeaker s) => s == KrewSpeaker.Dz33 ? "dz33" : s == KrewSpeaker.Dao ? "dao-mandela" : s == KrewSpeaker.SpookyJ ? "spooky-j" : null;

        /// A lines-file speaker id (the lore id's tail): dz33, dao-mandela (or dao), spooky-j.
        public static KrewSpeaker Parse(string id)
        {
            switch ((id ?? "").Trim().ToLowerInvariant().Replace("char.", ""))
            {
                case "dz33": return KrewSpeaker.Dz33;
                case "dao": case "dao-mandela": case "dao mandela": return KrewSpeaker.Dao;
                case "spooky-j": case "spooky j": case "spookyj": return KrewSpeaker.SpookyJ;
                default: return KrewSpeaker.None;
            }
        }

        static readonly Dictionary<KrewSpeaker, Texture2D> portraits = new Dictionary<KrewSpeaker, Texture2D>();
        /// The portrait texture (cached; null when the file is missing: the card shows the hatched slot with the initials).
        public static Texture2D Portrait(KrewSpeaker s)
        {
            if (s == KrewSpeaker.None) return null;
            if (portraits.TryGetValue(s, out var t) && t != null) return t;
            t = Resources.Load<Texture2D>(PortraitFolder + PortraitFile(s));
            portraits[s] = t;
            return t;
        }
    }

    // The fallback words (used when Resources/Text/krew-comms.json is missing or has no line for a beat). Barks: at most 8 words each
    // (lore/style.md), the objective named as the player sees it (Uplink, LORE-D8; "Upl1nk" is the allowed leet styling), its 1 always printed
    // in the crew pink like the brand's 0 (Styled). Apostrophes are fine: the HUD's letter font (Patrick Hand SC, a dynamic TTF) has ' and ’.
    public static class CommsLines
    {
        public const string Tag = "COMMS";
        public const string GetToUplink = "Get to the Upl1nk...";
        public const string InReach = "Patch us in.";   // GDD-D272: no key names in the Krew's words (the key pill shows the key)
        public const string Activated = "We are in. Something heavy is inbound.";   // was "Upl1nk is ours": the node is not the Krew's until the boss falls (place.extraction-point)
        public const string Grown = "Hold the field.";
        public const string ChargeDone = "Signal is clean. Go.";
        // GDD-D137: the Crackdown climbing (tiers 1, 3 and 5), so the pressure to leave is said, not only shown
        public const string CrackdownRising = "State is waking up. Keep it moving.";
        public const string CrackdownHigh = "Alert Level's climbing. Heavies are coming.";   // GDD-D234
        public const string CrackdownMax = "Full alert. Finish it and get out.";
        // playtest 2026-11-21: a Convoy and a Sabotage mission had no Krew line at all, so a new pilot was told nothing but the strip's words
        public const string ConvoyStart = "Stay close. The truck only rolls with you.";
        public const string TruckStalled = "Truck is stalled. Get back to it.";
        public const string ForkAhead = "Checkpoint 2. Hold the ring.";   // GDD-D183: the fork is gone; the beat now opens checkpoint 2
        public const string ConvoyDelivered = "Good job out there. Spooky was right about you.";   // the Delivered slot in kr0's words (content/text/bark/2026-11-23-convoy-radio.yaml, desk 2026-12-01)
        public const string SabotageStart = "Charge every site. Then clear out.";
        public const string ChargeSet = "Charge is set. Back off before it blows.";
        public const string PickupLit = "Pickup is lit. Get there and hold.";
        // GDD-D171 (kr0 2026-11-22: "the Krew should give pointers like dash to shake them off you")
        public const string TicksInbound = "Ticks inbound. Charge the heavy, let go on the ring. A heavy smashes them.";
        public const string LibCamsNudge = "Three State cameras watch this block. Look up, find them on the map, shoot them out.";
        public const string VaultRemind = "Find a vault with Netsight. They have repair pods.";
        public const string TickLatched = "Tick on your hull. Dash. Now.";
        public const string OverclockFirst = "Careful overclocking you will end up overheated!";   // GDD-D189: kr0's line; the lines file carries it verbatim

        public static string For(CommsBeat b)
        {
            switch (b)
            {
                case CommsBeat.OverclockFirst: return OverclockFirst;
                case CommsBeat.GetToUplink: return GetToUplink;
                case CommsBeat.InReach: return InReach;
                case CommsBeat.Activated: return Activated;
                case CommsBeat.Grown: return Grown;
                case CommsBeat.ChargeDone: return ChargeDone;
                case CommsBeat.CrackdownRising: return CrackdownRising;
                case CommsBeat.CrackdownHigh: return CrackdownHigh;
                case CommsBeat.CrackdownMax: return CrackdownMax;
                case CommsBeat.ConvoyStart: return ConvoyStart;
                case CommsBeat.TruckStalled: return TruckStalled;
                case CommsBeat.ForkAhead: return ForkAhead;
                case CommsBeat.ConvoyDelivered: return ConvoyDelivered;
                case CommsBeat.SabotageStart: return SabotageStart;
                case CommsBeat.ChargeSet: return ChargeSet;
                case CommsBeat.PickupLit: return PickupLit;
                case CommsBeat.TicksInbound: return TicksInbound;
                case CommsBeat.TickLatched: return TickLatched;
                case CommsBeat.VaultRemind: return VaultRemind;
                case CommsBeat.LibCamsNudge: return LibCamsNudge;
                default: return null;
            }
        }

        /// Who says a beat when the lines file names no speaker (kr0 2026-11-18): Dz33 the Netsight and Uplink hack beats, Dao the
        /// extract beats, Spooky J parts, repair and the frame.
        public static KrewSpeaker SpeakerFor(CommsBeat b)
        {
            switch (b)
            {
                case CommsBeat.NetsightReady: case CommsBeat.GetToUplink: case CommsBeat.InReach: case CommsBeat.Activated: case CommsBeat.ZonePaused: return KrewSpeaker.Dz33;
                case CommsBeat.Grown: case CommsBeat.ChargeDone: case CommsBeat.EliteInbound: case CommsBeat.CrateOpened: case CommsBeat.CrackdownRising: case CommsBeat.CrackdownMax: return KrewSpeaker.Dao;
                case CommsBeat.CrackdownHigh: return KrewSpeaker.Dz33;   // she reads the State's traffic
                case CommsBeat.Overheat: case CommsBeat.OverclockFirst: case CommsBeat.BossFocus: case CommsBeat.LowArmour: case CommsBeat.FlSnipers: return KrewSpeaker.SpookyJ;
                case CommsBeat.ConvoyStart: case CommsBeat.ConvoyDelivered: case CommsBeat.SabotageStart: case CommsBeat.PickupLit: return KrewSpeaker.Dao;   // the job and the pay
                case CommsBeat.TruckStalled: case CommsBeat.ChargeSet: case CommsBeat.TicksInbound: case CommsBeat.TickLatched: return KrewSpeaker.SpookyJ;                                                       // the hardware
                case CommsBeat.ForkAhead: case CommsBeat.HazardLure: return KrewSpeaker.Dz33;                                                                                       // she reads the routes
                case CommsBeat.VaultRemind: case CommsBeat.VaultNearby: case CommsBeat.VaultCameras: case CommsBeat.VaultCracked: case CommsBeat.VaultSealed: return KrewSpeaker.Dz33;   // she reads the State's cameras (GDD-D166)
                case CommsBeat.RelaysNearby: case CommsBeat.RelaysLocked: case CommsBeat.UplinkOpen: return KrewSpeaker.Dz33;                            // the Uplink hack is hers (GDD-D167)
                case CommsBeat.ResponseFirst: case CommsBeat.ResponseSecond: case CommsBeat.ResponseOpen: return KrewSpeaker.Dz33;                       // she reads the State's traffic (GDD-D209)
                case CommsBeat.LibCamsNudge: case CommsBeat.LibCamFirst: case CommsBeat.LibCamNext: case CommsBeat.LibCamsBlind: return KrewSpeaker.Dz33;                             // she reads the State's cameras (GDD-D214)
                case CommsBeat.LibWave1Hint: case CommsBeat.LibWave2Hint: case CommsBeat.FlScout: case CommsBeat.FlCams: case CommsBeat.FlBandwidth: case CommsBeat.FlHuntCleared: return KrewSpeaker.Dz33;                                                     // GDD-D242: the lessons, as First Light's training
                default: return KrewSpeaker.None;
            }
        }

        /// The line as the card prints it: each glitched digit (a 0 or a 1 inside a word) in the brand pink. Built once per line, never per frame.
        public static string Styled(string s, int upTo)
        {
            var sb = new System.Text.StringBuilder(s.Length + 64);
            for (int i = 0; i < upTo; i++)
            {
                char c = s[i];
                if ((c == '0' || c == '1') && Glitched(s, i)) sb.Append(Brand.PinkTag).Append(c).Append("</color>");
                else sb.Append(c);
            }
            if (upTo < s.Length) sb.Append("<color=#00000000>").Append(s, upTo, s.Length - upTo).Append("</color>");   // the untyped tail is clear, so the wrap never jumps
            return sb.ToString();
        }

        static bool Glitched(string s, int i) => (i > 0 && char.IsLetter(s[i - 1])) || (i + 1 < s.Length && char.IsLetter(s[i + 1]));
    }

    // The Krew's lines: Resources/Text/krew-comms.json ({"proposed":true,"lines":[{"event":"GetToUplink","speaker":"dz33","variants":[...],"lore":[...]}]},
    // written by the lore-writer), else the fallback above. A beat's variant is picked from the raid seed and the beat's name (FNV-1a), so a
    // replay or the co-op partner reads the same line; no UnityEngine.Random.
    public sealed class KrewLines
    {
        public const string ResourcePath = "Text/krew-comms";

        [Serializable] sealed class FileJson { public bool proposed = false; public LineJson[] lines = null; }
        [Serializable] sealed class LineJson { public string @event = null; public string speaker = null; public string[] variants = null; public string[] variants_es = null; }

        // VariantsEs: the line's Spanish words (GDD-D191), said when the game speaks Spanish; a line without them is said in English.
        struct Entry { public KrewSpeaker Speaker; public string[] Variants; public string[] VariantsEs; }
        readonly Entry[] entries = new Entry[Enum.GetValues(typeof(CommsBeat)).Length];

        /// True when any words came from the lines file (false: the fallback alone).
        public bool FromFile { get; private set; }
        /// The file's own flag: true until kr0 accepts the lines.
        public bool Proposed { get; private set; }
        /// Events in the file that no beat listens to (ignored in play; a test keeps the list empty).
        public readonly List<string> Unknown = new List<string>();

        KrewLines() { }

        /// Today's five Uplink lines, speaker by role.
        public static KrewLines Fallback()
        {
            var k = new KrewLines();
            foreach (CommsBeat b in Enum.GetValues(typeof(CommsBeat)))
            {
                var s = CommsLines.For(b);
                if (s != null) k.entries[(int)b] = new Entry { Speaker = CommsLines.SpeakerFor(b), Variants = new[] { s } };
            }
            return k;
        }

        /// The lines file's words over the fallback; null or broken json gives the fallback alone.
        public static KrewLines Parse(string json)
        {
            var k = Fallback();
            if (string.IsNullOrWhiteSpace(json)) return k;
            FileJson f;
            try { f = JsonUtility.FromJson<FileJson>(json); } catch (ArgumentException) { return k; }
            if (f == null || f.lines == null) return k;
            k.Proposed = f.proposed;
            foreach (var l in f.lines)
            {
                if (l == null) continue;
                var b = BeatOf(l.@event);
                if (b == CommsBeat.None) { if (!string.IsNullOrEmpty(l.@event)) k.Unknown.Add(l.@event); continue; }
                var vs = new List<string>();
                if (l.variants != null) foreach (var v in l.variants) if (!string.IsNullOrWhiteSpace(v)) vs.Add(v.Trim());
                if (vs.Count == 0) continue;
                var sp = Krew.Parse(l.speaker);
                string[] es = null;
                if (l.variants_es != null) { var e = new List<string>(); foreach (var v in l.variants_es) if (!string.IsNullOrWhiteSpace(v)) e.Add(v.Trim()); if (e.Count > 0) es = e.ToArray(); }
                k.entries[(int)b] = new Entry { Speaker = sp != KrewSpeaker.None ? sp : CommsLines.SpeakerFor(b), Variants = vs.ToArray(), VariantsEs = es };
                k.FromFile = true;
            }
            return k;
        }

        static KrewLines loaded;
        /// The lines file from Resources, read once.
        public static KrewLines Load()
        {
            if (loaded != null) return loaded;
            var t = Resources.Load<TextAsset>(ResourcePath);
            return loaded = Parse(t != null ? t.text : null);
        }

        /// An event name in the file: a beat's own name, or the sim event it answers (ExtractOpen, ZoneGrown, CratePicked).
        public static CommsBeat BeatOf(string name)
        {
            if (string.IsNullOrEmpty(name)) return CommsBeat.None;
            if (name == "ExtractOpen") return CommsBeat.GetToUplink;
            if (name == "ZoneGrown") return CommsBeat.Grown;
            if (name == "CratePicked") return CommsBeat.CrateOpened;
            return Enum.TryParse(name, false, out CommsBeat b) && b != CommsBeat.None && Enum.IsDefined(typeof(CommsBeat), b) ? b : CommsBeat.None;
        }

        public bool Has(CommsBeat b) => entries[(int)b].Variants != null;
        public KrewSpeaker Speaker(CommsBeat b) => Has(b) ? entries[(int)b].Speaker : KrewSpeaker.None;
        public int VariantCount(CommsBeat b) => Has(b) ? entries[(int)b].Variants.Length : 0;
        public string Variant(CommsBeat b, int i) => Has(b) ? entries[(int)b].Variants[i] : null;
        public int VariantCountEs(CommsBeat b) => Has(b) && entries[(int)b].VariantsEs != null ? entries[(int)b].VariantsEs.Length : 0;
        public string VariantEs(CommsBeat b, int i) => Has(b) && entries[(int)b].VariantsEs != null ? entries[(int)b].VariantsEs[i] : null;

        /// The line for a beat in this raid (null: the beat has no words and is not said).
        public string Line(CommsBeat b, int seed)
        {
            if (!Has(b)) return null;
            var vs = Loc.Current == Lang.Es && entries[(int)b].VariantsEs != null ? entries[(int)b].VariantsEs : entries[(int)b].Variants;
            return vs[Pick(seed, b, vs.Length)];
        }

        /// The variant index: FNV-1a over the raid seed and the beat's name, the same on every machine and every replay of the raid.
        public static int Pick(int seed, CommsBeat b, int count)
        {
            if (count <= 1) return 0;
            unchecked
            {
                uint h = 2166136261u;
                for (int i = 0; i < 4; i++) { h ^= (byte)(seed >> (8 * i)); h *= 16777619u; }
                var name = b.ToString();
                for (int i = 0; i < name.Length; i++) { h ^= name[i]; h *= 16777619u; }
                return (int)(h % (uint)count);
            }
        }
    }

    // Which beat an event or a moment is, each at most once per raid: the point lighting (ExtractOpen), the local pilot first in the
    // terminal's reach, the activation, the Juggernaut landing, the zone grown, the charge paused, the charge done; and the side beats (the
    // first power the local pilot can afford, their first overheat, the first Elite walker landing, the first crate opened).
    public sealed class CommsPicker
    {
        long said;   // a bit per beat (a long: past 31 beats an int bit would wrap)
        public bool Said(CommsBeat b) => (said & (1L << (int)b)) != 0;
        /// The local pilot (Overheat is theirs alone); -1 counts every pilot. The card sets it each frame.
        public int LocalIdx = -1;
        /// The raid the events come from (the Juggernaut beat looks its boss up to tell it from a Warden); null says nothing for a boss.
        public Raid Raid;

        public CommsBeat Note(in HlEvent e)
        {
            switch (e.Type)
            {
                // GDD-D209: an Uplink raid lights its terminal locked at the drop: "get to the Uplink" would point at a door that refuses, so the
                // beat waits; the lock's own line (RelaysLocked) speaks, and the splice that opens it says go (ResponseOpen or UplinkOpen)
                case HlEv.ExtractOpen: return Raid != null && Raid.Responses && Raid.RelaysLocked ? CommsBeat.None : Once(CommsBeat.GetToUplink);
                case HlEv.SpliceResponse:   // GF-10: a splice's response gets a Krew bark in the 1.75 s before its first drop (the drop's own roster, B -1, none)
                    {
                        if (e.B < 0) return CommsBeat.None;
                        var rb = Hardlight.Runtime.Feel.ResponseFeel.Beat(ResponseRoster(Raid != null ? Raid.RelaysSpliced : 0, e.A), Raid != null && !Raid.RelaysLocked);
                        return rb == CommsBeat.None ? CommsBeat.None : Device(rb);   // kr0 report d33b4700: ResponseFirst and ResponseSecond once a device (the strip's RESPONSE INBOUND says it after)
                    }
                case HlEv.LibCamBroken:   // GDD-D214 (S7 juice): a line on each camera down; the middle ones may repeat, the first and the last once
                    {
                        var lb = Hardlight.Runtime.Feel.LibCamFeel.Beat((int)e.V, Raid != null && Raid.LibCameras.Count > 0 ? Raid.LibCameras.Count : LibTune.Cameras);
                        return lb == CommsBeat.LibCamNext ? lb : Once(lb);
                    }
                case HlEv.LibIncoming: { var h = HintFor(e.A); return h != CommsBeat.None ? h : CamsNudge(e.A); }   // GDD-D242 (3): First Light's waves 1 and 2 each get their lesson as they are called
                case HlEv.FlPhase: return e.A == (int)FlPhase.Scout ? Once(CommsBeat.FlScout) : CommsBeat.None;   // kr0 2026-12-02: First Light's SCOUT: open Netsight (the hunt's own phases say nothing: the strip carries them)
                case HlEv.FlNetsightOpened: return Once(CommsBeat.FlCams);   // GDD-D267: vision on in the scout: "Use Trace to find the cameras!"
                case HlEv.FlTraced: return Once(CommsBeat.FlBandwidth);    // GDD-D267: the cameras traced: "Don't hog the bandwidth. Netsight isn't free!"
                case HlEv.FlHuntCleared: return Once(CommsBeat.FlHuntCleared);
                case HlEv.FlSnipers: return Once(CommsBeat.FlSnipers);
                case HlEv.Activated: return Once(CommsBeat.Activated);
                case HlEv.ZoneGrown: return Once(CommsBeat.Grown);
                case HlEv.ChargeDone: return Once(CommsBeat.ChargeDone);
                case HlEv.Overheat: return LocalIdx < 0 || e.A == LocalIdx ? Onboard(CommsBeat.Overheat) : CommsBeat.None;   // kr0 report 8adc17c1: first time on the device, then now and then
                case HlEv.CratePicked: return Device(CommsBeat.CrateOpened);   // kr0 report d33b4700: Dao's crate line once a device; the crate toast after
                case HlEv.Overclock:   // GDD-D189: once per device, kept with the seen tips (the tips reset plays it again)
                    if (!(LocalIdx < 0 || e.A == LocalIdx) || TipSettings.Seen(OverclockSeenId)) return CommsBeat.None;
                    if (Once(CommsBeat.OverclockFirst) == CommsBeat.None) return CommsBeat.None;
                    TipSettings.MarkSeen(OverclockSeenId); return CommsBeat.OverclockFirst;
                case HlEv.ConvoyStart: return Once(CommsBeat.ConvoyStart);
                case HlEv.StopStart: return e.B == (int)Hardlight.Gen.StopKind.Fork || e.B == (int)Hardlight.Gen.StopKind.Checkpoint ? Once(CommsBeat.ForkAhead) : CommsBeat.None;   // GDD-D183: checkpoint 2
                case HlEv.ConvoyDelivered: return Once(CommsBeat.ConvoyDelivered);
                case HlEv.StrikeStart: return Once(CommsBeat.SabotageStart);
                case HlEv.ChargePlanted: return Once(CommsBeat.ChargeSet);
                case HlEv.PickupLit: return Once(CommsBeat.PickupLit);
                case HlEv.CrackdownTier: return e.A == 1 ? Once(CommsBeat.CrackdownRising) : e.A == 3 ? Once(CommsBeat.CrackdownHigh) : e.A == 5 ? Once(CommsBeat.CrackdownMax) : CommsBeat.None;   // GDD-D137
                case HlEv.TickLatched:   // GDD-D171: the first is the dash call; kr0 2026-12-01 (44dfcb32): a pilot ticks keep catching hears it again
                    if (!(LocalIdx < 0 || e.B == LocalIdx)) return CommsBeat.None;
                    return Onboard(CommsBeat.TickLatched);   // kr0 2026-12-02: once a raid at most; kr0 report fa251ad2: first time on the device, then now and then
                case HlEv.EnemyLanded:   // kr0 2026-12-02: an Uplink raid's boss fight (First Light and the other kinds have none) has this one line
                    return e.B == (int)EnemyKind.Boss && Raid != null && Raid.Spec != null && Raid.Spec.Kind == RaidKind.Uplink && Raid.Responses ? Once(CommsBeat.BossFocus) : CommsBeat.None;
                case HlEv.EnemySpawn:
                    if (e.B == (int)EnemyKind.Tick) return Onboard(CommsBeat.TicksInbound);   // GDD-D171: wave 2 opens with ticks; kr0 report fa251ad2: first time on the device, then now and then
                    return CommsBeat.None;   // kr0 2026-12-03: Dao's Elite line is gone from every mission (the Elite's toast and tip say it)
                default: return CommsBeat.None;
            }
        }

        /// GDD-D242 (3): the hint for a called wave: wave 1's and wave 2's lesson in First Light (the training's Liberation), once each; none
        /// for a later wave or another Liberation (its waves grow with the alert, so "four drones" would not hold).
        /// kr0 2026-12-01 (aef55fec): "it isn't clear I'm supposed to go destroy the cameras": from wave 2 on (First Light's wave 2 keeps its lesson,
        /// so its nudge comes at wave 3), once a raid, while no State camera is down, Dz33 sends the pilot after them.
        CommsBeat CamsNudge(int wave)
        {
            if (Raid == null || Raid.Spec == null || Raid.Spec.Kind != RaidKind.Liberation || wave < 2 || Raid.LibCamsBroken > 0 || Raid.LibCameras.Count == 0) return CommsBeat.None;
            return Once(CommsBeat.LibCamsNudge);
        }

        CommsBeat HintFor(int wave)
        {
            if (Raid == null || !Raid.Spec.Tutorial || Raid.Spec.Kind != RaidKind.Liberation) return CommsBeat.None;
            return wave == 1 ? Once(CommsBeat.LibWave1Hint) : wave == 2 ? Once(CommsBeat.LibWave2Hint) : CommsBeat.None;
        }

        /// GDD-D228: a splice's response carries no wave index, so the bark keys on the splice count: the response of splice k is roster k + 1
        /// (the first splice's ResponseFirst, a later one's ResponseSecond). With no splice to read (no raid) the event's own number stands.
        public static int ResponseRoster(int spliced, int eventA) => spliced > 0 ? spliced + 1 : eventA;

        /// The local pilot's moments: the first frame they stand in the terminal's reach while it waits; the first frame the charge pauses
        /// with nobody in the zone; the first frame they can afford a power (canCast: the HUD's TAB light).
        public CommsBeat Watch(Raid r, Mech m, bool canCast = false)
        {
            if (r == null || m == null) return CommsBeat.None;
            // the mission's opening line: watched, not fed, since the raid's first-tick events reach the card before it has met the raid
            // (Tick clears the picker and the queue for a new raid), so a ConvoyStart or StrikeStart event alone was never said (playtest 2026-11-21)
            if (r.State == RaidState.Playing && !m.Dead)
            {
                if (r.Truck != null && !Said(CommsBeat.ConvoyStart)) return Once(CommsBeat.ConvoyStart);
                if (r.Strikes.Count > 0 && !Said(CommsBeat.SabotageStart)) return Once(CommsBeat.SabotageStart);
            }
            if (r.Phase == ExtractPhase.Approach && !Said(CommsBeat.Activated) && r.InReach(m) && !r.RelaysLocked) return Once(CommsBeat.InReach);   // GDD-D167: never "Hold E" at a terminal that refuses
            if (ExtractHud.Paused(r) && r.Phase != ExtractPhase.Boss) return Once(CommsBeat.ZonePaused);   // kr0 2026-12-02: the boss fight carries no other hint
            if (canCast && r.State == RaidState.Playing && !m.Dead && !Said(CommsBeat.NetsightReady)) { var nb = Device(CommsBeat.NetsightReady); if (nb != CommsBeat.None) return nb; }   // once a device (kr0 report d33b4700); a said line no longer blocks the checks under it
            if (Hardlight.Runtime.LowArmour.Low(r, m) && !r.TutActive) return Once(CommsBeat.LowArmour);   // P2 (DP-2): the frame is about to go
            if (VaultRemindDue(r, m)) { vaultReminds++; vaultRemindTick = r.Tick; return CommsBeat.VaultRemind; }
            if (TruckStalled(r)) return Once(CommsBeat.TruckStalled);
            return CommsBeat.None;
        }

        /// The truck has rolled, now waits with no pilot near, and every living pilot is far from it (the strip says NO PILOT NEAR, but a pilot
        /// chasing kills two blocks away is not looking at the strip).
        public static bool TruckStalled(Raid r)
            => r != null && r.Truck != null && r.State == RaidState.Playing && !r.Delivered && r.Truck.Alive && r.Truck.Arc > 1f
               && !r.Truck.Rolling && r.Truck.Why == 0 && Hardlight.Runtime.Mission.MissionHudText.AllFar(r);   // fun round 1: quiet while the Krew pickup is lit (the pilots are at the ring, not lost)

        const string OverclockSeenId = "overclock-first";
        CommsBeat Once(CommsBeat b) { if (Said(b)) return CommsBeat.None; said |= 1L << (int)b; return b; }

        /// kr0 reports fa251ad2 and 8adc17c1 (2026-12-07): Spooky J's tick and overheat lines are onboarding. The first time on this device
        /// (the tips' seen set: "Reset tips" brings it back) the line is said; after that only in about one raid in RareOdds (picked from the
        /// raid seed, so a replay and the co-op partner agree), and never twice in a raid.
        public const int RareOdds = 4;
        /// The device's memory of the onboarding lines (the tips' seen set in PlayerPrefs); tests swap in their own.
        public Func<string, bool> SeenOnDevice = TipSettings.Seen;
        public Action<string> MarkOnDevice = TipSettings.MarkSeen;
        /// A device that has learned nothing yet (tests, and a capture that must hear the onboarding lines): its own memory, not PlayerPrefs.
        public CommsPicker FreshDevice() { var seen = new HashSet<string>(); SeenOnDevice = seen.Contains; MarkOnDevice = id => seen.Add(id); return this; }
        public static string OnboardId(CommsBeat b) => "krew-" + b.ToString().ToLowerInvariant();
        CommsBeat Onboard(CommsBeat b)
        {
            if (Said(b)) return CommsBeat.None;
            said |= 1L << (int)b;   // one try a raid, said or not
            var id = OnboardId(b);
            if (!SeenOnDevice(id)) { MarkOnDevice(id); return b; }
            return Rare(Raid != null ? Raid.Seed : 0, b) ? b : CommsBeat.None;
        }
        /// The raids in which a learned line comes back: about one in RareOdds, from the raid seed and the beat.
        public static bool Rare(int seed, CommsBeat b) => KrewLines.Pick(seed, b, RareOdds) == 0;
        public void Clear() { said = 0; vaultReminds = 0; vaultRemindTick = -1; }

        /// kr0 report d33b4700 (2026-12-07): "they should be nudges only when needed". Krew side lines that teach nothing new after the first
        /// time are said once on this device (the tips' seen set, so "Reset tips" brings them back), never again; the moment's toast or tip
        /// (CommsTakeover) is the message after that. Marked seen only once the card has taken the line (Spoke).
        public static bool DeviceOnce(CommsBeat b) => b == CommsBeat.NetsightReady || b == CommsBeat.CrateOpened || b == CommsBeat.ResponseFirst || b == CommsBeat.ResponseSecond;
        /// Once a raid, and none at all once this device has heard it (DeviceOnce beats).
        CommsBeat Device(CommsBeat b)
        {
            if (b == CommsBeat.None || Said(b)) return CommsBeat.None;
            said |= 1L << (int)b;
            return DeviceOnce(b) && SeenOnDevice(OnboardId(b)) ? CommsBeat.None : b;
        }
        /// The card took the line: a DeviceOnce beat is remembered on this device.
        public void Spoke(CommsBeat b) { if (DeviceOnce(b)) MarkOnDevice(OnboardId(b)); }

        /// kr0 2026-12-01 (4cb4305d): "remind users to get vaults if they haven't in a while or are hurt". Due while a vault can still be breached,
        /// the raid is live and not the training, and the local mech is under VaultHurtShare of its armour or nothing opened a vault for
        /// VaultQuietSecs (counted from the drop or the last vault cracked); VaultRemindGap apart and VaultRemindMax a raid.
        public const float VaultHurtShare = 0.5f, VaultQuietSecs = 180f, VaultRemindGap = 90f;
        public const int VaultRemindMax = 3;
        int vaultReminds, vaultRemindTick = -1;
        bool VaultRemindDue(Raid r, Mech m)
        {
            if (r.State != RaidState.Playing || m.Dead || r.TutActive || vaultReminds >= VaultRemindMax) return false;
            int hz = FixedClock.Hz;
            if (vaultRemindTick >= 0 && r.Tick - vaultRemindTick < VaultRemindGap * hz) return false;
            bool any = false; int lastCrack = 0;
            for (int i = 0; i < r.Vaults.Count; i++)
            {
                var v = r.Vaults[i];
                if (v.Cracked) { if (v.CrackedTick > lastCrack) lastCrack = v.CrackedTick; continue; }
                if (!r.VaultShut(i)) any = true;
            }
            if (!any) return false;
            bool hurt = m.MaxArmor > 0f && m.Armor < VaultHurtShare * m.MaxArmor;
            bool quiet = r.Tick - lastCrack >= VaultQuietSecs * hz;
            return hurt || quiet;
        }

    }

    // One line at a time: a line stays up until it has typed on and been read (Hold seconds), or, once it has been up MinShow, until a later
    // beat arrives. Uplink beats run in story order, so a waiting beat is dropped when a later one comes (no "patch us in" after the
    // activation); a side beat waits its turn. A beat with no words (Lines gives null) is never queued.
    public sealed class CommsQueue
    {
        public const float Hold = 3.2f, MinShow = 1.1f;
        /// kr0 report d33b4700 (2026-12-07): a gap between Krew transmissions. A chatter beat (Chatter: a side line that teaches nothing and
        /// changes nothing the player must act on) speaks only on an empty card that has been quiet SideGap seconds; otherwise it is dropped.
        /// Story beats, onboarding and warnings are never held by it.
        public const float SideGap = 12f;
        public static bool Chatter(CommsBeat b)
        {
            switch (b)
            {
                case CommsBeat.NetsightReady: case CommsBeat.EliteInbound: case CommsBeat.CrateOpened: case CommsBeat.CrackdownRising: case CommsBeat.CrackdownHigh:
                case CommsBeat.HazardLure: case CommsBeat.ResponseFirst: case CommsBeat.ResponseSecond: case CommsBeat.LibCamFirst: case CommsBeat.LibCamNext:
                case CommsBeat.LibCamsBlind: case CommsBeat.VaultCameras: case CommsBeat.VaultCracked: case CommsBeat.VaultSealed:
                    return true;
                default: return false;
            }
        }
        /// The gap holds a beat back: chatter while the card speaks, has a line waiting, or spoke under SideGap seconds ago.
        public static bool GapHolds(CommsBeat b, bool busy, float quietSecs) => Chatter(b) && (busy || quietSecs < SideGap);
        /// Seconds since the card last finished a line (SideGap or more before the raid's first).
        public float QuietSecs => quiet;
        float quiet = SideGap;
        public CommsBeat Current { get; private set; }
        public CommsBeat Waiting { get; private set; }
        public float Shown { get; private set; }
        /// The words for a beat (the card sets it to the Krew's line for this raid).
        public Func<CommsBeat, string> Lines = CommsLines.For;
        float life;

        public static bool Side(CommsBeat b) => b != CommsBeat.None && b < CommsBeat.GetToUplink;

        /// True when the beat is on the card or waiting for it; false when it has no words, the gap held it (GapHolds), or a later beat waits.
        public bool Push(CommsBeat b, bool reduced)
        {
            if (b == CommsBeat.None || Lines(b) == null) return false;
            if (GapHolds(b, Current != CommsBeat.None || Waiting != CommsBeat.None, quiet)) return false;
            if (Current == CommsBeat.None) { Start(b, reduced); return true; }
            if (b < Waiting) return false;
            Waiting = b;
            return true;
        }

        public void Step(float dt, bool reduced)
        {
            if (Current == CommsBeat.None) { quiet += dt; return; }
            Shown += dt;
            bool done = Shown >= life || (Waiting != CommsBeat.None && Shown >= MinShow);
            if (!done) return;
            var next = Waiting; Waiting = CommsBeat.None;
            if (next != CommsBeat.None && (next > Current || Side(next))) Start(next, reduced);
            else { Current = CommsBeat.None; Shown = 0f; quiet = 0f; }
        }

        void Start(CommsBeat b, bool reduced)
        {
            Current = b; Shown = 0f;
            life = TipCardState.Duration(Lines(b).Length, reduced) + Hold;
            if (Waiting <= b) Waiting = CommsBeat.None;
        }

        public void Clear() { Current = CommsBeat.None; Waiting = CommsBeat.None; Shown = 0f; quiet = SideGap; }

        /// Nothing on the card and nothing waiting: a low beat (the vault lines) may speak without cutting a more important one short.
        public bool Free => Current == CommsBeat.None && Waiting == CommsBeat.None;
    }

    // The Krew card takes over the HUD's old words for the same moment (UI follow-ups, kr0 2026-11-21): when it says NetsightReady, Overheat,
    // EliteInbound or CrateOpened, the toast for that event and the tip for that moment stay quiet, so the player reads one message. A beat
    // the lines have no words for is not said (CommsCard.Feed gives None), so the old toast or tip stays as the fallback. View only.
    public sealed class CommsTakeover
    {
        int crateBy = -1;   // the pilot whose crate pick the card said: the CrateOpened right behind it (same tick) toasts nothing

        /// The HUD's own toast for this event stays quiet: said is what CommsCard.Feed returned for the same event.
        public bool Quiet(in HlEvent e, CommsBeat said)
        {
            switch (e.Type)
            {
                case HlEv.Overheat: return said == CommsBeat.Overheat;
                case HlEv.EnemySpawn: return said == CommsBeat.EliteInbound;
                case HlEv.CratePicked: crateBy = said == CommsBeat.CrateOpened ? e.A : -1; return false;
                case HlEv.CrateOpened: { bool q = crateBy >= 0 && crateBy == e.A; crateBy = -1; return q; }
                default: return false;
            }
        }

        /// The moment tip or nudge a beat says in the Krew's words (null: none): the HUD tells TipNudges.KrewSaid.
        public static TipId? TipFor(CommsBeat b)
        {
            switch (b)
            {
                case CommsBeat.NetsightReady: return TipId.Netsight;
                case CommsBeat.Overheat: return TipId.Overheat;
                case CommsBeat.EliteInbound: return TipId.Elite;
                default: return null;
            }
        }
    }

    // The card: a paper strip with the speaker's square portrait on the left, their name on a tag in their colour, and the line typed on
    // (TipCardState's wipe and typing) with a block cursor. A small slide-in from the left; none under reduced effects (F8). Frames are built
    // once per line; per frame it only picks one.
    public sealed class CommsCard
    {
        public const float Width = 640f, Height = 104f;
        public const int SortOrder = 28;
        public const float PortraitSize = 88f, Inset = 8f, TextX = Inset + PortraitSize + 14f, SlideIn = 28f;
        /// Where the card sits (GDD-D272, HUD layout A): top left under the scrap plate (its foot 102 px down, 22 px clear), the effect chips gone
        /// to the bottom left; the keep-outs (PodWatch, HudKeepOut) use it. One place, whatever the chips (TopFor). While a boss is up it shrinks
        /// to BossScale (448 x 73), clear of the Juggernaut bar docked top centre.
        public static readonly Vector2 At = new Vector2(40f, -124f);
        /// The card's top for the effect chips that are up (UI S4: with one effect the top-left stack ends above y 560).
        /// QA U2: while a boss is up the card shrinks to this (about 450 x 73, top left kept) so it stops covering the ground warnings in the left middle.
        public const float BossScale = 0.7f;
        public static float ScaleFor(bool bossUp) => bossUp ? BossScale : 1f;
        public static float TopFor(int effects) => At.y;

        readonly RectTransform root; readonly Text text, name, initials; readonly Image cursor, nameTag; readonly RawImage portrait;
        readonly TipCardState state = new TipCardState();
        public readonly CommsQueue Queue = new CommsQueue();
        public readonly CommsPicker Picker = new CommsPicker();
        /// The Krew's words (the lines file, else the fallback); a test may swap it.
        public KrewLines Lines = KrewLines.Load();
        string[] frames; CommsBeat lineFor; int lineKey, framesKey; string line;
        KrewSpeaker shownSpeaker = (KrewSpeaker)255;
        Raid raid;
        /// The card's top in canvas units (the HUD moves it with the effect chips).
        public float Top = TopFor(0);
        /// 1, or BossScale while a boss is up (the HUD sets it; QA U2).
        public float Size = 1f;

        CommsCard(RectTransform root, Text text, Image cursor, RawImage portrait, Text initials, Image nameTag, Text name)
        {
            this.root = root; this.text = text; this.cursor = cursor; this.portrait = portrait; this.initials = initials; this.nameTag = nameTag; this.name = name;
            Queue.Lines = b => Quiet(b, raid) ? null : Lines.Line(b, raid != null ? raid.Seed : 0);
            root.gameObject.SetActive(false);
        }

        /// <summary>kr0 2026-12-02 (4f15e796, d33b4700): in a Liberation Dz33 speaks only for new information. These beats repeat what the toasts,
        /// the camera pips and the vault cards already show, so the card stays quiet for them (their lines stay in the file).</summary>
        public static bool Quiet(CommsBeat b, Raid r)
            => r != null && r.Spec != null && r.Spec.Kind == RaidKind.Liberation
               && ((r.FlOn && (b == CommsBeat.LibCamsBlind || b == CommsBeat.LibCamsNudge || b == CommsBeat.TutDone))   // kr0 2026-12-02: First Light's hunt is silent (the strip counts); FlScout says what TutDone would
                   || b == CommsBeat.LibCamFirst || b == CommsBeat.LibCamNext || b == CommsBeat.VaultNearby || b == CommsBeat.VaultCameras
                   || b == CommsBeat.VaultCracked || b == CommsBeat.VaultSealed || b == CommsBeat.VaultRemind);

        /// Builds the card under the HUD's combat root (top-left anchored at At).
        public static CommsCard Build(Transform parent, Font letter, Font shout)
        {
            var card = HlUi.Img(parent, "Comms", HlUi.Panel, HlUi.Paper, At, new Vector2(Width, Height), new Vector2(0, 1));
            var rt = card.rectTransform;
            // QA 2026-12-02 item 1: the world markers (camera, vault, relay: canvases 11 to 26) drew over the card's words; its own canvas sits above them, under transmissions (90)
            var own = card.gameObject.AddComponent<Canvas>(); own.overrideSorting = true; own.sortingOrder = SortOrder;
            // the portrait slot: a hatched ink square; the crop sits on it, or the initials when the crop is missing
            var slot = HlUi.Img(rt, "PortraitSlot", HlUi.Hatch, HlUi.Ink0, new Vector2(Inset, 0), new Vector2(PortraitSize, PortraitSize), new Vector2(0, 0.5f));
            slot.type = Image.Type.Tiled;
            var pgo = new GameObject("Portrait", typeof(RectTransform), typeof(RawImage));
            pgo.transform.SetParent(slot.rectTransform, false);
            var prt = (RectTransform)pgo.transform; prt.anchorMin = Vector2.zero; prt.anchorMax = Vector2.one; prt.offsetMin = new Vector2(3, 3); prt.offsetMax = new Vector2(-3, -3);
            var pic = pgo.GetComponent<RawImage>(); pic.raycastTarget = false;
            var ini = HlUi.Label(slot.rectTransform, "", 40, HlUi.Paper, Vector2.zero, new Vector2(PortraitSize, PortraitSize), TextAnchor.MiddleCenter, true, 2f);
            if (shout != null) ini.font = shout;
            // the speaker's name on a tag in their colour
            var tag = HlUi.Img(rt, "Name", null, Krew.Pink, new Vector2(TextX, -8f), new Vector2(150f, 32f), new Vector2(0, 1));
            var nm = HlUi.Label(tag.rectTransform, "", 26, Color.white, Vector2.zero, new Vector2(150f, 32f), TextAnchor.MiddleCenter, true);
            if (shout != null) nm.font = shout;
            // the line under the name, two lines at most
            var ln = HlUi.Label(rt, "", 30, HlUi.Ink0, Vector2.zero, Vector2.zero, TextAnchor.UpperLeft);
            if (letter != null) ln.font = letter;
            // a 15-word line wraps to two rows, which at 30 pt ran out under the card (vault playtest captures 2026-11-22): best fit down to
            // 22 pt inside the box; the untyped tail is in the text (clear), so the size is set by the whole line and never jumps as it types
            ln.resizeTextForBestFit = true; ln.resizeTextMinSize = 22; ln.resizeTextMaxSize = 30; ln.verticalOverflow = VerticalWrapMode.Truncate; ln.horizontalOverflow = HorizontalWrapMode.Wrap;
            { var r = ln.rectTransform; r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1); r.anchoredPosition = new Vector2(TextX, -42f); r.sizeDelta = new Vector2(Width - TextX - 34f, Height - 46f); }
            var cur = HlUi.Img(rt, "Cursor", null, PInk.Pink, new Vector2(-16, 12), new Vector2(14, 22), new Vector2(1, 0));
            cur.gameObject.SetActive(false);
            return new CommsCard(rt, ln, cur, pic, ini, tag, nm);
        }

        public RectTransform Root => root;
        public string TextShown => text.text;
        public string NameShown => name.text;
        public Texture PortraitShown => portrait.enabled ? portrait.texture : null;
        public bool InitialsShown => initials.gameObject.activeSelf;
        public Color NameColour => nameTag.color;
        public KrewSpeaker Speaker => Queue.Current == CommsBeat.None && extOn ? extWho : Lines.Speaker(Queue.Current);
        public bool Visible => root.gameObject.activeSelf;
        public CommsBeat Showing => Queue.Current;
        public string LineShown => line;

        // ---- the race radio's entry point (RaceRadio, Convoy fun round 1): one line from outside the CommsBeat enum, said when no beat is up or
        // waiting. A beat that arrives cuts it short; a later race line replaces it once it has been up MinShow.
        string extLine; KrewSpeaker extWho; float extLife, extShown; bool extOn; int extSerial;
        /// True when a race line may go up now.
        public bool CanSay => Queue.Free && (!extOn || extShown >= CommsQueue.MinShow);
        /// Seconds since the card last showed any line (kr0 2026-11-30, convoy radio: no two cards back to back); large before the first.
        public float QuietFor => quietFor;
        float quietFor = 999f;
        /// The race line on the card (null when none).
        public string SaidLine => extOn ? extLine : null;
        public bool Say(KrewSpeaker who, string words)
        {
            if (string.IsNullOrEmpty(words) || !CanSay) return false;
            extWho = who; extLine = words; extOn = true; extShown = 0f; extSerial++;
            extLife = TipCardState.Duration(words.Length, false) + CommsQueue.Hold;
            return true;
        }

        /// Feed every sim event (before any partner filter: the comms are the crew's, not one pilot's). Returns the beat the card takes for it
        /// (None: no beat, or the lines have no words for it, so the HUD's own toast or tip stays: CommsTakeover).
        public CommsBeat Feed(in HlEvent e, bool reduced)
        {
            var b = Picker.Note(e);
            if (b == CommsBeat.None || Queue.Lines(b) == null) return CommsBeat.None;
            if (b == CommsBeat.BossFocus) { focusIn = BossFocusDelay; return b; }   // after the boss's name banner (BossBanner.Seconds), Tick pushes it
            if (!Queue.Push(b, reduced)) return CommsBeat.None;   // held by the gap: the HUD's own toast or tip stays (CommsTakeover)
            Picker.Spoke(b);
            return b;
        }

        /// Seconds from the boss's touch-down to Spooky J's line: the name banner first (BossBanner.Seconds), then 20 s of the fight
        /// (kr0 report 315d3307: "the boss header is an epic event ... like 20s after the boss banner goes away").
        public const float BossFocusAfterBanner = 20f;
        public const float BossFocusDelay = BossBanner.Seconds + BossFocusAfterBanner;
        float focusIn = -1f;

        /// kr0 report 315d3307: no line while the boss's name banner is up (the HUD sets it for the banner and BossBanner.CommsQuietAfter
        /// past it). The card hides and its lines wait; a line cut by the banner carries on where it was once the banner is gone.
        public bool Hush;
        /// Tests: seconds left before the boss line is pushed (negative: none waiting).
        public float BossFocusIn => focusIn;

        /// The beat the card took from the local pilot's own moments on the last Tick (NetsightReady, InReach, ZonePaused), None when it had
        /// no words or nothing came.
        public CommsBeat Watched { get; private set; }

        /// The card's offset left of its place while it slides in (0 under reduced effects, and once open).
        public static float Slide(float alpha, bool reduced) => reduced ? 0f : SlideIn * (1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(alpha)));

        /// <summary>GDD-D272 juicer hook (CommsSlideFeel): set true and the card keeps its built-in slide off (the juicer moves Root itself).</summary>
        public bool ExternalSlide;
        /// <summary>GDD-D272 juicer hook: +1 each time a new line starts on the card (a beat or a race line).</summary>
        public int LineSerial { get; private set; }

        /// Returns true on the frame a new line starts (the HUD plays the radio click). canCast: the HUD's TAB light (a power is affordable).
        public bool Tick(Raid r, Mech m, float dt, bool reduced, bool canCast = false)
        {
            if (!ReferenceEquals(r, raid)) { raid = r; Picker.Clear(); Queue.Clear(); frames = null; lineFor = CommsBeat.None; line = null; extOn = false; lineKey = 0; focusIn = -1f; }
            Picker.Raid = r; Picker.LocalIdx = m != null ? m.Idx : -1;
            var w = Picker.Watch(r, m, canCast);
            bool took = Queue.Push(w, reduced);
            Watched = took ? w : CommsBeat.None;
            if (took) Picker.Spoke(w);
            if (focusIn >= 0f && (focusIn -= dt) < 0f) { focusIn = -1f; Queue.Push(CommsBeat.BossFocus, reduced); }
            if (Hush)
            {
                if (root.gameObject.activeSelf) root.gameObject.SetActive(false);
                quietFor += dt;
                return false;
            }
            Queue.Step(dt, reduced);
            var now = Queue.Current;
            if (now != CommsBeat.None) extOn = false;                 // a beat cuts a race line short
            else if (extOn) { extShown += dt; if (extShown >= extLife) extOn = false; }
            int key = now != CommsBeat.None ? (int)now : extOn ? 1000 + extSerial : 0;
            bool started = key != 0 && key != lineKey;   // a beat Feed started between frames counts as new on this frame
            if (started) LineSerial++;
            if (key != lineKey) { lineKey = key; lineFor = now; line = now != CommsBeat.None ? Queue.Lines(now) : extOn ? extLine : null; }
            state.Step(line, false, started ? 0f : dt, reduced);
            bool on = line != null && state.Visible;
            quietFor = on ? 0f : quietFor + dt;
            if (root.gameObject.activeSelf != on) root.gameObject.SetActive(on);
            if (!on) return started;
            if (framesKey != key || frames == null)
            {
                framesKey = key; frames = new string[line.Length + 1];
                for (int i = 0; i <= line.Length; i++) frames[i] = CommsLines.Styled(line, i);
            }
            var who = now != CommsBeat.None ? Lines.Speaker(now) : extWho;
            if (who != shownSpeaker)
            {
                shownSpeaker = who;
                name.text = Krew.Name(who); nameTag.color = Krew.Colour(who);
                var tex = Krew.Portrait(who);
                portrait.texture = tex; portrait.enabled = tex != null;
                initials.text = Krew.Initials(who); initials.gameObject.SetActive(tex == null);
            }
            var sc = state.Reduced ? Vector2.one : TipCardState.WipeScale(state.Alpha);
            root.localScale = new Vector3(sc.x * Size, sc.y * Size, 1f);
            if (!ExternalSlide) root.anchoredPosition = new Vector2(At.x - Slide(state.Alpha, state.Reduced), Top);
            bool open = state.Alpha >= 1f;
            if (text.enabled != open) text.enabled = open;
            var shown = frames[Mathf.Clamp(state.Typed, 0, line.Length)];
            if (!ReferenceEquals(text.text, shown)) text.text = shown;
            bool c = open && state.CursorOn;
            if (cursor.gameObject.activeSelf != c) cursor.gameObject.SetActive(c);
            return started;
        }
    }
}
