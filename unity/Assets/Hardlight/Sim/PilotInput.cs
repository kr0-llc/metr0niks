using System;
using Metr0niks.Core;

namespace Hardlight.Sim
{
    // What one pilot asks for on one tick. Engine-free and small, so a tick of input can be logged, replayed and,
    // later, sent over the network. The move vector is world-space (x east, z north) quantized to 1/256; the aim
    // point is world metres quantized to 1/16 m, so a replay rebuilds the exact same floats.
    public struct PilotInput : IEquatable<PilotInput>
    {
        public const byte Fire = 1, Heavy = 2, Dash = 4, Jet = 8, Extract = 16,                    // Extract (Enter): the prompt at 100%; bit 32 was Overtime (F), retired by GDD-D102 and never read (protocol 7 unchanged)
            Netsight = 64,                   // the Netsight map is open (M; GDD-D267: no brace, the mech moves but cannot fire)
            Ability = 128;                    // Q: the shoulder active (siege mortar, flash-vent); read on the press
        public const byte Vision = 128;       // Ext bit 7: Netsight vision is on (X; GDD-D267): no weapons, powers cast at the vision cursor (Px..Pz)
        public const byte Use = 1;            // Ext bit 0: E held (GDD-D101: hold 2 s in the extraction zone to start the boss); a hold, read every tick
        public byte Ext;                      // the second button byte (Buttons is full); protocol 7
        // Convoy fun round 1 (protocol 44, no message change): on the HOST's input only (slot 0), bits 1 to 3 say partner slot 1 to 3 is Away (its connection
        // dropped, the rejoin window still open) and bits 4 to 6 that it Left (the window ran out). Set by the host's game from its net layer's connection
        // state, never by a key; the sim reads them off slot 0 only, so a guest cannot set them. Logged with the input, so a replay or a rejoin agrees.
        public static byte AwayBit(int slot) => slot >= 1 && slot <= 3 ? (byte)(1 << slot) : (byte)0;
        public static byte LeftBit(int slot) => slot >= 1 && slot <= 3 ? (byte)(1 << (slot + 3)) : (byte)0;
        public PilotInput WithPartners(byte awayAndLeft) { var o = this; o.Ext = (byte)((o.Ext & ~0x7E) | (awayAndLeft & 0x7E)); return o; }
        public bool Using => (Ext & Use) != 0;
        public short MoveX, MoveZ;            // -256..256
        public int AimX, AimY, AimZ;          // 1/16 m
        public byte Buttons;
        public byte Power;                    // Netsight hand slot pressed this tick: 0 none, 1 to 3 = keys 1 to 3 (named Power until the views move to Slot)
        public byte Slot => Power;
        public int Px, Py, Pz;                // M3: the map point, 1/16 m
        // Dev tools in co-op (Hardlight/Dev): only the host's own input (slot 0) carries these, once, when its console changed something;
        // NetHost zeroes them on every guest slot. DevFlags bit 7 (DevOps.Set) says "the host's dev state is set" and bits 0-4 are god,
        // freeze, infinite heat, bandwidth, ammo; DevOp and DevArg are one op (DevOps). Solo leaves all three at zero.
        public byte DevFlags, DevOp;
        public short DevArg;
        // The crew Flag (GDD-D91, middle mouse; not the Ping ability): view only, Raid.Step never reads these and StateHash never hashes them.
        // Flag: bits 0-2 the kind (0 none, 1 Here, 2 Enemy, 3 Pod, 4 Crate); bit 3 (FlagFromMap) placed from the Netsight map; bits 4-6 the
        // pilot's press counter (FlagCount, 0..7: matches the local echo to its frame); bit 7 (FlagAtP) = the point is in Px..Pz (the press
        // point when no hand slot is cast that tick, the cast's map cursor for a map flag on a cast tick; the sim reads Px..Pz only with
        // Power), else a crosshair flag on a cast tick rides the aim point.
        // FlagId: the enemy, pod or crate id (0 for Here). The flag board (Runtime/Flags/FlagBoard) reads them from each frame.
        public const byte FlagKindMask = 0x07, FlagFromMap = 0x08, FlagCountMask = 0x70, FlagAtP = 0x80;
        public const int FlagCountShift = 4;
        public byte Flag;
        public short FlagId;

        public float MoveXf => MoveX / 256f;
        public float MoveZf => MoveZ / 256f;
        public float AimXf => AimX / 16f;
        public float AimYf => AimY / 16f;
        public float AimZf => AimZ / 16f;
        public bool Has(byte b) => (Buttons & b) != 0;
        public float Pxf => Px / 16f; public float Pyf => Py / 16f; public float Pzf => Pz / 16f;
        // A view point (aim, ability target) in 1/16 m. Inputs are quantised once, on the machine that sends them, and travel
        // as ints, so the cast never caused a desync; the clamp (DetMath.ToInt, TDD-D36) only keeps a far ray or a NaN from the
        // view from becoming int.MinValue on x64 and a saturated value on ARM64 in a local replay or test. Math.Round of a
        // float is exact and so is its trip back to float, so every in-range value keeps its old int.
        static int Q16(float v) => DetMath.ToInt((float)Math.Round(v * 16f));
        public PilotInput WithSlot(int slot, float x, float y, float z) { var o = this; o.Power = (byte)slot; o.Px = Q16(x); o.Py = Q16(y); o.Pz = Q16(z); return o; }
        public PilotInput WithDev(byte flags, byte op, short arg) { var o = this; o.DevFlags = flags; o.DevOp = op; o.DevArg = arg; return o; }
        public bool InVision => (Ext & Vision) != 0;
        public PilotInput WithVision(bool on) { var o = this; o.Ext = (byte)(on ? o.Ext | Vision : o.Ext & ~Vision); return o; }
        public PilotInput WithUse(bool on) { var o = this; o.Ext = (byte)(on ? o.Ext | Use : o.Ext & ~Use); return o; }
        public PilotInput WithFlag(byte flag, short id) { var o = this; o.Flag = flag; o.FlagId = id; return o; }
        public PilotInput WithPower(Power p, float x, float y, float z) { var o = this; o.Power = (byte)p; o.Px = Q16(x); o.Py = Q16(y); o.Pz = Q16(z); return o; }

        public static PilotInput Make(float mx, float mz, float ax, float ay, float az, byte buttons)
        {
            float l = (float)Math.Sqrt(mx * mx + mz * mz);
            if (l > 1f) { mx /= l; mz /= l; }
            return new PilotInput
            {
                MoveX = (short)Math.Round(mx * 256f), MoveZ = (short)Math.Round(mz * 256f),
                AimX = Q16(ax), AimY = Q16(ay), AimZ = Q16(az),
                Buttons = buttons,
            };
        }

        public bool Equals(PilotInput o) => MoveX == o.MoveX && MoveZ == o.MoveZ && AimX == o.AimX && AimY == o.AimY && AimZ == o.AimZ && Buttons == o.Buttons && Power == o.Power && Px == o.Px && Py == o.Py && Pz == o.Pz
            && DevFlags == o.DevFlags && DevOp == o.DevOp && DevArg == o.DevArg && Flag == o.Flag && FlagId == o.FlagId && Ext == o.Ext;
        public override bool Equals(object o) => o is PilotInput p && Equals(p);
        public override int GetHashCode() => (MoveX * 31 + MoveZ) * 31 + AimX ^ AimZ * 17 ^ Buttons ^ (Power << 8) ^ Px * 7 ^ Pz * 13 ^ (DevFlags << 16) ^ (DevOp << 24) ^ DevArg * 29 ^ (Flag << 4) ^ FlagId * 37 ^ (Ext << 12);
    }

    public static class HlControls
    {
        // WASD relative to the chase camera: the camera's yaw (degrees, 0 = looking north +z, 90 = east +x)
        // turns (right, forward) into a world move vector. Returns (x, z), length at most 1.
        public static (float x, float z) MoveFromCamera(float yawDeg, float right, float forward)
        {
            float a = yawDeg * (DetMath.Pi / 180f);
            float s = DetMath.Sin(a), c = DetMath.Cos(a);
            float x = right * c + forward * s, z = -right * s + forward * c;
            float l = (float)Math.Sqrt(x * x + z * z);
            if (l > 1f) { x /= l; z /= l; }
            return (x, z);
        }
    }
}
