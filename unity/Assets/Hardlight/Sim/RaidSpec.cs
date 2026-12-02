using Hardlight.Gen;
using Metr0niks.Core;

namespace Hardlight.Sim
{
    public enum RaidKind : byte { Uplink = 0, Strike = 1, Convoy = 2, Liberation = 3 }   // Liberation (GDD-D208): hold a zone through five waves (RaidLiberation)
    /// <summary>A district's signature rule (TDD-D37): None, or the Foundry's Furnace draft (the Heat wave numbers; Strike and Uplink raids only, never the Convoy).</summary>
    public enum RaidRule : byte { None = 0, FurnaceDraft = 1 }

    // What a Raid is: its kind, the district profile it runs on, the alert (the level scale, 1 to 5), the district's signature rule, its Uplink boss
    // and every mission tunable (TDD-D37). `new Raid(seed, ...)` builds the Uplink / Undercity spec at its level, and hashes as it always did.
    // The boss: Juggernaut leaves the rules' own boss table alone; Warden turns GDD-D133's switch on (RulesProfile.WardenUplink) when the rules lack it.
    public sealed class RaidSpec
    {
        public RaidKind Kind = RaidKind.Uplink;
        public ProfileId Profile = ProfileId.Undercity;
        public int Alert = 1;
        public RaidRule Rule = RaidRule.None;
        public BossKind Boss = BossKind.Juggernaut;
        /// <summary>GDD-D213: First Light's training beats (RaidTutorial) run before the waves. Only a solo Liberation trains (OpFlow.SpecFor sets it for a
        /// solo pilot's first First Light); never on the wire (WireBytes leaves it out: co-op never trains), hashed only when set.</summary>
        public bool Tutorial;
        /// <summary>GDD-D251 (kr0 2026-12-01): this raid is the First Light mission (op 1 step 0, solo or co-op, or its training): a Liberation of three waves and three
        /// zone segments, its mobs at 75 percent health (the Elite at full) and wave 3 at 75 percent of its mobs. Every other Liberation is as GDD-D208 made it.
        /// On the wire (the fifth spec byte); hashed only when set.</summary>
        public bool FirstLight;
        MissionTune tune = new MissionTune();
        public MissionTune Tune { get => tune; set { tune = value; hashed = false; } }   // read-only once a raid is built: the hash form below is computed once per spec
        bool hashed, tuneDefault; float[] tuneWire;

        public static RaidSpec Uplink(int alert = 1) => new RaidSpec { Alert = alert };
        /// <summary>The Foundry Belt's Convoy at an alert (op 2's first raid): the Furnace draft does not apply to it (FurnaceDraftOn).</summary>
        public static RaidSpec Convoy(int alert = 2) => new RaidSpec { Kind = RaidKind.Convoy, Profile = ProfileId.FoundryBelt, Alert = alert, Rule = RaidRule.FurnaceDraft };
        /// <summary>The Foundry Belt's Strike at an alert (op 2's third step): three guarded sites, the Furnace draft on.</summary>
        public static RaidSpec Strike(int alert = 2) => new RaidSpec { Kind = RaidKind.Strike, Profile = ProfileId.FoundryBelt, Alert = alert, Rule = RaidRule.FurnaceDraft };
        /// <summary>GDD-D208: Liberation on the Undercity at an alert: hold the map's zone through five waves (RaidLiberation). No rule, no boss.</summary>
        public static RaidSpec Liberation(int alert = 1) => new RaidSpec { Kind = RaidKind.Liberation, Alert = alert };
        /// <summary>GDD-D213: First Light as the tutorial: the Liberation at an alert with its training beats first.</summary>
        public static RaidSpec FirstLightTraining(int alert = 1) => new RaidSpec { Kind = RaidKind.Liberation, Alert = alert, Tutorial = true, FirstLight = true };
        /// <summary>kr0 2026-12-02: the First Light mission (op 1 step 0, StepKind.FirstLight) on the Liberation machinery: the hunt first (six State cameras and the patrol
        /// drones across the slums, RaidFirstLight), then three waves at the zone, then the extract. No training; OpFlow.SpecFor(c, s, solo) adds it for a solo first run.</summary>
        public static RaidSpec FirstLightMission(int alert = 1) => new RaidSpec { Kind = RaidKind.Liberation, Alert = alert, FirstLight = true };
        public RaidSpec With(System.Action<RaidSpec> edit) { var c = (RaidSpec)MemberwiseClone(); c.hashed = false; edit(c); return c; }

        /// <summary>True for the spec the old constructor builds (Uplink on the Undercity, no rule, the Juggernaut): it adds nothing to the hash or the wire.</summary>
        public bool IsPlain => Kind == RaidKind.Uplink && Profile == ProfileId.Undercity && Rule == RaidRule.None && Boss == BossKind.Juggernaut;

        /// <summary>Whether the Furnace draft applies in this raid: op 2's Strike and Uplink raids, never the Convoy (the Convoy runs at normal heat).</summary>
        public bool FurnaceDraftOn => Rule == RaidRule.FurnaceDraft && Kind != RaidKind.Convoy;

        /// <summary>The five bytes of the wire form (four enums and the FirstLight flag) (RaidSetup flag bit 3), so the Net assembly needs no reference to Gen.</summary>
        public byte[] WireBytes() => new[] { (byte)Kind, (byte)Profile, (byte)Rule, (byte)Boss, (byte)(FirstLight ? 1 : 0) };
        /// <summary>The spec those four bytes name, or null when one is out of range (a corrupt or newer message).</summary>
        public static RaidSpec FromWire(int alert, byte kind, byte profile, byte rule, byte boss, byte firstLight = 0)
        {
            if (kind > (byte)RaidKind.Liberation || profile < (byte)ProfileId.Undercity || profile > (byte)ProfileId.FoundryBelt || rule > (byte)RaidRule.FurnaceDraft || boss > (byte)BossKind.Warden || firstLight > 1) return null;
            return new RaidSpec { Alert = alert, Kind = (RaidKind)kind, Profile = (ProfileId)profile, Rule = (RaidRule)rule, Boss = (BossKind)boss, FirstLight = firstLight == 1 };
        }

        public void Hash(ref StateHasher h)
        {
            if (FirstLight) h.U(0x71F1);   // GDD-D251: nothing unless the spec is First Light
            if (Tutorial) h.U(0x7E7A);   // GDD-D213: nothing unless the spec trains, so every other spec hashes as before
            if (!IsPlain) { h.U(0x5BEC); h.U((ulong)Kind); h.U((ulong)Profile); h.U((ulong)Rule); h.U((ulong)Boss); }
            if (!hashed) { tuneDefault = tune.IsDefault; tuneWire = tuneDefault ? null : tune.ToArray(); hashed = true; }   // no reflection or boxing per tick
            if (!tuneDefault) { h.U(0x7E11); foreach (float f in tuneWire) h.F(f); }
        }
    }
}
