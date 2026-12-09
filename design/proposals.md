# Metr0niks proposals

Oct 28, 2026 · @kr0 · Kept out of the [GDD](gdd.md) on kr0's instruction (GDD-D55)

The GDD holds only rules. This file holds everything else: ideas and options that aren't adopted, and open calls. When kr0 adopts one, it moves into the GDD with a row in the [decision history](../decisions/gdd-decisions.md) and comes off this list. Numbers aren't listed here: every number in the GDD is a starting value for the sweep ([tuning history](../tuning-runs/README.md)).

## 1. Signed off

kr0 approved these on Oct 28 with the GDD-D55 round, so they are GDD rules now and off this list. Kept here for one round so the change is easy to see.

| Rule | What the GDD says | GDD section | Decision |
| --- | --- | --- | --- |
| Kill credit | A kill belongs to the last mech that damaged the enemy within 3 s, or to the mech that broke the chunk whose collapse killed it; kills from events an enemy started belong to nobody | Excursion rules | GDD-D48 |
| Damage order | Shield check, then base × power ÷ 100 × upgrade × grade × 1.5 if staggered × armor resistance, rounded once | Combat | GDD-D48 |
| Revive | The survivor pays 40 scrap (scaled by level) at the end of waves 1 to 4; the partner returns with 30% armor | Co-op | GDD-D24 |
| Victory button | Starts a new climb at level 1, keeping every part, upgrade, blueprint and banked scrap | Excursion rules | GDD-D24 |
| Typing a seed | Only at level 1, and only for that climb | Excursion rules, Seed | GDD-D25, GDD-D49 |
| Repair order | One Repair button repairs worn parts in slot order and skips a part the scrap can't cover | Durability | GDD-D28 |
| Which enemy each zone brings | Freight Yard Scuttlers, Smelter Row Bulwark, Glass Quarter Wrecker, Terminus Yard Elites (kr0 accepted enemies by zone; the pairing is Claude's) | Excursion rules, Zone threats | GDD-D40 |
| Boss roster and the Warden | Bounty sniper, Sniper pair and Juggernaut drawn per level; the Warden's riders, barrage, stomp and legs (kr0 asked for variety and a big boss with snipers; the roster is Claude's) | Enemies and AI | GDD-D51 |
| Report layout | The wave report strip and the excursion report's count-up, chart and highlights | Match stats | GDD-D50 |

## 2. Ideas not adopted

### SailOut Uplink map: proposed place names (city-planner, 2026-12-02, `feedback/synthetic/city-planner/2026-12-02-sailout-uplink.md`)

- Layout terms used in the SailOut cohesion plan, with no lore id yet: **Slum gate** (State checkpoint between the slums and the avenue), **Transit hub** (the seam lot with a closed metro kiosk), **Corporate gate** (avenue to megablock row), **State forecourt** (the road's end under the Uplink deck), **State tower** (skyline anchor behind the deck, red beacons). Not canon. If kr0 wants in-world names, the lore-writer drafts them; "podium" stays a layout word only (dropped from `place.extraction-point`).

### Warden at the Foundry Uplink: left out (2026-11-23, architect, BOARD "Warden at the Foundry Uplink: plan", GDD-D187)

- The Defector's Stolen plans offer the Warden on op 2 (today `Campaign.PlansOffer` offers it only when the shipped rules hold the switch, so the Foundry's Warden can never be exposed). One line in `Campaign.cs`, shared with the Dao shop slice C claim.
- The Warden's own music cue at the Foundry Uplink (`HlMusic` names a Warden track for level 5 only).
- A Juggernaut on wave 3 of a later district that has an overpass (D134's deck smash, built and unused once D187 lands).
- **Proposed for kr0 (city-planner, 2026-11-23, Foundry map M4):** the quay yard is fed by barge and crane, not by the spur (the spur now ends at a buffer stop in the O3 pocket; the quay keeps its own buffered yard track). Not canon.

### Convoy: the weigh-gate as the mega factory's door (kr0 web report 97ad40e7, 2026-11-23; architect)

kr0, playing op 2's Convoy: "the weight gate looks arbitrary circle on the ground. I think this first gate should be the entrance to the mega factory behind a giant factory door. the user should have to 'hack' terminals on different sides of the Gate."
- **Idea:** the Convoy's first gate (today the weigh-gate, a ring on the street with a garrison) becomes a giant factory door across the avenue, the entrance to the mega factory. The truck waits at the shut door; the team hacks terminals on different sides of the gate (two solo, one more a pilot beyond the first?) while the garrison defends them, and the door grinds open when the last one is hacked.
- **Open calls for kr0:** how many terminals and how far apart (each side of the door, or one up on a gantry); hack as the relay splice (hold E, guards) or a Netsight power; does the clock still run at the gate; does it replace the furnace gate's "hold the ring" idea or only the weigh-gate.
- **Touches:** the Convoy fun rounds (`design/plans/2026-11-23-convoy-fun-rounds.md`, question `q-convoy-furnace-gate`), the Foundry kit (a door set piece, an art spec), the Sim (a gate state like the relays). A level change: plan it in a Convoy round once round 1 lands.

### Undercity pass B: left out (2026-11-23, architect, BOARD "Undercity pass B: plan")

From the [layout half](../feedback/synthetic/city-planner/2026-11-22-undercity-improvement-layout.md), for a later pass:
- **Layout A5:** one 8 m alley and one yard (24 m or more, with a trash heap) per row, in place of the random empty lots.
- **Layout A6:** the street kit. Crossings, mech-size kerb cover every 48 to 64 m (closes review item M3), and the State metro mouth.
- **Plank bridges:** between roofs, breakable.
- **Walled block roof:** a stair tower and light wells. After Round 2 the roof is an ordinary roof a jet reaches from the mound.
- **Canon pieces still missing (city-planner CP-9, 2026-11-23):**
  - the terrace mound's retaining wall and cliff face;
  - sodium kerb lamps (street light only, few);
  - cables and laundry across the street at the new heights;
  - balconies on the tenement faces.
- **A State checkpoint gate:** in GovRed, the only gate that may carry red.
- **Phase C landmarks:** the water tower plaza, the neon gate arch, the megablock edge wall and the market square.
- **Stall stumps:** under the deck.
- **The highway leg:** with the neon district.
- **GDD text:** after kr0 plays pass B, the gdd-keeper could name the tenement, walled block and terrace mound in The district's Shape line. That is a text addition only, and only with kr0's yes.

### Juggernaut throws: left out of GDD-D174 (2026-11-22, architect, playtest fixes plan)

- Ticks, snipers or wrecks as throw ammo (D174 throws drones and plain walkers only).
- A walker throw with its own damage (today it bursts like a thrown drone).
- Thrown enemies hurting enemies where they land (today the burst hurts mechs only).
- A shorter E hold for the Uplink activation.

### Foundry industrial scale follow-ups (architect, 2026-11-21, not adopted)

- **Smelter skin:** reskin the in-play s12 smelter as the blast-furnace front (stove-hall cladding, curved flue pipes) so the furnace reads in play, not only past the west edge. View only on the existing voxels; needs a look pass and kr0's word.
- **Camera look-up beat:** at the gameplay camera's 12° resting pitch the 140 m cooling tower loses its top. A short look-up beat (the camera tilts up a few degrees on entering the north street rise, or on the drop splash) would frame the heroes whole. A camera feel change: kr0's word first.

### Convoy fun round 1: left out (2026-11-23, architect, exploit-hunter EX-3)

- **An idle partner vetoes the bail.** The bail needs every living pilot in the ring holding E (GDD-D161), so a connected partner who wanders off or never presses E blocks it for the whole 30 s. Round 1 only stops a *dropped* partner from blocking it (`Away`). Idea: once every other living pilot has held E in the ring for 5 s, the host (or any holder) may bail alone, and the absent pilot is left behind with no pay. That changes a rule, so it needs kr0's word. Plan: [design/plans/2026-11-23-convoy-fun-rounds.md](plans/2026-11-23-convoy-fun-rounds.md).

### Convoy round 1b level: left out (2026-11-23, architect, GDD-D183)

- **Dock gates that close:** a pilot holds E 3 s at a gate to drop a shutter that a Bulwark can break, so a solo pilot can seal one side for a while.
- **The crane drops a container:** from the dock's crane perch a pilot drops a container onto one gate, as the furnace gate's crane does onto its guards.
- **Destructible cover:** lane cover that a Bulwark's blow or a heavy shot breaks, so the cover thins as act 3 goes on.
- **The bail pad on checkpoint 2's plaza** with a Krew van: waits on `q-convoy-bail-pad`.
- **For kr0: is bailing too good? (exploit-hunter EX-2, 1b plan review).** A bail banks the carried scrap plus half the delivery (40) at no risk; pushing on risks everything carried for 80 plus up to 30 time pay. With 150 carried, the push only pays better when the team delivers more than about 3 times in 4 (half the time with nothing carried). Round 1 delivered far less often than that, so bailing may always be right. Options, once the 1b sweep reports the bail rate: keep it (bail is the safe choice by design); a loss keeps part of the carried scrap; a higher bail share only if kr0 wants fewer bails. A rule change: kr0's word first.

### Convoy ideas from kr0's pasted guide (2026-11-21, not adopted)

kr0 pasted an escort design guide (playtest thread, 2026-11-21). Sorted against the Convoy race ([GDD-D161](../decisions/gdd-decisions.md)), which is built on branch `claude/project-thread-6b4tfn`, not yet on main.
- **Adopt (recommended next Convoy pass):** (1) **Floor it:** after the fork the truck goes into an IMPOUND alarm run, faster and unable to stop, and pilots must race ahead to clear barricades and clampers; this replaces the two route markers on the dull 715 to 855 m last leg. (2) **Paint for the truck:** the truck carries a point-defence gun that fires only at an enemy a pilot has Pinged (the Ping exists). (3) **Driver radio:** the driver calls threats and stalls ("walker on the catwalk", "clamp on, get it off"), plus visible damage states at about two thirds and one third armour (a blown tyre or engine smoke); views and barks first.
- **Adapt:** a **pit-stop aura** within 12 m of the truck that vents heat faster and charges the heavy weapon, but restores no armour (armour stays scarce within an op, GDD-D158); **crane drops**, where shooting a gantry hook drops its load on pursuers (fits the existing crane gate; later, with the Foundry hazards); the risk/reward **fork** and **gatehouse holds** already exist as the route branch and stops.
- **Drop for now:** the tow cable (clamps already make the stalled-truck beat), conveyor shortcuts, steam that breaks missile locks (no lock-ons in the game; the hazards thread owns steam vents), and floodlights that blind snipers (no light or stealth system).
- **Answers to the guide's questions:** the mechs are fast and dash-heavy (a dash carries about 10 m, closer to Armored Core than MechWarrior). The truck's cargo has no lore yet.

### Mech map and camera best practice (2026-11-21, from kr0's pasted guide)

**kr0 2026-12-09: 1, 2, 4 and 5 adopted and built (see [design/city-planning.md](city-planning.md) section 15, [GDD-D284](../decisions/gdd-decisions.md)); 3 skipped.** Five candidates from `research/2026-11-21-mech-map-camera-guide.md` section 3: (1) a near-lens dither fade for view-only hanging signs, cables and kit glow (view only); (2) kit scale checks: human-scale anchor props never scaled, facades in three bands (0-4 m human floor, 4-12 m wall sign band, mass above), hanging-over-street clutter above 12 m; (3) chamfered building corners at fight-street crossings; (4) a step-up skyline with clean roof centres where a district has a roof route; (5) ledge forgiveness (auto-vault when a jet is 1 to 1.5 m short), only after the roof-camping fix and an exploit-hunter pass. Left out on purpose: the guide's camera boom and pivot (ours is higher and farther), traversal-sized dash and hover gaps, Rigidbody props in the sim (co-op determinism), Cinemachine, floating origin.

### Vaults and cameras: left out of slice 1 (2026-11-21, architect, GDD-D166 plan)

Not built; for kr0 after slice 1 plays. (1) Foundry Belt vaults: FoundryGen emits no Vault or Camera mark; a placement (one vault per Convoy leg or by a Sabotage compound) would turn the rule on in op 2. (2) Cameras as guard eyes: a standing camera that sees a mech raises an alert like a guard site (+10 Crackdown) and calls a response drone. (3) Blackout shuts cameras off for its 10 s and Trace outlines them through walls. (4) An Elite drops a keycard that opens the podium vault without the hold. (5) The Turret marks (podium stair, plaza, deck ramp) as fixed State guns, and the Patrol marks as a standing patrol route. (6) A "Vaults n of 4" line and a per-pilot vault count on the mission report. Source: BOARD.md, "Undercity vaults and cameras: plan".

### Crackdown patrol cap on Convoy and Sabotage (2026-11-21, game-feel GF-7)

The cap of 2 patrol units alive before the Uplink lights only exists on Uplink missions. A 15 to 20 minute Convoy that starts at tier 3 or 4 on the campaign meter could run the full patrol table the whole way. Idea: hold the same cap on Convoy and Sabotage until their last act. Not built; for kr0. Source: feedback/synthetic/game-feel/2026-11-21-campaign-crackdown-plan.md.

### Co-op garage presence (2026-11-20, architect, garage audit)

The GDD says "in co-op both pilots shop, then both ready up", but the garage shows nothing of the partner: no name, no ready state, no partner mech in the bay. Idea: a partner chip in the garage's top row (name, SHOPPING or READY) from the lobby's pilot info, and the partner's Breaker on a second stand in the bay, wearing their fitted set. Out of scope for "Garage finish" (it needs lobby state while in the garage). Source: [feedback/synthetic/2026-11-20-garage-audit.md](../feedback/synthetic/2026-11-20-garage-audit.md).

### World and depth pass (2026-11-16)

kr0 asked for a larger world, a garage that isn't just a menu, deeper but simpler loadouts and what comes after the first level. The full proposal and critique: [plans/2026-11-16-world-and-depth.md](plans/2026-11-16-world-and-depth.md). In short: First Light prologue, a city map of districts with uplink nodes taken for good, ops of two to four raids with a safehouse, frames with a six-node tree and four slots, weapon mods instead of +10% upgrades. Five calls on the Review Desk (q-city-map, q-op-death, q-frames, q-simple-loadout, q-first-light), now Proposed rows GDD-D123 to D127. On kr0's "Continue" the GDD-ready rules are in [plans/2026-11-16-campaign-spec.md](plans/2026-11-16-campaign-spec.md), reviewed by game-feel and exploit-hunter; the loadout mockup is ASSET-064.

### Six design concepts (2026-11-01)

Six whole-game concepts, each with a different camera, in the cyberpunk crew theme: [design/concepts/](concepts/README.md). None is adopted; kr0 picks two to prototype.

### Economy

From the [economy options](../decisions/2026-10-28-economy-options.md). kr0 chose call-in supplies and trimmed income (GDD-D54, GDD-D55). Still on the shelf:

- **Weapon mods at Mk III (option C):** a Mk III weapon buys one of three sidegrade mods that change a verb, not a number. The best long-term answer to "what is scrap for?", and the most design work. Suggested for after the zone enemies ship.
- **Cosmetics (option D):** paint, decals, a nameplate. Needs art the pipeline doesn't have yet (GDD-D46).
- **Salvage contracts (option E):** cut a blueprint's price by killing its zone's enemy a set way.
- **Heat levels after victory (option G):** start a climb with chosen modifiers for a scrap multiplier and a record. Only useful paired with a sink.

### "What makes it fun"

The GDD keeps it TBD (GDD-D27); kr0 said on Oct 28 to leave it for now. The draft line from the [fun pass record](../decisions/2026-10-28-fun-pass.md):

> Bringing the city down on a crowd, landing the heavy hit on the beat, and deciding, with a full wallet, whether to push one more wave.

### Content

- **The drones go dark after the Ministry Core (2026-11-22, city map thread, from [LORE-D13](../decisions/lore-decisions.md)):** once op 3 is taken, State drones lose central command. A possible rule: in the Glass Quarter and on Sweeps of earlier districts, State drones wander without a target until a mech comes within 20 m, or fire half as often; megacorp drones (the Glass Quarter's paired drones) are unaffected. A rule change, so kr0's call.
- **The Krew's goal in the Glass Quarter (2026-11-22):** kr0 named the first three districts' goals; the fourth is open. Candidates: free the megacorps' data vaults, or turn their towers' screens to the Krew's broadcast.
- **Convoy condition:** a scrap truck crosses the map on wave 2 and pays out if stopped. Raised by the [fun pass critique](../feedback/synthetic/2026-10-28-fun-pass-critique.md) as a sector condition that changes a decision; not added.
- **Metro Lab follow-ups (2026-11-02, architect):** after the first Metro Lab slice (BOARD.md plan), in rough order: 1 m voxels streamed near the camera with 2 m beyond; seam-face culling between chunks; chunk-level destruction (sky bridges, the tram viaduct and interchange spans as support-graph pieces, as Hardlight M1 does for Raid Lab); Netsight marks and routes for the three areas; enemy spawn zones and a drivable 8 m mech for a scale playtest; a Warden fight placed in the plaza siege; more area kinds (canal, tower-top, rail yard). None adopted.

- **Megacity planning names (2026-11-02, city-planner, from `design/city-planning.md`):** no lore ids yet, so all proposed. Zones: Ministry Core (government core), Xenu Spire (corporate spires), Foundry Belt (industrial belt), The Stacks (residential megablocks), the Undercity (sprawl under the viaducts; the word already appears in Hardlight's district bands). Network: Line 1 the Avenue line, Line 2 the Cross line, Line 3 the Freight line, the Plaza terminal, the Junction station, metro Central. Also proposed: two new MetroLab palette glows, GovRed `#e0283c` and Sodium `#ff9a2e`, appended after `Ink` so Raid Lab hashes stay. kr0 marked them 2026-11-02 (`feedback/human/2026-11-02-megacity-concepts-r1.md`): all kept; Glass Spine renamed **Xenu Spire**. Names stay proposed until lore entries exist.

- **Points of interest and city trim (2026-11-02, from kr0's ask; concepts ASSET-026 to 032; kr0's answers in `feedback/human/2026-11-02-poi-trim-concepts-r1.md`):** placeholder names kept by kr0, all still proposed: **the garage** (Krew garages run by mechanics and fixers; `place.garage`), **uplink nodes** (giant comms masts with satellite dishes, owned by the State or a megacorp, hacked by the Krew for a metro-wide pirate broadcast against State censorship; `place.extraction-point`, to redraw much taller), **the Night Bazaar** (black market under the El, with shady shops: VR sex shops, cybercafes, VR escape rooms, hugging lounges, hostess clubs; `place.night-bazaar`). Working names: the crew is **The Krew**, the government is **The State** (pseudo-communist propaganda, "cooperation is mandatory", a smile over a dystopia), megacorps are one ambiguous faction (insurance, healthcare, pharma, processed food, tech, robots; `faction.megacorps`); the only food is State-sanctioned **Nutrient+** (`term.nutrient-plus`). Signs are Chinglish (see `art/style/hardlight-ink.md`, Signs and lettering). Trim: shop signs (with a kr0 easter egg), State propaganda and a separate megacorp ad section, facade trim kit and street dressing, cut into decals and props later, with real lettering set in engine. The fixer is **Dao Mandela** (kr0, 21:03Z; `char.dao-mandela`). Still open: who leads the State. Megacorps are independent of the State but open cronies (kr0, 21:03Z).

- **Metro Lab planning names (2026-11-07, city-planner, from `design/city-planning.md`):** developer terms and generic words, no lore ids, all proposed: Showcase Street (the gallery map), the wall road and State wall (the core's edge, with gates), the spine and fight street (district streets), the limb stall (shop kind, renamed from "garage" because that name is now `place.garage`). Also proposed: a third MetroLab glow, Magenta `#e23dd0`, separate from brand pink, for corporate ads and accent light (kr0 has not answered). Shop neon is settled: kr0 kept the drawn colours (2026-11-07), so there is no tint at cut. "Megacity" and the preset names are working words, not lore.

- **Power plant ownership vs lore (2026-11-07, architect, for the lore-writer):** `faction.government` says raids target government districts and systems, "power, surveillance, transit", but kr0 made the power plant megacorp-owned (Review Desk, 2026-11-07), so Showcase Street gives it Ochre beacons, not State red. Not a contradiction yet, but the lore-writer should settle it: does the State run the grid through a megacorp contractor, does a raid on power hit a megacorp asset, or does the entry's "power" mean State distribution (substations, pylons) rather than the plant? Nothing in the GDD changes.

- **Street props and boards after the propaganda slice (2026-11-16, architect; outside the "Propaganda, billboards and street props" plan on `BOARD.md`):** the rest of ASSET-032 in game (drone charging post, benches, steaming manholes, trash heaps), the canon crew tag cuts (`tag-graffiti-1..7`, `tag-mural`) as real paste-over art instead of procedural glyph quads, moving video on the plaza screen and ad tower (pirate broadcast takeover in crew pink when the Krew hacks the uplink, after `b-hacked-skull`), and a Tripo lamp post. None adopted.

### Later (kr0, 2026-11-06)

- **Marker hint in the HUD control strip** (review J-7, 2026-11-08): the bottom control strip lists no "MMB flag", so a solo player learns the middle-click marker (GDD-D91) only from the Netsight map hint. Add it with the next claim of `HlHud`. kr0 renamed the marker **Ping** on 2026-11-10 (GDD-D100, Accepted), so the hint reads "MMB ping"; the string changes in workstream E.

- **A Netsight cast meter (parked by kr0, 2026-11-10):** the meter half of GDD-D99, once called Trace and then proposed as Exposure (GDD-D100 part 3). Every Netsight cast raised a per-pilot meter by 25 (0 to 100, decaying 2 a second); at 100 the State found the hack: a rooftop sniper dropped within 30 m of the caster and that pilot's Netsight map was jammed with static for 10 s, then the meter reset. kr0: "drop the netsight trace thing entirely for now." Parked, not rejected: it may come back if casting with the faster Bandwidth gains (D99's half that stands) proves too free. Its name must not be Trace (the R ability's name since GDD-D100).
- **Wave density on the larger map:** the same enemy counts cover a larger floor on a bigger district. Options: raise the level-1 counts, add a co-op multiplier, or let the sweep decide. kr0: later.
- **Art styles in Settings:** kr0: later, and the GDD stays clean of style: "i want the core GDD to be general to the prototype and art but detailed in mechanics and lore and gdd-design. currently we are trying out different prototypes to explore new mechanics, art styles, and lore."
- **Hosting co-op on GCP:** a dedicated server or our own relay on Google Cloud instead of Unity Relay (kr0, q-relay-project: "eventually we should explore hosting this in GCP"). Relay stays on the "Kr0" Unity Cloud project for now (TDD-D30).
- **Overtime (removed 2026-11-12, kr0, GDD-D102):** the optional sixth wave around the extraction point at 100% charge, called with F, every drop x1.5 and an automatic extract on its clear. kr0: "Let's get rid of overtime completely." Parked here in case a later push-your-luck choice is wanted; scaling difficulty comes first.
- **The climb and a story mode:** for Hardlight the climb keeps resetting (an action arcade game, Hardlight rules). Later, single player gets a story where players progress to new zones or even explore the whole city (kr0, q-climb-reset).

### Sim spatial grid (answered 2026-11-16)

kr0 marked this call Later on 2026-11-16 and asked for a separate technical thread to review and consolidate the codebase. The thread "Review and consolidate Hardlight codebase" owns it: [research/2026-11-16-hardlight-code-review.md](../research/2026-11-16-hardlight-code-review.md) (section "The spatial grid"). The quick, hash-neutral half (skip the pair loop for bodies that hold still) is in batch 1; the live grid waits for a TDD row.

- **A spatial grid for the sim's `Separate()` pass (mob performance, 2026-11-13):** the O(n^2) push in `RaidWorld.cs` costs 0.81 ms per tick at 200 enemies and 1.76 ms at 400 (the gate is 1 ms with 2 mechs). A grid is not provably hash-neutral: `Push` moves both bodies in place (Gauss-Seidel), so a pair that overlaps only after an earlier push in the same pass is still visited by the brute-force loop but a grid built at the start of the pass can miss it, and the pair order cannot be kept. Proposal: cell = 2 x the largest body radius plus the pass's largest push, a differential EditMode test (brute force against grid, bitwise-equal positions over 3,600 ticks with 400 mobs on seeds 1 to 20), and re-recorded goldens if any move. Low priority below about 300 mobs; kr0 decides as a TDD row. See `design/plans/2026-11-13-mob-performance-plan.md` step 7.

### Foundry Belt proposed names (2026-11-16, city-planner)

Working names for the op 2 district, none with a lore id yet (lore-writer: draft entries under `lore/_proposed/`; kr0 decides). Used in [city planning](city-planning.md) section 12 and the [district design](plans/2026-11-16-foundry-belt-district.md). **Foundry Belt** (the district; the old city-planning table already says "Foundry Belt"), **scrap yard**, **slag run**, **furnace canyons**, **smelter yard**, **cooling towers** and its **pump house**, **quay**, **control spire**, **slag yard** (the uplink podium), **ladle pits**, **ladle gantry** (Strike site 1), **east service tunnel**, and the four Convoy gates **weigh-gate**, **furnace gate**, **rail crossing**, **quay gate**. Building kinds: foundry hall, smelter, cooling tower, gantry, control spire. The foundry is State owned (kr0, 2026-11-16), so the State's `faction.government` is the owner; no new faction.

### Collection: left out of the first slice (2026-11-18, architect)

Out of scope of [GDD-D140](../decisions/gdd-decisions.md), [GDD-D141](../decisions/gdd-decisions.md) and [TDD-D45](../decisions/tdd-decisions.md); none is a rule until kr0 says so. A **megacorp ad set** (7 cuts, pays nothing; the Commerce family kept apart from State posters); an **Enforcer card** once the unit exists; **discovery by kill or per-pilot sight**; a **full-screen poster view** with a Dao comment and a 3D or turntable monster viewer; a **trophy** for 8 of 8 and 7 of 7; **new-poster pay at the tear** (needs every pilot's collection in `RaidSetup`); a collection that **survives a new campaign**; slogans per cut (lore-writer, only text grounded in `faction.government`).

### Dao pays for propaganda: left out of the first slice (2026-11-18, architect)

Out of scope of [GDD-D135](../decisions/gdd-decisions.md) and [TDD-D43](../decisions/tdd-decisions.md) (BOARD plan "Dao pays for propaganda"); none is a rule until kr0 says so.

- **Megacorp ads as targets** (GDD-D135's option a), and **pay by kind** (a billboard or the plaza screen worth more than a poster).
- **Body and dash contact** tearing posters down, and **billboards that take several hits** (a framed board shaking, then dropping).
- **Billboards as hazard props** that fall as collapses (already in `backlog.md`, Hazard props).
- **Board placement in `Gen`**, so the sim builds the target list itself instead of the view (TDD-D43 option a), and **`InputLog` carrying the target list**, so a replay of a raid where boards fell keeps its hash.
- **A garage records panel** that shows Torn and the other lifetime records, and **Dao barks** when a pilot tears boards down or hits the cap (lore-writer drafts, kr0 accepts).

### Smarter mobs: left out of the first round (2026-11-19, architect)

Out of scope of [GDD-D145](../decisions/gdd-decisions.md), [GDD-D146](../decisions/gdd-decisions.md) and [GDD-D147](../decisions/gdd-decisions.md) (BOARD plan "Smarter mobs"); none is a rule until kr0 says so.

- **Snipers** that relocate when a pilot camps under their perch, **Bulwarks** that screen drones in cover, **tick packs** that wait and rush together.
- **The Warden** on the camping rule (its barrage already lands on a still mech).
- **Lab possession** of the walker's sprint and stomp and the Juggernaut's hurl and call (the `RaidLab` puppet's second move).
- **A HUD flank marker** pointing at the drone behind you, and a **Krew comms bark** when the pilot is camping (lore-writer drafts).
- **A walker leap** onto the mech (GDD-D146 option b) and **drone dive attacks**.
- **The rooftop camper (round 2, reviewer F9, 2026-11-19):** a walker sees only within 4 m of height, so a pilot camping on a roof is never sprinted at; the flank drone and the Juggernaut's hurl still reach it. Left as it is until the playtester and game-feel play the roof case. If it is too safe, the smallest answer is a second flank drone for a camper standing 8 m or more above the floor (`HlTune.RoofDy`, `FlankMax` 2: the two lowest Ids take the slots 35 degrees either side of straight behind the aim, `RaidSquad.slotFor`). Bigger answers, not proposed yet: a walker that rams the building's base (a chunk quake), ticks drawn to the camper's wall.
- **A Marked hunter that cannot see its mech (QA1, 2026-11-19):** Marked hunters can walk a viaduct 16 m above the street for 30 s and more in no sight of anyone (also on main). The small fix is on `BOARD.md` ("QA1 fix"); a full answer is Marked drones and walkers that path to a spot the mech can see, not to the mech's floor cell.
- **A Lab slider for the new numbers** (`SquadFireGap`, `CampAfter`, `SprintHi`, `SprintTime`, `HurlEvery`, `CallMax`): they are `const` in `HlTune` and `HlRoster` now, so a sweep needs a rebuild.

### Alert Level: left out of the first slice (2026-11-30, architect)

Out of scope of [GDD-D234](../decisions/gdd-decisions.md) (BOARD plan "Alert Level panel and rename"); none is a rule until kr0 says so.

- **The code rename (M):** `Crackdown*` → `AlertLevel*` (sim fields, events, `HlTune.Crack*`, `CrackdownStrip`, the dev console's `crackdown`) and the hidden per-op number `OpStamp.Alert`, `RaidSpec` levels, `MissionMods` alerts → op tuning. About 90 files for Crackdown and 140 for Alert (many "alert" hits are guard sites, which keep the word); touches `Net/` messages and save or campaign-code keys (`Crack`, `ClimbCrack`), so it needs a protocol bump, a save migration check and a quiet tree (no other thread in `Sim/` or `Core/`). One mechanical commit, no rule change.
- **An op clock (S-M):** a run timer for the whole op (RoR2's run timer) beside the per-mission one: a saved `OpProgress` field counting mission seconds, shown on the report, the city map and the op's end card. Needs a save field in `Core/Campaign`.
- **Level names in the Krew's voice** for the comms when a named level comes ("They've gone to LOCKDOWN.").

## 3. Open calls

kr0 answered every earlier call on the Review Desk on 2026-11-06 (GDD-D80) and the ten calls of 2026-11-08 on 2026-11-08. The adopted ones became decision rows (GDD-D95 to D99) and left this list; the dropped ones are in section 4. On 2026-11-10 kr0 marked them: D98 Tandem Accepted, D95 Rejected, D96 changed into GDD-D101 (activate the boss, then hold the extraction zone; Accepted the same day). Later that day kr0 dropped D99's cast meter (parked in section 2, Later) and kept its faster Bandwidth, accepted D97 with the combo half only (no Bandwidth penalty), and accepted the names Ping (the marker) and Trace (the R ability) of GDD-D100. Extraction is GDD-D101 (D89's helipad and D94's lift were rejected); the first raid is GDD-D90 (Accepted). Nothing is open here today. A new call is an idea, not a rule: a yes moves it into the GDD with a decision row. Cost is S (a day), M (a slice), L (several slices).


## 4. Dropped, for the record

Not proposals any more; listed so they aren't suggested again without a decision.

- **Five pressure and fun calls (2026-11-08), dropped by kr0 on the Review Desk the same day:**
  - **Overwatch sweep:** a State searchlight cone sweeping the team's band every 40 s from wave 2; a mech lit 2 s got a drone pair and a sniper perch. Drop.
  - **Pods and the crate land ahead:** pods and the crate's Elite always on the path toward the extraction, 40 to 85 m ahead of the team. Drop.
  - **The cooked shot:** during the overheat lockout only a Perfect fires, at 1.5 times damage, ending the lockout; a Good or Miss adds 1 s. Drop.
  - **The deck comes down at wave 3:** a scripted collapse of the transit deck spans ten seconds after wave 3 clears. Drop.
  - **The wave is where you aren't:** the breather waits until a living mech stands in wave N's band. Drop; kr0: "keep the current hardlight rules."
- **Extraction by State freight lift (GDD-D94):** rejected by kr0, 2026-11-10; replaced by GDD-D101 (activate the boss, then hold the extraction zone).
- **Hack the uplink to open the boss wave (GDD-D95):** rejected by kr0, 2026-11-10.
- **Extraction at the helipad (GDD-D89):** rejected by kr0, 2026-11-08 ("instead of a helipad lets chose something more lore appropriate"); replaced by GDD-D94, extraction after the boss.
- **Desert rock music trial (GDD-D34):** dropped by kr0 on the Review Desk, 2026-11-06.
- **Phones (GDD-D58):** rejected by kr0, 2026-11-03 (GDD-D78); GDD-D29 stands. The mobile UI lab stays as history.
- **Accessibility options:** none for now (kr0, 2026-11-06: "do not support accessibility right now. remove all requirements for it").
- **Rerolls** of the next level's contract or condition: removed by kr0 on Oct 28 (GDD-D55).
- **Co-op Crossfire** (GDD-D44): rejected by kr0 on Oct 28.
- **Threat bands** (GDD-D39 first draft): replaced by enemies tied to zones (GDD-D40).
- **Redline on the light gun** (GDD-D36 first draft): replaced by the Redline vent shoulder part.
- **Hot hands contract and Magnet fault condition:** replaced by Close shave and Loose pillars.
- **Checkpoints every 10 levels:** break "lose the run, keep the garage".
