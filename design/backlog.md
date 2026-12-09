# Metr0niks design backlog

Updated Dec 9, 2026 · @kr0

Content that was designed (most of it accepted by kr0) but is not in the game yet. When Hardlight became the game on 2026-11-15, the [GDD](gdd.md) was rewritten to describe only what plays today; these designs moved here so nothing is lost. The full rules text for each is in the last general-rules GDD, [archive/gdd-2026-11-15.md](../archive/gdd-2026-11-15.md), under the section named in each row. Building one moves it back into the GDD (and its numbers are re-checked against the build). Ideas kr0 has not adopted stay in [proposals](proposals.md).

Note: the archived GDD is written in design units; the build scales lengths by about 4 to 6 and speeds by 1.82 (see the [Hardlight spec](prototypes/hardlight.md), Scale and units).

## Ranked against the goal (2026-11-29)

kr0's goal: playable online with the Breaker looking nice, the Foundry good enough for a playthrough, animated ? nodes, the new garage, Crackdown and hazards; then release web, Windows and Linux. The Alert Level (once Crackdown) is built (per-op clock on main) and the garage waits only on kr0's sign-off, so the backlog feeds the other four. Rank is by how directly an item serves the goal; nothing here starts without kr0.

| Rank | Item (section) | Serves | Why here |
| --- | --- | --- | --- |
| 1 | Shootable hazards, slices B and C (Paused branches) | Hazards | The last goal item with unbuilt rules; B (Foundry) and C (Undercity crew hazards) sit on remote branches `hazards-b`, `hazards-c`. Unpause when kr0 lifts the hold |
| 2 | Loadout UI views (Players and interface) | New garage | kr0 said of the garage compare "this ui needs major rework"; three views are drafted. Deprioritized by kr0 2026-11-23 |
| 3 | Foundry casting hall over the Convoy run, then the works palette (Foundry mega factory) | Foundry playthrough | kr0's own critique of the Foundry read; the WIP branch holds the map and kit. On hold since 2026-11-28 |
| 4 | Make solo Convoy winnable (City and world) | Foundry playthrough, Hazards | Solo delivers about 1 in 10 and hazards land too few kills; on hold since kr0's 2026-11-29 Convoy pause |
| 5 | Map-edge mechanics (City and world) | Foundry playthrough | A player-facing edge rule; deferred by kr0 |
| 6 | Interior view and Foundry look follow-ups (Foundry mega factory) | Foundry playthrough, Breaker looks | Only after rank 3 |
| 7 | Throw juice round 3 (Paused branches) | Breaker looks nice | View-only feel on the throw; local branch only |
| 8 | Garage loadout presets, Loadout tree screen (Players and interface) | New garage | kr0: "not yet" / "leave this for later" |
| 9 | Music: the Warden's theme; Pirate radio (Players and interface) | Release polish | Accepted direction, not on the goal list |
| 10 | Relay spacing review fixes; Enemy drop edges (Paused branches) | none directly | Test hardening and a sim proposal that may not be needed |
| 11 | Everything else (bosses, parts, pods, three and four pilots, Metro Lab) | after release | Content past the first release |

## Bosses and enemies

| Item | Designed rule, in short | Archive section |
| --- | --- | --- |
| Rooftop sniper boss | One sniper hopping between the perches you have left standing; wave 3 boss on levels 3 and 4 | Enemies and AI (Bosses) |
| Sniper pair | Two snipers, two thirds health each, never within 8 m of each other, firing in turn | Enemies and AI (Bosses) |
| Wave-3 boss slot | A boss in wave 3 from level 3 (drawn per level), instead of the Elite. The Juggernaut on the overpass in wave 3 (smashing the road), built but unused: the Foundry Belt has no overpass and First Light keeps the Elite on wave 3 ([GDD-D134](../decisions/gdd-decisions.md), Accepted 2026-11-18, narrowed by [GDD-D187](../decisions/gdd-decisions.md)) | Raid rules (Waves) |
| Wrecker | Keeps its distance and plants charges on the pillars nearest a mech; the blast can start a collapse. Answered by Breach charges | Enemies and AI (Wrecker) |
| Tick drone blast on death | A shot-down tick explodes where it is (10 damage within 1.5 m, to mechs and enemies) and chains when knocked into other enemies. The build's ticks latch and detonate instead | Enemies and AI (Tick drone) |

## Parts

| Part | Designed rule, in short | Archive section |
| --- | --- | --- |
| Revive item (rare, Night Bazaar for example) | A rare one-use item that brings a downed partner back; the only revive since [GDD-D152](../decisions/gdd-decisions.md). Not designed yet | kr0 2026-11-20 |
| Arc caster (Arm-R) | A chain-lightning bolt that jumps to 2 more enemies; built for tick packs | Parts list |
| Redline vent (Shoulder) | Q: 5 s when heat can pass 100 up to 130 at the cost of armour; usable during a lockout | Combat (Heat, Redline) |
| Seismic hammer (Arm-L) | ATB ground slam round the mech; a Perfect topples stacks and shakes snipers off perches | Parts list |
| Breach charges (Shoulder) | Throw up to 2 sticky charges, detonate together; bring pillars down | Parts list |
| Overdrive core (Core) | Below 35% armour: power +30 and faster heat drain | Parts list |
| Grav-skids (Legs) | Hover drive with two dash charges and wider slides | Parts list |

## Pods, call-ins and Netsight

| Item | Designed rule, in short | Archive section |
| --- | --- | --- |
| Scrap cache pod | 8 cubes burst out; an enemy that takes it carries the cache | Garage and drop pods |
| Strike beacon pod | Four shells in a line toward the cursor; aimed at mechs if an enemy takes it | Garage and drop pods |
| Call-in supplies | Buy up to 2 pods in the garage, call them in with 1 or 2 during a raid | Economy (Call-ins) |
| Netsight Mk III effects | Mk III also strengthens each ability: Blackout 30 m, Decoy 12 s, Supply lands faster, Trace 12 s. The build's upgrades only cut cost | Netsight (Upgrades) |
| Elite pod drop | An Elite drops a Field repair or Overclock pod where it dies | Enemies and AI (Elite) |

## Sector conditions

| Item | Designed rule, in short |
| --- | --- |
| Sector conditions | Brittle city, Loose pillars, Cold front, Night, Pod rain, Sniper's nest |

All under Raid rules (Sector conditions) in the archive. Contracts were removed from the game ([GDD-D236](../decisions/gdd-decisions.md)); their designs stay in the archive only.

### Sector conditions and twists (built, switched off)

kr0 switched conditions and twists off everywhere for now ([GDD-D215](../decisions/gdd-decisions.md)); the code keeps them so they can return. While off, no mission rolls one and nothing for them shows on the drop splash, the Esc screen or the city map. When they return, each mission draws one condition and one twist at random, from pools that fit the mission, shown on the drop splash and in the Esc menu; in one run of an op a mission never draws the condition the mission before it drew, when the pool leaves another.

| Sector condition | Effect for the whole mission | Pool |
| --- | --- | --- |
| Reinforced | Buildings take 50% more damage to break, pillars 15% more; collapse scrap doubles | Every mission type |
| Heat wave | Heat drains 30% slower; the heavy weapon charges 15% faster | Never where the Foundry Belt's furnace draft already gives the same (its Uplink raid and its Sabotage), so on the Foundry Belt only the Convoy |
| Scrap storm | Scrap drops +30%; every wave adds one drone | Every mission type; on a Convoy or a Sabotage, which have no waves, only "Scrap drops +30%", and it says so |

| Twist | Effect | Pool |
| --- | --- | --- |
| Deeper insertion | You drop in one band further on | The Uplink raid's only twist ([GDD-D209](../decisions/gdd-decisions.md)) |
| Wave 4 elsewhere | Wave 4 lands in another band, on the overpass deck | Was an Uplink raid twist; an Uplink raid has no counted wave 4 now ([GDD-D209](../decisions/gdd-decisions.md)), so it waits for a mission it fits, and only where the district has an overpass deck |
| Elite on wave 4 | An extra Elite walker joins wave 4 | Liberation's pool, from a later op than op 1 ([GDD-D208](../decisions/gdd-decisions.md), [GDD-D209](../decisions/gdd-decisions.md)) |

A Convoy or a Sabotage has no twist, and its twist card is not shown, until twists of their own are designed.

## City and world

| Item | Designed rule, in short | Archive section |
| --- | --- | --- |
| Map-edge mechanics | Deferred by kr0 (2026-11-29, player feedback F13): a rule for what happens at a map's edge. Very likely F13: web report `4041554f` (2026-11-28, feedback/human/web/20261128033249-4041554f/) asks for a mechanic for players running out of the zone, such as a dz33-style "omg you're getting too far from our signal" message, or another way to make the map edges better. No plan until kr0 lifts the deferral | (new, not in the archive) |
| Shootable hazards in other missions | Accepted by kr0 (Review Desk 2026-11-30, [GDD-D206](../decisions/gdd-decisions.md)), then deprioritized (2026-11-29: "we are deprioritizing this"); the Convoy's hazards and, since 2026-12-01 (kr0: "if easy, add shootable hazards to undercity"), the Undercity's U1 to U6 in its Liberation and Uplink play today, with the shared trip rules, Burst and Live. The rest: crew-fired hazards in every other mission. The Foundry's Uplink has 6 (the Convoy's H4 and H5 plus four new, H9, H13, H14, H15); its Sabotage 4, at least one at each site (the Convoy's east ladle H7 plus H10 to H12, all Sabotage-only); the Undercity's Uplink 6 (U1 to U6) by the wave streets, the overpass and megablock relays. A hazard that serves a relay's guards is a burst or a drop, since below tuning 3 those guards are drones. Nothing in a boss arena, within 20 m of a deck span the deck boss lands on, in the Uplink's clear zone, within 15 m of where waves drop in, or within reach of a pilot holding E at a relay, support leg, vault door or terminal. Sabotage supports, the gallery vats and the stack still fall only to a charge; crew hazards break no block, support or relay spot, and a guard a hazard hurts alerts its site. Slices B (Foundry) and C (Undercity) are parked on remote branches; kr0's order on resume: C first, then B | [plan](plans/2026-11-25-shootable-hazards.md) |
| Relink spike in co-op | Accepted ([GDD-D162](../decisions/gdd-decisions.md)); the Night Bazaar sale and the solo reboot are built ([GDD-D240](../decisions/gdd-decisions.md), 2026-12-01). Left: in co-op the spike fires when the whole team is down (the pilot who went down last, else the lowest-numbered carrier) for 30% and 2 s, and a partner can jack a downed pilot's own spike by holding E 3 s within 5 m (letting go resets). Co-op stops are Chapels, so a spike is bought in a solo op and brought into a room | |
| Hazard props | Water tower, container stacks, gantry crane, slag vat, billboard: supports that fall as collapses with their own effects (slag pools burn and heat) | Destruction and environment |
| Convoy stop: loading hold | The plate store as a Convoy stop kind for a later route: three crane lifts of 25 s, each starting when the last lift's wave is dead. Cut from op 2's Convoy ([GDD-D161](../decisions/gdd-decisions.md)) | Convoy race plan (design/plans) |
| Convoy stop: refuel | A Convoy stop kind for a later route: 40 s with no drops, a repair pod, and the truck repaired 30%. Cut from op 2's Convoy with the loading hold ([GDD-D161](../decisions/gdd-decisions.md)) | Convoy race plan (design/plans) |
| Slag spill | A Foundry hazard on a later Convoy route: break three quench valves across the lane, then the crust creeps along it at 1 m/s and the truck follows; belongs with the Foundry hazards (slag pools, vats). Cut from op 2's Convoy ([GDD-D161](../decisions/gdd-decisions.md)) | Convoy race plan (design/plans) |
| Convoy creeps on its own | Accepted by kr0 ([GDD-D266](../decisions/gdd-decisions.md), 2026-12-03), not built; the GDD marks it **Planned**. With no pilot in its field the truck creeps at 1 m/s while no enemy is near, halts 20 m short of every stop and marker, earns no FIREWALL time, and the chip reads CREEPING. From web report `d7b290dd` (2026-12-03) | GDD Convoy section |
| State patrol car redraw | ASSET-103 retired by kr0 (2026-11-23: "remove the car for now. we will draw again some other time"); the patrol car is not mounted in the game. Web report `a806c888` (2026-11-23): the car "looks weird and anachronistic". Redraw as a lower near-future hull with the State's red lamps and stripe | [ASSET-103 spec](../art/specs/ASSET-103-state-patrol-car-repaint.md) |
| Make solo Convoy winnable | On hold since kr0's 2026-11-29 Convoy pause. A solo pilot delivers the truck about 1 time in 10 (sweep rerun I on c4d605bf: solo 0/10, with pour x2 live 1/10; pair 10/10; runners 28 to 29% of truck damage, in target). Hazards are only 6 to 8% of kills (target 15 to 40%), and H5, H2b and H7 fire but kill nothing even at pour x2 (solo fires/kills per hazard: H1 2/3, H2a 8/8, H2b 5/0, H3 4/12, H5 6/0, H7 3/0, H8 7/12). Root cause: the act 3 opening spike near checkpoint 2. Next: the hands-on last-leg try with H5, then retune or add shootable-hazard Burst kinds on the route (hazards-b, [shootable hazards plan](plans/2026-11-25-shootable-hazards.md)). **Test by hand** (dev console, backquote): `convoy 4242` starts a solo Convoy; `stop 4` jumps to checkpoint 2 (start of the last leg, where solo pilots die); `stop 9` jumps to the dock; `hazard` lists the crew hazards; optional `truckgod on`, `god on`; `mtune FIELD VALUE` (before `convoy`) sets a default-off tune, `mtune reset` clears. The 30 s act 3 stagger (D195 (11)) and pour x2 (D195 (12)) are live defaults, so a plain `convoy` plus `stop 4` tests what players get. The hands-on H5 last-leg playtest was never run. The Foundry casting hall (rank 3) is on hold too, so do not retarget the lane or the hazard map until the Foundry thread says its stream is back. **kr0's 2026-11-29 answers** (Review Desk, folded into the GDD Convoy section; the Convoy work itself stays parked): the dock crane perch stays over the truck; Convoy hazards hurt mechs lightly, as planned; enemies come from doors and hatches only; the weigh-gate becomes the factory's giant door, opened by two held terminals, in the next round (Planned, not built). **Accepted and built:** spawn doors, hazard rules, runners, marker repair pods, the spread-out opening, pour x2 ([GDD-D195](../decisions/gdd-decisions.md), accepted 2026-11-29). **Still open:** the peel-on-a-hit-only switch (9c) is Withdrawn and unused; open tuning: runners peeled inside the 12 m stay-near ring (exploit-hunter EX-1). Shootable hazards in every mission ([GDD-D206](../decisions/gdd-decisions.md)) are deprioritized by kr0, not built beyond slice A (the Convoy) | [handoff](handoffs/2026-11-23-convoy.md), [sweep report](../feedback/synthetic/qa/2026-11-23-convoy-r2-sweep.md) |
| Generator marks | Turrets and patrol routes are marked by the district generator but nothing uses them yet (the Undercity's vault and camera marks are now its State vaults, in the GDD) | (build only) |
| Demolition raid | Bring down a marked State tower before 4 minutes run out; double collapse scrap. Folded into Strike (2026-11-16: the charge brings the structure down); can return as its own raid type | Campaign spec (design/plans) |
| Hold raid | Defend a liberated uplink node through four waves of counterattack (endgame) | Campaign spec (design/plans) |
| New Breaker item meshes (modeler brief) | **Deprioritized** (kr0, Review Desk 2026-11-30, q-breaker-item-mesh-brief: "let's use basic shapes for now. deprioritize this. put making new models in backlog keep the other changes."). Items keep their basic shapes for now; the new models come later from human modelers working to the [modeling brief](https://claude.ai/artifact/R9Z2zJLLENFF6GbWv4fBkq) and [ASSET-087](../art/specs/ASSET-087-breaker-items-r6.md) | |
| Hard cover inside the Foundry boss's clear disc | Accepted, not built ([GDD-D274](../decisions/gdd-decisions.md), kr0 2026-12-07). Six 8 m blocks at 30 m from the Foundry terminal (bearings 30, 90, 150, 210, 270, 330 degrees), breakable by the Warden's foot, inside the 63 m clear disc. The Undercity disc stays clear. The map change is held for kr0's playtest. Until it is built the Foundry disc is clear floor and the GDD's Uplink and Warden lines stand. | design/plans/2026-12-07-level-critique-fixes.md |
| The Foundry extract moves to the Dock | Accepted, not built ([GDD-D275](../decisions/gdd-decisions.md), kr0 2026-12-07). The Foundry Uplink raid extracts at the Dock (532,186), a run of about 170 m out from the terminal past the valves, instead of at the terminal; the Undercity keeps its terminal as the extract. Until it is built the extract is the terminal (the GDD's quiet ending). | design/plans/2026-12-07-level-critique-fixes.md |
| Rail-riding mechs | Parked, lab first (kr0, Review Desk 2026-11-20: "Lab prototype later"). Dash onto metroliner tracks, overpass rails or Foundry conveyors to mag-clamp and ride at speed, shooting the light gun, then jump off. A lab scene comes before any GDD change: scale, few long lines in a small district, and a fast mech skipping fights are the risks | [JSR options](jsr-influence-options.md), option 5 |

Not planned: Krew tagging of propaganda boards and the tag editor (kr0, Review Desk 2026-11-20: keep tear-down only, as [GDD-D135](../decisions/gdd-decisions.md)). The tag editor ([JSR options](jsr-influence-options.md), option 6) waits on tagging, so it waits too.

## Players and interface

| Item | Designed rule, in short |
| --- | --- |
| Room browser | A list of open co-op rooms in the lobby: the host ticks a public-room toggle (rooms are private today, join by code only), and the list shows rooms on the player's own build, one click to join. Asked by kr0 2026-12-01 and put on the backlog, no rank yet. Unity Multiplayer Services can list public sessions; builds rooms already tag with the build id. Touches `Net/` and the lobby, so full crew |
| Three and four pilots | Colours are designed (pilot 3 all pink, pilot 4 all cyan); the room holds 2 today |
| Saving to disk | Not wanted for now: kr0 chose the resume code as the only save (2026-11-18, [TDD-D40](../decisions/tdd-decisions.md)). A local save file is built but switched off (`PersistCampaign` false) |
| Match stats in full | About 15 stats per pilot per wave and a per-wave chart in the raid report (kills by source, damage taken by source, pods stolen, Bandwidth spent, and so on) |
| Music | The Warden's own theme, rising a step each time a leg breaks |
| Pirate radio | Accepted direction (kr0, Review Desk 2026-11-20: "Radio, synthwave plus breakbeat"). The Krew comms become a pirate station cutting into the State's grid: a host reads the drop splash, the Uplink beats and the raid receipt on air, and the music plays as a radio mix that widens the synthwave spine with breakbeat. The station, its host and its lines wait on the lore-writer; needs a decision row before it is tagged Planned in the GDD ([JSR options](jsr-influence-options.md), option 3) |
| Garage loadout presets | Three saved loadouts beside SAVE CODE: one click fits a whole build (parts already owned), kept in the save. Raised by the garage UI critics for quick loadouts; kr0 2026-11-21: "not yet. put in backlog" |
| Loadout UI views | Three full-screen garage Parts views drafted as ASSET-064 r6 (2026-11-23): **a** exploded mech with callouts, **b** Dao's rack of part cards on a pegboard, **c** Spooky J's blueprint with FITTED vs CANDIDATE and a two-bar compare table. Answers kr0's 2026-11-20 note on the garage ("I can't see the comparison the picture is black. This ui needs major rework"). Deprioritized by kr0 2026-11-23; the thread "Add three more loadout UI views" waits on kr0's pick of a, b or c ([ASSET-064 spec](../art/specs/ASSET-064-loadout-tree-explorer.md), r6) |
| Loadout tree screen | The garage's frame and slot tree (frames, slots with alternatives, Mk tracks and mods per frame), mocked up as ASSET-064 r1 to r5; parked by kr0 on the Review Desk 2026-11-20 ("Let's leave this for later") until the frames slice |
| Co-op campaigns | Accepted by kr0 ([GDD-D246](../decisions/gdd-decisions.md)), not built. A co-op campaign stands apart, like Slay the Spire's co-op runs: one shared run on the host's op timer and progress for every pilot; resuming it needs every pilot who started it, the original host included; it cannot be played solo. Today a co-op room plays the host's op step, and a guest who drops and rejoins later banks no op time for that mission |
| Settings | Remappable keys (the key map, saved bindings in `keys.json` and arrow keys are built; a Keys row in Settings and prompts that name the bound key are not) |

## Foundry mega factory (on hold)

Why: kr0's 2026-11-24 critique of the Foundry Belt, "I still feel like the map doesn't read like mega factory industrial dystopian. Shouldn't we be inside?" kr0's decision the same day: "A plus one casting hall… a big part of map should be inside including for convoy". kr0 paused the stream on 2026-11-28 ("Let's hold off on this work stream for now"). Nothing here is accepted as GDD text; the open rules (40 m clear under the trusses, an immune shell with a breakable interior, enemies enter through open roof bays and portals only, no rain indoors) are Proposed ([GDD-D202](../decisions/gdd-decisions.md) to D205, [TDD-D55](../decisions/tdd-decisions.md)). The stream's state, what is on main and what sits on the WIP branch, and the order to resume in: [handoff](handoffs/2026-11-29-foundry-megafactory.md). Studies: [critique](reports/2026-11-24-foundry-megafactory-critique.md) (its merged list at the end is the one work list), [plan](plans/2026-11-24-foundry-megafactory.md) (slices S1 to S11), [casting hall plan](plans/2026-11-24-foundry-casting-hall.md), [feasibility](reports/2026-11-24-foundry-interior-feasibility.md), the [look study](../feedback/synthetic/tech-artist/2026-11-24-foundry-megafactory-look.md) (sections 4 and 6), kit specs [ASSET-106](../art/specs/ASSET-106-foundry-megafactory-kit.md) and [ASSET-105](../art/specs/ASSET-105-foundry-megafactory-gaps.md). Sizes are S, M or L as in the critique.

| Item | Designed, in short | Source | Size | Depends on |
| --- | --- | --- | --- | --- |
| Foundry casting hall over the Convoy run | The first hall, the proof (the hall Sim rules and their review fixes, 3d85a8fb, are on main at protocol 108; the map and record are on `claude/foundry-megafactory-wip`): x 244-316, z 40-104 on the Convoy run, 40 m clear, W/E 24 x 16 portals, a N gap, two lane bays, a pour-floor ramp, a perch and runway girders. Built on the WIP branch `claude/foundry-megafactory-wip` (tip 71c4c953, not on main) as slice e, voxels and the interior record in `foundry.json`; not run in Unity, no kit meshes placed. The hall Sim rules (slice f, protocol 108) and the interior record format are already on main, gated on a map carrying a hall. The Convoy thread holds spawn and lane retuning until it gets the as-built coordinates | [casting hall plan](plans/2026-11-24-foundry-casting-hall.md), [handoff](handoffs/2026-11-29-foundry-megafactory.md) | M | Slices b and d land first; Convoy thread |
| Uplink canyon casting hall | The second, larger interior: roof the canyon block on the Uplink route (about x 212-402, z 132-291) into one hall, 40 m clear, the lowest hall removed for an 89 x 78 m pour floor, three open roof bays for pods, wave spawns and a relay under an open bay | [critique](reports/2026-11-24-foundry-megafactory-critique.md), [city-planner layout](../feedback/synthetic/city-planner/2026-11-24-foundry-megafactory-layout.md) | L | Convoy-run hall and the interior view |
| Rolling-mill aisle over the canyon street | x 182-220, z 160-272, 30 m clear; the conveyor deck at 12-14 m becomes the interior catwalk and hopper hazard H5 sits inside. Later interiors (pump hall, link bays, assembly bay) follow the same way | [plan](plans/2026-11-24-foundry-megafactory.md) (S10) | L | Canyon hall |
| Works palette on the Foundry district | A works-only palette on everything in the district, housing included, with the `art/bible.md` wording (Proposed, on the WIP branch as slice b), and smog as the Foundry's default look (today behind a switch, off on main). Needs kr0's yes on the bible wording and on smog as the base look | [look study](../feedback/synthetic/tech-artist/2026-11-24-foundry-megafactory-look.md), [critique](reports/2026-11-24-foundry-megafactory-critique.md) (decisions 2 and 5) | M | kr0's yes; ASSET-106 captures |
| Interior view | A multi-rectangle roof cut that includes the overview, an interior blend (dark ambient indoors), no rain indoors, lights and beam, and a camera mode read from the interior record. The Convoy-specific views belong to the Convoy thread | [critique](reports/2026-11-24-foundry-megafactory-critique.md) (F7, I6, I7), [feasibility](reports/2026-11-24-foundry-interior-feasibility.md) | M | Hall on the map |
| Foundry outside pass | Pipe bridges every 48-64 m across both routes, the stove row on the west road, works faces on the halls (so they stop reading as tenements), and housing re-dressed as works with one barracks row kept | [plan](plans/2026-11-24-foundry-megafactory.md) (S3 to S5, S11), [critique](reports/2026-11-24-foundry-megafactory-critique.md) (M-A, WP-D) | L | Works palette |
| Blender kit beyond drafts | The hall shell and cranes, megaworks and ducts (108 GLBs, in Unity on the WIP branch as slice d, draft sheets on main) go to canon after kr0 marks them. The gasholder, flare stack and arc-furnace pieces wait on three reference sheets (megahall interior, arc furnace and slag, mill and barracks; 300 Scenario credits), which kr0 has not answered | [ASSET-106](../art/specs/ASSET-106-foundry-megafactory-kit.md), [ASSET-105](../art/specs/ASSET-105-foundry-megafactory-gaps.md), [handoff](handoffs/2026-11-29-foundry-megafactory.md) | L | kr0's marks and the credit answer |
| Foundry look follow-ups | F5 ash and embers; F6 dirty, wet floor; the ladle glow before its hazard fires; the chimney ember's rust edge; and a change request for the `HlInkLit` and `HlFacade` day-gain exemption. Smog rounds 1 to 3, the molten glow (F3) and smoke columns (F4) are built behind a switch | [look study](../feedback/synthetic/tech-artist/2026-11-24-foundry-megafactory-look.md) (sections 4 and 6), [critique](reports/2026-11-24-foundry-megafactory-critique.md) | M | Smog default decision |
| Hall review leftovers | Open from slice f's review: hatch drones re-raised after the spawn cap in `RaidConvoyDoors.cs:194` (keep the hatch under the ceiling), the boss landing marker and `AddGuard` ignore the cap, and ticks may climb the 42 m wall. The L13 real-shot lint is done | [handoff](handoffs/2026-11-29-foundry-megafactory.md), [casting hall plan](plans/2026-11-24-foundry-casting-hall.md) | S | Hall on the map |

## Metro Lab (paused lab)

Collected 2026-11-18 when kr0 parked the Metro Lab thread. Metro Lab is the Editor-only level lab (spec [metrolab.md](prototypes/metrolab.md), TDD [metrolab-tdd.md](prototypes/metrolab-tdd.md)): a picker of whole levels (Hardlight's district, the FrameMech sandbox, the procedural city, Showcase Street Stage 1). Slices 1, 2, picker polish and Slice 3 commits 1 and 2 are on main; since 2026-11-16 it compiles only with `node tools/legacy.mjs labs on` ([TDD-D34](../decisions/tdd-decisions.md)). Priority is within the lab: **P1** next if it restarts, **P2** after, **P3** nice to have. Nothing here outranks the Hardlight goal.

| Item | Status | Source | Priority |
| --- | --- | --- | --- |
| Showcase kit cuts (commit 4) | Unblocked: kr0 kept ASSET-042 (2026-11-08) and ruled that ads and crew tags may carry words, which reverses the picture-only rule in the spec | [marks 11-08](../feedback/human/2026-11-08-review-desk-marks.md), [ASSET-042](../art/specs/ASSET-042-showcase-kit-cuts.md) | P1 |
| Showcase kit layer and roof meshes (commit 3) | Not built: `MetroKitLayer`, `MetroInkCard` shader, six code-built roof meshes; rows stand as bare voxels | [metrolab.md](prototypes/metrolab.md) Slice 3, [archive board](../archive/board-2026-11-08.md) Metro Lab plans | P1 |
| Corporate magenta and HQ bollards | Answered (kr0 2026-11-07: Magenta, bollards lit), not applied: one-line `MetroInk.CorpAccent` confirm plus lit bollards | [marks 11-08](../feedback/human/2026-11-08-review-desk-marks.md) | P1 |
| Hardlight's F-keys inside the lab | Open for kr0: F1 (Tripo kit), F8 (writes the Reduced effects pref), F9 (autopilot), F11 (ink v2) act with no on-screen word; F1 and F11 outlive Play. Options: swallow them in the lab, or a footer line for the look state (GF-2) | [archive board](../archive/board-2026-11-08.md) Slice 2 and polish verifier notes | P2 |
| Muted sound in Hardlight's level | Open for kr0: ambience and cues are muted while the level is up (`AudioListener.volume` 0, no music, no HlGame) | same | P3 |
| Brand pink and cyan in lit windows | `MetroLab/InkLit` paints about 3.5% of windows pink or cyan (line 108), so crew pink shows on non-slum lots; tech-artist's file | [metrolab.md](prototypes/metrolab.md) Known gap, [city-planner 11-07](../feedback/synthetic/city-planner/2026-11-07-metro-lab-showcase.md) H2 | P2 |
| Colour roles on the procedural city | Built for Showcase Street only (behind `MetroPlan.Gallery`); applying to the city moves four Default goldens and needs kr0's word and a re-record | [metrolab.md](prototypes/metrolab.md) Slice 3 | P3 |
| City-planner Highs on the procedural city | Not started: network ends, district readability, a real slum, the security base as a landmark. Also open: interchange underside, city edge and run-out, F2 preset clipping, warning UAC1001 | [city-planner 11-02](../feedback/synthetic/city-planner/2026-11-02-metro-lab-captures.md), [handoff](../research/2026-11-07-metro-lab-handoff.md) | P2 |
| Showcase Street leftovers | Stacks open-lot set (parking, car), base spire head size (L1), spire searchlight cones, Junction hall renders darker than canon, 6.5 m outline beside the first plinth, footer shows old level info for 0.25 s after a swap; `city-planning.md` section 8 stop rule lags the built GF-2 framing | [city-planner 11-07](../feedback/synthetic/city-planner/2026-11-07-metro-lab-showcase.md), [archive board](../archive/board-2026-11-08.md) | P3 |
| Showcase Street Stage 2 | Not started: interchange, depot, avenue, plaza, State Crown, Ministry | [city-planning.md](city-planning.md) section 8 | P3 |
| Old City Lab presets | Captures of Overpass Canyon, Hillside Terraces, Glass Grid, Ring Ruins and Canal Districts (project files `city-lab/`) read as uniform untextured box fields with one plaza; they are reference only, the generator lives on as shared Gen code | project files `city-lab/`, `metro-lab/` | P3 |
| Who leads the State | Lore question still open from the handoff | [handoff](../research/2026-11-07-metro-lab-handoff.md) | P3 |
| Mono vs .NET 8 sim hash bisect | Level3Pair, Level1SoloWithElite and ScriptedWave5 differ between the Unity Mono player and .NET 8 after DetMath; only Level1Solo matches. Find the non-trig float path (accumulation order, casts, float/double promotion). Root cause found 2026-11-24 ([golden runtime split](../feedback/synthetic/qa/2026-11-24-golden-runtime-split.md)): Mono keeps higher intermediate precision in chained float expressions (suspects `Raid.cs` about lines 371-372 and the walker velocity in `RaidEnemies.cs`); fix by storing intermediates in locals. Until then pins are .NET 8 values and the Unity goldens are red by design **Gated:** kr0 2026-11-18 (Review Desk) parked it until a cross-platform build test (the same seed's `hash3600` on two or more player builds) says whether it matters | [TDD-D36](../decisions/tdd-decisions.md) | P3 |

## Paused branches (kr0 2026-11-29)

Collected 2026-11-29 in the worktree cleanup: work kr0 paused on a branch that is not on main. Each branch stays until kr0 drops it (`uclook-drop` is on the remote; `juice` and the GDD-D180 branch exist only on kr0-linux); rebuild from the notes rather than merge, as main has moved on.

| Item | Status | Source | Priority |
| --- | --- | --- | --- |
| Throw juice round 3 | Built, not merged (1 commit, 2026-11-14, view-only): the ring holds until the burst, a grab line and rotor-stall flash, a rim on the held drone, the orange-core burst told apart from the zone rim and the sniper ring, depth-tested impact rings, Reduced effects gates with tests. Main has round 2 | branch `juice` (`LobView.cs`, `HardlightThrowFeelTests.cs`) | unset |
| Enemy drop edges | Proposal, not recorded, protocol untouched (2026-11-24): a stranded enemy asks the pilot's drop-edge field to get off a roof; tests. Its own finding: stranded enemies already walk off edges by straight steering, so it may not be needed. A sim change, so full crew | branch `uclook-drop` (`Raid.cs`, `HardlightEnemyDropEdgeTests.cs`) | unset |
| Relay spacing review fixes (GDD-D180) | Built, untested, parked (2026-11-23): exact integer angle test, podium-walk test, Street re-seat and tier-merge tests, the spec's Gen cost line, and the review report. Relay spacing itself is on main | branch `worktree-agent-aab06a75df71114ac` (`RelaySites.cs`, `RelaySitesTests.cs`, `feedback/synthetic/2026-11-23-relay-spacing-review.md`) | unset |
