using System;
using System.Collections.Generic;
using System.Reflection;
using Hardlight.Sim;
using Metr0niks.Core;

namespace Hardlight.Lab
{
    // One slider: a number (or the AirDash flag) of a RulesProfile, with the range the panel offers.
    public sealed class Knob
    {
        public string Key, Group; public float Min, Max; public bool IsInt, IsFlag;
        public Func<RulesProfile, float> Get; public Action<RulesProfile, float> Set;
        public float Default => Get(RulesProfile.Default);
    }

    // The sliders (RulesProfile, step 1) and the greyed HlTune rows (step 2 turns them into sliders once the lead's tune knob exists).
    public static class LabKnobs
    {
        public static readonly string[] Groups = { "Movement", "Weapons", "Enemies", "Rules" };
        public static readonly IReadOnlyList<Knob> All = Build();

        // Read-only for now: HlTune consts the lab cannot change until a Raid takes an instance tune ("needs lead's tune knob").
        public static readonly (string Group, string[] Names)[] ReadOnly =
        {
            ("Movement", new[] { "MechSpeed", "MechAccelTime", "LegTurn", "TorsoTurn", "Gravity", "DashSpeed", "DashTime", "DashHeat", "JetVy", "JetTime", "JetGravity", "JetCooldown", "JetHeat", "JetPush" }),
            ("Weapons", new[] { "GunRate", "GunDmg", "GunSpread", "GunHeat", "GunRange", "PileDmg", "PileHeat", "PileReach", "PileCone", "PileRetract", "KnockTime", "StaggerTime" }),
            ("Enemies", new[] { "DroneHp", "DroneSpeed", "DroneFireEvery", "DroneWindUp", "DroneShotSpeed", "DroneShotDmg", "WalkerHp", "WalkerSpeed", "WalkerTell", "WalkerCharge", "WalkerChargeSpeed", "WalkerDmg", "EliteHp", "EliteDmg" }),
        };

        public static float TuneValue(string name) => Convert.ToSingle(typeof(HlTune).GetField(name, BindingFlags.Public | BindingFlags.Static).GetRawConstantValue());

        public static Knob Find(string key) { foreach (var k in All) if (k.Key == key) return k; return null; }

        static List<Knob> Build()
        {
            var l = new List<Knob>();
            // Movement
            F(l, "Movement", "DashCooldown", 0f, 4f); F(l, "Movement", "HeatDrain", 5f, 60f); F(l, "Movement", "HeatLockout", 0f, 8f);
            F(l, "Movement", "MechArmor", 20f, 1000f);
            l.Add(new Knob
            {
                Key = "AirDash", Group = "Movement", Min = 0, Max = 1, IsFlag = true,
                Get = p => p.Has(Features.AirDash) ? 1f : 0f,
                Set = (p, v) => p.Features = v >= 0.5f ? p.Features | Features.AirDash : p.Features & ~Features.AirDash,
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
                        Get = p => p.Waves[wi][ci], Set = (p, v) => p.Waves[wi][ci] = (int)Math.Round(v),
                    });
                }
            // Rules: scrap and the rest of the economy
            F(l, "Rules", "NormalKillScrap", 0f, 4f); F(l, "Rules", "PerfectKillScrap", 0f, 6f); F(l, "Rules", "CollapseKillBonus", 0f, 1f);
            F(l, "Rules", "ScrapMagnet", 0f, 40f); F(l, "Rules", "OvertimeScrap", 0f, 4f); F(l, "Rules", "ScrapStormMul", 1f, 3f);
            F(l, "Rules", "LvScrap", 0f, 1f); F(l, "Rules", "PodHeal", 0f, 1f); F(l, "Rules", "OverclockTime", 0f, 40f);
            return l;
        }

        static void F(List<Knob> l, string group, string field, float min, float max, bool isInt = false)
        {
            var fi = typeof(RulesProfile).GetField(field);
            if (fi == null) throw new ArgumentException("RulesProfile has no field " + field);
            l.Add(new Knob
            {
                Key = field, Group = group, Min = min, Max = max, IsInt = isInt,
                Get = p => Convert.ToSingle(fi.GetValue(p)),
                Set = (p, v) => fi.SetValue(p, isInt ? (object)(int)Math.Round(v) : v),
            });
        }
    }
}
