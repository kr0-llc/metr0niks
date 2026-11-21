using Metr0niks.Core;

namespace Hardlight.Sim
{
    public sealed partial class Raid
    {
        /// <summary>Heat and the ATB run at the Heat wave's numbers: the level's Heat wave condition, or the Foundry's Furnace draft (RaidSpec.Rule; Strike and Uplink raids of op 2, never the Convoy).</summary>
        public bool HeatWaveOn => Has(Condition.HeatWave) || Spec.FurnaceDraftOn;

        // The kind's own rules, once a tick (TDD-D37). The Uplink is today's: the waves, then the approach, the activation and the charge.
        // The Strike (RaidStrike) and the Convoy (RaidConvoy) are their slices' to fill. Then the hazards, in every kind.
        void updateObjective(float dt, PilotInput[] inputs)
        {
            switch (Spec.Kind)
            {
                case RaidKind.Strike: updateStrike(dt, inputs); break;
                case RaidKind.Convoy: updateConvoy(dt, inputs); break;
                default:
                    if (WavesOn) updateWave(dt);
                    if (WavesOn) updateExtract(dt, inputs);   // GDD-D101: the approach, the activation and the charge (RaidExtract)
                    updateSniperRefill(dt);                   // GDD-D143: snipers keep coming until the boss dies (off unless the spec's tune sets it)
                    break;
            }
            updateHazards(dt);   // slice 8 (RaidHazards): the Foundry's vats, pools, vents and chimney; nothing on a district without their marks
        }
    }
}
