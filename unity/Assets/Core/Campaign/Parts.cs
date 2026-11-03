using System;
using System.Collections.Generic;

namespace Metr0niks.Core
{
    public enum Slot : byte { Core, ArmR, ArmL, Shoulder, Legs, Reactor }
    public enum Rarity : byte { Common, Rare, Epic }
    public enum GunKind : byte { Minigun, Shotgun, Rail = 3 }                     // Arm-R, the light gun (Plasma left for the heavy slot, 2026-11-02)
    public enum HeavyKind : byte { Pile, Buster, Winch, Plasma }                  // Arm-L, the heavy (RMB); Plasma is a held beam on an energy meter, no ATB ring
    public enum ActiveKind : byte { None, Mortar, FlashVent }          // the shoulder's Q
    public enum PartSource : byte { Shop, Blueprint, Crate }            // how a part reaches the garage (plan A2, item 6)
    // Five synergy lanes (plan A2, item 4): a build leans on three or more parts of one lane.
    [Flags] public enum Lanes : byte { None = 0, Heat = 1, Timing = 2, City = 4, Swarm = 8, Netsight = 16 }

    // One garage part: the GDD's stat changes (sim.js PARTS, d) and its gameplay switches (hook). Prices are the GDD
    // cost x RulesProfile.PriceScale (Parts.Price). Reactor Mk2 is back as a cheap rare (Pack A): 60 against the
    // Cold-fusion cell's 140. Source and SourceLevel: Shop = on sale once the highest level reached is SourceLevel;
    // Blueprint = on sale once level SourceLevel has been extracted (GDD-D42); Crate = only after the Elite's salvage crate
    // has carried it out of a raid (Campaign.Unlocked). Verb is the one line the garage shows.
    public sealed class PartDef
    {
        public string Id, Name, Desc, Verb; public Slot Slot; public Rarity Rarity; public int Cost;
        public float Power, Armor, Speed, Weight, Heat;
        public GunKind? Gun; public HeavyKind? Heavy; public ActiveKind Active;
        public bool NoDash, Immune, Magnet, Nanite;
        public float Turn = 1, Torso = 1, DashMul = 1, DashHeat = 1;
        public PartSource Source = PartSource.Shop; public int SourceLevel = 1; public Lanes Lanes;
        public bool IsWeapon => Gun.HasValue || Heavy.HasValue || Active != ActiveKind.None;
    }

    public static class Parts
    {
        public static readonly PartDef[] All =
        {
            new PartDef { Id = "minigun", Name = "Minigun", Slot = Slot.ArmR, Rarity = Rarity.Common, Cost = 0, Weight = 14, Gun = GunKind.Minigun, Desc = "A fast stream of light rounds. Heats up quickly." },
            new PartDef { Id = "shotgun", Name = "Shotgun", Slot = Slot.ArmR, Rarity = Rarity.Rare, Cost = 25, Power = 10, Weight = 18, Heat = 15, Gun = GunKind.Shotgun, Lanes = Lanes.Swarm, Desc = "Six pellets in a wide blast every 0.55 s. Brutal inside 30 m, weak past it, hot." },
            new PartDef { Id = "plasma", Name = "Plasma cutter", Slot = Slot.ArmL, Rarity = Rarity.Rare, Cost = 45, Power = 5, Weight = 12, Heat = 20, Heavy = HeavyKind.Plasma, Lanes = Lanes.City, Verb = "Hold right click to cut a pillar down in about a second", Desc = "Heavy arm: hold RMB for a beam, 14 hits a second, 3.2 damage, short range. Ignores loader armour and does four times the structure damage. About 4 s of energy, then a lockout until it recharges; no ATB ring while it is fitted." },
            new PartDef { Id = "rail", Name = "Rail rifle", Slot = Slot.ArmR, Rarity = Rarity.Epic, Cost = 110, Power = 15, Weight = 22, Speed = -4, Heat = 15, Gun = GunKind.Rail, Source = PartSource.Blueprint, SourceLevel = 3, Lanes = Lanes.Timing | Lanes.Swarm, Verb = "Line them up: one slug through every enemy in the line", Desc = "One 34 damage slug every 1.1 s through every enemy in line and up to 3 voxels. Full damage to loaders. 24 heat a shot." },
            new PartDef { Id = "pile", Name = "Pile-bunker", Slot = Slot.ArmL, Rarity = Rarity.Common, Cost = 0, Weight = 14, Heavy = HeavyKind.Pile, Lanes = Lanes.Timing, Desc = "Melee spike on the ATB ring. Miss and it takes 1.5 s to retract." },
            new PartDef { Id = "buster", Name = "Bunker-buster", Slot = Slot.ArmL, Rarity = Rarity.Rare, Cost = 90, Power = 20, Weight = 34, Speed = -5, Heat = 10, Heavy = HeavyKind.Buster, Torso = 0.75f, Lanes = Lanes.City, Desc = "The ATB shot is a 70 damage shell that blasts a 6 m hole. Recoil shoves you back; the torso turns 25% slower." },
            new PartDef { Id = "winch", Name = "Industrial mag-winch", Slot = Slot.ArmL, Rarity = Rarity.Rare, Cost = 55, Weight = 16, Heavy = HeavyKind.Winch, Source = PartSource.Blueprint, SourceLevel = 2, Lanes = Lanes.Timing | Lanes.City, Verb = "Reel a drone into your guns; a Perfect rips a pillar's base out", Desc = "ATB cable, 8 m (10 m on a Perfect), 20 damage: reels drones in, tears a pillar's base out on a Perfect. A wall or a walker reels you in instead." },
            new PartDef { Id = "cryo", Name = "Cryo-vent heatsink", Slot = Slot.Shoulder, Rarity = Rarity.Rare, Cost = 30, Weight = 8, Heat = -33, Lanes = Lanes.Heat, Desc = "Passive cooling: heat drains about 50% faster." },
            new PartDef { Id = "mortar", Name = "Twin-pod siege mortar", Slot = Slot.Shoulder, Rarity = Rarity.Epic, Cost = 100, Power = 5, Weight = 24, Speed = -4, Active = ActiveKind.Mortar, Source = PartSource.Blueprint, SourceLevel = 3, Lanes = Lanes.City | Lanes.Swarm, Verb = "Q: two shells on the cursor, then take the street down", Desc = "Q lobs two shells onto the cursor every 7 s: 30 damage at the centre falling to 15 at the edge of the splash, and each blasts a 3x3x3 hole. Range 4 to 14 m; 18 heat." },
            new PartDef { Id = "vent", Name = "Cryo flash-vent", Slot = Slot.Shoulder, Rarity = Rarity.Rare, Cost = 40, Weight = 10, Heat = -15, Active = ActiveKind.FlashVent, Lanes = Lanes.Heat | Lanes.Swarm, Verb = "Q: dump all heat, even in a lockout, and freeze the crowd around you", Desc = "Q dumps all heat, even in a lockout, and slows enemies within 4 m to 40% speed for 3 s (8 damage). 10 s recharge; no passive weapon." },
            new PartDef { Id = "magnet", Name = "Salvage magnet", Slot = Slot.Shoulder, Rarity = Rarity.Common, Cost = 20, Weight = 6, Magnet = true, Desc = "Pulls scrap cubes in from 44 m." },
            new PartDef { Id = "jets", Name = "Jump-jets", Slot = Slot.Legs, Rarity = Rarity.Common, Cost = 0, Weight = 8, Desc = "Shift dashes, Space jets. Each adds heat." },
            new PartDef { Id = "strider", Name = "Strider servo-legs", Slot = Slot.Legs, Rarity = Rarity.Rare, Cost = 50, Armor = -10, Speed = 14, Weight = 2, DashMul = 0.55f, DashHeat = 0.5f, Desc = "Fast, light legs. The dash is back in 0.7 s for half the heat. Thinner armour." },
            new PartDef { Id = "treads", Name = "Siege treads", Slot = Slot.Legs, Rarity = Rarity.Rare, Cost = 70, Armor = 25, Speed = -8, Weight = 38, NoDash = true, Immune = true, Turn = 0.5f, Desc = "No dash or jet. Walkers can't shove you. Turns 2x slower, more armour." },
            new PartDef { Id = "composite", Name = "Composite frame", Slot = Slot.Core, Rarity = Rarity.Common, Cost = 15, Armor = -15, Speed = 10, Weight = -12, Desc = "Lighter and faster, with less armour." },
            new PartDef { Id = "slag", Name = "Ablative slag-plating", Slot = Slot.Core, Rarity = Rarity.Rare, Cost = 80, Armor = 60, Speed = -20, Weight = 40, Desc = "+60 max armour, about 30% slower." },
            new PartDef { Id = "nanite", Name = "Nanite repair core", Slot = Slot.Core, Rarity = Rarity.Epic, Cost = 95, Weight = 10, Heat = 8, Nanite = true, Source = PartSource.Crate, Lanes = Lanes.Heat, Verb = "Stay out of the fight for 3 s and the armour grows back", Desc = "After 3 s without damage, repairs 2 armour per second." },
            new PartDef { Id = "mk1", Name = "Reactor Mk1", Slot = Slot.Reactor, Rarity = Rarity.Common, Cost = 0, Weight = 4, Desc = "The standard reactor." },
            new PartDef { Id = "mk2", Name = "Reactor Mk2", Slot = Slot.Reactor, Rarity = Rarity.Rare, Cost = 60, Power = 15, Speed = 6, Weight = 8, Heat = 10, SourceLevel = 2, Lanes = Lanes.Heat | Lanes.Timing, Verb = "More power and a faster ATB: the heavy comes round sooner", Desc = "Power +15 shortens the ATB fill and raises every weapon's damage. Runs hotter." },
            new PartDef { Id = "mk3", Name = "Reactor Mk3", Slot = Slot.Reactor, Rarity = Rarity.Epic, Cost = 120, Power = 30, Speed = 12, Weight = 14, Heat = 22, Lanes = Lanes.Heat, Desc = "Top power and speed. Heavy, and it runs hot." },
            new PartDef { Id = "fusion", Name = "Cold-fusion cell", Slot = Slot.Reactor, Rarity = Rarity.Epic, Cost = 140, Power = 20, Speed = 6, Weight = 10, Heat = -12, Lanes = Lanes.Heat, Desc = "Nearly Mk3 power that runs cool." },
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

        public static int IndexOf(string id) { for (int i = 0; i < All.Length; i++) if (All[i].Id == id) return i; return -1; }

        // The parts a source hands out, in table order (the Elite's salvage crate picks from OfSource(Crate)).
        public static List<PartDef> OfSource(PartSource src)
        {
            var l = new List<PartDef>();
            foreach (var p in All) if (p.Source == src && !IsStarter(p.Id)) l.Add(p);
            return l;
        }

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
