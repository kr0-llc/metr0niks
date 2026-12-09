using System;
using System.Collections.Generic;
using Hardlight.Sim;
using Metr0niks.Core;

namespace Hardlight.Lab
{
    // One slider: a number (or the AirDash flag) of a RulesProfile, with the range the panel offers.
    public sealed class Knob
    {
        public string Key, Group; public float Min, Max; public bool IsInt, IsFlag;
        public bool NewSpawns;         // Live, but only read when a unit spawns or a wave is queued: units already on the field keep what they copied (LabKnobs.SpawnKeys)
        public string Tag => !Live ? "restart" : NewSpawns ? "spawns" : "LIVE";
        public bool Live = true;       // Live: written into the running raid between ticks. Restart: a value the raid built once and caches (LabKnobs.RestartKeys)
        public Func<RulesProfile, HlMoveTune, float> Get; public Action<RulesProfile, HlMoveTune, float> Set;
        public float Default => Get(RulesProfile.Default, HlMoveTune.Default);
    }

    // The sliders (RulesProfile and HlMoveTune fields). The read-only list of fixed HlTune numbers is cut (Lab redesign L2: kr0 does not use it).
    public static class LabKnobs
    {
        public static readonly string[] Groups = { "Movement", "Weapons", "Enemies", "Powers", "Rules" };
        // Sandbox seam 8c: the part stat knobs (`part.<id>.<Field>`, 9 per part) are group "Parts". They are not in Groups, so the Sandbox's slider column
        // does not list 189 of them: slice 9's Garage editor shows them per part. They are in All, so profiles, Compare, Apply and PushLive carry them.
        public const string PartsGroup = "Parts";
        // The knobs a running Raid cannot take, because its constructor caches the value. Pinned by the Lab tests: LiveKnob_EqualsRebuild fails for
        // a knob left off this list, RestartKnobs_AreExactlyTheCached for one on it that works live.
        // BwStart (Sandbox 8a) is the fill each mech gets when the raid is built: a push cannot refill a running meter.
        public static readonly HashSet<string> RestartKeys = new HashSet<string> { "BwStart" };

        // Live knobs the sim reads only at spawn (hit points, damage scale and counts copied into the Enemy; the wave table and its pace read when a
        // wave or the next unit is queued). A push changes the next spawns, never a unit already alive. Pinned by LabLiveTests.
        public static readonly HashSet<string> SpawnKeys = new HashSet<string> {
            "DroneHp", "WalkerHp", "LvDmg", "LvWalkerCount", "LvWalkerHp", "LvDroneCount", "LvDroneHp", "WaveStagger", "WaveBreather",
            "Wave1.Drones", "Wave1.Walkers", "Wave1.Elites", "Wave2.Drones", "Wave2.Walkers", "Wave2.Elites", "Wave3.Drones", "Wave3.Walkers", "Wave3.Elites",
            "Wave4.Drones", "Wave4.Walkers", "Wave4.Elites", "Wave5.Drones", "Wave5.Walkers", "Wave5.Elites" };

        public static readonly IReadOnlyList<Knob> All = Build();

        public static Knob Find(string key) { foreach (var k in All) if (k.Key == key) return k; return null; }

        static List<Knob> Build()
        {
            var l = new List<Knob>();
            // Movement
            F(l, "Movement", "DashCooldown", 0f, 4f); F(l, "Movement", "HeatDrain", 5f, 60f); F(l, "Movement", "HeatLockout", 0.5f, 8f);
            F(l, "Movement", "MechArmor", 20f, 1000f);
            l.Add(new Knob
            {
                Key = "AirDash", Group = "Movement", Min = 0, Max = 1, IsFlag = true,
                Get = (p, m) => p.Has(Features.AirDash) ? 1f : 0f,
                Set = (p, m, v) => p.Features = v >= 0.5f ? p.Features | Features.AirDash : p.Features & ~Features.AirDash,
            });
            // Weapons: the timing ring, the ATB and the combo
            F(l, "Weapons", "RingTarget", 0.4f, 2f); F(l, "Weapons", "RingPerfect", 0.02f, 0.3f); F(l, "Weapons", "RingGood", 0.1f, 0.8f);
            F(l, "Weapons", "AtbFill", 1f, 15f); F(l, "Weapons", "ComboMax", 1f, 8f, true); F(l, "Weapons", "ComboDecay", 2f, 40f);
            F(l, "Weapons", "ComboStep", 0f, 0.5f); F(l, "Weapons", "ComboAtbAt4", 0f, 1f);
            // Enemies: level scaling, the wave table, the pace
            F(l, "Enemies", "LvWalkerCount", 0f, 1f); F(l, "Enemies", "LvWalkerHp", 0f, 1f); F(l, "Enemies", "LvDroneCount", 0f, 1f);
            F(l, "Enemies", "LvDroneHp", 0f, 1f); F(l, "Enemies", "LvDmg", 0f, 0.5f); F(l, "Enemies", "DroneCap", 1f, 20f, true);
            F(l, "Enemies", "WaveStagger", 0.1f, 4f); F(l, "Enemies", "WaveBreather", 0f, 12f);
            string[] cols = { "Drones", "Walkers", "Elites" };
            for (int w = 0; w < RulesProfile.Default.Waves.Length; w++)
                for (int c = 0; c < 3; c++)
                {
                    int wi = w, ci = c;
                    l.Add(new Knob
                    {
                        Key = $"Wave{w + 1}.{cols[c]}", Group = "Enemies", Min = 0, Max = 12, IsInt = true,
                        Get = (p, m) => p.Waves[wi][ci], Set = (p, m, v) => p.Waves[wi][ci] = (int)Math.Round(v),
                    });
                }
            // Rules: scrap and the rest of the economy
            F(l, "Rules", "NormalKillScrap", 0f, 4f); F(l, "Rules", "PerfectKillScrap", 0f, 6f); F(l, "Rules", "CollapseKillBonus", 0f, 1f);
            F(l, "Rules", "ScrapMagnet", 0f, 40f); F(l, "Rules", "ScrapStormMul", 1f, 3f);
            F(l, "Rules", "LvScrap", 0f, 1f); F(l, "Rules", "PodHeal", 0f, 1f); F(l, "Rules", "OverclockTime", 0f, 40f);
            Moves(l);
            foreach (var k in l) { k.Live = !RestartKeys.Contains(k.Key); k.NewSpawns = k.Live && SpawnKeys.Contains(k.Key); }
            return l;
        }

        // Every HlMoveTune field: the mech's movement, the guns and items, the enemies' own numbers, the Netsight powers.
        static void Moves(List<Knob> l)
        {
            const string M = "Movement", W = "Weapons", E = "Enemies";
            T(l, M, "MechSpeed", 2f, 20f); T(l, M, "MechAccelTime", 0.05f, 2f); T(l, M, "Gravity", 5f, 80f);
            T(l, M, "LegTurn", 1f, 15f); T(l, M, "TorsoTurn", 1f, 20f);
            T(l, M, "DashSpeed", 5f, 60f); T(l, M, "DashTime", 0.1f, 1.5f); T(l, M, "DashHeat", 0f, 50f); T(l, M, "RunTop", 6f, 30f); T(l, M, "RunFloor", 2f, 20f); T(l, M, "RunHeat", 0f, 30f);   // GDD-D283: the held-Shift run
            T(l, M, "JetVy", 5f, 60f); T(l, M, "JetTime", 0.1f, 2f); T(l, M, "JetGravity", 0f, 40f);
            T(l, M, "MechScale", 0.4f, 1f);
            T(l, M, "JetCooldown", 0f, 4f); T(l, M, "JetHeat", 0f, 50f); T(l, M, "JetPush", 0f, 30f);
            T(l, W, "GunRange", 20f, 400f); T(l, W, "GunRate", 1f, 40f); T(l, W, "GunDmg", 0.5f, 30f); T(l, W, "GunSpread", 0f, 0.3f); T(l, W, "GunHeat", 0f, 15f);
            T(l, W, "PileDmg", 5f, 200f); T(l, W, "PileReach", 2f, 30f);
            T(l, W, "PileMultPerfect", 0f, 6f); T(l, W, "PileMultGood", 0f, 6f); T(l, W, "PileMultMiss", 0f, 6f);
            T(l, W, "PileKnockPerfect", 0f, 60f); T(l, W, "PileKnockGood", 0f, 60f); T(l, W, "PileKnockMiss", 0f, 60f);
            T(l, E, "DroneSight", 20f, 200f); T(l, E, "DroneRange", 10f, 150f); T(l, E, "WalkerEngage", 5f, 60f);
            T(l, E, "DroneHp", 10f, 500f); T(l, E, "DroneSpeed", 0.5f, 15f); T(l, E, "DroneFireEvery", 0.3f, 8f);
            T(l, E, "DroneShotDmg", 0f, 50f); T(l, E, "DroneShotSpeed", 2f, 40f);
            T(l, E, "WalkerHp", 20f, 1000f); T(l, E, "WalkerSpeed", 0.5f, 15f); T(l, E, "WalkerDmg", 0f, 100f); T(l, E, "WalkerChargeSpeed", 2f, 40f);
            // Sandbox 8a: the Netsight powers and the Bandwidth pacing (GDD-D267). Read by the sim on each cast or tick, so Live; a cast already out keeps its
            // time (a Blackout's radius is read every tick, so a circle on the field follows the slider). BwStart is read when the raid is built: restart. A cost
            // stays at least 1 (a power that costs 0 is never cast, Raid.castPower). The slider ranges come from the one range table, HlMoveTune.PowerRange
            // (fix pass, EX-4), which the `tune` command and the Setup wire check against too. TraceHold is a view number (TraceIntel.Hold, set at each
            // Trace): a slider change shows from the next Trace on.
            foreach (var f in HlMoveTune.PowerFields) { HlMoveTune.PowerRange(f, out var pr); T(l, "Powers", f, pr.SliderMin, pr.SliderMax); }
            // Sandbox 8b: the weapon and item numbers (shotgun, buster, plasma, rail, winch, mortar, vent, nanite), all read on a shot, a cast or a tick: Live.
            // A shell, a latch or a slow already running keeps the time it was given. Ranges from the one table, HlMoveTune.WeaponRange.
            foreach (var f in HlMoveTune.WeaponFields) { HlMoveTune.WeaponRange(f, out var wr); T(l, W, f, wr.SliderMin, wr.SliderMax); }
            // Sandbox 8c: every part's nine stat numbers, a raid override (HlMoveTune.Parts). Live: PushLive re-derives each mech's stats (armour keeps its
            // fraction). Ranges from the one table, PartsTune.RangeOf, which the `tune` command and the Setup wire check against too. No Cost or Rarity (EX-3).
            foreach (var p in Parts.All)
                for (int fi = 0; fi < PartsTune.FieldCount; fi++)
                {
                    string id = p.Id; var f = (PartField)fi; var r = PartsTune.RangeOf(f);
                    l.Add(new Knob
                    {
                        Key = PartsTune.Key(id, f), Group = PartsGroup, Min = r.SliderMin, Max = r.SliderMax,
                        Get = (rp, m) => m.Parts != null ? m.Parts.Of(id, f) : PartsTune.Base(Parts.Get(id), f),
                        Set = (rp, m, v) => { if (m.Parts == null) m.Parts = new PartsTune(); m.Parts.Set(id, f, v); },
                    });
                }
        }

        static void T(List<Knob> l, string group, string field, float min, float max)
        {
            var fi = typeof(HlMoveTune).GetField(field);
            if (fi == null) throw new ArgumentException("HlMoveTune has no field " + field);
            l.Add(new Knob
            {
                Key = field, Group = group, Min = min, Max = max,
                Get = (p, m) => (float)fi.GetValue(m),
                Set = (p, m, v) => fi.SetValue(m, v),
            });
        }

        static void F(List<Knob> l, string group, string field, float min, float max, bool isInt = false)
        {
            var fi = typeof(RulesProfile).GetField(field);
            if (fi == null) throw new ArgumentException("RulesProfile has no field " + field);
            l.Add(new Knob
            {
                Key = field, Group = group, Min = min, Max = max, IsInt = isInt,
                Get = (p, m) => Convert.ToSingle(fi.GetValue(p)),
                Set = (p, m, v) => fi.SetValue(p, isInt ? (object)(int)Math.Round(v) : v),
            });
        }
    }
}
