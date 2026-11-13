# Metr0niks GDD

Updated Nov 10, 2026 · @kr0 · The earlier GDD of a different build is kept in [legacy/block-gdd.md](legacy/block-gdd.md)

This GDD holds the rules of Metr0niks, the game. It is not tied to one build: lengths and speeds are design units, and everything specific to a prototype (engine, scale, key bindings, camera views, generated sizes, dev tools, status) lives in that prototype's own spec in [prototypes/](prototypes/README.md). It holds rules only. The reasons are in the [decision history](../decisions/gdd-decisions.md), ideas not adopted are in [proposals](proposals.md), and open calls are in [open questions](open-questions.md). Every number is a starting value for the tuning sweep ([tuning history](../tuning-runs/README.md)). Lengths and speeds are written in design units and the build scales them (see Mech building, Scale). Rules live in the shared rules core and the views only draw them ([TDD](tdd.md)).

## Overview

Metr0niks is a third-person co-op mech brawler in a megacity that covers the world. You drive and shoot in real time, fire a heavy weapon on an ATB timing hit, hack the city's grid with Netsight, and tear down the city for scrap that rebuilds your mech between raids.

**Pillars**

- **Every part is a tradeoff.** Each part changes power, armor, speed, weight and heat, so a bigger gun makes you slower and hotter. Upgrades sharpen a weapon; they never add raw stats.
- **The city is a weapon.** Pillars, overpass spans and rubble are as deadly as your guns, a collapse can hit you too, and Netsight turns the grid against its owners.
- **Drive in real time, hit on the beat.** Movement and light guns never pause; the heavy weapon charges on its own and rewards a well-timed release.
- **Scrap only counts if you get out.** A raid's scrap is banked only when you extract, and enemies race you for the drop pods that keep you alive.
- **Lose the run, keep the garage.** Dying sends the climb back to level 1, but parts, upgrades and banked scrap stay, so every climb starts stronger.

**Audience:** players who want a fun, arcade-like action game with good music: fans of Sonic, Jet Set Radio, Risk of Rain, the GameCube mech games and a little Mega Man.

**Scope:** the Raid, single-player or co-op with one mech per player, on PC with keyboard and mouse. Districts are procedurally generated from a seed.

**Non-goals:** no PvP, no other game modes, no touch controls, no accounts or server-held saves, no rejoining a raid, no map damage that carries between raids, and no accessibility options in this version (no remappable keys, colour-blind modes or reduced-effects setting). Production milestones and pricing are not part of this GDD.

**Look:** not part of this GDD. Each prototype explores its own art direction and the art lives in `art/`; rules never depend on the look.

## Story

Metr0niks is the name of the game and of its world: a sprawling city that covers the whole planet, with very little wilderness left, run by The State and its open cronies, the megacorps. The Krew is one of the renegade factions that fight back: like-minded libertarians who oppose the State, want people to be free, and scrap mechs together out of what the city throws away. The player pilots one of those mechs. Scrap is the Krew's only wealth, the garage is a chop shop in the underbelly, Netsight is how the Krew turns the city's own grid against its owners, and every raid is a strike on a State or megacorp district that ends in demolition. The names and the cast (so far Dao Mandela, Dz33, Spooky J and the player) live in the [lore bible](../lore/bible.md), which is the source of truth; this GDD names lore by id (`place.the-city`, `faction.government`, `faction.crew`, `faction.megacorps`) and never retells it.

## Core loop

- **Raid:** garage, drop in, four waves, then start the boss at the far extraction point (wave 5), kill it and hold the extraction zone while it charges, then extract. Waves 3 and 5 each hold an Elite or a boss. Extracting banks the raid's scrap and opens the next level. Dying loses the raid's scrap and sends the climb back to level 1. Each level carries an optional contract for bonus scrap. After every wave and at the end of the raid you see how you did.
- **Climb:** level 1 to level 5. Each level adds one new enemy. Every level has its own sector condition, contract and twist, drawn fresh for each climb. Level 5 ends with the Warden, a big boss carrying snipers. Extracting level 5 wins the climb. Between raids, spend banked scrap on parts, weapon upgrades, Netsight abilities and repairs.

## Raid rules

A raid is five waves in one generated district. It ends when the team extracts (after holding the extraction zone) or every mech is destroyed. There is no Overtime (removed by GDD-D102).

- **Waves:** each raid is 5 waves: 3 drones; 3 drones and 1 walker; 3 drones and 1 Elite; 4 drones and 1 walker; 4 drones, 1 walker and 1 Elite. A boss takes the Elite's slot on wave 3 from level 3 and on wave 5 from level 5; which boss comes is drawn per level (see Bosses). Snipers, tick drone packs and Bulwarks join the waves as Level threats says. Sector conditions change some waves. **Elites:** waves 3 and 5 each hold one Elite, from level 1 (the waves where the music changes). Where a boss comes, the boss takes the Elite's slot. The "Elite joins wave 4" twist adds one more. This list, Level threats and Sector conditions together are the only places the wave structure is defined.
- **First raid opener:** at level 1, wave 1 is 2 riot drones instead of 3, dropped 6 s apart, the first in sight within 40 m in front of the insertion, and the breather after wave 1 is 6 s instead of 3. From level 2 on, wave 1 is as the list above says.
- **Wave pacing:** enemies drop in one every 0.8 s, the boss first, then walkers and Bulwarks, then Wreckers, then drones, then tick drone packs (a pack lands together). Each lands on an open street cell more than 10 m from every living mech when one can be found; the boss lands as Boss placement says. A wave is clear when its queue is empty and no enemy is left; the next wave starts after a 3 s breather, except wave 5, which waits for the extraction point to be activated (see Extraction).
- **Bands:** the district climbs from the Undercity up to the podium in five bands. Wave N lands in band N, 60 to 100 m from the mechs along the nav path, so the raid climbs; wave 5 lands around the extraction point on the podium (see Extraction). Wave 1 lands in sight of the insertion. The last two enemies of a wave are marked on the HUD and hunt the mechs.
- **Levels:** each raid is one level, from 1 to 5. Per level above 1, a value grows by a fixed share of its level-1 value: the walker count (and the snipers and Bulwarks that follow it) by 35% (rounded), walker health by 20%, the drone count (and the tick packs that follow it) by 15% (rounded), drone health by 10%, enemy damage by 8% and scrap drops by 20% (rounded). So level L has 1 + 0.35 × (L − 1) times the level-1 walker count. The boss and Elite counts do not change. Contract pay and the revive price keep their own 10% step.
- **Level threats:** every roster enemy can appear from level 1, in one mix for every level (a mixture of enemies on each level is the rule; the climb's growth and its bosses make the levels differ). Per wave: wave 2 adds 1 rooftop sniper and a tick drone pack of 3; wave 3 a pack of 3; wave 4 a pack of 4 and 1 Bulwark; wave 5 1 rooftop sniper, a pack of 4 and 1 Bulwark. Snipers and Bulwarks grow with the walker count, tick packs with the drone count (packs are capped at 6 ticks). The Wrecker is the roster's one enemy not yet placed in a wave; the Warden is level 5's boss.

  | Enemy | Part that answers it |
  | --- | --- |
  | Riot drones, police walkers, the rooftop sniper | None needed: the starter build |
  | Tick drone packs | Arc caster |
  | Bulwark | Redline vent, Seismic hammer |
  | Wrecker | Breach charges |
  | The Warden | Overdrive core, Grav-skids |

  Every part is for sale from level 1; the table only says which part answers which enemy.

- **Twists:** each level draws one twist from the climb's seed: the insertion is one band further on, wave 4 lands in another band, or an Elite joins wave 4. (Wave 5 always lands at the extraction point, so no twist moves it.) The garage shows it on the next-level card.
- **Extraction point:** every district has one extraction point on the podium, on the far side from the insertion: at least 70% of the district's longer side from the insertion as the crow flies (the Deeper insertion twist may shorten it, never under 50%), on a clear floor with room for the full zone. The point is a physical **uplink terminal** (the State's uplink node). There is no zone until the terminal is activated; then its **zone** grows out of the terminal to a ring of 30 m radius (GDD-D103; was 16). A mech counts as inside while it is within the zone's radius at that moment, standing within 12 m above or below its floor or in the air above it up to 24 m over its floor (a jump or jet keeps it in). The point is not the next level's drop-in: each level is a new district.
- **Extraction:** after wave 4 the raid ends in three steps: approach the uplink terminal, activate it to start wave 5, then hold the zone that grows out of it while it charges.
  - **Approach ("Get to Uplink"):** wave 4 ends like every other wave: its clear gives the wave-cleared sting and report, and then the raid is in the approach, not a wave (GDD-D107). When wave 4 clears (after its revive check), no timer starts wave 5, and a wave-4 pod not yet dropped never drops (one already falling or on the floor stays until the Extract prompt). The terminal lights a beacon seen from anywhere (no zone yet), the HUD gives its distance with an edge arrow, Netsight shows it and the route, and a trail of scrap cubes (3 to 5 per route waypoint) runs from where wave 4 cleared to the point. Until the point is activated a light approach trickle comes, a few enemies and never a wave: nothing for the first 10 s after the clear, then one drone every 12 s, dropped 40 to 80 m ahead of the team along the route (never behind), at most 2 alive, and it never grows however long the team waits (so farming before E stays possible but slow).
  - **Activate:** any living mech within 4 m of the terminal (standing within 8 m of its floor, or in the air over it up to 24 m) holds the activate key (E) for 2 s; letting go or stepping out of reach restarts the hold, and holding E anywhere else does nothing. Wave 5 drops at once: its boss, or the Elite that holds the boss slot, lands by the terminal (see Boss placement) and the rest of the wave 45 to 90 m around it, at least 15 m past the full zone. As it drops, the zone grows out of the terminal from nothing to its full 30 m over 6 s. The approach trickle stops.
  - **Charge:** when wave 5's boss (or Elite) dies, the zone (fully grown by then) charges from 0 to 100%. With every living mech inside it fills in 60 s; with only some inside it fills at that share (one of two pilots inside: 120 s); with nobody inside it pauses and never drains. The charge counts living mechs only, so a lone survivor fills it at full speed. The rest of wave 5 fights on, and a charge trickle comes to the zone: one drone every 8 s landing 70 to 110 m from the terminal, never inside the zone, at most 4 alive, one more per drop every 20 s, and a walker with each drop from 30 s into the charge.
  - **Trickle enemies** (approach and charge) are never marked as a wave's last enemies, are never recalled as stragglers (no Unstuck drop-in near the mechs), and pay half their scrap, so waiting is deadlier, never richer.
- **Extract:** when the zone reaches 100%, a prompt gives you 6 s: press Extract (Enter) to go now; if nobody presses, you extract when it runs out. Every living mech extracts with the team, inside the zone or not. On extract, scrap cubes still on the floor are lost (grab them or hold the zone), the scrap the mechs picked up is banked and the next level opens. There is no cash-out earlier: scrap is all-or-nothing until you extract. Leaving early, including closing the game mid-raid, counts as a death.
- **Contracts:** every level draws one contract from the climb's seed; no two levels of a climb share one. The garage shows it before you drop in and the HUD tracks it. Completing it adds 15 scrap × (1 + 0.10 × (level − 1)), rounded, to the completing mech's raid scrap at once, so a death still loses it; in co-op each living mech gets the full amount. A contract that can't be done on that level (Clean sweep under Cold front, Eviction or Crush when that level has no sniper or no span) is not drawn. Failing one costs nothing.

  | Contract | Do this in one raid |
  | --- | --- |
  | Crush | Kill 3 or more enemies with one collapse |
  | Bring it down | Drop 2 overpass spans |
  | Eviction | Knock the sniper off its perch twice |
  | Full combo | Reach a ×4 combo |
  | Clean sweep | Take every pod that drops (at least 5) |
  | Untouchable | Clear wave 3 losing less than 20% of max armor |
  | Close shave | Extract with less than 15% of max armor |
  | Blitz | Clear waves 1 and 2 within 75 s of wave 1 starting |
  | Wrecking crew | Destroy 400 blocks |
  | Repo man | Kill 2 enemies that took a pod |

- **Sector conditions:** every level draws one condition from the climb's seed; no two levels of a climb share one. Level 1 draws only from the milder ones (Reinforced, Heat wave, Cold front, Scrap storm, Pod rain). The garage shows the next level's condition beside its contract; the drop-in announces it and the HUD shows its icon.

  | Condition | Effect for the whole raid |
  | --- | --- |
  | Brittle city | Chunks break at 12% of blocks lost instead of 20% |
  | Reinforced | Chunks break at 30% instead of 20%; collapse scrap doubles |
  | Loose pillars | Every pillar's lowest chunk starts having lost 15% of its blocks, one or two hits from breaking |
  | Heat wave | Heat drains 30% slower |
  | Cold front | Heat drains 30% faster; only one pod per wave |
  | Scrap storm | Scrap drops +30%; every wave adds one drone |
  | Night | Enemies see 30% less far; you see the street lit within 12 m of your mech, plus muzzle flashes and blasts |
  | Pod rain | Two pods every wave; drones go for a pod at any health |
  | Sniper's nest | Each boss wave brings one extra rooftop sniper (with the Warden, a fourth rider) |

- **Kill credit:** a kill belongs to the last mech that damaged the enemy within 3 s, or to the mech that broke the chunk whose collapse, topple or spill killed it. Kills by events an enemy started (a Wrecker charge, a tick drone blast, an enemy's Strike beacon) belong to nobody: they still drop the demolition bonus but count for no combo, contract or stat. Scrap stays physical: the cubes go to whoever picks them up.
- **Victory:** extracting level 5 wins the climb and shows a victory screen. Its button starts a new climb at level 1 with every part, upgrade and banked scrap kept.
- **Armor:** every level starts with every mech at full armor.
- **Lose condition:** a mech is destroyed when its armor reaches 0. The raid is lost when every mech is destroyed.
- **On death:** you lose all scrap from the raid and the climb goes back to level 1 on a new seed, saved at once. Parts you own, weapon upgrades, Netsight unlocks and banked scrap are never lost. No wear is applied on a death. The reset target is a setting (default level 1).
- **Starter mechs:** the starter build (minigun, pile-bunker, jump-jets, Reactor Mk1) is free and can't be lost, so a player with 0 scrap can always deploy.
- **Progression and saving:** mechs progress only in raids. The save is a versioned local file holding your build, owned parts with wear and upgrade levels, banked scrap, your Netsight hand and ability levels, the level, the climb's seed, your Netsight unlocks (Supply and the third slot), and lifetime records. It is written at once on every extract, death, purchase, repair and upgrade, and a raid left half-way counts as a death on the next load. A save that fails validation is refused.
- **Seed:** every climb has its own seed, which decides the district, where enemies land, pod times and types, contracts, sector conditions, twists, which enemy becomes an Elite and other random draws. Every new game and every restart after a death or a victory draws a new random seed. At level 1 the garage shows the seed and lets you type a different one, a whole number from 1 to 2,147,483,000, to replay or share a climb; a typed seed is used for that climb only. In co-op the room plays the host's seed.

**Co-op:** two players share one raid and one district, one mech each; the host is player 1 (orange) and the guest player 2 (cyan). There is no friendly fire: player weapons, the mortar and the flash-vent only hurt enemies, and only collapses hurt mechs from your own side. Co-op plays the host's campaign. Each mech keeps its own scrap wallet from the cubes it picks up. Co-op never pauses.

**Ping (the crew marker):** any pilot can drop a Ping where the crosshair points, or at the Netsight map cursor. On the ground or a wall it reads "Here", on an enemy "Enemy" (it follows the enemy), on a pod "Pod" and on the salvage crate "Crate". Every pilot sees it in the dropper's colour with its label, its distance, an arrow at the screen edge when it is off screen, a pictogram on the Netsight map and a short sound. It lasts 8 s (an Enemy or Pod ping ends sooner when the target dies or is taken); each pilot has at most 3 at once, a new one replaces their oldest, and pinging your own ping again removes it. It works solo too. A Ping changes nothing in play: no Bandwidth, no damage bonus, no reveal (that is Trace's job, see Netsight).

**Partner down and revive:** if one mech is destroyed, the other fights on, and the dead player's camera follows the survivor.

- When a wave (1 to 4) clears and the survivor's raid wallet holds the revive price, the survivor pays it and the destroyed mech returns beside the survivor with 30% of its max armor. If the wallet is short, the partner stays down and the check repeats at the end of the next wave.
- The revive price is 40 scrap at level 1, scaled with the level like scrap drops: 40 × (1 + 0.10 × (level − 1)), rounded.
- No revive happens after wave 5; the raid extracts instead. A mech destroyed after the wave-4 clear (the approach, wave 5 or the charge) stays down; only the living count toward the zone (kr0, 2026-11-12).
- A mech that is down when the team extracts still banks the scrap it picked up. Revived or not, its fitted parts take wear on extract like any mech's.

**Leaving a co-op room:** if a partner leaves or loses connection, their mech is destroyed and the other player fights on alone. The room closes when the raid ends. In the garage, a player whose partner left can drop in alone.

**Co-op campaign:** the host owns the room's campaign.

- The room plays the host's level, seed and open threats. The guest brings their own build, owned parts, upgrade levels and banked scrap.
- On extract, the host's campaign advances one level. Each player banks the scrap they picked up into their own save, and wear goes on each player's own parts. The guest's own level and seed don't change.
- On a death (every mech destroyed), the host's campaign goes back to level 1. The guest loses their raid scrap; the guest's own level doesn't change.
- A guest who leaves mid-raid loses their raid scrap and nothing else. A host who leaves mid-raid ends the room for both: it counts as a death for the host's campaign, the guest loses their raid scrap and nothing else, and both return to the title screen.
- Victory: extracting the host's level 5 wins the host's campaign. Both players see the victory screen; only the host's campaign restarts.

**Durability:**

- When you extract, each fitted part that is not a starter part gains wear equal to 10% of the damage your mech took in the raid, divided by its max armor. Damage counts when it is taken, even if a pod or the Nanite core heals it later. Losing 100 armor on a 100-armor mech adds 10% wear to every such part.
- Wear adds up across extracts and stops at 100%.
- Wear cuts every stat change that helps you (more power, armor or speed, less weight or heat) by that percentage; stat changes that cost you, special abilities and weapon upgrade levels stay as they are.
- Starter parts never wear and always repair free.
- Repairing a part restores it fully and costs its price × its wear × 25% for common parts, 50% for rare and 75% for epic, rounded up.
- The garage has one Repair button. It repairs worn fitted parts in slot order (Core, Arm-R, Arm-L, Shoulder, Legs, Reactor), and skips a part the banked scrap can't cover.

## Controls and camera

A third-person twin-stick: the legs and the torso are controlled separately, so you can retreat while aiming forward.

| Input (keyboard and mouse) | Action |
| --- | --- |
| WASD or arrow keys | Leg direction (camera-relative): momentum, turn radius, traction |
| Mouse | Torso aim, independent of the legs; weight and some parts slow how fast it tracks |
| Left mouse button (hold) | Right-arm light gun |
| Right mouse button (press, hold, release) | Left-arm heavy weapon: starts its timing ring, release to fire |
| Q | Shoulder active, if one is fitted (the siege mortar, Cryo flash-vent, Breach charges or Redline vent) |
| Shift | Dash in your drive direction (or leg facing if standing), on the ground or in the air |
| Space | Jump-jet, the vertical boost; one per airtime, back on landing |
| Tab | Toggle the Netsight map: press to open, press again or Esc to close. While it is open, keys 1 to 3 cast the ability in that hand slot at the map cursor (the third once it is unlocked) |
| R | Trace, always available (see Netsight) |
| Middle mouse button | Ping: a crew marker where the crosshair points, or at the Netsight map cursor (see Co-op) |
| E (hold) | Activate: hold 2 s at the uplink terminal to start wave 5 (see Extraction) |
| Esc | Pause (single-player only; the window losing focus also pauses) |
| Enter | Press the main button of an open overlay; when the zone is charged, extract now |
| 1, 2 | Outside the map, call in the supply in that slot at the cursor |

- **Camera:** a third-person camera behind the mech; how many views it offers is a prototype choice. Walls between the lens and the mech fade out of the way so the mech is never lost. Taking damage never moves or zooms the camera. Screen shake comes from your own heavy shots, rail shots and mortar launches, blasts, a walker's charge hitting you, chunks breaking, collapses and pod landings.
- **Low health:** below 35% armor the armor bar turns red and a dark red vignette creeps in from the screen edges, up to 75% opacity at 0%. Collapse shadows and pod markers always draw on top of the vignette.
- **Aiming:** the crosshair ray follows the first solid face under the cursor and snaps to an enemy under it. That snap is how you target the rooftop sniper. The torso lags the crosshair; a diamond shows where it really points.

## Combat

Combat runs on two layers: the right-arm light gun fires in real time, the left-arm heavy weapon charges on an ATB bar and lands on a timing hit. Movement never stops for either.

**Light weapons (real time, left mouse)**

- Fire while held; each shot adds heat. Damage is multiplied by power ÷ 100 and by the weapon's upgrade level (see Weapon upgrades). The same holds for heavy weapons and shoulder actives.
- Light weapons: minigun, shotgun, plasma cutter, rail rifle.

**Heavy weapons (ATB, right mouse)**

- The pile-bunker, bunker-buster cannon and mag-winch share one ATB bar. It fills in 6 s divided by power ÷ 100 (doubled while overclocked).
- When full, press and hold the right mouse button to start the timing ring. The ring reaches its target 1.0 s after the press. Release to lock it: the grade comes from how far the release is from 1.0 s. If you are still holding 1.31 s after the press, it fires as a Miss.
- You keep driving and aiming while the ring runs.

| Timing result | Release time after the press | Damage | Heat |
| --- | --- | --- | --- |
| Perfect | 1.0 s ± 0.086 s | 200% | 28 |
| Good | 1.0 s ± 0.31 s, outside Perfect | 100% | 28 |
| Miss or ring closes | earlier than 0.69 s, or still held at 1.31 s | 50% | 28 |

- **Presentation:** the ring is drawn at the crosshair, shrinking onto a target ring. The windows above are times, so they hold at any framerate. The grade stamp and sound land on the frame of the release.
- **Pile-bunker by grade:** its block damage scales the same way (200%, 100%, 50%), and a Perfect also hits a wider strip and cores two blocks deep. It knocks enemies back 3 m on a Perfect, 1 m on a Good and not at all on a Miss. The knock follows the torso aim with a pull of up to 9 degrees toward a pillar in that cone, so a knocked body that hits a chunk damages it.
- **Bunker-buster and mag-winch by grade:** the grade changes their damage to enemies only. The bunker-buster's blast always carves the same 3×3×3 hole. The mag-winch reaches 10 m instead of 8 m on a Perfect and tears out a pillar's base only on a Perfect.
- After any shot the weapon extends for 0.12 s. After a Miss the pile-bunker and mag-winch retract for 1.5 s: they can't re-arm and the torso turns at half speed. The bunker-buster has no retract on a Miss (an overheat is different, see Edge cases).

**Combo and stagger**

- **Combo:** a counter from ×1 to ×4 shown beside the heat bar, and on the cursor ring only while it is ×2 or more. Each Perfect raises it by one, up to ×4. A Good holds it. A Miss, a ring that closes, a ring cancelled by an overheat, or 16 s without a heavy shot drops it back to ×1. **Standing still drains it faster:** while the mech has moved less than 6 m in the last 3 s, that timer runs twice as fast (8 s instead of 16 s), and the combo meter shows it draining faster. Holding the extraction zone usually counts as standing still. Bandwidth is not affected. Destruction doesn't break it.
- **Combo reward:** an enemy credited to you while your combo is ×2, ×3 or ×4 drops 10%, 20% or 30% more scrap. At ×4 your ATB fills 25% faster. In co-op each player has their own combo.
- **Stagger:** a Perfect staggers every enemy it hits for 1.0 s. A staggered enemy stops moving, can't fire, charge or jump, loses any tell in progress, and takes 50% more damage from every source. Stagger stacks with knockback. A staggered walker's charge stops. A staggered sniper's shot is cancelled and its jump timer pauses.
- **Tandem (co-op):** a Perfect that lands on an enemy within 1.5 s of the partner's Perfect on the same enemy chains: it deals 50% more damage, the stagger holds 1 s longer, and both pilots gain +5 Bandwidth. One chain per stagger. Solo has no Tandem.

**Damage order**

Every hit on an enemy is worked out in this order, then rounded once at the end:

1. **Blocked?** A Bulwark's shield blocks the whole hit if it arrives within 60° of its front, and so does the Juggernaut's raised shield (GDD-D105), except a Perfect heavy. Nothing below applies. A gun shot stopped by a Juggernaut ricochet block flies back at its damage after step 6, × 0.5, rounded once.
2. **Base damage** of the weapon, shell, blast or collapse.
3. **× power ÷ 100**, for player weapons and shoulder actives only. Collapses, hazards and pod strikes ignore power.
4. **× upgrade level:** 1.0, 1.1 or 1.2 for Mk I, II or III.
5. **× 1.25 under Overclock**, for the Overclocked pilot's own weapons, heavies and shoulder actives (GDD-D107); collapses and hazards ignore it.
6. **× timing grade:** 2, 1 or 0.5 for a heavy weapon's Perfect, Good or Miss; 1 for everything else. A Tandem Perfect is a further × 1.5.
7. **× 1.5 if the enemy is staggered.**
8. **× 1.25 if the enemy is traced.**
9. **× armor resistance:** 0.5 for the minigun and shotgun against walkers and a Bulwark's body, and for the Arc caster against walkers; 1 otherwise.

Collapse, hazard and pod-strike damage to enemies scales with the level instead (see Destruction). Damage to mechs is the enemy's base damage × (1 + 0.08 × (level − 1)) × 1.25 for an Elite, then rounded; power, upgrades and grades don't apply. Speed multipliers stack the same way: an ATB bar fills in 6 s ÷ (power ÷ 100) ÷ 1.5 under Overclock ÷ 1.25 at a ×4 combo, and a light gun fires 1.5 times as often under Overclock.

**Shoulder actives (real time, Q)**

- The siege mortar and the flash-vent use no timing ring. Each has a cooldown: the mortar 7 s (recharges faster with power), the flash-vent 10 s. Breach charges and the Redline vent work the same way (see Parts list).

**Heat**

- Heat runs 0 to 100. Light shots, the heavy weapon, the mortar and dashes add heat; heat drains at 20 per second at the base heat stat.
- Under Overclock every heat gain is × 1.5 (GDD-D107), after the heat stat below.
- A heat stat below 100 multiplies every heat gain by 1 + (heat stat − 100) ÷ 200. A heat stat above 100 multiplies it by 1 + (heat stat − 100) ÷ 100. Drain is 20 × (1 + (100 − heat stat) × 0.015), never below 40% of 20.
- At 100 the mech overheats for 3 s: light guns, dashes and the mortar lock, the heavy weapon can't start a ring, a running ring is cancelled, and heat falls to 0 over the lockout. The Cryo flash-vent ends a lockout at once.
- **Redline:** with the Redline vent fitted, press Q to go into Redline for 5 s. Nothing locks during Redline: guns, dashes and rings all work, and heat can climb past 100 up to 130. Every point of heat above 100, net of drain, costs 0.5 armor; that counts as damage taken for wear and for Untouchable, but not for the Nanite core's "3 s without damage". Q also works during a lockout: it ends the lockout and starts Redline, the clutch use. When Redline ends with heat above 100, the mech locks out for 3 s plus 1 s for every 10 heat above 100; at 100 or below nothing happens. The vent then recharges for 14 s. The heat bar glows white-hot and the cockpit voice calls it. Because it uses the shoulder slot, it never combines with the flash-vent or the mortar.

**Damage to structures**

- Every hit on a block puts half its damage into the block. Power scales block damage only for the light guns; heavy weapons and the mortar do the same block damage at any power, and upgrade levels never change block damage.

**Tunables**

| Tunable | Value |
| --- | --- |
| Tick | 1/60 s |
| ATB base fill time | 6 s |
| Timing ring | target at 1.0 s; auto-Miss at 1.31 s |
| Perfect and Good windows | ± 0.086 s and ± 0.31 s around 1.0 s |
| Timing multipliers | 2, 1, 0.5 |
| Heat per heavy shot | 28 |
| Minigun heat per shot | 3.2 |
| Dash | 10 heat; speed, distance and duration are set per prototype |
| Jump-jet | one per airtime, 10 heat |
| Heat drain per second | 20 |
| Overheat lockout | 3 s |
| Structural share of damage | 50% |
| Combo | ×1 to ×4; drops after 16 s without a heavy shot (8 s while the mech has moved less than 6 m in the last 3 s); scrap +10% per step above ×1; ATB +25% at ×4 |
| Stagger | 1.0 s; +50% damage taken |
| Tandem | within 1.5 s, same enemy; ×1.5 damage, +1 s stagger, +5 Bandwidth each; one per stagger |
| Overclock | 15 s; attack speed × 1.5, damage × 1.25, heat gain × 1.5 |
| Approach trickle | 10 s grace after the wave-4 clear; then 1 drone every 12 s; at most 2 alive; no growth |
| Redline vent | 5 s; cap 130 heat; 0.5 armor per heat above 100, net of drain; lockout 3 s + 1 s per 10 heat above 100 if it ends above 100; 14 s recharge |

**Edge cases**

- **Redline at low armor:** Redline can destroy your own mech. Armor never stops it; the low armor alarm and the cockpit voice warn you.
- **Perfect on a staggered enemy:** the stagger restarts at 1.0 s; it never adds up.
- **Overclock at a ×4 combo:** the two speed-ups multiply (see Damage order).
- **Overheat during a ring:** the ring is cancelled and nothing fires: no damage, no heat. The bar empties and the arm retracts for 1.5 s, the bunker-buster included. The HUD shows it as a Miss.
- **Venting during a lockout:** the Cryo flash-vent sets heat to 0 and ends the lockout.
- **Pressing while charging, locked out or retracting:** nothing fires and the HUD shows the state.
- **Mortar target closer than 4 m:** nothing fires and the cooldown doesn't start.
- **Jump-jet in the air:** a second press does nothing until you land; walking off a ledge keeps your one jet.

## Netsight

Netsight is the mech's hack of the city grid: a holographic overview map of the district where the crew's abilities are played. It serves the pillar "the city is a weapon". Every pilot in co-op can open it.

- **Open and close:** Tab toggles the map. While it is open the mech braces: it cannot move or fire and takes half damage. Time does not slow, solo or co-op. A braced mech shows a shield dome so a partner knows to cover.
- **The map:** a holographic overview of the district: enemies as heat signatures, mechs as icons in their player colour, supports drawn with load lines. Enemies, markers, pods and Pings are small pictograms with a legend; once the extraction point opens, the map shows it, its zone and the route. The cursor previews an ability's footprint and how many enemies it covers.
- **Abilities:** there are four Netsight abilities: Blackout, Decoy, Supply and Trace. Trace is every pilot's default ability (the Krew traces the State bots' signal): it is always on R and never sits in the hand. The other three go in the hand, which has three slots, picked in the garage. Every pilot starts with Blackout and Decoy in the hand; Supply and the third slot are locked until a salvage crate gives them: they are two of the items a crate can hold (see Garage and drop pods, Salvage crate). The hand is part of the loadout and the save. It shows as cards at the bottom of the HUD with a cost, a glow when affordable and a pulse on every Bandwidth gain.
- **Casting:** a hand ability is cast from the map with key 1, 2 or 3, in hand order, at the map cursor. The map stays up for 0.4 s to show the result, then the cast ends. Every cast is instant. Trace is cast with R at any time, without opening the map.
- **Upgrades:** each ability can be upgraded twice, from Mk I to Mk III, in the garage, like a weapon. Upgrades mix a cheaper cast with a stronger one: each level cuts the ability's Bandwidth cost by 15% (Mk II 85%, Mk III 70% of the base, rounded), and Mk III also strengthens the effect: Blackout's circle grows to 30 m, Decoy holds for 12 s, Supply's pod lands 1.5 s after the cast instead of 3 s, and Trace lasts 12 s. An upgrade costs 35 scrap for Mk II and 70 for Mk III, the same for every ability, so all four to Mk III cost 420. The level belongs to the ability and is never lost, not on a death either.
- **Bandwidth:** the casting meter, 0 to 100, one meter per pilot, filled by that pilot's own Perfects, credited kills and chunk breaks. There is no passive fill, and gains never depend on whether the mech is moving. Gains: Perfect +15 (only when the heavy hits an enemy; a wall chunk pays only its chunk break, GDD-D102), walker kill +8, rooftop sniper and Bulwark kill +9, drone kill +3, tick drone kill +2, chunk break +3, boss kill +40, a Tandem chain +5 to each pilot. Overflow is wasted. A raid earns about 200 to 280, so 4 to 6 casts: abilities are meant to be used often.

| Ability | Cost at Mk I | Effect |
| --- | --- | --- |
| Blackout | 40 | Cut the network in a 24 m circle for 10 s. Every enemy inside shuts off. Drones fall out of the sky and are disabled where they land; walkers, Bulwarks and Wreckers power down where they stand. A disabled enemy cannot move, fire, charge or plant, and cannot take a pod. Enemies that enter the circle shut off on contact; shut-off enemies take damage normally and a Perfect staggers them as usual. When it ends, survivors reboot in place. Bosses resist (see Edge cases) |
| Decoy | 25 | A hologram of a mech. Enemies within 60 m walk to it for 8 s and do not shoot or charge |
| Supply | 50 | A pod lands where you choose on the map, never on the pilot: at least 4 m from every living mech, like any pod. Enemies race for it like any pod |
| Trace | 20 | Every enemy in the district is outlined through walls for 8 s and takes 1.25 times damage. Sniper perches show. 3 s cooldown |

**Edge cases**

- **Blackout on bosses:** a boss shrugs it off faster: it shuts off for 30% of the duration (3 s at Mk I) instead of 10 s. The Warden's riders and platforms are ordinary enemies and shut off for the full time.
- **Blackout on mechs:** it never affects mechs, hazards, pods or the city.
- **Overlapping circles:** do not stack; an enemy's shut-off timer is the longest remaining.
- **Late entrants:** an enemy that walks into a circle shuts off for the time the circle has left, at least 0.5 s so it does not flicker, and every shut-off enemy reboots when the circle ends.
- **Dropping in:** an enemy that lands inside a circle shuts off for at most 3 s, so a cast at the start of a wave cannot skip it.
- **Reboot:** survivors get 0.6 s of grace when they reboot, and any charge or wind-up they had restarts from zero.
- **Kills while shut off:** an enemy killed while shut off pays the normal half of its scrap, even on a Perfect.
- **Latched tick drones:** a tick drone latched to a mech lets go and is disabled where it hangs or falls.
- **Snipers:** a shut-off rooftop sniper stays on its perch, disabled, and fires again when it reboots.
- **Casting with too little Bandwidth:** nothing happens, the card flashes and a "You need more bandwidth" warning shows. This applies to Trace on R too.
- **Co-op:** each pilot has their own hand, ability levels and Bandwidth meter, and pays by their own level; a braced mech that is hit takes half damage.

## Mech building

A mech is a frame with six slots: Core, Arm-R, Arm-L, Shoulder, Legs and Reactor. The frame sets the base stats and every part changes them. There are no raw stat upgrades: a mech gets stronger by fitting different parts and by upgrading its weapons (see Weapon upgrades).

| Stat | What it controls |
| --- | --- |
| Power | Damage of every weapon, ATB fill speed and mortar recharge, as power ÷ 100 |
| Armor | The mech's health: 100 × armor ÷ 100; at 0 the mech is destroyed |
| Speed | Top speed (4.4 at 100 in design units) and acceleration (26 at 100), before weight |
| Weight | Slows speed, acceleration and turning by 1 ÷ (1 + 0.004 × (weight − 100)) |
| Heat | How fast you heat up and how fast you cool, as in Combat |

- **Base stats:** power 100, armor 100, speed 100, weight 60 and heat 100. The starter parts bring weight to exactly 100, so the starter mech lands on the baselines.
- **Scale:** every length and speed in this GDD is a design unit. Each prototype scales them to its own world and sets durations so each length and speed pair still lands; the mech reaches top speed in 0.4 to 0.6 s. Scaled values live in one tuning file per prototype.
- **Turning:** legs turn at 7 and the torso at 11 radians per second, scaled by weight. Siege treads halve both and the bunker-buster cuts torso turning by 25%.
- **Armor:** one pool per mech. The Nanite repair core restores 2 armor per second after 3 s without damage.
- **Legs and ability:** the legs set the dash. Jump-jets dash in your drive direction. Siege treads have no dash or jet and are immune to walker shoves and recoil.
- **Damage regions:** not part of the game. A mech has one armor pool and its weapons are never disabled.
- **Availability:** every part is for sale from level 1, so a pilot can buy the whole list with scrap. A salvage crate can also give one free (see Garage and drop pods).

### Weapon upgrades

Each weapon can be upgraded twice, from Mk I to Mk III, for scrap.

- **Weapons:** the four Arm-R guns, the three Arm-L heavy weapons, and the two shoulder actives (siege mortar and Cryo flash-vent): nine parts. The Cryo-vent heatsink, Salvage magnet and Uplink antenna deal no damage and have no levels. The Arc caster, the Seismic hammer and Breach charges add three more, for twelve.
- **Effect:** every level adds 10% of the weapon's damage to enemies, on top of power: Mk II deals 110% and Mk III 120%. Heat, rate of fire, range, cooldowns and damage to blocks don't change.
- **Ownership:** a part is bought at Mk I. Its level belongs to the owned part, so it stays when you swap the part out and back, and it is never lost, not on a death either. Starter weapons can be upgraded.
- **Wear:** wear doesn't reduce upgrade levels, and upgrade levels don't change a part's repair price.

| Rarity | Mk I to Mk II | Mk II to Mk III |
| --- | --- | --- |
| Common | 20 | 40 |
| Rare | 35 | 70 |
| Epic | 60 | 120 |

Upgrading all nine weapons to Mk III costs 1,005 scrap; with the three more, 1,395.

## Parts list

The garage sells 22 parts in three rarity tiers: common, rare and epic. Higher tiers cost more scrap and cost more to repair. Arm-R is the light gun on the left mouse button; Arm-L is the heavy weapon on the right. Ranges and speeds are design units.

**Every part passes six checks:** one verb it adds to play, a cost you feel, visible on the mech, a tag in one of five synergy lanes (Heat, Timing, City, Swarm, Netsight; each lane holds three or more parts), a rarity that paces it, and a source (the garage or a salvage crate). A part that fails one is reworked or cut.

| Slot | Part | Rarity · price | Stat change | What it does and what it costs you |
| --- | --- | --- | --- | --- |
| Arm-R | Minigun (starter) | Common · 0 | weight +14 | 11 shots a second, 4 damage, about 20 m range. Heats up quickly: 3.2 heat a shot lock it out after about 6.6 s of fire. Half damage to armored walkers |
| Arm-R | Shotgun | Rare · 25 | power +10, weight +18, heat +15 | Six pellets of 5 damage every 0.55 s, about 8 m range. Devastating up close, weak past it; 16 heat a shot. Half damage to walkers |
| Arm-R | Plasma cutter | Rare · 45 | power +5, weight +12, heat +20 | 14 shots a second, 3.2 damage, about 5 m range. Ignores walker armor and does four times the block damage. Fills heat fast |
| Arm-R | Rail rifle | Epic · 110 | power +15, weight +22, speed −4, heat +15 | One 34-damage slug every 1.1 s, about 31 m range, through every enemy in line and up to 3 blocks. Full damage to walkers. 24 heat a shot |
| Arm-L | Pile-bunker (starter) | Common · 0 | weight +14 | ATB melee spike, 45 damage, in a short cone; knocks enemies back (3 m on a Perfect), and a Perfect knock smashes them through walls, windows and barriers in the way. A Perfect kill drops double scrap. Zero range; 1.5 s retract on a Miss. Can't hit the rooftop sniper |
| Arm-L | Bunker-buster cannon | Rare · 90 | power +20, weight +34, speed −5, heat +10 | ATB shell, 70 damage to the enemy it hits, that blasts a 3×3×3 hole. Recoil shoves you back 2 m (not with treads); torso turns 25% slower |
| Arm-L | Industrial mag-winch | Rare · 55 | weight +16 | ATB cable, 8 m (10 m on Perfect), 20 damage: reels drones in, yanks the rooftop sniper off its perch, tears out a pillar's base on Perfect. A wall or a walker reels you in instead |
| Shoulder | Cryo-vent heatsink | Rare · 30 | weight +8, heat −33 | Passive cooling. Uses the shoulder slot |
| Shoulder | Twin-pod siege mortar | Epic · 100 | power +5, weight +24, speed −4, heat +10 | Q lobs two shells onto the cursor every 7 s: each deals 30 damage at the centre falling to 15 at the edge of a 1.7 m splash, and blasts a 3×3×3 block hole. Range 4 to 14 m; 18 heat |
| Shoulder | Cryo flash-vent | Rare · 40 | weight +10, heat −15 | Q dumps all heat, even in a lockout, and slows enemies within 4 m to 40% speed for 3 s (8 damage). 10 s recharge; no passive weapon |
| Shoulder | Salvage magnet | Common · 20 | weight +6 | Scrap cubes fly to you from 7 m instead of 3. Uses the shoulder slot |
| Shoulder | Uplink antenna | Rare · 55 | weight +6 | Passive: your Bandwidth gains are 50% bigger and your Netsight abilities cost 20% less (after upgrades, rounded). No active, so it costs you the mortar, flash-vent or Redline vent |
| Legs | Jump-jets (starter) | Common · 0 | weight +8 | Shift dashes in your drive direction (10 heat), Space jets |
| Legs | Bulldozer siege treads | Rare · 70 | armor +25, speed −8, weight +38 | Immune to recoil and walker shoves. No dash or jet; turns 2x slower |
| Legs | Strider servo-legs | Rare · 50 | armor −10, speed +14, weight +2 | Dash recharges in 0.7 s and adds half the heat. Thinner armor |
| Core | Composite frame | Common · 15 | armor −15, speed +10, weight −12 | Lighter and faster, with less armor |
| Core | Ablative slag-plating | Rare · 80 | armor +60, speed −20, weight +40 | About 30% slower |
| Core | Nanite repair core | Epic · 95 | weight +10, heat +8 | After 3 s without damage, repairs 2 armor per second |
| Reactor | Reactor Mk1 (starter) | Common · 0 | weight +4 | Standard reactor |
| Reactor | Reactor Mk2 | Rare · 60 | power +15, speed +6, weight +8, heat +10 | More power and ATB fill. Runs hotter |
| Reactor | Reactor Mk3 | Epic · 120 | power +30, speed +12, weight +14, heat +22 | Top power and speed. Heavy; runs hot |
| Reactor | Cold-fusion cell | Epic · 140 | power +20, speed +6, weight +10, heat −12 | Nearly Mk3 power that runs cool. The most expensive part |

**Parts that answer a new enemy:** for sale from level 1 like any part. With them the garage holds 28 parts.

| Slot | Part | Level · rarity · price | Stat change | What it does and what it costs you |
| --- | --- | --- | --- | --- |
| Arm-R | Arc caster | 2 · Rare · 65 | power +5, weight +14, heat +18 | A bolt every 0.4 s, 9 damage, about 12 m range, that jumps to up to 2 more enemies within 4 m for 6 damage each. Built for tick drone packs. Half damage to walkers; does no damage to blocks. 6 heat a bolt |
| Shoulder | Redline vent | 3 · Rare · 50 | weight +8, heat +5 | Q: 5 s of Redline (see Heat), usable during a lockout to end it. 14 s recharge. Pairs with hot builds and the Overdrive core; costs you the mortar or flash-vent |
| Arm-L | Seismic hammer | 3 · Epic · 115 | power +10, weight +30, speed −6, heat +12 | ATB ground slam: 50 damage to every enemy within 3 m (4 m on a Perfect). A Perfect also staggers everything it hits, topples container stacks within 4 m and shakes a sniper whose perch is within 10 m off it. Zero range; 1.5 s retract on a Miss |
| Shoulder | Breach charges | 4 · Rare · 60 | weight +10, heat +5 | Q throws a sticky charge onto the surface under the cursor, up to 10 m; Q again sets off every charge you have placed. Each deals 40 damage within 2 m and removes the blocks within 2 m of it, so a pillar takes two or three charges. Holds 2 charges, each back after 8 s. 8 heat a throw |
| Core | Overdrive core | 5 · Epic · 100 | armor −10, weight +8 | Below 35% armor: power +30 and heat drains 50% faster. A comeback core for players who live on the edge |
| Legs | Grav-skids | 5 · Rare · 55 | armor −5, speed +8, weight +6 | Hover drive: slides wider through turns, holds 2 dashes that recharge 1.6 s each, 8 heat a dash. Rubble still blocks it. Walker shoves push you 50% further |

## Garage and drop pods

The garage is the only place your build changes. Drop pods are one-use boosts inside a raid.

**Garage (between raids only)**

- Buying a part pays its full price from your banked scrap and you own it for good. Swapping back to a part you own is free. There is no selling or refunds. Core and Shoulder can be left empty; the other slots always hold a part.
- The garage shows the five stats as bars with the selected part's change before you confirm, plus max armor, speed, damage, ATB fill time and cooling.
- It upgrades the selected weapon one level at a time and shows its level and the price of the next one.
- **Netsight:** it shows the four abilities with their level and cost, picks the hand (three slots, the third locked at the start), and upgrades an ability one level at a time (see Netsight). A locked Supply card or slot says a salvage crate can give it.
- It shows each fitted part's wear and the scrap to repair it, and one Repair button that follows the Durability rules; starter parts repair free.
- **Next level preview:** the garage shows the level you are about to play, its new enemy, sector condition, contract and twist, so you can fit parts for them before you drop in. It also sells the call-in supplies (see Economy). An item a crate gave is marked "New".
- The save is shown in the garage. At level 1 the garage also shows the climb's seed and lets you type one (see Seed). Resetting the save wipes it after two clicks.
- In co-op the garage is shared: both players shop, then both press Drop in. The room plays the host's campaign; each player's own save receives only their scrap and wear.

**Drop pods (in the district)**

- Each wave drops one pod, and a second with a 40% chance, at a random time 1.5 to 6 s into the wave, on an open cell at least 4 m from every living mech. Each pod is Field repair (50%), Overclock (20%), Scrap cache (15%) or Strike beacon (15%), so heals don't get rarer as fights get harder. A marker and a 3 s countdown show where it lands, then the crate falls. A pod whose time comes after its wave is already clear never drops.
- Touching a pod (within 0.7 m) applies its effect once and the pod disappears. Pods expire: a pod still on the floor despawns when the Extract prompt opens. Expiry is visible: a long-lived marker, a countdown ring on the pod and a flash before it goes.
- Any living mech can take a pod, the nearest first. Failing that, a drone or a walker that walks over one takes it. The boss can't.
- Drones go for a pod when it is closer to them than to the nearest mech, or when their health is below 50%. Walkers take a pod only by walking over it.
- Enemies that take a pod show a toast, so every pod is a race.

| Pod | Effect |
| --- | --- |
| Field repair | Restore 40% of the taker's max armor |
| Overclock | For 15 s the taker attacks 1.5 times as fast (light gun fire rate and ATB fill), deals 1.25 times the damage and builds heat 1.5 times as fast; the HUD shows it with the vitals as an active effect with its time left. A drone that takes it fires twice as fast; a walker that takes it gains nothing (GDD-D107) |
| Scrap cache | 8 scrap cubes, scaled with the level, burst out within 2 m of the mech that takes it. An enemy that takes it glows gold and carries the cache: it drops those cubes as well as its own when it dies |
| Strike beacon | 1.5 s after a mech takes it, four shells land in a line from that mech toward its cursor, at 3, 6, 9 and 12 m: each deals 40 damage within 2 m (scaled with the level like collapse damage) and blasts a 3×3×3 hole, and they never hurt mechs. If an enemy takes it, the line is aimed from that enemy at the nearest mech, lands after a 2 s warning drawn on the ground, and hits mechs for 20 and enemies for 40 |

**Salvage crate:** one per raid, and only one raid per climb gives an item: once a crate's item has been extracted in a climb, later raids of that climb carry no crate. A new climb starts fresh. The crate is carried by the raid's first Elite (a boss that takes an Elite's slot counts), which shows it on its back. It drops where that carrier dies. A mech that touches it gets one random item that pilot does not have yet: a part, Supply, or the third Netsight slot, each equally likely, marked "New" in the garage. The item is saved when the raid is extracted, so a death loses it, and a crate left untouched at extract is lost. A pilot who has everything gets no crate. Enemies can't take it, it never expires during the raid, and in co-op the mech that touches it decides whose save gets the item (each pilot has their own hand and unlocks).

**Edge cases**

- **Player and enemy touch a pod in the same frame:** the player gets it.
- **Overclock during a running ring:** the running ring is unaffected; every ATB fill during the 15 s is × 1.5.

## Economy

Scrap is the only currency. One scrap cube is one scrap. Cubes must be picked up (0.55 m, pulled in from 3 m, 7 m with the Salvage magnet).

| Scrap source | Cubes | Scales with level |
| --- | --- | --- |
| Riot drone | 3 to 5 | Yes |
| Police walker | 8 to 10 | Yes |
| Rooftop sniper | 12 (18 on wave 5) | Yes |
| Collapse landing | 2 to 4, when the fallen piece has more than 6 blocks | No |
| Perfect pile-bunker kill | Double that enemy's cubes | Yes |
| Tick drone | 1 each | Yes |
| Bulwark | 10 to 12 | Yes |
| Wrecker | 6 to 8 | Yes |
| Elite | 1.5 times that enemy's cubes | Yes |
| Contract | 15, into raid scrap | Yes |
| Scrap cache pod | 8 | Yes |
| Combo kill | +10%, +20% or +30% at ×2, ×3, ×4 | Yes |
| Collapse or hazard kill | +15% | Yes |

Sources that scale are multiplied by 1 + 0.10 × (level − 1) and rounded.

**Kill payout:** a normal kill pays half the cubes above; a kill by a Perfect heavy pays the full amount, so a Perfect kill is worth four normal kills. An enemy killed while shut off by Blackout always pays the half.

**How kill bonuses combine:** an enemy's cubes = base cubes × the level scale × 2 for a Perfect pile-bunker kill × 1.5 for an Elite × (1 + the combo and the collapse or hazard percentages added together) × the kill payout, rounded once at the end. The multipliers multiply; the percentages add. Kills credited to nobody get the collapse or hazard bonus but no combo bonus.

| Scrap sink | Cost | Repeatable |
| --- | --- | --- |
| Buy a part | 15 to 140 by part (see Parts list) | No |
| Upgrade a weapon | 20 to 120 by rarity and level (see Weapon upgrades) | Twice per weapon |
| Upgrade a Netsight ability | 35, then 70 (see Netsight) | Twice per ability |
| Repair a worn part | Price × wear × 25%, 50% or 75% by rarity, rounded up; free for starter parts | Yes |
| Revive a co-op partner | 40 × (1 + 0.10 × (level − 1)), rounded, from the survivor's raid scrap | Yes |
| Call-in supplies | Field repair 40, Overclock 30, Strike beacon 50, × the level's scrap scale, rounded; up to 2 carried | Yes |

- Roof loot drops to street level.
- Weapon upgrades and repairs keep scrap useful once every part is owned, and call-ins keep it useful for good.

**Call-ins and income:**

- **Call-in supplies:** in the garage, buy call-ins from banked scrap and carry up to 2 into a raid, in two slots. Press 1 or 2 in a raid to call one: its pod gets the usual marker and 3 s countdown at the cursor (up to 14 m away), then lands, and it is a race like any pod: an enemy can still take it. Each costs its base × (1 + 0.10 × (level − 1)) for the level you are about to play, rounded. A call-in not used by extract stays in its slot for the next raid; one carried into a death is lost. In co-op each player buys and carries their own.
- **Income:** income is kept low so that buying a part stays earned. The sweep checks the totals against what there is to buy.

## Destruction and environment

The district is built from blocks, and anything resting on something else can fall.

- **Supports:** blocks group into chunks. A chunk breaks into debris once it has lost more than 20% of its blocks. Chunks at street level are sized so a breach fits the mech (the size is set per prototype). Pillars and buildings hold up what is above them; deck spans never hold each other up.
- **Damage stages:** a chunk shows cracks at 66% and 33% of its health before it breaks.
- **Collapse:** after a chunk breaks, anything no longer connected to the ground falls as one piece. Break one pillar and the deck is cantilevered; break two neighbours and the span between them falls.
- **Warning:** a loose piece creaks for 0.9 s and its ground footprint shades red before it falls. Shadows always draw above the low-health vignette.
- **Landing:** a collapse deals 80 × (1 + 0.15 × (level − 1)) damage to every enemy under it, growing with enemy health so a span drop still kills a drone at level 5, and 40 to every mech at any level. Enemies still dropping in and a sniper on a roof are not hit. Landing blocks at street level may stay as rubble, which blocks walking and can be shot away; the rest breaks into debris. A piece of more than 6 blocks also scatters 2 to 4 scrap cubes.
- **Terrain reshaping:** heavy weapons carve trenches and punch new doorways, so cover and flanking routes change every raid. Damage stays until the raid ends.
- **Shooting structures:** see Damage to structures. The plasma cutter does four times the block damage; the pile-bunker, bunker-buster and mortar carve larger holes.
- **Demolition bonus:** an enemy killed by a collapse, a toppled stack, a dropped container or slag drops 15% more scrap, and a "CRUSHED" callout counts the kills from one event.

**Hazard props.** Each is a support the city holds up, and falls as a collapse when its support is gone.

| Prop | Rule |
| --- | --- |
| Overpass spans | Break two neighbouring pillars and the span between them falls |
| Water tower | An 8×8 m tank at 4 to 7 m on four steel legs over a plaza. Break all four legs and the tank falls as a collapse after the 0.9 s warning. Once per raid |
| Container stacks | Containers, single or stacked up to 3 high, follow the support rule: destroy or plow the bottom container and the ones above fall as a collapse, with the usual warning and landing damage |
| Gantry crane | A frame 6 m high holding one container on its hook. The hook is above aim height, so you bring it down from the ground: break all four of its legs and the frame and its container fall as a collapse after the 0.9 s warning. Once per crane per raid |
| Slag vat | A 2×2 m vat on a leg frame in the street or on a gallery. Break its support and it falls as a collapse; where it lands it spills a 4×4 m pool of molten slag for 8 s that deals 25 damage a second to enemies and 10 to mechs and adds 15 heat a second to a mech in it. Grav-skids take half its damage and heat. Slag lights the street under Night |
| Billboard | A landmark on two legs. Break both legs and it falls as a collapse after the 0.9 s warning. Once per raid |

A district places the props it needs; each prototype draws them in its own look.

## Enemies and AI

| Enemy | Stats | Behaviour |
| --- | --- | --- |
| Riot drone | 60 health, 2.4 m/s, sees 10 m, range 6.5 m | Patrols between street cells, engages on sight or when hurt: holds still for a 0.45 s tell, then fires a 7-damage orb about every 2.2 s, strafes and backs off when close, gives up after 3 s unseen. Drops in from the sky, landing for 10 damage on a mech within 1.2 m |
| Police walker | 160 health, 1.3 m/s, sees 10 m, armored | Patrols between two points, hunts on sight, stops within 2.2 m and tells for 0.5 s, then charges for up to 1.8 s at 5 m/s in a straight line, plowing barriers, windows and containers: 22 damage and a 1.5 m shove. Recovers for 0.8 s and can't charge again for 1.5 s. Does not shoot. Half damage from minigun and shotgun |
| Rooftop sniper | 180 health, sees 15 m | Perches on a roof edge and fires an 18-damage orb every 2.2 s after a 0.6 s tell. Jumps to a new perch every 6 to 9 s, or after 1.5 s without sight. If the block under it is destroyed it falls: a fall of 1.5 m or more costs 60 health and a 2 s stun |
| Tick drone (level 2) | 18 health, 5 m/s, sees 12 m; comes in packs of 4 | Small drone that runs straight at the nearest mech, flashes for 0.4 s within 1.2 m, then explodes: 10 damage within 1.5 m to mechs and enemies alike, and a 1-block hole. Shot down, it explodes where it is. Knocked into another enemy, it explodes on contact. Can't take pods. Climbs walls at half speed (see Climbing; GDD-D104) |
| Bulwark (level 3) | 220 health, 1.6 m/s, sees 10 m, turns at 1.2 radians a second | A walker with a riot shield facing its walk. The shield blocks all damage arriving within 60° of its front, except the rail rifle's slug, collapses and blasts landing behind it. At 3 m it bashes: 15 damage and a 2 m shove, then 2 s before it bashes again. A Perfect from the front breaks the shield for 5 s and staggers it, and the hit's damage goes through; a Perfect from behind staggers it as usual. Slow to turn, so one mech holds its attention while the other flanks |
| Wrecker (level 4) | 90 health, 2.8 m/s, sees 8 m | Keeps more than 8 m from every mech. Walks to the pillar or building chunk nearest a mech that is at least 8 m from every mech (with none, it holds back and repositions), and plants a charge over 2.5 s; any damage restarts the plant. The charge (20 health, a blinking marker and countdown) goes off 4 s later and destroys its chunk, which can start a collapse. Shooting the charge sets it off early. A Wrecker killed mid-plant drops its charge, which goes off 2 s later where it lies |
| Elite (waves 3 and 5, from level 1) | Double health, +25% damage | One walker in each of those waves, with gold trim. Drops 1.5 times the scrap and a Field repair or Overclock pod where it dies. The raid's first Elite also carries the salvage crate (see Garage and drop pods) |

- **Bosses:** a boss holds wave 3 from level 3 and wave 5 from level 5; below those levels an Elite holds the slot (see Waves). Each level draws its bosses from the climb's seed, so the boss waves change between levels and climbs. A wave-5 boss is the harder variant: 1.5 times the health and attacks 30% faster (the sniper fires every 1.5 s instead of 2.2 s and drops 18 cubes). Level 5's wave 5 is always the Warden.

  | Boss | Waves | What it is |
  | --- | --- | --- |
  | Rooftop sniper | 3 or 5, levels 3 to 4 | As above: one sniper hopping between perches on the roofs you have left standing |
  | Sniper pair | 3 or 5, levels 3 to 4 | Two snipers, each with two thirds of the sniper's health and 9 cubes, who never perch within 8 m of each other and fire in turn, so one is always telling |
  | Juggernaut | 3 or 5, levels 3 to 5 | A boss walker: 450 health, armored like a walker, 1.8 m/s. Its charge runs up to 2 s and plows through buildings and pillar chunks as well as barriers, so it can bring a span down on you or on itself. A Perfect stagger stops a charge. **Shield block** (GDD-D105): its super-arm folds into a shield (0.5 s tell) for 3 s, first 6 s after it lands and then every 12 s (9 s enraged), never during a charge or slam; shots into its front 120° do nothing, sides and back hit as usual; a Perfect heavy into the shield staggers it and drops the block. Every second block is a **ricochet** block (plates glow red): each shot it stops flies back at the shooter as a dodgeable red bolt for the shot's damage minus 50%. The shield covers the chest core; when a block drops the core opens for 2 s (hits double, armour ignored). 20 cubes |
  | The Warden | 5, level 5 only | The big boss of the finale, below |

- **The Warden:** a four-legged command walker with a 6×6 m body 5 m up, built for open sky. It walks at 0.8 m/s, has 1,000 health and drops 60 cubes.
  - **Snipers on its back:** three platforms each carry a rooftop sniper (180 health, normal fire and tell). While any rider is up, the Warden takes half damage. Killing a rider, or breaking its platform (150 health), drops the sniper to the street with the usual fall damage and stun.
  - **Barrage:** every 8 s it calls four shells in a line toward a mech, drawn on the ground 2 s before they land: 20 damage each to mechs, 40 to enemies, and a 3×3×3 hole.
  - **Below 50% health:** it drops a tick drone pack from its belly every 15 s, and stomps a mech standing under it: 0.8 s tell, then 25 damage within 3 m.
  - **Legs:** four legs, 200 health each, that take full damage and ignore the riders' cover. Breaking a leg staggers it for 2 s and slows it by 25%. Breaking all four brings it down as a collapse: it takes 400 damage, can't move or stomp for the rest of the fight, and takes 50% more damage. Anything under it takes collapse damage.
  - It can't be staggered by a Perfect; only leg breaks stagger it. It never takes pods.
- **Boss placement:** a sniper boss arrives on a roof edge 8 to 16 m from a random living mech, preferring one with a line of sight to it. A sniper that fell, or that finds no roof, fights from the street and jumps back to a roof within 10 m when its jump timer runs out and one exists. The Juggernaut lands like a walker. **On wave 5** every boss, and the Elite that holds the slot below level 5, lands at the extraction point when it is activated (see Extraction), never on the uplink node itself: 18 m from the node, inside the zone, on the side away from the mech that activated it, on the nearest clear floor that fits its body and at least 12 m from every living mech (GDD-D105); a sniper boss there fights from the street and jumps to a roof as above, and the Warden walks in from the point during the wave's drop-in.
- **Level scaling:** counts, health, damage and scrap grow with the level (see Raid rules).
- **Structures:** the walker's charge plows through barriers, windows and containers, and the Juggernaut's through buildings and pillar chunks as well. The Wrecker aims at supports on purpose and tick drone blasts chip blocks. No other enemy damages the map.
- **Climbing (GDD-D104):** a tick drone whose way to its target is blocked by a building wall climbs the face instead of going round, at half its run speed, and steps onto the roof or deck above, so it reaches mechs on decks and rooftops. Its pathing is unchanged; it climbs only where its way is blocked by a face (as when no street reaches the mech), and goes through a hole in a face. Toward a target below it drops off a low edge and climbs down a tall one at half speed. It can be shot on a wall; shot down there, it falls and goes down where it lands. No other enemy climbs.
- **Stagger:** see Combo and stagger. Tick drones die to any Perfect; a Bulwark is staggered by any Perfect that isn't blocked by its shield, and a Perfect into the shield breaks it.
- **Unstuck:** a hunting enemy that has not moved 2 m in 6 s drops in again near the mechs, out of sight of them.
- **Netsight:** Blackout shuts enemies off (see Netsight); Trace outlines them; Decoy draws them away.
- **Pods:** see Garage and drop pods.

## The district

Each climb generates its own district from the seed: a city block set between the street and the podium, with the same rules every time.

- **Shape:** a street grid with buildings of varied height, plazas, alleys and a raised overpass deck on pillars. Street level has headroom for a standing mech; the deck spans are the main collapse targets. Sizes are set per prototype.
- **Bands:** the district is read in five bands from the Undercity up to the podium plaza. Wave N lands in band N, so the raid climbs; the finale at level 5 is the open arena at the top, where the Warden fights.
- **Routes:** every district is connected: a mech can walk from the insertion up to the podium by a ramp or a grand stair, and a broken chunk opens a route or reroutes the flow of enemies around the rubble.
- **Drop-in:** player 1 lands at the insertion and player 2 lands beside them.
- **Extraction point:** one per district, on the podium on the far side from the insertion: the uplink terminal, with room on a clear floor for its 30 m zone (see Raid rules, Extraction point).
- **Generation guarantees:** every district passes the same checks: the walk from insertion to podium to the extraction point, the point's distance from the insertion (at least 70% of the longer side, 50% with the Deeper insertion twist) and a clear floor under its zone, at least 75% of the street inside a clear square wide enough for two mechs side by side, and the finale arena a clear floor.

## Content counts

| Content | Count |
| --- | --- |
| Modes | 1 (the Raid, single-player or co-op) |
| Campaign levels | 5 |
| Bosses | 4: rooftop sniper, Sniper pair, Juggernaut, the Warden |
| Waves per raid | 5 (bosses on waves 3 and 5) |
| Enemy types | 6 plus Elites: riot drone, police walker, rooftop sniper, tick drone, Bulwark, Wrecker; the bosses are counted above |
| Parts | 28 in 6 slots and 3 rarity tiers, all for sale from level 1 (4 starter parts free) |
| Upgradable weapons | 12, with 2 upgrade levels each |
| Drop pods | 4: Field repair, Overclock, Scrap cache, Strike beacon; 3 of them also sold as call-ins |
| Netsight abilities | 4: Blackout, Decoy, Supply, Trace (always on R); a hand of 3 slots, the third locked at the start; 2 upgrade levels each |
| Sector conditions | 9 |
| Contracts | 10 |
| Twists | 3 |
| Match stats | About 15 per player per wave |
| Hazard props | 6 kinds: overpass spans, the water tower, container stacks, gantry cranes, slag vats, billboards |
| Music cues and sound effects | 9 music cues, about 55 effects and 10 cockpit voice lines (see Audio) |

## Player journey and menus

Title → briefing → garage → drop in → four waves → start the boss at the extraction point → hold the zone → extract (garage, next level) or death (garage, level 1) → … → level 5 extract (victory).

- **Title:** the game's name, the controls for your build, your banked scrap, and these buttons:
  - **Continue climb · Level N**, shown when the climb is past level 1. It opens the garage at that level.
  - **Drop in**, which opens the garage for a climb at level 1. Past level 1 it reads **New climb** and resets the level to 1, keeping parts, upgrades and banked scrap.
  - **Settings**.
  - **Play with a friend:** host a room or join one with a room code.
  - **Records:** the highest level you have ever reached, best combo, spans dropped, and contracts completed, across every climb.
- **Garage:** see Garage and drop pods. Drop in starts the level.
- **In raid:** the HUD shows armor, heat (or "locked" with seconds), dash, the arm weapon's charge state, the shoulder active's cooldown, overclock time, level, wave, enemies left (or the countdown to the next wave), the raid's scrap (the team's total in co-op), enemies downed and a boss bar. A cursor ring shows heat and ATB charge, and the timing ring shows during a press. It also shows the combo beside the heat bar (and on the cursor ring at ×2 or more), a one-line contract strip only when the contract's progress changes, is done or fails (it fades after a few seconds; the contract itself lives in Pause), the sector condition's icon, the Redline glow on the heat bar, the two call-in slots, the Netsight hand and Bandwidth meter, the wave report in each breather, and the extraction: after wave 4 the point's distance with an edge arrow, at the point the activate hold with its fill, during the charge the zone's percent and how many living mechs are inside (and when it is slowed or paused), then a 6 s Extract prompt at 100%. Pings show with their label, distance and an edge arrow. Marks show the last enemies of a wave and edge marks show shooters off screen. Toasts announce waves, pods, collapses and partner events.
- **Pause (single-player only):** Esc, opening Settings or the window losing focus pauses the raid; the overlay's button resumes. Pause shows the contract in full: its name, what to do in one plain sentence, progress, reward, done or failed, with the sector condition and the seed. In co-op Esc shows the same overlay without pausing.
- **Extracted:** the raid report (see Match stats) and a Garage button that opens the next level.
- **Extract prompt:** when the extraction zone reaches 100%, one button, Extract (Enter), with a 6 s countdown that extracts when it runs out.
- **Climb over:** the raid report with the raid scrap shown as lost, the level you reached, and a New climb button that opens the garage at level 1 on a new seed.
- **Victory:** after extracting level 5: the climb is won, with a button that starts a new climb (see Raid rules).
- **Teaching:** the game teaches through the level and the HUD, never a tutorial screen and never a staged run of tips (GDD-D106). The player explores the features; when one goes unused, or a moment calls for it, a small, short tip nudges them, once per device, one at a time, never while they are taking damage, and never again once they have used the feature. The nudges: standing still a while (move); playing a while without a jump or a dash (jump and dash); an enemy in view and the gun or the heavy unused (fire, heavy); Trace never used and no enemy seen for a little while (the Trace control wiggles, and a tip); Netsight never opened while the Bandwidth covers a power (the Netsight control wiggles, and a tip); in Netsight a while with a power castable and none cast (cast). With reduced effects the wiggle is a steady highlight instead. A tip also shows the first time each important moment happens (the first overheat, the first Elite and its crate, the first boss, the first charge of the zone), once each. The HUD's control line is built from the fitted parts (it never names a part or a dash the mech lacks), and a weapon card shows its range. **Tips can be turned off in Settings** (Show tips, on by default).
- **Settings:** music volume, effects volume and Show tips at least, plus any options a prototype offers (camera views, for example), saved on this device.

### Match stats

The simulation counts what each player does, wave by wave. The same numbers go into each run's metrics record, so the tuning runner and the player see the same data.

| Stat | Counted per player, per wave |
| --- | --- |
| Kills | By enemy type, and by source: light gun, heavy weapon, shoulder, collapse or hazard, pod strike, Netsight |
| Damage dealt | To enemies, and to the city in blocks destroyed |
| Damage taken | By source: enemies, collapses, slag, Redline |
| Timing | Perfects, Goods and Misses; best combo |
| City | Spans dropped, stacks and props brought down, most kills from one collapse |
| Multi-kills | Doubles, triples, quadruples and DEVASTATINGs |
| Pods | Taken, stolen by enemies, and stolen back (Repo man) |
| Netsight | Bandwidth earned and spent, casts by ability |
| Scrap | Picked up, by source: kills, collapses, pods, contract; scrap spent on call-ins |
| Heat | Overheats and seconds in Redline |
| Time | Seconds to clear the wave |

- **Wave report:** during each 3 s breather, a strip under the wave-clear toast shows that wave's kills, damage dealt and taken, Perfects and scrap. The game never pauses for it.
- **Raid report** (on Extracted and Climb over):
  - **Scrap count-up:** this raid's scrap counts up line by line (kills, collapses, pods, contract), then is added to your banked total, which counts up from what you had before the raid to the new total. On a death, the raid scrap counts down to zero and is marked lost.
  - **Contract:** done or failed, with its progress (for example "Bring it down: 1 of 2 spans").
  - **Sector condition:** the one this level had.
  - **Chart:** one bar pair per wave (damage dealt and damage taken) with a line for scrap picked up; in co-op each player has their own colour.
  - **Highlights:** best combo, best multi-kill, most kills from one collapse, Perfects, spans dropped and time per wave.
  - In co-op both players see both columns.

## Feel

Presentation only; the simulation never pauses, so co-op stays in step.

- **Hit-stop:** on a Perfect, the impact effect and the struck enemy hold for a short beat (never more than five frames), the lens punches in and back, and a grade stamp slams at the impact point. The enemy itself never freezes, so it never jumps when the effect ends.
- **Grade stamps:** PERFECT, GOOD or MISS stamps at the impact point, with the combo number beside a Perfect. A Tandem chain stamps TANDEM in both pilots' colours with its own sound and the longest hit-stop the caps allow, so it never feels like a plain Perfect.
- **Callouts:** "SPAN DOWN" when a span falls and "CRUSHED ×N" for the kills from one collapse or hazard.
- **Multi-kills:** kills credited to one mech within 1.5 s of each other, or in one event, raise combat text over that mech: **DOUBLE KILL** (2), **TRIPLE KILL** (3), **QUADRUPLE KILL** (4) and **DEVASTATING** (5 or more), each bigger and louder than the last. The count keeps climbing while kills keep landing within 1.5 s. In co-op each player has their own. The best one is a raid highlight.
- **Caps:** shake and hit-stop have hard caps so the screen stays readable.

## Audio

Direction: synthwave and retrowave. Music uses analog-style synth bass, gated reverb drums, arpeggiated leads and neon pads. Effects are chunky, mechanical and punchy with a synthetic edge: servo whine, heavy metal impacts and filtered sub-bass for big hits. Music follows the raid state; effects carry the information the player needs.

**Mix rules**

- Warnings (the collapse creak, the walker tell, the sniper tell, overheat, low armor) always cut through the music and other effects.
- The timing ring's grade sounds play on release with no delay, so the timing hit feels exact.
- Rapid repeated sounds (minigun, plasma, scrap pickups, block hits) vary in pitch and are limited in how many play at once.
- In co-op, both mechs' sounds play; the partner's are slightly quieter.

**Music**

| Cue | Plays when | Direction |
| --- | --- | --- |
| Title and garage theme | Title and garage | Mid-tempo, warm pads and arpeggios; loops |
| Briefing | The briefing screen | Tense pads under the radio voice |
| Combat loop | Waves 1, 2 and 4 | Driving bass and gated drums; loops |
| Boss layer | Waves 3 and 5 while the boss is alive | Combat loop plus a lead and harder drums |
| Warden theme | Level 5, wave 5 | Its own track: the main theme slowed and heavy, rising a step each time a leg breaks |
| Breather | The 3 s between waves | Drums drop out, pads swell |
| Extract sting | Extraction | Short rising major-key sting |
| Climb over sting | Every mech destroyed | Short falling minor-key sting into silence |
| Victory theme | Victory screen | Full anthem version of the main theme |

**Sound effects**

| Group | Sounds |
| --- | --- |
| Mech | Footsteps per legs part; dash burst; jet; torso servo; armor hit; low armor alarm; overheat alarm and lockout hiss; cooled down; mech destroyed; partner down and revived; Redline whine and hiss |
| Light weapons | Minigun spin-up and fire loop; shotgun blast; plasma cutter torch loop; rail rifle shot |
| Heavy weapons | ATB ready; timing ring running; Perfect, Good, Miss; pile-bunker strike and retract; bunker-buster fire and blast; mag-winch fire and reel; combo step (rising pitch) and broken; stagger crack; Tandem chain (two notes) |
| Shoulder | Mortar launch and impact; flash-vent blast |
| Enemies | Drop-in landing; drone orb fire and wind-up; walker tell, charge and knock; sniper tell, shot, jump, fall and stun; tick drone skitter, flash and pop; Bulwark shield block, bash and shield break; Wrecker charge beep and blast; any enemy destroyed |
| Netsight | Map open and close; Bandwidth gain; ability cast; Blackout power-down (a falling drone whine, then silence); Blackout reboot; Trace sweep; Decoy hum; Supply beacon; Ping chirp (the crew marker) |
| World | Block hit and break; chunk break; collapse creak and impact; pillar down; container topple |
| Pods | Pod countdown and landing; Field repair, Overclock; enemy took a pod; Scrap cache burst; Strike beacon whistle |
| Scrap | Scrap pickup |
| Match | Wave start, boss wave, wave clear; extract, climb over, victory; contract complete; report count-up ticks; multi-kill stings (four rising stings, DEVASTATING the biggest) |
| Interface | Button, buy part, upgrade weapon, repair, can't afford |

**Cockpit voice:** a short, dry synthesized voice, mixed like a warning. Nine lines: "Heat critical" (80 heat), "Redline", "Armor critical" (35%), "Pod inbound", "Pod lost" (an enemy took one), "Sniper on the roof" (boss lands), "Span unstable" (a pillar holding a span has lost a chunk), "Charge planted" (Wrecker) and "Contract complete". It never speaks more than once every 3 s, and warnings win.

## Glossary

| Term | Meaning |
| --- | --- |
| ATB | The heavy weapon's charge bar |
| Band | One of the five height stages of the district; wave N lands in band N |
| Bandwidth | Netsight's casting meter, 0 to 100, earned by Perfects, kills and chunk breaks |
| Banked scrap | Scrap kept between raids; spent in the garage |
| Blackout | The Netsight ability that shuts off every enemy in a circle for 10 s; bosses resist |
| Block | The smallest destructible cell of the city; hits, holes and rubble are counted in blocks. Each prototype picks its size and look |
| Brace | The Netsight state: the mech cannot move or fire and takes half damage |
| Salvage crate | The loot crate the raid's first Elite carries; gives one random item the pilot lacks: a part, Supply or the third Netsight slot |
| Call-in | A drop pod bought in the garage and called in with 1 or 2 |
| Charge | The extraction zone filling from 0 to 100% after wave 5's boss dies: 60 s with every living mech inside, slower with only some, paused with none |
| Chunk | A group of blocks that breaks as one |
| Climb | One run from level 1 until a death or a victory; each climb has its own seed |
| Combo | The ×1 to ×4 counter raised by Perfects |
| Contract | A level's optional goal for bonus scrap |
| Drop pod | A one-use boost that lands during a wave |
| Elite | A gold-trimmed enemy with double health, in waves 3 and 5 from level 1 |
| Extract | Ending a raid once the extraction zone is charged; every living mech goes and banks its raid scrap; cubes left on the floor are lost |
| Extraction point | The far point on the podium: the uplink terminal where wave 5 is started (hold E within 4 m) and the team extracts; its zone grows out of the terminal to a 30 m ring || Kill credit | Which mech a kill counts for |
| Level | The climb step a raid plays at; sets enemy counts, health, damage, scrap and the new enemy |
| Lockout | The 3 s after heat reaches 100 |
| Mk I, II, III | A weapon's upgrade level |
| Multi-kill | Two or more kills credited to one mech within 1.5 s |
| Netsight | The overlay map where the mech casts its abilities at the cursor |
| Netsight ability | One of Blackout, Decoy, Supply or Trace; picked into the hand and upgraded in the garage (Trace is always on R) |
| Perch | A roof edge the sniper stands on |
| Ping | The crew marker: a labelled mark any pilot drops with the middle mouse button; changes nothing in play |
| Raid | One run through a district: five waves at one level |
| Raid scrap | Scrap picked up this raid; lost on a death |
| Redline | 5 s from the Redline vent when heat can pass 100 at the cost of armor |
| Retract | The 1.5 s after a Miss when the pile-bunker or mag-winch can't re-arm |
| Sector condition | A level's rule change, drawn from its seed |
| Seed | The number that decides a climb's random draws |
| Span | The stretch of overpass deck between two pillars |
| Stagger | The 1.0 s after a Perfect when an enemy can't act and takes more damage |
| Tandem | In co-op, a Perfect chained on the partner's Perfect on the same enemy within 1.5 s: more damage, a longer stagger, Bandwidth for both |
| Timing ring | The shrinking ring that grades a heavy shot Perfect, Good or Miss |
| Trace | The default Netsight ability on R: the Krew traces the State bots' signal, outlining every enemy through walls and making them take more damage |
| Trickle | Enemies that keep dropping while the team heads to the extraction point or holds its zone; never marked, half scrap |
| Twist | A level's one-off change to where enemies land or who joins a wave |
| Warden | The level-5 big boss, a walker carrying three snipers |
| Wave | One group of enemies; the next starts 3 s after it is cleared (wave 5 waits for the extraction point to be activated) |
| Wear | Durability damage on a part; cuts its helpful stat changes until repaired |

## Links

- [TDD](tdd.md) and [TDD decision history](../decisions/tdd-decisions.md)
- [GDD decision history](../decisions/gdd-decisions.md)
- [Proposals](proposals.md): ideas not adopted
- [Open questions](open-questions.md)
- [Level design](level-design.md) and [city planning](city-planning.md)
- [Tuning history](../tuning-runs/README.md)
- [Prototype specs](prototypes/README.md): one per build, holding its look, engine, scale and dev tools
- [Legacy block GDD](legacy/block-gdd.md)
- Art: `art/` (bible, specs, canon)
