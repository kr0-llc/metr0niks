using System;

namespace Metr0niks.Core
{
    // The pilot's collections (GDD-D139 posters, GDD-D140 monsters, TDD-D45; all Proposed, built behind these defaults). The bit order
    // of SaveRecords.Posters and .Bestiary is fixed here: never reorder, only append (a reorder is a new resume code version).
    public static class Collection
    {
        /// The 8 State cuts of ASSET-042, in BoardRefs.Cuts order (a Unity test pins it): bit i of Records.Posters is PosterIds[i].
        public static readonly string[] PosterIds =
        {
            "a-eye-crowd", "a-brick-hands", "a-many-hands", "a-gear-heart", "a-labor-tower", "a-officer-drones", "a-feeds-all", "f-eye-truss",
        };
        public const int PosterCuts = 8;

        /// The discoverable monsters (GDD-D140): bit i of Records.Bestiary. The Enforcer has lore but no unit, so it is not here yet.
        public const int Drone = 0, Walker = 1, Sniper = 2, Tick = 3, Bulwark = 4, Juggernaut = 5, Warden = 6;
        public static readonly string[] MonsterIds = { "drone", "walker", "sniper", "tick", "bulwark", "juggernaut", "warden" };
        public const int Monsters = 7;

        public const int PosterMaskAll = (1 << PosterCuts) - 1, MonsterMaskAll = (1 << Monsters) - 1;

        /// GDD-D139: a new poster pays 10 in all; the tear's 1 is paid in the raid (HlTune.PropPay), these 9 at the bank (Campaign.BankExtract),
        /// once per cut per save. Hardlight's HlTune.PropNewPay reads it (PropPay + NewPosterBonus), so the number lives in one place.
        public const int NewPosterBonus = 9;

        /// The poster index of a cut id, or -1 (a megacorp cut, an unknown id).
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
