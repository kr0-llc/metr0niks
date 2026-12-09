using System;
using System.Linq;
using System.Reflection;
using Metr0niks.Core;

namespace Hardlight.Sim
{
    // The mech's movement and combat numbers and the Netsight power numbers (Sandbox 8a) a raid reads, as one instance passed in when the raid is built
    // (new Raid(..., move: X)), the way RulesProfile is. Defaults are HlTune's constants, so a raid built without one
    // behaves and hashes exactly as before. A raid with a changed tune hashes differently (Raid.StateHash). The Lab may
    // edit fields on its own instance while it runs; a normal raid treats it as read-only. MechScale (TDD-D28) sizes
    // the mech, its hit boxes and item reach through the derived properties below; any other number stays an HlTune constant.
    // Pile damage per grade is PileMult (the multiplier on PileDmg); there is no per-grade PileDmg constant.
    public sealed class HlMoveTune
    {
        public float MechSpeed = HlTune.MechSpeed, MechAccelTime = HlTune.MechAccelTime, Gravity = HlTune.Gravity;
        public float LegTurn = HlTune.LegTurn, TorsoTurn = HlTune.TorsoTurn;
        public float DashSpeed = HlTune.DashSpeed, DashTime = HlTune.DashTime, DashHeat = HlTune.DashHeat;
        public float RunTop = HlTune.RunTop, RunFloor = HlTune.RunFloor, RunHeat = HlTune.RunHeat;   // GDD-D283: the held-Shift run
        public float JetVy = HlTune.JetVy, JetTime = HlTune.JetTime, JetGravity = HlTune.JetGravity, JetCooldown = HlTune.JetCooldown, JetHeat = HlTune.JetHeat, JetPush = HlTune.JetPush;
        public float GunRate = HlTune.GunRate, GunDmg = HlTune.GunDmg, GunSpread = HlTune.GunSpread, GunHeat = HlTune.GunHeat;
        public float PileDmg = HlTune.PileDmg, PileReach = HlTune.PileReach;
        public float PileMultPerfect = HlTune.PileMult(Grade.Perfect), PileMultGood = HlTune.PileMult(Grade.Good), PileMultMiss = HlTune.PileMult(Grade.Miss);
        public float PileKnockPerfect = HlTune.PileKnock(Grade.Perfect), PileKnockGood = HlTune.PileKnock(Grade.Good), PileKnockMiss = HlTune.PileKnock(Grade.Miss);
        public float DroneHp = HlTune.DroneHp, DroneSpeed = HlTune.DroneSpeed, DroneFireEvery = HlTune.DroneFireEvery, DroneShotDmg = HlTune.DroneShotDmg, DroneShotSpeed = HlTune.DroneShotSpeed;
        public float WalkerHp = HlTune.WalkerHp, WalkerSpeed = HlTune.WalkerSpeed, WalkerDmg = HlTune.WalkerDmg, WalkerChargeSpeed = HlTune.WalkerChargeSpeed;

        // Size and ranges (TDD-D28 completion): MechScale sizes the mech (HlTune.MechScale is the default); the ranges are the enemies' sight and reach
        // and the gun's reach. Hashed with the rest, only when the tune is not the default.
        public float MechScale = HlTune.MechScale;
        public float GunRange = HlTune.GunRange, DroneSight = HlTune.DroneSight, DroneRange = HlTune.DroneRange, WalkerEngage = HlTune.WalkerEngage;

        // Sandbox seam 8a (kr0 2026-12-09, protocol 152): the Netsight power numbers. Costs (whole Bandwidth, Bandwidth.Cost rounds a tuned one), the Blackout
        // circle, Trace (on R: PingTime marks, PingDmg the marked damage, TraceRadius its reach, TraceHold how long the views keep a reveal at full strength),
        // the Decoy, the Supply drop and the Bandwidth pacing of GDD-D267 (BwStart at the drop, BwRegen a second after BwRegenDelay, the vision and map drains).
        // Defaults are HlTune's constants; hashed with the rest, only when the tune is not the default.
        public float BlackoutCost = HlTune.BlackoutCost, BlackoutRadius = HlTune.BlackoutRadius, BlackoutTime = HlTune.BlackoutTime;
        public float PingCost = HlTune.PingCost, PingTime = HlTune.PingTime, PingDmg = HlTune.PingDmg, TraceRadius = HlTune.TraceRadius, TraceHold = HlTune.TraceHold;
        public float DecoyCost = HlTune.DecoyCost, DecoyTime = HlTune.DecoyTime, DecoyRange = HlTune.DecoyRange, SupplyCost = HlTune.SupplyCost;
        public float BwStart = HlTune.BwStart, BwRegen = HlTune.BwRegen, BwRegenDelay = HlTune.BwRegenDelay, VisionDrain = HlTune.VisionDrain, MapDrain = HlTune.MapDrain;

        // Derived from MechScale. At the default scale each returns the HlTune constant itself, so a default raid keeps its exact floats (and hashes).
        bool DefaultScale => MechScale == HlTune.MechScale;
        float D(float derived, float constant) => DefaultScale ? constant : derived;
        public float MechRadius => D(2.4f * MechScale, HlTune.MechRadius);
        public float MechHeight => D(10f * MechScale, HlTune.MechHeight);
        public float ChestY => D(5f * MechScale, HlTune.ChestY);
        public float EyeHeight => D(7f * MechScale, HlTune.EyeHeight);
        public float Len => D(HlTune.LenK * MechScale, HlTune.Len);
        public float OrbHitR => D(2.2f * MechScale, HlTune.OrbHitR);
        public float OrbHitHalfH => D(4.5f * MechScale, HlTune.OrbHitHalfH);
        public float BossHeight => D(2.5f * MechHeight, HlRoster.BossHeight);
        // Item reach follows Len (GDD lengths x Len).
        public float PlasmaRange => D(5f * Len, HlTune.PlasmaRange);
        public float RailRange => D(31f * Len, HlTune.RailRange);
        public float WinchRange => D(8f * Len, HlTune.WinchRange);
        public float WinchRangePerfect => D(10f * Len, HlTune.WinchRangePerfect);
        public float MortarMin => D(4f * Len, HlTune.MortarMin);
        public float MortarMax => D(14f * Len, HlTune.MortarMax);
        public float MortarSplash => D(1.7f * Len, HlTune.MortarSplash);
        public float VentRadius => D(4f * Len, HlTune.VentRadius);

        public static readonly HlMoveTune Default = new HlMoveTune();   // never edit; use With

        public float PileMult(Grade g) => g == Grade.Perfect ? PileMultPerfect : g == Grade.Good ? PileMultGood : PileMultMiss;
        public float PileKnock(Grade g) => g == Grade.Perfect ? PileKnockPerfect : g == Grade.Good ? PileKnockGood : PileKnockMiss;

        public HlMoveTune With(Action<HlMoveTune> edit) { var c = (HlMoveTune)MemberwiseClone(); edit(c); return c; }

        // Hashed by Raid.StateHash only when the tune is not the default, so default raids keep their old hashes.
        // MechSpeed is hashed by the raid already (Raid.MechSpeed), so it is left out here.
        public void Hash(ref StateHasher h)
        {
            h.F(MechAccelTime); h.F(Gravity); h.F(LegTurn); h.F(TorsoTurn); h.F(DashSpeed); h.F(DashTime); h.F(DashHeat); h.F(RunTop); h.F(RunFloor); h.F(RunHeat);
            h.F(JetVy); h.F(JetTime); h.F(JetGravity); h.F(JetCooldown); h.F(JetHeat); h.F(JetPush);
            h.F(GunRate); h.F(GunDmg); h.F(GunSpread); h.F(GunHeat); h.F(PileDmg); h.F(PileReach);
            h.F(PileMultPerfect); h.F(PileMultGood); h.F(PileMultMiss); h.F(PileKnockPerfect); h.F(PileKnockGood); h.F(PileKnockMiss);
            h.F(DroneHp); h.F(DroneSpeed); h.F(DroneFireEvery); h.F(DroneShotDmg); h.F(DroneShotSpeed);
            h.F(WalkerHp); h.F(WalkerSpeed); h.F(WalkerDmg); h.F(WalkerChargeSpeed);
            h.F(MechScale); h.F(GunRange); h.F(DroneSight); h.F(DroneRange); h.F(WalkerEngage);
            h.F(BlackoutCost); h.F(BlackoutRadius); h.F(BlackoutTime); h.F(PingCost); h.F(PingTime); h.F(PingDmg); h.F(TraceRadius); h.F(TraceHold);
            h.F(DecoyCost); h.F(DecoyTime); h.F(DecoyRange); h.F(SupplyCost); h.F(BwStart); h.F(BwRegen); h.F(BwRegenDelay); h.F(VisionDrain); h.F(MapDrain);
        }

        // The wire form (InputLog flag 1, the net Setup message): every public float field, by name order, so both sides agree whatever the
        // declaration order. Properties are derived and never sent. A different build has a different field count: FromArray refuses it.
        static readonly FieldInfo[] WireFields = typeof(HlMoveTune).GetFields(BindingFlags.Public | BindingFlags.Instance)
            .Where(f => f.FieldType == typeof(float)).OrderBy(f => f.Name, StringComparer.Ordinal).ToArray();
        public static int WireCount => WireFields.Length;
        public float[] ToArray() { var v = new float[WireFields.Length]; for (int i = 0; i < v.Length; i++) v[i] = (float)WireFields[i].GetValue(this); return v; }
        // Null when the count differs or any value fails CheckValue (Sandbox 8a fix pass, exploit-hunter EX-2: NaN, a negative cost or a huge fill off
        // the wire never reaches the sim), as MissionTune.FromArray refuses one that is not finite.
        public static HlMoveTune FromArray(float[] v)
        {
            if (v == null || v.Length != WireFields.Length) return null;
            for (int i = 0; i < v.Length; i++) if (CheckValue(WireFields[i].Name, v[i]) != null) return null;
            var t = new HlMoveTune(); for (int i = 0; i < v.Length; i++) WireFields[i].SetValue(t, v[i]); return t;
        }

        // Every wire field equal, bit for bit (EX-1: the guest's own dev-room check compares fields, not only IsDefault's hash). Reflection: call it
        // once per raid, never per tick.
        public bool SameAs(HlMoveTune o)
        {
            if (o == null) return false;
            for (int i = 0; i < WireFields.Length; i++)
                if (BitConverter.SingleToInt32Bits((float)WireFields[i].GetValue(this)) != BitConverter.SingleToInt32Bits((float)WireFields[i].GetValue(o))) return false;
            return true;
        }
        // Set one field by name (the dev console's `tune`); false if there is no such float field.
        public bool TrySet(string name, float value)
        {
            foreach (var f in WireFields) if (string.Equals(f.Name, name, StringComparison.OrdinalIgnoreCase)) { f.SetValue(this, value); return true; }
            return false;
        }

        // Every wire field, MechSpeed included (Hash leaves MechSpeed out because the raid hashes it itself). A MechSpeed-only tune is not the default:
        // Setup and InputLog must carry it. Hash covers the rest, so this stays cheap (it runs in every StateHash).
        public bool IsDefault
        {
            get { var a = StateHasher.Start(); Hash(ref a); var b = StateHasher.Start(); Default.Hash(ref b); return a.Value == b.Value && MechSpeed == Default.MechSpeed; }
        }

        // FNV-1a over the sorted field names: both ends of a Setup message must agree on the field set, not just its size.
        public static uint WireHash
        {
            get { uint h = 2166136261; foreach (var f in WireFields) { foreach (char c in f.Name) { h ^= c; h *= 16777619; } h ^= 0xFF; h *= 16777619; } return h; }
        }

        // The range check of the `tune` command, a profile's tune and the Setup wire (FromArray): null when the value is fine, else why not.
        // The 17 power fields take their range from PowerRange (EX-4); every other field without its own case must be finite and not negative (EX-5).
        public static string CheckValue(string name, float v)
        {
            if (float.IsNaN(v) || float.IsInfinity(v)) return "not a finite number";
            if (PowerRange(name, out var r))
                return v < r.Min || v > r.Max ? name + " must be " + Num(r.Min) + " to " + Num(r.Max) : null;
            switch (name.ToLowerInvariant())
            {
                case "mechscale": return v < 0.3f || v > 1.5f ? "MechScale must be 0.3 to 1.5" : null;
                case "gunrange": case "dronesight": case "dronerange": case "walkerengage":
                    return v <= 0f || v > 2000f ? name + " must be above 0 and at most 2000" : null;
            }
            return v < 0f ? name + " must not be negative" : null;
        }
        static string Num(float v) => v.ToString(System.Globalization.CultureInfo.InvariantCulture);

        // Sandbox 8a fix pass (exploit-hunter EX-4, reviewer minor): the one range table of the 17 power fields. Min to Max is what CheckValue accepts
        // (a little wider than the slider, so a hand-typed value just past it still works); SliderMin to SliderMax is the Lab and Sandbox slider
        // (LabKnobs reads it here). A cost is 1 to 100 Bandwidth (a power that costs 0 is never cast) and the fill 0 to 100 (BandwidthMax); PingDmg is
        // at least 1 (below 1 a mark would make an enemy tougher). A switch, not a static table: nothing to initialise.
        public readonly struct Range
        {
            public readonly float Min, Max, SliderMin, SliderMax;
            public Range(float min, float max, float sliderMin, float sliderMax) { Min = min; Max = max; SliderMin = sliderMin; SliderMax = sliderMax; }
        }
        public static readonly string[] PowerFields = {
            "BlackoutCost", "BlackoutRadius", "BlackoutTime", "PingCost", "PingTime", "PingDmg", "TraceRadius", "TraceHold",
            "DecoyCost", "DecoyTime", "DecoyRange", "SupplyCost", "BwStart", "BwRegen", "BwRegenDelay", "VisionDrain", "MapDrain" };
        public static bool PowerRange(string name, out Range r)
        {
            const float Bw = HlTune.BandwidthMax;
            switch (name.ToLowerInvariant())
            {
                case "blackoutcost": case "pingcost": case "decoycost": case "supplycost": r = new Range(1f, Bw, 1f, Bw); return true;
                case "bwstart": r = new Range(0f, Bw, 0f, Bw); return true;
                case "blackoutradius": r = new Range(2f, 120f, 4f, 80f); return true;
                case "traceradius": r = new Range(5f, 500f, 10f, 300f); return true;
                case "decoyrange": r = new Range(5f, 250f, 10f, 150f); return true;
                case "blackouttime": case "pingtime": case "decoytime": r = new Range(0.5f, 60f, 1f, 30f); return true;
                case "pingdmg": r = new Range(1f, 5f, 1f, 3f); return true;
                case "tracehold": r = new Range(0f, 120f, 0f, 60f); return true;
                case "bwregen": case "visiondrain": case "mapdrain": r = new Range(0f, 50f, 0f, 20f); return true;
                case "bwregendelay": r = new Range(0f, 30f, 0f, 10f); return true;
            }
            r = default; return false;
        }
        public static System.Collections.Generic.IReadOnlyList<string> WireNames => WireFields.Select(f => f.Name).ToArray();
    }
}
