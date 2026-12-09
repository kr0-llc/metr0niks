using System;
using System.Linq;
using System.Reflection;
using Metr0niks.Core;

namespace Hardlight.Sim
{
    // The mech's movement and combat numbers, the Netsight power numbers (Sandbox 8a) and the weapon and item numbers (8b) a raid reads, as one instance passed in when the raid is built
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

        // Sandbox seam 8b (kr0 2026-12-09, protocol 153): the weapon and item numbers (WeaponFields). Each is read on a shot, a cast or a tick, so a push
        // lands live. The counts (ShotgunPellets, RailVoxels, WinchPulses, WinchMissPulses), BusterStruct(grade), the reaches derived from MechScale above,
        // WinchGrace, the ledge pair and NaniteCue stay HlTune constants (plan, Slice 8b). Defaults are HlTune's constants; hashed only when not the default.
        public float ShotgunEvery = HlTune.ShotgunEvery, ShotgunDmg = HlTune.ShotgunDmg, ShotgunSpread = HlTune.ShotgunSpread, ShotgunRange = HlTune.ShotgunRange, ShotgunHeat = HlTune.ShotgunHeat, ShotgunStruct = HlTune.ShotgunStruct;
        public float BusterDmg = HlTune.BusterDmg, BusterRange = HlTune.BusterRange, BusterBlast = HlTune.BusterBlast, BusterRecoil = HlTune.BusterRecoil;
        // PlasmaCap: raising it mid-raid (the Sandbox Live push) refills the meter at PlasmaRecharge, it does not start full; lowering it trims the meter at once.
        public float PlasmaRate = HlTune.PlasmaRate, PlasmaDmg = HlTune.PlasmaDmg, PlasmaSpread = HlTune.PlasmaSpread, PlasmaHeat = HlTune.PlasmaHeat, PlasmaStruct = HlTune.PlasmaStruct, PlasmaCap = HlTune.PlasmaCap, PlasmaRecharge = HlTune.PlasmaRecharge;
        public float RailEvery = HlTune.RailEvery, RailDmg = HlTune.RailDmg, RailHeat = HlTune.RailHeat, RailStructVoxel = HlTune.RailStructVoxel, RailStructCap = HlTune.RailStructCap;
        public float WinchDmg = HlTune.WinchDmg, WinchStandoff = HlTune.WinchStandoff, WinchLatch = HlTune.WinchLatch, WinchPulseDist = HlTune.WinchPulseDist, WinchPulseSpeed = HlTune.WinchPulseSpeed;
        public float WinchSnap = HlTune.WinchSnap, WinchStunLock = HlTune.WinchStunLock, WinchStruct = HlTune.WinchStruct, WinchStructPerfect = HlTune.WinchStructPerfect;
        public float MortarCd = HlTune.MortarCd, MortarCentre = HlTune.MortarCentre, MortarEdge = HlTune.MortarEdge, MortarFlight = HlTune.MortarFlight, MortarGap = HlTune.MortarGap, MortarHeat = HlTune.MortarHeat, MortarStruct = HlTune.MortarStruct;
        public float VentCd = HlTune.VentCd, VentSlow = HlTune.VentSlow, VentTime = HlTune.VentTime, VentDmg = HlTune.VentDmg;
        public float NaniteDelay = HlTune.NaniteDelay, NaniteRate = HlTune.NaniteRate;

        // Sandbox seam 8c (kr0 2026-12-09, protocol 154): the raid's part stat overrides (Power, Armor, Speed, Weight, Heat, Turn, Torso, DashMul,
        // DashHeat per part; never Cost or Rarity, EX-3). Sparse and empty by default; not a float, so not in WireFields: the Setup writes it as its own
        // block after the floats. Read where a mech's stats derive (the drop, DevSetLoadout, so every Live push). IsDefault, SameAs and Hash take it, so
        // a parts-tuned raid is a dev raid wherever a tuned one is (HlGame.DevRules, NetHost.DevSetup, GuestDevRoom), and an empty one hashes like none.
        public PartsTune Parts = new PartsTune();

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

        public HlMoveTune With(Action<HlMoveTune> edit) { var c = (HlMoveTune)MemberwiseClone(); c.Parts = Parts != null ? Parts.Clone() : new PartsTune(); edit(c); return c; }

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
            h.F(ShotgunEvery); h.F(ShotgunDmg); h.F(ShotgunSpread); h.F(ShotgunRange); h.F(ShotgunHeat); h.F(ShotgunStruct);
            h.F(BusterDmg); h.F(BusterRange); h.F(BusterBlast); h.F(BusterRecoil);
            h.F(PlasmaRate); h.F(PlasmaDmg); h.F(PlasmaSpread); h.F(PlasmaHeat); h.F(PlasmaStruct); h.F(PlasmaCap); h.F(PlasmaRecharge);
            h.F(RailEvery); h.F(RailDmg); h.F(RailHeat); h.F(RailStructVoxel); h.F(RailStructCap);
            h.F(WinchDmg); h.F(WinchStandoff); h.F(WinchLatch); h.F(WinchPulseDist); h.F(WinchPulseSpeed); h.F(WinchSnap); h.F(WinchStunLock); h.F(WinchStruct); h.F(WinchStructPerfect);
            h.F(MortarCd); h.F(MortarCentre); h.F(MortarEdge); h.F(MortarFlight); h.F(MortarGap); h.F(MortarHeat); h.F(MortarStruct);
            h.F(VentCd); h.F(VentSlow); h.F(VentTime); h.F(VentDmg); h.F(NaniteDelay); h.F(NaniteRate);
            if (Parts != null && !Parts.IsDefault) { h.U(0x8C9A27UL); Parts.Hash(ref h); }   // Sandbox 8c: only when a part is tuned, so every older tune hashes as before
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

        /// Sandbox 8c: the parts block of the Setup wire (after the floats): (part index, field byte, value) per entry, refused (null) on a count over
        /// PartsTune.MaxEntries, an index or field out of range, a repeat, or a value that fails CheckValue. Engine-free so the sim tier tests it.
        public static PartsTune PartsFromWire(int[] part, byte[] field, float[] value)
        {
            if (part == null || field == null || value == null || part.Length != field.Length || part.Length != value.Length || part.Length > PartsTune.MaxEntries) return null;
            var t = new PartsTune(); var seen = new System.Collections.Generic.HashSet<int>();
            for (int i = 0; i < part.Length; i++)
            {
                if (part[i] < 0 || part[i] >= Metr0niks.Core.Parts.All.Length || field[i] >= PartsTune.FieldCount || !seen.Add(part[i] * 16 + field[i])) return null;
                var id = Metr0niks.Core.Parts.All[part[i]].Id; var f = (PartField)field[i];
                if (PartsTune.CheckValue(PartsTune.Key(id, f), value[i]) != null) return null;
                t.Set(id, f, value[i]);
            }
            return t;
        }

        // Every wire field equal, bit for bit (EX-1: the guest's own dev-room check compares fields, not only IsDefault's hash). Reflection: call it
        // once per raid, never per tick.
        public bool SameAs(HlMoveTune o)
        {
            if (o == null) return false;
            for (int i = 0; i < WireFields.Length; i++)
                if (BitConverter.SingleToInt32Bits((float)WireFields[i].GetValue(this)) != BitConverter.SingleToInt32Bits((float)WireFields[i].GetValue(o))) return false;
            return (Parts ?? new PartsTune()).SameAs(o.Parts);   // Sandbox 8c: the part overrides too
        }
        // Set one field by name (the dev console's `tune`); false if there is no such float field.
        // Sandbox 8c: a `part.<id>.<Field>` name sets a part override (false for an unknown part or field).
        public bool TrySet(string name, float value)
        {
            if (PartsTune.IsKey(name)) { if (!PartsTune.TryParseKey(name, out var id, out var pf)) return false; if (Parts == null) Parts = new PartsTune(); return Parts.Set(id, pf, value); }
            foreach (var f in WireFields) if (string.Equals(f.Name, name, StringComparison.OrdinalIgnoreCase)) { f.SetValue(this, value); return true; }
            return false;
        }

        // Every wire field, MechSpeed included (Hash leaves MechSpeed out because the raid hashes it itself). A MechSpeed-only tune is not the default:
        // Setup and InputLog must carry it. Hash covers the rest, so this stays cheap (it runs in every StateHash).
        public bool IsDefault
        {
            get { var a = StateHasher.Start(); Hash(ref a); var b = StateHasher.Start(); Default.Hash(ref b); return a.Value == b.Value && MechSpeed == Default.MechSpeed && (Parts == null || Parts.IsDefault); }
        }

        // FNV-1a over the sorted field names: both ends of a Setup message must agree on the field set, not just its size.
        public static uint WireHash
        {
            get { uint h = 2166136261; foreach (var f in WireFields) { foreach (char c in f.Name) { h ^= c; h *= 16777619; } h ^= 0xFF; h *= 16777619; } return h; }
        }

        // The range check of the `tune` command, a profile's tune and the Setup wire (FromArray): null when the value is fine, else why not.
        // The 17 power fields take their range from PowerRange (EX-4), the 44 weapon fields from WeaponRange (8b); every other field without its own
        // case must be finite and not negative (EX-5).
        public static string CheckValue(string name, float v)
        {
            if (PartsTune.IsKey(name)) return PartsTune.CheckValue(name, v);   // Sandbox 8c: the parts' one range table
            if (float.IsNaN(v) || float.IsInfinity(v)) return "not a finite number";
            if (PowerRange(name, out var r) || WeaponRange(name, out r))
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
        // Sandbox 8b: the one range table of the 44 weapon and item fields, as PowerRange (Min to Max the check, SliderMin to SliderMax the Lab slider,
        // every default inside the slider). A field that divides (a cadence, PlasmaRate, PlasmaCap, WinchPulseSpeed) or a reach stays above 0; VentSlow is
        // a clock multiplier, 0.05 to 1; floors above 0 on PlasmaRecharge, MortarCd and VentCd (0 locks the cutter, lays a shell every tick, freezes the radius; fix pass); ShotgunSpread tops at 1 (above about 1.33 a pellet's direction can cancel); raising PlasmaCap mid-raid refills at PlasmaRecharge, it does not start full; NaniteRate at least 0.1 (at 0 the repair cue would fire every tick). Grouped by weapon for the Lab's Weapons column.
        public static readonly string[] WeaponFields = {
            "ShotgunEvery", "ShotgunDmg", "ShotgunSpread", "ShotgunRange", "ShotgunHeat", "ShotgunStruct",
            "BusterDmg", "BusterRange", "BusterBlast", "BusterRecoil",
            "PlasmaRate", "PlasmaDmg", "PlasmaSpread", "PlasmaHeat", "PlasmaStruct", "PlasmaCap", "PlasmaRecharge",
            "RailEvery", "RailDmg", "RailHeat", "RailStructVoxel", "RailStructCap",
            "WinchDmg", "WinchStandoff", "WinchLatch", "WinchPulseDist", "WinchPulseSpeed", "WinchSnap", "WinchStunLock", "WinchStruct", "WinchStructPerfect",
            "MortarCd", "MortarCentre", "MortarEdge", "MortarFlight", "MortarGap", "MortarHeat", "MortarStruct",
            "VentCd", "VentSlow", "VentTime", "VentDmg", "NaniteDelay", "NaniteRate" };
        public static bool WeaponRange(string name, out Range r)
        {
            switch (name.ToLowerInvariant())
            {
                case "shotgunevery": r = new Range(0.05f, 10f, 0.1f, 3f); return true;
                case "railevery": r = new Range(0.05f, 10f, 0.1f, 4f); return true;
                case "shotgundmg": r = new Range(0f, 500f, 0f, 30f); return true;
                case "busterdmg": r = new Range(0f, 1000f, 0f, 300f); return true;
                case "plasmadmg": r = new Range(0f, 100f, 0f, 20f); return true;
                case "raildmg": r = new Range(0f, 1000f, 0f, 150f); return true;
                case "winchdmg": r = new Range(0f, 1000f, 0f, 100f); return true;
                case "mortarcentre": case "mortaredge": r = new Range(0f, 1000f, 0f, 150f); return true;
                case "ventdmg": r = new Range(0f, 500f, 0f, 50f); return true;
                case "shotgunspread": r = new Range(0f, 1f, 0f, 1f); return true;
                case "plasmaspread": r = new Range(0f, 1f, 0f, 0.3f); return true;
                case "shotgunrange": r = new Range(1f, 500f, 5f, 120f); return true;
                case "busterrange": r = new Range(1f, 1000f, 20f, 400f); return true;
                case "busterblast": r = new Range(0f, 60f, 0f, 20f); return true;
                case "busterrecoil": r = new Range(0f, 100f, 0f, 40f); return true;
                case "shotgunheat": case "railheat": case "mortarheat": r = new Range(0f, 200f, 0f, 80f); return true;
                case "plasmaheat": r = new Range(0f, 50f, 0f, 10f); return true;
                case "shotgunstruct": r = new Range(0f, 1000f, 0f, 20f); return true;
                case "plasmastruct": r = new Range(0f, 1000f, 0f, 60f); return true;
                case "railstructvoxel": case "winchstruct": r = new Range(0f, 1000f, 0f, 150f); return true;
                case "railstructcap": case "mortarstruct": r = new Range(0f, 1000f, 0f, 300f); return true;
                case "winchstructperfect": r = new Range(0f, 1000f, 0f, 400f); return true;
                case "plasmarate": r = new Range(1f, 60f, 2f, 40f); return true;
                case "plasmacap": r = new Range(0.1f, 60f, 0.5f, 15f); return true;
                case "plasmarecharge": r = new Range(0.1f, 60f, 0.1f, 10f); return true;
                case "winchstandoff": r = new Range(1f, 40f, 2f, 20f); return true;
                case "winchlatch": r = new Range(0.1f, 30f, 0.5f, 10f); return true;
                case "winchpulsedist": r = new Range(0.5f, 60f, 1f, 30f); return true;
                case "winchpulsespeed": r = new Range(1f, 300f, 5f, 100f); return true;
                case "winchsnap": r = new Range(5f, 500f, 10f, 150f); return true;
                case "winchstunlock": r = new Range(0f, 30f, 0f, 10f); return true;
                case "mortarcd": case "ventcd": r = new Range(0.1f, 120f, 0.5f, 30f); return true;
                case "mortarflight": r = new Range(0.05f, 10f, 0.1f, 3f); return true;
                case "mortargap": r = new Range(0f, 5f, 0f, 1.5f); return true;
                case "ventslow": r = new Range(0.05f, 1f, 0.05f, 1f); return true;
                case "venttime": r = new Range(0f, 60f, 0f, 15f); return true;
                case "nanitedelay": r = new Range(0f, 60f, 0f, 15f); return true;
                case "naniterate": r = new Range(0.1f, 100f, 0.1f, 20f); return true;
            }
            r = default; return false;
        }
        public static System.Collections.Generic.IReadOnlyList<string> WireNames => WireFields.Select(f => f.Name).ToArray();
    }
}
