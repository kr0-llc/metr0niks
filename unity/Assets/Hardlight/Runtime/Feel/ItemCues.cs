using Hardlight.Sim;
using Metr0niks.Core;

namespace Hardlight.Runtime.Feel
{
    // The event-to-cue map for Pack A (plan A2, item 3: each part has a fire effect). Pure, like FeelCues, which hands it the
    // events it does not know: the plasma and rail shots (HlEv.Shot with V 2 and 3) and the item events. Proportional by design:
    // the plasma is a quiet buzz at 14 a second, the rail and a mortar landing are loud.
    public static class ItemCues
    {
        public static Cue Shot(in HlEvent e)
        {
            bool hit = e.B != 0, rail = e.V >= 3f;
            if (rail)
                return new Cue { Sound = Sfx.RailShot, Volume = 0.95f, Pitch = 1f, Burst = hit ? Burst.Sparks : Burst.None, Count = 10, Trauma = 0.3f, Punch = -2.5f, World = true, Gap = 0.25f };
            return new Cue { Sound = Sfx.PlasmaBeam, Volume = 0.3f, Pitch = 1f, Burst = e.B == 2 ? Burst.Chips : hit ? Burst.Sparks : Burst.None, Count = 3, Trauma = 0.015f, World = true, Gap = 0.06f };
        }

        public enum CrateKind : byte { Part, Supply, Slot }

        // Which sort of item a crate gave (SalvageRules codes: 1..N a part, 100 Supply, 101 the third slot): picks the tint and the chime.
        public static CrateKind CrateClass(int item) => item == SalvageRules.SupplyItem ? CrateKind.Supply : item == SalvageRules.Slot3Item ? CrateKind.Slot : CrateKind.Part;

        public static Cue For(in HlEvent e)
        {
            switch (e.Type)
            {
                case HlEv.MortarLaunch: return new Cue { Sound = Sfx.MortarLaunch, Volume = 0.85f, Pitch = e.B == 0 ? 1f : 0.92f, Trauma = 0.16f, World = true };
                case HlEv.MortarImpact: return new Cue { Sound = Sfx.MortarBoom, Volume = 1f, Pitch = e.B == 0 ? 1f : 0.9f, Trauma = 0.42f, HitStop = 0.04f, World = true };
                case HlEv.VentDump: return new Cue { Sound = Sfx.VentBlast, Volume = 0.9f, Pitch = 1f, Trauma = 0.1f, Flash = e.B == 1 ? 0.3f : 0.15f, Punch = 3f };
                case HlEv.WinchHook:
                    if (e.B == 4) return new Cue { Sound = Sfx.WinchTear, Volume = 1f, Pitch = 1f, Trauma = 0.5f, HitStop = 0.07f, Punch = -5f, Flash = 0.5f, World = true };
                    return new Cue { Sound = Sfx.WinchFire, Volume = e.B == 0 ? 0.45f : 0.85f, Pitch = e.B == 0 ? 0.8f : 1f, Trauma = e.B == 0 ? 0.04f : 0.18f, World = true };
                case HlEv.NaniteRepair: return new Cue { Sound = Sfx.NaniteTick, Volume = e.B == 1 ? 0.45f : 0.28f, Pitch = 1f, Gap = 0.4f };
                case HlEv.CrateDropped: return new Cue { Sound = Sfx.Land, Volume = 0.7f, Pitch = 0.8f, Trauma = 0.12f, World = true };
                // the grab is a short thump; the reveal that follows it is the chime, higher for a Netsight item than for a part (GDD-D88)
                case HlEv.CratePicked: return new Cue { Sound = Sfx.Land, Volume = 0.45f, Pitch = 1.3f, Trauma = 0.05f, Punch = -1.5f };
                case HlEv.CrateOpened: return new Cue { Sound = Sfx.CratePick, Volume = 0.9f, Pitch = CrateClass(e.B) == CrateKind.Part ? 1f : 1.25f, Flash = 0.25f, Punch = -2f };
                case HlEv.CrateLost: return new Cue { Sound = Sfx.Denied, Volume = 0.3f, Pitch = 0.6f, World = true, Gap = 0.3f };
                case HlEv.BeamReady: return new Cue { Sound = Sfx.Ping, Volume = 0.45f, Pitch = 1.7f };            // the cutter's meter is full: a high tick
                case HlEv.BeamOff: return e.B == 1 ? new Cue { Sound = Sfx.Denied, Volume = 0.4f, Pitch = 0.7f } : default;   // it ran dry
                case HlEv.AbilityReady: return new Cue { Sound = Sfx.Ping, Volume = 0.4f, Pitch = 1.3f };
                case HlEv.AbilityDenied: return new Cue { Sound = Sfx.Denied, Volume = 0.4f, Pitch = e.B == 2 ? 0.8f : 1f, Gap = 0.2f };
                // Blackout (GDD-D76): a power-down groan as the lamp goes, a bright chime on the reboot, a heavy thud for a drone that lands dead
                case HlEv.EnemyOff: return new Cue { Sound = Sfx.Denied, Volume = 0.35f, Pitch = 0.55f, World = true, Gap = 0.1f };
                case HlEv.EnemyOn: return new Cue { Sound = Sfx.Ping, Volume = 0.4f, Pitch = 1.9f, World = true, Gap = 0.1f };
                case HlEv.DroneDown: return new Cue { Sound = Sfx.Land, Volume = 0.85f, Pitch = 0.7f, Trauma = 0.22f, World = true };
                default: return RosterCues.For(e);
            }
        }
    }
}
