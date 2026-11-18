using System.Collections.Generic;
using Hardlight.Sim;
using Metr0niks.Core;

namespace Hardlight.Lab
{
    // The Frame section (Lab redesign L2): a part list per Loadout slot; picking a part refits the mech live through Raid.DevSetLoadout
    // (armour keeps its fraction). Engine-free so it can be tested.
    public static class LabFrame
    {
        public static readonly string[] SlotNames = { "Core", "Right arm", "Left arm", "Shoulder", "Legs", "Reactor" };   // by Slot

        // The parts that fit a slot, starter first; a slot the starter leaves empty (core, shoulder) also offers "none" (null) first.
        public static List<string> Options(Slot s)
        {
            var l = new List<string>();
            string starter = Parts.Starter[(int)s];
            if (starter == null) l.Add(null); else l.Add(starter);
            foreach (var p in Parts.All) if (p.Slot == s && p.Id != starter) l.Add(p.Id);
            return l;
        }

        public static string Label(string id) => id == null ? "none" : Parts.Get(id)?.Name ?? id;

        // A copy of l with one slot changed (wear, Mk, hand and the Netsight Mks kept).
        public static Loadout With(Loadout l, Slot s, string id)
        {
            var c = new Loadout();
            for (int i = 0; i < c.Fitted.Length; i++) c.Fitted[i] = l.Fitted[i];
            foreach (var kv in l.Wear) c.Wear[kv.Key] = kv.Value;
            foreach (var kv in l.Mk) c.Mk[kv.Key] = kv.Value;
            c.Hand = (byte[])l.Hand.Clone();
            for (int i = 0; i < c.NetMk.Length; i++) c.NetMk[i] = l.NetMk[i];
            c.CratePool = l.CratePool;
            c.Fitted[(int)s] = id;
            return c;
        }

        public static void Refit(Raid r, int mech, Slot s, string id)
        {
            if (r == null || mech < 0 || mech >= r.Mechs.Count) return;
            var m = r.Mechs[mech];
            r.DevSetLoadout(m, With(m.Loadout, s, id));
        }
    }
}
