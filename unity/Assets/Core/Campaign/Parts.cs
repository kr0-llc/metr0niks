using System;
using System.Collections.Generic;

namespace Metr0niks.Core
{
    public enum Slot : byte { Core, ArmR, ArmL, Shoulder, Legs, Reactor }
    public enum Rarity : byte { Common, Rare, Epic }
    public enum GunKind : byte { Minigun, Shotgun }
    public enum HeavyKind : byte { Pile, Buster }

    // One garage part: the GDD's stat changes (sim.js PARTS, d) and its gameplay switches (hook). Prices are the GDD
    // cost x RulesProfile.PriceScale (Parts.Price). Mk2 is dropped (Cold-fusion beat it outright, M2 plan GF-5).
    public sealed class PartDef
    {
        public string Id, Name, Desc; public Slot Slot; public Rarity Rarity; public int Cost;
        public float Power, Armor, Speed, Weight, Heat;
        public GunKind? Gun; public HeavyKind? Heavy;
        public bool NoDash, Immune, Magnet;
        public float Turn = 1, Torso = 1, DashMul = 1, DashHeat = 1;
        public bool IsWeapon => Gun.HasValue || Heavy.HasValue;
    }

    public static class Parts
    {
        public static readonly PartDef[] All =
        {
            new PartDef { Id = "minigun", Name = "Minigun", Slot = Slot.ArmR, Rarity = Rarity.Common, Cost = 0, Weight = 14, Gun = GunKind.Minigun, Desc = "A fast stream of light rounds. Heats up quickly." },
            new PartDef { Id = "shotgun", Name = "Shotgun", Slot = Slot.ArmR, Rarity = Rarity.Rare, Cost = 25, Power = 10, Weight = 18, Heat = 15, Gun = GunKind.Shotgun, Desc = "Six pellets in a wide blast every 0.55 s. Brutal inside 30 m, weak past it, hot." },
            new PartDef { Id = "pile", Name = "Pile-bunker", Slot = Slot.ArmL, Rarity = Rarity.Common, Cost = 0, Weight = 14, Heavy = HeavyKind.Pile, Desc = "Melee spike on the ATB ring. Miss and it takes 1.5 s to retract." },
            new PartDef { Id = "buster", Name = "Bunker-buster", Slot = Slot.ArmL, Rarity = Rarity.Rare, Cost = 90, Power = 20, Weight = 34, Speed = -5, Heat = 10, Heavy = HeavyKind.Buster, Torso = 0.75f, Desc = "The ATB shot is a 70 damage shell that blasts a 6 m hole. Recoil shoves you back; the torso turns 25% slower." },
            new PartDef { Id = "cryo", Name = "Cryo-vent heatsink", Slot = Slot.Shoulder, Rarity = Rarity.Rare, Cost = 30, Weight = 8, Heat = -33, Desc = "Passive cooling: heat drains about 50% faster." },
            new PartDef { Id = "magnet", Name = "Salvage magnet", Slot = Slot.Shoulder, Rarity = Rarity.Common, Cost = 20, Weight = 6, Magnet = true, Desc = "Pulls scrap cubes in from 44 m." },
            new PartDef { Id = "jets", Name = "Jump-jets", Slot = Slot.Legs, Rarity = Rarity.Common, Cost = 0, Weight = 8, Desc = "Shift dashes, Space jets. Each adds heat." },
            new PartDef { Id = "strider", Name = "Strider servo-legs", Slot = Slot.Legs, Rarity = Rarity.Rare, Cost = 50, Armor = -10, Speed = 14, Weight = 2, DashMul = 0.55f, DashHeat = 0.5f, Desc = "Fast, light legs. The dash is back in 0.7 s for half the heat. Thinner armour." },
            new PartDef { Id = "treads", Name = "Siege treads", Slot = Slot.Legs, Rarity = Rarity.Rare, Cost = 70, Armor = 25, Speed = -8, Weight = 38, NoDash = true, Immune = true, Turn = 0.5f, Desc = "No dash or jet. Walkers can't shove you. Turns 2x slower, more armour." },
            new PartDef { Id = "composite", Name = "Composite frame", Slot = Slot.Core, Rarity = Rarity.Common, Cost = 15, Armor = -15, Speed = 10, Weight = -12, Desc = "Lighter and faster, with less armour." },
            new PartDef { Id = "slag", Name = "Ablative slag-plating", Slot = Slot.Core, Rarity = Rarity.Rare, Cost = 80, Armor = 60, Speed = -20, Weight = 40, Desc = "+60 max armour, about 30% slower." },
            new PartDef { Id = "mk1", Name = "Reactor Mk1", Slot = Slot.Reactor, Rarity = Rarity.Common, Cost = 0, Weight = 4, Desc = "The standard reactor." },
            new PartDef { Id = "mk3", Name = "Reactor Mk3", Slot = Slot.Reactor, Rarity = Rarity.Epic, Cost = 120, Power = 30, Speed = 12, Weight = 14, Heat = 22, Desc = "Top power and speed. Heavy, and it runs hot." },
            new PartDef { Id = "fusion", Name = "Cold-fusion cell", Slot = Slot.Reactor, Rarity = Rarity.Epic, Cost = 140, Power = 20, Speed = 6, Weight = 10, Heat = -12, Desc = "Nearly Mk3 power that runs cool." },
        };

        static Dictionary<string, PartDef> byId;
        public static PartDef Get(string id)
        {
            if (byId == null) { byId = new Dictionary<string, PartDef>(); foreach (var p in All) byId[p.Id] = p; }
            return id != null && byId.TryGetValue(id, out var d) ? d : null;
        }

        public static readonly string[] Starter = { null, "minigun", "pile", null, "jets", "mk1" };   // by Slot
        public static bool IsStarter(string id) { var p = Get(id); return p != null && Starter[(int)p.Slot] == id; }
        public static int SlotCount => 6;

        // Upgrade prices by rarity for Mk I -> II and Mk II -> III (GDD-D23), x PriceScale.
        public static int Price(PartDef p, RulesProfile rules) => (int)Math.Round(p.Cost * rules.PriceScale);

        public static int UpgradePrice(PartDef p, int mk, RulesProfile rules)
        {
            int[] c = p.Rarity == Rarity.Common ? new[] { 20, 40 } : p.Rarity == Rarity.Rare ? new[] { 35, 70 } : new[] { 60, 120 };
            return mk < 1 || mk > 2 ? 0 : (int)Math.Round(c[mk - 1] * rules.PriceScale);
        }

        // Repair All rate by rarity (GDD-D18): ceil(price x wear x rate).
        public static float RepairRate(Rarity r) => r == Rarity.Common ? 0.25f : r == Rarity.Rare ? 0.5f : 0.75f;
        public static int RepairPrice(PartDef p, float wear, RulesProfile rules) => wear <= 0 ? 0 : (int)Math.Ceiling(Price(p, rules) * (double)wear * RepairRate(p.Rarity) - 1e-4);
    }
}
