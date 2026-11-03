using System.Collections.Generic;
using Metr0niks.Core;

namespace Hardlight.Runtime
{
    // The garage's words for a part (plan A2, item 1 to 6): its one verb, its lanes, what it costs, where it comes from and
    // whether it is on sale yet. Pure text, no engine calls, so an EditMode test reads it.
    public static class ItemInfo
    {
        public static string LaneText(Lanes lanes)
        {
            if (lanes == Lanes.None) return "none";
            var l = new List<string>();
            if ((lanes & Lanes.Heat) != 0) l.Add("Heat");
            if ((lanes & Lanes.Timing) != 0) l.Add("Timing");
            if ((lanes & Lanes.City) != 0) l.Add("City");
            if ((lanes & Lanes.Swarm) != 0) l.Add("Swarm");
            if ((lanes & Lanes.Netsight) != 0) l.Add("Netsight");
            return string.Join(" / ", l);
        }

        // "Shop from level 2", "Blueprint: extract level 3", "Salvage crate (the Elite carries one)".
        public static string SourceText(PartDef p, RulesProfile rules)
        {
            int lv = System.Math.Min(p.SourceLevel, rules.MaxLevel);
            switch (p.Source)
            {
                case PartSource.Blueprint: return $"Blueprint: extract level {lv}";
                case PartSource.Crate: return "Salvage crate: the Elite carries one a raid";
                default: return lv <= 1 ? "Shop" : $"Shop from level {lv}";
            }
        }

        // The garage text for the selected part. `unlocked` false adds the lock line.
        public static string Describe(PartDef p, Campaign c)
        {
            var rules = c.Rules;
            string s = $"<b>{p.Name}</b>: {p.Desc}";
            if (!string.IsNullOrEmpty(p.Verb)) s += $"\n<color=#ff4f9a>{p.Verb}</color>";
            if (Parts.IsStarter(p.Id)) return s;
            s += $"\nLane: {LaneText(p.Lanes)}   ·   {p.Rarity}, {Parts.Price(p, rules)} scrap   ·   {SourceText(p, rules)}";
            if (!c.Unlocked(p.Id)) s += "\n<color=#ffb347>LOCKED: " + SourceText(p, rules) + "</color>";
            return s;
        }
    }
}
