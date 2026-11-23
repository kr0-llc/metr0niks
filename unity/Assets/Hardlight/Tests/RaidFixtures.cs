using Hardlight.Sim;
using Metr0niks.Core;

namespace Hardlight.Tests
{
    // The helpers every raid test file used to copy. A test file that needs another shape keeps its own: a member of the class
    // hides these (`using static Hardlight.Tests.RaidFixtures;`).
    public static class RaidFixtures
    {
        /// GDD-D152 turned the revive at wave clears off; the revive tests build their raids with it on, so the rule path stays tested for a future rare revive item.
        public static readonly RulesProfile ReviveOn = RulesProfile.Default.With(p => p.ReviveAtClear = true);

        /// GDD-D190 turned Bulwarks off in every mission; a test of a Bulwark rule runs its body with the switch on and restores it, so the rule path stays tested.
        public static void WithBulwarks(System.Action body)
        {
            bool was = HlRoster.BulwarksOn; HlRoster.BulwarksOn = true;
            try { body(); } finally { HlRoster.BulwarksOn = was; }
        }

        /// A raid with no waves, `players` mechs, the default seed.
        public static Raid Quiet(int players = 1) => new Raid(HlTune.Seed, players, waves: false);

        /// Idle input for a mech: stand still (or move by mx, mz), aim 40 m straight ahead at eye height, with the buttons held.
        public static PilotInput Idle(Mech m, byte b = 0, float mx = 0, float mz = 0)
        {
            Raid.Forward(m.Aim, out float fx, out float fz);
            return PilotInput.Make(mx, mz, m.X + fx * 40, m.Y + HlTune.EyeHeight, m.Z + fz * 40, b);
        }

        /// A drone placed by hand: it never fires (Cd 99) and never staggers back (Stag 100).
        public static Enemy Drone(int id, float x, float y, float z, float hp = HlTune.DroneHp) =>
            new Enemy { Id = id, Kind = EnemyKind.Drone, X = x, Y = y, Z = z, Hp = hp, MaxHp = hp, R = HlTune.DroneRadius, H = 2, Cd = 99, Stag = 100 };
    }
}
