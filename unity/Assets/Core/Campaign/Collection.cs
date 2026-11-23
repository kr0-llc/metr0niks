using System;

namespace Metr0niks.Core
{
    // The pilot's collections (GDD-D140 posters, GDD-D141 monsters, TDD-D45; all Proposed, built behind these defaults). The bit order
    // of SaveRecords.Posters and .Bestiary is fixed here: never reorder, only append (a reorder is a new resume code version).
    public static class Collection
    {
        /// The 14 cuts of ASSET-042 in BoardRefs.Cuts order (a Unity test pins it): bit i of Records.Posters is PosterIds[i]. The 8 State
        /// cuts come first, then the 6 megacorp ads (kr0 2026-11-20: "Mega Corp ads are propaganda and show up in collection").
        public static readonly string[] PosterIds =
        {
            "a-eye-crowd", "a-brick-hands", "a-many-hands", "a-gear-heart", "a-labor-tower", "a-officer-drones", "a-feeds-all", "f-eye-truss",
            "b-exec-smile", "b-grin", "b-helper-bot", "b-holo-doctor", "b-pill-pack", "b-umbrella-family",
        };
        public const int PosterCuts = 14;
        /// The State cuts are bits 0 .. StateCuts-1, the megacorp ads bits StateCuts .. PosterCuts-1 (the collection screen's two sections).
        public const int StateCuts = 8, AdCuts = PosterCuts - StateCuts;

        /// The discoverable monsters (GDD-D141): bit i of Records.Bestiary. A monster is filed when the pilot lands the killing blow on one
        /// (kr0 2026-11-20: "Monster needs a kill to count as discovered"). The Enforcer has lore but no unit, so it is not here yet.
        public const int Drone = 0, Walker = 1, Sniper = 2, Tick = 3, Bulwark = 4, Juggernaut = 5, Warden = 6;
        public static readonly string[] MonsterIds = { "drone", "walker", "sniper", "tick", "bulwark", "juggernaut", "warden" };
        public const int Monsters = 7;
        /// GDD-D190 (kr0, 2026-11-23): Bulwarks are off in every mission. The one switch (Hardlight's HlRoster.BulwarksOn reads it): the wave rows, Strike and
        /// Convoy garrisons, the Defector's Plans and the bestiary count skip the Bulwark while it is false. A Bulwark already filed stays filed.
        public static bool BulwarksOn = false;
        /// A monster the bestiary shows: every one, but an unfiled Bulwark while Bulwarks are off.
        public static bool MonsterShown(int bit, int filed) => bit != Bulwark || BulwarksOn || Has(filed, Bulwark);
        /// The bestiary's total ("MONSTERS n OF this"): 6 with Bulwarks off and none filed, else 7.
        public static int MonsterTotal(int filed) => Monsters - (MonsterShown(Bulwark, filed) ? 0 : 1);

        public const int PosterMaskAll = (1 << PosterCuts) - 1, MonsterMaskAll = (1 << Monsters) - 1;

        /// GDD-D144 (kr0 2026-11-20): the Safehouse chapel arts a pilot has seen, bit i of Records.Chapels. One today (ASSET-077, every
        /// Safehouse shows it); a district that adds its own Safehouse art appends an id here and maps its op in ChapelFor. The vows
        /// shown are Records.VowsSeen, a bit per Vows.All id. Both join the moment they are shown (Campaign.SeeSafehouse), not at a bank.
        public static readonly string[] ChapelIds = { "safehouse-chapel" };
        public const int ChapelArts = 1, ChapelMaskAll = (1 << ChapelArts) - 1;
        /// The chapel art an op's Safehouses show (every op shows art 0 today).
        public static int ChapelFor(int opId) => 0;

        /// GDD-D140: a new poster pays 10 in all; the tear's 1 is paid in the raid (HlTune.PropPay), these 9 at the bank (Campaign.BankExtract),
        /// once per cut per save. Hardlight's HlTune.PropNewPay reads it (PropPay + NewPosterBonus), so the number lives in one place.
        public const int NewPosterBonus = 9;

        /// GDD-D158 (5): the Stolen plans' weak-point lore, a page addition per Stops.Unit (bit i of Records.PlansLore), shown the first time the
        /// pilot acquires that type's plans and kept for good. Placeholder text keys until kr0 picks from
        /// content/text/_proposed/2026-11-21-stolen-plans-lore.candidates.yaml (the slots there use these ids).
        public static readonly string[] PlansLoreIds = { "police-walker", "bulwark", "rooftop-sniper", "riot-captain", "juggernaut", "riot-drone", "tick-drone", "warden" };
        public const int PlansLoreTypes = 8, PlansLoreMaskAll = (1 << PlansLoreTypes) - 1;   // = Stops.ExposedTypes, Stops.ExposedMaskAll (test-pinned)
        /// The lore text key of a unit type's Stolen plans page ("lore.plans.police-walker"), or null for an unknown type.
        public static string PlansLoreKey(int unit) => unit >= 0 && unit < PlansLoreIds.Length ? "lore.plans." + PlansLoreIds[unit] : null;
        /// True when this pilot has acquired the type's Stolen plans at least once (its lore shows on the monster page).
        public static bool HasPlansLore(SaveRecords r, int unit) => r != null && Has(r.PlansLore, unit);

        /// The poster index of a cut id, or -1 (an unknown id).
        public static int PosterIndex(string cutId) => cutId == null ? -1 : Array.IndexOf(PosterIds, cutId);

        public static int Count(int mask)
        {
            int n = 0; uint m = (uint)mask;
            while (m != 0) { m &= m - 1; n++; }
            return n;
        }

        public static bool Has(int mask, int bit) => bit >= 0 && bit < 32 && (mask & (1 << bit)) != 0;
    }
}
