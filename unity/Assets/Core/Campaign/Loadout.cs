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

        // The Netsight hand (netsight redesign, 2026-11-02): three of the five powers, by id (1 Blackout, 2 Structural mark,
        // 3 Ping, 4 Decoy, 5 Supply; the sim's Power enum; id 2 is retired and never cast). Slot keys 1 to 3 cast them. Default = Blackout, Decoy, Supply (see HandPowers).
        public const int HandSize = 3, PowerCount = 5;
        // QA fix round 1 (kr0): Structural mark (2) is gone and Ping (3) moved to the R key, outside the hand. The hand is Blackout, Decoy and Supply
        // (ids 1, 4, 5) until more powers exist; the ids keep their numbers. An old saved hand migrates through MigrateHand.
        public static readonly byte[] HandPowers = { 1, 4, 5 };
        public static bool InHandSet(int id) => id == 1 || id == 4 || id == 5;
        public static byte[] DefaultHand() => new byte[] { 1, 4, 5 };
        public static byte[] MigrateHand(byte[] old)
        {
            var res = new System.Collections.Generic.List<byte>();
            if (old != null) foreach (var b in old) if (InHandSet(b) && !res.Contains(b) && res.Count < HandSize) res.Add(b);
            foreach (var b in HandPowers) if (res.Count < HandSize && !res.Contains(b)) res.Add(b);   // a removed power is replaced by the next one not yet in hand
            return res.ToArray();
        }
        public byte[] Hand = DefaultHand();
        public static bool HandValid(byte[] h)
        {
            if (h == null || h.Length != HandSize) return false;
            for (int i = 0; i < HandSize; i++)
            {
                if (!InHandSet(h[i])) return false;
                for (int j = 0; j < i; j++) if (h[j] == h[i]) return false;
            }
            return true;
        }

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
            // The default hand adds nothing, so a loadout that never touched its hand hashes as it always did.
            if (HandValid(Hand) && (Hand[0] != 1 || Hand[1] != 4 || Hand[2] != 5)) { h.U(0xA7D); foreach (var b in Hand) h.U(b); }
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
        public bool Nanite;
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
                if (p.Nanite) s.Nanite = true;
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
