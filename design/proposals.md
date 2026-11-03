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

## 3. Open calls

- **Wave density on the larger map:** the level design work scales the map 1.5× (216 × 48 m), so the same enemy counts cover about 2.25× the floor. Options: raise the level-1 counts, add a co-op multiplier, or let the sweep decide. The sweep plan covers it (tuning history).
- **Art styles in Settings during the voxel focus:** the GDD still offers Blockout, Cinematic and Ink, but only the voxel look is being built (GDD-D46). Keep all three in Settings, or show only Blockout until the renderer work starts? Blackout's night look needs only the voxel look either way.
- **Desert rock music trial (GDD-D34):** a third music direction for the ink prototype, which is paused as a look study (GDD-D46).

- **Phones (GDD-D58, Proposed Oct 29):** the [mobile UI lab](prototypes/mobile-ui-lab.md) has four playable touch layouts. kr0 tries them and picks one: drop phones again (GDD-D29 stands), keep phones as a second platform with one layout, or go phone-first. Adopting phones also needs a phone garage and menus, a left-handed mirror, and possibly analog legs in sim.js (the legs read 8-way WASD today).

- **One enemy roster (GDD-D66, accepted; these edits Proposed 2026-11-02, architect):** kr0 wants one set of enemies in the GDD, shared by every prototype, with no aliases, and kept the names riot drone, police walker, rooftop sniper and tick drone (GDD-D65). Needed, none applied until kr0 says yes:
  - GDD (`design/gdd.md`, Enemies and AI, and every mention in waves, zones, contracts and bosses): one roster table (id, name, role, base stats, tells). Patrol bot becomes Riot drone, Heavy loader becomes Police walker, Bounty sniper becomes Rooftop sniper, Scuttler becomes Tick drone. Bulwark, Warden and Enforcer stay. Each prototype's section lists which roster ids it uses, never new names.
  - Lore (nothing is canon, so kr0 decides): empty the `aliases` of `enemy.riot-drone`, `enemy.police-walker`, `enemy.scuttler` and `enemy.bounty-sniper`. Either (a) rename the two ids to `enemy.tick-drone` and `enemy.rooftop-sniper` and amend `lore/README.md` rule 5 to "never rename a canon id" (recommended, since all are proposed), or (b) keep the ids and change only the names. Update links in `lore/bible.md`, `frame.*` and `place.*`, then `npm run lore:check`.
  - Code and art: `Metr0niks.Core.RosterId` carries the seven roster names; the voxel `EnemyKind` (Bot, Loader, Sniper, Scuttler) maps to it in the migration (stage 5 of [the shared rules core](../decisions/2026-11-02-shared-rules-core.md)); `art/characters/` folder names follow the lore ids.
  - Still open: the Juggernaut and the Sniper pair (GDD-D51) are not in the roster yet; the voxel sector condition named Blackout collides with the Netsight power (GDD-D67).

## 4. Dropped, for the record

Not proposals any more; listed so they aren't suggested again without a decision.

- **Rerolls** of the next level's contract or condition: removed by kr0 on Oct 28 (GDD-D55).
- **Co-op Crossfire** (GDD-D44): rejected by kr0 on Oct 28.
- **Threat bands** (GDD-D39 first draft): replaced by enemies tied to zones (GDD-D40).
- **Redline on the light gun** (GDD-D36 first draft): replaced by the Redline vent shoulder part.
- **Hot hands contract and Magnet fault condition:** replaced by Close shave and Loose pillars.
- **Checkpoints every 10 levels:** break "lose the run, keep the garage".
