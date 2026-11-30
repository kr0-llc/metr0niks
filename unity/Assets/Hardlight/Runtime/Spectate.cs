using Hardlight.Sim;

namespace Hardlight.Runtime
{
    // Co-op spectate (workstream G, GDD Co-op "Partner down and revive"): while my mech is down the camera follows my living partner instead
    // of a wreck or a black screen, and comes back to me the frame I am revived (the sim clears Dead). Pure: reads the Raid, never writes it.
    public static class Spectate
    {
        /// The mech this machine's camera follows: mine while it stands (or when nobody else does), else the first living partner.
        public static int Target(Raid raid, int local)
        {
            if (raid == null || local < 0 || local >= raid.Mechs.Count || !raid.Mechs[local].Dead) return local;
            for (int i = 0; i < raid.Mechs.Count; i++) if (i != local && !raid.Mechs[i].Dead) return i;
            return local;
        }

        public static bool Watching(Raid raid, int local) => Target(raid, local) != local;
    }

    // When the next revive check can bring a down mech back: at the end of a wave (the clears of waves 1 to 4), or never (from the
    // wave-4 clear on: the approach, wave 5, the charge and the prompt; GDD-D102 removed the Overtime check).
    // GDD-D228: an Uplink raid has no wave end; its revive check runs at each splice (RaidRelays.scheduleResponse), so its own word is Splice.
    public enum ReviveWhen : byte { WaveEnd, Never, Splice }

    // The revive lines (plain words, the next step; GDD Co-op "Partner down and revive"): the down banner, the short-wallet line and the
    // revived line, for whichever pilot reads them. Pure, so the EditMode tests read them.
    public static class ReviveText
    {
        public static ReviveWhen When(int wave, int waves, ExtractPhase phase)
        {
            if (wave < waves - 1 || (wave == waves - 1 && phase == ExtractPhase.Waves)) return ReviveWhen.WaveEnd;
            return ReviveWhen.Never;
        }

        public static ReviveWhen When(Raid r) => !r.Rules.ReviveAtClear ? ReviveWhen.Never   // GDD-D152: no revive unless a rule turns it on
            : r.Responses ? (r.Phase < ExtractPhase.Boss && r.RelaysNeeded > 0 ? ReviveWhen.Splice : ReviveWhen.Never)   // GDD-D228: the Uplink revives at a splice, never after the last
            : When(r.Wave, r.Rules.Waves.Length, r.Phase);   // GDD-D152: no revive unless a rule turns it on

        /// "REVIVE AT WAVE END: 44 SCRAP (HAS 31)": what brings the down mech back and how far the payer's wallet is from it.
        public static string Next(ReviveWhen when, int price, int has, bool convoy = false) => when switch
        {
            ReviveWhen.WaveEnd => $"REVIVE AT WAVE END: {price} SCRAP (HAS {has})",
            ReviveWhen.Splice => $"REVIVE AT THE NEXT SPLICE: {price} SCRAP (HAS {has})",
            _ => convoy ? "IF YOUR TEAM DELIVERS, YOU GO WITH IT" : "IF YOUR TEAM EXTRACTS, YOU GO WITH IT",
        };

        /// The banner over my screen while I am down and watching my partner.
        public static string Banner(string partner, ReviveWhen when, int price, int has, bool convoy = false) => $"DOWN · WATCHING {partner} · {Next(when, price, has, convoy)}";

        /// The line on my partner's card while they are down (I am the one who pays).
        public static string Card(ReviveWhen when, int price, int mine) => when switch
        {
            ReviveWhen.WaveEnd => $"REVIVE AT WAVE END: {price} (YOU HAVE {mine})",
            ReviveWhen.Splice => $"REVIVE AT THE NEXT SPLICE: {price} (YOU HAVE {mine})",
            _ => "DOWN",
        };

        /// ReviveShort (A the down mech, B the richest living mech, X its scrap, V the price): the line each pilot reads.
        public static string Short(in HlEvent e, int local, string downName, ReviveWhen when, bool convoy = false)
        {
            int price = (int)e.V, has = (int)e.X;
            if (e.A == local) return "NOT ENOUGH SCRAP · " + Next(when, price, has, convoy);
            if (e.B == local) return $"{downName} STAYS DOWN · REVIVE NEEDS {price} SCRAP (YOU HAVE {has})";
            return $"{downName} STAYS DOWN · REVIVE NEEDS {price} SCRAP";
        }

        /// Revived (A the revived mech, B the payer, V the price): the line each pilot reads.
        public static string Revived(in HlEvent e, int local, string revivedName, string payerName)
        {
            int price = (int)e.V;
            if (e.A == local) return $"BACK UP · {payerName} PAID {price} SCRAP";
            if (e.B == local) return $"{revivedName} IS BACK UP · YOU PAID {price} SCRAP";
            return $"{revivedName} IS BACK UP · {payerName} PAID {price} SCRAP";
        }
    }
}
