using System;
using System.Text;
using Hardlight.Sim;

namespace Hardlight.Dev
{
    // The Foundry hazards (slice 8, BOARD "Foundry hazards: plan"): list them, break the gallery's legs, topple the chimney, spill a pool, shift
    // the vents. Solo only (NetPolicy.Off): each one calls a sim entry point in RaidHazards.cs on the local raid. Registered by RegisterHazard
    // at the end of Register, so DevConsole.cs keeps one line.
    public sealed partial class DevConsole
    {
        void RegisterHazard()
        {
            Add("hazard", "[vats | chimney | pool | vent cue|jet|calm]", "the Foundry hazards: no args lists the vents (phase), vats, pools and the stack; vats breaks the gallery's legs; chimney topples the stack; pool spills one 10 m ahead; vent shifts every vent's clock to that phase", NetPolicy.Off, a => Hazard(a), taints: Taint.SoloRaid);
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
                    if (n == 0) throw new Exception("no gallery leg left to break (a Convoy's legs stand)");
                    return "broke " + n + " gallery leg" + (n == 1 ? "" : "s");
                }
                case "chimney":
                    if (!r.DevTopple(Ctx.Mech != null ? Ctx.Mech.Idx : -1)) throw new Exception("the stack is down or already falling");
                    return "the stack topples (creak " + F(r.Tune.ChimneyCreak) + " s, swing " + F(r.Tune.ChimneySwing) + " s)";
                case "pool":
                {
                    var p = r.DevPool(NeedMech());
                    return "pool " + p.Id + " at (" + F(p.CX) + ", " + F(p.CZ) + ") for " + F(p.Left) + " s";
                }
                case "vent":
                {
                    string ph = Arg(a, 2).ToLowerInvariant();
                    int n = ph == "calm" ? 0 : ph == "cue" ? 1 : ph == "jet" ? 2 : throw new Exception("vent cue|jet|calm");
                    if (r.Vents.Count == 0) throw new Exception("no vents on this district");
                    r.DevVentPhase(n);
                    return "vents shifted: group 0 starts its " + ph + " next tick";
                }
                default:
                    throw new Exception("hazard [vats | chimney | pool | vent cue|jet|calm]");
            }
        }

        static string HazardList(Raid r)
        {
            var sb = new StringBuilder();
            sb.Append("vents ").Append(r.Vents.Count).Append(':');
            foreach (var v in r.Vents) sb.Append(' ').Append(v.Id).Append(" g").Append(v.Group).Append(' ').Append(v.Phase == 2 ? "jet" : v.Phase == 1 ? "cue" : "calm").Append(' ').Append(F(v.Left)).Append('s');
            sb.Append("\nvats ").Append(r.VatCount).Append(':');
            for (int i = 0; i < r.VatCount; i++) sb.Append(' ').Append(i).Append(" (").Append(r.VatX(i)).Append(", ").Append(r.VatZ(i)).Append(')').Append(r.VatSpilled(i) ? " spilled" : "");
            sb.Append("\npools ").Append(r.Pools.Count).Append(':');
            foreach (var p in r.Pools) sb.Append(' ').Append(p.Id).Append(" (").Append(F(p.CX)).Append(", ").Append(F(p.CZ)).Append(") ").Append(F(p.Left)).Append('s');
            var D = r.District;
            sb.Append("\nstack: ").Append(!D.HasTopple ? "none" : D.ToppleStep < 0 ? (r.ChimneyCracked ? "cracked" : "standing") : D.ToppleStep == 0 ? "creaking " + F(D.ToppleT) + "s" : D.ToppleStep == 1 ? "swinging " + F(D.ToppleT) + "s" : "down");
            return sb.ToString();
        }
    }
}
