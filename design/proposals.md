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

- **Convoy condition:** a scrap truck crosses the map on wave 2 and pays out if stopped. Raised by the [fun pass critique](../feedback/synthetic/2026-10-28-fun-pass-critique.md) as a sector condition that changes a decision; not added.
- **Metro Lab follow-ups (2026-11-02, architect):** after the first Metro Lab slice (BOARD.md plan), in rough order: 1 m voxels streamed near the camera with 2 m beyond; seam-face culling between chunks; chunk-level destruction (sky bridges, the tram viaduct and interchange spans as support-graph pieces, as Hardlight M1 does for Raid Lab); Netsight marks and routes for the three areas; enemy spawn zones and a drivable 8 m mech for a scale playtest; a Warden fight placed in the plaza siege; more area kinds (canal, tower-top, rail yard). None adopted.

- **Megacity planning names (2026-11-02, city-planner, from `design/city-planning.md`):** no lore ids yet, so all proposed. Zones: Ministry Core (government core), Xenu Spire (corporate spires), Foundry Belt (industrial belt), The Stacks (residential megablocks), the Undercity (sprawl under the viaducts; the word already appears in Hardlight's district bands). Network: Line 1 the Avenue line, Line 2 the Cross line, Line 3 the Freight line, the Plaza terminal, the Junction station, metro Central. Also proposed: two new MetroLab palette glows, GovRed `#e0283c` and Sodium `#ff9a2e`, appended after `Ink` so Raid Lab hashes stay. kr0 marked them 2026-11-02 (`feedback/human/2026-11-02-megacity-concepts-r1.md`): all kept; Glass Spine renamed **Xenu Spire**. Names stay proposed until lore entries exist.

- **Points of interest and city trim (2026-11-02, from kr0's ask; concepts ASSET-026 to 032; kr0's answers in `feedback/human/2026-11-02-poi-trim-concepts-r1.md`):** placeholder names kept by kr0, all still proposed: **the Chop Shop** (Krew garages run by mechanics and fixers; `place.chop-shop`), **Uplink Crowns** (giant comms masts with satellite dishes, owned by the State or a megacorp, hacked by the Krew for a metro-wide pirate broadcast against State censorship; `place.uplink-crowns`, to redraw much taller), **the Night Bazaar** (black market under the El, with shady shops: VR sex shops, cybercafes, VR escape rooms, hugging lounges, hostess clubs; `place.night-bazaar`). Working names: the crew is **The Krew**, the government is **The State** (pseudo-communist propaganda, "cooperation is mandatory", a smile over a dystopia), megacorps are one ambiguous faction (insurance, healthcare, pharma, processed food, tech, robots; `faction.megacorps`); the only food is State-sanctioned **Nutrient+** (`term.nutrient-plus`). Signs are Chinglish (see `art/style/hardlight-ink.md`, Signs and lettering). Trim: shop signs (with a kr0 easter egg), State propaganda and a separate megacorp ad section, facade trim kit and street dressing, cut into decals and props later, with real lettering set in engine. The fixer is **Dao Mandela** (kr0, 21:03Z; `char.dao-mandela`). Still open: who leads the State. Megacorps are independent of the State but open cronies (kr0, 21:03Z).

- **Metro Lab planning names (2026-11-07, city-planner, from `design/city-planning.md`):** developer terms and generic words, no lore ids, all proposed: Showcase Street (the gallery map), the wall road and State wall (the core's edge, with gates), the spine and fight street (district streets), the limb stall (shop kind, renamed from "chop shop" because that name is now `place.chop-shop`). Also proposed: a third MetroLab glow, Magenta `#e23dd0`, separate from brand pink, for corporate ads and accent light (kr0 has not answered). Shop neon is settled: kr0 kept the drawn colours (2026-11-07), so there is no tint at cut. "Megacity" and the preset names are working words, not lore.

- **Power plant ownership vs lore (2026-11-07, architect, for the lore-writer):** `faction.government` says raids target government districts and systems, "power, surveillance, transit", but kr0 made the power plant megacorp-owned (Review Desk, 2026-11-07), so Showcase Street gives it Ochre beacons, not State red. Not a contradiction yet, but the lore-writer should settle it: does the State run the grid through a megacorp contractor, does a raid on power hit a megacorp asset, or does the entry's "power" mean State distribution (substations, pylons) rather than the plant? Nothing in the GDD changes.

### Later (kr0, 2026-11-06)

- **Flag hint in the HUD control strip** (review J-7, 2026-11-08): the bottom control strip lists no "MMB flag", so a solo player learns the middle-click Flag (GDD-D91) only from the Netsight map hint. Add it with the next claim of `HlHud`.

- **Wave density on the larger map:** the same enemy counts cover a larger floor on a bigger district. Options: raise the level-1 counts, add a co-op multiplier, or let the sweep decide. kr0: later.
- **Art styles in Settings:** kr0: later, and the GDD stays clean of style: "i want the core GDD to be general to the prototype and art but detailed in mechanics and lore and gdd-design. currently we are trying out different prototypes to explore new mechanics, art styles, and lore."
- **Hosting co-op on GCP:** a dedicated server or our own relay on Google Cloud instead of Unity Relay (kr0, q-relay-project: "eventually we should explore hosting this in GCP"). Relay stays on the "Kr0" Unity Cloud project for now (TDD-D30).
- **The climb and a story mode:** for Hardlight the climb keeps resetting (an action arcade game, Hardlight rules). Later, single player gets a story where players progress to new zones or even explore the whole city (kr0, q-climb-reset).

## 3. Open calls

kr0 answered every earlier call on the Review Desk on 2026-11-06 (GDD-D80). The calls below are from kr0's 2026-11-08 ask ("more pressure to make the players get to the other side of the map", "other mechanics to make the Hardlight prototype fun and more challenging"); the helipad extraction itself is GDD-D89 (Proposed) and the first raid is GDD-D90. Each is an idea, not a rule: a yes moves it into the GDD with a decision row. Cost is S (a day), M (a slice), L (several slices).

### Pressure that moves the team across the map (architect, 2026-11-08)

- **The wave is where you aren't.** Wave N still lands in band N, but the breather does not start until a living mech stands in band N: the HUD says "WAVE 3 · THE DECK" and the clock waits. The team cannot hold the plaza and let waves come to it, and the climb the GDD describes (Bands) becomes something the player does, not something the spawner does. Cost S (`BandOf`, `InBand` and `updateWave` exist; one gate and one HUD line).
- **Overwatch sweep.** From wave 2, a State searchlight cone sweeps the band the team is in every 40 s; a mech lit for 2 s gets a drone pair dropped at its feet and a sniper perch picked on it. Standing in one spot for 40 s is a choice with a price, and the cone is readable from the chase camera. Cost M (a sim light cone, two events, a view).
- **Pods and the crate land ahead.** Pods and the Elite that carries the salvage crate land on the nav path toward the pad, 40 to 85 m ahead of the team and never behind it. The heal you need is always a step further on, so the fight drifts east on its own. Cost S (`podNode` already filters by path length; add "ahead of the team"; `pickEliteSpawn` the same).
- **Hack the uplink to open the boss wave.** The two uplink marks the generator already places (a deck pillar panel and the plaza plinth) become the keys to waves 3 and 5: a mech holds E at the uplink in the wave's band for 4 s before the wave drops, and the Elite guards it. It gives the band a reason, teaches where the next fight is, and fits the Krew's hack fiction without a new name. Cost M.
- **The deck comes down at wave 3.** Ten seconds after wave 3 clears, the transit deck spans over the avenue creak and fall as one scripted collapse (the full 0.9 s warning, "SPAN DOWN"), leaving rubble where the team liked to camp. The centre stops being safe and the collapse rule is shown once per raid at full size. Cost M; risk: it spends the player's own weapon on a script, so it should be a sector condition, not every raid.
- **The boss arrives from the pad.** The wave-5 boss lands on the pad and walks toward the team, as the GDD already says of the Warden; the fight happens on the way to the exit, and killing it opens the pad behind it. Cost S (`pickBossSpawn` to the pad node; the boss already has its own flow field).
- **Standing still kills the combo.** The combo timer runs twice as fast while the mech has moved less than 6 m in the last 3 s, and Bandwidth gains need a moving mech. Chosen over a scrap tax: scrap is physical and a tax is unreadable, while the combo already has a meter the player watches. Cost S.

### Fun and challenge, not about movement (architect, 2026-11-08)

- **The cooked shot.** During the overheat lockout the heavy ring still runs, but only a Perfect fires: a cooked shot at 1.5 times damage that ends the lockout; a Good or a Miss adds 1 s to it. Heat becomes a bet the player can take instead of a wait, and the timing ring gets a high-stakes use. Cost S (`TimingRing.Judge` and `HeatLockout` exist).
- **Tandem.** In co-op, a Perfect landed within 1.5 s of the partner's Perfect on the same enemy chains: the stagger holds 1 s longer and both pilots gain +5 Bandwidth. It gives two players a reason to call targets and makes the shared fight feel shared. Cost M (needs the partner-down slice first).
- **Trace.** Every Netsight cast raises a Trace meter (+25, decays 2 a second); at 100 the State finds the hack: a sniper drops within 30 m of the caster and the map is jammed with static for 10 s. Netsight gets a cost beyond Bandwidth, casting in bursts is a risk, and "trace" is already an allowed genre word. Cost M.

## 4. Dropped, for the record

Not proposals any more; listed so they aren't suggested again without a decision.

- **Desert rock music trial (GDD-D34):** dropped by kr0 on the Review Desk, 2026-11-06.
- **Phones (GDD-D58):** rejected by kr0, 2026-11-03 (GDD-D78); GDD-D29 stands. The mobile UI lab stays as history.
- **Accessibility options:** none for now (kr0, 2026-11-06: "do not support accessibility right now. remove all requirements for it").
- **Rerolls** of the next level's contract or condition: removed by kr0 on Oct 28 (GDD-D55).
- **Co-op Crossfire** (GDD-D44): rejected by kr0 on Oct 28.
- **Threat bands** (GDD-D39 first draft): replaced by enemies tied to zones (GDD-D40).
- **Redline on the light gun** (GDD-D36 first draft): replaced by the Redline vent shoulder part.
- **Hot hands contract and Magnet fault condition:** replaced by Close shave and Loose pillars.
- **Checkpoints every 10 levels:** break "lose the run, keep the garage".
