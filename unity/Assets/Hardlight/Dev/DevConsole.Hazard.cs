using System;
using System.Text;
using Hardlight.Sim;

namespace Hardlight.Dev
{
    // The Foundry hazards (slice 8, BOARD "Foundry hazards: plan"): list them, bring the gallery's legs down, topple the chimney, spill a pool
    // (steam was dropped, GDD-D163). Solo only (NetPolicy.Off): each one calls a sim entry point in RaidHazards.cs on the local raid. Registered by RegisterHazard
    // at the end of Register, so DevConsole.cs keeps one line.
    public sealed partial class DevConsole
    {
        void RegisterHazard()
        {
            Add("hazard", "[vats | chimney | pool]", "the Foundry hazards: no args lists the vats, pools and the stack; vats brings the gallery's legs down as a charge would; chimney topples the stack; pool spills one 10 m ahead", NetPolicy.Off, a => Hazard(a), taints: Taint.SoloRaid);
        }

        string Hazard(string[] a)
        {
            var r = NeedRaid();
            if (r.Level.Foundry == null) throw new Exception("hazard needs a Foundry Belt mission (try `strike`)");
            string w = a.Length > 1 ? a[1].ToLowerInvariant() : "";
            switch (w)
            {
                case "":
                    return HazardList(r);
                case "vats":
                {
                    int n = r.DevBreakGallery(Ctx.Mech != null ? Ctx.Mech.Idx : -1);
                    if (n == 0) throw new Exception("no gallery leg left standing");
                    return "brought down " + n + " gallery leg" + (n == 1 ? "" : "s");
                }
                case "chimney":
                    if (!r.DevTopple(Ctx.Mech != null ? Ctx.Mech.Idx : -1)) throw new Exception("the stack is down or already falling");
                    return "the stack topples (creak " + F(r.Tune.ChimneyCreak) + " s, swing " + F(r.Tune.ChimneySwing) + " s)";
                case "pool":
                {
                    var p = r.DevPool(NeedMech());
                    return "pool " + p.Id + " at (" + F(p.CX) + ", " + F(p.CZ) + ") for " + F(p.Left) + " s";
                }
                default:
                    throw new Exception("hazard [vats | chimney | pool]");
            }
        }

        static string HazardList(Raid r)
        {
            var sb = new StringBuilder();
            sb.Append("vats ").Append(r.VatCount).Append(':');
            for (int i = 0; i < r.VatCount; i++) sb.Append(' ').Append(i).Append(" (").Append(r.VatX(i)).Append(", ").Append(r.VatZ(i)).Append(')').Append(r.VatSpilled(i) ? " spilled" : "");
            sb.Append("\npools ").Append(r.Pools.Count).Append(':');
            foreach (var p in r.Pools) sb.Append(' ').Append(p.Id).Append(" (").Append(F(p.CX)).Append(", ").Append(F(p.CZ)).Append(") ").Append(F(p.Left)).Append('s');
            var D = r.District;
            sb.Append("\nstack: ").Append(!D.HasTopple ? "none" : D.ToppleStep < 0 ? (r.ChimneyCracked ? "cracked" : "standing") : D.ToppleStep == 0 ? "creaking " + F(D.ToppleT) + "s" : D.ToppleStep == 1 ? "swinging " + F(D.ToppleT) + "s" : "down");
            return sb.ToString();
        }
    }
}
