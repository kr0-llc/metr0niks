using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Metr0niks.Core
{
    // The resume code (kr0 2026-11-03: no run saves while testing; a short string to copy and paste instead). "HL1-" plus the
    // base64url of a compact binary: a version byte, then level, highest, bank, the raid seed, the records, the six fitted parts,
    // every owned part (index in Parts.All, wear to 1/255, Mk) and the Netsight hand, ending in an
    // FNV-1a 32-bit checksum of everything before it. After the crate flag: the op block (TDD-D40), the lifetime Torn tally (TDD-D43)
    // and the two collection masks, Posters and Bestiary (TDD-D45, version 7), the vows (TDD-D49, version 8) and the vows and chapel
    // arts seen (GDD-D144, version 9). Version 10 keeps that layout: the poster mask holds 14 cuts and the bestiary kills (collection round 2).
    // Version 11 (GDD-D153, Unknown stops): the op block's last int32 is the run count (was the Salvage yard's pending item), its flag byte
    // carries the Wipe (bit 3, WipeFlag), and the per-op answered vow offers become three bytes: this run's stop choices (StopDone), the
    // exposed unit types (Exposed) and the stall slots bought (StallBought). Version 12 keeps that layout: the Defector joins the built stop types.
    // Version 13: the Night Bazaar joins them, and StallBought is two bytes (a ushort, a bit per Bazaar good).
    // Version 14 (GDD-D153 (8) reworked): the Plans' Heat is bit 4 of the flag byte, and the exposed byte uses all eight bits.
    // Version 17 (GDD-D184): the parts sold to Dao (CampaignSave.Sold), a uint32 with a bit per Parts.All index, after the opening's ushort.
    // Version 18 (GDD-D158, the op Crackdown): flag bits 3 (the Wipe) and 4 (the Heat) are retired and refused; the op's meter
    // (OpProgress.Crack), the climb's (CampaignSave.ClimbCrack) and the Stolen plans lore (Records.PlansLore) are appended after the sold mask, an int32 each.
    // Version 19 (GDD-D210): format unchanged; op 1's route is Liberation, ?, Uplink, so a version 18 code is refused.
    // No backward compatibility (kr0 2026-11-18): only the current version reads; any older code is refused ("code from an older build").
    // TDD-D50: the op block's flag byte also carries the campaign's dev mark (bit 2, DevFlag); a version 8 code without it reads clean.
    // An in-raid mark is never stored (a code is a garage state), but a code does carry a position inside an op (an Unknown stop or the next mission's step). Decode builds a CampaignSave and runs Validate on it.
    // Part indexes are positions in Parts.All: reordering the list means a new version.
    public static class CampaignCode
    {
        public const string Prefix = "HL1-";
        public const byte Version = 20;   // 20: the whole-op timer (OpProgress.OpTicks, an int32 after the Crackdown ints, GDD-D234); a version 19 code still reads, its timer at 0; 19: format unchanged; the Undercity's op route is Liberation, ?, Uplink (GDD-D210), so an older code's op position means another step and is refused; 18: the op and climb Crackdown meters and the Stolen plans lore appended after the sold mask, flag bits 3 and 4 retired (GDD-D158); 17: the parts sold to Dao (a uint32 bit mask at the end, GDD-D184); 16: the opening's beats (a ushort at the end, GDD-D181); 15: four ops, not six (GDD-D172), so the op block's paid bytes shrink; 14: the Plans' Heat flag (bit 4 of the op flags) and Exposed fills its byte (8 types, GDD-D153 (8) reworked); 13: the Night Bazaar is built (GDD-D153 slice 3) and StallBought grows to a ushort, a bit per good (Stops.GoodCount 9); 12: format unchanged; the Defector is a built stop type (GDD-D153 slice 2), so a v11 code would redraw its stops (Stops.Built); 11: the run count, the stop choices of the run, the Wipe, the exposed types and the stall buys (GDD-D153); the per-op vow offers and the pending salvage item go; 10: format unchanged; Posters grows to 14 cuts (the megacorp ads) and a Bestiary bit means a kill, not a spawn, so v9 codes are refused (collection round 2, kr0 2026-11-20); 9 appends the vows and chapel arts seen (GDD-D144 collection); 8 appends the Safehouse vow mask and the answered offers (TDD-D49); 7 appends Records.Posters and .Bestiary (TDD-D45); 6 Records.Torn (TDD-D43); 5 the op block (TDD-D40); 4 the crate-taken flag (GDD-D92); 3 dropped the salvaged-parts list (GDD-D88); 2 the Netsight levels. Older codes are refused (no migration, kr0 2026-11-18)
        /// <summary>The oldest code version still read: 19 differs from 20 only by the op timer at the end (GDD-D234), read as 0.</summary>
        public const byte OldestRead = 19;
        public const string OlderBuild = "That code is from an older build of the game; it can't be read any more.";

        // The op block at the end of the body: done, unlocked, op, step, checkpoint, flags (1 in an op, 2 Sweep, 4 the dev mark; 8 and 16 retired), crate ops,
        // the paid steps (one byte per op), then carried armour, checkpoint armour, op seed, seed base and the run count (int32 each).
        public const int OpBytes = 7 + Ops.Count + 5 * 4;
        /// TDD-D50: the campaign's dev mark (CampaignSave.Dev) rides the spare bit 2 of the op block's flag byte, so the version stays 8.
        public const int DevFlag = 4;
        public const int TornBytes = 4;         // Records.Torn, int32, after the op block
        /// I3: SaveRecords.PostersOwed rides bits OwedShift.. of the poster int, so a version 15 or 16 code without owed bits still reads (owed 0) and an
        /// older build refuses a code that owes a bonus (an unknown cut) rather than misreading it. Holds while PosterCuts <= OwedShift.
        public const int OwedShift = 16, OwedLow = (1 << OwedShift) - 1;
        public const int CollectionBytes = 8;   // Records.Posters and .Bestiary, int32 each, after Torn (version 7)
        /// Everything after the crate-taken flag: the op block, the Torn tally and the collection masks. The op block starts at
        /// body.Count - OpBlockBytes.
        public const int VowBytes = 4;    // the vow mask (int32), after the collections (version 8)
        public const int StopBytes = 4;   // OpProgress.StopDone and Exposed, one byte each, and StallBought, a ushort (version 13), after the vow mask (version 11)
        public const int SeenBytes = 8;   // Records.VowsSeen and .Chapels, int32 each, after the stop bytes (version 9)
        public const int OpeningBytes = 2;   // CampaignSave.Opening, a ushort, after the seen ints (version 16)
        public const int CrackBytes = 12; // OpProgress.Crack, CampaignSave.ClimbCrack and Records.PlansLore, int32 each, after the sold mask (version 18)
        public const int OpTimeBytes = 4; // OpProgress.OpTicks, int32, after the Crackdown ints (version 20; a version 19 code ends before it and reads 0)
        public const int SoldBytes = 4;   // CampaignSave.Sold, a bit per Parts.All index (uint32), after the opening (version 17)
        public const int OpBlockBytes = OpBytes + TornBytes + CollectionBytes + VowBytes + StopBytes + SeenBytes + OpeningBytes + SoldBytes + CrackBytes + OpTimeBytes;
        /// The sold mask holds a bit per part: Parts.All must stay at 32 rows or fewer (a new version widens it).
        public static uint SoldMask(CampaignSave s)
        {
            uint m = 0;
            if (s.Sold != null) foreach (var id in s.Sold) { int i = Parts.IndexOf(id); if (i >= 0 && i < 32) m |= 1u << i; }
            return m;
        }

        static readonly int[] NetIds = { NetsightRules.Blackout, NetsightRules.Ping, NetsightRules.Decoy, NetsightRules.Supply };

        public static string Encode(CampaignSave s)
        {
            if (s.Level > 255 || s.Highest > 255) throw new ArgumentException("level out of range");
            var ms = new MemoryStream(); var w = new BinaryWriter(ms);
            w.Write(Version);
            w.Write((byte)s.Level); w.Write((byte)s.Highest); w.Write(s.Bank); w.Write(s.ClimbSeed);
            var r = s.Records ?? new SaveRecords();
            w.Write(r.Extracts); w.Write(r.Deaths); w.Write(r.BestCombo); w.Write(r.Overtimes); w.Write(r.ClimbsComplete); w.Write(r.MostBanked);
            for (int i = 0; i < Parts.SlotCount; i++) w.Write((byte)(Parts.IndexOf(s.Fitted[i]) + 1));
            w.Write((byte)s.Owned.Count);
            foreach (var o in s.Owned) { w.Write((byte)Parts.IndexOf(o.Id)); w.Write((byte)Math.Round(Math.Max(0f, Math.Min(1f, o.Wear)) * 255f)); w.Write((byte)o.Mk); }
            var hand = Loadout.HandValid(s.Hand) ? s.Hand : Loadout.DefaultHand();
            foreach (var b in hand) w.Write(b);
            foreach (int id in NetIds) w.Write(s.NetMk != null && s.NetMk.Length == NetsightRules.IdCount ? s.NetMk[id] : (byte)1);
            w.Write((byte)(s.NetUnlocked != null && s.NetUnlocked.Length == NetsightRules.IdCount && s.NetUnlocked[NetsightRules.Supply] ? 1 : 0));
            w.Write((byte)s.HandOpen);
            w.Write((byte)(s.CrateTaken ? 1 : 0));
            var p = s.OpState ?? OpProgress.Fresh();
            w.Write((byte)p.Done); w.Write((byte)p.Unlocked); w.Write((byte)p.Op); w.Write((byte)p.Step); w.Write((byte)p.Checkpoint);
            w.Write((byte)((p.InOp ? 1 : 0) | (p.Sweep ? 2 : 0) | (s.Dev ? DevFlag : 0)));   // TDD-D50: bit 2 the dev mark; bits 3 and 4 retired (version 18)
            w.Write((byte)p.CrateOps);
            for (int i = 0; i < Ops.Count; i++) w.Write(p.Paid != null && i < p.Paid.Length ? p.Paid[i] : (byte)0);
            w.Write(p.CarriedArmor); w.Write(p.CheckpointArmor); w.Write(p.OpSeed); w.Write(p.SeedBase); w.Write(p.Run);
            w.Write(r.Torn);
            w.Write(r.Posters | (r.PostersOwed << OwedShift)); w.Write(r.Bestiary);   // version 7; I3: the owed bonuses ride the poster int's high bits (no version bump)
            w.Write(s.Vows);   // version 8
            w.Write((byte)p.StopDone); w.Write((byte)p.Exposed); w.Write((ushort)p.StallBought);   // version 11, StallBought a ushort since 13 (Validate keeps each inside its width)
            w.Write(r.VowsSeen); w.Write(r.Chapels);   // version 9
            w.Write((ushort)(s.Opening & Opening.All));   // version 16
            w.Write(SoldMask(s));   // version 17
            w.Write(p.Crack); w.Write(s.ClimbCrack); w.Write(r.PlansLore);   // version 18 (GDD-D158)
            w.Write(p.OpTicks);   // version 20 (GDD-D234)
            w.Flush();
            var body = ms.ToArray();
            var all = new byte[body.Length + 4]; Array.Copy(body, all, body.Length);
            uint sum = Fnv(body, body.Length);
            for (int i = 0; i < 4; i++) all[body.Length + i] = (byte)(sum >> (8 * i));
            return Prefix + Convert.ToBase64String(all).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        }

        // Returns null and the save, or the reason the text is no good (shown to the player as typed).
        public static string Decode(string text, RulesProfile rules, out CampaignSave save)
        {
            save = null;
            if (string.IsNullOrWhiteSpace(text)) return "Paste a save code first.";
            var t = new StringBuilder(); foreach (char c in text) if (!char.IsWhiteSpace(c)) t.Append(c);
            var code = t.ToString();
            if (!code.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase)) return "That is not a save code (it starts with HL1-).";
            byte[] all;
            try
            {
                var b64 = code.Substring(Prefix.Length).Replace('-', '+').Replace('_', '/');
                b64 = b64.PadRight((b64.Length + 3) / 4 * 4, '=');
                all = Convert.FromBase64String(b64);
            }
            catch (FormatException) { return "The code has a character that does not belong; copy it again whole."; }
            if (all.Length < 6) return "The code is too short; copy it again whole.";
            uint want = 0; for (int i = 0; i < 4; i++) want |= (uint)all[all.Length - 4 + i] << (8 * i);
            if (Fnv(all, all.Length - 4) != want) return "The code's checksum does not match: part of it is missing or changed.";
            try
            {
                var r = new BinaryReader(new MemoryStream(all, 0, all.Length - 4));
                int ver = r.ReadByte();
                if (ver >= 1 && ver < OldestRead) return OlderBuild;
                if (ver < 1 || ver > Version) return "That code is from a different version of the game.";
                var s = new CampaignSave { Level = r.ReadByte(), Highest = r.ReadByte(), Bank = r.ReadInt32(), ClimbSeed = r.ReadInt32() };
                s.Records = new SaveRecords { Extracts = r.ReadInt32(), Deaths = r.ReadInt32(), BestCombo = r.ReadInt32(), Overtimes = r.ReadInt32(), ClimbsComplete = r.ReadInt32(), MostBanked = r.ReadInt32() };
                for (int i = 0; i < Parts.SlotCount; i++) { int ix = r.ReadByte() - 1; s.Fitted[i] = ix < 0 ? null : Part(ix); }
                int n = r.ReadByte(); s.Owned = new List<OwnedPart>();
                for (int i = 0; i < n; i++) s.Owned.Add(new OwnedPart { Id = Part(r.ReadByte()), Wear = r.ReadByte() / 255f, Mk = r.ReadByte() });
                s.Hand = new[] { r.ReadByte(), r.ReadByte(), r.ReadByte() };
                foreach (int id in NetIds) s.NetMk[id] = r.ReadByte();
                s.NetUnlocked[NetsightRules.Supply] = r.ReadByte() != 0;
                s.HandOpen = r.ReadByte();
                s.CrateTaken = r.ReadByte() != 0;
                var p = new OpProgress { Done = r.ReadByte(), Unlocked = r.ReadByte(), Op = r.ReadByte(), Step = r.ReadByte(), Checkpoint = r.ReadByte() };
                int flags = r.ReadByte(); p.InOp = (flags & 1) != 0; p.Sweep = (flags & 2) != 0; s.Dev = (flags & DevFlag) != 0;
                if ((flags & ~(1 | 2 | DevFlag)) != 0) return "The code is damaged; copy it again whole.";
                p.CrateOps = r.ReadByte();
                for (int i = 0; i < Ops.Count; i++) p.Paid[i] = r.ReadByte();
                p.CarriedArmor = r.ReadInt32(); p.CheckpointArmor = r.ReadInt32(); p.OpSeed = r.ReadInt32(); p.SeedBase = r.ReadInt32(); p.Run = r.ReadInt32();
                s.OpState = p;
                s.Records.Torn = r.ReadInt32();
                int posters = r.ReadInt32(); s.Records.Bestiary = r.ReadInt32();
                s.Records.Posters = posters & OwedLow; s.Records.PostersOwed = (int)((uint)posters >> OwedShift);   // I3: a code without owed bits reads 0 owed
                s.Vows = r.ReadInt32();
                p.StopDone = r.ReadByte(); p.Exposed = r.ReadByte(); p.StallBought = r.ReadUInt16();   // version 11; StallBought a ushort since 13
                s.Records.VowsSeen = r.ReadInt32(); s.Records.Chapels = r.ReadInt32();   // version 9
                s.Opening = r.ReadUInt16();   // version 16
                if ((s.Opening & ~Opening.All) != 0) return "The code is damaged; copy it again whole.";
                uint sold = r.ReadUInt32();   // version 17; in table order (Validate refuses a starter part)
                if (Parts.All.Length < 32 && (sold >> Parts.All.Length) != 0) return "The code is damaged; copy it again whole.";
                s.Sold = new List<string>();
                for (int i = 0; i < Parts.All.Length && i < 32; i++) if ((sold >> i & 1u) != 0) s.Sold.Add(Parts.All[i].Id);
                p.Crack = r.ReadInt32(); s.ClimbCrack = r.ReadInt32(); s.Records.PlansLore = r.ReadInt32();   // version 18 (GDD-D158); Validate keeps each in range
                p.OpTicks = ver >= 20 ? r.ReadInt32() : 0;   // version 20 (GDD-D234): the op timer; a version 19 code starts it at 0
                p.DropLostRetry();   // kr0 2026-11-30: a code from the old GF-3 default, a lost op 1 Uplink waiting for its retry, is a lost op (step 0)
                if (p.InOp && Ops.Get(p.Op) != null && p.Step >= 0 && p.Step < Ops.Get(p.Op).Route.Length)
                {
                    // wear goes through the code at 1/255, so the decoded max armour can round 1 under the encoded one (review L1); read after the vows, which change the max
                    int max = new Campaign(s, rules).MaxArmorNow();
                    p.CarriedArmor = Math.Min(p.CarriedArmor, max); p.CheckpointArmor = Math.Min(p.CheckpointArmor, max);
                }
                if (r.BaseStream.Position != r.BaseStream.Length) return "The code has extra data; copy it again whole.";
                var bad = s.Validate(rules);
                if (bad != null) return "The code is not a valid campaign: " + bad + ".";
                save = s; return null;
            }
            catch (Exception e) when (e is EndOfStreamException || e is ArgumentException || e is IndexOutOfRangeException) { return "The code is damaged; copy it again whole."; }
        }

        static string Part(int index)
        {
            if (index < 0 || index >= Parts.All.Length) throw new ArgumentException("unknown part");
            return Parts.All[index].Id;
        }

        static uint Fnv(byte[] b, int len) { uint h = 2166136261u; for (int i = 0; i < len; i++) { h ^= b[i]; h *= 16777619u; } return h; }
    }
}
