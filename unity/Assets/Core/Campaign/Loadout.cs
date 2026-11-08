using System;
using System.Collections.Generic;

namespace Metr0niks.Core
{
    // What one mech drops in with: the fitted part per slot, each part's wear and each weapon's Mk.
    public sealed class Loadout
    {
        public readonly string[] Fitted = (string[])Parts.Starter.Clone();
        public readonly Dictionary<string, float> Wear = new Dictionary<string, float>();
        public readonly Dictionary<string, int> Mk = new Dictionary<string, int>();

        // The Netsight hand (GDD-D79): three entries by power id (1 Blackout, 4 Decoy, 5 Supply; the sim's Power enum), 0 = empty slot.
        // Ping (3) is on R and never in the hand; id 2 is retired. Keys 1 and 2 cast slots 1 and 2; slot 3 and Supply are locked
        // until the open unlock rule exists, so the default is Blackout, Decoy and an empty third slot. Which slots are open and which
        // powers are unlocked is the save's business (CampaignSave.HandOpen, NetUnlocked); here only the shape is checked.
        public const int HandSize = 3, PowerCount = 5;
        public static readonly byte[] HandPowers = { 1, 4, 5 };
        public static bool InHandSet(int id) => id == 1 || id == 4 || id == 5;
        public static byte[] DefaultHand() => new byte[] { 1, 4, 0 };
        // The guard for a hand with a bad id or a repeat: keeps the good, first-seen entries in place, drops the rest to 0, then fills slots 1 and 2 from Blackout, Decoy.
        public static byte[] MigrateHand(byte[] old)
        {
            var res = new byte[HandSize];
            if (old != null)
                for (int i = 0; i < HandSize && i < old.Length; i++)
                    if (InHandSet(old[i]) && Array.IndexOf(res, old[i]) < 0) res[i] = old[i];
            foreach (byte b in new byte[] { 1, 4 })
            {
                if (Array.IndexOf(res, b) >= 0) continue;
                for (int i = 0; i < 2; i++) if (res[i] == 0) { res[i] = b; break; }
            }
            return res;
        }
        public byte[] Hand = DefaultHand();
        public static bool HandValid(byte[] h)
        {
            if (h == null || h.Length != HandSize) return false;
            for (int i = 0; i < HandSize; i++)
            {
                if (h[i] != 0 && !InHandSet(h[i])) return false;
                if (h[i] != 0) for (int j = 0; j < i; j++) if (h[j] == h[i]) return false;
            }
            return true;
        }

        // Each ability's level, Mk 1..3, indexed by power id (1, 3, 4, 5 used; the rest stay 1). Copied from the save; sent over the net.
        public readonly byte[] NetMk = { 1, 1, 1, 1, 1, 1 };
        // What a salvage crate could give this pilot: a bitmask of the items the save lacks (SalvageRules.Pool). The sim never reads the
        // save, so Campaign.ToLoadout fills it; Starter has none, so a raid without a campaign drops no crate. Hashed only when set.
        public ulong CratePool;
        public int NetMkOf(int id) => id >= 0 && id < NetMk.Length ? Math.Max(1, Math.Min(3, (int)NetMk[id])) : 1;
        bool AnyNetMk() { for (int i = 0; i < NetMk.Length; i++) if (NetMk[i] > 1) return true; return false; }

        public static Loadout Starter() => new Loadout();

        public float WearOf(string id) => id != null && !Parts.IsStarter(id) && Wear.TryGetValue(id, out var w) ? Math.Max(0, Math.Min(1, w)) : 0;
        public int MkOf(string id) => id != null && Mk.TryGetValue(id, out var m) ? Math.Max(1, Math.Min(3, m)) : 1;
        public MechStats Derive(RulesProfile rules) => MechStats.Of(this, rules);

        public ulong Hash()
        {
            var h = StateHasher.Start();
            foreach (var id in Fitted)
            {
                h.U((ulong)(id == null ? 0 : id.GetHashCodeStable()));
                h.F(WearOf(id)); h.U((ulong)MkOf(id));
            }
            // The default hand and Mk I abilities add nothing, so a loadout that never touched them hashes as it always did.
            if (HandValid(Hand) && (Hand[0] != 1 || Hand[1] != 4 || Hand[2] != 0)) { h.U(0xA7D); foreach (var b in Hand) h.U(b); }
            if (CratePool != 0) { h.U(0xA7F); h.U(CratePool); }
            if (AnyNetMk()) { h.U(0xA7E); for (int i = 0; i < NetMk.Length; i++) h.U((ulong)NetMkOf(i)); }
            return h.Value;
        }
    }

    static class StableHash
    {
        public static int GetHashCodeStable(this string s) { unchecked { int h = 23; foreach (char c in s) h = h * 31 + c; return h; } }
    }

    // The gameplay numbers a loadout gives, with the GDD formulas (sim.js statsOf / deriveStats): base power 100, armour
    // 100, speed 100, weight 60, heat 100; the starters bring weight to 100, so the starter build lands on the baselines.
    // A worn part gives (1 - wear) of each helpful change (power, armour, speed up; weight, heat down).
    public sealed class MechStats
    {
        public float Power, Armor, Speed, Weight, Heat;                 // the five stat bars
        public float MaxArmor, TopSpeedMul, AccelMul, LegTurnMul, TorsoTurnMul, DmgMul, AtbRate, Drain, HeatMul;
        public GunKind Gun; public HeavyKind Heavy; public ActiveKind Active;
        public bool Nanite, Uplink;
        public bool NoDash, Immune;
        public float Magnet, DashCooldown, DashHeatMul;
        public float GunUp = 1, HeavyUp = 1, ActiveUp = 1;              // Mk upgrades: +10% damage a level

        public const float StatMax = 200f, WeightDrag = 0.004f, Cool = 0.015f;

        public static MechStats Of(Loadout l, RulesProfile rules)
        {
            var s = new MechStats { Power = 100, Armor = 100, Speed = 100, Weight = 60, Heat = 100, Gun = GunKind.Minigun, Heavy = HeavyKind.Pile };
            float turn = 1, torso = 1, dash = 1, dashHeat = 1; bool magnet = false;
            for (int i = 0; i < l.Fitted.Length; i++)
            {
                var p = Parts.Get(l.Fitted[i]);
                if (p == null) continue;
                float w = l.WearOf(p.Id);
                s.Power += Worn(p.Power, 1, w); s.Armor += Worn(p.Armor, 1, w); s.Speed += Worn(p.Speed, 1, w);
                s.Weight += Worn(p.Weight, -1, w); s.Heat += Worn(p.Heat, -1, w);
                if (p.Gun.HasValue) { s.Gun = p.Gun.Value; s.GunUp = 1 + rules.UpgradeDmg * (l.MkOf(p.Id) - 1); }
                if (p.Heavy.HasValue) { s.Heavy = p.Heavy.Value; s.HeavyUp = 1 + rules.UpgradeDmg * (l.MkOf(p.Id) - 1); }
                if (p.Active != ActiveKind.None) { s.Active = p.Active; s.ActiveUp = 1 + rules.UpgradeDmg * (l.MkOf(p.Id) - 1); }
                if (p.Nanite) s.Nanite = true; if (p.Uplink) s.Uplink = true;
                if (p.NoDash) s.NoDash = true; if (p.Immune) s.Immune = true; if (p.Magnet) magnet = true;
                turn *= p.Turn; torso *= p.Torso; dash *= p.DashMul; dashHeat *= p.DashHeat;
            }
            float wf = 1f / (1f + (s.Weight - 100f) * WeightDrag);
            s.MaxArmor = (float)Math.Round(rules.MechArmor * s.Armor / 100f);
            s.TopSpeedMul = s.Speed / 100f * wf; s.AccelMul = s.TopSpeedMul;
            s.LegTurnMul = wf * turn; s.TorsoTurnMul = wf * turn * torso;
            s.DmgMul = s.Power / 100f; s.AtbRate = s.Power / 100f;
            s.Drain = rules.HeatDrain * Math.Max(0.4f, 1f + (100f - s.Heat) * Cool);
            s.HeatMul = 1f + (s.Heat - 100f) / (s.Heat > 100f ? 100f : 200f);
            s.Magnet = magnet ? rules.MagnetPartRange : rules.ScrapMagnet;
            s.DashCooldown = rules.DashCooldown * dash; s.DashHeatMul = dashHeat;
            return s;
        }

        static float Worn(float v, int helpSign, float wear) => wear > 0 && v * helpSign > 0 ? v * (1 - wear) : v;
    }
}
