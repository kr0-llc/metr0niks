using System.Collections.Generic;
using Metr0niks.Core;

namespace Hardlight.Runtime
{
    // The garage's words for a part (plan A2, item 1 to 6): its one verb, its lanes, what it costs (every part is on sale from level 1, GDD-D88). Pure text, no engine calls, so an EditMode test reads it.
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

        public const string CrateGives = "a salvage crate can give it";

        // The salvage crate's item in words (SalvageRules code): a part's name, "Supply (Netsight)", "the third Netsight slot".
        public static string ItemName(int item) => SalvageRules.IsPart(item) ? Parts.All[item - 1].Name : item == SalvageRules.SupplyItem ? "Supply (Netsight)" : item == SalvageRules.Slot3Item ? "the third Netsight slot" : "nothing";

        // The garage text for the selected part.
        public static string Describe(PartDef p, Campaign c)
        {
            var rules = c.Rules;
            string s = $"<b>{p.Name}</b>: {p.Desc}";
            if (!string.IsNullOrEmpty(p.Verb)) s += $"\n<color=#ff4f9a>{p.Verb}</color>";
            if (Parts.IsStarter(p.Id)) return s;
            s += $"\nLane: {LaneText(p.Lanes)}   ·   {p.Rarity}, {Parts.Price(p, rules)} scrap";
            return s;
        }
    }
}
