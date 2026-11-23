# Dao shop and mission modifiers: plan (2026-11-23)

Rules: [GDD-D184](../../decisions/gdd-decisions.md) (Dao buys and sells, Spooky J fits) and [GDD-D185](../../decisions/gdd-decisions.md) (modifiers roll per mission), both **Proposed**: no slice starts before kr0 accepts its row (A, C and D need only D184/D185's display parts; B and F are rules). GDD sections: Contracts, sector conditions and twists; Garage; The campaign (city map, Night Bazaar); Pods and the salvage crate. Lore: `char.dao-mandela`, `char.spooky-j`, `place.garage`, `place.night-bazaar`. Art: ASSET-055 (drop splash, canon), ASSET-056 (garage stations, canon), ASSET-064 r6 (loadout views, review, not canon). Paths below are under `unity/Assets/`. Builders load `metr0niks-unity`, `unity:ui` (screens) and `unity:unity-cli` (EditMode runs); no new package. One review round per slice; scoped tests per slice, the full suite only at the last slice's check.

**A. Modifiers on the splash and the Esc menu** (view only, no protocol bump). The splash's three cards gain each modifier's line (contract also its pay); the twist card hides on non-Uplink kinds; the Esc menu adds the condition line and a twist line under the contract card; the HUD condition chip goes. Co-op today has no splash: the room's three show on the lobby countdown panel (see Calls).
- Claims: `Hardlight/Runtime/Ui/{DropSplash,SplashWords,PauseScreen,LoopHud,LobbyScreen}.cs`, `Hardlight/Art/Splash/*/sequence.json` (only if card height changes). Tests: `Hardlight/Tests/HardlightSplashTests.cs`, `HardlightUiBuildTests.cs` (pause rows, no chip).
- Player moment: at the drop you read "Heat wave: heat drains 30% slower" and grin because your mortar build just got better. Fun criteria: all three readable in the 2.5 s hold; the Esc menu answers "what is this mission's twist" without leaving the mission.

**B. Kind-filtered pools and the run-salted roll** (Sim/Core, co-op; protocol 46 to 47). New `Core/Rules/MissionMods.cs`: `Roll(raidSeed, run, step, kind, district, alert, prev)` on its own stream (`StateHasher("MODS", raidSeed, run, step)` into SplitMix, as `Stops.Stream` does), so the raid seed, the Raid Rng and every placement stay put; previous-step exclusion by rolling the op's steps in order. `LevelPlan.For` stays as is for the climb and the tests, so golden pins (`HardlightGoldenHashTests`, BossStaging `ScriptedWave5`, CoopReplay `TandemRevivePair`) should not move; any that goes through `HlGame.DropIn` or `NetHost.BeginRaid` is re-recorded with a GDD-D185 note. `Twist.None` appended to the enum (wire int, hashed). Feasibility: district span count (wire `CampaignExtensions.ContractCheck`), deck in band 3, furnace draft on (`RaidSpec.FurnaceDraftOn`).
- Claims: `Core/Rules/{MissionMods,Levels}.cs`, `Hardlight/Sim/{CampaignExtensions,RaidSpec}.cs` (read-only helpers), `Hardlight/Sim/Raid.cs` (twist guard lines only), `Hardlight/Runtime/{HlGame,HlGame.Ops,HlGame.Coop,OpFlow}.cs` (call sites), `Hardlight/Net/{NetHost,NetMsg,HlBuild}.cs`. Tests: new `Core/Tests/MissionModsTests.cs` (every kind x district never draws a no-op; no repeat within a run; new run new roll; resume same roll; raid seed and stops unchanged), `ContractPlanTests.cs`, `Hardlight/Tests/Net/NetCoreTests.cs` (setup carries the roll), the three goldens run unchanged. TDD: `hardlight-tdd.md` Determinism and Netcode sections.
- Player moment: a lost op stings less because the retry is a different mission, not a rerun. Fun criteria: across 10 seeds of op 2, no mission shows a modifier that changes nothing; two runs of one op differ in at least one modifier per mission most of the time.

**C. Dao's menu: buy and sell** (Core/Campaign + garage UI; save version 11 to 12, code 16 to 17 for the sold-part marks). `Campaign.Buy` stops fitting; new `Campaign.Sell` and `Parts.SellPrice` (D184 (3)); the crate pool skips sold parts. Dao's tab replaces the under-construction card and the Next mission card (garage leaves modifiers here).
- Claims: `Core/Campaign/{Campaign,Parts,CampaignSave,CampaignCode,SalvageRules}.cs`, new `Hardlight/Runtime/Ui/DaoMenu.cs`, `Hardlight/Runtime/Ui/GarageScreen.cs` (Tab.NextRaid, ShowPlan, SeedLine, Act; serial with D), `Hardlight/Runtime/HlGame.Opening.cs` (daoCard), `Hardlight/Runtime/Ui/PlayerWords.cs`. Tests: `Core/Tests/{CampaignTests,SalvageRulesTests,CampaignCodeTests}.cs` (sell price table, starter and fitted refused, buy-then-sell never profits incl. Bazaar 2x and upgrades, repair-then-sell neutral, v11 save loads), `Hardlight/Tests/HardlightGarageViewTests.cs`.
- Player moment: you sell the Shotgun you never use and buy the Plasma cutter you wanted, at the counter, in two clicks. Fun criteria: price, sell value and bank visible at once; selling a fitted part is impossible, not an error.

**D. Spooky J's menu: slots left, stats and owned parts right** (view only). FIT, UPGRADE, REPAIR; no Buy; "Dao sells more" opens DaoMenu on that slot.
- Claims: new `Hardlight/Runtime/Ui/SpookyParts.cs`, `GarageScreen.cs` (after C), `Hardlight/Runtime/Ui/GarageFrames.cs`. Tests: `HardlightGarageViewTests.cs`. Spec: `design/prototypes/hardlight.md` Menus, garage and HUD screens (C and D).
- Player moment: you see the whole mech at a glance and swap an arm without hunting tabs. Fun criteria: one click from slot to fit; the stat change shows before FIT.

**E. City map mission panel** (data API + minimal panel). `MissionMods.Preview(save, opId)` returns the next mission's kind and three modifiers; the panel lists them read-only. The 3D orbit map thread owns `CityMapScreen.cs`: E adds one method-sized panel hook there only after they hand it over, else a separate `Hardlight/Runtime/Ui/MissionPanel.cs` they mount. Tests: `MissionModsTests.cs` (preview equals the roll played), `HardlightOpSpecTests.cs`.
- Player moment: you pick the Foundry Convoy because it rolled Scrap storm. Fun criteria: what you read on the map is exactly what drops.

**F. More contracts and conditions** (Sim; needs its own Proposed row before it starts; protocol bump; contract measure `HardlightContractMeasure.cs`). Picks for fun and buildability now: contracts **Crush**, **Close shave**, **Blitz**, **Clean sweep**; conditions **Brittle city**, **Pod rain**, **Cold front**. Deferred: Eviction (no perch knock-off verb), Untouchable (overlaps Close shave), Repo man (trigger too rare), Loose pillars (overlaps Brittle city), Night (lighting work), Sniper's nest (waits on the Warden switch). Claims: `Core/Rules/{Levels,MissionMods,WaveTable,ScrapPayout,Heat}.cs`, `Core/Profile/RulesProfile.cs` (new rows), `Hardlight/Sim/{RaidPods,District,Raid}.cs` (modifier lines only; the pacing thread released Raid.cs), `SplashWords.cs`. Tests: `Core/Tests/MissionModsTests.cs`, `Hardlight/Tests/HardlightContractTests.cs`.

**Order and parallel:** A and C run in parallel (no shared file). B after A (both touch splash words through `Levels.Name`; B owns Levels.cs). D after C (GarageScreen.cs). E after B. F last. Sim/Net: B, F (protocol bumps, golden check); save: C. View only: A, D, E.

**Specialists:** exploit-hunter, plan mode on D184's sell rule before C, audit mode after C (buy/sell/crate/Bazaar/upgrade loops, reroll-by-losing on op 1 and Sweeps); game-feel, play mode after B and after F (does each mission feel different, do the modifiers read); narrative-consistency, plan mode now (canon `char.dao-mandela` says Dao "hands out the contract" and that stall and garage selling are never mentioned together).

**Out of scope:** junk and salvage items, Bazaar changes, co-op vows, twists for Convoy and Sabotage (a design call), the 3D city map itself, frames.

## Pool table (after D185; design-only rows roll only once built in F)

| Kind | Name | Built | Uplink raid | Convoy | Sabotage | Note |
| --- | --- | --- | --- | --- | --- | --- |
| Contract | Bring it down | yes | spans >= 2 | spans >= 2 | spans >= 2 | Undercity yes; Foundry by its span count |
| Contract | Full combo | yes | yes | yes | yes | |
| Contract | Wrecking crew | yes | yes | yes | yes | |
| Contract | Crush (F) | no | yes | yes | yes | 3 kills in one collapse; needs spans or tall chunks |
| Contract | Close shave (F) | no | yes | yes | yes | extract under 15% armour; carry-over armour makes it a real risk in ops |
| Contract | Blitz (F) | no | yes | no | no | needs waves 1 and 2 |
| Contract | Clean sweep (F) | no | yes | no | no | needs wave pods; never with Cold front |
| Contract | Untouchable | no | yes | no | no | deferred |
| Contract | Repo man | no | yes | no | no | deferred |
| Contract | Eviction | no | snipers | no | no | deferred |
| Condition | Reinforced | yes | yes | yes | yes | |
| Condition | Heat wave | yes | not Foundry | yes | not Foundry | furnace draft gives the same on Foundry Uplink and Sabotage |
| Condition | Scrap storm | yes | yes | yes, +30% only | yes, +30% only | no waves to add a drone to |
| Condition | Brittle city (F) | no | yes | yes | yes | |
| Condition | Pod rain (F) | no | yes | no | no | needs wave pods |
| Condition | Cold front (F) | no | not Foundry | yes | not Foundry | cancels the furnace draft; never with Clean sweep |
| Condition | Loose pillars | no | spans | spans | spans | deferred |
| Condition | Night | no | yes | yes | yes | deferred |
| Condition | Sniper's nest | no | yes | no | no | deferred |
| Twist | Deeper insertion | yes | yes | no | no | on a Convoy it would split pilots from the truck |
| Twist | Wave 4 elsewhere | yes | deck in band 3 | no | no | |
| Twist | Elite on wave 4 | yes | yes | no | no | |
| Twist | (none) | - | - | always | always | until Convoy and Sabotage twists are designed |

Retired or never adopted (never roll): Hot hands, Magnet fault, Blackout condition, Convoy condition, Salvage contracts.
