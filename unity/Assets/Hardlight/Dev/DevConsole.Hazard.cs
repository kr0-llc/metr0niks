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
            Add("hazard", "[vats | chimney | pool | trip ID]", "the hazards: no args lists the crew hazards (any mission, GDD-D206) and the Foundry's vats, pools and stack; trip ID trips a crew hazard by its map id (H3) or list number; vats brings the gallery's legs down as a charge would; chimney topples the stack; pool spills one 10 m ahead", NetPolicy.Off, a => Hazard(a), taints: Taint.SoloRaid);
        }

        string Hazard(string[] a)
        {
            var r = NeedRaid();
            string w = a.Length > 1 ? a[1].ToLowerInvariant() : "";
            if (w == "") return r.Level.Foundry == null ? CrewList(r) : CrewList(r) + "\n" + HazardList(r);
            if (w == "trip") return Trip(r, a.Length > 2 ? a[2] : "");
            if (r.Level.Foundry == null) throw new Exception("hazard " + w + " needs a Foundry Belt mission (try `strike`)");
            switch (w)
            {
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
                    throw new Exception("hazard [vats | chimney | pool | trip ID]");
            }
        }

        // The crew hazards of this raid (GDD-D206: Uplink, Sabotage or Convoy), by list number and map id.
        static string CrewList(Raid r)
        {
            var sb = new StringBuilder();
            sb.Append("crew hazards ").Append(r.Hazards.Count).Append(" (").Append(r.HazardGroupsFired).Append(" of ").Append(r.HazardGroups).Append(" fired):");
            for (int i = 0; i < r.Hazards.Count; i++)
            {
                var hz = r.Hazards[i];
                sb.Append("\n ").Append(i).Append(' ').Append(hz.Rec.Name.Length > 0 ? hz.Rec.Name : "#" + hz.Rec.Id).Append(' ').Append(hz.Rec.Kind.ToString().ToLowerInvariant())
                  .Append(" (").Append(F(hz.Rec.CX)).Append(", ").Append(F(hz.Rec.CY)).Append(", ").Append(F(hz.Rec.CZ)).Append(") ").Append(hz.State.ToString().ToLowerInvariant());
                if (hz.State == HazardState.Armed && hz.Hit > 0f) sb.Append(' ').Append(F(hz.Hit)).Append('/').Append(F(r.Tune.HazTripHits));
                if (hz.Kills > 0) sb.Append(" x").Append(hz.Kills);
            }
            return sb.ToString();
        }

        string Trip(Raid r, string id)
        {
            if (id.Length == 0) throw new Exception("hazard trip ID (a map id such as H3, or a list number)");
            int at = -1;
            for (int i = 0; i < r.Hazards.Count && at < 0; i++) if (string.Equals(r.Hazards[i].Rec.Name, id, StringComparison.OrdinalIgnoreCase)) at = i;
            if (at < 0 && int.TryParse(id, out int n) && n >= 0 && n < r.Hazards.Count) at = n;
            if (at < 0) throw new Exception("no crew hazard " + id + " in this mission (`hazard` lists them)");
            if (!r.DevTripHazard(at, Ctx.Mech != null ? Ctx.Mech.Idx : 0)) throw new Exception(id + " is " + r.Hazards[at].State.ToString().ToLowerInvariant() + ", not armed");
            return "tripped " + id + " (" + r.Hazards[at].Rec.Kind.ToString().ToLowerInvariant() + "); it fires in " + F(r.Tune.HazTell) + " s";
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
