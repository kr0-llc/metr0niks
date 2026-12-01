using UnityEngine;

namespace SailOut
{
    // Overdrive (kr0 2026-12-01: an army maintenance droid gives it): the game's Overclock pod (GDD Pods and the salvage crate): for 15 s Bell-E fires 1.5 times as fast and hits 25% harder.
    // Readers multiply by these (1 when off): SoMech by Speed, SoBellE by FireRate and Damage. Owned by the droids workstream.
    public static class SoOverdrive
    {
        public static float Until;
        public static bool On => Time.time < Until;
        public static float Left => Mathf.Max(0f, Until - Time.time);
        public static float Speed => 1f;   // the game's Overclock does not change speed; kept as a hook
        public static float FireRate => On ? 1.5f : 1f;
        public static float Damage => On ? 1.25f : 1f;
        public static void Start(float seconds) { Until = Mathf.Max(Until, Time.time + seconds); }
    }
}
