using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Hardlight.Sim;
using Metr0niks.Core;

namespace Hardlight.Netplay
{
    public enum MsgKind : byte
    {
        Hello = 1, Reject, Welcome, Lobby, PilotSet, Start, Backlog, Input, Frame, Hash, Bye, Ping, Pong, Cancel,
        Pause,   // protocol 17 (GDD-D139): guest to host on/off byte; host to all state, slot, tick, countdown ms, refused byte
        MapState, MapIntent, Cursor,   // protocol 120 (GDD-D232, TDD-D56): the co-op city map (MapSync)
    }

    // What the host decides for a raid and every machine builds the same Raid from (plan section 2).
    public sealed class RaidSetup
    {
        public int Seed, DistrictSeed, Level, Players; public LevelPlan Plan; public Loadout[] Loadouts;
        public HlMoveTune Move;                           // null = the default tune (flag byte 0 on the wire)
        public RulesProfile Rules;                        // null = RulesProfile.Default; GDD-D133's switch (RulesProfile.WardenUplink) is flag bit 2 on the wire
        public RaidSpec Spec;                             // null = the Uplink / Undercity spec at Level (the old raid). Its Alert is Level: Build and the wire both take it from there (TDD-D37)
        public const byte TuneBit = 1, MissionBit = 2, WardenBit = 4, SpecBit = 8;   // Setup flag bits: 0 the changed HlMoveTune (TDD-D28), 1 a changed MissionTune (TDD-D41), 2 GDD-D133's switch, 3 the spec's kind, profile, rule and boss (TDD-D37)
        /// TDD-D50 (c): bit 4, a pilot in the room was on a dev campaign at the start, so the raid banks nothing on any machine. No body
        /// bytes, no hash term, no protocol bump (32 is the retired Overtime bit). An older host never sets it: a clean room.
        public const byte DevRoomBit = 16;
        public bool DevRoom;
        /// <summary>GDD-D158 (protocol 32): the room's start meter (NetHost.RoomCrack: the highest meter among the pilots whose own op is the room's
        /// op, or the host's climb clock). One int32 after the flag byte, always sent; applied over the wire rules by Build and NewLog (RulesFor),
        /// never part of Rules itself, so a room with a meter is not a dev room (NetHost.DevSetup).</summary>
        public int CrackStart;
        /// <summary>GDD-D234 (protocol 117, kr0 2026-12-01 "whole op timer"): the op time the room banked before this mission (the host's
        /// OpProgress.OpTicks for the room's op; 0 for a climb room), so every machine's Alert Level panel shows the same op timer. One int32 after
        /// CrackStart. A view input: RulesFor puts it in RulesProfile.OpTicksStart, which no rule reads and no hash takes.</summary>
        public int OpTicks;
        /// <summary>The rules every machine builds the raid from: the wire rules with CrackStart and OpTicks over them (the wire rules themselves at 0,
        /// so such a raid is the raid as before).</summary>
        public RulesProfile RulesFor()
        {
            int start = Math.Max(0, CrackStart), op = Math.Max(0, OpTicks);
            if (start == 0 && op == 0) return Rules;
            return (Rules ?? RulesProfile.Default).With(q => { q.CrackStart = start; q.OpTicksStart = op; });
        }
        /// <summary>The spec a machine builds from: Spec with its Alert set to Level, or null for the plain one.</summary>
        public RaidSpec BuildSpec => Spec == null ? null : Spec.Alert == Level ? Spec : Spec.With(x => x.Alert = Level);
        /// <summary>True when the wire must carry the spec's kind, profile, rule and boss (a plain spec, even with a changed MissionTune, needs only the tune).</summary>
        public bool WiresSpec => Spec != null && !Spec.IsPlain;
        public bool WiresMission => Spec != null && !Spec.Tune.IsDefault;
        // The wire carries only "switch on or off", so the host builds from exactly what a guest will read back:
        // any profile with the switch maps to the preset, any other to null (Default).
        public static RulesProfile WireRules(RulesProfile r) => r != null && WaveTable.WardenSwitch(r) ? RulesProfile.WardenUplink : null;
        public Raid Build() => Spec == null
            ? new Raid(Seed, Players, true, DistrictSeed, null, Loadouts, Level, Plan, RulesFor(), Move != null ? Move.With(_ => { }) : null)
            : new Raid(BuildSpec, Seed, Players, true, DistrictSeed, null, Loadouts, Plan, RulesFor(), Move != null ? Move.With(_ => { }) : null);
        public InputLog NewLog() => new InputLog(Seed, Players, Loadouts, Level, Plan, Move, RulesFor(), BuildSpec);
    }

    public sealed class PilotInfo
    {
        public int Slot; public string Name = ""; public int Level = 1, Highest = 1; public bool Ready, Connected; public int PingMs;
        public string Summary = ""; public string Token = ""; public Loadout Loadout;
        public bool Dev;   // TDD-D50 (c): this pilot plays a dev campaign (PilotSet's trailing byte; the Lobby's trailing mask)
        // GDD-D158 (protocol 32), exploit-hunter EX-2: the op this pilot has in progress (0 none; -1 the host's climb clock) and its meter there,
        // PilotSet's two trailing int32 after the dev byte. The room plays at the highest meter among the pilots whose op is the room's (RoomCrack).
        public int CrackOp, Crack;
    }

    // Little binary messages on a byte[]; a tick of input is about 37 bytes a pilot. Engine-free.
    public sealed class W
    {
        static readonly int[] NetIds = { 1, 3, 4, 5 };
        readonly MemoryStream ms = new MemoryStream(); readonly BinaryWriter b;
        public W(MsgKind k) { b = new BinaryWriter(ms, Encoding.UTF8); b.Write((byte)k); }
        public W B(byte v) { b.Write(v); return this; }
        public W I(int v) { b.Write(v); return this; }
        public W S(short v) { b.Write(v); return this; }
        public W U(ulong v) { b.Write(v); return this; }
        public W F(float v) { b.Write(v); return this; }
        public W Bool(bool v) { b.Write(v); return this; }
        public W Str(string v) { b.Write(v ?? ""); return this; }
        public W Input(PilotInput p)
        {
            b.Write(p.MoveX); b.Write(p.MoveZ); b.Write(p.AimX); b.Write(p.AimY); b.Write(p.AimZ); b.Write(p.Buttons); b.Write(p.Power);
            b.Write(p.Px); b.Write(p.Py); b.Write(p.Pz);
            b.Write(p.DevFlags); b.Write(p.DevOp); b.Write(p.DevArg);      // protocol 4: the host's dev bytes (zero for every guest)
            b.Write(p.Flag); b.Write(p.FlagId);                              // protocol 6: the crew Flag (view only, GDD-D91)
            b.Write(p.Ext); return this;                                     // protocol 7: the Ext byte (Use: E held, GDD-D101)
        }
        public W Loadout(Loadout l)
        {
            b.Write((byte)l.Fitted.Length);
            foreach (var id in l.Fitted) b.Write(id ?? "");
            b.Write((byte)l.Wear.Count); foreach (var kv in l.Wear) { b.Write(kv.Key); b.Write(kv.Value); }
            b.Write((byte)l.Mk.Count); foreach (var kv in l.Mk) { b.Write(kv.Key); b.Write((byte)kv.Value); }
            var hand = Metr0niks.Core.Loadout.HandValid(l.Hand) ? l.Hand : Metr0niks.Core.Loadout.DefaultHand();
            foreach (var h in hand) b.Write(h);                                                        // the hand: 3 bytes (GDD-D79: every pilot casts their own)
            foreach (int id in NetIds) b.Write((byte)l.NetMkOf(id));                                   // the Netsight levels of Blackout, Ping, Decoy, Supply: 4 bytes
            b.Write(l.CratePool);                                                                      // what a salvage crate could give this pilot: 8 bytes (protocol 5)
            return this;
        }
        public W Setup(RaidSetup s)
        {
            I(s.Seed).I(s.DistrictSeed).I(s.Level).I(s.Players);
            bool tuned = s.Move != null && !s.Move.IsDefault;
            bool warden = s.Rules != null && WaveTable.WardenSwitch(s.Rules);
            B((byte)((tuned ? RaidSetup.TuneBit : 0) | (s.WiresMission ? RaidSetup.MissionBit : 0) | (warden ? RaidSetup.WardenBit : 0) | (s.WiresSpec ? RaidSetup.SpecBit : 0) | (s.DevRoom ? RaidSetup.DevRoomBit : 0)));   // flag byte: see RaidSetup's bits
            I(s.CrackStart);   // protocol 32 (GDD-D158): the room's start meter
            I(s.OpTicks);      // protocol 117 (GDD-D234): the room's op timer banked so far
            if (tuned)
            {
                var v = s.Move.ToArray(); b.Write(HlMoveTune.WireHash); b.Write((byte)v.Length); foreach (float f in v) b.Write(f);
                // protocol 154 (Sandbox seam 8c): the part overrides, sparse: the parts' name hash, a ushort count, then part index, field byte, value
                var parts = s.Move.Parts ?? new PartsTune();
                b.Write(PartsTune.WireHash); b.Write((ushort)parts.Count);
                foreach (var e in parts.Entries()) { b.Write((byte)e.part); b.Write((byte)e.field); b.Write(e.value); }
            }
            if (s.WiresSpec) b.Write(s.Spec.WireBytes());   // protocol 11 (TDD-D37)
            if (s.WiresMission) { var v = s.Spec.Tune.ToArray(); b.Write(MissionTune.WireHash); b.Write((byte)v.Length); foreach (float f in v) b.Write(f); }   // protocol 11 (TDD-D41)
            Bool(s.Plan != null);
            if (s.Plan != null) { I(s.Plan.Level).I((int)s.Plan.Condition).I((int)s.Plan.Twist); }
            b.Write((byte)s.Loadouts.Length); foreach (var l in s.Loadouts) Loadout(l ?? Metr0niks.Core.Loadout.Starter());
            return this;
        }
        public byte[] Done() { b.Flush(); return ms.ToArray(); }
    }

    public sealed class R
    {
        readonly BinaryReader b; public readonly MsgKind Kind;
        public R(byte[] data) { b = new BinaryReader(new MemoryStream(data), Encoding.UTF8); Kind = (MsgKind)b.ReadByte(); }
        public byte B() => b.ReadByte();
        public bool More => b.BaseStream.Position < b.BaseStream.Length;   // trailing optional fields (the Lobby's op, slice 6a)
        public int I() => b.ReadInt32();
        public short S() => b.ReadInt16();
        public ulong U() => b.ReadUInt64();
        public float F() => b.ReadSingle();
        public bool Bool() => b.ReadBoolean();
        public string Str() => b.ReadString();
        public PilotInput Input() => new PilotInput
        {
            MoveX = b.ReadInt16(), MoveZ = b.ReadInt16(), AimX = b.ReadInt32(), AimY = b.ReadInt32(), AimZ = b.ReadInt32(),
            Buttons = b.ReadByte(), Power = b.ReadByte(), Px = b.ReadInt32(), Py = b.ReadInt32(), Pz = b.ReadInt32(),
            DevFlags = b.ReadByte(), DevOp = b.ReadByte(), DevArg = b.ReadInt16(),
            Flag = b.ReadByte(), FlagId = b.ReadInt16(),
            Ext = b.ReadByte(),
        };
        public Loadout Loadout()
        {
            var l = new Loadout();
            int n = b.ReadByte();
            for (int i = 0; i < n; i++) { var id = b.ReadString(); if (i < l.Fitted.Length) l.Fitted[i] = id.Length == 0 ? null : id; }
            n = b.ReadByte(); for (int i = 0; i < n; i++) { var k = b.ReadString(); l.Wear[k] = b.ReadSingle(); }
            n = b.ReadByte(); for (int i = 0; i < n; i++) { var k = b.ReadString(); l.Mk[k] = b.ReadByte(); }
            var hand = new[] { b.ReadByte(), b.ReadByte(), b.ReadByte() };
            l.Hand = Metr0niks.Core.Loadout.HandValid(hand) ? hand : Metr0niks.Core.Loadout.DefaultHand();
            foreach (int id in new[] { 1, 3, 4, 5 }) l.NetMk[id] = (byte)Math.Max(1, Math.Min(3, (int)b.ReadByte()));
            l.CratePool = Metr0niks.Core.SalvageRules.Mask(b.ReadUInt64());   // junk bits off the wire never reach the sim
            return l;
        }
        public RaidSetup Setup()
        {
            var s = new RaidSetup { Seed = I(), DistrictSeed = I(), Level = I(), Players = I() };
            int flags = b.ReadByte();
            s.CrackStart = I();   // protocol 32 (GDD-D158)
            if (s.CrackStart < 0 || s.CrackStart > CampaignSave.MaxCrack) throw new InvalidDataException("Crackdown start " + s.CrackStart + " out of range");
            s.OpTicks = I();   // protocol 117 (GDD-D234)
            if (s.OpTicks < 0 || s.OpTicks > OpProgress.MaxOpTicks) throw new InvalidDataException("op timer " + s.OpTicks + " out of range");
            if ((flags & 1) != 0)
            {
                uint wh = b.ReadUInt32();
                if (wh != HlMoveTune.WireHash) throw new InvalidDataException("tune field names differ from this build (hash " + wh.ToString("x8") + ", ours " + HlMoveTune.WireHash.ToString("x8") + ")");
                int n0 = b.ReadByte(); var v = new float[n0]; for (int i = 0; i < n0; i++) v[i] = b.ReadSingle();
                s.Move = HlMoveTune.FromArray(v);
                if (s.Move == null) throw new InvalidDataException("tune has " + n0 + " fields (this build has " + HlMoveTune.WireCount + ") or a value out of range (HlMoveTune.CheckValue)");
                uint ph = b.ReadUInt32();   // protocol 154 (Sandbox seam 8c): the part overrides
                if (ph != PartsTune.WireHash) throw new InvalidDataException("part list differs from this build (hash " + ph.ToString("x8") + ", ours " + PartsTune.WireHash.ToString("x8") + ")");
                int np = b.ReadUInt16();
                if (np > PartsTune.MaxEntries) throw new InvalidDataException("part tune has " + np + " entries (at most " + PartsTune.MaxEntries + ")");
                var pi = new int[np]; var pf = new byte[np]; var pv = new float[np];
                for (int i = 0; i < np; i++) { pi[i] = b.ReadByte(); pf[i] = b.ReadByte(); pv[i] = b.ReadSingle(); }
                s.Move.Parts = HlMoveTune.PartsFromWire(pi, pf, pv);
                if (s.Move.Parts == null) throw new InvalidDataException("part tune has an unknown part or field, a repeat, or a value out of range (PartsTune.CheckValue)");
            }
            if ((flags & RaidSetup.SpecBit) != 0)
            {
                byte k = b.ReadByte(), pf = b.ReadByte(), ru = b.ReadByte(), bo = b.ReadByte(), fl = b.ReadByte();   // protocol 125: the FirstLight byte
                s.Spec = RaidSpec.FromWire(s.Level, k, pf, ru, bo, fl);
                if (s.Spec == null) throw new InvalidDataException("raid spec out of range (kind " + k + ", profile " + pf + ", rule " + ru + ", boss " + bo + ", first light " + fl + ")");
            }
            if ((flags & RaidSetup.MissionBit) != 0)
            {
                if (s.Spec == null) s.Spec = RaidSpec.Uplink(s.Level);
                uint mh = b.ReadUInt32();
                if (mh != MissionTune.WireHash) throw new InvalidDataException("mission tune field names differ from this build (hash " + mh.ToString("x8") + ", ours " + MissionTune.WireHash.ToString("x8") + ")");
                int n1 = b.ReadByte(); var mv = new float[n1]; for (int i = 0; i < n1; i++) mv[i] = b.ReadSingle();
                s.Spec.Tune = MissionTune.FromArray(mv);
                if (s.Spec.Tune == null) throw new InvalidDataException("mission tune has " + n1 + " fields (this build has " + MissionTune.WireCount + ") or a value that is not finite and non-negative");
            }
            if ((flags & RaidSetup.WardenBit) != 0) s.Rules = RulesProfile.WardenUplink;   // GDD-D133's switch: the host's `bosses warden`
            s.DevRoom = (flags & RaidSetup.DevRoomBit) != 0;                               // TDD-D50 (c): a dev pilot in the room
            if (Bool()) s.Plan = new LevelPlan { Level = I(), Condition = (Condition)I(), Twist = (Twist)I() };
            int n = b.ReadByte(); s.Loadouts = new Loadout[n];
            for (int i = 0; i < n; i++) s.Loadouts[i] = Loadout();
            return s;
        }
    }

    // Frames the client has, in tick order. A gap means a lost message: the caller resyncs.
    public sealed class FrameBuffer
    {
        readonly Queue<PilotInput[]> q = new Queue<PilotInput[]>();
        public int NextTick;                 // the tick the next pushed frame must carry
        public int Count => q.Count;
        public bool Gap { get; private set; }
        public bool Push(int tick, PilotInput[] frame)
        {
            if (tick < NextTick) return true;            // a duplicate: ignore
            if (tick > NextTick) { Gap = true; return false; }
            q.Enqueue(frame); NextTick++; return true;
        }
        public bool TryPop(out PilotInput[] frame)
        {
            if (q.Count == 0) { frame = null; return false; }
            frame = q.Dequeue(); return true;
        }
        public void Reset(int nextTick = 0) { q.Clear(); NextTick = nextTick; Gap = false; }
    }

    // A tick of the host's late-input rule (plan 2.4): the pilot's own input if it arrived, else the last one repeated
    // (held move and aim, no new press: a held button is not a new edge, and a power press does not repeat; nor does a dev op or a Flag).
    public static class LateRule
    {
        public static PilotInput Repeat(PilotInput last) { last.Power = 0; last.DevOp = 0; last.DevArg = 0; last.Flag = 0; last.FlagId = 0; return last; }
    }
}
