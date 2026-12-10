using Hardlight.Sim;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // Foundry casting hall slice f: a map with no interior record plays and hashes exactly as before the slice. Two short seeded raids (the Undercity Uplink and the Foundry
    // Convoy, both with no ext.interiors) are run and their state hashes pinned to the values the tree gave at c4d605bf (before RaidInteriors, District.Shell and Nav's bar).
    // These are not re-recorded goldens: a change that moves them moved a map with no hall.
    public class HardlightHallGoldenTests
    {
        // Re-recorded 2026-12-01 (Undercity S1, kr0 card 16:32Z): RaidGen.DeckY 14 to 16 (transit deck cap beams 13 m clear, hump 20 m, west ramp 44 m) moves every RaidGen grid with the transit deck from tick 0.
        const ulong UndercityAt300 = 12427387533225152287UL /* Re-recorded 2026-12-10 (sim tier, .NET 8; protocol 156), cause: kr0 2026-12-09 route roofs cleared (undercity.json clear prims over every roofstep deck); was 8037183922786431226 */ /* Re-recorded 2026-12-09 (sim tier, .NET 8; protocol 155), cause: kr0 round 2 of GDD-D284: the wide first roofs of Undercity roof routes 1 and 3 (undercity.json, the slum-roof relay at 199,12,398) and the firm, 2 m deep ledge vault; was 762248772008677446 */ /* Re-recorded 2026-12-03 (sim tier, .NET 8; protocol 138), cause: GDD-D267 Netsight redesign (time-based Bandwidth from 50, no brace, vision and map drain, NetOut and Trace fields hashed); was 5658782055632981494 */ /* Re-recorded 2026-12-01 (sim tier, .NET 8; protocol 118), cause: GDD-D236 contracts removed, contract fields left the state hash; was 9971340763372086352 */ /* Re-recorded 2026-11-30 (sim tier, .NET 8; protocol 116), cause: the review fixes (FirstA1 back to 15 s); was 14230597117513868280 */ /* Re-recorded 2026-11-30 (sim tier, .NET 8, not verified under Mono; protocol 116), cause: GDD-D228, D229 the Uplink raid without waves (no roster at the drop, the Uplink director's stream, the boss stage at the hack, UplinkStage hashed); was 15954315575385444097 */, FoundryConvoyAt300 = 11916592767677975913UL /* Re-recorded 2026-12-03 (sim tier, .NET 8; protocol 138), cause: GDD-D267 Netsight redesign (time-based Bandwidth from 50, no brace, vision and map drain, NetOut and Trace fields hashed); was 249225667788788921 */ /* Re-recorded 2026-12-01 (sim tier, .NET 8; protocol 118), cause: GDD-D236 contracts removed, contract fields left the state hash; was 14354080050075753263 */;   // Re-recorded 2026-11-30 (sim tier, .NET 8, not verified under Mono; protocol 115), cause: GDD-D226 the op 1 Uplink ease (alert 1: trickle gate, 1 relay drone, response caps, send-home, enemy damage x0.75); was 8367278554472566529. Before: UndercityAt300 re-recorded 2026-11-29 (sim tier, .NET 8; protocol 110), cause: GDD-D209 S2 (the Uplink lights its terminal and lays its trail at the drop, wave 1 lands as the drop's response): a rule change, not a hall change; was 2042826878928127804. FoundryConvoyAt300 did not move. Both recorded 2026-11-24 (sim tier, .NET 8, not verified under Mono: feedback/synthetic/qa/2026-11-24-golden-runtime-split.md), the pre-slice-f code at c4d605bf; red in Unity by design until the Sim float fix, like HardlightGoldenHashTests

        static ulong Run(Raid r, int ticks)
        {
            for (int t = 0; t < ticks; t++) { var inp = new PilotInput[r.Mechs.Count]; for (int i = 0; i < inp.Length; i++) { r.Mechs[i].Heat = 0; inp[i] = RaidFixtures.Idle(r.Mechs[i], 0); } r.Step(inp); }
            return r.StateHash();
        }

        [Test] public void TheUndercityUplink_WithNoInterior_HashesAsBefore() { var r = new Raid(4, 1, true, 4); Assert.IsFalse(r.Level.Interiors.Any); Assert.AreEqual(UndercityAt300, Run(r, 300)); }
        [Test] public void TheFoundryConvoy_WithNoInterior_HashesAsBefore() { var r = ConvoyFixtures.Make(); Assert.IsFalse(r.Level.Interiors.Any); Assert.AreEqual(FoundryConvoyAt300, Run(r, 300)); }
    }
}
